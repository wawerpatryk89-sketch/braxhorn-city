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
    public LineRenderer skakanka;

    public static bool Trwa => aktywne;
    static BraxObozCwiczenie aktywne;
    Transform lewa, prawa, stopaL, stopaP, biodra;
    Vector3 chwytL, chwytP;
    float fazaPrzejscia, czasZjazdu;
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
    int Cel => Lina ? 4 : Skakanka ? 12 : 5;

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (aktywne == this) Zwolnij();
    }

    public string Kontekst(Vector3 p)
    {
        if (Trwa || !klip || !gracz || !gracz.ready || gracz.Paused || gracz.seat || gracz.vessel || gracz.autoGracza
            || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa
            || (p - podejscie).sqrMagnitude > 2f * 2f) return "";
        return Lina ? "CHWYĆ LINĘ" : Skakanka ? "WEŹ SKAKANKĘ" : "CHWYĆ DRĄŻEK";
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
        aktywne = this;
        brax.NaLinie = true;
        czas = 0f; powtorzenia = cykleLiny = 0; wykonuje = zjazd = prosbaZejscia = false;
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
        if (Lina)
        {
            float y = SrodekDloni().y, yBioder = biodra.position.y;
            Probkuj(klip.length);
            float ruchChwytu = SrodekDloni().y - y;
            wzrostCyklu = biodra.position.y - yBioder;
            Probkuj(0f);
            if (Mathf.Abs(ruchChwytu - wzrostCyklu) > .08f * BraxObozZawodnik.K) wzrostCyklu = 0f;
            if (wzrostCyklu <= .01f || NajwyzszaDlon() + 1.6f * wzrostCyklu > limitLiny)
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
            }
        }
        return lewa && prawa && biodra && (!Skakanka || (stopaL && stopaP && skakanka));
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

    void LateUpdate()
    {
        if (aktywne != this) return;
        if (!gracz || !brax || !klip) { Zwolnij(); return; }
        if (gracz.Paused) return;
        if (zjazd)
        {
            czasZjazdu = Mathf.Max(0f, czasZjazdu - Time.deltaTime);
            Probkuj(czasZjazdu);
            if (czasZjazdu <= 0f)
            {
                if (cykleLiny == 0) { Zwolnij(); return; }
                RozpocznijCyklZjazdu();
            }
        }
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
            if (Lina)
            {
                float K = BraxObozZawodnik.K;
                float odL = Vector3.ProjectOnPlane(lewa.position - punkt, Vector3.up).magnitude;
                float odP = Vector3.ProjectOnPlane(prawa.position - punkt, Vector3.up).magnitude;
                bool chwyt = (odL <= .14f * K && lewa.position.y >= punkt.y && lewa.position.y <= limitLiny) ||
                             (odP <= .14f * K && prawa.position.y >= punkt.y && prawa.position.y <= limitLiny);
                czasBezChwytu = chwyt ? 0f : czasBezChwytu + Time.deltaTime;
                if (czasBezChwytu > .12f) utrataChwytu = true;
            }
            if (!Lina && !Skakanka)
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
                    BraxSport.Pokaz(Skakanka ? "LINKA NIE PRZESZLA POD STOPAMI" : "UTRATA CHWYTU LINY", 2f);
                    wykonuje = false; czas = 0f;
                    Probkuj(0f);
                    if (!Skakanka || prosbaZejscia) { Zakoncz(false); return; }
                    powtorzenia = 0; return;
                }
                powtorzenia++;
                wykonuje = false;
                czas = 0f;
                if (Lina)
                {
                    cykleLiny++;
                    PrzesunGracza(pozycjaCwiczenia + Vector3.up * (cykleLiny * wzrostCyklu));
                }
                Probkuj(0f);
                if (prosbaZejscia || powtorzenia >= Cel) Zakoncz(!prosbaZejscia);
                if (aktywne != this) return;
            }
        }
        if (skakanka) RysujLinke();
        if (gracz.view)
        {
            // Keep the exercise in frame during the climb. Walking camera resumes on release.
            var kam = gracz.view.transform;
            kam.position = gracz.transform.position + przesuniecieKamery;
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

    void RozpocznijCyklZjazdu()
    {
        cykleLiny--;
        PrzesunGracza(pozycjaCwiczenia + Vector3.up * (cykleLiny * wzrostCyklu));
        czasZjazdu = klip.length;
        Probkuj(czasZjazdu);
    }

    void Zakoncz(bool ukonczono)
    {
        if (ukonczono)
        {
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(Skakanka ? BraxStatystyki.Stat.Kondycja : BraxStatystyki.Stat.Sila, 5f);
            BraxSport.Pokaz("SERIA UKOŃCZONA", 2f);
        }
        if (Lina && cykleLiny > 0)
        {
            zjazd = true; wykonuje = false;
            RozpocznijCyklZjazdu();
        }
        else Zwolnij();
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
        if (aktywne != this || !gracz || gracz.Paused || zjazd) return;
        var safe = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.height, Screen.width);
        var status = new Rect(safe.xMin + s * .03f, safe.yMin + s * .08f, s * .4f, s * .08f);
        BraxGui.Napis(status, powtorzenia + " / " + Cel, BraxGui.Styl(Mathf.RoundToInt(s * .04f), true, TextAnchor.MiddleLeft), BraxGui.Biel);
        if (Przycisk(new Rect(safe.xMax - s * .3f, safe.yMin + s * .03f, s * .27f, s * .08f), "ZEJDŹ", s))
        { if (wykonuje) prosbaZejscia = true; else Zakoncz(false); return; }
        if (wykonuje) return;
        if (Lina && NajwyzszaDlon() + 1.6f * wzrostCyklu > limitLiny) { Zakoncz(powtorzenia >= Cel); return; }
        string napis = Lina ? "WSPINAJ SIĘ" : Skakanka ? "SKOCZ" : "PODCIĄGNIJ";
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
