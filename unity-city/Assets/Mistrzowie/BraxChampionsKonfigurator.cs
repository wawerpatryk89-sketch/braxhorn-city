using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// Wall and counter share the live image of the selected car. At the station the
// catalogue occupies the left part of the owner's artwork and all editing stays at the wall.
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
    BraxChampionsDrzwiSalonu drzwi;
    readonly System.Collections.Generic.List<int> tryby = new System.Collections.Generic.List<int>();
    int strona;
    static readonly Color Grafit = new Color(.075f, .078f, .089f), Ramka = new Color(.31f, .32f, .35f);
    // Saved configurations use 0 for the original finish. The last choice is the actual red wall swatch.
    public bool MaLakier(int indeks) => Ile > 0 && indeks >= 0 && indeks <= Ile;
    public Color KolorLakieru(int indeks) => lakiery[indeks == Ile ? 0 : indeks];
    int LakierPola(int pole) => pole == 0 ? Ile : pole;
    string NazwaLakieru(int indeks) => indeks == 0 ? "FABRYCZNY" : nazwy[indeks == Ile ? 0 : indeks];
    bool naAuto; MaterialPropertyBlock blok; Color[] wlasny;
    static readonly int Kolor = Shader.PropertyToID("_Color");

    int Ile => Mathf.Min(Mathf.Min(pola.Length, nazwy.Length), Mathf.Min(lakiery.Length, podglady.Length));
    int IleFelg => felgiGrupy != null && felgiNazwy != null && felgaWlasna != null && felgaWlasna.Length > 0 ? Mathf.Min(felgiGrupy.Length, felgiNazwy.Length) : 0;
    // the panel's modes, in the order its button walks them
    const int TrModel = 0, TrLakier = 1, TrFelgi = 2, TrRozmiar = 3, TrZaciski = 4, TrTablica = 5;
    static readonly string[] TrNazwy = { "MODEL", "LAKIER", "FELGI", "ROZMIAR", "ZACISKI", "TABLICA" };
    Color[] zaciskiWlasne; MaterialPropertyBlock blokZ;
    Renderer[] zaciski = new Renderer[0]; int[] zaciskiGniazda = new int[0];
    int tryb = TrModel;
    TouchScreenKeyboard klawiatura; bool edycja; string wpis = "";
    Texture2D tablicaTex; string tablicaNick; MaterialPropertyBlock blokT;
    static readonly int MainTex = Shader.PropertyToID("_MainTex");
    int IleRozm => oponyGrupy != null && cale != null ? Mathf.Min(oponyGrupy.Length, cale.Length) : 0;

    // Kolejność wystawy zmienia się między wydaniami. Zapamiętujemy identyfikator modelu.
    const string ZapisPliku = "brax_salon_plik_v2";
    static readonly string[] StareModele = { "roadster_bx10009","coupe_bx10013","gt6_bx10007","s2_spider_bx10008",
        "graphite_bx10014","metalik_bx10010","shooting_bx10012","hypergt_bx10018","grancoupe_bx10019",
        "vanta_bx10020","r9_bx10021","b69_bx10022","v77_bx10023","k88_bx10024","s62_bx10025","gt_bx10026" };
    int OstatniModel()
    {
        string key=PlayerPrefs.GetString(ZapisPliku,"");
        int stary=PlayerPrefs.GetInt(ZapisModel,0);
        if(key=="" && stary>=0 && stary<StareModele.Length)key=StareModele[stary];
        for(int k=0;k<modele.Length;k++)if(modele[k]!=null && modele[k].plik==key)return k;
        return 0;
    }

    public string[] wykonczenia = new string[0];
    public Color[] probkiFelg = new Color[0];
    RenderTexture[] miniatury;
    Camera kameraFelg;
    int nastepna=1;

    void ZwolnijFelgi()
    {
        if(miniatury!=null)foreach(var rt in miniatury)if(rt){rt.Release();Destroy(rt);}
        miniatury=null;nastepna=1;
        if(kameraFelg)Destroy(kameraFelg.gameObject);
        kameraFelg=null;
    }
    // Jeden kadr na klatkę podczas obsługi. Klonujemy wyłącznie pojedynczą obręcz, bez opony i auta.
    void PodgladFelg()
    {
        if(IleFelg<2 || !BraxChampionsStanowisko.Gra(this,0))return;
        if(miniatury==null)miniatury=new RenderTexture[IleFelg];
        if(nastepna>=miniatury.Length)return;
        int k=felga>0 && !miniatury[felga]?felga:nastepna;
        var wzor=felgiGrupy[k].transform.GetChild(0);
        if(!kameraFelg)
        {
            var o=new GameObject("BRAXHORN | podgląd obręczy");
            o.transform.SetParent(transform,false);
            o.transform.SetPositionAndRotation(transform.position+Vector3.up*50f,Quaternion.identity);
            kameraFelg=o.AddComponent<Camera>();
            kameraFelg.enabled=false;kameraFelg.orthographic=true;kameraFelg.aspect=1;
            kameraFelg.clearFlags=CameraClearFlags.SolidColor;
            kameraFelg.backgroundColor=new Color(.19f,.21f,.245f,1);
            kameraFelg.cullingMask=1<<WarstwaPodgladu;kameraFelg.useOcclusionCulling=false;
            kameraFelg.allowHDR=false;kameraFelg.allowMSAA=false;
            kameraFelg.nearClipPlane=.05f;kameraFelg.farClipPlane=5f;
        }
        var kopia=Instantiate(wzor.gameObject,kameraFelg.transform,false);
        try
        {
            kopia.transform.localPosition=Vector3.forward*2;
            kopia.transform.localRotation=Quaternion.Euler(0,180,0);
            kopia.transform.localScale=Vector3.one;
            foreach(var n in kopia.GetComponentsInChildren<Transform>(true))n.gameObject.layer=WarstwaPodgladu;
            kopia.SetActive(true);
            Bounds b=new Bounds(kopia.transform.position,Vector3.zero);
            foreach(var r in kopia.GetComponentsInChildren<Renderer>())b.Encapsulate(r.bounds);
            kameraFelg.orthographicSize=Mathf.Max(b.extents.x,b.extents.y)*1.075f;
            var rt=new RenderTexture(224,224,16,RenderTextureFormat.ARGB32){name="Felga | "+felgiNazwy[k]};
            miniatury[k]=rt;kameraFelg.targetTexture=rt;kameraFelg.Render();
            while(nastepna<miniatury.Length && miniatury[nastepna])nastepna++;
        }
        finally
        {
            kameraFelg.targetTexture=null;
            kopia.SetActive(false);Destroy(kopia);
        }
    }
    bool KadrKola(Camera cam,out Vector3 oko,out Quaternion obrot)
    {
        oko=Vector3.zero;obrot=Quaternion.identity;
        if(felga<=0 || felga>=IleFelg || !felgiGrupy[felga])return false;
        foreach(Transform k in felgiGrupy[felga].transform)
        {
            Vector3 poz=samochod.InverseTransformPoint(k.position);
            if(poz.x>=0 || poz.z<=0)continue;
            float d=.72f/Mathf.Tan(Mathf.Clamp(cam.fieldOfView,28,85)*Mathf.Deg2Rad*.5f);
            oko=k.position+(k.forward+samochod.forward*.22f+Vector3.up*.12f).normalized*d;
            obrot=Quaternion.LookRotation(k.position-oko,Vector3.up);
            return true;
        }
        return false;
    }
    void Miniatura(U ui,Vector3 a,Vector3 c,int slot)
    {
        int k=slot==0?felga:slot;
        if(k<=0 || miniatury==null || k>=miniatury.Length || !miniatury[k] ||
            !ui.Rzut(a,out var l) || !ui.Rzut(c,out var p))return;
        float w=Mathf.Min(p.x-l.x,p.y-l.y);
        if(w<=2)return;
        BraxGui.Tekstura(new Rect((l.x+p.x-w)/2,(l.y+p.y-w)/2,w,w),miniatury[k],Color.white);
    }

    void OnEnable()
    {
        BraxInterakcje.Dodaj(this);
        zacisk = Mathf.Clamp(PlayerPrefs.GetInt(ZapisZacisk, 0), 0, ZaciskiKolory.Length - 1);
        if (modele != null && modele.Length > 0) UstawModel(OstatniModel(), false);
        Maluj(Mathf.Clamp(PlayerPrefs.GetInt(Zapis, 0), 0, Ile));
        if (IleRozm > 0) rozmiar = Mathf.Clamp(PlayerPrefs.GetInt(ZapisRozm, 2), 0, IleRozm - 1);
        if (IleFelg > 0) Zaloz(Mathf.Clamp(PlayerPrefs.GetInt(ZapisFelg, 0), 0, IleFelg - 1));
        strona = model / ModeleNaStronie;
        if (siedziska != null) foreach (var s in siedziska) if (s) BraxChampionsStanowisko.Rejestruj(this, s, 0);
    }
    void OnDisable() { ZwolnijFelgi(); BraxInterakcje.Usun(this); Wstal(0); }

    // ---------------- the model
    /// <summary>The model m at the configurator: its copy on (the others off), its paint, wheels and tyres the screen's;
    /// the chosen paint, rims and size put on it.</summary>
    public void UstawModel(int m, bool zaloz = true)
    {
        if (modele == null || modele.Length == 0) return;
        int numer = Mathf.Clamp(m, 0, modele.Length - 1);
        if (modele[numer] == null || !modele[numer].korzen) return;
        if (drzwi) drzwi.ZamknijNatychmiast();
        potwierdzDo = -1f;
        model = numer;
        for (int i = 0; i < modele.Length; i++) if (modele[i] != null && modele[i].korzen) modele[i].korzen.SetActive(i == model);
        var md = modele[model];
        auto = md.nazwa;
        samochod = md.korzen ? md.korzen.transform : null;
        drzwi = samochod.GetComponentInChildren<BraxChampionsDrzwiSalonu>(true);
        widoczneCzesci = samochod.GetComponentsInChildren<Renderer>(true);
        stareWarstwy = new int[widoczneCzesci.Length];
        nadwozie = md.nadwozie ?? new Renderer[0]; gniazda = md.gniazda ?? new int[0];
        felgaWlasna = md.felgaWlasna ?? new Renderer[0]; felgiGrupy = md.felgiGrupy ?? new GameObject[0]; oponyGrupy = md.oponyGrupy ?? new GameObject[0];
        wlasny = null;                                           // (the new car's own paint is read again)
        zaciski = md.zaciski ?? new Renderer[0]; zaciskiGniazda = md.zaciskiGniazda ?? new int[0]; zaciskiWlasne = null;
        if (IleRozm > 0) rozmiar = Mathf.Clamp(rozmiar, 0, IleRozm - 1);
        Tablice();
        Zaciski(zacisk);
        if (!zaloz) return;
        Maluj(wybrany);
        if (IleFelg > 0) Zaloz(Mathf.Clamp(felga, 0, IleFelg - 1));
    }
    void WybierzModel(int m)
    {
        if (m == model) return;
        UstawModel(m);
        PlayerPrefs.SetInt(ZapisModel, model);
        PlayerPrefs.SetString(ZapisPliku,modele[model].plik);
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
        Zmiana();
        PlayerPrefs.SetInt(ZapisZacisk, zacisk);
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
        ZakonczEdycje();
        BraxTablica.Nick = s;
        Tablice();
        Zmiana();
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
        wybrany = Mathf.Clamp(k, 0, Ile);
        Zmiana();
        if (!Zywy) Obraz();                                      // (the live preview shows the car itself)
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
            BraxChampionsLakierSalonu.Ustaw(blok, r.sharedMaterials[g], wybrany == 0 ? wlasny[i] : KolorLakieru(wybrany), wybrany == 0);
            r.SetPropertyBlock(blok, g);
        }
    }
    // ---------------- the live preview (6.12, owner: "na konfiguratorze ma pokazać się moje auto, które chcę kupić"; "ustawiam tam
    // wszystko"): the screen's PODGLĄD and the counter monitor's show THE CAR AS CONFIGURED - the chosen model, paint, rims and
    // size, calipers, plates - from the ZOBACZ AUTO view, ten pictures a second while the player is at the configurator (the
    // screens' own cut-outs hidden for that moment, so they never film themselves); away from it the picture of the paint again
    Camera podgladKam; RenderTexture podgladRT; Material podgladMat; float podgladDo;
    Light lampaPodgladu;
    public const float PodgladZasieg = 30f;
    bool Zywy => podgladMat && podglad && podglad.sharedMaterial == podgladMat;
    void Obraz()
    {
        if (Ile <= 0) return;
        int obraz = wybrany == Ile ? 0 : wybrany;
        if (podglad && podglady[obraz]) podglad.sharedMaterial = podglady[obraz];
        if (podgladMonitor && podglady[obraz]) podgladMonitor.sharedMaterial = podglady[obraz];
    }
    const int WarstwaPodgladu = 30;
    Renderer[] widoczneCzesci = new Renderer[0];
    int[] stareWarstwy = new int[0];
    bool nowyKadr = true;
    float ruchDo;

    void Zmiana()
    {
        nowyKadr = true;
        potwierdzDo = -1f;
    }

    // Measure only active bodywork and wheels. Work in the side camera's own axes, so yaw
    // on the showroom plinth never enlarges the framing box diagonally.
    bool KadrBoczny(float aspect, out Quaternion obrot, out Vector3 cel, out float polWys, out float gleb)
    {
        var zBoku = -samochod.right + samochod.forward * .16f + Vector3.up * .18f;
        obrot = Quaternion.LookRotation(-zBoku, Vector3.up);
        Quaternion odw = Quaternion.Inverse(obrot);
        Vector3 od = samochod.position;
        Bounds b = default;
        bool jest = false;
        foreach (var r in widoczneCzesci)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            var rb = r.localBounds;
            var doSwiata = r.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var rog = new Vector3((i & 1) == 0 ? rb.min.x : rb.max.x,
                                      (i & 2) == 0 ? rb.min.y : rb.max.y,
                                      (i & 4) == 0 ? rb.min.z : rb.max.z);
                var v = odw * (doSwiata.MultiplyPoint3x4(rog) - od);
                if (jest) b.Encapsulate(v); else { b = new Bounds(v, Vector3.zero); jest = true; }
            }
        }
        cel = od + obrot * b.center;
        polWys = Mathf.Max(.15f, b.extents.y, b.extents.x / Mathf.Max(.1f, aspect)) * 1.13f;
        gleb = b.extents.z;
        return jest;
    }

    void LateUpdate()
    {
        if (!podglad || !samochod || Ile <= 0) return;
        PodgladFelg();
        var kam = Camera.main; if (!kam) return;
        bool blisko = BraxChampionsStanowisko.Gra(this, 0) || (kam.transform.position - podglad.transform.position).sqrMagnitude < PodgladZasieg * PodgladZasieg;
        if (!blisko) return;   // The last live view stays on both screens at a distance.
        if (Zywy && !nowyKadr && Time.unscaledTime >= ruchDo) return;
        if (Time.unscaledTime < podgladDo && !nowyKadr) return;
        podgladDo = Time.unscaledTime + .1f;
        if (!podgladKam)
        {
            // the cut-out's own proportion (it faces along the wall: its width is the larger of x / z)
            var pb = podglad.bounds; float sw = Mathf.Max(pb.size.x, pb.size.z), sh = Mathf.Max(.01f, pb.size.y);
            int w = 768, h = Mathf.Clamp(Mathf.RoundToInt(w * sh / Mathf.Max(.01f, sw)), 240, 768);
            podgladRT = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "konfigurator podgląd na żywo" };
            var go = new GameObject("konfigurator: kamera podglądu (auto w konfiguracji)"); go.transform.SetParent(transform, false);
            podgladKam = go.AddComponent<Camera>(); podgladKam.enabled = false; podgladKam.targetTexture = podgladRT;
            podgladKam.orthographic = true; podgladKam.aspect = (float)w / h;
            podgladKam.clearFlags = CameraClearFlags.SolidColor;
            podgladKam.backgroundColor = new Color(.16f, .17f, .19f);
            podgladKam.useOcclusionCulling = false;
            podgladKam.cullingMask = 1 << WarstwaPodgladu;
            var lampa = new GameObject("konfigurator: oświetlenie podglądu");
            lampa.transform.SetParent(go.transform, false);
            lampa.transform.localRotation = Quaternion.Euler(22f, -35f, 0f);
            lampaPodgladu = lampa.AddComponent<Light>();
            lampaPodgladu.type = LightType.Directional;
            lampaPodgladu.cullingMask = podgladKam.cullingMask;
            lampaPodgladu.shadows = LightShadows.None;
            lampaPodgladu.intensity = .85f;
            lampaPodgladu.enabled = false;
            podgladKam.nearClipPlane = .05f; podgladKam.allowMSAA = false; podgladKam.allowHDR = false;
            podgladMat = new Material(podglad.sharedMaterial) { name = "konfigurator podgląd na żywo" };
            podgladMat.mainTexture = podgladRT; if (podgladMat.HasProperty("_EmissionMap")) podgladMat.SetTexture("_EmissionMap", podgladRT);
        }
        if (!KadrBoczny(podgladKam.aspect, out var kier, out var srodek, out float wysokosc, out float gleb)) return;
        podgladKam.orthographicSize = wysokosc;
        podgladKam.farClipPlane = 2f * gleb + 4f;
        podgladKam.transform.SetPositionAndRotation(srodek - kier * Vector3.forward * (gleb + 2f), kier);
        // The preview sees only this car. Restore each layer before the game camera and physics
        // run; reverse order also restores a GameObject carrying several Renderers correctly.
        int zmienione = 0;
        try
        {
            for (; zmienione < widoczneCzesci.Length; zmienione++)
            {
                var r = widoczneCzesci[zmienione];
                if (!r) continue;
                stareWarstwy[zmienione] = r.gameObject.layer;
                r.gameObject.layer = WarstwaPodgladu;
            }
            lampaPodgladu.enabled = true;
            podgladKam.Render();
        }
        finally
        {
            lampaPodgladu.enabled = false;
            while (zmienione > 0)
            {
                int i = --zmienione;
                if (widoczneCzesci[i]) widoczneCzesci[i].gameObject.layer = stareWarstwy[i];
            }
        }
        podglad.sharedMaterial = podgladMat; if (podgladMonitor) podgladMonitor.sharedMaterial = podgladMat;
        nowyKadr = false;
    }
    void OnApplicationPause(bool pauza) { if (pauza) ZwolnijFelgi(); else nowyKadr = true; }
    void OnDestroy() { if (podgladRT) { podgladRT.Release(); Destroy(podgladRT); } if (podgladMat) Destroy(podgladMat); }

    // ---------------- the rims
    /// <summary>The rims k on the car (0 = its own).</summary>
    public void Zaloz(int k)
    {
        Zmiana();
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
        Debug.Log("BRAXHORN_KONFIGURATOR rozmiar=" + cale[rozmiar] + " felgi=" + felgiNazwy[felga] + " auto=" + auto);
    }
    void WybierzFelgi(int k)
    {
        if (k == felga) return;
        Zaloz(k);
        PlayerPrefs.SetInt(ZapisFelg, felga);
        Debug.Log("BRAXHORN_KONFIGURATOR felgi=" + felgiNazwy[felga] + " auto=" + auto);
    }

    void Wybierz(int k)
    {
        if (k == wybrany) return;
        Maluj(k);
        PlayerPrefs.SetInt(Zapis, wybrany);
        Debug.Log("BRAXHORN_KONFIGURATOR lakier=" + NazwaLakieru(wybrany) + " auto=" + auto);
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
            if ((tryb==TrFelgi || tryb==TrRozmiar) && KadrKola(cam,out oko,out obrot))return;
            if (drzwi && drzwi.pokazSilnik && drzwi.silnik)
            {
                float znak = drzwi.tylnySilnik ? -1f : 1f;
                oko = samochod.TransformPoint(new Vector3(-.65f, 1.78f, znak * 2.44f) * drzwi.skala);
                var celSilnika = samochod.TransformPoint(new Vector3(0f, .64f, znak * 1.28f) * drzwi.skala);
                obrot = Quaternion.LookRotation(celSilnika - oko, Vector3.up);
                return;
            }
            oko = okoAuta; var d = celAuta - okoAuta;
            obrot = d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, Vector3.up) : Quaternion.identity;
            return;
        }
        BraxChampionsStanowisko.Kadruj(cam, ekran.position, -ekran.forward, ekran.up, szer, wys, out oko, out obrot);
    }
    // a point of the picture (u from its left, v from its top, 0..1) on the wall
    Vector3 Punkt(float u, float v) => ekran.position + ekran.right * ((u - .5f) * szer) + ekran.up * ((.5f - v) * wys);

    const int NaStronie = 3, ModeleNaStronie = 4;
    int PojemnoscStrony => tryb == TrModel ? ModeleNaStronie : NaStronie;

    int LiczbaOpcji()
    {
        switch (tryb)
        {
            case TrModel: return modele.Length;
            case TrFelgi: return IleFelg;
            case TrRozmiar: return IleRozm;
            case TrZaciski: return ZaciskiKolory.Length;
            case TrLakier: return Ile + 1;
            default: return 1;
        }
    }

    int WybranaOpcja()
    {
        switch (tryb)
        {
            case TrModel: return model;
            case TrFelgi: return felga;
            case TrRozmiar: return rozmiar;
            case TrZaciski: return zacisk;
            case TrLakier: return wybrany;
            default: return 0;
        }
    }

    string NazwaOpcji(int k)
    {
        switch (tryb)
        {
            case TrModel: return Krotko(modele[k].nazwa);
            case TrFelgi: return felgiNazwy[k]+(k>0 && k<wykonczenia.Length?"\n"+wykonczenia[k]:"");
            case TrRozmiar: return cale[k] + "\"";
            case TrZaciski: return ZaciskiNazwy[k];
            default: return NazwaLakieru(k);
        }
    }

    void WybierzOpcje(int k)
    {
        switch (tryb)
        {
            case TrModel: WybierzModel(k); break;
            case TrFelgi: WybierzFelgi(k); break;
            case TrRozmiar: WybierzRozmiar(k); break;
            case TrZaciski: WybierzZaciski(k); break;
            case TrLakier: Wybierz(k); break;
        }
    }

    void ZmienTryb(int nowy)
    {
        if (nowy != TrTablica) ZakonczEdycje();
        tryb = nowy;
        strona = WybranaOpcja() / PojemnoscStrony;
        naAuto = false;
    }

    void ZakonczEdycje()
    {
        edycja = false;
        if (klawiatura != null) klawiatura.active = false;
        klawiatura = null;
    }

    void EdytujTablice()
    {
        if (edycja) { ZapiszNick(wpis); return; }
        wpis = BraxTablica.Nick;
        edycja = true;
        klawiatura = TouchScreenKeyboard.isSupported ? TouchScreenKeyboard.Open(wpis, TouchScreenKeyboardType.Default, false, false, false, false, "NICK NA TABLICĘ", BraxTablica.MaxZnakow) : null;
    }

    void KatalogNaScianie(U ui, int stron)
    {
        if (!ui.Rzut(Punkt(.035f, .19f), out var a) || !ui.Rzut(Punkt(.617f, .68f), out var b)) return;
        var ramka = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        if (ramka.width < ui.s * .40f || ramka.height < ui.s * .18f) return;
        float pad = ui.s * .009f;
        BraxGui.Zaokraglony(ramka, pad, new Color(.048f, .049f, .058f));
        BraxGui.Prostokat(new Rect(ramka.x, ramka.y, ramka.width, Mathf.Max(2f, pad * .6f)), U.Czerwien);
        float nag = ramka.height * .21f;
        ui.Tekst(new Rect(ramka.x + 2 * pad, ramka.y + pad, ramka.width - 4 * pad, nag - pad),
                 "KATALOG MODELI   " + (strona + 1) + " / " + stron, .028f, U.Krem, TextAnchor.MiddleLeft);
        float h = (ramka.height - nag - 3 * pad) * .5f;
        float w = (ramka.width - 3 * pad) * .5f;
        for (int j = 0; j < ModeleNaStronie; j++)
        {
            int k = strona * ModeleNaStronie + j;
            if (k >= modele.Length) break;
            var md = modele[k];
            if (md == null || !md.korzen) continue;
            var r = new Rect(ramka.x + pad + (j % 2) * (w + pad), ramka.y + nag + pad + (j / 2) * (h + pad), w, h);
            bool aktywny = k == model;
            string podpis = Krotko(md.nazwa);
            long cena = sprzedaz ? sprzedaz.Cena(md.plik) : -1;
            if (cena >= 0) podpis += "\n" + BraxPortfel.Kwota(cena);
            if (ui.Przycisk(r, podpis, aktywny ? U.Czerwien : Grafit, U.Krem, true, false, aktywny ? Color.white : Ramka)) WybierzModel(k);
        }
    }

    public void Panel(int i, U ui)
    {
        int n = Ile; if (n <= 0) return;
        if (!sprzedaz && !szukano) { szukano = true; sprzedaz = FindAnyObjectByType<BraxChampionsSalonSprzedaz>(); }
        tryby.Clear();
        if (modele != null && modele.Length > 0) tryby.Add(TrModel);
        if (nadwozie != null && nadwozie.Length > 0) tryby.Add(TrLakier);
        if (IleFelg > 1) tryby.Add(TrFelgi);
        if (IleFelg > 1 && IleRozm > 0) tryby.Add(TrRozmiar);
        if (zaciski.Length > 0) tryby.Add(TrZaciski);
        if (tablica && modele!=null && model<modele.Length && modele[model]?.tablice?.Length>0) tryby.Add(TrTablica);
        if (tryby.Count == 0) return;
        if (!tryby.Contains(tryb)) ZmienTryb(tryby[0]);

        // Two full-width rows inside the station's safe area. Categories remain visible; only
        // three choices share the lower row, even for the largest catalogue or wheel collection.
        var r = ui.dol;
        float p = Mathf.Max(3f, ui.s * .009f);
        float h = (r.height - 3 * p) * .5f;
        float y = r.y + p, y2 = y + h + p;
        float akcje = Mathf.Clamp(r.width * .24f, ui.s * .36f, r.width * .32f);
        float ax = r.xMax - akcje - p;
        float x = r.x + p, prawa = ax - p, szerPanelu = prawa - x;
        float tw = (szerPanelu - (tryby.Count - 1) * p) / tryby.Count;
        for (int t = 0; t < tryby.Count; t++)
        {
            int kod = tryby[t];
            var tr = new Rect(x + t * (tw + p), y, tw, h);
            string etykieta = kod == TrModel ? "KATALOG" : TrNazwy[kod];
            if (ui.Przycisk(tr, etykieta, kod == tryb ? U.Czerwien : Grafit, U.Krem, true, false, Ramka)) ZmienTryb(kod);
        }

        string plik = modele != null && model >= 0 && model < modele.Length ? modele[model]?.plik : null;
        long cena = sprzedaz && !string.IsNullOrEmpty(plik) ? sprzedaz.Cena(plik) : -1;
        bool zDrzwiami = drzwi && drzwi.Dostepne;
        float spojrz = zDrzwiami ? (akcje - p) * .48f : akcje;
        float szerDrzwi = akcje - spojrz - p;
        if (zDrzwiami && drzwi.pokrywa && drzwi.silnik)
        {
            spojrz = (akcje - 2f * p) / 3f;
            szerDrzwi = spojrz;
            if (ui.Przycisk(new Rect(ax + 2f * (spojrz + p), y, spojrz, h),
                drzwi.pokazSilnik ? "ZAMKNIJ" : "SILNIK", Grafit, U.Krem, true, false, Ramka))
            {
                drzwi.pokazSilnik = !drzwi.pokazSilnik;
                naAuto = true;
                Zmiana(); ruchDo = Time.unscaledTime + 1.5f;
            }
        }
        if (ui.Przycisk(new Rect(ax, y, spojrz, h), naAuto ? "EKRAN" : "ZOBACZ AUTO", Grafit, U.Krem, samochod, false, Ramka))
        { naAuto = !naAuto; if (!naAuto && drzwi) drzwi.pokazSilnik = false; }
        if (zDrzwiami && ui.Przycisk(new Rect(ax + spojrz + p, y, szerDrzwi, h),
            drzwi.Otwarte ? "ZAMKNIJ DRZWI" : "OTWÓRZ DRZWI", Grafit, U.Krem, true, false, Ramka))
        {
            drzwi.Ustaw(!drzwi.Otwarte);
            Zmiana();
            ruchDo = Time.unscaledTime + 1.5f;
        }
        bool twoje = cena >= 0 && sprzedaz.Ma(plik), potwierdz = Time.unscaledTime < potwierdzDo;
        string napis = cena < 0 ? "NIEDOSTĘPNY" : twoje ? "TWOJE · PARKING SALONU" :
            potwierdz ? "POTWIERDŹ · " + BraxPortfel.Kwota(cena) : "KUP · " + BraxPortfel.Kwota(cena);
        if (ui.Przycisk(new Rect(ax, y2, akcje, h), napis, U.Czerwien, U.Krem, cena >= 0 && !twoje, false, Ramka))
        {
            if (!potwierdz) potwierdzDo = Time.unscaledTime + 4f;
            else
            {
                potwierdzDo = -1f;
                sprzedaz.KupZKonfiguratora(plik, wybrany, felga, rozmiar, zacisk);
            }
        }

        int liczba = LiczbaOpcji(), stron = (liczba + PojemnoscStrony - 1) / PojemnoscStrony;
        strona = Mathf.Clamp(strona, 0, stron - 1);
        if (tryb == TrTablica)
        {
            string nick = edycja ? wpis + "_" : BraxTablica.Nick;
            ui.Pole(new Rect(x, y2, szerPanelu * .52f - p, h), "TABLICA", string.IsNullOrEmpty(nick) ? "SERYJNA" : nick, U.Krem);
            if (ui.Przycisk(new Rect(x + szerPanelu * .52f, y2, szerPanelu * .48f, h), edycja ? "ZAPISZ" : "WPISZ NICK", Grafit, U.Krem, true, false, Ramka))
                EdytujTablice();
        }
        else
        {
            float nav = stron > 1 ? Mathf.Max(h, ui.s * .10f) : 0f;
            if (stron > 1)
            {
                if (ui.Przycisk(new Rect(x, y2, nav, h), "◀", Grafit, U.Krem, strona > 0, false, Ramka)) strona--;
                if (ui.Przycisk(new Rect(prawa - nav, y2, nav, h), "▶", Grafit, U.Krem, strona + 1 < stron, false, Ramka)) strona++;
                x += nav + p; prawa -= nav + p;
            }
            int start = strona * PojemnoscStrony, koniec = Mathf.Min(liczba, start + PojemnoscStrony);
            if (tryb == TrModel && !naAuto)
            {
                ui.Pole(new Rect(x, y2, prawa - x, h), "WYBRANY MODEL  ·  " + (model + 1) + " / " + modele.Length, Krotko(auto), U.Krem);
                KatalogNaScianie(ui, stron);
            }
            else
            {
                float w = (prawa - x - (koniec - start - 1) * p) / (koniec - start);
                for (int k = start; k < koniec; k++)
                {
                    bool wybrane = k == WybranaOpcja();
                    var b = new Rect(x + (k - start) * (w + p), y2, w, h);
                    if (ui.Przycisk(b, NazwaOpcji(k), wybrane ? U.Czerwien : Grafit, U.Krem, true, false, wybrane ? Color.white : Ramka))
                        WybierzOpcje(k);
                    if (tryb == TrFelgi && k>0 && k<probkiFelg.Length)
                    {
                        BraxGui.Prostokat(new Rect(b.x+p,b.yMax-p*1.2f,b.width-2*p,p*.7f),probkiFelg[k]);
                        if(miniatury!=null && k<miniatury.Length && miniatury[k] && b.width>h*3.6f)
                            BraxGui.Tekstura(new Rect(b.x+p,b.y+p,h*.56f,h*.56f),miniatury[k],Color.white);
                    }
                    if (tryb == TrLakier || tryb == TrZaciski)
                    {
                        var farba = tryb == TrZaciski ? ZaciskiKolory[k] : k > 0 ? KolorLakieru(k) :
                            wlasny != null && wlasny.Length > 0 ? wlasny[0] : Color.gray;
                        BraxGui.Prostokat(new Rect(b.x + p, b.yMax - 1.2f * p, b.width - 2 * p, p * .70f), farba);
                    }
                }
            }
        }
        if (naAuto || tryb == TrModel) return;
        // The artwork remains touchable as well as the paged controls.
        for (int k = 0; k < n && tryby.Contains(TrLakier); k++)
        {
            var q = pola[k];
            Vector3 a = Punkt(q.xMin, q.yMin), b = Punkt(q.xMax, q.yMin), c = Punkt(q.xMax, q.yMax), d = Punkt(q.xMin, q.yMax);
            int lakier = LakierPola(k);
            if (ui.Dotyk(a, b, c, d)) { Wybierz(lakier); ZmienTryb(TrLakier); }
            if (lakier == wybrany) ui.Obrys(a, b, c, d, Color.white, Mathf.Max(2f, ui.s * .005f));
        }
        for (int k = 0; k < Mathf.Min(IleFelg, polaFelg != null ? polaFelg.Length : 0); k++)
        {
            var q = polaFelg[k];
            Vector3 a = Punkt(q.xMin, q.yMin), b = Punkt(q.xMax, q.yMin), c = Punkt(q.xMax, q.yMax), d = Punkt(q.xMin, q.yMax);
            Miniatura(ui,a,c,k);
            if (ui.Dotyk(a, b, c, d)) { WybierzFelgi(k); ZmienTryb(TrFelgi); }
            if (k == felga) ui.Obrys(a, b, c, d, Color.white, Mathf.Max(2f, ui.s * .005f));
        }
    }
    public void Wstal(int i)
    {
        if (drzwi) drzwi.ZamknijNatychmiast();
        ruchDo = Time.unscaledTime + 1.5f;
        Zmiana();
        naAuto = false;
        ZmienTryb(TrModel);
    }
}
