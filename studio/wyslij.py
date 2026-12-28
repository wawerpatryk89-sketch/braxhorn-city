"""Zamyka Dla_Claude.zip tak, żeby otworzył go tylko Claude, i odkłada do katalogu zwrot do wypchnięcia na GitHub.

    python3 wyslij.py proba            (nazwa zadania; bierze Dla_Claude.zip z tego katalogu)

Potrzebny openssl. Hasło niepotrzebne, wystarczy klucz_claude.pub. Otwartych nagrań do repozytorium nie wgrywać."""
import hashlib, json, lzma, os, re, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
PART = 40_000_000
# bezstratnie: różnice między próbkami 16-bit pakują się dużo lepiej niż sam WAV
XZ = [dict(id=lzma.FILTER_DELTA, dist=2), dict(id=lzma.FILTER_LZMA2, preset=2)]

def close(archive, name, out, key=ROOT / "klucz_claude.pub"):
    if not re.fullmatch(r"[a-z0-9-]{2,40}", name): raise ValueError("Nazwa: małe litery, cyfry i myślnik")
    data = Path(archive).read_bytes()
    packed = lzma.compress(data, format=lzma.FORMAT_XZ, filters=XZ)
    aes, iv = os.urandom(32), os.urandom(16)
    # klucz AES trafia do openssl tylko na czas pracy i nigdzie nie jest zapisywany
    locked = subprocess.run(["openssl", "pkeyutl", "-encrypt", "-pubin", "-inkey", str(key), "-pkeyopt", "rsa_padding_mode:oaep", "-pkeyopt", "rsa_oaep_md:sha256"], input=aes, capture_output=True, check=True).stdout
    body = subprocess.run(["openssl", "enc", "-aes-256-cbc", "-K", aes.hex(), "-iv", iv.hex()], input=packed, capture_output=True, check=True).stdout
    out = Path(out); out.mkdir(exist_ok=True)
    for old in out.glob(name + "-*.bin"): old.unlink()
    parts = []
    for i in range(0, len(body), PART):
        f = out / f"{name}-{i // PART:03d}.bin"; f.write_bytes(body[i:i + PART]); parts.append(dict(n=f.name, h=hashlib.sha256(body[i:i + PART]).hexdigest()))
    (out / (name + ".json")).write_text(json.dumps(dict(wersja=2, nazwa=name, klucz=locked.hex(), iv=iv.hex(), zip_sha256=hashlib.sha256(data).hexdigest(), kawalki=parts)), encoding="utf8")
    return len(parts), len(data)

if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) != 2: sys.exit(__doc__)
    try: n, size = close(ROOT / "Dla_Claude.zip", sys.argv[1], ROOT.parent / "zwrot")
    except (OSError, ValueError, subprocess.CalledProcessError) as e: sys.exit("STOP " + str(e))
    print("Zamknięte:", size, "bajtów, kawałków", n, "• teraz: git add zwrot, commit i push na gałąź glosy-sound-pl")
