"""Import scope and runtime module dependencies for Champions."""
from pathlib import Path
import json
import re
import unittest

from tree_sitter import Language, Parser, Query, QueryCursor
import tree_sitter_c_sharp

ROOT=Path(__file__).resolve().parents[2]
BUILD=ROOT/"unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs"
PACKAGES=ROOT/"unity-city/Packages/manifest.json"

# Unity compiles all runtime scripts together, even for vehicles parked in a scene.
# Check selected optional APIs before paying for an import. Editor-only scripts
# use the editor's own module references. Ignore comments and quoted asset names.
OPTIONAL_APIS = {
    "particlesystem": ("ParticleSystem", "ParticleSystemRenderer", "ParticleCollisionEvent",
                       "ParticlePhysicsExtensions", "ParticleSystemStopBehavior",
                       "ParticleSystemSimulationSpace", "ParticleSystemRenderMode"),
    "wind": ("WindZone", "WindZoneMode"),
    "screencapture": ("ScreenCapture",),
    "vehicles": ("WheelCollider", "WheelHit"),
    "terrainphysics": ("TerrainCollider",),
    "terrain": ("TerrainData",),
    "physics2d": ("Collider2D", "Rigidbody2D", "Physics2D"),
}


def missing_runtime_modules(assets, packages):
    disabled = {api: "com.unity.modules." + name
                for name, apis in OPTIONAL_APIS.items()
                if "com.unity.modules." + name not in packages for api in apis}
    if not disabled:
        return
    pattern = re.compile(rb"\b(?:" + b"|".join(api.encode() for api in disabled) + rb")\b")
    language = Language(tree_sitter_c_sharp.language())
    parser = Parser(language)
    identifiers = Query(language, "(identifier) @api")
    for path in sorted(assets.rglob("*.cs")):
        relative = path.relative_to(assets)
        if "Editor" in relative.parts:
            continue
        code = path.read_bytes()
        if not pattern.search(code):
            continue
        root = parser.parse(code).root_node
        for node in QueryCursor(identifiers).captures(root).get("api", []):
            name = node.text.decode("utf-8")
            if name in disabled:
                yield f"{relative}:{node.start_point.row + 1} {name} requires {disabled[name]}"


class ChampionsSourceScope(unittest.TestCase):
    def test_runtime_modules_before_unity_import(self):
        packages = json.loads(PACKAGES.read_text(encoding="utf-8"))["dependencies"]
        issues = sorted(missing_runtime_modules(ROOT / "unity-city/Assets", packages))
        self.assertFalse(issues, "\n".join(issues))

    def test_h4_module_regression(self):
        from tempfile import TemporaryDirectory
        with TemporaryDirectory() as temp:
            assets = Path(temp)
            (assets / "Editor").mkdir()
            (assets / "Editor/Audit.cs").write_text("class Audit { TerrainCollider terrain; }")
            (assets / "Equipment.cs").write_text(
                '// ParticleSystem\nclass Equipment { string label = "WindZone";\n'
                '    UnityEngine.ParticleSystem[] clouds;\n'
                '    void Start() { gameObject.AddComponent<ParticleSystem>(); }\n}')
            self.assertEqual(sorted(missing_runtime_modules(assets, {})), [
                f"Equipment.cs:{line} ParticleSystem requires com.unity.modules.particlesystem"
                for line in (3, 4)])
            enabled = {"com.unity.modules.particlesystem": "1.0.0"}
            self.assertFalse(list(missing_runtime_modules(assets, enabled)))

    def test_marina_and_beach_use_available_unity_modules(self):
        modules = json.loads(PACKAGES.read_text(encoding="utf-8"))["dependencies"]
        assets = ROOT / "unity-city/Assets"
        sails = (assets / "Braxhorn/FlotaV6/BraxZagleV6.cs").read_text(encoding="utf-8")
        beach = (assets / "Mistrzowie/BraxPlazaGracz.cs").read_text(encoding="utf-8")
        if "com.unity.modules.wind" not in modules:
            self.assertNotRegex(sails, r"\bWindZone(?:Mode)?\b")
        if "com.unity.modules.screencapture" not in modules:
            self.assertNotRegex(beach, r"\bScreenCapture\b")
        self.assertIn("com.unity.modules.imageconversion", modules)
        self.assertIn("wiatrPortu*podmuch", sails)
        self.assertIn("lodz.Speed/skala", sails)
        self.assertIn("ProfilZagla.Ruch(", sails)
        self.assertIn("WaitForEndOfFrame()", beach)
        self.assertIn("EncodeToPNG()", beach)
        self.assertLess(beach.index("File.WriteAllBytes("), beach.index('Pokaz("Zdjęcie'))

    def test_diagnostics_scope_and_audit_file(self):
        source=BUILD.read_text(encoding="utf-8")
        code=source.split("static int RecordSourceImportDiagnostics(string reports)",1)[1].split("static void BuildExplorationApk()",1)[0]
        self.assertIn('p.StartsWith("Assets/Source/Mistrzowie/",StringComparison.Ordinal)',code)
        self.assertIn('p=="Assets/Source/Claude/Metro/metro_train.glb"',code)
        self.assertNotIn('p.StartsWith("Assets/Source/")',code)
        self.assertIn('File.WriteAllText(Path.Combine(reports,"source-imports.json")',code)

    def test_compressed_original_car_decoders_present(self):
        manifest=json.loads(PACKAGES.read_text(encoding="utf-8"))["dependencies"]
        self.assertEqual(manifest.get("com.unity.meshopt.decompress"),"0.2.0-exp.1")
        self.assertEqual(manifest.get("com.unity.cloud.ktx"),"3.6.3")
        self.assertEqual(manifest.get("com.unity.cloud.gltfast"),"6.20.0")
        car=(ROOT/"unity-city/Assets/Editor/Mistrzowie/BraxChampionsCarBuilder.cs").read_text(encoding="utf-8")
        self.assertIn('"Assets/Source/Mistrzowie/Vehicles/car_rev.glb"',car)

if __name__=="__main__":
    unittest.main()
