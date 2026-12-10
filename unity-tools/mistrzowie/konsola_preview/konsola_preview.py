"""The console preview's pictures: PNG -> raw RGBA (w, h as int32, then the pixels) into OUT, the cars scaled to 320 wide."""
import sys, struct
from pathlib import Path
from PIL import Image
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
for d in sys.argv[2:]:
    for p in sorted(Path(d).glob("*.png")):
        im = Image.open(p).convert("RGBA")
        if "auta" in str(d) and im.width > 320: im = im.resize((320, round(im.height * 320 / im.width)), Image.LANCZOS)
        (out / (p.stem + ".rgba")).write_bytes(struct.pack("<ii", *im.size) + im.tobytes())
    for t in Path(d).glob("czcionka_*.txt"):
        (out / t.name).write_text(t.read_text(encoding="utf-8"), encoding="utf-8")
print("rgba", len(list(out.glob("*.rgba"))))
