// Generator Miasta Mistrzów. Oryginalne trzy warianty i przypisania Flora32.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Flora32
{
    internal static class Flora32Textures
    {
        // #122: Unity zaimportowało Blades.jpg, ale odczyt jako Texture2D zwrócił null.
        // Zapisz profil wybrany dla danej mapy i przebuduj tylko jej artefakt.
        internal static Texture2D Import(TextureImporter importer)
        {
            string path = importer.assetPath;
            importer.textureShape = TextureImporterShape.Texture2D;
            AssetDatabase.WriteImportSettingsIfDirty(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport |
                                            ImportAssetOptions.ForceUpdate);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture) return texture;

            // Po odtworzeniu Library sprawdź też główny obiekt, jak dla map PBR T11.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            if (main is Texture2D restored && restored) return restored;
            throw new InvalidOperationException("Flora32: nie można wczytać Texture2D " + path +
                " guid=" + AssetDatabase.AssetPathToGUID(path) +
                " mainAsset=" + (main ? main.GetType().FullName : "NULL") +
                " fileExists=" + System.IO.File.Exists(path));
        }
    }

    internal static class Flora32Builder
    {
        const string Root = "Assets/Braxhorn/Flora32";
        const float Threshold = .41f;

        [Serializable] public class Entry
        {
            public string model;
            public float height;
            public Level[] levels;
        }
        [Serializable] public class Level
        {
            public string file;
            public int[] triangles;
            public string[] slots;
        }
        [Serializable] public class Manifest { public Entry[] entries; }

        [Serializable] class Source { public string key, path; }
        [Serializable] class Shared { public Source[] sources; }
        static Dictionary<string,string> shared;

        // Identyczne FBX i mapy dostarcza już T11, A2 lub ranczo. Zachowujemy ich GUID.
        static string PathFor(string file)
        {
            string local = Root + "/" + file;
            if (System.IO.File.Exists(local)) return local;
            if (shared == null)
            {
                var index = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Wspolne.json");
                var map = new Dictionary<string,string>();
                foreach (var entry in JsonUtility.FromJson<Shared>(index.text).sources)
                    map.Add(entry.key, entry.path);
                shared = map;
            }
            return shared.TryGetValue(file, out string path) ? path : local;
        }

        static T Load<T>(string file) where T : Object
        {
            T obj = AssetDatabase.LoadAssetAtPath<T>(PathFor(file));
            if (!obj) throw new InvalidOperationException("Brak pliku " + file);
            return obj;
        }

        static bool Wood(string tag)
        {
            return tag.StartsWith("Trunk") || tag.EndsWith("_bark")
                || tag == "jolcham_oak_bark_01" || tag == "Birch" || tag == "BH_Bark";
        }

        static Texture2D Map(string tag, bool normal, bool cut)
        {
            var path = "Textures/" + tag + (normal ? "_N.jpg" : (cut ? ".png" : ".jpg"));
            var ti = AssetImporter.GetAtPath(PathFor(path)) as TextureImporter;
            if (!ti) throw new InvalidOperationException("Brak tekstury " + path);
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.mipmapEnabled = true; ti.streamingMipmaps = true;
            ti.wrapMode = Wood(tag) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 2;
            ti.maxTextureSize = (tag == "TrunkP" || tag == "BH_Spray") ? 4096 : 2048;
            if (cut && !normal)
            {
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;
                ti.alphaTestReferenceValue = Threshold;
            }
            return Flora32Textures.Import(ti);
        }

        static Material MakeMat(string dir, string tag, Shader lit, Shader leaves)
        {
            bool wood = Wood(tag);
            bool cut = !wood && tag != "Blades" && tag != "Colors";
            var color = Map(tag,false,cut);
            var normal = Map(tag,true,cut);
            var mat = new Material(wood ? lit : leaves) { name = "Flora32_" + tag, enableInstancing = true };
            mat.SetTexture("_MainTex",color);
            mat.SetTexture("_BumpMap",normal);
            if (wood)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_Metallic",0f);
                mat.SetFloat("_Glossiness",.18f);
            }
            else
            {
                mat.SetFloat("_Cutoff",cut ? Threshold : .05f);
                mat.SetFloat("_Glossiness",tag == "Colors" ? .24f : .08f);
            }
            AssetDatabase.CreateAsset(mat,dir + "/" + mat.name + ".mat");
            return mat;
        }

        static GameObject Create(string dir,Entry item,Dictionary<string,Material> materials)
        {
            bool tall = item.height > 3;
            float[] steps = tall ? new[] {.49f,.17f,.031f} : new[] {.28f,.086f,.016f};
            var holder = new GameObject("BH_" + item.model);
            try
            {
                var levels = new LOD[3];
                for (int i=0; i<3; i++)
                {
                    var info = item.levels[i];
                    var part = Object.Instantiate(Load<GameObject>("Models/" + info.file),holder.transform,false);
                    part.name = item.model + "_LOD" + i;
                    var renderers = part.GetComponentsInChildren<MeshRenderer>(true);
                    if (renderers.Length != 1) throw new InvalidOperationException(info.file + " | nieoczekiwana liczba siatek.");
                    var mr = renderers[0];
                    var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
                    if (mesh.subMeshCount != info.slots.Length) throw new InvalidOperationException(info.file + " | sprawdź kolejność materiałów.");
                    var slots = new Material[mesh.subMeshCount];
                    var used = new bool[mesh.subMeshCount];
                    for (int j=0;j<slots.Length;j++)
                    {
                        var found = Array.IndexOf(info.triangles,(int)(mesh.GetIndexCount(j)/3));
                        if (found < 0 || used[found]) throw new InvalidOperationException(info.file + " | import zmienił geometrię. Sprawdź ustawienia FBX.");
                        used[found] = true;
                        slots[j] = materials[info.slots[found]];
                    }
                    mr.sharedMaterials = slots;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                    if (i == 0 && Mathf.Abs(mr.bounds.size.y-item.height) > .08f)
                        throw new InvalidOperationException(info.file + " | nieprawidłowa skala lub orientacja.");
                    levels[i] = new LOD(steps[i],new Renderer[] {mr});
                }
                var group = holder.AddComponent<LODGroup>();
                group.SetLODs(levels);
                group.RecalculateBounds();

                var prefab = PrefabUtility.SaveAsPrefabAsset(holder,dir+"/"+holder.name+".prefab",out bool ok);
                if (!ok || !prefab) throw new InvalidOperationException("Błąd zapisu " + item.model);
                return prefab;
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Serializable] class Nasadzenie
        {
            public string model;
            public float x,z,yaw;
            public int group;
            public string wall;
        }
        [Serializable] class Plan { public Nasadzenie[] plants; }

        const string Dir = "Assets/PlayableGenerated/Mistrzowie/Flora32";

        static GameObject Prefab(Entry item)
        {
            var path = Dir + "/BH_" + item.model + ".prefab";
            var gotowy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (gotowy && gotowy.GetComponent<LODGroup>() && gotowy.GetComponent<LODGroup>().lodCount == 3)
                return gotowy;
            var shader = Load<Shader>("FloraLeaves.shader");
            var lit = Shader.Find("Standard");
            if (GraphicsSettings.currentRenderPipeline != null || !lit || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Flora32 wymaga poprawnych shaderów Built-in.");
            var mats = new Dictionary<string,Material>();
            foreach (var lod in item.levels)
                foreach (var slot in lod.slots)
                {
                    if (mats.ContainsKey(slot)) continue;
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Flora32_"+slot+".mat");
                    mats.Add(slot, mat ? mat : MakeMat(Dir,slot,lit,shader));
                }
            return Create(Dir,item,mats);
        }

        // The same assets are used by streets, gardens and buildings. Keep original
        // FBX submeshes and alpha coverage even if the first caller is the foundation.
        internal static GameObject CityPalm(string species)
        {
            BraxChampionsMeshBatch.Folder(Dir);
            var manifest = JsonUtility.FromJson<Manifest>(Load<TextAsset>("Flora32.json").text);
            var entry = Array.Find(manifest.entries, e => e.model == species);
            if (entry == null || entry.levels.Length != 3)
                throw new InvalidOperationException("Niepełny model Flora32 " + species);
            return Prefab(entry);
        }

        static readonly HashSet<string> Trunks = new HashSet<string> {
            "Park01","Salix","Betula","Quercus","Pinus","Picea","Delonix","Sakura","Mangifera",
            "Phoenix","Washingtonia","Cocos","Musa","Lemon","Papaya"
        };

        static void GardenPlant(Transform parent, Nasadzenie p, GameObject prefab, float k)
        {
            GameObject home = null;
            if (!string.IsNullOrEmpty(p.wall))
            {
                home = GameObject.Find("MIASTO MISTRZÓW | APARTAMENTY " + p.wall);
                if (!home) return;
            }
            var plant = Object.Instantiate(prefab, parent, false);
            plant.name = p.model + "_" + parent.childCount;
            plant.transform.localPosition = new Vector3(p.x, .16f, p.z);
            plant.transform.localRotation = Quaternion.Euler(0f, 180f+p.yaw, 0f);
            if (home)
            {
                // Tylko ściana garażu. Bluszcz ma znikać razem z budynkiem.
                var h = home.GetComponent<Braxhorn.RS.RSHome>();
                var direction = (h.W(0,5,0)-h.W(-10,5,0)).normalized;
                var ray = new Ray(h.W(-10,5,1.6f),direction);
                if (!home.GetComponentInChildren<MeshCollider>().Raycast(ray,out RaycastHit hit,3*k))
                    throw new InvalidOperationException("Nie odszukano ściany garażu " + p.wall);
                plant.transform.position = new Vector3(hit.point.x, h.W(Vector3.zero).y, hit.point.z)-.012f*k*direction;
                plant.transform.rotation = Quaternion.LookRotation(-direction);
                var first = plant.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
                if (Vector3.Dot(first.bounds.center-plant.transform.position,direction)>0)
                    plant.transform.Rotate(0,180,0);
                plant.transform.SetParent(home.transform,true);
            }
            if (Trunks.Contains(p.model))
            {
                var c = plant.AddComponent<CapsuleCollider>();
                c.radius = p.model=="Phoenix" || p.model=="Washingtonia" ? .46f :
                    p.model=="Quercus" || p.model=="Park01" ? .32f : .18f;
                c.height = 2.35f;
                c.center = Vector3.up*(c.height*.5f);
            }
            if (p.model=="Hedge")
            {
                var c = plant.AddComponent<BoxCollider>();
                c.size = new Vector3(2,1.44f,.83f);
                c.center = Vector3.up*.72f;
            }
        }

        public static void Gardens(Transform parent)
        {
            var plan = JsonUtility.FromJson<Plan>(Load<TextAsset>("Osiedle.json").text);
            var catalog = JsonUtility.FromJson<Manifest>(Load<TextAsset>("Flora32.json").text);
            BraxChampionsMeshBatch.Folder(Dir);
            var group = new GameObject("Flora32 | Ogrody przy promenadzie").transform;
            group.SetParent(parent,false);
            group.localScale = Vector3.one * BraxClaudeOsiedle.K;
            foreach (var entry in catalog.entries)
            {
                BraxChampionsFoundation.Optional("Flora32 | ogrody | " + entry.model, () =>
                {
                    var prefab = Prefab(entry);
                    foreach (var p in plan.plants)
                        if (entry.model==p.model) GardenPlant(group,p,prefab,BraxClaudeOsiedle.K);
                });
            }
            Debug.Log("MM_FLORA32 ogrody, nasadzenia wolnostojące " + group.childCount);
        }

        public static void Posadz(Transform rodzic,int nr)
        {
            BraxChampionsFoundation.Optional("Flora32 | " + rodzic.name + " | " + nr,
                () => PosadzGrupe(rodzic, nr));
        }

        static void PosadzGrupe(Transform rodzic, int nr)
        {
            var plan = JsonUtility.FromJson<Plan>(Load<TextAsset>(nr==10?"Promenada.json":"Wille.json").text);
            var katalog = JsonUtility.FromJson<Manifest>(Load<TextAsset>("Flora32.json").text);
            var k = BraxClaudeOsiedle.K;
            var nazwa = "Flora32 | " + nr.ToString("00");
            if (rodzic.Find(nazwa)) throw new InvalidOperationException("Powtórzona zieleń przy " + rodzic.name);
            BraxChampionsMeshBatch.Folder(Dir);
            var grupa = new GameObject(nazwa).transform;
            try
            {
                // Rzędne są w układzie planu miasta. Rodzic może mieć własną skalę i obrót.
                grupa.localScale = Vector3.one*k;
                foreach (var p in plan.plants)
                {
                    if (p.group != nr) continue;
                    var dane = Array.Find(katalog.entries, e=>e.model==p.model);
                    if (dane==null || dane.levels.Length!=3)
                        throw new InvalidOperationException("Brak wariantów " + p.model);
                    var roslina = Object.Instantiate(Prefab(dane), grupa, false);
                    roslina.name = p.model + "_" + grupa.childCount;
                    roslina.transform.localPosition = new Vector3(p.x,.16f,p.z);
                    roslina.transform.localRotation = Quaternion.Euler(0f,p.yaw,0f);
                    if (p.model=="Sakura" || p.model=="Betula")
                    {
                        var pien = roslina.AddComponent<CapsuleCollider>();
                        pien.radius = .18f;
                        pien.height = 2.35f;
                        pien.center = Vector3.up*(pien.height*.5f);
                    }
                }
                if (grupa.childCount!=(nr==10?28:nr==0?30:13))
                    throw new InvalidOperationException("Niepełna zieleń przy "+rodzic.name);
                grupa.SetParent(rodzic,true);
                Debug.Log("MM_FLORA32 group=" + nr + " plants=" + grupa.childCount);
            }
            catch
            {
                Object.DestroyImmediate(grupa.gameObject);
                throw;
            }
        }
    }
}
