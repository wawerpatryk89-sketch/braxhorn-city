"""Regressions for a clean camp build without legacy character prefabs."""
import hashlib
import importlib.util
from pathlib import Path
import re
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "unity-city/Assets"
EDITOR = ASSETS / "Editor/Oboz"
SPEC = importlib.util.spec_from_file_location("camp_snapshot", ROOT / "tools/snapshot_oboz_updates.py")
snapshot = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(snapshot)


class ActiveLeagueRegistry(unittest.TestCase):
    def test_clean_build_uses_imported_definitions_before_checkpoint(self):
        build = (EDITOR / "BraxObozBuild.cs").read_text()
        registry = (EDITOR / "BraxObozUpdateRegistry.cs").read_text()
        importer = (ASSETS / "Oboz/Arena/Editor/ObozArenaImport.cs").read_text()
        self.assertLess(build.index("BraxObozActors.Assemble();"), build.index("BraxObozUpdateRegistry.Export();"))
        self.assertLess(build.index("BraxObozUpdateRegistry.Export();"), build.index("SaveState();"))
        self.assertNotIn("CharacterCached.prefab", registry)
        self.assertIn("public int schema = 2;", registry)
        self.assertIn("var roster = BraxLigaTabela.Id;", registry)
        self.assertIn("roster.SequenceEqual(ObozArenaImport.Postacie", registry)
        self.assertIn("ObozArenaImport.Definicja(id)", registry)
        self.assertIn('Register("oboz/characters/" + id.ToLowerInvariant(), stem + ".asset")', registry)
        self.assertIn('AssetDatabase.GetAssetPath(fighter.prefab) != stem + ".prefab"', registry)
        self.assertIn('scene.dependencies.Contains(stem + ".asset")', registry)
        self.assertIn('output + "/" + id + ".prefab"', importer)
        self.assertIn('Upsert(definition, output + "/" + id + ".asset")', importer)
        self.assertIn("definition.prefab = prefab;", importer)

    def test_snapshot_ids_match_runtime_slots(self):
        table = (ASSETS / "Oboz/BraxLigaTabela.cs").read_text()
        ids = re.search(r"string\[\]\s+Id\s*=\s*\{([^}]+)\}", table).group(1)
        self.assertEqual(tuple(re.findall(r'"([A-Z]+)"', ids)), snapshot.LEAGUE_IDS)
        self.assertEqual(len(set(snapshot.LEAGUE_IDS)), 10)

    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.project = Path(directory.name)
        self.data = dict(schema=2, zone="oboz", kind="authoring-snapshot", unityVersion="6000.0.58f2",
                         readyForContentUpdate=False, runtimeVerified=False, files=[], entries=[])
        self.files = set()
        for path in ("Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt"):
            self.add(path)
        base = "Assets/PlayableGenerated/Oboz/"
        self.scene = self.entry("oboz/scenes/wejscie", base + "BraxhornObozReview.unity")
        for fid in snapshot.LEAGUE_IDS:
            stem = base + "Arena/" + fid + "/" + fid
            item = self.entry("oboz/characters/" + fid.lower(), stem + ".asset")
            self.scene["dependencies"].append(item["path"])
            for suffix in (".prefab", ".prefab.meta"):
                self.add(stem + suffix)
            item["dependencies"].append(stem + ".prefab")

    def add(self, name, content=b"fixture"):
        if name in self.files:
            return
        path = self.project / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        self.files.add(name)
        self.data["files"].append(dict(path=name, bytes=len(content), sha256=hashlib.sha256(content).hexdigest()))

    def entry(self, address, path):
        guid = format(len(self.data["entries"]) + 1, "032x")
        self.add(path)
        self.add(path + ".meta", ("guid: " + guid + "\n").encode())
        for folder in Path(path).parents:
            if str(folder) == "Assets":
                break
            self.add(folder.as_posix() + ".meta")
        row = dict(address=address, path=path, guid=guid, dependencies=[path])
        self.data["entries"].append(row)
        return row

    def test_checkpoint_without_legacy_prefabs(self):
        self.assertEqual(set(snapshot.validate(self.project, self.data)), self.files)

    def test_rejects_removed_fighter_address(self):
        self.data["entries"][-1]["address"] = "oboz/characters/demon"
        with self.assertRaisesRegex(ValueError, "roster"):
            snapshot.validate(self.project, self.data)

    def test_rejects_scene_missing_a_definition(self):
        self.scene["dependencies"].pop()
        with self.assertRaisesRegex(ValueError, "definition or prefab"):
            snapshot.validate(self.project, self.data)

    def test_rejects_another_fighters_prefab(self):
        entries = self.data["entries"]
        entries[-1]["dependencies"][-1] = entries[-2]["dependencies"][-1]
        with self.assertRaisesRegex(ValueError, "definition or prefab"):
            snapshot.validate(self.project, self.data)
