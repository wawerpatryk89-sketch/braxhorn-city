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

        static T Load<T>(string file) where T : Object
        {
            T obj = AssetDatabase.LoadAssetAtPath<T>(Root + "/" + file);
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
            var ti = AssetImporter.GetAtPath(Root + "/" + path) as TextureImporter;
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
