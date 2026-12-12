"""Camp-only private delivery of the nine Tripo dishes and their 3D menu pictures."""
import hashlib
import json
import os
from pathlib import Path
import tarfile
import tempfile

BASE = Path(__file__).with_name("stolowka")
IDS = ("schabowy", "stek", "kurczak", "losos", "spaghetti", "woda", "sok", "kawa", "koktajl")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def verify(index, cipher):
    if set(index["files"]) != {k+suffix for k in IDS for suffix in (".glb", ".png")}:
        raise ValueError("Incomplete Tripo card")
    if sha(cipher.read_bytes()) != index["cmsSha256"]:
        raise ValueError("Camp card failed integrity check")


def stage(archive, index, out):
    if sha(archive.read_bytes()) != index["archiveSha256"]:
        raise ValueError("Unexpected menu archive")
    with tarfile.open(archive, 'r:gz') as tar:
        rows = tar.getmembers()
        if len(rows)!=len(index['files']) or {x.name for x in rows} != set(index['files']):
            raise ValueError("Wrong product list")
        files = {}
        for x in rows:
            if not x.isfile() or '/' in x.name or '\\' in x.name or not 0 < x.size < 4*1024**2:
                raise ValueError("Invalid dish file")
            data = tar.extractfile(x).read()
            if sha(data)!=index['files'][x.name]:
                raise ValueError("Wrong product hash")
            files[x.name]=data
    out.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=out.parent) as d:
        for name,raw in files.items():
            pending=Path(d)/name
            pending.write_bytes(raw)
            os.replace(pending,out/name)
            meta=out/(name+'.meta')
            if not meta.exists():
                meta.write_text("fileFormatVersion: 2\nguid: "+sha(("camp-menu/"+name).encode())[:32]+"\n")


def restore(cert, key, target):
    from transfer import decrypt_cms
    index=json.loads((BASE/'karta.json').read_text())
    if sha(cert.read_bytes())!='4a1bdb0377eaa7dd294f62e13bd6e12efd0bfa1a0249ad604ca9f2632b560fd5':
        raise ValueError('Wrong camp certificate')
    with tempfile.TemporaryDirectory(prefix="camp-menu-") as d:
        cipher=Path(d)/'menu.cms.enc'
        cipher.write_bytes(b''.join((BASE/f'karta-{i:02d}.cms.enc').read_bytes() for i in range(10)))
        verify(index,cipher)
        archive=Path(d)/'menu.tar.gz'
        decrypt_cms(cipher, archive, cert, key)
        stage(archive,index,target)
    print('CAMP_MEALS verified=9 plates=5 glasses=4 icons=9')
