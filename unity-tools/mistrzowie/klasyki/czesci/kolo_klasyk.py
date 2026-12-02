"""a classic's wheel for the preview and the game: the tyre from kola.py (its tread in the normal map), the rim from code
(felgi_kod: the salon's designs, the classics' steel wheel), in the wheel's frame: axle on x, outer face +x, centre 0"""
import sys
import numpy as np
import trimesh
from PIL import Image
sys.path.insert(0, "/home/claude/braxhorn-city/unity-tools/mistrzowie/klasyki"); sys.path.insert(0, "/home/claude/pv/tools"); sys.dont_write_bytecode = True
import kola as KO
import felgi_kod as FK

TEX = "/home/claude/pv/klasyki_src/pojazdy_klasyki_01/_tekstury/"


def lin(c):
    c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def kolo(Rt, szer, cale, wzor):
    """[(name, trimesh)] of one wheel"""
    out = []
    wp, wn, wu, wi = KO.kolo(Rt, szer, cale, "stalowa", "srebrny")
    rr = np.hypot(wp[wi].mean(1)[:, 1], wp[wi].mean(1)[:, 2]); Rr = cale * .0254 / 2 + .012
    opona = rr > Rr + .004
    t = trimesh.Trimesh(wp, wi[opona], vertex_normals=wn, process=False); uv = wu.copy(); uv[:, 1] = 1 - uv[:, 1]
    t.visual = trimesh.visual.TextureVisuals(uv=uv, material=trimesh.visual.material.PBRMaterial(
        baseColorTexture=Image.open(TEX + "kola_kolor.jpg").convert("RGB"), metallicRoughnessTexture=Image.open(TEX + "kola_mr__lin.jpg").convert("RGB"),
        normalTexture=Image.open(TEX + "kola_normal__lin.jpg").convert("RGB"), metallicFactor=1.0, roughnessFactor=1.0))
    t.remove_unreferenced_vertices(); out.append(("opona", t))
    xo = wp[wi[opona]][..., 0].max()                                   # the tyre's outer face
    s = cale / 19.0; b = FK.zbuduj(wzor)
    M = np.array([[0, 0, 1.], [0, 1., 0], [-1., 0, 0]])                # rim local x -> -z, y -> y, z (out of the face) -> +x
    for m, (V, N, F) in b.p.items():
        if not F: continue
        V = np.asarray(V) * s; V = V @ M.T + [xo - .015 * s, 0, 0]; N = np.asarray(N) @ M.T
        g = trimesh.Trimesh(V, np.asarray(F), vertex_normals=N, process=False)
        kol, met, ro = FK.KOLORY[m]
        g.visual = trimesh.visual.TextureVisuals(material=trimesh.visual.material.PBRMaterial(
            baseColorFactor=list(lin(kol)) + [1.0], metallicFactor=met, roughnessFactor=ro))
        out.append(("felga_" + m, g))
    return out


if __name__ == "__main__":
    sc = trimesh.Scene()
    for k, wz in enumerate(sys.argv[2:]):
        for n, g in kolo(.29, .175, 13, wz):
            g = g.copy(); g.apply_translation([0, .29, k * .75]); sc.add_geometry(g, node_name="%s_%d" % (n, k))
    sc.export(sys.argv[1], include_normals=True); print("ok")
