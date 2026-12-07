using System;
using System.Collections.Generic;
using UnityEngine;

// MIASTO MISTRZÓW 5.12 — ZDRAPKI LOTOTO (owner: "automaty i Lotto mógłbyś zrobić jeszcze prawdziwą rozgrywkę"). The draws of
// LOTOTO BRAX CASH are twice a week; a real kolektura sells scratch cards too - a game played at once, with a finger. Opened
// from the coupon at the kolektura (ZDRAPKI), over the whole screen like the coupon:
//  - three cards: SZCZĘŚLIWA 7 (5 zł, top 25 000), ZŁOTY SKARB (10 zł, top 100 000), BRAX MILIONER (20 zł, top 1 000 000);
//    paid from the player's wallet (BraxPortfel), a win paid into it;
//  - the card's nine fields under a silver layer: the finger scratches it off (the layer's own pixels cleared round the
//    finger, along its path), ODKRYJ WSZYSTKO scratches the rest; THREE EQUAL AMOUNTS win that amount;
//  - the outcome is drawn when the card is bought, by the card's own table (one card in three wins something, 56-57 % of the
//    stakes back - as the real scratch cards), then the nine amounts are laid to show it (a losing card never has three
//    equal ones, a winning one has exactly three of its prize and at most two of any other);
//  - the scratching's sound, the win's bells; closing the card early pays what it holds (the prize is the card's).
public sealed class BraxChampionsZdrapka : MonoBehaviour
{
    public sealed class Rodzaj
    {
        public string nazwa; public int cena; public Color tlo, akcent;
        public int[] wygrane; public int[] co;                  // the prizes and one card in co[k] wins wygrane[k]
        public int[] mylace;                                    // the amounts printed on the losing fields
    }
    public static readonly Rodzaj[] Rodzaje =
    {
        new Rodzaj { nazwa = "SZCZĘŚLIWA 7", cena = 5, tlo = new Color(.72f, .05f, .08f), akcent = new Color(1f, .83f, .25f),
                     wygrane = new[] { 5, 10, 20, 50, 100, 500, 1000, 25000 }, co = new[] { 5, 12, 40, 200, 800, 10000, 40000, 500000 },
                     mylace = new[] { 5, 10, 20, 50, 100, 500, 1000, 25000 } },
        new Rodzaj { nazwa = "ZŁOTY SKARB", cena = 10, tlo = new Color(.10f, .18f, .42f), akcent = new Color(1f, .78f, .20f),
                     wygrane = new[] { 10, 20, 50, 100, 500, 1000, 100000 }, co = new[] { 5, 12, 50, 200, 2000, 10000, 1000000 },
                     mylace = new[] { 10, 20, 50, 100, 500, 1000, 5000, 100000 } },
        new Rodzaj { nazwa = "BRAX MILIONER", cena = 20, tlo = new Color(.06f, .06f, .07f), akcent = new Color(.95f, .77f, .33f),
                     wygrane = new[] { 20, 50, 100, 500, 1000, 10000, 1000000 }, co = new[] { 5, 15, 60, 400, 2000, 50000, 2000000 },
                     mylace = new[] { 20, 50, 100, 500, 1000, 10000, 100000, 1000000 } },
    };
    /// <summary>The prize of a card drawn by u (0..1, uniform): its table's band, 0 = no win.</summary>
    public static int Losuj(Rodzaj r, double u)
    {
        double p = 0.0;
        for (int k = r.wygrane.Length - 1; k >= 0; k--) { p += 1.0 / r.co[k]; if (u < p) return r.wygrane[k]; }
        return 0;
    }
    /// <summary>The nine amounts for a prize (0: none three times; else exactly three of it and at most two of any other).</summary>
    public static int[] Pola(Rodzaj r, int wygrana, System.Random los)
    {
        var o = new int[9]; var ile = new Dictionary<int, int>();
        var miejsca = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
        if (wygrana > 0) for (int k = 0; k < 3; k++) { int j = los.Next(miejsca.Count); o[miejsca[j]] = wygrana; miejsca.RemoveAt(j); }
        foreach (int m in miejsca)
        {
            int v; int proby = 0;
            do { v = r.mylace[los.Next(r.mylace.Length)]; proby++; }
            while ((v == wygrana || (ile.TryGetValue(v, out int c) && c >= 2)) && proby < 200);
            o[m] = v; ile[v] = (ile.TryGetValue(v, out int c2) ? c2 : 0) + 1;
        }
        return o;
    }

    static BraxChampionsZdrapka inst;
    public static bool Otwarta => inst && inst.otwarta;
    bool otwarta, pauza, wynikPokazany; int rodzaj = -1, wygrana; int[] pola;
    Texture2D warstwa; Color32[] px; int zdrapane; bool brudna; Vector2 ostatni; bool ciagnie; float dzwiekDo;
    readonly System.Random los = new System.Random(Environment.TickCount);
    GUIStyle sTyt, sNum, sMaly, sBtn; float styleS = -1f;
    const int TexW = 288, TexH = 288, Pedzel = 15;
    static readonly Color Tlo = new Color(.02f, .03f, .08f, .95f), Zielony = new Color(.10f, .55f, .28f);

    public static void Otworz()
    {
        if (!inst) { var g = new GameObject("LOTOTO zdrapki (cały ekran)"); DontDestroyOnLoad(g); inst = g.AddComponent<BraxChampionsZdrapka>(); }
        if (inst.otwarta) return;
        inst.otwarta = true; inst.rodzaj = -1; inst.Pauza(true);
        Debug.Log("LOTOTO_ZDRAPKA otwarte");
    }
    void Zamknij()
    {
        if (!otwarta) return;
        if (rodzaj >= 0 && !wynikPokazany) Odkryj();          // the card's prize is paid even if it was not scratched to the end
        otwarta = false; ciagnie = false; Pauza(false);
        BraxChampionsKasynoDzwieki.Petla(transform, BraxChampionsKasynoDzwieki.P.Zdrapka, false);
    }
    // the same pause as the coupon's (the touch controls stop reading fingers while it is open)
    void Pauza(bool on)
    {
        if (pauza == on) return;
        pauza = on;
        var tc = FindAnyObjectByType<BraxTouchControls>();
        if (tc && tc.Gracz) { tc.Pauza(on); if (on) Input.simulateMouseWithTouches = true; return; }
        var p = FindAnyObjectByType<BraxGymPlayer>();
        if (p) p.SendMessage("Command", "pause", SendMessageOptions.DontRequireReceiver);
    }

    void Kup(int k)
    {
        var r = Rodzaje[k];
        if (!BraxPortfel.Zaplac(r.cena, "zdrapka · " + r.nazwa)) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Blad, .7f); return; }
        BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Kasa, .8f);          // 7.12 the till
        rodzaj = k; wygrana = Losuj(r, los.NextDouble()); pola = Pola(r, wygrana, los); wynikPokazany = false;
        if (!warstwa) { warstwa = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { name = "zdrapka warstwa", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; px = new Color32[TexW * TexH]; }
        // the silver layer: a brushed silver with BRAXHORN's diagonal stripes
        for (int y = 0; y < TexH; y++)
            for (int x = 0; x < TexW; x++)
            {
                float n = (float)los.NextDouble() * .06f, pas = ((x + y) / 18) % 2 == 0 ? .03f : 0f;
                byte v = (byte)(255f * Mathf.Clamp01(.70f + n + pas)); px[y * TexW + x] = new Color32(v, v, (byte)Mathf.Min(255, v + 6), 255);
            }
        warstwa.SetPixels32(px); warstwa.Apply(false); zdrapane = 0; brudna = false;
        Debug.Log("LOTOTO_ZDRAPKA kupiona " + r.nazwa + " " + r.cena + " zł");
    }
    // the finger's path over the layer: a round brush every few pixels from the last point
    void Zdrap(Vector2 a, Vector2 b)
    {
        float d = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(d / (Pedzel * .4f)));
        for (int i = 0; i <= n; i++)
        {
            var c = Vector2.Lerp(a, b, i / (float)n); int cx = Mathf.RoundToInt(c.x), cy = Mathf.RoundToInt(c.y);
            for (int y = cy - Pedzel; y <= cy + Pedzel; y++)
            {
                if (y < 0 || y >= TexH) continue;
                for (int x = cx - Pedzel; x <= cx + Pedzel; x++)
                {
                    if (x < 0 || x >= TexW) continue;
                    int dx = x - cx, dy = y - cy; if (dx * dx + dy * dy > Pedzel * Pedzel) continue;
                    int j = y * TexW + x; if (px[j].a == 0) continue;
                    px[j].a = 0; zdrapane++; brudna = true;
                }
            }
        }
        if (zdrapane > TexW * TexH * .82f) Odkryj();
    }
    void Odkryj()
    {
        if (rodzaj < 0 || wynikPokazany) return;
        for (int j = 0; j < px.Length; j++) px[j].a = 0;
        brudna = true; wynikPokazany = true; ciagnie = false;
        BraxChampionsKasynoDzwieki.Petla(transform, BraxChampionsKasynoDzwieki.P.Zdrapka, false);
        var r = Rodzaje[rodzaj];
        if (wygrana > 0)
        {
            BraxPortfel.Wplac(wygrana, "zdrapka · " + r.nazwa + " · wygrana");
            BraxChampionsKasynoDzwieki.Ekran(wygrana >= r.cena * 20 ? BraxChampionsKasynoDzwieki.D.WygranaDuza : BraxChampionsKasynoDzwieki.D.Wygrana);
            BraxChampionsGry.Pokaz(r.nazwa + " · TRZY RAZY " + BraxPortfel.Kwota(wygrana) + " · WYGRANA!", 3.5f);
        }
        else { BraxChampionsGry.Pokaz(r.nazwa + " · TYM RAZEM BEZ WYGRANEJ", 2.4f); BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Przegrana, .5f); }
        Debug.Log("LOTOTO_ZDRAPKA " + r.nazwa + " wygrana " + wygrana);
    }

    void Update()
    {
        if (!otwarta) return;
        var kam = Camera.main; if (kam) transform.position = kam.transform.position;     // its sounds at the player's ears
        if (Input.GetKeyDown(KeyCode.Escape)) Zamknij();
        bool skrobie = ciagnie && Time.unscaledTime < dzwiekDo;
        BraxChampionsKasynoDzwieki.Petla(transform, BraxChampionsKasynoDzwieki.P.Zdrapka, skrobie, .8f);
    }

    void Style(float s)
    {
        if (Mathf.Approximately(styleS, s) && sNum != null) return;
        styleS = s;
        sNum = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(s * .040f) };
        sTyt = new GUIStyle(sNum) { fontSize = Mathf.RoundToInt(s * .050f) };
        sMaly = new GUIStyle(sNum) { fontSize = Mathf.RoundToInt(s * .024f) };
        sBtn = new GUIStyle(sNum) { fontSize = Mathf.RoundToInt(s * .028f), wordWrap = true };
    }
    static void Pole(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
    static void Napis(Rect r, string t, GUIStyle st, Color c) { st.normal.textColor = c; GUI.Label(r, t, st); }
    bool Przycisk(Rect r, string t, Color tlo, Color tekst, bool aktywny = true)
    {
        Pole(r, aktywny ? tlo : new Color(tlo.r * .5f + .25f, tlo.g * .5f + .25f, tlo.b * .5f + .25f, tlo.a));
        Napis(r, t, sBtn, tekst);
        if (!aktywny || Event.current.type != EventType.MouseUp || !r.Contains(Event.current.mousePosition)) return false;
        BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Klik, .7f);          // 7.12 the buttons click
        return true;
    }

    void OnGUI()
    {
        if (!otwarta) return;
        GUI.depth = -26;
        float s = Mathf.Min(Screen.width, Screen.height); Style(s);
        Pole(new Rect(0, 0, Screen.width, Screen.height), Tlo);
        var safe = Screen.safeArea; safe.y = Screen.height - safe.yMax;
        float H = safe.height * .94f, Wk = H * .64f;
        var karta = new Rect(safe.x + (safe.width - Wk - s * .34f) * .5f, safe.y + (safe.height - H) * .5f, Wk, H);
        // the right column: the three cards to buy, ODKRYJ WSZYSTKO, ZAMKNIJ
        float bx = karta.xMax + s * .04f, bw = Mathf.Min(s * .30f, safe.xMax - bx - s * .02f), bh = H * .12f, by = karta.y + H * .03f, gap = H * .03f;
        bool gra = rodzaj >= 0 && !wynikPokazany;
        for (int k = 0; k < Rodzaje.Length; k++)
        {
            var r = Rodzaje[k];
            if (Przycisk(new Rect(bx, by, bw, bh), r.nazwa + " · " + r.cena + " ZŁ", r.tlo, r.akcent, !gra)) Kup(k);
            by += bh + gap;
        }
        if (Przycisk(new Rect(bx, by, bw, bh), "ODKRYJ WSZYSTKO", Zielony, Color.white, gra)) Odkryj();
        by += bh + gap;
        if (Przycisk(new Rect(bx, by, bw, bh), "ZAMKNIJ", new Color(.20f, .22f, .28f), Color.white)) { Zamknij(); return; }
        // the card
        var rd = rodzaj >= 0 ? Rodzaje[rodzaj] : Rodzaje[0];
        Pole(new Rect(karta.x + s * .008f, karta.y + s * .010f, karta.width, karta.height), new Color(0, 0, 0, .45f));
        Pole(karta, rodzaj >= 0 ? rd.tlo : new Color(.16f, .17f, .22f));
        Pole(new Rect(karta.x + s * .012f, karta.y + s * .012f, karta.width - s * .024f, s * .006f), rd.akcent);
        Napis(new Rect(karta.x, karta.y + H * .03f, karta.width, H * .09f), rodzaj >= 0 ? rd.nazwa : "ZDRAPKI LOTOTO", sTyt, rd.akcent);
        Napis(new Rect(karta.x, karta.y + H * .12f, karta.width, H * .05f), rodzaj >= 0 ? "ZNAJDŹ 3 TAKIE SAME KWOTY" : "WYBIERZ ZDRAPKĘ", sMaly, Color.white);
        var pole = new Rect(karta.x + karta.width * .08f, karta.y + H * .20f, karta.width * .84f, karta.width * .84f);
        if (rodzaj >= 0)
        {
            Pole(pole, new Color(.98f, .96f, .90f));
            float c = pole.width / 3f;
            for (int k = 0; k < 9; k++)
            {
                var r = new Rect(pole.x + (k % 3) * c, pole.y + (k / 3) * c, c, c);
                bool tr = wynikPokazany && wygrana > 0 && pola[k] == wygrana;
                if (tr) Pole(new Rect(r.x + c * .05f, r.y + c * .05f, c * .9f, c * .9f), new Color(rd.akcent.r, rd.akcent.g, rd.akcent.b, .55f));
                Napis(r, BraxPortfel.Kwota(pola[k]).Replace(" zł", ""), sNum, tr ? rd.tlo : new Color(.12f, .12f, .14f));
            }
            if (warstwa) { if (brudna) { warstwa.SetPixels32(px); warstwa.Apply(false); brudna = false; } GUI.DrawTexture(pole, warstwa); }
            // the finger on the layer
            var e = Event.current;
            if (!wynikPokazany && e.isMouse && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                var m = e.mousePosition;
                if (pole.Contains(m))
                {
                    var t = new Vector2((m.x - pole.x) / pole.width * TexW, (1f - (m.y - pole.y) / pole.height) * TexH);
                    Zdrap(ciagnie && e.type == EventType.MouseDrag ? ostatni : t, t);
                    ostatni = t; ciagnie = true; dzwiekDo = Time.unscaledTime + .12f;
                }
            }
            if (e.type == EventType.MouseUp) ciagnie = false;
            string wynik = !wynikPokazany ? "ZDRAPUJ PALCEM" : wygrana > 0 ? "WYGRANA " + BraxPortfel.Kwota(wygrana) : "BEZ WYGRANEJ";
            Napis(new Rect(karta.x, pole.yMax + H * .03f, karta.width, H * .07f), wynik, sTyt, wynikPokazany && wygrana > 0 ? rd.akcent : Color.white);
            Napis(new Rect(karta.x, karta.yMax - H * .09f, karta.width, H * .06f), "NAJWYŻSZA WYGRANA " + BraxPortfel.Kwota(rd.wygrane[rd.wygrane.Length - 1]) + " · CENA " + rd.cena + " ZŁ", sMaly, rd.akcent);
        }
        else
        {
            for (int k = 0; k < Rodzaje.Length; k++)
            {
                var r = Rodzaje[k]; var w = new Rect(pole.x, pole.y + k * pole.height * .34f, pole.width, pole.height * .30f);
                Pole(w, r.tlo); Pole(new Rect(w.x, w.yMax - s * .005f, w.width, s * .005f), r.akcent);
                Napis(new Rect(w.x, w.y, w.width, w.height * .55f), r.nazwa + " · " + r.cena + " ZŁ", sBtn, r.akcent);
                Napis(new Rect(w.x, w.y + w.height * .5f, w.width, w.height * .45f), "DO " + BraxPortfel.Kwota(r.wygrane[r.wygrane.Length - 1]), sMaly, Color.white);
            }
        }
        if (Event.current.isMouse) Event.current.Use();
    }
}
