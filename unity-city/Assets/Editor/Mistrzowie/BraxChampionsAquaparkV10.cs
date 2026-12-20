using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static partial class BraxChampionsAquapark
{
    const string A10 = "Assets/Braxhorn/AquaparkV10/";
    const string A10Name = "AQUAPARK BRAXHORN | MM127 V10";

    static BinaryReader DaneV10(string file)
    {
        var data = AssetDatabase.LoadAssetAtPath<TextAsset>(A10 + file);
        if (!data) throw new InvalidDataException("Brak danych aquaparku " + file);
        return new BinaryReader(new MemoryStream(data.bytes, false));
    }
    static Vector3 V10(BinaryReader f) => new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
    static Vector3[] LiniaV10(BinaryReader f, int n)
    {
        var v = new Vector3[n];
        for(int i=0; i<n; i++) v[i]=V10(f);
        return v;
    }
    static void KoniecV10(BinaryReader f)
    {
        if (f.BaseStream.Position!=f.BaseStream.Length) throw new InvalidDataException("Nadmiarowe dane MM127");
    }
    static void KonstrukcjaV10(Transform parent)
    {
        // Trójkąty V10 bez tafli, piany, roślin, skrzydeł drzwi i ruchomych rekwizytów.
        using(var f=DaneV10("solid.bytes"))
        {
            int count=f.ReadInt32();
            for(int i=0;i<count;i++)
            {
                int nv=f.ReadInt32(), ni=f.ReadInt32();
                var v=LiniaV10(f,nv);
                var t=new int[ni];
                for(int j=0;j<ni;j++) t[j]=f.ReadInt32();
                var mesh=new Mesh { name="AQ V10 "+i, indexFormat=nv>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices=v;
                mesh.triangles=t;
                mesh.RecalculateBounds();
                string path=Folder+"/MM127_"+i+".asset";
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(saved)
                {
                    EditorUtility.CopySerialized(mesh,saved);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh=saved;
                }
                else AssetDatabase.CreateAsset(mesh,path);
                Group(parent,mesh.name).gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                Colliders++;
            }
            KoniecV10(f);
        }
    }
    static void BasenV10(Transform parent,BinaryReader f)
    {
        string name=f.ReadString();
        int count=f.ReadInt32();
        float bottom=f.ReadSingle(), top=f.ReadSingle();
        var surface=Group(parent,name);
        surface.position=new Vector3(0,top,0);
        for(int i=0;i<count;i++)
        {
            float x=f.ReadSingle(), z=f.ReadSingle(), w=f.ReadSingle(), d=f.ReadSingle();
            var t=Group(surface,"Woda "+i);
            t.position=new Vector3(x,(bottom+top)*.5f,z);
            var box=t.gameObject.AddComponent<BoxCollider>();
            box.size=new Vector3(w,top-bottom,d);
            box.isTrigger=true;
            var zone=t.gameObject.AddComponent<BraxSwimmingZone>();
            zone.waterSurface=surface;
            zone.basinId=name;
            SwimZones++;
        }
        if(name=="Amfiteatr fal" || name=="Brodzik" || name=="Basen lądowania")
        {
            var snd=Group(surface,"Szum wody");
            snd.position=surface.GetChild(count/2).position;
            var loop=snd.gameObject.AddComponent<BraxZrodloPetli>();
            loop.rodzaj="woda"; loop.glosnosc=.42f; loop.zasieg=30*K;
        }
        Pools++;
    }
    static BraxSeat MiejsceV10(Transform parent,string name,bool lie)
    {
        var t=Group(parent,name);
        var s=t.gameObject.AddComponent<BraxSeat>();
        s.label=name;s.lie=lie;t.gameObject.SetActive(false);
        return s;
    }
    static void TrasaV10(Transform parent,Transform model,BinaryReader f)
    {
        string name=f.ReadString();
        var line=LiniaV10(f,f.ReadInt32());
        var t=Group(parent,name);
        t.position=line[0];
        if(name=="Rzeka")
        {
            t.position=line.Aggregate(Vector3.zero,(a,b)=>a+b)/line.Length;
            var river=t.gameObject.AddComponent<BraxChampionsLeniwaRzeka>();
            river.petla=line;
            river.brzeg=LiniaV10(f,line.Length);
            river.basen="LENIWA RZEKA";
            var all=model.GetComponentsInChildren<Transform>(true);
            int count=f.ReadInt32();
            river.kola=new Transform[count];
            river.siedziska=new BraxSeat[count];
            for(int i=0;i<count;i++)
            {
                string node=f.ReadString();
                var ring=all.Single(x=>x.name==node);
                foreach(var piece in ring.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(piece.gameObject,0);
                river.kola[i]=ring;
                river.siedziska[i]=MiejsceV10(t,"KOŁO",false);
            }
            Rings=count;
            return;
        }
        var ride=t.gameObject.AddComponent<BraxChampionsZjezdzalnia>();
        ride.nazwa=name;ride.trasa=line;ride.start=line[0];ride.tafla=f.ReadSingle();
        ride.wyjscie=line[line.Length-1];ride.wyjscie.y=ride.tafla;
        ride.normalne=new Vector3[line.Length];
        for(int i=0;i<line.Length;i++)
        {
            var tangent=line[Math.Min(i+1,line.Length-1)]-line[Math.Max(i-1,0)];
            var up=Vector3.ProjectOnPlane(Vector3.up,tangent);
            ride.normalne[i]=up.sqrMagnitude>.00001f?up.normalized:Vector3.up;
        }
        ride.zasieg=1.8f*K;ride.g=9.81f*K;ride.vStart=2.4f*K;ride.vMin=3*K;ride.vMax=13.5f*K;ride.lezenie=.14f*K;
        ride.siedzisko=MiejsceV10(t,"ZJEŻDŻALNIA",true);
        var pl=Group(t,"Plusk").gameObject;
        pl.AddComponent<MeshFilter>();
        pl.AddComponent<MeshRenderer>().sharedMaterial=splash;
        var ch=pl.AddComponent<BraxChampionsPlusk>();ch.woda=splash;ch.unit=K;ch.sila=SplashSila;ride.chlup=ch;
        Slides++;
    }

    static void MontazV10(GameObject go)
    {
        var model=BraxNabrzezeMM127.Model(A10+"Aquapark.glb",go.transform);
        BraxNabrzezeMM127.Petla(model,A10+"Aquapark.glb","MM127_Aquapark");
        KonstrukcjaV10(Group(go.transform,"Konstrukcja V10"));
        splash=S("slide_splash_water",new Color(.88f,.94f,.97f,.24f),.05f,0f,new Color(.22f,.24f,.26f),true);
        using(var f=DaneV10("water.bytes"))
        {
            int pools=f.ReadInt32();
            for(int i=0;i<pools;i++) BasenV10(go.transform,f);
            int routes=f.ReadInt32();
            for(int i=0;i<routes;i++) TrasaV10(go.transform,model,f);
            KoniecV10(f);
        }
        KontrolaV10(go);
        Debug.Log("MISTRZOWIE_AQUAPARK V10 pools="+Pools+" slides="+Slides+" swimZones="+SwimZones+" rings="+Rings+" colliders="+Colliders);
    }
    static void KontrolaV10(GameObject go)
    {
        var river=go.GetComponentsInChildren<BraxChampionsLeniwaRzeka>().Single();
        var pools=go.GetComponentsInChildren<BraxSwimmingZone>();
        var rides=go.GetComponentsInChildren<BraxChampionsZjezdzalnia>();
        var b=BraxNabrzezeMM127.Obrys(go);
        if(go.name!=A10Name || river.kola.Length!=24 || river.kola.Any(t=>!t) ||
           rides.Length!=10 || rides.Any(r=>!r.siedzisko || r.trasa.Length<2 || !r.chlup) ||
           pools.Select(z=>z.basinId).Distinct().Count()!=9 || pools.Any(z=>!z.waterSurface || !z.GetComponent<BoxCollider>().isTrigger) ||
           go.GetComponentsInChildren<MeshCollider>().Length<447 ||
           b.min.x>552 || b.max.x<818 || b.min.z>113 || b.max.z<405 || b.max.y<30 ||
           !go.GetComponentsInChildren<Animation>().Any(a=>a.enabled && a.clip))
            throw new InvalidDataException("MM127 – niepełny aquapark V10 lub niewłaściwe położenie");
    }
    public static void SprawdzV10(Scene scene)
    {
        KontrolaV10(scene.GetRootGameObjects().Single(x=>x.name.StartsWith("AQUAPARK BRAXHORN",StringComparison.Ordinal)));
    }
}
