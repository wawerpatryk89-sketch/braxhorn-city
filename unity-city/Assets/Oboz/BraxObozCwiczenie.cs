using UnityEngine;

// Full-body clips are sampled on the Arena rig while this station owns the player.
[DefaultExecutionOrder(180)]
public sealed class BraxObozCwiczenie : MonoBehaviour, IBraxInterakcja
{
    public enum Rodzaj { Lina, Drazek, Skakanka }
    public Rodzaj rodzaj;
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public AnimationClip klip;
    public Vector3 punkt, podejscie;
    public float limitLiny;
    public MeshCollider wysokiDrazek;
    public float polowaDrazka;
    public LineRenderer skakanka;

    public static bool Trwa => aktywne;
    static BraxObozCwiczenie aktywne;
    Transform lewa, prawa, stopaL, stopaP, biodra;
    Vector3 chwytL, chwytP;
    float fazaPrzejscia;
    bool prosbaZejscia;
    int cykleLiny;
    Vector3 pozycjaPowrotu, pozycjaCwiczenia, przesuniecieKamery, kierunek;
    Quaternion orientacjaKamery;
    float yawPowrotu, czas, wzrostCyklu, warstwaPodloza;
    int powtorzenia;
    bool wykonuje, zjazd;
    float zasiegLinki, stopaLStart, stopaPStart, czasBezChwytu;
    bool podLewa, podPrawa, utrataChwytu;

    bool Lina => rodzaj == Rodzaj.Lina;
    bool Skakanka => rodzaj == Rodzaj.Skakanka;
    const int SerieLiny = 3, MaksKolejkaLiny = 3;
    const float TempoLinyMin = 1.8f, TempoLinyMax = 4f;
    bool Drazek => rodzaj == Rodzaj.Drazek;
    int Cel => Lina ? SerieLiny : Skakanka ? 12 : celDrazka;
    int celDrazka, poziomDrazka;
    float szczytDrazka, celCzasDrazka, tempoDrazka, czasTestuDrazka, podlozeDrazka;
    bool opuszczaDrazek, zaliczylGoreDrazka, ruszylDrazek, skaczeDoDrazka;
    float skokDrazkaCzas, skokDrazkaTrwa;
    float rytmDrazka, karaDrazka, blokadaRytmuDrazka;
    float WskaznikDrazka => Mathf.PingPong(rytmDrazka,1f);
    float OknoDrazka => Mathf.Lerp(.24f,.36f,BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila)/100f);
    bool CzekaDrazek => !skaczeDoDrazka && Mathf.Abs(celCzasDrazka-czas)<.0001f;
    Vector3 startSkokuDrazka;
    Transform glowa, szyja, ramieL, ramieP, lokiecL, lokiecP;
    Transform[] kosciSkoku;
    Vector3[] startKosciSkoku;
    Quaternion[] startObrotySkoku;
    const float TempoDrazkaMin=.85f, TempoDrazkaMax=2.6f;
    int fazyLiny, zleconeFazyLiny;
    float zegarLiny, startSeriiLiny, tempoLiny, hipStartLiny, wysZjazduLiny, blendZjazduLiny;
    readonly float[] czasySeriiLiny = new float[SerieLiny];
    bool czasLinyRuszył, anulujLine, bladLiny;
    int pomylkiLiny;
    float predkoscUpadkuLiny;
    Transform[] kosciZjazdu;
    Vector3[] pozycjeZjazdu;
    Quaternion[] obrotyZjazdu;
    public float CzasLiny => zegarLiny;
    public int SerieLinyGotowe => powtorzenia;
    public bool ZjezdzaPoLinie => Lina && zjazd;
    public bool NastepnaLewa => zleconeFazyLiny % 2 == 0;
    public bool MozePrzechwycic => Lina && aktywne == this && !zjazd && !anulujLine &&
        zleconeFazyLiny - fazyLiny < MaksKolejkaLiny;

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
            || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa
            || (p - podejscie).sqrMagnitude > 2f * 2f) return "";
        return Lina ? "CHWYĆ LINĘ" : Skakanka ? "WEŹ SKAKANKĘ" : "PODSKOCZ I CHWYĆ DRĄŻEK";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p)) || !ZnajdzKosci()) return false;
        if (!BraxStatystyki.MaEnergie())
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
            celCzasDrazka=czasTestuDrazka=rytmDrazka=karaDrazka=blokadaRytmuDrazka=0f;tempoDrazka=TempoDrazkaMin;
            podlozeDrazka=podejscie.y;czasBezChwytu=0f;
            kosciSkoku=brax.poza.GetComponentsInChildren<Transform>(true);
            startKosciSkoku=new Vector3[kosciSkoku.Length];startObrotySkoku=new Quaternion[kosciSkoku.Length];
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
        // Align the sampled pose to the apparatus, then keep the anchor fixed.
        gracz.TravelTo(podejscie, transform.eulerAngles.y + 180f);
        brax.poza.transform.localPosition = Vector3.zero;
        brax.poza.transform.localRotation = Quaternion.identity;
        brax.poza.transform.localScale = Vector3.one;
        Probkuj(0f);
        var chwyt = SrodekDloni();
        var przesun = punkt - chwyt;
        if (Skakanka)
        {
            warstwaPodloza = podejscie.y;
            przesun = Vector3.up * (warstwaPodloza + .07f * BraxObozZawodnik.K - NizszaStopa());
        }
        else if (Lina) przesun.y = 0f;
        pozycjaCwiczenia = podejscie + przesun;
        PrzesunGracza(pozycjaCwiczenia);
        chwytL = lewa.position; chwytP = prawa.position;
        if(Drazek)
        {
            if(!SprawdzWysokiDrazek())
            {Zwolnij();BraxSport.Pokaz("BŁĄD CHWYTU LUB ZAKRESU DRĄŻKA",3f);return true;}
            // Stand directly beneath the real crossbar. Start on the floor,
            // not at the hanging root position. Blend existing pose into reach.
            startSkokuDrazka=pozycjaCwiczenia-Vector3.up*(NizszaStopa()-podlozeDrazka);
            float h=pozycjaCwiczenia.y-startSkokuDrazka.y;
            skokDrazkaTrwa=Mathf.Clamp(Mathf.Sqrt(2f*Mathf.Max(.01f,h)/9.81f),.25f,.65f);
            skokDrazkaCzas=0f;skaczeDoDrazka=true;
            PrzesunGracza(startSkokuDrazka);
            PozaSkokuDrazka(0f);
        }
        if (Lina)
        {
            float y = SrodekDloni().y, yBioder = biodra.position.y;
            Probkuj(klip.length);
            float ruchChwytu = SrodekDloni().y - y;
            wzrostCyklu = biodra.position.y - yBioder;
            Probkuj(0f);
            if (Mathf.Abs(ruchChwytu - wzrostCyklu) > .08f * BraxObozZawodnik.K) wzrostCyklu = 0f;
            hipStartLiny = biodra.position.y;
            if (wzrostCyklu <= .01f || NajwyzszaDlon() + .05f * BraxObozZawodnik.K >= limitLiny)
            {
                Zwolnij();
                BraxSport.Pokaz("NIE MOŻNA USTAWIĆ CHWYTU LINY", 2f);
                return true;
            }
        }
        if (gracz.view)
        {
            // Each station chooses its own shot; never inherit a random walking angle.
            float K = BraxObozZawodnik.K;
            Vector3 bok = Vector3.Cross(Vector3.up, kierunek).normalized;
            Vector3 offset = Skakanka ? kierunek * 3.5f + bok * 1.25f :
                Lina ? bok * 3.5f + kierunek * 1.8f : bok * 3.2f + kierunek * 1.8f;
            przesuniecieKamery = (offset + Vector3.up * 1.7f) * K;
            orientacjaKamery = Quaternion.LookRotation(Vector3.up * (1.05f * K) - przesuniecieKamery);
        }
        if (Skakanka)
        {
            // A real rope does not lengthen and shorten with every jump.
            stopaLStart = stopaL.position.y;
            stopaPStart = stopaP.position.y;
            // Align the bottom of the rope's rotation with measured airborne feet.
            float peak = 0f; fazaPrzejscia = .5f;
            for (int i = 1; i < 48; i++)
            {
                Probkuj(klip.length * i / 48f);
                float h = Mathf.Min(stopaL.position.y - stopaLStart, stopaP.position.y - stopaPStart);
                if (h > peak) { peak = h; fazaPrzejscia = i / 48f; }
            }
            Probkuj(klip.length * fazaPrzejscia);
            zasiegLinki = Mathf.Max(.2f, SrodekDloni().y - warstwaPodloza - .02f);
            Probkuj(0f);
            if (peak < .045f * BraxObozZawodnik.K)
            { Zwolnij(); BraxSport.Pokaz("KLIP SKAKANKI BEZ SKOKU", 2f); return true; }
            skakanka.enabled = true;
        }
        return true;
    }

    bool ZnajdzKosci()
    {
        foreach (var t in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "mixamorigLeftHand": lewa = t; break;
                case "mixamorigRightHand": prawa = t; break;
                case "mixamorigLeftFoot": stopaL = t; break;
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
        return lewa && prawa && biodra && (!Skakanka || (stopaL && stopaP && skakanka)) &&
            (!Drazek || (stopaL && stopaP && glowa && szyja && ramieL && ramieP && lokiecL && lokiecP));
    }

    Vector3 SrodekDloni() => (lewa.position + prawa.position) * .5f;
    float NajwyzszaDlon() => Mathf.Max(lewa.position.y, prawa.position.y);
    float NizszaStopa() => Mathf.Min(stopaL.position.y, stopaP.position.y);

    void Probkuj(float sekunda) => klip.SampleAnimation(brax.poza.gameObject, sekunda);

    void PrzesunGracza(Vector3 p)
    {
        gracz.body.enabled = false;
        gracz.transform.position = p;
        gracz.body.enabled = true;
    }

    // Keep the accepted sliding pose, transitioning into it without replaying
    // the climb backwards or resetting the character's world height.
    void RozpocznijZjazdLiny(bool anuluj)
    {
        anulujLine |= anuluj;
        zjazd = true; wykonuje = false;
        zleconeFazyLiny = fazyLiny;
        wysZjazduLiny = Mathf.Max(0f, biodra.position.y - hipStartLiny);
        blendZjazduLiny = 0f;
        kosciZjazdu = brax.poza.GetComponentsInChildren<Transform>(true);
        pozycjeZjazdu = new Vector3[kosciZjazdu.Length];
        obrotyZjazdu = new Quaternion[kosciZjazdu.Length];
        for (int i = 0; i < kosciZjazdu.Length; i++)
        {
            pozycjeZjazdu[i] = kosciZjazdu[i].localPosition;
            obrotyZjazdu[i] = kosciZjazdu[i].localRotation;
        }
    }

    void ZjazdLiny(float dt)
    {
        if (bladLiny)
        {
            // Fast, accelerating descent on a wrong hand; no teleport through the mat.
            predkoscUpadkuLiny = Mathf.Min(6f, predkoscUpadkuLiny + 9.81f * dt);
            wysZjazduLiny = Mathf.MoveTowards(wysZjazduLiny, 0f, predkoscUpadkuLiny * BraxObozZawodnik.K * dt);
        }
        else wysZjazduLiny = Mathf.MoveTowards(wysZjazduLiny, 0f, 1.4f * BraxObozZawodnik.K * dt);
        blendZjazduLiny = Mathf.MoveTowards(blendZjazduLiny, 1f, dt / .18f);
        Probkuj(0f);
        float blend = Mathf.SmoothStep(0f, 1f, blendZjazduLiny);
        for (int i = 0; i < kosciZjazdu.Length; i++)
        {
            var kosc = kosciZjazdu[i];
            kosc.localPosition = Vector3.Lerp(pozycjeZjazdu[i], kosc.localPosition, blend);
            kosc.localRotation = Quaternion.Slerp(obrotyZjazdu[i], kosc.localRotation, blend);
        }
        // Hips remain continuous across the transition to the sliding pose.
        var p = gracz.transform.position;
        p.y += hipStartLiny + wysZjazduLiny - biodra.position.y;
        p.y -= Mathf.Max(0f, NajwyzszaDlon() + p.y - gracz.transform.position.y - limitLiny);
        PrzesunGracza(p);
        if (wysZjazduLiny > .001f || blendZjazduLiny < 1f) return;
        PrzesunGracza(pozycjaCwiczenia); Probkuj(0f);
        zjazd = false;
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
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(BraxStatystyki.Stat.Sila, 5f);
            string wynik = "LINA 3/3 · " + zegarLiny.ToString("0.00") + " s";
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

    void AktualizujLine(float dt)
    {
        if (czasLinyRuszył && !anulujLine) zegarLiny += dt;
        if (zjazd) { ZjazdLiny(dt); return; }
        if (fazyLiny >= zleconeFazyLiny) return;
        // More correctly alternating taps mean a larger bounded queue and faster
        // continuous playback. No teleport per tap, no skipped half-cycle.
        int kolejka = zleconeFazyLiny - fazyLiny;
        tempoLiny = Mathf.MoveTowards(tempoLiny,
            Mathf.Lerp(TempoLinyMin, TempoLinyMax, (kolejka - 1f) / (MaksKolejkaLiny - 1f)), dt * 12f);
        float granica = fazyLiny % 2 == 0 ? klip.length * .5f : klip.length;
        float przed = czas;
        czas = Mathf.Min(czas + dt * tempoLiny, granica);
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
        float K = BraxObozZawodnik.K;
        float odL = Vector3.ProjectOnPlane(lewa.position - punkt, Vector3.up).magnitude;
        float odP = Vector3.ProjectOnPlane(prawa.position - punkt, Vector3.up).magnitude;
        bool chwyt = (odL <= .14f * K && lewa.position.y >= punkt.y && lewa.position.y <= limitLiny) ||
                     (odP <= .14f * K && prawa.position.y >= punkt.y && prawa.position.y <= limitLiny);
        czasBezChwytu = chwyt ? 0f : czasBezChwytu + dt;
        if (czasBezChwytu > .12f)
        {
            BraxSport.Pokaz("UTRATA CHWYTU LINY", 2f);
            RozpocznijZjazdLiny(true); return;
        }
        if (czas < granica) return;
        fazyLiny++;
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
            wysokiDrazek.Raycast(new Ray(p+Vector3.up*.16f*K,Vector3.down),out var hit,.27f*K) &&
            Mathf.Abs(hit.point.y-punkt.y)<=.1f*K;
    }

    // Head/neck is a skeletal proxy for chin height; not a mesh measurement.
    float BrodaDrazka()=>Vector3.Lerp(szyja.position,glowa.position,.6f).y;
    bool WyprostDrazka()=>Vector3.Angle(ramieL.position-lokiecL.position,lewa.position-lokiecL.position)>=150f &&
        Vector3.Angle(ramieP.position-lokiecP.position,prawa.position-lokiecP.position)>=150f;

    bool SprawdzWysokiDrazek()
    {
        float K=BraxObozZawodnik.K;
        if(!DlonNaDrazku(chwytL)||!DlonNaDrazku(chwytP)||!WyprostDrazka()||NizszaStopa()<podlozeDrazka+.025f*K)return false;
        float max=float.NegativeInfinity;
        for(int k=1;k<60;k++)
        {
            float f=klip.length*k/60f;Probkuj(f);float y=BrodaDrazka();
            if(y>max){max=y;szczytDrazka=f;}
        }
        Probkuj(0f);
        Debug.Log("BRAXHORN_OBOZ_DRAZEK chinProxyAbove="+((max-punkt.y)/K)+" top="+szczytDrazka);
        return max>=punkt.y && szczytDrazka>klip.length*.25f && szczytDrazka<klip.length*.75f;
    }

    void PozaSkokuDrazka(float t)
    {
        // Blend from original standing pose to the existing overhead hang.
        // Arms reach before the root finishes its ascending jump.
        Probkuj(0f);
        float f=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/.8f));
        for(int k=0;k<kosciSkoku.Length;k++)
        {
            Transform kosc=kosciSkoku[k];
            if(kosc==brax.poza.transform)continue;
            kosc.localPosition=Vector3.Lerp(startKosciSkoku[k],kosc.localPosition,f);
            kosc.localRotation=Quaternion.Slerp(startObrotySkoku[k],kosc.localRotation,f);
        }
        float lot=1f-(1f-t)*(1f-t);
        Vector3 p=Vector3.Lerp(startSkokuDrazka,pozycjaCwiczenia,lot);
        // Keep lowest foot out of the floor during the pose transition.
        p.y+=Mathf.Max(0f,podlozeDrazka-(NizszaStopa()+p.y-gracz.transform.position.y));
        PrzesunGracza(p);
    }

    public bool NacisnijDrazek(bool wGore)
    {
        if(!Drazek||aktywne!=this||skaczeDoDrazka||!gracz||gracz.Paused||wGore==opuszczaDrazek)return false;
        float start=opuszczaDrazek?szczytDrazka:0f, end=opuszczaDrazek?klip.length:szczytDrazka;
        if(celCzasDrazka>=end-.0001f || !CzekaDrazek || blokadaRytmuDrazka>0f)return false;
        if(Mathf.Abs(WskaznikDrazka-.5f)>OknoDrazka*.5f)
        {
            karaDrazka+=1f;blokadaRytmuDrazka=.35f;
            BraxSport.Pokaz("ZŁY RYTM · +1 s",1f);return false;
        }
        celCzasDrazka=end;rytmDrazka=0f;return true;
    }

    void AktualizujDrazek(float dt)
    {
        if(skaczeDoDrazka)
        {
            skokDrazkaCzas=Mathf.Min(skokDrazkaTrwa,skokDrazkaCzas+dt);
            PozaSkokuDrazka(skokDrazkaCzas/skokDrazkaTrwa);
            if(skokDrazkaCzas<skokDrazkaTrwa)return;
            PrzesunGracza(pozycjaCwiczenia);Probkuj(0f);
            skaczeDoDrazka=false;
            if(!DlonNaDrazku(lewa.position)||!DlonNaDrazku(prawa.position))
            {Zwolnij();BraxSport.Pokaz("NIE ZŁAPANO DRĄŻKA",2f);return;}
            // Start the clock on a successful two-handed catch, not the first tap.
            ruszylDrazek=true;rytmDrazka=0f;
            return;
        }
        if(ruszylDrazek)czasTestuDrazka+=dt;
        blokadaRytmuDrazka=Mathf.Max(0f,blokadaRytmuDrazka-dt);
        if(CzekaDrazek)rytmDrazka+=dt*(.9f+poziomDrazka*.07f);
        float start=opuszczaDrazek?szczytDrazka:0f,end=opuszczaDrazek?klip.length:szczytDrazka;
        float kolejka=Mathf.Clamp01((celCzasDrazka-czas)/Mathf.Max(.001f,end-start));
        tempoDrazka=Mathf.MoveTowards(tempoDrazka,Mathf.Lerp(TempoDrazkaMin,TempoDrazkaMax,kolejka),dt*8f);
        czas=Mathf.MoveTowards(czas,celCzasDrazka,tempoDrazka*dt);Probkuj(czas);
        float tolerancja=.08f*BraxObozZawodnik.K;
        bool chwyt=Vector3.Distance(lewa.position,chwytL)<=tolerancja&&Vector3.Distance(prawa.position,chwytP)<=tolerancja&&DlonNaDrazku(lewa.position)&&DlonNaDrazku(prawa.position);
        czasBezChwytu=chwyt?0f:czasBezChwytu+dt;
        if(czasBezChwytu>.12f||NizszaStopa()<podlozeDrazka)
        {ZakonczDrazek(false);BraxSport.Pokaz("UTRATA CHWYTU",3f);return;}
        if(czas<end-.0001f)return;
        if(!opuszczaDrazek)
        {
            zaliczylGoreDrazka=chwyt&&BrodaDrazka()>=punkt.y;
            opuszczaDrazek=true;celCzasDrazka=szczytDrazka;tempoDrazka=TempoDrazkaMin;rytmDrazka=0f;return;
        }
        if(!zaliczylGoreDrazka||!chwyt||!WyprostDrazka())
        {ZakonczDrazek(false);BraxSport.Pokaz("NIEPEŁNE POWTÓRZENIE",2f);return;}
        powtorzenia++;
        if(powtorzenia>=celDrazka){ZakonczDrazek(true);return;}
        czas=celCzasDrazka=rytmDrazka=0f;tempoDrazka=TempoDrazkaMin;opuszczaDrazek=zaliczylGoreDrazka=false;Probkuj(0f);
    }

    void ZakonczDrazek(bool ukonczono)
    {
        if(ruszylDrazek)
        {
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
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
        else if (wykonuje)
        {
            float przed = czas;
            czas = Mathf.Min(czas + Time.deltaTime, klip.length);
            Probkuj(czas);
            if (Skakanka && przed <= klip.length * fazaPrzejscia && czas >= klip.length * fazaPrzejscia)
            {
                float aktualnyCzas = czas;
                czas = klip.length * fazaPrzejscia;
                Probkuj(czas); RysujLinke();
                czas = aktualnyCzas; Probkuj(czas);
            }
            if (Skakanka) RysujLinke();
            if (!Skakanka)
            {
                float tolerancja = .08f * BraxObozZawodnik.K;
                bool chwyt = Vector3.Distance(lewa.position, chwytL) <= tolerancja && Vector3.Distance(prawa.position, chwytP) <= tolerancja;
                czasBezChwytu = chwyt ? 0f : czasBezChwytu + Time.deltaTime;
                if (czasBezChwytu > .12f) utrataChwytu = true;
            }
            if (czas >= klip.length)
            {
                bool zaliczone = (!Skakanka || (podLewa && podPrawa)) && (Skakanka || !utrataChwytu);
                if (!zaliczone)
                {
                    BraxSport.Pokaz(Skakanka ? "LINKA NIE PRZESZLA POD STOPAMI" : "UTRATA CHWYTU DRĄŻKA", 2f);
                    wykonuje = false; czas = 0f;
                    Probkuj(0f);
                    if (!Skakanka || prosbaZejscia) { Zakoncz(false); return; }
                    powtorzenia = 0; return;
                }
                powtorzenia++;
                wykonuje = false; czas = 0f;
                Probkuj(0f);
                if (prosbaZejscia || powtorzenia >= Cel) Zakoncz(!prosbaZejscia);
            }
        }
        if (aktywne != this) return;
        if (skakanka) RysujLinke();
        if (gracz.view)
        {
            var kam = gracz.view.transform;
            // Follow the actual visible hips, including vertical motion inside
            // the half-cycle rather than only the capsule's cycle boundaries.
            Vector3 cel = gracz.transform.position;
            if (Lina) cel.y = pozycjaCwiczenia.y + biodra.position.y - hipStartLiny;
            kam.position = cel + przesuniecieKamery;
            kam.rotation = orientacjaKamery;
        }
    }

    void RysujLinke()
    {
        float faza = czas / klip.length;
        Vector3 dlonL = lewa.position, dlonP = prawa.position;
        Vector3 wektor = Quaternion.AngleAxis(90f + (faza - fazaPrzejscia) * 360f, gracz.transform.right) * (kierunek * zasiegLinki);
        int liczba = skakanka.positionCount;
        for (int i = 0; i < liczba; i++)
        {
            float t = i / (float)(liczba - 1);
            Vector3 p = Vector3.Lerp(dlonL, dlonP, t) + wektor * Mathf.Sin(t * Mathf.PI);
            p.y = Mathf.Max(warstwaPodloza + .015f, p.y);
            skakanka.SetPosition(i, p);
            // Conservative runtime gate: rope must cross beneath both airborne feet.
            if (wykonuje && Mathf.Abs(faza - fazaPrzejscia) <= .18f)
            {
                podLewa |= PodStopa(p, stopaL, stopaLStart);
                podPrawa |= PodStopa(p, stopaP, stopaPStart);
            }
        }
    }

    bool PodStopa(Vector3 p, Transform stopa, float startY)
    {
        float K = BraxObozZawodnik.K;
        float uniesienie = stopa.position.y - startY;
        float podeszwa = warstwaPodloza + uniesienie;
        return uniesienie >= .045f * K && p.y <= podeszwa + .01f * K &&
               podeszwa - p.y <= .18f * K &&
               Vector3.ProjectOnPlane(stopa.position - p, Vector3.up).magnitude <= .14f * K;
    }

    void Zakoncz(bool ukonczono)
    {
        if (ukonczono)
        {
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(Skakanka ? BraxStatystyki.Stat.Kondycja : BraxStatystyki.Stat.Sila, 5f);
            BraxSport.Pokaz("SERIA UKOŃCZONA", 2f);
        }
        Zwolnij();
    }

    void Zwolnij()
    {
        aktywne = null;
        if (skakanka) skakanka.enabled = false;
        if (brax) { brax.NaLinie = false; brax.WrocDoSwobodnegoRuchu(); }
        if (gracz && gracz.body) gracz.TravelTo(pozycjaPowrotu, yawPowrotu);
    }

    void OnGUI()
    {
        if (aktywne != this || !gracz || gracz.Paused) return;
        var safe = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.height, Screen.width);
        var status = new Rect(safe.xMin + s * .03f, safe.yMin + s * .08f, s * .4f, s * .08f);
        if (Lina)
        {
            status.width = s * .85f;
            string stan = zjazd ? (bladLiny ? "POMYŁKA · SPADASZ" : "ZJAZD") : !MozePrzechwycic ? "KOLEJKA PEŁNA" : NastepnaLewa ? "LEWA" : "PRAWA";
            BraxGui.Napis(status, "SERIA " + Mathf.Min(powtorzenia + 1, SerieLiny) + "/3 · " + zegarLiny.ToString("0.0") + " s · " + stan,
                BraxGui.Styl(Mathf.RoundToInt(s * .035f), true, TextAnchor.MiddleLeft), BraxGui.Biel);
            if (Przycisk(new Rect(safe.xMax - s * .3f, safe.yMin + s * .03f, s * .27f, s * .08f), "PRZERWIJ", s))
            {
                if (zjazd) anulujLine = true;
                else RozpocznijZjazdLiny(true);
                return;
            }
            // Both hands must be clickable during the ascent, so a wrong hand
            // is a real gameplay mistake. Both are locked during descent/full queue.
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && MozePrzechwycic;
            if (Przycisk(new Rect(safe.xMin + s * .04f, safe.yMax - s * .18f, s * .34f, s * .13f), "LEWA ↑", s)) PrzechwytLiny(true);
            GUI.enabled = enabled && MozePrzechwycic;
            if (Przycisk(new Rect(safe.xMax - s * .38f, safe.yMax - s * .18f, s * .34f, s * .13f), "PRAWA ↑", s)) PrzechwytLiny(false);
            GUI.enabled = enabled;
            return;
        }
        if(Drazek)
        {
            status.width=s*.95f;
            BraxGui.Napis(status,"POZIOM "+(poziomDrazka+1)+" · "+powtorzenia+"/"+celDrazka+" · "+(czasTestuDrazka+karaDrazka).ToString("0.0")+" s",
                BraxGui.Styl(Mathf.RoundToInt(s*.035f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            if(skaczeDoDrazka)return;
            BraxGui.Napis(new Rect(status.x,status.yMax,status.width,s*.06f),"REKORD "+BraxStatystyki.RekordDrazka,
                BraxGui.Styl(Mathf.RoundToInt(s*.03f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            if(Przycisk(new Rect(safe.xMax-s*.3f,safe.yMin+s*.03f,s*.27f,s*.08f),"ZEJDŹ",s))
            {ZakonczDrazek(false);return;}
            var pas=new Rect(safe.xMin+s*.05f,safe.yMax-s*.29f,safe.width-s*.1f,s*.055f);
            BraxGui.Pigulka(pas,BraxGui.Ciemny);
            if(CzekaDrazek)
            {
                float ok=pas.width*OknoDrazka;
                BraxGui.Prostokat(new Rect(pas.center.x-ok*.5f,pas.y,ok,pas.height),new Color(.2f,.75f,.3f,.95f));
                BraxGui.Prostokat(new Rect(pas.x+pas.width*WskaznikDrazka-s*.006f,pas.y-s*.006f,s*.012f,pas.height+s*.012f),BraxGui.Biel);
            }
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&!opuszczaDrazek&&CzekaDrazek&&blokadaRytmuDrazka<=0f;
            bool gora=Przycisk(new Rect(safe.xMin+s*.04f,safe.yMax-s*.18f,s*.38f,s*.13f),"PODCIĄGNIJ ↑",s);
            GUI.enabled=enabled&&opuszczaDrazek&&CzekaDrazek&&blokadaRytmuDrazka<=0f;
            bool dol=Przycisk(new Rect(safe.xMax-s*.42f,safe.yMax-s*.18f,s*.38f,s*.13f),"OPUŚĆ ↓",s);
            GUI.enabled=enabled;
            if(gora)NacisnijDrazek(true);
            if(dol)NacisnijDrazek(false);
            return;
        }
        BraxGui.Napis(status, powtorzenia + " / " + Cel, BraxGui.Styl(Mathf.RoundToInt(s * .04f), true, TextAnchor.MiddleLeft), BraxGui.Biel);
        if (Przycisk(new Rect(safe.xMax - s * .3f, safe.yMin + s * .03f, s * .27f, s * .08f), "ZEJDŹ", s))
        { if (wykonuje) prosbaZejscia = true; else Zakoncz(false); return; }
        if (wykonuje) return;
        string napis = "SKOCZ";
        if (Przycisk(new Rect(safe.xMax - s * .4f, safe.yMax - s * .17f, s * .37f, s * .12f), napis, s))
        {
            podLewa = podPrawa = utrataChwytu = false;
            czasBezChwytu = 0f;
            wykonuje = true;
        }
    }

    static bool Przycisk(Rect obszar, string napis, float s)
    {
        BraxGui.Pigulka(obszar, BraxGui.Ciemny);
        BraxGui.Napis(obszar, napis, BraxGui.Styl(Mathf.RoundToInt(s * .04f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        return BraxDotyk.Klik(obszar);
    }
}
