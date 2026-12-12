using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW - the owner's two cruise ships at the cruise quay (10.12.2026 03:14 MSC_Divina_PM.glb: "Sprawdź, czy ten
// wycieczkowiec się nadaje. Jeżeli tak, popraw go, zrób go z tekstur zajebistych, prawdziwe baseny, prawdziwe szkło i tamte
// nasze wypierdalamy"; 03:15 "Zmień nazwę na P&M Divina", "Ze zwiedzaniem to ma być ten wycieczkowiec"; 03:20 "prawdziwe
// baseny, porobisz mu prawdziwe barierki, jakąś rozrywkę tam porobisz ... Dyskotekę możesz zrobić na nim małą"; 03:25
// Aurelia_PM.glb "Tamte wycieczkowce obydwa wypierdalać w pizdu. Daj jeszcze nasze. Pięknie zrobić").
// P&M DIVINA (174 m) at W01 on the quay's east face, P&M AURELIA (117 m) at W02 on its west face, each 1 m off the fenders
// by her hull at the quay and her stern 2 m off the promenade as the ships before them (unity-tools/mistrzowie/wycieczkowce/
// wycieczkowce_02.py made them ready: Poly Haven on his materials, clear glass and water, the Divina's two pools dug into
// real tiled basins 0.93 m deep, his lettering out; the encrypted pack braxhorn-sklep-wycieczkowce-02 -> wycieczkowce_02).
// Each: her name on both bows and her stern with BRAXHORN her home port, her ensign at the stern, her decks, stairs, walls,
// rails and glass solid (one walks her: "ze zwiedzaniem"), a swim zone in every pool, a gangway point on the quay
// ("WEJDŹ NA POKŁAD") and one on her open deck ("ZEJDŹ NA LĄD"), three levels (her inside only close by). The Divina: a small
// open-air disco on her sun deck (LED dance floor, DJ booth, speakers, an arch with a mirror ball and PAR cans, two coloured
// lamps, music with its beat - BraxDyskotekaStatku). A ship that fails or whose pack is missing leaves the ship before her.
// Not run in Unity when written.
public static partial class BraxChampionsHarbour
{
    public const string PaczkaWycieczkowcow="wycieczkowce_02";
    public static readonly Dictionary<string,(string model,string nazwa,int bandera,bool dyskoteka)> Wycieczkowce=
        new Dictionary<string,(string,string,int,bool)>
    {
        {"W01",("divina","P&M DIVINA",0,true)},{"W02",("aurelia","P&M AURELIA",1,false)},
    };
    public static int Wycieczkowce02,Wycieczkowce02Brak,NazwyWycieczkowcow02,Baseny02,Trapy02,Dyskoteki02,Plytki02,Lody02Wycieczkowcow,Stale02Wycieczkowcow;

    [Serializable] sealed class BasenW { public float[] c; public float rx,rz,woda,dno; }
    [Serializable] sealed class DyskW { public float[] c; public float bok; }
    [Serializable] sealed class ProfilW
    {
        public string nazwa; public float dlugosc,szerokosc,wysokosc,woda,burta,szer_woda;
        public float[] rufa,wejscie; public ZnakJ[] znaki; public BasenW[] baseny; public DyskW dyskoteka;
    }

    // his part names are DECK__ZONE__MATERIAL: solid unless its material is soft, small or water (sofas, cushions, plants,
    // screens, lamps, the pools' water)
    static readonly string[] MiekkieWycieczkowca={"water","leaf","green","cream","red","bluefabric","blackfabric","linen","screen",
        "warmlight","greenfelt","gold","brass"};

    /// <summary>A cruise ship of his at her berth, the ship before her when it fails (never the berth empty by this).</summary>
    static bool PlaceWycieczkowiecBezpiecznie(Transform boats,BraxChampionsFoundation.Berth bay)
    {
        if(!Wycieczkowce.ContainsKey(bay.id))return false;
        var przed=boats.childCount;
        try{return PlaceWycieczkowiec02(boats,bay);}
        catch(Exception e)
        {
            while(boats.childCount>przed)UnityEngine.Object.DestroyImmediate(boats.GetChild(boats.childCount-1).gameObject);
            BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": "+Wycieczkowce[bay.id].nazwa+" nie postawiony ("+e.GetType().Name+": "+e.Message+") - na tym miejscu statek sprzed niego");
            return false;
        }
    }

    static bool PlaceWycieczkowiec02(Transform parent,BraxChampionsFoundation.Berth bay)
    {
        var (model,nazwa,bandera,maDyskoteke)=Wycieczkowce[bay.id];
        var src=BraxMiastoAssety.Model(PaczkaWycieczkowcow,model);
        string json=BraxMiastoAssety.Baza+PaczkaWycieczkowcow+"/"+model+".json";
        if(!src||!File.Exists(json))
        {
            Wycieczkowce02Brak++;
            BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": brak "+nazwa+" ("+model+", paczka braxhorn-sklep-wycieczkowce-02, install_sklep_modele.py) - na tym miejscu statek sprzed niego");
            return false;
        }
        if(!Steel)Materials();
        var prof=JsonUtility.FromJson<ProfilW>(File.ReadAllText(json));
        if(prof.dlugosc<50f)throw new InvalidOperationException("profil "+model+": długość "+prof.dlugosc);
        // her place (nominal metres): her stern where the stern of the ship before her was (2 m off the promenade), her hull
        // 1 m off the quay's fenders by its half-beam at the quay (the access point lies on the quay's face)
        var obrot=Quaternion.Euler(0,bay.yaw,0);
        Vector3 dziob=obrot*Vector3.forward,bok=obrot*Vector3.right;
        var dawny=new Vector3(bay.x,0,bay.z);var dostep=new Vector3(bay.accessX,0,bay.accessZ);
        var rufaPunkt=dawny-dziob*(bay.length*.5f);
        var srodek=rufaPunkt+dziob*(prof.dlugosc*.5f);
        float strona=Mathf.Sign(Vector3.Dot(dawny-dostep,bok));
        float polSzer=prof.szer_woda>2f?prof.szer_woda:prof.szerokosc*.5f;
        srodek+=bok*(Vector3.Dot(dostep,bok)+strona*(1.0f+polSzer)-Vector3.Dot(srodek,bok));
        var root=new GameObject(bay.id+" | cruise_ship | "+nazwa+" | owner's ship ("+model+", "+prof.dlugosc.ToString("F0")+" m), ze zwiedzaniem").transform;
        root.SetParent(parent,false);
        var centre=new Vector3(srodek.x*K,WaterLevel*K,srodek.z*K);
        root.position=centre;
        var mdl=UnityEngine.Object.Instantiate(src);
        mdl.name=bay.id+" | "+nazwa;
        mdl.transform.SetParent(root,false);
        mdl.transform.localScale*=K;
        foreach(var r in mdl.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        }
        var b=BraxRegion.Bounds(mdl);
        if(Mathf.Abs(b.size.z/K-prof.dlugosc)>3f)
            throw new InvalidOperationException(nazwa+" nie leży wzdłuż (długość w grze "+(b.size.z/K).ToString("F1")+" m, w profilu "+prof.dlugosc+")");
        // her waterline on the sea (his z 0, measured by wycieczkowce_02.py)
        mdl.transform.position+=new Vector3(centre.x-b.center.x,centre.y-(b.min.y+prof.woda*K),centre.z-b.center.z);
        root.rotation=obrot;                                                     // bow (+z of the root) to the open sea
        Vector3 Lok(float[] p)=>root.InverseTransformPoint(mdl.transform.TransformPoint(new Vector3(-p[0],p[1],p[2])));
        Vector3 Kier(float[] n)=>root.InverseTransformDirection(mdl.transform.TransformDirection(new Vector3(-n[0],n[1],n[2]))).normalized;
        // solid: her hull, decks, stairs, walls, rails, glass, bars and tables - one walks her
        int stale=0;
        foreach(var mf in mdl.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh)continue;
            string n=mf.name.ToLowerInvariant();int cut=n.LastIndexOf("__",StringComparison.Ordinal);
            string mat=cut>=0?n.Substring(cut+2):n;
            if(MiekkieWycieczkowca.Any(k=>mat.StartsWith(k,StringComparison.Ordinal)))continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;stale++;
        }
        Stale02Wycieczkowcow+=stale;
        // her name on both bows and her stern, BRAXHORN (her home port) under the stern's: navy on her white, gold on her blue
        var granat=Surface("cruise_name_navy_gloss",new Color(.05f,.09f,.22f),.25f,.15f);
        var zloto=Surface("cruise_name_gold",new Color(.83f,.66f,.32f),.24f,.9f);
        foreach(var z in prof.znaki??new ZnakJ[0])
        {
            if(z==null||z.p==null||z.p.Length!=3||z.n==null||z.n.Length!=3)continue;
            bool rufaZ=z.nazwa=="nazwa_rufa";
            var c=Lok(z.p);var n=Kier(z.n);float cap=Mathf.Max(.5f,z.cap);
            Material lico=z.ciemne?zloto:granat;
            FaceText(root,nazwa+": nazwa ("+z.nazwa+")",nazwa,c+Vector3.up*(rufaZ?cap*.35f*K:0f),n,cap,rufaZ?prof.szerokosc*.6f:prof.dlugosc*.13f,lico,Graphite,K,.10f,.03f);
            if(rufaZ)FaceText(root,nazwa+": port macierzysty BRAXHORN","BRAXHORN",c-Vector3.up*(cap*.75f*K),n,cap*.42f,prof.szerokosc*.4f,lico,Graphite,K,.05f,.03f);
            NazwyWycieczkowcow02++;
        }
        if(prof.znaki==null||prof.znaki.Length<2)BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": "+nazwa+" ma "+(prof.znaki==null?0:prof.znaki.Length)+" miejsc na nazwę");
        // her ensign: a staff 3.5 m over her stern's top deck, his flag 2.4 m flying aft
        // Railing, cloth and step must disappear together with the detailed hull.
        var osprzet=new GameObject(bay.id+" | osprzęt rufowy").transform;
        osprzet.SetParent(root,false);
        if(prof.rufa!=null&&prof.rufa.Length==3)
        {
            var stopa=Lok(prof.rufa);var szczyt=stopa+Vector3.up*(3.5f*K);
            var maszt=new BraxChampionsMeshBatch();
            maszt.Tube(Steel,stopa/K,szczyt/K,.045f,12);
            maszt.Build(osprzet,bay.id+" | "+nazwa+": drzewce bandery",Out+"/Meshes/Harbour");
            BraxChampionsFlagi.Flaga(osprzet,nazwa+": bandera na rufie (powiewa)",BraxChampionsFlagi.Bandera(bandera),BraxChampionsFlagi.Braxhorn,szczyt-Vector3.up*(.03f*K),Vector3.back,2.4f,K,.09f,2.6f);
        }
        // her pools: a swim zone in each (the region's BraxChampionsPoolSwimVolume, as the villas' pools)
        var wPoziomie0=new List<Renderer>();
        int nb=0;
        foreach(var p in prof.baseny??new BasenW[0])
        {
            if(p==null||p.c==null||p.c.Length!=3||p.woda-p.dno<.3f)continue;
            var tafla=Lok(p.c);float gl=(p.woda-p.dno)*K;
            var surf=new GameObject(nazwa+": basen "+(nb+1)+" | lustro wody").transform;surf.SetParent(root,false);surf.localPosition=tafla;
            var zone=new GameObject(nazwa+": basen "+(nb+1)+" | strefa pływania").AddComponent<BoxCollider>();zone.transform.SetParent(root,false);
            zone.transform.localPosition=tafla+Vector3.up*((.35f*K-gl+.05f*K)*.5f);
            zone.size=new Vector3(Mathf.Max(.6f*K,2f*p.rx*K-.7f*K),gl+.35f*K-.05f*K,Mathf.Max(.6f*K,2f*p.rz*K-.7f*K));zone.isTrigger=true;
            var sw=zone.gameObject.AddComponent<BraxChampionsPoolSwimVolume>();sw.waterSurface=surf;sw.basinId=model+"_basen_"+(nb+1);
            nb++;Baseny02++;
        }
        // (03:20) the Divina's small disco on her sun deck's open square
        if(maDyskoteke&&prof.dyskoteka!=null&&prof.dyskoteka.c!=null&&prof.dyskoteka.c.Length==3&&prof.dyskoteka.bok>=6f)
        {
            try{wPoziomie0.AddRange(DyskotekaStatku(root,nazwa,Lok(prof.dyskoteka.c),prof.dyskoteka.bok));Dyskoteki02++;}
            catch(Exception e){BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": dyskoteka nie zbudowana ("+e.GetType().Name+": "+e.Message+")");}
        }
        else if(maDyskoteke)BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": brak wolnego miejsca na dyskotekę w profilu");
        // the gangway: on the quay 3 m from its edge, 30 % of her length from her stern (a stand with her name), and on her
        // open deck where one lands
        if(prof.wejscie!=null&&prof.wejscie.Length==3)
        {
            var naPokladzie=root.TransformPoint(Lok(prof.wejscie))+Vector3.up*(.05f*K);
            var q=rufaPunkt+dziob*(prof.dlugosc*.30f);
            q+=bok*(Vector3.Dot(dostep,bok)-strona*3f-Vector3.Dot(q,bok));
            var naNabrzezu=new Vector3(q.x*K,QuayY*K+.02f*K,q.z*K);
            var wejdz=new GameObject(nazwa+": trap - WEJDŹ NA POKŁAD (nabrzeże)").AddComponent<BraxTrapStatku>();
            wejdz.transform.SetParent(root,true);wejdz.transform.position=naNabrzezu;
            wejdz.etykieta="WEJDŹ NA POKŁAD "+nazwa;wejdz.cel=naPokladzie;wejdz.celKierunek=bay.yaw;wejdz.promien=2.6f*K;wejdz.wysokosc=2.4f*K;
            var zejdz=new GameObject(nazwa+": trap - ZEJDŹ NA LĄD (pokład)").AddComponent<BraxTrapStatku>();
            zejdz.transform.SetParent(root,true);zejdz.transform.position=naPokladzie;
            zejdz.etykieta="ZEJDŹ NA LĄD";zejdz.cel=naNabrzezu-bok*(strona*1.2f*K);zejdz.celKierunek=Mathf.Atan2(-strona*bok.x,-strona*bok.z)*Mathf.Rad2Deg;
            zejdz.promien=2.2f*K;zejdz.wysokosc=2.4f*K;
            Trapy02+=2;
            // the stand on the quay: two steel posts, a navy panel facing the quay, her name and WEJŚCIE NA POKŁAD on it
            var tablica=Surface("cruise_gangway_panel_navy",new Color(.035f,.06f,.15f),.3f,.2f);
            var lic=root.InverseTransformPoint(naNabrzezu)/K;var nrm=root.InverseTransformDirection(-bok*strona).normalized;
            var wzdl=Vector3.Cross(Vector3.up,nrm).normalized;
            var st=new BraxChampionsMeshBatch();
            foreach(float s in new[]{-.85f,.85f})st.Tube(Steel,lic+wzdl*s,lic+wzdl*s+Vector3.up*2.55f,.045f,12);
            st.Box(tablica,lic+Vector3.up*1.95f,new Vector3(1.9f,1.05f,.08f),Quaternion.LookRotation(nrm,Vector3.up));
            var grupa=st.Build(root,nazwa+": stojak trapu na nabrzeżu",Out+"/Meshes/Harbour");
            wPoziomie0.AddRange(grupa.GetComponentsInChildren<Renderer>(true));
            var przod=(lic+Vector3.up*1.95f+nrm*.045f)*K;
            FaceText(root,nazwa+": stojak trapu - nazwa",nazwa,przod+Vector3.up*(.18f*K),nrm,.24f,1.75f,SignFace,Graphite,K,.02f,.004f);
            FaceText(root,nazwa+": stojak trapu - WEJŚCIE NA POKŁAD","WEJŚCIE NA POKŁAD",przod-Vector3.up*(.22f*K),nrm,.13f,1.7f,SignFace,Graphite,K,.015f,.004f);
        }
        else BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC "+bay.id+": "+nazwa+" bez miejsca wejścia w profilu - bez trapu");
        // (04:18 the game's weight) three levels: her whole self, inside too, only close by; her outside alone (35 %) further;
        // 10 % furthest
        GameObject Poziom(string n)
        {
            var s0=BraxMiastoAssety.Model(PaczkaWycieczkowcow,model+n);if(!s0)return null;
            var lod=UnityEngine.Object.Instantiate(s0,mdl.transform.parent,false);
            lod.name=bay.id+" | "+nazwa+n.ToUpperInvariant();
            lod.transform.localPosition=mdl.transform.localPosition;lod.transform.localRotation=mdl.transform.localRotation;lod.transform.localScale=mdl.transform.localScale;
            foreach(var r in lod.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray();
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
            }
            foreach(var c in lod.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            return lod;
        }
        var l1=Poziom("_lod1");var l2=Poziom("_lod2");
        if(l1)
        {
            var poziom0=mdl.GetComponentsInChildren<Renderer>(true).Concat(wPoziomie0).Concat(osprzet.GetComponentsInChildren<Renderer>(true)).ToArray();
            var poziomy=new List<LOD>{new LOD(.5f,poziom0),new LOD(l2?.08f:.004f,l1.GetComponentsInChildren<Renderer>(true))};
            if(l2)poziomy.Add(new LOD(.004f,l2.GetComponentsInChildren<Renderer>(true)));
            var grupa=root.gameObject.AddComponent<LODGroup>();
            grupa.SetLODs(poziomy.ToArray());grupa.RecalculateBounds();Lody02Wycieczkowcow++;
        }
        Wycieczkowce02++;
        Debug.Log("MISTRZOWIE_WYCIECZKOWIEC_02 "+bay.id+" "+nazwa+" "+prof.dlugosc.ToString("F1")+" m x "+prof.szerokosc.ToString("F1")+" m at "+srodek.x.ToString("F1")+","+srodek.z.ToString("F1")
            +" solid="+stale+" names="+(prof.znaki==null?0:prof.znaki.Length)+" pools="+nb+" gangway="+(prof.wejscie!=null)+" disco="+(maDyskoteke&&Dyskoteki02>0)+" lod="+(bool)l1+"/"+(bool)l2);
        return true;
    }

    // ---------------------------------------------------------------- the Divina's disco
    /// <summary>(03:20 "Dyskotekę możesz zrobić na nim małą") on her sun deck's free square (bok x bok m, middle c in the root's
    /// frame on the planks): a raised LED dance floor of 6 x 6 tiles (0.9 m, each its own renderer for BraxDyskotekaStatku),
    /// a black frame with a steel edge; a DJ booth (two decks and a mixer, an LED strip on its front) at its aft end facing
    /// it; two speaker stacks beside the booth; an arch over the floor (two steel posts, a truss beam) with a faceted mirror
    /// ball on a pivot and four PAR cans aimed at the floor; two coloured lamps; the music (PULS's first track of his,
    /// else PULS's set, else its old loop) with its beat. Returns the renderers (her nearest level).</summary>
    static List<Renderer> DyskotekaStatku(Transform root,string nazwa,Vector3 c,float bok)
    {
        var wynik=new List<Renderer>();
        var d=new GameObject(nazwa+": DYSKOTEKA na pokładzie słonecznym").transform;d.SetParent(root,false);d.localPosition=c;
        const float T=.9f,Wys=.14f;const int N=6;
        float pol=N*T*.5f,oz=.5f;                                               // the floor's middle .5 m forward of the square's
        var czarny=Surface("rejs_dyskoteka_czarny_lakier",new Color(.025f,.025f,.03f),.18f,.3f);
        var rama=new BraxChampionsMeshBatch();
        rama.BoxMinMax(czarny,-pol-.12f,pol+.12f,0f,Wys,oz-pol-.12f,oz+pol+.12f);
        rama.BoxMinMax(Steel,-pol-.14f,pol+.14f,Wys-.02f,Wys+.005f,oz-pol-.14f,oz-pol-.10f);
        rama.BoxMinMax(Steel,-pol-.14f,pol+.14f,Wys-.02f,Wys+.005f,oz+pol+.10f,oz+pol+.14f);
        rama.BoxMinMax(Steel,-pol-.14f,-pol-.10f,Wys-.02f,Wys+.005f,oz-pol-.14f,oz+pol+.14f);
        rama.BoxMinMax(Steel,pol+.10f,pol+.14f,Wys-.02f,Wys+.005f,oz-pol-.14f,oz+pol+.14f);
        // the DJ booth at the aft end, facing forward: its body, a steel top, an LED strip on its front, two decks and a mixer
        float zb=oz-pol-.75f;
        rama.BoxMinMax(czarny,-.95f,.95f,0f,1.02f,zb-.38f,zb+.38f);
        rama.BoxMinMax(Steel,-1.0f,1.0f,1.02f,1.06f,zb-.42f,zb+.42f);
        rama.BoxMinMax(Led,-.9f,.9f,.86f,.9f,zb+.38f,zb+.39f);
        foreach(float x in new[]{-.55f,.55f})
        {
            rama.BoxMinMax(Graphite,x-.24f,x+.24f,1.06f,1.13f,zb-.2f,zb+.24f);
            rama.Cylinder(Steel,new Vector3(x,1.13f,zb+.02f),.17f,.012f,24);
        }
        rama.BoxMinMax(Graphite,-.16f,.16f,1.06f,1.15f,zb-.18f,zb+.22f);
        // two speaker stacks beside the booth (a sub and a top each, their drivers facing the floor)
        var zrodla=new List<Vector3>();
        foreach(float s in new[]{-1f,1f})
        {
            float x=s*(pol-.1f),z=zb;
            rama.BoxMinMax(czarny,x-.36f,x+.36f,0f,.78f,z-.36f,z+.36f);
            rama.BoxMinMax(czarny,x-.27f,x+.27f,.78f,1.62f,z-.3f,z+.3f);
            rama.Cylinder(Graphite,new Vector3(x,.39f,z+.36f),.27f,.02f,20,Quaternion.Euler(90f,0f,0f),true);
            rama.Cylinder(Graphite,new Vector3(x,1.05f,z+.3f),.16f,.02f,18,Quaternion.Euler(90f,0f,0f),true);
            rama.Cylinder(Graphite,new Vector3(x,1.42f,z+.3f),.07f,.02f,14,Quaternion.Euler(90f,0f,0f),true);
            zrodla.Add(new Vector3(x,1.2f,z));
        }
        // the arch over the floor: two steel posts and a truss beam (two chords and their diagonals) at 4.2 m
        const float H=4.2f;float xa=pol+.35f;
        foreach(float s in new[]{-1f,1f})rama.Tube(Steel,new Vector3(s*xa,0f,oz),new Vector3(s*xa,H+.25f,oz),.07f,14);
        foreach(float y in new[]{H,H+.3f})rama.Tube(Steel,new Vector3(-xa,y,oz),new Vector3(xa,y,oz),.03f,10);
        for(float x=-xa;x<xa-.01f;x+=.5f)rama.Tube(Steel,new Vector3(x,H,oz),new Vector3(Mathf.Min(x+.5f,xa),H+.3f,oz),.015f,8);
        rama.Tube(Steel,new Vector3(0f,H,oz),new Vector3(0f,3.62f,oz),.01f,6);                     // the ball's rod
        var g=rama.Build(d,nazwa+": dyskoteka - parkiet, konsola DJ, głośniki, łuk",Out+"/Meshes/Harbour");
        wynik.AddRange(g.GetComponentsInChildren<Renderer>(true));
        // the LED tiles: one shared tile mesh, a renderer each
        var plytkaMat=Surface("rejs_dyskoteka_parkiet_led",new Color(.03f,.025f,.04f),.12f,.2f,new Color(.002f,.002f,.003f));
        var plytka=MeshPlytki((T-.04f)*K);
        var plytki=new List<Renderer>();var polozenia=new List<Vector2>();
        for(int i=0;i<N;i++)for(int j=0;j<N;j++)
        {
            var o=new GameObject("Płytka LED "+(i*N+j+1));o.transform.SetParent(d,false);
            o.transform.localPosition=new Vector3(-pol+(i+.5f)*T,Wys+.004f,oz-pol+(j+.5f)*T)*K;
            o.AddComponent<MeshFilter>().sharedMesh=plytka;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=plytkaMat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            plytki.Add(r);polozenia.Add(new Vector2((i+.5f)/N*2f-1f,(j+.5f)/N*2f-1f));
        }
        Plytki02+=plytki.Count;wynik.AddRange(plytki);
        // the floor's frame, the booth and the stacks are stood on / bumped into
        foreach(var mf in g.GetComponentsInChildren<MeshFilter>(true))mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
        // the mirror ball: flat mirror facets (24 x 12) on a pivot the component turns
        var piv=new GameObject("Kula lustrzana (obrót)").transform;piv.SetParent(d,false);piv.localPosition=new Vector3(0f,3.3f,oz)*K;
        var lustro=Surface("rejs_dyskoteka_lustro",new Color(.92f,.93f,.95f),.04f,1f,new Color(.16f,.16f,.18f));
        var kb=new BraxChampionsMeshBatch();const float R=.3f;
        kb.Surface(lustro,(u,v)=>new Vector3(Mathf.Cos(u*Mathf.PI*2f)*Mathf.Sin(v*Mathf.PI)*R,Mathf.Cos(v*Mathf.PI)*R,Mathf.Sin(u*Mathf.PI*2f)*Mathf.Sin(v*Mathf.PI)*R),24,12);
        wynik.AddRange(kb.Build(piv,"Kula lustrzana",Out+"/Meshes/Harbour").GetComponentsInChildren<Renderer>(true));
        // four PAR cans on the truss, aimed at the floor: a black can and its lit lens (the component switches the lens)
        var barwy=new[]{new Color(1f,.1f,.7f),new Color(.2f,.45f,1f),new Color(.15f,1f,.5f),new Color(1f,.55f,.1f)};
        var migacze=new List<Renderer>();
        for(int i=0;i<4;i++)
        {
            float x=-2.1f+1.4f*i;
            var m=new GameObject("Migacz PAR "+(i+1)).transform;m.SetParent(d,false);m.localPosition=new Vector3(x,H-.18f,oz)*K;
            m.localRotation=Quaternion.LookRotation((new Vector3(x*.4f,Wys,oz+(i%2==0?1.2f:-1.2f))-new Vector3(x,H-.18f,oz)).normalized,Vector3.up);
            var puszka=new BraxChampionsMeshBatch();
            puszka.Cylinder(czarny,new Vector3(0f,0f,-.16f),.13f,.28f,16,Quaternion.Euler(90f,0f,0f),true,true);
            wynik.AddRange(puszka.Build(m,"PAR - puszka",Out+"/Meshes/Harbour").GetComponentsInChildren<Renderer>(true));
            var kol=barwy[i];
            var soczewka=new BraxChampionsMeshBatch();
            soczewka.Cylinder(Surface("rejs_par_"+ColorUtility.ToHtmlStringRGB(kol),kol,.3f,0f,kol*3.2f),new Vector3(0f,0f,.125f),.11f,.006f,16,Quaternion.Euler(90f,0f,0f),true);
            var sr=soczewka.Build(m,"PAR - soczewka świecąca",Out+"/Meshes/Harbour").GetComponentsInChildren<Renderer>(true);
            migacze.AddRange(sr);wynik.AddRange(sr);
        }
        // two coloured lamps over the floor (the city shader's four per-pixel lamps)
        var swiatla=new List<Light>();
        foreach(float s in new[]{-1f,1f})
        {
            var l=new GameObject("Lampa kolorowa "+(s<0?"lewa":"prawa")).AddComponent<Light>();
            l.transform.SetParent(d,false);l.transform.localPosition=new Vector3(s*1.6f,3.0f,oz)*K;
            l.type=LightType.Point;l.range=9f*K;l.intensity=1.2f;l.color=s<0?barwy[0]:barwy[1];
            l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForceVertex;l.enabled=false;
            swiatla.Add(l);
        }
        // the music: PULS's first track of his (the set the next), else its old loop; loud by the speakers, open air round
        var lista=BraxChampionsPulsEfekty.Playlista();
        var utwor=lista.Count>1?lista[1]:lista.Count>0?lista[0]:default(BraxChampionsPulsEfekty.Utwor);
        var klip=utwor.klip;
        if(!klip&&File.Exists(BraxChampionsPuls.MuzykaPlik)){BraxClaudeOsiedle.StreamAudio(BraxChampionsPuls.MuzykaPlik);klip=AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsPuls.MuzykaPlik);}
        if(!klip)BraxBuildQuality.Warn("DO POPRAWKI WYCIECZKOWIEC dyskoteka: brak muzyki (PULS: "+BraxChampionsPuls.MuzykaPlik+")");
        var muz=new GameObject("Dyskoteka: muzyka ("+(klip?klip.name:"brak")+")");muz.transform.SetParent(d,false);muz.transform.localPosition=new Vector3(0f,2f,oz)*K;
        var mz=muz.AddComponent<BraxClaudeMuzyka>();
        mz.utwor=klip;mz.glosnosc=.5f;mz.wygaszenie=3f;mz.przyGlosniku=1.6f;
        mz.zasiegZewn=32f*K;mz.przezSciane=.8f;mz.pasmoZewn=5000f;
        var dSwiat=d.TransformPoint(new Vector3(0f,2.5f,oz)*K);
        mz.wnetrze=new Bounds(dSwiat,new Vector3(bok,5f,bok)*K);
        mz.glosniki=zrodla.Select(v=>d.TransformPoint(v*K)).ToArray();
        var ef=d.gameObject.AddComponent<BraxDyskotekaStatku>();
        ef.plytki=plytki.ToArray();ef.polozenia=polozenia.ToArray();ef.kula=piv;ef.migacze=migacze.ToArray();ef.swiatla=swiatla.ToArray();
        ef.muzyka=muz;ef.mapa=utwor.mapa;ef.bpmMapy=utwor.bpm>0f?utwor.bpm:BraxChampionsPulsEfekty.SetDjBpm;
        ef.srodek=d.TransformPoint(new Vector3(0f,0f,oz)*K);ef.zasieg=30f*K;
        Debug.Log("MISTRZOWIE_WYCIECZKOWIEC_DYSKOTEKA "+nazwa+" plytki="+plytki.Count+" migacze="+migacze.Count+" lampy="+swiatla.Count+" muzyka="+(klip?klip.name:"BRAK")+" mapa="+(utwor.mapa!=null?utwor.mapa.Length:0));
        return wynik;
    }

    // one LED tile: a quad facing up, side a (world units), its middle at the origin
    static Mesh MeshPlytki(float a)
    {
        string p=Out+"/Meshes/Harbour/rejs_dyskoteka_plytka_led.asset";
        var m=new Mesh{name="rejs dyskoteka płytka LED"};
        float h=a*.5f;
        m.vertices=new[]{new Vector3(-h,0,-h),new Vector3(-h,0,h),new Vector3(h,0,h),new Vector3(h,0,-h)};
        m.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};
        m.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
        m.triangles=new[]{0,1,2,0,2,3};
        m.RecalculateBounds();
        Directory.CreateDirectory(Out+"/Meshes/Harbour");
        var stary=AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if(stary){EditorUtility.CopySerialized(m,stary);UnityEngine.Object.DestroyImmediate(m);return stary;}
        AssetDatabase.CreateAsset(m,p);return m;
    }
}
