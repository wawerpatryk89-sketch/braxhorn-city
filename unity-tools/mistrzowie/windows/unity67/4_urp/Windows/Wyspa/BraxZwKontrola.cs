#if BRAX_WINDOWS
using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.Rendering.Universal;

// KONTROLA RUCHU ZWIERZĄT (właściciel 28.12.2026: „jak bokiem leci w powietrzu”, „patrz, co się dzieje ze zwierzętami”). Każda sztuka mierzona w każdej klatce: czy nie wisi nad ziemią, nie sunie bokiem ani tyłem,
// nie kręci się jak bąk, nie jedzie na leżąco i nie przeskakuje w miejscu. Do tego osobna kamera robi z jednego zwierzęcia arkusz kolejnych klatek, bez ruszania gracza.
public sealed class BraxZwKontrola : MonoBehaviour
{
    public static string Stan = "nie było kontroli"; public string katalog = ""; public float ile = 60f; public string film = "", bylFilm = "";
    sealed class Z { public Zwierze z; public Vector3 p; public float y, zie; public int kl, wisi, bok, bak, lezy, hop, wzl; public float najW, najB, najK, najH; public string przy = ""; }
    static readonly HashSet<string> Lata = new HashSet<string> { "Ara", "Bielik", "Puchacz", "Rekin", "ZolwMorski", "Malpa", "WazBoa", "WazKoralowy", "PytonZielony", "Krab" };
    IEnumerator Start() { if (film.StartsWith("skok")) { yield return Skoki(); Destroy(gameObject); yield break; } if (film != "") { yield return Film(); Destroy(gameObject); yield break; } yield return Mierz(); Destroy(gameObject); }
    IEnumerator Mierz()
    {
        var l = new Dictionary<Zwierze, Z>(); float t0 = Time.time; Stan = "mierzę"; while (Time.time - t0 < ile)
        {
            float dt = Time.deltaTime; if (dt > .0001f && dt < .12f) foreach (var z in Zwierze.Wszystkie)
            {
                if (!z || !z.isActiveAndEnabled || Lata.Contains(z.Gatunek_) || z.NaAucie) continue; var tr = z.transform; if (!l.TryGetValue(z, out var q)) { l[z] = new Z { z = z, p = tr.position, y = tr.eulerAngles.y }; continue; } float s = Mathf.Max(.2f, z.Skala); q.kl++; var d = tr.position - q.p; float dy = d.y; d.y = 0f; float v = d.magnitude / dt, kat = Mathf.Abs(Mathf.DeltaAngle(q.y, tr.eulerAngles.y)) / dt; string st = z.Stan;
                bool ladowanie = z.Skacze_ || z.WPowietrzu; if ((q.kl & 3) == 0) q.zie = tr.position.y - z.GruntY(tr.position); float w = q.zie; void Zle(string co) { if (q.przy.Length < 220) q.przy += " " + co + "[" + st + (z.mozg != null ? "/" + z.mozg.co : "") + "]"; }
                if (!ladowanie && z.mozg_Zyje && w > .28f * s) { if (q.wisi++ == 0) Zle("wisi " + w.ToString("F2")); q.najW = Mathf.Max(q.najW, w); }
                if (v > .7f * s) { float b = Vector3.Angle(tr.forward, d); if (b > 38f) { if (q.bok++ == 0) Zle("bokiem " + b.ToString("F0") + "° " + v.ToString("F1") + " m/s" + (ladowanie ? " w skoku" : "")); q.najB = Mathf.Max(q.najB, b); } if (st == "Spi" || st == "Stoi" && !ladowanie && v > 1.2f * s) { if (q.lezy++ == 0) Zle("sunie na " + st + " " + v.ToString("F1")); } }
                if (kat > 390f) { if (q.bak++ == 0) Zle("bąk " + kat.ToString("F0")); q.najK = Mathf.Max(q.najK, kat); } if (v > 24f * s) { if (q.hop++ == 0) Zle("przeskok " + d.magnitude.ToString("F1")); q.najH = Mathf.Max(q.najH, d.magnitude); } q.p = tr.position; q.y = tr.eulerAngles.y;
            }
            yield return null;
        }
        var op = new List<string>(); foreach (var g in l.Values.Where(x => x.z).GroupBy(x => x.z.Gatunek_).OrderBy(x => x.Key))
        {
            float P(System.Func<Z, int> f) => 100f * g.Sum(f) / Mathf.Max(1, g.Sum(x => x.kl)); op.Add(g.Key + " " + g.Count() + " szt.: wisi " + P(x => x.wisi).ToString("F2") + "% (do " + g.Max(x => x.najW).ToString("F2") + "), bokiem " + P(x => x.bok).ToString("F2") + "% (do " + g.Max(x => x.najB).ToString("F0") + "°), sunie " + P(x => x.lezy).ToString("F2") + "%, bąk " + P(x => x.bak).ToString("F2") + "%, przeskoki " + g.Sum(x => x.hop)); foreach (var x in g.Where(x => x.przy != "").OrderByDescending(x => x.wisi + x.bok + x.lezy + x.bak * 5 + x.hop * 50).Take(3)) op.Add("   " + x.z.name + x.przy);
        }
        File.WriteAllLines(Path.Combine(katalog, "zwierzeta_kontrola.txt"), op); Stan = "gotowe: " + l.Count + " zwierząt, " + ile + " s"; Debug.Log("BRAX_ZW " + Stan);
    }
    // PRÓBA SKOKÓW BRAXA: rozbieg na wolnej drodze i na trzy głazy różnej wysokości; kamera z boku, 12 klatek na skok
    IEnumerator Skoki()
    {
        var g = BraxChampionsGry.Gracz; var sp = BraxRoslinyMM.Jest ? BraxRoslinyMM.Jest.spis : null; if (!g || !sp) { Stan = "nie ma gracza"; yield break; } float K = 1.2944444f; var cele = new List<(Vector3 p, float w)>(); foreach (var r in sp.rodzaje) if (r.detal < 0 && (r.nazwa.StartsWith("s_skala") || r.nazwa.StartsWith("kloda"))) for (int i = r.pierwszy; i < r.pierwszy + r.ile && i * 2 < sp.sztuki.Length; i++) { var a = sp.sztuki[i * 2]; var q = new Vector3(a.x, a.y, a.z); if (Physics.Raycast(q + Vector3.up * 5f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore) && !(h.collider is TerrainCollider)) { float w = (h.point.y - q.y) / K; if (w > .3f && w < 1.5f) cele.Add((q, w)); } }
        var wyb = new List<(Vector3 p, float w)> { (new Vector3(1193f, 0f, -6670f), 0f) }; foreach (float ch in new[] { .45f, .8f, 1.2f }) { var k = cele.Where(x => Mathf.Abs(x.w - ch) < .22f).OrderBy(x => (x.p - g.transform.position).sqrMagnitude).Take(12).ToList(); if (k.Count > 0) wyb.Add(k[0]); } var op = new List<string> { "głazów z kolizją " + cele.Count };
        const int W = 640, H = 400, Kol = 4, Rz = 3; var go = new GameObject("kamera kontroli"); var cam = go.AddComponent<Camera>(); if (Camera.main) cam.CopyFrom(Camera.main); cam.enabled = false; cam.fieldOfView = 42f; cam.nearClipPlane = .1f; cam.depth = -50; var ud = go.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = false; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; int nr = 0; var fy = typeof(BraxGymPlayer).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var c in wyb)
        {
            // kierunek, z którego jest najrówniej i nic nie stoi na drodze
            float naj = 1e9f, ka = 0f; for (int a = 0; a < 24; a++) { var k = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward; float kara = 0f; for (int b = -8; b <= 8; b++) { var q = c.p + k * (b * .9f); if (Physics.Raycast(new Vector3(q.x, c.p.y + 9f, q.z), Vector3.down, out var h, 30f, ~0, QueryTriggerInteraction.Ignore)) { if (Mathf.Abs(b) > 2 && !(h.collider is TerrainCollider)) kara += 5f; if (Mathf.Abs(b) > 2 && c.w > 0f) kara += Mathf.Abs(h.point.y - c.p.y); } } if (kara < naj) { naj = kara; ka = a * 15f; } }
            var f = Quaternion.Euler(0f, ka, 0f) * Vector3.forward; var st = c.p - f * 7f; if (Physics.Raycast(st + Vector3.up * 12f, Vector3.down, out var hs, 40f, ~(1 << 8), QueryTriggerInteraction.Ignore)) st = hs.point; g.TravelTo(st + Vector3.up * .15f, ka); yield return null; fy?.SetValue(g, ka + 180f); yield return new WaitForSeconds(1.6f); var arr = new Texture2D(W * Kol, H * Rz, TextureFormat.RGB24, false); int kl = 0; bool sk = false; float t0 = Time.time, tS = 0f; var bok = Vector3.Cross(Vector3.up, f);
            while (Time.time - t0 < 5f && kl < Kol * Rz)
            {
                BraxGymPlayer.Proba = new Vector2(0f, 1f); BraxGymPlayer.ProbaDo = Time.time + .2f; fy?.SetValue(g, ka + 180f); var d = c.p - g.transform.position; d.y = 0f; float o = Vector3.Dot(d, f); if (!sk && o < 2.9f) { sk = true; tS = Time.time; g.Command("jump"); op.Add(nr + ": wysokość " + c.w.ToString("F2") + " m, " + BraxSkokMM.Opis); }
                if (sk && Time.time - tS >= kl * .075f) { var s = g.transform.position + Vector3.up * 1.2f; go.transform.position = s + bok * 5.2f + Vector3.up * .5f; go.transform.rotation = Quaternion.LookRotation(s - go.transform.position); cam.enabled = true; yield return new WaitForEndOfFrame(); cam.enabled = false; var by = RenderTexture.active; RenderTexture.active = rt; arr.ReadPixels(new Rect(0, 0, W, H), kl % Kol * W, (Rz - 1 - kl / Kol) * H, false); RenderTexture.active = by; kl++; } yield return null;
            }
            BraxGymPlayer.Proba = Vector2.zero; arr.Apply(false); File.WriteAllBytes(Path.Combine(katalog, "skok_" + nr + ".jpg"), arr.EncodeToJPG(86)); Destroy(arr); nr++; yield return new WaitForSeconds(.5f);
        }
        cam.targetTexture = null; rt.Release(); Destroy(rt); Destroy(go); File.WriteAllLines(Path.Combine(katalog, "skoki.txt"), op); Stan = "skoki gotowe: " + string.Join(" | ", op);
    }
    // 12 klatek jednego zwierzęcia, kamera z boku na wysokości grzbietu
    IEnumerator Film()
    {
        var c = film.Split(':'); string gat = c[0]; float co = c.Length > 1 ? float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture) : .3f; string chce = c.Length > 2 ? c[2] : ""; Zwierze z = null; float t0 = Time.time; Stan = "szukam " + gat;
        while (!z && Time.time - t0 < 40f) { var k = Zwierze.Wszystkie.Where(x => x && x.isActiveAndEnabled && x.Gatunek_ == gat); z = (chce == "" ? k.OrderByDescending(x => x.Skacze_ ? 3 : x.Stan == "Biegnie" ? 2 : x.Stan == "Chodzi" ? 1 : 0) : k.Where(x => chce == "Skok" ? x.Skacze_ : x.Stan == chce)).FirstOrDefault(); if (!z) yield return null; } if (!z) { Stan = "nie znalazłem: " + film; yield break; }
        const int W = 640, H = 400, Kol = 4, Rz = 3; var go = new GameObject("kamera kontroli"); var cam = go.AddComponent<Camera>(); cam.enabled = false; if (Camera.main) cam.CopyFrom(Camera.main); cam.enabled = false; cam.fieldOfView = 38f; cam.nearClipPlane = .1f; cam.depth = -50; var ud = go.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = false; ud.renderShadows = true; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; var a = new Texture2D(W * Kol, H * Rz, TextureFormat.RGB24, false); var op = z.name + " ";
        var b = new Bounds(z.transform.position, Vector3.one * .2f); foreach (var r in z.GetComponentsInChildren<SkinnedMeshRenderer>()) b.Encapsulate(r.bounds); float wl = Mathf.Max(b.extents.magnitude, .5f); var bok = z.transform.right;
        for (int i = 0; i < Kol * Rz && z; i++)
        {
            var s = z.transform.position + Vector3.up * wl * .45f; var od = s + bok * (wl * 3.1f) + Vector3.up * wl * .35f; float gr = z.GruntY(od) + .5f; if (od.y < gr) od.y = gr; go.transform.position = od; go.transform.rotation = Quaternion.LookRotation(s - od); cam.enabled = true; yield return new WaitForEndOfFrame(); cam.enabled = false;
            var by = RenderTexture.active; RenderTexture.active = rt; a.ReadPixels(new Rect(0, 0, W, H), i % Kol * W, (Rz - 1 - i / Kol) * H, false); RenderTexture.active = by; op += "| " + i + " " + z.Stan + (z.Skacze_ ? " skok" : "") + (z.mozg != null ? " " + z.mozg.co : "") + " "; yield return new WaitForSeconds(co);
        }
        a.Apply(false); File.WriteAllBytes(Path.Combine(katalog, "zw_" + gat + (chce == "" ? "" : "_" + chce) + ".jpg"), a.EncodeToJPG(86)); Destroy(a); cam.targetTexture = null; rt.Release(); Destroy(rt); Destroy(go); Stan = "film gotowy: " + op; Debug.Log("BRAX_ZW " + Stan);
    }
}
#endif
