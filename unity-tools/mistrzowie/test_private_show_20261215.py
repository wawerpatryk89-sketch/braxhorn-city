"""B2 asset integrity, importer inputs and authored animation/door contracts. No Unity or network."""
import hashlib
import json
from pathlib import Path
import struct
import unittest
import install_owner_media as media

ROOT = media.ROOT
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
SRC = media.WAWER_TARGET
RUNTIME = (RT / "BraxChampionsPrivateShow.cs").read_text()
BUILD = (ED / "BraxChampionsPrivateShowBuild.cs").read_text()


# Preserve asset numbers across updates, including the existing dialogue IDs.
CAST = {1: "WAWER_Tancerka_01", 2: "WAWER_Tancerka_02", 3: "WAWER_Tancerka_03", 4: "WAWER_Boss"}
POLE = ("Gift_Pole", "Gift_Pole_Hook", "Gift_Pole_Fan", "Gift_Pole_Slide", "Gift_Pole_HipCircle", "Gift_Pole_Alternating", "Gift_Pole_Straddle", "Gift_Pole_Scissors", "Gift_Pole_Double", "Gift_Pole_Swan")
CAGE = ("Cage_TripleDip", "Cage_Rhythm", "Cage_Sway", "Cage_Twist", "Cage_Hair_Wave", "Cage_Profile", "Cage_Knee_Rise")
LINES = {1: (1, 2, 7), 2: (3, 4), 3: (5, 6, 8), 4: (9, 10, 11)}


def actor_path(n):
    return SRC / "Models" / (CAST[n] + (".glb" if n == 4 else "_Animacje.glb"))


class B2Assets(unittest.TestCase):
    def test_every_file_has_a_stable_import_guid_and_exact_manifest_entry(self):
        expected = {"Models/" + f + ".glb" for f in (
            "BRAXHORN_Prezent_B2_Lid40_OpenHoldClose", "BRAXHORN_Private_Audio_Full",
            "BRAXHORN_Tablica_Patryk_W", "WAWER_Cage", "WAWER_Marble_Table", "WAWER_Pole",
            "WAWER_Small_Dance_Stage_Animated", "sofa_burgundy_gold")}
        expected |= {actor_path(n).relative_to(SRC).as_posix() for n in CAST}
        expected |= {f"Audio/WAWER_Muzyka_0{i}_Unity.ogg" for i in (1, 2)}
        expected.add("Audio/WAWER_B2_Sub_Unity.ogg")
        expected |= {f"Voice/B2_{i:02d}{ext}" for lines in LINES.values() for i in lines
                     for ext in (".ogg", ".bytes", "_Gest.bytes")}
        expected |= {f"Voice/B2_Face_{n:02d}.png" for n in CAST}
        seen, guids = set(), set()
        for name in (media.WAWER_B2, media.WAWER_SHOW):
            pack = media.PACKS / name
            manifest = json.loads((pack / "manifest.json").read_text())
            self.assertEqual(manifest["recipientCertificateSha256"], media.sha256(pack / "recipient.crt"))
            self.assertEqual(manifest["staging"], str(SRC.relative_to(ROOT)))
            for rel, digest in manifest["files"].items():
                self.assertNotIn(rel, seen)
                seen.add(rel)
                meta = (SRC / (rel + ".meta")).read_text()
                guid = meta.split("guid: ")[1].split()[0]
                self.assertRegex(guid, "^[a-f0-9]{32}$")
                self.assertNotIn(guid, guids)
                guids.add(guid)
                if (SRC / rel).is_file():
                    self.assertEqual(media.sha256(SRC / rel), digest, rel)
        self.assertEqual(seen, expected)

    def test_no_gallery_and_the_dedication_is_lit(self):
        source = (ED / "BraxChampionsPrivateOwnerAssets.cs").read_text()
        room = (ED / "BraxChampionsKasynoPrivateFurniture.cs").read_text()
        self.assertNotIn("Poster_", source)
        self.assertNotIn("PrivateOwnerGallery", room)
        self.assertIn("PrivateOwnerPlaque(room, floor)", room)
        self.assertIn('PrivateOwnerSource("BRAXHORN_Tablica_Patryk_W")', source)
        self.assertIn("podświetlenie tablicy Patryk W.", source)

    def test_stage_has_only_original_backdrop_and_keeps_all_curtain_clips(self):
        path = SRC / "Models/WAWER_Small_Dance_Stage_Animated.glb"
        if not path.is_file():
            self.skipTest("decrypted stage needed")
        data = path.read_bytes()
        size = struct.unpack_from("<I", data, 12)[0]
        g = json.loads(data[20:20+size])
        murals = [node for node in g["nodes"] if node.get("name") == "Stage_Mural__mural"]
        self.assertEqual(len(murals), 1)
        primitive = g["meshes"][murals[0]["mesh"]]["primitives"][0]
        material = g["materials"][primitive["material"]]
        tex = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
        im = g["images"][g["textures"][tex]["source"]]
        self.assertEqual(im["name"], "BRAXHORN_GO_GO_Plakat_Oryginal")
        buf = g["bufferViews"][im["bufferView"]]
        offset = 20 + size + 8 + buf.get("byteOffset", 0)
        pixels = data[offset:offset + buf["byteLength"]]
        self.assertEqual(hashlib.sha256(pixels).hexdigest(), "e7d49da7b760f71b4066065ea4e70ca3367f8b614cc2e01daeecd6fb3d16ed6c")
        self.assertEqual({a["name"] for a in g["animations"]}, {"Curtain_Open", "Curtain_Close", "Hold_Open"})
        self.assertEqual(len(g["images"]), 10)

    def test_encrypted_chunks_are_in_order(self):
        for name in (media.WAWER_B2, media.WAWER_SHOW):
            pack = media.PACKS / name
            m = json.loads((pack / "manifest.json").read_text())
            if not any(pack.glob("*.cms")):
                self.skipTest("encrypted chunks omitted by sparse checkout")
            total = hashlib.sha256()
            for i, part in enumerate(m["parts"]):
                self.assertEqual(part["name"], f"part-{i:03}.cms")
                data = (pack / part["name"]).read_bytes()
                self.assertEqual(len(data), part["bytes"])
                self.assertEqual(hashlib.sha256(data).hexdigest(), part["sha256"])
                total.update(data)
            self.assertEqual(total.hexdigest(), m["cmsSha256"])

    def test_imported_cast_has_facial_targets_and_real_clips(self):
        if not (SRC / "Models/WAWER_Cage.glb").is_file():
            self.skipTest("decrypted assets needed")
        clips_by_actor = {
            1: {"Idle_Club", "Gift_Reveal", "Floor_Dance", "Gift_To_Pole", *POLE},
            2: set(POLE),
            3: {"Idle_Club", "Cage_Enter_Close", *CAGE},
            4: {"Boss_Idle", "Boss_Walk", "Boss_Sit", "Boss_Seated", "Boss_Turn_90", "Boss_Step",
                "Boss_Drink_Stand", "Boss_Drink_Sit", "Boss_Talk", "Boss_Talk_Sit"},
        }
        for n, required in clips_by_actor.items():
            path = actor_path(n)
            with path.open("rb") as f:
                magic, version, _, size, chunk = struct.unpack("<4sIII4s", f.read(20))
                self.assertEqual((magic, version, chunk), (b"glTF", 2, b"JSON"))
                glb = json.loads(f.read(size))
            clips = {a["name"]: a for a in glb["animations"]}
            self.assertTrue(required.issubset(clips))
            for clip in required:
                self.assertGreater(len(clips[clip]["channels"]), 40)
            nodes = {node["name"]: node for node in glb["nodes"]}
            if n == 4:
                glass = nodes["WAWER_Whisky"]
                self.assertEqual(glass["skin"], nodes["WAWER_Boss_Body"]["skin"])
                self.assertGreaterEqual(len(glb["meshes"][glass["mesh"]]["primitives"]), 3)
            actor = nodes[CAST[n] + "_Body"]
            mesh = glb["meshes"][actor["mesh"]]
            self.assertEqual(mesh["extras"]["targetNames"], ["BraxJaw", "BraxRound"])
            self.assertEqual(mesh["weights"], [0., 0.])
            self.assertEqual(len(glb["skins"][actor["skin"]]["joints"]), {1: 65, 2: 65, 3: 52, 4: 69}[n])
            for side in ("Left", "Right"):
                self.assertTrue(any(key.endswith(side + "Foot") for key in nodes))
                if n == 1:  # The supplied Meshy model already includes its shoes.
                    self.assertTrue(any(side in key and "Szpilka" in key for key in nodes))
            for primitive in mesh["primitives"]:
                attrs = primitive["attributes"]
                count = glb["accessors"][attrs["POSITION"]]["count"]
                self.assertEqual(glb["accessors"][attrs["TEXCOORD_1"]]["count"], count)
                self.assertEqual(len(primitive["targets"]), 2)
                for target in primitive["targets"]:
                    acc = glb["accessors"][target["POSITION"]]
                    self.assertEqual(acc["count"], count)
                    self.assertTrue(any(a != b for a, b in zip(acc["min"], acc["max"])))
            atlas = (SRC / f"Voice/B2_Face_{n:02d}.png").read_bytes()
            self.assertEqual(atlas[:8], bytes.fromhex("89504e470d0a1a0a"))
            self.assertEqual(struct.unpack_from(">IIBB", atlas, 16), (2048, 1024, 8, 6))
            for j in LINES[n]:
                self.assertEqual((SRC / f"Voice/B2_{j:02d}.ogg").read_bytes()[:4], b"OggS")
                frames = (SRC / f"Voice/B2_{j:02d}.bytes").read_bytes()
                gestures = (SRC / f"Voice/B2_{j:02d}_Gest.bytes").read_bytes()
                self.assertEqual(len(frames) % 2, 0)
                self.assertEqual(len(gestures) % 3, 0)
                self.assertLess(abs(len(frames) / 100 - len(gestures) / 90), .04)
                self.assertGreater(max(frames[::2]), 45)
                self.assertGreater(max(frames[1::2]), 10)
                self.assertNotEqual(min(gestures), max(gestures))

    def test_performers_and_owner_keep_the_source_albedos(self):
        expected = {
            1: "7ac8f5d7334c9455cded1c3775e05421dceca3a1e3e2e884176f81485e9227be",
            2: "4999013fe7799eacc7ca50d302920b482f0e8f0626e118f6517438ca4dbcf725",
            3: "0179363f6ff9b7ac3a051272e4f86b9fb9eadde35a22dfa131537076f0f735d9",
            4: "3a574d3ef49365a0b3bdf60476a4f114a65e2ff0b5a6b93fdeaa0a0f6c0d31d1",
        }
        for i, digest in expected.items():
            path = actor_path(i)
            if not path.is_file():
                self.skipTest("decrypted actors needed")
            data = path.read_bytes()
            size = struct.unpack_from("<I", data, 12)[0]
            g = json.loads(data[20:20 + size])
            node = next(n for n in g["nodes"] if n["name"] == CAST[i] + "_Body")
            prim = g["meshes"][node["mesh"]]["primitives"][0]
            pbr = g["materials"][prim["material"]]["pbrMetallicRoughness"]
            src = g["textures"][pbr["baseColorTexture"]["index"]]["source"]
            view = g["bufferViews"][g["images"][src]["bufferView"]]
            offset = size + 28 + view.get("byteOffset", 0)
            actual = hashlib.sha256(data[offset:offset + view["byteLength"]]).hexdigest()
            self.assertEqual(actual, digest)

    def test_no_wrist_or_elbow_flip_during_regrip(self):
        # q and -q represent the same pose. Check sign-independent local angular steps
        # on the authored 30 and 60 Hz tracks, including the door pull and the pole release.
        import math
        for i in CAST:
            path = actor_path(i)
            if not path.is_file():
                self.skipTest("decrypted actors needed")
            blob = path.read_bytes()
            size = struct.unpack_from("<I", blob, 12)[0]
            doc = json.loads(blob[20:20+size])
            for clip in doc["animations"]:
                if clip["name"] == "Idle_Club":
                    continue
                checked = set()
                for channel in clip["channels"]:
                    target = channel["target"]
                    node = doc["nodes"][target["node"]]["name"].split(":")[-1]
                    if target["path"] != "rotation" or not node.endswith(("ForeArm", "Hand")):
                        continue
                    checked.add(node)
                    sampler = clip["samplers"][channel["sampler"]]
                    acc = doc["accessors"][sampler["output"]]
                    self.assertEqual((acc["componentType"], acc["type"]), (5126, "VEC4"))
                    view = doc["bufferViews"][acc["bufferView"]]
                    start = 28 + size + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
                    last = None
                    for k in range(acc["count"]):
                        quat = struct.unpack_from("<4f", blob, start + k * view.get("byteStride", 16))
                        self.assertAlmostEqual(sum(x*x for x in quat), 1., places=4)
                        if last is not None:
                            dot = abs(sum(x*y for x, y in zip(last, quat)))
                            self.assertGreater(dot, math.cos(math.radians(40) / 2), (clip["name"], node, k))
                        last = quat
                self.assertEqual(checked, {"LeftHand", "RightHand", "LeftForeArm", "RightForeArm"})


    def test_dance_ranges_against_rest_and_duration(self):
        """Reject wrist reversals, unstable ankle rotations and unintended clip trimming."""
        import math
        for n, labels, ticks in ((1, POLE, (400, 280, 248, 340, 498, 554, 278, 218, 252, 322)),
                                 (3, ("Cage_Enter_Close",) + CAGE, (588, 1052, 480, 548, 490, 492, 528, 510))):
            path = actor_path(n)
            if not path.is_file():
                self.skipTest("decrypted actors needed")
            blob = path.read_bytes()
            size = struct.unpack_from("<I", blob, 12)[0]
            doc = json.loads(blob[20:20+size])
            def rows(idx, fmt):
                a = doc["accessors"][idx]
                v = doc["bufferViews"][a["bufferView"]]
                off = 28 + size + v.get("byteOffset", 0) + a.get("byteOffset", 0)
                stride = v.get("byteStride", struct.calcsize(fmt))
                return [struct.unpack_from(fmt, blob, off + stride*i) for i in range(a["count"])]
            clips = {c["name"]:c for c in doc["animations"]}
            self.assertEqual(len(labels), len(ticks))
            for label, frames in zip(labels, ticks):
                clip = clips[label]
                found = set()
                for ch in clip["channels"]:
                    target = ch["target"]
                    node = doc["nodes"][target["node"]]
                    joint = node["name"].split(":")[-1]
                    if target["path"] != "rotation" or joint not in ("LeftHand","RightHand","LeftFoot","RightFoot"):
                        continue
                    found.add(joint)
                    sam = clip["samplers"][ch["sampler"]]
                    self.assertAlmostEqual(rows(sam["input"], "<f")[-1][0], frames/60, places=5)
                    base = node.get("rotation", [0,0,0,1])
                    limit = (70 if n == 1 else 61) if joint.endswith("Hand") else (75 if label == "Gift_Pole_Slide" else 45)
                    if label == "Cage_Sway" and joint.endswith("Hand"):
                        limit = 40
                    for k, q in enumerate(rows(sam["output"], "<4f")):
                        dot = abs(sum(a*b for a,b in zip(q, base)))
                        self.assertGreater(dot, math.cos(math.radians(limit)/2), (label,joint,k))
                self.assertEqual(len(found), 4)

    def test_whisky_wrist_alignment_and_rigid_nails(self):
        import math
        if not actor_path(4).is_file():
            self.skipTest("decrypted actors needed")
        data = actor_path(4).read_bytes()
        length = struct.unpack_from("<I", data, 12)[0]
        doc = json.loads(data[20:20 + length])
        nodes = doc["nodes"]
        ids = {node["name"].split(":")[-1]: i for i, node in enumerate(nodes)}

        def vectors(index):
            acc = doc["accessors"][index]
            self.assertEqual(acc["type"], "VEC4")
            fmt = "<4" + {5121: "B", 5123: "H", 5126: "f"}[acc["componentType"]]
            view = doc["bufferViews"][acc["bufferView"]]
            start = 28 + length + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
            stride = view.get("byteStride", struct.calcsize(fmt))
            return [struct.unpack_from(fmt, data, start + i*stride) for i in range(acc["count"])]

        nails = nodes[ids["WAWER_Nails"]]
        self.assertEqual(nails["skin"], nodes[ids["WAWER_Boss_Body"]]["skin"])
        joints = doc["skins"][nails["skin"]]["joints"]
        attrs = doc["meshes"][nails["mesh"]]["primitives"][0]["attributes"]
        bone_ids = {joints[v[0]] for v in vectors(attrs["JOINTS_0"])}
        self.assertEqual(bone_ids, {ids[side + "Hand" + finger + "3"] for side in ("Left", "Right")
                                    for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky")})
        self.assertTrue(all(w == (1., 0., 0., 0.) for w in vectors(attrs["WEIGHTS_0"])))

        # Measure the forearm and the ray to the middle knuckle in forearm space.
        def cross(a, b):
            x, y, z = a
            i, j, k = b
            return (y*k-z*j, z*i-x*k, x*j-y*i)

        clips = {a["name"]: a for a in doc["animations"]}
        for clip_name, limit in (("Boss_Drink_Stand", 10), ("Boss_Drink_Sit", 23)):
            anim = clips[clip_name]
            for side in ("Left", "Right"):
                wrist = ids[side + "Hand"]
                arm = nodes[wrist]["translation"]
                finger = nodes[ids[side + "HandMiddle1"]]["translation"]
                channel = next(ch for ch in anim["channels"]
                               if ch["target"] == {"node": wrist, "path": "rotation"})
                samples = vectors(anim["samplers"][channel["sampler"]]["output"])
                self.assertGreater(len(samples), 150)
                for i, (x, y, z, w) in enumerate(samples):
                    v = x, y, z
                    d = cross(v, finger)
                    palm = [a+2*(w*b+c) for a, b, c in zip(finger, d, cross(v, d))]
                    dot = sum(a*b for a, b in zip(arm, palm)) / (math.hypot(*arm)*math.hypot(*palm))
                    bound = limit if side == "Left" else 38
                    self.assertGreater(dot, math.cos(math.radians(bound)), (clip_name, side, i))

    def test_pole_flow_orbits_and_lands_without_a_reset(self):
        import math
        path = actor_path(1)
        if not path.is_file():
            self.skipTest("decrypted actors needed")
        blob = path.read_bytes()
        size = struct.unpack_from("<I", blob, 12)[0]
        doc = json.loads(blob[20:20+size])
        clips = {a["name"]: a for a in doc["animations"]}
        hips = next(i for i, node in enumerate(doc["nodes"]) if node["name"].endswith(":Hips"))
        def samples(sampler, key, fmt):
            acc = doc["accessors"][sampler[key]]
            self.assertEqual(acc["componentType"], 5126)
            view = doc["bufferViews"][acc["bufferView"]]
            start = 28 + size + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
            stride = view.get("byteStride", struct.calcsize(fmt))
            return [struct.unpack_from(fmt, blob, start + i * stride) for i in range(acc["count"])]

        root = next(node for node in doc["nodes"] if hips in node.get("children", ()))
        scale = root["scale"][0]
        self.assertEqual(root["scale"], [scale]*3)
        self.assertEqual(root["translation"][::2], [0.,0.])
        elapsed = 0.
        for label, orbits in zip(POLE, (1, 1, 0, 0, .074, 0, .936, -1, 2, -1)):
            flow = clips[label]
            track = next(c for c in flow["channels"] if c["target"] == {"node": hips, "path": "translation"})
            sampler = flow["samplers"][track["sampler"]]
            times = [time for time, in samples(sampler, "input", "<f")]
            points = samples(sampler, "output", "<3f")
            self.assertEqual(len(points), len(times))
            self.assertGreater(len(points), 120)
            self.assertAlmostEqual(times[0], 0.)
            elapsed += times[-1]
            turns = 0.
            for k, (p, q) in enumerate(zip(points, points[1:])):
                self.assertAlmostEqual(times[k+1] - times[k], 1/60, places=5)
                # Check physical hip-to-axis distance. The alternating lifts
                # and full split move closer while maintaining shoe clearance.
                radius = math.hypot(p[0], p[2])
                self.assertGreater(radius * scale, .24)
                if label not in ("Gift_Pole_Alternating", "Gift_Pole_Straddle"):
                    self.assertGreater(radius, .16)
                self.assertLess(math.dist(p, q), .039)
                turns += math.atan2(p[0]*q[2] - p[2]*q[0], p[0]*q[0] + p[2]*q[2])
            self.assertAlmostEqual(turns / math.tau, orbits, delta=.030, msg=label)
            if label == "Gift_Pole_Slide":
                self.assertGreater(max(p[1] for p in points) - min(p[1] for p in points), .22)
        self.assertAlmostEqual(elapsed, 3390 / 60, delta=1/60)

    def test_gift_waits_in_a_squat_then_stands_before_walking(self):
        """Evaluate root + hip motion in metres relative to the gift deck."""
        path = SRC / "Models/WAWER_Tancerka_01_Animacje.glb"
        if not path.is_file():
            self.skipTest("decrypted gift performer needed")
        data = path.read_bytes()
        size = struct.unpack_from("<I", data, 12)[0]
        doc = json.loads(data[20:20+size])
        reveal = next(a for a in doc["animations"] if a["name"] == "Gift_Reveal")

        def read(index, fmt):
            acc = doc["accessors"][index]
            view = doc["bufferViews"][acc["bufferView"]]
            offset = 28 + size + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
            stride = view.get("byteStride", struct.calcsize(fmt))
            return [struct.unpack_from(fmt, data, offset+i*stride) for i in range(acc["count"])]

        def motion(node):
            channel = next(c for c in reveal["channels"] if c["target"] == {"node": node, "path": "translation"})
            sampler = reveal["samplers"][channel["sampler"]]
            return read(sampler["input"], "<f"), read(sampler["output"], "<3f")

        rig = next(i for i, n in enumerate(doc["nodes"]) if n["name"] == "WAWER_Tancerka_01_Rig")
        hip = next(i for i in doc["nodes"][rig]["children"] if doc["nodes"][i]["name"].endswith(":Hips"))
        times, roots = motion(rig)
        hip_times, hips = motion(hip)
        self.assertEqual(times, hip_times)
        scale = doc["nodes"][rig]["scale"]
        self.assertEqual(doc["nodes"][rig].get("rotation", [0, 0, 0, 1]), [0, 0, 0, 1])
        points = [(t, root[1]+p[1]*scale[1], root[2]+p[2]*scale[2])
                  for (t,), root, p in zip(times, roots, hips)]
        self.assertGreater(len(points), 145)
        self.assertLess(max(y for t, y, z in points if t <= 2.81), .43)  # front fully down at 2.8 s
        self.assertLess(max(abs(z) for t, y, z in points if t < 4.7), .21)
        standing = [(y, z) for t, y, z in points if 4.4 <= t <= 4.8]
        self.assertGreater(len(standing), 9)
        self.assertTrue(all(y > .97 and abs(z) < .05 for y, z in standing))
        self.assertGreater(points[-1][2], 2.6)
        self.assertLess(max(abs(a[1]-b[1]) for a, b in zip(points, points[1:])), .035)

    def test_dance_loops_and_entries_are_pose_continuous(self):
        if not (SRC / "Models/WAWER_Cage.glb").is_file():
            self.skipTest("decrypted assets needed")
        for i, labels in ((1, ["Floor_Dance"]), (1, POLE),
                          (3, CAGE)):
            blob = (SRC / f"Models/WAWER_Tancerka_0{i}_Animacje.glb").read_bytes()
            n = struct.unpack_from("<I", blob, 12)[0]
            glb = json.loads(blob[20:20+n])
            animations = {a["name"]: a for a in glb["animations"]}

            def pose(label, end):
                a = animations[label]
                result = {}
                for channel in a["channels"]:
                    target = channel["target"]
                    sample = a["samplers"][channel["sampler"]]
                    acc = glb["accessors"][sample["output"]]
                    view = glb["bufferViews"][acc["bufferView"]]
                    count = {"VEC3": 3, "VEC4": 4}[acc["type"]]
                    self.assertEqual(acc["componentType"], 5126)
                    offset = 28 + n + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
                    if end:
                        offset += (acc["count"] - 1) * view.get("byteStride", 4 * count)
                    value = struct.unpack_from("<" + "f" * count, blob, offset)
                    if target["path"] == "rotation" and value[3] < 0:
                        value = tuple(-x for x in value)
                    result[target["node"], target["path"]] = value
                return result

            reference = pose(labels[0], False)
            boundaries = [pose(nm, end) for nm in labels for end in (True, False)]
            if labels == POLE:
                # Pole figures are one continuous phrase, not ten independent loops.
                for left, right in zip(labels, labels[1:]):
                    end = pose(left, True)
                    start = pose(right, False)
                    self.assertEqual(end.keys(), start.keys())
                    for key, value in end.items():
                        self.assertLess(max(abs(x-y) for x, y in zip(value, start[key])), 1e-5, (left, right, key))
                boundaries = [pose(labels[-1], True)]
                # The outer stage transform replaces the final rig translation and yaw.
                walk = pose("Gift_To_Pole", True)
                rig = next(j for j, node in enumerate(glb["nodes"]) if node["name"] == "WAWER_Tancerka_01_Rig")
                offset = (3.9, .215, 2.575)
                walk[rig, "translation"] = tuple(x-y for x, y in zip(walk[rig, "translation"], offset))
                x, y, z, w = walk[rig, "rotation"]
                walk[rig, "rotation"] = (-z, -w, x, y)  # inverse half-turn about Y
                boundaries.append(walk)
            elif i == 1:
                boundaries.append(pose("Gift_To_Pole", False))
                # Runtime transfers this displacement to the outer object before Floor_Dance.
                reveal = pose("Gift_Reveal", True)
                rig = next(j for j, node in enumerate(glb["nodes"]) if node["name"] == "WAWER_Tancerka_01_Rig")
                delta = (0., -.059, 2.62)  # 106 mm source deck lowered by 47 mm
                reveal[rig, "translation"] = tuple(x - y for x, y in zip(reveal[rig, "translation"], delta))
                boundaries.append(reveal)
            if i == 3:
                boundaries.append(pose("Cage_Enter_Close", True))
            for other in boundaries:
                self.assertEqual(other.keys(), reference.keys())
                for key, value in reference.items():
                    self.assertLess(max(abs(x-y) for x, y in zip(other[key], value)), 1e-5, msg=str(key))


class B2Playback(unittest.TestCase):
    def test_three_performers_without_gift_or_interaction(self):
        for old in ("PrivateShowGiftFile", "GiftBox_Open", "Gift_Reveal", "PrivateShowGiftColliders"):
            self.assertNotIn(old, BUILD + RUNTIME)
        self.assertNotIn("dancer01.transform.localScale =", BUILD)
        self.assertIn("PrivateShowPoint(new Vector3(3.90f, .08f, 0f), floor)", BUILD)
        self.assertIn("if (pudlo) pudlo.gameObject.SetActive(false)", RUNTIME)
        self.assertIn("if (punktPrezent) punktPrezent.gameObject.SetActive(false)", RUNTIME)
        start = RUNTIME.split("void Rozpocznij()")[1].split("void WejdzDoKlatki")[0]
        for s in ("RozpocznijNaParkiecie()", "tancerkaScena.SetActive(true)", "czasWejscia = 0f"):
            self.assertIn(s, start)
        self.assertIn('Graj(tancerki[0], "Floor_Dance", true)', RUNTIME)

    def test_door_and_entry_use_one_clock(self):
        cage = (RT / "BraxChampionsPrivateCage.cs").read_text()
        self.assertIn("Kat = 92f, Czas = 1.4f", cage)
        self.assertIn("czas - 4.5f", cage)
        self.assertIn("NaTorze(gracz.transform.position, krok)", cage)
        entry = RUNTIME.split("void WejdzDoKlatki")[1].split("void Update")[0]
        self.assertLess(entry.index("if (!klatka.Krok"), entry.index("czasWejscia = czas"))
        self.assertLess(entry.index("if (czas < ruch.length) return;"), entry.index("klatka.Przygotuj(false)"))
        self.assertLess(entry.index("klatka.Przygotuj(false)"), entry.index("KrokKlatki(0f)"))
        owner = (ED / "BraxChampionsPrivateOwnerAssets.cs").read_text()
        self.assertIn('"WAWER_Cage_Door_Hinge"', owner)
        self.assertIn("PrivateInsidePull(hinge)", owner)
        self.assertIn("centre.x, 1.42f, -.057f", owner)
        self.assertIn("23.45f), -90f", owner)
        self.assertIn("3.80f, -1.75f, .152f), floor), -90f", BUILD)
        self.assertAlmostEqual(21.7 + 2.495, 24.195)
        self.assertIn(".215f, 24.195f", owner)
        self.assertIn("0f, -2.495f, .215f", BUILD)

    def test_seven_cage_variations_without_reentry(self):
        import re
        indices = re.search(r"Kolejnosc = \{ ([0-9, ]+) \}", RUNTIME)
        order = [int(i) for i in indices.group(1).split(", ")]
        for a, b in zip(order, order[1:] + order[:1]):
            self.assertNotEqual(a, b)
        self.assertIn('Taniec = "' + CAGE[0] + '"', RUNTIME)
        names = RUNTIME.split("string[] Klatka =")[1].split(";")[0]
        self.assertEqual(re.findall(r'"(Cage_\w+)"', names), list(CAGE[1:]))
        self.assertEqual(order[:len(CAGE)], list(range(len(CAGE))))
        for i in range(0, len(order), len(CAGE)):
            self.assertEqual(sorted(order[i:i + len(CAGE)]), list(range(len(CAGE))))
        self.assertIn("KrokTanca(tancerki[2], Klatka, Kolejnosc, delta", RUNTIME)
        self.assertNotIn("Wejscie", RUNTIME.split("string[] Klatka =")[1].split(";")[0])

    def test_single_pole_changes_dancers_behind_the_curtain(self):
        self.assertIn("if (GotowaDruga())", RUNTIME)
        switch = RUNTIME.split("IEnumerator ZmianaNaScenie()")[1].split("bool MaScene")[0]
        steps = ("while (twarz && twarz.Mowi)", "oddajScene = true", "while (ruchOtwarcia != null)",
                 'Graj(kurtyna, "Curtain_Close"', 'Poza(kurtyna, "Curtain_Close", 1f)', "SchowajDruga()",
                 'Graj(kurtyna, "Curtain_Open"')
        where = [switch.index(k) for k in steps]
        self.assertEqual(where, sorted(where))
        entry = RUNTIME.split("IEnumerator PrzejdzNaScene()")[1]
        self.assertLess(entry.index("yield return ZmianaNaScenie()"), entry.index("Graj(aktorka, Dojscie, false)"))
        self.assertIn("SchowajDruga();", RUNTIME.split("void ResetPoWyjsciu()")[1])
        self.assertIn("tancerkaScena.SetActive(false);", RUNTIME)
        self.assertIn("PrivateShowFace(controller.tancerkaScena.transform, 2,", BUILD)

    def test_curtain_has_two_return_paths_and_a_delayed_start(self):
        self.assertIn("WAWER_Curtain_Functional_Left", BUILD)
        self.assertIn("WAWER_Curtain_Functional_Right", BUILD)
        self.assertIn("Time.time >= otwarcieDo", RUNTIME)
        self.assertIn("UstawKurtyne()", RUNTIME)
        self.assertIn("Mathf.InverseLerp(.109091f, .265f, panel.localScale.x)", RUNTIME)
        self.assertGreater(1.35 - 1.375 * .265, .883)
        self.assertGreater(1.285 - .645, .594)

    def test_second_pole_actor_has_all_ten_matching_durations(self):
        if not actor_path(2).exists():
            self.skipTest("decrypted actors needed")
        blob = actor_path(2).read_bytes()
        j = json.loads(blob[20:20+struct.unpack_from("<I", blob, 12)[0]])
        self.assertEqual(tuple(a["name"] for a in j["animations"]), POLE)
        expected = (400, 280, 248, 340, 498, 554, 278, 218, 252, 322)
        for a, n in zip(j["animations"], expected, strict=True):
            for s in a["samplers"]:
                acc = j["accessors"][s["input"]]
                self.assertEqual(acc["count"], n+1)
                self.assertAlmostEqual(acc["max"][0], n/60, places=5)

    def test_pole_reuses_gift_actor_and_voice(self):
        self.assertIn('Dojscie = "Gift_To_Pole"', RUNTIME)
        self.assertNotIn("Pole_Flow", RUNTIME + BUILD)
        self.assertIn("WAWER_Tancerka_02_Animacje.glb", BUILD)
        self.assertIn("KrokTanca(tancerki[1], Rura, null, delta", RUNTIME)
        self.assertEqual(BUILD.count("PrivateShowAuthored(showRoot.transform, PrivateShowDancer01File"), 1)
        self.assertIn("PrivateShowFace(controller.tancerkaPrezent, 1,", BUILD)
        self.assertNotIn("twarze[0].numer =", RUNTIME)
        self.assertNotIn("clipName == BraxChampionsPrivateShow.Rura", BUILD)
        self.assertNotIn("clipName == BraxChampionsPrivateShow.Dojscie", BUILD)
        self.assertIn('"Floor_Dance", BraxChampionsPrivateShow.Dojscie', BUILD)
        self.assertIn("Concat(BraxChampionsPrivateShow.Rura)", BUILD)
        self.assertNotIn("Library_NPC_DancingParty", RUNTIME)
        self.assertIn("AnimationUtility.SetAnimationClips", BUILD)

    def test_stage_queues_after_floor_without_gift_trigger(self):
        self.assertIn("zaproszona || taniecNaParkiecie == null", RUNTIME)
        self.assertIn("przejscie = StartCoroutine(PrzejdzNaScene())", RUNTIME)
        self.assertNotIn("PREZENT ·", RUNTIME)
        self.assertIn("odliczanie >= czasBezGosci && przejscie == null", RUNTIME)
        sequence = RUNTIME.split("IEnumerator PrzejdzNaScene()")[1].split("void Rozpocznij()")[0]
        self.assertNotIn("stan =", sequence)
        steps = [
            "zaproszona = true", "var aktorka = tancerki[0]", "Mathf.Repeat(parkiet.time, parkiet.length)",
            "parkiet.wrapMode = WrapMode.ClampForever", "while (parkiet.time < parkiet.length",
            "Graj(aktorka, Dojscie, false)", "krok.speed = 0f", "bool blokada = DrogaZajeta()",
            "if (!blokada)", "krok.time = czas", "aktorka.Stop()", "tancerkaPrezent.localPosition = scenaLokalnie",
            "tancerkaPrezent.localRotation = Quaternion.Euler(0f, 180f, 0f)", "ResetKorzenia()",
            "KrokRury(0f)", "twarze[0].rozmowa = true", "przejscie = null",
        ]
        positions = [sequence.index(step) for step in steps]
        self.assertEqual(positions, sorted(positions))
        reset = RUNTIME.split("void ResetPoWyjsciu()")[1]
        for restored in ("zaproszona = false", "localRotation = Quaternion.identity",
                         "localPosition = koniecPrezentLokalnie", "ruchRury = null", "ResetKorzenia()"):
            self.assertIn(restored, reset)

    def test_ten_pole_sections_share_one_clock(self):
        import re
        sections = RUNTIME.split("string[] Rura =")[1].split(";")[0]
        self.assertEqual(re.findall(r'"(Gift_Pole\w*)"', sections),
                         ["Gift_Pole", "Gift_Pole_Hook", "Gift_Pole_Fan", "Gift_Pole_Slide", "Gift_Pole_HipCircle", "Gift_Pole_Alternating", "Gift_Pole_Straddle", "Gift_Pole_Scissors", "Gift_Pole_Double", "Gift_Pole_Swan"])
        self.assertIn("KrokTanca(tancerki[0], Rura, null, delta", RUNTIME)
        advance = RUNTIME.split("void KrokTanca(")[1].split("void Rozpocznij()")[0]
        self.assertIn("czas -= ruch.length", advance)
        self.assertIn("krok = (krok + 1) % liczba", advance)
        self.assertIn("ruch.time = czas", advance)
        self.assertNotIn("CrossFade", advance)
        self.assertIn("if (ruchRury != null) KrokRury(Time.deltaTime)", RUNTIME)

    def test_stage_prompt_is_clear_of_reserved_area(self):
        import math
        import re
        prompt = RUNTIME.split("bool PrzyScenie(")[1].split("bool GraczWObszarzeRuchu")[0]
        x, z = re.search(r"scenaLokalnie - new Vector3\(([-.\d]+)f, 0f, ([-.\d]+)f\)", prompt).groups()
        radius = float(re.search(r"p.z \* p.z < ([.\d]+)f", prompt).group(1))
        reserved = float(re.search(r"odRury.z \* odRury.z < ([.\d]+)f", RUNTIME).group(1))
        self.assertLess(float(x) + radius, 0.)  # entire trigger opposite the approach
        self.assertGreater(math.hypot(float(x), float(z)) - radius, reserved)
        self.assertIn("Mathf.Abs(odRury.x) < 1.65f && Mathf.Abs(odRury.z - .125f) < .97f", RUNTIME)
        self.assertLess(float(z) + radius, .125 - .97)  # outside the padded deck
        # The general seat action takes priority at < 1.6 world metres. Check the closest
        # sofa seat, including the casino scale and the full radius of the stage prompt.
        seat = (-32.6 + .12, 20.3 + .78)
        center = (-30.5 + float(x), 24.195 + float(z))
        self.assertGreater((math.dist(center, seat) - radius) * (2.33 / 1.80), 1.6)
        self.assertIn('PrivateShowNamed(rig, "mixamorig:Hips")', BUILD)
        self.assertIn("transform.InverseTransformPoint(biodraPrezent.position)", RUNTIME)

    def test_lips(self):
        face = (RT / "BraxChampionsPrivateFace.cs").read_text()
        driver = (ROOT / "unity-city/Assets/Claude/BraxMimikaOsiedla.cs").read_text()
        self.assertIn("GetBlendShapeFrameWeight", driver)
        self.assertIn("glos.timeSamples * (50f/glos.clip.frequency)", driver)
        self.assertIn("mimika.Wypowiedz(glos, ruch[i])", face)
        self.assertIn("glos.timeSamples * (30f / glos.clip.frequency)", face)
        self.assertIn("Braxhorn/Obsada Osiedla", BUILD)
        self.assertIn("B2_Face_", BUILD)
        self.assertIn("BraxMimikaOsiedla", BUILD)
        self.assertNotIn("wagi[j] * 100f", face)

    def test_dialogue_and_caption_slots(self):
        import re
        face = (RT / "BraxChampionsPrivateFace.cs").read_text()
        lines = re.findall(r'\((\d+), "([^"]+)", "([^"]+)"\)', BUILD)
        self.assertEqual([int(i) for i, _, _ in lines], [1, 2, 7, 3, 4, 5, 6, 8, 9, 10, 11])
        self.assertEqual(len({reply for _, _, reply in lines}), 11)
        self.assertIn("Powiedz(nastepna)", face)
        self.assertIn("nastepna = i + 1 < kwestie.Length ? i + 1 : 1", face)
        self.assertIn("return pytania[nastepna]", face)
        self.assertIn("BraxGui.BezpiecznyProstokat()", face)
        self.assertIn("BraxChampionsPrivateFace.PokazNapis()", RUNTIME)
        self.assertIn("if (numer == 4)", face.split("probki = gesty[i].bytes")[0])

    def test_host_walks_in_the_aisle_and_keeps_one_seat(self):
        import re
        boss = (RT / "BraxChampionsPrivateBoss.cs").read_text()
        furniture = (ED / "BraxChampionsKasynoPrivateFurniture.cs").read_text()
        seats = (RT / "BraxChampionsPrivateSeats.cs").read_text()
        self.assertIn('PrivateShowBossFile = "WAWER_Boss.glb"', BUILD)
        self.assertIn("if (i == 1 && dx == 0f) miejsceSzefa = seat", furniture)
        self.assertIn("seat != miejsceSzefa", seats)
        self.assertIn("szef.twarz.Kontekst", seats)
        self.assertIn("if (!blokada) czas = dalej", boss)
        self.assertIn("Przejdz(Siada, miejsce, 90f, true)", boss)
        self.assertNotIn("szef.Resetuj()", RUNTIME)
        self.assertIn("StartCoroutine(Wieczor())", boss)
        self.assertIn("yield return Spotkanie(false, -1)", boss)
        self.assertEqual(set(re.findall(r'"Boss_(\w+)"', boss)),
                         {"Idle", "Seated", "Walk", "Step", "Turn_90", "Sit",
                          "Talk", "Talk_Sit", "Drink_Stand", "Drink_Sit"})
        # Nominal measurements from the supplied sofa and marble table.
        stride = float(re.search(r"Odcinek = 2f \* ([.\d]+)f", boss).group(1))
        short = float(re.search(r"OdSofy = ([.\d]+)f", boss).group(1))
        aisle = -32.6 + .675 + short
        corner = 20.3 + 2 * stride
        self.assertGreater(aisle - (-32.6 + .50225), .46)
        self.assertGreater(-30.5 - .625 - aisle, .46)
        self.assertGreater(corner - (20.3 + 2.85 / 2), .9)
        self.assertGreater(24.32 - .75 - corner, .8)
        self.assertGreater((aisle - 2 * stride) - (-35.756 + .62), 1.)

    def test_owner_route_uses_the_real_three_flights_in_both_directions(self):
        import re
        import math
        owner = (RT / "BraxChampionsPrivateBoss.cs").read_text()
        room = (ED / "BraxChampionsCasinoPrivateClub.cs").read_text()
        top, bottom = .247, -8.6
        levels = dict(Vip=top, Dol=bottom, Spocznik1=top-(top-bottom)/3, Spocznik2=bottom+(top-bottom)/3)
        path = owner.split("Vector3[] Schody = {")[1].split("};")[0]
        pts = [(float(x), levels[y], float(z)) for x, y, z in
               re.findall(r'new Vector3\(([-.\d]+)f, (\w+), ([-.\d]+)f\)', path)]
        self.assertEqual(pts[0], (-31.1, top, 28.8))
        self.assertEqual(pts[-1], (-33.54, bottom, 23.15))
        count = int(re.search(r"PrivateSteps = (\d+)", room).group(1))
        width = float(re.search(r"PrivateTread = ([.\d]+)f", room).group(1))
        flights = [(a,b) for a,b in zip(pts,pts[1:]) if a[1] != b[1]]
        self.assertEqual(len(flights), 3)
        for i, (a,b) in enumerate(flights):
            self.assertAlmostEqual(a[0], -29.5 if i == 1 else -31.1)
            self.assertEqual(a[0], b[0])
            self.assertAlmostEqual(b[2]-a[2], (-1 if i == 1 else 1)*count*width)
            self.assertAlmostEqual(a[1]-b[1], (top-bottom)/3)
        # The rear wall has an opening between -30.2 and -28.8 only at this level.
        for a,b in zip(pts,pts[1:]):
            if a[1] == b[1] == bottom and min(a[2],b[2]) < 26.6 < max(a[2],b[2]):
                self.assertLess(abs(a[0]+29.5), .3)
                self.assertEqual(a[0],b[0])
        # Sound rack extends to x=-33.95, z=24.41. Keep a .36 m walking radius.
        self.assertGreater(min(p[0]+33.95 for p in pts[-2:]), .36)
        self.assertIn("i = Schody.Length - 1; i >= 0; --i", owner)
        self.assertIn("yield return IdzDo(Schody[i], false)", owner)
        self.assertGreater(sum(math.dist(a,b) for a,b in zip(pts,pts[1:])), 38.)

    def test_owner_conversations_are_local_and_independent_of_player_progress(self):
        owner = (RT / "BraxChampionsPrivateBoss.cs").read_text()
        face = (RT / "BraxChampionsPrivateFace.cs").read_text()
        self.assertNotIn("szef.Rozpocznij()", RUNTIME)
        self.assertIn("twarz.CzekaNaPowitanie ? 0 : temat", owner)
        self.assertIn("Physics.Linecast", owner)
        self.assertIn("BraxChampionsPrivateFace.RozmowaTrwa", owner)
        self.assertIn("gosc.MozeSluchac", owner)
        self.assertIn("gosc.SpojrzNaRozmowce", owner)
        self.assertIn("gosc.OdpowiedzRozmowcy", owner)
        self.assertIn("twarz.Powiedz(temat, true)", owner)
        self.assertIn("if (!doGoscia) nastepna", face)
        self.assertIn("while (twarz && twarz.Mowi)", owner)
        self.assertIn("siedzi ? MowiSiedzac : Mowi", owner)
        self.assertIn("szef.twarz.Mowi", RUNTIME)
        self.assertIn("siedzi ? PijeSiedzac : Pije", owner)

    def test_host_cannot_trigger_the_door_from_elsewhere(self):
        access = (RT / "BraxChampionsPrivateAccess.cs").read_text()
        private = access.split("bool PrywatnePrzejscie(")[1].split("bool zamknijPoPrzejsciu")[0]
        self.assertIn("kto != gospodarz", private)
        self.assertIn("GraczNaTorze()", private)
        self.assertIn("punkt.z - (odSrodka ? 28.8f : 26.16f)", private)
        self.assertLess(private.index("!zaPanelem"), private.index("drzwi.Ustaw(true)"))
        self.assertIn("NaTorze(gospodarz.transform)", access)
        self.assertIn("drzwi.zawias.localPosition - drzwi.przesuw", access)
        self.assertIn("if (GraczNaTorze()) return;", access)
        self.assertIn("DomknijPoPrzejsciu();", access)

    def test_panel_and_bars(self):
        access = (RT / "BraxChampionsPrivateAccess.cs").read_text()
        self.assertIn("if (wpis.Length == cyfryKodu) Zatwierdz();", access)
        bar = (ED / "BraxChampionsPrivateBar.cs").read_text()
        self.assertIn("ButelkiOsiedla(room, centre, q, 2.88f", bar)
        self.assertIn('DiscoShelf = "bar_polki_butelki_windupbird"', bar)
        self.assertIn('BraxMiastoAssety.Model("osiedle_wnetrza", DiscoShelf)', bar)
        self.assertIn('bar_polki_butelki_windupbird', (ROOT / "unity-tools/mistrzowie/restore_private.py").read_text())
        self.assertIn('ButelkiOsiedla(room, new Vector3(-30.5f, table.bounds.max.y', (ED / "BraxChampionsKasynoPrivateFurniture.cs").read_text())
        self.assertNotIn("BraxChampionsAlkohol.Wzdluz(room", bar)
        self.assertIn("ButelkiOsiedla(room, tray + Vector3.up", bar)
        self.assertNotIn("BraxChampionsAlkohol.Butelka(room", bar)
        self.assertIn("1.30f, 1.72f, 2.14f", bar)
        self.assertIn("width = 3.30f, depth = .62f", bar)

class B2MusicTests(unittest.TestCase):
    def test_three_stems_are_mono_and_have_the_same_number_of_samples(self):
        files = [SRC / "Audio" / f for f in ("WAWER_Muzyka_01_Unity.ogg", "WAWER_Muzyka_02_Unity.ogg", "WAWER_B2_Sub_Unity.ogg")]
        if not all(p.exists() for p in files):
            self.skipTest("Owner audio has not been restored")
        for path in files:
            ogg = path.read_bytes()
            self.assertEqual(ogg[:4], b"OggS")
            h = ogg.index(b"\x01vorbis")
            self.assertEqual(struct.unpack_from("<BI", ogg, h + 11), (1, 44100))
            last = ogg.rfind(b"OggS")
            self.assertTrue(ogg[last+5] & 4)
            self.assertEqual(struct.unpack_from("<Q", ogg, last+6)[0], 12474567)

    def test_audio_start_progression_and_pause(self):
        code = (RT / "BraxChampionsPrivateMusic.cs").read_text()
        build = (ED / "BraxChampionsPrivateMedia.cs").read_text()
        self.assertIn("GetComponentInChildren<BraxChampionsPrivateAccess>(true)", build)
        self.assertIn("show.muzyka = player", build)
        self.assertIn("dostep.drzwi.Otwarta", code)
        self.assertIn("inside || (open && vip)", code)
        self.assertIn("s.loop = true", code)
        self.assertIn("sources[i].PlayScheduled(scheduled)", code)
        self.assertIn("AudioSettings.dspTime", code)
        self.assertIn("BraxGlosnoscKanalu", code)
        self.assertIn("if (AudioListener.pause) return", code)
        self.assertIn("s.UnPause()", code)
        self.assertIn("GetOutputData(waveform", code)
        self.assertIn("RozmowaTrwa", code)
        self.assertIn("AudioClipLoadType.Streaming", build)
        self.assertNotIn("AddComponent<BraxClaudeMuzyka>", build)
        for s in ("01_Tower_L", "02_Tower_R", "03_Subwoofer"):
            self.assertIn(s, build)
            self.assertIn(s, BUILD)

    def test_loop_and_dancers_share_an_increasing_beat_map(self):
        import re
        code = (RT / "BraxChampionsPrivateMusic.cs").read_text()
        def marks(name):
            return [int(n) for n in code.split(name+" = { ")[1].split(" };")[0].split(",")]
        s, b = marks("SamplesAtBeat"), marks("BeatNumber")
        self.assertEqual(len(s), len(b))
        self.assertEqual((s[0], s[-1], b[0], b[-1]), (0,12474567,0,522))
        self.assertEqual(s[b.index(174)], 5006320)
        for j in range(1, len(b)):
            self.assertGreater(b[j], b[j-1])
            self.assertGreater(s[j], s[j-1])
            tempo = 60*44100*(b[j]-b[j-1])/(s[j]-s[j-1])
            self.assertTrue(91 < tempo < 93 if b[j] <= 174 else 121 < tempo < 125)
        self.assertIn("TaktMuzyki(clock, 17", RUNTIME)
        self.assertIn("clock.Planuj(id, clock.koniec, ruch.length)", RUNTIME)
        rows = re.findall(r"new\[\] \{ ([\d, ]+) \}", RUNTIME.split("int[][] Akcenty")[1].split("};")[0])
        self.assertEqual(len(rows), 18)
        self.assertEqual([int(line.split(",")[-1]) for line in rows],
            [400,280,248,340,498,554,278,218,252,322,1052,480,548,490,492,528,510,768])
        for row in rows:
            frames = [int(q) for q in row.split(",")]
            self.assertEqual(frames, sorted(set(frames)))
