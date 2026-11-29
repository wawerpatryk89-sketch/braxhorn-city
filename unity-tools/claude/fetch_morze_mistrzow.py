"""R1 uses the Champions beach generator and original wet sand maps (Poly Haven CC0)."""
from pathlib import Path
import hashlib
import json
from morze_plaza_mistrzow import main, get

dest = Path(__file__).resolve().parents[2] / "unity-city/Assets/Source/Claude/PolyHaven/mistrzowie_plaza"
dest.mkdir(parents=True, exist_ok=True)
main(dest, dest)
meta = json.loads(get("https://api.polyhaven.com/files/damp_beach_sand"))
for key, kind, ext in (("Diffuse", "diff", "jpg"), ("nor_gl", "nor_gl", "exr")):
    item = meta[key]["4k"][ext]
    out = dest / f"damp_beach_sand_{kind}_4k.{ext}"
    def ok(data):
        return len(data) == item["size"] and hashlib.md5(data).hexdigest() == item["md5"]
    if not out.exists() or not ok(out.read_bytes()):
        data = get(item["url"])
        if not ok(data):
            raise RuntimeError("Invalid Poly Haven wet sand map: " + key)
        out.write_bytes(data)
print("BRAX_R1_MISTRZOWIE_PLAZA: original generator and verified wet sand maps", flush=True)
