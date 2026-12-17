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
        var voice=p.actor.gameObject.AddComponent<BraxMowa>();
        voice.glos=p.actor.gameObject.AddComponent<AudioSource>();
        voice.glos.spatialBlend=1f;voice.glos.playOnAwake=false;
        voice.glos.minDistance=1.5f*K;voice.glos.maxDistance=16f*K;
        voice.kwestia=Load<AudioClip>("Ratownictwo/Mowa/"+model+".wav");
        voice.znaczniki=Load<TextAsset>("Ratownictwo/Mowa/"+model+".json");
        p.speech=voice;
        return p;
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
        }
        Person(city,"R05","R05",new Vector3(326.55f,.18f,-104.37f),"Baza_Dyzur");
        Person(city,"R06","R06",new Vector3(341.86f,.18f,-104.16f),"Baza_Dyzur");
        Debug.Log("MM_RATOWNICTWO V3 R01–R06 stanowiska=6 drzwi=6");
    }
}
