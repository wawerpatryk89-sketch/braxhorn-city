#!/usr/bin/env python3
"""The Poly Haven maps a preview needs (1K colour + GL normal) into a cache folder: podglad.json's slugs."""
import json, sys, urllib.request
UA = {"User-Agent": "Mozilla/5.0 braxhorn-podglad"}
def get(u, t): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=t).read()
from pathlib import Path
dane, cache = Path(sys.argv[1]), Path(sys.argv[2]); cache.mkdir(parents=True, exist_ok=True)
slugi = sorted({p["m"]["slug"] for p in json.loads(dane.read_text())["partie"] if p["m"]["slug"]})
for s in slugi:
    for kind, key in (("diff", "Diffuse"), ("nor", "nor_gl")):
        out = cache / f"{s}_{kind}.jpg"
        if out.exists(): continue
        try:
            meta = json.loads(get("https://api.polyhaven.com/files/" + s, 30))
            url = meta[key]["1k"]["jpg"]["url"]
            out.write_bytes(get(url, 60))
        except Exception as e:
            print("BRAK", s, kind, e)
print("tekstury:", len(slugi), slugi)
