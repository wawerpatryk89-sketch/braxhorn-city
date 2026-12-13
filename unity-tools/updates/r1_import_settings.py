"""Prepare R1's existing Linear workflow before importing its source assets.

Never invent a PlayerSettings template. When no settings were restored, the same
pinned Unity Editor creates its own defaults in a tiny asset-free project first.
"""
import argparse
import os
from pathlib import Path
import re
import shutil


BOOTSTRAP_SCRIPT = '''using UnityEditor;
using UnityEngine;

public static class BraxR1ImportSettings
{
    public static void Prepare()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
        Debug.Log("BRAXHORN_R1_SETTINGS Unity defaults saved with Linear color space");
    }
}
'''


def linear_text(text):
    """Change only the existing serialized colour-space value; preserve all else."""
    pattern = r"(?m)^(  m_ActiveColorSpace: )[01](\r?)$"
    if len(re.findall(pattern, text)) != 1:
        raise ValueError("Expected exactly one Unity PlayerSettings colour-space field")
    return re.sub(pattern, lambda match: match[1] + "1" + match[2], text)


def apply_linear(path):
    # newline='' preserves the exact line endings in an existing settings file.
    with path.open(encoding="utf-8", newline="") as stream:
        old = stream.read()
    new = linear_text(old)
    if new != old:
        with path.open("w", encoding="utf-8", newline="") as stream:
            stream.write(new)


def prepare(project, bootstrap):
    project, bootstrap = Path(project), Path(bootstrap)
    settings = project / "ProjectSettings/ProjectSettings.asset"
    if settings.is_file():
        apply_linear(settings)
        return False
    # Only these bootstrap files are authored here. PlayerSettings is generated
    # by Unity, preserving that exact Editor version's ordinary new-project defaults.
    (bootstrap / "Assets/Editor").mkdir(parents=True, exist_ok=True)
    (bootstrap / "Packages").mkdir(parents=True, exist_ok=True)
    (bootstrap / "ProjectSettings").mkdir(parents=True, exist_ok=True)
    (bootstrap / "Assets/Editor/BraxR1ImportSettings.cs").write_text(BOOTSTRAP_SCRIPT)
    (bootstrap / "Packages/manifest.json").write_text('{"dependencies": {}}\n')
    shutil.copy2(project / "ProjectSettings/ProjectVersion.txt",
                 bootstrap / "ProjectSettings/ProjectVersion.txt")
    return True


def finish(project, bootstrap):
    project, bootstrap = Path(project), Path(bootstrap)
    settings = project / "ProjectSettings/ProjectSettings.asset"
    if not settings.is_file():
        generated = bootstrap / "ProjectSettings/ProjectSettings.asset"
        with generated.open(encoding="utf-8", newline="") as stream:
            text = stream.read()
        if text != linear_text(text) or "PlayerSettings:" not in text:
            raise ValueError("Bootstrap did not save valid Linear Unity settings")
        settings.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(generated, settings)
    apply_linear(settings)
    print("BRAXHORN_R1_SETTINGS Linear before the main Unity asset import")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("mode", choices=["prepare", "finish"])
    parser.add_argument("--project", default="unity-city")
    parser.add_argument("--bootstrap", default="build/r1-settings-bootstrap")
    args = parser.parse_args()
    if args.mode == "prepare":
        needed = prepare(args.project, args.bootstrap)
        if os.environ.get("GITHUB_OUTPUT"):
            with open(os.environ["GITHUB_OUTPUT"], "a") as stream:
                stream.write("bootstrap=" + str(needed).lower() + "\n")
        print("BRAXHORN_R1_SETTINGS bootstrap=" + str(needed).lower())
    else:
        finish(args.project, args.bootstrap)
