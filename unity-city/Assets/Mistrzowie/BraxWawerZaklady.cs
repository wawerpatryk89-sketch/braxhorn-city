using System;
using System.Globalization;
using System.Security.Cryptography;
using UnityEngine;

// ID jest przypisany do siatki modelu, niezależnie od boksu i wyniku pokazu.
// Kolory w sRGB odpowiadają opaskom na ogonach w pliku Wawer_Pokaz.glb.
internal struct BraxWawerByk
{
    public readonly string Imie, Kolor, Opis;
    public readonly Color Znacznik, Akcent;

    BraxWawerByk(string imie, string kolor, int r, int g, int b)
    {
        Imie = imie;
        Kolor = kolor;
        Opis = imie + " · " + kolor;
        Znacznik = new Color(r / 255f, g / 255f, b / 255f, 1f);
        // Tylko tekst na ciemnym tle ma jaśniejszy odcień.
        Akcent = new Color(.32f + .68f * Znacznik.r, .32f + .68f * Znacznik.g, .32f + .68f * Znacznik.b, 1f);
    }

    static readonly BraxWawerByk[] Stado = {
        default(BraxWawerByk),
        new BraxWawerByk("Grom", "żółty", 233, 188, 33),
        new BraxWawerByk("Tajfun", "niebieski", 35, 140, 224),
        new BraxWawerByk("Żar", "czerwony", 211, 56, 48)
    };
    public static BraxWawerByk Dla(int id) => Stado[id];
}

// Jedna runda na żywo. Wspólny portfel miasta, wyłącznie wirtualne środki.
// Sterownik przydziela zwycięzcę do szkieletu wykonującego powalenie dopiero po zamknięciu kuponu.
public sealed class BraxWawerZaklady
{
    static string Klucz => BraxPortfel.Zamrozone ? "Braxhorn.Mistrzowie.Rodeo.Test.v1" : "Braxhorn.Mistrzowie.Rodeo.Zaklad.v1";
    static readonly int[] Stawki = { 100, 500, 1000, 5000 };
    static readonly string[] Kwoty = { "100 zł", "500 zł", "1 000 zł", "5 000 zł" };
    static readonly Color Tlo = Kolor(22,22,23), Tekst = Kolor(253,243,220), Zloto = Kolor(213,165,85),
        Kafel = Kolor(44,43,42), Szary = Kolor(195,190,181), Blad = Kolor(255,142,122);
    static Color Kolor(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);

    static BraxWawerZaklady aktywne;
    public bool Otwarty { get; private set; }
    public bool Gotowy { get; private set; }
    bool termin, potwierdzenie, start, wOperacji;
    int a, b, wybor, indeks, zwyciezca, naliczone;
    int palec = -1, dotyk, klik = -1;
    float doStartu, odblokuj, doKonca;
    string problem = "", wynik = "", komunikat = "";
    BraxTouchControls sterowanie;
    int Stawka => Stawki[indeks];

    static bool Para(int p, int q) => p >= 1 && p <= 3 && q >= 1 && q <= 3 && p != q;
    public static int Losuj(int nrA, int nrB)
    {
        if (!Para(nrA,nrB)) return 0;
        // Jeden bit, obie strony mają identyczną szansę. Nie używamy kolejności ani wartości stawki.
        try
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var bit = new byte[1];
                rng.GetBytes(bit);
                return (bit[0] & 1) == 0 ? nrA : nrB;
            }
        }
        catch (NotSupportedException) { }
        catch (CryptographicException) { }
        return UnityEngine.Random.Range(0,2) == 0 ? nrA : nrB;
    }

    // Każdy wpis kuponu jest zapisywany razem ze zmianą salda przez BraxPortfel.Zapisz.
    // Stan 0 = obciążenie przed pomyślnym uruchomieniem pokazu. Stan 1 = trwa pokaz.
    string Kupon(int stan) => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}",
        stan, a, b, wybor, zwyciezca, naliczone);

    public void Wczytaj()
    {
        if (aktywne != null || wOperacji) return;
        string zapis = PlayerPrefs.GetString(Klucz, "");
        if (zapis.Length == 0) return;
        string[] q = zapis.Split('|');
        var pola = new int[6];
        bool ok = q.Length == pola.Length;
        for (int i = 0; ok && i < pola.Length; i++)
            ok = int.TryParse(q[i], NumberStyles.None, CultureInfo.InvariantCulture, out pola[i]);
        if (!ok || pola[0] > 1 || !Para(pola[1],pola[2]) ||
            (pola[3] != pola[1] && pola[3] != pola[2]) || (pola[4] != pola[1] && pola[4] != pola[2]) ||
            Array.IndexOf(Stawki, pola[5]) < 0)
        {
            Debug.LogError("Rodeo Wawer • nieprawidłowy zapis zakładu. Wstrzymano obstawianie.");
            return;
        }
        a = pola[1]; b = pola[2]; wybor = pola[3]; zwyciezca = pola[4]; naliczone = pola[5];
        aktywne = this;
        start = pola[0] == 1;
        if (start) Rozlicz(); else Anuluj();
    }

    public void Otworz(int nrA, int nrB, bool kalendarz, int oknoSekund = 30)
    {
        if (aktywne != null || wOperacji || !Para(nrA,nrB)) return;
        aktywne = this;
        a = nrA; b = nrB; indeks = 0; wybor = zwyciezca = naliczone = 0;
        start = Gotowy = potwierdzenie = false;
        termin = kalendarz; doStartu = Mathf.Clamp(oknoSekund, 0, 30); Otwarty = true; doKonca = 0f;
        problem = ""; dotyk = 0; palec = -1;
        odblokuj = Time.unscaledTime + .18f;
        // HUD Androida wyłącza emulację myszy. Na czas kuponu zatrzymaj joystick,
        // aby dotyk wyboru nie obrócił kamery i nie uruchomił akcji w świecie.
        var hud = UnityEngine.Object.FindAnyObjectByType<BraxTouchControls>();
        if (hud && hud.isActiveAndEnabled && !BraxTouchControls.Qa)
        {
            sterowanie = hud;
            if (hud.Gracz) hud.Gracz.MoveInput("0,0");
            hud.enabled = false;
        }
    }

    void ZamknijPanel()
    {
        Otwarty = Gotowy = potwierdzenie = false; palec = -1;
        PrzywrocSterowanie();
    }

    void PrzywrocSterowanie()
    {
        if (sterowanie) sterowanie.enabled = true;
        sterowanie = null;
    }

    public void TerminNadszedl()
    {
        if (!Otwarty || !termin || wOperacji) return;
        doStartu = 0f;
        if (!Gotowy) BezZakladu();
    }

    public void Krok(bool pauza, bool przyTrybunach)
    {
        if (pauza) { palec = -1; return; }
        if (doKonca > 0f) doKonca -= Time.unscaledDeltaTime;
        if (!Otwarty || wOperacji) return;
        if (termin)
        {
            doStartu = Mathf.Max(0f, doStartu - Time.unscaledDeltaTime);
            if (doStartu <= 0f) { TerminNadszedl(); return; }
        }
        if (Gotowy && termin && wybor == 0) return;
        if (!przyTrybunach || Input.GetKeyDown(KeyCode.Escape))
        {
            if (termin) BezZakladu();
            else Anuluj();
            return;
        }
        if ((Gotowy && !termin) || Input.simulateMouseWithTouches) return;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began && palec < 0)
            {
                palec = t.fingerId;
                dotyk = Trafiony(t.position);
            }
            else if (t.fingerId == palec && (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled))
            {
                palec = -1;
                if (t.phase == TouchPhase.Ended && dotyk != 0 && dotyk == Trafiony(t.position))
                    Kliknij(dotyk);
                break;
            }
        }
        if (Input.touchCount == 0) palec = -1;
    }

    void BezZakladu()
    {
        wybor = 0;
        potwierdzenie = false;
        Gotowy = true;
        if (termin) PrzywrocSterowanie();
    }

    bool MoznaPostawic => BraxPortfel.Stac(Stawka) && (BraxPortfel.Zamrozone || BraxPortfel.Stan <= long.MaxValue - Stawka) &&
        PlayerPrefs.GetString(Klucz, "").Length == 0;

    public int Zamknij()
    {
        if (aktywne != this || wOperacji || !Otwarty || !Gotowy) return 0;
        wOperacji = true;
        try
        {
            Gotowy = false;
            if (wybor != 0)
            {
                if (!potwierdzenie || !MoznaPostawic)
                {
                    potwierdzenie = false;
                    problem = "Sprawdź saldo i wybierz stawkę ponownie";
                    return 0;
                }
                naliczone = Stawka;
            }
            zwyciezca = Losuj(a,b);
            if (naliczone > 0)
            {
                PlayerPrefs.SetString(Klucz, Kupon(0));
                if (!BraxPortfel.Zaplac(naliczone, "Rodeo Wawer • zakład • " + BraxWawerByk.Dla(wybor).Opis))
                {
                    PlayerPrefs.DeleteKey(Klucz); PlayerPrefs.Save();
                    zwyciezca = naliczone = 0; potwierdzenie = false;
                    problem = "Brak środków. Wybierz niższą stawkę";
                    return 0;
                }
            }
            ZamknijPanel();
            return zwyciezca;
        }
        finally { wOperacji = false; }
    }

    public void Wystartowal()
    {
        if (aktywne != this || wOperacji || Otwarty || start || zwyciezca == 0) return;
        start = true;
        if (naliczone > 0) PlayerPrefs.SetString(Klucz, Kupon(1));
        PlayerPrefs.Save();
    }

    public void Rozlicz()
    {
        if (aktywne != this || wOperacji || !start || zwyciezca == 0) return;
        wOperacji = true;
        try
        {
            int wyplata = wybor == zwyciezca ? naliczone * 2 : 0;
            wynik = "Wygrywa " + BraxWawerByk.Dla(zwyciezca).Opis;
            komunikat = naliczone == 0 ? "Pokaz bez zakładu" :
                BraxPortfel.Zamrozone ? (wyplata > 0 ? "Trafiony typ • saldo bez zmian" : "Nietrafiony typ • saldo bez zmian") :
                wyplata > 0 ? "Wypłata " + BraxPortfel.Kwota(wyplata) + "   •   zysk +" + BraxPortfel.Kwota(naliczone)
                : "Twój typ  " + BraxWawerByk.Dla(wybor).Opis + "   •   −" + BraxPortfel.Kwota(naliczone);
            doKonca = 5.5f;
            if (naliczone > 0) PlayerPrefs.DeleteKey(Klucz);
            if (wyplata > 0) BraxPortfel.Wplac(wyplata, "Rodeo Wawer • wygrał " + BraxWawerByk.Dla(zwyciezca).Opis);
            else PlayerPrefs.Save();
            naliczone = 0; start = false; aktywne = null;
        }
        finally { wOperacji = false; }
    }

    public void Anuluj()
    {
        if (aktywne != this || wOperacji) return;
        // Przerwanie rozpoczętej walki nie umożliwia uniknięcia przegranej.
        if (start) { Rozlicz(); return; }
        wOperacji = true;
        try
        {
            ZamknijPanel();
            if (naliczone > 0)
            {
                PlayerPrefs.DeleteKey(Klucz);
                BraxPortfel.Wplac(naliczone, "Rodeo Wawer • zwrot za niedoszły pokaz");
            }
            naliczone = 0; aktywne = null;
        }
        finally { wOperacji = false; }
    }

    const int Zamkniecie = 1, Lewy = 2, Prawy = 3, Kwota = 4, Wstecz = 8, Dalej = 9;
    void Kliknij(int pole)
    {
        if (!Otwarty || Time.unscaledTime < odblokuj || klik == Time.frameCount) return;
        if (Gotowy)
        {
            if (termin && wybor != 0 && doStartu > 0 && pole == Wstecz) BezZakladu();
            return;
        }
        klik = Time.frameCount;
        problem = "";
        if (pole == Zamkniecie)
        {
            if (termin) BezZakladu(); else Anuluj();
            return;
        }
        if (pole == Wstecz)
        {
            if (potwierdzenie) potwierdzenie = false; else BezZakladu();
            return;
        }
        if (pole == Dalej)
        {
            if (wybor == 0 || !MoznaPostawic) return;
            if (potwierdzenie) Gotowy = true;
            else { potwierdzenie = true; odblokuj = Time.unscaledTime + .45f; }
            return;
        }
        if (potwierdzenie) return;
        if (pole == Lewy || pole == Prawy) wybor = pole == Lewy ? a : b;
        else if (pole >= Kwota && pole < Kwota + Stawki.Length) indeks = pole - Kwota;
    }

    // Jeden układ służy do rysowania i do wykrywania kliknięć oraz dotknięć.
    static Rect Panel()
    {
        var s = BraxGui.BezpiecznyProstokat();
        float w = Mathf.Min(s.width * .95f, s.height * 1.43f), h = Mathf.Min(s.height * .94f, w * 1.19f);
        return new Rect(s.center.x - w * .5f, s.center.y - h * .5f, w, h);
    }

    static Rect Pole(Rect p, float x, float y, float w, float h)
        => new Rect(p.x + x * p.width, p.y + y * p.height, w * p.width, h * p.height);

    static Rect Obszar(Rect p, int pole)
    {
        if (pole == Zamkniecie) return Pole(p,.83f,.018f,.14f,.128f);
        if (pole == Lewy || pole == Prawy)
            return Pole(p,pole == Lewy ? .04f : .51f,.25f,.45f,.145f);
        if (pole == Dalej || pole == Wstecz)
            return Pole(p,pole == Wstecz ? .04f : .51f,.73f,.45f,.14f);
        return Pole(p,.04f + (pole - Kwota) * .234f,.483f,.218f,.126f);
    }

    static int Trafiony(Vector2 pozycja)
    {
        var punkt = new Vector2(pozycja.x, Screen.height - pozycja.y);
        var panel = Panel();
        for (int i = Zamkniecie; i <= Dalej; i++)
            if (Obszar(panel,i).Contains(punkt)) return i;
        return 0;
    }

    static void TekstNa(Rect pole, string napis, float rozmiar, Color barwa,
        TextAnchor uklad = TextAnchor.MiddleCenter, bool pogrub = true)
    {
        if (Event.current.type != EventType.Repaint) return;
        int px = Mathf.Max(8, Mathf.RoundToInt(rozmiar));
        var styl = BraxGui.Styl(px, pogrub, uklad);
        float szerokosc = BraxGui.Szerokosc(napis,styl);
        float max = pole.width * .955f;
        if (szerokosc > max)
            styl = BraxGui.Styl(Mathf.Max(8, Mathf.FloorToInt(px * max / szerokosc)), pogrub, uklad);
        BraxGui.Napis(pole, napis, styl, barwa, false);
    }

    void Przycisk(Rect panel, int id, string napis, Color tlo, Color tekst, Color brzeg,
        float rozmiar, bool dostepny)
    {
        Rect pole = Obszar(panel,id);
        float r = pole.height * .19f;
        BraxGui.Zaokraglony(pole, r, tlo);
        BraxGui.ObrysZaokraglony(pole, r, brzeg);
        TekstNa(pole, napis, rozmiar, tekst);
        if (dostepny && GUI.Button(pole, GUIContent.none, GUIStyle.none)) Kliknij(id);
    }

    void PrzyciskByka(Rect panel, int id, int nr, float fs)
    {
        var byk = BraxWawerByk.Dla(nr);
        bool wybrany = wybor == nr;
        Rect pole = Obszar(panel, id);
        float r = pole.height * .19f;
        BraxGui.Zaokraglony(pole, r, wybrany ? Tekst : Kafel);
        BraxGui.ObrysZaokraglony(pole, r, byk.Znacznik);
        float k = Mathf.Min(pole.height * .32f, pole.width * .125f);
        BraxGui.Zaokraglony(new Rect(pole.x + pole.width * .068f, pole.center.y - k * .5f, k, k), k * .5f, byk.Znacznik);
        // Osobne wiersze utrzymują stały rozmiar imion na wąskich ekranach.
        TekstNa(Pole(pole,.22f,.035f,.74f,.5f), byk.Imie, fs * 1.19f, wybrany ? Tlo : Tekst, TextAnchor.MiddleLeft);
        TekstNa(Pole(pole,.22f,.51f,.74f,.43f), byk.Kolor, fs * .94f, wybrany ? Kafel : byk.Akcent, TextAnchor.MiddleLeft, false);
        if (!potwierdzenie && GUI.Button(pole, GUIContent.none, GUIStyle.none)) Kliknij(id);
    }

    void PanelZakladu()
    {
        var p = Panel();
        float h = p.height, fs = h * .046f;
        BraxGui.Prostokat(new Rect(0,0,Screen.width,Screen.height), new Color(.025f,.025f,.03f,.61f));
        BraxGui.Zaokraglony(p, h * .038f, Tlo);
        BraxGui.ObrysZaokraglony(p, h * .038f, Zloto);
        TekstNa(Pole(p,.04f,.016f,.75f,.085f), "RODEO WAWER", fs * 1.3f, Zloto, TextAnchor.MiddleLeft);
        TekstNa(Pole(p,.04f,.102f,.76f,.06f), "Waluta gry   •   Saldo " + BraxPortfel.Kwota(BraxPortfel.Stan), fs * .82f, Szary, TextAnchor.MiddleLeft, false);
        Przycisk(p,Zamkniecie,"×",Kafel,Tekst,Kafel,fs * 1.5f,true);
        TekstNa(Pole(p,.04f,.17f,.56f,.074f), potwierdzenie ? "Potwierdź typ" : "Wybierz byka", fs, Tekst, TextAnchor.MiddleLeft);
        TekstNa(Pole(p,.61f,.17f,.35f,.074f), "Kurs 2,00", fs, Zloto, TextAnchor.MiddleRight);
        PrzyciskByka(p,Lewy,a,fs);
        PrzyciskByka(p,Prawy,b,fs);
        TekstNa(Pole(p,.04f,.401f,.35f,.077f), "Stawka", fs, Tekst, TextAnchor.MiddleLeft);
        TekstNa(Pole(p,.41f,.401f,.55f,.077f), "Szanse 50% / 50%", fs * .82f, Szary, TextAnchor.MiddleRight, false);
        for (int j = 0; j < Stawki.Length; j++)
            Przycisk(p, Kwota+j, Kwoty[j], j == indeks ? Tekst : Kafel,
                j == indeks ? Tlo : Tekst, j == indeks ? Tekst : Kafel, fs * .94f, !potwierdzenie);
        bool mozna = MoznaPostawic;
        string info = problem.Length > 0 ? problem :
            !BraxPortfel.Stac(Stawka) ? "Brak środków na tę stawkę" :
            !mozna ? "Zakłady niedostępne. Możesz obejrzeć pokaz" :
            BraxPortfel.Zamrozone ? "Typowanie testowe • saldo bez zmian" :
            "Możliwa wypłata " + BraxPortfel.Kwota(Stawka * 2) + "  •  ze stawką";
        TekstNa(Pole(p,.04f,.618f,.92f,.102f), info, fs, mozna && problem.Length == 0 ? Tekst : Blad);
        Przycisk(p,Wstecz,potwierdzenie ? "Wróć" : "Oglądaj bez zakładu", Kafel,Tekst,Szary,fs * .92f,true);
        bool dalej = mozna && wybor != 0;
        Przycisk(p,Dalej,potwierdzenie ? "Potwierdź zakład" : "Postaw " + Kwoty[indeks],
            dalej ? Zloto : Kafel, dalej ? Tlo : Szary, dalej ? Zloto : Kafel,fs,dalej);
        string instrukcja = termin ? "Start za " + Mathf.CeilToInt(doStartu) + " s  •  bez potwierdzenia grasz bez stawki" :
            BraxPortfel.Zamrozone ? "W trybie testowym stawka nie jest pobierana" :
            potwierdzenie ? "Potwierdzenie pobiera stawkę i uruchamia pokaz" : "Kolor odpowiada opasce na ogonie byka";
        TekstNa(Pole(p,.04f,.886f,.92f,.083f), instrukcja, fs * .8f, Szary, TextAnchor.MiddleCenter,false);
    }

    public void Rysuj()
    {
        if (!Otwarty && doKonca <= 0f) return;
        int poprzednia = GUI.depth;
        GUI.depth = -5;
        try
        {
            if (Otwarty)
            {
                if (!Gotowy) PanelZakladu();
                else if (termin)
                {
                    var panel = Panel();
                    if (wybor == 0)
                    {
                        var male = Pole(panel,.16f,.01f,.68f,.105f);
                        BraxGui.Zaokraglony(male, male.height * .20f, Tlo);
                        TekstNa(male, "RODEO WAWER   •   start za " + Mathf.CeilToInt(doStartu) + " s", male.height * .43f, Zloto);
                        return;
                    }
                    float fs = panel.height * .05f;
                    var pas = Pole(panel,.03f,.32f,.94f,.31f);
                    BraxGui.Zaokraglony(pas,fs*.5f,Tlo);
                    TekstNa(Pole(panel,.05f,.34f,.90f,.13f), "RODEO WAWER   •   start za " + Mathf.CeilToInt(doStartu) + " s", fs, Zloto);
                    TekstNa(Pole(panel,.05f,.47f,.90f,.13f), wybor == 0 ? "Pokaz bez zakładu" :
                        BraxWawerByk.Dla(wybor).Opis + "   •   Stawka " + Kwoty[indeks], fs, Tekst);
                    if (wybor != 0) Przycisk(panel,Wstecz,"Anuluj zakład",Kafel,Tekst,Szary,fs,true);
                }
                return;
            }
            var s = BraxGui.BezpiecznyProstokat();
            float h = Mathf.Min(s.height * .16f,s.width * .21f), w = Mathf.Min(s.width * .82f,h * 7.5f);
            var p = new Rect(s.center.x - w * .5f, s.yMax - h * 1.16f, w, h);
            BraxGui.Zaokraglony(p,h * .18f,Tlo);
            BraxGui.ObrysZaokraglony(p,h * .18f,BraxWawerByk.Dla(zwyciezca).Akcent);
            TekstNa(Pole(p,.03f,.04f,.94f,.47f), wynik,h * .34f,BraxWawerByk.Dla(zwyciezca).Akcent);
            TekstNa(Pole(p,.03f,.50f,.94f,.44f), komunikat,h * .28f,Tekst);
        }
        finally { GUI.depth = poprzednia; }
    }
}
