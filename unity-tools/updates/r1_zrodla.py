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

# 22.12.2026: #254 zapisał ukończony świat i tekstury serii #240, a #255 eksportuje je bez zapisu Library.
# Poprawka zmienia tylko poniższe pliki. Żaden z nich nie tworzy świata ani nie trafia do gry (nakładka 257
# zmienia wyłącznie wywołanie eksportu w edytorze, po obliczeniu klucza świata), więc eksport
# może wznowić świat z tego jednego przebiegu. Każda inna para commitów wymaga identycznego SHA.
BAZA_RUN = "51016267275"
BAZA_SHA = "c9c48aabe7cfd1d83c0f76b895cb40ec448bfe4e"
PLIKI_POPRAWKI = frozenset((
    WORKFLOW,
    "unity-tools/updates/r1_zrodla.py",
    "unity-tools/updates/unity_cache.py",
    "unity-tools/updates/test_r1_zrodla.py",
    "unity-tools/updates/test_r1_wydanie.py",
    "unity-tools/updates/test_r1_eksport_limit.py",
    "unity-tools/updates/r1-checkpoint-257.patch",
    "unity-tools/claude/test_r1_build_etapy_12_11.py",
))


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


def potwierdz_sha(result, sha, wznow, fetch=api):
    """To samo SHA albo eksport świata #254 po poprawce ograniczonej do PLIKI_POPRAWKI."""
    if result["sha"] == sha:
        return
    if wznow != "eksport" or (result["run_id"], result["sha"]) != (BAZA_RUN, BAZA_SHA):
        raise ValueError("Paczka źródeł R1 pochodzi z innej wersji kodu")
    diff = fetch(f"repos/{REPOSITORY}/compare/{BAZA_SHA}...{sha}")
    files = diff.get("files") or []
    changed = {f.get("filename") for f in files} | {
        f["previous_filename"] for f in files if f.get("previous_filename")}
    if (diff.get("status") != "ahead"
            or (diff.get("merge_base_commit") or {}).get("sha") != BAZA_SHA
            or not changed or not changed <= PLIKI_POPRAWKI):
        raise ValueError("Zmiany od świata #254 wykraczają poza poprawkę eksportu: "
                         + str(sorted(map(str, changed - PLIKI_POPRAWKI))))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--run", required=True)
    parser.add_argument("--wznow", default="")
    parser.add_argument("--srodowisko", action="store_true",
                        help="Zapisz SHA świata do GITHUB_ENV jako R1_SHA_BAZY")
    args = parser.parse_args()
    if (os.environ.get("GITHUB_REPOSITORY") != REPOSITORY
            or os.environ.get("GITHUB_REF_NAME") != BRANCH):
        raise ValueError("Odtwarzanie tej paczki jest przeznaczone wyłącznie dla R1")
    if args.run == os.environ.get("GITHUB_RUN_ID"):
        raise ValueError("Źródła muszą pochodzić z poprzedniego przebiegu")
    result = select(args.run)
    potwierdz_sha(result, os.environ["GITHUB_SHA"], args.wznow)
    if args.srodowisko:
        with Path(os.environ["GITHUB_ENV"]).open("a", encoding="utf-8") as stream:
            stream.write(f"R1_SHA_BAZY={result['sha']}\n")
    output = os.environ.get("GITHUB_OUTPUT")
    if output:
        with Path(output).open("a", encoding="utf-8") as stream:
            for name, value in result.items():
                stream.write(f"{name}={value}\n")
    print("BRAXHORN_R1_ZRODLA " + json.dumps(result, sort_keys=True), flush=True)


if __name__ == "__main__":
    main()
