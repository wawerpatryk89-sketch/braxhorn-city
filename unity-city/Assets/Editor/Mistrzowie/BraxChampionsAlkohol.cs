using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// HIS ALCOHOL (owner 8.12.2026 20:18: "Alkochol w puls i wszędzie gdzie jest ma być ten mój prawdziwy !", "Tak jak chyba w
// osiedlu jest na imprezie"). The estate's discotheque stands his library's bottles on its bar (BraxClaudeOsiedleDyskoteka:
// "bar_butelki_helyeouka" of the pack osiedle_wnetrza - Helyeouka's "Whiskey and Wine Low-Poly Bottles", CC BY; encrypted in
// unity-city/Prywatne, restored in CI). PULS and the E1 bar took them already; the other places that show alcohol stood
// bottles turned in code or Poly Haven's wine bottles. This is the one way every place of the region now stands HIS:
//   Wzdluz  - his sets side by side along a shelf's run,
//   Zestaw  - one set at a point (a credenza, a group on a shelf),
//   Butelka - one bottle taken out of the set (an ice bucket), the way the estate's bar takes its five (Czesci).
// Everything is given in the PARENT'S OWN measure (a..e, p, wys already multiplied by the builder's unit), so it does not
// matter whether the builder's root is scaled before or after. No pack / no model: the call returns 0 / false, the place
// keeps the bottles it had, and the build says so once per place (DO POPRAWKI ALKOHOL_BRAK) - never a silent stand-in.
public static class BraxChampionsAlkohol
{
    public const string Biblioteka = "osiedle_wnetrza", Model = "bar_butelki_helyeouka";
    public const string Podpis = " | bar_butelki_helyeouka (biblioteka właściciela, CC BY)";
    public const float Odstep = .03f;                       // between two sets, in the bottles' heights' measure x 1/.33
    public static int Zestawow, Pojedynczych, Trojkatow, Grup;
    /// <summary>8.12 (owner 21:09 "butelki ... się wczytują, akurat jak się jest blisko przy nich, tak żeby się pokazały, a
    /// tamtych nie widać"): every call's bottles are one group drawn only within this many metres of Brax (the world's
    /// metres, from the group's box; hidden again past + BliskoZapas) - BraxChampionsBlisko</summary>
    public const float BliskoZasieg = 12f, BliskoZapas = 2f;
    static GameObject src; static Bounds b0; static int tri = -1, czesci;
    static readonly HashSet<string> zgloszone = new HashSet<string>();
    static readonly Dictionary<string, int> gdzie = new Dictionary<string, int>();

    /// <summary>(a new city build) forget what the last one measured and counted</summary>
    public static void Od_nowa() { src = null; tri = -1; czesci = 0; Zestawow = Pojedynczych = Trojkatow = Grup = 0; zgloszone.Clear(); gdzie.Clear(); }

    /// <summary>A group for one call's bottles under parent (its own frame: no move, no turn, no scale - the parent's measure
    /// holds inside it), drawn only near Brax (BraxChampionsBlisko).</summary>
    public static Transform Blisko(Transform parent, string nazwa)
    {
        var g = new GameObject(nazwa + " | butelki właściciela (widoczne z bliska)").transform;
        g.SetParent(parent, false); g.localPosition = Vector3.zero; g.localRotation = Quaternion.identity; g.localScale = Vector3.one;
        var b = g.gameObject.AddComponent<BraxChampionsBlisko>(); b.zasieg = BliskoZasieg; b.zapas = BliskoZapas;
        return g;
    }
    /// <summary>the group's renderers written into it (after its bottles stood); an empty group goes</summary>
    public static int Zamknij(Transform g)
    {
        if (!g) return 0;
        var rs = g.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) { UnityEngine.Object.DestroyImmediate(g.gameObject); return 0; }
        g.GetComponent<BraxChampionsBlisko>().rendery = rs; Grup++;
        return rs.Length;
    }
    /// <summary>A set (or a bottle) made ready to be drawn near: the city's materials, no shadow (indoors), NOT static - a
    /// static batch would build one big mesh of all the copies (memory); one model in memory, its copies drawn instanced.</summary>
    public static void NaBlisko(GameObject o)
    {
        BraxMiastoAssety.Przygotuj(o, false, false);
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            foreach (var m in r.sharedMaterials) if (m && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); }
        }
    }

    static bool Zmierz()
    {
        if (tri == 0) return false;
        if (tri > 0) return src;
        tri = 0;
        if (!BraxMiastoAssety.Jest(Biblioteka)) return false;
        src = BraxMiastoAssety.Model(Biblioteka, Model); if (!src) return false;
        try
        {
            var tmp = (GameObject)UnityEngine.Object.Instantiate(src); tmp.transform.position = Vector3.zero; tmp.transform.rotation = src.transform.localRotation;
            b0 = BraxMiastoAssety.Granice(tmp); int t = 0;
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) t += mf.sharedMesh.triangles.Length / 3;
            czesci = Czesci(tmp).Count;
            UnityEngine.Object.DestroyImmediate(tmp);
            if (b0.size.y < 1e-4f || t == 0) return false;
            tri = t; return true;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL: " + ex.Message); return false; }
    }
    static void Brak(string miejsce)
    {
        if (zgloszone.Add(miejsce)) BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL_BRAK: " + miejsce + " - nie ma butelek właściciela (" + Biblioteka + "/" + Model + "); zostają butelki, które tam stały");
    }
    static void Policz(string miejsce, int ile) { gdzie.TryGetValue(miejsce, out int n); gdzie[miejsce] = n + ile; }

    /// <summary>a set's length along its shelf when its bottles are wys tall (the parent's measure)</summary>
    public static float Dlugosc(float wys) => Zmierz() ? Mathf.Max(b0.size.x, b0.size.z) * wys / b0.size.y : 0f;
    /// <summary>a set's depth across its shelf</summary>
    public static float Glebokosc(float wys) => Zmierz() ? Mathf.Min(b0.size.x, b0.size.z) * wys / b0.size.y : 0f;

    // one copy of the set: its bottles' feet in the middle at p, its long side along d, wys tall
    static GameObject Kopia(Transform parent, Vector3 p, Vector3 d, float wys, string nazwa)
    {
        d.y = 0f; d = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.right;
        float s = wys / b0.size.y;
        bool longX = b0.size.x >= b0.size.z;
        float yaw = longX ? Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        var q = Quaternion.Euler(0f, yaw, 0f);
        var o = (GameObject)UnityEngine.Object.Instantiate(src, parent, false);
        o.name = nazwa + Podpis;
        o.transform.localRotation = q * src.transform.localRotation;
        o.transform.localScale = src.transform.localScale * s;
        o.transform.localPosition = p - q * new Vector3(b0.center.x, b0.min.y, b0.center.z) * s;
        return o;
    }

    /// <summary>His sets side by side along the run a..e (the bottles' feet; the parent's measure), the bottles wys tall.
    /// co = 2: every second place only (a thinner shelf where the triangles must be kept down). Returns the sets stood.</summary>
    public static int Wzdluz(Transform parent, Vector3 a, Vector3 e, float wys, string miejsce, int co = 1)
    {
        if (!parent || wys <= 0f) return 0;
        if (!Zmierz()) { Brak(miejsce); return 0; }
        try
        {
            var d = e - a; d.y = 0f; float L = d.magnitude, szer = Dlugosc(wys), gap = Odstep * wys / .33f;
            int n = L < szer ? 0 : Mathf.FloorToInt((L + gap) / (szer + gap)); if (n < 1) return 0;
            int stoi = 0; var g = Blisko(parent, miejsce);
            for (int i = 0; i < n; i += Mathf.Max(1, co))
            {
                var o = Kopia(g, Vector3.Lerp(a, e, (i + .5f) / n), d, wys, miejsce + " | whisky i wino " + (Zestawow + 1));
                NaBlisko(o);                                                // indoors: no sun to cast a bottle's shadow
                Zestawow++; Trojkatow += tri; stoi++;
            }
            Zamknij(g);
            Policz(miejsce, stoi);
            return stoi;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL " + miejsce + ": " + ex.Message); return 0; }
    }

    /// <summary>One set, its middle at p (the bottles' feet), its long side along d.</summary>
    public static bool Zestaw(Transform parent, Vector3 p, Vector3 d, float wys, string miejsce)
    {
        if (!parent || wys <= 0f) return false;
        if (!Zmierz()) { Brak(miejsce); return false; }
        try
        {
            var g = Blisko(parent, miejsce);
            var o = Kopia(g, p, d, wys, miejsce + " | whisky i wino " + (Zestawow + 1));
            NaBlisko(o); Zamknij(g);
            Zestawow++; Trojkatow += tri; Policz(miejsce, 1);
            return true;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL " + miejsce + ": " + ex.Message); return false; }
    }

    /// <summary>One bottle out of his set (its part number `ktora`, as the estate's bar takes them), its foot at p, wys tall.
    /// False (and the place keeps its own) when the set does not come apart into bottles.</summary>
    public static bool Butelka(Transform parent, Vector3 p, float wys, int ktora, float yaw, string miejsce)
    {
        if (!parent || wys <= 0f) return false;
        if (!Zmierz()) { Brak(miejsce); return false; }
        if (czesci < 2)
        {
            if (zgloszone.Add(miejsce + "#1")) BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL_POJEDYNCZA: " + miejsce + " - zestaw właściciela nie dzieli się na butelki; zostaje butelka, która tam stała");
            return false;
        }
        GameObject o = null;
        try
        {
            // measured apart from every parent: the whole set, all but one bottle taken out, the one fitted to wys
            o = (GameObject)UnityEngine.Object.Instantiate(src); o.transform.position = Vector3.zero; o.transform.rotation = src.transform.localRotation;
            var cz = Czesci(o); var ta = cz[((ktora % cz.Count) + cz.Count) % cz.Count];
            foreach (var c in cz) if (c != ta) UnityEngine.Object.DestroyImmediate(c.gameObject);
            var b = BraxMiastoAssety.Granice(o);
            if (b.size.y < 1e-4f) { UnityEngine.Object.DestroyImmediate(o); return false; }
            float s = wys / b.size.y; var q = Quaternion.Euler(0f, yaw, 0f);
            var rot = o.transform.rotation; var skala = o.transform.localScale;
            o.transform.SetParent(Blisko(parent, miejsce), false);
            o.name = miejsce + " | butelka " + (Pojedynczych + 1) + Podpis;
            o.transform.localRotation = q * rot;
            o.transform.localScale = skala * s;
            o.transform.localPosition = p - q * new Vector3(b.center.x, b.min.y, b.center.z) * s;
            NaBlisko(o); Zamknij(o.transform.parent);
            int t = 0; foreach (var mf in o.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) t += mf.sharedMesh.triangles.Length / 3;
            Pojedynczych++; Trojkatow += t; Policz(miejsce, 1);
            return true;
        }
        catch (Exception ex)
        {
            var g = o && o.transform.parent && o.transform.parent.GetComponent<BraxChampionsBlisko>() ? o.transform.parent.gameObject : null;
            if (o) UnityEngine.Object.DestroyImmediate(o);
            if (g && g.GetComponentsInChildren<Renderer>(true).Length == 0) UnityEngine.Object.DestroyImmediate(g);
            BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL " + miejsce + ": " + ex.Message); return false;
        }
    }

    // the set's parts (its bottles), the widest first - BraxOsiedleAssety.Czesci of the estate, word for word
    static List<Transform> Czesci(GameObject o)
    {
        var res = new List<Transform>();
        void Zbierz(Transform t, int glebokosc)
        {
            bool maRenderer = t.GetComponent<Renderer>();
            if (t != o.transform && (maRenderer || glebokosc >= 1 && t.childCount > 0 && t.GetComponentsInChildren<Renderer>(true).Length > 0 && t.parent != o.transform && t.parent.childCount > 1))
            { res.Add(t); return; }
            for (int i = 0; i < t.childCount; i++) Zbierz(t.GetChild(i), glebokosc + 1);
        }
        Zbierz(o.transform, 0);
        return res.OrderByDescending(t => { var b = BraxRegion.Bounds(t.gameObject); return Mathf.Max(b.size.x, b.size.z); }).ToList();
    }

    /// <summary>the build's line: where his bottles stand and what they cost</summary>
    public static void Podsumuj()
    {
        Debug.Log("MISTRZOWIE_ALKOHOL_WLASCICIELA zestawy=" + Zestawow + " pojedyncze=" + Pojedynczych + " trojkaty=" + Trojkatow + " czesci_zestawu=" + czesci +
                  " grupy_z_bliska=" + Grup + " zasieg=" + BliskoZasieg + "m" +
                  " miejsca=[" + string.Join("; ", gdzie.OrderBy(k => k.Key).Select(k => k.Key + ": " + k.Value)) + "]" + (zgloszone.Count > 0 ? " BRAK=[" + string.Join("; ", zgloszone.OrderBy(x => x)) + "]" : ""));
    }
}
