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
    public static bool OwalAktywny=>aktywny&&!aktywny.sprint;
    public static bool NaprzemienneSterowanie=>OwalAktywny&&aktywny.proba!=null&&aktywny.proba.MaGracza;
    public static bool TorZajety(BraxObozWyscig obiekt)=>aktywny==obiekt;
    BraxObozLiga Liga=>nyxa&&nyxa.walka?nyxa.walka.liga:null;
    public BraxObozTorBiegu Tor=>tor??(tor=new BraxObozTorBiegu(sprint,a,b,srodekZ,szerokosc,odcinki));
    BraxObozTorBiegu tor;
    BraxObozProbaBiegowa proba;
    BraxObozPlan.ProbaTreningowa punktacja;
    BraxLigaTabela.Proba Konkurencja=>sprint?BraxLigaTabela.Proba.Sprint:BraxLigaTabela.Proba.Petla;
    readonly BraxObozKadr kamera=new BraxObozKadr();
    int ostatniSygnal;
    bool pokazInfo,wyciszony;
    AudioSource syrena;
    AudioClip takt,start;
    public int Sygnal=>aktywny==this&&!zbieranie?ostatniSygnal:-1;
    public int NaLinii=>naMiejscu;
    bool zapis,rekord,czekaNaDotyk;
    int partnerZObwodu=-1;
    int odnotowaneMety;
    float wynikCzas,gaz,potwierdzPrzerwanieDo;
    BraxObozRuchLigi[] ruchyStarterow;
    Transform[] aktorzyStarterow;
    int[] numeryStarterow;
    bool zbieranie;
    bool seriaPlanu;
    // Only bodies acquired by this heat are released on cancel or failure.
    readonly bool[] przejete=new bool[BraxLigaTabela.Limit];
    readonly BraxObozRuchLigi[] rozgrzewka=new BraxObozRuchLigi[BraxLigaTabela.Limit];
    readonly bool[] cien=new bool[BraxLigaTabela.Limit];
    float czasRozgrzewki;
    public int LiczbaCwiczyCien {get;private set;}
    int numerSerii;
    public int LiczbaRozgrzewajacych {get;private set;}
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
        if(Trwa || !Liga || !gracz || !gracz.body || !gracz.ready || gracz.Paused || gracz.seat || gracz.vessel || gracz.autoGracza ||
           !brax || !brax.Gotowy || brax.Przejete || brax.Zajete || !nyxa || !nyxa.isActiveAndEnabled || !nyxa.Gotowa || nyxa.NaLapach ||
           (sprint && Liga ? !Liga.PartnerDostepnyDoSprintu : nyxa.Przejeta) ||
           sprint&&(!startBraxa || !startNyxy) || !sprint&&(!Liga||Liga.ZbiorkaTrwa) || BraxMinigra.Trwa || BraxObozWalka.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa)return "";
        if(!sprint&&BraxObozTrener.Rezyser&&!BraxObozPlan.WszyscyPoBiegu)return "";
        // Enter from either side of the common line or from any stagger mark.
        var poz=Miejsce(Tor.Pozycja(0,0));
        if(Mathf.Abs(p.y-poz.y)>K)return "";
        if(Mathf.Abs(p.x-poz.x)<(szerokosc*3+1.6f)*K && p.x>poz.x-1.6f*K && Mathf.Abs(p.z-poz.z)<2f*K)
            return sprint?"ŚCIGAJ SIĘ · 100 M":"ŚCIGAJ SIĘ · OKRĄŻENIE";
        if(!sprint)for(int i=1;i<BraxObozTorBiegu.Pasy;i++)
            if((p-Miejsce(Tor.Pozycja(i,0))).sqrMagnitude<3.24f*K*K)return "ŚCIGAJ SIĘ · OKRĄŻENIE";
        return "";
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
        if(seria.Length<2)return false;
        numerSerii=numer;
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
        ostatniSygnal=4;pokazInfo=wyciszony=false;
        seriaPlanu=plan;
        punktacja=new BraxObozPlan.ProbaTreningowa(Konkurencja);
        int graczNaStarcie=System.Array.IndexOf(numeryStarterow,BraxObozPlan.Liga.zawodnik);
        if(plan&&graczNaStarcie>=0&&BraxObozPlan.Liga.UkonczylProbe(numeryStarterow[graczNaStarcie],Konkurencja,BraxObozPlan.Dzien))
            graczNaStarcie=-1;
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
        // Both starts use the native clip on the current participant's rig.
        {
            zbieranie=true;ruchyStarterow=new BraxObozRuchLigi[numeryStarterow.Length];aktorzyStarterow=new Transform[numeryStarterow.Length];
            for(int i=0;i<numeryStarterow.Length;i++)
            {
                int id=numeryStarterow[i];
                przejete[id]=Liga.ZajmijDoBiegu(id,out aktorzyStarterow[i],out ruchyStarterow[i]);
                if(przejete[id]&&Liga.DrogaDoBiegu(id,Miejsce(Tor.Pozycja(proba.Starterzy[i].Pas,0))))continue;
                Zwolnij(false);BraxSport.Pokaz("BRAK BEZPIECZNEGO DOJŚCIA LUB WŁASNEGO STARTU ZAWODNIKA",3.5f);return false;
            }
            czasRozgrzewki=0f;
            if(plan)for(int i=0;i<BraxObozPlan.Liga.N;i++)
            {
                if(przejete[i])continue;
                przejete[i]=Liga.ZajmijDoBiegu(i,out _,out rozgrzewka[i]);
                cien[i]=BraxObozHarmonogram.Rola(BraxObozPlan.Dzien,numerSerii,i)==BraxObozHarmonogram.RolaSerii.Cien;
                if(!przejete[i]||!MaRozgrzewke(rozgrzewka[i],cien[i]))
                {
                    Debug.LogWarning("OBOZ_SERIA brak rozgrzewki "+BraxLigaTabela.Imiona[i]);
                    Zwolnij(false);return false;
                }
            }
        }
        return true;
    }
    static AudioClip Ton(bool dlugi)
    {
        const int hz=44100;
        float dlugosc=dlugi?.54f:.13f;
        var pcm=new float[Mathf.RoundToInt(hz*dlugosc)];
        for(int i=0;i<pcm.Length;i++)
        {
            float t=i/(float)hz;
            float a=2f*Mathf.PI*t*(dlugi?1320f:880f);
            float env=Mathf.Clamp01(t/.006f)*Mathf.Clamp01((dlugosc-t)/.025f);
            pcm[i]=env*(.48f*Mathf.Sin(a)+.075f*Mathf.Sin(a*2f));
        }
        var clip=AudioClip.Create(dlugi?"Start":"Odliczanie",pcm.Length,1,hz,false);
        clip.SetData(pcm,0);return clip;
    }
    void SygnalStartu()
    {
        int faza=proba.FazaStartu;
        if(faza>=ostatniSygnal)return;
        ostatniSygnal=faza;
        if(!syrena)
        {
            syrena=gameObject.AddComponent<AudioSource>();syrena.playOnAwake=false;
            syrena.spatialBlend=0f;takt=Ton(false);start=Ton(true);
        }
        syrena.volume=BraxUstawienia.Efekty;syrena.clip=faza==0?start:takt;syrena.Play();
    }
    void OnDestroy()
    {
        if(syrena)Destroy(syrena);
        if(takt)Destroy(takt);
        if(start)Destroy(start);
    }
    public static bool Steruj(BraxGymPlayer kto,Vector2 ruch,float dt)
    {
        if(!aktywny || aktywny.gracz!=kto)return false;
        if(aktywny.proba.MaGracza)aktywny.Krok(ruch,dt);return true;
    }
    void Update()
    {
        if(aktywny!=this||proba==null||!gracz)return;
        if(syrena&&wyciszony!=gracz.Paused)
        {
            wyciszony=gracz.Paused;
            if(wyciszony)syrena.Pause();else syrena.UnPause();
        }
        if(!proba.MaGracza)Krok(Vector2.zero,Mathf.Min(Time.deltaTime,.05f));
    }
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
        double predkosc=biegacz.Predkosc;
        if(!sprint&&biegacz.Meta>=0)
        {
            // Czas freezes once the last runner finishes. The four-second
            // result hold continues the same deceleration, including for NPCs.
            double metry=biegacz.Wyhamuj(proba.Czas-biegacz.Meta+wynikCzas,out predkosc);
            punkt=Tor.PoMecie(biegacz.Pas,metry);
        }
        Liga.UstawDoBiegu(numeryStarterow[pas],Miejsce(punkt),Quaternion.Euler(0,(float)punkt.Kat,0));
        var motion=ruchyStarterow[pas];
        float odStartu=biegacz.Reakcja<0?-1f:(float)(proba.Czas-biegacz.Reakcja);
        if(odStartu<8f/30f)
        {
            float czas=22f/30f*Mathf.Clamp01(((float)proba.Czas+2.2f)/1.15f)+Mathf.Max(0,odStartu);
            motion.Odtworz("OBOZ_START_BIEGU",czas,dt,false);
        }
        else motion.Ruch((float)predkosc,dt);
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
        if(!proba.NaLinii(naMiejscu,dt))return false;
        for(int i=0;i<numeryStarterow.Length;i++)UstawStartera(i,dt);
        zbieranie=false;SygnalStartu();return true;
    }
    const string Lewy="OBOZ_TARCZE_L_PROSTY",Prawy="OBOZ_TARCZE_P_PROSTY";
    static bool MaRozgrzewke(BraxObozRuchLigi ruch,bool boks)
    {
        return boks?ruch.Dlugosc(Lewy)>.05f&&ruch.Dlugosc(Prawy)>.05f&&ruch.Dlugosc(BraxObozCyklKroku.Guard)>.05f:
                    ruch.Dlugosc("OBOZ_ROZGRZEWKA")>.05f;
    }
    static bool CwiczWGrupie(BraxObozRuchLigi ruch,bool boks,int i,float czas,float dt)
    {
        float faza=Mathf.Repeat(i*.381966f,1f);
        if(!boks)return ruch.Odtworz("OBOZ_ROZGRZEWKA",czas+ruch.Dlugosc("OBOZ_ROZGRZEWKA")*faza,dt,true);
        // This is a solo drill. Keep each clip's own duration, without a pad
        // target, contact callback or score. Recover in moving guard.
        float lewy=ruch.Dlugosc(Lewy),prawy=ruch.Dlugosc(Prawy);
        float cykl=lewy+prawy+1.4f+faza;
        float t=Mathf.Repeat(czas+faza*cykl,cykl);
        if(t<lewy)return ruch.Odtworz(Lewy,t,dt,false);
        if(t<lewy+prawy)return ruch.Odtworz(Prawy,t-lewy,dt,false);
        return ruch.Odtworz(BraxObozCyklKroku.Guard,t-lewy-prawy,dt,true);
    }
    // Active recovery is unscored. It must never discharge a later assigned station.
    bool RuchPozaTorem(float dt)
    {
        czasRozgrzewki+=Mathf.Max(0f,dt);LiczbaRozgrzewajacych=LiczbaCwiczyCien=0;
        for(int i=0;i<rozgrzewka.Length;i++)
        {
            var motion=rozgrzewka[i];if(motion==null)continue;
            if(!CwiczWGrupie(motion,cien[i],i,czasRozgrzewki,dt))
            {Debug.LogWarning("OBOZ_SERIA zatrzymana rozgrzewka "+BraxLigaTabela.Imiona[i]);return false;}
            if(cien[i])LiczbaCwiczyCien++;
            LiczbaRozgrzewajacych++;
        }
        return true;
    }
    void Krok(Vector2 ruch,float dt)
    {
        if(!nyxa||!nyxa.isActiveAndEnabled||!nyxa.NaBiegu||!brax||!brax.poza||!nyxa.poza){Zwolnij(false);return;}
        if(gracz.Paused)return;
        if(!sprint)
        {
            if(seriaPlanu&&!RuchPozaTorem(dt)){Zwolnij(false);return;}
            if(zbieranie){ZbierzStarterow(dt);return;}
            if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Impuls(0);
            if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Impuls(1);
            if(czekaNaDotyk)return;
            // Joystick never changes lane or pace in the oval rhythm task.
            proba.Aktualizuj(dt,0);
        }
        else
        {
            if(zbieranie){ZbierzStarterow(dt);return;}
            gaz=Mathf.Clamp01(ruch.y);
            if(!Application.isMobilePlatform&&(Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)))
                gaz=Input.GetKey(KeyCode.LeftShift)?1f:.82f;
            if(czekaNaDotyk&&gaz<.12f)return;
            czekaNaDotyk=false;proba.Aktualizuj(dt,gaz);
        }
        SygnalStartu();
        for(int i=0;i<proba.Starterzy.Length;i++)UstawStartera(i,dt);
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
        float start=zbieranie?0f:Mathf.SmoothStep(0,1,((float)proba.Czas+.18f)/2.4f);
        if(aktorzyStarterow!=null)
            for(int i=0;i<aktorzyStarterow.Length;i++)
                if(aktorzyStarterow[i])obrys.Encapsulate(t.position+Vector3.up*K+
                    Vector3.ClampMagnitude(aktorzyStarterow[i].position-t.position,((1f-start)*(sprint?5f:26f)+start*3f)*K));
        var os=Quaternion.Euler(0f,(float)Tor.Pozycja(proba.Gracz.Pas,proba.Gracz.Metry).Kat,0f);
        Vector3 bok=os*Vector3.right,przod=os*Vector3.forward;
        Vector3 ujecie=Vector3.Lerp(sprint?przod*.68f-bok:-bok-przod*.18f,-przod-bok*.18f,start);
        kamera.Show(gracz,obrys,ujecie+Vector3.up*.44f,null,.70f,3.8f*K,usableGui:BraxGui.BezpiecznyProstokat(),followHeading:true);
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
        if(syrena)syrena.Stop();
        for(int i=0;i<przejete.Length;i++)
        {
            if(!przejete[i])continue;
            int slot=System.Array.IndexOf(numeryStarterow,i);
            bool ukonczyl=slot>=0&&proba.Starterzy[slot].Meta>=0&&proba.Starterzy[slot].WynikZapisany;
            if(Liga)Liga.OddajPoBiegu(i,!sprint&&ukonczyl);
            przejete[i]=false;rozgrzewka[i]=null;
        }
        LiczbaRozgrzewajacych=LiczbaCwiczyCien=0;
        if(nyxa)nyxa.OddajBieg(false);
        WznowObwodPartnera();
        if(brax){brax.NaStanowisku=false;brax.WrocDoSwobodnegoRuchu();}
        zbieranie=false;ruchyStarterow=null;aktorzyStarterow=null;
        if(!gracz||!gracz.body)return;
        // Keep both participants at the real finish (or where they stopped).
        gracz.body.enabled=true;
        gracz.PrzywrocPoBiezni();
        if(seriaPlanu&&proba!=null&&proba.Koniec&&isActiveAndEnabled&&BraxObozTrener.Rezyser)
            BraxObozTrener.Rezyser.ZmienGrupeNaTorze(this,numerSerii);
    }
    static Rect Wyjscie()
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        return new Rect(r.xMax-.265f*h,r.yMin+.035f*h,.088f*h,.088f*h);
    }
    static Rect Informacja()
    {
        var r=Wyjscie();r.x-=r.width*1.25f;return r;
    }
    static Rect KrokPrzycisk(int strona)
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        float width=.35f*h;
        return new Rect(strona==0?r.xMin+.065f*h:r.xMax-.065f*h-width,r.yMax-.285f*h,width,.19f*h);
    }
    public static bool Dotyk(Vector2 p)=>Trwa&&(BraxDotyk.W(p,Wyjscie())||BraxDotyk.W(p,Informacja())||
        NaprzemienneSterowanie&&(BraxDotyk.W(p,KrokPrzycisk(0))||BraxDotyk.W(p,KrokPrzycisk(1))));
    bool CzekamyNaMete=>(zapis||!proba.MaGracza&&odnotowaneMety>0)&&!proba.Koniec&&!proba.Limit;
    bool Potwierdzenie=>CzekamyNaMete&&Time.unscaledTime<potwierdzPrzerwanieDo;
    string Oczekiwanie=>Potwierdzenie?"PRZERWAĆ BIEG POZOSTAŁYCH?":
        "META · CZEKAJ NA POZOSTAŁYCH · "+odnotowaneMety+"/"+proba.Starterzy.Length;
    void RysujWyjscie(GUIStyle styl)
    {
        var wyj=Wyjscie();BraxGui.Pigulka(wyj,BraxGui.Ciemny);
        BraxGui.Tekstura(wyj,BraxIkony.Wroc,Potwierdzenie?BraxGui.Trafienie:BraxGui.Biel);
        var info=Informacja();
        BraxGui.Pigulka(info,BraxGui.Ciemny);
        BraxGui.Tekstura(info,BraxIkony.Info,pokazInfo?BraxGui.Akcent:BraxGui.Biel);
        if(BraxDotyk.Klik(info))pokazInfo=!pokazInfo;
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
        if(pokazInfo)
        {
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
        }
        for(int strona=0;proba.MaGracza&&!zapis&&!proba.Limit&&strona<2;strona++)
        {
            var button=KrokPrzycisk(strona);
            bool nastepny=!zbieranie&&czas>=0&&player.Meta<0&&proba.NastepnaStrona==strona;
            bool blysk=Time.unscaledTime<(strona==0?blyskLewy:blyskPrawy);
            BraxGui.Pigulka(button,blysk?BraxGui.Akcent:nastepny?BraxGui.AkcentCiemny:BraxGui.Panel);
            BraxGui.Kolo(button.center,button.height*.33f,BraxIkony.But,
                Time.unscaledTime<bladRytmu?BraxGui.Trafienie:nastepny||blysk?BraxGui.Biel:BraxGui.Szary);
            if(BraxDotyk.Klik(button))Impuls(strona);
        }
        RysujWyjscie(styl);
        if(!pokazInfo||aktywny!=this)return;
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
    }
    void Lampki(Rect safe,float h)
    {
        if(zbieranie||proba.Czas>.7||pokazInfo)return;
        int faza=proba.FazaStartu;
        for(int i=0;i<3;i++)
        {
            var p=new Vector2(safe.center.x+(i-1)*.072f*h,safe.yMin+.078f*h);
            BraxGui.Kolo(p,.034f*h,BraxIkony.Kolo,BraxGui.Ciemny);
            Color stan=faza==0?new Color(.24f,1f,.44f):i<faza?new Color(1f,.61f,.08f):BraxGui.Panel;
            if(proba.Falstart&&proba.Czas<.65)stan=BraxGui.Trafienie;
            BraxGui.Kolo(p,.026f*h,BraxIkony.Kolo,stan);
        }
    }
    void OnGUI()
    {
        if(aktywny!=this || !gracz || gracz.Paused)return;
        var safe=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(safe.height,safe.width);
        Lampki(safe,h);
        if(!sprint){RysujOkrazenie(safe,h);return;}
        float szer=Mathf.Min(1.09f*h,safe.width-.56f*h);
        var r=new Rect(safe.xMin+.035f*h,safe.yMin+.02f*h,szer,.175f*h);
        var styl=BraxGui.Styl(Mathf.RoundToInt(.031f*h),true,TextAnchor.MiddleCenter);
        RysujWyjscie(styl);
        if(!pokazInfo||aktywny!=this)return;
        BraxGui.Pigulka(r,BraxGui.Panel);
        var bieg=proba.Gracz;var drugi=proba.Rywal;
        string stan=sprint?"100 M":"OKRĄŻENIE";
        float najlepszy=BraxStatystyki.CzasObozu(Dyscyplina);
        if(najlepszy>0f && proba.Czas<0)stan+="  ·  REKORD  "+najlepszy.ToString("0.00")+" s";
        string tekst;
        double czas=proba.Czas;
        if(zbieranie)tekst="Zajmij swój tor i zaczekaj na sygnał";
        else if(czekaNaDotyk)tekst="JOYSTICK W GÓRĘ · WZNÓW";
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
    }
}
