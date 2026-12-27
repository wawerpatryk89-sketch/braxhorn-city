using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Braxhorn.Moto4K.EditorTools
{
    // This postprocessor is restricted to these sixteen source maps.
    sealed class MotoSurfaceImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith(Finish4K.Base+"Surfaces/",StringComparison.Ordinal) ||
               !assetPath.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return;
            var imp=(TextureImporter)assetImporter;
            bool bump=assetPath.EndsWith("_N.png",StringComparison.Ordinal);
            imp.textureType=bump?TextureImporterType.NormalMap:TextureImporterType.Default;
            imp.sRGBTexture=!bump;
            imp.alphaIsTransparency=false;
            imp.alphaSource=bump?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;
            imp.maxTextureSize=4096;
            imp.mipmapEnabled=true;
            imp.streamingMipmaps=true;
            imp.filterMode=FilterMode.Trilinear;
            imp.wrapMode=TextureWrapMode.Repeat;
            imp.anisoLevel=16;
            imp.isReadable=false;
            var win=imp.GetPlatformTextureSettings("Standalone");
            win.name="Standalone";win.overridden=true;win.maxTextureSize=4096;
            win.format=bump?TextureImporterFormat.BC5:TextureImporterFormat.BC7;
            win.compressionQuality=100; win.crunchedCompression=false;
            imp.SetPlatformTextureSettings(win);
        }
    }

    public static class Finish4K
    {
        public const string Base="Assets/Braxhorn/Moto4K/";
        static T Get<T>(string rel) where T:Object
        {
            var v=AssetDatabase.LoadAssetAtPath<T>(Base+rel);
            if(!v)throw new FileNotFoundException(Base+rel);
            return v;
        }
        static string Surface(string key,string bike)
        {
            switch(key)
            {
                case "Sapphire":return bike=="ArvexT3"?"Paint":null;
                case "Malachite":case "Evergreen":case "Cobalt":case "Rosso":case "RossoScuro":
                case "Paint":case "Graphite":case "Ember":case "Pearl":case "Petrol":return "Paint";
                case "Chrome":case "Alloy":case "Titan":case "Titanium":case "Nickel":case "Bright":case "Satin":return "Metal";
                case "Twill":case "Carbon":case "CarbonLip":return "Weave";
                case "Quilt":return "Quilt";
                case "Cognac":case "Seat":case "Saddle":case "Tobacco":case "Alcantara":return "Hide";
                case "Disc":return "Disc";
                case "Rubber":case "Grips":case "Tread":return "Rubber";
                case "Compound":return "Road";
                default:return null;
            }
        }
        static void Float(Material m,string key,float v){if(m.HasProperty(key))m.SetFloat(key,v);}
        static void Tex(Material m,string key,Texture t){if(m.HasProperty(key))m.SetTexture(key,t);}
        static void Coat(Material m,string key,string skin,bool legacy)
        {
            var alb=Get<Texture2D>("Surfaces/"+skin+"_AS.png");
            var normal=Get<Texture2D>("Surfaces/"+skin+"_N.png");
            var color=m.GetColor(m.HasProperty("_BaseColor")?"_BaseColor":"_Color");
            float smooth=m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):m.GetFloat("_Glossiness");
            if(key=="Compound")color=new Color32(46,47,50,255);
            if(key=="Cognac")color=new Color32(145,75,43,255);
            if(key=="Alcantara")color=new Color32(39,40,44,255);
            if(skin=="Weave")color=new Color32(41,43,50,255);
            if(legacy)
            {
                m.DisableKeyword("_METALLICSPECGLOSSMAP");
                m.DisableKeyword("_METALLICGLOSSMAP");
                Tex(m,"_MetallicGlossMap",null);
                float mt=skin=="Metal"||skin=="Disc"?1f:skin=="Paint"?.75f:skin=="Weave"?.36f:0;
                Float(m,"_Metallic",mt);
                smooth=skin=="Paint"?.83f:skin=="Metal"?.77f:skin=="Disc"?.73f:skin=="Weave"?.76f:skin=="Rubber"?.50f:.58f;
                if(skin=="Rubber")color*=.87f;
            }
            else if(skin=="Paint"||skin=="Metal"||skin=="Disc")
            {color*=skin=="Paint"?1.034f:1.073f;smooth=Mathf.Min(1,smooth*1.05f);}
            color.a=1;
            foreach(string name in new[]{"_BaseColor","_Color"})if(m.HasProperty(name))m.SetColor(name,color);
            Tex(m,"_BaseMap",alb);Tex(m,"_MainTex",alb);Tex(m,"_BumpMap",normal);
            Float(m,"_Smoothness",smooth);Float(m,"_Glossiness",smooth);Float(m,"_GlossMapScale",smooth);
            Float(m,"_SmoothnessTextureChannel",1);
            Float(m,"_BumpScale",skin=="Paint"?.33f:skin=="Metal"?.61f:skin=="Weave"?.7f:1);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(m);
        }
        // Leave authored texture coordinates intact. Generate UVs only on collapsed submeshes.
        static void PatchUV(MeshFilter mf,HashSet<int> selected,string folder)
        {
            var src=mf.sharedMesh;if(!src||selected.Count==0)return;
            var uv=src.uv;
            if(uv.Length!=src.vertexCount)uv=new Vector2[src.vertexCount];
            Vector3[] v=null;
            bool dirty=false;
            foreach(int sub in selected)
            {
                if(sub>=src.subMeshCount)continue;
                var idx=src.GetTriangles(sub);
                if(idx.Length<3)continue;
                bool authored=false;
                for(int k=0;k+2<idx.Length;k+=3)
                {
                    var a=uv[idx[k+1]]-uv[idx[k]];
                    var b=uv[idx[k+2]]-uv[idx[k]];
                    if(Mathf.Abs(a.x*b.y-a.y*b.x)>1e-10f){authored=true;break;}
                }
                if(authored)continue;
                if(v==null)v=src.vertices;
                var scale=mf.transform.lossyScale;
                foreach(int k in idx)
                {
                    var p=Vector3.Scale(v[k],scale);
                    uv[k]=new Vector2(1.71f*p.z+.68f*p.x,1.71f*p.y-1.09f*p.x);
                }
                dirty=true;
            }
            if(!dirty)return;
            var mesh=Object.Instantiate(src);mesh.name=src.name+"_4KUV";
            mesh.uv=uv;mesh.RecalculateTangents();
            var path=AssetDatabase.GenerateUniqueAssetPath(folder+"/UV4K_"+mf.name+".asset");
            AssetDatabase.CreateAsset(mesh,path);
            mf.sharedMesh=mesh;
        }
        public static void Apply(GameObject root,string folder,string id)
        {
            bool legacy=id=="C18"||id=="X1000R";
            var seen=new HashSet<Material>();
            var surfaces=new HashSet<string>();
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf=r.GetComponent<MeshFilter>();if(!mf)continue;
                var materials=r.sharedMaterials;var patch=new HashSet<int>();
                for(int i=0;i<materials.Length;i++)
                {
                    var m=materials[i];if(!m)continue;
                    string key=m.name;
                    int prefix=key.IndexOf('_');
                    if(!legacy && prefix>0)key=key.Substring(prefix+1);
                    string skin=Surface(key,id);
                    if(skin==null)continue;
                    patch.Add(i);surfaces.Add(skin);
                    if(seen.Add(m))Coat(m,key,skin,legacy);
                }
                PatchUV(mf,patch,folder);
            }
            if(!surfaces.Contains("Paint")||!surfaces.Contains("Hide")||
                (!surfaces.Contains("Road")&&!surfaces.Contains("Rubber")))
                throw new InvalidDataException("Niepełne materiały 4K "+id);
            if(legacy) Heritage(root,folder,id);
            Debug.Log("BRAXHORN 4K • "+id+" • materiałów "+seen.Count+" • "+string.Join(", ",surfaces));
        }
        static GameObject Child(Transform parent,string name,Vector3 point)
        {
            var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=point;
            return o;
        }
        static AudioSource Audio(Transform t,string name,AudioClip clip,bool loop)
        {
            var a=Child(t,name,Vector3.zero).AddComponent<AudioSource>();
            a.playOnAwake=false;a.clip=clip;a.loop=loop;a.spatialBlend=.92f;
            a.dopplerLevel=.45f;a.minDistance=2;a.maxDistance=65;a.volume=loop?0:.88f;
            return a;
        }
        static void Heritage(GameObject root,string folder,string id)
        {
            bool c=id=="C18";var t=root.transform;
            var motor=root.AddComponent<HeritageMotor>();
            motor.cruiser=c;motor.idle=c?850:1400;motor.limit=c?5600:14000;
            motor.frontRadius=c?.3715f:.30f;motor.rearRadius=c?.326f:.33f;
            motor.front=t.Find("Ride/Steering/WheelFront");motor.rear=t.Find("Ride/WheelRear");motor.fork=t.Find("Ride/Steering");
            if(!motor.front||!motor.rear||!motor.fork)throw new InvalidDataException("Brak osi "+id);
            motor.beams=root.GetComponentsInChildren<Light>(true);
            motor.tail=Child(t,"Stop",c?new Vector3(0,.51f,-1.27f):new Vector3(0,.919f,-.992f)).AddComponent<Light>();
            motor.tail.type=LightType.Point;motor.tail.range=1.4f;motor.tail.intensity=0;
            motor.tail.color=Color.red;motor.tail.shadows=LightShadows.None;
            var pts=c?new[]{new Vector3(.239f,.208f,-.982f),new Vector3(.239f,.307f,-.902f)}:new[]{new Vector3(.244f,.469f,-.755f)};
            var fog=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!fog)throw new InvalidOperationException("Brak shadera cząsteczek URP");
            var mat=new Material(fog){name=id+"_Vapour"};
            var tex=Get<Texture2D>("Vapour.png");
            Tex(mat,"_BaseMap",tex);Tex(mat,"_MainTex",tex);
            Float(mat,"_Surface",1);Float(mat,"_Blend",0);Float(mat,"_ZWrite",0);
            Float(mat,"_SrcBlend",(int)BlendMode.SrcAlpha);Float(mat,"_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetOverrideTag("RenderType","Transparent");
            mat.renderQueue=(int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat,folder+"/"+mat.name+".mat");
            motor.exhaust=new ParticleSystem[pts.Length];
            for(int i=0;i<pts.Length;i++)
            {
                var origin=Child(t,"Outlet"+i,pts[i]);
                origin.transform.localRotation=Quaternion.LookRotation(new Vector3(0,c?.10f:.42f,-1));
                var ps=origin.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.playOnAwake=false;main.loop=true;main.maxParticles=120;
                main.startSpeed=.7f;main.startSize=new ParticleSystem.MinMaxCurve(.08f,.16f);
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startLifetime=new ParticleSystem.MinMaxCurve(.44f,1.1f);main.gravityModifier=-.036f;
                var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;
                shape.angle=12;shape.radius=.018f;
                var em=ps.emission;em.enabled=true;em.rateOverTime=0;
                var size=ps.sizeOverLifetime;size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.48f,1,3.7f));
                var grad=new Gradient();
                grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                     new[]{new GradientAlphaKey(.33f,0),new GradientAlphaKey(1,.1f),new GradientAlphaKey(0,1)});
                var col=ps.colorOverLifetime;col.enabled=true;col.color=new ParticleSystem.MinMaxGradient(grad);
                var pr=ps.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=mat;
                pr.shadowCastingMode=ShadowCastingMode.Off;pr.receiveShadows=false;motor.exhaust[i]=ps;
            }
            AudioClip Clip(string name)=>Get<AudioClip>("Audio/"+id+"/"+name+".wav");
            var at=motor.exhaust[0].transform;
            motor.starter=Clip("Start");motor.release=Clip("Release");motor.showcase=Clip("Showcase");
            motor.effects=Audio(at,"Effects",motor.showcase,false);
            var keys=new[]{"Idle","Low","Mid","High"};motor.bands=new AudioSource[4];
            for(int i=0;i<keys.Length;i++)motor.bands[i]=Audio(at,keys[i],Clip(keys[i]),true);
        }
    }
}
