using UnityEngine;

// OBÓZ — PRZYCISKI WALKI Z ARENY NA TELEFONIE (właściciel 1.12, 18:54: „nawet nie wstawili zawodnika, który ma wszystkie
// ciosy dostosowane, żeby można było na worku trenować”). Ten sam zestaw co w Arenie: P1, P2, K1, K2, COMBO, ENERGIA,
// UNIK, GARDA, DÓŁ (+ ODSKOK zamiast podwójnego „wstecz”); w ringu dodatkowo ◀ ▶, BIEG i CHWYT jak w Arenie.
// Obsługa z Input.touches (każdy palec osobno, jak BraxTouchControls), IMGUI tylko rysuje. Dotyk na przycisku nie
// przesuwa kamery ani joysticka (BraxTouchControls.PunktZajety), a stare CIOS / KOP / SKOK są ukryte (WlasneCiosy).
public sealed class BraxObozPrzyciski : MonoBehaviour
{
    public const int P1 = 0, P2 = 1, K1 = 2, K2 = 3, Combo = 4, Energia = 5, Unik = 6, Odskok = 7, Garda = 8, Dol = 9,
        Lewo = 10, Prawo = 11, Bieg = 12, Chwyt = 13, BokGora = 14, BokDol = 15, Ile = 16;
    static readonly string[] Napisy = { "P1", "P2", "K1", "K2", "COMBO", "ENERGIA", "UNIK", "ODSKOK", "GARDA", "DÓŁ", "◀", "▶", "BIEG", "CHWYT", "▲", "▼" };
    static BraxObozPrzyciski inst;

    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;
    public BraxObozPlanHud plan;
    public BraxWorek[] worki = System.Array.Empty<BraxWorek>();

    readonly Vector2[] srodek = new Vector2[Ile];      // ekran, y w górę
    readonly float[] promien = new float[Ile];
    readonly bool[] widoczny = new bool[Ile];
    readonly int[] palec = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
    readonly float[] blysk = new float[Ile];
    int ukW, ukH, ukWersja = -1; Rect ukSafe; bool ukRing;
    float s;
    bool aktywne, ring;
    bool ukUnik, ukComboWorki;

    public static bool Trzymany(int b) => inst && b >= 0 && b < Ile && inst.palec[b] >= 0;
    public static bool Aktywne => inst && inst.aktywne;

    void Awake() { inst = this; useGUILayout = false; }
    void OnEnable() { inst = this; BraxTouchControls.PunktZajety = Zajety; }
    void OnDisable()
    {
        if (BraxTouchControls.PunktZajety == (System.Func<Vector2, bool>)Zajety) BraxTouchControls.PunktZajety = null;
        BraxTouchControls.WlasneCiosy = false; BraxTouchControls.BezJoysticka = false;
        Puszczone();
    }

    // Dotyk na przyciskach walki, na panelu planu / zawodnika albo w czasie minigry nie rusza joysticka ani kamery.
    bool Zajety(Vector2 p)
    {
        if (Zaslona) return true;
        if (BraxMinigra.TarczeTrwaja) return BraxMinigra.DotykTarcz(p);
        if (BraxMinigra.TrasaTrwa) return BraxMinigra.DotykTrasy(p);
        if (BraxMinigra.Trwa) return true;
        if (BraxObozBieznia.Trwa) return BraxObozBieznia.ZajmujeDotyk(p);
        if (BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa) return true;
        if (plan && plan.Zajmuje(p)) return true;
        if (!(walka && walka.Aktywna) && (BraxDotyk.W(p, BraxStatystykiHud.Obszar) || BraxDotyk.W(p, BraxStatystykiHud.ObszarPanelu))) return true;
        if (walka && walka.Aktywna && walka.Zajmuje(p)) return true;
        return aktywne && Trafia(p) >= 0;
    }

    bool PieszoBezPojazdu => gracz && gracz.ready && !gracz.Paused && !gracz.vessel && !gracz.seat && !gracz.autoGracza;

    // ---------------- ZASŁONA WCZYTYWANIA (2.12 noc, film IMG_3339) ----------------
    // Dane Areny Braxa i Nyxy czytają się na telefonie kilka sekund po starcie sceny. Do tego czasu gracz nie widzi
    // sztywnych postaci w pozie spoczynkowej ani nie steruje — ekran mówi, co się dzieje. Nyxa ma 40 s, potem gra rusza
    // bez niej (błąd w dzienniku), a błąd danych Braxa jest pokazany na zasłonie zamiast zawieszenia gry.
    public const float NyxaMaksCzekania = 40f;
    BraxObozNyxa nyxa; bool nyxaSzukana;
    public static bool Wczytuje => inst && inst.Zaslona;
    bool Zaslona
    {
        get
        {
            if (!zawodnik || BraxEkranStartowy.Czeka) return false;
            if (!zawodnik.Gotowy) return true;
            if (!nyxaSzukana) { nyxaSzukana = true; nyxa = FindAnyObjectByType<BraxObozNyxa>(); }
            return nyxa && !nyxa.Gotowa && Time.timeSinceLevelLoad < NyxaMaksCzekania;
        }
    }
    void RysujZaslone()
    {
        GUI.depth = -5;   // nad HUD (0…6), pod menu pauzy (−10) i ekranem startowym (−50)
        float W = Screen.width, H = Screen.height, sk = Mathf.Min(W, H);
        var c0 = GUI.color; GUI.color = new Color(.02f, .03f, .02f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture); GUI.color = c0;
        string blad = zawodnik ? zawodnik.Blad : "";
        string tytul = string.IsNullOrEmpty(blad) ? "WCZYTUJĘ ZAWODNIKÓW" : "BŁĄD DANYCH BRAXA";
        int kropki = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
        string opis = !string.IsNullOrEmpty(blad) ? blad
            : (zawodnik && zawodnik.Gotowy ? "BRAX GOTOWY · NYXA" : "BRAX · NYXA") + new string('.', kropki);
        BraxGui.Napis(new Rect(0f, H * .40f, W, sk * .08f), tytul, BraxGui.Styl(Mathf.RoundToInt(sk * .052f), true, TextAnchor.MiddleCenter), BraxGui.Akcent);
        BraxGui.Napis(new Rect(W * .1f, H * .40f + sk * .09f, W * .8f, sk * .07f), opis, BraxGui.Styl(Mathf.RoundToInt(sk * .03f), true, TextAnchor.MiddleCenter, true), BraxGui.Biel);
    }

    void Update()
    {
        ring = walka && walka.Aktywna;
        bool wolny = zawodnik && zawodnik.Gotowy && !zawodnik.WRingu && PieszoBezPojazdu;
        bool teraz = (ring && gracz && !gracz.Paused && !walka.WynikNaEkranie) || wolny;
        if (BraxEkranStartowy.Czeka || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozBieznia.Trwa || BraxObozWahadlo.Trwa) teraz = false;
        if (teraz != aktywne) { aktywne = teraz; if (!teraz) Puszczone(); }
        // 2.12 noc (film IMG_3339): zanim Brax z Areny był gotowy, pokazywały się stare przyciski miasta (pięść, but, skok).
        // Obóz ma tylko własne przyciski walki — stare nigdy.
        BraxTouchControls.WlasneCiosy = true;
        BraxTouchControls.BezJoysticka = !BraxObozBieznia.Trwa && (ring || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa);
        if (!aktywne) return;
        Uklad();
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                int b = Trafia(t.position);
                if (b < 0) continue;
                palec[b] = t.fingerId; blysk[b] = Time.unscaledTime + .16f;
                Nacisniety(b);
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                for (int b = 0; b < Ile; b++) if (palec[b] == t.fingerId) { palec[b] = -1; Puszczony(b); }
        }
        if (Input.touchCount == 0) for (int b = 0; b < Ile; b++) if (palec[b] >= 0) { palec[b] = -1; Puszczony(b); }
        if (!ring && zawodnik)
        {
            // W edytorze klawiatura dokłada swoje (BraxObozZawodnik.LateUpdate); na telefonie tylko dotyk.
            if (Application.isMobilePlatform) { zawodnik.Garda = Trzymany(Garda); zawodnik.Dol = Trzymany(Dol); }
        }
    }

    void Nacisniety(int b)
    {
        if (ring) { walka.Nacisniety(b); return; }
        if (!zawodnik) return;
        switch (b)
        {
            case P1: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Punch); break;
            case P2: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Heavy); break;
            case K1: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Kick); break;
            case K2: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.HeavyKick); break;
            case Combo: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Combo); break;
            case Energia: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Energy); break;
            case Unik: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Evade); break;
            case Odskok: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Retreat); break;
        }
    }

    void Puszczony(int b) { if (ring && walka) walka.Puszczony(b); }

    void Puszczone()
    {
        for (int b = 0; b < Ile; b++) if (palec[b] >= 0) { palec[b] = -1; Puszczony(b); }
        if (zawodnik && Application.isMobilePlatform) { zawodnik.Garda = false; zawodnik.Dol = false; }
    }

    int Trafia(Vector2 p)
    {
        int best = -1; float bd = 1.15f;
        for (int b = 0; b < Ile; b++)
        {
            if (!widoczny[b]) continue;
            float d = (p - srodek[b]).magnitude / Mathf.Max(1f, promien[b]);
            if (d < bd) { bd = d; best = b; }
        }
        return best;
    }

    bool PrzyWorku()
    {
        var p = zawodnik.transform.position;
        foreach (var worek in worki)
        {
            if (!worek || !worek.isActiveAndEnabled) continue;
            Vector3 odstep = worek.transform.position - p;
            if (odstep.y >= worek.gora - 2f && odstep.y <= worek.dol + .5f &&
                odstep.x * odstep.x + odstep.z * odstep.z <= 2.5f * 2.5f) return true;
        }
        return false;
    }

    void Uklad()
    {
        var saG = BraxGui.BezpiecznyProstokat();
        int w = Screen.width, h = Screen.height, ver = BraxUstawienia.Wersja;
        bool chwyty = ring && walka.MaChwyty;
        bool krokiBoczne=ring&&walka.MaKrokiBoczne;
        bool odskok=ring&&walka.MaOdskok;
        bool unik = !ring && zawodnik && BraxObozWahadlo.Blisko(zawodnik.transform.position);
        bool comboWorki = !ring && zawodnik && zawodnik.Gotowy && zawodnik.HasClip("COMBO") && PrzyWorku();
        if (w == ukW && h == ukH && ver == ukWersja && saG == ukSafe && ring == ukRing && widoczny[Chwyt] == chwyty && widoczny[BokGora]==krokiBoczne && widoczny[Odskok]==odskok && unik == ukUnik && comboWorki == ukComboWorki) return;
        ukW = w; ukH = h; ukWersja = ver; ukSafe = saG; ukRing = ring; ukUnik = unik; ukComboWorki = comboWorki;
        var sa = new Rect(saG.x, h - saG.yMax, saG.width, saG.height);
        s = Mathf.Min(w, h);
        float k = BraxUstawienia.SkalaPrzyciskow, m = s * .045f, g = s * .018f * k, r = s * .062f * k, rm = r * .78f;
        var a = new Vector2(sa.xMax - m - r, sa.yMin + m + r);
        Ustaw(K2, a, r);
        Ustaw(K1, a + new Vector2(-(2f * r + g), 0f), r);
        Ustaw(P2, a + new Vector2(0f, 2f * r + g), r);
        Ustaw(P1, srodek[K1] + new Vector2(0f, 2f * r + g), r);
        Ustaw(Combo, srodek[K1] + new Vector2(-(r + g + rm), 0f), rm);
        Ustaw(Energia, srodek[P1] + new Vector2(-(r + g + rm), 0f), rm);
        Ustaw(Unik, srodek[P1] + new Vector2(0f, r + g + rm), rm);
        Ustaw(Odskok, srodek[P2] + new Vector2(0f, r + g + rm), rm);
        Ustaw(Garda, srodek[Combo] + new Vector2(-(2f * rm + g), 0f), rm);
        Ustaw(Dol, srodek[Garda] + new Vector2(0f, 2f * rm + g), rm);
        Ustaw(Chwyt, srodek[Garda] + new Vector2(-(2f * rm + g), 0f), rm);
        var l = new Vector2(sa.xMin + m + r, sa.yMin + m + r);
        Ustaw(Lewo, l, r);
        Ustaw(Prawo, l + new Vector2(2f * r + g, 0f), r);
        Ustaw(Bieg, l + new Vector2(0f, 4f * r + 2f*g), rm);
        Ustaw(BokGora,l+new Vector2(2f*r+g,2f*r+g),rm);
        Ustaw(BokDol,l+new Vector2(0f,2f*r+g),rm);
        for (int b = 0; b < Ile; b++) widoczny[b] = true;
        widoczny[Lewo] = widoczny[Prawo] = widoczny[Bieg] = ring;
        widoczny[BokGora]=widoczny[BokDol]=krokiBoczne;
        widoczny[Chwyt] = chwyty;
        widoczny[Odskok] = odskok;
        if (!ring)
        {
            widoczny[P2] = widoczny[Energia] = false;
            widoczny[Combo] = comboWorki;
            widoczny[Unik] = unik;
            Ustaw(Unik, srodek[P2] + new Vector2(0f, r + g + rm), rm);
            var cios = srodek[K2] + new Vector2(0f, 2f * r + g);
            Ustaw(P1, cios, r);
            Ustaw(Dol, srodek[K1] + new Vector2(0f, r + g + rm), rm);
            Ustaw(Garda, srodek[K1] - new Vector2(r + g + rm, 0f), rm);
            Ustaw(Combo, srodek[Garda] + new Vector2(0f, 2f * rm + g), rm);
        }
        if (ring && !walka.MaEnergie) widoczny[Energia] = false;
        if (ring && !walka.MaCombo) widoczny[Combo] = false;
    }

    void Ustaw(int b, Vector2 c, float r) { srodek[b] = c; promien[b] = r; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (Zaslona) { RysujZaslone(); return; }
        if (!aktywne) return;
        GUI.depth = 1;
        for (int b = 0; b < Ile; b++)
        {
            if (!widoczny[b]) continue;
            bool wc = palec[b] >= 0 || Time.unscaledTime < blysk[b];
            bool cios = b <= Energia || b == Chwyt;
            var c = new Vector2(srodek[b].x, Screen.height - srodek[b].y);
            BraxGui.PrzyciskKolowy(c, promien[b], null, wc, cios ? BraxGui.Trafienie : BraxGui.Akcent, .95f);
            var st = BraxGui.Styl(Mathf.RoundToInt(promien[b] * (Napisy[b].Length > 4 ? .34f : .5f)), true, TextAnchor.MiddleCenter);
            BraxGui.Napis(new Rect(c.x - promien[b], c.y - promien[b], promien[b] * 2f, promien[b] * 2f), Napisy[b], st, BraxGui.Biel);
        }
    }
}
