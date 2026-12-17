using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW - the owner's new yachts at the marina's fifteen yacht berths (10.12.2026 03:01: "Zobacz, jakie on jachty
// robi, tylko weź poprawiaj tam te tekstury ... I malowanie ... te jachty trzeba też zrobić różnorodne. Duże, żeby były, to
// tamtych powywalasz i wstawiasz te nowe"; 03:20 "te jachty, to tamte ciężkie powypierdalasz, zostawisz tylko, nie wiem,
// parę, pomieszasz ... żeby były różne"; 03:22 "Każdy ma mieć swoją nazwę"; 03:26 "wszędzie mają być tekstury, lakiery
// najlepsze"; 03:44 "w różnych kolorach każdy miał być"). His GPT yachts IMPERIAL 24 and OBSIDIAN 36 (unity-tools/mistrzowie/
// jachty/jachty_02.py: Poly Haven maps, a clear-coat paint, his garbled lettering out, screws and wheel on their nodes; the
// encrypted pack braxhorn-sklep-jachty-02 -> jachty_02), six of each, each in its own hull colour; his first yacht (yacht.glb
// with her code-built decks and salon: BraxChampionsJacht) stays at three berths; mixed along the piers. Every yacht her own
// name (YachtNames, by her berth) on her transom and both her sides by the stern, BRAXHORN as her home port under it, her own
// ensign on a staff at her stern (his flags for the yachts: BraxChampionsFlagi.Bandery), her card (engines, power, speed).
// One walks her decks (her hull, decks, stairs, walls and glass solid), takes her helm on her flybridge (the wheel turns, the
// screws spin). A yacht that fails or whose pack is missing leaves his first yacht at her berth. Not run in Unity when written.
public static partial class BraxChampionsHarbour
{
    public const string PaczkaJachtow="jachty_02";
    // the berths Y01-Y15 in order ("stary": his first yacht)
    public static readonly (string model,string wariant)[] Jachty=
    {
        ("imperial","granat"),("obsidian","czern"),("stary",""),("imperial","szmaragd"),("obsidian","perla"),
        ("imperial","bordo"),("obsidian","grafit"),("stary",""),("imperial","czern"),("obsidian","granat"),
        ("imperial","szafir"),("obsidian","piasek"),("stary",""),("imperial","grafit"),("obsidian","bordo"),
    };
    // each colour: his material (by its name) -> its new colour; his own where empty (the Imperial's midnight navy, the
    // Obsidian's black)
    public static readonly Dictionary<string,Dictionary<string,Color>> KoloryJachtow=new Dictionary<string,Dictionary<string,Color>>
    {
        {"imperial_szmaragd",new Dictionary<string,Color>{{"Hull_Midnight",new Color(.02f,.20f,.13f)}}},
        {"imperial_bordo",new Dictionary<string,Color>{{"Hull_Midnight",new Color(.30f,.02f,.05f)}}},
        {"imperial_czern",new Dictionary<string,Color>{{"Hull_Midnight",new Color(.015f,.015f,.018f)}}},
        {"imperial_szafir",new Dictionary<string,Color>{{"Hull_Midnight",new Color(.03f,.12f,.42f)}}},
        {"imperial_grafit",new Dictionary<string,Color>{{"Hull_Midnight",new Color(.12f,.13f,.14f)}}},
        {"obsidian_perla",new Dictionary<string,Color>{{"Obsidian",new Color(.88f,.89f,.90f)}}},
        {"obsidian_grafit",new Dictionary<string,Color>{{"Obsidian",new Color(.16f,.17f,.18f)}}},
        {"obsidian_granat",new Dictionary<string,Color>{{"Obsidian",new Color(.02f,.05f,.16f)}}},
        {"obsidian_piasek",new Dictionary<string,Color>{{"Obsidian",new Color(.62f,.55f,.42f)}}},
        {"obsidian_bordo",new Dictionary<string,Color>{{"Obsidian",new Color(.28f,.02f,.05f)}}},
    };
    // the yachts' cards: (name, engines, horsepower each, km/h, seconds to it)
    public static readonly Dictionary<string,(string nazwa,int silniki,int km,int kmh,float doMax)> KartyJachtow=
        new Dictionary<string,(string,int,int,int,float)>
    {
        {"imperial",("IMPERIAL 24",2,1200,52,22f)},{"obsidian",("OBSIDIAN 36",2,1900,46,28f)},{"stary",("BRAXHORN 40",2,2600,40,32f)},
    };
    public static int Jachty02,Jachty02Brak,NazwyJachtow02,BanderyJachtow02,Lody02Jachtow;

    public static (string model,string wariant) JachtMiejsca(string id)
    {
        int nr=id!=null&&id.Length>1&&int.TryParse(id.Substring(1),out int n)?n-1:0;
        return Jachty[((nr%Jachty.Length)+Jachty.Length)%Jachty.Length];
    }

    [Serializable] sealed class ZnakJ { public string nazwa; public float[] p,n; public float h,cap; public bool ciemne; }
    [Serializable] sealed class ProfilJ { public float dlugosc,szerokosc,wysokosc,woda,wieniec; public float[] piasta,biodra,rufa; public string[] sruby; public ZnakJ[] znaki; }

    // the parts one stands on or bumps into (his parts are named PART__MATERIAL): the hull, decks, stairs, walls, rails, glass
    static readonly string[] JachtStale={"hull","deck","stair","platform","floor","bulkhead","wall","liner","lining","rail","shell",
        "superstructure","roof","entry","door","window","windshield","glass","club","basin","sheer","pillar","partition","sliding","arch"};

    /// <summary>One of his new yachts at a yacht berth (index: her berth's place, her name). False when his pack is not in this
    /// checkout (his first yacht stays there).</summary>
    static bool PlaceJacht02(Transform parent,BraxChampionsFoundation.Berth bay,string model,string wariant,int index,float pierY)
    {
        var src=BraxMiastoAssety.Model(PaczkaJachtow,model);
        string json=BraxMiastoAssety.Baza+PaczkaJachtow+"/"+model+".json";
        if(!src||!File.Exists(json))
        {
            Jachty02Brak++;
            BraxBuildQuality.Warn("DO POPRAWKI JACHT "+bay.id+": brak jachtu właściciela "+model+" (paczka braxhorn-sklep-jachty-02, install_sklep_modele.py) - na tym miejscu jego pierwszy jacht");
            return false;
        }
        if(!Steel)Materials();
        var prof=JsonUtility.FromJson<ProfilJ>(File.ReadAllText(json));
        string nazwa=YachtNames[index%YachtNames.Length];
        var root=new GameObject(bay.id+" | yacht | "+nazwa+" | "+model+" ("+wariant+") | owner's GPT yacht").transform;
        root.SetParent(parent,false);
        var centre=new Vector3(bay.x*K,WaterLevel*K,bay.z*K);
        root.position=centre;
        var mdl=UnityEngine.Object.Instantiate(src);
        mdl.name=bay.id+" | "+model+" "+wariant;
        mdl.transform.SetParent(root,false);
        mdl.transform.localScale*=K;
        KoloryJachtow.TryGetValue(model+"_"+wariant,out var kolory);
        foreach(var r in mdl.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>Kolor02(BraxRegion.CityMaterial(m),m?m.name:"",model+"_"+wariant,kolory)).ToArray();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        }
        // her waterline on the sea (jachty_02.py measured it: her boot top's lower edge)
        var b=BraxRegion.Bounds(mdl);
        float woda=prof.woda>.3f?prof.woda:prof.wysokosc*.15f;
        mdl.transform.position+=new Vector3(centre.x-b.center.x,centre.y-(b.min.y+woda*K),centre.z-b.center.z);
        Vector3 Lok(float[] p)=>root.InverseTransformPoint(mdl.transform.TransformPoint(new Vector3(-p[0],p[1],p[2])));
        Vector3 Kier(float[] n)=>root.InverseTransformDirection(mdl.transform.TransformDirection(new Vector3(-n[0],n[1],n[2]))).normalized;
        // solid where one stands or bumps (not her furniture, screws or wheel)
        int stale=0;
        foreach(var mf in mdl.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh)continue;
            string n=mf.name.ToLowerInvariant();int cut=n.IndexOf("__",StringComparison.Ordinal);if(cut>0)n=n.Substring(0,cut);
            if(!JachtStale.Any(k=>n.Contains(k))||n.Contains("propel")||n.Contains("wheel"))continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;stale++;
        }
        // her name on her transom and both sides by the stern, BRAXHORN (her home port) under the transom's
        foreach(var z in prof.znaki??new ZnakJ[0])
        {
            if(z==null||z.p==null||z.p.Length!=3||z.n==null||z.n.Length!=3)continue;
            bool rufaZ=z.nazwa=="nazwa_rufa";
            var c=Lok(z.p);var n=Kier(z.n);float cap=Mathf.Max(.12f,z.cap);
            Material lico=z.ciemne?Steel:Graphite,bok=z.ciemne?Graphite:Steel;
            FaceText(root,nazwa+": nazwa ("+z.nazwa+")",nazwa,c+Vector3.up*(rufaZ?cap*.35f*K:0f),n,cap,rufaZ?prof.szerokosc*.62f:prof.dlugosc*.22f,lico,bok,K,.02f,.008f);
            if(rufaZ)FaceText(root,nazwa+": port macierzysty BRAXHORN","BRAXHORN",c-Vector3.up*(cap*.75f*K),n,cap*.42f,prof.szerokosc*.4f,lico,bok,K,.016f,.008f);
            NazwyJachtow02++;
        }
        if(prof.znaki==null||prof.znaki.Length<3)BraxBuildQuality.Warn("DO POPRAWKI JACHT "+bay.id+": "+model+" ma "+(prof.znaki==null?0:prof.znaki.Length)+"/3 miejsc na nazwę w profilu");
        // her ensign: a staff 1.6 m over her stern's deck, his flag 1.2 x 0.8 m flying aft
        // Railing, cloth and step must disappear together with the detailed hull.
        var osprzet=new GameObject(bay.id+" | osprzęt rufowy").transform;
        osprzet.SetParent(root,false);
        if(prof.rufa!=null&&prof.rufa.Length==3)
        {
            var stopa=Lok(prof.rufa);var szczyt=stopa+Vector3.up*(1.6f*K);
            var maszt=new BraxChampionsMeshBatch();
            maszt.Tube(Steel,stopa/K,szczyt/K,.022f,12);
            maszt.Build(osprzet,bay.id+" | "+nazwa+": drzewce bandery",Out+"/Meshes/Harbour");
            string bandera=BraxChampionsFlagi.Bandera(index);
            if(BraxChampionsFlagi.Flaga(osprzet,nazwa+": bandera na rufie (powiewa)",bandera,BraxChampionsFlagi.Braxhorn,szczyt-Vector3.up*(.02f*K),Vector3.back,1.25f,K,.09f,3.4f))
                BanderyJachtow02++;
        }
        root.rotation=Quaternion.Euler(0,bay.yaw,0);
        // her card, her helm on the flybridge, her decks walked
        var karta=KartyJachtow.TryGetValue(model,out var k0)?k0:KartyJachtow["stary"];
        var vessel=root.gameObject.AddComponent<BraxVessel>();
        vessel.kodYachtClub=bay.id;
        vessel.label="JACHT";vessel.waterY=WaterLevel*K;vessel.draft=0f;
        vessel.length=prof.dlugosc*K;vessel.width=prof.szerokosc*K;
        vessel.maxSpeed=karta.kmh/3.6f*K;vessel.accel=vessel.maxSpeed/karta.doMax;vessel.turnRate=prof.dlugosc>30f?20f:26f;
        vessel.sit=true;vessel.pokladChodzony=true;vessel.kolysanie=Mathf.Clamp(3f/prof.dlugosc,.08f,.2f);
        vessel.moor=centre;vessel.moorYaw=bay.yaw;
        var hullBody=root.gameObject.AddComponent<Rigidbody>();hullBody.isKinematic=true;hullBody.useGravity=false;
        var wezly=mdl.GetComponentsInChildren<Transform>(true);
        vessel.sruby=(prof.sruby??new string[0]).Select(n=>wezly.FirstOrDefault(t=>t.name==n)).Where(t=>t).ToArray();
        var kolo=wezly.FirstOrDefault(t=>t.name=="BX_Kierownica");
        if(kolo&&prof.biodra!=null&&prof.biodra.Length==3&&prof.wieniec>0f)
        {
            vessel.kolo=kolo;vessel.hipsSeat=true;
            vessel.seat=Lok(prof.biodra);
            var podloga=vessel.seat-Vector3.up*(.56f*K);                         // his feet: the hips over the cushion over the floor
            vessel.wejscie=podloga+Vector3.back*(.70f*K);vessel.wyjscie=podloga+Vector3.right*(.80f*K)+Vector3.up*(.02f*K);
            Transform Chwyt(string n,float s)
            {
                var g=new GameObject(n).transform;g.SetParent(kolo,false);
                g.localPosition=new Vector3(s*prof.wieniec*.866f,prof.wieniec*.5f,-.07f);
                return g;
            }
            vessel.leftGrip=Chwyt("JACHT: lewa dłoń na kole sterowym",-1f);vessel.rightGrip=Chwyt("JACHT: prawa dłoń na kole sterowym",1f);
        }
        else
        {
            vessel.seat=new Vector3(0,(prof.wysokosc-woda)*.55f*K,.1f*prof.dlugosc*K);vessel.wejscie=vessel.seat;
            BraxBuildQuality.Warn("DO POPRAWKI JACHT "+bay.id+": "+model+" bez steru w profilu - ster na środku");
        }
        Platforma02(osprzet,bay,vessel,pierY);
        // (04:18 owner: "Czy nie obciąża za bardzo gry?") three levels: LOD0 - her whole self, inside too - only while she fills a
        // quarter of the screen (one stands by her or on her); LOD1 her outside alone (35 %) to 6 %; LOD2 (10 %, lighter than
        // his first yacht) to 0.6 %
        GameObject Poziom(string n)
        {
            var s0=BraxMiastoAssety.Model(PaczkaJachtow,model+n);if(!s0)return null;
            var lod=UnityEngine.Object.Instantiate(s0,mdl.transform.parent,false);
            lod.name=bay.id+" | "+model+" "+wariant+n.ToUpperInvariant();
            lod.transform.localPosition=mdl.transform.localPosition;lod.transform.localRotation=mdl.transform.localRotation;lod.transform.localScale=mdl.transform.localScale;
            foreach(var r in lod.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>Kolor02(BraxRegion.CityMaterial(m),m?m.name:"",model+"_"+wariant,kolory)).ToArray();
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
            }
            foreach(var c in lod.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            return lod;
        }
        var l1=Poziom("_lod1");var l2=Poziom("_lod2");
        if(l1)
        {
            var poziomy=new List<LOD>{new LOD(.25f,mdl.GetComponentsInChildren<Renderer>(true).Concat(osprzet.GetComponentsInChildren<Renderer>(true)).ToArray()),new LOD(l2?.06f:.006f,l1.GetComponentsInChildren<Renderer>(true))};
            if(l2)poziomy.Add(new LOD(.006f,l2.GetComponentsInChildren<Renderer>(true)));
            var grupa=root.gameObject.AddComponent<LODGroup>();
            grupa.SetLODs(poziomy.ToArray());grupa.RecalculateBounds();Lody02Jachtow++;
        }
        Jachty02++;
        Debug.Log("MISTRZOWIE_JACHT_02 "+bay.id+" "+nazwa+" "+model+" ("+wariant+") "+prof.dlugosc.ToString("F1")+" m, solid="+stale+" screws="+vessel.sruby.Length+" wheel="+(bool)kolo+" card="+karta.nazwa+" "+karta.kmh+" km/h");
        return true;
    }
}

// MIASTO MISTRZÓW - the owner's new jet skis at the ten jet ski berths (10.12.2026 03:43 "Tu masz skuter wodny, ale tak samo, nie?
// Tekstury"; 03:48 "motorówki i skutery mają mieć konie mechaniczne i prędkość. Nie mają być wolne ... do frajdy, do zabawy,
// szybkie ... do wyścigów"; 03:50 the RX300 "chyba już ma tekstury ... Jego chyba nie trzeba zmieniać"). RACE X, GTX 370 and
// RX300 (unity-tools/mistrzowie/skutery/skutery_02.py; the encrypted pack braxhorn-sklep-skutery-02 -> skutery_02), all ten berths, mixed; each its card (horsepower, km/h, seconds to it), its handlebars turning with
// the helm, the rider astride its saddle. An incomplete set stops the port check.
public static partial class BraxChampionsHarbour
{
    public const string PaczkaSkuterow="skutery_02";
    public static readonly string[] Skutery={"race_x","gtx_370","rx300","gtx_370","race_x","gtx_370","rx300","race_x","gtx_370","rx300"};
    public static readonly Dictionary<string,(string nazwa,int km,int kmh,float doMax)> KartySkuterow=
        new Dictionary<string,(string,int,int,float)>
    {
        {"race_x",("RACE X",325,117,3.6f)},{"gtx_370",("GTX 370",370,122,3.4f)},{"rx300",("RX300",300,112,3.8f)},{"stary",("SKUTER BRAXHORN",230,98,4.5f)},
    };
    public static int Skutery02,Skutery02Brak,Lody02Skuterow;
    public static string SkuterMiejsca(string id)
    {
        int nr=id!=null&&id.Length>1&&int.TryParse(id.Substring(1),out int n)?n-1:0;
        return Skutery[((nr%Skutery.Length)+Skutery.Length)%Skutery.Length];
    }
    [Serializable] sealed class ProfilS { public float dlugosc,szerokosc,wysokosc,dno,zanurzenie,wieniec; public float[] piasta,biodra; }

    static bool PlaceSkuter02(Transform parent,BraxChampionsFoundation.Berth bay,string model,float pierY)
    {
        var src=BraxMiastoAssety.Model(PaczkaSkuterow,model);
        string json=BraxMiastoAssety.Baza+PaczkaSkuterow+"/"+model+".json";
        if(!src||!File.Exists(json))
        {
            Skutery02Brak++;
            BraxBuildQuality.Warn("DO POPRAWKI SKUTER "+bay.id+": brak skutera właściciela "+model+" (paczka braxhorn-sklep-skutery-02, install_sklep_modele.py) - na tym miejscu jego pierwszy skuter");
            return false;
        }
        if(!Steel)Materials();
        var prof=JsonUtility.FromJson<ProfilS>(File.ReadAllText(json));
        var karta=KartySkuterow[model];
        var root=new GameObject(bay.id+" | jetski | "+karta.nazwa+" | owner's jet ski").transform;
        root.SetParent(parent,false);
        var centre=new Vector3(bay.x*K,WaterLevel*K,bay.z*K);
        root.position=centre;
        var mdl=UnityEngine.Object.Instantiate(src);
        mdl.name=bay.id+" | "+model;
        mdl.transform.SetParent(root,false);
        mdl.transform.localScale*=K;
        foreach(var r in mdl.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>BraxRegion.CityMaterial(m)).ToArray();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        }
        var b=BraxRegion.Bounds(mdl);
        float zanurzenie=prof.zanurzenie>.05f?prof.zanurzenie:.25f;
        mdl.transform.position+=new Vector3(centre.x-b.center.x,centre.y-(b.min.y+(prof.dno+zanurzenie)*K),centre.z-b.center.z);
        Vector3 Lok(float[] p)=>root.InverseTransformPoint(mdl.transform.TransformPoint(new Vector3(-p[0],p[1],p[2])));
        foreach(var mf in mdl.GetComponentsInChildren<MeshFilter>(true))
        {
            string n=mf.name.ToLowerInvariant();
            if(!mf.sharedMesh||!(n.Contains("hull")||n.Contains("deck")||n.Contains("footwell")||n.Contains("saddle")||n.Contains("seat")))continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
        }
        root.rotation=Quaternion.Euler(0,bay.yaw,0);
        var vessel=root.gameObject.AddComponent<BraxVessel>();
        vessel.kodYachtClub=bay.id;
        vessel.label="SKUTER";vessel.waterY=WaterLevel*K;vessel.draft=0f;
        vessel.length=prof.dlugosc*K;vessel.width=prof.szerokosc*K;
        vessel.maxSpeed=karta.kmh/3.6f*K;vessel.accel=vessel.maxSpeed/karta.doMax;vessel.turnRate=68f;vessel.sit=true;
        vessel.seat=prof.biodra!=null&&prof.biodra.Length==3?Lok(prof.biodra):new Vector3(0,.8f*K,-.08f*prof.dlugosc*K);
        vessel.wejscie=root.InverseTransformPoint(new Vector3(bay.accessX*K,pierY*K+.03f,bay.accessZ*K));
        vessel.moor=centre;vessel.moorYaw=bay.yaw;
        var hullBody=root.gameObject.AddComponent<Rigidbody>();hullBody.isKinematic=true;hullBody.useGravity=false;
        var kolo=mdl.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="BX_Kierownica");
        if(kolo){vessel.kolo=kolo;vessel.koloKat=30f;}
        else BraxBuildQuality.Warn("DO POPRAWKI SKUTER "+bay.id+": "+model+" bez kierownicy na węźle BX_Kierownica");
        var lodSrc=BraxMiastoAssety.Model(PaczkaSkuterow,model+"_lod1");
        if(lodSrc)
        {
            var lod=UnityEngine.Object.Instantiate(lodSrc,mdl.transform.parent,false);
            lod.name=bay.id+" | "+model+" LOD1";
            lod.transform.localPosition=mdl.transform.localPosition;lod.transform.localRotation=mdl.transform.localRotation;lod.transform.localScale=mdl.transform.localScale;
            foreach(var r in lod.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>BraxRegion.CityMaterial(m)).ToArray();
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
            }
            var grupa=root.gameObject.AddComponent<LODGroup>();
            grupa.SetLODs(new[]{new LOD(.15f,mdl.GetComponentsInChildren<Renderer>(true)),new LOD(.012f,lod.GetComponentsInChildren<Renderer>(true))});
            grupa.RecalculateBounds();Lody02Skuterow++;
        }
        Skutery02++;
        Debug.Log("MISTRZOWIE_SKUTER_02 "+bay.id+" "+karta.nazwa+" "+karta.km+" KM "+karta.kmh+" km/h, bars="+(bool)kolo);
        return true;
    }
}
