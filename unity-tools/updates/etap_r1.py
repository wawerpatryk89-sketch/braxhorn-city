"""Sprawdza, że świeża maszyna wznawia ten sam świat i wykonuje nową pracę."""
import argparse
from pathlib import Path
import re

from postep_miasta import sprawdz as sprawdz_postep
from world_checkpoint import validate as sprawdz_swiat


def numer(etap):
    if not re.fullmatch(r"[1-9]\d*:[1-9]\d*", etap):
        raise ValueError("Nieprawidłowy numer zapisu i liczba kroków: " + etap)
    return tuple(map(int, etap.split(":")))


def wznow(projekt, klucz, wymagany, swiat, library=False):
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


def nastepny(projekt, klucz, start, wyslany, plik):
    zapis, kroki = sprawdz_postep(projekt, klucz)
    if zapis != int(wyslany) or zapis != int(plik.read_text().strip()):
        raise ValueError("Numer opublikowanego zapisu nie odpowiada zakończonemu etapowi")
    if start == "swiat" or (start and start != "import" and (zapis <= numer(start)[0] or kroki <= numer(start)[1])):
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
    args = parser.parse_args()
    projekt = Path("unity-city").resolve()
    if args.tryb == "wznow":
        wznow(projekt, args.klucz, args.start, args.swiat == "true", args.library == "true")
    else:
        print("nastepny=" + nastepny(projekt, args.klucz, args.start, args.wyslany,
                                    Path("build/Android/numer-postepu.txt")))
