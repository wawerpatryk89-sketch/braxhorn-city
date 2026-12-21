"""Select the immutable source artifacts used by the preceding R1 stage.

#204 imported a warm CC0 cache; #205 rebuilt it after a cache miss. The two
source sets had different world keys. A continuation must carry the original
artifacts forward, without fetching or generating them again. The existing
world/import-key check still decides whether the restored Unity state matches.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess


REPOSITORY = "wawerpatryk89-sketch/braxhorn-city"
BRANCH = "claude/miasto-opus-20261031"
WORKFLOW = ".github/workflows/claude-region-build.yml"
SOURCES = {"imports": "unity6-original-imports-", "cc0": "claude-cc0-"}


def api(path):
    return json.loads(subprocess.run(
        ["gh", "api", "--method", "GET", path],
        check=True, capture_output=True, text=True).stdout)


def select(run_id, fetch=api):
    run_id = str(run_id)
    if not re.fullmatch(r"[1-9][0-9]*", run_id):
        raise ValueError("Nieprawidłowy numer przebiegu ze źródłami R1")
    base = f"repos/{REPOSITORY}/actions/runs/{run_id}"
    run = fetch(base)
    sha = run.get("head_sha", "")
    if (run.get("id") != int(run_id)
            or run.get("head_branch") != BRANCH
            or run.get("path") != WORKFLOW
            or run.get("event") != "workflow_dispatch"
            or run.get("head_repository", {}).get("full_name") != REPOSITORY
            or not re.fullmatch(r"[0-9a-f]{40}", sha)):
        raise ValueError("Paczka nie pochodzi z właściwego przebiegu Miasta R1")

    # The predecessor may still be finishing its continuation job. Its two
    # source jobs, rather than the entire run, must already have succeeded.
    jobs = fetch(base + "/jobs?filter=latest&per_page=100").get("jobs", [])
    for name in ("source-imports", "cc0-assets"):
        matches = [job for job in jobs if job.get("name") == name]
        if (len(matches) != 1 or matches[0].get("status") != "completed"
                or matches[0].get("conclusion") != "success"):
            raise ValueError("Brak ukończonego przygotowania źródeł: " + name)

    artifacts = fetch(base + "/artifacts?per_page=100").get("artifacts", [])
    result = {"run_id": run_id, "sha": sha}
    for kind, prefix in SOURCES.items():
        matches = [item for item in artifacts if item.get("name") == prefix + sha]
        if len(matches) != 1:
            raise ValueError("Brak jednoznacznej paczki źródeł: " + kind)
        item = matches[0]
        if (item.get("expired") is not False
                or not isinstance(item.get("id"), int) or item["id"] <= 0
                or not isinstance(item.get("size_in_bytes"), int) or item["size_in_bytes"] <= 0
                or not re.fullmatch(r"sha256:[0-9a-f]{64}", item.get("digest", ""))):
            raise ValueError("Paczka źródeł wygasła lub nie ma poprawnej tożsamości: " + kind)
        origin = item.get("workflow_run") or {}
        if origin and (origin.get("id") != int(run_id) or origin.get("head_sha") != sha):
            raise ValueError("Paczka wskazuje inny przebieg lub commit: " + kind)
        result[kind + "_name"] = item["name"]
        result[kind + "_id"] = str(item["id"])
        result[kind + "_digest"] = item["digest"]
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--run", required=True)
    args = parser.parse_args()
    if (os.environ.get("GITHUB_REPOSITORY") != REPOSITORY
            or os.environ.get("GITHUB_REF_NAME") != BRANCH):
        raise ValueError("Odtwarzanie tej paczki jest przeznaczone wyłącznie dla R1")
    if args.run == os.environ.get("GITHUB_RUN_ID"):
        raise ValueError("Źródła muszą pochodzić z poprzedniego przebiegu")
    result = select(args.run)
    if result["sha"] != os.environ["GITHUB_SHA"]:
        raise ValueError("Paczka źródeł R1 pochodzi z innej wersji kodu")
    output = os.environ.get("GITHUB_OUTPUT")
    if output:
        with Path(output).open("a", encoding="utf-8") as stream:
            for name, value in result.items():
                stream.write(f"{name}={value}\n")
    print("BRAXHORN_R1_ZRODLA " + json.dumps(result, sort_keys=True), flush=True)


if __name__ == "__main__":
    main()
