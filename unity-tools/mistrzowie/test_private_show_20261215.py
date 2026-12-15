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


class B2Assets(unittest.TestCase):
    def test_every_file_has_a_stable_import_guid_and_exact_manifest_entry(self):
        expected = {"Models/" + f + ".glb" for f in (
            "BRAXHORN_Prezent_B2_Lid40_OpenHoldClose", "BRAXHORN_Private_Audio_Full",
            "BRAXHORN_Tablica_Patryk_W", "WAWER_Cage", "WAWER_Marble_Table", "WAWER_Pole",
            "WAWER_Small_Dance_Stage_Animated", "sofa_burgundy_gold")}
        expected |= {f"Models/WAWER_Tancerka_0{i}_Animacje.glb" for i in range(1, 4)}
        expected |= {f"Gallery/Poster_0{i}.png" for i in range(1, 9)}
        expected |= {f"Audio/WAWER_Muzyka_0{i}_Unity.ogg" for i in (1, 2)}
        expected |= {f"Voice/B2_0{i}.{ext}" for i in range(1, 7) for ext in ("ogg", "bytes")}
        expected |= {f"Voice/B2_0{i}_Gest.bytes" for i in range(1, 7)}
        expected |= {f"Voice/B2_Face_0{i}.png" for i in range(1, 4)}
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
        for n, required in enumerate([{"Gift_Reveal", "Floor_Dance"}, {"Pole_Flow"},
                                      {"Cage_Enter_Close", "Cage_Hair_Wave", "Cage_Profile", "Cage_Knee_Rise"}], 1):
            path = SRC / f"Models/WAWER_Tancerka_0{n}_Animacje.glb"
            with path.open("rb") as f:
                magic, version, _, size, chunk = struct.unpack("<4sIII4s", f.read(20))
                self.assertEqual((magic, version, chunk), (b"glTF", 2, b"JSON"))
                glb = json.loads(f.read(size))
            clips = {a["name"]: a for a in glb["animations"]}
            self.assertTrue(required.issubset(clips))
            for clip in required:
                self.assertGreater(len(clips[clip]["channels"]), 40)
            nodes = {node["name"]: node for node in glb["nodes"]}
            actor = nodes[f"WAWER_Tancerka_0{n}_Body"]
            mesh = glb["meshes"][actor["mesh"]]
            self.assertEqual(mesh["extras"]["targetNames"], ["BraxJaw", "BraxRound"])
            self.assertEqual(mesh["weights"], [0., 0.])
            self.assertEqual(len(glb["skins"][actor["skin"]]["joints"]), 65)
            for side in ("Left", "Right"):
                self.assertTrue(any(side in key and ("Heel" in key or "Szpilka" in key) for key in nodes))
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
            for j in (2 * n - 1, 2 * n):
                frames = (SRC / f"Voice/B2_{j:02d}.bytes").read_bytes()
                gestures = (SRC / f"Voice/B2_{j:02d}_Gest.bytes").read_bytes()
                self.assertEqual(len(frames) % 2, 0)
                self.assertEqual(len(gestures) % 3, 0)
                self.assertLess(abs(len(frames) / 100 - len(gestures) / 90), .04)
                self.assertGreater(max(frames[::2]), 45)
                self.assertGreater(max(frames[1::2]), 10)
                self.assertNotEqual(min(gestures), max(gestures))

    def test_cast_has_two_owner_albedos_and_new_stage_performer(self):
        # The lounge and cage retain their albedos. The stage has a distinct mesh and material.
        expected = (
            "7ac8f5d7334c9455cded1c3775e05421dceca3a1e3e2e884176f81485e9227be",
            "af0cc4f6c4012fdb7a0fcb13d54fb48100ebbfc8fed141f315e202d6d4779aae",
            "9a6560c942f080848b6e5026cba2ab011aa45c11d5b39ec4ba6e0b0d7ae4a9ac",
        )
        for i, digest in enumerate(expected, 1):
            path = SRC / f"Models/WAWER_Tancerka_0{i}_Animacje.glb"
            if not path.is_file():
                self.skipTest("decrypted actors needed")
            data = path.read_bytes()
            size = struct.unpack_from("<I", data, 12)[0]
            g = json.loads(data[20:20 + size])
            node = next(n for n in g["nodes"] if n["name"] == f"WAWER_Tancerka_0{i}_Body")
            prim = g["meshes"][node["mesh"]]["primitives"][0]
            pbr = g["materials"][prim["material"]]["pbrMetallicRoughness"]
            src = g["textures"][pbr["baseColorTexture"]["index"]]["source"]
            view = g["bufferViews"][g["images"][src]["bufferView"]]
            offset = size + 28 + view.get("byteOffset", 0)
            actual = hashlib.sha256(data[offset:offset + view["byteLength"]]).hexdigest()
            self.assertEqual(actual, digest)
            self.assertNotEqual(actual, "2c4c83da6201855682057fa4b01efc091c8cda788eacb2c299a39abc1513bec1")
            if i == 2:
                self.assertEqual(g["meshes"][node["mesh"]]["name"], "B2_Nora")
                self.assertEqual(g["materials"][prim["material"]]["name"], "B2_Nora_Emerald")

    def test_no_wrist_or_elbow_flip_during_regrip(self):
        # q and -q represent the same pose. Check sign-independent local angular steps
        # on the authored 30 Hz tracks, including the door pull and the pole release.
        import math
        for i in [1, 2, 3]:
            path = SRC / f"Models/WAWER_Tancerka_0{i}_Animacje.glb"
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

    def test_pole_flow_orbits_and_lands_without_a_reset(self):
        import math
        path = SRC / "Models/WAWER_Tancerka_02_Animacje.glb"
        if not path.is_file():
            self.skipTest("decrypted actors needed")
        blob = path.read_bytes()
        size = struct.unpack_from("<I", blob, 12)[0]
        doc = json.loads(blob[20:20+size])
        flow = next(a for a in doc["animations"] if a["name"] == "Pole_Flow")
        hips = next(i for i, node in enumerate(doc["nodes"]) if node["name"].endswith(":Hips"))
        track = next(c for c in flow["channels"] if c["target"] == {"node": hips, "path": "translation"})
        sampler = flow["samplers"][track["sampler"]]

        def samples(key, fmt):
            acc = doc["accessors"][sampler[key]]
            self.assertEqual(acc["componentType"], 5126)
            view = doc["bufferViews"][acc["bufferView"]]
            start = 28 + size + view.get("byteOffset", 0) + acc.get("byteOffset", 0)
            stride = view.get("byteStride", struct.calcsize(fmt))
            return [struct.unpack_from(fmt, blob, start + i * stride) for i in range(acc["count"])]

        times = [time for time, in samples("input", "<f")]
        points = samples("output", "<3f")
        self.assertEqual(len(points), len(times))
        self.assertAlmostEqual(times[-1], 48 * 60 / 130, delta=1/30)
        self.assertAlmostEqual(times[0], 0.)
        # Nora spins five times in one 48-beat phrase. An end-to-start teleport
        # or a straight crossfade through the pole would violate these bounds.
        turns = 0.
        for k, (p, q) in enumerate(zip(points, points[1:])):
            self.assertAlmostEqual(times[k+1] - times[k], 1/30, places=5)
            self.assertGreater(math.hypot(p[0], p[2]), .11)
            self.assertLess(math.dist(p, q), .035)
            turns += math.atan2(p[0]*q[2] - p[2]*q[0], p[0]*q[0] + p[2]*q[2])
        self.assertAlmostEqual(turns / math.tau, 5., places=4)
        self.assertLess(math.dist(points[0], points[-1]), 1e-5)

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
        for i, labels in ((1, ["Floor_Dance"]), (2, ["Pole_Flow"]),
                          (3, ["Cage_Hair_Wave", "Cage_Profile", "Cage_Knee_Rise"])):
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
            if i == 1:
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
    def test_compact_gift_keeps_hinges_and_actor_unscaled(self):
        self.assertLess(BUILD.index("PrivateShowCompactGift(gift.transform)"), BUILD.index("PrivateShowGiftColliders(gift)"))
        self.assertIn("width = .54f, height = .78f", BUILD)
        self.assertIn("drop = .047f", BUILD)
        self.assertIn("85f / 40f", BUILD)
        self.assertIn("gift.transform.localPosition + new Vector3(0f, 0f, 2.62f)", BUILD)
        self.assertNotIn("gift.transform.localScale =", BUILD)
        self.assertNotIn("dancer01.transform.localScale =", BUILD)
        self.assertIn("PrivateShowGiftLid(fresh)", BUILD)
        self.assertIn("new Vector3(-.92f, 0f, .45f)", BUILD)
        self.assertIn("p.z > 1.90f ? 1.15f : .87f", RUNTIME)

    def test_door_and_entry_use_one_clock(self):
        cage = (RT / "BraxChampionsPrivateCage.cs").read_text()
        self.assertIn("Kat = 92f, Czas = 1.4f", cage)
        self.assertIn("czas - 4.5f", cage)
        self.assertIn("NaTorze(gracz.transform.position, krok)", cage)
        entry = RUNTIME.split("void WejdzDoKlatki")[1].split("void Update")[0]
        self.assertLess(entry.index("if (!klatka.Krok"), entry.index("czasWejscia = czas"))
        self.assertLess(entry.index("if (czas < ruch.length) return;"), entry.index("klatka.Przygotuj(false)"))
        self.assertLess(entry.index("klatka.Przygotuj(false)"), entry.index("Graj(aktorka, Taniec, false)"))
        owner = (ED / "BraxChampionsPrivateOwnerAssets.cs").read_text()
        self.assertIn('"WAWER_Cage_Door_Hinge"', owner)
        self.assertIn("PrivateInsidePull(hinge)", owner)
        self.assertIn("centre.x, 1.42f, -.057f", owner)
        self.assertIn("23.45f), -90f", owner)
        self.assertIn("3.80f, -1.75f, .152f), floor), -90f", BUILD)
        self.assertAlmostEqual(21.7 + 2.495, 24.195)
        self.assertIn(".215f, 24.195f", owner)
        self.assertIn("0f, -2.495f, .215f", BUILD)

    def test_three_cage_variations_without_reentry(self):
        import re
        indices = re.search(r"Kolejnosc = \{ ([0-9, ]+) \}", RUNTIME)
        order = [int(i) for i in indices.group(1).split(", ")]
        for a, b in zip(order, order[1:] + order[:1]):
            self.assertNotEqual(a, b)
        for i in range(0, len(order), 3):
            self.assertEqual(set(order[i:i + 3]), {0, 1, 2})
        self.assertIn("ZmienUklad(tancerki[2], Klatka", RUNTIME)
        self.assertNotIn("Wejscie", RUNTIME.split("string[] Klatka =")[1].split(";")[0])

    def test_pole_and_lips(self):
        self.assertIn('Rura = "Pole_Flow"', RUNTIME)
        self.assertIn("Graj(tancerki[1], Rura, true)", RUNTIME)
        self.assertNotIn("ZmienUklad(tancerki[1]", RUNTIME)
        self.assertIn("clipName == BraxChampionsPrivateShow.Rura", BUILD)
        self.assertIn("new[] { BraxChampionsPrivateShow.Rura }", BUILD)
        self.assertNotIn("Library_NPC_DancingParty", RUNTIME)
        self.assertIn("AnimationUtility.SetAnimationClips", BUILD)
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

    def test_panel_and_bars(self):
        access = (RT / "BraxChampionsPrivateAccess.cs").read_text()
        self.assertIn("if (wpis.Length == cyfryKodu) Zatwierdz();", access)
        bar = (ED / "BraxChampionsPrivateBar.cs").read_text()
        self.assertIn("BraxChampionsAlkohol.Wzdluz(room", bar)
        self.assertIn("BraxChampionsAlkohol.Butelka(room", bar)
        self.assertIn("1.30f, 1.72f, 2.14f", bar)
        self.assertIn("width = 3.30f, depth = .62f", bar)
