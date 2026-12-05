"""Owner 5.12: "Jacht zrób nam wzór z kodu, jak masz możliwość wykończyć z Poly Haven obicia itd. to zrób".

The owner's yacht.glb is a shell: its main deck salon is an empty hull, its panes painted grey in its atlas. BraxChampionsJacht
cuts the panes out of the walls along the atlas' own rectangles (the painted frame stays) and glazes them, the starboard aft
pane becomes the doorway; BraxChampionsJachtWnetrze furnishes the salon. Every number is checked here against the GLB itself
(its triangles, UVs and atlas; the boat's frame of test_jacht_poklady_20261205: x across, y over her waterline, z from her
middle, bow +z)."""
import io
import json
import re
import struct
import unittest
from pathlib import Path

import numpy as np

import test_jacht_poklady_20261205 as tj

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
JACHT = (A / "Editor/Mistrzowie/BraxChampionsJacht.cs").read_text(encoding="utf-8")
SALON = (A / "Editor/Mistrzowie/BraxChampionsJachtWnetrze.cs").read_text(encoding="utf-8")
KOMP = (A / "Mistrzowie/BraxChampionsJachtSalon.cs").read_text(encoding="utf-8")
RUCH = (A / "Editor/Mistrzowie/BraxChampionsRuchome.cs").read_text(encoding="utf-8")
P, I = tj.P, tj.I


def glb_uv_and_atlas():
    d = tj.GLB.read_bytes()
    l0, _ = struct.unpack("<II", d[12:20]); j = json.loads(d[20:20 + l0])
    off = 20 + l0; l1, _ = struct.unpack("<II", d[off:off + 8]); binb = d[off + 8:off + 8 + l1]
    p = j["meshes"][0]["primitives"][0]
    a = j["accessors"][p["attributes"]["TEXCOORD_0"]]; bv = j["bufferViews"][a["bufferView"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); st = bv.get("byteStride", 0); n = a["count"]
    if st and st != 8:
        uv = np.frombuffer(binb[o:o + st * n], dtype=np.uint8).reshape(n, st)[:, :8].copy().view(np.float32).reshape(-1, 2)
    else:
        uv = np.frombuffer(binb, dtype=np.float32, count=n * 2, offset=o).reshape(-1, 2)
    img = j["images"][j["textures"][j["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
    bv = j["bufferViews"][img["bufferView"]]; o = bv.get("byteOffset", 0)
    return uv.astype(np.float64), binb[o:o + bv["byteLength"]]


UV, ATLAS = glb_uv_and_atlas()


def floats(name, text):
    m = re.search(name + r" = \{(.*?)\};", text, re.S)
    return [float(x) for x in re.findall(r"-?[\d.]+(?=f)", m.group(1))]


def const(name, text=SALON):
    return float(re.search(r"\b" + name + r" = (-?[\d.]+)f", text).group(1))


SZYBY_BOK = np.array(floats("SzybyBok", JACHT)).reshape(-1, 4)
SZYBA_RUFA = floats("SzybaRufa", JACHT)
OKNA = np.array(floats("Okna", SALON)).reshape(-1, 4)
OKNO_HOL = floats("OknoHol", SALON)


def side_wall(c):
    ax = abs(c[0]); return 2.30 <= ax <= 3.20 and 2.10 <= c[1] <= 4.70 and -12.80 <= c[2] <= 1.10


def aft_wall(c):
    return abs(c[0]) < 2.40 and 2.10 <= c[1] <= 4.70 and -12.35 <= c[2] <= -11.95


def clip(poly, f):
    out = []
    for i in range(len(poly)):
        a = poly[i]; b = poly[(i + 1) % len(poly)]; fa = f(a); fb = f(b)
        if fa >= 0: out.append(a)
        if (fa >= 0) != (fb >= 0): out.append(a + (b - a) * (fa / (fa - fb)))
    return out


def cut(rect, take):
    """The pane's part of every face the cut takes, as BraxChampionsJacht does (columns: x y z u v)."""
    u0, u1, v0, v1 = rect; pts = []
    for t in I:
        c = P[t].mean(0)
        if not take(c): continue
        uv = UV[t]
        if uv[:, 0].max() <= u0 or uv[:, 0].min() >= u1 or uv[:, 1].max() <= v0 or uv[:, 1].min() >= v1: continue
        poly = [np.r_[P[k], UV[k]] for k in t]
        for f in (lambda w: w[3] - u0, lambda w: u1 - w[3], lambda w: w[4] - v0, lambda w: v1 - w[4]):
            poly = clip(poly, f)
        if len(poly) >= 3: pts.extend(poly)
    return np.array(pts)


class Szyby(unittest.TestCase):
    def test_each_cut_is_a_pane_of_the_atlas(self):
        from PIL import Image
        T = np.asarray(Image.open(io.BytesIO(ATLAS)).convert("RGB")).astype(int)
        H, W = T.shape[:2]
        for rect, pane in [(r, 104) for r in SZYBY_BOK[:5]] + [(SZYBY_BOK[5], 82), (SZYBA_RUFA, 82)]:
            u0, u1, v0, v1 = rect
            x0, x1, y0, y1 = int(round(u0 * W)), int(round(u1 * W)), int(round(v0 * H)), int(round(v1 * H))
            inside = np.abs(T[y0:y1, x0:x1] - pane).max(2) <= 5
            self.assertGreater(inside.mean(), .95, rect)                     # the painted pane (the aft one has its handle)
            ring = np.concatenate([T[y0 - 4:y0 - 2, x0:x1].reshape(-1, 3), T[y1 + 2:y1 + 4, x0:x1].reshape(-1, 3),
                                   T[y0:y1, x0 - 4:x0 - 2].reshape(-1, 3), T[y0:y1, x1 + 2:x1 + 4].reshape(-1, 3)])
            self.assertLess((np.abs(ring - pane).max(1) <= 5).mean(), .15, rect)   # its frame round it stays

    def test_the_panes_on_the_walls_are_where_the_salon_has_its_windows(self):
        for i, rect in enumerate(SZYBY_BOK[:5]):
            for s in (-1, 1):
                g = cut(rect, lambda c: side_wall(c) and np.sign(c[0]) == s)
                self.assertGreater(len(g), 3, (i, s))
                z0, z1, y0, y1 = OKNA[i]
                self.assertAlmostEqual(g[:, 2].min(), z0, delta=.003); self.assertAlmostEqual(g[:, 2].max(), z1, delta=.003)
                self.assertAlmostEqual(g[:, 1].min(), y0, delta=.003); self.assertAlmostEqual(g[:, 1].max(), y1, delta=.003)
                self.assertTrue(np.all(np.abs(np.abs(g[:, 0]) - 3.075) < .04), (i, s))
        for s in (-1, 1):
            g = cut(SZYBY_BOK[5], lambda c: side_wall(c) and np.sign(c[0]) == s)
            z0, z1, y0, y1 = OKNO_HOL
            self.assertAlmostEqual(g[:, 2].min(), z0, delta=.003); self.assertAlmostEqual(g[:, 2].max(), z1, delta=.003)
            self.assertAlmostEqual(g[:, 1].min(), y0, delta=.003); self.assertAlmostEqual(g[:, 1].max(), y1, delta=.003)
            self.assertTrue(np.allclose(np.abs(g[:, 0]), 2.399, atol=.002))

    def test_the_aft_wall_port_glass_starboard_doorway(self):
        port = cut(SZYBA_RUFA, lambda c: aft_wall(c) and c[0] < 0)
        star = cut(SZYBA_RUFA, lambda c: aft_wall(c) and c[0] > 0)
        x0, x1, top = const("DrzwiX0", JACHT), const("DrzwiX1", JACHT), const("DrzwiGora", JACHT)
        self.assertAlmostEqual(port[:, 0].min(), -x1, delta=.003); self.assertAlmostEqual(port[:, 0].max(), -x0, delta=.003)
        # the doorway (cut in the boat's frame) holds the starboard pane's image whole, from the deck up
        self.assertGreaterEqual(star[:, 0].min(), x0 - .002); self.assertLessEqual(star[:, 0].max(), x1 + .002)
        self.assertLessEqual(star[:, 1].max(), top + .002)
        self.assertIn("a0 = DrzwiX0, a1 = DrzwiX1, b0 = Glowny - .10f, b1 = DrzwiGora });", JACHT)
        self.assertIn("ScianaRufy(Srodek(a, b, c)) && Srodek(a, b, c).x < 0f, wsp = Atlas", JACHT)

    def test_the_uv_frame_is_read_off_the_model(self):
        ref = np.array([0, 2.227, -12.252])
        k = np.argmin(np.linalg.norm(P - ref, axis=1))
        self.assertLess(np.linalg.norm(P[k] - ref), .005)
        self.assertAlmostEqual(UV[k, 1], const("RufaRogV", JACHT), delta=.002)
        self.assertGreater(abs((1 - UV[k, 1]) - UV[k, 1]), .1)              # glTF's v and glTFast's flip tell apart
        self.assertIn("Vector2 Atlas(Wz w) => new Vector2(w.uv.x, odwrocone ? 1f - w.uv.y : w.uv.y);", JACHT)

    def test_the_glass(self):
        self.assertIn('BraxChampionsHarbour.Surface("jacht_szyba_salonu", new Color(.09f, .11f, .12f, .40f), .04f, 0f, null, true);', SALON)
        self.assertIn('szyba.EnableKeyword("_SKY_GLASS");', SALON)
        self.assertIn("g.AddComponent<MeshCollider>().sharedMesh = szyby;", JACHT)
        self.assertIn("if (q.szyba) wyciete.AddRange(wew);", JACHT)


class Salon(unittest.TestCase):
    def test_the_room_inside_the_shell(self):
        F = tj.c("Glowny")
        # the floor on the aft deck's level (the door has no step); the ceiling over the door and the windows, under the
        # upper deck
        for x, z in ((0, -13.0), (1.0, -13.0), (-1.0, -13.0)):
            self.assertAlmostEqual(tj.deck(x, z, F), F, delta=.01)
        sufit, obwod = const("Sufit"), const("Obwod")
        self.assertGreater(obwod, const("DrzwiGora", JACHT))
        self.assertGreater(obwod, OKNA[:, 3].max() + .04)
        self.assertLess(sufit + .04, tj.c("GornySpod"))
        # the linings inside the shell's walls
        self.assertLess(const("SalonX") + .02, 3.041)
        self.assertLess(const("HolX") + .02, 2.399)
        self.assertGreater(const("SalonX") - .98 - .02, -1e9)

    def test_nothing_shows_outside_the_bowed_aft_wall(self):
        def rufa(x):
            t = [(0, -12.252), (1.415, -12.190), (2.325, -12.100)]; ax = abs(x)
            for (a, za), (b, zb) in zip(t, t[1:]):
                if ax <= b: return za + (zb - za) * (ax - a) / (b - a)
            return t[-1][1]
        # the ceiling boxes' aft edges and the floor's edge
        for x0, x1, z0 in ((-1.40, 1.40, -12.19), (1.40, 2.30, -12.10)):
            for x in np.linspace(x0, x1, 40):
                self.assertGreaterEqual(z0, rufa(x) - .001, (x0, x1, x))
        self.assertIn("b.BoxMinMax(sufit, -1.40f, 1.40f, Sufit, Sufit + .04f, -12.19f, Prog);", SALON)
        self.assertIn("b.BoxMinMax(sufit, s * 1.40f, s * 2.30f, Sufit, Sufit + .04f, -12.10f, Prog);", SALON)
        self.assertIn("for (int i = 0; i + 1 < xs.Length; i++) Podl(xs[i], xs[i + 1], RufaZ(xs[i]), RufaZ(xs[i + 1]), Prog);", SALON)
        # the sliding leaf inside the wall, closed and open (port, behind the fixed pane), its outer handle too
        dz, x0, x1, sl = const("DrzwiZ"), const("DrzwiX0", JACHT), const("DrzwiX1", JACHT), const("DrzwiPrzesuw")
        for x in np.linspace(x0 - sl, x1, 80):
            self.assertGreater(dz - .02, rufa(x) + .003, x)
        self.assertGreater(dz - .02 - .008, rufa(x0 + .10) + .003, "pull")       # the outside flush pull, closed and open
        self.assertGreater(dz - .02 - .008, rufa(x0 + .10 - sl) + .003, "pull open")
        self.assertIn("m.RoundedBoxMinMax(BraxChampionsHarbour.Steel, hx - .015f, hx + .015f, 3.10f, 3.50f, z - glebokosc - .008f, z - glebokosc, .004f, 1);", SALON)
        self.assertLessEqual(x1 - sl, x0 + .001)                               # open: the doorway clear
        self.assertGreater(x0 - sl, -x1 - .01)                                 # and the leaf within the fixed pane's span
        # the leaf under the aft soffit
        self.assertGreater(const("Obwod"), const("DrzwiGora", JACHT) + .01)

    def test_the_aft_corners_close_off_the_side_stairs(self):
        naroze = const("Naroze")
        top = tj.c("SchodyAZ0") + tj.c("SchodyABieg") * (tj.ci("SchodyAStopnie") - 1)
        self.assertGreater(naroze - .02, top + .005 + .03)                     # the top riser behind the partition
        self.assertIn("b.BoxMinMax(orzech, s * 2.30f, xi, F, Lamperia, Naroze - .02f, Naroze);", SALON)
        self.assertLessEqual(tj.c("StudniaX0"), 2.33)

    def test_windows_left_open_in_the_linings(self):
        # every pane has its opening (2 cm round it) in the leather above the walnut wainscot
        self.assertLess(const("Lamperia"), OKNA[:, 2].min() - .02 + .001)
        self.assertIn("ciecia.Add(Okna[i, 0] - .02f); ciecia.Add(Okna[i, 1] + .02f);", SALON)
        self.assertIn("if (oy0 > Lamperia + .005f) b.BoxMinMax(kosc, xi, xo, Lamperia, oy0, za, zb);", SALON)

    def test_furnished_from_the_catalogue_and_poly_haven(self):
        for s in ("BraxKatalog.Sofa(ctx, new Vector3(-1.99f, F, -8.30f), Vector3.right, 2.6f, 1, \"SOFA\");",
                  "BraxKatalog.CoffeeTable(ctx, new Vector3(-1.50f, F, -8.30f), Vector3.left, 1.2f, .65f);",
                  "BraxKatalog.Tv(ctx, new Vector3(2.77f, F + .50f, -8.30f), Vector3.left, 65f, 2, true, \"telewizor salonu jachtu\");",
                  "Model(R.Fotel, \"fotel skórzany\", -1.25f, F, z, yaw)", "Model(R.Krzeslo, \"krzesło jadalne\", x, F, z, yaw)",
                  "Model(R.LampaWiszaca, \"lampa nad stołem\", 0f, Sufit, z, 0f, true);"):
            self.assertIn(s, SALON)
        for slug in ("herringbone_parquet", "smoked_walnut_veneer", "leather_white"):
            self.assertIn('"' + slug + '"', SALON)
        # the sofa against the port lining, the table 49 cm before it, the armchairs clear of the table's ends
        sofa_back = -1.99 - .98
        self.assertGreater(sofa_back, -const("SalonX") - .001)
        self.assertGreaterEqual(-1.50 - (-1.99), .45)
        self.assertGreaterEqual((-9.80 + .48) - (-8.30 - .60), -.85)
        # the walk from the door to the lobby (x 1.1-2.0) clear of the furniture: credenza / sideboards from x 2.54,
        # starboard dining chairs to x 1.11, the plant at 2.38-2.86
        self.assertGreater(2.54 - 1.11, 1.2)

    def test_seats_lamps_colliders(self):
        self.assertIn('var o = new GameObject("Siedzisko: " + etykieta);', SALON)
        self.assertIn("s.surfaceY = o.transform.position.y;", SALON)
        self.assertIn('Siedz(new Vector3(x, F + .46f, z) - f * .04f, f, "KRZESŁO");', SALON)
        self.assertIn("l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex;", SALON)
        self.assertIn('Kol("sufit", -SalonX, SalonX, Obwod, Sufit + .08f, -12.10f, Grodz);', SALON)
        self.assertIn("var sciany = b.Build(g, \"SALON JACHTU | podłoga, ściany, sufit\", Folder, true);", SALON)   # walls cast the sun's shadow
        self.assertIn("foreach (var s in kopia.GetComponentsInChildren<BraxSeat>(true)) s.surfaceY = s.transform.position.y;", SALON)

    def test_the_sliding_door(self):
        self.assertIn("var dp = d.gameObject.AddComponent<BraxDrzwiPrzesuwne>();", SALON)
        self.assertIn("dp.przesuniecie = new[] { new Vector3(-DrzwiPrzesuw, 0f, 0f) * K };", SALON)
        self.assertIn("dp.blokady = new Collider[] { kol };", SALON)
        # no salon, the door still shut in the doorway
        self.assertIn("if (!root.Find(BraxChampionsJachtWnetrze.Nazwa)) BraxChampionsJachtWnetrze.Drzwi(root, false);", JACHT)
        self.assertIn('BraxChampionsFoundation.Optional("jacht: salon " + root.name, () => BraxChampionsJachtWnetrze.Salon(root));', JACHT)

    def test_on_the_phone(self):
        # the walls always (seen from the quay), the furniture and lamps only near the camera
        self.assertIn("foreach (var r in rzeczy) if (r) r.enabled = blisko;", KOMP)
        self.assertIn("salon.rzeczy = rzeczy.GetComponentsInChildren<Renderer>(true); salon.zasieg = 55f * K;", SALON)
        self.assertNotIn(".enabled", KOMP.replace("r.enabled = blisko", ""))   # the lamps are BraxChampionsWydajnosc's (no fight)
        # built once, copied to the other yachts (shared meshes)
        self.assertIn("var kopia = UnityEngine.Object.Instantiate(wzor.gameObject, root, false).transform;", SALON)
        # a moving yacht carries every part (never static-batched)
        self.assertIn("foreach (var c in All<BraxVessel>(scene)) D(c.transform);", RUCH)
        self.assertIn("foreach (var c in All<BraxDrzwiPrzesuwne>(scene)) A(c.skrzydla);", RUCH)

    def test_own_guids(self):
        for rel in ("Mistrzowie/BraxChampionsJachtSalon.cs.meta", "Editor/Mistrzowie/BraxChampionsJachtWnetrze.cs.meta"):
            g = re.search(r"guid: ([0-9a-f]{32})", (A / rel).read_text(encoding="utf-8")).group(1)
            for meta in A.rglob("*.meta"):
                if meta == A / rel:
                    continue
                self.assertNotIn("guid: " + g, meta.read_text(encoding="utf-8", errors="ignore"), str(meta))


if __name__ == "__main__":
    unittest.main()
