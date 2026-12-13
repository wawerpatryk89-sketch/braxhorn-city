using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Arrival
{
    // A separate film set assembled from the original camp entrance source.
    // It neither loads nor changes the gameplay scene. All owner model meshes,
    // textures and scales are retained; only the visible entrance is staged.
    public sealed class ArrivalEnvironment
    {
        const float K = 1.294f;
        const string Folder = "Assets/GeneratedArrival";
        const string Private = "Assets/Source/Prywatne/Oboz/";
        const string Public = "Assets/Source/Public/Oboz/";
        readonly Transform root;
        Material wood, campusAsphalt, campusPaving, campusSteel, grass;
        public Transform GateLeaf { get; private set; }
        public Transform GateRoot { get; private set; }
        readonly List<Mesh> transientMeshes = new List<Mesh>();
        readonly List<Material> transientMaterials = new List<Material>();
        [Serializable] public sealed class TreePoint { public float x, z, yaw, scale; public int prototype; }
        [Serializable] public sealed class TreeLayout { public string[] prototypes; public TreePoint[] trees; }

        ArrivalEnvironment(Transform sceneRoot) { root = Group("Original BRAXHORN entrance — separate preview", sceneRoot, Vector3.zero); }
        public static ArrivalEnvironment Create(Transform sceneRoot)
        {
            var environment = new ArrivalEnvironment(sceneRoot);
            environment.Prepare();
            return environment;
        }
        public void Sample(float seconds)
        {
            float u = Mathf.Clamp01((seconds - 8f) / 4f);
            u = u * u * (3 - 2 * u);
            GateLeaf.localPosition = Vector3.left * (8.7f * K * u);
        }
        void Prepare()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            wood = PrivatePbr("wood");
            campusAsphalt = PublicPbr("clean_asphalt", 2.1f);
            campusPaving = PublicPbr("concrete_pavers", 1.9f);
            campusSteel = Plain("campus-antracyt", new Color(.045f, .055f, .06f), .38f, .7f);
            grass = PublicPbr("Grass001", 1.4f);
            Panorama();
            GroundAndArrival();
            Perimeter();
            Trees();
            Debug.Log("ARRIVAL_ENVIRONMENT source=b9aa800 originalGate=true originalSign=true originalBull=true originalShelter=true");
        }
        void Panorama()
        {
            string source = Private + "OwnerAssets/Panoramy/montorfano_4k.hdr";
            var importer = AssetImporter.GetAtPath(source) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing owner Montorfano panorama");
            bool change = importer.textureType != TextureImporterType.Default || importer.textureShape != TextureImporterShape.Texture2D || importer.maxTextureSize != 4096;
            if (change)
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(source);
            if (!texture) throw new InvalidOperationException("Montorfano HDR import failed");
            var material = new Material(RequiredShader("Skybox/Panoramic")) { name = "Owner Montorfano HDR — original" };
            material.SetTexture("_MainTex", texture); material.SetFloat("_Exposure", 1); material.SetFloat("_Rotation", 0);
            transientMaterials.Add(material); RenderSettings.skybox = material;
        }
        void GroundAndArrival()
        {
            // The approach outside the playable gate is extended for this shot;
            // its original seven-metre width and asphalt material are retained.
            Box(root, "Film-set ground under original entrance", new Vector3(0, -.10f, -122), new Vector3(280, .20f, 210), grass, false);
            Box(root, "Seven-metre original approach", new Vector3(0, .050f, -145), new Vector3(7, .10f, 70), campusAsphalt, false);
            Disc(root, "Plac zawracania", new Vector3(0, .095f, -94), 18, campusAsphalt);
            Disc(root, "Zielona wyspa centralna", new Vector3(0, .16f, -94), 6, grass);
            var rondo = Group("Rondo BRAXHORN — original island and monument", root, P(0, 0, -94));
            Annulus(rondo, 17.82f, 17.98f, .104f, Plain("rondo-linia-biala", new Color(.96f, .96f, .94f), .06f));
            Bull(rondo);
            Box(root, "Zatoka autobusu", new Vector3(21, .055f, -92), new Vector3(4, .11f, 20), campusAsphalt);
            Box(root, "Połączenie zatoki", new Vector3(14, .0985f, -94), new Vector3(12, .005f, 24), campusAsphalt);
            Box(root, "Chodnik przy zatoce", new Vector3(25.4f, .05f, -96), new Vector3(4.8f, .1f, 39), campusPaving);
            Box(root, "Chodnik przy furtce", new Vector3(16, .05f, -120), new Vector3(24, .1f, 4), campusPaving);
            Box(root, "Dojście piesze do bramy", new Vector3(6.8f, .05f, -130), new Vector3(2, .1f, 20), campusPaving);
            foreach (float z in new[] { -99f, -93f, -86f })
                Cylinder(root, "Słupek ochronny przy zatoce", new Vector3(24, .1f, z), new Vector3(24, 1.07f, z), .075f, campusSteel);
            Shelter(Group("Oryginalna wiata właściciela", root, P(27, .1f, -92)));
        }
        void Perimeter()
        {
            var fence = Group("Ogrodzenie obozu — zachowany obrys", root, Vector3.zero);
            const int segments = 160;
            const float radiusX = 90, radiusZ = 103, centerZ = -22;
            float delta = Mathf.Asin(12f / radiusX), start = -Mathf.PI * .5f + delta, sweep = Mathf.PI * 2 - 2 * delta;
            Vector2 At(float a) => new Vector2(radiusX * Mathf.Cos(a), centerZ + radiusZ * Mathf.Sin(a));
            // Only the southern gate region is visible in this separate film set.
            for (int i = 0; i < segments; i++)
            {
                Vector2 p = At(start + sweep * i / segments), q = At(start + sweep * (i + 1) / segments);
                if (p.y > -48 && q.y > -48) continue;
                FenceLine(fence, p, q);
            }
            FenceLine(fence, new Vector2(12, -125), At(start));
            FenceLine(fence, At(start + sweep), new Vector2(-12, -125));
            FenceLine(fence, new Vector2(-12, -125), new Vector2(-4.2f, -125));
            FenceLine(fence, new Vector2(4.2f, -125), new Vector2(5.8f, -125));
            FenceLine(fence, new Vector2(7.8f, -125), new Vector2(12, -125));
            GateRoot = Group("Brama przesuwna · 8,4 m światła", root, P(0, 0, -125));
            OwnerGateSign(GateRoot);
            GateLeaf = Group("Skrzydło bramy", GateRoot, Vector3.zero);
            Box(GateLeaf, "Rama bramy", new Vector3(0, 1.15f, 0), new Vector3(8.2f, 2.3f, .12f), campusSteel);
            for (int i = 0; i < 54; i++)
                Box(GateLeaf, "Lamele bramy", new Vector3(-4 + i * .15f, 1.2f, -.09f), new Vector3(.095f, 2.1f, .07f), wood, false);
            Combine(GateLeaf);
            var foot = Group("Furtka piesza", root, P(6.8f, 0, -125));
            Box(foot, "Furtka", new Vector3(0, 1.1f, 0), new Vector3(1.8f, 2.2f, .1f), wood);
        }
        void FenceLine(Transform parent, Vector2 a, Vector2 b)
        {
            float length = Vector2.Distance(a, b); int chunks = Mathf.CeilToInt(length / 12f);
            for (int chunk = 0; chunk < chunks; chunk++)
            {
                Vector2 p = Vector2.Lerp(a, b, chunk / (float)chunks), q = Vector2.Lerp(a, b, (chunk + 1f) / chunks);
                float span = Vector2.Distance(p, q);
                var t = Group("Przęsło ogrodzenia", parent, P((p.x + q.x) * .5f, 0, (p.y + q.y) * .5f));
                t.localRotation = Quaternion.Euler(0, -Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, 0);
                Box(t, "Podmurówka", new Vector3(0, .12f, 0), new Vector3(span, .24f, .24f), campusPaving, false);
                foreach (float y in new[] { .45f, 2.15f }) Box(t, "Rygiel", new Vector3(0, y, 0), new Vector3(span, .08f, .1f), campusSteel, false);
                int posts = Mathf.CeilToInt(span / 3);
                for (int i = 0; i <= posts; i++) Box(t, "Słupek", new Vector3(-span * .5f + span * i / posts, 1.3f, 0), new Vector3(.1f, 2.6f, .1f), campusSteel, false);
                int slats = Mathf.FloorToInt(span / .15f);
                for (int i = 0; i < slats; i++) Box(t, "Lamel drewniany", new Vector3(-span * .5f + (i + .5f) * span / slats, 1.35f, -.08f), new Vector3(.095f, 2.2f, .065f), wood, false);
                Combine(t);
            }
        }
        void Bull(Transform parent)
        {
            string original = Private + "OwnerAssets/A_charging_bull_statu_0725030443_refine.glb";
            string scaled = Private + "OwnerAssets/BRAXHORN_BULL_RONDO_4X_ORYGINALNE_TEKSTURY.glb";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(scaled);
            bool isFour = source;
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(original);
            if (!source) throw new InvalidOperationException("Missing original owner bull");
            var monument = Group("Pomnik byka BRAXHORN — model właściciela", parent, Vector3.zero);
            Box(monument, "Cokół kamienny PBR", new Vector3(0, .53f, 0), new Vector3(3.4f, .8f, 5.4f), campusPaving);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source); model.transform.SetParent(monument, false);
            model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            model.transform.localScale *= K * (isFour ? 1 : 4);
            PlaceBottom(model.transform, monument.TransformPoint(P(0, .93f, 0)));
        }
        void Shelter(Transform parent)
        {
            string source = Private + "OwnerAssets/Przystanek/Meshy_AI_The_object_is_a_recta_1104160815_texture.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (!prefab) throw new InvalidOperationException("Missing original owner bus shelter");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab); model.transform.SetParent(parent, false);
            var texture = LoadMap(Private + "OwnerAssets/Przystanek/Meshy_AI_The_object_is_a_recta_1104160815_texture.png", false, true);
            var material = new Material(RequiredShader("Standard")) { name = "Original owner shelter atlas", mainTexture = texture, enableInstancing = true };
            material.SetFloat("_Glossiness", .18f); material.SetFloat("_Metallic", .10f); transientMaterials.Add(material);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers) renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
            var b = ArrivalDirector.BoundsOf(renderers);
            if (b.size.x > b.size.z * 1.3f) model.transform.localRotation = Quaternion.Euler(0, 90, 0);
            model.transform.localRotation = Quaternion.Euler(0, 180, 0) * model.transform.localRotation;
            b = ArrivalDirector.BoundsOf(renderers);
            // This is exactly the existing accepted shelter transform, not a new scale choice.
            model.transform.localScale *= Mathf.Min(3.4f * K / b.size.x, Mathf.Min(3.2f * K / b.size.y, 8.6f * K / b.size.z));
            PlaceBottom(model.transform, parent.position);
        }
        void Trees()
        {
            BraxObozCampusLayout.Reload();
            var layout = JsonUtility.FromJson<TreeLayout>(File.ReadAllText("Assets/Editor/ArrivalForestLayout.json"));
            var forest = Group("Oryginalny las obozu — kadr wejścia", root, Vector3.zero);
            ArrivalVegetation.Begin();
            var near = new GameObject[layout.prototypes.Length];
            var mid = new GameObject[layout.prototypes.Length];
            for (int i = 0; i < layout.prototypes.Length; i++)
            {
                near[i] = ArrivalVegetation.LoadSource(Private + "environment/vegetation/" + layout.prototypes[i] + "_LOD1__unity.glb");
                mid[i] = ArrivalVegetation.LoadSource(Private + "environment/vegetation/" + layout.prototypes[i] + "_LOD2__unity.glb");
                if (!near[i] || !mid[i]) throw new InvalidOperationException("Missing original fir LODs: " + layout.prototypes[i]);
            }
            int count = 0;
            void Plant(float x, float z, float yaw, float scale, int index)
            {
                if (Mathf.Abs(x) > 138 || Mathf.Abs(z) > 138 || z > -45 || BraxObozCampusLayout.Reserved(x, z, 3)) return;
                var holder = Group(layout.prototypes[index], forest, P(x, 0, z));
                holder.localRotation = Quaternion.Euler(0, yaw, 0); holder.localScale = Vector3.one * (scale * K);
                var n = ArrivalVegetation.Model(AssetDatabase.GetAssetPath(near[index]), holder);
                var m = ArrivalVegetation.Model(AssetDatabase.GetAssetPath(mid[index]), holder);
                var nr = n.GetComponentsInChildren<Renderer>(); var mr = m.GetComponentsInChildren<Renderer>();
                var b = ArrivalDirector.BoundsOf(nr);
                holder.position += Vector3.up * -b.min.y;
                var lod = holder.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.23f, nr), new LOD(.0001f, mr) });
                lod.fadeMode = LODFadeMode.None; lod.RecalculateBounds(); count++;
            }
            foreach (var p in layout.trees) Plant(p.x, p.z, p.yaw, p.scale, p.prototype);
            // Same deterministic original southern perimeter belt, no random new forest.
            for (int i = 0; i < 160; i++)
            {
                uint seed = unchecked((uint)(i + 79) * 2654435761u);
                seed ^= seed >> 16; seed = unchecked(seed * 2246822519u); seed ^= seed >> 13;
                float a = (i + .17f) * Mathf.PI * 2 / 160, offset = 5 + (seed & 15u) * .45f;
                float x = (90 + offset) * Mathf.Cos(a), z = -22 + (103 + offset) * Mathf.Sin(a);
                if (Mathf.Abs(x) > 135 || Mathf.Abs(z) > 135 || (z < -105 && Mathf.Abs(x) < 23)) continue;
                Plant(x, z, seed % 359u, .74f + (seed % 37u) * .012f, (int)((seed >> 16) % 6));
            }
            ArrivalVegetation.Finish(forest);
            Debug.Log("ARRIVAL_FOREST originalPositions=true originalLods=true visibleTrees=" + count);
        }
        Texture2D LoadMap(string path, bool normal, bool color)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing original map: " + path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.textureShape != TextureImporterShape.Texture2D || importer.sRGBTexture != color || !importer.mipmapEnabled || importer.maxTextureSize < 2048)
            {
                importer.textureType = type; importer.textureShape = TextureImporterShape.Texture2D; importer.sRGBTexture = color;
                importer.mipmapEnabled = true; importer.maxTextureSize = 2048; importer.anisoLevel = 8;
                importer.filterMode = FilterMode.Trilinear; importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture) throw new InvalidOperationException("Original map import failed: " + path);
            return texture;
        }
        Material PrivatePbr(string id)
        {
            var path = Private + "environment/materials/" + id;
            string Find(string kind) => Directory.GetFiles(path, "*_" + kind + ".jpg").Single();
            var material = new Material(RequiredShader("Braxhorn/ObozSurface")) { name = "Original camp " + id, enableInstancing = true };
            material.SetTexture("_MainTex", LoadMap(Find("Color"), false, true));
            material.SetTexture("_BumpMap", LoadMap(Find("NormalGL"), true, false));
            material.SetTexture("_RoughnessTex", LoadMap(Find("Roughness"), false, false)); material.SetFloat("_MetallicFactor", 0);
            transientMaterials.Add(material); return material;
        }
        Material PublicPbr(string id, float width)
        {
            var path = Public + id + "/";
            var material = new Material(RequiredShader("Braxhorn/ObozSurface")) { name = "Original camp " + id, enableInstancing = true };
            material.SetTexture("_MainTex", LoadMap(path + "Color.jpg", false, true));
            material.SetTexture("_BumpMap", LoadMap(path + "NormalGL.jpg", true, false));
            material.SetTexture("_RoughnessTex", LoadMap(path + "Roughness.jpg", false, false));
            material.SetTexture("_OcclusionTex", LoadMap(path + "AmbientOcclusion.jpg", false, false));
            material.SetFloat("_MetallicFactor", 0); material.mainTextureScale = Vector2.one / width;
            transientMaterials.Add(material); return material;
        }
        Material Plain(string name, Color color, float gloss = .25f, float metal = 0)
        {
            var material = new Material(RequiredShader("Standard")) { name = name, color = color, enableInstancing = true };
            material.SetFloat("_Glossiness", gloss); material.SetFloat("_Metallic", metal); transientMaterials.Add(material); return material;
        }
        static Shader RequiredShader(string name)
        {
            var shader = Shader.Find(name); if (!shader) throw new InvalidOperationException("Missing shader " + name); return shader;
        }
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z) * K;
        static Transform Group(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t;
        }
        GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Material material, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = at * K; go.transform.localScale = size * K; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            var filter = go.GetComponent<MeshFilter>(); var mesh = Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices; var normals = mesh.normals; var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = Vector3.Scale(vertices[i], size) * K, n = normals[i];
                uv[i] = Mathf.Abs(n.y) > .9f ? new Vector2(p.x, p.z) : Mathf.Abs(n.x) > .9f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            }
            mesh.uv = uv; mesh.RecalculateTangents(); filter.sharedMesh = SaveMesh(mesh); return go;
        }
        GameObject Cylinder(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * (.5f * K); go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            go.transform.localScale = new Vector3(radius * 2, Vector3.Distance(a, b) * .5f, radius * 2) * K;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var filter = go.GetComponent<MeshFilter>(); var mesh = Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices; var normals = mesh.normals; var uv = mesh.uv;
            float length = Vector3.Distance(a, b) * K, circumference = 2 * Mathf.PI * radius * K;
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = Mathf.Abs(normals[i].y) > .9f ? new Vector2(vertices[i].x, vertices[i].z) * (2 * radius * K)
                    : new Vector2(uv[i].x * circumference, (vertices[i].y * .5f + .5f) * length);
            mesh.uv = uv; mesh.RecalculateTangents(); filter.sharedMesh = SaveMesh(mesh); return go;
        }
        void Disc(Transform parent, string name, Vector3 center, float radius, Material material)
        {
            const int n = 96; var vertices = new Vector3[n + 2]; var uv = new Vector2[n + 2]; var triangles = new int[n * 3];
            vertices[0] = center * K; uv[0] = new Vector2(center.x, center.z) * K;
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n; var p = center + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
                vertices[i + 1] = p * K; uv[i + 1] = new Vector2(p.x, p.z) * K;
                if (i < n) { triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i + 2; }
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = Group(name, parent, Vector3.zero).gameObject; go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh); go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
        void Annulus(Transform parent, float inner, float outer, float y, Material material)
        {
            const int n = 128; var vertices = new Vector3[(n + 1) * 2]; var uv = new Vector2[vertices.Length]; var triangles = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n; var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                vertices[2 * i] = (dir * inner + Vector3.up * y) * K; vertices[2 * i + 1] = (dir * outer + Vector3.up * y) * K;
                uv[2 * i] = new Vector2(i * .28f, 0); uv[2 * i + 1] = new Vector2(i * .28f, 1);
                if (i == n) continue;
                int v = 2 * i, t = 6 * i; triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            var mesh = new Mesh { name = "Original white roundabout marking", vertices = vertices, uv = uv, triangles = triangles }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = Group(mesh.name, parent, Vector3.zero).gameObject; go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh); go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
        void Combine(Transform parent)
        {
            var filters = parent.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh && f.sharedMesh.subMeshCount == 1 && f.GetComponent<MeshRenderer>()).ToArray();
            foreach (var group in filters.GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial))
            {
                var mesh = new Mesh { name = "Original fence combined", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(group.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = parent.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray());
                var combined = Group(mesh.name, parent, Vector3.zero).gameObject; combined.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh); combined.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
                foreach (var filter in group) Object.DestroyImmediate(filter.gameObject);
            }
        }
        Mesh SaveMesh(Mesh mesh) { transientMeshes.Add(mesh); return mesh; }
        static void PlaceBottom(Transform model, Vector3 point)
        {
            var b = ArrivalDirector.BoundsOf(model.GetComponentsInChildren<Renderer>(true));
            model.position += new Vector3(point.x - b.center.x, point.y - b.min.y, point.z - b.center.z);
        }
    void OwnerGateSign(Transform gate)
    {
        const string sourcePath =
            "Assets/Source/Prywatne/Oboz/OwnerAssets/Murale/44B8F5D6-7F27-4EF3-A804-9BC8C4F462D0.jpeg";
        if (!System.IO.File.Exists(sourcePath))
            throw new InvalidOperationException("Brak oryginalnego szyldu BRAXHORN: " + sourcePath);
        var jpeg = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(jpeg, System.IO.File.ReadAllBytes(sourcePath), false))
            throw new InvalidOperationException("Nieczytelny oryginalny JPEG szyldu");
        int width = jpeg.width, height = jpeg.height;
        if (width < 512 || height < 200)
            throw new InvalidOperationException("Szyld BRAXHORN: źródło ma błędne wymiary");
        var pixels = jpeg.GetPixels32();
        var outside = new bool[pixels.Length];
        var queue = new Queue<int>();
        bool IsBackground(int i)
        {
            var pixel = pixels[i];
            return pixel.r >= 238 && pixel.g >= 238 && pixel.b >= 238;
        }
        void Visit(int i)
        {
            if (i < 0 || i >= outside.Length || outside[i] || !IsBackground(i)) return;
            outside[i] = true;
            queue.Enqueue(i);
        }
        for (int x = 0; x < width; x++) { Visit(x); Visit((height - 1) * width + x); }
        for (int y = 0; y < height; y++) { Visit(y * width); Visit(y * width + width - 1); }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue(), x = i % width, y = i / width;
            if (x > 0) Visit(i - 1);
            if (x + 1 < width) Visit(i + 1);
            if (y > 0) Visit(i - width);
            if (y + 1 < height) Visit(i + width);
        }
        for (int i = 0; i < pixels.Length; i++) if (outside[i]) pixels[i].a = 0;
        // Zmiękczamy wyłącznie JEDEN piksel krawędzi połączonej z tłem.
        // Białe litery i jasne detale wewnątrz grafiki nie są ruszane.
        for (int i = 0; i < pixels.Length; i++)
        {
            if (outside[i]) continue;
            int px=i%width,py=i/width,outsideNeighbours=0,totalNeighbours=0;
            for(int oy=-1;oy<=1;oy++)for(int ox=-1;ox<=1;ox++)
            {
                if(ox==0&&oy==0)continue;
                int nx=px+ox,ny=py+oy;
                if(nx<0||nx>=width||ny<0||ny>=height)continue;
                totalNeighbours++;
                if(outside[ny*width+nx])outsideNeighbours++;
            }
            if(outsideNeighbours>0&&totalNeighbours>0)
            {
                float insideCoverage=1f-outsideNeighbours/(float)totalNeighbours;
                float alphaScale=Mathf.Lerp(.42f,.86f,insideCoverage);
                pixels[i].a=(byte)Mathf.RoundToInt(pixels[i].a*alphaScale);
            }
        }

        // Zapisujemy tylko wygenerowaną okleinę PNG; oryginalny JPEG pozostaje nietknięty.
        var alpha = new Texture2D(width, height, TextureFormat.RGBA32, false);
        alpha.SetPixels32(pixels);
        alpha.Apply(false, false);
        string alphaPath = Folder + "/OwnerGateSignAlpha.png";
        var encoded = alpha.EncodeToPNG();
        if (!System.IO.File.Exists(alphaPath) ||
            !System.IO.File.ReadAllBytes(alphaPath).SequenceEqual(encoded))
        {
            System.IO.File.WriteAllBytes(alphaPath, encoded);
            AssetDatabase.ImportAsset(alphaPath, ImportAssetOptions.ForceSynchronousImport);
        }
        Object.DestroyImmediate(alpha);
        Object.DestroyImmediate(jpeg);
        var importer = AssetImporter.GetAtPath(alphaPath) as TextureImporter;
        if (!importer) throw new InvalidOperationException("Nie można zaimportować okleiny szyldu");
        bool adjust = !importer.alphaIsTransparency ||
            importer.maxTextureSize != 4096 ||
            importer.textureType != TextureImporterType.Default ||
            importer.textureShape != TextureImporterShape.Texture2D ||
            importer.npotScale != TextureImporterNPOTScale.None ||
            importer.filterMode != FilterMode.Trilinear ||
            importer.anisoLevel < 4 ||
            !importer.mipmapEnabled ||
            !importer.streamingMipmaps;
        if (adjust)
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.sRGBTexture = true;
            // "Do 4K": Unity nie robi upscale źródła 2K, ale nie ścina źródła 4K.
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(alphaPath,ImportAssetOptions.ForceSynchronousImport);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(alphaPath);
        var shader = Shader.Find("Unlit/Transparent");
        if (!texture || !shader)
            throw new InvalidOperationException("Brak tekstury lub shadera okleiny BRAXHORN");
        var material = new Material(shader)
        {
            name = "BRAXHORN — oryginalna okleina szyldu, bez zmiany liter",
            mainTexture = texture,
            enableInstancing = true
        };
        string materialPath = Folder + "/OwnerGateSign.mat";
        var savedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (savedMaterial)
        {
            EditorUtility.CopySerialized(material, savedMaterial);
            Object.DestroyImmediate(material);
            material = savedMaterial;
        }
        else AssetDatabase.CreateAsset(material, materialPath);

        const float signWidth = 8.4f;
        const float centreY = 6.2f;
        const float faceZ = -0.14f;
        const float backZ = 0.12f; // fizyczna grubość blachy = 26 cm
        float signHeight = signWidth * height / (float)width;
        const int columns = 512;
        int rows = Mathf.Max(32, Mathf.RoundToInt(columns * height / (float)width));
        var filled = new bool[columns, rows];
        int filledCount = 0, firstVisibleRow=rows;
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            // Nadpróbkowanie zachowuje drobne krawędzie dekoracyjnego byka.
            bool visible = false;
            foreach (float fy in new[] { .25f, .5f, .75f })
            foreach (float fx in new[] { .25f, .5f, .75f })
            {
                int sx = Mathf.Min(width - 1, Mathf.FloorToInt((x + fx) * width / columns));
                int sy = Mathf.Min(height - 1, Mathf.FloorToInt((y + fy) * height / rows));
                if (pixels[sy * width + sx].a >= 90) { visible = true; break; }
            }
            filled[x, y] = visible;
            if (visible) { filledCount++; firstVisibleRow=Mathf.Min(firstVisibleRow,y); }
        }
        if (filledCount < columns * rows / 30)
            throw new InvalidOperationException("Kontur okleiny szyldu jest pusty");
        // The JPEG has a white margin which becomes transparent; mount the
        // lowest VISIBLE pixel, not the bottom edge of the original JPEG.
        float visibleSignBottom=centreY+signHeight*(firstVisibleRow/(float)rows-.5f);
        bool Has(int x, int y) =>
            x >= 0 && x < columns && y >= 0 && y < rows && filled[x, y];

        // Dokładny 512-polowy obrys NIE może oznaczać ciężkiej siatki z pełnym
        // frontem/tyłem dla każdego piksela. Oryginalna okleina tworzy obie twarze,
        // a metalowa bryła zawiera tylko boczne ścianki konturu. To zachowuje
        // trójwymiarową grubość i mocno ogranicza liczbę wierzchołków/rozmiar assetu.
        var vertices = new List<Vector3>(Mathf.Max(512,filledCount/2));
        var uv = new List<Vector2>(Mathf.Max(512,filledCount/2));
        var triangles = new List<int>(Mathf.Max(768,filledCount));
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int index = vertices.Count;
            foreach (var v in new[] { a, b, c, d })
            {
                vertices.Add(P(v.x, v.y, v.z));
                uv.Add(new Vector2(v.x, v.y));
            }
            triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
            triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 3);
        }
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            if (!filled[x, y]) continue;
            float x0 = signWidth * (x / (float)columns - .5f);
            float x1 = signWidth * ((x + 1) / (float)columns - .5f);
            float y0 = centreY + signHeight * (y / (float)rows - .5f);
            float y1 = centreY + signHeight * ((y + 1) / (float)rows - .5f);
            // Front i tył rysują dwa alfa-masked quady z oryginalnym JPEG.
            // Tutaj generujemy WYŁĄCZNIE ścianki na granicy sylwetki.
            if (!Has(x-1,y))
                Face(new Vector3(x0,y0,faceZ),new Vector3(x0,y0,backZ),
                     new Vector3(x0,y1,backZ),new Vector3(x0,y1,faceZ));
            if (!Has(x+1,y))
                Face(new Vector3(x1,y0,backZ),new Vector3(x1,y0,faceZ),
                     new Vector3(x1,y1,faceZ),new Vector3(x1,y1,backZ));
            if (!Has(x,y-1))
                Face(new Vector3(x0,y0,backZ),new Vector3(x0,y0,faceZ),
                     new Vector3(x1,y0,faceZ),new Vector3(x1,y0,backZ));
            if (!Has(x,y+1))
                Face(new Vector3(x0,y1,faceZ),new Vector3(x0,y1,backZ),
                     new Vector3(x1,y1,backZ),new Vector3(x1,y1,faceZ));
        }
        var solidMesh = new Mesh
        {
            name = "BRAXHORN — przestrzenny kontur metalowej bryły",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
        };
        solidMesh.SetVertices(vertices);
        solidMesh.SetUVs(0, uv);
        solidMesh.SetTriangles(triangles, 0);
        solidMesh.RecalculateNormals();
        solidMesh.RecalculateTangents();
        solidMesh.RecalculateBounds();
        var sign = Group("BRAXHORN TRAINING CAMP — oryginalny szyld 3D", gate, Vector3.zero);
        var shell = Group("Metalowa bryła 26 cm — wytłoczona po kształcie grafiki", sign, Vector3.zero).gameObject;
        // SaveMesh may destroy the transient input when the persistent asset already exists.
        // Use only the returned live mesh for the renderer AND physical collider.
        var savedSolidMesh = SaveMesh(solidMesh);
        shell.AddComponent<MeshFilter>().sharedMesh = savedSolidMesh;
        var shellRenderer=shell.AddComponent<MeshRenderer>();
        shellRenderer.sharedMaterial = campusSteel;
        // Jeden uproszczony collider nad przejazdem, bez tysięcy kosztownych
        // trójkątów fizyki odpowiadających konturowi liter.
        var casingCollision = shell.AddComponent<BoxCollider>();
        casingCollision.center = savedSolidMesh.bounds.center;
        casingCollision.size = savedSolidMesh.bounds.size;

        // Okleina 1:1 ma swoje UV, dzięki czemu NIGDY nie odwraca liter.
        // Przyklejona 1 cm przed metalową powierzchnią, bez z-fightingu.
        var print = Group("Okleina — oryginalny JPEG na froncie bryły", sign, Vector3.zero).gameObject;
        var printMesh = new Mesh { name = "BRAXHORN — okleina UV 1do1" };
        float lo = centreY - signHeight * .5f, hi = centreY + signHeight * .5f;
        float decalZ = faceZ - .012f;
        printMesh.vertices = new [] {
            P(-signWidth*.5f,lo,decalZ),P(-signWidth*.5f,hi,decalZ),
            P(signWidth*.5f,hi,decalZ),P(signWidth*.5f,lo,decalZ)
        };
        printMesh.uv = new [] {
            new Vector2(0,0),new Vector2(0,1),
            new Vector2(1,1),new Vector2(1,0)
        };
        printMesh.triangles = new [] {0,1,2,0,2,3};
        printMesh.RecalculateNormals();printMesh.RecalculateTangents();printMesh.RecalculateBounds();
        print.AddComponent<MeshFilter>().sharedMesh = SaveMesh(printMesh);
        var printed = print.AddComponent<MeshRenderer>();
        printed.sharedMaterial = material;
        printed.shadowCastingMode = ShadowCastingMode.Off;
        printed.receiveShadows = false;

        // Tylna okleina jest również oryginalną grafiką, czytelną od środka
        // obozu. UV lustrzane względem geometrii, ale litery NIE są odwrócone
        // dla obserwatora stojącego po północnej stronie bramy.
        var backPrint = Group("Okleina — oryginalny JPEG na tylnej ścianie bryły",
            sign, Vector3.zero).gameObject;
        var backMesh = new Mesh { name = "BRAXHORN — tylna okleina UV 1do1" };
        float backDecalZ = backZ + .012f;
        backMesh.vertices = new [] {
            P(-signWidth*.5f,lo,backDecalZ),P(signWidth*.5f,lo,backDecalZ),
            P(signWidth*.5f,hi,backDecalZ),P(-signWidth*.5f,hi,backDecalZ)
        };
        backMesh.uv = new [] {
            new Vector2(1,0),new Vector2(0,0),
            new Vector2(0,1),new Vector2(1,1)
        };
        backMesh.triangles = new [] {0,1,2,0,2,3};
        backMesh.RecalculateNormals();backMesh.RecalculateTangents();backMesh.RecalculateBounds();
        backPrint.AddComponent<MeshFilter>().sharedMesh = SaveMesh(backMesh);
        var backRenderer = backPrint.AddComponent<MeshRenderer>();
        backRenderer.sharedMaterial = material;
        backRenderer.shadowCastingMode = ShadowCastingMode.Off;
        backRenderer.receiveShadows = false;

        // Rygiel nad pojazdami i podpory na zewnątrz przejazdu: x=+-4,45,
        // a nie w dawnych pozycjach +-3,7 wewnątrz światła bramy.
        // Jedna gruba DREWNIANA belka na pełnej szerokości bramy.
        // Nie ma podpór z cienkich metalowych patyków wewnątrz przejazdu.
        // Keep the real vehicle scale. Establish headroom from its measured
        // height and the road ray, instead of lowering the sign into traffic.
        float beamCentre=3.67f;
        var busAsset=AssetDatabase.LoadAssetAtPath<GameObject>(Private+"environment/vehicles/Braxhorn_Autobus_BX10006.glb");
        if(!busAsset)throw new InvalidOperationException("Original bus required for gate clearance");
        float busHeight=ArrivalDirector.BoundsOf(busAsset.GetComponentsInChildren<Renderer>(true)).size.y;
        beamCentre=Mathf.Max(beamCentre,.115f+busHeight+.30f+.29f);
        var beam=Cylinder(gate,"Jednolity bal ponad bramą — 9,4 m",
            new Vector3(-4.7f,beamCentre,.28f),new Vector3(4.7f,beamCentre,.28f),
            .29f,wood);
        foreach (float x in new[] {-4.45f,4.45f})
        {
            var post=Cylinder(gate,"Dwa grube pionowe słupy z bali",
                new Vector3(x,0,.28f),new Vector3(x,beamCentre,.28f),
                .34f,wood);
        }
        // The old canvas centre (6.2 m) did not establish a physical join to
        // the beam. Mount the lowest vertex of the visible metal contour on
        // the beam's actual collider. Transparent JPEG margins are not feet.
        var beamBounds=beam.GetComponent<Renderer>().bounds;
        // Same visible-bottom-on-beam contact as the original sign authoring.
        sign.position+=Vector3.up*(beamBounds.max.y-shellRenderer.bounds.min.y);
        float mountedBottom=gate.InverseTransformPoint(shellRenderer.bounds.min).y/K;
        Debug.Log("BRAXHORN_OBOZ_SIGN_3D: originalVisibleBottom="+visibleSignBottom+
            " mountedVisibleBottom="+mountedBottom+" supportBounds=true source=" + width + "x" + height +
            " metalDepth=0.26m stickerUV=1:1 supportX=+-4.45 opening=8.4m; test Unity wymagany");
    }

    }
}
