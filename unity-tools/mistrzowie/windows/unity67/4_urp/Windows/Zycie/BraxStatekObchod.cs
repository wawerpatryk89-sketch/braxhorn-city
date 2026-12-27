#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>OBCHÓD STATKU (właściciel, 27.12.2026, 22:39: „sprawdzasz w ogóle, co stawiasz?”): Brax wchodzi po kolei do każdego rodzaju sali, idzie kawałek w dwie strony, a gra zapisuje zdjęcia i to, czy nie spadł, nie wyszedł za kadłub i czy nie widać morza.</summary>
public sealed class BraxStatekObchod : MonoBehaviour
{
    public string statek = "Statek", katalog = "", tylko = ""; const int W = 400, H = 225, Kol = 5, Rz = 6; public static string Stan = "nie było obchodu"; static readonly FieldInfo Yaw = typeof(BraxGymPlayer).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

    public static bool Podloga(Vector3 o0, float dalej, out Vector3 p)
    {
        const float K = 1.2944444f; for (float r = 0f; r < dalej; r += .5f) for (int k = 0; k < (r == 0f ? 1 : 12); k++)
        {
            float u = k * Mathf.PI / 6f; var o = o0 + new Vector3(Mathf.Cos(u) * r, 0f, Mathf.Sin(u) * r); if (!Physics.Raycast(o + Vector3.up * 1.5f * K, Vector3.down, out var h, 2.4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore) || h.normal.y < .92f) continue;
            if (Physics.CheckCapsule(h.point + Vector3.up * .55f * K, h.point + Vector3.up * 1.6f * K, .42f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue; p = h.point; return true;
        }
        p = default; return false;
    }

    IEnumerator Start()
    {
        var kor = GameObject.Find(statek); var g = BraxChampionsGry.Gracz; if (!kor || !g) { Stan = "nie ma statku albo gracza"; Destroy(gameObject); yield break; } var op = new List<string>(); var mo = kor.GetComponent<BraxStatekMost>();
        var sale = kor.GetComponentsInChildren<LODGroup>(true).Where(l => !l.name.StartsWith("Zewnatrz") && !l.name.StartsWith("Progi")).GroupBy(l => l.name.Split(new[] { "__" }, System.StringSplitOptions.None)[0]).Select(q => q.First()).Where(l => tylko == "" || tylko.Split(',').Any(q => l.name.StartsWith(q))).ToList(); int nr = 0, ark = 0, zle = 0; Texture2D a = null;
        void Zapisz() { if (!a) return; a.Apply(false); File.WriteAllBytes(Path.Combine(katalog, "obchod_" + statek + "_" + ark++ + ".jpg"), a.EncodeToJPG(84)); Destroy(a); a = null; }
        foreach (var l in sale)
        {
            for (var q = l.transform; q; q = q.parent) { q.gameObject.SetActive(true); if (q.parent == kor.transform) mo?.Trzymaj(q.gameObject); } Physics.SyncTransforms(); var rs = l.GetLODs()[0].renderers.Where(r => r).ToList(); if (rs.Count == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); string n = l.name.Split(new[] { "__" }, System.StringSplitOptions.None)[0]; Stan = statek + " " + nr + "/" + sale.Count + " " + n;
            string uw = ""; if (!Podloga(new Vector3(b.center.x, l.transform.position.y + .05f, b.center.z), Mathf.Min(9f, b.extents.magnitude), out var p) && !Podloga(new Vector3(b.center.x, b.min.y + .3f, b.center.z), 9f, out p)) { op.Add(nr + " " + n + " BRAK WOLNEJ PODŁOGI"); zle++; }
            else
            {
                float yw = (nr * 77f) % 360f; g.TravelTo(p + Vector3.up * .08f, yw); yield return new WaitForSeconds(.7f); var p0 = g.transform.position; float dr = 0f; for (int k = 0; k < 2; k++) { var od = g.transform.position; BraxGymPlayer.Proba = new Vector2(0f, 1f); BraxGymPlayer.ProbaDo = Time.time + .55f; yield return new WaitForSeconds(.65f); dr = Mathf.Max(dr, (g.transform.position - od).magnitude); if (k == 0) { Yaw?.SetValue(g, yw + 140f); yield return null; } }
                yield return new WaitForSeconds(.35f); var p1 = g.transform.position; if (p1.y < p0.y - .9f) uw += " SPADŁ " + (p0.y - p1.y).ToString("F1"); if (Mathf.Abs(p0.y - p.y) > .5f) uw += " LĄDOWANIE " + (p0.y - p.y).ToString("F1"); if (dr < .25f) uw += " NIE MOŻE RUSZYĆ"; if (BraxWyspaPodWoda.Pod) uw += " POD WODĄ"; if (uw != "") zle++; op.Add(nr + " " + n + " " + p1.ToString("F1") + uw);
            }
            yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var m = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32); var m2 = RenderTexture.GetTemporary(W * 2, H * 2, 0, RenderTextureFormat.ARGB32); Graphics.Blit(t, m2); Graphics.Blit(m2, m); int i = nr % (Kol * Rz); if (i == 0) { Zapisz(); a = new Texture2D(W * Kol, H * Rz, TextureFormat.RGB24, false); }
            var by = RenderTexture.active; RenderTexture.active = m; a.ReadPixels(new Rect(0, 0, W, H), i % Kol * W, (Rz - 1 - i / Kol) * H, false); RenderTexture.active = by; RenderTexture.ReleaseTemporary(m); RenderTexture.ReleaseTemporary(m2); Destroy(t); nr++;
        }
        Zapisz(); File.WriteAllLines(Path.Combine(katalog, "obchod_" + statek + ".txt"), op); Stan = "obchód " + statek + " gotowy: rodzajów sal " + nr + ", z uwagami " + zle; Destroy(gameObject);
    }
}
#endif
