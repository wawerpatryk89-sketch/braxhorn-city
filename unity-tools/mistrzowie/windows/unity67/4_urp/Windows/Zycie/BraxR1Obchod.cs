#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>OBCHÓD BARTODZIEJÓW I STAREGO RYNKU: Brax staje przed każdym miejscem z listy (albo w środku), idzie w jego stronę, a gra zapisuje zdjęcie i to, czy nie spadł i nie przeszedł przez ścianę. Najpierw sprawdza Claude, dopiero potem właściciel.</summary>
public sealed class BraxR1Obchod : MonoBehaviour
{
    public string katalog = "", lista = ""; const int W = 400, H = 225, Kol = 5, Rz = 6; const float K = 1.2944f; public static string Stan = "nie było obchodu";
    static readonly FieldInfo Yaw = typeof(BraxGymPlayer).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

    IEnumerator Start()
    {
        var kor = GameObject.Find("R1"); var g = BraxChampionsGry.Gracz; if (!kor || !g) { Stan = "nie ma dzielnic albo gracza"; Destroy(gameObject); yield break; } var op = new List<string>(); Texture2D a = null; int nr = 0, ark = 0, zle = 0; var tr = kor.GetComponentsInChildren<Transform>(true);
        void Zapisz() { if (!a) return; a.Apply(false); File.WriteAllBytes(Path.Combine(katalog, "obchod_R1_" + ark++ + ".jpg"), a.EncodeToJPG(84)); Destroy(a); a = null; }
        foreach (var w0 in lista.Split(','))
        {
            bool wSrodku = w0.StartsWith("+"); string n = w0.TrimStart('+'); var t = tr.FirstOrDefault(q => q && q.name == n) ?? tr.FirstOrDefault(q => q && q.name.Contains(n)); if (!t) { op.Add(nr + " " + n + " NIE MA W SCENIE"); zle++; continue; } Stan = nr + " " + n;
            var rs = t.GetComponentsInChildren<Renderer>(true); var b = new Bounds(t.position, Vector3.one * .5f); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); } Vector3 p = default; bool jest = false; string uw = "";
            if (wSrodku) jest = BraxStatekObchod.Podloga(new Vector3(b.center.x, rs.Length == 0 ? t.position.y : b.min.y + .3f, b.center.z), 9f, out p);
            else for (float od = 3f; od < 16f && !jest; od += 2f) for (int k = 0; k < 16 && !jest; k++) { var ki = Quaternion.Euler(0f, k * 22.5f + nr * 37f, 0f) * Vector3.forward; var s = b.ClosestPoint(b.center + ki * 500f); s = b.center + ki * (Mathf.Min((s - b.center).magnitude, b.extents.magnitude) + od * K); if (!Physics.Raycast(new Vector3(s.x, b.min.y + 30f, s.z), Vector3.down, out var h, 34f, ~(1 << 8), QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - b.min.y) > 2.2f || h.normal.y < .93f || Physics.CheckCapsule(h.point + Vector3.up * .8f, h.point + Vector3.up * 2.4f, .6f, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue; p = h.point; jest = true; }
            if (!jest) { op.Add(nr + " " + n + " BRAK WOLNEGO MIEJSCA"); zle++; continue; }
            var v = b.center - p; v.y = 0f; float yw = v.sqrMagnitude < .05f ? nr * 77f : Quaternion.LookRotation(v).eulerAngles.y; g.TravelTo(p + Vector3.up * .1f, yw); yield return null; Yaw?.SetValue(g, yw + 180f); yield return new WaitForSeconds(1.1f); var p0 = g.transform.position; BraxGymPlayer.Proba = new Vector2(0f, 1f); BraxGymPlayer.ProbaDo = Time.time + 1.1f; yield return new WaitForSeconds(1.5f); var p1 = g.transform.position; if (p1.y < p0.y - 1.4f) uw += " SPADŁ " + (p0.y - p1.y).ToString("F1"); if (Mathf.Abs(p0.y - p.y) > .6f) uw += " LĄDOWANIE " + (p0.y - p.y).ToString("F1"); if ((p1 - p0).magnitude < .25f) uw += " NIE MOŻE RUSZYĆ"; if (uw != "") zle++; op.Add(nr + " " + n + " " + p1.ToString("F1") + " krok " + (p1 - p0).magnitude.ToString("F1") + uw);
            yield return new WaitForEndOfFrame(); var o = ScreenCapture.CaptureScreenshotAsTexture(); var m = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var m2 = RenderTexture.GetTemporary(W * 2, H * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(o, m2); Graphics.Blit(m2, m); int i = nr % (Kol * Rz); if (i == 0) { Zapisz(); a = new Texture2D(W * Kol, H * Rz, TextureFormat.RGB24, false); }
            var by = RenderTexture.active; RenderTexture.active = m; a.ReadPixels(new Rect(0, 0, W, H), i % Kol * W, (Rz - 1 - i / Kol) * H, false); RenderTexture.active = by; RenderTexture.ReleaseTemporary(m); RenderTexture.ReleaseTemporary(m2); Destroy(o); nr++;
        }
        Zapisz(); File.WriteAllLines(Path.Combine(katalog, "obchod_R1.txt"), op); Stan = "obchód dzielnic gotowy: miejsc " + nr + ", z uwagami " + zle; Destroy(gameObject);
    }
}
#endif
