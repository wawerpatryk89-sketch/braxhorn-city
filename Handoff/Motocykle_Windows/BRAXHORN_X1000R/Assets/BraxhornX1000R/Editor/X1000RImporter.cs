using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace Braxhorn.X1000R.Editor
{
    public static class X1000RImporter
    {
        const string Root = "Assets/BraxhornX1000R/";
        static string Folder;
        static Texture2D Tex(string key, string channel)
        {
            if (key == "") return null;
            var path = Root + "Textures/" + key + "_" + channel + ".png";
            if(!File.Exists(path)) return null;
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void SetupTextures()
        {
            foreach (var p in Directory.GetFiles(Root + "Textures", "*.png"))
            {
                var t = AssetImporter.GetAtPath(p.Replace('\\','/')) as TextureImporter;
                if (!t) throw new InvalidDataException(p);
                var normal = p.EndsWith("_Normal.png");
                t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                t.sRGBTexture = !normal && !p.EndsWith("_Mask.png");
                t.alphaIsTransparency = false;
                t.mipmapEnabled = true;
                if(p.EndsWith("_Mask.png")) t.alphaSource=TextureImporterAlphaSource.FromInput;
                t.npotScale = TextureImporterNPOTScale.None;
                t.wrapMode = p.Contains("Meter_") || p.Contains("Nav_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                t.maxTextureSize = p.Contains("Meter_") ? 2048 : 1024;
                t.SaveAndReimport();
            }
        }
        static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Material Mat(BinaryReader r)
        {
            string k = r.ReadString(), t = r.ReadString();
            Color c = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
            float alpha = r.ReadSingle(), metal = r.ReadSingle(), gloss = r.ReadSingle(),
                  coat = r.ReadSingle(), glow = r.ReadSingle(), scale = r.ReadSingle();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (k == "Paint")
            {
                var complex = Shader.Find("Universal Render Pipeline/Complex Lit");
                if (complex) shader = complex;
            }
            var a = new Material(shader) { name = k, doubleSidedGI = true };
            c.a = alpha;
            a.SetColor("_BaseColor",c);
            a.SetFloat("_Cull",0);
            a.SetFloat("_Metallic",metal);
            a.SetFloat("_Smoothness",gloss);
            var color = Tex(t,"Color"); var norm = Tex(t,"Normal"); var mask = Tex(t,"Mask");
            if (color) a.SetTexture("_BaseMap",color);
            if (norm)
            {
                a.SetTexture("_BumpMap",norm); a.SetFloat("_BumpScale",scale);
                a.EnableKeyword("_NORMALMAP");
            }
            if (mask)
            {
                a.SetTexture("_MetallicGlossMap",mask); a.SetFloat("_Metallic",1);
                a.SetFloat("_Smoothness",1); a.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (k=="Paint" && a.HasProperty("_ClearCoat"))
            {
                a.SetFloat("_ClearCoat",1); a.SetFloat("_ClearCoatMask",coat);
                a.SetFloat("_ClearCoatSmoothness",.905f); a.EnableKeyword("_CLEARCOAT");
            }
            if (glow>0)
            {
                a.SetTexture("_EmissionMap", k=="Detail" ? Tex(t,"Glow") : color);
                a.SetColor("_EmissionColor",Color.white*glow);
                a.EnableKeyword("_EMISSION"); a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (alpha<1)
            {
                a.SetFloat("_Surface",1); a.SetFloat("_Blend",0);
                a.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                a.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                a.SetFloat("_SrcBlendAlpha",1); a.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                a.SetFloat("_ZWrite",0); a.SetOverrideTag("RenderType","Transparent");
                a.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); a.renderQueue = (int)RenderQueue.Transparent;
                a.SetShaderPassEnabled("ShadowCaster",false);
            }
            AssetDatabase.CreateAsset(a,Folder+"/"+k+".mat");
            return a;
        }
        static Renderer ReadMesh(BinaryReader r,int level,GameObject root,Dictionary<string, Material> materials)
        {
            string id = r.ReadString(); var pivot = V(r);
            var part = id.Split(new[]{"__"}, StringSplitOptions.None)[0];
            var parent = root.transform.Find(part);
            if (!parent)
            {
                parent = new GameObject(part).transform;
                parent.SetParent(root.transform,false); parent.localPosition = pivot;
            }
            var go = new GameObject(id+"_LOD"+level);
            go.transform.SetParent(parent,false);
            int count = r.ReadInt32();
            var ms = new Material[count]; var sub = new int[count][];
            var verts = new List<Vector3>();var normals = new List<Vector3>();var uv = new List<Vector2>();
            for(int i=0;i<count;i++)
            {
                ms[i]=materials[r.ReadString()];
                int nv = r.ReadInt32(), ni = r.ReadInt32(), start = verts.Count;
                for(int j=0;j<nv;j++)
                {
                    verts.Add(V(r));normals.Add(V(r));uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
                }
                sub[i] = new int[ni];
                for(int j=0;j<ni;j++) sub[i][j]=start+r.ReadInt32();
            }
            var m = new Mesh { name = go.name, indexFormat = verts.Count>=65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(verts);m.SetNormals(normals);m.SetUVs(0,uv);
            m.subMeshCount=count;
            for(int j=0;j<count;j++) m.SetTriangles(sub[j],j,false);
            m.RecalculateBounds(); m.RecalculateTangents();
            AssetDatabase.CreateAsset(m,Folder+"/"+m.name+".asset");
            go.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=go.AddComponent<MeshRenderer>(); mr.sharedMaterials=ms;
            if(id.Contains("__")) mr.shadowCastingMode=ShadowCastingMode.Off;
            return mr;
        }
        static void AddShowcase(GameObject root)
        {
            using var reader = new BinaryReader(File.OpenRead(Root+"Editor/X1000RMotion.bytes"));
            if(reader.ReadInt32()!=0x38314342) throw new InvalidDataException("Wrong motion data.");
            var clip = new AnimationClip { name="X1000R_Steering", legacy=true, frameRate=20, wrapMode=WrapMode.Once };
            int channels=reader.ReadInt32();
            for(int ch=0;ch<channels;ch++)
            {
                string path=reader.ReadString();
                int dimension=reader.ReadInt32(), count=reader.ReadInt32();
                if(path=="Steering") path="Ride/Steering";
                if(!root.transform.Find(path) || (dimension!=3 && dimension!=4) || count!=181)
                    throw new InvalidDataException(path);
                var at=new float[count];
                var val=new float[count,dimension];
                for(int i=0;i<count;i++)
                {
                    at[i]=reader.ReadSingle();
                    for(int j=0;j<dimension;j++) val[i,j]=reader.ReadSingle();
                }
                var property=dimension==3 ? "localPosition." : "localRotation.";
                for(int j=0;j<dimension;j++)
                {
                    var keys=new Keyframe[count];
                    for(int i=0;i<count;i++)
                    {
                        float input=i==0 ? 0 : (val[i,j]-val[i-1,j])/(at[i]-at[i-1]);
                        float output=i==count-1 ? 0 : (val[i+1,j]-val[i,j])/(at[i+1]-at[i]);
                        keys[i]=new Keyframe(at[i],val[i,j],input,output);
                    }
                    clip.SetCurve(path,typeof(Transform),property+"xyzw"[j],new AnimationCurve(keys));
                }
            }
            clip.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(clip,Folder+"/X1000R_Steering.anim");
            var anim=root.AddComponent<Animation>();
            anim.playAutomatically=false;
            anim.AddClip(clip,clip.name);
            anim.clip=clip;
        }
        [MenuItem("Tools/Braxhorn/X1000R - Create URP Prefab")]
        public static void Build()
        {
            if (!Shader.Find("Universal Render Pipeline/Lit") || !GraphicsSettings.currentRenderPipeline)
                throw new InvalidOperationException("Use a Unity 6 project with URP enabled.");
            SetupTextures();
            Folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets/BraxhornX1000R","GeneratedX1000R"));
            var root = new GameObject("Braxhorn_X1000R");
            try
            {
                using var stream=File.OpenRead(Root+"Editor/X1000R.bytes");
                using var r=new BinaryReader(new GZipStream(stream,CompressionMode.Decompress));
                if(r.ReadUInt32()!=0x42584754) throw new InvalidDataException();
                var materials=new Dictionary<string, Material>();
                int count=r.ReadInt32();
                for(int i=0;i<count;i++){ var a=Mat(r);materials.Add(a.name,a); }
                var lods=new LOD[3];
                float[] limits={.57f,.22f,.012f};
                for(int j=0;j<3;j++)
                {
                    var rr=new Renderer[r.ReadInt32()];
                    for(int i=0;i<rr.Length;i++) rr[i]=ReadMesh(r,j,root,materials);
                    lods[j]=new LOD(limits[j],rr);
                }
                var lod=root.AddComponent<LODGroup>();lod.SetLODs(lods);
                // Group the front axle under the steering axis and keep each wheel local to its hub.
                var fork = root.transform.Find("Steering");
                var frontWheel = root.transform.Find("WheelFront");
                if (!fork || !frontWheel) throw new InvalidDataException("X1000R steering nodes are missing.");
                frontWheel.SetParent(fork,true);
                var ride = new GameObject("Ride").transform;
                ride.SetParent(root.transform,false);
                ride.localPosition=new Vector3(0,0,-.734f);
                for(int i=root.transform.childCount-1;i>=0;i--)
                {
                    var child=root.transform.GetChild(i);
                    if(child!=ride) child.SetParent(ride,true);
                }
                foreach(int side in new int[]{-1,1})
                {
                    var lamp=new GameObject(side<0?"BeamLeft":"BeamRight").AddComponent<Light>();
                    lamp.transform.SetParent(root.transform,false);
                    lamp.transform.localPosition=new Vector3(.104f*side,.816f,.961f);
                    lamp.transform.localRotation=Quaternion.Euler(6f,side*3f,0);
                    lamp.transform.SetParent(ride.Find("Chassis"),true);
                    lamp.type=LightType.Spot; lamp.range=29; lamp.spotAngle=43; lamp.intensity=9;
                    lamp.color=new Color(.87f,.95f,1f); lamp.shadows=LightShadows.None; lamp.enabled=false;
                }
                lod.RecalculateBounds();
                AddShowcase(root);
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Braxhorn_X1000R.prefab");
                AssetDatabase.SaveAssets(); Selection.activeObject=prefab; EditorGUIUtility.PingObject(prefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
