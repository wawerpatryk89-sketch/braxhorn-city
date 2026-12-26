#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// PIORUNY (właściciel 26.12, 03:23, film z burzą): prawdziwa rozgałęziona błyskawica od chmur do ziemi, chmury świecą tam, gdzie uderzyła, a grzmot przychodzi po czasie zależnym od odległości.
public sealed class BraxPiorunMM
{
    readonly Mesh siatka = new Mesh { name = "piorun", hideFlags = HideFlags.HideAndDontSave }; readonly Material mat; readonly System.Random los = new System.Random();
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector4> u = new List<Vector4>(); readonly List<int> t = new List<int>();
    /// <summary>kierunek uderzenia na mapie (x, z) i odległość w metrach</summary>
    public Vector2 Strona { get; private set; } public float Odleglosc { get; private set; } public bool Widoczny { get; private set; }
    public BraxPiorunMM() { siatka.MarkDynamic(); var s = Resources.Load<Shader>("Niebo/Piorun"); if (s && s.isSupported) mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; else Debug.LogWarning("BRAX_POGODA brak shadera pioruna"); }
    float L() => (float)los.NextDouble(); float S() => L() * 2f - 1f;

    /// <summary>nowe uderzenie; zwraca siłę 0..1 (bliżej = mocniej)</summary>
    public float Uderz(Camera k, bool naWprost)
    {
        var o = k ? k.transform.position : Vector3.zero; float bazowy = k ? k.transform.eulerAngles.y : 0f, kat = naWprost ? bazowy + S() * 12f : L() < .75f ? bazowy + S() * 40f : L() * 360f; Odleglosc = Mathf.Lerp(500f, 1700f, Mathf.Pow(L(), .8f)); kat *= Mathf.Deg2Rad;
        Strona = new Vector2(Mathf.Sin(kat), Mathf.Cos(kat)); Widoczny = mat && (naWprost || L() < .82f); v.Clear(); n.Clear(); u.Clear(); t.Clear();
        if (Widoczny)
        {
            var dol = new Vector3(o.x + Strona.x * Odleglosc, 0f, o.z + Strona.y * Odleglosc); float wys = Mathf.Lerp(430f, 620f, L()); var bok = new Vector3(Strona.y, 0f, -Strona.x); var gora = dol + Vector3.up * wys + bok * (S() * wys * .35f);
            Galaz(gora, dol, 1f, wys * .16f, 0); siatka.Clear(false); siatka.indexFormat = IndexFormat.UInt32; siatka.SetVertices(v); siatka.SetNormals(n); siatka.SetUVs(0, u); siatka.SetTriangles(t, 0, false); siatka.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f);
        }
        return Mathf.Lerp(1f, .45f, (Odleglosc - 500f) / 1200f);
    }
    // łamana przez dzielenie odcinka na pół i przesuwanie środka; z załamań odchodzą cieńsze gałęzie w dół
    void Galaz(Vector3 a, Vector3 b, float moc, float rozrzut, int poziom)
    {
        var p = new List<Vector3> { a, b }; var bok = new Vector3(Strona.y, 0f, -Strona.x); int podz = poziom == 0 ? 6 : poziom == 1 ? 5 : 4;
        for (int q = 0; q < podz; q++) { var r = new List<Vector3>(p.Count * 2); for (int i = 0; i < p.Count - 1; i++) { r.Add(p[i]); r.Add((p[i] + p[i + 1]) * .5f + bok * (S() * rozrzut) + Vector3.up * (S() * rozrzut * .35f)); } r.Add(p[p.Count - 1]); p = r; rozrzut *= .54f; }
        for (int i = 0; i < p.Count - 1; i++) { float kon = poziom == 0 ? 1f : 1f - i / (float)p.Count * .85f; Odcinek(p[i], p[i + 1], moc * kon, 0f); if (poziom < 2 && i % 2 == 0) Odcinek(p[i], p[Mathf.Min(i + 2, p.Count - 1)], moc * kon, 1f); }
        if (poziom >= 2) return; int ile = poziom == 0 ? 6 + los.Next(5) : los.Next(3); float dl = Vector3.Distance(a, b);
        for (int g = 0; g < ile; g++) { int i = (int)(p.Count * (.08f + .72f * L())); var s = p[Mathf.Min(i, p.Count - 2)]; float dg = dl * Mathf.Lerp(.12f, .42f, L()) * (poziom == 0 ? 1f : .8f); var kon = s + (bok * (S() < 0f ? -1f : 1f) * Mathf.Lerp(.45f, 1.1f, L()) + Vector3.down * Mathf.Lerp(.35f, 1f, L())).normalized * dg; if (kon.y > 5f) Galaz(s, kon, moc * Mathf.Lerp(.22f, .5f, L()), dg * .16f, poziom + 1); }
    }
    void Odcinek(Vector3 a, Vector3 b, float moc, float rodzaj)
    {
        var k = (b - a).normalized; int i = v.Count; for (int q = 0; q < 4; q++) { v.Add(q < 2 ? a : b); n.Add(k); u.Add(new Vector4((q & 1) * 2 - 1, moc, rodzaj, 0f)); } t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
    }
    public void Rysuj(Camera k, float sila) { if (!Widoczny || sila < .02f || v.Count == 0) return; mat.SetFloat("_Sila", sila); Graphics.DrawMesh(siatka, Matrix4x4.identity, mat, 0, k, 0, null, ShadowCastingMode.Off, false); }
    public void Zwolnij() { Object.Destroy(siatka); if (mat) Object.Destroy(mat); }
}
#endif
