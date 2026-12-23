"""Wspólna reguła: które kolekcje Blendera to postacie z ruchem (obsada lokali, NOVA, Żabka, żużlowcy)."""
import re

WZORY = (
    re.compile(r'^\d\d  /  .+  ·  [A-ZŻŁŚ][^·/]*$'),                    # 01 / Pizzeria • Rynek · Marcel
    re.compile(r'^38B  /  14  ·  Sprzedawca$'),
    re.compile(r'^38B  /  15  ·  NOVA (Kasjer|Kelner|Kucharz)$'),
    re.compile(r'^\d\d  /  .+ • sprzedawca$'),                          # SR7: Mikołaj
    re.compile(r'^\d\d • (BDG Klub Żużlowy|Piorun|Sokół|Tytan) • .+$'),   # czterech żużlowców z motocyklami
)


def postac(nazwa):
    if 'Zieleń' in nazwa:            # „11 / Zieleń z gry · Rynek” to drzewa, nie człowiek
        return False
    return any(w.match(nazwa) for w in WZORY)
