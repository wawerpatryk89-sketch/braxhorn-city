"""BRAXHORN CITY. Download and assemble a separate, verified Unity 6 staging folder."""
from pathlib import Path
import hashlib
import os
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parent
BRANCH = "codex/motocykle-windows-20261227"
REPO = "https://github.com/wawerpatryk89-sketch/braxhorn-city.git"
SUB = "Handoff/Motocykle_Windows"
NAMES = {"VAREL_R4":"VarelR4", "KORVEN_C19":"KorvenC19", "ARVEX_T3":"ArvexT3",
         "VELTOR_V2":"VeltorV2", "RAXEN_N9":"RaxenN9", "BRAXHORN_C18":"C18",
         "BRAXHORN_X1000R":"X1000R"}


def download():
    repo = Path.cwd() / "braxhorn-moto7"
    if repo.exists():
        raise FileExistsError("Użyj pustego katalogu lub otwórz katalog już pobranej wersji.")
    subprocess.run(["git", "clone", "--filter=blob:none", "--single-branch", "--no-tags", "--depth=1",
                    "--sparse", "--branch", BRANCH, REPO, str(repo)], check=True)
    subprocess.run(["git", "sparse-checkout", "set", SUB], cwd=repo, check=True)
    prepare(repo / SUB)


def digest(path):
    sha=hashlib.sha256()
    with path.open("rb") as f:
        for data in iter(lambda:f.read(1024**2),b""):
            sha.update(data)
    return sha.hexdigest()


def prepare(src):
    # Each original remains intact. Only new copies receive the editor integration line.
    subprocess.run([sys.executable, str(src/"przygotuj.py")], cwd=src, check=True)
    target=src/"MOTO7_Unity6_4K"
    if target.exists():
        proof=target/"SHA256.txt"
        if not proof.is_file():
            raise FileExistsError(target)
        for line in proof.read_text(encoding="utf8").splitlines():
            sig,path=line.split("  ",1)
            item=(target/path).resolve()
            if target not in item.parents or digest(item)!=sig:
                raise ValueError("Nie nadpisuję zmienionego pliku "+path)
        print("Katalog jest już przygotowany. Użyj nowej kopii repozytorium, aby pobrać nowszą wersję.",target)
        return
    with tempfile.TemporaryDirectory(dir=src) as temp:
        dst=Path(temp)/target.name
        assets=dst/"Assets"
        shutil.copytree(src/"PAKIET_4K"/"Assets",assets)
        for folder,bike in NAMES.items():
            old=bike in {"C18","X1000R"}
            rel=Path("Braxhorn"+bike) if old else Path("Braxhorn")/bike
            out=assets/rel
            shutil.copytree(src/folder/"Assets"/rel,out)
            editor=out/"Editor"/(bike+("Importer" if old else "Factory")+".cs")
            code=editor.read_text(encoding="utf-8-sig")
            marker="var prefab=PrefabUtility.SaveAsPrefabAsset(root,"
            if code.count(marker)!=1:
                raise ValueError("Nieznana wersja generatora "+bike)
            call='global::Braxhorn.Moto4K.EditorTools.Finish4K.Apply(root,'+('Folder' if old else 'output')+',"'+bike+'");'
            code=code.replace(marker,call+"\n                "+marker)
            editor.write_bytes(code.encode("utf8"))
            info=dst/"Informacje"/folder
            info.mkdir(parents=True)
            for f in (src/folder).glob("*.txt"):
                if f.name!="SHA256.txt":shutil.copyfile(f,info/f.name)
            if (src/folder/"Licencje").is_dir():
                shutil.copytree(src/folder/"Licencje",info/"Licencje")
        shutil.copyfile(src/"PAKIET_4K"/"START_PL.txt",dst/"START_PL.txt")
        lines=[digest(f)+"  "+f.relative_to(dst).as_posix()+"\n" for f in sorted(dst.rglob("*")) if f.is_file()]
        (dst/"SHA256.txt").write_bytes("".join(lines).encode("utf8"))
        dst.rename(target)
    print("Gotowe 7/7 • Unity 6 URP •",target)
    print("W osobnym projekcie skopiuj Assets i otwórz START_PL.txt.")


if __name__=="__main__":
    if sys.version_info<(3,9):
        raise SystemExit("Potrzebny Python 3.9 lub nowszy.")
    if (ROOT/"przygotuj.py").is_file():
        prepare(ROOT)
    else:
        download()
