"""One-time transition from #223 to native R1 gym fixtures after #225.

Verify the original archive, its own key, the step boundary, and every
unaffected input group reported by #223 and #224. Only rewrite the runner's
local state. All subsequent saves use the new, normally computed world key.
"""
import json
import re
from pathlib import Path

from etap_r1 import SZYBY, profil
from postep_miasta import STAN, sprawdz
from unity_cache import digest

OLD = "braxhorn-rejon-v1-miasto-android-ea624afa254dba4b920cc008c245679139335afd"
COMMIT = "9d9b45d4afb9afbf93fc517e2054b42fb6b2d7e4"
ARCHIVE = "74fe8daef4cbaafe11b7a7dedda1dff7673a3204c637e5235d3fed3ff860c243"
# SHA-256 prefixes printed by rejon_buildu.py for the two matching runs.
# Model derivatives, asset-provenance and related .meta files change.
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
    "dane/Source/Claude": "95d7c8ee01ce",
    "dane/Source/HarborBeach": "e8813cdb2d27",
    "dane/Source/Premium": "ed7e34abca23",
    "dane/Source/Prywatne": "8f97cbf7b06f",
    "dane/Source/Rocketbox": "fcfdd69fc0ee",
    "dane/Source/_tekstury_glb": "600cd633d712",
    "dane/StreamingAssets/NOVA": "dc7784e56492",
    "dane/StreamingAssets/R1": "36b1911c3750",
    "dane/UnityDistricts": "9986be8f278c",
    "kod-edytora": "664edc063aff",
    "kod-gry": "67fb66f8b3aa"
}


def migrate(project, key, archive, log):
    if not re.fullmatch(r"braxhorn-rejon-v1-miasto-android-[a-f0-9]{40}", key) or key == OLD:
        raise ValueError("Niepoprawny docelowy klucz R1")
    if digest(archive) != ARCHIVE:
        raise ValueError("Nie jest to oryginalna migawka #223")
    groups = dict(re.findall(r"^BRAXHORN_KLUCZ grupa=(.+) plikow=\d+ MB=[\d.]+ sha=([0-9a-f]{12})$", log, re.M))
    for name in ("dane/Kickboxing", "dane/Kickboxing/Models", "meta"):
        groups.pop(name, None)
    if groups != GROUPS or "BRAXHORN_KLUCZ rejon=miasto platforma=android klucz=" + key not in log:
        raise ValueError("Niezgodne źródła R1: " + str(sorted(n for n in groups.keys() | GROUPS.keys()
                                                       if groups.get(n) != GROUPS.get(n))))
    if sprawdz(project, OLD) != (13, 48) or profil(project, OLD, "13:48", False) != "-nographics":
        raise ValueError("Oczekiwano zapisu 13 po szybach")
    path = project / STAN
    state = json.loads(path.read_text(encoding="utf-8-sig"))
    if (state.get("commit") != COMMIT or state["ostatniKrok"] != SZYBY or state.get("czescOpraw")
            or state["scena"] != "Assets/PlayableGenerated/Postep/z013/BraxhornCity_postep.unity"):
        raise ValueError("Inny stan sceny niż #223")
    state["klucz"] = key
    tmp = path.with_suffix(".tmp")
    tmp.write_text(json.dumps(state, ensure_ascii=False), encoding="utf-8")
    tmp.replace(path)
    sprawdz(project, key)
    print("BRAX_R1_CERAMIKA #223 13:48 SHA-256 OK, zgodne grupy:", len(groups), "nowy klucz:", key)


if __name__ == "__main__":
    import sys
    migrate(Path("unity-city"), sys.argv[1], Path(sys.argv[2]), Path(sys.argv[3]).read_text())
