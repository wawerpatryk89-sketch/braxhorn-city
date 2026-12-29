#if BRAX_WINDOWS
using UnityEngine;

// STEROWANIE NA PC — druga część BraxTouchControls (naloz_windows.py dopisuje tam „partial” i trzy wywołania). Ta sama postać, menu,
// portfel, mapa i teleport co na telefonie; zamiast kciuków klawiatura z myszką albo pad:
//   klawiatura: WASD ruch, SHIFT bieg, myszka kamera, lewy przycisk cios, prawy kop, SPACJA skok (auto: ręczny), E akcja,
//               M mapa, P plan statku, V zbliżenie na samolot, F8 przelot od razu, C nurkowanie, ALT / TAB kursor, ESC menu, F1–F3 grafika, ALT+ENTER okno.
//   pad: lewa gałka ruch (mocniej = bieg), prawa kamera, A skok (auto: ręczny), X akcja, RT cios, B kop, LB kursor, RB zbliżenie na samolot, WSTECZ mapa,
//        START menu; pojazdy: RT gaz, LT hamulec / wstecz; helikopter: RT w górę, LT w dół; woda: RT szybko, B wolno, LT nurkowanie.
public sealed partial class BraxTouchControls
{
    public bool WPauzie => paused;
    float wyjscieDo, nastRuch, podpowiedzPC = -1f;
    string legenda; int legendaKlucz = -1;

    bool Pojazd => player.championsCar || player.vessel || player.rivaRide;
    bool Helikopter => player.championsCar && player.championsCar.helikopter;

    void PC()
    {
        if (BraxPadKreator.Otwarty || BraxInterfejs.Widoczny) { Stoj(); kupon = Time.frameCount; return; }
        // kupon i zdrapka mają własne ESC; w tej samej klatce nie otwieraj i nie zamykaj menu drugi raz
        if (BraxChampionsLototoKupon.Otwarty || BraxChampionsZdrapka.Otwarta) { kupon = Time.frameCount; return; }
        if (Time.frameCount - kupon < 2) return;
        bool esc = Input.GetKeyDown(KeyCode.Escape), start = BraxPad.Wcisnal(BraxPad.P.Start), wstecz = BraxPad.Wcisnal(BraxPad.P.B);
        if (BraxSafariMM.Trwa) { Stoj(); return; }
        if (trybZdjec)
        {
            Kamera();
            if (Time.unscaledTime > trybZdjecOd + .3f && (esc || start || wstecz || Input.GetMouseButtonDown(0))) { trybZdjec = false; Debug.Log("BRAXHORN_UI tryb zdjęć: koniec"); }
            return;
        }
        if (paused)
        {
            if (start || (esc || wstecz) && menu.Wstecz()) Pauza(false);
            return;
        }
        // życie miasta: mapa i dziennik, panel wyboru, walka
        if (BraxMapaMM.Otwarta) { Stoj(); BraxMapaMM.Klawisze(); return; } if (BraxMapaWyspyMM.Otwarta) { Stoj(); BraxMapaWyspyMM.Klawisze(); return; }
        if (BraxWyborMM.Klawisze()) { Stoj(); return; }
        if (esc || start) { Stoj(); Pauza(true); return; }
        if (podpowiedzPC < 0f) podpowiedzPC = Time.unscaledTime + 14f;
        if (Input.GetKeyDown(KeyCode.M) || BraxPad.Wcisnal(BraxPad.P.Wstecz)) { Stoj(); if (!BraxMapaMM.Otworz(0) && !BraxMapaWyspyMM.Otworz(0)) OtworzEkran(BraxMenuGry.Ekran.Mapa); return; }
        if (!BraxWalkaMM.Aktywna && Input.GetKeyDown(KeyCode.J) && !BraxChampionsKlad.Jedzie && (BraxMapaMM.Otworz(1) || BraxMapaWyspyMM.Otworz(1))) { Stoj(); return; }
        bool kursor = BraxPC.KursorWolny, pasazer = Pasazer;
        if (kursor && Input.GetMouseButtonDown(0) && W(Input.mousePosition, cMenu, rMenu * 1.6f)) { Stoj(); Pauza(true); return; }
        if (PlanWidoczny && (Input.GetKeyDown(KeyCode.P) || BraxPad.Wcisnal(BraxPad.P.Y) || kursor && Input.GetMouseButtonDown(0) && planG.Contains(G(Input.mousePosition))))
        {
            var rejs = BraxRejsStatku.Dostepny(player);
            if (rejs && rejs == planStatku) { Stoj(); rejs.OtworzPlan(); return; }
        }
        if (BraxWejscieMM.Trwa || BraxZdrowieMM.Lezy) { Stoj(); return; }
        Kamera();
        if (BraxWalkaMM.GraczLezy) { Stoj(); return; }
        if (BraxWalkaMM.Aktywna) { Walka(kursor); return; }
        if (BraxWyborMM.Otwarty != null && BraxPC.Pad) { Stoj(); return; }      // na padzie krzyżak i A wybierają odpowiedź
        Ruch(pasazer, kursor);
        if (pasazer) return;
        // E w helikopterze podnosi maszynę (tak liczy ją jej skrypt), wysiada się F; poza nim obie działają tak samo
        bool akcja = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E) && !Helikopter || (!kursor || player.championsCar) && BraxPad.Wcisnal(BraxPad.P.X);      // z auta wysiada sie zawsze, takze gdy na ekranie jest kursor (wlasciciel 29.12.2026, 01:39)
        if (akcja) { Polecenie("action", PAkcja); return; }
        if (kursor) return;                                   // kursor na ekranie: kliknięcie nie bije
        if (player.championsCar)
        {
            if (!Helikopter && (Input.GetKey(KeyCode.Space) || BraxPad.Trzyma(BraxPad.P.A))) player.championsCar.HoldHandbrake(.15f);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Space) || BraxPad.Wcisnal(BraxPad.P.A)) Polecenie("jump", PSkok);
        if (!OnFoot) return;
        if (Input.GetMouseButtonDown(0) || BraxPad.RT > .5f && !spust) Polecenie("punch", PCios);
        if (Input.GetMouseButtonDown(1) || BraxPad.Wcisnal(BraxPad.P.B)) Polecenie("kick", PKop);
        spust = BraxPad.RT > .5f;
    }
    int kupon = -9; bool spust;

    // walka: lewy przycisk / RT ręce, prawy / B nogi, Q albo CTRL / LT garda, SPACJA / A unik
    void Walka(bool kursor)
    {
        Stoj(); var v = new Vector2(Osk(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow), Osk(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow)); if (v == Vector2.zero && BraxPad.Jest) v = BraxPad.L;
        bool rt = BraxPad.RT > .5f, cios = !kursor && Input.GetMouseButtonDown(0) || rt && !spust, kop = !kursor && Input.GetMouseButtonDown(1) || BraxPad.Wcisnal(BraxPad.P.B); spust = rt;
        BraxWalkaMM.Jest.Wejscie(Vector2.ClampMagnitude(v, 1f), cios, kop, Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl) || BraxPad.LT > .4f, Input.GetKeyDown(KeyCode.Space) || BraxPad.Wcisnal(BraxPad.P.A));
        if (podpowiedzPC < Time.unscaledTime && !walkaOpisana) { walkaOpisana = true; podpowiedzPC = Time.unscaledTime + 9f; }
    }
    bool walkaOpisana;

    void Stoj() { Stop(); nastRuch = 0f; }

    void Kamera()
    {
        float c = BraxUstawienia.Czulosc, dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (!BraxPC.KursorWolny)
        {
            var d = Input.mousePositionDelta;
            if (Mathf.Abs(d.x) + Mathf.Abs(d.y) > 2f) BraxPC.OstatniObrot = Time.unscaledTime;
            if (d.x != 0f || d.y != 0f) player.LookDelta(d.x * .085f * c, -d.y * .07f * c);
            // myszka prowadzi widok sama; „kamera za plecami” wraca tylko w pojeździe i na padzie
            else if (!BraxPC.Pad && !Pojazd) player.LookDelta(0f, 0f);
        }
        var g = BraxPad.R;
        if (g == Vector2.zero || BraxPC.KursorWolny) return;
        BraxPC.OstatniObrot = Time.unscaledTime; float m = g.magnitude; g *= m;                          // kwadrat wychylenia: dokładnie przy małym, szybko przy pełnym
        player.LookDelta(g.x * 190f * dt * c, -g.y * 125f * dt * c);
    }

    static float Osk(KeyCode a, KeyCode a2, KeyCode b, KeyCode b2) => (Input.GetKey(b) || Input.GetKey(b2) ? 1f : 0f) - (Input.GetKey(a) || Input.GetKey(a2) ? 1f : 0f);

    void Ruch(bool pasazer, bool kursor)
    {
        var v = Vector2.zero;
        if (!pasazer)
        {
            bool pojazd = Pojazd;
            v = new Vector2(Osk(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow), Osk(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow));
            bool bieg = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            // chód .65 wychylenia, bieg pełne — jak kciuk na telefonie; w pojeździe zawsze pełny gaz i skręt
            if (!pojazd) v = Vector2.ClampMagnitude(v, 1f) * (bieg ? 1f : .65f);
            if (v == Vector2.zero && !kursor && BraxPad.Jest)
            {
                v = BraxPad.L; if (v == Vector2.zero) v = BraxPad.Krzyzak;
                if (pojazd && !Helikopter) v.y = BraxPad.RT > .03f || BraxPad.LT > .03f ? BraxPad.RT - BraxPad.LT : 0f;
            }
            if (pojazd && !Helikopter) v = new Vector2(Mathf.Clamp(v.x, -1f, 1f), Mathf.Clamp(v.y, -1f, 1f));
        }
        int qx = Mathf.RoundToInt(v.x * 50f), qy = Mathf.RoundToInt(v.y * 50f);
        // po powrocie okna albo zdarzeniu w świecie gra zeruje ruch sama: trzymany klawisz odnawiaj 5 razy na sekundę
        if (qx == ruchX && qy == ruchY && (qx == 0 && qy == 0 || Time.unscaledTime < nastRuch)) return;
        nastRuch = Time.unscaledTime + .2f;
        ruchX = qx; ruchY = qy;
        int klucz = (qx + 50) * 101 + (qy + 50);
        if (!ruchTeksty.TryGetValue(klucz, out var tekst)) ruchTeksty[klucz] = tekst = F(qx / 50f) + "," + F(qy / 50f);
        player.MoveInput(tekst);
    }

    // ---------------- ekran gry na PC: bez kół pod kciuki, akcja z klawiszem na dole pośrodku ----------------
    static bool En => BraxTeksty.Aktualny == BraxTeksty.Jezyk.EN;

    string Legenda()
    {
        if (player.championsCar && player.championsCar.Transitioning) return "";      // podpowiedzi do jazdy dopiero, gdy siedzi
        int tryb = BraxWalkaMM.Aktywna ? 5 : Helikopter ? 3 : player.championsCar ? 1 : player.vessel || player.rivaRide ? 2 : player.Swimming ? 4 : 0;
        int klucz = tryb * 16 + (BraxPC.Pad ? 2 + 4 * (int)BraxPad.Rodzaj : 0) + (En ? 1 : 0);
        if (klucz == legendaKlucz) return legenda;
        legendaKlucz = klucz;
        if (BraxPC.Pad)
            legenda = BraxPad.Podpisz(tryb == 1 ? (En ? "{RT} gas  ·  {LT} brake  ·  {A} handbrake  ·  {X} get out" : "{RT} gaz  ·  {LT} hamulec  ·  {A} ręczny  ·  {X} wysiądź")
                : tryb == 2 ? (En ? "{RT} throttle  ·  {LT} reverse  ·  {A} brake  ·  {X} get off" : "{RT} gaz  ·  {LT} wstecz  ·  {A} hamuj  ·  {X} zejdź")
                : tryb == 3 ? (En ? "{RT} up  ·  {LT} down  ·  left stick fly  ·  {X} get out" : "{RT} w górę  ·  {LT} w dół  ·  lewa gałka lot  ·  {X} wysiądź")
                : tryb == 5 ? (En ? "{RT} punches  ·  {B} kicks  ·  {LT} guard  ·  {A} dodge" : "{RT} ręce  ·  {B} nogi  ·  {LT} garda  ·  {A} unik")
                : tryb == 4 ? (En ? "{RT} fast  ·  {B} slow  ·  {LT} dive" : "{RT} szybko  ·  {B} wolno  ·  {LT} nurkuj")
                : (En ? "sticks move / camera  ·  {A} jump  ·  {X} action  ·  {RT} punch  ·  {B} kick  ·  {WSTECZ} map  ·  {START} menu" : "gałki ruch / kamera  ·  {A} skok  ·  {X} akcja  ·  {RT} cios  ·  {B} kop  ·  {WSTECZ} mapa  ·  {START} menu"));
        else
            legenda = tryb == 1 ? (En ? "W gas  ·  S brake  ·  SPACE handbrake  ·  E get out" : "W gaz  ·  S hamulec  ·  SPACJA ręczny  ·  E wysiądź")
                : tryb == 2 ? (En ? "W throttle  ·  S reverse  ·  SPACE brake  ·  E get off" : "W gaz  ·  S wstecz  ·  SPACJA hamuj  ·  E zejdź")
                : tryb == 3 ? (En ? "E up  ·  Q down  ·  WASD fly  ·  F get out" : "E w górę  ·  Q w dół  ·  WASD lot  ·  F wysiądź")
                : tryb == 5 ? (En ? "left click punches  ·  right click kicks  ·  Q guard  ·  SPACE dodge" : "lewy przycisk ręce  ·  prawy nogi  ·  Q garda  ·  SPACJA unik")
                : tryb == 4 ? (En ? "left click fast  ·  right click slow  ·  C dive" : "lewy przycisk szybko  ·  prawy wolno  ·  C nurkuj")
                : (En ? "WASD move  ·  SHIFT run  ·  mouse camera / punch / kick  ·  SPACE jump  ·  E action / talk  ·  M map  ·  J league  ·  T taxi  ·  ALT cursor  ·  ESC menu" : "WASD ruch  ·  SHIFT bieg  ·  myszka kamera / cios / kop  ·  SPACJA skok  ·  E akcja / rozmowa  ·  M mapa  ·  J liga  ·  T taxi  ·  ALT kursor  ·  ESC menu");
        podpowiedzPC = Time.unscaledTime + (tryb == 0 ? 8f : 10f);
        return legenda;
    }

    void HudPC()
    {
        if (BraxSafariMM.Trwa) { akcjaG = new Rect(-1000, -1000, 0, 0); return; }
        if (AkcjaWidoczna) AkcjaPC(); else akcjaG = new Rect(-1000, -1000, 0, 0);
        float y = ukSafe.y + m * .5f;
        if (BraxUstawienia.Licznik && LicznikTekst.Length > 0) { Pasek(LicznikTekst, y, 1f); y += s * .055f; }
        if (player.Swimming && !string.IsNullOrEmpty(kierunekLiny)) { Pasek(kierunekLiny, y, .95f); y += s * .055f; }
        // samolot z banerem w pobliżu: podpowiedź o zbliżeniu kamery
        if (BraxSamolot.Podpowiedz) { Pasek(BraxPC.Pad ? BraxPad.Podpisz(En ? "hold {RB}: zoom in on the plane" : "przytrzymaj {RB}: zbliżenie na samolot") : En ? "hold V: zoom in on the plane" : "przytrzymaj V: zbliżenie na samolot", y, 1f); y += s * .055f; }
        string l = Legenda();
        float a = Mathf.Clamp01(podpowiedzPC - Time.unscaledTime);
        if (a > 0f) Pasek(l, ukSafe.yMax - s * .075f, a);
    }

    void AkcjaPC()
    {
        float h = s * .062f;
        var st = BraxGui.Styl(Mathf.RoundToInt(h * .42f), true, TextAnchor.MiddleLeft);
        if (kontekstZmierzony != kontekstEkran) { kontekstZmierzony = kontekstEkran; kontekstSzer = BraxGui.Szerokosc(kontekstEkran, st); }
        float w = Mathf.Min(kontekstSzer + h * 1.75f, ukSafe.width * .8f);
        akcjaG = new Rect(ukSafe.center.x - w * .5f, ukSafe.yMax - s * .17f, w, h);
        bool wc = Wcis(PAkcja);
        BraxGui.Pigulka(akcjaG, wc ? new Color(BraxGui.Akcent.r, BraxGui.Akcent.g, BraxGui.Akcent.b, .75f) : new Color(.04f, .06f, .05f, .72f));
        BraxGui.ObrysZaokraglony(akcjaG, h * .5f, new Color(BraxGui.Akcent.r, BraxGui.Akcent.g, BraxGui.Akcent.b, wc ? 1f : .75f));
        var kl = new Rect(akcjaG.x + h * .28f, akcjaG.y + h * .17f, h * .66f, h * .66f);
        BraxGui.Zaokraglony(kl, BraxPC.Pad ? kl.height * .5f : kl.height * .22f, BraxGui.Biel);
        BraxGui.Napis(kl, BraxPC.Pad ? BraxPad.Znak("X") : Helikopter ? "F" : "E", BraxGui.Styl(Mathf.RoundToInt(h * .44f), true, TextAnchor.MiddleCenter), new Color(.05f, .07f, .05f, 1f), false);
        BraxGui.Napis(new Rect(kl.xMax + h * .26f, akcjaG.y, akcjaG.xMax - kl.xMax - h * .5f, h), kontekstEkran, BraxGui.Styl(Mathf.RoundToInt(h * .42f), true, TextAnchor.MiddleLeft), BraxGui.Biel);
    }

    // menu na PC: wyjście do Windows (telefon zamyka grę przyciskiem systemu). Dwa kliknięcia, żeby nie wyjść przypadkiem.
    void MenuPC()
    {
        if (menu.ekran != BraxMenuGry.Ekran.Glowne) { wyjscieDo = 0f; return; }
        float h = s * .062f, w = s * .46f;
        var r = new Rect(ukSafe.xMax - s * .05f - w, ukSafe.y + s * .05f, w, h);
        bool pewne = Time.unscaledTime < wyjscieDo;
        BraxGui.Pigulka(r, pewne ? new Color(.62f, .1f, .06f, .95f) : new Color(.16f, .17f, .17f, .95f));
        BraxGui.ObrysZaokraglony(r, h * .5f, new Color(1f, 1f, 1f, .4f));
        BraxGui.Napis(r, pewne ? (En ? "CLICK AGAIN TO QUIT" : "KLIKNIJ JESZCZE RAZ") : (En ? "QUIT GAME" : "WYJDŹ Z GRY"), BraxGui.Styl(Mathf.RoundToInt(h * .42f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        // ustawienie dowolnego pada: pod „WYJDŹ Z GRY”
        var u = new Rect(r.x, r.yMax + h * .3f, w, h);
        BraxGui.Pigulka(u, new Color(.16f, .17f, .17f, .95f)); BraxGui.ObrysZaokraglony(u, h * .5f, new Color(1f, 1f, 1f, .4f));
        BraxGui.Napis(u, En ? "SET UP CONTROLLER" : "USTAW PADA", BraxGui.Styl(Mathf.RoundToInt(h * .42f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        if (GUI.Button(u, GUIContent.none, GUIStyle.none)) { BraxPadKreator.Otworz(null); return; }
        if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return;
        if (!pewne) { wyjscieDo = Time.unscaledTime + 3f; return; }
        BraxUstawienia.Zapisz();
        Debug.Log("BRAX_PC wyjście z menu");
        Application.Quit();
    }
}
#endif
