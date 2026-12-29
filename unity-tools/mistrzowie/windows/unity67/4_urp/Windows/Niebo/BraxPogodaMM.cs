#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;

// POGODA (właściciel 25.12: „ma być deszcz, załamanie pogody, ostry wiatr; na próbę częściej”): chmury płyną z wiatrem, przychodzi front, deszcz, burza z błyskawicami
// i porywami, potem ulica schnie. NaProbe = true: front co ok. 8 minut gry; później wystarczy zmienić na false (raz na 1–2 dni gry).
// Właściciel 26.12, 03:08: „lekki deszcz, ulewa, wichura; deszczyk częściej, ulewa i wichura rzadziej” → osobne stany, proporcje w tabeli Czestosc.
// Klawisze do sprawdzania: F7 następna pogoda, F9 następna pora dnia.
public sealed class BraxPogodaMM : MonoBehaviour
{
    public const bool NaProbe = true;
    // docelowo (właściciel 26.12, 04:41): deszczyk co parę dni gry, ulewa mniej więcej raz w tygodniu, wichura i burza rzadziej, huragan raz na kilka tygodni; losowane raz na dobę gry
    static readonly (Stan s, float naDobe)[] NaDobe = { (Stan.Huragan, .02f), (Stan.Burza, .06f), (Stan.Wichura, .07f), (Stan.Ulewa, .14f), (Stan.Mzawka, .30f) };
    public enum Stan { Slonce, Chmury, Mzawka, Ulewa, Wichura, Burza, Huragan, Schnie }
    /// <summary>co przychodzi po chmurach, w procentach (do ustawienia z właścicielem): przejdzie bokiem, mżawka, ulewa, wichura, burza</summary>
    static readonly (Stan s, int ile)[] Czestosc = { (Stan.Slonce, 15), (Stan.Mzawka, 50), (Stan.Ulewa, 17), (Stan.Wichura, 8), (Stan.Burza, 8), (Stan.Huragan, 2) };
    Stan PoChmurach() { int x = los.Next(100); foreach (var c in Czestosc) if ((x -= c.ile) < 0) return c.s; return Stan.Mzawka; }
    Stan NaDzis() { double x = los.NextDouble() * 2.0; foreach (var c in NaDobe) if ((x -= c.naDobe) < 0) return c.s; return Stan.Slonce; }      // front przychodzi co ok. pół doby gry, stąd razy dwa
    Stan Nastepny() => Teraz switch
    {
        Stan.Slonce => Stan.Chmury, Stan.Chmury => nadchodzi, Stan.Mzawka => los.Next(100) < 15 ? Stan.Ulewa : Stan.Schnie,
        Stan.Ulewa => los.Next(100) < 25 ? Stan.Burza : Stan.Schnie, Stan.Wichura => los.Next(100) < 25 ? Stan.Burza : Stan.Slonce, Stan.Burza => los.Next(100) < 8 ? Stan.Huragan : Stan.Schnie, Stan.Huragan => Stan.Burza, _ => Stan.Slonce,
    };
    public static Stan Teraz { get; private set; }
    public static float Zachmurzenie { get; private set; } public static float Deszcz { get; private set; } public static float Wiatr { get; private set; } public static float Mokro { get; private set; } static float nasiaklo; public static float Blysk { get; private set; }
    /// <summary>0..1: tęcza po deszczu, gdy wychodzi słońce</summary>
    public static float Tecza { get; private set; }
    /// <summary>kamera pod dachem: deszcz słychać ciszej</summary>
    public static bool PodDachem { get; private set; }
    static BraxPogodaMM inst;
    /// <summary>misje, liga i testy mogą zamówić pogodę</summary>
    public static void Ustaw(Stan s) { if (inst) inst.Wejdz(s); }

    // wysokość dachu nad punktem z siatki wokół kamery; false, gdy siatka tego miejsca jeszcze nie zna
    static bool Dach(Vector3 p, out float y) { y = -1e4f; if (!inst) return false; int x = Mathf.FloorToInt(p.x / DachKrok), z = Mathf.FloorToInt(p.z / DachKrok), i = ((z % DachBok) + DachBok) % DachBok * DachBok + ((x % DachBok) + DachBok) % DachBok; if (inst.czyja[i] != new Vector2Int(x, z)) return false; y = inst.wys[i]; return true; }
    /// <summary>czy na ten punkt pada (deszcz jest i nic nie ma nad głową)</summary>
    public static bool Pada(Vector3 p) { if (Deszcz <= .02f) return false; return Dach(p, out float y) ? y <= p.y : !Physics.Raycast(p, Vector3.up, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore); }
    /// <summary>czy ziemia w tym miejscu jest mokra</summary>
    public static bool MokraZiemia(Vector3 p) => Mokro > .25f && (!Dach(p, out float y) || y < p.y + 2.2f);
    static float Hasz(float x, float y) { float a = Ul(x * .1031f), b = Ul(y * .1031f), c = Ul(x * .1031f), d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f); a += d; b += d; c += d; return Ul((a + b) * c); }
    static float Ul(float x) => x - Mathf.Floor(x);
    static float Szum(float x, float y) { float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); return Mathf.Lerp(Mathf.Lerp(Hasz(ix, iy), Hasz(ix + 1f, iy), fx), Mathf.Lerp(Hasz(ix, iy + 1f), Hasz(ix + 1f, iy + 1f), fx), fy); }
    /// <summary>0..1: czy stoi tu kałuża (ten sam wzór co w shaderze, więc chlapie tam, gdzie widać wodę)</summary>
    public static float Kaluza(Vector3 p) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.56f, .70f, Szum(p.x * .22f, p.z * .22f) * .65f + Szum(p.x * .9f, p.z * .9f) * .35f));
    /// <summary>próba: piorun na wprost kamery, zatrzymany na chwilę do zdjęcia</summary>
    public static void Piorun(float trzymaj) { if (!inst) return; inst.grzmotMoc = inst.piorun.Uderz(Camera.main, true); inst.blyskT = Time.time; inst.trzymaj = Time.time + trzymaj; inst.grzmotZa = inst.piorun.Odleglosc / 340f; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { inst = null; Teraz = Stan.Slonce; Zachmurzenie = .06f; Deszcz = Mokro = Blysk = nasiaklo = 0f; Wiatr = .08f; }

    const int Kropli = 42000, Bryzgi = 12000, Mgiel = 420, DachBok = 64; const float DachKrok = .75f;
    Stan nadchodzi = Stan.Mzawka; float dlugo = 90f, wiatrBaza = .08f, podmuch, podmuchOd = -99f, podmuchIle = 10f, podmuchSila, nastPodmuch = 25f, burzaW; float koniec, trzymaj, pogodnie = .05f, nastPogodnie, nastBlysk, blyskT = -9f, grzmotZa = -1f, grzmotMoc; Vector2 chmury; float kat = 40f; System.Random los = new System.Random();
    Mesh krople, bryzgi, zaslona, mgielka; Material mKrople, mBryzgi, mZaslona, mMgielka; Texture2D dach; float[] wys; Vector2Int[] czyja; int kursor; AudioLowPassFilter cisza; float czasWiatru, droga, dal = 1f; Vector2 dryf; BraxPiorunMM piorun;
    AudioSource sMzawka, sUlewa, sWiatr, sLiscie, sGrzmot; readonly AudioClip[] grzmoty = new AudioClip[5]; int ostatni = -1;
    /// <summary>0..1: jak bardzo to burza (ciemniejsze niebo i ulica)</summary>
    public static float Burzowo { get; private set; }
    static readonly int IdP = Shader.PropertyToID("_BraxPogoda"), IdW = Shader.PropertyToID("_BraxWiatr"), IdB = Shader.PropertyToID("_BraxBlysk"), IdD = Shader.PropertyToID("_BraxDach"), IdDP = Shader.PropertyToID("_BraxDachPar"), IdWT = Shader.PropertyToID("_BraxWiatrT");

    void Awake()
    {
        inst = this; koniec = NaProbe ? 900f : 2400f; dach = new Texture2D(DachBok, DachBok, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
        wys = new float[DachBok * DachBok]; czyja = new Vector2Int[wys.Length]; for (int i = 0; i < wys.Length; i++) { wys[i] = -1e4f; czyja[i] = new Vector2Int(int.MinValue, 0); }
        krople = Chmura(Kropli, 1); bryzgi = Chmura(Bryzgi, 2); mgielka = Chmura(Mgiel, 4); zaslona = Walce(); var s = Resources.Load<Shader>("Niebo/Deszcz");
        if (s && s.isSupported) { mKrople = Mat(s, null); mBryzgi = Mat(s, "BRYZGI"); mZaslona = Mat(s, "ZASLONA"); mMgielka = Mat(s, "MGIELKA"); mZaslona.renderQueue = 3029; mMgielka.renderQueue = 3028; } else Debug.LogWarning("BRAX_POGODA brak shadera deszczu");
        // nagrania na wolnej licencji (CC0, freesound.org; lista w DZWIEKI.md), dobrane do filmów właściciela
        sMzawka = Zrodlo("mzawka"); sUlewa = Zrodlo("ulewa"); sWiatr = Zrodlo("wiatr"); sLiscie = Zrodlo("liscie"); for (int i = 0; i < 5; i++) grzmoty[i] = Resources.Load<AudioClip>("Niebo/Dzwiek/grzmot" + (i + 1)); sGrzmot = Zrodlo("grzmot1"); sGrzmot.loop = false; sGrzmot.volume = 1f;
        cisza = gameObject.AddComponent<AudioLowPassFilter>(); cisza.cutoffFrequency = 22000f; piorun = new BraxPiorunMM(); if (!sUlewa.clip) Debug.LogWarning("BRAX_POGODA brak nagrań deszczu");
    }
    void OnDestroy() { Shader.SetGlobalVector(IdP, Vector4.zero); Shader.SetGlobalVector(IdB, Vector4.zero); Shader.SetGlobalVector(IdDP, Vector4.zero); foreach (var m in new[] { krople, bryzgi, zaslona, mgielka }) Destroy(m); foreach (var m in new[] { mKrople, mBryzgi, mZaslona, mMgielka }) if (m) Destroy(m); Destroy(dach); piorun?.Zwolnij(); if (inst == this) inst = null; }
    static Material Mat(Shader s, string tryb) { var m = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; if (tryb != null) m.EnableKeyword(tryb); return m; }
    AudioSource Zrodlo(string n) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.clip = Resources.Load<AudioClip>("Niebo/Dzwiek/" + n); a.loop = true; a.spatialBlend = 0f; a.volume = 0f; a.priority = 32; return a; }
    // cztery walce wokół kamery: dalsza zasłona deszczu
    static Mesh Walce()
    {
        const int kol = 64, wier = 10; float[] R = { 7f, 13f, 23f, 40f }; var v = new System.Collections.Generic.List<Vector3>(); var u = new System.Collections.Generic.List<Vector4>(); var t = new System.Collections.Generic.List<int>();
        for (int w = 3; w >= 0; w--) { int p = v.Count; for (int y = 0; y <= wier; y++) for (int k = 0; k <= kol; k++) { float a = k / (float)kol * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a), Mathf.Lerp(-1.7f, 1.7f, y / (float)wier), Mathf.Sin(a))); u.Add(new Vector4(R[w], k / (float)kol, w, 0f)); }
            for (int y = 0; y < wier; y++) for (int k = 0; k < kol; k++) { int i = p + y * (kol + 1) + k; t.Add(i); t.Add(i + 1); t.Add(i + kol + 1); t.Add(i + kol + 1); t.Add(i + 1); t.Add(i + kol + 2); } }
        var m = new Mesh { name = "zasłona deszczu", hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f); return m;
    }
    static Mesh Chmura(int ile, int ziarno)
    {
        var r = new System.Random(ziarno); var v = new Vector3[ile * 4]; var u = new Vector4[ile * 4]; var t = new int[ile * 6];
        for (int i = 0; i < ile; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); float a = (float)r.NextDouble(), b = (float)r.NextDouble(); for (int q = 0; q < 4; q++) { v[i * 4 + q] = p; u[i * 4 + q] = new Vector4((q & 1) * 2 - 1, q >> 1, a, b); } t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2; t[i * 6 + 3] = i * 4 + 2; t[i * 6 + 4] = i * 4 + 1; t[i * 6 + 5] = i * 4 + 3; }
        var m = new Mesh { name = "deszcz", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; m.vertices = v; m.SetUVs(0, u); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f); return m;
    }
    void Wejdz(Stan s)
    {
        if (!BraxUstawieniaPC.Pogoda) s = Stan.Slonce;      // ustawienie gracza „Deszcz i wiatr: wyłączone”
        Teraz = s; float x = (float)los.NextDouble();
        koniec = NaProbe ? s switch { Stan.Slonce => 1100f + 500f * x, Stan.Chmury => 90f, Stan.Schnie => 90f, _ => 90f + 50f * x }
            : s switch { Stan.Slonce => 2400f + 3600f * x, Stan.Chmury => 180f, Stan.Mzawka => 240f + 360f * x, Stan.Schnie => 180f, _ => 200f + 240f * x };
        dlugo = koniec; if (s == Stan.Chmury) nadchodzi = NaProbe ? PoChmurach() : NaDzis(); /* chmury już wiedzą, co niosą, więc wiatr zdąży narosnąć */
        if (s == Stan.Chmury) kat += 40f * (x - .5f); if (s == Stan.Burza || s == Stan.Huragan) nastBlysk = 4f + 6f * x; Debug.Log("BRAX_POGODA " + s + " na " + koniec.ToString("0") + " s");
    }
    /// <summary>jak mocno wieje tuż przed pierwszą kroplą</summary>
    static float Przed(Stan s) => s switch { Stan.Mzawka => .085f, Stan.Ulewa => .68f, Stan.Wichura => .80f, Stan.Burza => .85f, Stan.Huragan => 1f, _ => .10f };
    void Update()
    {
        if (!BraxUstawieniaPC.Pogoda && Teraz != Stan.Slonce) Wejdz(Stan.Slonce);
        if (Input.GetKeyDown(KeyCode.F7)) Wejdz((Stan)(((int)Teraz + 1) % 8));
        if (Input.GetKeyDown(KeyCode.F9)) { float z = BraxChampionsNiebo.Zegar; float[] pory = { 300f, 1800f, 3380f, 3680f, 4200f }; float b = pory[0]; foreach (var p in pory) if (p > z + 5f) { b = p; break; } BraxChampionsNiebo.UstawZegar = b; }
        var g = BraxChampionsGry.Gracz; float dt = g && g.Wstrzymany ? 0f : Time.deltaTime;
        koniec -= dt; if (koniec <= 0f) Wejdz(Nastepny());
        // słońce nie jest zawsze takie samo: raz bezchmurnie, raz kilka białych obłoków, raz więcej; przed deszczem chmury zbierają się powoli (właściciel 26.12, 04:38)
        if (Teraz == Stan.Slonce && (nastPogodnie -= dt) <= 0f) { nastPogodnie = 60f + 80f * (float)los.NextDouble(); double q = los.NextDouble(); pogodnie = q < .35 ? .0f : q < .75 ? .06f + .08f * (float)los.NextDouble() : .16f + .14f * (float)los.NextDouble(); }
        float cz = Teraz switch { Stan.Slonce => pogodnie, Stan.Chmury => .74f, Stan.Mzawka => .84f, Stan.Ulewa => .97f, Stan.Wichura => .78f, Stan.Burza => 1f, Stan.Huragan => 1f, _ => .42f },
            cd = Teraz switch { Stan.Mzawka => .26f, Stan.Ulewa => 1f, Stan.Burza => .9f, Stan.Huragan => 1f, _ => 0f }, cw = Teraz switch { Stan.Slonce => .075f, Stan.Mzawka => .085f, Stan.Ulewa => .46f, Stan.Wichura => .95f, Stan.Burza => .9f, Stan.Huragan => 1.35f, _ => .085f };
        // WIATR PRZED DESZCZEM (właściciel 29.12.2026, 14:29 i 14:30: „delikatniejszy, sam co jakiś czas się powiększa”, 14:50: „jak normalna pogoda, delikatuśnie się te drzewa ruszają, jak mżawka, to tak samo, jak nadchodzi ulewa, stopniowo wiatr się zwiększa, to będzie oznaka”): w chmurach narasta do siły zależnej od tego,
        // co nadchodzi, i dopiero gdy już wieje, spadają pierwsze krople; po rozpadaniu się wiatr siada do zwykłej siły tej pogody
        bool mokre = cd > 0f; float przed = Przed(Teraz == Stan.Chmury ? nadchodzi : Teraz); if (Teraz == Stan.Chmury) { float u = Mathf.Clamp01(1f - koniec / Mathf.Min(60f, dlugo)); cw = Mathf.Lerp(.085f, przed, u * u * (3f - 2f * u)); }
        else if (mokre && Deszcz < cd * .85f) cw = Mathf.Max(cw, przed); if (mokre && Deszcz < .01f && Wiatr < przed * .8f) cd = 0f;
        Zachmurzenie = Mathf.MoveTowards(Zachmurzenie, cz, dt / (Teraz == Stan.Slonce ? 90f : Teraz == Stan.Chmury ? 80f : 32f)); Deszcz = Mathf.MoveTowards(Deszcz, Zachmurzenie > .7f ? cd : 0f, dt / 14f); if (Deszcz > .05f) nasiaklo = Mathf.Max(nasiaklo, Deszcz); else if (Mokro <= 0f) nasiaklo = 0f;
        // po deszczu długo jest mokro (właściciel 28.12.2026, 17:59: „żeby nie było, że od razu schnie”): po mżawce ok. 5 minut gry na zegarze gracza, po ulewie ok. 13; słońce suszy szybciej, noc i chmury wolniej
        Mokro = Mathf.MoveTowards(Mokro, Deszcz > .05f ? 1f : 0f, dt / (Deszcz > .05f ? 28f : Mathf.Lerp(300f, 780f, nasiaklo) * Mathf.Lerp(.75f, 1.3f, Zachmurzenie)));
        // podmuch: co 35–85 s sam przychodzi, trwa 8–16 s, wzbiera i cichnie bez szarpnięcia; w pochmurny dzień trochę mocniejszy
        if ((nastPodmuch -= dt) <= 0f) { nastPodmuch = 35f + 50f * (float)los.NextDouble(); podmuchOd = 0f; podmuchIle = 8f + 8f * (float)los.NextDouble(); podmuchSila = Mathf.Lerp(.05f, .10f, (float)los.NextDouble()); }
        if (podmuchOd >= 0f && (podmuchOd += dt) < podmuchIle) { float u = podmuchOd / podmuchIle; u = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .75f)); podmuch = podmuchSila * u * u; } else { podmuch = 0f; podmuchOd = -99f; }
        burzaW = Mathf.MoveTowards(burzaW, Teraz == Stan.Burza || Teraz == Stan.Wichura || Teraz == Stan.Huragan ? 1f : 0f, dt / 8f); float poryw = burzaW * (.25f * Mathf.Sin(Time.time * .7f) * Mathf.Sin(Time.time * .23f + 1f) + .12f * Mathf.Sin(Time.time * 1.9f));
        wiatrBaza = Mathf.MoveTowards(wiatrBaza, cw, dt * (cw > wiatrBaza ? .05f : .03f)); Wiatr = Mathf.Clamp(wiatrBaza + podmuch + poryw + .015f * Mathf.Sin(Time.time * .31f), .02f, 1.6f);
        var kier = new Vector2(Mathf.Sin(kat * Mathf.Deg2Rad), Mathf.Cos(kat * Mathf.Deg2Rad)); chmury += kier * dt * Mathf.Lerp(6f, 34f, Wiatr); Burzowo = Mathf.MoveTowards(Burzowo, Teraz == Stan.Burza || Teraz == Stan.Huragan ? 1f : 0f, dt / 20f);
        Tecza = Mathf.MoveTowards(Tecza, Mokro > .35f && Zachmurzenie < .72f && Deszcz < .25f && Teraz != Stan.Wichura ? 1f : 0f, dt / 14f);
        // sumowane w czasie, nigdy „czas × siła”: dzięki temu podmuch zmienia tempo, a nie przestawia liści i kropel w inne miejsce (stąd było szarpanie drzew, 26.12, 03:21)
        czasWiatru += dt * (.6f + 1.0f * Wiatr); droga += dt * Mathf.LerpUnclamped(2f, 13f, Wiatr); dryf += kier * (dt * Mathf.LerpUnclamped(.3f, 6.5f, Wiatr * Wiatr)); if (czasWiatru > 7200f) czasWiatru -= 7200f;
        // błyskawica: dwa–trzy szybkie mignięcia, grzmot przychodzi po czasie zależnym od odległości
        if ((Teraz == Stan.Burza || Teraz == Stan.Huragan) && (nastBlysk -= dt) <= 0f) { grzmotMoc = piorun.Uderz(Camera.main, false); blyskT = Time.time; nastBlysk = 5f + 11f * (float)los.NextDouble(); grzmotZa = piorun.Odleglosc / 340f; }
        // cztery uderzenia tym samym kanałem, razem prawie sekunda: tak mruga prawdziwy piorun i oko zdąży go zobaczyć
        float bt = Time.time - blyskT; Blysk = Time.time < trzymaj ? grzmotMoc : bt < 1.3f ? Mathf.Max(Mathf.Exp(-bt * 9f), Mathf.Max(bt > .16f ? .8f * Mathf.Exp(-(bt - .16f) * 8f) : 0f, Mathf.Max(bt > .34f ? 1f * Mathf.Exp(-(bt - .34f) * 7f) : 0f, bt > .62f ? .6f * Mathf.Exp(-(bt - .62f) * 5f) : 0f))) * grzmotMoc : 0f;
        if (grzmotZa > 0f && (grzmotZa -= dt) <= 0f) Zagrzmij();
        Shader.SetGlobalVector(IdP, new Vector4(Zachmurzenie, Deszcz, Wiatr, Mokro)); Shader.SetGlobalVector(IdW, new Vector4(-chmury.x, -chmury.y, kier.x, kier.y)); Shader.SetGlobalVector(IdB, new Vector4(Blysk, piorun.Strona.x, piorun.Strona.y, 0f));
        Shader.SetGlobalVector(IdWT, new Vector4(czasWiatru, droga, Mathf.Repeat(dryf.x, 600f), Mathf.Repeat(dryf.y, 600f)));
        float dach01 = PodDachem ? .35f : 1f, ul = Mathf.InverseLerp(.35f, .95f, Deszcz); Glos(sMzawka, Mathf.Min(1f, Deszcz * 3.2f) * (1f - .55f * ul) * dach01); Glos(sUlewa, ul * .95f * dach01); /* na wyspie zawsze słychać lekki wiatr w liściach, raz ciszej, raz mocniej (właściciel 26.12, 23:42) */ float szum = BraxWyspaGra.NaWyspie ? .055f + .075f * Mathf.PerlinNoise(Time.time * .11f, 3.7f) : 0f; Glos(sWiatr, Mathf.Max(szum * .6f, Mathf.Clamp01((Wiatr - .24f) * 1.3f) * (PodDachem ? .25f : .85f))); Glos(sLiscie, Mathf.Max(szum * 1.5f, Mathf.Clamp01((Wiatr - .13f) * 1.0f) * (PodDachem ? .1f : .55f))); sWiatr.pitch = Mathf.Lerp(.92f, 1.08f, Wiatr);
        cisza.cutoffFrequency = Mathf.MoveTowards(cisza.cutoffFrequency, PodDachem ? 1600f : 20000f, Time.unscaledDeltaTime * 30000f);
    }
    void Zagrzmij()
    {
        // blisko: trzask i huk, daleko: samo dudnienie; nigdy dwa razy z rzędu to samo nagranie
        int od = piorun.Odleglosc < 1250f ? 0 : 2, n = od + los.Next(3); if (n == ostatni) n = od + (n - od + 1) % 3; ostatni = n; var g = grzmoty[n]; if (!g) return;
        sGrzmot.pitch = .90f + .16f * (float)los.NextDouble(); sGrzmot.volume = 1f; sGrzmot.PlayOneShot(g, Mathf.Clamp01(.35f + .65f * grzmotMoc) * (PodDachem ? .6f : 1f));
    }
    static void Glos(AudioSource a, float v) { v = Mathf.Clamp01(v); a.volume = Mathf.MoveTowards(a.volume, v, Time.unscaledDeltaTime * .8f); if (a.volume > .003f && !a.isPlaying) a.Play(); else if (a.volume <= .003f && a.isPlaying) a.Pause(); }

    static float Zmierz(int x, int z, float gora) => Physics.Raycast(new Vector3((x + .5f) * DachKrok, gora, (z + .5f) * DachKrok), Vector3.down, out var h, 140f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point.y : -1e4f;
    void Rysuj(Mesh m, Material mat, Camera k) { mat.SetFloat("_Udzial", Deszcz); Graphics.DrawMesh(m, Matrix4x4.identity, mat, 0, k, 0, null, ShadowCastingMode.Off, false); }
    void LateUpdate()
    {
        var k = Camera.main; if (!k) return; piorun.Rysuj(k, Blysk); var c = k.transform.position; if (Deszcz <= .001f && Mokro <= .001f) { PodDachem = false; Shader.SetGlobalVector(IdDP, Vector4.zero); return; }
        // siatka dachów: promień z góry na każdą kratkę 0,75 m wokół kamery, 220 na klatkę, zapis „z zawijaniem”
        int cx = Mathf.FloorToInt(c.x / DachKrok), cz = Mathf.FloorToInt(c.z / DachKrok), pol = DachBok / 2; float gora = c.y + 70f; int zrobione = 0;
        // najpierw kratki, na które gracz dopiero wszedł (stare wysokości z drugiej strony siatki robiły jasne plamy przy bieganiu: właściciel 26.12, 04:22), potem kilka odświeżanych po kolei
        for (int i = 0; i < wys.Length; i++)
        {
            int ix = i % DachBok, iz = i / DachBok, x = cx - pol + (((ix - (cx - pol)) % DachBok) + DachBok) % DachBok, z = cz - pol + (((iz - (cz - pol)) % DachBok) + DachBok) % DachBok; var kto = new Vector2Int(x, z); if (czyja[i] == kto) continue;
            if (zrobione++ < 700) { czyja[i] = kto; wys[i] = Zmierz(x, z, gora); } else wys[i] = -1e4f;
        }
        for (int q = 0; q < 60; q++) { int i = kursor; kursor = (kursor + 1) % wys.Length; if (czyja[i].x != int.MinValue) wys[i] = Zmierz(czyja[i].x, czyja[i].y, gora); }
        dach.SetPixelData(wys, 0); dach.Apply(false); Shader.SetGlobalTexture(IdD, dach); Shader.SetGlobalVector(IdDP, new Vector4(c.x, c.z, 1f / DachKrok, DachBok));
        int mx = ((cx % DachBok) + DachBok) % DachBok, mz = ((cz % DachBok) + DachBok) % DachBok; PodDachem = wys[mz * DachBok + mx] > c.y + .3f;
        dal = Mathf.MoveTowards(dal, PodDachem ? 0f : 1f, Time.unscaledDeltaTime * 1.5f); if (Deszcz <= .01f || !mKrople) return; mZaslona.SetFloat("_Dal", dal);
        Rysuj(zaslona, mZaslona, k); Rysuj(krople, mKrople, k); Rysuj(bryzgi, mBryzgi, k); if (Deszcz > .4f) Rysuj(mgielka, mMgielka, k);
    }
}
#endif
