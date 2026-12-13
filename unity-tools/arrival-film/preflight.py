#!/usr/bin/env python3
"""Focused static gate for the separate Unity film; never starts Unity or APK.

The full CI gate verifies staged source hashes. --source-only is useful before
private asset restore and explicitly does not certify the assets or the render.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import subprocess

from stage_environment import BASE_COMMIT, BUS, CODE_INPUTS, TREES, checked_file, digest, glb_dependencies, safe_relative

ROOT = Path(__file__).resolve().parents[2]
FIGHTERS = ("BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOSS")
MOTIONS = ("CAMP_REST", "CAMP_WALK", "ARRIVAL_SEATED", "ARRIVAL_RISE")
TRAINER_SHA = "85a399f9edbec96f03d86973035314522337673b7670259a29133d17dd6bbc87"
ROCKET_COMMIT = "0943055db6ec570bcef9f2c8b41c9e5467c808f9"
CAST_SHADERS = {
    "SourcePBR.shader": "98edb6a581c360c044279cebc3e0f74ac0f87dc99911ab02bccd55f8c6414f37",
    "ObozCharacter.shader": "bede1348d9886b120124dead3f5a0a86fb1851300c14b4321dc0ac466d93f236",
    "ObozPostacAreny.shader": "91733e08e32af76cf66e2fad3b22b5d59cb087ab9c7187458eeac559777820aa",
}


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def read_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def code_without_comments(value: str) -> str:
    # Preserve string literals, including shader/path names. This only removes
    # comments; it is not a substitute for the Unity C# compiler.
    pattern = r'@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|//[^\n]*|/\*[\s\S]*?\*/'
    return re.sub(pattern, lambda m: "" if m.group().startswith(("//", "/*")) else m.group(), value)


def verify_workflow(path: Path, project_name: str) -> dict:
    text = path.read_text(encoding="utf-8")
    lines = [line for line in text.splitlines() if not line.lstrip().startswith("#")]
    clean = "\n".join(lines)
    # Only this deliberately simple manual workflow is supported. Avoid YAML's
    # YAML-1.1 bool interpretation of the unquoted GitHub 'on' key.
    event = re.search(r"(?m)^on:\s*\n(?P<body>(?:[ \t].*\n|\s*\n)*)", clean + "\n")
    require(event is not None, "Film workflow has no explicit on: section")
    events = re.findall(r"(?m)^  ([A-Za-z_][A-Za-z0-9_]*):", event.group("body"))
    require(events == ["workflow_dispatch"], "Film workflow must have workflow_dispatch only")
    mode_input = re.search(r"(?m)^      capture_mode:\s*\n(?P<body>(?: {8,}.*\n|\s*\n)*)", clean + "\n")
    require(mode_input is not None, "Missing explicit diagnostic/movie choice")
    mode_text = mode_input.group("body")
    require(re.search(r"(?m)^        type:\s*choice\s*$", mode_text) is not None and
            re.search(r"(?m)^        default:\s*keyframes\s*$", mode_text) is not None and
            re.findall(r"(?m)^          -\s*(\w+)\s*$", mode_text) == ["keyframes", "movie"],
            "Capture mode must default to keyframes and offer only keyframes/movie")
    require("-arrivalMode ${{ inputs.capture_mode }}" in clean, "Selected capture mode is not passed to Unity")
    require("--capture-mode \"$ARRIVAL_MODE\"" in clean, "Selected capture mode is not checked before Unity")
    for key, value in (("projectPath", project_name), ("unityVersion", "6000.0.58f2"),
                       ("targetPlatform", "StandaloneLinux64"), ("buildMethod", "BraxhornArrivalCapture.Run"),
                       ("manualExit", "true"), ("enableGpu", "true")):
        matches = re.findall(r"(?m)^\s*" + key + r":\s*([^\n#]+)", clean)
        require([v.strip().strip("'\"") for v in matches] == [value], "Wrong/ambiguous workflow " + key)
    require(len(re.findall(r"(?m)^\s*uses:\s*game-ci/unity-builder@", clean)) == 1,
            "Exactly one Unity render step is required")
    require("preview/oboz-arrival-film-" in clean and "ARRIVAL_EXPECTED_SHA" in clean,
            "Film workflow lacks isolated branch/SHA guard")
    require(not re.search(r"(?i)buildMethod:\s*[^\n]*(BuildPlayer|BuildAndroid)|-nographics|targetPlatform:\s*Android|gh\s+(?:workflow\s+run|run\s+rerun|release\s+(?:create|upload|edit|delete))", clean),
            "Film workflow contains a Player build, other dispatch, graphics suppression or publication")
    steps = re.split(r"(?m)^      - name:", clean)
    for script in ("soundtrack.py", "encodeFilm.py"):
        matching = [step for step in steps if script in step]
        require(len(matching) == 1 and "inputs.capture_mode == 'movie'" in matching[0] and "success()" in matching[0],
                "Audio/encoding must only run after a successful movie capture: " + script)
    matching = [step for step in steps if "collect_review_frames.py" in step]
    require(len(matching) == 1 and "if: always()" in matching[0], "Review frames must be collected even after interruption")
    matching = [step for step in steps if "arrival-render/review-frames/" in step]
    require(len(matching) == 1 and "if: always()" in matching[0] and "arrival-render/*.csv" in matching[0],
            "Bounded review frames and timing CSV must be preserved even after interruption")
    matching = [step for step in steps if "path: arrival-render/frames/" in step]
    require(len(matching) == 1 and "inputs.capture_mode == 'movie'" in matching[0] and
            "steps.encode.outcome == 'failure'" in matching[0], "All source frames may only be uploaded after movie encoding failure")
    return dict(path=str(path), sha256=digest(path), trigger="workflow_dispatch", defaultCaptureMode="keyframes", playerBuild=False)


def verify_source(project: Path, capture_mode: str = "keyframes") -> dict:
    version = checked_file(project, "ProjectSettings/ProjectVersion.txt").read_text()
    require(re.search(r"(?m)^m_EditorVersion: 6000\.0\.58f2$", version) is not None,
            "Film must use the successful #72 Unity version")
    packages = read_json(checked_file(project, "Packages/manifest.json"))["dependencies"]
    require(packages.get("com.unity.cloud.gltfast") == "6.20.0", "Wrong glTFast pin")
    for module in ("animation", "audio", "imageconversion", "physics"):
        require(packages.get("com.unity.modules." + module) == "1.0.0", "Missing Unity module: " + module)
    required = ("BraxhornArrivalCapture.cs", "ArrivalEnvironment.cs", "ArrivalVegetation.cs", "ArrivalDirector.cs", "ArrivalCast.cs",
                "ArrivalOriginalImporter.cs", "ArrivalSourceImport.cs", "ArrivalLuggage.cs", "ArrivalForestLayout.json")
    for filename in required:
        checked_file(project, "Assets/Editor/" + filename)
    capture = code_without_comments((project / "Assets/Editor/BraxhornArrivalCapture.cs").read_text())
    require(re.search(r"Width\s*=\s*1280", capture) is not None and
            re.search(r"Height\s*=\s*720", capture) is not None and
            re.search(r"Fps\s*=\s*24", capture) is not None and
            re.search(r"Frames\s*=\s*60\s*\*\s*Fps", capture) is not None,
            "Capture differs from approved 60 s, 24 fps, 1280x720")
    for call in ("ArrivalEnvironment.Create", "ArrivalCast.Create", "director.Sample", "cast.Sample",
                 "camera.Render", "EncodeToPNG", "render-complete.json", "keyframes-complete.json",
                 "frame-times.csv", "frame-metrics.csv", "-arrivalMode", "GraphicsDeviceType.Null"):
        require(call in capture, "Missing capture integration/guard: " + call)
    require(re.search(r'string\s+mode\s*=.*:\s*"keyframes"\s*;', capture) is not None,
            "Unity capture must default to bounded keyframes")
    keyframes = re.search(r"sampleTimes\s*=\s*keyframes\s*\?\s*new\[\]\s*\{([^}]+)\}", capture)
    require(keyframes is not None and [re.sub(r"\s+", "", value) for value in keyframes.group(1).split(",")] ==
            ["0f", "1f/Fps", "10f", "29f", "56f"], "Unexpected diagnostic frame schedule")
    require(re.search(r"antiAliasing\s*=\s*4", capture) is not None, "Capture requires 4x AA")
    require("using Braxhorn.Arrival;" in capture or "namespace Braxhorn.Arrival" in capture,
            "Capture cannot resolve the film classes' namespace")
    cast = code_without_comments((project / "Assets/Editor/ArrivalCast.cs").read_text())
    require("ArrivalLuggage.Create" in cast and "MakeDriver" in cast and "MakeTrainer" in cast,
            "Missing luggage/driver/trainer integration")
    require(all('"' + name + '"' in cast for name in FIGHTERS), "Cast does not declare the approved eight fighters")
    forest = read_json(project / "Assets/Editor/ArrivalForestLayout.json")
    require(set(forest["prototypes"]) == set(TREES) and len(forest["prototypes"]) == 6,
            "Forest prototypes differ from original camp trees")
    script_hashes = {}
    for path in sorted((project / "Assets").rglob("*.cs")):
        relative = path.relative_to(project).as_posix()
        content = code_without_comments(checked_file(project, relative).read_text())
        require(not re.search(r"\bBuildPipeline\s*\.\s*BuildPlayer\s*\(|\bBuildPlayerWindow\b|\bBuildTarget\s*\.\s*Android\b|\bSwitchActiveBuildTarget\s*\(", content),
                "Player/Android build code inside the film project: " + relative)
        script_hashes[relative] = digest(path)
    require(not list(project.rglob("*.apk")) and not list(project.rglob("*.aab")),
            "Unexpected Android deliverable in the separate film project")
    return dict(unity="6000.0.58f2", captureMode=capture_mode, frames=5 if capture_mode == "keyframes" else 1440,
                sourceTimes=[0, 1 / 24, 10, 29, 56] if capture_mode == "keyframes" else [],
                timelineSeconds=60, fps=24, width=1280, height=720,
                msaaRequested=4, scriptSha256=script_hashes, compiled=False)


def verify_environment(repo: Path, project: Path) -> dict:
    manifest = read_json(repo / "arrival-render/environment-manifest.json")
    require(manifest["sourceBaseCommit"] == BASE_COMMIT and manifest["status"] == "staged" and
            manifest["project"] == project.relative_to(repo).as_posix() and
            manifest["originalBytesUnchanged"] is True, "Invalid environment staging receipt")
    rows = manifest["files"]
    paths = {row["path"] for row in rows}
    require(len(paths) == len(rows) == manifest["fileCount"], "Duplicate or incomplete environment receipt")
    require(BUS in paths and set(CODE_INPUTS).issubset(paths), "Missing original bus/shader/campus layout")
    for row in rows:
        path = checked_file(project, row["path"])
        require(path.stat().st_size == row["bytes"] and digest(path) == row["sha256"], "Environment bytes changed: " + row["path"])
        if path.suffix.lower() == ".glb":
            require(set(glb_dependencies(path, project)).issubset(paths), "GLB has an unstaged dependency: " + row["path"])
    for path, expected in CODE_INPUTS.items():
        require(digest(project / path) == expected, "Original #72 layout/shader changed: " + path)
    require(sum(row["bytes"] for row in rows) == manifest["totalBytes"], "Environment byte count differs")
    return dict(files=len(rows), bytes=manifest["totalBytes"], sourceBaseCommit=BASE_COMMIT,
                sha256=digest(repo / "arrival-render/environment-manifest.json"))


def verify_cast(project: Path) -> dict:
    provenance = read_json(project / "arrival-source-provenance.json")
    require(provenance["purpose"] == "isolated-unity-film-preview-no-apk" and provenance["original_cast"] == 8,
            "Wrong cast scope")
    league = provenance["league"]
    require(tuple(league["fighters"]) == FIGHTERS and league["fight_clips_imported"] == 0,
            "Cast must contain exactly eight original fighters and no fight clip import")
    require(provenance["trainer"]["sha256"] == TRAINER_SHA, "Wrong original trainer package")
    require(provenance["driver"]["model"] == "Professions/Business_Male_01" and
            provenance["driver"]["commit"] == ROCKET_COMMIT, "Wrong separate driver source")
    root = project / "Assets/ArrivalSource"
    files = provenance["files"]
    for relative, row in files.items():
        path = checked_file(root, relative)
        require(path.stat().st_size == row["bytes"] and digest(path) == row["sha256"], "Cast bytes changed: " + relative)
    actual = {p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file() and p.suffix != ".meta"}
    require(actual == set(files), "Cast receipt has missing/unrecorded files")
    for fighter in FIGHTERS:
        for name in ("fighter.json", "model.bytes", "material.json", "color.png", "normal.png", "metallicSmoothness.png"):
            require(f"League/{fighter}/{name}" in files, "Missing selected original fighter input: " + fighter + "/" + name)
        for motion in MOTIONS:
            require(f"Motion/{fighter}/{motion}.bytes" in files, "Missing prepared motion: " + fighter + "/" + motion)
    require(sum(name.startswith("League/") for name in files) == 8 * 6 and
            sum(name.startswith("Motion/") for name in files) == 8 * 4,
            "Unexpected extra league/gameplay clips in the selected film inputs")
    require({p.name for p in (root / "League").iterdir() if p.is_dir()} == set(FIGHTERS), "Unexpected fighter directory")
    require("Trainer/Model/trener_mimika_v4.fbx" in files and "Driver/Model/Business_Male_01.fbx" in files,
            "Original trainer or separate driver model absent")
    for name, checksum in CAST_SHADERS.items():
        require(digest(checked_file(project, "Assets/ArrivalShaders/" + name)) == checksum, "Original cast shader changed: " + name)
    return dict(fighters=list(FIGHTERS), fighterCount=8, driverCount=1, trainerCount=1,
                files=len(files), fightClipsImported=0, sha256=digest(project / "arrival-source-provenance.json"))


def verify_guids(project: Path) -> int:
    seen = {}
    for meta in sorted((project / "Assets").rglob("*.meta")):
        matches = re.findall(r"(?m)^guid: ([0-9a-f]{32})\s*$", meta.read_text())
        require(len(matches) == 1, "Invalid Unity GUID: " + str(meta))
        guid = matches[0]
        require(guid not in seen, "Duplicate Unity GUID: " + str(meta) + " / " + str(seen.get(guid)))
        seen[guid] = meta
    return len(seen)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=ROOT)
    parser.add_argument("--project", default="unity-camp-arrival-preview")
    parser.add_argument("--workflow", type=Path, default=Path(".github/workflows/postacie-proba.yml"))
    parser.add_argument("--capture-mode", choices=("keyframes", "movie"), default="keyframes")
    parser.add_argument("--source-only", action="store_true")
    args = parser.parse_args()
    repo = args.repo.resolve()
    project = (repo / safe_relative(args.project)).resolve()
    require(project.is_relative_to(repo) and project.name == "unity-camp-arrival-preview", "Wrong isolated film project")
    output = repo / "arrival-render"
    output.mkdir(parents=True, exist_ok=True)
    report = dict(schema=1, status="failed", checkedUtc=datetime.now(timezone.utc).isoformat(),
                  mode="source-only" if args.source_only else "full-static", captureMode=args.capture_mode, playerBuild=False,
                  unityExecuted=False, renderVerified=False, appearanceApproved=False)
    try:
        commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=repo, text=True).strip()
        report["sourceCommit"] = commit
        if os.environ.get("GITHUB_ACTIONS") == "true":
            require(os.environ.get("GITHUB_SHA") == commit, "Checkout differs from workflow SHA")
            require(os.environ.get("GITHUB_REF", "").startswith("refs/heads/preview/oboz-arrival-film-"),
                    "Not the isolated film branch")
        workflow = args.workflow if args.workflow.is_absolute() else repo / args.workflow
        report["workflow"] = verify_workflow(workflow, project.relative_to(repo).as_posix())
        checked_file(repo, "unity-tools/arrival-film/collect_review_frames.py")
        report["capture"] = verify_source(project, args.capture_mode)
        if not args.source_only:
            report["environment"] = verify_environment(repo, project)
            report["cast"] = verify_cast(project)
            report["existingGuids"] = verify_guids(project)
        report["status"] = "source-checks-passed-assets-not-checked" if args.source_only else "static-preflight-passed"
    except (OSError, ValueError, KeyError, TypeError, subprocess.CalledProcessError) as error:
        report["error"] = str(error)
        raise
    finally:
        (output / "preflight.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("ARRIVAL_PREFLIGHT " + report["status"] + " unityExecuted=false renderVerified=false playerBuild=false")


if __name__ == "__main__":
    main()
