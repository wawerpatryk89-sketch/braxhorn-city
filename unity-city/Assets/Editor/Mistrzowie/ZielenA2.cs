// Arena 2. Import z paczki BRAXHORN Flora 32 v1.1
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Mistrzowie
{
    internal static class ZielenA2
    {
        const string Root = "Assets/Source/Mistrzowie/Arena2Flora";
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
            ti.mipmapEnabled = true;
            ti.wrapMode = Wood(tag) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 2;
            ti.maxTextureSize = 1024;
            ti.streamingMipmaps = true;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = (cut || normal) ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
            ti.SetPlatformTextureSettings(android);
            if (cut && !normal)
            {
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;
                ti.alphaTestReferenceValue = Threshold;
            }
            ti.SaveAndReimport();
            return Load<Texture2D>(path);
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
            BraxZapisAssetu.Utworz(mat,dir + "/" + mat.name + ".mat");
            return mat;
        }

        static GameObject Create(Entry item,Dictionary<string,Material> materials)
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
                        var found = -1;
                        for(int z=0; z<info.triangles.Length; z++)
                            if (!used[z] && info.triangles[z] == (int)(mesh.GetIndexCount(j)/3)) { found=z; break; }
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


                return holder;
            }
            catch { Object.DestroyImmediate(holder); throw; }
        }

        [Serializable] public class Plan { public Dane[] items; }
        [Serializable] public class Dane { public string model; public float x,y,size,angle; }

        public static void Wstaw(Transform root,Vector3 srodek, Plan dodatkowy=null)
        {
            string prefix=dodatkowy==null ? "A2" : "Z935";
            string dir="Assets/PlayableGenerated/Mistrzowie/Meshes/"+(dodatkowy==null ? "Arena2Flora" : "Z935Flora");
            var katalog=JsonUtility.FromJson<Manifest>(Load<TextAsset>("pakiet.json").text);
            var plan=dodatkowy ?? JsonUtility.FromJson<Plan>(Load<TextAsset>("uklad.json").text);
            if (katalog?.entries?.Length!=8 || plan?.items==null || (dodatkowy==null && plan.items.Length!=169))
                throw new InvalidOperationException("Niepełny układ zieleni A2");
            var lit=Shader.Find("Standard");
            var leaf=Load<Shader>("FloraLeaves.shader");
            if (!lit || ShaderUtil.ShaderHasError(leaf)) throw new InvalidOperationException("Materiały roślin A2");
            if (!AssetDatabase.IsValidFolder(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            var mats=new Dictionary<string,Material>();
            var wzory=new Dictionary<string,GameObject>();
            var ogr=new GameObject(prefix+" • Zieleń BRAXHORN Flora 32");
            ogr.transform.SetParent(root,false);
            ogr.transform.localPosition=srodek;
            try
            {
                foreach (var e in katalog.entries)
                {
                    if(e.levels.Length!=3) throw new InvalidOperationException("Brak LOD " + e.model);
                    foreach(var level in e.levels)
                        foreach(var slot in level.slots)
                            if(!mats.ContainsKey(slot)) mats.Add(slot,MakeMat(dir,slot,lit,leaf));
                    var wzor=Create(e,mats);
                    wzory.Add(e.model,wzor);
                    if (e.model=="Quercus" || e.model=="Sakura" || e.model=="Picea" || e.model=="Betula")
                    {
                        var col=wzor.AddComponent<CapsuleCollider>();
                        col.center=Vector3.up*1.4f;
                        col.height=2.8f;
                        col.radius=e.model=="Quercus" ? .35f : .2f;
                    }
                    if (e.model=="Hedge")
                    {
                        var col=wzor.AddComponent<BoxCollider>();
                        col.center=Vector3.up*.7f;
                        col.size=new Vector3(2,1.4f,.83f);
                    }
                }
                int i=0;
                foreach (var a in plan.items)
                {
                    var it=Object.Instantiate(wzory[a.model],ogr.transform,false).transform;
                    it.name=prefix+" "+a.model+" "+(++i);
                    it.localPosition=new Vector3(-a.x,0,-a.y);
                    it.localRotation=Quaternion.Euler(0,-a.angle,0);
                    it.localScale=Vector3.one*a.size;
                }
                Debug.Log(prefix+"_FLORA32 • "+i+" roślin z trzema poziomami detali");
            }
            catch { Object.DestroyImmediate(ogr); throw; }
            finally { foreach(var w in wzory.Values) Object.DestroyImmediate(w); }
        }
    }
}
