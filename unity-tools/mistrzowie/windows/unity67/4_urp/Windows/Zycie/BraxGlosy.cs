#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// GŁOSY MIESZKAŃCÓW: polskie nagrania (Piper, źródła CC0) i dymki z tym samym tekstem. Ludzie, którzy mają w planie „rozmawia”, prowadzą prawdziwą rozmowę na
// zmianę; słychać ją z kilkunastu metrów, gdy się obok nich przechodzi. Teksty: unity-tools/mistrzowie/windows/zycie/kwestie.py.
public static class BraxGlosy
{
    public sealed class Kwestia { public string id, tekst; }
    static Dictionary<string, List<Kwestia>> kat; static List<List<Kwestia>> rozmowy; static readonly Dictionary<string, AudioClip> pamiec = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, int> ostatnia = new Dictionary<string, int>();
    static void Laduj()
    {
        if (kat != null) return; kat = new Dictionary<string, List<Kwestia>>(); rozmowy = new List<List<Kwestia>>(); var t = Resources.Load<TextAsset>("ZycieMM/kwestie"); if (!t) { Debug.LogError("BRAX_ZYCIE brak kwestii"); return; }
        foreach (var l in t.text.Split('\n'))
        {
            var f = l.Trim().Split('|'); if (f[0] == "K" && f.Length > 4) { if (!kat.TryGetValue(f[1], out var k)) kat[f[1]] = k = new List<Kwestia>(); k.Add(new Kwestia { id = f[3], tekst = f[4] }); }
            else if (f[0] == "R" && f.Length > 3) { int n = int.Parse(f[1]); while (rozmowy.Count <= n) rozmowy.Add(new List<Kwestia>()); rozmowy[n].Add(new Kwestia { id = f[2], tekst = f[3] }); }
        }
    }
    public static Kwestia Losuj(string kategoria, BraxOsoba o)
    {
        Laduj(); if (!kat.TryGetValue(kategoria, out var l) || l.Count == 0) return null; string kl = (o ? o.id : "") + kategoria; if (!ostatnia.TryGetValue(kl, out int i)) i = (o ? o.Ziarno : 0) % l.Count; else i = (i + 1) % l.Count; ostatnia[kl] = i; return l[i];
    }
    public static List<Kwestia> Rozmowa(int nr) { Laduj(); return rozmowy.Count == 0 ? null : rozmowy[(nr % rozmowy.Count + rozmowy.Count) % rozmowy.Count]; }
    public static bool Ma(string kategoria) { Laduj(); return kat.ContainsKey(kategoria); }
    static HashSet<string> osoby; static readonly Dictionary<string, int> wersja = new Dictionary<string, int>();
    /// <summary>nagranie własnym głosem osoby; kto je ma, mówi ZycieMM/glosy_wlasne.txt (po jednym imieniu w wierszu). Wersje _2, _3 idą na zmianę.</summary>
    public static AudioClip Wlasne(string kto, string id)
    {
        if (osoby == null) { osoby = new HashSet<string>(); var t = Resources.Load<TextAsset>("ZycieMM/glosy_wlasne"); if (t) foreach (var l in t.text.Split('\n')) if (l.Trim() != "") osoby.Add(l.Trim()); } if (!osoby.Contains(kto)) return null;
        string k = kto + "_" + id; wersja.TryGetValue(k, out int n); var c = Nagranie(kto, id + (n == 0 ? "" : "_" + (n + 1))); if (!c && n > 0) { n = 0; c = Nagranie(kto, id); } wersja[k] = n + 1; return c;
    }
    public static AudioClip Nagranie(string glos, string id)
    {
        // dubbing angielski: „patryk_93c50141_en”; dopóki go nie ma, zostaje polski głos z angielskim napisem
        if (BraxTeksty.Mowa == "en" && !id.Contains("_en")) { var a = Nagranie(glos, id.Length > 8 ? id.Substring(0, 8) + "_en" + id.Substring(8) : id + "_en"); if (a) return a; }
        string k = glos + "_" + id; if (pamiec.TryGetValue(k, out var c)) return c; c = Resources.Load<AudioClip>("ZycieMM/Glosy/" + k); pamiec[k] = c; return c;
    }

    // ---------------- dźwięki z kodu: uderzenie, blok, upadek, piłka, tłum ----------------
    static AudioClip cios, kop, blok, upadek, pilka, tlum, gwizd, silnik;
    static float Szum(System.Random r) => (float)r.NextDouble() * 2f - 1f;
    static AudioClip Zrob(string n, float sek, System.Func<float, System.Random, float> f) { const int sr = 32000; int m = (int)(sek * sr); var x = new float[m]; var r = new System.Random(n.GetHashCode()); float lp = 0f; for (int i = 0; i < m; i++) { float v = f(i / (float)sr, r); lp += (v - lp) * .55f; x[i] = Mathf.Clamp(lp, -1f, 1f); } var c = AudioClip.Create(n, m, 1, sr, false); c.SetData(x, 0); return c; }
    public static AudioClip Cios => cios ? cios : cios = Zrob("cios", .22f, (t, r) => Mathf.Sin(2f * Mathf.PI * (95f - 190f * t) * t) * Mathf.Exp(-t * 26f) * .95f + Szum(r) * Mathf.Exp(-t * 90f) * .75f);
    public static AudioClip Kop => kop ? kop : kop = Zrob("kop", .3f, (t, r) => Mathf.Sin(2f * Mathf.PI * (72f - 110f * t) * t) * Mathf.Exp(-t * 17f) + Szum(r) * Mathf.Exp(-t * 60f) * .6f);
    public static AudioClip Blok => blok ? blok : blok = Zrob("blok", .14f, (t, r) => Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t * 45f) * .5f + Szum(r) * Mathf.Exp(-t * 70f) * .5f);
    public static AudioClip Upadek => upadek ? upadek : upadek = Zrob("upadek", .5f, (t, r) => Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 11f) + Szum(r) * Mathf.Exp(-t * 22f) * .35f);
    // ryk bólu Braxa: byk, więc niski głos z gardłowym warkotem; ton opada, a formanty zmieniają się jak przy otwieraniu pyska (właściciel 28.12.2026, 22:55)
    static AudioClip[] bol; static AudioClip Bol_(string n, float dl, float f0, float f1, float chryp)
    {
        const int sr = 32000; int m = (int)(dl * sr); var x = new float[m]; var r = new System.Random(n.Length * 77 + (int)(f0 * 10f)); float faza = 0f, dr = 0f, sz = 0f; var y1 = new float[3]; var y2 = new float[3]; float mx = 1e-4f;
        for (int i = 0; i < m; i++)
        {
            float t = i / (float)sr, u = t / dl; dr += (Szum(r) - dr) * .004f; float ob = Mathf.Min(1f, t * 14f) * Mathf.Pow(Mathf.Clamp01(1f - u), .75f), ton = Mathf.Lerp(f0, f1, Mathf.Pow(u, 1.3f)) * (1f + dr * 1.6f + .035f * Mathf.Sin(t * 41f)) * (1f + .16f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 2.4f))); faza += ton / sr; faza -= Mathf.Floor(faza); float pila = faza < .42f ? Mathf.Sin(Mathf.PI * faza / .42f) : -.28f * Mathf.Exp(-(faza - .42f) * 7f); float war = 1f - chryp * (.5f + .5f * Mathf.Sin(6.2832f * (27f + 6f * dr) * t)); sz += (Szum(r) - sz) * .5f; float zr = pila * war + sz * (.10f + .16f * chryp), su = 0f; float ot = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.15f));
            for (int k = 0; k < 3; k++) { float fo = k == 0 ? 330f + 330f * ot : k == 1 ? 820f + 330f * ot : 2150f, bw = k == 0 ? 95f : k == 1 ? 140f : 260f, R = Mathf.Exp(-Mathf.PI * bw / sr), a1 = 2f * R * Mathf.Cos(6.2832f * fo / sr); float y = zr * (1f - R) * (k == 0 ? 1f : k == 1 ? .75f : .35f) + a1 * y1[k] - R * R * y2[k]; y2[k] = y1[k]; y1[k] = y; su += y; } x[i] = su * ob; mx = Mathf.Max(mx, Mathf.Abs(x[i]));
        }
        for (int i = 0; i < m; i++) { float q = x[i] / mx * 1.5f; x[i] = q / (1f + Mathf.Abs(q)) * 1.35f; } var c = AudioClip.Create(n, m, 1, sr, false); c.SetData(x, 0); return c;
    }
    /// <summary>nr 0–2 ryk, 3–4 krótki jęk</summary>
    public static AudioClip Bol(int nr) { if (bol == null) bol = new[] { Bol_("bol1", 1.15f, 168f, 92f, .45f), Bol_("bol2", .82f, 196f, 118f, .30f), Bol_("bol3", 1.45f, 150f, 74f, .62f), Bol_("bol4", .42f, 128f, 96f, .25f), Bol_("bol5", .60f, 112f, 70f, .55f) }; return bol[Mathf.Clamp(nr, 0, bol.Length - 1)]; }
    public static AudioClip Pilka => pilka ? pilka : pilka = Zrob("pilka", .16f, (t, r) => Mathf.Sin(2f * Mathf.PI * (240f - 500f * t) * t) * Mathf.Exp(-t * 32f) * .6f + Szum(r) * Mathf.Exp(-t * 120f) * .25f);
    public static AudioClip Gwizdek => gwizd ? gwizd : gwizd = Zrob("gwizdek", .55f, (t, r) => Mathf.Sin(2f * Mathf.PI * (2650f + 90f * Mathf.Sin(t * 260f)) * t) * Mathf.Min(1f, t * 40f) * Mathf.Min(1f, (.55f - t) * 14f) * .35f);
    /// <summary>pętla tłumu: wiele niezależnych głosów szumowych w paśmie mowy, fale głośności</summary>
    public static AudioClip Tlum
    {
        get
        {
            if (tlum) return tlum; const int sr = 24000; int n = sr * 9; var x = new float[n]; var r = new System.Random(41);
            for (int g = 0; g < 46; g++)
            {
                float f1 = 280f + (float)r.NextDouble() * 520f, f2 = 900f + (float)r.NextDouble() * 1300f, faza = (float)r.NextDouble() * 9f, sz = .3f + (float)r.NextDouble() * .8f, a1 = 0f, a2 = 0f, b1 = 0f, b2 = 0f, si = (.35f + .65f * (float)r.NextDouble()) * .05f; float w1 = 2f * Mathf.PI * f1 / sr, w2 = 2f * Mathf.PI * f2 / sr, q = .985f;
                for (int i = 0; i < n; i++) { float s = Szum(r); float y = s + 2f * q * Mathf.Cos(w1) * a1 - q * q * a2; a2 = a1; a1 = y; float v = s + 2f * q * Mathf.Cos(w2) * b1 - q * q * b2; b2 = b1; b1 = v; float o = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * (i / (float)n * Mathf.Round(9f * sz) + faza))); x[i] += (y + v * .5f) * o * o * si; }
            }
            float m = 0f; foreach (var v in x) m = Mathf.Max(m, Mathf.Abs(v)); for (int i = 0; i < n; i++) x[i] = x[i] / m * .8f; int z = sr / 4; for (int i = 0; i < z; i++) { float w = i / (float)z; x[i] = x[i] * w + x[n - z + i] * (1f - w); }
            tlum = AudioClip.Create("tłum", n - z, 1, sr, false); var y2 = new float[n - z]; System.Array.Copy(x, y2, n - z); tlum.SetData(y2, 0); return tlum;
        }
    }
    static AudioSource[] pula; static int nrP;
    public static void Zagraj(AudioClip c, Vector3 p, float glosnosc = 1f, float ton = 1f, float zasieg = 32f)
    {
        if (pula == null || !pula[0]) { pula = new AudioSource[8]; for (int i = 0; i < 8; i++) { var g = new GameObject("Życie | dźwięk " + i); pula[i] = g.AddComponent<AudioSource>(); pula[i].spatialBlend = 1f; pula[i].rolloffMode = AudioRolloffMode.Linear; pula[i].minDistance = 3f; pula[i].dopplerLevel = 0f; pula[i].playOnAwake = false; } }
        var s = pula[nrP++ % 8]; s.transform.position = p; s.maxDistance = zasieg; s.pitch = ton; s.volume = glosnosc; s.clip = c; s.Play();
    }
}
#endif
