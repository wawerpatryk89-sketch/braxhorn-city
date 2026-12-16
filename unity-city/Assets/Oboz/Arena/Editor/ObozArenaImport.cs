using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.Arena.Editor
{
    // OBÓZ (1.12): import Braxa i Nyxy z eksportu gry Arena (v271) do obozu. Własny plik obozu — wzory siatki, kości,
    // wag, materiału i animacji przepisane 1:1 z NativeFighterImporter Areny (ta sama konwersja osi Z, te same bindpose,
    // ta sama bezstratna redukcja stałych kanałów). Różnice obozowe:
    //  • skład z Ligi, źródło z prywatnej paczki (Assets/Source/Prywatne/Oboz/Arena/SourceData — poza gitem),
    //  • wynik w Assets/PlayableGenerated/Oboz/Arena (NIE w Resources — ZASADA-1 / AGENTS 0B.1.3),
    //  • tekstury postaci: Android 2048 ASTC 4×4 (ZASADA-1 B.1: główne postacie 2K), mipmapy + streaming, bez Read/Write,
    //  • import pomijany, gdy suma źródła się nie zmieniła (szybszy kolejny build).
    public static class ObozArenaImport
    {
        public const string Source = "Assets/Source/Prywatne/Oboz/Arena/SourceData";
        public const string Imported = "Assets/PlayableGenerated/Oboz/Arena";
        public static readonly string[] Postacie = { "BRAX", "NYXA", "VEXA", "KROV", "BULDOG", "NINA", "DANNY", "BOKSER", "PITBULL", "GORYL" };
        static readonly Matrix4x4 Reflection = Matrix4x4.Scale(new Vector3(1, 1, -1));

        public static bool ZrodloJest => Postacie.All(id => File.Exists(Source + "/" + id + "/fighter.json"));

        public static FighterDefinition Definicja(string id) => AssetDatabase.LoadAssetAtPath<FighterDefinition>(Imported + "/" + id + "/" + id + ".asset");

        [MenuItem("BRAXHORN/Obóz/Importuj zawodników Ligi")]
        public static void ImportujWszystko()
        {
            if (!ZrodloJest) throw new FileNotFoundException("Brak paczki postaci Areny (unity-tools/oboz/arena_fighters.py restore)", Source);
            QualitySettings.skinWeights = SkinWeights.Unlimited;
            foreach (var id in Postacie) Importuj(id);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static string Sha(string path)
        {
            using var sha = SHA256.Create(); using var s = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
        }

        static readonly string[] CampClips = { "CAMP_REST", "CAMP_GUARD", "CAMP_WALK", "CAMP_RUN" };
        static readonly string[] AllCampClips = CampClips.Concat(CampMotionContract.Exercises).ToArray();
        static string MotionFile(string id, string clip)
            => "Assets/Source/Prywatne/Oboz/CampMotion/" + id + "/" + clip + ".bytes";

        static string Odcisk(string directory)
        {
            var sb = new StringBuilder("oboz-motion-v6-liga-own-actions-28-camp");
            foreach (var clip in AllCampClips)
                sb.Append('|').Append(clip).Append('=').Append(Sha(MotionFile(Path.GetFileName(directory), clip)));
            foreach (var name in new[] { "fighter.json", "model.bytes", "material.json", "color.png", "normal.png", "metallicSmoothness.png" })
                sb.Append('|').Append(name).Append('=').Append(Sha(directory + "/" + name));
            return sb.ToString();
        }

        // A stamp alone cannot detect a missing or incorrectly linked .anim in
        // the imported Unity project. Check the two sets independently.
        static bool Complete(FighterDefinition fighter, string id, JArray poses)
        {
            if (!fighter || !fighter.complete || !fighter.prefab || fighter.id != id ||
                fighter.actions == null || fighter.actions.Length != poses.Count + AllCampClips.Length) return false;
            var expected = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var pose in poses)
            {
                var key = (string)pose["id"];
                if (string.IsNullOrEmpty(key) || expected.ContainsKey(key)) return false;
                expected.Add(key, (float)pose["duration"]);
            }
            var camp = new HashSet<string>(AllCampClips, StringComparer.Ordinal);
            foreach (var action in fighter.actions)
            {
                if (action == null || string.IsNullOrEmpty(action.id) || !action.clip ||
                    action.clip.name != action.id || !(action.clip.length > 0f) ||
                    !(Mathf.Abs(action.clip.length - action.duration) < .0005f)) return false;
                if (camp.Remove(action.id)) continue;
                if (!expected.TryGetValue(action.id, out var duration) ||
                    !(Mathf.Abs(duration - action.duration) < .0005f)) return false;
                expected.Remove(action.id);
            }
            return expected.Count == 0 && camp.Count == 0;
        }

        static bool MetadataComplete(FighterDefinition fighter, JObject source)
        {
            if (!fighter) return false;
            var aliases = source["aliases"] as JObject;
            if ((fighter.aliases?.Length ?? 0) != (aliases?.Count ?? 0)) return false;
            if (aliases != null)
                foreach (var pair in aliases.Properties())
                    if (!fighter.aliases.Any(a => a != null && a.id == pair.Name && a.source == (string)pair.Value)) return false;
            foreach (var key in new[] { "headReactions", "bodyReactions" })
            {
                var expected = source[key]?.Values<string>().ToArray() ?? Array.Empty<string>();
                var actual = key == "headReactions" ? fighter.headReactions : fighter.bodyReactions;
                if (!(actual ?? Array.Empty<string>()).SequenceEqual(expected)) return false;
            }
            if (fighter.id == "BOKSER")
            {
                var skins = fighter.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length != 1 || !skins[0].sharedMesh || skins[0].sharedMesh.blendShapeCount != 5 ||
                    skins[0].sharedMesh.uv2.Length != skins[0].sharedMesh.vertexCount) return false;
            }
            return true;
        }

        public static FighterDefinition Importuj(string id)
        {
            if (!Postacie.Contains(id)) throw new ArgumentException("Obóz importuje skład z Ligi");
            var directory = Source + "/" + id;
            var output = Imported + "/" + id;
            var stamp = output + "/import-stamp.txt";
            var odcisk = Odcisk(directory);
            var info = JObject.Parse(File.ReadAllText(directory + "/fighter.json"));
            if ((string)info["id"] != id || !(bool)info["complete"]) throw new InvalidDataException(id + ": niepełna paczka akcji");
            var poses = (JArray)info["actions"];
            var gotowa = Definicja(id);
            if (File.Exists(stamp) && File.ReadAllText(stamp) == odcisk && Complete(gotowa, id, poses) && MetadataComplete(gotowa, info))
            {
                Debug.Log("BRAXHORN_OBOZ_ARENA import pominięty (bez zmian): " + id + ", " + gotowa.actions.Length + " akcji");
                return gotowa;
            }
            Directory.CreateDirectory(output + "/Actions");
            AssetDatabase.Refresh();
            var model = ReadPacked(directory + "/model.bytes");
            var rows = (JArray)model["nodes"];
            var nodes = new Transform[rows.Count];
            GameObject root = null;
            try
            {
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    nodes[i] = new GameObject((string)row["name"]).transform;
                    if (i == 0) root = nodes[i].gameObject;
                    var parent = (int)row["parent"];
                    if (parent >= i) throw new InvalidDataException("Nodes must be in parent-first order.");
                    if (parent >= 0) nodes[i].SetParent(nodes[parent], false);
                    var m = ConvertMatrix(row["matrix"]);
                    nodes[i].localPosition = m.GetColumn(3);
                    nodes[i].localRotation = m.rotation;
                    nodes[i].localScale = m.lossyScale;
                    var rebuilt = Matrix4x4.TRS(nodes[i].localPosition, nodes[i].localRotation, nodes[i].localScale);
                    for (var k = 0; k < 16; k++)
                        if (Mathf.Abs(m[k] - rebuilt[k]) > .001f) throw new InvalidDataException(id + ": unsupported shear or reflected scale at " + nodes[i].name);
                }
                var material = ImportMaterial(directory, output);
                var meshIndex = 0;
                foreach (var row in (JArray)model["meshes"])
                {
                    var mesh = CreateMesh(row, nodes, out var bones);
                    var meshPath = output + "/Mesh" + meshIndex++ + ".asset";
                    Upsert(mesh, meshPath);
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    var node = nodes[(int)row["node"]];
                    if (bones.Length > 0)
                    {
                        var renderer = node.gameObject.AddComponent<SkinnedMeshRenderer>();
                        renderer.sharedMesh = mesh;
                        renderer.bones = bones;
                        renderer.rootBone = nodes[0];
                        renderer.sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
                        renderer.quality = SkinQuality.Auto;
                        renderer.updateWhenOffscreen = true;
                        renderer.localBounds = new Bounds(mesh.bounds.center, Vector3.one * 1000);
                        renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
                    }
                    else
                    {
                        node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                        node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
                    }
                }
                root.AddComponent<Animator>();
                root.AddComponent<FighterPosePlayer>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, output + "/" + id + ".prefab");
                var entries = new List<FighterActionClip>();
                foreach (var action in poses)
                {
                    var actionId = (string)action["id"];
                    var clipPath = output + "/Actions/" + actionId + ".anim";
                    var poseFile = directory + "/" + (string)action["file"];
                    if (Sha(poseFile) != (string)action["sha256"]) throw new InvalidDataException(id + "/" + actionId + ": pose hash mismatch.");
                    var clip = ImportAnimation(poseFile, actionId);
                    foreach (string binding in AnimationUtility.GetCurveBindings(clip)
                        .Where(b => b.type == typeof(Transform)).Select(b => b.path).Distinct())
                        if (!string.IsNullOrEmpty(binding) && !root.transform.Find(binding))
                            throw new InvalidDataException(id + "/" + actionId + ": unknown source bone " + binding);
                    Upsert(clip, clipPath);
                    entries.Add(new FighterActionClip { id = actionId, clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath), duration = (float)action["duration"] });
                }
                var definition = ScriptableObject.CreateInstance<FighterDefinition>();
                definition.id = id;
                definition.baseId = (string)info["base"];
                definition.displayName = (string)info["displayName"];
                definition.npc = (bool)info["npc"];
                definition.complete = (bool)info["complete"];
                definition.prefab = prefab;
                definition.aliases = info["aliases"]?.Children<JProperty>()
                    .Select(a => new FighterActionAlias { id = a.Name, source = (string)a.Value }).ToArray()
                    ?? Array.Empty<FighterActionAlias>();
                definition.headReactions = info["headReactions"]?.Values<string>().ToArray() ?? Array.Empty<string>();
                definition.bodyReactions = info["bodyReactions"]?.Values<string>().ToArray() ?? Array.Empty<string>();
                foreach (var name in AllCampClips)
                {
                    var path = output + "/Actions/" + name + ".anim";
                    var motion = ImportAnimation(MotionFile(id, name), name);
                    foreach (string binding in AnimationUtility.GetCurveBindings(motion)
                        .Where(b => b.type == typeof(Transform)).Select(b => b.path).Distinct())
                        if (!string.IsNullOrEmpty(binding) && !root.transform.Find(binding))
                            throw new InvalidDataException(id + "/" + name + ": unknown target bone " + binding);
                    Upsert(motion, path);
                    var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if (!saved || saved.length <= 0f) throw new InvalidDataException(id + "/" + name);
                    entries.Add(new FighterActionClip { id = name, clip = saved, duration = saved.length });
                }
                definition.actions = entries.ToArray();
                foreach (var alias in definition.aliases)
                    if (!entries.Any(a => a.id == alias.source) || entries.Any(a => a.id == alias.id))
                        throw new InvalidDataException(id + ": invalid source action alias " + alias.id);
                foreach (var reaction in definition.headReactions.Concat(definition.bodyReactions))
                    if (!entries.Any(a => a.id == reaction))
                        throw new InvalidDataException(id + ": missing own reaction " + reaction);
                Upsert(definition, output + "/" + id + ".asset");
                var imported = Definicja(id);
                if (Complete(imported, id, poses) && MetadataComplete(imported, info)) File.WriteAllText(stamp, odcisk);
                else
                {
                    if (File.Exists(stamp)) File.Delete(stamp);
                    Debug.LogWarning("BRAXHORN_OBOZ_ARENA " + id + " — niepełny import animacji, wymagane ponowne sprawdzenie");
                }
                Debug.Log("BRAXHORN_OBOZ_ARENA zaimportowano: " + id + ", " + entries.Count + " akcji źródłowych i obozowych");
                return imported;
            }
            finally { if (root) UnityEngine.Object.DestroyImmediate(root); }
        }

        public static Matrix4x4 ConvertMatrix(JToken values)
        {
            if (values == null || values.Count() != 16) throw new InvalidDataException("A transform must contain 16 values.");
            var m = new Matrix4x4();
            for (var i = 0; i < 16; i++) m[i % 4, i / 4] = (float)values[i];
            return Reflection * m * Reflection;
        }

        static JObject ReadPacked(string file)
        {
            using var source = File.OpenRead(file);
            using var gzip = new GZipStream(source, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            return JObject.Parse(reader.ReadToEnd());
        }

        static void Upsert(UnityEngine.Object value, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (existing) { EditorUtility.CopySerialized(value, existing); UnityEngine.Object.DestroyImmediate(value); }
            else AssetDatabase.CreateAsset(value, path);
        }

        static Mesh CreateMesh(JToken row, Transform[] nodes, out Transform[] bones)
        {
            var attributes = row["attributes"];
            var points = attributes["position"]["array"].Values<float>().ToArray();
            var vertices = new Vector3[points.Length / 3];
            for (var i = 0; i < vertices.Length; i++) vertices[i] = new Vector3(points[i * 3], points[i * 3 + 1], -points[i * 3 + 2]);
            var mesh = new Mesh { name = nodes[(int)row["node"]].name, indexFormat = IndexFormat.UInt32, vertices = vertices };
            var normals = attributes["normal"]?["array"]?.Values<float>().ToArray();
            if (normals != null)
            {
                var values = new Vector3[vertices.Length];
                for (var i = 0; i < values.Length; i++) values[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], -normals[i * 3 + 2]);
                mesh.normals = values;
            }
            var uv = attributes["uv"]?["array"]?.Values<float>().ToArray();
            if (uv != null)
            {
                var values = new Vector2[vertices.Length];
                for (var i = 0; i < values.Length; i++) values[i] = new Vector2(uv[i * 2], uv[i * 2 + 1]);
                mesh.uv = values;
            }
            var uv2 = attributes["uv2"]?["array"]?.Values<float>().ToArray();
            if (uv2 != null)
            {
                if (uv2.Length != vertices.Length * 2) throw new InvalidDataException("Second UV map has invalid length.");
                var values = new Vector2[vertices.Length];
                for (var i = 0; i < values.Length; i++) values[i] = new Vector2(uv2[i * 2], uv2[i * 2 + 1]);
                mesh.uv2 = values;
            }
            if (row["blendShapes"] is JArray shapes)
                foreach (var shape in shapes)
                {
                    var delta = shape["deltaVertices"].Values<float>().ToArray();
                    if (delta.Length != vertices.Length * 3) throw new InvalidDataException("Facial shape has invalid length.");
                    var values = new Vector3[vertices.Length];
                    for (var i = 0; i < values.Length; i++) values[i] = new Vector3(delta[i * 3], delta[i * 3 + 1], -delta[i * 3 + 2]);
                    mesh.AddBlendShapeFrame((string)shape["name"], (float)shape["weight"], values, null, null);
                }
            var indices = row["index"]?.Type == JTokenType.Array ? row["index"].Values<int>().ToArray() : Enumerable.Range(0, vertices.Length).ToArray();
            if (indices.Length % 3 != 0) throw new InvalidDataException("Triangle indices are incomplete.");
            for (var i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
            mesh.triangles = indices;
            var sourceBones = row["bones"].Values<int>().ToArray();
            bones = sourceBones.Select(i => nodes[i]).ToArray();
            if (bones.Length > 0)
            {
                var bind = ConvertMatrix(row["bindMatrix"]);
                var bindposes = ((JArray)row["inverses"]).Select(m => ConvertMatrix(m) * bind).ToList();
                var groups = ((JObject)attributes).Properties().Where(p => p.Name.StartsWith("skinWeight", StringComparison.Ordinal)).Select(p => new {
                    weights = p.Value["array"].Values<float>().ToArray(),
                    indices = attributes[p.Name.Replace("Weight", "Index")]["array"].Values<int>().ToArray()
                }).ToArray();
                var counts = new byte[vertices.Length];
                var allWeights = new List<BoneWeight1>(vertices.Length * 8);
                var perVertex = new Dictionary<int, float>();
                var fallbackIndex = bones.Length;
                bones = bones.Concat(new[] { nodes[(int)row["node"]] }).ToArray();
                bindposes.Add(Matrix4x4.identity);
                for (var i = 0; i < vertices.Length; i++)
                {
                    perVertex.Clear();
                    foreach (var group in groups)
                        for (var component = 0; component < 4; component++)
                        {
                            var weight = group.weights[i * 4 + component];
                            if (weight <= 0) continue;
                            var bone = group.indices[i * 4 + component];
                            if (bone < 0 || bone >= sourceBones.Length) throw new InvalidDataException("Bone index is outside skeleton.");
                            perVertex.TryGetValue(bone, out var previous);
                            perVertex[bone] = previous + weight;
                        }
                    if (perVertex.Count == 0) perVertex.Add(fallbackIndex, 1);
                    var sum = perVertex.Values.Sum();
                    if (Mathf.Abs(sum - 1) > .001f) throw new InvalidDataException("Source skin weights are not normalized.");
                    counts[i] = checked((byte)perVertex.Count);
                    foreach (var pair in perVertex.OrderByDescending(p => p.Value)) allWeights.Add(new BoneWeight1 { boneIndex = pair.Key, weight = pair.Value / sum });
                }
                using var nativeCounts = new NativeArray<byte>(counts, Allocator.Temp);
                using var nativeWeights = new NativeArray<BoneWeight1>(allWeights.ToArray(), Allocator.Temp);
                mesh.SetBoneWeights(nativeCounts, nativeWeights);
                mesh.bindposes = bindposes.ToArray();
            }
            if (normals == null) mesh.RecalculateNormals();
            if (uv != null) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material ImportMaterial(string source, string output)
        {
            var data = JObject.Parse(File.ReadAllText(source + "/material.json"));
            foreach (var kind in new[] { "color", "normal", "metallicSmoothness" })
            {
                var path = source + "/" + kind + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (!importer) throw new FileNotFoundException("Missing converted texture", path);
                importer.textureType = kind == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = kind == "color";
                importer.maxTextureSize = 4096;          // źródło (4K kolor) zostaje w edytorze
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = true;
                importer.isReadable = false;
                // ZASADA-1 B.1: główne postacie na Androidzie do 2048, ASTC 4×4 (ostro z bliska), bez crunch.
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "Android", overridden = true, maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_4x4, compressionQuality = 90, textureCompression = TextureImporterCompression.CompressedHQ
                });
                importer.SaveAndReimport();
            }
            var shader = Shader.Find("Braxhorn/Source PBR");
            if (!shader) throw new InvalidOperationException("Source PBR shader is unavailable.");
            var material = new Material(shader);
            var rgb = data["diffuse"].Values<float>().ToArray();
            material.color = new Color(rgb[0], rgb[1], rgb[2], 1).linear;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(source + "/color.png");
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(source + "/normal.png"));
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(source + "/metallicSmoothness.png"));
            material.SetFloat("_Cull", (bool)data["doubleSided"] ? (float)CullMode.Off : (float)CullMode.Back);
            material.enableInstancing = false;
            var pathOut = output + "/Material.mat";
            Upsert(material, pathOut);
            return AssetDatabase.LoadAssetAtPath<Material>(pathOut);
        }

        public static AnimationClip ImportAnimation(string file, string name)
        {
            using var stream = File.OpenRead(file);
            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new BinaryReader(gzip, Encoding.UTF8);
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "BAP1") throw new InvalidDataException("Unsupported pose format.");
            var nodeCount = reader.ReadInt32();
            var frameCount = reader.ReadInt32();
            if (nodeCount <= 0 || nodeCount > 4096 || frameCount < 2 || frameCount > 36000) throw new InvalidDataException("Pose dimensions are invalid.");
            var paths = new string[nodeCount];
            for (var i = 0; i < paths.Length; i++)
            {
                var length = reader.ReadInt32();
                if (length < 0 || length > 65536) throw new InvalidDataException("Invalid bone path.");
                paths[i] = Encoding.UTF8.GetString(reader.ReadBytes(length));
            }
            var times = new float[frameCount];
            for (var i = 0; i < times.Length; i++) { times[i] = reader.ReadSingle(); if (i > 0 && times[i] <= times[i - 1]) throw new InvalidDataException("Sample times must increase."); }
            var values = new float[checked(nodeCount * frameCount * 10)];
            for (var i = 0; i < values.Length; i++) { values[i] = reader.ReadSingle(); if (float.IsNaN(values[i]) || float.IsInfinity(values[i])) throw new InvalidDataException("Nonfinite pose."); }
            if (reader.Read() != -1) throw new InvalidDataException("Unexpected pose data.");
            var clip = new AnimationClip { name = name, frameRate = CampClips.Contains(name) ? 30 : 60, legacy = false };
            var properties = new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w", "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
            for (var node = 0; node < nodeCount; node++)
                for (var component = 0; component < 10; component++)
                {
                    var keys = new Keyframe[frameCount];
                    for (var frame = 0; frame < frameCount; frame++)
                    {
                        var v = values[(frame * nodeCount + node) * 10 + component];
                        if (component == 2 || component == 3 || component == 4) v = -v;
                        keys[frame] = new Keyframe(times[frame], v);
                    }
                    if (keys.All(key => key.value == keys[0].value))
                        keys = new[] { keys[0], keys[keys.Length - 1] };
                    var curve = new AnimationCurve(keys);
                    for (var frame = 0; frame < keys.Length; frame++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(curve, frame, AnimationUtility.TangentMode.Linear);
                        AnimationUtility.SetKeyRightTangentMode(curve, frame, AnimationUtility.TangentMode.Linear);
                    }
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(paths[node], typeof(Transform), properties[component]), curve);
                }
            clip.EnsureQuaternionContinuity();
            return clip;
        }
    }
}
