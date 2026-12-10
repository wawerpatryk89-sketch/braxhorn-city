"""BRAXHORN - the game's data beside the APK, the delivery's side (one mechanism for every region; owner 10.12.2026 17:16
"będziemy jeszcze więksi ważyć ... a na jakości nie tracimy", 17:19 "Jeżeli tak jest ok to tak").
The build (BraxContentDaneBuild) writes into <project>/BraxContentBuild/dane: the data files braxhorn-<zone>-dane-*.zip
(under 1.9 GB each, plain ZIPs) and spis.json (the list the APK carries: each data file's size and SHA-256, each bundle's
size, SHA-256 and data file).

    dane_poza_apk.py sprawdz <dir>    every data file against the list (size, SHA-256, exactly its bundles) - exit 1 if not
    dane_poza_apk.py opis <dir>       the release's notes: what to download and how the game takes it (Polish)

Never starts Unity, a build or a workflow."""
import hashlib
import json
import sys
import zipfile
from pathlib import Path

LIMIT = 2 * 1024 ** 3            # a release asset on GitHub: under 2 GiB


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for blok in iter(lambda: f.read(1 << 20), b""):
            h.update(blok)
    return h.hexdigest()


def wczytaj(katalog):
    spis = json.loads((Path(katalog) / "spis.json").read_text(encoding="utf-8"))
    if spis.get("format") != 1 or not spis.get("parts") or not spis.get("files"):
        raise SystemExit("DANE_POZA_APK spis.json: brak części albo plików")
    return spis


def sprawdz(katalog):
    katalog = Path(katalog); spis = wczytaj(katalog); bledy = []
    for i, c in enumerate(spis["parts"], 1):
        p = katalog / c["name"]
        if not p.is_file():
            bledy.append("brak pliku danych " + c["name"]); continue
        if p.stat().st_size != c["bytes"] or sha256(p) != c["sha256"]:
            bledy.append("rozmiar albo SHA-256 inne niż w spisie: " + c["name"])
        if p.stat().st_size >= LIMIT:
            bledy.append("plik danych nie zmieści się w wydaniu (2 GiB): " + c["name"])
        oczekiwane = {f["name"]: f["bytes"] for f in spis["files"] if f["part"] == i}
        try:
            with zipfile.ZipFile(p) as z:
                wsrodku = {e.filename: e.file_size for e in z.infolist()}
        except zipfile.BadZipFile:
            wsrodku = None
        if wsrodku != oczekiwane:
            bledy.append("zawartość inna niż w spisie: " + c["name"])
    obce = sorted(x.name for x in katalog.glob("*.zip") if x.name not in {c["name"] for c in spis["parts"]})
    if obce:
        bledy.append("pliki danych spoza spisu: " + ", ".join(obce))
    if len({f["name"] for f in spis["files"]}) != len(spis["files"]):
        bledy.append("powtórzona paczka w spisie")
    if bledy:
        for b in bledy:
            print("DANE_POZA_APK BŁĄD " + b)
        return 1
    print("DANE_POZA_APK OK base=%s plików danych=%d paczek=%d bajtów=%d" % (
        spis["baseId"], len(spis["parts"]), len(spis["files"]), sum(c["bytes"] for c in spis["parts"])))
    return 0


def opis(katalog):
    spis = wczytaj(katalog); n = len(spis["parts"])
    w = ["Dane gry do APK z tego samego przebiegu (baza %s)." % spis["baseId"], "",
         "Pobierz wszystkie pliki danych (%d) na telefon razem z APK:" % n]
    for c in spis["parts"]:
        w.append("- %s — %.2f GB — SHA-256 %s" % (c["name"], c["bytes"] / 1e9, c["sha256"]))
    w += ["", "Po zainstalowaniu APK uruchom grę. Pokaże ekran DANE GRY: wybierz po kolei każdy plik danych.",
          "Gra kopiuje plik, sprawdza go i rozpakowuje; potrzebne jest wolne miejsce na dwa takie pliki naraz.",
          "Po wczytaniu wszystkich plików gra startuje sama. Pliki danych można potem usunąć z pobranych.",
          "", "Test na urządzeniu: jeszcze niepotwierdzony."]
    return "\n".join(w)


if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in ("sprawdz", "opis"):
        raise SystemExit(__doc__)
    if sys.argv[1] == "sprawdz":
        raise SystemExit(sprawdz(sys.argv[2]))
    print(opis(sys.argv[2]))
