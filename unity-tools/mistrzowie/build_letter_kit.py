#!/usr/bin/env python3
"""Region letter kit: one solid 3D glyph per character, for every short text the generators compose in Unity
(door and room numbers, transit stop names, arena wayfinding, the vitrine plaque).

Owner 10.11 10:17-10:23: "Globalnie zakaz tanich napisów" - no TextMesh / bitmap font anywhere in the region
(docs/zasady/NAPISY_PREMIUM_ZAKAZ_TANICH_20261110.md). Same typeface as the harbour signs (Montserrat SemiBold,
SIL OFL 1.1, fonts/), same solid bevelled glyphs (build_signs.Geometry), mirrored for Unity (faces toward +Z).

Units: cap height 1, depth 1 (BraxChampionsLetters3D scales x/y by the cap height and z by the letter depth);
'adv' = advance width in cap units; glyph x runs from -adv to 0 after the mirror (the C# layout accounts for it).
Written to LetterKit.bytes (gzip JSON), generated in CI, never committed.
"""
import gzip
import json

from shapely.affinity import scale

from build_signs import SRC, Geometry
from build_sobczak_sign import mirror_for_unity
from build_harbour_signs import CAP, FPS, _TT, CMAPS, FONT_FILES, FONT_DIR, _advance, _font, symmetric
from matplotlib.textpath import TextPath
from shapely.geometry import Polygon

CHARSET = ('ABCDEFGHIJKLMNOPQRSTUVWXYZ' 'ĄĆĘŁŃÓŚŹŻÉÜÖ' '0123456789' "-/•.,:&'()!+#%°")   # % for the shops' offers (16.11)
# ° (30.11): the aquapark's SAUNA FIŃSKA 90°C / ŁAŹNIA PAROWA 45°C signs lost it (build 65: DO POPRAWKI LETTER_KIT_GLYPH)
BEVEL = .02          # in cap units: 2 mm on a 10 cm number


def glyph(c):
    i = _font(c)
    path = TextPath((0, 0), c, size=100, prop=FPS[i])
    rings = [Polygon(q) for q in path.to_polygons() if len(q) > 3]
    adv = _advance(i, c) / CAP
    if not rings:
        return None, adv
    g = symmetric(rings).buffer(0)
    g = scale(g, xfact=1 / CAP, yfact=1 / CAP, origin=(0, 0))
    geo = Geometry()
    geo.solid(g, 0, 1.0, front='face', side='dark', bevel=BEVEL)
    meshes = []
    for role, m in geo.roles.items():
        meshes.append(dict(role='face' if role == 'gold' else role,
                           positions=[round(v, 5) for v in m['positions']],
                           triangles=m['triangles']))
    sign = mirror_for_unity(dict(meshes=meshes))
    return sign['meshes'], adv


# Owner 8.12.2026 22:10-23:05 (his picture of the bank: the gold BANK in classic Roman capitals; "Ma to być realistycznie"):
# a SECOND kit in a serif face for the few signs that are lettered so in the real world - the bank's BANK. Cinzel Bold
# (SIL OFL 1.1, fonts/Cinzel-OFL.txt; the npm package @fontsource/cinzel, its 700 latin + latin-ext files as TTF),
# the same solid bevelled glyphs, written to LetterKitSerif.bytes (BraxChampionsLetters3D.Text(..., serif: true)).
SERIF_FILES = [FONT_DIR / 'Cinzel-Bold-latin.ttf', FONT_DIR / 'Cinzel-Bold-latin-ext.ttf']
SERIF_CHARSET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZĄĆĘŁŃÓŚŹŻ0123456789-.,:&'


def serif_kit():
    from fontTools.ttLib import TTFont
    from matplotlib.font_manager import FontProperties
    fps = [FontProperties(fname=str(f)) for f in SERIF_FILES]
    tts = [TTFont(str(f)) for f in SERIF_FILES]
    cmaps = [t.getBestCmap() for t in tts]
    cap = TextPath((0, 0), 'H', size=100, prop=fps[0]).get_extents().height

    def font(c):
        for i, cm in enumerate(cmaps):
            if ord(c) in cm:
                return i
        return None

    def adv(i, c):
        t = tts[i]
        return t['hmtx'][cmaps[i][ord(c)]][0] * 100.0 / t['head'].unitsPerEm

    glyphs = []
    for c in SERIF_CHARSET:
        i = font(c)
        if i is None:
            continue
        path = TextPath((0, 0), c, size=100, prop=fps[i])
        rings = [Polygon(q) for q in path.to_polygons() if len(q) > 3]
        a = adv(i, c) / cap
        meshes = []
        if rings:
            g = scale(symmetric(rings).buffer(0), xfact=1 / cap, yfact=1 / cap, origin=(0, 0))
            geo = Geometry()
            geo.solid(g, 0, 1.0, front='face', side='dark', bevel=BEVEL)
            for role, m in geo.roles.items():
                meshes.append(dict(role='face' if role == 'gold' else role, positions=[round(v, 5) for v in m['positions']], triangles=m['triangles']))
            meshes = mirror_for_unity(dict(meshes=meshes))['meshes']
        glyphs.append(dict(c=c, adv=round(a, 5), meshes=meshes))
    doc = dict(version='1.0', font=SERIF_FILES[0].name, license='SIL OFL 1.1', capUnits=1, depthUnits=1, frontAxis='+Z',
               space=round(adv(0, ' ') / cap, 5), glyphs=glyphs)
    blob = json.dumps(doc, ensure_ascii=False, separators=(',', ':')).encode()
    (SRC / 'LetterKitSerif.bytes').write_bytes(gzip.compress(blob, compresslevel=9, mtime=0))
    return len(glyphs), len(blob)


def main():
    glyphs = []
    for c in CHARSET:
        meshes, adv = glyph(c)
        glyphs.append(dict(c=c, adv=round(adv, 5), meshes=meshes or []))
    space = round(_advance(0, ' ') / CAP, 5)
    doc = dict(version='1.0', font=FONT_FILES[0].name, license='SIL OFL 1.1', capUnits=1, depthUnits=1,
               frontAxis='+Z', space=space, glyphs=glyphs)
    SRC.mkdir(parents=True, exist_ok=True)
    blob = json.dumps(doc, ensure_ascii=False, separators=(',', ':')).encode()
    (SRC / 'LetterKit.bytes').write_bytes(gzip.compress(blob, compresslevel=9, mtime=0))
    tris = sum(len(m['triangles']) // 3 for g in glyphs for m in g['meshes'])
    print(json.dumps(dict(status='LETTER_KIT_OK', font=FONT_FILES[0].name, glyphs=len(glyphs), triangles=tris,
                          bytes=len(blob))))
    n, size = serif_kit()
    print(json.dumps(dict(status='LETTER_KIT_SERIF_OK', font=SERIF_FILES[0].name, glyphs=n, bytes=size)))
    # 9.12 the quad track's TOP 10 board (premium, no pixels): its letters in the same typeface, an atlas for its screen
    # (TablicaAtlas.png / .json). Made here, so the CI step that makes the kits makes it too (the workflow is not touched:
    # a change to it would start a build).
    import build_tablica_atlas
    build_tablica_atlas.zbuduj(SRC)


if __name__ == '__main__':
    main()
