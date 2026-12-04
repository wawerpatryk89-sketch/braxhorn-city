#!/usr/bin/env python3
"""APK preflight: original requested clip candidates exist in restored fighter package.
This checks availability only, never certifies animation semantics or gameplay."""
import json
import re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
def main():
    source=(ROOT/"unity-city/Assets/Oboz/BraxObozTarcze.cs").read_text(encoding="utf-8")
    spec=source.split("static readonly string[][] ClipCandidates = {",1)[1].split("};",1)[0]
    slots=[re.findall(r'"([^"]+)"',row) for row in re.findall(r'new\[\]\{([^}]+)\}',spec)]
    if len(slots)!=6:
        raise SystemExit("BŁĄD: oczekiwano 6 osobnych slotów tarcz")
    base=ROOT/"unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/BRAX"
    doc=json.loads((base/"fighter.json").read_text(encoding="utf-8"))
    ids={a["id"] for a in doc["actions"] if (base/a["file"]).is_file()}
    labels=("lewy prosty","prawy prosty","lewy hak","lewy podbródkowy","prawy high-kick","prawy low-kick")
    missing=[]
    for label,choices in zip(labels,slots):
        present=[x for x in choices if x in ids]
        print(label+": "+(", ".join(present) if present else "BRAK KLIPU"))
        if not present:missing.append(label)
    if missing:
        raise SystemExit("APK zablokowane: brak kandydatów oryginalnych klipów: "+", ".join(missing))
    print("Kandydaci klipów są obecni. Wymagana kalibracja i odbiór ruchu w Unity.")
if __name__=="__main__":main()
