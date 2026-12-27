using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Braxhorn.Korven.EditorTools
{
    public static class KorvenC19Factory
    {
        const string Base = "Assets/Braxhorn/KorvenC19/";
        const string Fbx = Base + "Model/KorvenC19.fbx";
        static string output;
        [Serializable] sealed class Recipe { public Spec[] materials; }
        [Serializable] sealed class Spec
        {
            public string key, color, map;
            public float metal, rough, coat, emission, alpha;
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(Base+path);
            if (!asset) throw new FileNotFoundException(Base+path);
            return asset;
        }

        static void Set(Material m, string key, float value)
        {
            if (m.HasProperty(key)) m.SetFloat(key, value);
        }

        static void Set(Material m, string key, Color value)
        {
            if (m.HasProperty(key)) m.SetColor(key,value);
        }

        static void Map(Material m, string key, Texture texture)
        {
            if (m.HasProperty(key)) m.SetTexture(key,texture);
        }

        static void Transparent(Material m)
        {
            Set(m,"_Mode",2f);
            Set(m,"_Surface",1f);
            Set(m,"_SurfaceType",1f);
            Set(m,"_Blend",0);
            Set(m,"_ZWrite",0);
            Set(m,"_SrcBlend",(float)BlendMode.SrcAlpha);
            Set(m,"_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            Set(m,"_SrcBlendAlpha",1);
            Set(m,"_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("ShadowCaster",false);
            m.renderQueue = 3000;
        }

        static Material BuildSurface(Shader shader, Spec s)
        {
            Material m = new Material(shader) {name="C19_"+s.key};
            if (!ColorUtility.TryParseHtmlString("#"+s.color,out var c))
                throw new FormatException(s.color);
            Color tint = string.IsNullOrEmpty(s.map) ? c : Color.white;
            tint.a=s.alpha;
            Set(m,"_BaseColor",tint);
            Set(m,"_Color",tint);
            Set(m,"_Metallic",s.metal);
            Set(m,"_Glossiness",1-s.rough);
            Set(m,"_Smoothness",1-s.rough);
            Set(m,"_ClearCoatMask",s.coat);
            Set(m,"_ClearCoatSmoothness",.9f);
            Set(m,"_CoatMask",s.coat);
            if (s.coat>0 && m.HasProperty("_ClearCoatMask"))
            {
                Set(m,"_ClearCoat",1);
                m.EnableKeyword("_CLEARCOAT");
            }
            if (!string.IsNullOrEmpty(s.map))
            {
                var baseMap = Load<Texture2D>("Textures/"+s.map+".png");
                var normal = Load<Texture2D>("Textures/"+s.map+"_N.png");
                Map(m,"_BaseMap",baseMap);
                Map(m,"_MainTex",baseMap);
                Map(m,"_BaseColorMap",baseMap);
                Map(m,"_BumpMap",normal);
                Map(m,"_NormalMap",normal);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
            }
            if (s.emission>0)
            {
                m.EnableKeyword("_EMISSION");
                Set(m,"_EmissionColor",c*s.emission);
                Set(m,"_EmissiveColor",c*s.emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (s.alpha<.999f) Transparent(m);
            if (s.key=="Glass" || s.key=="Gauge")
            {
                Set(m,"_Cull",0);
                Set(m,"_CullMode",0);
                m.doubleSidedGI=true;
            }
            AssetDatabase.CreateAsset(m,output+"/"+m.name+".mat");
            return m;
        }

        static AudioSource Source(Transform at, string id)
        {
            var a = Child(at,id).AddComponent<AudioSource>();
            a.playOnAwake=false;
            a.spatialBlend=.92f;
            a.rolloffMode=AudioRolloffMode.Logarithmic;
            a.minDistance=2;
            a.maxDistance=64;
            a.dopplerLevel=.55f;
            return a;
        }

        static GameObject Child(Transform parent,string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false);
            return go;
        }

        static ParticleSystem Exhaust(KorvenC19Motor bike, Shader shader, Transform at)
        {
            var obj = Child(bike.transform,"Vapour_" + at.name);
            obj.transform.position=at.position;
            obj.transform.rotation=Quaternion.LookRotation(new Vector3(0,.04f,-1f).normalized,Vector3.up);
            var ps=obj.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false;
            main.loop=true;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=.7f;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.39f,.94f);
            main.startSize=new ParticleSystem.MinMaxCurve(.102f,.177f);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.283185f);
            main.maxParticles=110;
            main.gravityModifier=-.044f;
            main.startColor=new Color(.8f,.86f,.91f,.18f);
            var shape=ps.shape;
            shape.enabled=true;
            shape.shapeType=ParticleSystemShapeType.Cone;
            shape.angle=11;
            shape.radius=.032f;
            var noise=ps.noise;
            noise.enabled=true;
            noise.strength=.13f;
            noise.frequency=2.2f;
            noise.scrollSpeed=.58f;
            var emission=ps.emission;
            emission.enabled=true;
            emission.rateOverTime=0;
            var size=ps.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0,.57f,1,3.8f));
            var color=ps.colorOverLifetime;
            color.enabled=true;
            var grad=new Gradient();
            grad.SetKeys(
                new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.82f,.86f,.96f),1)},
                new[]{new GradientAlphaKey(.24f,0),new GradientAlphaKey(1,.08f),
                      new GradientAlphaKey(.44f,.42f),new GradientAlphaKey(0,1)});
            color.color=new ParticleSystem.MinMaxGradient(grad);
            var mat=new Material(shader) {name="C19_Vapour_" + at.name};
            var tex=Load<Texture2D>("Textures/Vapour.png");
            Map(mat,"_MainTex",tex);
            Map(mat,"_BaseMap",tex);
            Map(mat,"_UnlitColorMap",tex);
            Set(mat,"_BaseColor",Color.white);
            Set(mat,"_Color",Color.white);
            Set(mat,"_Cull",0);
            Transparent(mat);
            AssetDatabase.CreateAsset(mat,output+"/"+mat.name+".mat");
            var r=ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            return ps;
        }

        static Light Lamp(Transform parent,string name,Vector3 pos,Color c,float intensity,float range,LightType type)
        {
            var l=Child(parent,name).AddComponent<Light>();
            l.transform.localPosition=pos;
            l.type=type;
            l.range=range;
            l.color=c;
            l.intensity=intensity;
            l.shadows=LightShadows.None;
            return l;
        }

        static void ConfigureImport()
        {
            foreach (string key in new[]{"Seat","Compound","Vapour"})
            foreach (string suffix in new[]{"","_N"})
            {
                if (key=="Vapour" && suffix.Length>0) continue;
                string path=Base+"Textures/"+key+suffix+".png";
                var ti=AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti==null) throw new FileNotFoundException(path);
                ti.textureType=suffix.Length>0? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture=suffix.Length==0;
                ti.maxTextureSize=key=="Compound"?4096:1024;
                ti.anisoLevel=8;
                ti.textureCompression=TextureImporterCompression.CompressedHQ;
                ti.wrapMode=key=="Vapour"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                ti.alphaIsTransparency=key=="Vapour";
                ti.SaveAndReimport();
            }
            var mi=AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (mi==null) throw new FileNotFoundException(Fbx);
            mi.importCameras=false;
            mi.importLights=false;
            mi.importAnimation=false;
            mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation=ModelImporterMaterialLocation.InPrefab;
            mi.materialName=ModelImporterMaterialName.BasedOnMaterialName;
            mi.importNormals=ModelImporterNormals.Import;
            mi.importTangents=ModelImporterTangents.CalculateMikk;
            mi.preserveHierarchy=true;
            mi.meshCompression=ModelImporterMeshCompression.Off;
            mi.indexFormat=ModelImporterIndexFormat.UInt32;
            mi.SaveAndReimport();
        }

        [MenuItem("BRAXHORN/KORVEN C19/1  Utwórz prefab i scenę testową")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Wyłącz Play Mode.");
            var pipeline=GraphicsSettings.currentRenderPipeline;
            string kind=pipeline?pipeline.GetType().Name:"";
            bool urp=kind.Contains("Universal");
            if (pipeline && !urp)
                throw new NotSupportedException("Generator obsługuje URP i Built-in. W innym potoku przypisz materiały ręcznie.");
            Shader lit=urp ? (Shader.Find("Universal Render Pipeline/Complex Lit") ?? Shader.Find("Universal Render Pipeline/Lit")) : Shader.Find("Standard");
            Shader fog=Shader.Find(urp?"Universal Render Pipeline/Particles/Unlit":"Particles/Standard Unlit");
            if (!lit || !fog) throw new InvalidOperationException("Nie znaleziono shaderów Lit i Particles/Unlit.");
            ConfigureImport();
            string folder=AssetDatabase.GenerateUniqueAssetPath(Base+"Studio_C19");
            output=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(Base.TrimEnd('/'),Path.GetFileName(folder)));
            var specs=JsonUtility.FromJson<Recipe>(Load<TextAsset>("Model/Korven.json").text);
            Dictionary<string,Material> materials=specs.materials.ToDictionary(i=>i.key,i=>BuildSurface(lit,i));
            var tempScene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("KORVEN_C19");
            SceneManager.MoveGameObjectToScene(root,tempScene);
            try
            {
                var model=UnityEngine.Object.Instantiate(Load<GameObject>("Model/KorvenC19.fbx"),root.transform,false);
                model.name="Visual";
                var xs=model.GetComponentsInChildren<Transform>(true);
                Transform Find(string id) => xs.First(x=>x.name==id);
                var bike=root.AddComponent<KorvenC19Motor>();
                bike.frontWheel=Find("Wheel_F");
                bike.rearWheel=Find("Wheel_R");
                bike.fork=Find("Steering");
                bike.outlet=Find("Outlet");
                bike.outletHigh=Find("OutletHigh");
                bike.needle=Find("Needle");
                Vector3 f=bike.frontWheel.position-bike.rearWheel.position;
                Vector3 up=Vector3.ProjectOnPlane((bike.frontWheel.position+bike.rearWheel.position)*.5f-model.transform.position,f).normalized;
                Quaternion fix=Quaternion.Inverse(Quaternion.LookRotation(f,up));
                model.transform.rotation=fix*model.transform.rotation;
                model.transform.localScale*=Mathf.Sqrt(1.916f*1.916f+.022f*.022f)/f.magnitude;
                model.transform.rotation=Quaternion.AngleAxis(-Mathf.Atan2(.022f,1.916f)*Mathf.Rad2Deg,Vector3.right)*model.transform.rotation;
                model.transform.position+=new Vector3(0,.355f,-.958f)-bike.rearWheel.position;
                if (Vector3.Distance(bike.frontWheel.position,new Vector3(0,.377f,.958f))>.002f)
                    throw new InvalidDataException("Sprawdź osie i rozstaw kół w FBX.");
                if (bike.outlet.position.x<0)
                    throw new InvalidDataException("Wydech znajduje się po lewej. Sprawdź osie importu FBX.");
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var assigned=renderer.sharedMaterials;
                    for (int i=0;i<assigned.Length;i++)
                    {
                        string key=assigned[i]?assigned[i].name:"";
                        if (!materials.TryGetValue(key,out var surface))
                            throw new InvalidDataException("Brak materiału "+key+" w "+renderer.name);
                        if (key=="Lamp") { bike.frontHousing=renderer; bike.frontSlot=i; }
                        if (key=="Stop" && renderer.transform.IsChildOf(Find("Chassis")))
                        { bike.tailHousing=renderer; bike.tailSlot=i; }
                        assigned[i]=surface;
                    }
                    renderer.sharedMaterials=assigned;
                }
                bike.effects=Source(bike.outlet,"FX");
                bike.startClip=Load<AudioClip>("Audio/Start.wav");
                bike.releaseClip=Load<AudioClip>("Audio/Release.wav");
                bike.showcaseClip=Load<AudioClip>("Audio/Showcase.wav");
                string[] names={"Idle","Low","Mid","High"};
                bike.loops=names.Select(n=>Load<AudioClip>("Audio/"+n+".wav")).ToArray();
                bike.layers=names.Select(n=>Source(bike.outlet,n)).ToArray();
                bike.vapour=Exhaust(bike,fog,bike.outlet);
                bike.vapourHigh=Exhaust(bike,fog,bike.outletHigh);
                bike.lowBeam=Lamp(root.transform,"Low beam",new Vector3(0,.997f,.663f),new Color(1,.9f,.72f),3.7f,25,LightType.Spot);
                bike.lowBeam.spotAngle=58;
                bike.lowBeam.transform.localRotation=Quaternion.Euler(8,0,0);
                bike.brakeLamp=Lamp(root.transform,"Brake",new Vector3(0,.54f,-1.328f),Color.red,0,1.7f,LightType.Point);
                bike.lowBeam.transform.SetParent(bike.fork,true);
                bike.lowBeam.enabled=false;
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,output+"/KorvenC19.prefab");
                if (!prefab) throw new InvalidOperationException("Nie zapisano prefabu.");
                MakeScene(prefab,lit);
                AssetDatabase.SaveAssets();
                Selection.activeObject=prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log("KORVEN C19 — "+output+"/Test_C19.unity");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(tempScene); }
        }

        static void MakeScene(GameObject prefab,Shader shader)
        {
            var prev=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                var set = new GameObject("Studio");
                var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.SetParent(set.transform);
                ground.transform.localScale=Vector3.one*12;
                var floor=new Material(shader){name="C19_Floor"};
                Set(floor,"_BaseColor",new Color(.22f,.24f,.28f));
                Set(floor,"_Color",new Color(.22f,.24f,.28f));
                Set(floor,"_Smoothness",.28f);
                AssetDatabase.CreateAsset(floor,output+"/C19_Floor.mat");
                ground.GetComponent<Renderer>().sharedMaterial=floor;
                var cam=Child(set.transform,"Camera").AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.075f,.09f,.12f);
                cam.nearClipPlane=.025f;
                cam.fieldOfView=30;
                cam.transform.position=new Vector3(3.2f,1.42f,2.5f);
                cam.transform.LookAt(new Vector3(0,.655f,0));
                var preview=cam.gameObject.AddComponent<KorvenC19Preview>();
                preview.motor=go.GetComponent<KorvenC19Motor>();
                var lamp=Lamp(set.transform,"Key",new Vector3(2,3,2),Color.white,1.4f,10,LightType.Directional);
                lamp.transform.rotation=Quaternion.Euler(47,-130,0);
                lamp.shadows=LightShadows.Soft;
                var rim=Lamp(set.transform,"Rim",new Vector3(-1,1.7f,-1.1f),new Color(.68f,.83f,1),2.1f,6,LightType.Point);
                rim.renderMode=LightRenderMode.ForcePixel;
                RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.43f,.45f,.48f);
                if (!EditorSceneManager.SaveScene(scene,output+"/Test_C19.unity")) throw new IOException(output);
            }
            finally
            {
                SceneManager.SetActiveScene(prev);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
