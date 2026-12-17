"""Oryginalne spoty 16:9 z dźwiękiem AAC dla istniejących odtwarzaczy BraxTelewizor."""
import hashlib
import json
import os
import shutil
from tempfile import NamedTemporaryFile

SPOTS = {"Imperial.mp4": "tv_06_imperial.mp4", "S9_V3.mp4": "tv_07_s9_edition_one.mp4"}


def stage(project):
    manifest = project / "Prywatne/braxhorn-mistrzowie-prestige-1712/manifest.json"
    hashes = json.loads(manifest.read_text(encoding="utf-8"))["files"]
    folder = project / "Assets/StreamingAssets/BraxhornWideo/tv"
    folder.mkdir(parents=True, exist_ok=True)
    for name, target in SPOTS.items():
        src = "Assets/Braxhorn/Prestige/TV/" + name
        with (project / src).open("rb") as inp, NamedTemporaryFile(dir=folder, delete=False) as out:
            try:
                shutil.copyfileobj(inp, out)
                out.seek(0)
                if hashlib.file_digest(out, "sha256").hexdigest() != hashes[src]:
                    raise ValueError("Nieprawidłowy SHA-256 reklamy " + name)
                out.close()
                os.replace(out.name, folder / target)
            finally:
                if os.path.exists(out.name):
                    os.unlink(out.name)
    print("MISTRZOWIE TV | zweryfikowano i zainstalowano", len(SPOTS), "spoty salonu")
