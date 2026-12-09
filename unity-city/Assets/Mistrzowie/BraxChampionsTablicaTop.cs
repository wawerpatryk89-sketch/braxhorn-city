using System;
using System.Collections.Generic;
using UnityEngine;
using R = BraxChampionsWynikiKladow;
using U = BraxChampionsTablicaUklad;

// THE TOP 10 BOARD IN THE PADDOCK (owner 24.11.2026 20:31, his pick "Tablica TOP 10"; the cup and the podium beside it taken
// back at 22:06: "to miało być wypożyczalna rozrywka"; 9.12 premium - no pixels, its picture generated sharp and animated,
// "Takiej jakości wymagam wszędzie"): its pages turning every 8 s as a broadcast's results board's do - TOP 10 · WYŚCIG,
// OKRĄŻENIE, SKOK; each row the place (medals for the first three), the value, who (TY green, his row lit), his quad's colour,
// the day (the picture: BraxChampionsTablicaUklad).
// With the owner's own board (9.12 10:59 - 11:00: his three pictures, one a page) his picture IS the board - each page's
// fading in over the last at the turn - and only the data is laid on it (BraxChampionsTablicaUklad.StronaSzablonu).
// Drawn on the screen as meshes 1 cm before it (the LED panel under them hidden): his board or his photo behind (10:51: a
// rider on a quad in a pine wood, pushing in slowly over each page), the shapes in their colours (vertex colours, gradients),
// the texts letter by letter from the premium typeface's atlas (Montserrat SemiBold, SIL OFL - the
// owner's 10.11 "Globalnie zakaz tanich napisów": no built-in or system font; build_tablica_atlas.py) - both in
// Braxhorn/ChampionsTablica (unlit, as a screen shines). The atlas's letters at 128 px to the em with their mipmaps: sharp
// near, calm from afar (ZASADA-MIGOTANIE). Rebuilt while seen (a few hundred letters), nothing when not.
[DisallowMultipleComponent]
public sealed class BraxChampionsTablicaTop : MonoBehaviour
{
    public Renderer ekran;                       // the LED panel (hidden under the picture)
    public Material material;                    // Braxhorn/ChampionsTablica (the editor's asset)
    public Texture2D atlas;                      // the premium typeface's letters (TablicaAtlas.png)
    public TextAsset metryki;                    // their metrics (TablicaAtlas.json)
    public Texture2D zdjecie;                    // the owner's picture behind (9.12 10:51; none: the dark ground)
    public Texture2D[] szablony;                 // his whole board, a picture a page: WYŚCIG, OKRĄŻENIE, SKOK (9.12 10:59 - 11:00)
    public float szer = 9.6f, wys = 4.8f;        // the screen (world units)

    public const int Stron = 3;
    [Serializable] sealed class Znak { public string c = ""; public float adv, x0, x1, y0, y1, u0, u1, v0, v1; }
    [Serializable] sealed class Metryki { public float cap = .7f, spacja = .276f; public Znak[] znaki; }
    Metryki met; readonly Dictionary<char, Znak> znaki = new Dictionary<char, Znak>();

    Mesh ksztalty, napisy, tlo, tloA, tloB; Material matKsztalty, matNapisy, matTlo, matA, matB; Renderer rk, rn;
    int poprzednia = -1;
    readonly List<U.Ksztalt> k = new List<U.Ksztalt>(); readonly List<U.Napis> n = new List<U.Napis>();
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tr = new List<int>();
    readonly List<string[]> wiersze = new List<string[]>();
    int strona = -1, wersja = -1; float poczatek;

    void Start()
    {
        if (!material || !atlas || !metryki) { enabled = false; return; }           // (the editor warned: the LED panel stays)
        try { met = JsonUtility.FromJson<Metryki>(metryki.text); } catch { met = null; }
        if (met == null || met.znaki == null) { enabled = false; return; }
        foreach (var z in met.znaki) if (!string.IsNullOrEmpty(z.c)) znaki[z.c[0]] = z;
        int q = material.renderQueue;
        if (MaSzablony())
        {
            // his board: the page's picture over the last one, fading in at each turn
            matA = new Material(material) { name = "tor kładów tablica TOP 10 | szablon (poprzedni)" }; matA.SetFloat("_TylkoAlfa", 0f); matA.renderQueue = q - 1;
            matB = new Material(material) { name = "tor kładów tablica TOP 10 | szablon" }; matB.SetFloat("_TylkoAlfa", 0f);
            tloA = Nowa("szablon poprzedni", matA, out _); tloB = Nowa("szablon", matB, out _);
            Czworokat(tloA, 1f); Czworokat(tloB, 1f);
        }
        else if (zdjecie)
        {
            matTlo = new Material(material) { name = "tor kładów tablica TOP 10 | zdjęcie", mainTexture = zdjecie }; matTlo.SetFloat("_TylkoAlfa", 0f);
            tlo = Nowa("zdjecie", matTlo, out _);
            tlo.SetVertices(new List<Vector3> { Pkt(0f, 0f), Pkt(U.W, 0f), Pkt(U.W, U.H), Pkt(0f, U.H) });
            tlo.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            tlo.SetUVs(0, new List<Vector2> { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) });
            tlo.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0); tlo.RecalculateBounds();
        }
        matKsztalty = new Material(material) { name = "tor kładów tablica TOP 10 | obraz", mainTexture = Texture2D.whiteTexture }; matKsztalty.SetFloat("_TylkoAlfa", 0f); matKsztalty.renderQueue = q + 1;
        matNapisy = new Material(material) { name = "tor kładów tablica TOP 10 | napisy", mainTexture = atlas }; matNapisy.SetFloat("_TylkoAlfa", 1f); matNapisy.renderQueue = q + 2;
        ksztalty = Nowa("obraz", matKsztalty, out rk); napisy = Nowa("napisy", matNapisy, out rn);
        if (ekran) ekran.enabled = false;
        Strona();
        Rysuj(0f);
    }

    Mesh Nowa(string nazwa, Material m, out Renderer r)
    {
        var go = new GameObject(nazwa); go.transform.SetParent(transform, false);
        var mesh = new Mesh { name = "tor kładów tablica TOP 10 | " + nazwa }; mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        r = mr; return mesh;
    }

    void Update()
    {
        float t = Time.time - poczatek;
        if (t >= U.Okres) { Strona(); t = 0f; }
        else if (wersja != R.Wersja) { Dane(); }
        if (!(rk && rk.isVisible) && !(rn && rn.isVisible)) return;
        Rysuj(t);
    }

    bool MaSzablony() { if (szablony == null) return false; foreach (var x in szablony) if (x) return true; return false; }
    /// <summary>The next page (with his board: the next he drew - a page without its picture waits for it).</summary>
    void Strona()
    {
        poprzednia = strona;
        for (int i = 0; i < Stron; i++)
        {
            strona = (strona + 1) % Stron;
            if (!MaSzablony() || (strona < szablony.Length && szablony[strona])) break;
        }
        poczatek = Time.time; Dane();
        if (matB)
        {
            matB.mainTexture = szablony[strona];
            matA.mainTexture = poprzednia >= 0 && poprzednia < szablony.Length && szablony[poprzednia] ? szablony[poprzednia] : szablony[strona];
        }
    }
    void Czworokat(Mesh m, float alfa)
    {
        var bialy = new Color(1f, 1f, 1f, alfa);
        m.Clear();
        m.SetVertices(new List<Vector3> { Pkt(0f, 0f), Pkt(U.W, 0f), Pkt(U.W, U.H), Pkt(0f, U.H) });
        m.SetColors(new List<Color> { bialy, bialy, bialy, bialy });
        m.SetUVs(0, new List<Vector2> { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) });
        m.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0); m.RecalculateBounds();
    }
    void Dane()
    {
        wersja = R.Wersja; wiersze.Clear();
        var r = strona == 0 ? R.Rodzaj.Wyscig : strona == 1 ? R.Rodzaj.Okrazenie : R.Rodzaj.Skok;
        var l = R.Lista(r);
        for (int i = 0; i < l.Count && i < U.Wierszy; i++) wiersze.Add(new[] { (i + 1) + ".", R.Wartosc(r, l[i].w), l[i].kto ?? "", l[i].klad ?? "", l[i].data ?? "" });
    }

    Vector3 Pkt(float x, float y) => new Vector3((x / U.W - .5f) * szer, (.5f - y / U.H) * wys, 0f);

    void Rysuj(float t)
    {
        bool szablon = matB != null;
        U.Strona(k, n, strona, Stron, wiersze, t, zdjecie != null, szablon);
        if (szablon) Czworokat(tloB, U.Przenikanie(t));
        if (matTlo && !szablon)                                           // the picture's slow push in
        {
            float z = 1f / U.Zblizenie(t);
            matTlo.mainTextureScale = new Vector2(z, z);
            matTlo.mainTextureOffset = new Vector2(U.ZdjecieSrodekX * (1f - z), U.ZdjecieSrodekY * (1f - z));
        }
        // the shapes
        v.Clear(); c.Clear(); uv.Clear(); tr.Clear();
        foreach (var s in k) Ksztalt(s);
        ksztalty.Clear(); ksztalty.SetVertices(v); ksztalty.SetColors(c); ksztalty.SetUVs(0, uv); ksztalty.SetTriangles(tr, 0); ksztalty.RecalculateBounds();
        // the texts, letter by letter from the atlas
        v.Clear(); c.Clear(); uv.Clear(); tr.Clear();
        foreach (var s in n) Tekst(s);
        napisy.Clear(); napisy.SetVertices(v); napisy.SetColors(c); napisy.SetUVs(0, uv); napisy.SetTriangles(tr, 0); napisy.RecalculateBounds();
    }

    void Ksztalt(U.Ksztalt s)
    {
        Color Barwa(float x, float y) => s.poziomo ? Color.Lerp(s.a, s.b, Mathf.InverseLerp(s.x0, s.x1, x)) : Color.Lerp(s.a, s.b, Mathf.InverseLerp(s.y0, s.y1, y));
        int b = v.Count;
        float r = Mathf.Min(s.r, (s.x1 - s.x0) * .5f, (s.y1 - s.y0) * .5f);
        if (r <= .5f && !s.kolo)
        {
            // (its left and right edges leaned about its middle: skosL, skosP)
            float ym = (s.y0 + s.y1) * .5f, l0 = s.x0 + (ym - s.y0) * s.skosL, l1 = s.x0 + (ym - s.y1) * s.skosL, p0 = s.x1 + (ym - s.y0) * s.skosP, p1 = s.x1 + (ym - s.y1) * s.skosP;
            v.Add(Pkt(l0, s.y0)); v.Add(Pkt(p0, s.y0)); v.Add(Pkt(p1, s.y1)); v.Add(Pkt(l1, s.y1));
            c.Add(Barwa(l0, s.y0)); c.Add(Barwa(p0, s.y0)); c.Add(Barwa(p1, s.y1)); c.Add(Barwa(l1, s.y1));
            for (int i = 0; i < 4; i++) uv.Add(Vector2.zero);
            tr.Add(b); tr.Add(b + 1); tr.Add(b + 2); tr.Add(b); tr.Add(b + 2); tr.Add(b + 3);
            return;
        }
        // a fan from the middle round the rounded corners (a circle: its four corners the whole)
        float cx = (s.x0 + s.x1) * .5f, cy = (s.y0 + s.y1) * .5f;
        v.Add(Pkt(cx, cy)); c.Add(Barwa(cx, cy)); uv.Add(Vector2.zero);
        const int luk = 8;
        // (y down: 0 deg right, 90 down) the corners bottom-right, bottom-left, top-left, top-right
        float[] ox = { s.x1 - r, s.x0 + r, s.x0 + r, s.x1 - r }, oy = { s.y1 - r, s.y1 - r, s.y0 + r, s.y0 + r };
        for (int q = 0; q < 4; q++)
            for (int j = 0; j <= luk; j++)
            {
                float a = (q * 90f + j * 90f / luk) * Mathf.Deg2Rad;
                float x = ox[q] + Mathf.Cos(a) * r, y = oy[q] + Mathf.Sin(a) * r;
                v.Add(Pkt(x, y)); c.Add(Barwa(x, y)); uv.Add(Vector2.zero);
            }
        int m = 4 * (luk + 1);
        for (int j = 0; j < m; j++) { tr.Add(b); tr.Add(b + 1 + j); tr.Add(b + 1 + (j + 1) % m); }
    }

    /// <summary>A text: its capitals s.cap high (the em from the typeface's capitals; smaller when it would be wider than
    /// s.maxSzer), each letter at its advance plus the spacing, aligned on x, its capitals' middle on y, leaned by s.pochyl.</summary>
    void Tekst(U.Napis s)
    {
        float em = s.cap / met.cap, odstep = s.odstep * em, szer0 = 0f;
        for (int i = 0; i < s.s.Length; i++) szer0 += (znaki.TryGetValue(s.s[i], out var z) ? z.adv : met.spacja) * em + (i > 0 ? odstep : 0f);
        float cap = s.cap;
        if (s.maxSzer > 0f && szer0 > s.maxSzer) { float f = s.maxSzer / szer0; em *= f; odstep *= f; szer0 = s.maxSzer; cap *= f; }
        float x = s.wyr == U.Wyr.Lewo ? s.x : s.wyr == U.Wyr.Prawo ? s.x - szer0 : s.x - szer0 * .5f;
        float linia = s.y + cap * .5f;                                           // the baseline (canvas y down)
        Vector3 Q(float gx, float gy) => Pkt(gx + (linia - gy - cap * .5f) * s.pochyl, gy);   // leaned about the capitals' middle
        for (int i = 0; i < s.s.Length; i++)
        {
            if (i > 0) x += odstep;
            if (!znaki.TryGetValue(s.s[i], out var z)) { x += met.spacja * em; continue; }
            float gx0 = x + z.x0 * em, gx1 = x + z.x1 * em, gy0 = linia - z.y1 * em, gy1 = linia - z.y0 * em;
            int b = v.Count;
            v.Add(Q(gx0, gy0)); uv.Add(new Vector2(z.u0, z.v1)); v.Add(Q(gx1, gy0)); uv.Add(new Vector2(z.u1, z.v1));
            v.Add(Q(gx1, gy1)); uv.Add(new Vector2(z.u1, z.v0)); v.Add(Q(gx0, gy1)); uv.Add(new Vector2(z.u0, z.v0));
            for (int q = 0; q < 4; q++) c.Add(s.c);
            tr.Add(b); tr.Add(b + 1); tr.Add(b + 2); tr.Add(b); tr.Add(b + 2); tr.Add(b + 3);
            x += z.adv * em;
        }
    }
}
