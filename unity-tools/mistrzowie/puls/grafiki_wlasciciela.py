"""MIASTO MISTRZÓW - the owner's pictures for the discotheque PULS (1.12.2026 16:56: his mural "PULS" with the dancers and
the DJ, 2172 x 724 - "jak zrobisz konsoletę DJ-a, to możesz dać na niego przód ... potem ci dam murale na ścianę"). Every
PNG of the given folder goes 1:1 as grafiki/<name>.png into the encrypted pack braxhorn-mistrzowie-puls-grafiki-20261201
(install_owner_media.py -> Assets/Source/Mistrzowie/PulsWlasciciel/grafiki/; BraxChampionsPuls.Obraz). The repository is
public: his pictures are never committed in the clear.

    python3 grafiki_wlasciciela.py FOLDER_WITH_PNG [--pack]

Never starts Unity, a build or a workflow."""
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "salon"))
from felgi_wlasciciela import ROOT, sha256                       # noqa: E402

PACK = "braxhorn-mistrzowie-puls-grafiki-20261201"
# the pictures the generator asks for; more join as he sends them:
#   mural_konsola_dj  16:56  "PULS" with the dancers, 2172 x 724 (3 : 1)  - the DJ console's front
#   mural_scena       16:59  the DJ and her dancers, 1672 x 941 (16 : 9)  - "za DJ-em. Mural, nie plakat": the stage's whole wall
#   mural_bar         17:00  the stone head with the red neon, 1672 x 941 (16 : 9) - "na ścianę za barem ... i na to półki
#                            poukładasz": the wall behind each ground-floor bar, the shelves on it
#   mural_front       17:03  "PULS CLUB" - the woman with the headphones, the dancer, the ball, 1672 x 941 (16 : 9):
#                            "tak zrób wejście do klubu, a resztę jak w projekcie": the centre block's whole front
#   wzor_wejscie      17:03  his reference picture of that entrance (kept with the pictures; the generator does not use it)
#   tlo_polek_bar     17:58  violet and magenta light waves on black, 2172 x 724 (3 : 1): "na barze ... za butelkami, za
#                            półkami ma być ten obraz, z prawej i z lewej strony" (instead of the amber panel: "twoje drewno
#                            jest zjebane") - the backdrop of every wall of bottles
#   konsola_srodek    19:53  a pink glowing tablet on neon waves, 1254 x 1254 (1 : 1): "stanowisko DJ-a, tamto zdjęcie usuń,
#                            wrzuć te, tak żeby było na całości" - the DJ desk's whole middle panel (mural_konsola_dj is
#                            no longer on the desk; it stays in the pack)
#   tancerz_1..4      21:10  his four glowing dancers for the corridor's light boxes (1 : 2): no. 1 887 x 1774, nos. 2-4
#                            1199 x 1312 - brought to 1 : 2 by carrying their own background up and down (each column's
#                            darkest third), the dancer untouched, never stretched or cropped; all 1024 x 2048
NAMES = ("mural_konsola_dj", "mural_scena", "mural_bar", "mural_front", "tlo_polek_bar", "konsola_srodek",
         "tancerz_1", "tancerz_2", "tancerz_3", "tancerz_4")


def spakuj(d):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    skad = {"grafiki/" + f.name: f for f in sorted(Path(d).glob("*.png"))}
    brak = [n for n in NAMES if "grafiki/" + n + ".png" not in skad]
    if brak: raise SystemExit("PULS_GRAFIKI: missing " + ", ".join(brak))
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("PULS_GRAFIKI: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 1.12.2026 16:56: his pictures for the discotheque PULS (the mural for the DJ console's front; wall murals to follow)",
                    "target": "Assets/Source/Mistrzowie/PulsWlasciciel/grafiki (install_owner_media.py; BraxChampionsPuls.Obraz)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("PULS_GRAFIKI_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    if len(sys.argv) < 2: raise SystemExit(__doc__)
    if "--pack" in sys.argv[2:]: spakuj(sys.argv[1])
