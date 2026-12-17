using UnityEngine;

// Full-body clips are sampled on the Arena rig while this station owns the player.
[DefaultExecutionOrder(180)]
public sealed class BraxObozCwiczenie : MonoBehaviour, IBraxInterakcja
{
    public enum Rodzaj { Lina, Drazek, Skakanka }
    public Rodzaj rodzaj;
    BraxObozPlan.ProbaTreningowa proba;
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public AnimationClip klip;
    public Vector3 punkt, podejscie;
    public float limitLiny;
    public MeshCollider wysokiDrazek;
    public float polowaDrazka;
    public LineRenderer skakanka;

    public static bool Trwa => aktywne;
#if UNITY_EDITOR
    public static void KrokKontroli()
    {
        var e=aktywne;
        if(!e||e.gracz.Paused)return;
        if(e.Lina)
        {
            if(e.MozePrzechwycic)e.PrzechwytLiny(e.NastepnaLewa);
        }
        else if(e.Drazek)
        {
            if(!e.PodskoczDoDrazka())e.NacisnijDrazek(!e.opuszczaDrazek);
        }
        else if(e.Skakanka)
        {
            if(e.NajlepszaSeriaSkakanki>=12){e.ProsbaKoncaSkakanki();return;}
            float doSkoku=(e.fazaSkokuSkakanki-e.FazaSkakanki)*e.okresSkakanki;
            if(doSkoku>=0f&&doSkoku<=.10f)e.SkoczNaSkakance();
        }
    }
#endif
    static BraxObozCwiczenie aktywne;
    public static void Przerwij(BraxGymPlayer player){if(aktywne&&aktywne.gracz==player)aktywne.Zwolnij();}
    Transform lewa, prawa, stopaL, stopaP, biodra;
    Vector3 chwytL, chwytP;
    // Rope spin and the existing jump clip use independent clocks.
    const float ObrotSkakankiSek=.88f, MinObrotSkakankiSek=.70f, PrzyspieszenieSkakanki=.045f, PauzaPoZaczepieniu=.75f;
    const float RopeFloorClearance=.008f, RopeHalfStance=.095f;
    float przesuniecieOsiLinki, czasDoSzczytuSkoku, buforSkoku;
    bool skokOczekuje;
    const int ProbkiSkakanki=49;
    float obrotSkakanki, czasSkakanki, czasSkokuSkakanki, pauzaSkakanki, akumulatorSkakanki;
    float dlugoscSkakanki, promienSkakanki, podeszwaL, podeszwaP;
    bool skokSkakanki, zaczepienieSkakanki, przeszlaPodObiema, przeszlaPodLewa, przeszlaPodPrawa;
    float fazaSkokuSkakanki, okresSkakanki, zmierzonySkokSkakanki;
    bool kontaktButaSkakanki;
    int pomylkiSkakanki, najlepszaSeriaSkakanki, punktySeriiSkakanki;
    bool wynikSkakankiZapisany, koniecSkakankiOczekuje;
    public float TempoSkakanki=>60f/Mathf.Max(.01f,okresSkakanki);
    public int PunktySkakanki=>punktySeriiSkakanki;
    public int NajlepszaSeriaSkakanki=>najlepszaSeriaSkakanki;
    Transform palecL,palecP,palecDloniL,palecDloniP,kolanoL,kolanoP;
    Vector3 przodSkakanki,bokSkakanki;
    readonly Vector3[] punktySkakanki=new Vector3[ProbkiSkakanki];
    public float FazaSkakanki=>obrotSkakanki;
    public int PoprawneSkoki=>powtorzenia;
    public int PomylkiSkakanki=>pomylkiSkakanki;
    bool prosbaZejscia;
    int cykleLiny;
    readonly BraxObozKadr kadr=new BraxObozKadr();
    Vector3 pozycjaPowrotu, pozycjaCwiczenia, przesuniecieKamery, kierunek;
    Quaternion orientacjaKamery;
    float yawPowrotu, czas, wzrostCyklu, warstwaPodloza;
    int powtorzenia;
    bool wykonuje, zjazd;
    float stopaLStart, stopaPStart, czasBezChwytu;

    bool Lina => rodzaj == Rodzaj.Lina;
    bool Skakanka => rodzaj == Rodzaj.Skakanka;
    const int SerieLiny = 3, MaksKolejkaLiny = 3;
    const float TempoLinyMin = 1.8f, TempoLinyMax = 4f;
    const float PredkoscZjazduLiny = 6f, MaksCzasZjazduLiny = 1.15f, PrzejsciePozyZjazdu = .18f;
    bool Drazek => rodzaj == Rodzaj.Drazek;
    int Cel => Lina ? SerieLiny : celDrazka;
    int celDrazka, poziomDrazka;
    float szczytDrazka, celCzasDrazka, tempoDrazka, czasTestuDrazka, podlozeDrazka;
    bool opuszczaDrazek, zaliczylGoreDrazka, ruszylDrazek, skaczeDoDrazka;
    float skokDrazkaCzas, skokDrazkaTrwa, wysokoscProbyDrazka, podlogaStartSkoku;
    bool przygotowanyChwytDrazka, oczekujeNaPodskokDrazka;
    // Assisted vertical jump, fitted to the measured original crossbar.
    const float MaksWybicieDrazka=1.05f;
    AnimationClip klipSkokuDrazka;
    Vector3[] pozaLotuDrazka;
    Quaternion[] obrotyLotuDrazka;
    const float PrzygotowanieSkokuDrazka=.18f;
    float rytmDrazka, karaDrazka, blokadaRytmuDrazka;
    float WskaznikDrazka => Mathf.PingPong(rytmDrazka,1f);
    float OknoDrazka => Mathf.Lerp(.24f,.36f,BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila)/100f);
    bool CzekaDrazek => ruszylDrazek && !oczekujeNaPodskokDrazka && !skaczeDoDrazka && Mathf.Abs(celCzasDrazka-czas)<.0001f;
    Vector3 startSkokuDrazka;
    float odstepPodeszwyDrazka, wysokoscGoryDrazka;
    Quaternion orientacjaPozyDrazka=Quaternion.identity;
    Vector3 skalaPozyDrazka=Vector3.one;
    Transform glowa, szyja, ramieL, ramieP, lokiecL, lokiecP;
    Transform[] kosciSkoku;
    Vector3[] startKosciSkoku;
    Quaternion[] startObrotySkoku;
    const float TempoDrazkaMin=.85f, TempoDrazkaMax=2.6f;
    int fazyLiny, zleconeFazyLiny;
    float zegarLiny, startSeriiLiny, tempoLiny, hipStartLiny, wysZjazduLiny, blendZjazduLiny;
    readonly float[] czasySeriiLiny = new float[SerieLiny];
    bool czasLinyRuszył, anulujLine, bladLiny;
    enum WejscieLiny { Marsz, Chwyt, Gotowy }
    WejscieLiny wejscieLiny;
    Vector3 startChwytuLiny;
    float czasChwytuLiny, czasBlokadyPodejscia;
    const float CzasChwytuLiny = .32f;
    int pomylkiLiny, potrzebneChwyty;
    float ostatniChwyt, odstepChwytow, poczatekZasiegu;
    // The clip has two equal rises. Do not ask for a new hand while
    // the already accepted last reach is about to touch the finish.
    bool OstatniChwyt => potrzebneChwyty>0 && zleconeFazyLiny>=potrzebneChwyty;
    float predkoscUpadkuLiny;
    float startowaWysZjazdu, czasZjazdu, dlugoscZjazdu;
    Transform[] kosciZjazdu;
    Vector3[] pozycjeZjazdu;
    Quaternion[] obrotyZjazdu;
    public float CzasLiny => zegarLiny;
    public int SerieLinyGotowe => powtorzenia;
    public bool ZjezdzaPoLinie => Lina && zjazd;
    public bool NastepnaLewa => zleconeFazyLiny % 2 == 0;
    public bool MozePrzechwycic => Lina && aktywne == this && wejscieLiny == WejscieLiny.Gotowy && !zjazd && !anulujLine &&
        zleconeFazyLiny - fazyLiny < MaksKolejkaLiny && !OstatniChwyt;

    // One accepted input = one half of the existing two-hand animation.
    // A wrong hand resets the current ascent, preserving the running timer.
    public bool PrzechwytLiny(bool lewaReka)
    {
        if (!MozePrzechwycic || !gracz || gracz.Paused) return false;
        czasLinyRuszył = true;
        if (lewaReka != NastepnaLewa)
        {
            bladLiny = true;
            pomylkiLiny++;
            predkoscUpadkuLiny = 0f;
            BraxSport.Pokaz("POMYŁKA · POWTÓRZ SERIĘ", 2f);
            RozpocznijZjazdLiny(false);
            return false;
        }
        float odstep=zegarLiny-ostatniChwyt;
        odstepChwytow=zleconeFazyLiny==0 || odstep>.9f ? 0f :
            odstepChwytow<=0f ? odstep : Mathf.Lerp(odstepChwytow,odstep,.55f);
        ostatniChwyt=zegarLiny;
        zleconeFazyLiny++;
        return true;
    }

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (aktywne == this) Zwolnij();
    }

    public string Kontekst(Vector3 p)
    {
        if(Drazek && (!wysokiDrazek || wysokiDrazek.name!="pull_up_rack" || polowaDrazka<=0f)) return "";
        if (Trwa || !klip || !gracz || !gracz.ready || gracz.Paused || gracz.seat || gracz.vessel || gracz.autoGracza
            || !brax || !brax.Gotowy || brax.Przejete || brax.BezPrzesuniecia || BraxMinigra.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa || BraxObozWalka.Trwa
            || (p - podejscie).sqrMagnitude > 2f * 2f) return "";
        return Lina ? "CHWYĆ LINĘ" : Skakanka ? "START SKAKANKA" : "TRENUJ · DRĄŻEK";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        var instrukcja=Lina?BraxObozInstrukcja.Typ.Lina:Skakanka?BraxObozInstrukcja.Typ.Skakanka:BraxObozInstrukcja.Typ.Drazek;
        proba=new BraxObozPlan.ProbaTreningowa(Lina?BraxLigaTabela.Proba.Lina:
            Skakanka?BraxLigaTabela.Proba.Skakanka:BraxLigaTabela.Proba.Drazek);
        if(BraxObozInstrukcja.Przed(this,gracz,instrukcja,()=>Wykonaj(gracz.transform.position),proba.Punktowana))return true;
        if(!ZnajdzKosci())return false;
        if (proba.Punktowana && !BraxStatystyki.MaEnergie())
        {
            BraxSport.Pokaz("ZA MAŁO ENERGII", 2f);
            return true;
        }
        pozycjaPowrotu = gracz.transform.position;
        yawPowrotu = gracz.transform.eulerAngles.y + 180f;
        kierunek = transform.forward;
        if(Drazek)
        {
            poziomDrazka=BraxStatystyki.PoziomDrazka;celDrazka=BraxStatystyki.CelDrazka;
            opuszczaDrazek=zaliczylGoreDrazka=ruszylDrazek=skaczeDoDrazka=false;
            oczekujeNaPodskokDrazka=true;
            celCzasDrazka=czasTestuDrazka=rytmDrazka=karaDrazka=blokadaRytmuDrazka=0f;tempoDrazka=TempoDrazkaMin;
            podlozeDrazka=podejscie.y;czasBezChwytu=0f;
            orientacjaPozyDrazka=Quaternion.identity;skalaPozyDrazka=Vector3.one;
            brax.WrocDoSwobodnegoRuchu();
            klipSkokuDrazka=brax.postac.FindAction("JUMP")?.clip;
            kosciSkoku=brax.poza.GetComponentsInChildren<Transform>(true);
            startKosciSkoku=new Vector3[kosciSkoku.Length];startObrotySkoku=new Quaternion[kosciSkoku.Length];
            pozaLotuDrazka=new Vector3[kosciSkoku.Length];obrotyLotuDrazka=new Quaternion[kosciSkoku.Length];
            for(int k=0;k<kosciSkoku.Length;k++)
            {startKosciSkoku[k]=kosciSkoku[k].localPosition;startObrotySkoku[k]=kosciSkoku[k].localRotation;}
        }
        aktywne = this;
        brax.NaLinie = true;
        czas = 0f; powtorzenia = cykleLiny = 0; wykonuje = zjazd = prosbaZejscia = false;
        fazyLiny = zleconeFazyLiny = 0; zegarLiny = startSeriiLiny = 0f; tempoLiny = TempoLinyMin;
        czasLinyRuszył = anulujLine = bladLiny = false;
        pomylkiLiny = 0; predkoscUpadkuLiny = 0f;
        System.Array.Clear(czasySeriiLiny, 0, czasySeriiLiny.Length);
        if (Lina)
        {
            wejscieLiny = WejscieLiny.Marsz;
            czasBlokadyPodejscia = czasChwytuLiny = 0f;
            UstawUjecieCwiczenia();
            return true;
        }
        // Align the sampled pose to the apparatus, then keep the anchor fixed.
        gracz.TravelTo(podejscie, transform.eulerAngles.y + 180f);
        brax.poza.transform.localPosition = Vector3.zero;
        brax.poza.transform.localRotation = Quaternion.identity;
        brax.poza.transform.localScale = Vector3.one;
        Probkuj(0f);
        if(Drazek)
        {
            Vector3 side=Vector3.ProjectOnPlane(ramieP.position-ramieL.position,Vector3.up);
            Vector3 front=Vector3.Cross(side,Vector3.up);
            var parent=brax.poza.transform.parent;
            if(front.sqrMagnitude<.0001f||!parent){Zwolnij();return false;}
            Vector3 axis=parent.InverseTransformDirection(Vector3.up);
            float yaw=Vector3.SignedAngle(front,kierunek,Vector3.up);
            orientacjaPozyDrazka=Quaternion.AngleAxis(yaw,axis)*brax.poza.transform.localRotation;
            skalaPozyDrazka=brax.poza.transform.localScale;
            Probkuj(0f);
        }
        var chwyt = Drazek?SrodekChwytuDrazka():SrodekDloni();
        var przesun = punkt - chwyt;
        if (Skakanka)
        {
            warstwaPodloza = podejscie.y;
            // Measure the actual bottom of the visible skinned shoes, not ankle height.
            przesun = Vector3.up * (warstwaPodloza - DolSiatkiSkakanki());
        }
        pozycjaCwiczenia = podejscie + przesun;
        PrzesunGracza(pozycjaCwiczenia);
        chwytL = Drazek?PunktDloniDrazka(lewa):lewa.position; chwytP = Drazek?PunktDloniDrazka(prawa):prawa.position;
        if(Drazek)
        {
            Physics.SyncTransforms();
            // Calibration is a silent measurement, not permission to skip
            // the visible attempt. If unreachable, jump and land without credit.
            przygotowanyChwytDrazka=PrzygotujChwytDrazka();
            // PrzygotujChwytDrazka selects only a complete validated cycle.
            Vector3 hang=pozycjaCwiczenia;
            Vector3 beneath=new Vector3(hang.x,podlozeDrazka,hang.z);
            if(Physics.Raycast(beneath+Vector3.up*.6f*BraxObozZawodnik.K,Vector3.down,out var floor,1.3f*BraxObozZawodnik.K,~(1<<8),QueryTriggerInteraction.Ignore))
                podlozeDrazka=floor.point.y+.004f*BraxObozZawodnik.K;
            beneath.y=podlozeDrazka;
            PrzesunGracza(beneath);
            PrzywrocPozeStartuDrazka();
            startSkokuDrazka=beneath+Vector3.up*(podlozeDrazka-DolSiatkiSkakanki());
            PrzesunGracza(startSkokuDrazka);
            podlogaStartSkoku=NizszaStopa()-podlozeDrazka;
            float h=hang.y-startSkokuDrazka.y;
            if(h<.08f*BraxObozZawodnik.K || h>MaksWybicieDrazka*BraxObozZawodnik.K)
                przygotowanyChwytDrazka=false;
            wysokoscProbyDrazka=przygotowanyChwytDrazka?h:.42f*BraxObozZawodnik.K;
            skokDrazkaTrwa=PrzygotowanieSkokuDrazka+Mathf.Max(.36f,Mathf.Sqrt(2f*wysokoscProbyDrazka/9.81f));
            if(!przygotowanyChwytDrazka)skokDrazkaTrwa=PrzygotowanieSkokuDrazka+2f*Mathf.Sqrt(2f*wysokoscProbyDrazka/9.81f);
            skokDrazkaCzas=0f;skaczeDoDrazka=false;
            PrzywrocPozeStartuDrazka();
            PrzesunGracza(startSkokuDrazka);
            Debug.Log("BRAX_CAMP_PULLUP waiting for jump; required metres="+(h/BraxObozZawodnik.K)+" gripCandidate="+przygotowanyChwytDrazka);
        }
        UstawUjecieCwiczenia();
        if(Skakanka)
        {
            wynikSkakankiZapisany=false;koniecSkakankiOczekuje=false;punktySeriiSkakanki=0;powtorzenia=najlepszaSeriaSkakanki=pomylkiSkakanki=0;
            if(!PrzygotujSkakanke())
            {
                Zwolnij();BraxSport.Pokaz("SKAKANKA · BŁĄD USTAWIENIA POSTACI",3f);return true;
            }
        }
        return true;
    }

    void UstawUjecieCwiczenia()
    {
        if (gracz.view)
        {
            kadr.Reset();
            // Each station chooses its own shot; never inherit a random walking angle.
            float K = BraxObozZawodnik.K;
            Vector3 bok = Vector3.Cross(Vector3.up, kierunek).normalized;
            Vector3 offset = Skakanka ? kierunek * 4.4f :
                Lina ? bok * 3.5f + kierunek * 1.8f : bok * 3.2f + kierunek * 1.8f;
            przesuniecieKamery = (offset + Vector3.up * 1.7f) * K;
            orientacjaKamery = Quaternion.LookRotation(Vector3.up * (1.05f * K) - przesuniecieKamery);
        }
    }

    BraxObozRuchStanowiska.Dlon dlonL,dlonP;
    Vector3 uchwytLinkiL,uchwytLinkiP;

    bool ZnajdzKosci()
    {
        var kosci=brax.poza.GetComponentsInChildren<Transform>(true);
        dlonL=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigLeftHand");
        dlonP=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigRightHand");
        if(!dlonL.Gotowa || !dlonP.Gotowa)return false;
        foreach (var t in kosci)
        {
            switch (t.name)
            {
                case "mixamorigLeftHand": lewa = t; break;
                case "mixamorigRightHand": prawa = t; break;
                case "mixamorigLeftFoot": stopaL = t; break;
                case "mixamorigLeftToeBase": palecL=t;break;
                case "mixamorigRightToeBase": palecP=t;break;
                case "mixamorigLeftHandMiddle1": palecDloniL=t;break;
                case "mixamorigRightHandMiddle1": palecDloniP=t;break;
                case "mixamorigLeftLeg": kolanoL=t;break;
                case "mixamorigRightLeg": kolanoP=t;break;
                case "mixamorigRightFoot": stopaP = t; break;
                case "mixamorigHips": biodra = t; break;
                case "mixamorigHead": glowa=t; break;
                case "mixamorigNeck": szyja=t; break;
                case "mixamorigLeftArm": ramieL=t; break;
                case "mixamorigRightArm": ramieP=t; break;
                case "mixamorigLeftForeArm": lokiecL=t; break;
                case "mixamorigRightForeArm": lokiecP=t; break;
            }
        }
        return lewa && prawa && biodra && (!Lina || (stopaL && stopaP)) && (!Skakanka || (stopaL && stopaP && palecL && palecP && palecDloniL && palecDloniP && ramieL && ramieP && lokiecL && lokiecP && glowa && kolanoL && kolanoP && skakanka)) &&
            (!Drazek || (stopaL && stopaP && glowa && szyja && ramieL && ramieP && lokiecL && lokiecP && palecDloniL && palecDloniP));
    }

    Vector3 SrodekDloni() => Lina ? (dlonL.Srodek(.025f)+dlonP.Srodek(.025f))*.5f : (lewa.position+prawa.position)*.5f;
    float NajwyzszaDlon() => Mathf.Max(dlonL.Srodek(.025f).y,dlonP.Srodek(.025f).y);
    float NizszaStopa() => Mathf.Min(stopaL.position.y, stopaP.position.y);

    void Probkuj(float sekunda)
    {
        klip.SampleAnimation(brax.poza.gameObject,sekunda);
        if(Skakanka)brax.poza.transform.localPosition=Vector3.zero;
        if(Drazek)
        {
            brax.poza.transform.localPosition=Vector3.zero;
            brax.poza.transform.localRotation=orientacjaPozyDrazka;
            brax.poza.transform.localScale=skalaPozyDrazka;
        }
    }

    Vector3 PunktDloniDrazka(Transform hand)
    {
        return (hand==lewa?dlonL:dlonP).Srodek(.024f);
    }
    Vector3 SrodekChwytuDrazka()=>(PunktDloniDrazka(lewa)+PunktDloniDrazka(prawa))*.5f;
    bool PowierzchniaDrazka(Vector3 p,out Vector3 grip)
    {
        float K=BraxObozZawodnik.K;grip=p;
        if(!wysokiDrazek.Raycast(new Ray(p+Vector3.up*.16f*K,Vector3.down),out var hit,.30f*K))return false;
        if(Mathf.Abs(hit.point.y-punkt.y)>.10f*K)return false;
        grip=hit.point-Vector3.up*.024f*K;
        return true;
    }

    void PrzesunGracza(Vector3 p)
    {
        gracz.body.enabled = false;
        gracz.transform.position = p;
        gracz.body.enabled = !Drazek;
    }

    // Keep the accepted sliding pose, transitioning into it without replaying
    // the climb backwards or resetting the character's world height.
    void RozpocznijZjazdLiny(bool anuluj)
    {
        anulujLine |= anuluj;
        zjazd = true; wykonuje = false;
        zleconeFazyLiny = fazyLiny;
        wysZjazduLiny = Mathf.Max(0f, biodra.position.y - hipStartLiny);
        startowaWysZjazdu = wysZjazduLiny;
        dlugoscZjazdu = Mathf.Clamp(startowaWysZjazdu / (PredkoscZjazduLiny * BraxObozZawodnik.K),
            PrzejsciePozyZjazdu, MaksCzasZjazduLiny);
        czasZjazdu = 0f;
        blendZjazduLiny = 0f;
        ZapamietajPozeLiny();
    }

    void ZapamietajPozeLiny()
    {
        if (kosciZjazdu == null || kosciZjazdu[0] != brax.poza.transform)
        {
            kosciZjazdu = brax.poza.GetComponentsInChildren<Transform>(true);
            pozycjeZjazdu = new Vector3[kosciZjazdu.Length];
            obrotyZjazdu = new Quaternion[kosciZjazdu.Length];
        }
        for (int i = 0; i < kosciZjazdu.Length; i++)
        {
            pozycjeZjazdu[i] = kosciZjazdu[i].localPosition;
            obrotyZjazdu[i] = kosciZjazdu[i].localRotation;
        }
    }

    void PozaChwytuLiny(float blend)
    {
        brax.poza.transform.localPosition = Vector3.zero;
        brax.poza.transform.localRotation = Quaternion.identity;
        Probkuj(0f);
        for (int i = 0; i < kosciZjazdu.Length; i++)
        {
            var kosc = kosciZjazdu[i];
            kosc.localPosition = Vector3.Lerp(pozycjeZjazdu[i], kosc.localPosition, blend);
            kosc.localRotation = Quaternion.Slerp(obrotyZjazdu[i], kosc.localRotation, blend);
        }
    }

    void PodejdzDoLiny(float dt)
    {
        var root = gracz.transform;
        var celObrotu = transform.rotation;
        Vector3 droga = Vector3.ProjectOnPlane(podejscie - root.position, Vector3.up);
        bool idzie = droga.magnitude > .035f * BraxObozZawodnik.K;
        if (idzie) celObrotu = Quaternion.LookRotation(droga);
        root.rotation = Quaternion.RotateTowards(root.rotation, celObrotu, 460f * dt);
        if (idzie)
        {
            float krok = Mathf.Min(brax.Chod * dt, droga.magnitude);
            Vector3 przed = root.position;
            gracz.body.Move(droga.normalized * krok + Vector3.down * (2f * dt));
            float postep = droga.magnitude - Vector3.ProjectOnPlane(podejscie - root.position, Vector3.up).magnitude;
            float dystans = Vector3.ProjectOnPlane(root.position - przed, Vector3.up).magnitude;
            brax.KrokDoLiny(dystans / Mathf.Max(dt, .0001f), dt);
            czasBlokadyPodejscia = postep < .1f * krok ? czasBlokadyPodejscia + dt : 0f;
            if (czasBlokadyPodejscia > .65f)
            {
                BraxSport.Pokaz("PODEJDŹ OD STRONY MATY", 2f);
                Zwolnij();
            }
            return;
        }
        brax.KrokDoLiny(0f, dt);
        if (Quaternion.Angle(root.rotation, celObrotu) > .5f) return;
        startChwytuLiny = root.position;
        ZapamietajPozeLiny();
        PozaChwytuLiny(1f);
        Vector3 korekta = punkt - SrodekDloni();
        korekta.y = podejscie.y - DolSiatkiSkakanki();
        pozycjaCwiczenia = startChwytuLiny + korekta;
        PozaChwytuLiny(0f);
        wejscieLiny = WejscieLiny.Chwyt;
    }

    void ChwycLineZMaty(float dt)
    {
        czasChwytuLiny = Mathf.Min(CzasChwytuLiny, czasChwytuLiny + dt);
        float blend = Mathf.SmoothStep(0f, 1f, czasChwytuLiny / CzasChwytuLiny);
        PrzesunGracza(Vector3.Lerp(startChwytuLiny, pozycjaCwiczenia, blend));
        PozaChwytuLiny(blend);
        if (czasChwytuLiny < CzasChwytuLiny) return;
        hipStartLiny = biodra.position.y;
        float chwytStart = SrodekDloni().y;
        Probkuj(klip.length);
        wzrostCyklu = biodra.position.y - hipStartLiny;
        float ruchDloni = SrodekDloni().y - chwytStart;
        Probkuj(0f);
        if (wzrostCyklu <= .01f || Mathf.Abs(ruchDloni - wzrostCyklu) > .08f * BraxObozZawodnik.K ||
            NajwyzszaDlon() + .05f * BraxObozZawodnik.K >= limitLiny || !SprawdzCyklLiny())
        {
            BraxSport.Pokaz("NIE MOŻNA USTAWIĆ CHWYTU LINY", 2f);
            Zwolnij();
            return;
        }
        poczatekZasiegu=NajwyzszaDlon();
        UstalCelLiny();
        wejscieLiny = WejscieLiny.Gotowy;
    }

    void UstalCelLiny()
    {
        potrzebneChwyty=Mathf.Max(1,Mathf.CeilToInt((limitLiny-poczatekZasiegu)*2f/wzrostCyklu));
        odstepChwytow=ostatniChwyt=0f;
    }

    void ZjazdLiny(float dt)
    {
        if (bladLiny)
        {
            // Fast, accelerating descent on a wrong hand; no teleport through the mat.
            predkoscUpadkuLiny = Mathf.Min(6f, predkoscUpadkuLiny + 9.81f * dt);
            wysZjazduLiny = Mathf.MoveTowards(wysZjazduLiny, 0f, predkoscUpadkuLiny * BraxObozZawodnik.K * dt);
        }
        else
        {
            czasZjazdu = Mathf.Min(czasZjazdu + dt, dlugoscZjazdu);
            wysZjazduLiny = Mathf.SmoothStep(startowaWysZjazdu, 0f, czasZjazdu / dlugoscZjazdu);
        }
        blendZjazduLiny = Mathf.MoveTowards(blendZjazduLiny, 1f, dt / PrzejsciePozyZjazdu);
        PozaChwytuLiny(Mathf.SmoothStep(0f, 1f, blendZjazduLiny));
        // Hips remain continuous across the transition to the sliding pose.
        var p = gracz.transform.position;
        p.y += hipStartLiny + wysZjazduLiny - biodra.position.y;
        p.y -= Mathf.Max(0f, NajwyzszaDlon() + p.y - gracz.transform.position.y - limitLiny);
        PrzesunGracza(p);
        if (wysZjazduLiny > .001f || blendZjazduLiny < 1f) return;
        PrzesunGracza(pozycjaCwiczenia); Probkuj(0f);
        zjazd = false;
        UstalCelLiny();
        if (anulujLine) { Zwolnij(); return; }
        if (bladLiny)
        {
            // No credit for a failed ascent. Previous successful series and
            // elapsed time remain, including the fall and retry.
            bladLiny = false;
            fazyLiny = zleconeFazyLiny = cykleLiny = 0;
            czas = 0f; tempoLiny = TempoLinyMin; czasBezChwytu = 0f;
            return;
        }
        czasySeriiLiny[powtorzenia] = zegarLiny - startSeriiLiny;
        powtorzenia++;
        if (powtorzenia >= SerieLiny)
        {
            if(!proba.Punktowana)
            {
                BraxSport.Pokaz("LINA 3/3 · "+zegarLiny.ToString("0.00")+" s · BEZ ZAPISU",4f);
                Zwolnij();return;
            }
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(BraxStatystyki.Stat.Sila, 5f);
            bool rekord=BraxStatystyki.ZapiszCzasObozu("LINA",zegarLiny);
            BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Lina,Mathf.RoundToInt(zegarLiny*100));
            BraxObozPlan.Stanowisko(1f,BraxLigaTabela.Proba.Lina);
            string wynik = "LINA 3/3 · " + zegarLiny.ToString("0.00") + " s · BŁĘDY " + pomylkiLiny + (rekord?" · REKORD":"");
            Debug.Log("BRAXHORN_OBOZ_LINA " + wynik + " pomylki=" + pomylkiLiny + " serie=" +
                czasySeriiLiny[0].ToString("0.00") + "," + czasySeriiLiny[1].ToString("0.00") + "," + czasySeriiLiny[2].ToString("0.00"));
            BraxSport.Pokaz(wynik, 6f);
            Zwolnij(); return;
        }
        // Next timed ascent starts at ground level and waits for LEFT.
        fazyLiny = zleconeFazyLiny = cykleLiny = 0;
        czas = 0f; tempoLiny = TempoLinyMin; startSeriiLiny = zegarLiny;
        czasBezChwytu = 0f;
    }

    bool ChwytLiny(Transform dlon)
    {
        float K=BraxObozZawodnik.K;
        Vector3 chwyt=(dlon==lewa?dlonL:dlonP).Srodek(.025f);
        return Vector3.ProjectOnPlane(chwyt-punkt,Vector3.up).magnitude<=.055f*K &&
               chwyt.y>=punkt.y && chwyt.y<=limitLiny;
    }

    bool SprawdzCyklLiny()
    {
        // Check the real clip before taking input: at least one supporting
        // hand must stay at the rope, including the half-cycle boundary.
        float brak=0f, najdluzsza=0f;
        const int samples=120;
        float step=klip.length/samples;
        for(int i=0;i<=samples;i++)
        {
            Probkuj(step*i);
            if(ChwytLiny(lewa)||ChwytLiny(prawa)) brak=0f;
            else { brak+=step/TempoLinyMin; najdluzsza=Mathf.Max(najdluzsza,brak); }
        }
        Probkuj(0f);
        Debug.Log("BRAXHORN_OBOZ_LINA preflight max_bez_chwytu_s="+najdluzsza+" cykl_m="+wzrostCyklu/BraxObozZawodnik.K);
        return najdluzsza<=.12f && (ChwytLiny(lewa)||ChwytLiny(prawa));
    }

    void AktualizujLine(float dt)
    {
        if (wejscieLiny == WejscieLiny.Marsz) { PodejdzDoLiny(dt); return; }
        if (wejscieLiny == WejscieLiny.Chwyt) { ChwycLineZMaty(dt); return; }
        if (czasLinyRuszył && !anulujLine) zegarLiny += dt;
        if (zjazd) { ZjazdLiny(dt); return; }
        if (fazyLiny >= zleconeFazyLiny) return;
        // Carry unused time over a hand boundary. A low frame rate must
        // not cost the player up to a whole frame on every single reach.
        while(dt>0f && fazyLiny<zleconeFazyLiny && !zjazd)
        {
            float granica = fazyLiny % 2 == 0 ? klip.length * .5f : klip.length;
            float cel=odstepChwytow>0f ? Mathf.Clamp(klip.length*.5f/odstepChwytow,TempoLinyMin,TempoLinyMax) : TempoLinyMin;
            if(zleconeFazyLiny-fazyLiny==MaksKolejkaLiny)cel=TempoLinyMax;
            float krok=Mathf.Min(dt,1f/30f);
            tempoLiny=Mathf.MoveTowards(tempoLiny,cel,12f*krok);
            krok=Mathf.Min(krok,(granica-czas)/tempoLiny);
            float przed=czas;
            czas=Mathf.Min(granica,czas+tempoLiny*krok);
            if(granica-czas<.00001f)czas=granica;
            dt-=krok;
            KrokChwytu(przed,granica,krok);
        }
    }

    void KrokChwytu(float przed,float granica,float dt)
    {
        Probkuj(czas);
        if (NajwyzszaDlon() >= limitLiny)
        {
            // Find the top along the actual sampled hand trajectory, never
            // reach beyond the rope attachment or snap to an arbitrary height.
            float lo = przed, hi = czas;
            for (int i = 0; i < 12; i++)
            {
                float m = (lo + hi) * .5f; Probkuj(m);
                if (NajwyzszaDlon() < limitLiny) lo = m; else hi = m;
            }
            czas = lo; Probkuj(czas);
            RozpocznijZjazdLiny(false); return;
        }
        bool chwyt = ChwytLiny(lewa) || ChwytLiny(prawa);
        czasBezChwytu = chwyt ? 0f : czasBezChwytu + dt;
        if (czasBezChwytu > .12f)
        {
            BraxSport.Pokaz("UTRATA CHWYTU LINY", 2f);
            RozpocznijZjazdLiny(true); return;
        }
        if (czas < granica) return;
        fazyLiny++;
        // A different body can have a slightly shorter first reach.
        if(fazyLiny>=potrzebneChwyty)potrzebneChwyty++;
        if (fazyLiny % 2 == 0)
        {
            // The authored cycle ends with the same relative pose translated
            // upward. Transfer exactly the measured hip displacement to root.
            cykleLiny++;
            PrzesunGracza(pozycjaCwiczenia + Vector3.up * (cykleLiny * wzrostCyklu));
            czas = 0f; Probkuj(0f);
            if (NajwyzszaDlon() >= limitLiny - .001f) RozpocznijZjazdLiny(false);
        }
    }

    bool DlonNaDrazku(Vector3 p)
    {
        float K=BraxObozZawodnik.K;
        Vector3 axis=Vector3.Cross(Vector3.up,kierunek).normalized;
        return wysokiDrazek && Mathf.Abs(Vector3.Dot(p-punkt,axis))<=polowaDrazka-.025f*K &&
            PowierzchniaDrazka(p,out var grip)&&Vector3.Distance(p,grip)<=.025f*K;
    }

    bool PrzygotujChwytDrazka()
    {
        float K=BraxObozZawodnik.K;
        Vector3 axis=Vector3.Cross(Vector3.up,kierunek).normalized;
        if(!wysokiDrazek || polowaDrazka<.12f*K || axis.sqrMagnitude<.9f)
        {
            Debug.LogWarning("BRAX_CAMP_PULLUP invalid measured high bar");
            return false;
        }

        // Fit both hands to the real crossbar, not independently clamped
        // wrist positions (which can collapse to the same point).
        Vector3 original=pozycjaCwiczenia;
        float actualHalf=Mathf.Abs(Vector3.Dot(PunktDloniDrazka(prawa)-PunktDloniDrazka(lewa),axis))*.5f;
        float shoulderHalf=Mathf.Abs(Vector3.Dot(ramieP.position-ramieL.position,axis))*.5f;
        float maxHalf=polowaDrazka-.055f*K;
        float desired=Mathf.Clamp(Mathf.Max(actualHalf,shoulderHalf),.10f*K,maxHalf);
        bool leftNegative=Vector3.Dot(ramieP.position-ramieL.position,axis)>=0f;
        float sign=leftNegative?1f:-1f;
        // Test a small range of real grip widths and root offsets, closest to
        // the original pose first. Never scale the arms or bypass the mesh.
        for(int w=0;w<9;w++)
        {
            float half=Mathf.Lerp(desired,.10f*K,w/8f);
            Vector3 left=punkt-axis*(half*sign),right=punkt+axis*(half*sign);
            if(!PowierzchniaDrazka(left,out left)||!PowierzchniaDrazka(right,out right))continue;
            wysokoscGoryDrazka=Mathf.Max(left.y,right.y)+.024f*K;
            for(int lift=0;lift<=6;lift++)
            {
                PrzesunGracza(original);
                Probkuj(0f);
                chwytL=left;chwytP=right;
                Vector3 shift=(left+right)*.5f-SrodekChwytuDrazka();
                Vector3 fitted=original+shift+Vector3.up*(lift*.02f*K);
                PrzesunGracza(fitted);
                if(!UtrzymajChwytDrazka())continue;
                odstepPodeszwyDrazka=Mathf.Max(0f,NizszaStopa()-DolSiatkiSkakanki());
                if(NizszaStopa()-odstepPodeszwyDrazka<=podlozeDrazka)continue;
                pozycjaCwiczenia=fitted;
                if(!SprawdzWysokiDrazek())continue;
                Debug.Log("BRAX_CAMP_PULLUP grip fitted width="+(2f*half/K)+" rootLift="+(lift*.02f));
                return true;
            }
        }
        pozycjaCwiczenia=original;
        PrzesunGracza(original);
        Probkuj(0f);
        Debug.LogWarning("BRAX_CAMP_PULLUP no complete physically valid cycle after fitting; no false repetition");
        return false;
    }

    // Keep the existing authored clip and solve only the reachable wrist anchors.
    // Never stretch bones or credit an exercise with a missing physical grip.
    bool UtrzymajChwytDrazka()
    {
        float K=BraxObozZawodnik.K;
        bool Ustaw(Transform a,Transform b,Transform h,Vector3 cel)
        {
            float max=Vector3.Distance(a.position,b.position)+Vector3.Distance(b.position,h.position);
            Quaternion q=h.rotation;
            Vector3 wrist=cel-(PunktDloniDrazka(h)-h.position);
            if(Vector3.Distance(a.position,wrist)>max+.005f*K)return false;
            Vector3 pole=b.position-a.position;
            if((h.position-wrist).sqrMagnitude>.000009f*K*K)UstawRamieSkakanki(a,b,h,wrist,pole);
            h.rotation=q;
            var dlon=h==lewa ? dlonL : dlonP;
            var doDrugiej=h==lewa ? chwytP-chwytL : chwytL-chwytP;
            return Vector3.Distance(PunktDloniDrazka(h),cel)<=.015f*K &&
                   Vector3.Angle(h.position-b.position,dlon.srodkowy.position-h.position)<=1f &&
                   Vector3.Dot(dlon.Os,doDrugiej.normalized)>.85f;
        }
        return Ustaw(ramieL,lokiecL,lewa,chwytL) && Ustaw(ramieP,lokiecP,prawa,chwytP) &&
               DlonNaDrazku(PunktDloniDrazka(lewa))&&DlonNaDrazku(PunktDloniDrazka(prawa));
    }

    // Sample the authored clip, then compensate bounded wrist-root drift before IK.
    bool ProbkujDrazek(float sekunda)
    {
        PrzesunGracza(pozycjaCwiczenia);
        Probkuj(sekunda);
        Vector3 delta=(chwytL-PunktDloniDrazka(lewa)+chwytP-PunktDloniDrazka(prawa))*.5f;
        if(delta.magnitude>.35f*BraxObozZawodnik.K)return false;
        PrzesunGracza(pozycjaCwiczenia+delta);
        return UtrzymajChwytDrazka();
    }

    // Head/neck is a skeletal proxy for chin height; not a mesh measurement.
    float BrodaDrazka()=>Vector3.Lerp(szyja.position,glowa.position,.6f).y;
    bool WyprostDrazka()=>Vector3.Angle(ramieL.position-lokiecL.position,lewa.position-lokiecL.position)>=172f &&
        Vector3.Angle(ramieP.position-lokiecP.position,prawa.position-lokiecP.position)>=172f;

    bool SprawdzWysokiDrazek()
    {
        float K=BraxObozZawodnik.K;
        odstepPodeszwyDrazka=Mathf.Max(0f,NizszaStopa()-DolSiatkiSkakanki());
        if(!UtrzymajChwytDrazka()||!WyprostDrazka()||NizszaStopa()-odstepPodeszwyDrazka<podlozeDrazka+.025f*K)return false;
        float max=float.NegativeInfinity;
        bool bezpieczny=true;
        for(int k=1;k<=60;k++)
        {
            float f=klip.length*k/60f;bezpieczny &= ProbkujDrazek(f);float y=BrodaDrazka();
            if(y>max){max=y;szczytDrazka=f;}
            if(Vector3.Distance(PunktDloniDrazka(lewa),chwytL)>.08f*K || Vector3.Distance(PunktDloniDrazka(prawa),chwytP)>.08f*K ||
               !DlonNaDrazku(PunktDloniDrazka(lewa))||!DlonNaDrazku(PunktDloniDrazka(prawa))||NizszaStopa()-odstepPodeszwyDrazka<podlozeDrazka) bezpieczny=false;
        }
        bezpieczny &= WyprostDrazka();
        bezpieczny &= ProbkujDrazek(0f);
        bezpieczny &= WyprostDrazka();
        Debug.Log("BRAXHORN_OBOZ_DRAZEK chinProxyAbove="+((max-punkt.y)/K)+" top="+szczytDrazka);
        return bezpieczny && max>=wysokoscGoryDrazka+.015f*K && szczytDrazka>klip.length*.25f && szczytDrazka<klip.length*.75f;
    }

    void PrzywrocPozeStartuDrazka()
    {
        for(int k=0;k<kosciSkoku.Length;k++)
        {
            kosciSkoku[k].localPosition=startKosciSkoku[k];
            kosciSkoku[k].localRotation=startObrotySkoku[k];
        }
    }

    void PozaSkokuDrazka(float t)
    {
        float elapsed=t*skokDrazkaTrwa;
        float flight=Mathf.Clamp01((elapsed-PrzygotowanieSkokuDrazka)/Mathf.Max(.001f,skokDrazkaTrwa-PrzygotowanieSkokuDrazka));
        PrzywrocPozeStartuDrazka();
        // Reuse the original jump when present, no invented animation asset.
        // On a successful catch blend the original jump into the authored hang.
        if(klipSkokuDrazka)
        {
            float phase=przygotowanyChwytDrazka?Mathf.Lerp(.04f,.52f,t):t;
            brax.PozaRecznie("JUMP",phase*klipSkokuDrazka.length);
        }
        // Strip translation of the visual root: actual ascent is driven below.
        brax.poza.transform.localPosition=startKosciSkoku[0];
        brax.poza.transform.localRotation=startObrotySkoku[0];
        float f=przygotowanyChwytDrazka?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,1f,flight)):0f;
        if(f>0f)
        {
            for(int k=0;k<kosciSkoku.Length;k++)
            {pozaLotuDrazka[k]=kosciSkoku[k].localPosition;obrotyLotuDrazka[k]=kosciSkoku[k].localRotation;}
            Probkuj(0f);
            brax.poza.transform.localPosition=Vector3.zero;
            brax.poza.transform.localRotation=orientacjaPozyDrazka;
            for(int k=0;k<kosciSkoku.Length;k++)
            {
                Transform bone=kosciSkoku[k];
                bone.localPosition=Vector3.Lerp(pozaLotuDrazka[k],bone.localPosition,f);
                bone.localRotation=Quaternion.Slerp(obrotyLotuDrazka[k],bone.localRotation,f);
            }
        }
        // The grounded preparation remains visible for .18 s. The actual
        // upward displacement then follows a ballistic arc, not a teleport.
        float lot=przygotowanyChwytDrazka?1f-(1f-flight)*(1f-flight):4f*flight*(1f-flight);
        Vector3 p=startSkokuDrazka+Vector3.up*(wysokoscProbyDrazka*lot);
        if(przygotowanyChwytDrazka){p.x=Mathf.Lerp(startSkokuDrazka.x,pozycjaCwiczenia.x,flight);p.z=Mathf.Lerp(startSkokuDrazka.z,pozycjaCwiczenia.z,flight);}
        // Avoid a double jump due to vertical root motion in the source clip.
        float soles=NizszaStopa()-gracz.transform.position.y-podlogaStartSkoku;
        p.y=Mathf.Max(p.y,podlozeDrazka-soles);
        PrzesunGracza(p);
    }

    public bool PodskoczDoDrazka()
    {
        if(!Drazek||aktywne!=this||!oczekujeNaPodskokDrazka||!gracz||gracz.Paused)return false;
        oczekujeNaPodskokDrazka=false;
        skokDrazkaCzas=0f;skaczeDoDrazka=true;
        PozaSkokuDrazka(0f);
        Debug.Log("BRAX_CAMP_PULLUP jump button; height="+(wysokoscProbyDrazka/BraxObozZawodnik.K));
        return true;
    }

    public bool NacisnijDrazek(bool wGore)
    {
        if(!Drazek||aktywne!=this||!ruszylDrazek||oczekujeNaPodskokDrazka||skaczeDoDrazka||!gracz||gracz.Paused||wGore==opuszczaDrazek)return false;
        float end=opuszczaDrazek?klip.length:szczytDrazka;
        // Direct two-phase control: correct button starts the movement.
        // The timer measures the exercise, not an unrelated rhythm minigame.
        if(celCzasDrazka>=end-.0001f || !CzekaDrazek)return false;
        celCzasDrazka=end;rytmDrazka=0f;return true;
    }

    void AktualizujDrazek(float dt)
    {
        if(oczekujeNaPodskokDrazka)
        {
            if(!Application.isMobilePlatform&&Input.GetKeyDown(KeyCode.Space))PodskoczDoDrazka();
            return;
        }
        if(skaczeDoDrazka)
        {
            skokDrazkaCzas=Mathf.Min(skokDrazkaTrwa,skokDrazkaCzas+dt);
            PozaSkokuDrazka(skokDrazkaCzas/skokDrazkaTrwa);
            if(skokDrazkaCzas<skokDrazkaTrwa)return;
            skaczeDoDrazka=false;
            if(!przygotowanyChwytDrazka)
            {
                Debug.LogWarning("BRAX_CAMP_PULLUP jump completed without reachable grip");
                PrzywrocPozeStartuDrazka();PrzesunGracza(startSkokuDrazka);
                oczekujeNaPodskokDrazka=true;BraxSport.Pokaz("NIE ZŁAPANO DRĄŻKA",2f);return;
            }
            // Only here, after the visible flight, can both hands attach.
            PrzesunGracza(pozycjaCwiczenia);Probkuj(0f);
            brax.poza.transform.localPosition=Vector3.zero;
            brax.poza.transform.localRotation=orientacjaPozyDrazka;
            if(!UtrzymajChwytDrazka())
            {Zwolnij();BraxSport.Pokaz("NIE ZŁAPANO DRĄŻKA",2f);return;}
            if(!ProbkujDrazek(0f)||!WyprostDrazka())
            {Zwolnij();BraxSport.Pokaz("DRĄŻEK · NIEPEŁNY ZWIS",3f);return;}
            // Start the clock on a successful two-handed catch, not the first tap.
            ruszylDrazek=true;rytmDrazka=0f;
            return;
        }
        if(ruszylDrazek)czasTestuDrazka+=dt;
        if(!Application.isMobilePlatform){if(Input.GetKeyDown(KeyCode.UpArrow))NacisnijDrazek(true);if(Input.GetKeyDown(KeyCode.DownArrow))NacisnijDrazek(false);}
        blokadaRytmuDrazka=Mathf.Max(0f,blokadaRytmuDrazka-dt);
        if(CzekaDrazek)rytmDrazka+=dt*(.9f+poziomDrazka*.07f);
        float start=opuszczaDrazek?szczytDrazka:0f,end=opuszczaDrazek?klip.length:szczytDrazka;
        float kolejka=Mathf.Clamp01((celCzasDrazka-czas)/Mathf.Max(.001f,end-start));
        tempoDrazka=Mathf.MoveTowards(tempoDrazka,Mathf.Lerp(TempoDrazkaMin,TempoDrazkaMax,kolejka),dt*8f);
        czas=Mathf.MoveTowards(czas,celCzasDrazka,tempoDrazka*dt);
        bool probka=ProbkujDrazek(czas);
        float tolerancja=.025f*BraxObozZawodnik.K;
        bool chwyt=probka && UtrzymajChwytDrazka() && Vector3.Distance(PunktDloniDrazka(lewa),chwytL)<=tolerancja&&Vector3.Distance(PunktDloniDrazka(prawa),chwytP)<=tolerancja&&DlonNaDrazku(PunktDloniDrazka(lewa))&&DlonNaDrazku(PunktDloniDrazka(prawa));
        czasBezChwytu=chwyt?0f:czasBezChwytu+dt;
        if(czasBezChwytu>.12f||NizszaStopa()-odstepPodeszwyDrazka<podlozeDrazka)
        {ZakonczDrazek(false);BraxSport.Pokaz("UTRATA CHWYTU",3f);return;}
        if(czas<end-.0001f)return;
        if(!opuszczaDrazek)
        {
            zaliczylGoreDrazka=chwyt&&BrodaDrazka()>=wysokoscGoryDrazka+.015f*BraxObozZawodnik.K;
            opuszczaDrazek=true;celCzasDrazka=szczytDrazka;tempoDrazka=TempoDrazkaMin;rytmDrazka=0f;return;
        }
        if(!zaliczylGoreDrazka||!chwyt||!WyprostDrazka())
        {ZakonczDrazek(false);BraxSport.Pokaz("NIEPEŁNE POWTÓRZENIE",2f);return;}
        powtorzenia++;
        if(powtorzenia>=celDrazka){ZakonczDrazek(true);return;}
        czas=celCzasDrazka=rytmDrazka=0f;tempoDrazka=TempoDrazkaMin;opuszczaDrazek=zaliczylGoreDrazka=false;ProbkujDrazek(0f);
    }

    void ZakonczDrazek(bool ukonczono)
    {
        if(aktywne!=this)return;
        if(ruszylDrazek)
        {
            if(!proba.Punktowana)
            {
                BraxSport.Pokaz("DRĄŻEK · "+powtorzenia+" POWT. · BEZ ZAPISU",4f);
                Zwolnij();return;
            }
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            int czasSetne=Mathf.RoundToInt((czasTestuDrazka+karaDrazka)*100);
            if(ukonczono && powtorzenia>=celDrazka)
            {
                BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Drazek,powtorzenia,czasSetne);
                BraxObozPlan.Stanowisko(1f,BraxLigaTabela.Proba.Drazek);
            }
            else if(powtorzenia>0)
                BraxObozPlan.ZapiszProbeCzesciowa(BraxLigaTabela.Proba.Drazek,powtorzenia,czasSetne);
            string wynik=BraxStatystyki.ZapiszDrazek(powtorzenia,czasTestuDrazka+karaDrazka,poziomDrazka,ukonczono);
            Debug.Log("BRAXHORN_OBOZ_DRAZEK "+wynik);
            BraxSport.Pokaz(wynik,5f);
        }
        Zwolnij();
    }

    void LateUpdate()
    {
        if (aktywne != this) return;
        if (!gracz || !brax || !klip) { Zwolnij(); return; }
        if (gracz.Paused) return;
        if (Lina) AktualizujLine(Time.deltaTime);
        else if (Drazek) AktualizujDrazek(Time.deltaTime);
        else if(Skakanka) AktualizujSkakanke(Time.deltaTime);
        if (aktywne != this) return;
        if (gracz.view)
        {
            // Follow the actual visible hips, including vertical motion inside
            // the half-cycle rather than only the capsule's cycle boundaries.
            Vector3 cel = gracz.transform.position;
            if (Lina && wejscieLiny == WejscieLiny.Gotowy) cel.y = pozycjaCwiczenia.y + biodra.position.y - hipStartLiny;
            if (Skakanka || Drazek) cel = pozycjaCwiczenia; // stable full-body view, including the jump to the bar
            Vector3 target=cel+Vector3.up*(1.05f*BraxObozZawodnik.K);
            Vector3 offset=cel+przesuniecieKamery-target;
            if(Drazek)
            {
                // Frame the mat, standing jump and entire high bar in one fixed shot.
                float top=punkt.y+.65f*BraxObozZawodnik.K;
                float height=top-podlozeDrazka;
                target.y=(top+podlozeDrazka)*.5f;
                var cam=gracz.view;
                float tanV=Mathf.Max(.1f,Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad));
                float need=Mathf.Max(height*.65f/tanV,polowaDrazka*1.25f/(tanV*Mathf.Max(.5f,cam.aspect)));
                Vector3 side=Vector3.ProjectOnPlane(przesuniecieKamery,Vector3.up).normalized;
                offset=(side+Vector3.up*.12f).normalized*Mathf.Max(need,3.8f*BraxObozZawodnik.K);
            }
            const float skala=BraxObozZawodnik.K;
            float wysokosc=Drazek?2f*(target.y-podlozeDrazka):Skakanka?2.65f*skala:2.58f*skala;
            if(Skakanka)target.y=cel.y+1.17f*skala;
            var obrys=new Bounds(target,new Vector3(1.22f*skala,wysokosc,1.22f*skala));
            if(Drazek)
            {
                var bok=Vector3.Cross(Vector3.up,kierunek).normalized;
                obrys.Encapsulate(punkt+bok*polowaDrazka);
                obrys.Encapsulate(punkt-bok*polowaDrazka);
            }
            // Preserve the authored distance when possible. In tight spots
            // try a different angle that still covers the entire movement.
            bool blokada=Physics.SphereCast(target,.16f,offset.normalized,out _,offset.magnitude,~(1<<8),QueryTriggerInteraction.Ignore);
            kadr.Show(gracz,obrys,offset,transform,.68f,blokada?0f:offset.magnitude);
        }
    }

    float DolSiatkiSkakanki()=>PoziomPodeszwy(brax,NizszaStopa());

    // Measure the actual planted shoe once on entry, never in the frame loop.
    internal static float PoziomPodeszwy(BraxObozZawodnik brax,float kostka)
    {
        float min=float.PositiveInfinity;
        var mesh=new Mesh();
        foreach(var skin in brax.poza.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh)continue;
            skin.BakeMesh(mesh);
            foreach(var v in mesh.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(v).y);
        }
        Destroy(mesh);
        // No artificial lift: only a conservative ankle-to-sole fallback if
        // the renderer has no skinned mesh (reported by the preflight).
        return float.IsPositiveInfinity(min)?kostka-.065f*BraxObozZawodnik.K:min;
    }

    bool PrzygotujSkakanke()
    {
        const float K=BraxObozZawodnik.K;
        zmierzonySkokSkakanki=0f;kontaktButaSkakanki=false;
        Probkuj(0f);
        Vector3 front=(palecL.position-stopaL.position)+(palecP.position-stopaP.position);
        przodSkakanki=Vector3.ProjectOnPlane(front,Vector3.up).normalized;
        if(przodSkakanki.sqrMagnitude<.9f)return false;
        bokSkakanki=Vector3.Cross(Vector3.up,przodSkakanki).normalized;
        // Ground both shoes after aligning them side by side, rather than
        // measuring the original staggered stance and retaining its offsets.
        UstawReceSkakanki(0f);
        float shift=warstwaPodloza-DolSiatkiSkakanki();
        pozycjaCwiczenia+=Vector3.up*shift;
        PrzesunGracza(pozycjaCwiczenia);
        stopaLStart=stopaL.position.y;stopaPStart=stopaP.position.y;
        podeszwaL=warstwaPodloza-stopaLStart;podeszwaP=warstwaPodloza-stopaPStart;
        Vector3 feet=(stopaL.position+palecL.position+stopaP.position+palecP.position)*.25f;
        Vector3 hands=(palecDloniL.position+palecDloniP.position)*.5f;
        przesuniecieOsiLinki=Vector3.Dot(feet-hands,przodSkakanki);
        float max=0f, szczytSkoku=0f, standingHandHeight=hands.y-warstwaPodloza, maxHeadGap=glowa.position.y-hands.y;
        for(int i=1;i<60;i++)
        {
            float sample=klip.length*i/60f;
            Probkuj(sample);UstawReceSkakanki(0f);
            float uniesienie=Mathf.Min(stopaL.position.y-stopaLStart,stopaP.position.y-stopaPStart);
            if(uniesienie>max){max=uniesienie;szczytSkoku=sample;}
            float handY=(palecDloniL.position.y+palecDloniP.position.y)*.5f;
            maxHeadGap=Mathf.Max(maxHeadGap,glowa.position.y-handY);
        }
        Probkuj(0f);UstawReceSkakanki(0f);
        if(max<.06f*K || klip.length<.2f)return false;
        zmierzonySkokSkakanki=max;
        obrotSkakanki=czasSkakanki=czasSkokuSkakanki=pauzaSkakanki=akumulatorSkakanki=0f;
        skokSkakanki=zaczepienieSkakanki=przeszlaPodObiema=przeszlaPodLewa=przeszlaPodPrawa=skokOczekuje=false;
        buforSkoku=0f;
        // Derive the cue from the measured apex of the unmodified jump clip.
        czasDoSzczytuSkoku=szczytSkoku;
        okresSkakanki=ObrotSkakankiSek;UstawTempoSkakanki();
        pomylkiSkakanki=najlepszaSeriaSkakanki=powtorzenia=punktySeriiSkakanki=0;
        // Fit to the standing grip height and head clearance. Do not add the
        // jump's full elevation to the radius: it moves with the actual hands.
        promienSkakanki=Mathf.Max(standingHandHeight+.025f*K,maxHeadGap+.10f*K);
        dlugoscSkakanki=DlugoscKrzywejSkakanki(promienSkakanki,0f,false);
        skakanka.positionCount=ProbkiSkakanki;skakanka.enabled=true;
        przesuniecieKamery=(przodSkakanki*4.4f+bokSkakanki*.65f+Vector3.up*1.15f)*K;
        orientacjaKamery=Quaternion.LookRotation(Vector3.up*(1.05f*K)-przesuniecieKamery);
        RysujLinke();
        Debug.Log("BRAXHORN_OBOZ_SKAKANKA start za pietami; dlugosc_m="+(dlugoscSkakanki/K)+" skok_m="+(max/K)+" czas_klipu="+klip.length);
        return true;
    }

    // Analytic two-bone arm correction: elbows stay outside the body,
    // wrists stay near the hips and make small circles. No bone scaling.
    static void UstawRamieSkakanki(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 pole)
    {
        Vector3 a=upper.position,b=lower.position,c=hand.position;
        float l1=Vector3.Distance(a,b),l2=Vector3.Distance(b,c);
        Vector3 delta=target-a;
        if(l1<.001f||l2<.001f||delta.sqrMagnitude<.000001f)return;
        Vector3 axis=delta.normalized;
        float len=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.001f);
        Vector3 bend=Vector3.ProjectOnPlane(pole,axis).normalized;
        if(bend.sqrMagnitude<.5f)bend=Vector3.Cross(axis,Mathf.Abs(Vector3.Dot(axis,Vector3.up))>.95f?Vector3.right:Vector3.up).normalized;
        float d=(l1*l1+len*len-l2*l2)/(2f*len);
        Vector3 joint=a+axis*d+bend*Mathf.Sqrt(Mathf.Max(0f,l1*l1-d*d));
        upper.rotation=Quaternion.FromToRotation(lower.position-a,joint-a)*upper.rotation;
        lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,a+axis*len-lower.position)*lower.rotation;
    }
    void UstawStopeSkakanki(Transform kolano,Transform stopa,Transform toe,Vector3 srodek)
    {
        float K=BraxObozZawodnik.K;
        float sign=kolano==kolanoL?-1f:1f;
        Vector3 target=srodek+bokSkakanki*(sign*RopeHalfStance*K);
        Quaternion rotation=stopa.rotation;
        Vector3 toeDirection=Vector3.ProjectOnPlane(toe.position-stopa.position,Vector3.up);
        if(toeDirection.sqrMagnitude>.00001f)
            rotation=Quaternion.AngleAxis(Vector3.SignedAngle(toeDirection,przodSkakanki,Vector3.up),Vector3.up)*rotation;
        UstawRamieSkakanki(kolano.parent,kolano,stopa,target,przodSkakanki);
        stopa.rotation=rotation;
    }
    void UstawReceSkakanki(float phase)
    {
        float K=BraxObozZawodnik.K;
        Vector3 srodek=(stopaL.position+stopaP.position)*.5f;
        // Same longitudinal position and same height, feet parallel.
        // Preserve the vertical motion of the lower foot of the source jump.
        srodek.y=Mathf.Min(stopaL.position.y,stopaP.position.y);
        UstawStopeSkakanki(kolanoL,stopaL,palecL,srodek);
        UstawStopeSkakanki(kolanoP,stopaP,palecP,srodek);
        // Keep the accepted jump's cadence and limb motion; limit only its
        // excess vertical root travel to a low two-foot training bounce.
        if(zmierzonySkokSkakanki>.17f*K)
        {
            float lift=Mathf.Max(0f,Mathf.Min(stopaL.position.y-stopaLStart,stopaP.position.y-stopaPStart));
            float excess=lift*(1f-.17f*K/zmierzonySkokSkakanki);
            brax.poza.transform.position-=Vector3.up*excess;
        }
        float theta=KatSkakanki(phase);
        Vector3 center=biodra.position+przodSkakanki*.09f*K-Vector3.up*.035f*K;
        float szer=Mathf.Abs(Vector3.Dot(ramieP.position-ramieL.position,bokSkakanki))*.5f+.07f*K;
        Vector3 circle=(przodSkakanki*Mathf.Sin(theta)-Vector3.up*Mathf.Cos(theta))*.035f*K;
        for(int i=0;i<2;i++)
        {
            bool left=i==0;
            float side=left?-1f:1f;
            var upper=left?ramieL:ramieP;var lower=left?lokiecL:lokiecP;
            var hand=left?lewa:prawa;var finger=left?palecDloniL:palecDloniP;
            Vector3 target=center+bokSkakanki*(side*szer)+circle;
            UstawRamieSkakanki(upper,lower,hand,target,bokSkakanki*side-przodSkakanki*.35f);
            Vector3 palm=finger.position-hand.position;
            Vector3 grip=bokSkakanki*(side*.55f)+przodSkakanki*(.75f+.10f*Mathf.Sin(theta))-Vector3.up*(.15f+.20f*Mathf.Cos(theta));
            if(palm.sqrMagnitude>.000001f)
            {
                Quaternion goal=Quaternion.FromToRotation(palm,grip)*hand.rotation;
                hand.rotation=Quaternion.RotateTowards(hand.rotation,goal,65f);
                Vector3 forearm=hand.position-lower.position;
                Vector3 fingerAxis=finger.position-hand.position;
                Vector3 aligned=Vector3.RotateTowards(forearm.normalized,fingerAxis.normalized,18f*Mathf.Deg2Rad,0f);
                hand.rotation=Quaternion.FromToRotation(fingerAxis,aligned)*hand.rotation;
            }
        }
        uchwytLinkiL=dlonL.Srodek(.012f);
        uchwytLinkiP=dlonP.Srodek(.012f);
    }

    // 0 = low behind heels; behind -> over head -> front -> under feet.
    static float KatSkakanki(float phase)=>-.25f-2f*Mathf.PI*phase;
    Vector3 PunktLinki(float t,float radius,float phase,bool floor)
    {
        float theta=KatSkakanki(phase);
        Vector3 radial=przodSkakanki*Mathf.Sin(theta)-Vector3.up*Mathf.Cos(theta);
        Vector3 handL=uchwytLinkiL,handP=uchwytLinkiP;
        // The rope leaves each hand outwards first; otherwise a straight
        // semicircle can cut through shoulders and hips near its ends.
        float shape=1f-Mathf.Pow(Mathf.Abs(2f*t-1f),3f);
        // Correct the floor crossing only near the feet; don't shove the entire overhead arc forward.
        float offsetWeight=Mathf.Pow(Mathf.Max(0f,Mathf.Cos(theta)),4f);
        Vector3 p=Vector3.Lerp(handL,handP,t)+(radial*radius+przodSkakanki*(przesuniecieOsiLinki*offsetWeight))*shape
            -bokSkakanki*(.10f*BraxObozZawodnik.K*Mathf.Sin(2f*Mathf.PI*t));
        if(floor)p.y=Mathf.Max(warstwaPodloza+RopeFloorClearance*BraxObozZawodnik.K,p.y);
        return p;
    }
    float DlugoscKrzywejSkakanki(float radius,float phase,bool floor)
    {
        Vector3 last=PunktLinki(0f,radius,phase,floor);float sum=0f;
        for(int i=1;i<ProbkiSkakanki;i++)
        {
            Vector3 p=PunktLinki(i/(float)(ProbkiSkakanki-1),radius,phase,floor);
            sum+=Vector3.Distance(last,p);last=p;
        }
        return sum;
    }
    void RysujLinke()
    {
        // Solve for the same free-air arc length as the initial rope.
        float lo=0f,hi=promienSkakanki*1.55f;
        for(int i=0;i<10;i++)
        {
            float m=(lo+hi)*.5f;
            if(DlugoscKrzywejSkakanki(m,obrotSkakanki,false)<dlugoscSkakanki)lo=m;else hi=m;
        }
        float r=(lo+hi)*.5f;
        // Mat contact projects the slack onto the ground. Do not inflate
        // the radius to chase the lost vertical length (old oversized loop).
        for(int i=0;i<ProbkiSkakanki;i++)
            punktySkakanki[i]=PunktLinki(i/(float)(ProbkiSkakanki-1),r,obrotSkakanki,true);
        // Floor projection can shorten the polyline. Restore slack along the
        // ground using outward lateral curvature, never by growing its vertical radius.
        float length=0f;
        for(int i=1;i<ProbkiSkakanki;i++)length+=Vector3.Distance(punktySkakanki[i-1],punktySkakanki[i]);
        if(length<dlugoscSkakanki-.002f*BraxObozZawodnik.K)
        {
            float slackLo=0f,slackHi=.65f*BraxObozZawodnik.K;
            for(int k=0;k<12;k++)
            {
                float m=(slackLo+slackHi)*.5f,sum=0f;
                Vector3 prev=PunktLuzuSkakanki(0,m);
                for(int i=1;i<ProbkiSkakanki;i++)
                {Vector3 p=PunktLuzuSkakanki(i,m);sum+=Vector3.Distance(prev,p);prev=p;}
                if(sum<dlugoscSkakanki)slackLo=m;else slackHi=m;
            }
            float slack=(slackLo+slackHi)*.5f;
            for(int i=1;i<ProbkiSkakanki-1;i++)punktySkakanki[i]=PunktLuzuSkakanki(i,slack);
        }
        skakanka.SetPositions(punktySkakanki);
    }

    Vector3 PunktLuzuSkakanki(int i,float slack)
    {
        float t=i/(float)(ProbkiSkakanki-1);
        Vector3 p=punktySkakanki[i];
        float K=BraxObozZawodnik.K;
        float onFloor=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(warstwaPodloza+RopeFloorClearance*K,warstwaPodloza+.08f*K,p.y));
        return p-bokSkakanki*Mathf.Sin(2f*Mathf.PI*t)*slack*onFloor;
    }

    void UstawTempoSkakanki()
    {
        float minimum=Mathf.Min(ObrotSkakankiSek,Mathf.Max(MinObrotSkakankiSek,klip.length+.12f));
        okresSkakanki=minimum+(ObrotSkakankiSek-minimum)*Mathf.Exp(-PrzyspieszenieSkakanki*powtorzenia);
        // Keep the original jump motion; only the automatic rope period changes.
        fazaSkokuSkakanki=Mathf.Clamp01((1f-.25f/(2f*Mathf.PI))-czasDoSzczytuSkoku/okresSkakanki);
    }

    bool LinkaPodStopa(Transform stopa,Transform toe,float soleOffset)
    {
        float K=BraxObozZawodnik.K;
        float sole=stopa.position.y+soleOffset;
        if(sole-warstwaPodloza<.045f*K)return false;
        Vector3 center=(stopa.position+toe.position)*.5f;
        for(int i=1;i<punktySkakanki.Length;i++)
        {
            Vector3 a=punktySkakanki[i-1],b=punktySkakanki[i];
            Vector3 d=Vector3.ProjectOnPlane(b-a,Vector3.up);
            float f=Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(center-a,Vector3.up),d)/Mathf.Max(.000001f,d.sqrMagnitude));
            Vector3 p=Vector3.Lerp(a,b,f);
            if(Vector3.ProjectOnPlane(center-p,Vector3.up).magnitude<=.10f*K &&
                p.y<=sole-.008f*K && sole-p.y<=.23f*K)return true;
        }
        return false;
    }

    bool LinkaDotykaButa(Transform stopa,Transform toe,float soleOffset)
    {
        float K=BraxObozZawodnik.K;
        float sole=stopa.position.y+soleOffset;
        Vector3 center=(stopa.position+toe.position)*.5f;
        for(int i=1;i<punktySkakanki.Length;i++)
        {
            Vector3 a=punktySkakanki[i-1],b=punktySkakanki[i];
            Vector3 d=Vector3.ProjectOnPlane(b-a,Vector3.up);
            float f=Mathf.Clamp01(Vector3.Dot(Vector3.ProjectOnPlane(center-a,Vector3.up),d)/Mathf.Max(.000001f,d.sqrMagnitude));
            Vector3 p=Vector3.Lerp(a,b,f);
            if(Vector3.ProjectOnPlane(center-p,Vector3.up).magnitude<=.10f*K &&
               p.y>=sole-.008f*K && p.y<=sole+.11f*K)return true;
        }
        return false;
    }

    // Conservative skeletal clearance gate. Full mesh clearance still requires
    // the rendered character review; do not award a jump through the torso.
    bool LinkaPrzezTulow()
    {
        float K=BraxObozZawodnik.K;
        Vector3 a=biodra.position,b=glowa.position;
        Vector3 d=b-a;
        for(int i=6;i<punktySkakanki.Length-6;i++)
        {
            Vector3 p=punktySkakanki[i];
            float f=Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));
            float r=(f>.8f?.13f:.17f)*K;
            if(Vector3.Distance(p,a+d*f)<r)return true;
        }
        return false;
    }

    public bool SkoczNaSkakance()
    {
        if(aktywne!=this||!Skakanka||!gracz||gracz.Paused||skokSkakanki||zaczepienieSkakanki||koniecSkakankiOczekuje)return false;
        // A short early-tap buffer compensates touch latency; a late tap
        // still starts immediately and can genuinely miss the rope.
        if(skokOczekuje)return false;
        float early=(fazaSkokuSkakanki-obrotSkakanki)*okresSkakanki;
        if(early>0f&&early<=.16f){skokOczekuje=true;buforSkoku=early;return true;}
        StartSkokuSkakanki();return true;
    }
    void StartSkokuSkakanki()
    {
        skokOczekuje=false;skokSkakanki=true;czasSkokuSkakanki=0f;
        przeszlaPodObiema=przeszlaPodLewa=przeszlaPodPrawa=false;
    }
    void ZaczepSkakanke(float ostatniaBezpiecznaFaza,bool kontakt=true)
    {
        pomylkiSkakanki++;najlepszaSeriaSkakanki=Mathf.Max(najlepszaSeriaSkakanki,powtorzenia);
        powtorzenia=0;zaczepienieSkakanki=true;pauzaSkakanki=PauzaPoZaczepieniu;UstawTempoSkakanki();
        skokOczekuje=false;buforSkoku=0f;
        kontaktButaSkakanki=kontakt;
        obrotSkakanki=Mathf.Clamp01(ostatniaBezpiecznaFaza);przeszlaPodObiema=przeszlaPodLewa=przeszlaPodPrawa=false;
        BraxSport.Pokaz(kontakt?"SKAKANKA ZACZEPIŁA O BUT · OD NOWA":"NIEPEŁNY PRZESKOK · OD NOWA",1.5f);
        Debug.Log("BRAXHORN_OBOZ_SKAKANKA zaczepienie="+pomylkiSkakanki+" najlepsza_seria="+najlepszaSeriaSkakanki);
    }
    void KrokSkakanki(float dt)
    {
        czasSkakanki+=dt;
        if(skokOczekuje&&!zaczepienieSkakanki){buforSkoku-=dt;if(buforSkoku<=0f)StartSkokuSkakanki();}
        if(skokSkakanki)
        {
            czasSkokuSkakanki=Mathf.Min(klip.length,czasSkokuSkakanki+dt);
            if(czasSkokuSkakanki>=klip.length){skokSkakanki=false;czasSkokuSkakanki=0f;}
        }
        Probkuj(skokSkakanki?czasSkokuSkakanki:0f);
        if(zaczepienieSkakanki)
        {
            pauzaSkakanki-=dt;
            if(pauzaSkakanki<=0f&&!skokSkakanki)
            {
                // Rewind visibly along the reverse arc to the starting position.
                obrotSkakanki=Mathf.MoveTowards(obrotSkakanki,0f,dt/1.05f);
                if(obrotSkakanki<=0f){zaczepienieSkakanki=false;kontaktButaSkakanki=false;obrotSkakanki=0f;}
            }
            UstawReceSkakanki(obrotSkakanki);RysujLinke();return;
        }
        float ostatniaBezpiecznaFaza=obrotSkakanki;
        obrotSkakanki+=dt/okresSkakanki;
        UstawReceSkakanki(obrotSkakanki);RysujLinke();
        if(LinkaPrzezTulow())
        {
            Debug.LogError("BRAXHORN_OBOZ_SKAKANKA wykryto kolizje linki z obrysem tulowia, faza="+obrotSkakanki);
            Zwolnij();BraxSport.Pokaz("SKAKANKA · BŁĄD TORU LINKI",3f);return;
        }
        // Each foot must clear the same rope in the same jump. The two feet
        // need not cross the rope on precisely the same 1/120 s sample.
        if(obrotSkakanki>=.80f && obrotSkakanki<=1.01f && skokSkakanki)
        {
            przeszlaPodLewa |= LinkaPodStopa(stopaL,palecL,podeszwaL);
            przeszlaPodPrawa |= LinkaPodStopa(stopaP,palecP,podeszwaP);
            przeszlaPodObiema=przeszlaPodLewa && przeszlaPodPrawa;
        }
        if(obrotSkakanki>=.80f && (LinkaDotykaButa(stopaL,palecL,podeszwaL)||LinkaDotykaButa(stopaP,palecP,podeszwaP)))
        {ZaczepSkakanke(ostatniaBezpiecznaFaza);Probkuj(skokSkakanki?czasSkokuSkakanki:0f);UstawReceSkakanki(obrotSkakanki);RysujLinke();return;}
        if(obrotSkakanki<1f)return;
        if(!przeszlaPodObiema){ZaczepSkakanke(ostatniaBezpiecznaFaza,false);Probkuj(skokSkakanki?czasSkokuSkakanki:0f);UstawReceSkakanki(obrotSkakanki);RysujLinke();return;}
        powtorzenia++;punktySeriiSkakanki++;
        najlepszaSeriaSkakanki=Mathf.Max(najlepszaSeriaSkakanki,powtorzenia);
        UstawTempoSkakanki();
        obrotSkakanki-=1f;przeszlaPodObiema=przeszlaPodLewa=przeszlaPodPrawa=false;
        Debug.Log("BRAXHORN_OBOZ_SKAKANKA punkt="+punktySeriiSkakanki+" seria="+powtorzenia+" rpm="+TempoSkakanki.ToString("0.0"));
    }
    void AktualizujSkakanke(float dt)
    {
        if(!Application.isMobilePlatform&&Input.GetKeyDown(KeyCode.Space))SkoczNaSkakance();
        if(koniecSkakankiOczekuje)
        {
            // Finish airborne motion and land before releasing the station.
            czasSkokuSkakanki=Mathf.Min(klip.length,czasSkokuSkakanki+dt);
            Probkuj(czasSkokuSkakanki);UstawReceSkakanki(obrotSkakanki);RysujLinke();
            if(czasSkokuSkakanki>=klip.length)ZakonczSkakanke();
            return;
        }
        const float step=1f/120f;
        akumulatorSkakanki+=Mathf.Min(dt,.1f);
        while(akumulatorSkakanki>=step && aktywne==this)
        {akumulatorSkakanki-=step;KrokSkakanki(step);}
    }
    void ZakonczSkakanke()
    {
        if(aktywne!=this||wynikSkakankiZapisany)return;
        wynikSkakankiZapisany=true;
        if(!proba.Punktowana)
        {
            BraxSport.Pokaz("SKAKANKA · NAJLEPSZA SERIA "+najlepszaSeriaSkakanki+" · BEZ ZAPISU",4f);
            Zwolnij();return;
        }
        if(punktySeriiSkakanki>0)
        {
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,5f*Mathf.Clamp01(najlepszaSeriaSkakanki/12f));
        }
        BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Skakanka,najlepszaSeriaSkakanki);
        string wynik=BraxStatystyki.ZapiszSkakanke(punktySeriiSkakanki,najlepszaSeriaSkakanki);
        BraxSport.Pokaz(wynik,4f);
        Zwolnij();
    }
    void ProsbaKoncaSkakanki()
    {
        if(skokSkakanki){koniecSkakankiOczekuje=true;skokOczekuje=false;return;}
        ZakonczSkakanke();
    }

    void Zwolnij()
    {
        if (Lina && gracz)
        {
            pozycjaPowrotu = wejscieLiny == WejscieLiny.Marsz ? gracz.transform.position : podejscie;
            yawPowrotu = gracz.transform.eulerAngles.y + 180f;
        }
        aktywne = null;
        oczekujeNaPodskokDrazka=skaczeDoDrazka=false;
        if (skakanka) skakanka.enabled = false;
        if (brax) { brax.NaLinie = false; brax.WrocDoSwobodnegoRuchu(); }
        if (gracz && gracz.body) {gracz.body.enabled=true;gracz.TravelTo(pozycjaPowrotu, yawPowrotu);}
    }

    void OnGUI()
    {
        if (aktywne != this || !gracz || gracz.Paused) return;
        BraxObozPodpowiedzi.Rysuj(this);
        var safe = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.height, Screen.width);
        var status = new Rect(safe.xMin + s * .03f, safe.yMin + s * .08f, s * .4f, s * .08f);
        if (Lina)
        {
            status=new Rect(safe.xMin+.03f*s,safe.yMin+.025f*s,Mathf.Min(1.04f*s,safe.width-.53f*s),.176f*s);
            if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(status,BraxGui.Panel);
            bool wGorze=wejscieLiny==WejscieLiny.Gotowy && !zjazd;
            float wysokosc=wGorze?Mathf.Clamp01((NajwyzszaDlon()-poczatekZasiegu)/Mathf.Max(.001f,limitLiny-poczatekZasiegu)):0f;
            string stan = wejscieLiny == WejscieLiny.Marsz ? "PODEJŚCIE" :
                wejscieLiny == WejscieLiny.Chwyt ? "CHWYT Z MATY" : zjazd ? (bladLiny ? "POMYŁKA · SPADASZ" : "ZJAZD") :
                OstatniChwyt?"OSTATNI CHWYT":!MozePrzechwycic?"UTRZYMAJ RYTM":NastepnaLewa?"LEWA":"PRAWA";
            float rekord=BraxStatystyki.CzasObozu("LINA");
            string tempo=odstepChwytow>0f && zegarLiny-ostatniChwyt<.95f ?
                (1f/Mathf.Max(.3f,odstepChwytow)).ToString("0.0")+" chw./s" : "L / P";
            var styl=BraxGui.Styl(Mathf.RoundToInt(s*.032f),true,TextAnchor.MiddleCenter);
            BraxObozPodpowiedzi.Tekst(new Rect(status.x,status.y,status.width,.065f*s),
                "SERIA "+Mathf.Min(powtorzenia+1,SerieLiny)+"/3  ·  "+zegarLiny.ToString("0.0")+" s  ·  "+stan,styl,BraxGui.Biel);
            var pasek=new Rect(status.x+.05f*s,status.y+.076f*s,status.width-.1f*s,.019f*s);
            BraxGui.Prostokat(pasek,BraxGui.Ciemny);
            BraxGui.Prostokat(new Rect(pasek.x,pasek.y,pasek.width*wysokosc,pasek.height),BraxGui.Akcent);
            BraxObozPodpowiedzi.Tekst(new Rect(status.x,status.y+.103f*s,status.width,.058f*s),
                !czasLinyRuszył ? "LEWA / PRAWA   ·   TRZYMAJ RYTM" :
                tempo+"  ·  BŁĘDY "+pomylkiLiny+(rekord>0f?"  ·  REKORD "+rekord.ToString("0.0")+" s":""),styl,BraxGui.Biel);
            if (Przycisk(new Rect(safe.xMax - s * .46f, safe.yMin + s * .03f, s * .27f, s * .08f), "PRZERWIJ", s))
            {
                if (wejscieLiny != WejscieLiny.Gotowy) Zwolnij();
                else if (zjazd) anulujLine = true;
                else RozpocznijZjazdLiny(true);
                return;
            }
            // Both hands must be clickable during the ascent, so a wrong hand
            // is a real gameplay mistake. Both are locked during descent/full queue.
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && MozePrzechwycic;
            if (Przycisk(new Rect(safe.xMin + s * .04f, safe.yMax - s * .18f, s * .34f, s * .13f), "LEWA ↑", s,NastepnaLewa)) PrzechwytLiny(true);
            GUI.enabled = enabled && MozePrzechwycic;
            if (Przycisk(new Rect(safe.xMax - s * .38f, safe.yMax - s * .18f, s * .34f, s * .13f), "PRAWA ↑", s,!NastepnaLewa)) PrzechwytLiny(false);
            GUI.enabled = enabled;
            return;
        }
        if(Drazek)
        {
            status.width=s*.95f;
            BraxObozPodpowiedzi.Tekst(status,"POZIOM "+(poziomDrazka+1)+" · "+powtorzenia+"/"+celDrazka+" · "+(czasTestuDrazka+karaDrazka).ToString("0.0")+" s",
                BraxGui.Styl(Mathf.RoundToInt(s*.035f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            if(oczekujeNaPodskokDrazka)
            {
                if(Przycisk(new Rect(safe.xMax-s*.46f,safe.yMin+s*.03f,s*.27f,s*.08f),"PRZERWIJ",s)){Zwolnij();return;}
                if(Przycisk(new Rect(safe.xMax-s*.45f,safe.yMax-s*.19f,s*.41f,s*.14f),"PODSKOCZ",s))PodskoczDoDrazka();
                return;
            }
            if(skaczeDoDrazka)
            {
                if(Przycisk(new Rect(safe.xMax-s*.46f,safe.yMin+s*.03f,s*.27f,s*.08f),"PRZERWIJ",s))Zwolnij();
                return;
            }
            BraxObozPodpowiedzi.Tekst(new Rect(status.x,status.yMax,status.width,s*.06f),"REKORD "+BraxStatystyki.RekordDrazka,
                BraxGui.Styl(Mathf.RoundToInt(s*.03f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            if(Przycisk(new Rect(safe.xMax-s*.46f,safe.yMin+s*.03f,s*.27f,s*.08f),"ZEJDŹ",s))
            {ZakonczDrazek(false);return;}
            string fazaDrazka = !CzekaDrazek ? "RUCH W TOKU" : opuszczaDrazek ? "OPUŚĆ" : "PODCIĄGNIJ";
            BraxObozPodpowiedzi.Tekst(new Rect(safe.xMin+s*.04f,safe.yMax-s*.28f,safe.width-s*.08f,s*.06f),fazaDrazka,
                BraxGui.Styl(Mathf.RoundToInt(s*.03f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&!opuszczaDrazek&&CzekaDrazek;
            bool gora=Przycisk(new Rect(safe.xMin+s*.04f,safe.yMax-s*.18f,s*.38f,s*.13f),"PODCIĄGNIJ ↑",s);
            GUI.enabled=enabled&&opuszczaDrazek&&CzekaDrazek;
            bool dol=Przycisk(new Rect(safe.xMax-s*.42f,safe.yMax-s*.18f,s*.38f,s*.13f),"OPUŚĆ ↓",s);
            GUI.enabled=enabled;
            if(gora)NacisnijDrazek(true);
            if(dol)NacisnijDrazek(false);
            return;
        }
        if(Skakanka)
        {
            status.width=s*.95f;
            BraxObozPodpowiedzi.Tekst(status,"PUNKTY "+punktySeriiSkakanki+" · SERIA "+powtorzenia+" · "+TempoSkakanki.ToString("0")+" obr/min",
                BraxGui.Styl(Mathf.RoundToInt(s*.035f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            BraxObozPodpowiedzi.Tekst(new Rect(status.x,status.yMax,status.width,s*.055f),
                "REKORD "+Mathf.Max(BraxStatystyki.RekordSkakanki,najlepszaSeriaSkakanki)+" · BŁĘDY "+pomylkiSkakanki+" · "+(zaczepienieSkakanki?(kontaktButaSkakanki?"ZACZEPIENIE · COFANIE":"POMINIĘTY SKOK · COFANIE"):koniecSkakankiOczekuje?"LĄDOWANIE":Mathf.Abs(obrotSkakanki-fazaSkokuSkakanki)<.065f&&!skokSkakanki?"SKOCZ TERAZ":"OBSERWUJ LINKĘ"),
                BraxGui.Styl(Mathf.RoundToInt(s*.028f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            var rhythm=new Rect(status.x,status.yMax+s*.065f,s*.65f,s*.035f);
            BraxGui.Pigulka(rhythm,BraxGui.Ciemny);
            float from=Mathf.Clamp01(fazaSkokuSkakanki-.065f),to=Mathf.Clamp01(fazaSkokuSkakanki+.065f);
            BraxGui.Prostokat(new Rect(rhythm.x+rhythm.width*from,rhythm.y,rhythm.width*(to-from),rhythm.height),new Color(.25f,.75f,.35f));
            BraxGui.Prostokat(new Rect(rhythm.x+rhythm.width*Mathf.Clamp01(obrotSkakanki)-s*.003f,rhythm.y-s*.005f,s*.006f,rhythm.height+s*.01f),BraxGui.Biel);
            if(Przycisk(new Rect(safe.xMax-s*.46f,safe.yMin+s*.03f,s*.27f,s*.08f),"ZAKOŃCZ",s)){ProsbaKoncaSkakanki();return;}
            bool enabled=GUI.enabled;GUI.enabled=enabled&&!skokSkakanki&&!skokOczekuje&&!zaczepienieSkakanki&&!koniecSkakankiOczekuje;
            if(Przycisk(new Rect(safe.xMax-s*.45f,safe.yMax-s*.19f,s*.41f,s*.14f),"SKOCZ",s))SkoczNaSkakance();
            GUI.enabled=enabled;return;
        }
    }

    static bool Przycisk(Rect obszar, string napis, float s,bool podswietl=false)
    {
        BraxGui.Pigulka(obszar, GUI.enabled && podswietl ? BraxGui.AkcentCiemny : BraxGui.Ciemny);
        BraxObozPodpowiedzi.Klawisz(obszar, napis, BraxGui.Styl(Mathf.RoundToInt(s * .04f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        return GUI.enabled&&BraxDotyk.Klik(obszar);
    }
}
