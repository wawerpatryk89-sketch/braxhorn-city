"""PODGLĄD (nie gra): the quad track's dump (tor_preview: tor_geometry.json, the game's own BraxChampionsTorKladow) cut to a
box and written for podglad_budynek/render_blender.py (podglad.json, modele.json), so the track's acceptance renders use the
same Blender light as the other previews (the game's sun with "pora": "gra").

python3 do_blendera.py tor_geometry.json <out dir> x0 x1 z0 z1      (nominal metres; the box keeps every triangle touching it)

What the dump does not carry is made here: the surfaces' UVs when the dump has none (run tor_preview with PREVIEW_ALL_UV=1
for the game's own: the track's surface runs along the track; else world-projected, in nominal metres along the face's main
axis, as the materials tile by metres), the normals (from the faces), the screens' UVs (the two boards face north: u from the east
edge, v from the bottom). The TOP 10 board's screen is '@ekran' (PODGLAD_EKRAN: its page), the live screens (the big
screen, the VIP terrace's) '@telebim' (PODGLAD_TELEBIM: a picture rendered from a track camera's place), the forest's cards
'@las' (the game's atlas). Metal048A (the game's brushed
metal, LibraryMetal): its colour back from the stub's gain, untextured, as podglad_budynek draws it. Never writes into the
repository."""
import json
import math
import sys
from collections import defaultdict
from pathlib import Path

K = 2.33 / 1.80
src, out = sys.argv[1], Path(sys.argv[2])
X0, X1, Z0, Z1 = map(float, sys.argv[3:7])
out.mkdir(parents=True, exist_ok=True)
D = json.load(open(src))


def lin(c):
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4


def gam(c):
    return c * 12.92 if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055


METAL_MEAN = (.99, .76, .337)          # Metal048A's own mean (linear): the stub's gain over it gives back the asked colour


def material(name, obj):
    col = D['colours'].get(name, [1, 1, 1, 1]); pbr = D['pbr'].get(name, {})
    m = dict(name=name.replace('|', '_')[:60], slug='', tile=1.0, color=col, emission=pbr.get('emission', [0, 0, 0]),
             transparent=col[3] < .99, roughness=pbr.get('roughness', .5), metallic=pbr.get('metallic', 0))
    if 'tor_kladow_telebim' in name:                                # the live screens (the big screen, the VIP terrace's)
        m.update(slug='@telebim', name='telebim|' + obj[:40], color=[1, 1, 1, 1], emission=[0, 0, 0])
        return m
    if 'tablica_led' in name:
        m.update(slug='@ekran' if 'TOP 10' in obj else '@led', name='tablica_top_ekran' if 'TOP 10' in obj else 'tablica_wyscigu_led',
                 color=[1, 1, 1, 1], emission=[0, 0, 0])
        return m
    if pbr.get('picture', '').endswith('las_atlas.png'):
        m.update(slug='@las'); return m
    if pbr.get('picture'):                                          # a picture the run wrote or the repo has (the tape's stripes)
        f = (Path(src).parent / pbr['picture']).resolve()
        if f.exists():
            m.update(slug='@obraz:' + str(f), color=[1, 1, 1, col[3]], transparent=False); return m
    if '|' in name:
        ident, slug, metres = name.split('|')
        if slug == 'Metal048A':
            m.update(name=ident, color=[gam(min(1, lin(col[i]) * METAL_MEAN[i])) for i in range(3)] + [1], metallic=.9, roughness=.42)
        else:
            m.update(name=ident, slug=slug, tile=float(metres), roughness=.7)
    return m


def tri_normal(a, b, c):
    u = [b[i] - a[i] for i in range(3)]; v = [c[i] - a[i] for i in range(3)]
    return [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]


def inbox(p):
    return X0 <= p[0] <= X1 and Z0 <= p[2] <= Z1


parts = defaultdict(lambda: dict(v=[], n=[], uv=[], t=[]))
mats = {}


def add(mat_key, m, verts, tris, uvs=None, screen=False):
    """verts nominal; tris indices; uvs given (pictures) or projected here."""
    keep = [k for k in range(0, len(tris), 3) if any(inbox(verts[tris[k + j]]) for j in range(3))]
    if not keep:
        return
    used = sorted({tris[k + j] for k in keep for j in range(3)}); remap = {o: i for i, o in enumerate(used)}
    vn = [[0.0, 0.0, 0.0] for _ in used]
    for k in keep:
        a, b, c = (verts[tris[k + j]] for j in range(3)); fn = tri_normal(a, b, c)
        for j in range(3):
            q = vn[remap[tris[k + j]]]
            for i in range(3):
                q[i] += fn[i]
    for q in vn:
        ln = math.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2) or 1.0
        q[0] /= ln; q[1] /= ln; q[2] /= ln
    P = parts[mat_key]; mats[mat_key] = m; base = len(P['v']) // 3
    if screen:
        xs = [verts[o][0] for o in used]; ys = [verts[o][1] for o in used]
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    for i, o in enumerate(used):
        p = verts[o]; P['v'] += [p[0] * K, p[1] * K, p[2] * K]; P['n'] += vn[i]
        if screen:
            P['uv'] += [(x1 - p[0]) / max(1e-6, x1 - x0), (p[1] - y0) / max(1e-6, y1 - y0)]
        elif uvs is not None:
            P['uv'] += [uvs[2 * o], uvs[2 * o + 1]]
        else:
            ax = max(range(3), key=lambda i: abs(vn[i][i]))
            P['uv'] += [p[0], p[2]] if ax == 1 else [p[2], p[1]] if ax == 0 else [p[0], p[1]]
    for k in keep:
        P['t'] += [base + remap[tris[k + j]] for j in range(3)]


for name, mat, verts, tris, *rest in D['meshes']:
    vs = [verts[i:i + 3] for i in range(0, len(verts), 3)]
    m = material(mat, name)
    add(m['name'] + ('|' + name if m['slug'] in ('@ekran', '@led', '@telebim') else ''), m, vs, tris,
        rest[0] if rest else None, m['slug'] in ('@ekran', '@led', '@telebim'))
for q in D['quads']:
    g, mat, inside = q[0], q[1], q[2]
    vs = [q[3 + 3 * i:6 + 3 * i] for i in range(4)]
    m = material(mat, g)
    add(m['name'], m, vs, [0, 1, 2, 0, 2, 3])

partie = [dict(m=mats[k], **P) for k, P in parts.items()]
(out / 'podglad.json').write_text(json.dumps(dict(K=K, partie=partie, modele=[], swiatla=[], napisy=[])))
(out / 'modele.json').write_text('[]')
slugs = sorted({p['m']['slug'] for p in partie if p['m']['slug'] and not p['m']['slug'].startswith('@')})
(out / 'slugi.txt').write_text('\n'.join(slugs) + '\n')
print('PARTIE', len(partie), 'trojkaty', sum(len(p['t']) // 3 for p in partie), 'slugi', len(slugs))
