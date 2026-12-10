"""MIASTO MISTRZÓW - the quad track's commentator (10.12.2026 04:53 owner: "Tak samo możesz jakieś głośniki dać też na kładach,
żeby jakiś komentator był, czy coś"). There are no recordings of a voice in the repository: his lines are spoken by a speech
synthesiser - Piper (MIT) with the Polish voice pl_PL-mc_speech-medium (its dataset CC0: the MC Speech dataset, kaggle.com/datasets/czyzi0/the-mc-speech-dataset; the owner 05:07 chose this voice, "ta dwójka jest spoko, może wejść na kłady") -
then made to sound like a track's PA (a band 160 Hz - 7 kHz, a little compression, a short echo of the stands) and written
as mono Ogg Vorbis to unity-city/Assets/Source/Mistrzowie/Audio/Komentator/<event>_<n>.ogg. The game picks one of an
event's lines at random (BraxKomentatorToru). A synthesised voice, not a live commentator: the owner can send real
recordings under the same names. Never starts Unity or a build.

    python3 komentator_01.py VOICE.onnx OUT_DIR [--piper PATH]
"""
import subprocess
import sys
from pathlib import Path

# event -> his lines ("Brakshorn": how the synthesiser says BRAXHORN)
LINIE = {
    "powitanie": ["Witamy na torze Brakshorn Kład Kross! Przejedź linię mety, a zegar ruszy!",
                  "Zawodnik na torze! Linia mety przed tobą, pokaż, co potrafisz!"],
    "start": ["Zegar ruszył! Gaz do dechy!", "Start! Czas leci, jedziemy!"],
    "okrazenie": ["Okrążenie zaliczone! Jedziemy dalej!", "Kolejne kółko za nami, dobry czas!",
                  "Meta przejechana! Spróbuj jeszcze szybciej!"],
    "rekord": ["Nowy rekord toru! Fenomenalny przejazd!", "Rekord! Takiego czasu tu jeszcze nie było!"],
    "top10": ["I jest w pierwszej dziesiątce! Brawo!"],
    "podprad": ["Uwaga! Jazda pod prąd! Zawracaj!", "Zły kierunek! Zawróć na trasę!"],
    "powrot": ["Wraca na tor! Walka trwa dalej!"],
    "doping": ["Co za tempo na prostej!", "Piękna jazda! Trzyma linię jak zawodowiec!", "Gaz do dechy, kibice szaleją!",
               "Uwaga na zakręt, hamuj z głową!", "Ależ on leci! Pełna kontrola nad maszyną!",
               "Kurz za nim, a on już przy następnej hopie!"],
    "zapowiedz": ["Zapraszamy na tor Brakshorn Kład Kross! Kłady czekają w padoku.",
                  "Chcesz się ścigać? Wsiadaj na kłada i stań przy bramce startowej!",
                  "Rekord toru czeka na pobicie! Kto się odważy?"],
    "wyscig_odliczanie": ["Trzy! Dwa! Jeden! Start!"],
    "wyscig_start": ["Bramki w dół! Wyścig wystartował!"],
    "wyscig_prowadzi": ["Prowadzi! Rywale tylko patrzą na jego plecy!", "Na pierwszym miejscu! Utrzymaj to!"],
    "wyscig_goni": ["Atakuje! Rywal jest tuż przed nim!", "Goni stawkę, jeszcze wszystko możliwe!"],
    "wyscig_okrazenie": ["Kolejne okrążenie wyścigu!"],
    "wyscig_ostatnie": ["Ostatnie okrążenie! Teraz albo nigdy!"],
    "wyscig_wygrana": ["Zwycięstwo! Pierwszy na mecie! Co za wyścig!", "Wygrywa! Mistrz toru Brakshorn!"],
    "wyscig_podium": ["Na podium! Świetny wyścig!"],
    "wyscig_przegrana": ["Meta! Tym razem bez podium, ale walka była piękna!"],
    "wyscig_przerwany": ["Wyścig przerwany!"],
}
# the countdown must fit the race's 3.6 s from the gate to the bars' drop (BraxChampionsWyscig.Puszczaj)
NAJDLUZEJ = {"wyscig_odliczanie": 3.4}
PA = "highpass=f=160,lowpass=f=7000,acompressor=threshold=0.25:ratio=3:attack=5:release=120,aecho=0.8:0.5:70:0.18,volume=1.6"


def dlugosc(p):
    w = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "default=nw=1:nk=1", str(p)],
                       capture_output=True, text=True, check=True)
    return float(w.stdout.strip())


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    glos, out = Path(argv[0]), Path(argv[1]); out.mkdir(parents=True, exist_ok=True)
    piper = argv[argv.index("--piper") + 1] if "--piper" in argv else "piper"
    for zd, linie in LINIE.items():
        for i, tekst in enumerate(linie, 1):
            wav = out / ("_%s_%d.wav" % (zd, i)); ogg = out / ("%s_%d.ogg" % (zd, i))
            subprocess.run([piper, "-m", str(glos), "-f", str(wav), "--length-scale", "0.88"], input=tekst, text=True,
                           check=True, capture_output=True)
            filtr = PA
            if zd in NAJDLUZEJ and dlugosc(wav) > NAJDLUZEJ[zd]:
                filtr = "atempo=%.3f," % min(2.0, dlugosc(wav) / NAJDLUZEJ[zd]) + PA
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(wav), "-af", filtr, "-ac", "1", "-ar", "22050",
                            "-c:a", "libvorbis", "-q:a", "4", str(ogg)], check=True)
            wav.unlink()
            print("KOMENTATOR", ogg.name, "%.2f s" % dlugosc(ogg), tekst, flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
