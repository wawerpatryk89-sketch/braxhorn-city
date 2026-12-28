"""Prywatny zwrot nagrań do autora. Bez profili Sound w paczce odbiorczej."""
import json
import os
import shutil
import tempfile
import wave
import zipfile
from pathlib import Path

from silnik import check, clean_path, hash_file, jobs, key, sha
from studio import validate

FORMAT = "braxhorn-wav-1"
INDEX = "odbior.json"
MAX_WAV = 180 * 48000 * 2 + 65536


def script_id(entries):
    # Po zmianie pauz, poziomów lub kolejności można ponownie użyć głosów.
    rows = [entries[name] for name in sorted(entries)]
    return sha(json.dumps(rows, ensure_ascii=False, separators=(",", ":")).encode("utf8"))


def inspect_wav(path):
    check(44 < path.stat().st_size <= MAX_WAV, "Nieprawidłowy rozmiar WAV")
    try:
        with wave.open(str(path), "rb") as wav:
            n = wav.getnframes()
            check((wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, 48000)
                  and 0 < n <= 180 * 48000 and len(wav.readframes(n)) == n * 2,
                  "Wymagany kompletny WAV mono PCM16 48 kHz")
    except (EOFError, wave.Error) as exc:
        raise ValueError("Błędny plik WAV") from exc


def send(root):
    entries, _ = validate(root, production=True)
    check(entries, "Brak kwestii produkcyjnych do zwrotu")
    work = jobs("teksty", root)
    check(len(work) == len(entries), "Zmieniono listę zleceń")
    check(not any(clean_path(root, "Stan/teksty").glob("*.lock")), "Nagranie w toku")
    target = clean_path(root, "Dla_Claude.zip")
    check(not target.exists(), "Zachowaj poprzedni Dla_Claude.zip pod inną nazwą")
    manifest = {"format": FORMAT, "script": script_id(entries), "files": {}}
    files = manifest["files"]
    with tempfile.TemporaryDirectory(dir=root) as temp:
        archive = Path(temp) / target.name
        with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_STORED) as z:
            for job in work:
                check(entries.get(key(job.name)) == (job.role, job.line, job.name),
                      "Niezgodna obsada lub zmieniony scenariusz")
                check(job.status() == "pomin", "Brak sprawdzonego WAV – " + job.name)
                inspect_wav(job.target)
                data = job.target.read_bytes()
                receipt = json.loads(job.receipt.read_text(encoding="utf8"))
                check(sha(data) == receipt["wav_sha256"] and job.status() == "pomin",
                      "Nagranie zmieniło się podczas eksportu")
                files[job.name] = sha(data)
                z.writestr("Nagrania/" + job.name, data)
            z.writestr(INDEX, json.dumps(manifest, ensure_ascii=False, sort_keys=True))
        check(validate(root, production=True)[0] == entries, "Scenariusz zmieniony w trakcie eksportu")
        # Publikujemy wyłącznie kompletne archiwum i nie nadpisujemy starszego.
        with archive.open("rb") as src, target.open("xb") as dst:
            try:
                shutil.copyfileobj(src, dst)
            except Exception:
                dst.close()
                target.unlink(missing_ok=True)
                raise
    print("Dla_Claude.zip • WAV do odsłuchu", len(files))


def verify(folder, entries):
    index = clean_path(folder, INDEX)
    check(index.is_file() and index.stat().st_size <= 16_000_000, "Brak prawidłowego spisu WAV")
    manifest = json.loads(index.read_text(encoding="utf8"))
    check(isinstance(manifest, dict) and manifest.get("format") == FORMAT
          and set(manifest) == {"format", "script", "files"}, "Nieznany format paczki")
    check(manifest.get("script") == script_id(entries), "WAV dotyczą innej wersji tekstów lub obsady")
    files = manifest["files"]
    check(isinstance(files, dict) and set(files) == {name for _, _, name in entries.values()},
          "Spis nie odpowiada pełnemu scenariuszowi")
    clips = {}
    for k, (role, _, name) in entries.items():
        path = clean_path(folder, Path("Nagrania") / name)
        check(path.is_file() and path.stat().st_size <= MAX_WAV and hash_file(path) == files[name],
              "WAV jest niepełny lub zmieniony – " + name)
        inspect_wav(path)
        clips[k] = (role, path, files[name])
    return clips


def receive(root, archive, replace=False):
    check(not clean_path(root, "glosy.csv").exists(), "Odbieraj WAV w oddzielnym katalogu autora")
    entries, _ = validate(root)
    check(entries, "Najpierw otwórz projekt ze swoim pełnym teksty.csv")
    expected = {INDEX} | {"Nagrania/" + name for _, _, name in entries.values()}
    dest = clean_path(root, "Odbior")
    with tempfile.TemporaryDirectory(dir=root) as temp:
        staging = Path(temp) / "Odbior"
        (staging / "Nagrania").mkdir(parents=True)
        with zipfile.ZipFile(archive) as z:
            check(len(z.infolist()) == len(expected) and set(z.namelist()) == expected,
                  "Paczka nie zawiera dokładnie oczekiwanych WAV i spisu")
            for info in z.infolist():
                limit = 16_000_000 if info.filename == INDEX else MAX_WAV
                check(info.file_size <= limit and info.compress_type == zipfile.ZIP_STORED,
                      "Oczekiwano oryginalnego zwrotu studia")
                with z.open(info) as src, clean_path(staging, info.filename).open("xb") as dst:
                    shutil.copyfileobj(src, dst)
        verify(staging, entries)
        check(validate(root)[0] == entries, "Scenariusz zmienił się podczas odbioru")
        backup = None
        if dest.exists():
            check(dest.is_dir(), "Odbior musi być katalogiem")
            if clean_path(dest, INDEX).is_file() and (dest / INDEX).read_bytes() == (staging / INDEX).read_bytes():
                try:
                    verify(dest, entries)
                except (ValueError, OSError):
                    pass
                else:
                    print("Nagrania są już aktualne.")
                    return
            check(replace, "Odbior już istnieje. Opcja --zastap zachowa poprzedni katalog w kopii.")
            backup = Path(tempfile.mkdtemp(prefix="Poprzednie-", dir=root)) / "Odbior"
            os.replace(dest, backup)
        try:
            os.replace(staging, dest)
        except Exception:
            if backup is not None:
                os.replace(backup, dest)
            raise
        if backup is not None:
            print("Poprzednie nagrania", backup.parent.name)
    print("Odebrano WAV", len(entries), "• Odbior/Nagrania")
    print("Po ustaleniu wejść w scena.csv uruchom scena.py.")
