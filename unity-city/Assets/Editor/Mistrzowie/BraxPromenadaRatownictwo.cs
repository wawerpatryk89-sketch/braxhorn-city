using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Braxhorn.Ratownictwo;

public static partial class BraxPromenadaMontaz
{
    static AnimationClip Clip(string model,string key)
    {
        return AssetDatabase.LoadAllAssetsAtPath(Root+"Ratownictwo/"+model+".glb")
            .OfType<AnimationClip>().Single(c=>c.name==key || c.name.EndsWith("/"+key,StringComparison.Ordinal));
    }
    static BraxPromenadaRatownicy Person(Transform city,string number,string model,Vector3 position,string motion)
    {
        var parent=Site(city,"RATOWNICTWO | "+number,position);
        var p=parent.gameObject.AddComponent<BraxPromenadaRatownicy>();
        p.actor=Model(parent,"Ratownictwo/"+model);
        if(motion!=null)p.clip=Clip(model,motion);
        p.speech=GlosRatownika(p.actor,model);
        return p;
    }
    static BraxMowa GlosRatownika(Transform actor,string model)
    {
        var voice=actor.gameObject.AddComponent<BraxMowa>();
        voice.glos=actor.gameObject.AddComponent<AudioSource>();
        voice.glos.spatialBlend=1f;voice.glos.playOnAwake=false;
        voice.glos.minDistance=1.5f*K;voice.glos.maxDistance=16f*K;
        voice.kwestia=Load<AudioClip>("Ratownictwo/Mowa/"+model+".wav");
        voice.znaczniki=Load<TextAsset>("Ratownictwo/Mowa/"+model+".json");
        return voice;
    }
    static void AkcjaWodna(Transform city,Transform wieza,BraxPromenadaRatownicy patrol)
    {
        // Wolny pas ratunkowy pomiędzy leżakami. Zakończ pełny cykl holu 2 m przed linią brzegu.
        const int cykle=12;
        const float predkosc=.74f;
        float x=BraxChampionsBeachFurnishings.TowerX-13f;
        float z=BraxChampionsBeachFurnishings.Shore(x);
        var start=new Vector3(x,BraxChampionsHorizon.SeaLevel,z-2f-cykle*2f*predkosc);
        var root=Site(city,"PROMENADA | RATOWNICTWO | AKCJA WODNA",start);
        var para=root.gameObject.AddComponent<BraxParaWoda>();
        para.liczbaCykli=cykle;
        para.predkoscPowrotu=predkosc;
        para.ratownik=patrol.actor;
        para.plazowicz=Model(root,"Ratownictwo/Plazowicz");
        para.pas=Model(root,"Ratownictwo/Pas");
        para.plazowicz.gameObject.SetActive(false);
        para.pas.gameObject.SetActive(false);
        foreach(var a in root.GetComponentsInChildren<Animator>(true))a.enabled=false;
        foreach(var a in root.GetComponentsInChildren<Animation>(true))a.enabled=false;
        para.przejecie=Clip("R03","Woda_Przejecie");
        para.holGrzbiet=Clip("R03","Woda_Hol_Grzbiet");
        para.przyjeciePasa=Clip("Plazowicz","Przyjecie_Pasa");
        para.naPlecach=Clip("Plazowicz","Hol_Na_Plecach");
        var a1=root.gameObject.AddComponent<BraxAkcjaWodna>();
        a1.para=para;
        a1.patrol=patrol;
        a1.wieza=wieza;
        a1.brzeg=new Vector3(x,BraxChampionsBeachFurnishings.SandY(x,z+6.4f),z+6.4f)-start;
        a1.bieg=Clip("R03","Bieg_Z_Boja");
        a1.wejscie=Clip("R03","Woda_Wejscie");
        a1.plywanie=Clip("R03","Woda_Plywanie");
        a1.doplyniecie=Clip("R03","Woda_Doplyniecie");
        a1.wyjscie=Clip("R03","Woda_Wyjscie");
        a1.wyciaganie=Clip("R03","Brzeg_Wyciaganie");
        a1.kleknij=Clip("R03","Brzeg_Kleknij");
        a1.ocena=Clip("R03","Brzeg_Ocena");
        a1.powstan=Clip("R03","Brzeg_Powstan");
        a1.wezwanie=Clip("Plazowicz","Wezwanie_Pomocy");
        a1.oczekiwanie=Clip("Plazowicz","Oczekiwanie");
        a1.lezenie=Clip("Plazowicz","Lezenie");
        a1.pomocy=GlosRatownika(para.plazowicz,"Plazowicz");
        a1.pomocy.glos.maxDistance=50f*K;
        a1.alarm=Load<AudioClip>("Ratownictwo/Mowa/R03_2.wav");
        a1.znaczniki=Load<TextAsset>("Ratownictwo/Mowa/R03_2.json");
        a1.glos=patrol.speech;
        patrol.speech=null; // R03 mówi do poszkodowanego dopiero przy przekazaniu pasa.
        Debug.Log("MM_RATOWNICTWO R03 aktywny pas i hol do brzegu");
    }
    public static void Ratownictwo(Transform city,Transform wieza)
    {
        if(!wieza)throw new InvalidOperationException("Brak oryginalnej wieży R01.");
        var dyzur=Site(city,"PROMENADA | Z2 | RATOWNICTWO WODNE",new Vector3(335.5f,0,-99));
        var model=Model(dyzur,"Ratownictwo/Baza");
        var setup=JsonUtility.FromJson<Data>(Load<TextAsset>("Ratownictwo/Stanowiska.json").text);
        if(setup.boxes.Length!=103 || setup.doors.Length!=6)throw new InvalidOperationException("Niepełna baza V3.");
        foreach(var box in setup.boxes)Block(dyzur,box.name,V(box.center),V(box.size));
        var doors=dyzur.gameObject.AddComponent<BraxPromenadaRatownicy>();
        var nodes=model.GetComponentsInChildren<Transform>(true);
        doors.leaves=setup.doors.Select(q=>{
            var t=nodes.Single(n=>n.name==q.node);
            t.position=dyzur.TransformPoint(V(q.closed));
            var box=Block(dyzur,q.node+" | kolizja",V(q.closed),V(q.box));
            box.transform.SetParent(t,true);
            return new BraxPromenadaRatownicy.Leaf{node=t,closed=V(q.closed),open=V(q.open)};
        }).ToArray();
        var r=Person(city,"R01","Ratownik",wieza.position/K,null);
        var station=r.gameObject.AddComponent<BraxStanowisko>();
        station.wieza=wieza;station.skalaMiasta=K;station.osoba=r.actor;
        station.fotel=Model(r.transform,"Ratownictwo/Fotel_M");
        station.boja=Model(r.transform,"Ratownictwo/Boja_SPA");
        station.obserwacja=Clip("Ratownik","Wieza_Obserwacja");
        r.tower=station;
        Person(city,"R02","Ratowniczka",new Vector3(335.4f,.18f,-99.14f),"Baza_Dyzur");
        for(int j=0;j<2;j++)
        {
            float side=j==0?-1:1;
            Vector3 Point(float dist)
            {
                float x=BraxChampionsBeachFurnishings.TowerX+side*dist;
                float z=BraxChampionsBeachFurnishings.Shore(x)+10.5f;
                return new Vector3(x,BraxChampionsBeachFurnishings.SandY(x,z),z);
            }
            var id=j==0?"R03":"R04";
            var patrol=Person(city,id,id,Point(6),"Patrol_Marsz");
            patrol.route=new[]{Point(6)*K,Point(20)*K,Point(20)*K+Vector3.forward*(1.6f*K),Point(6)*K+Vector3.forward*(1.6f*K)};
            if(j==0)BraxChampionsFoundation.Optional("Ratownictwo R03 • akcja wodna",()=>AkcjaWodna(city,wieza,patrol));
        }
        Person(city,"R05","R05",new Vector3(326.55f,.18f,-104.37f),"Baza_Dyzur");
        Person(city,"R06","R06",new Vector3(341.86f,.18f,-104.16f),"Baza_Dyzur");
        Debug.Log("MM_RATOWNICTWO V3 R01–R06 stanowiska=6 drzwi=6");
    }
}
