using UnityEngine;

// The oval has exactly the four lanes built in the scene. Every starter owns
// a native start/run sampler; the player supplies alternating left/right taps.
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
    public static bool NaprzemienneSterowanie=>aktywny&&!aktywny.sprint&&aktywny.proba!=null&&aktywny.proba.MaGracza;
    public static bool TorZajety(BraxObozWyscig obiekt)=>aktywny==obiekt;
    BraxObozLiga Liga=>nyxa&&nyxa.walka?nyxa.walka.liga:null;
    public BraxObozTorBiegu Tor=>tor??(tor=new BraxObozTorBiegu(sprint,a,b,srodekZ,szerokosc,odcinki));
    BraxObozTorBiegu tor;
    BraxObozProbaBiegowa proba;
    BraxObozPlan.ProbaTreningowa punktacja;
    BraxLigaTabela.Proba Konkurencja=>sprint?BraxLigaTabela.Proba.Sprint:BraxLigaTabela.Proba.Petla;
    readonly BraxObozKadr kamera=new BraxObozKadr();
    Vector3 powrot;
    Quaternion obrot,osBraxa,osNyxy;
    bool zapis,rekord,czekaNaDotyk;
    int partnerZObwodu=-1;
    int odnotowaneMety;
    float wynikCzas,gaz,potwierdzPrzerwanieDo;
    BraxObozRuchLigi[] ruchyStarterow;
    Transform[] aktorzyStarterow;
    int[] numeryStarterow;
    bool zbieranie;
    bool seriaPlanu;
    public bool SeriaPlanu=>aktywny==this&&seriaPlanu;
    int naMiejscu;
    float czasZbiorki,bladRytmu,blyskLewy,blyskPrawy;
    string Dyscyplina=>sprint?"SPRINT":"PETLA";
    Vector3 Miejsce(BraxObozTorBiegu.Punkt p)=>new Vector3((float)p.X,poziom,(float)p.Z)*K;
    void Start()=>BraxObozPlan.ZarejestrujTor(Tor);
    void OnEnable()=>BraxInterakcje.Dodaj(this);
    void OnDisable(){BraxInterakcje.Usun(this);if(aktywny==this)Zwolnij(false);}
    public string Kontekst(Vector3 p)
    {
        if(Trwa || !gracz || !gracz.body || !gracz.ready || gracz.Paused || gracz.seat || gracz.vessel || gracz.autoGracza ||
           !brax || !brax.Gotowy || brax.Przejete || brax.Zajete || !nyxa || !nyxa.isActiveAndEnabled || !nyxa.Gotowa || nyxa.NaLapach ||
           (sprint && Liga ? !Liga.PartnerDostepnyDoSprintu : nyxa.Przejeta) ||
           sprint&&(!startBraxa || !startNyxy) || !sprint&&(!Liga||Liga.ZbiorkaTrwa) || BraxMinigra.Trwa || BraxObozWalka.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa)return "";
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
        bool punktowana=BraxObozPlan.MoznaZapisacProbe(BraxObozPlan.Liga.zawodnik,Konkurencja);
        if(BraxObozInstrukcja.Przed(this,gracz,sprint?BraxObozInstrukcja.Typ.Sprint:BraxObozInstrukcja.Typ.Okrazenie,
            ()=>Wykonaj(gracz.transform.position),punktowana))return true;
        if(punktowana&&!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        var tabela=BraxObozPlan.Liga;
        var uczestnicy=sprint?new[]{tabela.zawodnik,tabela.partner}:Liga.Startujacy(this,BraxObozTorBiegu.Pasy);
        return RozpocznijBieg(uczestnicy,null,false);
    }
    public bool RozpocznijSerieDnia(int numer)
    {
        if(sprint||Trwa||!Liga||Liga.ScenaDnia||!gracz||!gracz.ready||gracz.Paused||!brax.Gotowy||!nyxa.Gotowa)return false;
        var seria=BraxObozHarmonogram.SeriaBiegu(BraxObozPlan.Dzien,numer);
        var ids=new int[seria.Length];var pasy=new int[seria.Length];
        for(int i=0;i<seria.Length;i++){ids[i]=seria[i].uczestnik;pasy[i]=seria[i].pas;}
        bool graczStartuje=System.Array.IndexOf(ids,BraxObozPlan.Liga.zawodnik)>=0;
        if(graczStartuje&&BraxObozInstrukcja.Przed(this,gracz,BraxObozInstrukcja.Typ.Okrazenie,()=>RozpocznijSerieDnia(numer)))return true;
        return RozpocznijBieg(ids,pasy,true);
    }
    bool RozpocznijBieg(int[] uczestnicy,int[] pasy,bool plan)
    {
        numeryStarterow=uczestnicy;
        if(numeryStarterow==null||numeryStarterow.Length<2||numeryStarterow.Length>BraxObozTorBiegu.Pasy)
        {BraxSport.Pokaz("BRAK KOMPLETU ZAWODNIKÓW Z ANIMACJĄ STARTU",3f);return true;}
        if(sprint && Liga)
        {
            if(!Liga.PartnerDostepnyDoSprintu)return false;
            if(nyxa.ProwadzonyPrzezLige)
            {
                partnerZObwodu=numeryStarterow[1];
                Liga.PrzygotujPartneraDoInterakcji();
            }
        }
        if(!nyxa.ZajmijBieg()){WznowObwodPartnera();return false;}
        powrot=gracz.transform.position;obrot=gracz.transform.rotation;
        seriaPlanu=plan;
        punktacja=new BraxObozPlan.ProbaTreningowa(Konkurencja);
        int graczNaStarcie=System.Array.IndexOf(numeryStarterow,BraxObozPlan.Liga.zawodnik);
        proba=new BraxObozProbaBiegowa(Tor,3f,numeryStarterow,pasy,graczNaStarcie);
        foreach(var biegacz in proba.Starterzy)
        {
            biegacz.Forma=BraxLigaTabela.Tempo(biegacz.Uczestnik);
            // A resumed 4/4/2 heat keeps the finishers already saved for
            // today. Only the missing athletes can post another result.
            if(seriaPlanu && BraxObozPlan.Liga.UkonczylProbe(biegacz.Uczestnik,BraxLigaTabela.Proba.Petla,BraxObozPlan.Dzien))
                biegacz.WynikZapisany=true;
        }
        odnotowaneMety=0;potwierdzPrzerwanieDo=0f;
        kamera.Reset();zapis=rekord=czekaNaDotyk=false;wynikCzas=gaz=czasZbiorki=bladRytmu=0f;naMiejscu=0;
        aktywny=this;brax.WrocDoSwobodnegoRuchu();brax.NaStanowisku=true;gracz.body.enabled=false;
        if(sprint)
        {
            osBraxa=UstawOs(brax.poza.transform,startBraxa);
            osNyxy=UstawOs(nyxa.poza.transform,startNyxy);
            Ustaw(0,proba.Gracz,gracz.transform,brax.poza.transform,startBraxa,osBraxa,0f);
            Ustaw(1,proba.Rywal,nyxa.transform,nyxa.poza.transform,startNyxy,osNyxy,0f);
        }
        else
        {
            zbieranie=true;ruchyStarterow=new BraxObozRuchLigi[numeryStarterow.Length];aktorzyStarterow=new Transform[numeryStarterow.Length];
            for(int i=0;i<numeryStarterow.Length;i++)
            {
                if(Liga.ZajmijDoBiegu(numeryStarterow[i],out aktorzyStarterow[i],out ruchyStarterow[i])&&
                   Liga.DrogaDoBiegu(numeryStarterow[i],Miejsce(Tor.Pozycja(proba.Starterzy[i].Pas,0))))continue;
                Zwolnij(false);BraxSport.Pokaz("BRAK BEZPIECZNEGO DOJŚCIA LUB WŁASNEGO STARTU ZAWODNIKA",3.5f);return true;
            }
        }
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
        if(aktywny.proba.MaGracza)aktywny.Krok(ruch,dt);return true;
    }
    void Update()
    {if(aktywny==this&&proba!=null&&!proba.MaGracza)Krok(Vector2.zero,Mathf.Min(Time.deltaTime,.05f));}
    public static void Przerwij(BraxGymPlayer kto)
    {
        if(aktywny && aktywny.gracz==kto)aktywny.Zwolnij(false);
    }
    public static void Pauza(BraxGymPlayer kto)
    {
        if(aktywny&&aktywny.gracz==kto&&aktywny.proba.MaGracza&&!aktywny.proba.Limit&&aktywny.proba.Gracz.Reakcja>=0&&aktywny.proba.Gracz.Meta<0)
        {
            aktywny.czekaNaDotyk=true;
            if(!aktywny.sprint)aktywny.proba.WyzerujRytm();
        }
    }
    public void Impuls(int strona)
    {
        if(aktywny!=this||proba==null||!gracz||strona<0||strona>1||sprint||zbieranie||gracz.Paused||!proba.MaGracza||proba.Gracz.Meta>=0)return;
        if(proba.Impuls(strona))
        {
            czekaNaDotyk=false;
            if(strona==0)blyskLewy=Time.unscaledTime+.13f;else blyskPrawy=Time.unscaledTime+.13f;
        }
        else bladRytmu=Time.unscaledTime+.45f;
    }
    void UstawStartera(int pas,float dt)
    {
        var biegacz=proba.Starterzy[pas];var punkt=Tor.Pozycja(biegacz.Pas,biegacz.Metry);
        Liga.UstawDoBiegu(numeryStarterow[pas],Miejsce(punkt),Quaternion.Euler(0,(float)punkt.Kat,0));
        var motion=ruchyStarterow[pas];
        float odStartu=biegacz.Reakcja<0?-1f:(float)(proba.Czas-biegacz.Reakcja);
        if(odStartu<8f/30f)
        {
            float czas=22f/30f*Mathf.Clamp01(((float)proba.Czas+2.2f)/1.15f)+Mathf.Max(0,odStartu);
            motion.Odtworz("OBOZ_START_BIEGU",czas,dt,false);
        }
        else motion.Ruch((float)biegacz.Predkosc,dt);
    }
    bool ZbierzStarterow(float dt)
    {
        if(!Liga){Zwolnij(false);return false;}
        czasZbiorki+=dt;naMiejscu=0;
        for(int i=0;i<numeryStarterow.Length;i++)
        {
            var punkt=Tor.Pozycja(proba.Starterzy[i].Pas,0);
            if(Liga.PodejdzDoBiegu(numeryStarterow[i],Miejsce(punkt),Quaternion.Euler(0,(float)punkt.Kat,0),dt))naMiejscu++;
            if(!Liga.BiegZablokowany(numeryStarterow[i])&&czasZbiorki<150f)continue;
            Zwolnij(false);BraxSport.Pokaz("DOJŚCIE NA START ZABLOKOWANE · SPRÓBUJ PONOWNIE",3f);return false;
        }
        if(naMiejscu<numeryStarterow.Length)return false;
        zbieranie=false;kamera.Reset();return true;
    }
    void Krok(Vector2 ruch,float dt)
    {
        if(!nyxa||!nyxa.isActiveAndEnabled||!nyxa.NaBiegu||!brax||!brax.poza||!nyxa.poza){Zwolnij(false);return;}
        if(gracz.Paused)return;
        if(!sprint)
        {
            if(zbieranie){ZbierzStarterow(dt);return;}
            if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Impuls(0);
            if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Impuls(1);
            if(czekaNaDotyk)return;
            // Joystick never changes lane or pace in the oval rhythm task.
            proba.Aktualizuj(dt,0);
            for(int i=0;i<proba.Starterzy.Length;i++)UstawStartera(i,dt);
        }
        else
        {
            gaz=Mathf.Clamp01(ruch.y);
            if(!Application.isMobilePlatform&&(Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)))
                gaz=Input.GetKey(KeyCode.LeftShift)?1f:.82f;
            if(czekaNaDotyk&&gaz<.12f)return;
            czekaNaDotyk=false;proba.Aktualizuj(dt,gaz);
            Ustaw(0,proba.Gracz,gracz.transform,brax.poza.transform,startBraxa,osBraxa,dt);
            Ustaw(1,proba.Rywal,nyxa.transform,nyxa.poza.transform,startNyxy,osNyxy,dt);
        }
        // Persist each measured finish, including NPC-only heats and a
        // partner who crossed the line before the player.
        int naMecie=0;
        foreach(var b in proba.Starterzy)if(b.Meta>0)naMecie++;
        if(naMecie>odnotowaneMety)
        {
            odnotowaneMety=naMecie;
            bool metaGracza=proba.MaGracza&&proba.Gracz.Meta>0&&!zapis;
            bool nowaMeta=metaGracza&&!proba.Gracz.WynikZapisany;
            if(metaGracza)zapis=true; // Także w próbie bez punktów czekamy na resztę.
            if(punktacja.Punktowana)BraxObozPlan.Wyscig(proba);
            // Plan potwierdza przyjęcie nowej mety, także po sprawdzeniu pary.
            // Powtórka przerwanej serii zachowuje już opłacone wyniki.
            if(nowaMeta&&proba.Gracz.WynikZapisany)
            {
                rekord=BraxStatystyki.ZapiszCzasObozu(Dyscyplina,(float)proba.Gracz.Meta);
                BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
                BraxObozPlan.Bieg((float)Tor.Dystans);
                BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,sprint?2f:5f);
            }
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
        var t=proba.MaGracza?gracz.transform:aktorzyStarterow!=null&&aktorzyStarterow.Length>0?aktorzyStarterow[0]:gracz.transform;
        var obrys=new Bounds(t.position+Vector3.up*K,new Vector3(1.25f,2.3f,1.25f)*K);
        float start=zbieranie?1f:Mathf.SmoothStep(0,1,((float)proba.Czas+.38f)/1.55f);
        var d=nyxa.transform.position-t.position;
        var blisko=Vector3.ClampMagnitude(d,(1f-start)*8f*K+start*2.25f*K);
        obrys.Encapsulate(obrys.center+blisko);
        if(!sprint&&!zbieranie&&aktorzyStarterow!=null)
            for(int i=0;i<aktorzyStarterow.Length;i++)
                if(aktorzyStarterow[i])obrys.Encapsulate(t.position+Vector3.up*K+
                    Vector3.ClampMagnitude(aktorzyStarterow[i].position-t.position,((1f-start)*26f+start*3f)*K));
        Vector3 bok=t.right,przod=t.forward;
        Vector3 ujecie=Vector3.Lerp(sprint?przod*.68f-bok:-bok-przod*.18f,-przod-bok*.18f,start);
        kamera.Show(gracz,obrys,ujecie+Vector3.up*.44f,nyxa.transform,.64f,3.8f*K,followHeading:true);
    }
    void WznowObwodPartnera()
    {
        if(partnerZObwodu>=0 && Liga)Liga.WznowPartneraPoSprincie(partnerZObwodu);
        partnerZObwodu=-1;
    }
    void Zwolnij(bool meta)
    {
        if(aktywny!=this)return;
        aktywny=null;
        if(proba!=null&&punktacja.Punktowana)BraxObozPlan.Wyscig(proba);
        if(!sprint&&Liga&&numeryStarterow!=null)
            for(int i=0;i<numeryStarterow.Length;i++)Liga.OddajPoBiegu(numeryStarterow[i],proba.Starterzy[i].Meta>=0);
        if(nyxa)nyxa.OddajBieg(sprint);
        WznowObwodPartnera();
        if(brax){brax.NaStanowisku=false;brax.WrocDoSwobodnegoRuchu();}
        zbieranie=false;ruchyStarterow=null;aktorzyStarterow=null;
        if(!gracz||!gracz.body)return;
        if(!meta)gracz.transform.rotation=obrot;
        // A cancelled oval leaves everyone where they actually reached. The
        // circuit resumes with a new safe path, rather than teleporting across it.
        if(sprint)gracz.TravelTo(meta?Miejsce(Tor.Pozycja(0,Tor.Dystans)):powrot);
        else gracz.body.enabled=true;
        gracz.PrzywrocPoBiezni();
    }
    static Rect Wyjscie()
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        return new Rect(r.xMax-.49f*h,r.yMin+.035f*h,.30f*h,.088f*h);
    }
    static Rect KrokPrzycisk(int strona)
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        float width=.35f*h;
        return new Rect(strona==0?r.xMin+.065f*h:r.xMax-.065f*h-width,r.yMax-.285f*h,width,.19f*h);
    }
    public static bool Dotyk(Vector2 p)=>Trwa&&(BraxDotyk.W(p,Wyjscie())||
        NaprzemienneSterowanie&&(BraxDotyk.W(p,KrokPrzycisk(0))||BraxDotyk.W(p,KrokPrzycisk(1))));
    bool CzekamyNaMete=>(zapis||!proba.MaGracza&&odnotowaneMety>0)&&!proba.Koniec&&!proba.Limit;
    bool Potwierdzenie=>CzekamyNaMete&&Time.unscaledTime<potwierdzPrzerwanieDo;
    string Oczekiwanie=>Potwierdzenie?"PRZERWAĆ BIEG POZOSTAŁYCH?":
        "META · CZEKAJ NA POZOSTAŁYCH · "+odnotowaneMety+"/"+proba.Starterzy.Length;
    void RysujWyjscie(GUIStyle styl)
    {
        var wyj=Wyjscie();BraxGui.Pigulka(wyj,BraxGui.Ciemny);
        string napis=CzekamyNaMete?(Potwierdzenie?"POTWIERDŹ":"AWARYJNIE"):
            proba.Koniec||proba.Limit?"ZAKOŃCZ":"PRZERWIJ";
        BraxGui.Napis(wyj,napis,styl,BraxGui.Biel);
        if(!BraxDotyk.Klik(wyj))return;
        if(CzekamyNaMete&&!Potwierdzenie){potwierdzPrzerwanieDo=Time.unscaledTime+3f;return;}
        Zwolnij(zapis);
    }
    void RysujOkrazenie(Rect safe,float h)
    {
        float width=Mathf.Min(1.12f*h,safe.width-.56f*h);
        var r=new Rect(safe.xMin+.035f*h,safe.yMin+.02f*h,width,.205f*h);
        var styl=BraxGui.Styl(Mathf.RoundToInt(.031f*h),true,TextAnchor.MiddleCenter);
        var maly=BraxGui.Styl(Mathf.RoundToInt(.023f*h),true,TextAnchor.MiddleCenter);
        var player=proba.Gracz;double czas=proba.Czas;
        BraxGui.Pigulka(r,BraxGui.Panel);
        string stan=proba.MaGracza?"OKRĄŻENIE · TWÓJ PAS "+(player.Pas+1):"SERIA POZOSTAŁYCH ZAWODNIKÓW";
        string rada;
        if(zbieranie)rada="ZAWODNICY IDĄ NA START · "+naMiejscu+" / "+proba.Starterzy.Length;
        else if(CzekamyNaMete)rada=Oczekiwanie;
        else if(!proba.MaGracza)rada=proba.Koniec?"WSZYSCY NA MECIE":proba.Limit?"KONIEC CZASU":"OBSERWUJ BIEG · KAŻDY TRZYMA SWÓJ PAS";
        else if(czekaNaDotyk)rada="LEWY · WZNÓW RYTM";
        else if(proba.Koniec||proba.Limit)rada=player.Meta>=0?"META · "+player.Meta.ToString("0.00")+" s"+(rekord?" · REKORD":""):"KONIEC CZASU";
        else if(proba.Falstart&&czas<.65&&czas>=0)rada="FALSTART · 0,65 s KARY";
        else if(czas<0)rada="START ZA "+Mathf.CeilToInt(-(float)czas)+" · CZEKAJ";
        else if(player.Reakcja<0)rada="START! · LEWY, POTEM PRAWY";
        else if(Time.unscaledTime<bladRytmu)rada="NAPRZEMIENNIE · TERAZ "+(proba.NastepnaStrona==0?"LEWY":"PRAWY");
        else rada="LEWY ↔ PRAWY · SZYBSZY RYTM = SZYBSZY BIEG";
        BraxGui.Napis(new Rect(r.x,r.y,r.width,.057f*h),stan,styl,BraxGui.Biel);
        BraxGui.Napis(new Rect(r.x,r.y+.054f*h,r.width,.059f*h),rada,maly,BraxGui.Biel);
        string odczyt=player.Metry.ToString("0")+" / "+Tor.Dystans.ToString("0")+" m · "+
            (player.Meta>=0?player.Meta:System.Math.Max(0,czas)).ToString("0.00")+" s · "+(player.Predkosc*3.6).ToString("0.0")+" km/h";
        BraxGui.Napis(new Rect(r.x,r.y+.111f*h,r.width,.043f*h),odczyt,maly,BraxGui.Biel);
        var bar=new Rect(r.x+.035f*h,r.y+.169f*h,r.width-.07f*h,.014f*h);
        BraxGui.Prostokat(bar,BraxGui.Ciemny);
        BraxGui.Prostokat(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01((float)proba.RytmNaSekunde/5f),bar.height),BraxGui.Akcent);
        for(int strona=0;proba.MaGracza&&!zapis&&!proba.Limit&&strona<2;strona++)
        {
            var button=KrokPrzycisk(strona);
            bool nastepny=!zbieranie&&czas>=0&&player.Meta<0&&proba.NastepnaStrona==strona;
            bool blysk=Time.unscaledTime<(strona==0?blyskLewy:blyskPrawy);
            BraxGui.Pigulka(button,blysk?BraxGui.Akcent:nastepny?BraxGui.AkcentCiemny:BraxGui.Panel);
            BraxGui.Napis(new Rect(button.x,button.y,button.width,button.height*.63f),strona==0?"LEWY":"PRAWY",styl,BraxGui.Biel);
            BraxGui.Napis(new Rect(button.x,button.y+button.height*.6f,button.width,button.height*.33f),
                nastepny?"DOTKNIJ":"PUŚĆ I ZMIEŃ",maly,BraxGui.Biel);
            if(BraxDotyk.Klik(button))Impuls(strona);
        }
        var lista=new Rect(safe.xMax-.49f*h,safe.yMin+.14f*h,.44f*h,.19f*h);
        BraxGui.Pigulka(lista,BraxGui.Panel);
        for(int i=0;i<proba.Starterzy.Length;i++)
        {
            var biegacz=proba.Starterzy[i];int miejsce=1;
            foreach(var rywal in proba.Starterzy)
                if(rywal!=biegacz&&(rywal.Meta>=0&&(biegacz.Meta<0||rywal.Meta<biegacz.Meta)||rywal.Meta<0&&biegacz.Meta<0&&rywal.Metry>biegacz.Metry))miejsce++;
            string wynik=biegacz.Meta>=0?biegacz.Meta.ToString("0.0")+" s":biegacz.Metry.ToString("0")+" m";
            BraxGui.Napis(new Rect(lista.x,lista.y+i*.045f*h,lista.width,.045f*h),
                miejsce+". "+BraxLigaTabela.Imiona[biegacz.Uczestnik]+" · "+wynik,maly,i==proba.IndeksGracza?BraxGui.Akcent:BraxGui.Biel);
        }
        RysujWyjscie(styl);
    }
    void OnGUI()
    {
        if(aktywny!=this || !gracz || gracz.Paused)return;
        var safe=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(safe.height,safe.width);
        if(!sprint){RysujOkrazenie(safe,h);return;}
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
        else if(CzekamyNaMete)tekst=Oczekiwanie;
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
        RysujWyjscie(styl);
    }
}
