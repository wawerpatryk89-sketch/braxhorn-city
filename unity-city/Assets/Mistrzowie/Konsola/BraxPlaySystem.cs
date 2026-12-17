using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// MIASTO MISTRZÓW - BRAXHORN OS, the console's own system (owner 10.12.2026 05:14, his picture of the menu: "Tu masz menu
// konsoli, tak ma się wyświetlać i ma być wybór gry, wybierasz grę i automatycznie się gra włącza i na joysticku grasz";
// 05:15 "na telewizorze się będzie odpalała ta menu, jak włączysz konsolę. Wybierasz grę i się od razu gra załącza").
//   - switched on: the TV's picture opens from a line, the bull and BRAXHORN PLAY come up out of the dark, BRAXHORN OS loads;
//   - THE MENU as his picture: his header (the console, BRAXHORN OS V1.2.0, the bull and BRAXHORN PLAY, the status icons),
//     the five tabs (GRY, OSIĄGNIĘCIA, RANKINGI, ZAPISY, USTAWIENIA: the chosen one red and lit), the five games' cards with
//     his covers and their genre (the chosen one larger, its red frame glowing and pulsing), his footer (A WYBIERZ, B WSTECZ,
//     Y INFORMACJE O GRZE, X RANKINGI); the pad's left / right runs along the cards, up to the tabs;
//   - A on a game: its card fills the screen, a loading bar, and the game starts (owner: "się od razu gra załącza");
//     Y: the game's sheet (what it is, its buttons, its records); X: its rankings;
//   - in a game START pauses it (WZNÓW, OD NOWA, WYJDŹ DO MENU); at its end the results: won or not, the medal, the score
//     and the record, the achievements earned, ZAGRAJ PONOWNIE / MENU;
//   - OSIĄGNIĘCIA (four for each game), RANKINGI (each game's five best), ZAPISY (each game's progress, saved by itself),
//     USTAWIENIA (music, effects, difficulty, vibration) - all kept on the phone (the host saves Zapis()).
// The logic steps 60 times a second; the picture is drawn when the host asks (30 a second on the TV).
public sealed class BraxPlaySystem
{
    public readonly BraxPlayEkran ekran = new BraxPlayEkran();
    public readonly BraxPlayDzwiek dzwiek = new BraxPlayDzwiek();
    public readonly BraxPlayWejscie wej = new BraxPlayWejscie();
    public readonly Dictionary<string, BraxPlayObraz> obrazy = new Dictionary<string, BraxPlayObraz>();
    public readonly Dictionary<string, BraxPlayCzcionka> czcionki = new Dictionary<string, BraxPlayCzcionka>();
    public Action<float> wibracja;                           // the host's rumble (seconds)
    /// <summary>(owner 05:32 "taki filmik, jak się włącza. Jak PlayStation ... Z logiem Braxhorn ... Na początku ... I dopiero
    /// potem to menu"; 05:38 his BRAXHORN_PLAY_START, 6.4 s) its length when the host has the owner's start film (it plays it on
    /// the TV itself, its sound too, while the system waits - A skips it); 0: the system's own start.</summary>
    public float filmStartu;
    /// <summary>The console plays by itself (the previews; a demo): each game drives its own pad.</summary>
    public bool demo;
    public bool FilmTrwa => stan == Stan.Start && filmStartu > 0f && stanCzas < filmStartu;
    public bool ZmienilSieZapis;                             // the host saves Zapis() when set (and clears it)

    // ---- the games (owner's picture: his five covers in this order)
    public static readonly string[] Klucze = { "night_riders", "fighter", "speedway", "powerboat", "street_legends" };
    public static readonly string[] Tytuly = { "NIGHT RIDERS", "FIGHTER", "SPEEDWAY", "POWERBOAT", "STREET LEGENDS" };
    public static readonly string[] Gatunki = { "WYŚCIGI ULICZNE", "WALKI BOKS / MMA", "ŻUŻEL SPEEDWAY", "WYŚCIGI MOTORÓWEK", "BIJATYKA ULICZNA" };
    public static readonly uint[] Barwy = { 0xFFF03030u.ToAbgr(), 0xFFF03A2Au.ToAbgr(), 0xFFF2B21Eu.ToAbgr(), 0xFF22D8E8u.ToAbgr(), 0xFFB040F0u.ToAbgr() };
    public static readonly string[] OpisyGier =
    {
        "Nocne wyścigi ulicami Braxhorn City. Trzy okrążenia, pięciu rywali, ruch uliczny i czerwony most nad zatoką. Nitro na prostych, hamuj przed zakrętem, wygraj nocą.",
        "Boks i MMA w ringu Champion Arena. Pięciu rywali po kolei, trzy rundy po minucie, ciosy proste, sierpowe i podbródkowe, garda i uniki. Znokautuj mistrza.",
        "Żużel na owalu Braxhorn Dirt Arena. Czterech zawodników, cztery okrążenia, start spod taśmy, poślizg kontrolowany w łukach. Trzy biegi, punkty 3-2-1-0.",
        "Wyścigi motorówek po zatoce Braxhorn. Bramki z boi, fale i skocznie, rywale na wodzie, turbo na prostych. Trzy wyścigi do mistrzostwa zatoki.",
        "Bijatyka na ulicach Braxhorn. Trzy dzielnice, fale przeciwników i boss na końcu każdej. Ciosy, kopnięcia, skoki i cios specjalny. Oczyść miasto."
    };
    public static readonly string[][] Sterowanie =
    {
        new[] { "LR|SKRĘT", "A|GAZ", "B|HAMULEC", "X|NITRO" },
        new[] { "LR|RUCH", "A|PROSTY", "B|SIERPOWY", "Y|PODBRÓDKOWY", "X|GARDA" },
        new[] { "LR|KONTRA", "A|GAZ", "B|HAMULEC" },
        new[] { "LR|STER", "A|GAZ", "B|HAMULEC", "X|TURBO" },
        new[] { "DPAD|RUCH", "A|CIOS", "B|KOPNIĘCIE", "Y|SKOK", "X|SPECJAL" },
    };
    public static readonly string[][] Osiagniecia =
    {
        new[] { "PIERWSZA WYGRANA|Wygraj wyścig", "CZYSTA JAZDA|Wygraj bez kolizji", "NITRO|Odpal nitro 10 razy w wyścigu", "KRÓL NOCY|Wygraj na poziomie TRUDNY" },
        new[] { "NOKAUT|Wygraj przez nokaut", "PAS MISTRZA|Pokonaj mistrza (piąty rywal)", "NIETYKALNY|Wygraj rundę bez trafienia", "KOMBINACJA|5 ciosów z rzędu" },
        new[] { "PIERWSZY BIEG|Wygraj bieg", "KOMPLET|Wygraj wszystkie trzy biegi", "REKORD TORU|Okrążenie poniżej 14 s", "TWARDY ŻUŻLOWIEC|Wygraj na poziomie TRUDNY" },
        new[] { "PIERWSZA WODA|Wygraj wyścig", "MISTRZ ZATOKI|Wygraj mistrzostwo", "SKOCZEK|Skocz 10 razy", "ŻADNEJ BOI|Wyścig bez ominięcia bramki" },
        new[] { "ULICA|Ukończ pierwszą dzielnicę", "LEGENDA|Ukończ wszystkie dzielnice", "KOMBO|Kombinacja 10 ciosów", "BEZ STRAT|Pokonaj bossa bez utraty życia" },
    };

    // ---- what is kept (the host saves Zapis())
    public readonly int[][] rankingi = new int[5][];         // each game's five best
    public readonly bool[][] zdobyte = new bool[5][];        // its achievements
    public readonly int[] rozegrane = new int[5], wygrane = new int[5], etap = new int[5];
    public readonly float[] najlepszyCzas = new float[5];
    public int glosMuzyki = 7, glosEfektow = 9, trudnosc = 1; public bool wibracje = true;
    public int ostatniaGra = -1;

    // ---- the system's state
    enum Stan { Wylaczona, Start, Menu, Info, Ladowanie, Gra, Pauza, Wyniki }
    Stan stan = Stan.Wylaczona; float stanCzas, czas;
    int zakladka, karta, fokus;                               // fokus 0: the cards / the tab's content, 1: the tabs
    int wybor, wyborUst, rankingGry;
    float kartaAnim, zakladkaAnim; float[] kartaSkala = { 1f, 1f, 1f, 1f, 1f };
    BraxPlayGra gra; int graNr = -1;
#if UNITY_EDITOR || BRAX_PLAY_PREVIEW
    public BraxPlayGra GraTestu => gra;
    public string StanTestu => stan.ToString();
#endif
    readonly List<string> noweOsiagniecia = new List<string>();
    bool nowyRekord; int miejsceWRankingu;
    const float Krok_ = 1f / 60f; float akumulator;
    public bool Wlaczona => stan != Stan.Wylaczona;

    public BraxPlaySystem()
    {
        for (int i = 0; i < 5; i++) { rankingi[i] = new int[5]; zdobyte[i] = new bool[4]; }
    }

    // ================================================================ the host's side
    public void Wlacz() { if (stan == Stan.Wylaczona) { Ustaw(Stan.Start); if (filmStartu <= 0f) dzwiek.Graj(BraxPlayDzwiek.Wlaczenie, .9f); Glosnosci(); } }
    float menuWejscie = 1f;                                  // the menu fading in after the start
    public void Wylacz() { if (gra != null) { gra.Wyjdz(); gra = null; } dzwiek.Cisza(); dzwiek.Muzyka(-1); Ustaw(Stan.Wylaczona); }

    /// <summary>The host's frame: dt seconds, the pad's buttons and stick. Steps the logic in fixed 1/60 s steps.</summary>
    public void Klatka(float dt, int przyciski, float osX, float osY)
    {
        if (dt > .1f) dt = .1f;
        akumulator += dt;
        while (akumulator >= Krok_)
        {
            akumulator -= Krok_;
            wej.Krok(przyciski, osX, osY, Krok_);
            Logika(Krok_);
        }
    }

    // ================================================================ logic
    void Ustaw(Stan s) { stan = s; stanCzas = 0f; wybor = 0; }
    public void Wibruj(float s) { if (wibracje && wibracja != null) wibracja(s); }
    void Glosnosci() { dzwiek.glosnoscMuzyki = glosMuzyki / 10f * .75f; dzwiek.glosnoscEfektow = glosEfektow / 10f; }

    void Logika(float dt)
    {
        czas += dt; stanCzas += dt; menuWejscie = Math.Min(1f, menuWejscie + dt * 1.6f);
        kartaAnim += dt; zakladkaAnim = Math.Min(1f, zakladkaAnim + dt * 6f);
        for (int i = 0; i < 5; i++) kartaSkala[i] += ((i == karta && zakladka == 0 && fokus == 0 ? 1.06f : 1f) - kartaSkala[i]) * Math.Min(1f, dt * 14f);
        switch (stan)
        {
            case Stan.Start:
                if (stanCzas > (filmStartu > 0f ? filmStartu : 4.2f) || (stanCzas > 1.2f && (wej.Wcisnal(BraxPlayWejscie.A) || wej.Wcisnal(BraxPlayWejscie.Start)))) { Ustaw(Stan.Menu); menuWejscie = 0f; dzwiek.Muzyka(BraxPlayDzwiek.MuzykaMenu, .5f); }
                break;
            case Stan.Menu: Menu(); break;
            case Stan.Info:
                if (wej.Wcisnal(BraxPlayWejscie.B) || wej.Wcisnal(BraxPlayWejscie.Y)) { Ustaw(Stan.Menu); dzwiek.Graj(BraxPlayDzwiek.UiWstecz); }
                else if (wej.Wcisnal(BraxPlayWejscie.A)) Uruchom(karta);
                break;
            case Stan.Ladowanie:
                if (stanCzas >= 1.6f)
                {
                    gra = Nowa(graNr); gra.sys = this; gra.trudnosc = trudnosc; noweOsiagniecia.Clear();
                    gra.Zacznij(); Ustaw(Stan.Gra);
                }
                break;
            case Stan.Gra:
                if (wej.Wcisnal(BraxPlayWejscie.Start) || wej.Wcisnal(BraxPlayWejscie.Wstecz)) { Ustaw(Stan.Pauza); dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f); dzwiek.Cisza(); break; }
                gra.czas += dt; gra.Krok(dt, wej);
                if (gra.Koniec && stanCzas > .5f) Zakoncz();
                break;
            case Stan.Pauza:
                if (wej.Nawigacja(BraxPlayWejscie.Gora)) { wybor = (wybor + 2) % 3; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Nawigacja(BraxPlayWejscie.Dol)) { wybor = (wybor + 1) % 3; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Wcisnal(BraxPlayWejscie.Start) || wej.Wcisnal(BraxPlayWejscie.B) || (wej.Wcisnal(BraxPlayWejscie.A) && wybor == 0)) { stan = Stan.Gra; dzwiek.Graj(BraxPlayDzwiek.UiWstecz, .7f); }
                else if (wej.Wcisnal(BraxPlayWejscie.A) && wybor == 1) { gra.Wyjdz(); gra = null; Uruchom(graNr, true); }
                else if (wej.Wcisnal(BraxPlayWejscie.A) && wybor == 2) DoMenu();
                break;
            case Stan.Wyniki:
                if (stanCzas < .8f) break;
                if (wej.Nawigacja(BraxPlayWejscie.Lewo) || wej.Nawigacja(BraxPlayWejscie.Prawo)) { wybor = 1 - wybor; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Wcisnal(BraxPlayWejscie.A)) { if (wybor == 0) Uruchom(graNr, true); else DoMenu(); }
                else if (wej.Wcisnal(BraxPlayWejscie.B)) DoMenu();
                break;
        }
        // the game keeps moving behind the results (its last seconds), the menu's music back after a game
    }

    void DoMenu()
    {
        if (gra != null) { gra.Wyjdz(); gra = null; }
        dzwiek.Cisza(); dzwiek.Graj(BraxPlayDzwiek.UiWstecz); dzwiek.Muzyka(BraxPlayDzwiek.MuzykaMenu, .5f);
        Ustaw(Stan.Menu); zakladka = 0; fokus = 0;
    }

    void Menu()
    {
        int dl = 5;
        if (fokus == 1)
        {
            if (wej.Nawigacja(BraxPlayWejscie.Lewo)) { zakladka = (zakladka + dl - 1) % dl; zakladkaAnim = 0f; wybor = 0; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
            if (wej.Nawigacja(BraxPlayWejscie.Prawo)) { zakladka = (zakladka + 1) % dl; zakladkaAnim = 0f; wybor = 0; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
            if (wej.Wcisnal(BraxPlayWejscie.Dol) || wej.Wcisnal(BraxPlayWejscie.A)) { fokus = 0; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
            if (wej.Wcisnal(BraxPlayWejscie.B) && zakladka != 0) { zakladka = 0; fokus = 0; zakladkaAnim = 0f; dzwiek.Graj(BraxPlayDzwiek.UiWstecz); }
            return;
        }
        if (wej.Wcisnal(BraxPlayWejscie.Gora) && !(zakladka == 4 && wyborUst > 0) && !(zakladka == 2 && false)) { fokus = 1; dzwiek.Graj(BraxPlayDzwiek.UiRuch); return; }
        if (wej.Wcisnal(BraxPlayWejscie.B) && zakladka != 0) { zakladka = 0; zakladkaAnim = 0f; dzwiek.Graj(BraxPlayDzwiek.UiWstecz); return; }
        switch (zakladka)
        {
            case 0:                                                   // GRY
                if (wej.Nawigacja(BraxPlayWejscie.Lewo)) { karta = (karta + 4) % 5; kartaAnim = 0f; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Nawigacja(BraxPlayWejscie.Prawo)) { karta = (karta + 1) % 5; kartaAnim = 0f; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Wcisnal(BraxPlayWejscie.A)) Uruchom(karta);
                else if (wej.Wcisnal(BraxPlayWejscie.Y)) { Ustaw(Stan.Info); dzwiek.Graj(BraxPlayDzwiek.UiOk, .8f); }
                else if (wej.Wcisnal(BraxPlayWejscie.X)) { zakladka = 2; rankingGry = karta; zakladkaAnim = 0f; dzwiek.Graj(BraxPlayDzwiek.UiOk, .8f); }
                break;
            case 1: case 2: case 3:                                   // OSIĄGNIĘCIA, RANKINGI, ZAPISY: a game at a time
                if (wej.Nawigacja(BraxPlayWejscie.Lewo)) { rankingGry = (rankingGry + 4) % 5; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Nawigacja(BraxPlayWejscie.Prawo)) { rankingGry = (rankingGry + 1) % 5; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (zakladka == 3 && wej.Wcisnal(BraxPlayWejscie.A)) Uruchom(rankingGry);
                break;
            case 4:                                                   // USTAWIENIA
                if (wej.Nawigacja(BraxPlayWejscie.Dol)) { wyborUst = Math.Min(4, wyborUst + 1); dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                if (wej.Nawigacja(BraxPlayWejscie.Gora)) { if (wyborUst == 0) fokus = 1; else wyborUst--; dzwiek.Graj(BraxPlayDzwiek.UiRuch); }
                int d = wej.Nawigacja(BraxPlayWejscie.Prawo) || wej.Wcisnal(BraxPlayWejscie.A) ? 1 : wej.Nawigacja(BraxPlayWejscie.Lewo) ? -1 : 0;
                if (d != 0)
                {
                    if (wyborUst == 0) glosMuzyki = Math.Max(0, Math.Min(10, glosMuzyki + d));
                    else if (wyborUst == 1) glosEfektow = Math.Max(0, Math.Min(10, glosEfektow + d));
                    else if (wyborUst == 2) trudnosc = (trudnosc + 3 + d) % 3;
                    else if (wyborUst == 3) wibracje = !wibracje;
                    Glosnosci(); ZmienilSieZapis = true; dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f);
                    if (wyborUst == 3 && wibracje) Wibruj(.15f);
                }
                break;
        }
    }

    void Uruchom(int nr, bool odRazu = false)
    {
        graNr = nr; ostatniaGra = nr; Ustaw(Stan.Ladowanie);
        if (odRazu) stanCzas = .9f;
        dzwiek.Cisza(); dzwiek.Muzyka(-1); dzwiek.Graj(BraxPlayDzwiek.Start, .9f); Wibruj(.12f);
    }

    BraxPlayGra Nowa(int nr)
    {
        switch (nr)
        {
            case 0: return new BraxPlayNightRiders();
            case 1: return new BraxPlayFighter();
            case 2: return new BraxPlaySpeedway();
            case 3: return new BraxPlayPowerboat();
            default: return new BraxPlayStreetLegends();
        }
    }

    // the game's end: the rankings, the achievements, the save, the results screen
    void Zakoncz()
    {
        rozegrane[graNr]++; if (gra.Wygrana) wygrane[graNr]++;
        nowyRekord = false; miejsceWRankingu = 0;
        var r = rankingi[graNr];
        for (int i = 0; i < r.Length; i++)
            if (gra.Wynik > r[i])
            {
                for (int j = r.Length - 1; j > i; j--) r[j] = r[j - 1];
                r[i] = gra.Wynik; miejsceWRankingu = i + 1; nowyRekord = i == 0; break;
            }
        ZmienilSieZapis = true;
        Ustaw(Stan.Wyniki); wybor = 0;
        dzwiek.Graj(gra.Wygrana ? BraxPlayDzwiek.Meta : BraxPlayDzwiek.Porazka, .9f);
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaMenu, .35f);
    }

    /// <summary>A game earns achievement k (once): shown on the results screen, kept.</summary>
    public void Osiagniecie(int gra_, int k)
    {
        if (gra_ < 0 || gra_ >= 5 || k < 0 || k >= 4 || zdobyte[gra_][k]) return;
        zdobyte[gra_][k] = true; ZmienilSieZapis = true;
        noweOsiagniecia.Add(Osiagniecia[gra_][k].Split('|')[0]);
        dzwiek.Graj(BraxPlayDzwiek.Punkt, .8f);
    }
    public void Etap(int gra_, int e) { if (e > etap[gra_]) { etap[gra_] = e; ZmienilSieZapis = true; } }
    public void CzasNajlepszy(int gra_, float t) { if (t > 0f && (najlepszyCzas[gra_] <= 0f || t < najlepszyCzas[gra_])) { najlepszyCzas[gra_] = t; ZmienilSieZapis = true; } }

    // ================================================================ the save (key=value lines)
    public string Zapis()
    {
        var sb = new StringBuilder();
        sb.Append("wersja=1\n");
        for (int g = 0; g < 5; g++)
        {
            sb.Append("ranking").Append(g).Append('=').Append(string.Join(",", rankingi[g])).Append('\n');
            sb.Append("osiagniecia").Append(g).Append('=');
            for (int k = 0; k < 4; k++) sb.Append(zdobyte[g][k] ? '1' : '0');
            sb.Append('\n');
            sb.Append("gra").Append(g).Append('=').Append(rozegrane[g]).Append(',').Append(wygrane[g]).Append(',').Append(etap[g]).Append(',')
              .Append(najlepszyCzas[g].ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
        }
        sb.Append("ustawienia=").Append(glosMuzyki).Append(',').Append(glosEfektow).Append(',').Append(trudnosc).Append(',').Append(wibracje ? 1 : 0).Append(',').Append(ostatniaGra).Append('\n');
        return sb.ToString();
    }
    public void Wczytaj(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        try
        {
            foreach (var linia in s.Split('\n'))
            {
                int r = linia.IndexOf('='); if (r < 0) continue;
                string k = linia.Substring(0, r), v = linia.Substring(r + 1);
                var t = v.Split(',');
                if (k.StartsWith("ranking") && k.Length == 8) { int g = k[7] - '0'; for (int i = 0; i < 5 && i < t.Length; i++) rankingi[g][i] = int.Parse(t[i], CultureInfo.InvariantCulture); }
                else if (k.StartsWith("osiagniecia") && k.Length == 12) { int g = k[11] - '0'; for (int i = 0; i < 4 && i < v.Length; i++) zdobyte[g][i] = v[i] == '1'; }
                else if (k.StartsWith("gra") && k.Length == 4 && t.Length >= 4)
                {
                    int g = k[3] - '0'; rozegrane[g] = int.Parse(t[0], CultureInfo.InvariantCulture); wygrane[g] = int.Parse(t[1], CultureInfo.InvariantCulture);
                    etap[g] = int.Parse(t[2], CultureInfo.InvariantCulture); najlepszyCzas[g] = float.Parse(t[3], CultureInfo.InvariantCulture);
                }
                else if (k == "ustawienia" && t.Length >= 5)
                {
                    glosMuzyki = int.Parse(t[0], CultureInfo.InvariantCulture); glosEfektow = int.Parse(t[1], CultureInfo.InvariantCulture);
                    trudnosc = int.Parse(t[2], CultureInfo.InvariantCulture); wibracje = t[3] == "1"; ostatniaGra = int.Parse(t[4], CultureInfo.InvariantCulture);
                    if (ostatniaGra >= 0 && ostatniaGra < 5) karta = ostatniaGra;
                }
            }
        }
        catch (Exception) { }
        Glosnosci();
    }

    // ================================================================ drawing
    public BraxPlayCzcionka F(string n) => czcionki.TryGetValue(n, out var f) ? f : null;
    public BraxPlayObraz O(string n) => obrazy.TryGetValue(n, out var o) ? o : null;
    const float S = 960f / 1672f;                            // his picture -> the screen
    static readonly float[] KartaX = { 183, 518, 844, 1169, 1496 };
    static readonly float[,] ZakladkaX = { { 35, 345 }, { 350, 675 }, { 680, 1000 }, { 1005, 1320 }, { 1325, 1645 } };
    static readonly string[] Zakladki = { "GRY", "OSIĄGNIĘCIA", "RANKINGI", "ZAPISY", "USTAWIENIA" };
    static readonly string[] IkonyZakladek = { "ikona_gry", "ikona_osiagniecia", "ikona_rankingi", "ikona_zapisy", "ikona_ustawienia" };
    static readonly uint Bialy = 0xFFFFFFFFu, Czerwony = 0xFF2A2AF0u, CzerwonyJasny = 0xFF4A4AFFu, Stalowy = 0xFFCCB49Fu;

    public void Rysuj()
    {
        var e = ekran; e.ox = e.oy = 0f; e.BezKlipu();
        switch (stan)
        {
            case Stan.Wylaczona: e.Czysc(0xFF000000u); break;
            case Stan.Start: if (filmStartu > 0f) e.Czysc(0xFF000000u); else RysujStart(e); break;
            case Stan.Menu: RysujMenu(e); if (menuWejscie < 1f) e.Przyciemnij(1f - BraxPlayGra.Wygladz(menuWejscie)); break;
            case Stan.Info: RysujMenu(e); RysujInfo(e); break;
            case Stan.Ladowanie: RysujLadowanie(e); break;
            case Stan.Gra: gra.Rysuj(e); e.ox = e.oy = 0f; e.BezKlipu(); break;
            case Stan.Pauza: gra.Rysuj(e); e.ox = e.oy = 0f; e.BezKlipu(); RysujPauze(e); break;
            case Stan.Wyniki: gra.Rysuj(e); e.ox = e.oy = 0f; e.BezKlipu(); RysujWyniki(e); break;
        }
    }

    // ---- switched on: the picture opens from a line, the bull out of the dark, BRAXHORN OS loading
    void RysujStart(BraxPlayEkran e)
    {
        e.Czysc(0xFF000000u);
        float t = stanCzas;
        if (t < .35f)
        {
            float k = t / .35f; float h = Math.Max(2f, BraxPlayEkran.H * k * k);
            e.Prost(0, BraxPlayEkran.H * .5f - h * .5f, BraxPlayEkran.W, h, BraxPlayEkran.C(200, 210, 230, (int)(255 * (1 - k * .8f))));
            return;
        }
        var tlo = O("tlo_menu"); if (tlo != null) e.Obraz(tlo, 0, 0, BraxPlayGra.Ogr((t - .4f) / 1.2f, 0f, 1f) * .55f);
        var nag = O("naglowek");
        if (nag != null)
        {
            float a = BraxPlayGra.Wygladz((t - .6f) / 1.1f), sk = 1.75f + .12f * (1 - a);
            float sx = 276f, sw = 410f, w = sw * sk, h = nag.h * sk;
            e.Blask(480, 250, 330, BraxPlayEkran.C(220, 20, 30, (int)(120 * a)), 1f, .55f);
            e.ObrazSkala(nag, sx, 0, sw, nag.h, 480 - w * .5f, 250 - h * .55f, w, h, a);
        }
        var f = F("sb22"); var fm = F("sb14");
        float b = BraxPlayGra.Wygladz((t - 1.6f) / .6f);
        if (f != null && b > 0f) f.Pisz(e, "BRAXHORN OS  V1.2.0", 480, 352, BraxPlayEkran.Alfa(Bialy, b * .9f), 1f, 0, 3f);
        if (b > 0f)
        {
            float p = BraxPlayGra.Ogr((t - 1.8f) / 2.2f, 0f, 1f);
            e.Zaokr(330, 392, 300, 6, 3, BraxPlayEkran.C(40, 44, 56, (int)(255 * b)));
            e.Zaokr(330, 392, 300 * p, 6, 3, BraxPlayEkran.Alfa(Czerwony, b));
            e.Blask(330 + 300 * p, 395, 26, BraxPlayEkran.C(255, 60, 60, (int)(200 * b)));
            if (fm != null) fm.Pisz(e, p < 1f ? "URUCHAMIANIE SYSTEMU..." : "NACIŚNIJ A", 480, 410, BraxPlayEkran.C(160, 170, 190, (int)(220 * b)), 1f, 0, 2f);
        }
    }

    // ---- the menu (his picture)
    void RysujMenu(BraxPlayEkran e)
    {
        var tlo = O("tlo_menu"); if (tlo != null) e.Obraz(tlo, 0, 0); else e.GradientV(0, 0, 960, 540, 0xFF120D0Au, 0xFF060404u);
        // the tabs
        var f = F("sb22");
        for (int i = 0; i < 5; i++)
        {
            float x0 = ZakladkaX[i, 0] * S, x1 = ZakladkaX[i, 1] * S, y0 = 105f, y1 = 146f, sk = 9f;
            bool akt = i == zakladka, fok = fokus == 1 && akt;
            if (akt)
            {
                float puls = .75f + .25f * (float)Math.Sin(czas * 3.2f);
                e.Poswiata(x0 + 4, y0, x1 - x0 - 4, y1 - y0, 8, fok ? 16 : 11, BraxPlayEkran.C(255, 40, 40, (int)((fok ? 170 : 120) * puls)));
                e.Czworokat(x0 + sk, y0, x1, y0, x1 - sk, y1, x0, y1, BraxPlayEkran.C(255, 70, 70));
                e.Czworokat(x0 + sk + 1.5f, y0 + 1.5f, x1 - 1.5f, y0 + 1.5f, x1 - sk - 1.5f, y1 - 1.5f, x0 + 1.5f, y1 - 1.5f, BraxPlayEkran.C(150, 12, 20));
                e.Czworokat(x0 + sk + 2.5f, y0 + 2.5f, x1 - 2.5f, y0 + 2.5f, x1 - sk - 1f, y0 + (y1 - y0) * .55f, x0 + 1.5f + sk * .45f, y0 + (y1 - y0) * .55f, BraxPlayEkran.C(220, 30, 40, 160));
            }
            else
            {
                e.Czworokat(x0 + sk, y0, x1, y0, x1 - sk, y1, x0, y1, BraxPlayEkran.C(84, 94, 112, 230));
                e.Czworokat(x0 + sk + 1.2f, y0 + 1.2f, x1 - 1.2f, y0 + 1.2f, x1 - sk - 1.2f, y1 - 1.2f, x0 + 1.2f, y1 - 1.2f, BraxPlayEkran.C(16, 19, 26));
                e.Czworokat(x0 + sk + 2f, y0 + 2f, x1 - 2f, y0 + 2f, x1 - sk - 1f, y0 + (y1 - y0) * .5f, x0 + 1.5f + sk * .5f, y0 + (y1 - y0) * .5f, BraxPlayEkran.C(40, 45, 56, 150));
            }
            var ik = O(IkonyZakladek[i]);
            float tw = f != null ? f.Szerokosc(Zakladki[i]) : 60f, calosc = tw + 30f, sx = (x0 + x1) * .5f - calosc * .5f;
            if (ik != null) e.ObrazSkala(ik, 0, 0, ik.w, ik.h, sx, 112, 26, 26, 1f, Bialy, true);
            if (f != null) f.Pisz(e, Zakladki[i], sx + 32, 113, Bialy);
        }
        // the content
        float wjazd = BraxPlayGra.Wygladz(zakladkaAnim);
        switch (zakladka)
        {
            case 0: RysujKarty(e, wjazd); break;
            case 1: RysujOsiagniecia(e, wjazd); break;
            case 2: RysujRankingi(e, wjazd); break;
            case 3: RysujZapisy(e, wjazd); break;
            default: RysujUstawienia(e, wjazd); break;
        }
        var nag = O("naglowek"); if (nag != null) e.Obraz(nag, 0, 0);
        var st = O("stopka"); if (st != null) e.Obraz(st, 0, BraxPlayEkran.H - st.h);
    }

    void RysujKarty(BraxPlayEkran e, float wjazd)
    {
        for (int k = 0; k < 5; k++) { int i = (k + karta + 1) % 5; if (i != karta) Karta(e, i, wjazd); }
        Karta(e, karta, wjazd);
    }

    void Karta(BraxPlayEkran e, int i, float wjazd)
    {
        bool wyb = i == karta && fokus == 0;
        float s = kartaSkala[i], cx = KartaX[i] * S, cy = 307f + (1 - wjazd) * 30f, w = 178f * s, h = 268f * s;
        float x = cx - w * .5f, y = cy - h * .5f;
        if (wyb)
        {
            float puls = .7f + .3f * (float)Math.Sin(czas * 4f);
            e.Poswiata(x, y, w, h, 11, 22, BraxPlayEkran.C(255, 30, 30, (int)(200 * puls)));
            e.Zaokr(x - 1, y - 1, w + 2, h + 2, 12, BraxPlayEkran.C(255, 60, 60), 3.2f);
        }
        else
        {
            e.Poswiata(x, y, w, h, 10, 8, BraxPlayEkran.C(60, 110, 170, 60));
            e.Zaokr(x - .5f, y - .5f, w + 1, h + 1, 11, BraxPlayEkran.C(170, 190, 215, 190), 1.6f);
        }
        e.Zaokr(x + 1.5f, y + 1.5f, w - 3, h - 3, 10, BraxPlayEkran.C(9, 11, 16));
        var ok = O("okladka_" + Klucze[i]); var pd = O("podpis_" + Klucze[i]);
        float aw = w - 9f * s, ah = aw * 377f / 296f, ax = x + 4.5f * s, ay = y + 4.5f * s;
        if (ok != null) e.ObrazW(ok, ax, ay, aw, ah, wyb ? 1f : .92f);
        else { e.GradientV(ax, ay, aw, ah, Barwy[i], 0xFF101010u); }
        e.Prost(ax, ay + ah, aw, 1.4f, wyb ? BraxPlayEkran.C(255, 70, 70, 200) : BraxPlayEkran.C(120, 135, 160, 150));
        float py = ay + ah + 2f, ph = y + h - 4f - py;
        if (pd != null) e.ObrazW(pd, ax, py + (ph - aw * pd.h / pd.w) * .5f, aw, aw * pd.h / pd.w);
        else { var f = F("sb18"); if (f != null) f.Pisz(e, Gatunki[i], cx, py + 8, Bialy, 1f, 0); }
        if (!wyb) e.Zaokr(x + 1.5f, y + 1.5f, w - 3, h - 3, 10, BraxPlayEkran.C(0, 0, 0, 38));
    }

    // a dark glass panel for the tabs' contents
    void Panel(BraxPlayEkran e, float x, float y, float w, float h, float wjazd)
    {
        y += (1 - wjazd) * 24f;
        e.Poswiata(x, y, w, h, 12, 10, BraxPlayEkran.C(50, 90, 150, 50));
        e.Zaokr(x, y, w, h, 12, BraxPlayEkran.C(130, 150, 180, 160), 1.4f);
        e.Zaokr(x + 1.4f, y + 1.4f, w - 2.8f, h - 2.8f, 11, BraxPlayEkran.C(10, 13, 19, 235));
        e.GradientV(x + 3, y + 3, w - 6, 40, BraxPlayEkran.C(255, 255, 255, 14), BraxPlayEkran.C(255, 255, 255, 0));
    }
    // a game chooser row in a panel: < COVER TITLE >
    void WyborGry(BraxPlayEkran e, float x, float y, float w)
    {
        var f = F("bi28"); var ok = O("okladka_" + Klucze[rankingGry]);
        if (ok != null) e.ObrazSkala(ok, 0, ok.h * .02f, ok.w, ok.w * .62f, x, y, 92, 57);
        if (f != null) { f.Pisz(e, Tytuly[rankingGry], x + 106, y + 6, Barwy[rankingGry]); }
        var fm = F("sb18"); if (fm != null) fm.Pisz(e, Gatunki[rankingGry] + "", x + 106, y + 36, BraxPlayEkran.C(170, 180, 200));
        if (fm != null) fm.Pisz(e, "<  " + (rankingGry + 1) + " / 5  >", x + w - 10, y + 20, BraxPlayEkran.C(200, 210, 230), 1f, 1);
    }

    void RysujOsiagniecia(BraxPlayEkran e, float wjazd)
    {
        Panel(e, 40, 168, 880, 284, wjazd); float oy = (1 - wjazd) * 24f;
        WyborGry(e, 62, 180 + oy, 836);
        var f = F("sb22"); var fm = F("sb18");
        for (int k = 0; k < 4; k++)
        {
            var t = Osiagniecia[rankingGry][k].Split('|'); bool ma = zdobyte[rankingGry][k];
            float x = 62 + (k % 2) * 422, y = 254 + (k / 2) * 92 + oy;
            e.Zaokr(x, y, 410, 80, 10, ma ? BraxPlayEkran.C(60, 40, 10, 230) : BraxPlayEkran.C(22, 26, 34, 230));
            e.Zaokr(x, y, 410, 80, 10, ma ? BraxPlayEkran.C(240, 190, 60) : BraxPlayEkran.C(70, 78, 92), 1.4f);
            // the trophy: gold when earned
            uint zl = ma ? BraxPlayEkran.C(250, 200, 60) : BraxPlayEkran.C(80, 86, 98);
            e.Elipsa(x + 40, y + 34, 15, 13, zl); e.Prost(x + 36, y + 44, 8, 12, zl); e.Prost(x + 29, y + 55, 22, 5, zl);
            if (ma) e.Blask(x + 40, y + 36, 30, BraxPlayEkran.C(255, 200, 80, 90));
            if (f != null) f.Pisz(e, t[0], x + 74, y + 14, ma ? BraxPlayEkran.C(255, 230, 160) : BraxPlayEkran.C(200, 206, 218));
            if (fm != null) fm.Pisz(e, t[1], x + 74, y + 44, BraxPlayEkran.C(150, 160, 178));
            if (fm != null) fm.Pisz(e, ma ? "ZDOBYTE" : "ZABLOKOWANE", x + 398, y + 14, ma ? BraxPlayEkran.C(250, 200, 60) : BraxPlayEkran.C(110, 118, 132), 1f, 1);
        }
    }

    void RysujRankingi(BraxPlayEkran e, float wjazd)
    {
        Panel(e, 40, 168, 880, 284, wjazd); float oy = (1 - wjazd) * 24f;
        WyborGry(e, 62, 180 + oy, 836);
        var f = F("sb22"); var fd = F("bi28");
        var r = rankingi[rankingGry];
        for (int i = 0; i < 5; i++)
        {
            float y = 250 + i * 38 + oy;
            e.Zaokr(62, y, 836, 32, 8, i == 0 ? BraxPlayEkran.C(70, 14, 18, 230) : BraxPlayEkran.C(20, 24, 32, 220));
            uint mc = i == 0 ? BraxPlayEkran.C(250, 200, 60) : i == 1 ? BraxPlayEkran.C(200, 206, 218) : i == 2 ? BraxPlayEkran.C(205, 127, 50) : BraxPlayEkran.C(120, 128, 142);
            if (fd != null) fd.Pisz(e, (i + 1) + ".", 84, y + 1, mc);
            if (f != null) f.Pisz(e, r[i] > 0 ? "GRACZ BRAXHORN" : "---", 140, y + 4, r[i] > 0 ? Bialy : BraxPlayEkran.C(90, 96, 110));
            if (fd != null) fd.Pisz(e, r[i] > 0 ? r[i].ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") : "0", 876, y + 1, mc, 1f, 1);
        }
    }

    void RysujZapisy(BraxPlayEkran e, float wjazd)
    {
        Panel(e, 40, 168, 880, 284, wjazd); float oy = (1 - wjazd) * 24f;
        WyborGry(e, 62, 180 + oy, 836);
        var f = F("sb22"); var fm = F("sb18"); var fd = F("bi44");
        int g = rankingGry;
        string[] etykiety = { "ROZEGRANE", "WYGRANE", "POSTĘP", "NAJLEPSZY CZAS" };
        string[] wartosci = { rozegrane[g].ToString(), wygrane[g].ToString(), EtapOpis(g), najlepszyCzas[g] > 0 ? BraxPlayGra.Czas(najlepszyCzas[g]) : "--:--" };
        for (int k = 0; k < 4; k++)
        {
            float x = 62 + k * 211, y = 256 + oy;
            e.Zaokr(x, y, 199, 110, 10, BraxPlayEkran.C(20, 24, 32, 230)); e.Zaokr(x, y, 199, 110, 10, BraxPlayEkran.C(70, 78, 92), 1.2f);
            if (fm != null) fm.Pisz(e, etykiety[k], x + 100, y + 14, BraxPlayEkran.C(150, 160, 178), 1f, 0);
            if (fd != null) fd.Pisz(e, wartosci[k], x + 100, y + 42, k == 2 ? Barwy[g] : Bialy, k == 2 ? .7f : 1f, 0);
        }
        if (f != null) f.Pisz(e, "AUTOZAPIS  •  zapis po każdej grze na tym telefonie", 62, 384 + oy, BraxPlayEkran.C(150, 160, 178));
        if (fm != null) fm.Pisz(e, "A  KONTYNUUJ GRĘ", 898, 386 + oy, BraxPlayEkran.C(90, 230, 110), 1f, 1);
    }
    string EtapOpis(int g)
    {
        int s = etap[g];
        switch (g)
        {
            case 1: return "RYWAL " + Math.Min(5, s + 1) + "/5";
            case 2: return "BIEG " + Math.Min(3, s + 1) + "/3";
            case 3: return "WYŚCIG " + Math.Min(3, s + 1) + "/3";
            case 4: return "DZIELNICA " + Math.Min(3, s + 1) + "/3";
            default: return wygrane[g] > 0 ? "MISTRZ" : "START";
        }
    }

    void RysujUstawienia(BraxPlayEkran e, float wjazd)
    {
        Panel(e, 40, 168, 880, 284, wjazd); float oy = (1 - wjazd) * 24f;
        var f = F("sb22"); var fd = F("bi28");
        string[] nazwy = { "GŁOŚNOŚĆ MUZYKI", "GŁOŚNOŚĆ EFEKTÓW", "POZIOM TRUDNOŚCI", "WIBRACJE PADA", "JĘZYK" };
        string[] trud = { "ŁATWY", "NORMALNY", "TRUDNY" };
        for (int k = 0; k < 5; k++)
        {
            float y = 184 + k * 52 + oy; bool akt = wyborUst == k && fokus == 0;
            e.Zaokr(62, y, 836, 44, 9, akt ? BraxPlayEkran.C(80, 14, 20, 235) : BraxPlayEkran.C(20, 24, 32, 220));
            if (akt) e.Zaokr(62, y, 836, 44, 9, BraxPlayEkran.C(255, 60, 60), 1.6f);
            if (f != null) f.Pisz(e, nazwy[k], 84, y + 10, Bialy);
            if (k <= 1)
            {
                int v = k == 0 ? glosMuzyki : glosEfektow;
                for (int s = 0; s < 10; s++) e.Zaokr(560 + s * 30, y + 14, 24, 16, 3, s < v ? BraxPlayEkran.C(240, 40, 40) : BraxPlayEkran.C(50, 56, 68));
            }
            else if (fd != null) fd.Pisz(e, k == 2 ? "<  " + trud[trudnosc] + "  >" : k == 3 ? "<  " + (wibracje ? "WŁĄCZONE" : "WYŁĄCZONE") + "  >" : "POLSKI", 876, y + 6, k == 4 ? BraxPlayEkran.C(150, 160, 178) : Bialy, 1f, 1);
        }
    }

    // ---- Y: the game's sheet over the menu
    void RysujInfo(BraxPlayEkran e)
    {
        float a = BraxPlayGra.Wygladz(stanCzas / .25f);
        e.Przyciemnij(.55f * a);
        float x = 120, y = 120 + (1 - a) * 30f, w = 720, h = 330; int g = karta;
        e.Poswiata(x, y, w, h, 14, 20, BraxPlayEkran.C(255, 30, 30, (int)(110 * a)));
        e.Zaokr(x, y, w, h, 14, BraxPlayEkran.C(255, 60, 60), 2f);
        e.Zaokr(x + 2, y + 2, w - 4, h - 4, 13, BraxPlayEkran.C(9, 11, 16, 250));
        var ok = O("okladka_" + Klucze[g]); if (ok != null) e.ObrazW(ok, x + 18, y + 18, 232, 232 * ok.h / ok.w);
        var ft = F("bi44"); var f = F("sb22"); var fm = F("sb18");
        if (ft != null) ft.PiszCien(e, Tytuly[g], x + 272, y + 16, Barwy[g]);
        if (fm != null) fm.Pisz(e, Gatunki[g], x + 274, y + 66, BraxPlayEkran.C(170, 180, 200));
        if (f != null) Akapit(e, f, OpisyGier[g], x + 274, y + 92, w - 300, BraxPlayEkran.C(225, 230, 240));
        float sy = y + 222;
        foreach (var s in Sterowanie[g])
        {
            var p = s.Split('|');
            float bx = x + 274 + Array.IndexOf(Sterowanie[g], s) % 3 * 145, by = sy + Array.IndexOf(Sterowanie[g], s) / 3 * 34;
            Przycisk(e, p[0], bx + 13, by + 13);
            if (fm != null) fm.Pisz(e, p[1], bx + (p[0].Length > 1 ? 46 : 32), by + 4, Bialy);
        }
        if (fm != null)
        {
            fm.Pisz(e, "REKORD: " + rankingi[g][0] + "   •   ROZEGRANE: " + rozegrane[g], x + 274, y + h - 30, BraxPlayEkran.C(150, 160, 178));
            Przycisk(e, "A", x + w - 168, y + h - 22); fm.Pisz(e, "GRAJ", x + w - 150, y + h - 31, Bialy);
            Przycisk(e, "B", x + w - 88, y + h - 22); fm.Pisz(e, "WSTECZ", x + w - 70, y + h - 31, Bialy);
        }
    }
    /// <summary>A pad button's coloured ring with its letter (A green, B red, X blue, Y yellow), else a dark key.</summary>
    public void Przycisk(BraxPlayEkran e, string l, float cx, float cy, float r = 12f)
    {
        uint c = l == "A" ? BraxPlayEkran.C(60, 220, 90) : l == "B" ? BraxPlayEkran.C(240, 60, 60) : l == "X" ? BraxPlayEkran.C(60, 150, 255) : l == "Y" ? BraxPlayEkran.C(250, 200, 40) : BraxPlayEkran.C(200, 206, 218);
        var f = F("sb18");
        if (l == "LR" || l == "DPAD")
        {
            // the pad's cross: a dark key, its arms, the arrows lit
            e.Zaokr(cx - r, cy - r, r * 2.6f, r * 2, 6, BraxPlayEkran.C(40, 46, 58)); e.Zaokr(cx - r, cy - r, r * 2.6f, r * 2, 6, c, 1.4f);
            float mx = cx + r * .3f;
            e.Trojkat(mx - r * .95f, cy, mx - r * .35f, cy - r * .45f, mx - r * .35f, cy + r * .45f, c);
            e.Trojkat(mx + r * .95f, cy, mx + r * .35f, cy - r * .45f, mx + r * .35f, cy + r * .45f, c);
            if (l == "DPAD") { e.Trojkat(mx, cy - r * .85f, mx - r * .4f, cy - r * .3f, mx + r * .4f, cy - r * .3f, c); e.Trojkat(mx, cy + r * .85f, mx - r * .4f, cy + r * .3f, mx + r * .4f, cy + r * .3f, c); }
            return;
        }
        if (l.Length == 1)
        {
            e.Kolo(cx, cy, r, c); e.Kolo(cx, cy, r - 2.2f, BraxPlayEkran.C(12, 14, 20));
            if (f != null) f.Pisz(e, l, cx, cy - 10, c, 1f, 0);
        }
        else
        {
            float w = f != null ? f.Szerokosc(l) + 14 : 40; e.Zaokr(cx - r, cy - r, w, r * 2, 6, BraxPlayEkran.C(40, 46, 58)); e.Zaokr(cx - r, cy - r, w, r * 2, 6, c, 1.4f);
            if (f != null) f.Pisz(e, l, cx - r + w * .5f, cy - 10, c, 1f, 0);
        }
    }
    /// <summary>Wrapped text in a column w px wide; returns its height.</summary>
    public float Akapit(BraxPlayEkran e, BraxPlayCzcionka f, string tekst, float x, float y, float w, uint c, float odstep = 1.2f)
    {
        var slowa = tekst.Split(' '); string linia = ""; float yy = y;
        foreach (var s in slowa)
        {
            string proba = linia.Length == 0 ? s : linia + " " + s;
            if (f.Szerokosc(proba) > w && linia.Length > 0) { f.Pisz(e, linia, x, yy, c); yy += f.rozmiar * odstep; linia = s; }
            else linia = proba;
        }
        if (linia.Length > 0) { f.Pisz(e, linia, x, yy, c); yy += f.rozmiar * odstep; }
        return yy - y;
    }

    // ---- A: the card fills the screen, loading
    void RysujLadowanie(BraxPlayEkran e)
    {
        float t = stanCzas, k = BraxPlayGra.Wygladz(t / .55f);
        RysujMenu(e);
        var ok = O("okladka_" + Klucze[graNr]);
        float cx = KartaX[graNr] * S, cw = 178f, ch = 268f;
        float w = Lerp(cw, 960f * 1.08f, k), h = Lerp(ch, 960f * 1.08f * 377f / 296f, k), x = Lerp(cx - cw * .5f, 480 - w * .5f, k), y = Lerp(307 - ch * .5f, 270 - h * .42f, k);
        e.Przyciemnij(.6f * k);
        if (ok != null) e.ObrazW(ok, x, y, w, h);
        float b = BraxPlayGra.Wygladz((t - .5f) / .4f);
        if (b > 0f)
        {
            e.Przyciemnij(.45f * b);
            e.GradientV(0, 380, 960, 160, BraxPlayEkran.C(0, 0, 0, 0), BraxPlayEkran.C(0, 0, 0, (int)(230 * b)));
            var f = F("sb22"); var ft = F("bi44");
            if (ft != null) ft.PiszCien(e, Tytuly[graNr], 480, 418, BraxPlayEkran.Alfa(Barwy[graNr], b), 1f, 0);
            float p = BraxPlayGra.Ogr((t - .7f) / .85f, 0f, 1f);
            e.Zaokr(300, 476, 360, 6, 3, BraxPlayEkran.C(50, 54, 66, (int)(255 * b)));
            e.Zaokr(300, 476, 360 * p, 6, 3, BraxPlayEkran.Alfa(Barwy[graNr], b));
            if (f != null) f.Pisz(e, "ŁADOWANIE...", 480, 488, BraxPlayEkran.C(200, 206, 218, (int)(255 * b)), 1f, 0, 3f);
        }
        if (t > 1.45f) e.Przyciemnij(Math.Min(1f, (t - 1.45f) / .15f));
    }
    static float Lerp(float a, float b, float t) => a + (b - a) * t;

    // ---- START in a game
    void RysujPauze(BraxPlayEkran e)
    {
        e.Przyciemnij(.6f);
        float x = 330, y = 150, w = 300, h = 250;
        e.Poswiata(x, y, w, h, 14, 18, BraxPlayEkran.C(255, 30, 30, 90));
        e.Zaokr(x, y, w, h, 14, BraxPlayEkran.C(255, 60, 60), 2f); e.Zaokr(x + 2, y + 2, w - 4, h - 4, 13, BraxPlayEkran.C(9, 11, 16, 245));
        var ft = F("bi44"); var f = F("sb22");
        if (ft != null) ft.Pisz(e, "PAUZA", 480, y + 16, Bialy, 1f, 0);
        string[] opcje = { "WZNÓW", "ZACZNIJ OD NOWA", "WYJDŹ DO MENU" };
        for (int i = 0; i < 3; i++)
        {
            float yy = y + 86 + i * 50; bool akt = i == wybor;
            e.Zaokr(x + 24, yy, w - 48, 40, 9, akt ? BraxPlayEkran.C(170, 16, 24) : BraxPlayEkran.C(24, 28, 36));
            if (akt) e.Zaokr(x + 24, yy, w - 48, 40, 9, BraxPlayEkran.C(255, 80, 80), 1.5f);
            if (f != null) f.Pisz(e, opcje[i], 480, yy + 8, Bialy, 1f, 0);
        }
    }

    // ---- the game's end
    void RysujWyniki(BraxPlayEkran e)
    {
        float a = BraxPlayGra.Wygladz(stanCzas / .5f);
        e.Przyciemnij(.62f * a);
        float x = 190, y = 70 + (1 - a) * 40f, w = 580, h = 400; int g = graNr; bool won = gra.Wygrana;
        e.Poswiata(x, y, w, h, 16, 24, won ? BraxPlayEkran.C(255, 190, 40, (int)(120 * a)) : BraxPlayEkran.C(255, 40, 40, (int)(90 * a)));
        e.Zaokr(x, y, w, h, 16, won ? BraxPlayEkran.C(255, 200, 60) : BraxPlayEkran.C(255, 60, 60), 2f);
        e.Zaokr(x + 2, y + 2, w - 4, h - 4, 15, BraxPlayEkran.C(9, 11, 16, 248));
        var ok = O("okladka_" + Klucze[g]); if (ok != null) e.ObrazSkala(ok, 0, ok.h * .5f, ok.w, ok.w * .3f, x + 2, y + 2, w - 4, (w - 4) * .3f, .4f);   // the cover's scene (not its title) behind the line
        e.GradientV(x + 2, y + 2 + (w - 4) * .15f, w - 4, (w - 4) * .15f + 2, BraxPlayEkran.C(9, 11, 16, 0), BraxPlayEkran.C(9, 11, 16, 248));
        var ft = F("bi72"); var fs = F("bi44"); var f = F("sb22"); var fm = F("sb18");
        if (ft != null) ft.PiszCien(e, won ? "WYGRANA!" : "KONIEC GRY", 480, y + 30, won ? BraxPlayEkran.C(255, 210, 70) : BraxPlayEkran.C(255, 80, 80), 1f, 0, 3f);
        if (f != null) f.Pisz(e, Tytuly[g] + "  •  " + gra.Opis, 480, y + 116, BraxPlayEkran.C(225, 230, 240), 1f, 0);
        // the medal
        if (gra.Medal > 0)
        {
            uint mc = gra.Medal == 3 ? BraxPlayEkran.C(250, 200, 60) : gra.Medal == 2 ? BraxPlayEkran.C(205, 212, 225) : BraxPlayEkran.C(205, 127, 50);
            float mx = x + 96, my = y + 205, puls = 1f + .04f * (float)Math.Sin(czas * 5f);
            e.Czworokat(mx - 16, my - 52, mx - 4, my - 52, mx + 6, my - 20, mx - 6, my - 20, BraxPlayEkran.C(200, 30, 40));
            e.Czworokat(mx + 4, my - 52, mx + 16, my - 52, mx + 6, my - 20, mx - 6, my - 20, BraxPlayEkran.C(150, 20, 30));
            e.Blask(mx, my, 70 * puls, BraxPlayEkran.Alfa(mc, .45f));
            e.Kolo(mx, my, 30 * puls, mc); e.Kolo(mx, my, 23 * puls, BraxPlayEkran.Jasniej(mc, .8f));
            if (fs != null) fs.Pisz(e, gra.Medal == 3 ? "1" : gra.Medal == 2 ? "2" : "3", mx, my - 25, BraxPlayEkran.Jasniej(mc, 1.25f), 1f, 0);
        }
        if (fm != null) fm.Pisz(e, "WYNIK", x + 330, y + 160, BraxPlayEkran.C(150, 160, 178), 1f, 0);
        if (fs != null) fs.Pisz(e, gra.Wynik.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " "), x + 330, y + 180, Bialy, 1f, 0);
        if (nowyRekord && f != null) { float p = .7f + .3f * (float)Math.Sin(czas * 7f); f.Pisz(e, "NOWY REKORD!", x + 330, y + 236, BraxPlayEkran.C(255, 210, 70, (int)(255 * p)), 1f, 0); }
        else if (miejsceWRankingu > 0 && f != null) f.Pisz(e, miejsceWRankingu + ". MIEJSCE W RANKINGU", x + 330, y + 236, BraxPlayEkran.C(200, 206, 218), 1f, 0);
        else if (fm != null) fm.Pisz(e, "REKORD: " + rankingi[g][0], x + 330, y + 238, BraxPlayEkran.C(150, 160, 178), 1f, 0);
        float oy = y + 276;
        foreach (var n in noweOsiagniecia)
        {
            if (oy > y + 300) break;
            e.Zaokr(x + 60, oy, w - 120, 28, 8, BraxPlayEkran.C(60, 40, 10, 230));
            if (fm != null) fm.Pisz(e, "OSIĄGNIĘCIE: " + n, 480, oy + 4, BraxPlayEkran.C(255, 215, 100), 1f, 0);
            oy += 32;
        }
        string[] opcje = { "ZAGRAJ PONOWNIE", "MENU" };
        for (int i = 0; i < 2; i++)
        {
            float bx = x + 60 + i * 240, by = y + h - 62; bool akt = i == wybor;
            e.Zaokr(bx, by, 220, 42, 10, akt ? BraxPlayEkran.C(170, 16, 24) : BraxPlayEkran.C(24, 28, 36));
            if (akt) e.Zaokr(bx, by, 220, 42, 10, BraxPlayEkran.C(255, 80, 80), 1.6f);
            if (f != null) f.Pisz(e, opcje[i], bx + 110, by + 9, Bialy, 1f, 0);
        }
    }

    /// <summary>The results screen is shown for the game just ended: its new achievements are cleared when a game starts.</summary>
    public void NowaGraOsiagniecia() => noweOsiagniecia.Clear();
}

static class BraxPlayBarwa
{
    /// <summary>0xAARRGGBB (as written) to the screen's 0xAABBGGRR.</summary>
    public static uint ToAbgr(this uint argb) => (argb & 0xFF00FF00u) | (argb >> 16 & 0xFFu) | (argb & 0xFFu) << 16;
}
