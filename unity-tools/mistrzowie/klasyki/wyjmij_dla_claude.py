#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's classics handed to the executor, encrypted for him alone (owner 2.12.2026 16:44 "Tak,
puszczaj" / 16:46 "ty musisz na rzeczywistych modelach to robić, ja muszę to widzieć").

The pack braxhorn-sklep-klasyki-01 (the owner's 36 Tripo originals in oryginal/ and the game's parts) opens only in
Actions (its key is protected by the KLUCZ secret). To compare the originals with the game's versions and repair the cars
(the waves in the bodies, the glass, the doors), the executor needs the files themselves. This step, run only by
etap=klasyki of the APK workflow:
  1. opens the pack exactly as the build does (install_owner_media.open_pack: every part's and every file's SHA-256);
  2. packs its whole content (tar) and encrypts it with a fresh random AES-256 key (openssl enc, PBKDF2);
  3. encrypts that key to the executor's RSA public key (odbiorca_claude_pub.pem, RSA-OAEP SHA-256) and destroys it.
Nothing readable leaves the runner: the artifact holds only klasyki.tar.enc, klucz.enc and their SHA-256. The private
key never was in the repository. Never starts Unity, an APK build or another workflow.

    KLUCZ=... python3 wyjmij_dla_claude.py OUT_DIR"""
import hashlib
import os
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import install_owner_media as M  # noqa: E402

PACK = "braxhorn-sklep-klasyki-01"
# 2.12.2026 21:02 (owner: "Wrzucasz samochody z muzeum, wszystkie najlepsze modele podmieniasz w stajni PRL"): the sources of
# the Stajnia PRL (his Tripo cars in parts, the museum's scans, the Polonez Caro) go out the same way, each pack in its folder.
ZRODLA = "braxhorn-mistrzowie-stajnia-zrodla-20261202"
# ...-2: the Fiat 125p he sent on 2.12 at 21:20 ("już zrobił GPT, który do stajni pójdzie"), kept as it came
ZRODLA_2 = "braxhorn-mistrzowie-stajnia-zrodla-20261202-2"
# ...-3: the Nysa MILICJA and the two 126p he sent at 22:05 (GPT's, accepted) and the Poly Haven textures of their interiors
ZRODLA_3 = "braxhorn-mistrzowie-stajnia-zrodla-20261202-3"
# ...-4: the Syrena 105, the Polonez Caro Tuning and the two Trabant 601 he sent at 22:42-23:13 (GPT's, "Nowe do stajni")
ZRODLA_4 = "braxhorn-mistrzowie-stajnia-zrodla-20261202-4"
PACKS = (PACK, ZRODLA, ZRODLA_2, ZRODLA_3, ZRODLA_4)
# 2.12 21:53 (owner: "audyt [aut], które mi zrobił w salonie samochodowym naszym ... czy one są do poprawy albo do wymiany"): the
# packs one run hands over are named in paczki_dla_wykonawcy.txt (one per line, # = comment); without the file - PACKS.
LISTA = HERE / "paczki_dla_wykonawcy.txt"


def wybrane():
    if not LISTA.exists():
        return PACKS
    n = tuple(l.strip() for l in LISTA.read_text(encoding="utf-8").splitlines() if l.strip() and not l.strip().startswith("#"))
    if any("/" in x or ".." in x or not x.startswith("braxhorn-") for x in n):
        raise SystemExit("BRAX_KLASYKI_DLA_CLAUDE bad pack name in " + LISTA.name)
    return n or PACKS
PUB = HERE / "odbiorca_claude_pub.pem"


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    if not os.environ.get("KLUCZ", "").strip():
        print("BRAX_KLASYKI_DLA_CLAUDE no KLUCZ"); return 1
    with tempfile.TemporaryDirectory() as tmp:
        src = Path(tmp) / "paczki"; src.mkdir()
        for name in wybrane():
            one = M.open_pack(name, tmp)
            if one is None:
                print("BRAX_KLASYKI_DLA_CLAUDE the pack did not open: " + name); return 1
            one.rename(src / name)
            files = sorted(p for p in (src / name).rglob("*") if p.is_file())
            print("BRAX_KLASYKI_DLA_CLAUDE opened %s files=%d originals=%d bytes=%d" % (name, len(files), sum(1 for p in files if "oryginal" in p.parts), sum(p.stat().st_size for p in files)))
        key = Path(tmp) / "k"
        key.write_bytes(os.urandom(32).hex().encode())
        try:
            tar = subprocess.Popen(["tar", "-C", str(src), "-cf", "-", "."], stdout=subprocess.PIPE)
            enc = subprocess.run(["openssl", "enc", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256", "-salt",
                                  "-pass", "file:" + str(key), "-out", str(out / "klasyki.tar.enc")], stdin=tar.stdout)
            tar.stdout.close()
            if tar.wait() != 0 or enc.returncode != 0:
                print("BRAX_KLASYKI_DLA_CLAUDE packing failed"); return 1
            r = subprocess.run(["openssl", "pkeyutl", "-encrypt", "-pubin", "-inkey", str(PUB), "-pkeyopt", "rsa_padding_mode:oaep",
                                "-pkeyopt", "rsa_oaep_md:sha256", "-in", str(key), "-out", str(out / "klucz.enc")])
            if r.returncode != 0:
                print("BRAX_KLASYKI_DLA_CLAUDE key encryption failed"); return 1
        finally:
            key.write_bytes(b"0" * 64); key.unlink()
    (out / "sha256.txt").write_text("".join("%s  %s\n" % (sha256(out / n), n) for n in ("klasyki.tar.enc", "klucz.enc")))
    print("BRAX_KLASYKI_DLA_CLAUDE ok bytes=%d" % (out / "klasyki.tar.enc").stat().st_size)
    return 0


if __name__ == "__main__":
    sys.exit(main())
