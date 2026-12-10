"""MIASTO MISTRZÓW - BRAXHORN PLAY: the owner's console files into encrypted packs (the repository is public; ZASADA: assety od
właściciela pakować od razu). Two packs:

  braxhorn-mistrzowie-konsola-20261210  Konsola/wlasciciel.dat (his menu's pieces and the cars photographed from his models:
                                        konsola_pakuj.py) and Konsola/start.mp4 (his intro BRAXHORN_PLAY_START, 1280 x 720
                                        H.264 + AAC for the phone) -> install_owner_media.py stages Konsola/* into
                                        Assets/StreamingAssets/Mistrzowie/Konsola; zrodlo/ (his menu picture, his .mov) stays
  braxhorn-sklep-konsola-01             konsola_01/*.glb - the console, the pad and the TV's remote (konsola_modele.py from his
                                        BRAXHORN_Elektronika_QA_V2 models) -> install_sklep_modele.py stages konsola_01 to
                                        Assets/Source/Prywatne/Miasto/konsola_01 (BraxMiastoAssety.Model; BraxChampionsWille)

    python3 konsola_paczki.py OWNER_DIR(with Konsola/, zrodlo/) MODELS_PARENT(with konsola_01/)
Each: tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt -> parts <= 90 MB, SHA-256 of every file in manifest.json.
Never starts Unity or a build.
"""
import hashlib, json, shutil, subprocess, sys, tarfile, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
WZOR = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"


def sha256(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def spakuj(nazwa, katalog, zrodlo, cel, staging):
    pack = ROOT / "unity-city/Prywatne" / nazwa; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(WZOR / f, pack / f)
    katalog = Path(katalog)
    pliki = {str(p.relative_to(katalog)): p for p in sorted(katalog.rglob("*")) if p.is_file()}
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(pliki[rel]) for rel in sorted(pliki)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(pliki[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S9 = 90 * 1024 * 1024
        for i in range(0, len(data), S9):
            n = "part-%03d.cms" % (i // S9); (pack / n).write_bytes(data[i:i + S9])
            parts.append({"name": n, "bytes": len(data[i:i + S9]), "sha256": sha256(pack / n)})
        manifest = {"source": zrodlo, "target": cel, "staging": staging,
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("KONSOLA_PACK %s: %d plików, %.1f MB" % (nazwa, len(files), sum(p["bytes"] for p in parts) / 1e6), flush=True)


if __name__ == "__main__":
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    wl, modele = Path(sys.argv[1]), Path(sys.argv[2])
    spakuj("braxhorn-mistrzowie-konsola-20261210", wl,
           "Właściciel 10.12.2026 05:14-05:38: jego menu konsoli BRAXHORN PLAY (zrobione przez GPT), jego intro BRAXHORN_PLAY_START.mov "
           "(05:38 'Masz petarda'), auta konsoli sfotografowane z jego modeli (salon: HYPER GT, GRAN COUPÉ; miasto: taxi, policja, ambulans) - "
           "Konsola/wlasciciel.dat (konsola_grafika.py + konsola_auta.py + konsola_pakuj.py) i Konsola/start.mp4 (1280x720 H.264, AAC); "
           "zrodlo/ = jego oryginały (nigdy nie importowane)",
           "Konsola", "unity-city/Assets/StreamingAssets/Mistrzowie/Konsola (install_owner_media.py; BraxChampionsKonsolaSalon)")
    spakuj("braxhorn-sklep-konsola-01", modele,
           "Właściciel 10.12.2026 04:55: jego BRAXHORN_Elektronika_QA_V2.zip (GPT): BRAXHORN_PLAY_CONSOLE, BRAXHORN_PLAY_CONTROLLER, "
           "BRAXHORN_VISION_REMOTE; 05:00 'Ten joystick trzeba poprawić' (jego obrazek pudełka); konsola/konsola_modele.py: pad - krzyżak "
           "w jednym kawałku, gałki z obręczą, przyciski w kolorach menu, części ruchome osobno (BX_A/B/X/Y, BX_START, BX_Krzyzak, "
           "BX_GalkaL/P), leży licem do góry (+Y), barki +Z; konsola - góra satynowe srebro, niebieska linia BX_Dioda; pilot leży",
           "konsola_01", "unity-city/Assets/Source/Prywatne/Miasto/konsola_01 (BraxMiastoAssety.Model; BraxChampionsWille.KonsolaWSalonie)")
