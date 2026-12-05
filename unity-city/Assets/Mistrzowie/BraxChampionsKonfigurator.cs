using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// MIASTO MISTRZÓW - the showroom's CONFIGURATOR, working (owner 30.11.2026 11:01, with his picture of the screen: "Ten obraz
// na ścianę konfiguratora i ma on być funkcjonalny że zmieniasz kolor itd"). His picture is the screen on the wall (KOLOR
// NADWOZIA, FELGI, PODGLĄD, OPCJE). AKCJA at the counter before it opens it the way the casino's games open
// (BraxChampionsStanowisko: the camera goes to the screen, the walking controls rest): a touch on one of the picture's eight
// paint swatches - or on the same paint in the bottom panel - repaints the real car standing by the configurator and the
// car in the picture's PODGLĄD (his picture's own car, cut out and repainted in the eight paints: the cut-out's material is
// swapped); ZOBACZ AUTO turns the camera to the real car, EKRAN back. The first paint (red) is the car's own.
// Nothing here is drawn by the code: the screen is his picture, the car is the collection's model, the paint is the
// model's own paint material given another colour (a property block on its renderers: the shared material is not touched).
// FELGI (owner 30.11 16:51 "felgi możesz wymienić"): the big rim on his picture gives the car its own rims back, the five small
// ones the five rims made in code (BraxChampionsFelgiKod) - the car's own rim hidden, the chosen set on; the camera goes to
// the car to show them. The two stools at the counter are its seats: sitting down opens it (16:51 "Normalnie siadasz, akcja
// i wybierasz"). ROZMIAR (18:08 "rozmiar można dać do wyboru od 17 do 21"): the code rims at 17-21" - the rim scaled, the
// tyre of that size on (a bigger rim, a lower tyre, the wheel the same). MODEL (17:44 "wszystkie samochody … powinny być w
// konfiguratorze"; 17:45 "musi się zgadzać z tym, co mamy na stanie"): every BRAXHORN car of the salon stands in turn at the
// configurator (one copy each, hidden but the chosen); the paint, the rims and the size carry over. TABLICA (17:51 "tablica
// rejestracyjna z nickiem gracza"): the player types his nick (the phone's keyboard; on a desktop the keys), it goes on the
// car's plates (BraxTablica) and is kept for his car. ZACISKI (17:44 "tarcze hamulcowe, kolory"): the brake calipers' colour.
// OPCJE do nothing yet. KUP (5.12, as the big games: configure, then buy what was configured): under ZOBACZ AUTO the model's
// salon price; a second touch within 4 s buys it from the wallet as the screen shows it - paint, rims, size, calipers, the
// nick's plates - and that car waits on the salon's car park (BraxChampionsSalonSprzedaz.KupZKonfiguratora).
public sealed class BraxChampionsKonfigurator : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu
{
    public const string Zapis = "brax_salon_konfigurator_lakier", ZapisFelg = "brax_salon_konfigurator_felgi", ZapisRozm = "brax_salon_konfigurator_rozmiar",
                        ZapisModel = "brax_salon_konfigurator_model", ZapisZacisk = "brax_salon_konfigurator_zaciski";

    /// <summary>One car the configurator can show (the editor fills them).</summary>
    [System.Serializable]
    public sealed class Model
    {
        public string nazwa, plik;
        public GameObject korzen;                                   // its copy at the configurator (only the chosen one on)
        public Renderer[] nadwozie = new Renderer[0];               // its paint: the renderer ...
        public int[] gniazda = new int[0];                          // ... and the slot (none: its paint is in its texture)
        public Renderer[] felgaWlasna = new Renderer[0];            // its own wheels
        public GameObject[] felgiGrupy = new GameObject[0];         // [0] null, then each design's four code rims
        public GameObject[] oponyGrupy = new GameObject[0];         // per size: its four code tyres
        public Renderer[] tablice = new Renderer[0];                // its plates: the renderer ...
        public int[] tabliceGniazda = new int[0];                   // ... and the slot
        public Renderer[] zaciski = new Renderer[0];                // its brake calipers: the renderer ...
        public int[] zaciskiGniazda = new int[0];                   // ... and the slot
    }
    // the calipers' colours ([0] the car's own)
    public static readonly string[] ZaciskiNazwy = { "SERYJNE", "CZERWONE", "CZARNE", "ŻÓŁTE", "NIEBIESKIE", "SREBRNE", "POMARAŃCZOWE" };
    public static readonly Color[] ZaciskiKolory = { Color.white, new Color(.72f, .04f, .04f), new Color(.05f, .05f, .055f), new Color(.95f, .72f, .05f),
                                                     new Color(.06f, .22f, .62f), new Color(.72f, .73f, .75f), new Color(.92f, .36f, .04f) };
    public int zacisk;
    public TextAsset tablica;                                       // the blank plate and its letters (the owner's car pack)
    public Model[] modele = new Model[0];
    public int model;

    public string nazwa = "KONFIGURATOR";
    public string auto = "";                                    // the car's name in the top bar
    public float promien = 2.4f;                                // AKCJA answers this near the counter (world metres)
    // the screen: its centre; +x = the picture's right, +y = its top (so its face looks along -z)
    public Transform ekran;
    public float szer = 6.6f, wys = 2.83f;                      // the picture's size on the wall (world metres)
    public Rect[] pola = new Rect[0];                           // the swatches on the picture: x, y from its left top, 0..1
    public string[] nazwy = new string[0];                      // their names
    public Color[] lakiery = new Color[0];                      // the paint each gives the car ([0] is not used: the car's own)
    public Renderer podglad;                                    // the PODGLĄD cut-out
    public Renderer podgladMonitor;                             // 5.12 the same picture on the counter's monitor: its PODGLĄD
    public Material[] podglady = new Material[0];               // its picture in each paint
    public Renderer[] nadwozie = new Renderer[0];               // the car's paint: the renderer ...
    public int[] gniazda = new int[0];                          // ... and the material slot on it
    public Transform samochod;                                  // the car (its root)
    public Vector3 okoAuta, celAuta;                            // ZOBACZ AUTO: the camera's place and what it looks at (world)
    public BraxSeat[] siedziska = new BraxSeat[0];              // the stools at the counter: sitting down opens the screen
    public string[] felgiNazwy = new string[0];                 // [0] the car's own rims, then the code designs
    public GameObject[] felgiGrupy = new GameObject[0];         // [0] null, then each design's set of four (off)
    public Renderer[] felgaWlasna = new Renderer[0];            // the car's own rim (hidden while a code set is on)
    public Rect[] polaFelg = new Rect[0];                       // the FELGI field on the picture: [0] the big rim, then the small ones
    public int felga;
    public GameObject[] oponyGrupy = new GameObject[0];         // per size: the four code tyres (on with a code rim)
    public int[] cale = { 17, 18, 19, 20, 21 };                 // the sizes (inches); the code rims are built at 19"
    public int rozmiar = 2;

    public int wybrany;
    public BraxChampionsSalonSprzedaz sprzedaz;                 // 5.12 the salon's sale: KUP buys the configured car
    float potwierdzDo = -1f; bool szukano;
    bool naAuto; MaterialPropertyBlock blok; Color[] wlasny;
    static readonly int Kolor = Shader.PropertyToID("_Color");

    int Ile => Mathf.Min(Mathf.Min(pola.Length, nazwy.Length), Mathf.Min(lakiery.Length, podglady.Length));
    int IleFelg => felgiGrupy != null && felgiNazwy != null && felgaWlasna != null && felgaWlasna.Length > 0 ? Mathf.Min(felgiGrupy.Length, felgiNazwy.Length) : 0;
    // the panel's modes, in the order its button walks them
    const int TrModel = 0, TrLakier = 1, TrFelgi = 2, TrRozmiar = 3, TrZaciski = 4, TrTablica = 5;
    static readonly string[] TrNazwy = { "MODEL", "LAKIER", "FELGI", "ROZMIAR", "ZACISKI", "TABLICA" };
    Color[] zaciskiWlasne; MaterialPropertyBlock blokZ;
    Renderer[] zaciski = new Renderer[0]; int[] zaciskiGniazda = new int[0];
    int tryb = TrLakier;
    TouchScreenKeyboard klawiatura; bool edycja; string wpis = "";
    Texture2D tablicaTex; string tablicaNick; MaterialPropertyBlock blokT;
    static readonly int MainTex = Shader.PropertyToID("_MainTex");
    int IleRozm => oponyGrupy != null && cale != null ? Mathf.Min(oponyGrupy.Length, cale.Length) : 0;

    void OnEnable()
    {
        BraxInterakcje.Dodaj(this);
        zacisk = Mathf.Clamp(PlayerPrefs.GetInt(ZapisZacisk, 0), 0, ZaciskiKolory.Length - 1);
        if (modele != null && modele.Length > 0) UstawModel(Mathf.Clamp(PlayerPrefs.GetInt(ZapisModel, 0), 0, modele.Length - 1), false);
        Maluj(Mathf.Clamp(PlayerPrefs.GetInt(Zapis, 0), 0, Mathf.Max(0, Ile - 1)));
        if (IleRozm > 0) rozmiar = Mathf.Clamp(PlayerPrefs.GetInt(ZapisRozm, 2), 0, IleRozm - 1);
        if (IleFelg > 0) Zaloz(Mathf.Clamp(PlayerPrefs.GetInt(ZapisFelg, 0), 0, IleFelg - 1));
        if (siedziska != null) foreach (var s in siedziska) if (s) BraxChampionsStanowisko.Rejestruj(this, s, 0);
    }
    void OnDisable() { BraxInterakcje.Usun(this); }

    // ---------------- the model
    /// <summary>The model m at the configurator: its copy on (the others off), its paint, wheels and tyres the screen's;
    /// the chosen paint, rims and size put on it.</summary>
    public void UstawModel(int m, bool zaloz = true)
    {
        if (modele == null || modele.Length == 0) return;
        model = Mathf.Clamp(m, 0, modele.Length - 1);
        for (int i = 0; i < modele.Length; i++) if (modele[i] != null && modele[i].korzen) modele[i].korzen.SetActive(i == model);
        var md = modele[model];
        auto = md.nazwa;
        samochod = md.korzen ? md.korzen.transform : null;
        nadwozie = md.nadwozie ?? new Renderer[0]; gniazda = md.gniazda ?? new int[0];
        felgaWlasna = md.felgaWlasna ?? new Renderer[0]; felgiGrupy = md.felgiGrupy ?? new GameObject[0]; oponyGrupy = md.oponyGrupy ?? new GameObject[0];
        wlasny = null;                                           // (the new car's own paint is read again)
        zaciski = md.zaciski ?? new Renderer[0]; zaciskiGniazda = md.zaciskiGniazda ?? new int[0]; zaciskiWlasne = null;
        Tablice();
        Zaciski(zacisk);
        if (!zaloz) return;
        Maluj(wybrany);
        if (IleFelg > 0) Zaloz(Mathf.Clamp(felga, 0, IleFelg - 1));
    }
    void WybierzModel(int m)
    {
        if (m == model) { naAuto = true; return; }
        UstawModel(m);
        PlayerPrefs.SetInt(ZapisModel, model);
        naAuto = true;
        Debug.Log("BRAXHORN_KONFIGURATOR model=" + auto);
    }
    static string Krotko(string n) => n != null && n.StartsWith("BRAXHORN ") ? n.Substring(9) : n;

    // ---------------- the calipers
    /// <summary>The chosen car's brake calipers in the colour k (0 = their own).</summary>
    public void Zaciski(int k)
    {
        zacisk = Mathf.Clamp(k, 0, ZaciskiKolory.Length - 1);
        int n = Mathf.Min(zaciski.Length, zaciskiGniazda.Length);
        if (zaciskiWlasne == null || zaciskiWlasne.Length != n)
        {
            zaciskiWlasne = new Color[n];
            for (int i = 0; i < n; i++)
            {
                var r = zaciski[i]; if (!r) continue;
                var ms = r.sharedMaterials; int g = zaciskiGniazda[i];
                zaciskiWlasne[i] = g >= 0 && g < ms.Length && ms[g] && ms[g].HasProperty(Kolor) ? ms[g].GetColor(Kolor) : Color.white;
            }
        }
        if (blokZ == null) blokZ = new MaterialPropertyBlock();
        for (int i = 0; i < n; i++)
        {
            var r = zaciski[i]; if (!r) continue;
            int g = zaciskiGniazda[i]; if (g < 0 || g >= r.sharedMaterials.Length) continue;
            r.GetPropertyBlock(blokZ, g);
            blokZ.SetColor(Kolor, zacisk == 0 ? zaciskiWlasne[i] : ZaciskiKolory[zacisk]);
            r.SetPropertyBlock(blokZ, g);
        }
    }
    void WybierzZaciski(int k)
    {
        Zaciski(k);
        PlayerPrefs.SetInt(ZapisZacisk, zacisk);
        naAuto = true;
        Debug.Log("BRAXHORN_KONFIGURATOR zaciski=" + ZaciskiNazwy[zacisk] + " auto=" + auto);
    }

    // ---------------- the plates
    /// <summary>The player's nick on the chosen car's plates (its own plates while he has none).</summary>
    void Tablice()
    {
        if (modele == null || modele.Length == 0 || !tablica) return;
        var md = modele[model]; if (md == null || md.tablice == null) return;
        string nick = BraxTablica.Nick;
        if (!string.IsNullOrEmpty(nick) && (!tablicaTex || tablicaNick != nick))
        {
            if (tablicaTex) Destroy(tablicaTex);
            tablicaTex = BraxTablica.Zrob(tablica.bytes, nick); tablicaNick = nick;
        }
        if (blokT == null) blokT = new MaterialPropertyBlock();
        int n = Mathf.Min(md.tablice.Length, md.tabliceGniazda != null ? md.tabliceGniazda.Length : 0);
        for (int i = 0; i < n; i++)
        {
            var r = md.tablice[i]; if (!r) continue;
            int g = md.tabliceGniazda[i];
            r.GetPropertyBlock(blokT, g);
            if (!string.IsNullOrEmpty(nick) && tablicaTex) blokT.SetTexture(MainTex, tablicaTex); else blokT.Clear();
            r.SetPropertyBlock(blokT, g);
        }
    }
    void ZapiszNick(string s)
    {
        edycja = false; klawiatura = null;
        BraxTablica.Nick = s;
        Tablice();
        naAuto = true;                                           // show it on the car
        Debug.Log("BRAXHORN_KONFIGURATOR tablica=" + BraxTablica.Nick + " auto=" + auto);
    }
    void Update()
    {
        if (!edycja) return;
        if (klawiatura != null)
        {
            wpis = BraxTablica.Normalizuj(klawiatura.text);
            if (klawiatura.status == TouchScreenKeyboard.Status.Done) ZapiszNick(wpis);
            else if (klawiatura.status == TouchScreenKeyboard.Status.Canceled || klawiatura.status == TouchScreenKeyboard.Status.LostFocus) { edycja = false; klawiatura = null; }
            return;
        }
        foreach (char c in Input.inputString)                    // (a desktop: the keys)
        {
            if (c == '\b') { if (wpis.Length > 0) wpis = wpis.Substring(0, wpis.Length - 1); }
            else if (c == '\n' || c == '\r') { ZapiszNick(wpis); return; }
            else wpis = BraxTablica.Normalizuj(wpis + c);
        }
    }

    // ---------------- the paint
    /// <summary>The car and the picture's car in the paint k (0 = the car's own red).</summary>
    public void Maluj(int k)
    {
        if (Ile <= 0) return;
        wybrany = Mathf.Clamp(k, 0, Ile - 1);
        if (podglad && podglady[wybrany]) podglad.sharedMaterial = podglady[wybrany];
        if (podgladMonitor && podglady[wybrany]) podgladMonitor.sharedMaterial = podglady[wybrany];
        int n = Mathf.Min(nadwozie.Length, gniazda.Length);
        if (wlasny == null || wlasny.Length != n)
        {
            // the car's own paint, read once from its material (before any block of ours is on it)
            wlasny = new Color[n];
            for (int i = 0; i < n; i++)
            {
                var r = nadwozie[i]; if (!r) continue;
                var ms = r.sharedMaterials; int g = gniazda[i];
                wlasny[i] = g >= 0 && g < ms.Length && ms[g] && ms[g].HasProperty(Kolor) ? ms[g].GetColor(Kolor) : Color.white;
            }
        }
        if (blok == null) blok = new MaterialPropertyBlock();
        for (int i = 0; i < n; i++)
        {
            var r = nadwozie[i]; if (!r) continue;
            int g = gniazda[i]; if (g < 0 || g >= r.sharedMaterials.Length) continue;
            r.GetPropertyBlock(blok, g);                         // (keeps what the car builder set on this slot)
            blok.SetColor(Kolor, wybrany == 0 ? wlasny[i] : lakiery[wybrany]);
            r.SetPropertyBlock(blok, g);
        }
    }
    // ---------------- the rims
    /// <summary>The rims k on the car (0 = its own).</summary>
    public void Zaloz(int k)
    {
        int n = IleFelg; if (n <= 0) return;
        felga = Mathf.Clamp(k, 0, n - 1);
        foreach (var r in felgaWlasna) if (r) r.enabled = felga == 0;
        for (int i = 1; i < felgiGrupy.Length; i++) if (felgiGrupy[i]) felgiGrupy[i].SetActive(i == felga);
        // the size: the chosen set's rims scaled from 19", that size's tyres on (none with the car's own wheels)
        int nr = IleRozm;
        if (nr > 0 && felga > 0 && felgiGrupy[felga])
        {
            var g = felgiGrupy[felga].transform;
            for (int c = 0; c < g.childCount; c++) g.GetChild(c).localScale = Vector3.one * (cale[rozmiar] / 19f);
        }
        for (int s = 0; s < nr; s++) if (oponyGrupy[s]) oponyGrupy[s].SetActive(felga > 0 && s == rozmiar);
    }
    void WybierzRozmiar(int s)
    {
        int nr = IleRozm; if (nr <= 0) return;
        rozmiar = Mathf.Clamp(s, 0, nr - 1);
        if (felga == 0 && IleFelg > 1) felga = 1;                 // (a size is a code rim's: the first design if the car's own were on)
        Zaloz(felga);
        PlayerPrefs.SetInt(ZapisRozm, rozmiar); PlayerPrefs.SetInt(ZapisFelg, felga);
        naAuto = true;
        Debug.Log("BRAXHORN_KONFIGURATOR rozmiar=" + cale[rozmiar] + " felgi=" + felgiNazwy[felga] + " auto=" + auto);
    }
    void WybierzFelgi(int k)
    {
        if (k == felga) { naAuto = true; return; }
        Zaloz(k);
        PlayerPrefs.SetInt(ZapisFelg, felga);
        naAuto = true;                                           // the picture's rims don't change: show them on the car
        Debug.Log("BRAXHORN_KONFIGURATOR felgi=" + felgiNazwy[felga] + " auto=" + auto);
    }

    void Wybierz(int k)
    {
        if (k == wybrany) return;
        Maluj(k);
        PlayerPrefs.SetInt(Zapis, wybrany);
        Debug.Log("BRAXHORN_KONFIGURATOR lakier=" + nazwy[wybrany] + " auto=" + auto);
    }

    // ---------------- AKCJA at the counter
    public string Kontekst(Vector3 gracz)
    {
        if (!ekran || Ile <= 0 || BraxChampionsStanowisko.Aktywne) return "";
        if (siedziska != null && siedziska.Length > 0) return "";       // sit on a stool (its own AKCJA: USIĄDŹ · KONFIGURATOR)
        var v = gracz - transform.position;
        if (Mathf.Abs(v.y) > 2.2f) return "";
        v.y = 0f;
        return v.sqrMagnitude <= promien * promien ? "KONFIGURATOR · LAKIER I FELGI" : "";
    }
    public bool Wykonaj(Vector3 gracz)
    {
        if (!ekran || Ile <= 0) return false;
        naAuto = false;
        BraxChampionsStanowisko.Wejdz(this, 0);
        return true;
    }

    // ---------------- at the screen
    public string Tytul(int i) => nazwa + (string.IsNullOrEmpty(auto) ? "" : " · " + auto);
    public void Kadr(int i, Camera cam, out Vector3 oko, out Quaternion obrot)
    {
        if (naAuto && samochod)
        {
            oko = okoAuta; var d = celAuta - okoAuta;
            obrot = d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, Vector3.up) : Quaternion.identity;
            return;
        }
        BraxChampionsStanowisko.Kadruj(cam, ekran.position, -ekran.forward, ekran.up, szer, wys, out oko, out obrot);
    }
    // a point of the picture (u from its left, v from its top, 0..1) on the wall
    Vector3 Punkt(float u, float v) => ekran.position + ekran.right * ((u - .5f) * szer) + ekran.up * ((.5f - v) * wys);

    public void Panel(int i, U ui)
    {
        int n = Ile; if (n <= 0) return;
        int nf = IleFelg, nr = IleRozm, nm = modele != null ? modele.Length : 0;
        var r = ui.dol; float p = ui.m, h = r.height - 2f * p, y = r.y + p;
        // the modes this car has, in the button's order: MODEL > LAKIER > FELGI > ROZMIAR > TABLICA
        var tryby = new System.Collections.Generic.List<int>();
        if (nm > 1) tryby.Add(TrModel);
        tryby.Add(TrLakier);
        if (nf > 0) tryby.Add(TrFelgi);
        if (nf > 0 && nr > 0) tryby.Add(TrRozmiar);
        if (zaciski.Length > 0) tryby.Add(TrZaciski);
        if (tablica) tryby.Add(TrTablica);
        if (!tryby.Contains(tryb)) tryb = TrLakier;
        if (tryb != TrTablica) edycja = false;
        bool fabryczny = nadwozie == null || nadwozie.Length == 0;
        // the bottom panel: what is chosen, the next mode, its choices, the look at the car
        var nazR = new Rect(r.x + p, y, r.width * .19f, h);
        string nick = edycja ? wpis + "_" : BraxTablica.Nick;
        ui.Pole(nazR, TrNazwy[tryb],
                tryb == TrModel ? Krotko(auto) : tryb == TrRozmiar ? (felga > 0 ? cale[rozmiar] + "\" · " + felgiNazwy[felga] : "SERYJNE")
                : tryb == TrFelgi ? felgiNazwy[felga] : tryb == TrTablica ? (string.IsNullOrEmpty(nick) ? "BEZ NICKU" : nick)
                : tryb == TrZaciski ? ZaciskiNazwy[zacisk]
                : fabryczny ? "FABRYCZNY" : nazwy[wybrany], U.Krem);
        var trR = new Rect(nazR.xMax + p, y + h * .1f, tryby.Count > 1 ? r.width * .1f : 0f, h * .8f);
        int nast = tryby[(tryby.IndexOf(tryb) + 1) % tryby.Count];
        if (tryby.Count > 1 && ui.Przycisk(trR, TrNazwy[nast], new Color(.16f, .16f, .18f), U.Krem, true, false)) tryb = nast;
        // ZOBACZ AUTO over KUP (the configured car's price)
        string plik = modele != null && model >= 0 && model < modele.Length && modele[model] != null ? modele[model].plik : null;
        if (!sprzedaz && !szukano) { szukano = true; sprzedaz = FindAnyObjectByType<BraxChampionsSalonSprzedaz>(); }
        long cena = sprzedaz && !string.IsNullOrEmpty(plik) ? sprzedaz.Cena(plik) : -1;
        float ah = cena >= 0 ? (h - p * .5f) * .5f : h;
        var autoR = new Rect(r.xMax - p - r.width * .17f, y, r.width * .17f, ah);
        if (cena >= 0)
        {
            var kupR = new Rect(autoR.x, autoR.yMax + p * .5f, autoR.width, ah);
            bool twoje = sprzedaz.Ma(plik), potwierdz = Time.unscaledTime < potwierdzDo;
            string napis = twoje ? "TWOJE · PARKING SALONU" : potwierdz ? "POTWIERDŹ · " + BraxPortfel.Kwota(cena) : "KUP · " + BraxPortfel.Kwota(cena);
            if (ui.Przycisk(kupR, napis, potwierdz ? U.Czerwien : new Color(.10f, .42f, .20f), U.Krem, !twoje, false, U.Zloto))
            {
                if (!potwierdz) potwierdzDo = Time.unscaledTime + 4f;
                else
                {
                    potwierdzDo = -1f;
                    sprzedaz.KupZKonfiguratora(plik, wybrany, felga, rozmiar, zacisk);
                }
            }
        }
        float sx = (tryby.Count > 1 ? trR.xMax : nazR.xMax) + p;
        var srR = new Rect(sx, y, autoR.x - sx - p, h);
        if (tryb == TrModel)
        {
            int rz = nm > 4 ? 2 : 1, wr = (nm + rz - 1) / rz;
            float bw = (srR.width - (wr - 1) * p * .5f) / wr, bh = (h * .8f - (rz - 1) * p * .5f) / rz;
            for (int k = 0; k < nm; k++)
            {
                int kr = k / wr, kc = k % wr;
                var b = new Rect(srR.x + kc * (bw + p * .5f), y + h * .1f + kr * (bh + p * .5f), bw, bh);
                bool ten = k == model;
                if (ui.Przycisk(b, Krotko(modele[k].nazwa), ten ? U.Czerwien : new Color(.16f, .16f, .18f), U.Krem, true, false, ten ? Color.white : new Color(1f, 1f, 1f, .25f))) WybierzModel(k);
            }
        }
        else if (tryb == TrZaciski)
        {
            int nz = ZaciskiKolory.Length;
            float bw = (srR.width - (nz - 1) * p * .5f) / nz;
            for (int k = 0; k < nz; k++)
            {
                var b = new Rect(srR.x + k * (bw + p * .5f), y + h * .1f, bw, h * .8f);
                var c = k == 0 && zaciskiWlasne != null && zaciskiWlasne.Length > 0 ? zaciskiWlasne[0] : ZaciskiKolory[k]; c.a = 1f;
                if (ui.Przycisk(b, "", c, U.Krem, true, false, k == zacisk ? Color.white : new Color(1f, 1f, 1f, .25f))) WybierzZaciski(k);
                if (k == zacisk) BraxGui.ObrysZaokraglony(new Rect(b.x - 3f, b.y - 3f, b.width + 6f, b.height + 6f), Mathf.Min(b.width, b.height) * .28f + 3f, Color.white);
            }
        }
        else if (tryb == TrTablica)
        {
            // the plate: WPISZ NICK opens the phone's keyboard (a desktop: type, ENTER), ZAPISZ puts it on the car
            var b = new Rect(srR.x, y + h * .1f, srR.width * .45f, h * .8f);
            if (ui.Przycisk(b, edycja ? "ZAPISZ" : "WPISZ NICK", edycja ? U.Czerwien : new Color(.16f, .16f, .18f), U.Krem, true, false))
            {
                if (edycja) ZapiszNick(wpis);
                else
                {
                    edycja = true; wpis = BraxTablica.Nick;
                    klawiatura = TouchScreenKeyboard.isSupported ? TouchScreenKeyboard.Open(wpis, TouchScreenKeyboardType.Default, false, false, false, false, "NICK NA TABLICĘ", BraxTablica.MaxZnakow) : null;
                }
            }
        }
        else if (tryb == TrRozmiar)
        {
            float bw = (srR.width - (nr - 1) * p * .5f) / nr;
            for (int k = 0; k < nr; k++)
            {
                var b = new Rect(srR.x + k * (bw + p * .5f), y + h * .1f, bw, h * .8f);
                bool ten = felga > 0 && k == rozmiar;
                if (ui.Przycisk(b, cale[k] + "\"", ten ? U.Czerwien : new Color(.16f, .16f, .18f), U.Krem, true, false, ten ? Color.white : new Color(1f, 1f, 1f, .25f))) WybierzRozmiar(k);
            }
        }
        else if (tryb == TrFelgi)
        {
            // twelve designs and the car's own: two rows of buttons past seven (owner 17:58 "więcej rodzai")
            int rz = nf > 7 ? 2 : 1, wr = (nf + rz - 1) / rz;
            float bw = (srR.width - (wr - 1) * p * .5f) / wr, bh = (h * .8f - (rz - 1) * p * .5f) / rz;
            for (int k = 0; k < nf; k++)
            {
                int kr = k / wr, kc = k % wr;
                var b = new Rect(srR.x + kc * (bw + p * .5f), y + h * .1f + kr * (bh + p * .5f), bw, bh);
                if (ui.Przycisk(b, felgiNazwy[k], k == felga ? U.Czerwien : new Color(.16f, .16f, .18f), U.Krem, true, false, k == felga ? Color.white : new Color(1f, 1f, 1f, .25f))) WybierzFelgi(k);
            }
        }
        else
        {
            float bw = (srR.width - (n - 1) * p * .5f) / n;
            for (int k = 0; k < n; k++)
            {
                var b = new Rect(srR.x + k * (bw + p * .5f), y + h * .1f, bw, h * .8f);
                var c = k == 0 && wlasny != null && wlasny.Length > 0 ? wlasny[0] : lakiery[k]; c.a = 1f;
                if (ui.Przycisk(b, "", c, U.Krem, true, false, k == wybrany ? Color.white : new Color(1f, 1f, 1f, .25f))) Wybierz(k);
                if (k == wybrany) BraxGui.ObrysZaokraglony(new Rect(b.x - 3f, b.y - 3f, b.width + 6f, b.height + 6f), Mathf.Min(b.width, b.height) * .28f + 3f, Color.white);
            }
        }
        if (ui.Przycisk(autoR, naAuto ? "EKRAN" : "ZOBACZ AUTO", U.Czerwien, U.Krem, samochod, true)) naAuto = !naAuto;
        if (naAuto) return;
        // the picture itself: a touch on a swatch or on a rim; the chosen ones framed
        for (int k = 0; k < n; k++)
        {
            var q = pola[k];
            Vector3 a = Punkt(q.xMin, q.yMin), b = Punkt(q.xMax, q.yMin), c = Punkt(q.xMax, q.yMax), d = Punkt(q.xMin, q.yMax);
            if (ui.Dotyk(a, b, c, d)) { tryb = TrLakier; Wybierz(k); }
            if (k == wybrany) ui.Obrys(a, b, c, d, Color.white, Mathf.Max(2f, ui.s * .005f));
        }
        for (int k = 0; k < Mathf.Min(nf, polaFelg != null ? polaFelg.Length : 0); k++)
        {
            var q = polaFelg[k];
            Vector3 a = Punkt(q.xMin, q.yMin), b = Punkt(q.xMax, q.yMin), c = Punkt(q.xMax, q.yMax), d = Punkt(q.xMin, q.yMax);
            if (ui.Dotyk(a, b, c, d)) { tryb = TrFelgi; WybierzFelgi(k); }
            if (k == felga && k > 0) ui.Obrys(a, b, c, d, Color.white, Mathf.Max(2f, ui.s * .005f));
        }
    }
    public void Wstal(int i) { naAuto = false; edycja = false; klawiatura = null; potwierdzDo = -1f; }
}
