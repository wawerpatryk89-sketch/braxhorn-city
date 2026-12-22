#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// USTAW PADA — dowolny pad i telefon udający pada: gra pyta po kolei o każdy przycisk i gałkę i zapamiętuje układ na tym komputerze.
// Otwiera się samo, gdy ktoś weźmie pada, którego nie ma w bazie, albo z menu gry. Nie potrzebuje myszki ani klawiatury:
// czego pad nie ma, to po 8 sekundach jest pomijane, a gdy nikt nic nie robi, ekran sam się zamyka.
public sealed class BraxPadKreator : MonoBehaviour
{
    public static bool Otwarty { get; private set; }

    struct Krok
    {
        public string pole, pl, en, znak; public int rodzaj;           // rodzaj: 0 przycisk, 1 spust, 2 gałka
        public float x, y;                                             // miejsce na rysunku pada (0–1)
        public Krok(string pole, string pl, string en, string znak, int rodzaj, float x, float y) { this.pole = pole; this.pl = pl; this.en = en; this.znak = znak; this.rodzaj = rodzaj; this.x = x; this.y = y; }
    }
    static readonly Krok[] kroki =
    {
        new Krok("a", "Naciśnij DOLNY przycisk z prawej strony", "Press the BOTTOM button on the right", "SKOK", 0, .76f, .56f),
        new Krok("b", "Naciśnij PRAWY przycisk z prawej strony", "Press the RIGHT button on the right", "KOP", 0, .84f, .44f),
        new Krok("x", "Naciśnij LEWY przycisk z prawej strony", "Press the LEFT button on the right", "AKCJA", 0, .68f, .44f),
        new Krok("y", "Naciśnij GÓRNY przycisk z prawej strony", "Press the TOP button on the right", "PLAN", 0, .76f, .32f),
        new Krok("leftshoulder", "Naciśnij GÓRNY LEWY przycisk z przodu", "Press the UPPER LEFT front button", "KURSOR", 0, .24f, .14f),
        new Krok("rightshoulder", "Naciśnij GÓRNY PRAWY przycisk z przodu", "Press the UPPER RIGHT front button", "", 0, .76f, .14f),
        new Krok("lefttrigger", "Naciśnij do końca LEWY SPUST (dolny z przodu)", "Pull the LEFT TRIGGER all the way", "HAMULEC", 1, .24f, .04f),
        new Krok("righttrigger", "Naciśnij do końca PRAWY SPUST (dolny z przodu)", "Pull the RIGHT TRIGGER all the way", "CIOS / GAZ", 1, .76f, .04f),
        new Krok("back", "Naciśnij MAŁY przycisk po LEWEJ stronie środka", "Press the SMALL button LEFT of the centre", "MAPA", 0, .43f, .40f),
        new Krok("start", "Naciśnij MAŁY przycisk po PRAWEJ stronie środka", "Press the SMALL button RIGHT of the centre", "MENU", 0, .57f, .40f),
        new Krok("dpup", "Naciśnij KRZYŻAK W GÓRĘ", "Press D-PAD UP", "", 0, .24f, .36f),
        new Krok("dpdown", "Naciśnij KRZYŻAK W DÓŁ", "Press D-PAD DOWN", "", 0, .24f, .52f),
        new Krok("dpleft", "Naciśnij KRZYŻAK W LEWO", "Press D-PAD LEFT", "", 0, .18f, .44f),
        new Krok("dpright", "Naciśnij KRZYŻAK W PRAWO", "Press D-PAD RIGHT", "", 0, .30f, .44f),
        new Krok("leftx", "Wychyl LEWĄ GAŁKĘ W PRAWO", "Push the LEFT STICK RIGHT", "RUCH", 2, .37f, .70f),
        new Krok("lefty", "Wychyl LEWĄ GAŁKĘ W DÓŁ", "Push the LEFT STICK DOWN", "RUCH", 2, .37f, .70f),
        new Krok("rightx", "Wychyl PRAWĄ GAŁKĘ W PRAWO", "Push the RIGHT STICK RIGHT", "KAMERA", 2, .63f, .70f),
        new Krok("righty", "Wychyl PRAWĄ GAŁKĘ W DÓŁ", "Push the RIGHT STICK DOWN", "KAMERA", 2, .63f, .70f),
        new Krok("leftstick", "Wciśnij LEWĄ GAŁKĘ", "Click the LEFT STICK", "", 0, .37f, .70f),
        new Krok("rightstick", "Wciśnij PRAWĄ GAŁKĘ", "Click the RIGHT STICK", "", 0, .63f, .70f),
    };

    static BraxPadSdl.Pad pad; static int krok; static bool puszczanie, wybor; static double od, stabilne, kandydatOd, koniecDo; static string kandydat, uwaga;
    static readonly Dictionary<string, string> uklad = new Dictionary<string, string>();
    static float[] spoczynek = new float[0], poprzednie = new float[0]; static int kandydatOs; static float kandydatWartosc;
    static double Teraz => Time.unscaledTimeAsDouble;
    static bool En => BraxTeksty.Aktualny == BraxTeksty.Jezyk.EN;

    /// <summary>null = gracz wskaże pada, naciskając na nim cokolwiek</summary>
    public static void Otworz(BraxPadSdl.Pad p)
    {
        Otwarty = true; wybor = p == null; koniecDo = 0; uwaga = null; od = Teraz;
        if (p != null) Zacznij(p);
        Debug.Log("BRAX_PC ustawianie pada: " + (p == null ? "wybór" : p.nazwa));
    }
    static void Zacznij(BraxPadSdl.Pad p)
    {
        pad = p; wybor = false; krok = -1; uklad.Clear(); kandydat = null; puszczanie = true; od = stabilne = Teraz; uwaga = null;
        spoczynek = new float[p.osi]; poprzednie = new float[p.osi];
        for (int i = 0; i < p.osi; i++) spoczynek[i] = poprzednie[i] = BraxPadSdl.OsSurowa(p, i);
    }
    static void Zamknij(string co) { Otwarty = false; pad = null; Debug.Log("BRAX_PC ustawianie pada: " + co); }

    void Update()
    {
        if (!Otwarty) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Zamknij("anulowane"); return; }
        if (koniecDo > 0) { if (Teraz > koniecDo) Zamknij("gotowe"); return; }
        if (wybor)
        {
            foreach (var p in BraxPadSdl.Pady) for (int i = 0; i < p.guzikow; i++) if (BraxPadSdl.Guzik(p, i)) { Zacznij(p); return; }
            if (Teraz - od > 30) Zamknij("nikt nie wskazał pada");
            return;
        }
        if (!BraxPadSdl.Pady.Contains(pad)) { Zamknij("pad odłączony"); return; }
        if (puszczanie) { Puszczanie(); return; }
        string e = Wykryj(kroki[krok].rodzaj);
        if (e != null)
        {
            // spust daje przycisk i oś naraz: chwila na zebranie obu, lepsza jest oś (gaz płynny)
            if (kandydat == null) { kandydat = e; kandydatOd = Teraz; }
            else if (kroki[krok].rodzaj == 1 && e.IndexOf('a') >= 0) kandydat = e;
        }
        if (kandydat != null && Teraz - kandydatOd > .15)
        {
            bool zajete = false; foreach (var w in uklad.Values) if (w == kandydat || kroki[krok].rodzaj == 2 && w.TrimEnd('~') == kandydat.TrimEnd('~')) zajete = true;
            if (zajete) { uwaga = En ? "Already used. Try a different one." : "To już jest ustawione. Użyj innego."; kandydat = null; puszczanie = true; od = stabilne = Teraz; krok--; return; }
            uklad[kroki[krok].pole] = kandydat; uwaga = null; kandydat = null; puszczanie = true; od = stabilne = Teraz; return;
        }
        double czeka = Teraz - od;
        if (krok == 0 && czeka > 20) Zamknij("nikt nie naciska, zostaje układ domyślny");
        else if (krok > 0 && czeka > 8) { uwaga = null; Nastepny(); }
    }

    // następny krok dopiero, gdy wszystko puszczone; wtedy też zapamiętane, gdzie osie stoją w spoczynku (spust bywa na −1)
    static void Puszczanie()
    {
        bool cos = false; bool spust = krok >= 0 && kroki[krok].rodzaj == 1;
        for (int i = 0; i < pad.guzikow && !cos; i++) cos = BraxPadSdl.Guzik(pad, i);
        for (int i = 0; i < pad.hatow && !cos; i++) cos = BraxPadSdl.Hat(pad, i) != 0;
        for (int i = 0; i < pad.osi; i++)
        {
            float v = BraxPadSdl.OsSurowa(pad, i);
            if (Mathf.Abs(v - poprzednie[i]) > .04f) { poprzednie[i] = v; stabilne = Teraz; }
            if (krok >= 0 && Mathf.Abs(v - spoczynek[i]) > .35f && !(spust && i == kandydatOs && Mathf.Abs(v - kandydatWartosc) > .5f)) cos = true;
        }
        if (cos) stabilne = Teraz;
        bool utknelo = Teraz - od > 5;                       // zużyta gałka albo zacięty przycisk nie zatrzymuje ustawiania
        if (Teraz - stabilne < .3 && !utknelo) return;
        for (int i = 0; i < pad.osi; i++) spoczynek[i] = BraxPadSdl.OsSurowa(pad, i);
        if (spust && kandydatOs >= 0 && uklad.TryGetValue(kroki[krok].pole, out var w) && w[0] == '+' && spoczynek[kandydatOs] < -.7f) uklad[kroki[krok].pole] = w.Substring(1);   // pełny zakres spustu
        Nastepny();
    }

    static void Nastepny()
    {
        krok++; puszczanie = false; kandydat = null; kandydatOs = -1; od = stabilne = Teraz;
        if (krok < kroki.Length) return;
        var s = new System.Text.StringBuilder(); foreach (var k in kroki) if (uklad.TryGetValue(k.pole, out var w)) s.Append(k.pole).Append(':').Append(w).Append(',');
        bool ok = BraxPad.Zapisz(pad, s.ToString());
        krok = kroki.Length - 1; koniecDo = Teraz + 1.6; uwaga = ok ? (En ? "DONE. Controller saved." : "GOTOWE. Pad zapisany.") : (En ? "This controller could not be saved." : "Tego pada nie udało się zapisać.");
    }

    static string Wykryj(int rodzaj)
    {
        if (rodzaj != 0)
            for (int i = 0; i < pad.osi; i++)
            {
                float v = BraxPadSdl.OsSurowa(pad, i), r = spoczynek[i];
                if (Mathf.Abs(v - r) < .6f) continue;
                kandydatOs = i; kandydatWartosc = v;
                if (rodzaj == 2) return "a" + i + (v < r ? "~" : "");
                return r < -.7f ? "a" + i : r > .7f ? "a" + i + "~" : (v > r ? "+a" : "-a") + i;
            }
        if (rodzaj == 2) return null;
        for (int i = 0; i < pad.guzikow; i++) if (BraxPadSdl.Guzik(pad, i)) return "b" + i;
        for (int i = 0; i < pad.hatow; i++) { int h = BraxPadSdl.Hat(pad, i); if (h == 1 || h == 2 || h == 4 || h == 8) return "h" + i + "." + h; }
        if (rodzaj == 0 && kroki[krok].pole.StartsWith("dp", System.StringComparison.Ordinal))      // krzyżak jako osie (starsze pady)
            for (int i = 0; i < pad.osi; i++) { float v = BraxPadSdl.OsSurowa(pad, i); if (Mathf.Abs(spoczynek[i]) < .3f && Mathf.Abs(v) > .7f) return (v > 0 ? "+a" : "-a") + i; }
        return null;
    }

    // ---------------- ekran ----------------
    void OnGUI()
    {
        if (!Otwarty) return;
        GUI.depth = -2000;
        float W = Screen.width, H = Screen.height, s = Mathf.Min(W, H);
        BraxGui.Prostokat(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, .82f));
        float pw = Mathf.Min(W * .9f, s * 1.25f), ph = s * .92f; var r = new Rect((W - pw) * .5f, (H - ph) * .5f, pw, ph);
        BraxGui.Zaokraglony(r, s * .03f, BraxGui.Panel); BraxGui.ObrysZaokraglony(r, s * .03f, new Color(1f, 1f, 1f, .25f));
        var duzy = BraxGui.Styl(Mathf.RoundToInt(s * .042f), true, TextAnchor.MiddleCenter, true); var maly = BraxGui.Styl(Mathf.RoundToInt(s * .026f), false, TextAnchor.MiddleCenter, true);
        BraxGui.Napis(new Rect(r.x, r.y + s * .02f, pw, s * .05f), En ? "SET UP CONTROLLER" : "USTAW PADA", BraxGui.Styl(Mathf.RoundToInt(s * .034f), true, TextAnchor.MiddleCenter), BraxGui.Akcent);
        string polecenie, opis;
        if (koniecDo > 0) { polecenie = uwaga; opis = ""; }
        else if (wybor)
        {
            polecenie = En ? "Press any button on your controller" : "Naciśnij dowolny przycisk na swoim padzie";
            opis = BraxPadSdl.Pady.Count > 0 ? (En ? "Connected: " : "Podłączone: ") + string.Join(", ", BraxPadSdl.Pady.ConvertAll(p => p.nazwa))
                : (En ? "No controller found. Connect it by cable or Bluetooth, or turn on the gamepad in the Shadow phone app." : "Nie widzę żadnego pada. Podłącz go kablem albo przez Bluetooth lub włącz pada w aplikacji Shadow na telefonie.");
        }
        else if (krok < 0) { polecenie = En ? "Release everything" : "Puść wszystkie przyciski i gałki"; opis = pad.nazwa; }
        else
        {
            var k = kroki[krok]; polecenie = En ? k.en : k.pl;
            int zostalo = Mathf.Max(0, Mathf.CeilToInt((float)((krok == 0 ? 20 : 8) - (Teraz - od))));
            opis = uwaga ?? (puszczanie ? (En ? "OK, release it" : "Dobrze, puść") : krok == 0 ? pad.nazwa : (En ? "Not on your controller? Wait " + zostalo + " s." : "Nie masz takiego? Poczekaj " + zostalo + " s."));
        }
        BraxGui.Napis(new Rect(r.x + pw * .06f, r.y + s * .08f, pw * .88f, s * .11f), polecenie, duzy, BraxGui.Biel);
        BraxGui.Napis(new Rect(r.x + pw * .06f, r.y + s * .19f, pw * .88f, s * .07f), opis, maly, uwaga != null && koniecDo == 0 ? BraxGui.Trafienie : BraxGui.Szary);
        RysujPada(new Rect(r.center.x - s * .42f, r.y + s * .28f, s * .84f, s * .48f), s);
        // postęp
        float y = r.yMax - s * .125f, szer = pw * .7f; int zrobione = koniecDo > 0 ? kroki.Length : Mathf.Max(0, krok);
        BraxGui.Pigulka(new Rect(r.center.x - szer * .5f, y, szer, s * .012f), new Color(1f, 1f, 1f, .15f));
        if (zrobione > 0) BraxGui.Pigulka(new Rect(r.center.x - szer * .5f, y, Mathf.Max(s * .012f, szer * zrobione / kroki.Length), s * .012f), BraxGui.Akcent);
        float bw = pw * .32f, bh = s * .058f, by = r.yMax - s * .085f;
        if (koniecDo > 0) return;
        if (!wybor && Przycisk(new Rect(r.center.x - bw - s * .015f, by, bw, bh), En ? "START OVER" : "OD NOWA", s)) Zacznij(pad);
        else if (Przycisk(wybor ? new Rect(r.center.x - bw * .5f, by, bw, bh) : new Rect(r.center.x + s * .015f, by, bw, bh), En ? "CANCEL" : "ANULUJ", s)) Zamknij("anulowane");
    }
    static bool Przycisk(Rect r, string t, float s)
    {
        BraxGui.Pigulka(r, new Color(.2f, .21f, .21f, 1f)); BraxGui.ObrysZaokraglony(r, r.height * .5f, new Color(1f, 1f, 1f, .4f));
        BraxGui.Napis(r, t, BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    static void RysujPada(Rect g, float s)
    {
        Color ciemny = new Color(.17f, .18f, .19f, 1f), jasny = new Color(.33f, .35f, .36f, 1f);
        Vector2 M(float x, float y) => new Vector2(g.x + g.width * x, g.y + g.height * y);
        void Kolko(float x, float y, float d, Color c) { var m = M(x, y); BraxGui.Zaokraglony(new Rect(m.x - d * .5f, m.y - d * .5f, d, d), d * .5f, c); }
        void Bok(float x, float y, Color c) { var m = M(x, y); BraxGui.Zaokraglony(new Rect(m.x - s * .075f, m.y - s * .017f, s * .15f, s * .034f), s * .015f, c); }
        Color K(string pole) => koniecDo == 0 && !wybor && krok >= 0 && !puszczanie && kroki[krok].pole == pole ? BraxGui.Akcent : uklad.ContainsKey(pole) ? BraxGui.AkcentCiemny : jasny;
        Bok(.24f, .04f, K("lefttrigger")); Bok(.76f, .04f, K("righttrigger")); Bok(.24f, .14f, K("leftshoulder")); Bok(.76f, .14f, K("rightshoulder"));
        BraxGui.Zaokraglony(new Rect(g.x + g.width * .06f, g.y + g.height * .2f, g.width * .88f, g.height * .62f), g.height * .3f, ciemny);
        BraxGui.Zaokraglony(new Rect(g.x + g.width * .06f, g.y + g.height * .45f, g.width * .2f, g.height * .52f), g.width * .1f, ciemny);
        BraxGui.Zaokraglony(new Rect(g.x + g.width * .74f, g.y + g.height * .45f, g.width * .2f, g.height * .52f), g.width * .1f, ciemny);
        float d1 = s * .052f;
        foreach (var k in kroki)
            if (k.rodzaj == 0 && !k.pole.EndsWith("shoulder", System.StringComparison.Ordinal) && !k.pole.EndsWith("stick", System.StringComparison.Ordinal)) Kolko(k.x, k.y, k.pole == "back" || k.pole == "start" ? d1 * .6f : d1 * (k.pole.StartsWith("dp", System.StringComparison.Ordinal) ? .85f : 1f), K(k.pole));
        foreach (var strona in new[] { "left", "right" })
        {
            float x = strona == "left" ? .37f : .63f; bool a = K(strona + "x") == BraxGui.Akcent, b = K(strona + "y") == BraxGui.Akcent, c = K(strona + "stick") == BraxGui.Akcent;
            Kolko(x, .70f, s * .125f, new Color(.1f, .11f, .11f, 1f));
            var kol = a || b || c ? BraxGui.Akcent : uklad.ContainsKey(strona + "x") ? BraxGui.AkcentCiemny : jasny;
            float ruch = Mathf.PingPong((float)Teraz * 1.6f, 1f) * .035f;
            Kolko(x + (a ? ruch : 0f), .70f + (b ? ruch * g.width / g.height : 0f), s * (c ? .06f + ruch * .4f : .078f), kol);
        }
        if (koniecDo > 0 || wybor || krok < 0 || kroki[krok].znak.Length == 0 || En) return;
        BraxGui.Napis(new Rect(g.x, g.yMax - g.height * .12f, g.width, g.height * .12f), "w grze: " + kroki[krok].znak, BraxGui.Styl(Mathf.RoundToInt(s * .024f), true, TextAnchor.MiddleCenter), BraxGui.Szary);
    }
}
#endif
