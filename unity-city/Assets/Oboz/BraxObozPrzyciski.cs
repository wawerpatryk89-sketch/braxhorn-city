using UnityEngine;

// OBÓZ — PRZYCISKI WALKI Z ARENY NA TELEFONIE (właściciel 1.12, 18:54: „nawet nie wstawili zawodnika, który ma wszystkie
// ciosy dostosowane, żeby można było na worku trenować”). Ten sam zestaw co w Arenie: P1, P2, K1, K2, COMBO, ENERGIA,
// UNIK, GARDA, DÓŁ (+ ODSKOK zamiast podwójnego „wstecz”); w ringu dodatkowo ◀ ▶, BIEG i CHWYT jak w Arenie.
// Obsługa z Input.touches (każdy palec osobno, jak BraxTouchControls), IMGUI tylko rysuje. Dotyk na przycisku nie
// przesuwa kamery ani joysticka (BraxTouchControls.PunktZajety), a stare CIOS / KOP / SKOK są ukryte (WlasneCiosy).
public sealed class BraxObozPrzyciski : MonoBehaviour
{
    public const int P1 = 0, P2 = 1, K1 = 2, K2 = 3, Combo = 4, Energia = 5, Unik = 6, Odskok = 7, Garda = 8, Dol = 9,
        Lewo = 10, Prawo = 11, Bieg = 12, Chwyt = 13, Ile = 14;
    static readonly string[] Napisy = { "P1", "P2", "K1", "K2", "COMBO", "ENERGIA", "UNIK", "ODSKOK", "GARDA", "DÓŁ", "◀", "▶", "BIEG", "CHWYT" };
    static BraxObozPrzyciski inst;

    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;
    public BraxObozPlanHud plan;

    readonly Vector2[] srodek = new Vector2[Ile];      // ekran, y w górę
    readonly float[] promien = new float[Ile];
    readonly bool[] widoczny = new bool[Ile];
    readonly int[] palec = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
    readonly float[] blysk = new float[Ile];
    int ukW, ukH, ukWersja = -1; Rect ukSafe; bool ukRing;
    float s;
    bool aktywne, ring;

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
        if (BraxMinigra.Trwa) return true;
        if (plan && plan.Zajmuje(p)) return true;
        if (!(walka && walka.Aktywna) && (BraxDotyk.W(p, BraxStatystykiHud.Obszar) || BraxDotyk.W(p, BraxStatystykiHud.ObszarPanelu))) return true;
        if (walka && walka.Aktywna && walka.Zajmuje(p)) return true;
        return aktywne && Trafia(p) >= 0;
    }

    bool PieszoBezPojazdu => gracz && gracz.ready && !gracz.Paused && !gracz.vessel && !gracz.seat && !gracz.autoGracza;

    void Update()
    {
        ring = walka && walka.Aktywna;
        bool wolny = zawodnik && zawodnik.Gotowy && !zawodnik.WRingu && PieszoBezPojazdu;
        bool teraz = (ring && gracz && !gracz.Paused && !walka.WynikNaEkranie) || wolny;
        if (BraxEkranStartowy.Czeka || BraxMinigra.Trwa) teraz = false;
        if (teraz != aktywne) { aktywne = teraz; if (!teraz) Puszczone(); }
        BraxTouchControls.WlasneCiosy = aktywne || ring;
        BraxTouchControls.BezJoysticka = ring;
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
            case P1: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Punch); break;
            case P2: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Heavy); break;
            case K1: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Kick); break;
            case K2: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.HeavyKick); break;
            case Combo: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Combo); break;
            case Energia: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Energy); break;
            case Unik: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Evade); break;
            case Odskok: zawodnik.Przycisk(Braxhorn.Arena.Domain.FightButton.Retreat); break;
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

    void Uklad()
    {
        var saG = BraxGui.BezpiecznyProstokat();
        int w = Screen.width, h = Screen.height, ver = BraxUstawienia.Wersja;
        bool chwyty = ring && walka.MaChwyty;
        if (w == ukW && h == ukH && ver == ukWersja && saG == ukSafe && ring == ukRing && widoczny[Chwyt] == chwyty) return;
        ukW = w; ukH = h; ukWersja = ver; ukSafe = saG; ukRing = ring;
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
        Ustaw(Bieg, l + new Vector2(0f, 2f * r + g), rm);
        for (int b = 0; b < Ile; b++) widoczny[b] = true;
        widoczny[Lewo] = widoczny[Prawo] = widoczny[Bieg] = ring;
        widoczny[Chwyt] = chwyty;
        widoczny[Odskok] = !ring;          // w ringu odskok = dwa razy szybko „wstecz” (jak w Arenie)
        if (ring && !walka.MaEnergie) widoczny[Energia] = false;
        if (ring && !walka.MaCombo) widoczny[Combo] = false;
    }

    void Ustaw(int b, Vector2 c, float r) { srodek[b] = c; promien[b] = r; }

    void OnGUI()
    {
        if (!aktywne || Event.current.type != EventType.Repaint) return;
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
