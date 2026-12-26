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
    public enum Stan { Slonce, Chmury, Mzawka, Ulewa, Wichura, Burza, Schnie }
    /// <summary>co przychodzi po chmurach, w procentach (do ustawienia z właścicielem): przejdzie bokiem, mżawka, ulewa, wichura, burza</summary>
    static readonly (Stan s, int ile)[] Czestosc = { (Stan.Slonce, 15), (Stan.Mzawka, 50), (Stan.Ulewa, 17), (Stan.Wichura, 9), (Stan.Burza, 9) };
    Stan PoChmurach() { int x = los.Next(100); foreach (var c in Czestosc) if ((x -= c.ile) < 0) return c.s; return Stan.Mzawka; }
    Stan Nastepny() => Teraz switch
    {
        Stan.Slonce => Stan.Chmury, Stan.Chmury => PoChmurach(), Stan.Mzawka => los.Next(100) < 15 ? Stan.Ulewa : Stan.Schnie,
        Stan.Ulewa => los.Next(100) < 25 ? Stan.Burza : Stan.Schnie, Stan.Wichura => los.Next(100) < 25 ? Stan.Burza : Stan.Slonce, Stan.Burza => Stan.Schnie, _ => Stan.Slonce,
    };
    public static Stan Teraz { get; private set; }
    public static float Zachmurzenie { get; private set; } public static float Deszcz { get; private set; } public static float Wiatr { get; private set; } public static float Mokro { get; private set; } public static float Blysk { get; private set; }
    /// <summary>kamera pod dachem: deszcz słychać ciszej</summary>
    public static bool PodDachem { get; private set; }
    static BraxPogodaMM inst;
    /// <summary>misje, liga i testy mogą zamówić pogodę</summary>
    public static void Ustaw(Stan s) { if (inst) inst.Wejdz(s); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { inst = null; Teraz = Stan.Slonce; Zachmurzenie = .12f; Deszcz = Mokro = Blysk = 0f; Wiatr = .2f; }

    const int Kropli = 42000, Bryzgi = 7000, DachBok = 64; const float DachKrok = .75f;
    float koniec, nastBlysk, blyskT = -9f, grzmotZa = -1f, grzmotMoc; Vector2 chmury; float kat = 40f; System.Random los = new System.Random();
    Mesh krople, bryzgi; Material mKrople, mBryzgi; Texture2D dach; float[] wys; Vector2Int[] czyja; int kursor; AudioSource sDeszcz, sWiatr, sGrzmot; AudioClip grzmot; AudioLowPassFilter cisza;
    static readonly int IdP = Shader.PropertyToID("_BraxPogoda"), IdW = Shader.PropertyToID("_BraxWiatr"), IdB = Shader.PropertyToID("_BraxBlysk"), IdD = Shader.PropertyToID("_BraxDach"), IdDP = Shader.PropertyToID("_BraxDachPar");

    void Awake()
    {
        inst = this; koniec = NaProbe ? 150f : 2400f; dach = new Texture2D(DachBok, DachBok, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
        wys = new float[DachBok * DachBok]; czyja = new Vector2Int[wys.Length]; for (int i = 0; i < wys.Length; i++) { wys[i] = -1e4f; czyja[i] = new Vector2Int(int.MinValue, 0); }
        krople = Chmura(Kropli, 1); bryzgi = Chmura(Bryzgi, 2); var s = Resources.Load<Shader>("Niebo/Deszcz"); if (s && s.isSupported) { mKrople = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; mBryzgi = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; mBryzgi.EnableKeyword("BRYZGI"); } else Debug.LogWarning("BRAX_POGODA brak shadera deszczu");
        sDeszcz = Zrodlo(Szum("deszcz", 6f, 1)); sWiatr = Zrodlo(Szum("wiatr", 9f, 2)); sGrzmot = Zrodlo(null); sGrzmot.loop = false; grzmot = Szum("grzmot", 7f, 3); cisza = gameObject.AddComponent<AudioLowPassFilter>(); cisza.cutoffFrequency = 22000f;
    }
    void OnDestroy() { Shader.SetGlobalVector(IdP, Vector4.zero); Shader.SetGlobalVector(IdB, Vector4.zero); Shader.SetGlobalVector(IdDP, Vector4.zero); Destroy(krople); Destroy(bryzgi); Destroy(dach); if (mKrople) Destroy(mKrople); if (mBryzgi) Destroy(mBryzgi); if (inst == this) inst = null; }
    AudioSource Zrodlo(AudioClip c) { var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.spatialBlend = 0f; a.volume = 0f; a.playOnAwake = false; return a; }
    static Mesh Chmura(int ile, int ziarno)
    {
        var r = new System.Random(ziarno); var v = new Vector3[ile * 4]; var u = new Vector4[ile * 4]; var t = new int[ile * 6];
        for (int i = 0; i < ile; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); float a = (float)r.NextDouble(), b = (float)r.NextDouble(); for (int q = 0; q < 4; q++) { v[i * 4 + q] = p; u[i * 4 + q] = new Vector4((q & 1) * 2 - 1, q >> 1, a, b); } t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2; t[i * 6 + 3] = i * 4 + 2; t[i * 6 + 4] = i * 4 + 1; t[i * 6 + 5] = i * 4 + 3; }
        var m = new Mesh { name = "deszcz", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; m.vertices = v; m.SetUVs(0, u); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f); return m;
    }
    // dźwięki liczone na starcie: deszcz = szum z drobnymi kroplami, wiatr = niski szum z falowaniem, grzmot = dudnienie z wybrzmieniem
    static AudioClip Szum(string n, float sek, int rodzaj)
    {
        const int hz = 32000; int N = (int)(sek * hz); var d = new float[N * 2]; var r = new System.Random(rodzaj * 77);
        for (int k = 0; k < 2; k++)
        {
            float a = 0, b = 0, c = 0, krop = 0, faza = 0, cz = 900f;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)hz, w = (float)r.NextDouble() * 2 - 1, y;
                if (rodzaj == 1) { a += (w - a) * .55f; b += (a - b) * .06f; if (r.NextDouble() < .004) { krop = .25f + .5f * (float)r.NextDouble(); cz = 1500f + 3500f * (float)r.NextDouble(); faza = 0; } faza += cz / hz * 6.2832f; krop *= .985f; y = (a - b) * .30f + Mathf.Sin(faza) * krop * .10f; }
                else if (rodzaj == 2) { float f = .010f + .012f * (.5f + .5f * Mathf.Sin(t * 6.2832f / sek * 2 + k)) + .008f * (.5f + .5f * Mathf.Sin(t * 6.2832f / sek * 5)); a += (w - a) * f; b += (a - b) * f; c += (b - c) * .0015f; y = (b - c) * 9f * (.6f + .4f * Mathf.Sin(t * 6.2832f / sek * 3 + 1)); }
                else { float e = Mathf.Min(1f, t * 9f) * Mathf.Exp(-t * .62f) * (.55f + .45f * Mathf.Sin(t * 5.1f + 2f * Mathf.Sin(t * 1.7f))); a += (w - a) * (.012f + .10f * Mathf.Exp(-t * 3f)); b += (a - b) * .05f; c += (b - c) * .0012f; y = (b - c) * 8f * e; }
                d[i * 2 + k] = Mathf.Clamp(y, -1f, 1f);
            }
            if (rodzaj != 3) { int z = hz / 2; for (int i = 0; i < z; i++) { float s = i / (float)z; d[i * 2 + k] = d[i * 2 + k] * s + d[(N - z + i) * 2 + k] * (1 - s); } }      // pętla bez trzasku
        }
        int L = rodzaj == 3 ? N : N - hz / 2; var kr = new float[L * 2]; System.Array.Copy(d, kr, kr.Length); var clip = AudioClip.Create("BRAX " + n, L, 2, hz, false); clip.SetData(kr, 0); return clip;
    }

    void Wejdz(Stan s)
    {
        if (!BraxUstawieniaPC.Pogoda) s = Stan.Slonce;      // ustawienie gracza „Deszcz i wiatr: wyłączone”
        Teraz = s; float x = (float)los.NextDouble();
        koniec = NaProbe ? s switch { Stan.Slonce => 240f + 90f * x, Stan.Chmury => 45f, Stan.Schnie => 60f, _ => 90f + 50f * x }
            : s switch { Stan.Slonce => 2400f + 3600f * x, Stan.Chmury => 180f, Stan.Mzawka => 240f + 360f * x, Stan.Schnie => 180f, _ => 200f + 240f * x };
        if (s == Stan.Chmury) kat += 40f * (x - .5f); if (s == Stan.Burza) nastBlysk = 4f + 6f * x; Debug.Log("BRAX_POGODA " + s + " na " + koniec.ToString("0") + " s");
    }
    void Update()
    {
        if (!BraxUstawieniaPC.Pogoda && Teraz != Stan.Slonce) Wejdz(Stan.Slonce);
        if (Input.GetKeyDown(KeyCode.F7)) Wejdz((Stan)(((int)Teraz + 1) % 7));
        if (Input.GetKeyDown(KeyCode.F9)) { float z = BraxChampionsNiebo.Zegar; float[] pory = { 300f, 1800f, 3380f, 3680f, 4200f }; float b = pory[0]; foreach (var p in pory) if (p > z + 5f) { b = p; break; } BraxChampionsNiebo.UstawZegar = b; }
        var g = BraxChampionsGry.Gracz; float dt = g && g.Wstrzymany ? 0f : Time.deltaTime;
        koniec -= dt; if (koniec <= 0f) Wejdz(Nastepny());
        float cz = Teraz switch { Stan.Slonce => .12f, Stan.Chmury => .72f, Stan.Mzawka => .84f, Stan.Ulewa => .97f, Stan.Wichura => .78f, Stan.Burza => 1f, _ => .42f },
            cd = Teraz switch { Stan.Mzawka => .26f, Stan.Ulewa => 1f, Stan.Burza => .9f, _ => 0f }, cw = Teraz switch { Stan.Slonce => .18f, Stan.Chmury => .40f, Stan.Mzawka => .28f, Stan.Ulewa => .52f, Stan.Wichura => .95f, Stan.Burza => .9f, _ => .3f };
        Zachmurzenie = Mathf.MoveTowards(Zachmurzenie, cz, dt / 32f); Deszcz = Mathf.MoveTowards(Deszcz, Zachmurzenie > .7f ? cd : 0f, dt / 14f); Mokro = Mathf.MoveTowards(Mokro, Deszcz > .05f ? 1f : 0f, dt / (Deszcz > .05f ? 28f : 110f));
        float poryw = Teraz == Stan.Burza || Teraz == Stan.Wichura ? .25f * Mathf.Sin(Time.time * .7f) * Mathf.Sin(Time.time * .23f + 1f) + .12f * Mathf.Sin(Time.time * 1.9f) : 0f; Wiatr = Mathf.MoveTowards(Wiatr, Mathf.Clamp01(cw + poryw), dt * .25f);
        var kier = new Vector2(Mathf.Sin(kat * Mathf.Deg2Rad), Mathf.Cos(kat * Mathf.Deg2Rad)); chmury += kier * dt * Mathf.Lerp(6f, 34f, Wiatr);
        // błyskawica: dwa–trzy szybkie mignięcia, grzmot po chwili
        if (Teraz == Stan.Burza && (nastBlysk -= dt) <= 0f) { blyskT = Time.time; nastBlysk = 6f + 14f * (float)los.NextDouble(); grzmotMoc = .35f + .65f * (float)los.NextDouble(); grzmotZa = Mathf.Lerp(3.2f, .5f, grzmotMoc); }
        float bt = Time.time - blyskT; Blysk = bt < .7f ? Mathf.Max(Mathf.Exp(-bt * 16f), Mathf.Max(bt > .13f ? .7f * Mathf.Exp(-(bt - .13f) * 13f) : 0f, bt > .3f ? .5f * Mathf.Exp(-(bt - .3f) * 9f) : 0f)) * grzmotMoc : 0f;
        if (grzmotZa > 0f && (grzmotZa -= dt) <= 0f) { sGrzmot.pitch = .8f + .35f * (float)los.NextDouble(); sGrzmot.volume = 1f; sGrzmot.PlayOneShot(grzmot, grzmotMoc * (PodDachem ? .55f : 1f)); }
        Shader.SetGlobalVector(IdP, new Vector4(Zachmurzenie, Deszcz, Wiatr, Mokro)); Shader.SetGlobalVector(IdW, new Vector4(-chmury.x, -chmury.y, kier.x, kier.y)); Shader.SetGlobalVector(IdB, new Vector4(Blysk, 0f, 0f, 0f));
        Glos(sDeszcz, Deszcz * (PodDachem ? .30f : .75f)); Glos(sWiatr, Mathf.Clamp01((Wiatr - .15f) * 1.1f) * (PodDachem ? .15f : .7f)); cisza.cutoffFrequency = Mathf.MoveTowards(cisza.cutoffFrequency, PodDachem ? 1400f : 20000f, Time.unscaledDeltaTime * 30000f);
    }
    static void Glos(AudioSource a, float v) { v = Mathf.Clamp01(v); a.volume = Mathf.MoveTowards(a.volume, v, Time.unscaledDeltaTime * .8f); if (a.volume > .003f && !a.isPlaying) a.Play(); else if (a.volume <= .003f && a.isPlaying) a.Pause(); }

    void LateUpdate()
    {
        var k = Camera.main; if (!k) return; var c = k.transform.position; if (Deszcz <= .001f && Mokro <= .001f) { PodDachem = false; Shader.SetGlobalVector(IdDP, Vector4.zero); return; }
        // siatka dachów: promień z góry na każdą kratkę 0,75 m wokół kamery, 220 na klatkę, zapis „z zawijaniem”
        int cx = Mathf.FloorToInt(c.x / DachKrok), cz = Mathf.FloorToInt(c.z / DachKrok), pol = DachBok / 2; float gora = c.y + 70f; int zrobione = 0;
        for (int prob = 0; prob < wys.Length && zrobione < 220; prob++)
        {
            int i = kursor; kursor = (kursor + 1) % wys.Length; int ix = i % DachBok, iz = i / DachBok, x = cx - pol + (((ix - (cx - pol)) % DachBok) + DachBok) % DachBok, z = cz - pol + (((iz - (cz - pol)) % DachBok) + DachBok) % DachBok; var kto = new Vector2Int(x, z);
            if (czyja[i] == kto && prob > 1200) continue; czyja[i] = kto; zrobione++;
            wys[i] = Physics.Raycast(new Vector3((x + .5f) * DachKrok, gora, (z + .5f) * DachKrok), Vector3.down, out var h, 140f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point.y : -1e4f;
        }
        dach.SetPixelData(wys, 0); dach.Apply(false); Shader.SetGlobalTexture(IdD, dach); Shader.SetGlobalVector(IdDP, new Vector4(c.x, c.z, 1f / DachKrok, DachBok));
        int mx = ((cx % DachBok) + DachBok) % DachBok, mz = ((cz % DachBok) + DachBok) % DachBok; PodDachem = wys[mz * DachBok + mx] > c.y + .3f;
        if (Deszcz > .01f && mKrople) { mKrople.SetFloat("_Udzial", Deszcz); mBryzgi.SetFloat("_Udzial", Deszcz); Graphics.DrawMesh(krople, Matrix4x4.identity, mKrople, 0, k, 0, null, ShadowCastingMode.Off, false); Graphics.DrawMesh(bryzgi, Matrix4x4.identity, mBryzgi, 0, k, 0, null, ShadowCastingMode.Off, false); }
    }
}
#endif
