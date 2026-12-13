"""Dotychczasowy importer Osiedla, ograniczony do trzech postaci."""
import shutil
import sys
from pathlib import Path


POSTACIE = ("Police_Male_01", "Police_Male_04", "Medical_Male_01")
KLIPY = "m_idle_neutral_01 m_idle_look_around_01 m_sit_table_breathe_01 m_idle_neutral_02"


def main():
    sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "claude"))
    import fetch_rocketbox as rb

    rb.POSTACIE = {"Professions/" + p: rb.POSTACIE["Professions/" + p] for p in POSTACIE}
    rb.ANIMACJE = {"static": KLIPY}
    cel = rb.DST
    rb.DST = cel.parent / "RocketboxPatrol.tmp~"
    rb.TMP = rb.TMP.with_name("rocketbox-patrol")
    rb.WERSJA = 93501
    if rb.main():
        raise RuntimeError("Nie pobrano postaci patrolu")
    wymagane = ["LICENSE.md", "CREDITS.md"]
    for key, maps in rb.POSTACIE.items():
        model = key.split("/")[-1]
        wymagane.append(f"Avatars/{model}/{model}.fbx")
        wymagane.extend(f"Avatars/{model}/Textures/{Path(f).stem}.png" for f in maps)
    wymagane.extend(f"Animations/{k}.fbx" for k in KLIPY.split())
    for f in wymagane:
        sc = rb.DST / f
        if not sc.is_file() or sc.stat().st_size < 100:
            raise RuntimeError("Niepełna paczka służb " + f)
    shutil.copytree(rb.DST, cel, dirs_exist_ok=True, ignore=shutil.ignore_patterns("manifest.json"))
    tekst = cel.parents[1] / "StreamingAssets/Mistrzowie/Rocketbox"
    tekst.mkdir(parents=True, exist_ok=True)
    for f in ["LICENSE.md", "CREDITS.md"]:
        shutil.copy2(rb.DST / f, tekst / f)
    shutil.rmtree(rb.DST)
    print("SŁUŻBY 3 modele, 4 klipy, komplet tekstur i autorzy")


if __name__ == "__main__":
    main()
