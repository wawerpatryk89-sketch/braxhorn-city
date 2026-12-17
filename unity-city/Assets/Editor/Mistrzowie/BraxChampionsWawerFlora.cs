// Adaptacja oryginalnego importera BRAXHORN Flora32. Podzbiór placu T11.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Flora32
{
    internal static class BraxChampionsWawerFlora
    {
        const string Root = "Assets/Source/Mistrzowie/CasinoT11/Salon/Flora";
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

        // Use the identical models, maps and shader that are already shipped with the villas.
        static string PathFor(string file)
        {
            const string Shared = "Assets/Braxhorn/Flora32/";
            switch (file)
            {
                case "FloraLeaves.shader":
                case "Models/Areca_Far.fbx":
                case "Models/Areca_Mid.fbx":
                case "Models/Areca_Near.fbx":
                case "Models/Hydrangea_Far.fbx":
                case "Models/Hydrangea_Mid.fbx":
                case "Models/Hydrangea_Near.fbx":
                case "Models/Lavandula_Far.fbx":
                case "Models/Lavandula_Mid.fbx":
                case "Models/Lavandula_Near.fbx":
                case "Textures/Blades.jpg":
                case "Textures/Blades_N.jpg":
                case "Textures/Flowers.png":
                case "Textures/Flowers_N.jpg":
                case "Textures/Phoenix.png":
                case "Textures/Phoenix_N.jpg":
                case "Textures/TreeLeaf.png":
                case "Textures/TreeLeaf_N.jpg":
                    return Shared + file;
                default:
                    return Root + "/" + file;
            }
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
            ti.mipmapEnabled = true;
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
            string path=dir + "/" + mat.name + ".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) {
                EditorUtility.CopySerialized(mat,existing);
                Object.DestroyImmediate(mat);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mat,path);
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

        public static Dictionary<string,GameObject> Prepare(string output)
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null)
                throw new InvalidOperationException("Flora 32 wymaga projektu w trybie Built-in.");
            var lit = Shader.Find("Standard");
            var leaf = Load<Shader>("FloraLeaves.shader");
            if (!lit || ShaderUtil.ShaderHasError(leaf)) throw new InvalidOperationException("Sprawdź tryb Built-in oraz shader liści.");
            var manifest = JsonUtility.FromJson<Manifest>(Load<TextAsset>("Flora32.json").text);
            if (manifest == null || manifest.entries == null || manifest.entries.Length != 11)
                throw new InvalidOperationException("Niepełny katalog Flora 32.");
            foreach (var e in manifest.entries)
            {
                if (e.levels == null || e.levels.Length != 3) throw new InvalidOperationException("Brak LOD " + e.model);
                foreach (var level in e.levels)
                {
                    Load<GameObject>("Models/" + level.file);
                    if (level.triangles.Length != level.slots.Length)
                        throw new InvalidOperationException("Błędna lista materiałów " + level.file);
                }
            }
            var dir = output + "/FloraWawer";
            if (!AssetDatabase.IsValidFolder(dir)) dir = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(output,"FloraWawer"));
            if (string.IsNullOrEmpty(dir)) throw new InvalidOperationException("Nie można utworzyć katalogu docelowego.");
            var materials = new Dictionary<string,Material>();
            var prefabs = new Dictionary<string,GameObject>();
            foreach (var entry in manifest.entries)
            {
                foreach (var detail in entry.levels)
                    foreach (string tag in detail.slots)
                        if (!materials.ContainsKey(tag)) materials.Add(tag,MakeMat(dir,tag,lit,leaf));
                prefabs.Add(entry.model,Create(dir,entry,materials));
            }
            AssetDatabase.SaveAssets();
            return prefabs;
        }
    }
}

public static partial class BraxChampionsCasinoT11
{
    static void ZielenT11()
    {
        var prefabs=Braxhorn.Flora32.BraxChampionsWawerFlora.Prepare(output);
        Transform Roslina(string key,float x,float y,float z,float yaw,float scale)
        {
            var t=Object.Instantiate(prefabs[key],shell,false).transform;
            t.localPosition=new Vector3(x,y,z)*K;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.localScale=Vector3.one*(K*scale);
            return t;
        }
        void Rabata(float x,float z,float w,float d)
        {
            B(shell,"Wawer | granit",granite,x,.4225f,z,w,.43f,d,true,true);
            B(trim,"Wawer | listwa",gold,x,.650f,z,w+.02f,.025f,d+.02f,false,true);
            B(trim,"Wawer | zieleń",palmBed?palmBed:roof,x,.671f,z,w-.15f,.017f,d-.15f,false,true);
        }
        // The city generator leaves the T11 gardens to this prefab. Grass is at 0.16.
        // The south drive axis is x=-20, with the asphalt 3.50 m either side.
        void Drzewo(string name,float x,float z,float yaw,float factor,float trunk)
        {
            var tree=Roslina(name,x,.16f,z,yaw,factor);
            var c=tree.gameObject.AddComponent<CapsuleCollider>();
            c.direction=1;
            c.radius=trunk/factor;
            c.height=2.75f/factor;
            c.center=new Vector3(0,c.height*.5f,0);
        }
        foreach(int side in new[] {-1,1})
        {
            float lane=-20f+side*7.40f;
            for (int i=0;i<5;i++)
            {
                float z=-106f+11f*i;
                Drzewo("Phoenix",lane,z,side*(12f+i*37f),.70f,.31f);
                if (i==4) continue;
                Roslina("Areca",lane,.16f,z+5.5f,side*(71f+19f*i),.69f);
                foreach (int j in new[] {-1,1})
                    Roslina("Lavandula",lane-side*.98f,.16f,z+5.5f+j*1.01f,side*45f+j*17f,.73f);
            }
            // Two flowering trees set back behind each row. No crowns above traffic.
            foreach (float z in new[] {-94f,-72f})
                Drzewo("Delonix",-20f+side*15.6f,z,side*12f,.82f,.27f);
            // Western side entrance, two matched pairs set back from the driveway.
            foreach (float wx in new[] {-69.5f,-62.5f})
                Roslina("Areca",wx,.16f,-42.5f+side*9.15f,side*32f,.83f);
        }
        // Low ornamental clusters at the forecourt. Keep the line out of the street,
        // service road, garage sight triangle, taxi strip and pedestrian approach.
        foreach (float x in new[] {-51f,-38f,-6f,7f,20f,33f,46f})
        {
            Roslina("Areca",x,.16f,-55.8f,2f*x,.91f);
            foreach(int s in new[] {-1,1})
                Roslina("Hydrangea",x+1.42f*s,.16f,-54.94f,27f*s,.70f);
        }
        foreach (float x in new[] {-52f,-36f,-20f,-4f,12f,28f,44f,60f})
            Drzewo("Phoenix",x,56f,x*8f,.65f,.31f);
        foreach (float z in new[] {-41f,-25f,-9f,7f,23f,39f})
            Drzewo("Phoenix",66f,z,z*3f,.65f,.31f);
        foreach (float z in new[] {-19f,-4f,11f,26f,41f})
            Roslina("Areca",-66f,.16f,z,z*7f,.88f);
        // Flora 32 models have the origin at soil level. Six existing granite planters.
        foreach(var at in new[]{
            new Vector2(-43,-32),new Vector2(37.6f,-32),new Vector2(-43,33),
            new Vector2(43,33),new Vector2(-26,-33),new Vector2(26,-33)
        })
        {
            float yaw=at.x>0 ? -29f : 29f;
            if (at.x==37.6f)
                Roslina("Agave",at.x,.818f,at.y,yaw,.68f);
            else if (Mathf.Abs(at.x)==26f)
                Roslina("Areca",at.x,.818f,at.y,yaw,.90f);
            else Roslina("Strelitzia",at.x,.818f,at.y,yaw,1.02f);
            if (Mathf.Abs(at.x)<30f) continue;
            foreach (int j in new[] {-1,1})
            {
                Roslina("Lavandula",at.x+j*.92f,.818f,at.y-.94f,j*75f,.68f);
                Roslina("Buxus",at.x+j*.93f,.818f,at.y+.96f,j*33f,at.x==37.6f ? .52f : .81f);
            }
        }
        foreach (int s in new[] {-1,1})
        {
            // Back garden stays outside the loading arc and the private stairwell.
            Rabata(s*27f,38.95f,4.2f,3.36f);
            Roslina("Delonix",s*27f,.68f,38.95f,s>0 ? 0f : 180f,.79f);
            foreach(int k in new[] {-1,1})
            {
                Roslina("Meadow",s*27f+k*1.04f,.68f,39.84f,s*90f,.52f);
                Roslina("Lavandula",s*27f+k*1.13f,.68f,37.99f,s*56f,.81f);
                Roslina("Buxus",s*27f+k*1.55f,.68f,38.89f,s*61f,.76f);
            }
            float x=s*31.8f;
            Rabata(x,-32.2f,6.4f,3.55f);
            Roslina("Delonix",x,.68f,-32.20f,s>0 ? 180f : 0f,.61f);
            foreach (int j in new[] {-1,1})
            {
                Roslina("Strelitzia",x+j*2.12f,.68f,-31.57f,j*36f,.68f);
                Roslina("Hydrangea",x+j*1.48f,.68f,-33.18f,s*68f+j*34f,.79f);
                Roslina("Buxus",x+j*2.56f,.68f,-33.22f,j*42f,.74f);
                Roslina("Fern",x+j*.56f,.68f,-33.18f,j*90f,.62f);
                Roslina("Agave",s*26f+j*.89f,.818f,-33.82f,s*73f+j*26f,.50f);
                Roslina("Buxus",s*26f+j*.87f,.818f,-32.07f,j*24f,.82f);
            }
            // Below the banners. Keep the VIP inlay, turning radii and entrance steps clear.
            x=s*14.6f;
            Rabata(x,-35.37f,6.55f,1.65f);
            for (int j=-1;j<=1;j++)
                Roslina("Hedge",x+j*1.46f,.68f,-35.17f,j==0 ? 180f : 0f,.66f);
            foreach (int j in new[] {-1,1})
            {
                Roslina("Agave",x+j*2.68f,.68f,-35.40f,38f*j,.45f);
                Roslina("Fern",x+j*.93f,.68f,-35.86f,j*41f,.46f);
            }
        }
    }
}
