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
        for n, required in enumerate([{"Gift_Reveal"}, {"Pole_Pirouette", "Pole_Slow_Dip", "Pole_Leg_Sweep"},
                                      {"Cage_Enter_Close", "Cage_Party", "Cage_Sway", "Cage_Groove"}], 1):
            path = SRC / f"Models/WAWER_Tancerka_0{n}_Animacje.glb"
            with path.open("rb") as f:
                magic, version, _, size, chunk = struct.unpack("<4sIII4s", f.read(20))
                self.assertEqual((magic, version, chunk), (b"glTF", 2, b"JSON"))
                glb = json.loads(f.read(size))
            clips = {a["name"]: a for a in glb["animations"]}
            self.assertTrue(required.issubset(clips))
            for clip in required:
                self.assertGreater(len(clips[clip]["channels"]), 40)
            targets = {m["name"]: m.get("extras", {}).get("targetNames", []) for m in glb["meshes"]}
            self.assertEqual(targets["Expression"], ["JawOpen", "Smile", "Round", "Narrow", "Wide", "Upper",
                                                    "Seal", "BlinkL", "BlinkR", "BrowL", "BrowR", "Squint"])
            self.assertEqual(targets["Eye"], ["LookLeft", "LookRight", "LookUp", "LookDown"])
            self.assertIn("JawOpen", targets["Teeth"])
            self.assertIn("JawOpen", targets["Tongue"])
            for m in glb["meshes"]:
                for primitive in m["primitives"]:
                    self.assertEqual(len(primitive.get("targets", [])), len(targets[m["name"]]))
            for j in (2 * n - 1, 2 * n):
                frames = (SRC / f"Voice/B2_{j:02d}.bytes").read_bytes()
                self.assertEqual(len(frames) % 19, 0)
                self.assertGreater(max(frames[::19]), 45)
                self.assertGreater(max(frames[7::19]), 210)


    def test_authored_transitions_are_pose_continuous_in_any_order(self):
        if not (SRC / "Models/WAWER_Cage.glb").is_file():
            self.skipTest("decrypted assets needed")
        for i, labels in ((2, ["Pole_Pirouette", "Pole_Slow_Dip", "Pole_Leg_Sweep"]),
                          (3, ["Cage_Party", "Cage_Sway", "Cage_Groove"])):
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
            if i == 3:
                boundaries.append(pose("Cage_Enter_Close", True))
            for other in boundaries:
                self.assertEqual(other.keys(), reference.keys())
                for key, value in reference.items():
                    self.assertLess(max(abs(x-y) for x, y in zip(other[key], value)), 1e-5, msg=str(key))


class B2Playback(unittest.TestCase):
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
        self.assertIn("23.45f), -90f", owner)
        self.assertIn("3.80f, -1.75f, .152f), floor), -90f", BUILD)
        self.assertAlmostEqual(21.7 + 2.495, 24.195)
        self.assertIn(".215f, 24.195f", owner)
        self.assertIn("0f, -2.495f, .215f", BUILD)

    def test_three_variations_without_reentry(self):
        import re
        indices = re.search(r"Kolejnosc = \{ ([0-9, ]+) \}", RUNTIME)
        order = [int(i) for i in indices.group(1).split(", ")]
        for a, b in zip(order, order[1:] + order[:1]):
            self.assertNotEqual(a, b)
        for i in range(0, len(order), 3):
            self.assertEqual(set(order[i:i + 3]), {0, 1, 2})
        self.assertIn("ZmienUklad(tancerki[1], Scena", RUNTIME)
        self.assertIn("ZmienUklad(tancerki[2], Klatka", RUNTIME)
        self.assertNotIn("Wejscie", RUNTIME.split("string[] Klatka =")[1].split(";")[0])

    def test_pole_and_lips(self):
        self.assertIn('Rura = "Pole_Pirouette"', RUNTIME)
        self.assertNotIn("Library_NPC_DancingParty", RUNTIME)
        self.assertIn("AnimationUtility.SetAnimationClips", BUILD)
        face = (RT / "BraxChampionsPrivateFace.cs").read_text()
        self.assertIn("GetBlendShapeFrameWeight", face)
        self.assertIn("glos.time * 30f", face)
        self.assertNotIn("wagi[j] * 100f", face)

    def test_panel_and_bars(self):
        access = (RT / "BraxChampionsPrivateAccess.cs").read_text()
        self.assertIn("if (wpis.Length == cyfryKodu) Zatwierdz();", access)
        bar = (ED / "BraxChampionsPrivateBar.cs").read_text()
        self.assertIn("BraxChampionsAlkohol.Wzdluz(room", bar)
        self.assertIn("BraxChampionsAlkohol.Butelka(room", bar)
        self.assertIn("1.30f, 1.72f, 2.14f", bar)
        self.assertIn("width = 3.30f, depth = .62f", bar)
