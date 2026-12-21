using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Braxhorn.Paliwa;

public static class BraxChampionsStacjaPaliw
{
    static float K => BraxClaudeOsiedle.K;
    const string Out="Assets/PlayableGenerated/Mistrzowie";
    const string Folder=Out+"/Meshes/StacjaPaliw";
    const string Models="Assets/Braxhorn/StacjaV5/";
    public const string Nazwa="MIASTO MISTRZÓW | STACJA PALIW";
    public const string NazwaWjazdow="MIASTO MISTRZÓW | ZJAZDY NA STACJĘ PALIW";
    public const float SrodekX = 275f, KrawedzZ330 = 340f, ChodnikZ = 347f;
    public static readonly Vector3 Poczatek=new Vector3(330.97222f,.12211f,449.17221f);
    public static int Zbudowane;

    public static void DodajPunkty(UnityEngine.SceneManagement.Scene scene,List<BraxCityPoint> points)
    {
        var stacja=scene.GetRootGameObjects().SingleOrDefault(g=>g.activeInHierarchy && g.GetComponent<BraxhornStation>());
        if(!stacja)return;
        void Dodaj(string nazwa,string id,string label)
        {
            var cel=stacja.GetComponent<BraxhornStation>().Punkt(nazwa);
            if(cel && !points.Exists(p=>p.id==id))
                points.Add(new BraxCityPoint {id=id,label=label,position=cel.position});
        }
        Dodaj("Podroz • stacja","stacja_paliw","Stacja paliw (Z330)");
        Dodaj("Podroz • myjnia","myjnia","Myjnia (przy stacji paliw)");
    }

    static GameObject Model(Transform site,string name,out AnimationClip clip)
    {
        var path=Models+name+".glb";
        var model=BraxNabrzezeMM127.Model(path,site);
        foreach(var a in model.GetComponentsInChildren<Animation>(true)){a.playAutomatically=false;a.enabled=false;}
        foreach(var a in model.GetComponentsInChildren<Animator>(true)) a.enabled=false;
        foreach(var t in model.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .SingleOrDefault(c=>c.length>0 && !c.name.StartsWith("__preview__",StringComparison.Ordinal));
        return model.gameObject;
    }

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane=0;
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var wjazdy=new GameObject(NazwaWjazdow+" | ulica Z330").transform;
        wjazdy.SetParent(parent,false);
        var asfalt=AssetDatabase.LoadAssetAtPath<Material>(Out+"/Materials/asphalt.mat");
        if (!asfalt) asfalt=BraxChampionsFoundation.SourceMaterial("stacja_wjazd_asfalt","clean_asphalt",2.1f,Color.white);
        var chodnik=AssetDatabase.LoadAssetAtPath<Material>(Out+"/Materials/paving.mat");
        if (!chodnik) chodnik=BraxChampionsFoundation.SourceMaterial("stacja_wjazd_chodnik","concrete_pavement_02",1.8f,Color.white);
        var kraweznik=BraxChampionsPromenadeFurniture.Kerb;
        if (!kraweznik) kraweznik=BraxChampionsFoundation.SourceMaterial("stacja_wjazd_granit","granite_tile_03",1.6f,new Color(.80f,.82f,.86f));
        foreach(var (co,x) in new[]{("Wjazd",39.25f),("Wyjazd",5.25f)})
        {
            float c=(Poczatek.x+x)/K,pol=3.25f/K+.25f;
            BraxChampionsDriveMouth.Build(wjazdy,new BraxChampionsDriveMouth.Spec
            {
                id="STACJA PALIW "+co.ToLowerInvariant()+" (Z330 north sidewalk)",alongX=true,edge=KrawedzZ330,dir=1f,
                u0=c-pol,u1=c+pol,R=3f,depth=ChodnikZ-KrawedzZ330,topEnd=Poczatek.y/K,unit=K,assetDir=Folder
            },asfalt,chodnik,kraweznik);
        }
        var g=new GameObject(Nazwa+" Z MYJNIĄ | Z330 V5");
        g.transform.position=Poczatek;
        if(parent)g.transform.SetParent(parent,true);
        var model=Model(g.transform,"Stacja",out _);
        var st=g.AddComponent<BraxhornStation>();
        st.budynek=model.transform;
        st.sklep=Model(g.transform,"Sklep",out st.zmiany);
        st.pompa=Model(g.transform,"Tankowanie",out st.obsluga);
        st.glosy=new[]{BraxBiuraMM127.Audio(Models+"Zmiana1.wav"),BraxBiuraMM127.Audio(Models+"Zmiana2.wav")};
        st.Przygotuj();
        var kasa=st.Punkt("Kasa_Obsluga");
        st.glos=kasa.gameObject.AddComponent<AudioSource>();
        st.glos.playOnAwake=false;st.glos.priority=32;
        foreach(string n in new[]{"Fotel_0","Fotel_1","Fotel_2"})
        {
            var t=st.Punkt(n);
            var seat=t.gameObject.AddComponent<BraxSeat>();seat.label="STACJA";seat.surfaceY=t.position.y;
        }
        Sprawdz(g);
        Zbudowane=1;
        return g.transform;
    }

    public static void Sprawdz(GameObject g)
    {
        var st=g.GetComponent<BraxhornStation>();
        if(!st || !st.budynek || !st.sklep || !st.pompa || !st.glos || !st.zmiany || st.zmiany.length<35.8f ||
            !st.obsluga || st.obsluga.length<17.8f || st.glosy.Length!=2 || st.glosy.Any(c=>!c || c.length<17.9f) ||
            st.budynek.GetComponentsInChildren<BoxCollider>(true).Count(c=>c.enabled && c.name.StartsWith("COL_"))!=98 ||
            g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(s=>s.sharedMesh && s.sharedMesh.blendShapeCount>=14)<3 ||
            !st.Komplet() || Vector3.Distance(st.Punkt("Wjazd").position,Poczatek+Vector3.right*39.25f)>.03f ||
            Vector3.Distance(st.Punkt("Wyjazd").position,Poczatek+Vector3.right*5.25f)>.03f)
            throw new InvalidOperationException("Z330 V5 – sprawdź wjazdy, 98 brył, obsadę i punkty obsługi");
    }
}
