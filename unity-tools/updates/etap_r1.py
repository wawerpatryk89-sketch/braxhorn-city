"""Sprawdza, że świeża maszyna wznawia ten sam świat i wykonuje nową pracę."""
import argparse
import json
from pathlib import Path
import re

from postep_miasta import STAN, sprawdz as sprawdz_postep
from world_checkpoint import validate as sprawdz_swiat


def numer(etap):
    if not re.fullmatch(r"[1-9]\d*:[1-9]\d*", etap):
        raise ValueError("Nieprawidłowy numer zapisu i liczba kroków: " + etap)
    return tuple(map(int, etap.split(":")))


def wznow(projekt, klucz, wymagany, swiat, library=False):
    if wymagany == "eksport":
        if not swiat or not library:
            raise ValueError("Eksport R1 wymaga świata i Library po obróbce tekstur")
        sprawdz_swiat(projekt, "miasto", klucz)
        for rel in ("Library/BraxR1TexturesReady.txt", "Assets/PlayableGenerated/r1-tekstury.txt"):
            p = Path(projekt) / rel
            if not p.is_file() or p.read_text(encoding="utf-8-sig").strip() != klucz:
                raise ValueError("Brak potwierdzenia tekstur bieżącego wydania: " + rel)
        return
    if wymagany == "swiat" or swiat:
        sprawdz_swiat(projekt, "miasto", klucz)
        return
    if wymagany == "import":
        if not library:
            raise ValueError("Brak zweryfikowanej Library z zakończonego etapu importu R1")
        marker = Path(projekt) / "Library/BraxR1ImportReady.txt"
        if not marker.is_file() or marker.read_text().strip() != klucz:
            raise ValueError("Przywrócona Library nie potwierdza ukończenia importu bieżących źródeł R1")
        return
    if wymagany:
        zapis, kroki = sprawdz_postep(projekt, klucz)
        min_zapis, min_kroki = numer(wymagany)
        if zapis < min_zapis or kroki < min_kroki:
            raise ValueError("Przywrócono starszy zapis niż wymagany przez poprzednią maszynę")


SZYBY = "R1: po kontroli wnętrz, dróg, drzew i szyb"
OPRAWY = "R1: po oprawach, przed siatkami"
CZESC = "R1: materiały opraw do renderera "


def profil(projekt, klucz, wymagany, swiat):
    """Null graphics tylko w fazie danych. Bez zmian importu, generowania i eksportu Android."""
    if swiat or wymagany in ("", "import", "swiat", "eksport"):
        return ""
    zapis, kroki = sprawdz_postep(projekt, klucz)
    if (zapis, kroki) != numer(wymagany):
        raise ValueError("Inna migawka niż zlecona do wznowienia R1")
    stan = json.loads((Path(projekt) / STAN).read_text(encoding="utf-8-sig"))
    lista = stan["kroki"]
    if len(set(lista)) != len(lista):
        raise ValueError("Powtórzony krok R1")
    if SZYBY not in lista:
        return ""
    if stan.get("ostatniKrok") != lista[-1]:
        raise ValueError("Niezgodny ostatni krok R1")
    fragmenty = [k for k in lista if k.startswith(CZESC)]
    if stan.get("czescOpraw"):
        czesc = json.loads(stan["czescOpraw"])
        od = czesc["od"]
        if (OPRAWY in lista or not isinstance(od, int) or od <= 0 or od % 128
                or lista[-1] != CZESC + str(od) or not czesc.get("plan")
                or len(czesc["zrodla"]) != len(czesc["cele"])
                or len(set(czesc["zrodla"])) != len(czesc["zrodla"])):
            raise ValueError("Niespójna część materiałów R1")
    elif fragmenty and OPRAWY not in lista:
        raise ValueError("Brak stanu podziału opraw")
    return "-nographics"


def nastepny(projekt, klucz, start, wyslany, plik):
    zapis, kroki = sprawdz_postep(projekt, klucz)
    if zapis != int(wyslany) or zapis != int(plik.read_text().strip()):
        raise ValueError("Numer opublikowanego zapisu nie odpowiada zakończonemu etapowi")
    if start in ("swiat", "eksport") or (start and start != "import" and (zapis <= numer(start)[0] or kroki <= numer(start)[1])):
        raise ValueError("Etap nie ukończył żadnego nowego kroku")
    return f"{zapis}:{kroki}"


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("tryb", choices=["wznow", "nastepny"])
    parser.add_argument("--klucz", required=True)
    parser.add_argument("--start", default="")
    parser.add_argument("--swiat", default="")
    parser.add_argument("--wyslany", default="")
    parser.add_argument("--library", default="false")
    parser.add_argument("--profil", type=Path)
    args = parser.parse_args()
    projekt = Path("unity-city").resolve()
    if args.tryb == "wznow":
        wznow(projekt, args.klucz, args.start, args.swiat == "true", args.library == "true")
        if args.profil:
            opcja = profil(projekt, args.klucz, args.start, args.swiat == "true")
            with args.profil.open("a", encoding="utf-8") as out:
                print("editor=" + opcja, file=out)
            print("BRAX_R1_RESUME editor=" + (opcja or "standard"))
    else:
        print("nastepny=" + nastepny(projekt, args.klucz, args.start, args.wyslany,
                                    Path("build/Android/numer-postepu.txt")))
