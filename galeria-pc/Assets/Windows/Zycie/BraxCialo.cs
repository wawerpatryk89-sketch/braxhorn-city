#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// RUCHY POSTACI (tylko Windows). Postać z własnym plikiem ruchów (ZycieMM/Wlasne/<model>, odczytanym przez BraxWindowsRuchy z oryginalnego FBX właściciela)
// gra swoje animacje na swoim szkielecie. Wspólna biblioteka zostaje tylko dla ruchów, których w pliku tej postaci nie ma, i dla postaci bez pliku: ruchy pochodzą z animacji, które właściciel zrobił swoim postaciom; z żadnej
// innej gry nic tu nie ma. Każda klatka to obrót kości względem pozy T w osiach postaci (x prawo, y góra, z przód), więc ten sam chód, cios czy
// leżak działa na każdym szkielecie: postaciach właściciela, zawodnikach i ludziach Microsoftu.
public static class BraxRuchy
{
    public sealed class Ruch
    {
        public string nazwa; public bool petla; public float v; public int n; public Vector3[] h; public float[] stopa; public short[] q; public float fps = 30f;
        public float Czas => (petla ? n : n - 1) / fps;
    }
    static Dictionary<string, Ruch> d; public static string[] Kosci { get; private set; }
    public static int Ile { get { Laduj(); return d.Count; } }
    public static Ruch R(string nazwa) { Laduj(); return d.TryGetValue(nazwa, out var r) ? r : null; }
    // ---- ruchy własne postaci: plik czytany przy pierwszym użyciu ----
    static readonly Dictionary<string, Dictionary<string, Ruch>> wlasne = new Dictionary<string, Dictionary<string, Ruch>>();
    /// <summary>ruch tej postaci: najpierw z jej własnego pliku, dopiero potem ze wspólnej biblioteki</summary>
    public static Ruch R(string model, string nazwa) { var w = Wlasne(model); return w != null && w.TryGetValue(nazwa, out var r) ? r : R(nazwa); }
    public static bool Wlasny(string model, string nazwa) { var w = Wlasne(model); return w != null && w.ContainsKey(nazwa); }
    static Dictionary<string, Ruch> Wlasne(string model)
    {
        if (string.IsNullOrEmpty(model)) return null; if (wlasne.TryGetValue(model, out var w)) return w; Laduj();
        var t = Resources.Load<TextAsset>("ZycieMM/Wlasne/" + model); if (t) { try { w = CzytajWlasne(t.bytes, Kosci); } catch (Exception e) { Debug.LogError("BRAX_ZYCIE ruchy własne " + model + ": " + e.Message); w = null; } Resources.UnloadAsset(t); }
        wlasne[model] = w; return w;
    }
    public static void ZapomnijWlasne() => wlasne.Clear();
    /// <summary>BRW1 | kości | klipy (nazwa, pętla, prędkość, klatki na sekundę, biodra, stopy, obroty) | nazwa w grze -> numer klipu</summary>
    public static Dictionary<string, Ruch> CzytajWlasne(byte[] b, string[] kosci)
    {
        int p = 4; if (b.Length < 12 || b[0] != 'B' || b[1] != 'R' || b[2] != 'W' || b[3] != '1') throw new FormatException("zły plik"); string S() { int k = b[p]; var s = Encoding.UTF8.GetString(b, p + 1, k); p += 1 + k; return s; }
        int I() { int v = BitConverter.ToInt32(b, p); p += 4; return v; } float F() { float v = BitConverter.ToSingle(b, p); p += 4; return v; }
        int nk = I(); if (nk != kosci.Length) throw new FormatException("kości " + nk + ", miało być " + kosci.Length); for (int i = 0; i < nk; i++) if (S() != kosci[i]) throw new FormatException("inna kolejność kości");
        var l = new Ruch[I()]; for (int i = 0; i < l.Length; i++)
        {
            var r = l[i] = new Ruch { nazwa = S(), petla = b[p++] != 0 }; r.v = F(); r.fps = F(); r.n = I(); r.h = new Vector3[r.n]; r.stopa = new float[r.n]; r.q = new short[r.n * nk * 4];
            for (int k = 0; k < r.n; k++) r.h[k] = new Vector3(F(), F(), F()); for (int k = 0; k < r.n; k++) r.stopa[k] = F(); Buffer.BlockCopy(b, p, r.q, 0, r.q.Length * 2); p += r.q.Length * 2;
        }
        var d = new Dictionary<string, Ruch>(); int m = I(); for (int i = 0; i < m; i++) { var n = S(); d[n] = l[I()]; } if (p != b.Length) throw new FormatException("zła długość"); return d;
    }

    public static IEnumerable<string> Nazwy { get { Laduj(); return d.Keys; } }

    public static void Laduj()
    {
        if (d != null) return;
        d = new Dictionary<string, Ruch>(); var t = Resources.Load<TextAsset>("ZycieMM/ruchy"); if (!t) { Kosci = new string[0]; Debug.LogError("BRAX_ZYCIE brak biblioteki ruchów"); return; }
        Czytaj(t); t = Resources.Load<TextAsset>("ZycieMM/ruchy2"); if (t) Czytaj(t);                // druga biblioteka: tańce, jedzenie i praca w sklepach
    }
    static void Czytaj(TextAsset t)
    {
        var b = t.bytes; int p = 4; string S() { int k = b[p]; var s = Encoding.UTF8.GetString(b, p + 1, k); p += 1 + k; return s; }
        int I() { int v = BitConverter.ToInt32(b, p); p += 4; return v; } float F() { float v = BitConverter.ToSingle(b, p); p += 4; return v; }
        int nk = I(); var ko = new string[nk]; for (int i = 0; i < nk; i++) ko[i] = S(); if (Kosci == null || Kosci.Length == 0) Kosci = ko; else if (Kosci.Length != nk) { Debug.LogError("BRAX_ZYCIE druga biblioteka ruchów ma inny szkielet"); return; }
        int m = I();
        for (int i = 0; i < m; i++)
        {
            var r = new Ruch { nazwa = S(), petla = b[p++] != 0 }; r.v = F(); r.n = I(); r.h = new Vector3[r.n]; r.stopa = new float[r.n]; r.q = new short[r.n * nk * 4];
            for (int k = 0; k < r.n; k++) r.h[k] = new Vector3(F(), F(), F());
            for (int k = 0; k < r.n; k++) r.stopa[k] = F();
            Buffer.BlockCopy(b, p, r.q, 0, r.q.Length * 2); p += r.q.Length * 2; d[r.nazwa] = r;
        }
        Resources.UnloadAsset(t);
    }
}

/// <summary>Szkielet jednej postaci poruszany biblioteką. Dane kości liczy montaż (BraxWindowsZycie), w grze tylko mnożenie obrotów.</summary>
[DefaultExecutionOrder(5300), DisallowMultipleComponent]
public sealed class BraxCialo : MonoBehaviour
{
    [Tooltip("kości w kolejności biblioteki")] public Transform[] kosc = new Transform[0];
    public int[] rodzic = new int[0]; public Quaternion[] spocz = new Quaternion[0], posrednie = new Quaternion[0];
    public string model = "";
    public Vector3 biodra0; public float biodraY = 1f, stopaY, palceY, wzrost = 1.8f; public bool gotowe;
    const int Tulow = 22;                                  // pierwsze 22 kości to ciało, dalej palce dłoni
    const int HIPS = 0, SPINE = 1, NECK = 4, HEAD = 5, STOPA_L = 12, PALCE_L = 13, STOPA_P = 20, PALCE_P = 21;

    BraxRuchy.Ruch ruch; float czas, tempo = 1f, przejscie, dlPrzejscia; bool stoi; Quaternion[] rel, stare, swiat; Vector3 hNow, hStare; float stNow, stStare, dosuw;
    string grana = ""; public string Nazwa => ruch != null ? grana : ""; public float Czas => czas; public float Dlugosc => ruch != null ? ruch.Czas : 0f;
    public bool Koniec => ruch != null && !ruch.petla && czas >= ruch.Czas; public BraxRuchy.Ruch Ruch => ruch; public float Tempo { get => tempo; set => tempo = value; }
    /// <summary>prędkość chodu tego ruchu na tej postaci (jednostki świata na sekundę), 0 gdy ruch jest w miejscu</summary>
    public float PredkoscRuchu(string n) { var r = BraxRuchy.R(model, n); return r != null ? r.v * biodraY * Skala : 0f; }
    public float Skala => transform.lossyScale.y; /// <summary>0..1: ile z nowego ruchu już widać w przejściu</summary>
    public float Przejscie => przejscie > 0f && dlPrzejscia > 0f ? Mathf.Clamp01(1f - przejscie / dlPrzejscia) : 1f;
    [NonSerialized] public Vector3 patrz; [NonSerialized] public bool maPatrzec; float patrzSila, patrzKat, patrzPion;
    [NonSerialized] public int dokladnosc = 2;             // 2 = całe ciało z palcami, 1 = bez palców, 0 = co trzecia klatka bez palców
    float wstrzas; Vector3 wstrzasOs; int klatka; float zaleglosc;

    bool zmierzony;
    /// <summary>wysokość bioder i stóp z prawdziwych kości postaci stojącej na podłodze; zmienia dane tylko wtedy, gdy zapisane są wyraźnie złe</summary>
    public void ZmierzStojac()
    {
        if (zmierzony || kosc.Length <= PALCE_P) return; int[] n = { 10, 11, STOPA_L, 18, 19, STOPA_P }; foreach (int i in n) if (!kosc[i]) return; zmierzony = true; float s = Mathf.Max(.0001f, Skala), y0 = transform.position.y;
        float noga = Mathf.Max(Vector3.Distance(kosc[10].position, kosc[11].position) + Vector3.Distance(kosc[11].position, kosc[STOPA_L].position), Vector3.Distance(kosc[18].position, kosc[19].position) + Vector3.Distance(kosc[19].position, kosc[STOPA_P].position)) / s;
        float miednica = Mathf.Clamp((kosc[HIPS].position.y - (kosc[10].position.y + kosc[18].position.y) * .5f) / s, 0f, noga * .2f), st = Mathf.Clamp((Mathf.Min(kosc[STOPA_L].position.y, kosc[STOPA_P].position.y) - y0) / s, noga * .03f, noga * .2f), pal = kosc[PALCE_L] && kosc[PALCE_P] ? Mathf.Clamp((Mathf.Min(kosc[PALCE_L].position.y, kosc[PALCE_P].position.y) - y0) / s, 0f, noga * .1f) : palceY;
        float h = noga + miednica + st; if (Mathf.Abs(h - biodraY) < h * .10f) return;
        Debug.Log("BRAX_WALKA wymiary " + model + ": biodra " + biodraY.ToString("F2") + " → " + h.ToString("F2") + ", stopa " + stopaY.ToString("F2") + " → " + st.ToString("F2")); biodraY = h; biodra0 = new Vector3(0f, h, 0f); stopaY = st; palceY = pal; gotowe = true;
    }
    void Przygotuj()
    {
        int n = kosc.Length; rel = new Quaternion[n]; stare = new Quaternion[n]; swiat = new Quaternion[n]; for (int i = 0; i < n; i++) rel[i] = stare[i] = Quaternion.identity; klatka = GetInstanceID() & 3;
    }

    /// <summary>Włącza ruch; poprzednia poza płynnie w niego przechodzi.</summary>
    public void Graj(string nazwa, float lacz = .25f, float tempoRuchu = 1f, bool odNowa = false, float start = 0f)
    {
        var r = BraxRuchy.R(model, nazwa); if (r == null) { Debug.LogWarning("BRAX_ZYCIE brak ruchu " + nazwa); return; }
        if (rel == null) Przygotuj();
        grana = nazwa; if (r == ruch && !odNowa) { tempo = tempoRuchu; return; }      // kilka nazw w grze może znaczyć ten sam klip właściciela
        if (ruch != null && lacz > 0f) { Array.Copy(rel, stare, rel.Length); hStare = hNow; stStare = stNow; dlPrzejscia = przejscie = lacz; } else przejscie = 0f;
        ruch = r; tempo = tempoRuchu; czas = Mathf.Clamp(start, 0f, 1f) * r.Czas; stoi = false;
    }
    public void Wstrzasnij(Vector3 kierunekSwiata, float sila) { var k = transform.InverseTransformDirection(kierunekSwiata); wstrzasOs = Vector3.Cross(Vector3.up, k).normalized; wstrzas = Mathf.Min(1f, wstrzas + sila); }

    static Quaternion Q(short[] q, int i) => new Quaternion(q[i] / 32767f, q[i + 1] / 32767f, q[i + 2] / 32767f, q[i + 3] / 32767f);
    static Quaternion Lerp(Quaternion a, Quaternion b, float t)
    {
        float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -1f : 1f, u = 1f - t;
        var c = new Quaternion(a.x * u + b.x * s * t, a.y * u + b.y * s * t, a.z * u + b.z * s * t, a.w * u + b.w * s * t); float l = 1f / Mathf.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + c.w * c.w);
        return new Quaternion(c.x * l, c.y * l, c.z * l, c.w * l);
    }

    void LateUpdate()
    {
        if (!gotowe || ruch == null || kosc.Length == 0) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;
        zaleglosc += dt; if (dokladnosc <= 0 && (Time.frameCount + klatka) % 3 != 0) return;
        Krok(zaleglosc); zaleglosc = 0f;
    }

    /// <summary>Policz i ustaw pozę (także z edytora, do kontroli).</summary>
    public void Krok(float dt)
    {
        if (rel == null) Przygotuj();
        czas += dt * tempo; float dl = ruch.Czas; if (ruch.petla) { if (dl > 0f) czas = Mathf.Repeat(czas, dl); } else czas = Mathf.Clamp(czas, 0f, dl);
        float f = czas * ruch.fps; int a = Mathf.Min((int)f, ruch.n - 1), b = ruch.petla ? (a + 1) % ruch.n : Mathf.Min(a + 1, ruch.n - 1); float u = Mathf.Clamp01(f - a);
        int nk = kosc.Length, ile = dokladnosc >= 2 ? nk : Mathf.Min(Tulow, nk), oa = a * nk * 4, ob = b * nk * 4; var q = ruch.q;
        // biodra w osiach postaci, reszta względem bioder: przejście między leżeniem a wstawaniem nie skręca ciała
        var bio = Lerp(Q(q, oa), Q(q, ob), u); var ibio = Quaternion.Inverse(bio); rel[0] = bio;
        for (int i = 1; i < ile; i++) rel[i] = ibio * Lerp(Q(q, oa + i * 4), Q(q, ob + i * 4), u);
        hNow = Vector3.LerpUnclamped(ruch.h[a], ruch.h[b], u); stNow = Mathf.LerpUnclamped(ruch.stopa[a], ruch.stopa[b], u);
        if (przejscie > 0f)
        {
            przejscie -= dt; float w = Mathf.Clamp01(1f - przejscie / dlPrzejscia); w = w * w * (3f - 2f * w);
            for (int i = 0; i < ile; i++) rel[i] = Quaternion.Slerp(stare[i], rel[i], w); hNow = Vector3.LerpUnclamped(hStare, hNow, w);
        }
        swiat[0] = rel[0]; for (int i = 1; i < ile; i++) swiat[i] = rel[0] * rel[i];
        Glowa(dt); if (wstrzas > .01f) { var w = Quaternion.AngleAxis(-wstrzas * 22f, wstrzasOs); for (int i = SPINE; i <= HEAD; i++) swiat[i] = w * swiat[i]; for (int i = 6; i < 10; i++) swiat[i] = w * swiat[i]; for (int i = 14; i < 18; i++) swiat[i] = w * swiat[i]; wstrzas *= Mathf.Exp(-dt * 7f); }

        for (int i = 0; i < ile; i++)
        {
            var t = kosc[i]; swiat[i] = swiat[i] * spocz[i]; if (!t) continue; int r = rodzic[i];
            t.localRotation = Quaternion.Inverse(r < 0 ? posrednie[i] : swiat[r] * posrednie[i]) * swiat[i];
        }
        var h = kosc[HIPS]; if (!h) return;
        var poz = biodra0 + hNow * biodraY; float s = Skala; h.position = transform.TransformPoint(poz + Vector3.up * dosuw);
        // najniższa stopa dokładnie na ziemi (albo tyle nad nią, ile w nagraniu biegu czy skoku)
        if (!float.IsNaN(stNow) && kosc[STOPA_L] && kosc[STOPA_P])
        {
            float y0 = transform.position.y, m = Mathf.Min(kosc[STOPA_L].position.y - y0 - stopaY * s, kosc[STOPA_P].position.y - y0 - stopaY * s);
            if (kosc[PALCE_L] && kosc[PALCE_P]) m = Mathf.Min(m, Mathf.Min(kosc[PALCE_L].position.y - y0 - palceY * s, kosc[PALCE_P].position.y - y0 - palceY * s));
            float cel = stNow * biodraY - m / s + dosuw, sz = Mathf.Abs(cel - dosuw) > .25f * biodraY ? 1f : 1f - Mathf.Exp(-dt * 25f); float nowy = Mathf.Lerp(dosuw, Mathf.Clamp(cel, -.4f * biodraY, .4f * biodraY), sz);
            h.position += transform.up * ((nowy - dosuw) * s); dosuw = nowy;
        }
        else dosuw = Mathf.MoveTowards(dosuw, 0f, dt * .5f);
        // cios w konkretny punkt: ramię bijącej ręki dociąga pięść do głowy przeciwnika
        if (celujSila > .01f && kosc.Length > 17)
        {
            int d = Vector3.Dot(kosc[9].position - kosc[17].position, transform.forward) > 0f ? 9 : 17; var ramie = kosc[d - 2]; if (ramie) { var a0 = kosc[d].position - ramie.position; var b0 = celuj - ramie.position; var o = Quaternion.FromToRotation(a0, b0); o.ToAngleAxis(out float kat, out var os); if (kat > 180f) kat -= 360f; ramie.rotation = Quaternion.AngleAxis(Mathf.Clamp(kat, -42f, 42f) * celujSila, os) * ramie.rotation; }
        }
        celujSila = 0f;
    }
    Vector3 celuj; float celujSila;
    /// <summary>w tej klatce poprowadź bijącą rękę w ten punkt (siła 0–1)</summary>
    public void Celuj(Vector3 p, float sila) { celuj = p; celujSila = Mathf.Clamp01(sila); }

    void Glowa(float dt)
    {
        float cy = 0f, cp = 0f, cel = 0f;
        if (maPatrzec && kosc[HEAD])
        {
            var k = Quaternion.Inverse(transform.rotation) * (patrz - kosc[HEAD].position); var przod = swiat[SPINE] * Vector3.forward; float ciala = Mathf.Atan2(przod.x, przod.z) * Mathf.Rad2Deg;
            cy = Mathf.DeltaAngle(ciala, Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg); cp = -Mathf.Atan2(k.y, new Vector2(k.x, k.z).magnitude) * Mathf.Rad2Deg;
            if (Mathf.Abs(cy) < 105f) { cel = 1f; cy = Mathf.Clamp(cy, -62f, 62f); cp = Mathf.Clamp(cp, -25f, 25f); }
        }
        float w = 1f - Mathf.Exp(-dt * 5f); patrzSila = Mathf.Lerp(patrzSila, cel, w); if (patrzSila < .01f) return;
        patrzKat = Mathf.Lerp(patrzKat, cel > 0f ? cy : patrzKat, w); patrzPion = Mathf.Lerp(patrzPion, cel > 0f ? cp : patrzPion, w);
        var os = Vector3.right; swiat[NECK] = Quaternion.AngleAxis(patrzKat * .4f * patrzSila, Vector3.up) * swiat[NECK];
        swiat[HEAD] = Quaternion.AngleAxis(patrzKat * .85f * patrzSila, Vector3.up) * Quaternion.AngleAxis(patrzPion * .7f * patrzSila, Quaternion.AngleAxis(patrzKat, Vector3.up) * os) * swiat[HEAD];
    }

    /// <summary>Kierunek od bioder do głowy na ziemi, w stopniach świata: po upadku wstawanie zaczyna się w tę samą stronę.</summary>
    public float KierunekLezenia() { var k = kosc[HEAD].position - kosc[HIPS].position; return Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg; }
    public Vector3 Biodra => kosc.Length > 0 && kosc[HIPS] ? kosc[HIPS].position : transform.position + Vector3.up;
    public Vector3 GlowaPoz => kosc.Length > HEAD && kosc[HEAD] ? kosc[HEAD].position : transform.position + Vector3.up * wzrost * Skala;
    public Transform Dlon(bool prawa) => kosc.Length > 17 ? kosc[prawa ? 17 : 9] : null;
    /// <summary>po przestawieniu postaci (wstawanie po upadku): zdejmij z pozy przesunięcie i obrót, które przejął korzeń</summary>
    public void PrzejmijKorzen(float obrotKorzenia, Vector3 przesuniecieBioder)
    {
        if (rel == null) return; rel[0] = Quaternion.AngleAxis(-obrotKorzenia, Vector3.up) * rel[0]; hNow = new Vector3(0f, hNow.y, 0f) + przesuniecieBioder;
    }

#if UNITY_EDITOR
    // Kierunki wzorcowe pozy T, takie same jak w tools/zbuduj_ruchy.py: ramiona poziomo w bok, nogi w dół, stopy tylko w poziomie.
    static readonly string[] Boki = { "Left", "Right" };
    static int Nr(string n) => Array.IndexOf(BraxRuchy.Kosci, n);
    /// <summary>Policz dane kości z pozy spoczynkowej (siatka świeżo z pliku). Zwraca opis braków albo null.</summary>
    public string Ustaw(Func<string, Transform> znajdz, float ziemiaY)
    {
        BraxRuchy.Laduj(); var K = BraxRuchy.Kosci; int n = K.Length; kosc = new Transform[n]; rodzic = new int[n]; spocz = new Quaternion[n]; posrednie = new Quaternion[n];
        for (int i = 0; i < n; i++) { kosc[i] = znajdz(K[i]); if (!kosc[i] && i < Tulow) return "brak kości " + K[i]; }
        var iq = Quaternion.Inverse(transform.rotation); Vector3 L(Transform t) => transform.InverseTransformPoint(t.position);
        for (int i = 0; i < n; i++)
        {
            rodzic[i] = -1; spocz[i] = posrednie[i] = Quaternion.identity; if (!kosc[i]) continue;
            for (var p = kosc[i].parent; p && p != transform; p = p.parent) { int j = Array.IndexOf(kosc, p); if (j >= 0) { rodzic[i] = j; break; } }
            if (rodzic[i] > i) return "zła kolejność kości " + K[i];
            var c = Quaternion.identity; string s = K[i].StartsWith("Left") ? "Left" : K[i].StartsWith("Right") ? "Right" : "", r = s == "" ? "" : K[i].Substring(s.Length);
            if (s != "" && !r.StartsWith("HandT") && !r.StartsWith("HandI") && !r.StartsWith("HandM") && !r.StartsWith("HandR") && !r.StartsWith("HandP"))
            {
                float bok = s == "Left" ? -1f : 1f; string do_ = r == "Arm" ? "ForeArm" : r == "ForeArm" ? "Hand" : r == "Hand" ? "HandMiddle1" : r == "UpLeg" ? "Leg" : r == "Leg" ? "Foot" : r == "Foot" || r == "ToeBase" ? "ToeBase" : "", od = r == "ToeBase" ? "Foot" : r;
                if (do_ != "" && Nr(s + do_) >= 0 && znajdz(s + do_) && znajdz(s + od))
                {
                    var k = L(znajdz(s + do_)) - L(znajdz(s + od)); bool stopa = do_ == "ToeBase"; if (stopa) k.y = 0f;
                    c = Quaternion.FromToRotation(stopa ? Vector3.forward : r.EndsWith("Leg") ? Vector3.down : new Vector3(bok, 0f, 0f), k.normalized);
                }
            }
            spocz[i] = Quaternion.Inverse(c) * (iq * kosc[i].rotation); posrednie[i] = iq * kosc[i].parent.rotation;
        }
        for (int i = 0; i < n; i++) if (kosc[i] && rodzic[i] >= 0) posrednie[i] = Quaternion.Inverse(iq * kosc[rodzic[i]].rotation) * posrednie[i];
        biodra0 = L(kosc[HIPS]); biodra0.y -= ziemiaY; biodraY = biodra0.y; biodra0.x = biodra0.z = 0f;
        stopaY = Mathf.Min(L(kosc[STOPA_L]).y, L(kosc[STOPA_P]).y) - ziemiaY; palceY = Mathf.Min(L(kosc[PALCE_L]).y, L(kosc[PALCE_P]).y) - ziemiaY;
        gotowe = biodraY > .1f; return gotowe ? null : "biodra na wysokości " + biodraY;
    }
#endif
}
#endif
