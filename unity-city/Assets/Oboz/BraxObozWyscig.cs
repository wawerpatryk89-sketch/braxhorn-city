using UnityEngine;

// The lane model is shared by all starters. Only the two present camp athletes
// have authored starts. Never borrow a clip baked on the other character.
[DefaultExecutionOrder(230)]
public sealed class BraxObozWyscig : MonoBehaviour, IBraxInterakcja
{
    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    public BraxObozNyxa nyxa;
    public AnimationClip startBraxa,startNyxy;
    public bool sprint;
    public float a,b,srodekZ,szerokosc,poziom;
    public int odcinki;
    const float K=BraxObozZawodnik.K;
    static BraxObozWyscig aktywny;
    public static bool Trwa=>aktywny;
    public BraxObozTorBiegu Tor=>tor??(tor=new BraxObozTorBiegu(sprint,a,b,srodekZ,szerokosc,odcinki));
    BraxObozTorBiegu tor;
    BraxObozProbaBiegowa proba;
    readonly BraxObozKadr kamera=new BraxObozKadr();
    Vector3 powrot;
    Quaternion obrot,osBraxa,osNyxy;
    bool zapis,rekord,czekaNaDotyk;
    float wynikCzas,gaz;
    string Dyscyplina=>sprint?"SPRINT":"PETLA";
    Vector3 Miejsce(BraxObozTorBiegu.Punkt p)=>new Vector3((float)p.X,poziom,(float)p.Z)*K;
    void Start()=>BraxObozPlan.ZarejestrujTor(Tor);
    void OnEnable()=>BraxInterakcje.Dodaj(this);
    void OnDisable(){BraxInterakcje.Usun(this);if(aktywny==this)Zwolnij(false);}
    public string Kontekst(Vector3 p)
    {
        if(Trwa || !gracz || !gracz.body || !gracz.ready || gracz.Paused || gracz.seat || gracz.vessel || gracz.autoGracza ||
           !brax || !brax.Gotowy || brax.Przejete || brax.Zajete || !nyxa || !nyxa.Gotowa || nyxa.Przejeta || nyxa.NaLapach ||
           !startBraxa || !startNyxy || BraxMinigra.Trwa || BraxObozWalka.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa)return "";
        // Enter from either side of the common line or from any stagger mark.
        var poz=Miejsce(Tor.Pozycja(0,0));
        if(Mathf.Abs(p.y-poz.y)>K)return "";
        if(Mathf.Abs(p.x-poz.x)<(szerokosc*3+1.6f)*K && p.x>poz.x-1.6f*K && Mathf.Abs(p.z-poz.z)<2f*K)
            return sprint?"ŚCIGAJ SIĘ · 100 M":"ŚCIGAJ SIĘ · OKRĄŻENIE";
        if(!sprint)for(int i=1;i<BraxObozTorBiegu.Pasy;i++)
            if((p-Miejsce(Tor.Pozycja(i,0))).sqrMagnitude<3.24f*K*K)return "ŚCIGAJ SIĘ · OKRĄŻENIE";
        return "";
    }
    static Quaternion UstawOs(Transform model,AnimationClip start)
    {
        start.SampleAnimation(model.gameObject,0f);
        model.localRotation=Quaternion.identity;model.localPosition=Vector3.zero;
        Transform lewa=null,prawa=null;
        foreach(var t in model.GetComponentsInChildren<Transform>(true))
        {
            if(t.name=="mixamorigLeftUpLeg")lewa=t;
            if(t.name=="mixamorigRightUpLeg")prawa=t;
        }
        if(!lewa||!prawa)return Quaternion.identity;
        var bok=model.parent.InverseTransformDirection(prawa.position-lewa.position);
        return Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.Cross(bok,Vector3.up),Vector3.forward,Vector3.up),Vector3.up);
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        if(!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        if(!nyxa.ZajmijBieg())return false;
        powrot=gracz.transform.position;obrot=gracz.transform.rotation;
        proba=new BraxObozProbaBiegowa(Tor,Random.Range(3.1f,3.75f));
        proba.FormaRywala=BraxLigaTabela.Tempo(BraxObozPlan.Liga.partner);
        kamera.Reset();zapis=rekord=czekaNaDotyk=false;wynikCzas=gaz=0f;
        aktywny=this;brax.WrocDoSwobodnegoRuchu();brax.NaStanowisku=true;gracz.body.enabled=false;
        osBraxa=UstawOs(brax.poza.transform,startBraxa);
        osNyxy=UstawOs(nyxa.poza.transform,startNyxy);
        Ustaw(0,proba.Gracz,gracz.transform,brax.poza.transform,startBraxa,osBraxa,0f);
        Ustaw(1,proba.Rywal,nyxa.transform,nyxa.poza.transform,startNyxy,osNyxy,0f);
        return true;
    }
    void Ustaw(int pas,BraxObozProbaBiegowa.Biegacz zawodnik,Transform osoba,Transform model,AnimationClip klip,Quaternion os,float dt)
    {
        var punkt=Tor.Pozycja(pas,zawodnik.Metry);
        osoba.SetPositionAndRotation(Miejsce(punkt),Quaternion.Euler(0,(float)punkt.Kat,0));
        float odStartu=zawodnik.Reakcja<0 ? -1f : (float)(proba.Czas-zawodnik.Reakcja);
        if(odStartu<8f/30f)
        {
            float czas=22f/30f*Mathf.Clamp01(((float)proba.Czas+2.2f)/1.15f)+Mathf.Max(0,odStartu);
            klip.SampleAnimation(model.gameObject,Mathf.Min(czas,klip.length));
            model.localPosition=Vector3.zero;model.localRotation=os;
        }
        else if(pas==0)brax.KrokBiegowy((float)zawodnik.Predkosc,dt);
        else nyxa.KrokBiegowy((float)zawodnik.Predkosc,dt);
    }
    public static bool Steruj(BraxGymPlayer kto,Vector2 ruch,float dt)
    {
        if(!aktywny || aktywny.gracz!=kto)return false;
        aktywny.Krok(ruch,dt);return true;
    }
    public static void Przerwij(BraxGymPlayer kto)
    {
        if(aktywny && aktywny.gracz==kto)aktywny.Zwolnij(false);
    }
    public static void Pauza(BraxGymPlayer kto)
    {
        if(aktywny && aktywny.gracz==kto && aktywny.proba.Gracz.Reakcja>=0 && aktywny.proba.Gracz.Meta<0)
            aktywny.czekaNaDotyk=true;
    }
    void Krok(Vector2 ruch,float dt)
    {
        if(!nyxa || !nyxa.isActiveAndEnabled || !nyxa.NaBiegu || !brax || !brax.poza || !nyxa.poza){Zwolnij(false);return;}
        if(gracz.Paused)return;
        gaz=Mathf.Clamp01(ruch.y);
        if(!Application.isMobilePlatform && (Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)))
            gaz=Input.GetKey(KeyCode.LeftShift)?1f:.82f;
        if(czekaNaDotyk && gaz<.12f)return;
        czekaNaDotyk=false;
        proba.Aktualizuj(dt,gaz);
        Ustaw(0,proba.Gracz,gracz.transform,brax.poza.transform,startBraxa,osBraxa,dt);
        Ustaw(1,proba.Rywal,nyxa.transform,nyxa.poza.transform,startNyxy,osNyxy,dt);
        if(proba.Gracz.Meta>=0 && !zapis)
        {
            zapis=true;
            BraxObozPlan.Wyscig(proba);
            rekord=BraxStatystyki.ZapiszCzasObozu(Dyscyplina,(float)proba.Gracz.Meta);
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxObozPlan.Bieg((float)Tor.Dystans);
            BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,sprint?2f:5f);
        }
        if(proba.Koniec||proba.Limit)
        {
            wynikCzas+=dt;
            if(wynikCzas>=4f)Zwolnij(zapis);
        }
    }
    void LateUpdate()
    {
        if(aktywny!=this)return;
        if(!gracz||!gracz.isActiveAndEnabled||!nyxa||!brax){Zwolnij(false);return;}
        if(!gracz.view||gracz.Paused)return;
        var t=gracz.transform;
        var obrys=new Bounds(t.position+Vector3.up*K,new Vector3(1.25f,2.3f,1.25f)*K);
        float start=Mathf.SmoothStep(0,1,((float)proba.Czas+.38f)/1.55f);
        var d=nyxa.transform.position-t.position;
        var blisko=Vector3.ClampMagnitude(d,(1f-start)*8f*K+start*2.25f*K);
        obrys.Encapsulate(obrys.center+blisko);
        Vector3 bok=t.right,przod=t.forward;
        Vector3 ujecie=Vector3.Lerp(sprint?przod*.68f-bok:-bok-przod*.18f,-przod-bok*.18f,start);
        kamera.Show(gracz,obrys,ujecie+Vector3.up*.44f,nyxa.transform,.64f,3.8f*K,followHeading:true);
    }
    void Zwolnij(bool meta)
    {
        if(aktywny!=this)return;
        aktywny=null;
        if(nyxa)nyxa.OddajBieg();
        if(brax){brax.NaStanowisku=false;brax.WrocDoSwobodnegoRuchu();}
        if(!gracz)return;
        if(!gracz.body)return;
        if(!meta)gracz.transform.rotation=obrot;
        gracz.TravelTo(meta?Miejsce(Tor.Pozycja(0,Tor.Dystans)):powrot);
        gracz.PrzywrocPoBiezni();
    }
    static Rect Wyjscie()
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        return new Rect(r.xMax-.49f*h,r.yMin+.035f*h,.30f*h,.088f*h);
    }
    public static bool Dotyk(Vector2 p)=>Trwa&&BraxDotyk.W(p,Wyjscie());
    void OnGUI()
    {
        if(aktywny!=this || !gracz || gracz.Paused)return;
        var safe=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(safe.height,safe.width);
        float szer=Mathf.Min(1.09f*h,safe.width-.56f*h);
        var r=new Rect(safe.xMin+.035f*h,safe.yMin+.02f*h,szer,.175f*h);
        var styl=BraxGui.Styl(Mathf.RoundToInt(.031f*h),true,TextAnchor.MiddleCenter);
        BraxGui.Pigulka(r,BraxGui.Panel);
        var bieg=proba.Gracz;var drugi=proba.Rywal;
        string stan=sprint?"100 M":"OKRĄŻENIE";
        float najlepszy=BraxStatystyki.CzasObozu(Dyscyplina);
        if(najlepszy>0f && proba.Czas<0)stan+="  ·  REKORD  "+najlepszy.ToString("0.00")+" s";
        string tekst;
        double czas=proba.Czas;
        if(czekaNaDotyk)tekst="JOYSTICK W GÓRĘ · WZNÓW";
        else if(proba.Limit)tekst="KONIEC CZASU";
        else if(proba.Koniec)
        {
            double delta=bieg.Meta-drugi.Meta;
            stan=(System.Math.Abs(delta)<.005?"REMIS":delta<0?"WYGRYWA "+BraxObozPlan.Gracz:"WYGRYWA "+BraxObozPlan.Rywal)+(rekord?"  ·  REKORD":"");
            tekst=BraxObozPlan.Gracz+"  "+bieg.Meta.ToString("0.00")+" s    "+BraxObozPlan.Rywal+"  "+drugi.Meta.ToString("0.00")+" s";
        }
        else if(proba.Falstart && czas<.65)tekst="FALSTART  ·  0,65 s KARY";
        else if(czas<0)tekst=czas< -1.25?"NA MIEJSCA  ·  PUŚĆ JOYSTICK":"GOTÓW  ·  CZEKAJ";
        else if(bieg.Reakcja<0)tekst="START!  ·  JOYSTICK W GÓRĘ";
        else
        {
            stan="TOR 1  ·  "+bieg.Metry.ToString("0")+"/"+Tor.Dystans.ToString("0")+" m  ·  "+(bieg.Meta>=0?bieg.Meta:czas).ToString("0.00")+" s";
            float roznica=(float)(bieg.Metry-drugi.Metry);
            string rada=bieg.Meta>=0?"META":bieg.Wyczerpany?"ZWOLNIJ":sprint?"PEŁNY GAZ":Tor.Dystans-bieg.Metry<85?"FINISZ":gaz>.83f?"ZWOLNIJ DO 82%":"TEMPO "+Mathf.RoundToInt(gaz*100)+"%";
            tekst=rada+"  ·  "+(drugi.Meta>=0?BraxObozPlan.Rywal+" NA MECIE":(roznica>=0?"PROWADZISZ ":"TRACISZ ")+Mathf.Abs(roznica).ToString("0.0")+" m");
        }
        BraxGui.Napis(new Rect(r.x,r.y,r.width,.062f*h),stan,styl,BraxGui.Biel);
        var maly=BraxGui.Styl(Mathf.RoundToInt(.023f*h),true,TextAnchor.MiddleCenter);
        BraxGui.Napis(new Rect(r.x+.025f*h,r.y+.057f*h,.23f*h,.044f*h),
            "REZERWA "+Mathf.RoundToInt(100f*(float)bieg.Rezerwa)+"%",maly,BraxGui.Biel);
        var bar=new Rect(r.x+.265f*h,r.y+.069f*h,r.width-.32f*h,.021f*h);
        BraxGui.Prostokat(bar,BraxGui.Ciemny);
        BraxGui.Prostokat(new Rect(bar.x,bar.y,bar.width*(float)bieg.Rezerwa,bar.height),
            czas<0 || bieg.Wyczerpany ? BraxGui.Trafienie : BraxGui.Akcent);
        BraxGui.Napis(new Rect(r.x,r.y+.096f*h,r.width,.064f*h),tekst,styl,BraxGui.Biel);
        var wyj=Wyjscie();BraxGui.Pigulka(wyj,BraxGui.Ciemny);
        BraxGui.Napis(wyj,zapis?"ZAKOŃCZ":"PRZERWIJ",styl,BraxGui.Biel);
        if(BraxDotyk.Klik(wyj))Zwolnij(zapis);
    }
}
