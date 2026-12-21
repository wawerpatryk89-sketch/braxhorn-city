using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Braxhorn.Plaza;

public static partial class BraxPromenadaMontaz
{
    [Serializable] sealed class PlazaSite
    {
        public string id=null,model=null;
        public float x=0,y=0,z=0,yaw=0;
    }
    [Serializable] sealed class PlanPlazy { public PlazaSite[] instances=null,route=null; }
    // Obie siatki korzystają z tych samych osi. Tylko pełny model steruje ruchem i obsługą.
    static void PoziomPlazy(Transform model, string nazwa, TextAsset dane)
    {
        var blisko=model.GetComponentsInChildren<Renderer>(true);
        var wezly=model.GetComponentsInChildren<Transform>(true);
        Transform lod=null;
        Transform[] ruchome=Array.Empty<Transform>();
        LODGroup grupa=null;
        try
        {
            lod=Model(model,"PlazaV3/LOD1/"+nazwa+"_LOD1");
            // Model() ustawia obrót importu, który lod już dziedziczy z modelu podstawowego.
            lod.localRotation=Quaternion.identity;
            var daleko=lod.GetComponentsInChildren<Renderer>(true);
            var kopie=lod.GetComponentsInChildren<Transform>(true);
            var ruchy=JsonUtility.FromJson<BraxPlaza.Layout>(dane.text).motions;
            if(blisko.Length==0 || daleko.Length==0)
                throw new InvalidOperationException("Brak siatek");
            var osie=ruchy.Select(r=>(
                cel:wezly.Single(t=>t.name==r.name),
                czesc:kopie.Single(t=>t.name==r.name))).ToArray();
            foreach(var para in osie)
            {
                var a=para.cel.localToWorldMatrix;
                var b=para.czesc.localToWorldMatrix;
                for(int i=0;i<16;i++)
                    if(Mathf.Abs(a[i]-b[i])>.001f)
                        throw new InvalidOperationException("Niezgodna oś "+para.cel.name);
            }
            ruchome=osie.Select(para=>para.czesc).ToArray();
            // Luca nie należy do grupy. Kolizje, punkty interakcji i kontroler są wspólne.
            foreach(var para in osie)
            {
                var czesc=para.czesc;
                czesc.name="LOD1 | "+czesc.name;
                czesc.SetParent(para.cel,false);
                czesc.localPosition=Vector3.zero;
                czesc.localRotation=Quaternion.identity;
                czesc.localScale=Vector3.one;
            }
            grupa=model.gameObject.AddComponent<LODGroup>();
            grupa.SetLODs(new[]{new LOD(.08f,blisko),new LOD(0f,daleko)});
            grupa.RecalculateBounds();
        }
        catch(Exception ex)
        {
            if(grupa)UnityEngine.Object.DestroyImmediate(grupa);
            foreach(var czesc in ruchome)
                if(czesc && !czesc.IsChildOf(lod))UnityEngine.Object.DestroyImmediate(czesc.gameObject);
            if(lod)UnityEngine.Object.DestroyImmediate(lod.gameObject);
            Debug.LogWarning("Plaża V3 | pozostaje pełny model "+nazwa+" | "+ex);
        }
    }

    public static void PlazaV3(Transform city)
    {
        var data=JsonUtility.FromJson<PlanPlazy>(Load<TextAsset>("PlazaV3/Rozstawienie/Miasto.json").text);
        if(data.instances.Length!=17 || data.instances.Select(p=>p.id).Distinct().Count()!=17 || data.route.Length!=26)
            throw new InvalidOperationException("Niepełna plaża V3");
        var route=new GameObject("PLAŻA | trasa Luki").transform;
        route.SetParent(city,false);
        foreach(var p in data.instances)
        {
            var t=Site(city,"PLAŻA V3 | "+p.id,new Vector3(p.x,p.y,p.z));
            t.rotation=Quaternion.Euler(0,p.yaw,0);
            var model=Model(t,"PlazaV3/Modele/"+p.model);
            var unit=t.gameObject.AddComponent<BraxPlaza>();
            unit.layout=Load<TextAsset>("PlazaV3/Dane/"+p.model+".json");
            unit.instanceId=p.id;
            PoziomPlazy(model,p.model,unit.layout);
            var bridge=t.gameObject.AddComponent<BraxPlazaGracz>();
            if(p.model=="Sunset")
            {
                BraxZalogaMM127.Podlacz(t,"Leon");
                var dj=t.gameObject.AddComponent<AudioSource>();
                dj.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsPuls.MuzykaPlik);
                if(!dj.clip)throw new InvalidOperationException("Sunset – brak muzyki miejskiej.");
                dj.playOnAwake=false;dj.loop=true;dj.priority=36;dj.dopplerLevel=0;
                dj.spatialBlend=1;dj.minDistance=7*K;dj.maxDistance=60*K;
                dj.rolloffMode=AudioRolloffMode.Linear;dj.volume=.65f;unit.music=dj;
                unit.dziennySet=true;unit.startMusic=false;
            }
            if(p.model!="Wozek")continue;
            unit.route=data.route.Select((pt,i)=>{
                var next=new GameObject("Luca "+i).transform;
                next.SetParent(route,false);next.position=new Vector3(pt.x,p.y,pt.z)*K;
                return next;
            }).ToArray();
            unit.vendor=new GameObject("Luca").transform;
            unit.vendor.SetParent(t,false);
            var person=Model(unit.vendor,"PlazaV3/Modele/Sprzedawca");
            unit.vendorHead=person.GetComponentsInChildren<Transform>(true).Single(q=>q.name.EndsWith(":Head")||q.name=="Head");
            foreach(var anim in person.GetComponentsInChildren<Animator>(true))anim.enabled=false;
            foreach(var anim in person.GetComponentsInChildren<Animation>(true))anim.enabled=false;
            bridge.luca=person.gameObject;
            var clips=AssetDatabase.LoadAllAssetsAtPath(Root+"PlazaV3/Modele/Sprzedawca.glb").OfType<AnimationClip>().ToArray();
            bridge.clips=BraxPlazaGracz.Poses.Select(n=>clips.Single(c=>c.name==n || c.name.EndsWith("/"+n,StringComparison.Ordinal))).ToArray();
            var speech=unit.vendor.gameObject.AddComponent<BraxSprzedawcaGlos>();
            speech.postac=person;
            speech.glos=unit.vendor.gameObject.AddComponent<AudioSource>();
            speech.glos.playOnAwake=false;speech.glos.spatialBlend=1;
            string[] lines={"Wolanie_01","Wolanie_02","Wolanie_03","Wolanie_04","Wolanie_05","Powitanie","Podanie"};
            for(int i=0;i<lines.Length;i++)
            {
                string source="PlazaV3/Audio/Sprzedawca/"+lines[i];
                speech.nagrania[i]=Load<AudioClip>(source+".wav");speech.czasy[i]=Load<TextAsset>(source+".json");
            }
        }
        Debug.Log("MM_PLAZA V3 VIP 26 miejsc, hamaki 2, Widok 1, Sunset 1, Luca V3 1");
    }

    public static void SprawdzGlosLuki(UnityEngine.SceneManagement.Scene scene)
    {
        var sunset=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BraxPlaza>(true))
            .Single(p=>p.instanceId=="Sunset622");
        var dj=sunset.music;
        if(!sunset.enabled || !sunset.dziennySet || !dj || !dj.enabled || dj.mute || !dj.clip ||
           dj.clip.samples<=0 || dj.clip.frequency<=0 || dj.volume<=0 || !dj.loop ||
           dj.maxDistance<59f*K || AssetDatabase.GetAssetPath(dj.clip)!=BraxChampionsPuls.MuzykaPlik ||
           !sunset.GetComponentsInChildren<BraxRozmowaMM127>(true).Any(a=>a.imie=="Leon"))
            throw new InvalidOperationException("Sunset – sprawdź Leona i dzienny zestaw muzyczny PULS.");
        var mowa=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BraxSprzedawcaGlos>(true)).Single();
        if(!mowa.enabled || !mowa.glos || !mowa.glos.enabled || mowa.glos.mute || !mowa.postac ||
            mowa.nagrania.Length!=7 || mowa.czasy.Length!=7 || !mowa.Odswiez())
            throw new InvalidOperationException("Luca – niekompletna ścieżka głosu lub synchronizacja ust.");
        if(mowa.nagrania.Any(a=>!a || a.samples<=0 || a.frequency<=0))
            throw new InvalidOperationException("Luca – brak próbek dźwięku.");
    }
}
