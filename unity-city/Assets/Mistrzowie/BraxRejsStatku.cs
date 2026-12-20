using UnityEngine;
using System.Collections.Generic;
using U = BraxChampionsStanowisko.Ui;

// W01 and W02 keep separate lanes parallel to the pier. Distances on the plan
// are ship-local, so the same destinations work in port and at anchor.
public sealed class BraxRejsStatku : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxStanowiskoBezPanelu
{
    [System.Serializable]
    public struct Cel
    {
        public string klucz;
        public Vector3 punkt;
        public float kierunek;
        public Cel(string k, Vector3 p, float yaw) { klucz=k; punkt=p; kierunek=yaw; }
    }
    public string nazwa, kodYachtClub;
    public static bool WPorcie(string code)
    {
        foreach(var s in statki) if(s && s.kodYachtClub==code && s.Zacumowany)return true;
        return false;
    }
    public Transform trap;
    public GameObject bramkaKei, bramkaBurty;
    public BraxTrapStatku wejdz, zejdz;
    public float metrow, polDlugosci, polSzerokosci;
    public Cel[] miejsca;
    public Vector3 port;
    public float dystans = 340f;
    const float CzasTrapu = 3.5f, Predkosc = 11f;
    enum Stan { Port, Skladanie, Odplywa, Kotwica, Wraca, Rozkladanie }
    Stan stan;
    float uplyw, kat, odleglosc, odcinek, postoj;
    static readonly List<BraxRejsStatku> statki = new List<BraxRejsStatku>();
    BraxGymPlayer pasazer;
    Vector3 pozycja;
    // Leave the normal controller active on fitted ships. Do not detach when the player walks.
    bool swobodny;
    bool Zablokowany => !swobodny || stan==Stan.Skladanie || stan==Stan.Rozkladanie;
    Vector3 oko;
    Quaternion obrot;
    bool ostrzezenie;
    public bool WTrasie => stan!=Stan.Port && stan!=Stan.Kotwica;
    public bool Zacumowany => stan==Stan.Port && isActiveAndEnabled && trap && trap.gameObject.activeInHierarchy;
    public bool NaKotwicy => stan==Stan.Kotwica && isActiveAndEnabled;
    public static bool Wiezie(BraxGymPlayer g)
    {
        foreach(var s in statki) if(s && s.WTrasie && s.Zablokowany && s.pasazer==g) return true;
        return false;
    }
    void OnEnable() { if(!statki.Contains(this)) statki.Add(this); }
    void OnDisable()
    {
        statki.Remove(this);
        if(BraxChampionsStanowisko.Gra(this,0)) BraxChampionsStanowisko.Wstan();
        pasazer=null;
    }

    public static BraxRejsStatku Dostepny(BraxGymPlayer g)
    {
        if(!g || !g.ready || g.Wstrzymany || g.Martwy || !g.body || !g.body.enabled || !g.body.isGrounded ||
           g.vessel || g.seat || g.championsCar || g.Swimming || (g.waterMotion && g.waterMotion.Busy) ||
           BraxChampionsStanowisko.Aktywne) return null;
        foreach(var s in statki)
        {
            if(!s || s.WTrasie || BraxLinaStatku.Zajeta(s.transform)) continue;
            var p=s.transform.InverseTransformPoint(g.transform.position)/s.metrow;
            if(p.y<2.3f || p.y>36f || Mathf.Abs(p.x)>s.polSzerokosci+4.1f || Mathf.Abs(p.z)>s.polDlugosci) continue;
            // A player on the quay, on a boat beside the ship or on the hinge is not a passenger.
            if(Physics.Raycast(g.transform.position+Vector3.up*.38f,Vector3.down,out var hit,1.35f,~0,QueryTriggerInteraction.Ignore)
                && hit.collider.transform.IsChildOf(s.transform)) return s;
        }
        return null;
    }
    public void OtworzPlan()
    {
        var g=BraxChampionsGry.Gracz;
        if(Dostepny(g)!=this || !g.view) return;
        oko=g.view.transform.position; obrot=g.view.transform.rotation;
        BraxChampionsStanowisko.Wejdz(this,0);
    }
    public bool BezPanelu(int i)=>true;
    public string Tytul(int i)=>nazwa+"   ·   "+BraxTeksty.T("rejs.plan");
    public void Wstal(int i) { }
    public void Kadr(int i,Camera k,out Vector3 p,out Quaternion q) { p=oko; q=obrot; }
    public void Panel(int i,U ui)
    {
        float gap=ui.m*.67f, w=Mathf.Min(ui.ekran.width-2*ui.m,ui.s*1.45f);
        int rows=(miejsca.Length+2)/2;
        float h=Mathf.Min(ui.s*.117f,(ui.ekran.yMax-ui.gora.yMax-4*gap)/rows-gap);
        float x=ui.ekran.center.x-w*.5f,y=ui.ekran.center.y-(h+gap)*rows*.5f+ui.gora.height*.6f;
        BraxGui.Zaokraglony(new Rect(x-gap,y-gap,w+gap*2,rows*(h+gap)+gap),gap,U.Szklo);
        for(int j=0;j<=miejsca.Length;j++)
        {
            bool rejs=j==miejsca.Length;
            string key=rejs ? (stan==Stan.Port?"rejs.odplyn":"rejs.wroc"):miejsca[j].klucz;
            float col=(w+gap)*.5f;
            var r=new Rect(x+(j%2)*col,y+(j/2)*(h+gap),rejs && j%2==0?w:col-gap,h);
            if(!ui.Przycisk(r,BraxTeksty.T(key),rejs?U.Zielen:U.Granat,U.Krem,!WTrasie,rejs)) continue;
            var g=BraxChampionsGry.Gracz;
            BraxChampionsStanowisko.Wstan();
            if(!g || g.Wstrzymany || g.Martwy || g.Swimming || g.vessel || g.seat || g.championsCar || WTrasie) return;
            if(rejs) Rusz(g);
            else Odwiedz(g,miejsca[j]);
            return;
        }
    }
    // Also used by the play-mode check. Count the deck itself, ignore the passenger's own controller.
    public bool LadowanieV7(BraxGymPlayer g, Vector3 cel, out Vector3 stopy)
    {
        stopy=Vector3.zero;
        if(!g || !g.body)return false;
        var body=g.body;
        if(!Physics.Raycast(cel+Vector3.up*.46f,Vector3.down,out var hit,.96f,~0,QueryTriggerInteraction.Ignore) ||
           hit.normal.y<.78f || !hit.collider.transform.IsChildOf(transform))return false;
        stopy=hit.point+Vector3.up*.075f;
        Vector3 dol=stopy+Vector3.up*body.radius;
        Vector3 gora=stopy+Vector3.up*(body.height-body.radius);
        foreach(var c in Physics.OverlapCapsule(dol,gora,body.radius,~0,QueryTriggerInteraction.Ignore))
            if(c && c!=body && !c.transform.IsChildOf(g.transform))return false;
        return true;
    }
    bool Odwiedz(BraxGymPlayer g,Cel c)
    {
        if(!g || !g.body || !g.body.enabled)return false;
        Physics.SyncTransforms();
        if(!LadowanieV7(g,transform.TransformPoint(c.punkt),out var stopy))
        {
            BraxChampionsGry.Pokaz("Przejście chwilowo zajęte. Spróbuj ponownie.");
            return false;
        }
        g.TravelTo(stopy,transform.eulerAngles.y+c.kierunek-180f);
        return true;
    }

    bool TorWolny(float a,float b)
    {
        // The player may jump in front of a returning empty ship after calling it from the quay.
        var swimmer=BraxChampionsGry.Gracz;
        if(swimmer && swimmer.Swimming && !(swobodny && swimmer==pasazer && transform.InverseTransformPoint(swimmer.transform.position).y>metrow*1.6f))
        {
            Vector3 q=Quaternion.Inverse(transform.rotation)*(swimmer.transform.position-port)/metrow;
            if(Mathf.Abs(q.x)<polSzerokosci+1f && q.z>Mathf.Min(a,b)-polDlugosci-2f &&
                q.z<Mathf.Max(a,b)+polDlugosci+2f) return false;
        }
        foreach(var v in BraxVessel.All)
        {
            if(!v || !v.isActiveAndEnabled) continue;
            var p=Quaternion.Inverse(transform.rotation)*(v.transform.position-port)/metrow;
            float r=.5f*Mathf.Sqrt(v.length*v.length+v.width*v.width)/metrow+1.25f;
            if(Mathf.Abs(p.x)>polSzerokosci+r+4.1f) continue;
            if(p.z>=Mathf.Min(a,b)-polDlugosci-r && p.z<=Mathf.Max(a,b)+polDlugosci+r) return false;
        }
        return true;
    }
    public bool Przywolaj(BraxTrapStatku punkt)
    {
        if(!NaKotwicy || punkt!=wejdz || !punkt || BraxLinaStatku.Zajeta(transform)) return false;
        return Rusz(null);
    }
    bool Rusz(BraxGymPlayer g)
    {
        if(!trap || !bramkaKei || !bramkaBurty || WTrasie || BraxLinaStatku.Zajeta(transform)) return false;
        bool start=stan==Stan.Port;
        if(!g && start) return false;
        if(start && !PortMistrzow.SprawdzBilet(kodYachtClub,g))return false;
        if(!TorWolny(odleglosc,start?dystans:0f)) { komunikatDo=Time.unscaledTime+4f; return false; }
        if(g)
        {
            if(!g.body || !g.body.enabled) return false;
            // Settle the controller on the actual deck before locking its relative position.
            if(miejsca==null || miejsca.Length==0 || !Odwiedz(g,miejsca[0]))return false;
            g.body.Move(Vector3.down*(.30f*metrow));
            if(!g.body.isGrounded) return false;
            if(start && !PortMistrzow.Wejdz(kodYachtClub,g,false))return false;
            pozycja=transform.InverseTransformPoint(g.transform.position);
            g.MoveInput("0,0");
        }
        var nowy=GetComponent<Braxhorn.Marina.BraxPokladyV7>();
        swobodny=nowy && nowy.SolidCount==9;
        pasazer=g;
        bramkaBurty.SetActive(true); bramkaKei.SetActive(true);
        odcinek=start?dystans:odleglosc;
        uplyw=postoj=komunikatDo=0f; ostrzezenie=false;
        stan=start?Stan.Skladanie:Stan.Wraca;
        return true;
    }
    float komunikatDo;
    void Update()
    {
        if(!WTrasie || (pasazer && pasazer.Wstrzymany)) return;
        float dt=Mathf.Min(Time.deltaTime,.10f);
        if(pasazer)
        {
            var p=pasazer.transform.position;
            Vector3 local=transform.InverseTransformPoint(p)/metrow;
            bool obceSiedzenie=pasazer.seat && pasazer.seat.pokladV7!=transform;
            bool zaBurta=Mathf.Abs(local.x)>polSzerokosci+4.25f || Mathf.Abs(local.z)>polDlugosci+1.5f ||
                         local.y<1.6f || local.y>39f;
            if(pasazer.Martwy || pasazer.vessel || obceSiedzenie || pasazer.championsCar ||
               (swobodny ? zaBurta : (transform.TransformPoint(pozycja)-p).sqrMagnitude>4f))pasazer=null;
            else if(swobodny)pozycja=transform.InverseTransformPoint(p);
        }
        if(stan==Stan.Skladanie || stan==Stan.Rozkladanie)
        {
            uplyw=Mathf.Min(CzasTrapu,uplyw+dt);
            bool podnos=stan==Stan.Skladanie;
            kat=Mathf.SmoothStep(0f,1f,uplyw/CzasTrapu);
            trap.localRotation=Quaternion.Euler((podnos?kat:1f-kat)*-87f,0,0);
            if(uplyw<CzasTrapu) return;
            uplyw=0;
            if(podnos) stan=Stan.Odplywa;
            else
            {
                stan=Stan.Port; bramkaKei.SetActive(false); bramkaBurty.SetActive(false);
                pasazer=null;
            }
            return;
        }
        bool odplywa=stan==Stan.Odplywa;
        float duration=Mathf.Max(.1f,1.5f*odcinek/Predkosc);
        float next=Mathf.Min(duration,uplyw+dt);
        float d=Mathf.SmoothStep(0f,odcinek,next/duration);
        float cel=odplywa?d:odcinek-d;
        ostrzezenie=!TorWolny(odleglosc,cel);
        if(ostrzezenie)
        {
            // A craft can enter a lane after the pre-flight check. Stop at the last clear
            // position and release the passenger so they can clear it and resume the return.
            postoj+=dt;
            if(postoj<2f) return;
            komunikatDo=Time.unscaledTime+4f;
            uplyw=postoj=0f;
            if(odleglosc<=0f) { stan=Stan.Rozkladanie; ostrzezenie=false; }
            else { stan=Stan.Kotwica; pasazer=null; }
            return;
        }
        postoj=0f;
        uplyw=next; odleglosc=cel;
        transform.position=port+transform.forward*(odleglosc*metrow);
        if(pasazer)
        {
            var p=transform.TransformPoint(pozycja);
            if(!pasazer.transform.IsChildOf(transform))pasazer.transform.position=p;
        }
        Physics.SyncTransforms();
        if(uplyw<duration) return;
        uplyw=0f;
        if(odplywa) { stan=Stan.Kotwica; pasazer=null; }
        else stan=Stan.Rozkladanie;
    }
    void OnGUI()
    {
        if(!pasazer && !WTrasie && Time.unscaledTime>=komunikatDo) return;
        var a=BraxGui.BezpiecznyProstokat();
        float h=Mathf.Min(a.width,a.height)*.065f;
        var r=new Rect(a.center.x-a.width*.31f,a.y+h*.55f,a.width*.62f,h);
        string k=ostrzezenie||Time.unscaledTime<komunikatDo?"rejs.przeszkoda":stan==Stan.Skladanie?"rejs.zamyka":
            stan==Stan.Rozkladanie?"rejs.otwiera":stan==Stan.Wraca?"rejs.powrot":"rejs.trasa";
        BraxGui.Pigulka(r,BraxGui.Panel);
        BraxGui.Napis(r,BraxTeksty.T(k),BraxGui.Styl(Mathf.RoundToInt(h*.46f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
    }
}
