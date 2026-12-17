"""Audited one-time transition of the completed R1 world from run #231.

Run #235 replaced an unavailable ambientCG download with the same 2K Grass004
material already present in the verified CC0 artifact.  That intentionally
changed only the derived Osiedle texture bytes and therefore the exact-input
world key.  The generated scenes remain valid: their paths, GUIDs, dimensions,
generator code and every other source group are unchanged.

This module refuses every archive, source run, source SHA, target key or input
group other than the transition audited after #237.  It only rewrites the key
in the restored completion marker; the normal checkpoint validator then checks
all 184 scenes and 30,463 dependencies on disk.
"""
import json
import re
from pathlib import Path

from world_checkpoint import validate


OLD = "braxhorn-rejon-v1-miasto-android-f665b0a7d92de808188888e25f09e19c6bd260b1"
NEW = "braxhorn-rejon-v1-miasto-android-1221fc709198c903b5b1392be692c38759e51887"
SOURCE_RUN = "49958300342"
SOURCE_SHA = "648ff94083e3681dbe5058288fc60c358e4ed0b2"
ARTIFACT_DIGEST = "sha256:08137228ef5f4d1ceb525496f0a4923a06954cd11a99e6dd2157cb0c026e9f92"
GROUPS = {
    "dane/AI": "1502e1deb15e",
    "dane/CityAudio/Plugins": "8eac7742fa44",
    "dane/CityRebuild/Brand": "2967651c5cc7",
    "dane/CityRebuild/Systems": "b2fdee3679c9",
    "dane/CityRebuild/Waterfront": "0b6db5142c32",
    "dane/Claude/Audio": "de9ba64ab242",
    "dane/Claude/Resources": "9d36dfb922c9",
    "dane/Editor/CityRebuild": "a15537a2da09",
    "dane/Forst/CTI Runtime Components": "9b8fbe729a90",
    "dane/Forst/Conifers [BOTD]": "5d86e4ee3a19",
    "dane/Kickboxing": "3a83438def75",
    "dane/Kickboxing/Models": "28ecfec8d5b2",
    "dane/Kickboxing/Textures": "2a9c2066d599",
    "dane/Nutrition/Models": "a8a580bf16bd",
    "dane/Nutrition/Plugins": "c417188d962b",
    "dane/Nutrition/Textures": "bb2f40d94a00",
    "dane/Packages": "e8cab23892d9",
    "dane/PlayableGenerated": "c7de3c88db91",
    "dane/Plugins/WebGL": "b60862cf464c",
    "dane/ProjectSettings": "fa094ff9fc65",
    "dane/R3DWorks/Free": "16c92387d76f",
    "dane/Source": "d52fb7ff2628",
    "dane/Source/City": "d52204994eaf",
    "dane/Source/CityRebuild": "d8d764b9df78",
    "dane/Source/Claude": "af15fbf48ae7",
    "dane/Source/HarborBeach": "e8813cdb2d27",
    "dane/Source/Premium": "ed7e34abca23",
    "dane/Source/Prywatne": "8f97cbf7b06f",
    "dane/Source/Rocketbox": "fcfdd69fc0ee",
    "dane/Source/_tekstury_glb": "600cd633d712",
    "dane/StreamingAssets/NOVA": "dc7784e56492",
    "dane/StreamingAssets/R1": "36b1911c3750",
    "dane/UnityDistricts": "9986be8f278c",
    "kod-edytora": "664edc063aff",
    "kod-gry": "67fb66f8b3aa",
    "meta": "f742749a492a",
}
SUBGROUPS = {
    "dane/Source/Claude/Auta": "b22147c576c2",
    "dane/Source/Claude/Brax": "475ab0346c40",
    "dane/Source/Claude/Bydgoszcz": "3ceca2b718a7",
    "dane/Source/Claude/Library": "894fff8d04ea",
    "dane/Source/Claude/Ludzie": "64ff97301d32",
    "dane/Source/Claude/Metro": "40232f688df1",
    "dane/Source/Claude/Miasto": "b4fd80a69762",
    "dane/Source/Claude/Nova": "e4cf280e1bef",
    "dane/Source/Claude/Osiedle": "1c525b4d85ee",
    "dane/Source/Claude/PolyHaven": "10e648cec717",
    "dane/Source/Claude/Wnetrza": "ddd908aa15ca",
    "dane/Source/Claude/Wyspa": "260ae46f0483",
    "dane/Source/Claude/Zuzel": "34c98f0a9ea8",
}


def _differences(actual, expected):
    return sorted(name for name in actual.keys() | expected.keys()
                  if actual.get(name) != expected.get(name))


def migrate(project, key, log, source_run, source_sha, artifact_digest):
    if (key != NEW or source_run != SOURCE_RUN or source_sha != SOURCE_SHA
            or artifact_digest != ARTIFACT_DIGEST):
        raise ValueError("To nie jest audytowane przekazanie świata z #231")

    groups = dict(re.findall(
        r"^BRAXHORN_KLUCZ grupa=(.+) plikow=\d+ MB=[\d.]+ sha=([0-9a-f]{12})$",
        log, re.M))
    subgroups = dict(re.findall(
        r"^BRAXHORN_KLUCZ podgrupa=(.+) sha=([0-9a-f]{12})$", log, re.M))
    if groups != GROUPS:
        raise ValueError("Niezgodne grupy wejść R1: " + str(_differences(groups, GROUPS)))
    if subgroups != SUBGROUPS:
        raise ValueError("Niezgodne podgrupy wejść R1: " + str(_differences(subgroups, SUBGROUPS)))
    if "BRAXHORN_KLUCZ rejon=miasto platforma=android klucz=" + NEW not in log:
        raise ValueError("Log nie potwierdza docelowego klucza świata R1")

    project = Path(project).resolve()
    scenes, dependencies = validate(project, "miasto", OLD)
    if (scenes, dependencies) != (184, 30463):
        raise ValueError(f"Inny ukończony świat niż #231: {scenes}/{dependencies}")

    marker = project / "Assets/PlayableGenerated/pamiec-rejonu.json"
    original = marker.read_bytes()
    state = json.loads(original)
    if state.get("klucz") != OLD or state.get("rejon") != "miasto" or state.get("platforma") != "Android":
        raise ValueError("Marker nie pochodzi z ukończonego świata #231")
    state["klucz"] = NEW
    temporary = marker.with_suffix(".tmp")
    temporary.write_text(json.dumps(state, ensure_ascii=False), encoding="utf-8")
    temporary.replace(marker)
    try:
        validate(project, "miasto", NEW)
    except Exception:
        marker.write_bytes(original)
        raise
    print("BRAX_R1_WORLD_231 migrated=true scenes=184 dependencies=30463 old=" + OLD + " new=" + NEW)


if __name__ == "__main__":
    import sys
    migrate(Path("unity-city"), sys.argv[1], Path(sys.argv[2]).read_text(),
            sys.argv[3], sys.argv[4], sys.argv[5])
