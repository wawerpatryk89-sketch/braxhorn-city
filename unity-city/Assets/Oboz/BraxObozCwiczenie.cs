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
    Transform lewa, prawa, stopaL, stopaP;
    Vector3 pozycjaPowrotu, pozycjaCwiczenia, przesuniecieKamery, kierunek;
    Quaternion orientacjaKamery;
    float yawPowrotu, czas, wzrostCyklu, warstwaPodloza, zejscieDo;
    int powtorzenia;
    bool wykonuje, zjazd;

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
        czas = 0f; powtorzenia = 0; wykonuje = zjazd = false;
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
        if (Lina)
        {
            float y = SrodekDloni().y;
            Probkuj(klip.length);
            wzrostCyklu = SrodekDloni().y - y;
            Probkuj(0f);
            if (wzrostCyklu <= .01f || NajwyzszaDlon() + 1.6f * wzrostCyklu > limitLiny)
            {
                Zwolnij();
                BraxSport.Pokaz("NIE MOŻNA USTAWIĆ CHWYTU LINY", 2f);
                return true;
            }
        }
        if (gracz.view)
        {
            orientacjaKamery = gracz.view.transform.rotation;
            przesuniecieKamery = gracz.view.transform.position - podejscie;
        }
        if (skakanka) skakanka.enabled = true;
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
            }
        }
        return lewa && prawa && (!Skakanka || (stopaL && stopaP && skakanka));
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
            var p = gracz.transform.position;
            p.y = Mathf.MoveTowards(p.y, zejscieDo, Time.deltaTime * 1.4f * BraxObozZawodnik.K);
            PrzesunGracza(p);
            Probkuj(0f);
            if (p.y <= zejscieDo + .001f) { Zwolnij(); return; }
        }
        else if (wykonuje)
        {
            czas = Mathf.Min(czas + Time.deltaTime, klip.length);
            Probkuj(czas);
            if (czas >= klip.length)
            {
                powtorzenia++;
                wykonuje = false;
                czas = 0f;
                if (Lina) PrzesunGracza(gracz.transform.position + Vector3.up * wzrostCyklu);
                Probkuj(0f);
                if (powtorzenia >= Cel) Zakoncz(true);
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
        Vector3 srodek = (dlonL + dlonP) * .5f;
        float zasieg = Mathf.Max(.2f, srodek.y - warstwaPodloza - .02f);
        Vector3 wektor = Quaternion.AngleAxis(270f + faza * 360f, gracz.transform.right) * (kierunek * zasieg);
        int liczba = skakanka.positionCount;
        for (int i = 0; i < liczba; i++)
        {
            float t = i / (float)(liczba - 1);
            Vector3 p = Vector3.Lerp(dlonL, dlonP, t) + wektor * Mathf.Sin(t * Mathf.PI);
            p.y = Mathf.Max(warstwaPodloza + .015f, p.y);
            skakanka.SetPosition(i, p);
        }
    }

    void Zakoncz(bool ukonczono)
    {
        if (ukonczono)
        {
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(Skakanka ? BraxStatystyki.Stat.Kondycja : BraxStatystyki.Stat.Sila, 5f);
            BraxSport.Pokaz("SERIA UKOŃCZONA", 2f);
        }
        if (Lina && gracz.transform.position.y > pozycjaCwiczenia.y + .02f)
        {
            zjazd = true; wykonuje = false; zejscieDo = pozycjaCwiczenia.y;
        }
        else Zwolnij();
    }

    void Zwolnij()
    {
        aktywne = null;
        if (skakanka) skakanka.enabled = false;
        if (brax) { brax.NaLinie = false; brax.DoGardy(); }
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
        { Zakoncz(false); return; }
        if (wykonuje) return;
        if (Lina && NajwyzszaDlon() + 1.6f * wzrostCyklu > limitLiny) { Zakoncz(true); return; }
        string napis = Lina ? "WSPINAJ SIĘ" : Skakanka ? "SKOCZ" : "PODCIĄGNIJ";
        if (Przycisk(new Rect(safe.xMax - s * .4f, safe.yMax - s * .17f, s * .37f, s * .12f), napis, s))
            wykonuje = true;
    }

    static bool Przycisk(Rect obszar, string napis, float s)
    {
        BraxGui.Pigulka(obszar, BraxGui.Ciemny);
        BraxGui.Napis(obszar, napis, BraxGui.Styl(Mathf.RoundToInt(s * .04f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        return BraxDotyk.Klik(obszar);
    }
}
