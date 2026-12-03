#!/usr/bin/env python3
"""Fail closed before any APK: verify the six real calibration reports, not the old 5-strike file."""
import json
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
# Explicit selection from the measured, original BRAX v271 clips.
SPEC = (
    ("RG_lewy", "LIGHT_PUNCH", "LeftHand", "LEWY PROSTY", 27, 33),
    ("RG_prawy", "DOUBLE_PUNCH", "RightHand", "PRAWY PROSTY", 13, 30),
    ("RD_hak", "HOOK", "LeftHand", "LEWY HAK", 61, 66),
    ("RD_podbrodkowy", "UPPERCUT", "LeftHand", "LEWY PODBRÓDKOWY", 41, 53),
    ("NG", "HEAVY_KICK", "RightFoot", "PRAWY HIGH KICK", 39, 47),
    ("ND", "LIGHT_KICK", "RightFoot", "PRAWY LOW KICK", 36, 42),
)
IDS = tuple(s[0] for s in SPEC)
def validate(doc):
    assert doc.get("schema_version") == 2, "Brak nowej kalibracji sześciu ciosów"
    assert tuple(x["cios"] for x in doc["ciosy"]) == IDS, "Niekompletny zestaw"
    assert doc["typ"] == {k:i for i,k in enumerate(IDS)}
    for i,c in enumerate(doc["ciosy"]):
        key, action, bone, label, _, _ = SPEC[i]
        side = "Left" if bone.startswith("Left") else "Right"
        other = "Right" if side == "Left" else "Left"
        assert c["akcja"] == action and c["kosc"] == bone and c["opis"] == label, key
        assert c["tarcze"][other]["rola"] == "cel" and c["tarcze"][side]["rola"] == "garda", c["cios"]
        height = c["kontakt"][1]
        assert (height >= 1.05 if i in (0,1,4) else .50 <= height <= 1.10 if i in (2,3) else height < .75), key+" wysokość"
        b=c["bez_przenikania"]
        for k in ("w_poduszce_przed_trafieniem_cm","konczyna_w_ciele_nyxy_cm","cialo_nyxy_w_tarczy_cm","tarcza_w_tarczy_cm"):
            assert b[k]<.5, (c["cios"],k,b[k])
        assert c["szczelina_w_klatce_trafienia_cm"]<1.5, c["cios"]
        for side,t in c["tarcze"].items():
            n=t["naturalnosc"]
            assert n["blad_cm"]<1.5 and n["w_ciele_cm"]<4 and abs(n["skret_ramienia"])<55 and abs(n["skret_nadgarstka"])<125 and .5<n["wyprost"]<.98, (c["cios"],side,n)
    return True
if __name__=="__main__":
    folder=ROOT/"unity-tools/oboz/tarcze"
    d=json.loads((folder/"tarcze_liczby.json").read_text(encoding="utf-8"))
    validate(d)
    s=(ROOT/"unity-city/Assets/Oboz/BraxObozTarczeDane.cs").read_text(encoding="utf-8")
    for i,c in enumerate(d["ciosy"]):
        prefix = f'id = "{c["cios"]}", napis = "{c["opis"]}", typ = {i}, akcja = "{c["akcja"]}", kosc = "{c["kosc"]}"'
        assert prefix in s, c["cios"]
    print("PASS: 6 rzeczywistych kalibracji tarcz; Unity/telefon nadal wymagają odbioru.")
