#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ŚLADY NA PIASKU KAŻDEGO (właściciel 26.12, 04:05–04:08: „odbicia nóg lepsze i żeby miał każdy, nie tylko jeden Brax; piasek się sypie, a mokry ubija”).
// Mapa 32 × 32 m wokół gracza, 2048 pikseli, przyklejona do świata i zawijana, więc ślad zostaje tam, gdzie go zostawiono. Czyta ją piasek (P_Shaders_NabrzezeTeren).
public sealed class BraxSladyMapa
{
    const float Bok = 32f; const int Pix = 2048; RenderTexture mapa; Material mat; readonly Mesh siatka = new Mesh { name = "ślady", hideFlags = HideFlags.HideAndDontSave }; CommandBuffer cb; Vector2 srodek; bool jest; float nastZacier;
    readonly List<Vector3> v = new List<Vector3>(), vc = new List<Vector3>(); readonly List<Vector4> u = new List<Vector4>(), uc = new List<Vector4>(); readonly List<int> t = new List<int>(); static readonly int IdM = Shader.PropertyToID("_BraxSladyMapa"), IdP = Shader.PropertyToID("_BraxSladyPar");
    public BraxSladyMapa() { var s = Resources.Load<Shader>("Niebo/Slad"); if (s && s.isSupported) mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; siatka.MarkDynamic(); cb = new CommandBuffer { name = "BRAX ślady na piasku" }; Shader.SetGlobalVector(IdP, Vector4.zero); }
    public void Zwolnij() { Shader.SetGlobalVector(IdP, Vector4.zero); if (mapa) { mapa.Release(); Object.Destroy(mapa); } if (mat) Object.Destroy(mat); Object.Destroy(siatka); cb?.Release(); }

    /// <summary>odcisk buta; przod = kierunek stopy, mokry 0..1, strona -1 lewa, 1 prawa, 0 opona</summary>
    public void Stopa(Vector3 p, Vector3 przod, float mokry, float strona, float skala)
    {
        if (!mat || !jest) return; var f = new Vector2(przod.x, przod.z); if (f.sqrMagnitude < 1e-4f) return; f.Normalize(); var b = new Vector2(f.y, -f.x); const float hx = .22f, hy = .34f; var c = new Vector2(p.x, p.z) / Bok; c = new Vector2(c.x - Mathf.Floor(c.x), c.y - Mathf.Floor(c.y));
        for (int ox = -1; ox <= 1; ox++) for (int oy = -1; oy <= 1; oy++)
        {
            var s = c + new Vector2(ox, oy); const float zap = .5f / Bok; if (s.x < -zap || s.x > 1f + zap || s.y < -zap || s.y > 1f + zap) continue; int i = v.Count;
            for (int q = 0; q < 4; q++) { float lx = ((q & 1) * 2 - 1) * hx, ly = ((q >> 1) * 2 - 1) * hy; var w = s + (b * lx + f * ly) * (skala / Bok); v.Add(new Vector3(w.x, w.y, 0f)); u.Add(new Vector4(lx, ly, mokry, strona)); } t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
        }
    }
    void Prostokat(List<Vector3> a, List<Vector4> b, float x0, float y0, float x1, float y1, float k) { a.Add(new Vector3(x0, y0)); a.Add(new Vector3(x1, y0)); a.Add(new Vector3(x0, y1)); a.Add(new Vector3(x1, y1)); for (int i = 0; i < 4; i++) b.Add(new Vector4(k, 0f, 0f, 0f)); }
    // pas świata od a do b (metry, jedna oś) na mapę z zawijaniem
    void Pas(float a, float b, bool os) { if (b - a >= Bok) { Prostokat(vc, uc, 0f, 0f, 1f, 1f, 0f); return; } float s = a / Bok, d = (b - a) / Bok; s -= Mathf.Floor(s); float k = s + d; void R(float p, float q) { if (os) Prostokat(vc, uc, p, 0f, q, 1f, 0f); else Prostokat(vc, uc, 0f, p, 1f, q, 0f); } if (k <= 1f) R(s, k); else { R(s, 1f); R(0f, k - 1f); } }

    /// <summary>raz na klatkę: okno idzie za graczem, ślady powoli się zacierają (wiatr szybciej)</summary>
    public void Klatka(Vector3 gracz, bool plaza, float wiatr)
    {
        if (!mat) return; if (!plaza) { v.Clear(); u.Clear(); t.Clear(); if (!jest) return; }
        if (!mapa) { mapa = new RenderTexture(Pix, Pix, 0, RenderTextureFormat.RGHalf, RenderTextureReadWrite.Linear) { name = "BRAX ślady", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, useMipMap = true, autoGenerateMips = false, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave }; mapa.Create(); jest = false; }
        bool zmiana = v.Count > 0; cb.Clear(); cb.SetRenderTarget(mapa, 0); var g = new Vector2(gracz.x, gracz.z); vc.Clear(); uc.Clear();
        if (!jest) { cb.ClearRenderTarget(false, true, Color.clear); srodek = g; jest = true; zmiana = true; }
        else if (Mathf.Abs(g.x - srodek.x) > .5f || Mathf.Abs(g.y - srodek.y) > .5f) { float h = Bok * .5f; if (g.x > srodek.x) Pas(srodek.x + h, g.x + h, true); else if (g.x < srodek.x) Pas(g.x - h, srodek.x - h, true); if (g.y > srodek.y) Pas(srodek.y + h, g.y + h, false); else if (g.y < srodek.y) Pas(g.y - h, srodek.y - h, false); srodek = g; }
        int czysc = vc.Count; if (Time.time > nastZacier) { nastZacier = Time.time + 2f; Prostokat(vc, uc, 0f, 0f, 1f, 1f, Mathf.Exp(-2f / Mathf.Lerp(BraxWyspaGra.NaWyspie ? 600f : 150f, 14f, Mathf.Clamp01(wiatr * wiatr)))); }
        if (vc.Count == 0 && !zmiana) { Shader.SetGlobalVector(IdP, new Vector4(srodek.x, srodek.y, 1f / Bok, 1f)); return; }
        int stopy = v.Count, nt = t.Count; v.AddRange(vc); u.AddRange(uc); int cz0 = t.Count; for (int i = 0; i < vc.Count; i += 4) { int k = stopy + i; if (i == czysc) cz0 = t.Count; t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k + 2); t.Add(k + 1); t.Add(k + 3); } if (czysc >= vc.Count) cz0 = t.Count;
        siatka.Clear(false); siatka.SetVertices(v); siatka.SetUVs(0, u); siatka.subMeshCount = 3; siatka.SetTriangles(t.GetRange(nt, cz0 - nt), 0, false); siatka.SetTriangles(t.GetRange(cz0, t.Count - cz0), 1, false); siatka.SetTriangles(t.GetRange(0, nt), 2, false);
        if (cz0 > nt) cb.DrawMesh(siatka, Matrix4x4.identity, mat, 0, 2); if (t.Count > cz0) cb.DrawMesh(siatka, Matrix4x4.identity, mat, 1, 1); if (nt > 0) cb.DrawMesh(siatka, Matrix4x4.identity, mat, 2, 0); cb.GenerateMips(mapa); Graphics.ExecuteCommandBuffer(cb); v.Clear(); u.Clear(); t.Clear();
        Shader.SetGlobalTexture(IdM, mapa); Shader.SetGlobalVector(IdP, new Vector4(srodek.x, srodek.y, 1f / Bok, 1f));
    }
}
#endif
