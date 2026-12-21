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
        if(motion!=null && number!="R03")p.meldunek=Clip(model,"Radio_Meldunek");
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
    static BraxAkcjaWodna AkcjaWodna(Transform city,Transform wieza,BraxPromenadaRatownicy patrol)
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
        return a1;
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
        station.radio=Clip("Ratownik","Wieza_Radio");
        station.glos=r.speech.glos;
        r.tower=station;
        station.Montuj();
        var r02=Person(city,"R02","Ratowniczka",new Vector3(335.4f,.18f,-99.14f),"Baza_Dyzur");
        BraxAkcjaWodna akcja=null;
        BraxPromenadaRatownicy r04=null;
        for(int j=0;j<2;j++)
        {
            float side=j==0?-1:1;
            Vector3 Point(float dist,float offset=0f)
            {
                float x=BraxChampionsBeachFurnishings.TowerX+side*dist;
                float z=BraxChampionsBeachFurnishings.Shore(x)+10.5f+offset;
                return new Vector3(x,BraxChampionsBeachFurnishings.SandY(x,z),z);
            }
            var id=j==0?"R03":"R04";
            var patrol=Person(city,id,id,Point(6),"Patrol_Marsz");
            patrol.route=new[]{Point(6)*K,Point(20)*K,Point(20,1.6f)*K,Point(6,1.6f)*K};
            patrol.UstawPatrol();
            if(j==0)akcja=AkcjaWodna(city,wieza,patrol);
            else r04=patrol;
        }
        var r05=Person(city,"R05","R05",new Vector3(326.55f,.18f,-104.37f),"Baza_Dyzur");
        var r06=Person(city,"R06","R06",new Vector3(341.86f,.18f,-104.16f),"Baza_Dyzur");
        var radio=akcja.gameObject.AddComponent<BraxRadioRatownikow>();
        radio.akcja=akcja;
        akcja.radio=radio;
        radio.wieza=r;
        radio.baza=r02;
        radio.patrol=r04;
        radio.zespolA=r05;
        radio.zespolB=r06;
        radio.alarm=Load<AudioClip>("Ratownictwo/Mowa/Ratownik_2.wav");
        radio.ustaAlarm=Load<TextAsset>("Ratownictwo/Mowa/Ratownik_2.json");
        radio.przyjecie=Load<AudioClip>("Ratownictwo/Mowa/Ratowniczka_2.wav");
        radio.ustaPrzyjecie=Load<TextAsset>("Ratownictwo/Mowa/Ratowniczka_2.json");
        radio.odsluch=akcja.gameObject.AddComponent<AudioSource>();
        radio.odsluch.playOnAwake=false;
        radio.odsluch.spatialBlend=0;
        Debug.Log("MM_RATOWNICTWO V3 R01–R06 stanowiska=6 drzwi=6");
    }

    // Także po wznowieniu. Starszy zapis może mieć bazę i wieżę bez połączeń VHF.
    public static void SprawdzRatownikow(UnityEngine.SceneManagement.Scene scena)
    {
        var roots=scena.GetRootGameObjects();
        var ludzie=roots.SelectMany(o=>o.GetComponentsInChildren<BraxPromenadaRatownicy>(true))
            .Where(p=>p.actor).ToArray();
        var kanal=roots.SelectMany(o=>o.GetComponentsInChildren<BraxRadioRatownikow>(true)).SingleOrDefault();
        if(ludzie.Length!=6 || !kanal || !kanal.odsluch || !kanal.alarm || !kanal.ustaAlarm ||
           !kanal.przyjecie || !kanal.ustaPrzyjecie || !kanal.akcja || kanal.akcja.radio!=kanal)
            throw new InvalidOperationException("Ratownictwo – wymagany aktualny zapis z sześcioma osobami i radiem.");
        var a=kanal.akcja;
        var lista=new[]{kanal.wieza,kanal.baza,a.patrol,kanal.patrol,kanal.zespolA,kanal.zespolB};
        if(lista.Distinct().Count()!=6 || !a.patrol || !a.para || a.para.ratownik!=a.patrol.actor ||
           !a.alarm || !a.znaczniki || !a.pomocy)
            throw new InvalidOperationException("Ratownictwo – sprawdź przypisania zespołu i akcji R03.");
        for(int i=0;i<lista.Length;i++)
        {
            var p=lista[i];
            string kod="R0"+(i+1);
            if(!p || !ludzie.Contains(p) || !p.name.EndsWith("| "+kod,StringComparison.Ordinal) ||
               p.actor.parent!=p.transform || !p.enabled || !p.actor.gameObject.activeSelf)
                throw new InvalidOperationException("Ratownictwo – brak stanowiska "+kod);
            var glos=i==2?a.glos:p.speech;
            if(!glos || !glos.glos || !glos.kwestia || !glos.znaczniki || glos.transform!=p.actor ||
               (i!=0 && !p.clip) || (i!=0 && i!=2 && !p.meldunek))
                throw new InvalidOperationException("Ratownictwo – brak głosu, ust lub ruchu "+kod);
            if(i==2 || i==3)
            {
                if(p.route==null || p.route.Length!=4 || (p.route[0]-p.transform.position).sqrMagnitude>.0001f ||
                   Vector3.Dot(p.actor.forward,Vector3.ProjectOnPlane(p.route[1]-p.route[0],Vector3.up).normalized)<.999f)
                    throw new InvalidOperationException("Ratownictwo – marsz tyłem lub błędny start "+kod);
            }
            else if((p.route!=null && p.route.Length!=0) || Vector3.Dot(p.actor.forward,Vector3.back)<.99f)
                throw new InvalidOperationException("Ratownictwo – sprawdź kierunek dyżuru "+kod);
        }
        var s=kanal.wieza.tower;
        if(!s || !s.fotel || !s.wieza || s.wieza!=a.wieza || s.osoba!=kanal.wieza.actor ||
           !s.obserwacja || !s.radio || s.glos!=kanal.wieza.speech.glos ||
           Vector3.Distance(s.osoba.position,s.fotel.position+s.wieza.TransformVector(Vector3.up*(.244f*11f/2.4f)))>.025f*K)
            throw new InvalidOperationException("Ratownictwo – sprawdź fotel i obserwatora wieży.");
        var biuro=roots.SelectMany(o=>o.GetComponentsInChildren<BraxPromenadaRatownicy>(true))
            .Single(p=>p.leaves!=null && p.leaves.Length==6);
        if(Vector3.Distance(biuro.transform.InverseTransformPoint(kanal.baza.actor.position),
            new Vector3(-.1f,.18f,-.14f))>.02f)
            throw new InvalidOperationException("Ratownictwo – R02 poza dyżurką.");
    }
}
