using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Braxhorn.Imperial;
using W=BraxWnetrzaKit;
using Object=UnityEngine.Object;

public static partial class BraxClaudeOsiedle
{
    public static GameObject SzoferImperial(Transform auto)
    {
        if(rep==null)rep=new Report();
        if(!LadujRocketbox())throw new InvalidOperationException("Imperial | Brak obsady.");
        var rola=new Rola{nazwa="szofer",postaci=new[]{"Business_Male","Male_Adult"},odcien=false};
        var m=Siedzacy(rola,auto,"IMPERIAL | szofer",auto.TransformPoint(new Vector3(-.417f,.47f,1.695f)*K),
            auto.forward,new System.Random(1712),new[]{"sit_table_breathe_01"},wAucie:true);
        if(!m)throw new InvalidOperationException("Imperial | Brak kierowcy.");
        m.korektaRak=16f;
        foreach(var c in m.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        foreach(var rb in m.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(rb);
        return m.gameObject;
    }
}

public static partial class BraxChampionsSalonAuto
{
    const string Prestige="Assets/Braxhorn/Prestige/";
    const float S9X=1058.6f,S9Z=282f,ImperialX=BraxImperialTrasa.PostojX,ImperialZ=BraxImperialTrasa.PostojZ;
    static T Prest<T>(string file) where T:Object
    {
        T a=AssetDatabase.LoadAssetAtPath<T>((file=="S9.glb"?BraxSalonKolekcja.Wlewy:Prestige)+file);
        if(!a)throw new InvalidOperationException("SALON | Brak "+file);
        return a;
    }
    static Transform PostawPrestige(Transform parent,string id,Vector3 p,float yaw)
    {
        var t=new GameObject("BRAXHORN | "+id).transform;
        t.SetParent(parent,false);t.position=p*K;t.rotation=Quaternion.Euler(0,yaw,0);
        Transform ModelAuta(string suffix)
        {
            var go=Object.Instantiate(Prest<GameObject>(id+suffix+".glb"),t,false);
            go.transform.localRotation=Quaternion.Euler(0,-90,0);
            go.transform.localPosition=Vector3.zero;
            go.transform.localScale=Vector3.one*K;
            if(id=="S9" && suffix=="")BraxAutaPoprawki.Zastosuj(go.transform,id);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var a in go.GetComponentsInChildren<Animation>(true))a.enabled=false;
            foreach(var a in go.GetComponentsInChildren<Animator>(true))a.enabled=false;
            foreach(var n in go.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(n.gameObject,0);
            BraxChampionsCarBuilder.ApplyCarPbr(go);
            if(id=="S9")SwiatloWnetrza(go);
            return go.transform;
        }
        var blisko=ModelAuta("");
        if(id=="S9")
        {
            BraxSalonKolekcja.WlewGLB(blisko.gameObject);
            BraxChampionsDrzwiSalonuBuild.Przygotuj(t,id,true,K);
            BraxAutaPoprawki.DrzwiUnoszone(t);
        }
        var daleko=ModelAuta("_LOD1");
        var grupa=t.gameObject.AddComponent<LODGroup>();
        grupa.SetLODs(new[]{new LOD(.12f,blisko.GetComponentsInChildren<Renderer>(true)),new LOD(.009f,daleko.GetComponentsInChildren<Renderer>(true))});
        grupa.RecalculateBounds();
        var bb=ObwiedniaSiatki(t,blisko.GetComponentsInChildren<Renderer>(true));
        if(Mathf.Abs(bb.min.y/K)>.012f || Mathf.Abs(bb.size.z/K-(id=="S9"?4.669f:8.358f))>.025f)
            throw new InvalidOperationException("SALON | Pozycja "+id);
        var box=t.gameObject.AddComponent<BoxCollider>();
        box.center=bb.center;box.size=bb.size;
        var atrybut=t.gameObject.AddComponent<BraxPrestigePokaz>();
        atrybut.imperial=id=="Imperial";atrybut.model=blisko;atrybut.skala=K;atrybut.szczegoly=grupa;
        atrybut.animacja=Prest<TextAsset>(id+".bytes");
        atrybut.film=Prestige+"TV/"+(atrybut.imperial?"Imperial":"S9_V3")+".mp4";
        atrybut.Wczytaj();
        AudioSource Tor()
        {
            var a=t.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=1;a.minDistance=2.5f*K;a.maxDistance=27f*K;
            a.rolloffMode=AudioRolloffMode.Linear;a.volume=.65f;a.dopplerLevel=0;
            return a;
        }
        atrybut.dzwiek=Tor();
        if(!atrybut.imperial)
        {
            atrybut.punkt=new Vector3(S9X,FFL1,S9Z+3.55f)*K;
            atrybut.start=Prest<AudioClip>("Audio/S9_V12.wav");
            t.gameObject.AddComponent<BraxAukcjaS9>();
            return t;
        }
        // Oś każdej piasty wyznacza siatka właściwego koła oryginalnego GLB.
        atrybut.piasty=new Transform[4];atrybut.promienie=new float[4];
        var wezly=blisko.GetComponentsInChildren<Transform>(true);
        int indeks=0;
        foreach(string nazwa in new[]{"Wheel_FL","Wheel_FR","Wheel_RL","Wheel_RR"})
        {
            var kolo=wezly.Single(w=>w.name==nazwa);
            var obrys=ObwiedniaSiatki(t,kolo.GetComponentsInChildren<Renderer>(true));
            var piasta=new GameObject("Imperial | piasta "+nazwa).transform;
            piasta.SetParent(t,false);
            piasta.localPosition=obrys.center;
            piasta.SetParent(blisko,true);
            kolo.SetParent(piasta,true);
            atrybut.piasty[indeks]=piasta;
            atrybut.promienie[indeks++]=obrys.extents.y/K;
        }
        atrybut.punkt=t.TransformPoint(new Vector3(2.35f,0,-.62f)*K);
        atrybut.start=Prest<AudioClip>("V12_Komfort/01_Zewnatrz/Rozruch.wav");
        atrybut.petla=Prest<AudioClip>("V12_Komfort/02_Salon/Petla_0630.wav");
        atrybut.mechanizm=Tor();
        atrybut.otworz=Prest<AudioClip>("Drzwi_Otworz.wav");
        atrybut.zamknij=Prest<AudioClip>("Drzwi_Zamknij.wav");
        atrybut.przegrodaDol=Prest<AudioClip>("Przegroda_Dol.wav");
        atrybut.przegrodaGora=Prest<AudioClip>("Przegroda_Gora.wav");
        atrybut.muzyka=blisko.gameObject.AddComponent<ImperialVipAudio>();atrybut.muzyka.directTaps=false;
        atrybut.telefon=blisko.gameObject.AddComponent<ImperialVipPhone>();atrybut.telefon.directTaps=false;
        atrybut.kierowca=BraxClaudeOsiedle.SzoferImperial(t);
        atrybut.miejsca=new Transform[4];int i=0;
        foreach(float z in new[]{.76f,-2.03f})
        foreach(float x in new[]{-.36f,.36f})
        {
            var s=new GameObject("Imperial | VIP "+(i+1)).transform;
            s.SetParent(t,false);s.localPosition=new Vector3(x,.596f,z)*K;s.localRotation=Quaternion.Euler(0,z>0?180f:0,0);
            var seat=s.gameObject.AddComponent<BraxSeat>();seat.label="IMPERIAL VIP";seat.surfaceY=s.position.y;
            seat.enabled=false;
            atrybut.miejsca[i++]=s;
        }
        return t;
    }
    static void WystawaPrestige(Transform g,BraxChampionsMeshBatch b)
    {
        var gold=BraxChampionsFoundation.ZlotoPolerowane("salon_prestige_zloto");
        var stage=new GameObject("EDITION ONE | S9 01/01 | tylko na licytację").transform;
        stage.SetParent(g,false);stage.position=new Vector3(S9X,FFL1,S9Z)*K;
        var basePoint=new Vector3(S9X,FFL1,S9Z);
        b.Cylinder(marmurCzarny,basePoint,3.08f,.115f,96);
        b.Cylinder(gold,basePoint+Vector3.up*.115f,3.045f,.026f,96);
        b.Cylinder(ledBialy,basePoint+Vector3.up*.141f,3f,.014f,96);
        var disc=new BraxChampionsMeshBatch();
        disc.Cylinder(blatCzarny,Vector3.up*.155f,2.96f,.08f,96);
        disc.Cylinder(gold,Vector3.up*.235f,2.925f,.008f,96);
        disc.Cylinder(marmurCzarny,Vector3.up*.243f,2.89f,.017f,96);
        disc.Build(stage,"S9 | tarcza Edition One",Folder,true,K);
        foreach(var node in stage.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
        var spin=stage.gameObject.AddComponent<BraxChampionsObrot>();spin.stopniNaSekunde=7.5f;spin.zasieg=140;
        var rb=stage.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
        PostawPrestige(stage,"S9",basePoint+Vector3.up*.26f,0);
        // Dziesięć skrzyżowanych podstaw pod całą tarczą, bez szczeliny między rantem i środkiem.
        for(int n=0;n<10;n++)
            W.Kolizja((basePoint+Vector3.up*.13f)*K,new Vector3(4.285f,.26f,4.285f)*K,Quaternion.Euler(0,n*9,0));
        b.RoundedBox(blatCzarny,basePoint+new Vector3(0,.43f,3.14f),new Vector3(2.55f,.86f,.13f),.04f,3);
        W.Kolizja((basePoint+new Vector3(0,.43f,3.14f))*K,new Vector3(2.55f,.86f,.13f)*K,Quaternion.identity);
        BraxChampionsLetters3D.Text(b,gold,czern,"S9  EDITION ONE",basePoint+new Vector3(0,.6f,3.22f),0,.19f,.012f,.1f,2.34f);
        BraxChampionsLetters3D.Text(b,ledBialy,czern,"01/01   LICYTACJA",basePoint+new Vector3(0,.27f,3.22f),0,.118f,.008f,.1f,2.3f);
        foreach(float x in new[]{BraxImperialTrasa.Wyjazd,BraxImperialTrasa.Powrot})
        {
            const float r=BraxImperialTrasa.PolSzerokosciWjazdu;
            BraxChampionsDriveMouth.Build(g,new BraxChampionsDriveMouth.Spec
            {
                id=x==BraxImperialTrasa.Wyjazd?"IMPERIAL_OUT":"IMPERIAL_IN",
                alongX=true,edge=RoadZEdge,dir=-1f,u0=x-r,u1=x+r,R=3f,depth=7f,
                topEnd=FFL0,unit=K,assetDir=Folder
            },asfalt,chodnik,kraweznik);
        }
        var imperial=PostawPrestige(g,"Imperial",new Vector3(ImperialX,FFL0+.003f,ImperialZ),-90);
        // Prawy monitor lady recepcyjnej. Drugi punkt zachowuje powitanie salonu.
        imperial.GetComponent<BraxPrestigePokaz>().recepcja=new Vector3(TurnX+1.2f,FFL0,AZ0+2.9f)*K;
        // Pełny obrys otwartych skrzydeł po stronie VIP, także gdy gracz idzie w trakcie animacji.
        var oslona=imperial.gameObject.AddComponent<BoxCollider>();
        imperial.GetComponent<BraxPrestigePokaz>().oslona=oslona;
        oslona.center=new Vector3(.77f,.73f,0)*K;
        oslona.size=new Vector3(1.54f,1.46f,8.358f)*K;
        var center=new Vector3(ImperialX,FFL0,ImperialZ);
        b.RoundedBox(blatCzarny,center+Vector3.down*.009f,new Vector3(10.2f,.024f,4.25f),.2f,5);
        // Aksamitne liny z przerwą po stronie drzwi VIP. Wejście główne pozostaje po wschodniej stronie.
        var posts=new[]{new Vector2(-.85f,2.55f),new Vector2(-3.15f,2.55f),new Vector2(-5.25f,2.55f),
            new Vector2(-5.25f,-2.55f),new Vector2(-2.625f,-2.55f),new Vector2(0,-2.55f),
            new Vector2(2.625f,-2.55f),new Vector2(5.25f,-2.55f),new Vector2(5.25f,2.55f),
            new Vector2(3.6f,2.55f),new Vector2(2.05f,2.55f)};
        var last=Vector3.zero;
        foreach(var xy in posts)
        {
            var p=center+new Vector3(xy.x,0,xy.y);
            b.Cylinder(gold,p,.155f,.046f,20);
            b.Cylinder(gold,p,.033f,.98f,16);
            b.Cylinder(gold,p+Vector3.up*.94f,.06f,.075f,16);
            W.Kolizja((p+Vector3.up*.50f)*K,new Vector3(.14f,1,.14f)*K,Quaternion.identity);
            if(last!=Vector3.zero && Mathf.Abs(last.z-p.z)<.1f) // wolne oba końce podjazdu
            {
                b.Tube(czerwien,last+Vector3.up*.9f,p+Vector3.up*.9f,.032f,10,14,.24f);
                W.Kolizja(((last+p)*.5f+Vector3.up*.69f)*K,new Vector3(.06f,.47f,(p-last).magnitude)*K,Quaternion.LookRotation(p-last));
            }
            last=p;
        }
    }
}
