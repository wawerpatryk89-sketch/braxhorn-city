using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using P=BraxLigaTabela.Proba;

// The same League owns the roster, briefing and subsequent circuit. Equipment
// is borrowed from the scene, reserved once and restored before the player uses it.
public sealed partial class BraxObozLiga
{
    enum FazaZajec { Czeka, Idzie, Wchodzi, Cwiczy, Schodzi, Odpoczywa, Koniec }
    sealed class MiejsceZajec
    {
        public P proba;
        public Transform obiekt;
        public BraxObozTrainingStation stacja;
        public BraxWorek worek;
        public BraxObozWyscig bieg;
        public int pas,indeks,wlasciciel=-1;
        public Vector3 kotwica,dojscie,przod;
        public string klip;
    }
    sealed class Obwod
    {
        public FazaZajec faza;
        public readonly List<P> plan=new List<P>();
        public readonly NavMeshPath trasa=new NavMeshPath();
        public Vector3[] zakrety=Array.Empty<Vector3>();
        public int etap,zakret,cykle,trafienia,obciazenieCyklu;
        public int ustawienieRoweru,utraconePodpory;
        public Quaternion pochylenieRoweru=Quaternion.identity;
        public MiejsceZajec wstrzymanyRower;
        public float ponowRowerPo;
        public bool odchodzi;
        public float podeszwaL,podeszwaP;
        public float czas,czekanie,bezPostepu,droga,stopaOdZiemi,odleglosc,tempoDojscia;
        public Vector3 poprzednio,korekta,chwytL,chwytP,poprzedniaPiesc;
        public bool kontakt,maPiesc,skonczyl,raport,sprzetPrzygotowany,blednaPodpora;
        public MiejsceZajec miejsce;
        public Transform ciezar;
        public Vector3 ciezarStart,ciezarSrodek,ciezarOs;
        public Quaternion ciezarObrot;
        public Collider[] kolizje=Array.Empty<Collider>();
        public bool[] kolizjeStan=Array.Empty<bool>();
        public Quaternion korbaObrot,koloObrot,pedalLObrot,pedalPObrot;
        public BraxObozRuchStanowiska.Dlon lewa,prawa;
    }
    BraxObozRuchLigi[] zajecRuch;
    Obwod[] obwody;
    CharacterController[] cialaZajec;
    readonly List<MiejsceZajec> miejscaZajec=new List<MiejsceZajec>();
    NavMeshDataInstance siatkaZajec;
    bool zajeciaAktywne;
    float przypomnienieSprzetuPo;
    bool[] wZawodach;
    BraxObozRuchLigi[] ruchZawodow;
    int sprawdzonaKlatka=-1;
    int dzienZajec,edycjaZajec;
    const int WarstwyZajec=~((1<<8)|(1<<29));
    public bool ZajeciaAktywne=>zajeciaAktywne;
    public bool CwiczyNaStanowisku(int i)=>zajeciaAktywne&&obwody!=null&&i>=0&&i<obwody.Length&&
        obwody[i].faza==FazaZajec.Cwiczy&&obwody[i].miejsce!=null&&!ZawodyPrzejely(i);
    public bool GrupaPoZadaniach=>BraxObozPlan.WszyscyZadaniaWykonane;
    public bool GotowiDoSparingu=>BraxObozPlan.MoznaSparowac&&!ZbiorkaTrwa&&!ScenaDnia;
    public string StatusGotowosciDoSparingu=>GotowiDoSparingu?"CAŁA DZIESIĄTKA PO ZADANIACH · SPARINGI":BraxObozPlan.EtapDnia;
    public Transform Aktor(int i)=>i<0||i>=T.N||dom==null?null:i==gra?walka.gracz.transform:i==rywal&&!partnerSamodzielny?Partner.transform:dom[i];
    public BraxObozRuchLigi RuchZawodnika(int i)=>zajecRuch!=null&&i>=0&&i<zajecRuch.Length?zajecRuch[i]:null;
    public void Odpoczynek(int i,float dt){RuchZawodnika(i)?.Spoczynek(dt);}

    static Obwod ObwodZawodnika(BraxObozRuchLigi motion)
    {
        var state=new Obwod();
        var kosci=motion.Model.GetComponentsInChildren<Transform>(true);
        state.lewa=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigLeftHand");
        state.prawa=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigRightHand");
        var l=motion.Kosc("LeftFoot");var r=motion.Kosc("RightFoot");
        state.stopaOdZiemi=l&&r?Mathf.Max(0f,Mathf.Min(l.position.y,r.position.y)-motion.Model.parent.position.y):.1f*K;
        return state;
    }
    void PrzygotujZajecia()
    {
        zajecRuch=new BraxObozRuchLigi[T.N];obwody=new Obwod[T.N];cialaZajec=new CharacterController[T.N];wZawodach=new bool[T.N];ruchZawodow=new BraxObozRuchLigi[T.N];
        for(int i=0;i<T.N;i++)
        {
            var motion=zajecRuch[i]=new BraxObozRuchLigi(dane[i],modele[i].transform,i);
            obwody[i]=ObwodZawodnika(motion);
            var body=dom[i].GetComponent<CharacterController>();
            if(!body)body=dom[i].gameObject.AddComponent<CharacterController>();
            body.height=1.82f;body.radius=.29f;body.center=Vector3.up*.91f;
            body.stepOffset=.24f;body.skinWidth=.015f;body.slopeLimit=42f;body.enabled=false;
            cialaZajec[i]=body;dom[i].gameObject.layer=8;
        }
        DodajSiatkeZajec();ZbierzStanowiskaZajec();ZaplanujZajecia();
    }
    void DodajSiatkeZajec()
    {if(nawigacjaZajec&&!siatkaZajec.valid)siatkaZajec=NavMesh.AddNavMeshData(nawigacjaZajec);}
    void OnEnable(){if(obwody!=null)DodajSiatkeZajec();}
    void OnDisable(){if(ScenaDnia&&walka&&walka.gracz)OddajSceneDnia();ZatrzymajWalkiDnia();ZatrzymajZajecia();if(siatkaZajec.valid)siatkaZajec.Remove();}

    static bool ProbaStanowiska(string ruch,out P p)
    {
        // Only stations with a complete autonomous support/prop contract are
        // assigned here. Paired drills remain owned by their calibrated controller.
        switch(ruch)
        {
            case "ROZGRZEWKA":p=P.Rozgrzewka;return true;
            case "STOPIEN":p=P.Stopien;return true;
            case "PORECZE":p=P.Porecze;return true;
            case "BRZUSZKI":p=P.Brzuszki;return true;
            case "ROWER":p=P.Rower;return true;
            case "KETTLEBELL":p=P.Kettle;return true;
            case "FALE":p=P.Fale;return true;
            default:p=default;return false;
        }
    }
    void ZbierzStanowiskaZajec()
    {
        miejscaZajec.Clear();
        foreach(var st in GetComponentsInChildren<BraxObozTrainingStation>(true))
        {
            var program=BraxObozTrainingStation.Program(st.label);
            if(!ProbaStanowiska(program.ruch,out var p)||!st.ruchStanowiska||!st.maPunktSprzetu)continue;
            if(p==P.Rower&&!st.Naped||p==P.Fale&&!st.liny)continue;
            int count=st.stanowiska!=null&&st.stanowiska.Length>0?st.stanowiska.Length:1;
            for(int n=0;n<count;n++)
            {
                var at=count>1||st.stanowiska!=null&&st.stanowiska.Length==1?st.stanowiska[n]:st.punktSprzetu;
                var front=Vector3.ProjectOnPlane(st.kierunekSprzetu,Vector3.up).normalized;
                if(front.sqrMagnitude<.5f)continue;
                if(p==P.Kettle&&(st.rozmiary==null||n>=st.rozmiary.Length||!st.rozmiary[n]))continue;
                var approach=at;
                if(p==P.Rower||p==P.Brzuszki||p==P.Porecze)approach-=front*.75f*K;
                if(!PodlozeZajec(ref approach,p==P.Rower||p==P.Brzuszki||p==P.Porecze?st.transform:null))continue;
                miejscaZajec.Add(new MiejsceZajec{proba=p,obiekt=st.transform,stacja=st,indeks=n,
                    kotwica=at,dojscie=approach,przod=front,klip="OBOZ_"+program.ruch});
            }
        }
        workiObozu=GetComponentsInChildren<BraxWorek>(true);
        foreach(var bag in workiObozu)
        {
            bag.pauseWith=walka.gracz;
            if(!PodejscieDoWorka(bag,out var at))continue;
            miejscaZajec.Add(new MiejsceZajec{proba=P.Worki,obiekt=bag.transform,worek=bag,
                kotwica=at,dojscie=at,przod=Vector3.forward,klip="LIGHT_PUNCH"});
        }
        foreach(var race in GetComponentsInChildren<BraxObozWyscig>(true))
            for(int lane=2;lane<BraxObozTorBiegu.Pasy;lane++)
            {
                var p=race.Tor.Pozycja(lane,0);
                var at=new Vector3((float)p.X,race.poziom,(float)p.Z)*K;
                miejscaZajec.Add(new MiejsceZajec{proba=race.sprint?P.Sprint:P.Petla,obiekt=race.transform,bieg=race,pas=lane,
                    kotwica=at,dojscie=at,przod=Quaternion.Euler(0,(float)p.Kat,0)*Vector3.forward,klip="CAMP_RUN"});
            }
    }
    void ZaplanujZajecia()
    {
        dzienZajec=BraxObozPlan.Dzien;edycjaZajec=BraxObozPlan.Oboz;
        for(int i=0;i<T.N;i++)
        {
            var state=obwody[i];state.plan.Clear();state.etap=0;state.skonczyl=false;state.faza=FazaZajec.Czeka;
            state.ustawienieRoweru=0;state.wstrzymanyRower=null;
            foreach(var p in BraxObozPlan.Zadania(i))state.plan.Add(p);
            while(state.etap<state.plan.Count&&T.UkonczylProbe(i,state.plan[state.etap],dzienZajec))state.etap++;
            state.skonczyl=state.etap>=state.plan.Count;
            if(state.skonczyl)state.faza=FazaZajec.Koniec;
        }
    }
    public string Przydzial(int i)
    {
        if(obwody==null||i<0||i>=obwody.Length)return "oczekuje na plan";
        if(i==T.zawodnik)return BraxObozPlan.OpisZajec;
        if(dzienZajec!=BraxObozPlan.Dzien||edycjaZajec!=BraxObozPlan.Oboz){ZatrzymajZajecia();ZaplanujZajecia();}
        if(BraxObozPlan.DzienTurniejowy)return "rozgrzewka i walki turniejowe";
        var state=obwody[i];var names=new List<string>();
        if(state.wstrzymanyRower!=null)return "ROWER · zawodnik szuka wolnego stanowiska";
        if(state.skonczyl&&T.SparingiDzis(i,dzienZajec)>0)return "zadania wykonane · "+T.SparingiDzis(i,dzienZajec)+"/"+BraxObozPlan.WymaganeSparingi+" sparingów";
        foreach(var p in state.plan)names.Add(BraxLigaTabela.Nazwy[(int)p]);
        return names.Count>0?string.Join(" → ",names):"brak bezpiecznie podłączonego stanowiska";
    }
    public void RozdzielGrupe()
    {
        if(obwody==null)return;
        ZatrzymajZajecia();ZaplanujZajecia();zajeciaAktywne=true;
        RozpocznijSamodzielnegoPartnera();
        for(int i=0;i<T.N;i++){obwody[i].czekanie=.35f*i+BraxObozCharaktery.Dla(i).ReakcjaNaPolecenie;obwody[i].poprzednio=dom[i].position;}
    }
    public void ZatrzymajZajecia()
    {
        zajeciaAktywne=false;OddajSamodzielnegoPartnera();if(obwody==null)return;
        for(int i=0;i<obwody.Length;i++){ZwolnijSprzet(i);if(cialaZajec[i])cialaZajec[i].enabled=false;Odpoczynek(i,0f);}
    }
    public void ZwolnijZajecia(int i)
    {
        if(obwody==null||i<0||i>=obwody.Length)return;
        ZwolnijSprzet(i);cialaZajec[i].enabled=false;
        if(!obwody[i].skonczyl){obwody[i].faza=FazaZajec.Czeka;obwody[i].czekanie=1f;}
    }
    public bool ZawodyPrzejely(int i)=>wZawodach!=null&&i>=0&&i<wZawodach.Length&&wZawodach[i];
    public int[] Startujacy(BraxObozWyscig tor,int liczba)
    {
        if(obwody==null||liczba<2||liczba>T.N)return Array.Empty<int>();
        var ids=new List<int>{T.zawodnik,T.partner};
        var start=tor.Tor.Pozycja(0,0);var miejsceStartu=new Vector3((float)start.X,tor.poziom,(float)start.Z)*K;
        // The two spare running lanes may already be in use by the circuit.
        // Bring those real runners into the race before calling anyone else.
        for(int i=0;i<T.N&&ids.Count<liczba;i++)
            if(!ids.Contains(i)&&obwody[i].miejsce?.bieg==tor)ids.Add(i);
        while(ids.Count<liczba)
        {
            int best=-1;float distance=float.PositiveInfinity;
            for(int i=0;i<T.N;i++)
            {
                if(ids.Contains(i)||wZawodach[i]||!zajecRuch[i].Gotowy||!zajecRuch[i].MaKlip("OBOZ_START_BIEGU"))continue;
                float d=(Aktor(i).position-miejsceStartu).sqrMagnitude;
                if(d<distance){distance=d;best=i;}
            }
            if(best<0)return Array.Empty<int>();ids.Add(best);
        }
        return ids.ToArray();
    }
    public bool ZajmijDoBiegu(int i,out Transform aktor,out BraxObozRuchLigi motion,bool walkaNpc=false)
    {
        aktor=null;motion=null;
        if(obwody==null||i<0||i>=T.N||wZawodach[i]||ZbiorkaTrwa||wRingu&&(!walkaNpc||i==gra||i==rywal))return false;
        if(i==rywal)PrzygotujPartneraDoInterakcji();
        var rig=i==gra&&i==0?Gracz.poza.transform:i==rywal&&i==1?Partner.poza.transform:modele[i].transform;
        // A roster slot can switch between the original player/partner rig and
        // its autonomous model. Never reuse a sampler bound to a hidden rig.
        if(ruchZawodow[i]==null||ruchZawodow[i].Model!=rig)
            ruchZawodow[i]=rig==modele[i].transform?zajecRuch[i]:new BraxObozRuchLigi(dane[i],rig,i);
        motion=ruchZawodow[i];
        if(!motion.Gotowy||!motion.MaKlip("OBOZ_START_BIEGU")){motion=null;return false;}
        ZwolnijZajecia(i);wZawodach[i]=true;aktor=Aktor(i);
        if(i==rywal)Partner.ProwadzonyPrzezLige=true;
        if(rig==modele[i].transform)dom[i].gameObject.SetActive(true);
        motion.Spoczynek(0f);obwody[i].bezPostepu=obwody[i].tempoDojscia=0f;return true;
    }
    public bool DrogaDoBiegu(int i,Vector3 cel)
    {
        if(!ZawodyPrzejely(i))return false;
        var state=obwody[i];state.odleglosc=float.PositiveInfinity;state.bezPostepu=0f;
        return TrasaDo(obwody[i],Aktor(i).position,cel);
    }
    public bool BiegZablokowany(int i)=>ZawodyPrzejely(i)&&obwody[i].bezPostepu>12f;
    public bool PodejdzDoBiegu(int i, Vector3 cel, Quaternion obrot, float dt, bool pieszo=false)
    {
        if (!ZawodyPrzejely(i)) return false;
        var state = obwody[i]; var actor = Aktor(i); var motion = ruchZawodow[i];
        var target = state.zakret < state.zakrety.Length ? state.zakrety[state.zakret] : cel;
        var delta = Vector3.ProjectOnPlane(target - actor.position, Vector3.up);
        // Complete the descent before accepting the porch waypoint. A
        // loose radius alone permits turning back into the post/door.
        bool naStarcie=!ScenaDnia&&BraxObozWyscig.Trwa&&state.zakret>=state.zakrety.Length;
        float promienCelu=pieszo?.035f:naStarcie?.018f:.12f;
        if (delta.magnitude < promienCelu * K && Mathf.Abs(target.y - actor.position.y) < .26f * K)
        {
            if (state.zakret < state.zakrety.Length) { state.zakret++; state.odleglosc = float.PositiveInfinity; return false; }
            if (Mathf.Abs(cel.y - actor.position.y) < .12f * K)
            {
                state.tempoDojscia=0f;
                actor.rotation = Quaternion.RotateTowards(actor.rotation, obrot, 220f * dt);
                UstawDoBiegu(i, actor.position, actor.rotation); motion.Spoczynek(dt);
                return Quaternion.Angle(actor.rotation, obrot) < 2f;
            }
        }
        float speed = pieszo ? Mathf.Clamp(motion.ChodMs, .85f, 1.8f) : Mathf.Clamp(motion.BiegMs, 2.4f, 3.2f);
        // Let the body face the travel direction before translating. Slow at
        // a destination, not at every corner returned by NavMesh.
        var kierunek=delta.sqrMagnitude>1e-10f?Quaternion.LookRotation(delta):actor.rotation;
        float kat=Quaternion.Angle(actor.rotation,kierunek);
        if(kat>55f)
        {
            state.tempoDojscia=0f;
            UstawDoBiegu(i,actor.position,Quaternion.RotateTowards(actor.rotation,kierunek,215f*dt));
            motion.Spoczynek(dt);return false;
        }
        if(state.zakret>=state.zakrety.Length)
            speed=Mathf.Min(speed,Mathf.Sqrt(8f*delta.magnitude/K));
        speed*=Mathf.Lerp(1f,.25f,kat/55f);
        state.tempoDojscia=Mathf.MoveTowards(state.tempoDojscia,speed,(pieszo?3.3f:5.4f)*dt);
        var step = delta.normalized * Mathf.Min(delta.magnitude, state.tempoDojscia * K * dt, .15f * K);
        bool blocked = !WolnyKrokDojscia(i,step,out var next,out int blokuje,out string powod);
        // A replan sees buildings but not the athletes (layer 8). If two
        // routes cross in the open, walk round the blocking person. Inside
        // the cabin or canteen we keep the single-file centreline.
        // The second fighter may need to pass the first one on the mat.
        if(blocked && blokuje>=0 && step.sqrMagnitude>1e-10f &&
            (ScenaDnia && !OdcinekDomku(i) && !WStolowce(i) && state.bezPostepu>=.05f ||
             !ScenaDnia && state.bezPostepu>=.2f && (ZawodnikWalczy(i)||oczekujaNaWalke[i]) ||
             !ScenaDnia && BraxObozWyscig.Trwa && state.bezPostepu>=.2f))
        {
            var doOsoby=Vector3.ProjectOnPlane(Aktor(blokuje).position-actor.position,Vector3.up).normalized;
            var bok=Vector3.Cross(Vector3.up,doOsoby);
            // Prefer forward progress. In a head-on encounter both pass on
            // their own right. A wall or a second person may rule that out.
            if(Vector3.Dot(bok,step.normalized)<-.05f)bok=-bok;
            for(int proba=0;proba<2;proba++)
            {
                var obejscie=bok*(proba==0?step.magnitude:-step.magnitude);
                if(obejscie.sqrMagnitude<1e-10f ||
                    !WolnyKrokDojscia(i,obejscie,out var obok,out _,out _))continue;
                next=obok;step=obejscie;blocked=false;break;
            }
        }
        if (!blocked)
        {
            var rotation = step.sqrMagnitude > 1e-10f ? Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(step), 360f * dt) : actor.rotation;
            UstawDoBiegu(i, next, rotation);
            motion.Ruch(dt > 0f ? step.magnitude / (K * dt) : 0f, dt);
        }
        else
        {
            state.tempoDojscia=0f;motion.Spoczynek(dt);
            if(ScenaDnia&&state.bezPostepu>=2f)RaportPostoju(i,powod??"kontakt kapsuły",target);
        }
        float left = Vector3.ProjectOnPlane(target - Aktor(i).position, Vector3.up).magnitude;
        state.bezPostepu = left < state.odleglosc - .02f * K * dt ? 0f : state.bezPostepu + dt; state.odleglosc = left;
        return false;
    }
    bool WolnyKrokDojscia(int i,Vector3 step,out Vector3 next,out int blokuje,out string powod)
    {
        var actor=Aktor(i);var state=obwody[i];
        blokuje=-1;next=actor.position+step;
        bool blocked = !PodlozeZajec(ref next);
        powod = blocked ? "podłoże" : null;
        // Sample where the leading foot/capsule reaches the riser. Sampling
        // only at the root leaves a capsule permanently caught before stairs.
        var lead = next + step.normalized * (.30f * K);
        if (!blocked && PodlozeZajec(ref lead) && lead.y > next.y) next.y = lead.y;
        // On descent the centre crosses the edge before the rear of the
        // capsule. Keep the previous floor only while it still supports the
        // heel. Reject a real drop and never climb onto furniture this way.
        if (!blocked && next.y < actor.position.y && actor.position.y-next.y <= .25f*K)
        {
            float drop = (actor.position.y-next.y)/K;
            float heelReach = Mathf.Sqrt(Mathf.Max(0f,.29f*.29f-Mathf.Pow(.372f-drop,2)))+.025f;
            var heel = next-step.normalized*(heelReach*K);
            if (drop>.065f && PodlozeZajec(ref heel) && Mathf.Abs(heel.y-actor.position.y)<.01f*K)
                next.y=heel.y;
        }
        float rise = next.y - actor.position.y;
        if (Mathf.Abs(rise) > .25f * K) {blocked = true;powod="wysokość stopnia";}
        float radius = .29f * K;
        Vector3 low = actor.position + Vector3.up * .36f * K, high = actor.position + Vector3.up * 1.5f * K;
        float lift = Mathf.Max(0f, rise);
        if (!blocked && lift > .001f * K)
        {
            blocked = Physics.CapsuleCast(low, high, radius, Vector3.up, lift, WarstwyZajec, QueryTriggerInteraction.Ignore);
            if(blocked)powod="brak miejsca nad stopniem";
        }
        if (!blocked && step.sqrMagnitude > 1e-10f)
        {
            blocked = Physics.CapsuleCast(low + Vector3.up * lift, high + Vector3.up * lift, radius,
                step.normalized, out var hitStep, step.magnitude, WarstwyZajec, QueryTriggerInteraction.Ignore);
            if(blocked)powod=hitStep.collider.name;
        }
        if (!blocked)
            blocked = Physics.CheckCapsule(next + Vector3.up * .36f * K, next + Vector3.up * 1.5f * K,
                radius * .98f, WarstwyZajec, QueryTriggerInteraction.Ignore);
        if(blocked && powod==null && ScenaDnia && state.bezPostepu>=2f && !opisanoPostoj[i])
        {
            var overlap=Physics.OverlapCapsule(next+Vector3.up*.36f*K,next+Vector3.up*1.5f*K,
                radius*.98f,WarstwyZajec,QueryTriggerInteraction.Ignore);
            if(overlap.Length>0)powod=overlap[0].name;
        }
        for (int j = 0; j < T.N && !blocked; j++)
        {
            var other = Aktor(j); if (j == i || !other || !other.gameObject.activeInHierarchy) continue;
            blocked = Vector3.ProjectOnPlane(other.position - next, Vector3.up).sqrMagnitude < .64f * .64f * K * K && Mathf.Abs(other.position.y - next.y) < K;
            if(blocked){blokuje=j;powod=BraxLigaTabela.Imiona[j];}
        }
        return !blocked;
    }
    public void UstawDoBiegu(int i,Vector3 position,Quaternion rotation)
    {
        if(!ZawodyPrzejely(i))return;
        Aktor(i).SetPositionAndRotation(position,rotation);
        if(i==gra&&i!=0||i==rywal&&i!=1)dom[i].SetPositionAndRotation(position,rotation);
        miejsca[i]=position;kierunki[i]=rotation;
    }
    public void OddajPoBiegu(int i,bool ukonczyl=false)
    {
        if(!ZawodyPrzejely(i))return;
        var actor=Aktor(i);miejsca[i]=actor.position;kierunki[i]=actor.rotation;
        ruchZawodow[i].Spoczynek(0f);wZawodach[i]=false;
        if(i==rywal&&!ScenaDnia)Partner.ProwadzonyPrzezLige=false;
        var state=obwody[i];
        if(ukonczyl&&T.UkonczylProbe(i,P.Petla,dzienZajec)&&state.etap<state.plan.Count&&state.plan[state.etap]==P.Petla)
        {state.etap++;state.skonczyl=state.etap>=state.plan.Count;}
        ZwolnijZajecia(i);
    }
    public void Zajecia(int i,float dt)
    {
        if(obwody==null||i<0||i>=T.N)return;
        if(sprawdzonaKlatka!=Time.frameCount)
        {
            sprawdzonaKlatka=Time.frameCount;
            // Obsada can select someone who was carrying a weight. Release it
            // even when LateUpdate no longer calls this method for that slot.
            if(zajeciaAktywne&&!partnerSamodzielny&&Time.time>=partnerWrocPo&&!wRingu&&!ScenaDnia&&!BraxObozWyscig.Trwa&&!BraxMinigra.Trwa&&!Partner.Przejeta&&!Partner.NaLapach&&!Partner.WDrodze)RozpocznijSamodzielnegoPartnera();
            for(int j=0;j<T.N;j++)if(j==gra||j==rywal&&!partnerSamodzielny)ZwolnijZajecia(j);
        }
        if(wZawodach[i])return;
        if(i==gra||i==rywal&&!partnerSamodzielny){ZwolnijSprzet(i);cialaZajec[i].enabled=false;return;}
        var state=obwody[i];var actor=dom[i];var motion=zajecRuch[i];
        if(!zajeciaAktywne||ZbiorkaTrwa||!motion.Gotowy||state.skonczyl){Odpoczynek(i,dt);return;}
        if(dzienZajec!=BraxObozPlan.Dzien||edycjaZajec!=BraxObozPlan.Oboz){ZatrzymajZajecia();return;}
        if(state.miejsce!=null&&ZajetePrzezGracza(state.miejsce))
        {
            // Start yielding before the player reaches the interaction radius.
            // Never change a prop already held by the player's minigame.
            OddajStanowisko(i,2f);
        }
        switch(state.faza)
        {
            case FazaZajec.Czeka:
                if(state.wstrzymanyRower!=null&&(Time.time>=state.ponowRowerPo||ZajetePrzezGracza(state.wstrzymanyRower)))
                {
                    // WybierzMiejsce nadal wymaga opuszczenia strefy przez gracza.
                    state.wstrzymanyRower=null;state.ustawienieRoweru=0;
                }
                Odpoczynek(i,dt);state.czekanie-=dt;
                if(state.czekanie<=0f){state.czekanie=1.4f+BraxObozCharaktery.Dla(i).ReakcjaNaPolecenie;if(WybierzMiejsce(i))state.faza=FazaZajec.Idzie;}
                break;
            case FazaZajec.Idzie:
                if(IdzTrasa(i,dt))
                {
                    var kierunek=Quaternion.LookRotation(state.miejsce.przod);
                    actor.rotation=Quaternion.RotateTowards(actor.rotation,kierunek,240f*dt);
                    if(Quaternion.Angle(actor.rotation,kierunek)>1f){Odpoczynek(i,dt);break;}
                    if(!PrzygotujCwiczenie(i)){BladRoweru(i);ZwolnijSprzet(i);state.czekanie=3f;state.faza=FazaZajec.Czeka;break;}
                    state.czas=0f;state.faza=FazaZajec.Wchodzi;
                }
                else if(state.bezPostepu>8f)
                {if(!state.raport){state.raport=true;Debug.LogWarning("LIGA · brak bezpiecznego dojścia: "+BraxLigaTabela.Imiona[i]);}ZwolnijSprzet(i);state.czekanie=4f;state.faza=FazaZajec.Czeka;}
                break;
            case FazaZajec.Wchodzi:
                state.czas+=dt;
                if(state.miejsce.bieg||state.miejsce.worek){Odpoczynek(i,dt);}
                else ProbkujStanowisko(i,0f,dt,Mathf.SmoothStep(0,1,Mathf.Clamp01(state.czas/.7f)));
                if(state.czas>=.7f){state.czas=0;state.faza=FazaZajec.Cwiczy;}
                break;
            case FazaZajec.Cwiczy:
                if(Cwicz(i,dt)){state.faza=FazaZajec.Schodzi;state.czas=0;}
                if(state.blednaPodpora)
                {
                    if(!state.raport){state.raport=true;Debug.LogWarning("LIGA · nieosiągalna podpora sprzętu: "+BraxLigaTabela.Imiona[i]+" / "+state.miejsce.proba);}
                    BladRoweru(i);ZwolnijSprzet(i);Odpoczynek(i,dt);state.czekanie=4f;state.faza=FazaZajec.Czeka;
                }
                break;
            case FazaZajec.Schodzi:
                state.czas+=dt;Odpoczynek(i,dt);
                modele[i].transform.localPosition+=actor.InverseTransformVector(state.korekta)*(1f-Mathf.SmoothStep(0,1,Mathf.Clamp01(state.czas/.7f)));
                if(state.czas>=.7f)
                {
                    if(state.etap<state.plan.Count&&T.UkonczylProbe(i,state.plan[state.etap],dzienZajec))state.etap++;
                    OddajStanowisko(i,5f);
                }
                break;
            case FazaZajec.Odpoczywa:
                if(state.odchodzi)state.odchodzi=!IdzTrasa(i,dt);
                else Odpoczynek(i,dt);
                state.czekanie-=dt;
                if(state.czekanie<=0f){state.skonczyl=state.etap>=state.plan.Count&&state.plan.Count>0;state.faza=state.skonczyl?FazaZajec.Koniec:FazaZajec.Czeka;}
                break;
            default:Odpoczynek(i,dt);break;
        }
        miejsca[i]=actor.position;kierunki[i]=actor.rotation;
    }
    // Rezerwacja znika od razu. Ciało zawodnika także musi zwolnić
    // dojście, nawet gdy za chwilę czeka on na obiad albo sparing.
    void OddajStanowisko(int i,float odpoczynek)
    {
        var state=obwody[i];var slot=state.miejsce;
        ZwolnijSprzet(i);
        state.czekanie=odpoczynek;state.faza=FazaZajec.Odpoczywa;
        state.odchodzi=false;
        if(slot==null||!slot.stacja)return;
        var start=dom[i].position;
        if(Vector3.ProjectOnPlane(start-slot.dojscie,Vector3.up).sqrMagnitude>1.6f*1.6f*K*K)return;
        state.odleglosc=float.PositiveInfinity;state.bezPostepu=0f;
        // Pierwszy wybór to bok, poza osią następnego dojścia. Jeżeli
        // oba boki są zajęte, wracamy swoją drogą w kierunku początku bloku.
        var bok=Vector3.Cross(Vector3.up,slot.przod);
        for(int n=0;n<2;n++)
        {
            var cel=slot.dojscie+bok*((n==0?1.85f:-1.85f)*K);
            if(!WolnyKrokDojscia(i,Vector3.ProjectOnPlane(cel-start,Vector3.up),out var ziemia,out _,out _))continue;
            bool wolny=true;
            foreach(var inne in miejscaZajec)
                if(inne!=slot&&inne.stacja&&Vector3.ProjectOnPlane(inne.dojscie-ziemia,Vector3.up).sqrMagnitude<1.2f*1.2f*K*K)
                {wolny=false;break;}
            if(!wolny)continue;
            state.zakrety=new[]{ziemia};state.zakret=0;
            state.odchodzi=true;return;
        }
        state.odchodzi=TrasaDo(i,state.poprzednio);
    }
    static readonly float[] RozstawRoweru={.29f,.245f,.335f};
    void BladRoweru(int i)
    {
        var state=obwody[i];
        if(state.miejsce?.proba!=P.Rower||++state.ustawienieRoweru<RozstawRoweru.Length)return;
        state.wstrzymanyRower=state.miejsce;
        state.ponowRowerPo=Time.time+25f;state.ustawienieRoweru=0;
        Debug.LogWarning("LIGA · brak podparcia na rowerze po zmianach chwytu · "+T.Imie(i),state.miejsce.stacja);
        Debug.LogWarning("OBOZ_ROWER zawodnik="+T.Imie(i)+" maskaPodpor="+state.utraconePodpory);
    }
    bool WybierzMiejsce(int i)
    {
        var state=obwody[i];if(state.etap>=state.plan.Count)return false;
        while(state.etap<state.plan.Count&&T.UkonczylProbe(i,state.plan[state.etap],dzienZajec))state.etap++;
        if(state.etap>=state.plan.Count){state.skonczyl=true;state.faza=FazaZajec.Koniec;return false;}
        P proba=state.plan[state.etap];
        // The oval belongs to the shared 4+4+2 heats, never an invisible solo run.
        if(proba==P.Petla||!BraxObozPlan.MoznaWykonacProbe(i,proba))return false;
        bool blokujeGracz=false;
        for(int n=0;n<miejscaZajec.Count;n++)
        {
            var slot=miejscaZajec[(n+i*3)%miejscaZajec.Count];
            if(slot.stacja&&!slot.stacja.isActiveAndEnabled)continue;
            if(slot.proba!=(proba==P.Technika?P.Worki:proba)||slot.wlasciciel>=0||!slot.obiekt||!slot.obiekt.gameObject.activeInHierarchy||!zajecRuch[i].MaKlip(slot.klip))continue;
            if(proba==P.Rower&&state.wstrzymanyRower!=null&&slot.obiekt==state.wstrzymanyRower.obiekt)continue;
            bool shared=false;
            foreach(var other in miejscaZajec)if(other.wlasciciel>=0&&(other.obiekt==slot.obiekt&&(slot.proba==P.Fale||slot.proba==P.Rower)))shared=true;
            if(shared)continue;
            if(ZajetePrzezGracza(slot))
            {
                // Only a waiting athlete with a reachable, otherwise free
                // station can ask the player to move. Try alternatives first.
                if(!blokujeGracz&&slot.stacja&&slot.stacja.isActiveAndEnabled&&walka&&walka.gracz&&!walka.gracz.Paused&&
                    !walka.gracz.BlokadaObozu&&!walka.gracz.seat&&!Gracz.Przejete&&!BraxMinigra.Trwa&&
                    !BraxObozWyscig.Trwa&&!BraxObozCwiczenie.Trwa&&!BraxObozWahadlo.Trwa&&
                    Time.time>=przypomnienieSprzetuPo&&T.UkonczylProbe(T.zawodnik,proba,dzienZajec)&&
                    TrasaDo(i,slot.dojscie))blokujeGracz=true;
                continue;
            }
            if(slot.worek&&!UstawOdlegloscWorka(i,slot))continue;
            if(!TrasaDo(i,slot.dojscie))continue;
            slot.wlasciciel=i;state.miejsce=slot;state.czas=state.droga=state.bezPostepu=state.tempoDojscia=0;state.cykle=state.trafienia=0;state.kontakt=false;state.maPiesc=false;
            state.sprzetPrzygotowany=state.blednaPodpora=false;state.odleglosc=float.PositiveInfinity;state.obciazenieCyklu=0;
            return true;
        }
        if(blokujeGracz)
        {
            przypomnienieSprzetuPo=Time.time+12f;
            BraxSport.Pokaz("ODEJDŹ OD SPRZĘTU · "+T.Imie(i)+" CZEKA",3f);
        }
        return false;
    }
    bool ZajetePrzezGracza(MiejsceZajec slot)
    {
        if(!walka||!walka.gracz)return true;
        if(slot.bieg&&BraxObozWyscig.TorZajety(slot.bieg))return true;
        var p=walka.gracz.transform.position;
        return Vector3.ProjectOnPlane(p-slot.dojscie,Vector3.up).sqrMagnitude<Mathf.Pow(3.25f*K,2f)&&Mathf.Abs(p.y-slot.dojscie.y)<2f*K;
    }
    public static bool PodejscieDoWorka(BraxWorek bag,out Vector3 at)
    {
        // The transform is the ceiling hook. dol is already in world units.
        at=bag.transform.position-Vector3.up*bag.dol+Vector3.back*1.05f*K;
        return PodlozeZajec(ref at);
    }
    static bool PodlozeZajec(ref Vector3 p,Transform pomin=null)
    {
        if(pomin)
        {
            float distance=float.PositiveInfinity;Vector3 floor=p;bool found=false;
            foreach(var contact in Physics.RaycastAll(p+Vector3.up*1.5f*K,Vector3.down,4f*K,WarstwyZajec,QueryTriggerInteraction.Ignore))
            {
                if(contact.transform.IsChildOf(pomin)||contact.normal.y<.82f||contact.distance>=distance)continue;
                floor=contact.point;distance=contact.distance;found=true;
            }
            if(!found)return false;p.y=floor.y+.012f*K;return true;
        }
        if(!Physics.Raycast(p+Vector3.up*1.5f*K,Vector3.down,out var hit,4f*K,WarstwyZajec,QueryTriggerInteraction.Ignore)||hit.normal.y<.82f)return false;
        p.y=hit.point.y+.012f*K;return true;
    }
    bool UstawOdlegloscWorka(int i,MiejsceZajec slot)
    {
        var motion=zajecRuch[i];var hand=motion.Kosc("LeftHandMiddle1");if(!hand)return false;
        var actor=dom[i];var saved=actor.rotation;actor.rotation=Quaternion.LookRotation(slot.przod);
        float reach=0f,length=motion.Dlugosc(slot.klip);
        for(int s=0;s<=16;s++)
        {
            motion.Odtworz(slot.klip,length*s/16f,1f,false);
            reach=Mathf.Max(reach,Vector3.Dot(hand.position-actor.position,slot.przod));
        }
        actor.rotation=saved;motion.Spoczynek(1f);
        if(reach<.3f*K)return false;
        var at=slot.worek.transform.position-Vector3.up*slot.worek.dol-
            slot.przod*(reach+slot.worek.promien-.035f*K);
        if(!PodlozeZajec(ref at))return false;
        slot.dojscie=slot.kotwica=at;return true;
    }
    static bool ChwytSprzetu(MiejsceZajec slot,Vector3 oczekiwany,out Vector3 chwyt)
    {
        chwyt=oczekiwany;float best=.28f*K;bool found=false;
        var ignored=new HashSet<Collider>();
        foreach(var geometry in slot.stacja.GetComponentsInChildren<BraxObozEquipmentGeometry>(true))
            if(geometry.floorSupport)ignored.Add(geometry.floorSupport);
        var directions=new[]{Vector3.up,Vector3.down,slot.przod,-slot.przod,
            Vector3.Cross(Vector3.up,slot.przod),Vector3.Cross(slot.przod,Vector3.up)};
        foreach(var collider in slot.stacja.GetComponentsInChildren<Collider>(true))
        {
            if(!collider.enabled||collider.isTrigger||ignored.Contains(collider))continue;
            foreach(var direction in directions)
            {
                var ray=new Ray(oczekiwany+direction*.32f*K,-direction);
                if(!collider.Raycast(ray,out var hit,.64f*K))continue;
                float d=Vector3.Distance(hit.point,oczekiwany);
                if(d>=best)continue;
                chwyt=hit.point;best=d;found=true;
            }
        }
        return found;
    }
    bool TrasaDo(int i,Vector3 goal)
    {
        return TrasaDo(obwody[i],dom[i].position,goal);
    }
    bool TrasaDo(Obwod state,Vector3 start,Vector3 goal)
    {
        if(NavMesh.SamplePosition(start,out var a,.65f*K,NavMesh.AllAreas)&&NavMesh.SamplePosition(goal,out var b,.65f*K,NavMesh.AllAreas)&&
            Mathf.Abs(a.position.y-start.y)<.4f*K&&Mathf.Abs(b.position.y-goal.y)<.4f*K&&
            NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,state.trasa)&&state.trasa.status==NavMeshPathStatus.PathComplete)
        {state.zakrety=state.trasa.corners;state.zakret=state.zakrety.Length>1?1:0;return state.zakrety.Length>0;}
        var d=goal-start;d.y=0;
        if(d.sqrMagnitude<.01f){state.zakrety=new[]{goal};state.zakret=0;return true;}
        if(Physics.CapsuleCast(start+Vector3.up*.35f*K,start+Vector3.up*1.5f*K,.30f*K,d.normalized,d.magnitude,WarstwyZajec,QueryTriggerInteraction.Ignore))return false;
        state.zakrety=new[]{goal};state.zakret=0;return true;
    }
    bool IdzTrasa(int i,float dt)
    {
        var state=obwody[i];var actor=dom[i];
        if(state.zakret>=state.zakrety.Length){Odpoczynek(i,dt);return true;}
        var goal=state.zakrety[state.zakret];var d=Vector3.ProjectOnPlane(goal-actor.position,Vector3.up);
        if(d.magnitude<.18f*K&&Mathf.Abs(goal.y-actor.position.y)<.5f*K){state.zakret++;state.odleglosc=float.PositiveInfinity;return state.zakret>=state.zakrety.Length;}
        float speed=Mathf.Clamp(zajecRuch[i].ChodMs,.8f,1.8f);
        if(d.sqrMagnitude>1e-8f)
        {
            var kierunek=Quaternion.LookRotation(d);
            if(Quaternion.Angle(actor.rotation,kierunek)>55f)
            {
                actor.rotation=Quaternion.RotateTowards(actor.rotation,kierunek,270f*dt);
                state.tempoDojscia=0f;Odpoczynek(i,dt);return false;
            }
        }
        if(state.zakret==state.zakrety.Length-1)speed=Mathf.Min(speed,Mathf.Sqrt(5f*Mathf.Max(.04f,d.magnitude/K-.18f)));
        state.tempoDojscia=Mathf.MoveTowards(state.tempoDojscia,speed,3.3f*dt);
        KrokZajec(i,d.normalized*Mathf.Min(d.magnitude,state.tempoDojscia*K*dt,.15f*K),dt,true);
        float left=Vector3.ProjectOnPlane(goal-actor.position,Vector3.up).magnitude;
        state.bezPostepu=left<state.odleglosc-.02f*K*dt?0f:state.bezPostepu+dt;
        state.odleglosc=left;
        return false;
    }
    float KrokZajec(int i,Vector3 step,float dt,bool dojscie=false)
    {
        var actor=dom[i];var before=actor.position;
        for(int j=0;j<T.N;j++)
        {
            var other=Aktor(j);if(j==i||!other||!other.gameObject.activeInHierarchy)continue;
            if(Mathf.Abs(other.position.y-before.y)>=K)continue;
            var doRywala=Vector3.ProjectOnPlane(other.position-before,Vector3.up);
            float poKroku=(doRywala-step).sqrMagnitude;
            // Pozwól się rozsunąć, gdy wyjście ze sprzętu zaczyna się blisko innej osoby.
            if(poKroku>=.68f*.68f*K*K||poKroku>doRywala.sqrMagnitude)continue;
            if(dojscie&&obwody[i].bezPostepu>=.2f&&doRywala.sqrMagnitude>1e-8f)
            {
                // Przy spotkaniu czołowym każdy ustępuje na własną prawą stronę.
                // Przejście bokiem sprawdza też podłoże, sprzęt i pozostałą ósemkę.
                var bok=Vector3.Cross(Vector3.up,doRywala.normalized)*step.magnitude;
                if(WolnyKrokDojscia(i,bok,out _,out _,out _)){step=bok;break;}
                if(WolnyKrokDojscia(i,-bok,out _,out _,out _)){step=-bok;break;}
            }
            Odpoczynek(i,dt);return 0f;
        }
        var body=cialaZajec[i];if(!body.enabled)body.enabled=true;
        body.Move(step+Vector3.down*(2f*K*dt));
        float moved=Vector3.ProjectOnPlane(actor.position-before,Vector3.up).magnitude;
        if(moved>.0001f&&step.sqrMagnitude>1e-8f)actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(step),300f*dt);
        zajecRuch[i].Ruch(dt>0f?moved/(K*dt):0f,dt);return moved;
    }
    bool PrzygotujCwiczenie(int i)
    {
        var state=obwody[i];var slot=state.miejsce;var motion=zajecRuch[i];
        state.utraconePodpory=0;
        state.korekta=Vector3.zero;dom[i].rotation=Quaternion.LookRotation(slot.przod);
        if(slot.bieg||slot.worek)return true;
        if(!motion.Odtworz(slot.klip,0f,1f)||!state.lewa.Gotowa||!state.prawa.Gotowa)return false;
        var left=motion.Kosc("LeftFoot");var right=motion.Kosc("RightFoot");var hip=motion.Kosc("Hips");
        if(!left||!right||!hip)return false;
        Vector3 support=(left.position+right.position)*.5f;support.y=Mathf.Min(left.position.y,right.position.y)-state.stopaOdZiemi;
        if(slot.proba==P.Porecze)support=(state.lewa.Srodek(.040f)+state.prawa.Srodek(.040f))*.5f;
        else if(slot.proba==P.Rower||slot.proba==P.Brzuszki)support=hip.position-Vector3.up*.08f*K;
        state.korekta=slot.kotwica-support;
        if(state.korekta.magnitude>2.5f*K)return false;
        state.chwytL=state.lewa.nadgarstek.position+state.korekta;state.chwytP=state.prawa.nadgarstek.position+state.korekta;
        if(slot.proba==P.Porecze)
        {
            if(!ChwytSprzetu(slot,state.lewa.Srodek(.04f)+state.korekta,out var l)||
               !ChwytSprzetu(slot,state.prawa.Srodek(.04f)+state.korekta,out var r))return false;
            state.chwytL+=l-(state.lewa.Srodek(.04f)+state.korekta);
            state.chwytP+=r-(state.prawa.Srodek(.04f)+state.korekta);
        }
        if(slot.proba==P.Kettle)
        {
            // The mesh-size index is the same index used by the player's load
            // picker. Only its actual mass is read; no invented NPC score.
            state.obciazenieCyklu=new BraxObozObciazenie("KETTLEBELL",slot.indeks,0f,0f,100f).Wartosc;
            if(state.obciazenieCyklu<=0)return false;
            state.ciezar=slot.stacja.rozmiary[slot.indeks];
            var r=state.ciezar.GetComponentInChildren<Renderer>();if(!r)return false;
            state.ciezarStart=state.ciezar.position;state.ciezarObrot=state.ciezar.rotation;
            state.ciezarSrodek=r.bounds.center;state.ciezarSrodek.y=r.bounds.max.y-.0125f*K;
            state.ciezarOs=r.bounds.size.x>r.bounds.size.z?Vector3.right:Vector3.forward;
            state.kolizje=state.ciezar.GetComponentsInChildren<Collider>(true);state.kolizjeStan=new bool[state.kolizje.Length];
            for(int k=0;k<state.kolizje.Length;k++){state.kolizjeStan[k]=state.kolizje[k].enabled;state.kolizje[k].enabled=false;}
        }
        if(slot.proba==P.Rower)
        {
            if(!PrzygotujRower(state)||!DopasujRower(state,motion))return false;
            var st=slot.stacja;state.korbaObrot=st.korba.localRotation;state.koloObrot=st.kolo.localRotation;
            state.pedalLObrot=st.pedalL.localRotation;state.pedalPObrot=st.pedalP.localRotation;
            state.obciazenieCyklu=(st.Wybor.Rower?st.Wybor:st.Opcja(0)).Wartosc;
        }
        state.sprzetPrzygotowany=true;
        motion.Spoczynek(1f);return true;
    }
    bool Cwicz(int i,float dt)
    {
        var state=obwody[i];var slot=state.miejsce;var motion=zajecRuch[i];state.czas+=dt;
        if(slot.bieg)
        {
            float speed=Mathf.Clamp(motion.BiegMs,2.5f,4.5f);float next=Mathf.Min((float)slot.bieg.Tor.Dystans,state.droga+speed*dt);
            var point=slot.bieg.Tor.Pozycja(slot.pas,next);
            var target=new Vector3((float)point.X,slot.bieg.poziom,(float)point.Z)*K;
            var delta=Vector3.ProjectOnPlane(target-dom[i].position,Vector3.up);
            float moved=KrokZajec(i,Vector3.ClampMagnitude(delta,speed*K*dt),dt);
            state.droga=Mathf.Min(next,state.droga+moved/K);
            state.bezPostepu=moved>.02f*K*dt?0f:state.bezPostepu+dt;
            if(state.bezPostepu>8f){state.blednaPodpora=true;return false;}
            if(state.droga+0.1f<(float)slot.bieg.Tor.Dystans)return false;
            BraxObozPlan.ZapiszProbe(i,slot.proba,Mathf.RoundToInt(state.czas*100f));return T.UkonczylProbe(i,slot.proba,dzienZajec);
        }
        if(slot.worek)
        {
            float length=Mathf.Max(.5f,motion.Dlugosc(slot.klip));float cycle=length+.55f;
            int current=Mathf.FloorToInt(state.czas/cycle);float t=state.czas-current*cycle;
            if(current!=state.cykle){state.cykle=current;state.kontakt=false;state.maPiesc=false;}
            if(t<length)
            {
                motion.Odtworz(slot.klip,t,dt,false);var hand=motion.Kosc("LeftHandMiddle1");
                if(hand&&!state.kontakt&&state.maPiesc)
                {
                    var movement=hand.position-state.poprzedniaPiesc;
                    if(movement.sqrMagnitude>1e-7f&&Physics.SphereCast(state.poprzedniaPiesc,.045f*K,movement.normalized,out var hit,movement.magnitude,WarstwyZajec,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<BraxWorek>()==slot.worek)
                    {state.kontakt=slot.worek.StrikeFromNpc(dom[i].position,dom[i].forward);if(state.kontakt)state.trafienia++;}
                }
                if(hand){state.poprzedniaPiesc=hand.position;state.maPiesc=true;}
            }
            else motion.Odtworz("CAMP_GUARD",t,dt);
            if(state.trafienia<20)
            {
                if(current>state.trafienia+10){state.blednaPodpora=true;return false;}
                return false;
            }
            var zadanie=state.plan[state.etap];
            BraxObozPlan.ZapiszProbe(i,zadanie,100);return T.UkonczylProbe(i,zadanie,dzienZajec);
        }
        var program=BraxObozTrainingStation.Program(slot.stacja.label);float period=Mathf.Max(.5f,program.praca+program.powrot);
        float fraction=Mathf.Repeat(state.czas,period)/period;
        state.cykle=Mathf.Min(program.cykle,Mathf.FloorToInt(state.czas/period));
        ProbkujStanowisko(i,motion.Dlugosc(slot.klip)*fraction,dt,1f);
        if(state.blednaPodpora)return false;
        if(state.czas<period*program.cykle)return false;
        // Use the held mesh's mass / the bike's current resistance, and only
        // complete supported cycles. An aborted pose never reaches this score.
        int wynik=state.obciazenieCyklu>0?state.obciazenieCyklu*state.cykle:
            BraxLigaTabela.Procent(slot.proba)?Mathf.RoundToInt(100f*state.cykle/program.cykle):state.cykle;
        BraxObozPlan.ZapiszProbe(i,slot.proba,wynik);
        return T.UkonczylProbe(i,slot.proba,dzienZajec);
    }
    void ProbkujStanowisko(int i,float time,float dt,float blend)
    {
        var state=obwody[i];var slot=state.miejsce;if(slot==null)return;
        var motion=zajecRuch[i];
        if(!motion.Odtworz(slot.klip,time,dt)&&slot.proba==P.Rower){state.blednaPodpora=true;return;}
        modele[i].transform.localPosition+=dom[i].InverseTransformVector(state.korekta)*blend;
        if(slot.proba==P.Porecze&&blend>=1f)
        {if(!ProwadzReke(i,"Left",state.chwytL)||!ProwadzReke(i,"Right",state.chwytP))state.blednaPodpora=true;}
        if(state.ciezar)
        {
            var wrist=state.prawa.Srodek(.013f);
            var rot=Quaternion.FromToRotation(state.ciezarOs,state.prawa.Os);
            state.ciezar.SetPositionAndRotation(Vector3.Lerp(state.ciezarStart,wrist+rot*(state.ciezarStart-state.ciezarSrodek),blend),Quaternion.Slerp(state.ciezarObrot,rot*state.ciezarObrot,blend));
        }
        if(slot.proba==P.Fale&&blend>=1f)slot.stacja.liny.Grip(state.lewa.Srodek(.023f),state.prawa.Srodek(.023f),dt);
        if(slot.proba==P.Rower&&blend>=1f)
        {
            float phase=time/Mathf.Max(.01f,motion.Dlugosc(slot.klip));
            if(!PodparcieRoweru(state,motion,phase))state.blednaPodpora=true;
        }
    }
    static bool PrzygotujRower(Obwod state)
    {
        var slot=state.miejsce;var st=slot.stacja;
        if(!st||!st.Naped||!state.lewa.Gotowa||!state.prawa.Gotowa)return false;
        var l=st.pedalL.GetComponent<MeshFilter>();var r=st.pedalP.GetComponent<MeshFilter>();
        if(!l||!r||!l.sharedMesh||!r.sharedMesh)return false;
        state.podeszwaL=l.sharedMesh.bounds.max.y;
        state.podeszwaP=r.sharedMesh.bounds.max.y;
        // Oś chwytu z BraxObozSilownia.Bike, w układzie ramy. Sprawdzamy
        // obecność gumy na obu uchwytach, nie trafienie promieniem z luźnej dłoni.
        float x=RozstawRoweru[state.ustawienieRoweru];
        state.chwytL=st.transform.TransformPoint(new Vector3(-x,1.317f,.45f));
        state.chwytP=st.transform.TransformPoint(new Vector3(x,1.317f,.45f));
        return ChwytSprzetu(slot,state.chwytL,out var lewy)&&Vector3.Distance(lewy,state.chwytL)<=.03f*K&&
               ChwytSprzetu(slot,state.chwytP,out var prawy)&&Vector3.Distance(prawy,state.chwytP)<=.03f*K;
    }
    // Rezerwę na ruch korby dodajemy wyłącznie w płaszczyźnie obrotu.
    static float ObnizenieRoweru(float noga,float bok,float przod,float pion,float promien)
    {
        float zasieg=noga*.992f;
        float kwadrat=zasieg*zasieg-bok*bok;
        if(kwadrat<=0f)return float.PositiveInfinity;
        float r=Mathf.Sqrt(kwadrat)-promien;
        if(r<Mathf.Abs(przod))return float.PositiveInfinity;
        return Mathf.Max(0f,pion-Mathf.Sqrt(Mathf.Max(0f,r*r-przod*przod)));
    }
    const int ProbkiKorby=48;
    static bool DopasujNoge(Obwod state,BraxObozRuchLigi motion,string side,Transform pedal,float top,
        Quaternion faza,float[] obnizenia)
    {
        var a=motion.Kosc(side+"UpLeg");var b=motion.Kosc(side+"Leg");
        var c=motion.Kosc(side+"Foot");var toe=motion.Kosc(side+"ToeBase");
        if(!a||!b||!c||!toe)return false;
        var st=state.miejsce.stacja;
        // UstawKorbe obraca ramię i kontruje platformę. Oblicz tę samą pozycję
        // bez obracania sprzętu ani zmiany licznika w czasie dopasowania.
        var ramie=Vector3.Scale(st.korba.localScale,pedal.localPosition);
        var wychylenie=st.korba.parent.TransformVector(faza*ramie);
        var platforma=st.korba.position+wychylenie+pedal.TransformVector(Vector3.up*top);
        float luk=Vector3.ProjectOnPlane(wychylenie,st.transform.right).magnitude*(1f-Mathf.Cos(Mathf.PI/ProbkiKorby));
        var cel=CelKostki(c,toe,platforma,state.stopaOdZiemi);
        var delta=a.position+state.korekta-cel;
        float noga=Vector3.Distance(a.position,b.position)+Vector3.Distance(b.position,c.position);
        float bok=Vector3.Dot(delta,st.transform.right),przod=Vector3.Dot(delta,st.transform.forward);
        for(int krok=0;krok<obnizenia.Length;krok++)
        {
            // Pomiędzy próbkami zostaw zapas na odchylenie łuku od cięciwy.
            float dol=ObnizenieRoweru(noga,bok,przod+krok*.005f*K,delta.y,luk);
            obnizenia[krok]=Mathf.Max(obnizenia[krok],dol);
        }
        return true;
    }
    static bool DopasujRower(Obwod state,BraxObozRuchLigi motion)
    {
        var st=state.miejsce.stacja;
        var spine=motion.Kosc("Spine");
        if(!spine)return false;
        var poczatek=state.korekta;
        // Raz na wejście. Nie poruszaj miednicą i plecami w takt kolejnych prób IK.
        (Vector3 srodek,Vector3 odcinek,float zasieg) Pomiar(string side,BraxObozRuchStanowiska.Dlon d)
        {
            var a=motion.Kosc(side+"Arm");var b=motion.Kosc(side+"ForeArm");
            if(!a||!b)return default;
            float dlugosc=Vector3.Distance(a.position,b.position)+Vector3.Distance(b.position,d.nadgarstek.position);
            var odcinek=a.position-spine.position-(d.nadgarstek.position-d.Srodek(.024f));
            return (spine.position,odcinek,dlugosc*.997f);
        }
        bool Siega((Vector3 srodek,Vector3 odcinek,float zasieg) reka,Vector3 uchwyt,Quaternion obrot)
        {
            var punkt=reka.srodek+state.korekta+obrot*reka.odcinek;
            return reka.zasieg>0f&&Vector3.Distance(punkt,uchwyt)<=reka.zasieg;
        }
        // Biodra, przodostopie, barki i nadgarstki pracują w oryginalnym
        // klipie. Sam zasięg przy nieruchomej pozie zerowej zawodził już przy 1/48.
        var lewa=new (Vector3 srodek,Vector3 odcinek,float zasieg)[ProbkiKorby];
        var prawa=new (Vector3 srodek,Vector3 odcinek,float zasieg)[ProbkiKorby];
        var obnizenia=new float[8];
        string klip=state.miejsce.klip;
        float czas=motion.Dlugosc(klip);
        if(!(czas>0f)||!st.korba.parent)return false;
        // Od końca do początku, żeby zawodnik rozpoczynał w fazie zerowej.
        for(int k=ProbkiKorby-1;k>=0;k--)
        {
            float t=k/(float)ProbkiKorby;
            if(!motion.Odtworz(klip,czas*t))return false;
            var faza=Quaternion.AngleAxis(t*360f,Vector3.right);
            if(!DopasujNoge(state,motion,"Left",st.pedalL,state.podeszwaL,faza,obnizenia)||
               !DopasujNoge(state,motion,"Right",st.pedalP,state.podeszwaP,faza,obnizenia))return false;
            lewa[k]=Pomiar("Left",state.lewa);prawa[k]=Pomiar("Right",state.prawa);
        }
        // Nos siodełka biegnie do z=-0,301 m od z=-0,340 m punktu odniesienia.
        // Spróbuj pozycji bardziej z przodu zamiast przecinać siedzisko (wys. 0,840 m).
        for(int krok=0;krok<obnizenia.Length;krok++)
        {
            state.korekta=poczatek+st.transform.forward*(krok*.005f*K);
            float dol=obnizenia[krok];
            if(!(dol>=0f&&dol<=.15f*K))continue;
            state.korekta-=Vector3.up*dol;
            for(int kat=0;kat<=18;kat++)
            {
                var obrot=Quaternion.AngleAxis(kat,st.transform.right);
                bool obie=true;
                for(int k=0;k<ProbkiKorby;k++)
                    if(!Siega(lewa[k],state.chwytL,obrot)||!Siega(prawa[k],state.chwytP,obrot))
                    {obie=false;break;}
                if(!obie)continue;
                state.pochylenieRoweru=obrot;
                return true;
            }
        }
        state.korekta=poczatek;
        return false;
    }
    static bool PodparcieRoweru(Obwod state,BraxObozRuchLigi motion,float phase)
    {
        var st=state.miejsce.stacja;
        if(!st||!st.Naped)return false;
        st.UstawKorbe(phase,state.cykle);
        var spine=motion.Kosc("Spine");
        if(!spine)return false;
        spine.rotation=state.pochylenieRoweru*spine.rotation;
        var l=state.chwytL+state.lewa.nadgarstek.position-state.lewa.Srodek(.024f);
        var p=state.chwytP+state.prawa.nadgarstek.position-state.prawa.Srodek(.024f);
        state.utraconePodpory=0;
        if(!ProwadzKonczyne(motion,"LeftArm","LeftForeArm","LeftHand",l))state.utraconePodpory|=1;
        if(!ProwadzKonczyne(motion,"RightArm","RightForeArm","RightHand",p))state.utraconePodpory|=2;
        if(!ProwadzNoge(motion,"Left",st.pedalL.TransformPoint(Vector3.up*state.podeszwaL),state.stopaOdZiemi))state.utraconePodpory|=4;
        if(!ProwadzNoge(motion,"Right",st.pedalP.TransformPoint(Vector3.up*state.podeszwaP),state.stopaOdZiemi))state.utraconePodpory|=8;
        return state.utraconePodpory==0;
    }
    static bool ProwadzNoge(BraxObozRuchLigi motion,string side,Vector3 platforma,float podeszwa)
    {
        var kostka=motion.Kosc(side+"Foot");var palce=motion.Kosc(side+"ToeBase");
        if(!kostka||!palce)return false;
        return ProwadzKonczyne(motion,side+"UpLeg",side+"Leg",side+"Foot",CelKostki(kostka,palce,platforma,podeszwa));
    }
    static Vector3 CelKostki(Transform kostka,Transform palce,Vector3 platforma,float podeszwa)
        =>platforma+Vector3.up*podeszwa-Vector3.ProjectOnPlane(palce.position-kostka.position,Vector3.up);
#if UNITY_EDITOR
    // Wyłącznie dla odizolowanych kopii sprzętu i aktora w edytorze.
    // Weryfikuje tę samą kinematykę, bez planu, nagród i sesji gracza.
    public static string SprawdzObrotRoweru(BraxObozTrainingStation st,BraxObozRuchLigi motion)
    {
        const string klip="OBOZ_ROWER";
        if(!motion.Gotowy||motion.Dlugosc(klip)<=0f)return "brak pełnego klipu";
        var state=ObwodZawodnika(motion);
        var front=Vector3.ProjectOnPlane(st.kierunekSprzetu,Vector3.up).normalized;
        var kotwica=st.stanowiska!=null&&st.stanowiska.Length>0?st.stanowiska[0]:st.punktSprzetu;
        var slot=state.miejsce=new MiejsceZajec{stacja=st,przod=front,kotwica=kotwica,proba=P.Rower,klip=klip};
        var actor=motion.Model.parent;
        actor.SetPositionAndRotation(kotwica-front*.75f*K-Vector3.up*K,Quaternion.LookRotation(slot.przod));
        if(!motion.Odtworz(klip,0f)||!motion.Kosc("Hips"))return "brak pozy na siodełku";
        state.korekta=kotwica+Vector3.up*.08f*K-motion.Kosc("Hips").position;
        if(state.korekta.magnitude>2.5f*K)return "poza zasięgiem siodełka";
        var poczatek=state.korekta;
        int ostatnia=-1,maska=0;
        string problem="brak chwytu kierownicy lub platformy";
        for(state.ustawienieRoweru=0;state.ustawienieRoweru<RozstawRoweru.Length;state.ustawienieRoweru++)
        {
            state.korekta=poczatek;
            if(!motion.Odtworz(klip,0f)||!PrzygotujRower(state))continue;
            if(!DopasujRower(state,motion)){problem="poza zakresem dopasowania nóg lub ramion";continue;}
            const int n=48;
            for(int k=0;k<=n;k++)
            {
                float phase=k/(float)n;
                if(!motion.Odtworz(klip,motion.Dlugosc(klip)*phase))return "brak próbki "+k;
                motion.Model.position+=state.korekta;
                if(!PodparcieRoweru(state,motion,phase)){ostatnia=k;maska=state.utraconePodpory;break;}
                if(k==n)return null;
            }
        }
        return ostatnia<0?problem:"utrata podparcia w fazie "+ostatnia+"/48 · maska "+maska+
            " (1 lewa dłoń, 2 prawa dłoń, 4 lewa stopa, 8 prawa stopa)";
    }
#endif
    bool ProwadzReke(int i,string side,Vector3 target)
    {return ProwadzKonczyne(zajecRuch[i],side+"Arm",side+"ForeArm",side+"Hand",target);}
    static bool ProwadzKonczyne(BraxObozRuchLigi motion,string a,string b,string c,Vector3 target)
    {
        var start=motion.Kosc(a);var elbow=motion.Kosc(b);var end=motion.Kosc(c);
        if(!start||!elbow||!end)return false;var rotation=end.rotation;
        float reach=Vector3.Distance(start.position,elbow.position)+Vector3.Distance(elbow.position,end.position);
        if(Vector3.Distance(start.position,target)>reach*.999f)return false;
        BraxObozPosilek.Ustaw(start,elbow,end,target,elbow.position-start.position);end.rotation=rotation;
        return Vector3.Distance(end.position,target)<.035f*K;
    }
    void ZwolnijSprzet(int i)
    {
        if(obwody==null||i<0||i>=obwody.Length)return;var state=obwody[i];var slot=state.miejsce;
        if(state.ciezar){state.ciezar.SetPositionAndRotation(state.ciezarStart,state.ciezarObrot);state.ciezar=null;}
        for(int n=0;n<state.kolizje.Length;n++)if(state.kolizje[n])state.kolizje[n].enabled=state.kolizjeStan[n];
        state.kolizje=Array.Empty<Collider>();state.kolizjeStan=Array.Empty<bool>();
        if(slot!=null)
        {
            if(state.sprzetPrzygotowany&&slot.proba==P.Fale&&slot.stacja&&slot.stacja.liny)slot.stacja.liny.Release();
            if(state.sprzetPrzygotowany&&slot.proba==P.Rower&&slot.stacja&&slot.stacja.Naped)
            {
                var st=slot.stacja;st.korba.localRotation=state.korbaObrot;st.kolo.localRotation=state.koloObrot;
                st.pedalL.localRotation=state.pedalLObrot;st.pedalP.localRotation=state.pedalPObrot;
            }
            if(slot.wlasciciel==i)slot.wlasciciel=-1;
        }
        state.miejsce=null;state.korekta=Vector3.zero;state.sprzetPrzygotowany=false;
    }
}
