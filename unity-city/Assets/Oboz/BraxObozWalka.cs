using System;
using Braxhorn.Arena;
using Duel = BraxWalka25D;
using UnityEngine;

// Camp-owned ring simulation: 3D positions, original animation assets, physical contact.
public sealed class BraxObozWalka : MonoBehaviour
{
    public const float K = 1.294f;
    public enum Rodzaj { Trening, Sparing, Turniej }
    static readonly CampTraining[] Tryby = { CampTraining.Move, CampTraining.Repeat, CampTraining.Counter, CampTraining.Bag, CampTraining.Block, CampTraining.Spar };
    static readonly string[] NazwyTrybow = { "RUCH I DYSTANS", "POWTARZANIE CIOSU", "ĆWICZENIE KONTRY", "NIERUCHOMY CEL", "OBRONA", "SPARING LEKKI" };

    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    public BraxObozNyxa nyxa;
    public BraxObozLiga liga;
    int przeciwnik, zawodnikMeczu;
    int dzienMeczu,numerSparingu;
    bool sparingPunktowany;

    public static bool Trwa { get; private set; }
    /// <summary>Koniec walki z wynikiem: rodzaj, zwycięzca (0 = Brax, 1 = Nyxa, −1 = remis). Słucha tego trener obozu.</summary>
    public static event System.Action<Rodzaj, int> Koniec;
    /// <summary>Start walki (miejsce, rodzaj) — trener wchodzi do ringu jako sędzia (właściciel 2.12.2026).</summary>
    public static event System.Action<BraxObozMiejsceWalki, Rodzaj> Startuje;
    public BraxObozMiejsceWalki MiejsceTeraz => matchActive ? miejsce : null;
    /// <summary>Środek między zawodnikami (świat) — sędzia patrzy na parę.</summary>
    public Vector3 SrodekPary
    {
        get
        {
            if (aktor[0] && aktor[1]) return (aktor[0].position + aktor[1].position) * .5f;
            return miejsce ? miejsce.transform.position : transform.position;
        }
    }
    public bool Aktywna => matchActive;
    public bool WynikNaEkranie => wynik.Length > 0;
    public Vector3 KierunekKameryWalki=>Aktywna?FightDepth:Vector3.forward;
    public float DystansSedziego(Vector3 p)=>!Aktywna?float.PositiveInfinity:Mathf.Min(Vector3.ProjectOnPlane(p-aktor[0].position,Vector3.up).magnitude,Vector3.ProjectOnPlane(p-aktor[1].position,Vector3.up).magnitude);

    enum CampTraining { Move, Repeat, Counter, Bag, Block, Spar }
    BraxPojedynek3D duel;
    readonly Duel.Direction taps=new Duel.Direction();
    float aiDelay, guardTime;
    readonly BraxObozAiWalki.Pamiec charakterAi = new BraxObozAiWalki.Pamiec();
    bool PotrzebnaDogrywka => rodzaj == Rodzaj.Turniej && dzienMeczu == 7 && BraxObozPlan.Liga.formatTurnieju == 2 && playerWins == opponentWins;
    bool KoniecMeczu => (playerWins >= 2 || opponentWins >= 2 || round >= 3) && !PotrzebnaDogrywka;
    bool sawAttack, lowGuard;
    int choice;
    public int EnergiaCombo=>duel==null?0:duel[0].Energy;
    bool matchActive;
    int round=1, playerWins, opponentWins;
    float remaining=90f, countdown, roundBreak;
    int winner=-1;
    Vector3 fightAxis;
    const float BodyRadius=.30f, BodyGap=.60f, WalkRate=1.55f, RunRate=3.15f;
    readonly RaycastHit[] ringHits=new RaycastHit[48];
    readonly Collider[] ringOverlap=new Collider[48];
    Rodzaj rodzaj;
    BraxObozMiejsceWalki miejsce;
    Transform ramka;
    readonly Transform[] aktor = new Transform[2];
    readonly FighterPosePlayer[] poza = new FighterPosePlayer[2];
    readonly System.Random los = new System.Random();
    int tryb = 5, cios;
    string status = "", wynik = "";
    float statusDo;
    Vector3 kamPoz, kamCel; bool kamGotowa;
    Camera kameraWalki;
    BraxClaudeKamera helperKamery;
    float poprzedniaNear;
    bool helperBylWlaczony;
    readonly Transform[] glowy = new Transform[2];
    readonly Transform[][] kosciWalki = new Transform[2][];
    BraxLina[] linyWalki=Array.Empty<BraxLina>();
    float[] graniceLin=new float[2];
    AudioSource dzwiek; AudioClip uderzenie, blok;
    // prostokąty górnego paska (IMGUI)
    Rect rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec;

    void Awake()
    {
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.playOnAwake = false; dzwiek.spatialBlend = 0f; dzwiek.volume = .7f;
        uderzenie = Klip("Walka: trafienie", 70f, 55f, 1.5f); blok = Klip("Walka: blok", 140f, 80f, .7f);
    }

    static AudioClip Klip(string nazwa, float ton, float zanik, float szum)
    {
        const int rate = 22050; var d = new float[rate / 5]; var r = new System.Random(nazwa.Length * 31); float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * .25f;
            d[i] = Mathf.Clamp((lp * Mathf.Exp(-t * zanik) * szum + Mathf.Sin(2f * Mathf.PI * (ton - ton * .6f * t) * t) * Mathf.Exp(-t * 18f)) * .75f, -1f, 1f);
        }
        var c = AudioClip.Create(nazwa, d.Length, 1, rate, false); c.SetData(d, 0); return c;
    }

    // ---------------- co i gdzie ----------------
    public Rodzaj RodzajDla(BraxObozMiejsceWalki m)
    {
        if (BraxObozPlan.DzisWalki && m && m.turniejowa) return Rodzaj.Turniej;
        if (BraxObozPlan.MoznaSparowac && !BraxObozPlan.Zrobione(BraxObozPlan.Zadanie.Sparing)) return Rodzaj.Sparing;
        return Rodzaj.Trening;
    }

    public string Napis(BraxObozMiejsceWalki m)
    {
        if (!m) return "";
        if (liga && liga.MiejsceZajetePrzezNpc(m)) return "WALKA ZAWODNIKÓW · MOŻESZ OGLĄDAĆ PRZY RINGU";
        if (BraxObozPlan.DzienTurniejowy && m.turniejowa && liga && !liga.KolejGracza(m)) return "TURNIEJ · OCZEKIWANIE NA SWOJĄ WALKĘ";
        if(BraxObozPlan.MoznaSparowac&&liga&&!liga.GotowiDoSparingu)return liga.StatusGotowosciDoSparingu;
        switch (RodzajDla(m))
        {
            case Rodzaj.Turniej: return BraxObozPlan.NastepnaWalka;
            case Rodzaj.Sparing: return "SPARING · " + (BraxObozPlan.NastepnySparing >= 0 ? BraxObozPlan.Liga.Imie(BraxObozPlan.NastepnySparing) : BraxObozPlan.Rywal) + " · " + m.nazwa;
            default: return "TRENING · "+BraxObozPlan.Rywal+" · " + m.nazwa;
        }
    }

    public bool Rozpocznij(BraxObozMiejsceWalki m, Rodzaj r)
    {
        if (liga && liga.MiejsceZajetePrzezNpc(m)) { BraxSport.Pokaz("TRWA WALKA · OGLĄDAJ ZZA KRAWĘDZI RINGU", 3f); return true; }
        if (Aktywna || !m || !gracz || !gracz.view || !brax || !nyxa || brax.Przejete || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa) return false;
        if (!brax.Gotowy || !nyxa.Gotowa) { BraxSport.Pokaz("WCZYTYWANIE PARY", 2.5f); return true; }
        if(liga&&liga.ZbiorkaTrwa)return false;
        if (r == Rodzaj.Turniej && liga && !liga.KolejGracza(m))
        { BraxSport.Pokaz("NAJPIERW BIEŻĄCY BLOK DNIA I WCZEŚNIEJSZE PARY TURNIEJU", 3f); return true; }
        if (r == Rodzaj.Sparing && liga && !liga.UstawSparing())
        { BraxSport.Pokaz("CZEKAMY NA ZAPLANOWANEGO RYWALA I ZAKOŃCZENIE ZADAŃ", 3f); return true; }
        if (liga && liga.ZawodnikWalczy(BraxObozPlan.Liga.partner))
        { BraxSport.Pokaz("PARTNER JEST W TRAKCIE WALKI", 2.5f); return true; }
        if (liga) liga.PrzygotujPartneraDoInterakcji();
        if(r==Rodzaj.Sparing&&!BraxObozPlan.MoznaSparowac)
        {BraxSport.Pokaz(BraxObozPlan.DzienTurniejowy?"DZIŚ TURNIEJ NA ARENIE":"NAJPIERW ZADANIA DNIA · TECHNIKĘ ĆWICZ W TRYBIE TRENING",4f);return true;}
        if(r==Rodzaj.Sparing&&liga&&!liga.GotowiDoSparingu)
        {BraxSport.Pokaz(liga.StatusGotowosciDoSparingu,4f);return true;}
        if (r != Rodzaj.Turniej && !BraxStatystyki.MaEnergie())
        { BraxSport.Pokaz("ZA MAŁO ENERGII NA " + (r == Rodzaj.Sparing ? "SPARING" : "TRENING") + " · ŚPIJ W DOMKU", 3f); return true; }
        if(r==Rodzaj.Turniej)
        {
            if(!m.turniejowa||!BraxObozPlan.DzisWalki||!liga||!liga.enabled)return false;
        }
        if(nyxa.Przejeta||nyxa.NaLapach||brax.BezPrzesuniecia||gracz.seat)return false;
        var instrukcja=r==Rodzaj.Turniej?BraxObozInstrukcja.Typ.Turniej:
            r==Rodzaj.Sparing?BraxObozInstrukcja.Typ.Sparing:BraxObozInstrukcja.Typ.Techniki;
        if(BraxObozInstrukcja.Przed(this,gracz,instrukcja,()=>Rozpocznij(m,r)))return true;
        if(r==Rodzaj.Turniej)liga.UstawTurniej();
        przeciwnik=BraxObozPlan.Liga.partner;
        miejsce = m; rodzaj = r;
        ramka = m.RamaWalki("Walka 2.5D Obozu — " + m.nazwa);
        for (int i = 0; i < 2; i++) { aktor[i] = new GameObject(i == 0 ? BraxObozPlan.Gracz : BraxObozPlan.Rywal).transform; aktor[i].SetParent(ramka, false); }
        brax.WRingu = true;
        poza[0] = brax.poza; poza[0].transform.SetParent(aktor[0], false);
        poza[0].transform.localPosition = Vector3.zero; poza[0].transform.localRotation = Quaternion.identity; poza[0].transform.localScale = Vector3.one;
        nyxa.Przejmij(aktor[1]); poza[1] = nyxa.poza;
        if(liga&&liga.enabled)for(int i=0;i<2;i++)poza[i]=liga.Wejdz(i,aktor[i],poza[i]);
        // Gracz (kapsuła, kamera, dźwięk) stoi na środku ringu — świat wokół doczytuje się jak przy chodzeniu.
        gracz.TravelTo(m.transform.position + Vector3.up * .05f, m.transform.eulerAngles.y);
        Trwa = true; matchActive=true; kamGotowa = false; wynik = "";
        PrzejmijKamereWalki();
        if(!NowyMecz(false))return true;
        if (r != Rodzaj.Turniej) BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
        Debug.Log("BRAXHORN_OBOZ_WALKA_25D start " + r + " · " + m.nazwa);
        Startuje?.Invoke(m, r);
        ZapowiedzWalke();
        return true;
    }

    bool NowyMecz(bool kwestie = true)
    {
        zawodnikMeczu=BraxObozPlan.Liga.zawodnik;
        dzienMeczu=BraxObozPlan.Dzien;numerSparingu=BraxObozPlan.SparingiDzis;
        sparingPunktowany=rodzaj==Rodzaj.Sparing&&BraxObozPlan.MoznaSparowac&&numerSparingu<BraxObozPlan.WymaganeSparingi&&BraxObozPlan.Liga.partner==BraxObozPlan.NastepnySparing;
        matchActive=true; wynik=""; round=1; playerWins=opponentWins=0; winner=-1; duel=null;
        if(!ResetRound())return false;
        if(kwestie)ZapowiedzWalke();
        return true;
    }
    void ZapowiedzWalke()
    {
        if(liga&&liga.enabled&&liga.Rozmowy)liga.Rozmowy.PrzedWalka(zawodnikMeczu,przeciwnik);
    }
    bool ZmienTryb(bool trening)
    {
        if (trening && BraxObozPlan.Liga.partner != BraxObozPlan.NastepnySparing)
        { Status("ZAPLANOWANO INNEGO RYWALA · WYJDŹ I PRZEJDŹ DO WŁAŚCIWEJ PARY", 3f); return false; }
        if(trening&&!BraxObozPlan.MoznaSparowac)
        {Status(BraxObozPlan.DzienTurniejowy?"DZIŚ TURNIEJ":"SPARING PO WYKONANIU ZADAŃ DNIA",3f);return false;}
        if(trening&&liga&&!liga.GotowiDoSparingu){Status(liga.StatusGotowosciDoSparingu,4f);return false;}
        var typ=trening?BraxObozInstrukcja.Typ.Sparing:BraxObozInstrukcja.Typ.Techniki;
        if(BraxObozInstrukcja.Przed(this,gracz,typ,()=>ZmienTryb(trening)))return true;
        rodzaj=trening?Rodzaj.Sparing:Rodzaj.Trening;return NowyMecz();
    }
    bool PowtorzMecz()
    {
        if (rodzaj == Rodzaj.Sparing && BraxObozPlan.NastepnySparing >= 0 && BraxObozPlan.Liga.partner != BraxObozPlan.NastepnySparing)
        { Status("KOLEJNY SPARING MA INNEGO RYWALA · WYJDŹ Z RINGU", 3f); return false; }
        if(!BraxStatystyki.MaEnergie()){Status("ZA MAŁO ENERGII · ODPOCZNIJ W DOMKU",2.5f);return false;}
        var typ=rodzaj==Rodzaj.Sparing?BraxObozInstrukcja.Typ.Sparing:BraxObozInstrukcja.Typ.Techniki;
        if(BraxObozInstrukcja.Przed(this,gracz,typ,PowtorzMecz))return true;
        BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);return NowyMecz();
    }
    bool ResetRound()
    {
        remaining=90f;countdown=3f;roundBreak=0f;
        fightAxis=ramka.right;kamGotowa=false;
        taps.Reset(); charakterAi.Reset(); aiDelay=guardTime=0f; sawAttack=lowGuard=false; choice=0;
        for(int i=0;i<2;i++)
        {
            aktor[i].localPosition=new Vector3(i==0?-.85f:.85f,0f,0f);
            aktor[i].localRotation=Quaternion.Euler(0f,i==0?90f:-90f,0f);
        }
        bool readyA=duel!=null&&duel.CombatStarted(0),readyB=duel!=null&&duel.CombatStarted(1);
        duel=new BraxPojedynek3D(K,rodzaj==Rodzaj.Trening,MoveMetres,Impact,
            -graniceLin[0]+BodyRadius,graniceLin[1]-BodyRadius,true,ZaczalCios);
        float initial=rodzaj==Rodzaj.Turniej?BraxObozPlan.ZdrowieNaTurniej:100f;
        var a=liga&&liga.enabled?liga.Dane(0):brax.postac;
        var b=liga&&liga.enabled?liga.Dane(1):nyxa.postac;
        if(!duel.Begin(a,poza[0].transform,b,poza[1].transform,initial,readyA,readyB))
        {
            Debug.LogError("BRAX_CAMP_FIGHT missing rig or animation");
            Zakoncz();BraxSport.Pokaz("BRAK ANIMACJI LUB KOŚCI ZAWODNIKA",3f);return false;
        }
        Status(round > 3 ? "DOGRYWKA · RUNDA " + round : "RUNDA " + round, 2f);
        return true;
    }

    void ZaczalCios(int side)
    {
        if(liga)liga.RuchSceny(side==0?BraxObozPlan.Liga.zawodnik:przeciwnik)?.ZadanyCios();
    }
    void Impact(int side,Duel.Zone zone,bool blocked)
    {
        ZaczalCios(side);
        if(liga&&!blocked)liga.RuchSceny(side==0?przeciwnik:BraxObozPlan.Liga.zawodnik)?.OtrzymajCios(zone==Duel.Zone.Head,false);
        if(blocked)
        {
            dzwiek.PlayOneShot(blok,.6f);Status("BLOK",.55f);
            if(side==1&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(false,true);
            return;
        }
        if(side==0&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(true,false);
        string where=zone==Duel.Zone.Head?"GŁOWA":zone==Duel.Zone.Leg?"NOGI":"KORPUS";
        dzwiek.PlayOneShot(uderzenie,.75f); Status((side==0?BraxObozPlan.Gracz:BraxObozPlan.Rywal)+" · "+where,.5f);
    }

    string NazwaAtaku()
    {
        string nazwa=duel[1].Style.Attacks[cios%DrillButtons.Length].Clip;
        switch(nazwa)
        {
            case "ELBOW":return "ŁOKIEĆ";
            case "CLINCH_KNEE":return "KOLANO";
            case "HOOK":return "HAK";
            case "SPIN_KICK":return "OBRÓT";
            case "SIDE_KICK":return "BOK";
            case "FLYING_KICK":return "WYSKOK";
            case "SHOULDER":return "BARK";
            case "UPPERCUT":return "PODBR.";
            case "CRESCENT_KICK":return "PODCIĘCIE";
            case "CONTACT_PUSH":return "ODEPCH.";
            default:return new[]{"P1","P2","K1","K2","P1+","P2+"}[cios%6];
        }
    }
    static readonly Duel.Button[] DrillButtons={Duel.Button.P1,Duel.Button.P2,Duel.Button.K1,Duel.Button.K2,Duel.Button.P1,Duel.Button.P2};

    public void Zakoncz()
    {
        OddajKamereWalki();
        if (!Aktywna) return;
        matchActive = false; Trwa = false; wynik = ""; duel=null; taps.Reset();
        if (brax) { brax.poza.transform.SetParent(brax.ramka, false); brax.PoWalce(); }
        if (nyxa) nyxa.Oddaj();
        if(liga&&liga.enabled)liga.Wyjdz();
        if (ramka) Destroy(ramka.gameObject);
        ramka = null; aktor[0] = aktor[1] = null; poza[0] = poza[1] = null;
        if (gracz && miejsce)
        {
            if (!miejsce.Zejscie(out var p, out float yaw))
            {
                // Open mat, or an occupied landing. Keep the gate moving
                // for a manual exit. Do not place anyone inside the crowd.
                if (miejsce.wejscie)
                {
                    miejsce.wejscie.PodtrzymajOtwarcie();
                    Debug.LogWarning("OBOZ_WYJSCIE zajęte zejście · " + miejsce.nazwa);
                }
                p = miejsce.transform.position + Vector3.up * .05f;
                yaw = miejsce.transform.eulerAngles.y + 180f;
                // Older hall scenes had the stairs, but no passage marker.
                // Keep the verified north landing for those saves only.
                if (miejsce.nazwa == "ARENA 2 · HALA")
                {
                    if (!miejsce.wejscie || !miejsce.wejscie.przed)
                    {
                        var oldLanding = miejsce.transform.position + miejsce.transform.forward *
                            (miejsce.obszar.y + .6f * K) - Vector3.up * K;
                        if (BraxObozLiga.Wolne(ref oldLanding) && (!liga || !liga.ZajeteZejscie(oldLanding)))
                        { p = oldLanding + Vector3.up * .04f; yaw = miejsce.transform.eulerAngles.y; }
                    }
                }
                if (miejsce.wejscie && miejsce.wejscie.za)
                {
                    var toGate = Vector3.ProjectOnPlane(miejsce.wejscie.za.position - p, Vector3.up);
                    if (toGate.sqrMagnitude > .001f) yaw = Quaternion.LookRotation(-toGate).eulerAngles.y;
                }
            }
            gracz.TravelTo(p, yaw);
        }
        miejsce = null;
    }

    void OnDisable() { Zakoncz(); }

    // ---------------- wejście (przyciski obozu + klawiatura) ----------------
    static bool Held(int b,KeyCode k)=>BraxObozPrzyciski.Trzymany(b)||(!Application.isMobilePlatform&&Input.GetKey(k));
    public void ResetInput()=>taps.Reset();
    public void Nacisniety(int b)
    {
        if(!Aktywna||duel==null||gracz.Paused||BraxObozInstrukcja.Blokuje(gracz)||countdown>0f||roundBreak>0f||wynik.Length>0)return;
        if(b==BraxObozPrzyciski.Prawo||b==BraxObozPrzyciski.Lewo)
        {
            if(duel.InPair)return;
            bool toward=(b==BraxObozPrzyciski.Prawo)==duel.FacingRight(0);
            if(taps.Tap(toward?1:-1,Time.unscaledTime))
                duel.Press(0,Duel.Button.Retreat);
            return;
        }
        Duel.Button button;
        switch(b)
        {
            case BraxObozPrzyciski.P1:button=Duel.Button.P1;break;
            case BraxObozPrzyciski.P2:button=Duel.Button.P2;break;
            case BraxObozPrzyciski.K1:button=Duel.Button.K1;break;
            case BraxObozPrzyciski.K2:button=Duel.Button.K2;break;
            case BraxObozPrzyciski.Combo:button=Duel.Button.Combo;break;
            case BraxObozPrzyciski.Unik:button=Duel.Button.Dodge;break;
            case BraxObozPrzyciski.Chwyt:button=Duel.Button.Grab;break;
            default:return;
        }
        bool grab=Held(BraxObozPrzyciski.Chwyt,KeyCode.G);
        bool guard=Held(BraxObozPrzyciski.Garda,KeyCode.LeftControl);
        bool forward=TowardOpponent();
        if(duel.Press(0,button,forward,guard,grab))return;
        if(button==Duel.Button.Combo && EnergiaCombo<(guard?50:100))Status("ENERGIA "+EnergiaCombo+"%",.65f);
        if(grab && (button==Duel.Button.P1||button==Duel.Button.P2) && duel.Gap>.94f)Status("PODEJDŹ BLIŻEJ",.65f);
    }
    bool TowardOpponent()=>duel.FacingRight(0)?Held(BraxObozPrzyciski.Prawo,KeyCode.D):Held(BraxObozPrzyciski.Lewo,KeyCode.A);
    bool AwayFromOpponent()=>duel.FacingRight(0)?Held(BraxObozPrzyciski.Lewo,KeyCode.A):Held(BraxObozPrzyciski.Prawo,KeyCode.D);
    void MoveMetres(int i,float metres)=>Move(i,aktor[i].forward*(metres*K));
    Vector3 FightDepth=>Vector3.Cross(fightAxis,Vector3.up).normalized;
    bool RingObstacle(Collider c)
    {
        if(!c||c==gracz.body)return false;
        return !c.transform.IsChildOf(aktor[0])&&!c.transform.IsChildOf(aktor[1]);
    }
    void Move(int i,Vector3 delta)
    {
        Vector3 p=aktor[i].position;delta.y=0f;
        if(delta.sqrMagnitude<1e-10f)return;
        float radius=BodyRadius*K;
        // Axis limits apply to the real ring, not to the moving camera.
        Vector3 next=ramka.InverseTransformPoint(p+delta);
        next.x=Mathf.Clamp(next.x,-graniceLin[0]+BodyRadius,graniceLin[1]-BodyRadius);
        next.z=0f;
        float opponent=aktor[1-i].localPosition.x;
        // At the end of a takedown the two roots may be closer than two
        // upright bodies. Allow separation without an instant corrective jump.
        float gap=Mathf.Min(BodyGap,Mathf.Abs(aktor[i].localPosition.x-opponent));
        next.x=Duel.StopAtOpponent(duel.FacingRight(i)?0:1,next.x,opponent,gap);
        next.y=0f;delta=ramka.TransformPoint(next)-p;delta.y=0f;
        float length=delta.magnitude;if(length<1e-6f)return;
        Vector3 low=p+Vector3.up*(radius+.08f*K),high=p+Vector3.up*(1.55f*K-radius);
        int n=Physics.CapsuleCastNonAlloc(low,high,radius,delta.normalized,ringHits,length,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(n==ringHits.Length)return;
        float permitted=length;
        for(int k=0;k<n;k++)if(RingObstacle(ringHits[k].collider))
            permitted=Mathf.Min(permitted,Mathf.Max(0f,ringHits[k].distance-.015f*K));
        Vector3 q=p+delta.normalized*permitted;
        // The clamped one-dimensional interval cannot cross the opponent,
        // even on a low-frame-rate step or a knockback against the ropes.
        Vector3 shift=q-p;
        if(shift.sqrMagnitude<1e-10f)return;
        // Sweep cannot detect an initial overlap; reject an overlapping
        // destination unless it reduces the existing penetration.
        int overlaps=Physics.OverlapCapsuleNonAlloc(low+shift,high+shift,radius*.98f,ringOverlap,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(overlaps==ringOverlap.Length)return;
        for(int k=0;k<overlaps;k++)if(RingObstacle(ringOverlap[k]))return;
        float x=ramka.InverseTransformPoint(q).x;
        aktor[i].localPosition=new Vector3(x,0f,0f);
    }
    void PlayerInput(float dt)
    {
        if(!Application.isMobilePlatform)
        {
            if(Input.GetKeyDown(KeyCode.A))Nacisniety(BraxObozPrzyciski.Lewo);
            if(Input.GetKeyDown(KeyCode.D))Nacisniety(BraxObozPrzyciski.Prawo);
            if(Input.GetKeyDown(KeyCode.G))Nacisniety(BraxObozPrzyciski.Chwyt);
            if(Input.GetKeyDown(KeyCode.J))Nacisniety(BraxObozPrzyciski.P1);
            if(Input.GetKeyDown(KeyCode.K))Nacisniety(BraxObozPrzyciski.P2);
            if(Input.GetKeyDown(KeyCode.U))Nacisniety(BraxObozPrzyciski.K1);
            if(Input.GetKeyDown(KeyCode.I))Nacisniety(BraxObozPrzyciski.K2);
            if(Input.GetKeyDown(KeyCode.L))Nacisniety(BraxObozPrzyciski.Unik);
            if(Input.GetKeyDown(KeyCode.O))Nacisniety(BraxObozPrzyciski.Combo);
        }
        bool forward=TowardOpponent();
        if(!forward)taps.Release();
        int dir=(forward?1:0)-(AwayFromOpponent()?1:0);
        bool low=BraxObozPrzyciski.NiskiBlok||(!Application.isMobilePlatform&&Input.GetKey(KeyCode.S));
        duel.Walk(0,dir*(taps.Running?RunRate:WalkRate)*dt,taps.Running,Held(BraxObozPrzyciski.Garda,KeyCode.LeftControl),low);
    }

    void Ai(float dt)
    {
        var f=duel[1];
        if(!f.Free||duel.InPair||duel.TakingExitStep(1))return;
        var mode=rodzaj==Rodzaj.Trening?Tryby[tryb]:CampTraining.Spar;
        if (mode == CampTraining.Spar)
        { BraxObozAiWalki.Krok(duel, 1, przeciwnik, charakterAi, dt, rodzaj == Rodzaj.Turniej); return; }
        bool active=duel[0].Attack!=null;
        aiDelay=Mathf.Max(0f,aiDelay-dt);guardTime=Mathf.Max(0f,guardTime-dt);
        if(mode==CampTraining.Spar && active && !sawAttack)
        {
            double response=los.NextDouble();
            if(response<.15)duel.Press(1,response<.06?Duel.Button.Retreat:Duel.Button.Dodge);
            else if(response<.46){guardTime=.85f;lowGuard=los.NextDouble()<.3;}
        }
        sawAttack=active;
        bool block=mode==CampTraining.Block||mode==CampTraining.Spar&&guardTime>0f;
        int move=mode==CampTraining.Spar?choice:cios;
        bool combo=mode==CampTraining.Spar&&f.Energy==100;
        float wanted=combo?f.Style.Combo.Distance:f.Style.Attacks[move].Distance;
        float offset=duel.Gap-wanted;
        float step=Mathf.Clamp(offset,-WalkRate*dt,WalkRate*dt);
        if(mode==CampTraining.Move)step=duel.Gap>1.85f?WalkRate*dt:duel.Gap<.94f?-WalkRate*dt:Mathf.Sin(Time.time*1.6f)*WalkRate*dt;
        else if(Mathf.Abs(offset)<.04f||mode==CampTraining.Bag)step=0f;
        duel.Walk(1,step,false,block,lowGuard&&mode==CampTraining.Spar);
        if(block||!f.Free||aiDelay>0f||!duel[0].Targetable||mode==CampTraining.Move||mode==CampTraining.Bag||
           (mode==CampTraining.Counter&&!active)||duel.Gap>wanted+.10f)return;
        bool grab=f.Style.Throws.Length>0&&mode==CampTraining.Spar&&!combo&&duel.Gap<=.85f&&los.NextDouble()<.14;
        if(grab)duel.Press(1,los.Next(2)==0?Duel.Button.P1:Duel.Button.P2,false,false,true);
        else if(combo)duel.Press(1,Duel.Button.Combo);
        else duel.Press(1,DrillButtons[move],move>=4);
        choice=los.NextDouble()<.36?4+los.Next(2):los.Next(DrillButtons.Length);
        aiDelay=rodzaj==Rodzaj.Turniej?.24f:.42f;
    }
    void Update()
    {
        if(!Aktywna)return;
        if(!brax||!nyxa||!gracz){Zakoncz();return;}
        if(gracz.Paused||BraxObozInstrukcja.Blokuje(gracz)||wynik.Length>0)return;
        if(!Application.isMobilePlatform&&Input.GetKeyDown(KeyCode.Escape)){Zakoncz();return;}
        float dt=Mathf.Min(Time.deltaTime,.15f);
        if(dt<=0f)return;
        if(roundBreak>0f)
        {
            duel.ShowResult(dt);roundBreak-=dt;
            if(roundBreak<=0f)
            {
                if(KoniecMeczu)Wynik();
                else {round++;ResetRound();}
            }
            return;
        }
        if(countdown>0f)
        {
            duel.Step(dt); countdown-=dt;
            Status(countdown>0f?Mathf.CeilToInt(countdown).ToString():"WALKA!",.25f);return;
        }
        if(duel.InPair)taps.Reset();
        PlayerInput(dt);Ai(dt);
        // Substep only active exchanges. Both rigs share each simulation instant.
        int steps=(duel[0].Attack!=null||duel[1].Attack!=null||duel.InPair)?Mathf.Max(1,Mathf.CeilToInt(dt*90f)):1;
        for(int tick=0;tick<steps;tick++)
        {
            duel.Step(dt/steps);
            if(duel.Knockout)break;
        }
        foreach(var lina in linyWalki)if(lina)lina.NaciskZawodnikow(kosciWalki);
        if(rodzaj==Rodzaj.Trening)return;
        remaining=Mathf.Max(0f,remaining-dt);
        if(remaining>0f&&!duel.Knockout)return;
        int won=duel[0].Hp==duel[1].Hp?-1:duel[0].Hp>duel[1].Hp?0:1;
        if(won==0)playerWins++;
        else if(won==1)opponentWins++;
        bool last=KoniecMeczu;
        if(last)winner=playerWins==opponentWins?-1:playerWins>opponentWins?0:1;
        roundBreak=duel.EndRound(last?winner:won,last);
        Status(duel.Knockout?"KO":"KONIEC RUNDY",2f);
    }
    void Wynik()
    {
        bool wygrana = winner == 0, remis = winner < 0;
        string tekst = remis ? "REMIS" : wygrana ? "WYGRYWASZ" : "WYGRYWA "+BraxObozPlan.Rywal;
        tekst += "  " + playerWins + " : " + opponentWins;
        if (rodzaj == Rodzaj.Sparing)
        {
            if (!remis) tekst += "\n" + BraxStatystyki.Sparing(wygrana);
            bool punktowany=sparingPunktowany&&BraxObozPlan.Sparing(winner,dzienMeczu,numerSparingu,playerWins,opponentWins);
            tekst+=punktowany?"\nLIGA · +"+(remis?1:wygrana?3:0)+" PKT · SPARINGI "+BraxObozPlan.SparingiDzis+"/"+BraxObozPlan.WymaganeSparingi:"\nSPARING TOWARZYSKI";
        }
        else if (rodzaj == Rodzaj.Turniej) tekst += "\n" + BraxObozPlan.Turniej(przeciwnik,playerWins,opponentWins);
        wynik = tekst;
        if (Koniec != null) Koniec(rodzaj, remis ? -1 : wygrana ? 0 : 1);
        if(liga&&liga.enabled&&liga.Rozmowy)liga.Rozmowy.WynikWalki(zawodnikMeczu,przeciwnik,winner);
        Debug.Log("BRAXHORN_OBOZ_WALKA koniec " + rodzaj + " · " + tekst.Replace('\n', ' '));
    }

    void Status(string s, float sekundy) { status = s; statusDo = Time.unscaledTime + sekundy; }

    // ---------------- kamera ringu ----------------
    void PrzejmijKamereWalki()
    {
        kameraWalki = gracz.view;
        if (!kameraWalki) return;
        poprzedniaNear = kameraWalki.nearClipPlane;
        kameraWalki.orthographic=false; kameraWalki.ResetProjectionMatrix(); kameraWalki.ResetWorldToCameraMatrix();
        helperKamery = kameraWalki.GetComponent<BraxClaudeKamera>();
        helperBylWlaczony = helperKamery && helperKamery.enabled;
        if (helperKamery) helperKamery.enabled = false;
        // Locate only the physical rope sides of this ring, not those of another arena.
        var strony=new System.Collections.Generic.List<BraxLina>();
        foreach(var lina in FindObjectsByType<BraxLina>(FindObjectsSortMode.None))
        {
            if(!lina.oboz)continue;
            Vector3 mid=(lina.a+lina.b)*.5f;mid.y=miejsce.transform.position.y;
            if(Vector3.Distance(mid,miejsce.transform.position)>5.2f*K)continue;
            strony.Add(lina);lina.PrzejmijNaciskWalki(true);
        }
        linyWalki=strony.ToArray();
        graniceLin[0]=graniceLin[1]=miejsce.polowa/K;
        foreach(var lina in linyWalki)
        {
            float znak=Vector3.Dot(lina.naZewnatrz,ramka.right);
            Vector3 local=ramka.InverseTransformPoint((lina.a+lina.b)*.5f);
            if(Mathf.Abs(znak)>.8f)graniceLin[znak<0?0:1]=Mathf.Abs(local.x)+(lina.maksUgiecie-lina.promien)/K;
        }
        for (int i=0;i<2;i++)
        {
            // Arena renderers deliberately have huge culling bounds. Use the
            // actual articulated skeleton, including hands/feet, instead.
            var bones=new System.Collections.Generic.List<Transform>();
            foreach (var bone in poza[i].GetComponentsInChildren<Transform>(true))
            {
                if(bone.name.StartsWith("mixamorig",StringComparison.Ordinal)) bones.Add(bone);
                if(bone.name=="mixamorigHead") glowy[i]=bone;
            }
            kosciWalki[i]=bones.ToArray();
        }
    }

    void OddajKamereWalki()
    {
        foreach(var lina in linyWalki)if(lina)lina.PrzejmijNaciskWalki(false);
        linyWalki=Array.Empty<BraxLina>();
        if (kameraWalki) kameraWalki.nearClipPlane = poprzedniaNear;
        if (helperKamery) helperKamery.enabled = helperBylWlaczony;
        kameraWalki=null; helperKamery=null;
        for (int i=0;i<2;i++) { kosciWalki[i]=null; glowy[i]=null; }
    }

    // Camera-only clipping: keep a safe distance before the closest fighter
    // (including outstretched limbs). The foreground ropes/mesh never collide
    // with, or change, the actual arena or the character controllers.
    internal static float BezpiecznaNear(float minDepth,float scale,float fallback)
        => Mathf.Max(fallback,minDepth-.45f*scale);

    float NajblizszyZawodnik(Camera cam)
    {
        float depth=float.PositiveInfinity;
        for(int i=0;i<2;i++)
        {
            if(kosciWalki[i]==null || kosciWalki[i].Length==0) return float.PositiveInfinity;
            foreach(var bone in kosciWalki[i])
            {
                if(!bone) continue;
                depth=Mathf.Min(depth,Vector3.Dot(bone.position-cam.transform.position,cam.transform.forward));
            }
        }
        return depth;
    }

    void LateUpdate()
    {
        if (!Aktywna || !gracz || !gracz.view || !aktor[0] || !aktor[1] || gracz.Paused) return;
        var cam = gracz.view; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        Vector3 a = aktor[0].position, b = aktor[1].position, srodek = (a + b) * .5f;
        float odstep = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
        // Frame both full bodies with a primarily side-on fighting camera.
        float top = ramka.position.y + 1.95f*K;
        for (int i=0;i<2;i++) if(glowy[i]) top=Mathf.Max(top,glowy[i].position.y+.30f*K);
        bool paired=duel!=null&&duel.InPair;
        float pole=Mathf.Max(3.8f*K,odstep+2.0f*K);
        // Account for actual outstretched limbs, never inflated renderer bounds.
        float halfWidth=0f,maxDepth=.78f*K;
        for(int i=0;i<2;i++)if(kosciWalki[i]!=null)foreach(var bone in kosciWalki[i])
        {
            if(!bone)continue;Vector3 v=bone.position-srodek;
            if(paired)top=Mathf.Max(top,bone.position.y+.20f*K);
            halfWidth=Mathf.Max(halfWidth,Mathf.Abs(Vector3.Dot(v,fightAxis)));
            maxDepth=Mathf.Max(maxDepth,Mathf.Abs(Vector3.Dot(v,FightDepth)));
        }
        float height=Mathf.Max(2.64f*K,top-ramka.position.y+.36f*K);
        pole=Mathf.Max(pole,2f*(halfWidth+.35f*K));
        float tanV=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        float tanH=tanV*Mathf.Max(.5f,cam.aspect);
        float d=Mathf.Clamp(Mathf.Max(pole*.5f/tanH,height*.5f/tanV)*1.12f+maxDepth,2.45f*K,9f*K);
        var cel=new Vector3(srodek.x,ramka.position.y+height*.48f,srodek.z);
        // Keep a constant camera side and generous frame throughout the exchange.
        Vector3 bok=-FightDepth;
        var poz=cel+bok*d+Vector3.up*(.24f*K);
        if (!kamGotowa) { kamPoz = poz; kamCel = cel; kamGotowa = true; }
        float k = 1f - Mathf.Exp(-dt * 6f);
        kamCel = Vector3.Lerp(kamCel, cel, k);
        float oldDistance=Vector3.Dot(kamPoz-kamCel,bok);
        float distance=Mathf.Lerp(oldDistance,d,k);
        // A fast separation has priority over smoothing at the frame edge.
        float centerLag=Mathf.Abs(Vector3.Dot(srodek-kamCel,fightAxis));
        distance=Mathf.Max(distance,(halfWidth+centerLag)/tanH+maxDepth+.18f*K);
        if(paired)distance=Mathf.Max(distance,(top-kamCel.y)/tanV+maxDepth+.10f*K);
        kamPoz=kamCel+bok*distance+Vector3.up*(.24f*K);
        cam.transform.position = kamPoz; cam.transform.LookAt(kamCel);
        float depth=NajblizszyZawodnik(cam);
        if (!float.IsInfinity(depth) && !float.IsNaN(depth))
            cam.nearClipPlane=BezpiecznaNear(depth,K,Mathf.Max(.15f,poprzedniaNear));
    }

    // ---------------- HUD walki ----------------
    public bool Zajmuje(Vector2 ekran)
    {
        if (!Aktywna) return false;
        foreach (var r in new[] { rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec }) if (BraxDotyk.W(ekran, r)) return true;
        return false;
    }

    void OnGUI()
    {
        if (!Aktywna || gracz.Paused || BraxObozInstrukcja.Blokuje(gracz)) return;
        BraxObozPodpowiedzi.Rysuj(this);
        GUI.depth = 1;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        bool rys = Event.current.type == EventType.Repaint;
        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var stP = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleRight);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter);
        float pw=sa.width*.34f, ph=s*.026f, top=sa.y+s*.022f;
        var l=new Rect(sa.x+s*.035f,top+s*.044f,pw,ph);
        var p=new Rect(sa.xMax-s*.035f-pw,top+s*.044f,pw,ph);
        if(rys)
        {
            var ink=new Color(.012f,.035f,.022f,.91f);
            var gold=new Color(.96f,.82f,.53f);
            for(int i=0;i<2;i++)
            {
                var bar=i==0?l:p; var f=duel[i]; bool right=i==1;
                Rect name=new Rect(bar.x,top,pw,s*.044f);
                if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(name,ink);
                name.xMin+=s*.018f;name.xMax-=s*.018f;
                BraxObozPodpowiedzi.Tekst(name,right?BraxObozPlan.Rywal:BraxObozPlan.Gracz,right?stP:st,BraxGui.Biel);
                Pasek(bar,f.Hp*.01f,new Color(.34f,.98f,.20f),right);
                Rect gauge=new Rect(right?bar.xMax-pw*.52f:bar.x,bar.yMax+s*.006f,pw*.52f,s*.029f);
                if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(gauge,ink);
                BraxObozPodpowiedzi.Tekst(gauge,"COMBO "+f.Energy+"%",maly,f.Energy==100?gold:BraxGui.Biel);
                gauge.y+=gauge.height;gauge.height=s*.012f;
                Pasek(gauge,f.Energy*.01f,f.Energy==100?gold:BraxGui.Akcent,right);
            }
            Rect center=new Rect(l.xMax+s*.015f,top,p.x-l.xMax-s*.03f,s*.119f);
            if(BraxObozPodpowiedzi.Widoczne)BraxGui.Zaokraglony(center,s*.023f,ink);
            string mode=rodzaj==Rodzaj.Trening?"TRENING":rodzaj==Rodzaj.Sparing&&!sparingPunktowany?
                "TOW. "+round+"/3":round > 3 ? "DOGRYWKA " + (round - 3) : "RUNDA "+round+"/3";
            BraxObozPodpowiedzi.Tekst(new Rect(center.x,top,center.width,s*.037f),mode,maly,BraxGui.Biel);
            string clock=rodzaj==Rodzaj.Trening?"∞":Mathf.CeilToInt(remaining).ToString();
            BraxObozPodpowiedzi.Tekst(new Rect(center.x,top+s*.031f,center.width,s*.052f),clock,BraxGui.Styl(Mathf.RoundToInt(s*.045f),true,TextAnchor.MiddleCenter),BraxGui.Akcent);
            BraxObozPodpowiedzi.Tekst(new Rect(center.x,top+s*.082f,center.width,s*.029f),playerWins+"    ·    "+opponentWins,maly,gold);
            bool dialogWalki=liga&&liga.Rozmowy&&liga.Rozmowy.Trwa&&!string.IsNullOrEmpty(liga.Rozmowy.Napis);
            if (Time.unscaledTime < statusDo && !dialogWalki)
            {
                var duzy = BraxGui.Styl(Mathf.RoundToInt(s * (status.Length <= 6 ? .09f : .04f)), true, TextAnchor.MiddleCenter);
                BraxObozPodpowiedzi.Tekst(new Rect(sa.x, sa.y + sa.height * .2f, sa.width, s * .12f), status, duzy, BraxGui.Biel);
            }
        }
        // górne przyciski: WYJDŹ, tryb treningu, ćwiczony cios Nyxy, TRENING ↔ SPARING
        float bh = s * .065f, by = l.yMax + s * .066f, x = sa.x + s * .03f;
        rWyjdz = new Rect(x, by, s * .2f, bh); x += rWyjdz.width + s * .015f;
        bool trening = rodzaj == Rodzaj.Trening;
        rTryb = trening ? new Rect(x, by, s * .42f, bh) : Brak; if (trening) x += rTryb.width + s * .015f;
        bool ciosNyxy = trening && (Tryby[tryb] == CampTraining.Repeat || Tryby[tryb] == CampTraining.Counter);
        rCios = ciosNyxy ? new Rect(x, by, s * .36f, bh) : Brak; if (ciosNyxy) x += rCios.width + s * .015f;
        rZmien = rodzaj != Rodzaj.Turniej ? new Rect(x, by, s * .26f, bh) : Brak;
        if (Pigulka(rWyjdz, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        if (trening && Pigulka(rTryb, "TRYB: " + NazwyTrybow[tryb], BraxGui.SzkloMocne, s)) { tryb = (tryb + 1) % Tryby.Length; aiDelay=0f; Status(NazwyTrybow[tryb], 1.5f); }
        if (ciosNyxy && Pigulka(rCios, BraxObozPlan.Rywal+" · "+NazwaAtaku(), BraxGui.SzkloMocne, s)) { cios = (cios + 1) % Math.Max(1, DrillButtons.Length); aiDelay=0f; }
        if (rodzaj != Rodzaj.Turniej && wynik.Length==0 && Pigulka(rZmien, trening ? "SPARING" : "TRENING", BraxGui.AkcentCiemny, s))
        {ZmienTryb(trening);return;}
        // wynik sparingu / turnieju
        if (wynik.Length > 0)
        {
            var panel = new Rect(Screen.width * .5f - s * .46f, Screen.height * .5f - s * .22f, s * .92f, s * .44f);
            if (rys)
            {
                if(BraxObozPodpowiedzi.Widoczne)BraxGui.Zaokraglony(panel, s * .03f, BraxGui.Panel);
                BraxObozPodpowiedzi.Tekst(new Rect(panel.x + s * .03f, panel.y + s * .02f, panel.width - s * .06f, s * .22f), wynik,
                    BraxGui.Styl(Mathf.RoundToInt(s * .036f), true, TextAnchor.MiddleCenter, true), BraxGui.Biel);
            }
            rDalej = rodzaj == Rodzaj.Turniej ? Brak : new Rect(panel.x + s * .04f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            rKoniec = new Rect(panel.x + panel.width * .5f + s * .02f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            if (rodzaj != Rodzaj.Turniej && Pigulka(rDalej, "JESZCZE RAZ", BraxGui.AkcentCiemny, s))
            {
                PowtorzMecz();
                return;
            }
            if (Pigulka(rKoniec, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        }
        else rDalej = rKoniec = Brak;
    }

    static readonly Rect Brak = new Rect(-1000, -1000, 0, 0);

    static bool Pigulka(Rect r, string tekst, Color kolor, float s)
    {
        if (Event.current.type == EventType.Repaint)
        {
            BraxGui.Pigulka(r, kolor);
            BraxObozPodpowiedzi.Klawisz(r, tekst, BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        }
        return BraxDotyk.Klik(r);
    }

    static void Pasek(Rect r, float v, Color c, bool odPrawej)
    {
        v = Mathf.Clamp01(v);
        BraxGui.Prostokat(r, new Color(.80f,1f,.80f,.84f));
        float edge=Mathf.Max(1f,r.height*.10f);
        r=new Rect(r.x+edge,r.y+edge,r.width-2*edge,r.height-2*edge);
        BraxGui.Prostokat(r, new Color(.01f,.025f,.01f,.94f));
        if (v <= .001f) return;
        float w = r.width * v;
        BraxGui.Prostokat(new Rect(odPrawej ? r.xMax - w : r.x, r.y, w, r.height), c);
    }
}
