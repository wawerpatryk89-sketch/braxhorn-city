#!/usr/bin/env python3
"""Zapis postępu generowania miasta (BraxPostep) poza maszyną CI i jego odczyt w następnym przebiegu.

Właściciel 10.12.2026: „przed każdym padnięciem ma robić zapis… żeby kontynuować”. Unity po każdym zapisie postępu robi
migawkę build/postep/z<N> (twarde dowiązania) i znacznik z<N>.gotowe. Ten skrypt:
  sprawdz  — czy w projekcie jest kompletny zapis postępu dla klucza (po przywróceniu, przed Unity),
  wyslij   — pakuje migawkę (android_build_cache.pack --world-only), szyfruje (openssl, hasło w KLUCZ), tnie na części
             i wysyła do ukrytego (draft) wydania gałęzi; indeks w opisie wydania (bieżący + poprzedni zapis),
  pobierz  — pobiera i sprawdza zapis z tym samym kluczem świata (bieżący albo poprzedni),
  pilnuj   — wysyłacz w tle w czasie kroku Unity: wysyła każdą nową migawkę od razu (zapis przetrwa wyłączenie maszyny CI).
To magazyn CI (zaszyfrowany), nie pliki gry do pobrania.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import sys
import tempfile
import time

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "claude"))
from unity_cache import digest, output  # noqa: E402

SCOPE = "6000.0.58f2-Android-miasto-postep"
STAN = "Assets/PlayableGenerated/Postep/postep.json"
KATALOG = "Assets/PlayableGenerated/Postep/"
PART_BYTES = 1536 * 1024 * 1024
PART_NAME = re.compile(r"postep-[0-9]+-[0-9]+-[0-9a-f]{12}-[0-9]{4}\.enc\Z")
KLUCZ_SWIATA = re.compile(r"[A-Za-z0-9._-]{11,200}\Z")


def log(*a):
    print(*a, flush=True)


def gh(*args):
    return subprocess.run(["gh", *args], check=True, text=True, capture_output=True).stdout


def tag_wydania(ref):
    return "unity-ci-postep-miasto-" + hashlib.sha256(ref.encode()).hexdigest()[:12]


# ------------------------------------------------------------------ stan w projekcie

def sprawdz(project, key):
    """Zwraca (zapis, kroki) dla kompletnego zapisu postępu z tym kluczem; inaczej ValueError."""
    project = Path(project).resolve()
    if not KLUCZ_SWIATA.fullmatch(key or ""):
        raise ValueError("niepoprawny klucz świata")
    data = json.loads((project / STAN).read_text(encoding="utf-8-sig"))
    if data.get("rejon") != "miasto" or data.get("klucz") != key:
        raise ValueError("zapis postępu innego rejonu albo klucza")
    kroki = data.get("kroki")
    if not isinstance(kroki, list) or not kroki or not all(isinstance(k, str) for k in kroki):
        raise ValueError("zapis postępu bez listy gotowych kroków")
    zapis = data.get("zapis")
    if not isinstance(zapis, int) or zapis < 1:
        raise ValueError("zapis postępu bez numeru")
    for nazwa in (data.get("scena"), (data.get("katalog") or "") + "/statyczne.bin"):
        if not isinstance(nazwa, str) or not nazwa.startswith(KATALOG):
            raise ValueError("ścieżka zapisu poza katalogiem postępu")
        p = PurePosixPath(nazwa)
        if p.is_absolute() or ".." in p.parts or "\\" in nazwa:
            raise ValueError("niebezpieczna ścieżka zapisu")
        cel = project / nazwa
        if not cel.resolve().is_relative_to(project) or not cel.is_file() or cel.stat().st_size == 0:
            raise ValueError("brak pliku zapisu: " + nazwa)
    if not Path(str(project / data["scena"]) + ".meta").is_file():
        raise ValueError("scena zapisu bez .meta (GUID)")
    return zapis, len(kroki)


def cmd_sprawdz(args):
    try:
        zapis, kroki = sprawdz(args.project, args.key)
    except (ValueError, OSError, TypeError, json.JSONDecodeError) as exc:
        log("BRAXHORN_POSTEP_CI rejected=" + str(exc))
        return 0
    log(f"BRAXHORN_POSTEP_CI valid=true zapis={zapis} krokow={kroki}")
    output("valid", "true")
    output("zapis", str(zapis))
    return 0


# ------------------------------------------------------------------ pakowanie i wydanie

def spakuj(stage, key, archive):
    """Migawka → tar (android_build_cache.pack, tylko świat) → zstd → openssl (hasło z KLUCZ) → archive."""
    if not os.environ.get("KLUCZ"):
        raise ValueError("brak KLUCZ (hasło szyfrowania)")
    import android_build_cache
    archive = Path(archive)
    with archive.open("wb") as out:
        zstd = subprocess.Popen(["zstd", "-T2", "-3", "-q", "-c"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        ssl = subprocess.Popen(["openssl", "enc", "-aes-256-cbc", "-pbkdf2", "-salt", "-pass", "env:KLUCZ"], stdin=zstd.stdout, stdout=out)
        zstd.stdout.close()
        try:
            android_build_cache.pack(Path(stage), zstd.stdin, SCOPE, key, world_only=True)
        finally:
            zstd.stdin.close()
        if zstd.wait() != 0 or ssl.wait() != 0:
            raise ValueError("pakowanie / szyfrowanie migawki nieudane")
    return archive.stat().st_size


def widok(repo, tag):
    data = json.loads(gh("release", "view", tag, "--repo", repo, "--json", "isDraft,body,assets"))
    if data.get("isDraft") is not True:
        raise ValueError("wydanie postępu musi być szkicem (draft)")
    return data


def indeks(data):
    body = json.loads(data.get("body") or "{}")
    if body.get("schema") != 1 or body.get("rodzaj") != "postep-miasta":
        raise ValueError("to nie jest indeks postępu miasta")
    return body


def sprawdz_snapshot(s):
    if not isinstance(s, dict) or not re.fullmatch(r"[0-9a-f]{64}", s.get("sha256", "")):
        raise ValueError("zły zapis w indeksie")
    if not KLUCZ_SWIATA.fullmatch(s.get("klucz", "")) or not isinstance(s.get("zapis"), int):
        raise ValueError("zapis bez klucza / numeru")
    parts = s.get("parts")
    if not isinstance(parts, list) or not 1 <= len(parts) <= 64:
        raise ValueError("zła liczba części")
    seen = set()
    for p in parts:
        if not PART_NAME.fullmatch(p.get("name", "")) or p["name"] in seen:
            raise ValueError("zła nazwa części")
        seen.add(p["name"])
        if not isinstance(p.get("bytes"), int) or not 0 < p["bytes"] <= PART_BYTES or not re.fullmatch(r"[0-9a-f]{64}", p.get("sha256", "")):
            raise ValueError("zła część")
    if sum(p["bytes"] for p in parts) != s.get("bytes"):
        raise ValueError("zły rozmiar")


def wyslij(repo, tag, archive, key, zapis):
    archive = Path(archive)
    sha, size = digest(archive), archive.stat().st_size
    run, attempt = os.environ.get("GITHUB_RUN_ID", ""), os.environ.get("GITHUB_RUN_ATTEMPT", "")
    if not run.isdecimal() or not attempt.isdecimal():
        raise ValueError("wysyłanie tylko z przebiegu CI")
    try:
        data = widok(repo, tag)
    except subprocess.CalledProcessError:
        gh("release", "create", tag, "--repo", repo, "--draft", "--target", os.environ["GITHUB_SHA"],
           "--title", "Miasto R1 — zapis postępu generowania (CI, zaszyfrowany; nie wydanie gry)",
           "--notes", json.dumps(dict(schema=1, rodzaj="postep-miasta", current=None, previous=None)))
        data = widok(repo, tag)
    stary = indeks(data).get("current")
    if stary and stary.get("sha256") == sha:
        return
    ident = f"postep-{run}-{attempt}-{sha[:12]}"
    snap = dict(klucz=key, zapis=zapis, run=int(run), sha256=sha, bytes=size, parts=[])
    t0 = time.monotonic()
    with tempfile.TemporaryDirectory(dir=archive.parent) as tmp, archive.open("rb") as src:
        n = 0
        while True:
            blok = src.read(min(1024 * 1024, PART_BYTES))
            if not blok:
                break
            part = Path(tmp) / f"{ident}-{n:04d}.enc"
            with part.open("wb") as dst:
                dst.write(blok)
                reszta = PART_BYTES - len(blok)
                while reszta:
                    b = src.read(min(1024 * 1024, reszta))
                    if not b:
                        break
                    dst.write(b)
                    reszta -= len(b)
            for proba in range(4):
                try:
                    gh("release", "upload", tag, str(part), "--repo", repo, "--clobber")
                    break
                except subprocess.CalledProcessError:
                    if proba == 3:
                        raise
                    time.sleep(20)
            snap["parts"].append(dict(name=part.name, bytes=part.stat().st_size, sha256=digest(part)))
            part.unlink()
            n += 1
        sprawdz_snapshot(snap)
        dostepne = {a["name"]: a for a in widok(repo, tag)["assets"]}
        for p in snap["parts"]:
            if p["name"] not in dostepne or dostepne[p["name"]].get("size") != p["bytes"]:
                raise ValueError("niekompletne wysłanie — indeks bez zmian")
        nowy = dict(schema=1, rodzaj="postep-miasta", current=snap, previous=stary)
        notes = Path(tmp) / "indeks.json"
        notes.write_text(json.dumps(nowy, indent=2))
        gh("release", "edit", tag, "--repo", repo, "--notes-file", str(notes))
        if indeks(widok(repo, tag)).get("current") != snap:
            raise ValueError("indeks po zapisie się nie zgadza")
        zostaw = {p["name"] for s in (snap, stary) if s for p in s["parts"]}
        for nazwa in dostepne:
            if PART_NAME.fullmatch(nazwa) and nazwa not in zostaw:
                gh("release", "delete-asset", tag, nazwa, "--repo", repo, "--yes")
    log(f"BRAXHORN_POSTEP_CI wyslany zapis={zapis} bajtow={size} czesci={len(snap['parts'])} s={time.monotonic() - t0:.0f}")


def zapis_migawki(stage, key):
    """Numer zapisu z migawki (postep.json w migawce, ten sam klucz)."""
    zapis, _ = sprawdz(stage, key)
    return zapis


def cmd_wyslij(args):
    stage = Path(args.stage)
    zapis = zapis_migawki(stage, args.key)
    archive = Path(args.tmp) / f"postep-{zapis}.tar.zst.enc"
    try:
        size = spakuj(stage, args.key, archive)
        log(f"BRAXHORN_POSTEP_CI spakowany zapis={zapis} bajtow={size}")
        wyslij(os.environ["GITHUB_REPOSITORY"], tag_wydania(os.environ["GITHUB_REF"]), archive, args.key, zapis)
    finally:
        archive.unlink(missing_ok=True)
    output("wyslany", str(zapis))
    return 0


def cmd_pobierz(args):
    repo, tag = os.environ["GITHUB_REPOSITORY"], tag_wydania(os.environ["GITHUB_REF"])
    try:
        idx = indeks(widok(repo, tag))
    except (subprocess.CalledProcessError, ValueError, json.JSONDecodeError) as exc:
        log("BRAXHORN_POSTEP_CI brak zapisu w wydaniu: " + str(exc).splitlines()[0][:200])
        return 0
    archive = Path(args.archive)
    archive.parent.mkdir(parents=True, exist_ok=True)
    for s in (idx.get("current"), idx.get("previous")):
        if not s or s.get("klucz") != args.key:
            continue
        try:
            sprawdz_snapshot(s)
            if shutil.disk_usage(archive.parent).free < s["bytes"] * 2:
                raise ValueError("za mało miejsca na dysku")
            temp = archive.with_name(archive.name + ".partial")
            with tempfile.TemporaryDirectory(dir=archive.parent) as d, temp.open("wb") as dst:
                for p in s["parts"]:
                    gh("release", "download", tag, "--repo", repo, "--pattern", p["name"], "--dir", d)
                    plik = Path(d) / p["name"]
                    if plik.stat().st_size != p["bytes"] or digest(plik) != p["sha256"]:
                        raise ValueError("część nie przeszła sprawdzenia")
                    with plik.open("rb") as src:
                        shutil.copyfileobj(src, dst, 1024 * 1024)
                    plik.unlink()
            if temp.stat().st_size != s["bytes"] or digest(temp) != s["sha256"]:
                raise ValueError("archiwum nie przeszło sprawdzenia")
            temp.replace(archive)
            log(f"BRAXHORN_POSTEP_CI pobrany zapis={s['zapis']} z przebiegu {s.get('run')} bajtow={s['bytes']}")
            output("pobrany", "true")
            output("zapis", str(s["zapis"]))
            return 0
        except (ValueError, OSError, subprocess.CalledProcessError) as exc:
            log("BRAXHORN_POSTEP_CI zapis odrzucony: " + str(exc)[:200])
            archive.with_name(archive.name + ".partial").unlink(missing_ok=True)
    log("BRAXHORN_POSTEP_CI brak zapisu dla tego klucza świata (inny kod lub źródła) — generowanie od początku")
    return 0


# ------------------------------------------------------------------ wysyłacz w tle

def najnowsza(katalog):
    best = None
    for m in Path(katalog).glob("z*.gotowe"):
        nazwa = m.name[: -len(".gotowe")]
        if re.fullmatch(r"z[0-9]{3,}", nazwa) and (Path(katalog) / nazwa).is_dir():
            n = int(nazwa[1:])
            if best is None or n > best[0]:
                best = (n, Path(katalog) / nazwa)
    return best


def usun(sciezka):
    subprocess.run(["sudo", "rm", "-rf", str(sciezka)], check=False)


def wyslij_najnowsza(katalog, key, tmp, stan):
    """Jedna próba: najnowsza migawka nowsza niż wysłana. Zwraca True, gdy coś wysłano."""
    nowa = najnowsza(katalog)
    if not nowa or nowa[0] <= stan.get("wyslany", 0):
        return False
    n, stage = nowa
    t = time.monotonic()
    zapis = zapis_migawki(stage, key)
    archive = Path(tmp) / f"postep-{zapis}.tar.zst.enc"
    try:
        size = spakuj(stage, key, archive)
        wyslij(os.environ["GITHUB_REPOSITORY"], tag_wydania(os.environ["GITHUB_REF"]), archive, key, zapis)
    finally:
        archive.unlink(missing_ok=True)
    stan["wyslany"] = n
    log(f"BRAXHORN_POSTEP_CI {time.strftime('%H:%M:%S')} migawka z{n:03d} wysłana ({size // 1048576} MB, {time.monotonic() - t:.0f} s)")
    for m in Path(katalog).glob("z*.gotowe"):
        nazwa = m.name[: -len(".gotowe")]
        if re.fullmatch(r"z[0-9]{3,}", nazwa) and int(nazwa[1:]) < n:
            usun(Path(katalog) / nazwa)
            usun(m)
    return True


def cmd_pilnuj(args):
    stan_plik = Path(args.tmp) / "postep-wyslany.json"
    stan = json.loads(stan_plik.read_text()) if stan_plik.exists() else {}
    koniec = Path(args.tmp) / "postep-koniec"
    while True:
        ostatnia = koniec.exists()
        try:
            if wyslij_najnowsza(args.katalog, args.key, args.tmp, stan):
                stan_plik.write_text(json.dumps(stan))
        except Exception as exc:  # wysyłacz w tle nie może paść — następna próba za chwilę
            log("BRAXHORN_POSTEP_CI błąd wysyłania (ponowię): " + str(exc)[:300])
        if ostatnia:
            break
        time.sleep(args.co)
    log("BRAXHORN_POSTEP_CI wysyłacz zakończony, ostatni wysłany: " + str(stan.get("wyslany", 0)))
    return 0


def main():
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="cmd", required=True)
    a = sub.add_parser("sprawdz"); a.add_argument("--project", type=Path, default=Path("unity-city")); a.add_argument("--key", required=True)
    a = sub.add_parser("wyslij"); a.add_argument("--stage", required=True); a.add_argument("--key", required=True); a.add_argument("--tmp", default=tempfile.gettempdir())
    a = sub.add_parser("pobierz"); a.add_argument("--key", required=True); a.add_argument("--archive", required=True)
    a = sub.add_parser("pilnuj"); a.add_argument("--katalog", required=True); a.add_argument("--key", required=True)
    a.add_argument("--tmp", default=tempfile.gettempdir()); a.add_argument("--co", type=int, default=30)
    args = p.parse_args()
    return {"sprawdz": cmd_sprawdz, "wyslij": cmd_wyslij, "pobierz": cmd_pobierz, "pilnuj": cmd_pilnuj}[args.cmd](args)


if __name__ == "__main__":
    sys.exit(main())
