"""Check the swim platform, walking route and helm against the owner's actual boat triangles."""
import json
import struct
import unittest
from pathlib import Path

import numpy as np

from test_jacht_poklady_20261205 import K, c, ray

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city/Assets"
RIVA = ASSETS / "Source/HarborBeach/Models/bateau_riva_boat.glb"
HARBOUR = (ASSETS / "Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text()
WATER = (ASSETS / "Mistrzowie/BraxChampionsWater.cs").read_text()
VESSEL = (ASSETS / "Claude/BraxVessel.cs").read_text()


def riva_triangles():
    raw = RIVA.read_bytes()
    json_size = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + json_size])
    binary = raw[28 + json_size:]

    def values(index):
        a = doc["accessors"][index]
        v = doc["bufferViews"][a["bufferView"]]
        channels = {"VEC3": 3, "SCALAR": 1}[a["type"]]
        dtype = np.dtype({5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]])
        return np.ndarray((a["count"], channels), buffer=binary, dtype=dtype,
                          strides=(v.get("byteStride", dtype.itemsize * channels), dtype.itemsize),
                          offset=v.get("byteOffset", 0) + a.get("byteOffset", 0))

    bounds, walkable = [], []

    def visit(i, parent):
        node = doc["nodes"][i]
        world = parent @ np.array(node.get("matrix", np.eye(4).flatten())).reshape(4, 4).T
        if "mesh" in node:
            for part in doc["meshes"][node["mesh"]]["primitives"]:
                p = values(part["attributes"]["POSITION"])
                lo, hi = p.min(0), p.max(0)
                corners = [[x, y, z, 1] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]
                bounds.extend((np.array(corners) @ world.T)[:, :3])
                name = node["name"].lower()
                if "marchepied" in name or name.startswith("pont") or "coque__bois" in name:
                    points = (np.c_[p, np.ones(len(p))] @ world.T)[:, :3]
                    walkable.extend(points[values(part["indices"]).reshape(-1, 3)])
        for child in node.get("children", []):
            visit(child, world)

    for root in doc["scenes"][0]["nodes"]:
        visit(root, np.eye(4))
    lo, hi = np.min(bounds, axis=0), np.max(bounds, axis=0)
    center = (lo + hi) / 2
    center[1] = lo[1] + .17 * (hi[1] - lo[1])
    triangles = (np.array(walkable) - center) * (8.5 / (hi[2] - lo[2]))
    triangles[:, :, 0] *= -1
    return triangles[:, [0, 2, 1]]


class BoatAccess(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        vertices = riva_triangles()
        cls.a, cls.e1, cls.e2 = vertices[:, 0], vertices[:, 1] - vertices[:, 0], vertices[:, 2] - vertices[:, 0]
        normal = np.cross(cls.e1, cls.e2)
        cls.up = normal[:, 1] / np.maximum(np.linalg.norm(normal, axis=1), 1e-12)
        cls.det = cls.e1[:, 0]*cls.e2[:, 2] - cls.e1[:, 2]*cls.e2[:, 0]

    def surface(self, x, z, expected):
        dx, dz = x-self.a[:, 0], z-self.a[:, 2]
        det = np.where(abs(self.det)>1e-12, self.det, 1)
        u = (dx*self.e2[:, 2] - dz*self.e2[:, 0])/det
        v = (self.e1[:, 0]*dz - self.e1[:, 2]*dx)/det
        sel = (abs(self.det)>1e-12) & (u >= 0) & (v >= 0) & (u+v <= 1) & (self.up >= .68)
        ys = self.a[:, 1] + u*self.e1[:, 1] + v*self.e2[:, 1]
        hits = list(zip(ys[sel], self.up[sel]))
        self.assertTrue(hits, (x,z,expected))
        return min(hits, key=lambda h: abs(h[0]-expected))

    def test_riva_two_landings_and_walkable_helm_exit(self):
        self.assertIn("new Vector3(-.47f,.239f,-4.12f) * K", HARBOUR)
        self.assertIn("vessel.odsuniecieDrabinki = .17f * K", HARBOUR)
        self.assertIn("new Vector3(1.065f,.885f,0f) * K", HARBOUR)
        self.assertIn("vessel.wGlabPlatformy = .10f * K", HARBOUR)
        self.assertIn("local.z = vessel.waterLip.z + vessel.wGlabPlatformy", WATER)
        self.assertGreater(-3.73 - (-4.02), .35/K)
        for x,z,height in ((-.47, -4.02, .239), (.47, -4.02, .239), (1.065,0,.885)):
            y, ny = self.surface(x,z,height)
            self.assertAlmostEqual(y,height,delta=.025)
            self.assertGreater(ny,.98)

    def test_yacht_two_landings_and_flybridge_helm_exit(self):
        for x,z,height in ((-1.15,-20.10+.50/K,c("Platforma")), (1.15,-20.10+.50/K,c("Platforma")),
                           (.80,c("FotelZ"),c("Fly"))):
            hits = [(y,n) for y,n in ray(x,z) if n>=.68]
            self.assertTrue(hits)
            y,n=min(hits,key=lambda h:abs(h[0]-height))
            self.assertAlmostEqual(y,height,delta=.025)
            self.assertGreater(n,.98)

    def test_from_riva_stern_to_the_wheel_on_foot(self):
        self.assertIn("new Vector3(.38f,.425f,-3.59f)",HARBOUR)
        self.assertIn("new Vector3(.68f,.05f,.28f)",HARBOUR)
        self.assertIn("tread.size=size*K",HARBOUR)
        # Continuous route on the source side deck. The visible intermediate
        # tread bridges the transom, within Brax's actual 0.36-unit stepOffset.
        waypoints = [( .47,-3.75,.245), (.38,-3.70,.245), (.35,-3.50,.65),
                     (.40,-3.35,.70),(.48,-3.10,.75),(.62,-2.7,.79),(.73,-2.4,.80),
                     (.79,-2.0,.82),(.86,-1.5,.83),(.94,-1,.85),(.99,-.5,.86),(1.065,0,.885)]
        previous=None
        for (xa,za,ya),(xb,zb,yb) in zip(waypoints,waypoints[1:]):
            for f in np.linspace(0,1,11):
                x,z,want=xa+(xb-xa)*f,za+(zb-za)*f,ya+(yb-ya)*f
                if .04<=x<=.72 and -3.73<=z<=-3.45:
                    hits=[(.45,1.)]
                    # The upper deck itself overlaps the front of the tread.
                    try:
                        hits.append(self.surface(x,z,want))
                    except AssertionError:
                        pass
                    y,n=max(hits,key=lambda h:h[0])
                else:
                    y,n=self.surface(x,z,want)
                if previous is not None:
                    self.assertLessEqual(abs(y-previous)*K,.36,(x,z,y,previous))
                self.assertGreaterEqual(n,.68)
                previous=y

    def test_touch_buttons_dispatch_same_commands_and_require_real_deck(self):
        ui=(ASSETS/"Claude/BraxTouchControls.cs").read_text()
        player=(ASSETS/"BraxGymPlayer.cs").read_text()
        self.assertIn('Polecenie("action", PAkcja)',ui)
        self.assertIn('b == PKop ? "kick" : "jump"',ui)
        self.assertIn('best = PSkok',ui)
        self.assertIn('player.gameObject.SendMessage("Command", key',ui)
        self.assertIn('waterMotion.TryAction(key)', player)
        self.assertIn('PodpartaLodz() == v', WATER)
        self.assertIn('GetComponentInParent<BraxVessel>()',WATER)
        self.assertIn('StrefaMorza(end)', WATER)
        self.assertIn('hamowanie=true',VESSEL)


if __name__ == "__main__":
    unittest.main()
