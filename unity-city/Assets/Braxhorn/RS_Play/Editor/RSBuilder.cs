using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.RS.Editor
{
    // Builds the four prefabs used by the MM127 neighbourhood.
    public static class RSBuilder
    {
        const string Folder="Assets/Braxhorn/RS_Play/";
        const string Generated=Folder+"Gotowe/";
        [Serializable] sealed class Set { public Entry[] materials = null; }
        [Serializable] sealed class Entry
        {
            public string name="";
            public float[] base_linear=null, emission=null;
            public float alpha=1, metallic=0, roughness=0, emission_strength=0;
            public string[] maps=null;
        }
        static T Load<T>(string path) where T:Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(Folder+path);
            if(!asset)throw new InvalidOperationException("Brak zasobu "+path);
            return asset;
        }
        static void Check(bool ok,string msg) { if(!ok)throw new InvalidOperationException("RS • "+msg); }
        static Color Linear(float[] v,float alpha)
        {
            Color c=new Color(v[0],v[1],v[2],alpha);
            return c.gamma;
        }
        static Material Mat(string id,string shader)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Generated+id+".mat");
            if(m)return m;
            var source=Shader.Find(shader);
            Check(source,"Brak shadera "+shader);
            m=new Material(source){name=id};
            return m;
        }
        static void Store(Material m)
        {
            if(!AssetDatabase.Contains(m))AssetDatabase.CreateAsset(m,Generated+m.name+".mat");
        }
        static void Alpha(Material m)
        {
            m.SetOverrideTag("RenderType","Transparent");
            m.SetFloat("_Mode",2);
            m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite",0);
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue=(int)RenderQueue.Transparent;
        }
        static void ImportSetup(string name)
        {
            string path=Folder+"Models/BRAXHORN_"+name+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            Check(importer,"Brak "+path);
            importer.importAnimation=false;
            importer.addCollider=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.materialName=ModelImporterMaterialName.BasedOnMaterialName;
            importer.indexFormat=ModelImporterIndexFormat.Auto;
            importer.isReadable=false;
            importer.meshCompression=ModelImporterMeshCompression.Off;
            importer.SaveAndReimport();
        }
        static Dictionary<string,Material> Palette(string name)
        {
            var files=JsonUtility.FromJson<Set>(Load<TextAsset>("Editor/"+name+"_materialy.json").text);
            var result=new Dictionary<string,Material>();
            foreach(Entry e in files.materials)
            {
                var m=Mat(name+"_"+e.name,"Standard");
                m.color=Linear(e.base_linear,e.alpha);
                m.SetFloat("_Metallic",e.metallic);
                m.SetFloat("_Glossiness",1-e.roughness);
                if(e.alpha<.999f)Alpha(m);
                foreach(string map in e.maps)
                {
                    var image=Load<Texture2D>("maps/"+map);
                    if(map=="aqua_n.png")
                    {
                        m.SetTexture("_BumpMap",image);
                        m.SetFloat("_BumpScale",.64f);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    else { m.mainTexture=image; m.color=new Color(1,1,1,e.alpha); }
                }
                if(e.emission_strength>0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor",Linear(e.emission,1)*Mathf.Min(1.65f,e.emission_strength));
                }
                Store(m);
                result.Add(e.name,m);
            }
            return result;
        }
        static void Paint(GameObject model,Dictionary<string,Material> palette)
        {
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    string key=mats[i]?mats[i].name.Split(' ')[0]:"";
                    Material m;
                    Check(palette.TryGetValue(key,out m),"Materiał "+key+" w "+r.name);
                    mats[i]=m;
                }
                r.sharedMaterials=mats;
            }
        }
        static GameObject Part(Transform parent,string name,Vector3 p)
        {
            var g=new GameObject(name);
            g.transform.SetParent(parent,false);
            g.transform.position=p;
            return g;
        }
        static GameObject Model(Transform parent,string name)
        {
            var g=Object.Instantiate(Load<GameObject>("Models/BRAXHORN_"+name+".fbx"),parent,false);
            g.name=name;
            return g;
        }
        static Vector3 Centre(Renderer r)
        {
            return r.transform.TransformPoint(r.GetComponent<MeshFilter>().sharedMesh.bounds.center);
        }
        static void TV(RSHome h,string name)
        {
            var r=h.tv;
            var tr=r.transform;
            Vector3 pos=Centre(r);
            // BraxTelewizor ignores its own frame in line-of-sight checks.
            // Only the screen belongs to this holder. Walls and floors are siblings.
            var home=Part(h.transform,"TV • "+name,pos);
            tr.SetParent(home.transform,true);
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,0);
            var still=Mat("TV_czekanie","Unlit/Texture");
            var image=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PlayableGenerated/Mistrzowie/Katalog/kat_tv_0.asset");
            still.mainTexture=image?image:Texture2D.blackTexture;
            Store(still);
            var tv=tr.gameObject.AddComponent<BraxTelewizor>();
            tv.obraz=still;
            tv.wylaczony=r.sharedMaterial;
            tv.pion=false;
            tv.wlaczony=true;
            tv.start=0;
            tv.zasieg=14*h.vertical.magnitude;
            tv.zasiegPrzycisku=3.2f*h.vertical.magnitude;
            tv.maMiejsce=true;
            tv.srodekLokalny=tr.InverseTransformPoint(pos);
            tv.przodLokalny=tr.InverseTransformDirection(-h.across.normalized).normalized;
            h.cityTV=tv;
            Check(Vector3.Distance(pos,h.W(2.693f,2.138f,5.364f))<.03f,"Położenie ekranu "+name);
            Check(Vector3.Dot(tr.TransformDirection(tv.przodLokalny),h.W(-1.29f,2.16f,4.97f)-pos)>0,"Kierunek TV "+name);
        }
        static void Sound(RSHome h)
        {
            h.slide=Load<AudioClip>("Audio/Slide.wav");
            h.click=Load<AudioClip>("Audio/Switch.wav");
            h.ready=Load<AudioClip>("Audio/Ready.wav");
            h.splash=Load<AudioClip>("Audio/Splash.wav");
            h.stream=Load<AudioClip>("Audio/Stream.wav");
            h.motor=Load<AudioClip>("Audio/Motor.wav");
            h.crackle=Load<AudioClip>("Audio/Fire.wav");
        }
        internal static void Build(string name)
        {
            string output=Generated+"BRAXHORN_"+name+".prefab";
            if(File.Exists(output)) { Validate(AssetDatabase.LoadAssetAtPath<GameObject>(output)); return; }
            foreach(string suffix in new[]{"","_LOD1","_COL"})ImportSetup(name+suffix);
            var palette=Palette(name);
            var root=new GameObject("BRAXHORN_"+name);
            try
            {
                root.SetActive(false);
                var h=root.AddComponent<RSHome>();
                h.sora=name=="Sora";
                h.onice=name=="Onice";
                h.perla=name=="Perla";
                var high=Model(root.transform,name);
                var low=Model(root.transform,name+"_LOD1");
                var col=Model(root.transform,name+"_COL");
                Paint(high,palette);
                Paint(low,palette);
                var near=high.GetComponentsInChildren<Renderer>(true);
                var far=low.GetComponentsInChildren<Renderer>(true);
                Func<string,Renderer> mesh=k=>near.Single(r=>r.name==name+"_"+k);
                Check(near.Length==15 && far.Length==1,"Liczba elementów "+name);
                foreach(var collision in col.GetComponentsInChildren<MeshFilter>(true))
                {
                    var r=collision.GetComponent<Renderer>();
                    if(r)Object.DestroyImmediate(r);
                    GameObject owner=collision.gameObject;
                    Mesh shape=collision.sharedMesh;
                    Object.DestroyImmediate(collision);
                    var mc=owner.AddComponent<MeshCollider>();
                    mc.convex=false;
                    mc.sharedMesh=shape;
                }
                h.architecture=mesh("Architektura");
                h.tv=mesh("Ekran_TV");
                h.pool=mesh("Woda_basenu");
                h.bath=mesh("Woda_wanny");
                h.fire=mesh("Fire");h.pit=mesh("Pit");
                h.hob=mesh("Hob");h.grill=mesh("Grill");
                h.belt=mesh("Belt");h.wheel=mesh("Wheel");
                foreach(var r in new[]{h.hob,h.grill})
                {
                    var m=Mat(name+"_"+r.name+"_grzanie","Standard");
                    m.CopyPropertiesFromMaterial(r.sharedMaterial);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor",Color.black);
                    Store(m);
                    r.sharedMaterial=m;
                }
                var r1=Centre(mesh("Drzwi_1"));
                var r3=Centre(mesh("Drzwi_3"));
                var r4=Centre(mesh("Drzwi_4"));
                h.across=(r3-r4)/8.064f;
                float u=h.across.magnitude;
                Check(Mathf.Abs(u-1f)<.015f,"Błędna skala importu "+u);
                h.vertical=Vector3.up*u;
                h.deep=Vector3.Cross(Vector3.up,h.across);
                if(Vector3.Dot(h.deep,r1-r3)<0)h.deep=-h.deep;
                h.origin=r4+1.16f*h.across-5.638f*h.deep-4.798f*h.vertical;
                h.doors=new Rigidbody[5];
                for(int i=0;i<5;i++)
                {
                    Slide s=h.Door(i);
                    Renderer r=mesh("Drzwi_"+(i+1));
                    Vector3 pos=h.W(s.x,s.y,s.z);
                    Check(Vector3.Distance(pos,Centre(r))<.022f,"Położenie drzwi "+r.name);
                    var g=Part(root.transform,"Skrzydło "+(i+1),pos);
                    g.transform.rotation=Quaternion.LookRotation(h.deep,h.vertical);
                    r.transform.SetParent(g.transform,true);
                    var box=g.AddComponent<BoxCollider>();
                    box.size=u*(s.side?new Vector3(.08f,2.385f,s.width):new Vector3(s.width,2.385f,.08f));
                    var body=g.AddComponent<Rigidbody>();
                    body.useGravity=false; body.isKinematic=true;
                    body.interpolation=RigidbodyInterpolation.Interpolate;
                    body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                    h.doors[i]=body;
                    g.transform.position=pos+(s.side?h.deep:h.across)*s.delta;
                }
                TV(h,name);
                Sound(h);
                h.waterJet=Mat("Strumien","Standard");
                h.waterJet.color=new Color(.47f,.84f,.96f,.55f);
                Alpha(h.waterJet);
                h.stripe=Mat("Pasek","Unlit/Color");
                h.stripe.color=new Color(.35f,.35f,.36f);
                Store(h.stripe);
                Store(h.waterJet);
                var lights=new List<Light>();
                foreach(Vector3 q in new[]{h.W(.3f,2.1f,6.38f),h.W(-5.9f,7.6f,6.2f),h.W(5.8f,2.05f,6.4f),h.W(-1.2f,8.1f,6.29f)})
                {
                    var l=Part(root.transform,"Lampa "+lights.Count,q).AddComponent<Light>();
                    l.type=LightType.Point; l.color=new Color(1,.84f,.66f);
                    l.intensity=1.18f; l.range=4.05f*u; l.shadows=LightShadows.None;
                    l.renderMode=LightRenderMode.ForceVertex; l.enabled=false; lights.Add(l);
                }
                h.roomLights=lights.ToArray();
                var lod=root.AddComponent<LODGroup>();
                lod.SetLODs(new[]{ new LOD(.32f,near),new LOD(.012f,far) });
                lod.RecalculateBounds();
                root.SetActive(true);
                Validate(root);
                var saved=PrefabUtility.SaveAsPrefabAsset(root,output);
                Check(saved,"Zapis "+name);
                Validate(saved);
            }
            finally { Object.DestroyImmediate(root); }
        }
        static void Validate(GameObject g)
        {
            Check(g,"Brak prefabu");
            var h=g.GetComponent<RSHome>();
            Check(h && h.doors.Length==5 && h.doors.All(d=>d && d.isKinematic && d.GetComponent<BoxCollider>()),"Drzwi");
            Check(g.GetComponentsInChildren<MeshCollider>(true).Count(c=>c.sharedMesh&&!c.convex)==1,"Kolizja");
            Check(h.cityTV && !h.cityTV.pion && h.cityTV.maMiejsce && h.cityTV.start==0 &&
                  h.cityTV.GetComponent<Renderer>()==h.tv && g.GetComponentsInChildren<BraxTelewizor>(true).Length==1,"TV");
            Check(g.GetComponent<LODGroup>().lodCount==2,"LOD");
            Debug.Log("RS • "+g.name+" • drzwi 5 • miejska lista TV "+BraxWideo.Tv.Length+" • LOD 2");
        }
        internal static void Prepare()
        {
            Check(!EditorApplication.isPlayingOrWillChangePlaymode,"Wyjdź z trybu Play");
            Check(BraxWideo.Tv!=null && BraxWideo.Tv.Length>0,"Brak miejskiego katalogu TV");
            if(!AssetDatabase.IsValidFolder(Generated.TrimEnd('/')))
                AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"Gotowe");
            foreach(string map in Directory.GetFiles(Folder+"maps"))
            {
                if(!map.EndsWith(".jpg")&&!map.EndsWith(".png"))continue;
                var texture=(TextureImporter)AssetImporter.GetAtPath(map.Replace('\\','/'));
                Check(texture,"Brak pliku "+map);
                bool normal=map.EndsWith("aqua_n.png");
                var type=normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if(texture.textureShape==TextureImporterShape.Texture2D && texture.textureType==type && texture.sRGBTexture!=normal && texture.mipmapEnabled &&
                   texture.streamingMipmaps && !texture.isReadable && texture.maxTextureSize==2048)continue;
                texture.textureType=type;
                texture.textureShape=TextureImporterShape.Texture2D;
                texture.sRGBTexture=!normal;
                texture.maxTextureSize=2048;
                texture.mipmapEnabled=true;
                texture.streamingMipmaps=true;
                texture.isReadable=false;
                texture.SaveAndReimport();
            }
        }

        [MenuItem("BRAXHORN/Apartamenty/Przygotuj cztery budynki przy promenadzie")]
        public static void Create()
        {
            Prepare();
            Build("Perla");
            Build("Onice");
            Build("Ravello");
            Build("Sora");
        }
    }
}
