using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Braxhorn.RS.Editor
{
    // Wspólne współrzędne planu w metrach. Nawierzchnie zostają w scenie głównej.
    public static class RSNeighbourhood
    {
        const string Source = "Assets/Braxhorn/RS_Play/";
        const string City = "Assets/PlayableGenerated/Mistrzowie";
        const string Meshes = City + "/Meshes/OsiedlePromenada";
        static float K => BraxClaudeOsiedle.K;

        [Serializable] sealed class Site { public Home[] homes; public Part[] parts; }
        [Serializable] sealed class Home { public string model; public float x, z; }
        [Serializable] sealed class Part { public string role; public float[] xz, lift; public int[] triangles; public float y; }

        static T Read<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException("Osiedle przy promenadzie", path);
            return asset;
        }

        static Material Surface(string name) => Read<Material>(City + "/Materials/" + name + ".mat");

        static MeshCollider Lay(Transform site, Part part, Material mat)
        {
            var points = new Vector3[part.xz.Length / 2];
            var uv = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                uv[i] = new Vector2(part.xz[2*i], part.xz[2*i+1]);
                float rise = part.lift != null && part.lift.Length == points.Length ? part.lift[i] : 0f;
                points[i] = K * new Vector3(uv[i].x, part.y + rise, uv[i].y);
            }
            string path = Meshes + "/" + part.role + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) mesh.Clear();
            else
            {
                mesh = new Mesh { name = "Osiedle " + part.role };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = part.triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var obj = new GameObject("Osiedle " + part.role);
            obj.transform.SetParent(site, false);
            obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            if (part.role == "carport") return null;
            var ground = obj.AddComponent<MeshCollider>();
            ground.sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
            return ground;
        }

        static void Place(Home home, MeshCollider apron)
        {
            // Poziom zerowy modelu jest posadzką garażu. Cokół wchodzi w ziemię.
            var ray = new Ray(K * new Vector3(home.x, 2, home.z + 12), Vector3.down);
            if (!apron.Raycast(ray, out RaycastHit hit, 3*K))
                throw new InvalidOperationException("Brak podjazdu " + home.model);
            var asset = Read<GameObject>(Source + "Gotowe/BRAXHORN_" + home.model + ".prefab");
            var basis = asset.GetComponent<RSHome>();
            Quaternion facing = Quaternion.LookRotation(basis.deep, basis.vertical);
            Quaternion rotation = Quaternion.Inverse(facing);
            Vector3 anchor = new Vector3(K * home.x, hit.point.y, K * home.z);
            var obj = Object.Instantiate(asset, anchor - rotation * (basis.origin * K), rotation);
            obj.name = "MIASTO MISTRZÓW | APARTAMENTY " + home.model;
            obj.transform.localScale = Vector3.one * K;
            var h = obj.GetComponent<RSHome>();
            if (Vector3.Distance(anchor, h.W(Vector3.zero)) > .01f ||
                Vector3.Dot((h.W(0,1,0)-anchor).normalized, Vector3.forward) < .999f)
                throw new InvalidOperationException("Oś wejścia " + home.model);
            foreach (Light l in h.roomLights) l.range *= K;
            h.cityTV.zasieg = 14 * h.vertical.magnitude * K;
            h.cityTV.zasiegPrzycisku = 3.2f * h.vertical.magnitude * K;
        }

        public static void Build()
        {
            Directory.CreateDirectory(Meshes);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var plan = JsonUtility.FromJson<Site>(Read<TextAsset>(Source + "Editor/Osiedle.json").text);
            if (plan == null || plan.homes.Length != 4 || plan.parts.Length != 9)
                throw new InvalidDataException("Niepełny plan osiedla przy promenadzie");
            var expected = new HashSet<string>(BraxMontazMM.Modele);
            foreach (Home home in plan.homes)
                if (!expected.Remove(home.model)) throw new InvalidDataException("Błędny model " + home.model);
            var ulica = BraxMontazMM.Jeden(BraxMontazMM.Droga, () => Droga(plan)).transform;
            Physics.SyncTransforms();
            var podjazd = ulica.Find("Osiedle paving").GetComponent<MeshCollider>();
            foreach (Home home in plan.homes)
            {
                BraxMontazMM.Jeden(BraxMontazMM.Dom + home.model, () =>
                {
                    RSBuilder.Prepare();
                    RSBuilder.Build(home.model);
                    Place(home, podjazd);
                });
            }
            Physics.SyncTransforms();
            BraxChampionsPostep.Krok("Ogrody przy promenadzie", () =>
                Braxhorn.Flora32.Flora32Builder.Gardens(ulica));
            AssetDatabase.SaveAssets();
        }

        static void Droga(Site plan)
        {
            var road = new GameObject(BraxMontazMM.Droga).transform;
            var granite = BraxChampionsPromenadeFurniture.Kerb;
            if (!granite) granite = BraxChampionsFoundation.SourceMaterial("apartamenty_granit", "granite_tile_03", 1.6f, new Color(.80f,.82f,.86f));
            var materials = new Dictionary<string,Material> {
                {"asphalt", Surface("asphalt")}, {"paving", Surface("paving")},
                {"drive", granite}, {"carport", Surface("cycle_mark")}, {"paint", Surface("cycle_mark")}, {"parking", Surface("asphalt")},
                {"kerb", granite}, {"grass", Surface("grass")}, {"base", Surface("paving")}
            };
            foreach (var p in plan.parts) Lay(road, p, materials[p.role]);
            BraxChampionsDriveMouth.Build(road, new BraxChampionsDriveMouth.Spec {
                id="RS_X800", alongX=false, edge=790f, dir=-1f, u0=1.75f, u1=8.25f,
                R=3f, depth=7f, topEnd=.16f, unit=K, assetDir=Meshes
            }, materials["asphalt"], materials["paving"], granite);
        }
    }
}
