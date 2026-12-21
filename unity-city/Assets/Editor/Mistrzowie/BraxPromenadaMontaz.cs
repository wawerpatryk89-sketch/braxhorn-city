using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Braxhorn.Arcade;
using Braxhorn.Lido;
using Braxhorn.Riva;
using Braxhorn.YachtClub;
using Braxhorn.Ratownictwo;
using Object=UnityEngine.Object;

public static partial class BraxPromenadaMontaz
{
    const string Root="Assets/Braxhorn/";
    static float K=>BraxClaudeOsiedle.K;
    [Serializable] sealed class Box { public string name=null,part=null,kind=null; public float[] center=null,size=null; public float rotationX=0; }
    [Serializable] sealed class Seat { public string id=null; public float[] point=null; public float yaw=0; }
    [Serializable] sealed class Door { public string node=null; public float[] closed=null,open=null,box=null; }
    [Serializable] sealed class Data { public Box[] boxes=null; public Seat[] seats=null; public Door[] doors=null; }
    [Serializable] sealed class Points { public Pos[] positions=null; }
    [Serializable] sealed class Pos { public string id=null; public float[] nominalXYZ=null; }
    static Vector3 V(float[] t)=>new Vector3(t[0],t[1],t[2]);
    static T Load<T>(string file) where T:Object
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(Root+file);
        if(!a) throw new InvalidOperationException("Promenada – nie zaimportowano "+file);
        return a;
    }
    static Transform Site(Transform parent,string label,Vector3 point)
    {
        var t=new GameObject("MIASTO MISTRZÓW | "+label).transform;
        t.position=point*K;
        t.localScale=Vector3.one*K;
        t.SetParent(parent,true);
        return t;
    }
    static Transform Model(Transform at,string path,Vector3 pos=default)
    {
        var t=Object.Instantiate(Load<GameObject>(path+".glb"),at,false).transform;
        t.localPosition=pos;
        t.localRotation=Quaternion.Euler(0,180,0);
        t.localScale=Vector3.one;
        foreach(var node in t.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
        foreach(var c in t.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        return t;
    }
    static BoxCollider Block(Transform p,string key,Vector3 point,Vector3 size,float pitch=0)
    {
        var t=new GameObject(key).transform;
        t.SetParent(p,false);t.localPosition=point;t.localRotation=Quaternion.Euler(pitch,0,0);
        var box=t.gameObject.AddComponent<BoxCollider>();box.size=size;return box;
    }
    static void BiuroWawer(Transform city)
    {
        // Podest -0,025 m w modelu. Próg na wysokości 0,181 m.
        var root=Site(city,"PROMENADA | WAWER Nieruchomości Premium",new Vector3(801.5f,.185f,-104.136f));
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WawerSalon/WAWER_Salon_Premium.glb");
        if (!asset) throw new InvalidOperationException("Brak modelu WAWER Premium");
        var model=Object.Instantiate(asset,root,false).transform;
        model.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(0,180,0));
        model.localScale=Vector3.one;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var salon=WawerSalonEditor.Przygotuj(root,model);
        if (!salon.ResolveDoors()) throw new InvalidOperationException("Nieprawidłowe drzwi WAWER Premium");
        var seats=root.Find("Seats");
        if (!seats || seats.childCount!=15) throw new InvalidOperationException("Niekompletne siedziska WAWER Premium");
        foreach (Transform t in seats)
        {
            var seat=t.gameObject.AddComponent<BraxSeat>();
            seat.surfaceY=t.position.y;
            seat.label="WAWER NIERUCHOMOŚCI";
        }
        BraxBiuraMM127.Plaza(root,model);
        Debug.Log("MM_WAWER_PREMIUM miejsca=15 drzwi=2 Z5 bez ofert");
    }

    public static void Zbuduj(Transform city)
    {
        var all=JsonUtility.FromJson<Points>(Load<TextAsset>("Boxer/Promenada.json").text).positions;
        if(string.Join("",all.Select(p=>p.id))!="ABC")throw new InvalidOperationException("Boxer A/B/C");
        foreach(var p in all)
        {
            var root=Site(city,"PROMENADA | BOXER "+p.id,V(p.nominalXYZ));
            var model=Model(root,"Boxer/Boxer");
            var nodes=model.GetComponentsInChildren<Transform>(true);
            foreach(string label in new[]{"Korpus","Podest","Gruszka"})nodes.Single(t=>t.name==label);
            foreach(string label in new[]{"Rekord_","Wynik_"})
                for(int digit=0;digit<3;digit++)for(int j=0;j<7;j++)nodes.Single(t=>t.name==label+digit+"_"+j);
            var b=root.gameObject.AddComponent<BraxBoxer>();
            b.id=(MachineId)Enum.Parse(typeof(MachineId),p.id);
            b.startClip=Load<AudioClip>("Boxer/Start.wav");b.hitClip=Load<AudioClip>("Boxer/Cios.wav");
            b.recordClip=Load<AudioClip>("Boxer/Rekord.wav");b.baseClip=Load<AudioClip>("Boxer/Podstawa.wav");
            b.reboundClip=Load<AudioClip>("Boxer/Odbicie.wav");
            root.gameObject.AddComponent<BraxPromenadaKlient>();
        }
        var a=Site(city,"PROMENADA | Z1 | PAWILON",new Vector3(153.8f,0,-99));
        var l=Model(a,"Pawilon/Pawilon");
        var cabin=a.gameObject.AddComponent<BraxLido>();
        cabin.montaz=Load<TextAsset>("Pawilon/Montaz.json");
        var plan=JsonUtility.FromJson<BraxLido.Layout>(cabin.montaz.text);
        if(plan.stations.Length!=56 || plan.boxes.Length!=122)throw new InvalidOperationException("Pawilon – brak wyposażenia");
        var hinges=l.GetComponentsInChildren<Transform>(true);
        foreach(var s in plan.stations)
            if(Vector3.Distance(a.InverseTransformPoint(hinges.Single(q=>q.name==s.id).position),V(s.pos))>.05f)
                throw new InvalidOperationException("Pawilon – zawias "+s.id);
        a.gameObject.AddComponent<BraxPromenadaKlient>();
        BraxLidoGarderobaMontaz.Podlacz(a.gameObject);
        var b2=Site(city,"PROMENADA | Z2 | RIVA",new Vector3(306.5f,0,-95.7f));
        Model(b2,"Riva/Wypozyczalnia");
        var cols=b2.gameObject.AddComponent<BraxRivaColliders>();
        cols.montaz=Load<TextAsset>("Riva/Montaz.json");
        BraxRivaMontaz.Podlacz(b2.gameObject.AddComponent<BraxRiva>());
        b2.gameObject.AddComponent<BraxPromenadaKlient>();
        var c=Site(city,"PROMENADA | Z3 | BEACH BAR",new Vector3(603.50f,.50f,-99));
        foreach(string path in new[]{"BRAXHORN_Beach_Bar","Podbudowa","Dojscie"})Model(c,"BeachBar/"+path);
        var data=JsonUtility.FromJson<Data>(Load<TextAsset>("BeachBar/Montaz.json").text);
        if(data.boxes.Length!=86 || data.seats.Length!=24)throw new InvalidOperationException("Beach Bar – niepełna paczka");
        foreach(var q in data.boxes) Block(c,q.part+" | "+q.kind,V(q.center),V(q.size),q.rotationX);
        foreach(var seat in data.seats)
        {
            var s=new GameObject(seat.id).transform;
            s.SetParent(c,false);s.localPosition=V(seat.point);s.localRotation=Quaternion.Euler(0,seat.yaw,0);
            var sit=s.gameObject.AddComponent<BraxSeat>();sit.surfaceY=s.position.y;sit.label="BEACH BAR";
        }
        var office=Site(city,"PROMENADA | Z4 | YACHT CLUB V2",new Vector3(927,0,-96.5f));
        Model(office,"YachtClub/BRAXHORN_Yacht_Club");
        var service=office.gameObject.AddComponent<BraxYachtOffice>();
        service.previewOnly=true;
        const string archiwum="Assets/Source/Prywatne/Miasto/motorowki_02/_tekstury/zdjecia/";
        service.speedsterMahon=AssetDatabase.LoadAssetAtPath<Texture2D>(archiwum+"speedster_mahon.jpg");
        service.gtHeban=AssetDatabase.LoadAssetAtPath<Texture2D>(archiwum+"gt_heban.jpg");
        if(!service.speedsterMahon || !service.gtHeban)
            throw new InvalidOperationException("Yacht Club – brak oryginałów L04/L09 z motorowki_02");
        office.gameObject.AddComponent<BraxPromenadaKlient>();
        BraxZalogaMM127.Podlacz(a,"Klara");
        BraxZalogaMM127.Podlacz(b2,"Igor","Ola");
        BraxZalogaMM127.Podlacz(c,"Bruno","Nina");
        BraxZalogaMM127.Podlacz(office,"Maja","Robert");
        BiuroWawer(city);
        Braxhorn.Flora32.Flora32Builder.Posadz(city,10);
        Debug.Log("MM_PROMENADA boxer=3 szafki=40 przebieralnie=8 prysznice=8 riva=1 beachBar=1 miejsca=24 yachtClub=1");
    }
}
