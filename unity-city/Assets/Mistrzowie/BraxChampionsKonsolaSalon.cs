using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;

// MIASTO MISTRZÓW - THE LIVING ROOM'S TV, ITS REMOTE AND THE BRAXHORN PLAY CONSOLE (owner 10.12 06:04-06:08: "tą konsolę mi wstawisz
// w willi jakiejś na próbę ... musi być pilot normalnie ... wybieram sobie, czy chcę konsolę, czy chcę telewizor oglądać ... Jak
// włączę konsolę, to potem biorę joystick ... siedzę na fotelu ... I tak jakbym siedział i oglądał telewizor i tak może bym grał";
// 06:05 "te siadanie w fotelu trzeba tam poprawić i żeby było ładnie, można było oglądać"; 06:08 "zabiera postać z kadru, nie?
// I widać tak, jakbyś siedział i oglądał telewizor przed sobą ... A jak grasz w grę, to ma być joystick ... Widać lekko na
// ekranie. Chociaż z połowę joysticka wychodzi").
//
// Sitting down on a seat that faces the TV (the sofa's places, the armchair - registered with BraxChampionsStanowisko, as the
// casino's stools are) opens the living room's view: the player's body leaves the picture (his shadow stays) and the camera
// is his eyes in the seat, looking at the TV across the room - the room round it in the picture, the TV not filling the
// screen (a little nearer when he plays). The REMOTE at the bottom: TELEWIZJA (the TV's films, NASTĘPNY FILM), KONSOLA
// BRAXHORN PLAY, WYŁĄCZ, the console's volume. KONSOLA: the TV plays the owner's intro film (BRAXHORN_PLAY_START), then the
// console's menu (Assets/Mistrzowie/Konsola, BraxPlaySystem): the pad on the bench comes into his hands - half of it at the
// bottom of the picture, its buttons going down with his fingers - and the phone shows the pad's buttons to touch (the cross
// on the left, A B X Y on the right, START; a keyboard and a gamepad work too). The console's sound comes out of the TV
// (BraxKonsolaGlos), its picture is the TV's screen. WSTAŃ stands up (the console waits, paused); WYŁĄCZ turns it off.
//
// For a phone: the console thinks and draws on its own thread (its 960 x 540 picture 30 times a second), the main thread only
// copies the finished picture into the screen's texture; its pictures and fonts come from StreamingAssets/Mistrzowie/Konsola
// (publiczne.dat in the repository, wlasciciel.dat and start.mp4 from the owner's encrypted pack) read once, the first time
// the console is turned on. The saves (records, achievements, settings) in PlayerPrefs.
[DefaultExecutionOrder(5100)]
public sealed class BraxChampionsKonsolaSalon : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxStanowiskoBezPanelu
{
    // ---- set by the villa's builder (BraxChampionsWille)
    public Vector3 tvLokal;                         // the TV's screen centre (in the house's space: this object sits at its origin)
    public Vector3[] miejscaLokalne = new Vector3[0]; // the seats facing it (the house's space): the sofa's places, the armchair
    public BraxTelewizor telewizorSalonu;
    public BraxSeat[] miejscaSalonu = new BraxSeat[0];
    public Transform obudowa, pilot;
    public Transform pad;                           // the BRAXHORN PLAY pad lying by the console (into his hands when he plays)
    public Renderer diodaKonsoli;                   // the console's light line (blue while it is on)
    public string nazwa = "SALON";
    float skala = 1f;                               // the world's scale (the villas: K, this object's)
    Vector3 tvPunkt;

    const string Zapis = "BraxPlay_zapis";
    enum Tryb { Pilot, Konsola }
    BraxTelewizor tv; Renderer ekranTv; readonly List<BraxSeat> siedziska = new List<BraxSeat>();
    float nastSzukaj; Tryb tryb = Tryb.Pilot; int siedzi = -1;
    Camera kam; float fovBylo = -1f, fovTeraz; Transform glowa; BraxGymPlayer glowaGracza;
    readonly BraxChampionsStanowisko.Ui ukladTv = new BraxChampionsStanowisko.Ui();
    Bounds padPochylony;
    Quaternion widokDocelowy;
    bool kadrGotowy;
    Quaternion[] obrotyPrzyciskow = new Quaternion[0];
    Vector3 padPoz; Quaternion padObr; Transform padRodzic; bool padWRekach;
    Transform[] padPrzyciski = new Transform[0]; Vector3[] padSpoczynek = new Vector3[0];

    // ---- the console
    BraxPlaySystem sys; bool ladowanie, gotowe, wlaczona; string blad = "";
    Texture2D tex; Material matKonsola, matFilm; RenderTexture rtFilm; VideoPlayer vp; AudioSource glosFilmu; BraxKonsolaGlos glos;
    Thread watek; volatile bool watekDziala, wstrzymana; readonly object zamek = new object(), zamekKlatki = new object();
    uint[] gotowa; volatile bool nowaKlatka; volatile bool filmGra;
    int przyciski, zatrzask; volatile float osX, osY; volatile float wibruj;
    float glosnosc = .9f, czekaNaFilm;

    bool uruchomiono, polaczono;
    volatile Exception bladGry;
    void Start()
    {
        uruchomiono = true;
        PolaczSalon();
    }

    void OnEnable()
    {
        if (uruchomiono) PolaczSalon();
    }

    // Serialized links survive a scene save and keep the furniture together during the split. Only if a
    // link is missing, look inside this villa, including seats disabled by distance or floor culling.
    void PolaczSalon()
    {
        skala = Mathf.Max(.01f, transform.lossyScale.x);
        tvPunkt = transform.TransformPoint(tvLokal);
        nastSzukaj = Time.unscaledTime + 2f;
        var dom = transform.parent;
        if (!tv) tv = telewizorSalonu;
        if (!tv && dom)
            foreach (var t in dom.GetComponentsInChildren<BraxTelewizor>(true))
                if (!t.pion && t.maMiejsce && (t.transform.TransformPoint(t.srodekLokalny) - tvPunkt).sqrMagnitude < .04f * skala * skala)
                { tv = t; break; }
        ekranTv = tv ? tv.Ekran : null;
        polaczono = tv && ekranTv && miejscaLokalne.Length > 0;
        siedziska.Clear();
        BraxSeat[] zapas = null;
        for (int i = 0; i < miejscaLokalne.Length; i++)
        {
            var s = i < miejscaSalonu.Length ? miejscaSalonu[i] : null;
            if (!s && dom)
            {
                if (zapas == null) zapas = dom.GetComponentsInChildren<BraxSeat>(true);
                var p = transform.TransformPoint(miejscaLokalne[i]);
                foreach (var inne in zapas)
                    if (inne && !inne.lie && (inne.transform.position - p).sqrMagnitude < .04f * skala * skala)
                    { s = inne; break; }
            }
            siedziska.Add(s);
            if (s) BraxChampionsStanowisko.Rejestruj(this, s, i);
            else polaczono = false;
        }
        if (pad && padRodzic == null) { padRodzic = pad.parent; padPoz = pad.localPosition; padObr = pad.localRotation; ZnajdzPrzyciski(); }
    }

    // the pad's moving parts (the improved model's nodes: BX_A, BX_B, BX_X, BX_Y, BX_START, BX_Krzyzak, BX_GalkaL, BX_GalkaP)
    void ZnajdzPrzyciski()
    {
        string[] nazwy = { "BX_A", "BX_B", "BX_X", "BX_Y", "BX_START", "BX_Krzyzak", "BX_GalkaL", "BX_GalkaP" };
        padPrzyciski = new Transform[nazwy.Length]; padSpoczynek = new Vector3[nazwy.Length];
        obrotyPrzyciskow = new Quaternion[nazwy.Length];
        foreach (var t in pad.GetComponentsInChildren<Transform>(true))
            for (int i = 0; i < nazwy.Length; i++)
            {
                // Gałka i krzyżak mają dzieci z tym samym przedrostkiem.
                if (t.name != nazwy[i] && (padPrzyciski[i] || !t.name.StartsWith(nazwy[i], StringComparison.Ordinal))) continue;
                padPrzyciski[i] = t;
                padSpoczynek[i] = t.localPosition;
                obrotyPrzyciskow[i] = t.localRotation;
            }
    }

    // ================================================================ the seat's view (BraxChampionsStanowisko)
    public string Tytul(int i) => tryb == Tryb.Konsola ? "BRAXHORN PLAY" : tv && tv.wlaczony ? nazwa + " · TELEWIZJA" + (tv.CoLeci.Length > 0 ? " · " + tv.CoLeci : "") : nazwa + " · PILOT";
    public bool BezPanelu(int i) => tryb == Tryb.Konsola && wlaczona;

    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        kam = kamera; siedzi = i;
        var cel = tv ? tv.Srodek : tvPunkt;
        oko = Oko(i);
        // Na wprost środek TV wypada lekko nad środkiem kadru. W fotelu
        // z boku bliższe górne naroże już jest wyżej przez perspektywę.
        if (tv && ekranTv)
        {
            float naWprost = Vector3.Dot(tv.Przod, (oko - cel).normalized);
            cel -= Vector3.up * (.09f * ekranTv.bounds.size.y * Mathf.InverseLerp(.65f, .94f, naWprost));
        }
        var d = cel - oko; if (d.sqrMagnitude < 1e-4f) d = Vector3.forward;
        obrot = Quaternion.LookRotation(d.normalized, Vector3.up);
        widokDocelowy = obrot;
    }

    // his eyes: the seated body's head (it is hidden, its bones still pose), else over the seat
    Vector3 Oko(int i)
    {
        var g = BraxChampionsGry.Gracz;
        if (g && g != glowaGracza) { glowaGracza = g; glowa = null; if (g.visual) foreach (var t in g.visual.GetComponentsInChildren<Transform>(true)) if (t.name == "Head" || t.name.EndsWith(":Head")) { glowa = t; break; } }
        var s = i >= 0 && i < siedziska.Count ? siedziska[i] : null;
        var baza = s ? s.transform.position + Vector3.up * .78f * skala : tvPunkt;
        if (glowa && s && (glowa.position - baza).magnitude < 1.2f * skala) baza = glowa.position + Vector3.up * .06f * skala;
        if (s) baza -= s.transform.forward * .05f * skala;
        return baza;
    }

    public void Wstal(int i)
    {
        siedzi = -1; kadrGotowy = false;
        tryb = Tryb.Pilot; // next visit can resume via WRÓĆ DO GRY
        if (kam && fovBylo > 0f) kam.fieldOfView = fovBylo;
        fovBylo = -1f;
        PadOdloz();
        if (wlaczona) Wstrzymaj(true);
    }

    // ---- the bottom: the remote, or the pad's buttons while he plays
    public void Panel(int i, BraxChampionsStanowisko.Ui ui)
    {
        if (BezPanelu(i)) { PadNaEkranie(ui); return; }
        var r = ui.dol; float m = ui.m, h = r.height - 2f * m, y = r.y + m;
        bool tvOn = tv && tv.wlaczony && !wlaczona;
        float w = (r.width - 7f * m) / 6f;
        Rect R(int k, float ile = 1f) => new Rect(r.x + m + k * (w + m), y, w * ile + (ile - 1f) * m, h);
        ui.Pole(R(0), "PILOT", !tv ? "BRAK TV" : wlaczona ? "KONSOLA" : tvOn ? "TELEWIZJA" : "WYŁĄCZONY", BraxChampionsStanowisko.Ui.Zloto);
        if (ui.Przycisk(R(1), "TELEWIZJA", BraxChampionsStanowisko.Ui.Granat, BraxChampionsStanowisko.Ui.Krem, tv)) Telewizja();
        if (ui.Przycisk(R(2), "NASTĘPNY FILM", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, tvOn)) tv.Nastepny();
        if (ui.Przycisk(R(3), wlaczona ? "WRÓĆ DO GRY" : "KONSOLA\nBRAXHORN PLAY", BraxChampionsStanowisko.Ui.Czerwien, BraxChampionsStanowisko.Ui.Krem, tv && !ladowanie, true)) Konsola();
        if (ui.Przycisk(R(4), "WYŁĄCZ", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, tv && (tv.wlaczony || wlaczona))) Wylacz();
        var gl = R(5); var minus = new Rect(gl.x, gl.y, gl.width * .3f, gl.height); var plus = new Rect(gl.xMax - gl.width * .3f, gl.y, gl.width * .3f, gl.height);
        ui.Pole(new Rect(minus.xMax + m * .2f, gl.y, plus.x - minus.xMax - m * .4f, gl.height), "GŁOŚNOŚĆ", Mathf.RoundToInt(glosnosc * 10f).ToString(), BraxChampionsStanowisko.Ui.Krem);
        if (ui.Przycisk(minus, "−", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, glosnosc > .05f)) Glosnosc(-.1f);
        if (ui.Przycisk(plus, "+", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, glosnosc < .99f)) Glosnosc(.1f);
        if (ladowanie || blad.Length > 0) ui.Tekst(new Rect(r.x, r.y - ui.s * .06f, r.width, ui.s * .05f), ladowanie ? "ŁADOWANIE KONSOLI…" : blad, .024f, BraxChampionsStanowisko.Ui.Zloto);
    }

    void Glosnosc(float d)
    {
        glosnosc = Mathf.Clamp01(Mathf.Round((glosnosc + d) * 10f) / 10f);
        if (sys != null) sys.dzwiek.glosnoscOgolna = glosnosc;
        if (glosFilmu) glosFilmu.volume = glosnosc;
    }

    void Telewizja()
    {
        tryb = Tryb.Pilot; blad = "";
        if (wlaczona) WylaczKonsole();
        if (tv && !tv.wlaczony) tv.Wykonaj(tv.Srodek);
    }
    void Wylacz()
    {
        tryb = Tryb.Pilot; blad = "";
        if (wlaczona) WylaczKonsole();
        if (tv && tv.wlaczony) tv.Wylacz();
    }
    void Konsola()
    {
        if (!tv || !ekranTv || (!tv.obraz && !ekranTv.sharedMaterial)) { blad = "BRAK EKRANU TV"; return; }
        tryb = Tryb.Konsola;
        if (!wlaczona) WlaczKonsole(); else Wstrzymaj(false);
    }

    // ================================================================ the pad: on the phone's screen, in the keyboard, in his hands
    Rect krzyzR, startR, pilotR; readonly Rect[] przyR = new Rect[4]; float krzyzPromien;
    static readonly int[] Bity = { BraxPlayWejscie.A, BraxPlayWejscie.B, BraxPlayWejscie.X, BraxPlayWejscie.Y };
    static readonly string[] Litery = { "A", "B", "X", "Y" };
    static readonly Color[] Barwy = { new Color(.18f, .74f, .30f), new Color(.86f, .16f, .16f), new Color(.20f, .45f, .95f), new Color(.98f, .78f, .16f) };

    void PadNaEkranie(BraxChampionsStanowisko.Ui ui)
    {
        float s = ui.s, m = ui.m; var e = ui.ekran;
        krzyzPromien = s * .15f;
        var kc = new Vector2(e.x + m * 1.5f + krzyzPromien, e.yMax - m * 1.5f - krzyzPromien);
        krzyzR = new Rect(kc.x - krzyzPromien, kc.y - krzyzPromien, krzyzPromien * 2f, krzyzPromien * 2f);
        float rb = s * .056f, od = s * .085f; var bc = new Vector2(e.xMax - m * 1.5f - od - rb, e.yMax - m * 1.5f - od - rb);
        Vector2[] poz = { bc + new Vector2(0, od), bc + new Vector2(od, 0), bc + new Vector2(-od, 0), bc + new Vector2(0, -od) };
        for (int k = 0; k < 4; k++) przyR[k] = new Rect(poz[k].x - rb, poz[k].y - rb, rb * 2f, rb * 2f);

        pilotR = new Rect(e.xMax - m - s * .2f, ui.gora.y, s * .2f, ui.gora.height);
        startR = e.width >= 1.45f * s
            ? new Rect(pilotR.x - m - s * .18f, ui.gora.y, s * .18f, ui.gora.height)
            : new Rect(e.center.x - s * .09f, e.yMax - m - s * .07f, s * .18f, s * .06f);
        int b = przyciski;
        // the cross: a dark disc, its four arms, the one pressed lit
        BraxGui.Zaokraglony(krzyzR, krzyzPromien, new Color(0f, 0f, 0f, .32f));
        BraxGui.ObrysZaokraglony(krzyzR, krzyzPromien, new Color(1f, 1f, 1f, .25f));
        float ra = krzyzPromien * .34f, dl = krzyzPromien * .62f;
        var kol = new Color(1f, 1f, 1f, .22f); var wc = new Color(1f, .82f, .3f, .75f);
        BraxGui.Zaokraglony(new Rect(kc.x - ra, kc.y - dl - ra * .2f, ra * 2f, dl * 2f + ra * .4f), ra * .35f, kol);
        BraxGui.Zaokraglony(new Rect(kc.x - dl - ra * .2f, kc.y - ra, dl * 2f + ra * .4f, ra * 2f), ra * .35f, kol);
        if ((b & BraxPlayWejscie.Gora) != 0) BraxGui.Zaokraglony(new Rect(kc.x - ra, kc.y - dl - ra * .2f, ra * 2f, dl), ra * .35f, wc);
        if ((b & BraxPlayWejscie.Dol) != 0) BraxGui.Zaokraglony(new Rect(kc.x - ra, kc.y + ra * .2f, ra * 2f, dl), ra * .35f, wc);
        if ((b & BraxPlayWejscie.Lewo) != 0) BraxGui.Zaokraglony(new Rect(kc.x - dl - ra * .2f, kc.y - ra, dl, ra * 2f), ra * .35f, wc);
        if ((b & BraxPlayWejscie.Prawo) != 0) BraxGui.Zaokraglony(new Rect(kc.x + ra * .2f, kc.y - ra, dl, ra * 2f), ra * .35f, wc);
        // A B X Y in the menu's colours (the TV's legend: A green, B red, X blue, Y yellow)
        for (int k = 0; k < 4; k++)
        {
            bool w = (b & Bity[k]) != 0; var c = Barwy[k];
            BraxGui.Zaokraglony(przyR[k], rb, new Color(0f, 0f, 0f, .35f));
            BraxGui.Zaokraglony(new Rect(przyR[k].x + rb * .1f, przyR[k].y + rb * .1f, rb * 1.8f, rb * 1.8f), rb * .9f, new Color(c.r, c.g, c.b, w ? .95f : .55f));
            BraxGui.Napis(przyR[k], Litery[k], BraxGui.Styl(Mathf.RoundToInt(rb * .9f), true, TextAnchor.MiddleCenter), Color.white);
        }
        if (ui.Przycisk(startR, "START", new Color(0f, 0f, 0f, .45f), BraxChampionsStanowisko.Ui.Krem)) zatrzask |= BraxPlayWejscie.Start;
        if (ui.Przycisk(pilotR, "PILOT", BraxChampionsStanowisko.Ui.Szklo, BraxChampionsStanowisko.Ui.Krem, true, false, BraxChampionsStanowisko.Ui.Zloto)) { tryb = Tryb.Pilot; Wstrzymaj(true); PadOdloz(); }
    }

    // the fingers on the cross and the buttons (several at once: gas and steering), the keyboard, a gamepad
    void Czytaj()
    {
        int b = 0; float ox = 0f, oy = 0f;
        var kc = krzyzR.center;
        void Punkt(Vector2 g)
        {
            var d = g - kc;
            if (krzyzPromien > 0f && d.magnitude < krzyzPromien * 1.35f)
            {
                float dx = d.x / krzyzPromien, dy = d.y / krzyzPromien;
                if (d.magnitude > krzyzPromien * .18f)
                {
                    float a = Mathf.Atan2(-dy, dx) * Mathf.Rad2Deg;          // 0 right, 90 up
                    if (a > -67.5f && a < 67.5f) b |= BraxPlayWejscie.Prawo;
                    if (a > 22.5f && a < 157.5f) b |= BraxPlayWejscie.Gora;
                    if (a > 112.5f || a < -112.5f) b |= BraxPlayWejscie.Lewo;
                    if (a < -22.5f && a > -157.5f) b |= BraxPlayWejscie.Dol;
                    ox = Mathf.Clamp(dx, -1f, 1f); oy = Mathf.Clamp(dy, -1f, 1f);
                }
                return;
            }
            for (int k = 0; k < 4; k++) { var r = przyR[k]; var c = r.center; if ((g - c).magnitude < r.width * .62f) b |= Bity[k]; }
        }
        for (int t = 0; t < Input.touchCount; t++)
        {
            var to = Input.GetTouch(t);
            if (to.phase == TouchPhase.Ended || to.phase == TouchPhase.Canceled) continue;
            Punkt(new Vector2(to.position.x, Screen.height - to.position.y));
        }
        if (Input.touchCount == 0 && Input.GetMouseButton(0)) Punkt(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
        // the keyboard
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) b |= BraxPlayWejscie.Lewo;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) b |= BraxPlayWejscie.Prawo;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) b |= BraxPlayWejscie.Gora;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) b |= BraxPlayWejscie.Dol;
        if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.J)) b |= BraxPlayWejscie.A;
        if (Input.GetKey(KeyCode.Backspace) || Input.GetKey(KeyCode.K)) b |= BraxPlayWejscie.B;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.U)) b |= BraxPlayWejscie.X;
        if (Input.GetKey(KeyCode.I)) b |= BraxPlayWejscie.Y;
        if (Input.GetKey(KeyCode.P) || Input.GetKey(KeyCode.Tab)) b |= BraxPlayWejscie.Start;
        // a gamepad (Android maps its face buttons to joystick buttons 0-3, START to 7 or 10)
        if (Input.GetKey(KeyCode.JoystickButton0)) b |= BraxPlayWejscie.A;
        if (Input.GetKey(KeyCode.JoystickButton1)) b |= BraxPlayWejscie.B;
        if (Input.GetKey(KeyCode.JoystickButton2)) b |= BraxPlayWejscie.X;
        if (Input.GetKey(KeyCode.JoystickButton3)) b |= BraxPlayWejscie.Y;
        if (Input.GetKey(KeyCode.JoystickButton7) || Input.GetKey(KeyCode.JoystickButton10)) b |= BraxPlayWejscie.Start;
        try
        {
            float gx = Input.GetAxisRaw("Horizontal"), gy = -Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(gx) > .2f && ox == 0f) ox = gx; if (Mathf.Abs(gy) > .2f && oy == 0f) oy = gy;
        }
        catch (ArgumentException) { }
        przyciski = b | (zatrzask & BraxPlayWejscie.Start);
        lock (zamekWej) zatrzaskWatek |= b | zatrzask;
        zatrzask = 0;
        osX = ox; osY = oy;
    }
    int zatrzaskWatek; readonly object zamekWej = new object();

    static Vector3 Rog(Bounds b, int i)
    {
        var e = b.extents;
        return b.center + new Vector3((i & 1) == 0 ? -e.x : e.x,
                                     (i & 2) == 0 ? -e.y : e.y,
                                     (i & 4) == 0 ? -e.z : e.z);
    }

    // Raz przy podniesieniu, razem z uchwytami i gałkami. Punkt początkowy
    // zaimportowanego modelu nie musi wypadać na środku obudowy.
    void ZmierzPad()
    {
        bool pierwszy = true;
        var obrot = Quaternion.Euler(-52f, 0f, 0f);
        foreach (var r in pad.GetComponentsInChildren<Renderer>(true))
        {
            var b = r.localBounds;
            var doPada = pad.worldToLocalMatrix * r.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var v = obrot * Vector3.Scale(doPada.MultiplyPoint3x4(Rog(b, i)), pad.lossyScale);
                if (pierwszy) { padPochylony = new Bounds(v, Vector3.zero); pierwszy = false; }
                else padPochylony.Encapsulate(v);
            }
        }
        padPochylony.Expand(.012f * skala);
    }

    void PadWRekach()
    {
        if (!pad || !kam) return;
        if (!padWRekach) { padWRekach = true; pad.gameObject.SetActive(true); ZmierzPad(); }
        float tanV = Mathf.Tan(kam.fieldOfView * .5f * Mathf.Deg2Rad);
        var e = padPochylony.extents;
        BraxPlayKadr.Pad(tanV, kam.aspect, kam.nearClipPlane, skala, e.x, e.y, e.z, out float d, out float y);
        var lok = new Vector3(0f, y, d) - padPochylony.center;
        // the model lies face up (+Y), its shoulders away (+Z): tilted to his eyes
        pad.SetPositionAndRotation(kam.transform.position + kam.transform.rotation * lok, kam.transform.rotation * Quaternion.Euler(-52f, 0f, 0f));
        int b = przyciski;
        for (int k = 0; k < padPrzyciski.Length; k++)
        {
            var t = padPrzyciski[k]; if (!t) continue;
            bool w = k < 4 ? (b & Bity[k]) != 0 : k == 4 ? (b & BraxPlayWejscie.Start) != 0 : false;
            var p = padSpoczynek[k];
            if (k < 5) t.localPosition = p + (w ? new Vector3(0f, -.0016f, 0f) : Vector3.zero);           // down into the pad
            else if (k == 5)
            {
                float tx = ((b & BraxPlayWejscie.Prawo) != 0 ? 1f : 0f) - ((b & BraxPlayWejscie.Lewo) != 0 ? 1f : 0f), ty = ((b & BraxPlayWejscie.Gora) != 0 ? 1f : 0f) - ((b & BraxPlayWejscie.Dol) != 0 ? 1f : 0f);
                t.localRotation = obrotyPrzyciskow[k] * Quaternion.Euler(ty * 7f, 0f, -tx * 7f);                                   // its pressed arm down
            }
            else if (k == 6) t.localRotation = obrotyPrzyciskow[k] * Quaternion.Euler(-osY * 14f, 0f, -osX * 14f);              // the left stick leans
        }
    }
    void PadOdloz()
    {
        if (!pad || !padWRekach) return;
        padWRekach = false;
        pad.SetParent(padRodzic, false); pad.localPosition = padPoz; pad.localRotation = padObr;
        for (int k = 0; k < padPrzyciski.Length; k++) if (padPrzyciski[k]) { padPrzyciski[k].localPosition = padSpoczynek[k]; padPrzyciski[k].localRotation = obrotyPrzyciskow[k]; }
    }

    // ================================================================ every frame
    float wskazowkaOd;
    bool pokazano;
    void Podpowiedz()
    {
        if (!polaczono || !tv || Time.unscaledTime < wskazowkaOd) return;
        wskazowkaOd = Time.unscaledTime + .5f;
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz || !gracz.isActiveAndEnabled || BraxChampionsStanowisko.Aktywne) return;
        var poz = transform.InverseTransformPoint(gracz.transform.position);
        var odTv = poz - tvLokal;
        odTv.y = 0;
        if (odTv.sqrMagnitude > 64f || Mathf.Abs(poz.y) > 2f) pokazano = false;
        if (pokazano || Mathf.Abs(poz.y) > 1.4f || odTv.sqrMagnitude > 30.25f ||
            Time.unscaledTime < BraxChampionsGry.PanelDo) return;
        BraxChampionsGry.Ustaw("BRAXHORN PLAY · Usiądź przed TV i wybierz KONSOLA");
        BraxChampionsGry.PanelDo = Time.unscaledTime + 5f;
        pokazano = true;
    }

    void Update()
    {
        Podpowiedz();
        if ((!polaczono || !tv || !ekranTv) && Time.unscaledTime >= nastSzukaj) PolaczSalon();
        if (bladGry != null)
        {
            Debug.LogException(bladGry); bladGry = null;
            WylaczKonsole(); gotowe = false; blad = "BŁĄD GRY · WŁĄCZ KONSOLĘ PONOWNIE";
        }
        bool gra = siedzi >= 0 && BraxChampionsStanowisko.Gra(this, siedzi);
        if (!gra && siedzi >= 0) Wstal(siedzi);
        if (wlaczona)
        {
            if (gra && tryb == Tryb.Konsola) Czytaj(); else { przyciski = 0; osX = osY = 0f; }
            // the finished picture into the TV's texture
            lock (zamekKlatki) { if (nowaKlatka && tex) { tex.SetPixelData(gotowa, 0); nowaKlatka = false; tex.Apply(false, false); } }
            // isPlaying can stay false for a few frames after Play() on Android. Do not stop the
            // intro during buffering or when the player returns to the remote or leaves the seat.
            if (filmGra && gra && tryb == Tryb.Konsola)
            {
                if (czekaNaFilm > 0f)
                {
                    bool odtwarza = vp && vp.isPlaying && vp.time > .05;
                    if (odtwarza || Time.unscaledTime - czekaNaFilm > 3f)
                    {
                        czekaNaFilm = 0f;
                        if (!odtwarza)
                        {
                            if (vp) vp.Stop();
                            filmGra = false;
                            lock (zamek) sys.filmStartu = 0f;
                        }
                        wstrzymana = false;
                        if (glos) glos.wstrzymany = false;
                    }
                }
                if (czekaNaFilm <= 0f && !sys.FilmTrwa) { filmGra = false; if (vp) vp.Stop(); }
            }
            if (ekranTv && ekranTv.sharedMaterial != (filmGra ? matFilm : matKonsola)) ekranTv.sharedMaterial = filmGra ? matFilm : matKonsola;
            wibruj = 0f;                                               // (the phone's rumble: not yet - the pad on the screen has none)
            if (sys != null && sys.ZmienilSieZapis) { string z; lock (zamek) { z = sys.Zapis(); sys.ZmienilSieZapis = false; } PlayerPrefs.SetString(Zapis, z); PlayerPrefs.Save(); }
        }
        if (diodaKonsoli && diodaKonsoli.enabled != wlaczona) diodaKonsoli.enabled = wlaczona;
    }

    void LateUpdate()
    {
        bool gra = siedzi >= 0 && BraxChampionsStanowisko.Gra(this, siedzi);
        if (!gra || !kam || !tv) return;
        if (fovBylo < 0f) { fovBylo = kam.fieldOfView; fovTeraz = fovBylo; }
        if (!ekranTv || Screen.width < 1 || Screen.height < 1) return;
        // Stanowisko obraca kamerę od wcześniejszego widoku gracza. Gdy TV jest
        // jeszcze za plecami, jego naroża nie wyznaczają kąta widzenia.
        if (!kadrGotowy && Quaternion.Angle(kam.transform.rotation, widokDocelowy) > 4f) return;
        kadrGotowy = true;
        ukladTv.Uklad(kam);
        var safe = ukladTv.ekran;
        float w = Screen.width, h = Screen.height, s = ukladTv.s;
        float bok = Mathf.Max(safe.xMin, w - safe.xMax) / w;
        var kadr = new BraxPlayKadr();
        var b = ekranTv.localBounds;
        var doKamery = kam.transform.worldToLocalMatrix * ekranTv.localToWorldMatrix;
        for (int i = 0; i < 8; i++)
        {
            var p = doKamery.MultiplyPoint3x4(Rog(b, i));
            kadr.Dodaj(p.x, p.y, p.z);
        }
        bool komunikat = Time.unscaledTime < BraxChampionsGry.BlyskDo && !string.IsNullOrEmpty(BraxChampionsGry.Blysk);
        float gora = ukladTv.gora.yMax + (komunikat ? .112f * s : 0f);
        float tanV = kadr.Tangens(kam.aspect, bok, gora / h, (h - safe.yMax) / h, s / w, s / h,
                                  BezPanelu(siedzi), ladowanie || blad.Length > 0);
        float wymagane = Mathf.Clamp(2f * Mathf.Atan(tanV) * Mathf.Rad2Deg, 18f, 150f);
        // Po obrocie telefonu poszerzamy od razu. Zbliżenie może być płynne.
        fovTeraz = Mathf.Max(wymagane, Mathf.Lerp(fovTeraz, wymagane, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f)));
        kam.fieldOfView = fovTeraz;
        if (tryb == Tryb.Konsola && wlaczona) PadWRekach(); else PadOdloz();
    }

    // ================================================================ the console on, off, paused
    void WlaczKonsole()
    {
        if (ladowanie || !tv) return;
        if (!gotowe) { StartCoroutine(Laduj()); return; }
        wlaczona = true; blad = "";
        tv.enabled = false;                                          // the TV's own player lets go of its screen
        if (!tex) { tex = new Texture2D(BraxPlayEkran.W, BraxPlayEkran.H, TextureFormat.RGBA32, false) { name = "BRAXHORN PLAY ekran", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; }
        var baza = tv.obraz ? tv.obraz : ekranTv ? ekranTv.sharedMaterial : null;
        if (!matKonsola && baza) { matKonsola = new Material(baza) { name = "BRAXHORN PLAY konsola" }; Tekstura(matKonsola, tex, true); }
        // the owner's intro film first (the console waits for it)
        string film = Sciezka("start.mp4");
        sys.filmStartu = 0f; filmGra = false;
        if (Plik(film))
        {
            if (!vp)
            {
                var g = new GameObject("BRAXHORN PLAY | film startowy"); g.transform.SetParent(transform, false); g.transform.position = tv.Srodek;
                vp = g.AddComponent<VideoPlayer>(); glosFilmu = g.AddComponent<AudioSource>();
                glosFilmu.spatialBlend = 1f; glosFilmu.rolloffMode = AudioRolloffMode.Linear; glosFilmu.minDistance = 3f * skala; glosFilmu.maxDistance = 11f * skala;
                vp.playOnAwake = false; vp.isLooping = false; vp.source = VideoSource.Url; vp.renderMode = VideoRenderMode.RenderTexture;
                vp.audioOutputMode = VideoAudioOutputMode.AudioSource; vp.controlledAudioTrackCount = 1; vp.EnableAudioTrack(0, true); vp.SetTargetAudioSource(0, glosFilmu);
                rtFilm = new RenderTexture(1280, 720, 0) { name = "BRAXHORN PLAY film" }; rtFilm.Create(); vp.targetTexture = rtFilm;
                if (baza) { matFilm = new Material(baza) { name = "BRAXHORN PLAY film" }; Tekstura(matFilm, rtFilm, false); }
            }
            glosFilmu.volume = glosnosc;
            vp.url = film; vp.Play(); filmGra = true; sys.filmStartu = 6.4f; czekaNaFilm = Time.unscaledTime;
        }
        if (ekranTv) ekranTv.sharedMaterial = filmGra && matFilm ? matFilm : matKonsola;
        sys.dzwiek.glosnoscOgolna = glosnosc;
        lock (zamek) sys.Wlacz();
        if (!glos) glos = BraxKonsolaGlos.Zrob(transform, tv.Srodek, 12f * skala);
        glos.zrodlo = sys.dzwiek; glos.wstrzymany = false;
        wstrzymana = czekaNaFilm > 0f; if (glos) glos.wstrzymany = wstrzymana; Watek();
        Debug.Log("BRAXHORN_PLAY konsola włączona · " + nazwa + (filmGra ? " · film startowy" : " · bez filmu startowego"));
    }

    void WylaczKonsole()
    {
        if (!wlaczona) return;
        wlaczona = false; tryb = Tryb.Pilot;
        watekDziala = false; if (watek != null && !watek.Join(500)) Debug.LogWarning("BRAXHORN_PLAY wątek nie zakończył się w 0,5 s");
        watek = null;
        lock (zamek) { sys.Wylacz(); PlayerPrefs.SetString(Zapis, sys.Zapis()); PlayerPrefs.Save(); }
        if (glos) glos.wstrzymany = true;
        if (vp) vp.Stop(); filmGra = false; czekaNaFilm = 0f;
        PadOdloz();
        if (tv) { tv.enabled = true; tv.Wylacz(); }
        Debug.Log("BRAXHORN_PLAY konsola wyłączona");
    }

    void Wstrzymaj(bool w)
    {
        if (!wlaczona) return;
        if (w)
        {
            przyciski = zatrzask = 0; osX = osY = 0f;
            lock (zamekWej) zatrzaskWatek = 0;
        }
        if (!w && czekaNaFilm > 0f) { czekaNaFilm = Time.unscaledTime; if (vp && filmGra) vp.Play(); tryb = Tryb.Konsola; return; }
        wstrzymana = w; if (glos) glos.wstrzymany = w;
        if (vp && filmGra) { if (w) vp.Pause(); else vp.Play(); }
        if (!w) tryb = Tryb.Konsola;
    }

    void OnDisable()
    {
        if (siedzi >= 0 && BraxChampionsStanowisko.Gra(this, siedzi)) BraxChampionsStanowisko.Wstan();
        if (siedzi >= 0) Wstal(siedzi);
        StopAllCoroutines(); ladowanie = false; tryb = Tryb.Pilot;
        WylaczKonsole();
    }
    void OnDestroy()
    {
        watekDziala = false;
        if (tex) Destroy(tex);
        if (matKonsola) Destroy(matKonsola);
        if (matFilm) Destroy(matFilm);
        if (rtFilm) { rtFilm.Release(); Destroy(rtFilm); }
    }

    // the console thinks and draws on its own thread, 30 pictures a second; the main thread copies the finished one
    void Watek()
    {
        if (watek != null) return;
        if (gotowa == null) gotowa = new uint[BraxPlayEkran.W * BraxPlayEkran.H];
        watekDziala = true;
        watek = new Thread(() =>
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); double ost = 0;
            while (watekDziala)
            {
                double t0 = sw.Elapsed.TotalSeconds;
                if (wstrzymana) { ost = t0; Thread.Sleep(40); continue; }
                float dt = (float)Math.Min(.1, t0 - ost); ost = t0;
                int b = przyciski; lock (zamekWej) { b |= zatrzaskWatek; zatrzaskWatek = 0; }
                try
                {
                    lock (zamek) { sys.Klatka(dt, b, osX, osY); sys.Rysuj(); }
                    lock (zamekKlatki) { Buffer.BlockCopy(sys.ekran.px, 0, gotowa, 0, gotowa.Length * 4); nowaKlatka = true; }
                }
                catch (Exception e) { bladGry = e; break; }
                int ms = 33 - (int)((sw.Elapsed.TotalSeconds - t0) * 1000.0);
                if (ms > 1) Thread.Sleep(ms);
            }
        }) { IsBackground = true, Name = "BRAXHORN PLAY" };
        watek.Start();
    }

    // ---- its files: read once (StreamingAssets is inside the APK on Android: UnityWebRequest), parsed off the main thread
    static string Sciezka(string plik) => Application.streamingAssetsPath.TrimEnd('/') + "/Mistrzowie/Konsola/" + plik;
    static string Url(string p) => p.Contains("://") ? p : "file://" + p;
    static bool Plik(string p) => p.Contains("://") || System.IO.File.Exists(p);

    IEnumerator Laduj()
    {
        ladowanie = true; blad = "";
        var dane = new List<byte[]>();
        foreach (var n in new[] { "publiczne.dat", "wlasciciel.dat" })
        {
            using (var r = UnityWebRequest.Get(Url(Sciezka(n))))
            {
                r.timeout = 20;
                yield return r.SendWebRequest();
                var zawartosc = r.result == UnityWebRequest.Result.Success ? r.downloadHandler.data : null;
                if (zawartosc != null && zawartosc.Length > 0) dane.Add(zawartosc);
                else Debug.Log("BRAXHORN_PLAY brak " + n + " (" + r.error + ")");
            }
        }
        if (dane.Count == 0) { ladowanie = false; tryb = Tryb.Pilot; blad = "BRAK PLIKÓW KONSOLI"; yield break; }
        var s = new BraxPlaySystem(); int ile = 0; Exception ex = null;
        var t = new Thread(() => { try { foreach (var d in dane) ile += BraxPlayDane.Wczytaj(d, s); } catch (Exception e) { ex = e; } }) { IsBackground = true };
        t.Start();
        while (t.IsAlive) yield return null;
        ladowanie = false;
        if (ex != null || s.czcionki.Count == 0) { tryb = Tryb.Pilot; blad = "KONSOLA · BŁĄD PLIKÓW"; if (ex != null) Debug.LogException(ex); yield break; }
        s.wibracja = sek => wibruj = Mathf.Max(wibruj, sek);
        var z = PlayerPrefs.GetString(Zapis, ""); if (z.Length > 0) s.Wczytaj(z);
        sys = s; gotowe = true;
        Debug.Log("BRAXHORN_PLAY pliki: " + ile + " obrazów, " + s.czcionki.Count + " czcionek");
        if (tryb == Tryb.Konsola && siedzi >= 0 && BraxChampionsStanowisko.Gra(this, siedzi)) Konsola();
    }

    // the console's picture on the TV's screen material: its rows go from the top (flipped), the screen glows with it
    static void Tekstura(Material m, Texture t, bool odwroc)
    {
        foreach (var n in new[] { "_MainTex", "_BaseMap", "_EmissionMap" })
        {
            if (!m.HasProperty(n)) continue;
            m.SetTexture(n, t); m.SetTextureScale(n, new Vector2(1f, odwroc ? -1f : 1f)); m.SetTextureOffset(n, new Vector2(0f, odwroc ? 1f : 0f));
        }
    }
}
