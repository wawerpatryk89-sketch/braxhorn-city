#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>OBCHÓD WYSPY: Brax staje w każdym miejscu z pliku pilot/obchod_wyspa.txt, patrzy we wskazaną stronę, robi krok; gra zapisuje zdjęcie, liczbę klatek i to, czy nie spadł. Linia z „&gt;” to ścieżka: idzie nią sam od początku do końca. Najpierw sprawdza Claude, dopiero potem właściciel.</summary>
public sealed class BraxWyspaObchod : MonoBehaviour
{
    public string katalog = ""; const int W = 640, H = 360, Kol = 4, Rz = 4; static float K = 1.2944444f; public string plik = "trasa_wyspa.txt", nazwa = "Wyspa"; public static string Stan = "nie było obchodu"; static Vector3 Poz = new Vector3(700f, -2.59f, -6500f);
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; static readonly FieldInfo Yaw = typeof(BraxGymPlayer).GetField("yaw", F), Pit = typeof(BraxGymPlayer).GetField("pitch", F);
    static float L(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture); static Vector3 M(string x, string y, string z) => Poz + new Vector3(L(x), L(y), L(z)) * K;
    static void Kamera(BraxGymPlayer g, Vector3 cel) { var d = cel - (g.transform.position + Vector3.up * 1.7f * K); float y = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).sqrMagnitude < .01f ? Vector3.forward : new Vector3(d.x, 0f, d.z)).eulerAngles.y, p = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; Yaw?.SetValue(g, y + 180f); Pit?.SetValue(g, Mathf.Clamp(p, -35f, 50f)); }
    IEnumerator Start()
    {
        var g = BraxChampionsGry.Gracz; string pl = Path.Combine(katalog, plik); K = nazwa == "R1" ? 1.2944f : 1.2944444f; Poz = nazwa == "R1" ? new Vector3(0f, 0f, 6000f) : new Vector3(700f, -2.59f, -6500f); if (!g || !File.Exists(pl)) { Stan = "nie ma gracza albo listy"; Destroy(gameObject); yield break; } var op = new List<string>(); Texture2D a = null; int nr = 0, ark = 0, zle = 0;
        void Zapisz() { if (!a) return; a.Apply(false); File.WriteAllBytes(Path.Combine(katalog, "obchod_" + nazwa + "_" + ark++ + ".jpg"), a.EncodeToJPG(86)); Destroy(a); a = null; }
        foreach (var l in File.ReadAllLines(pl).Select(x => x.Trim()).Where(x => x.Length > 3 && x[0] != '#'))
        {
            string uw = "", n; if (l[0] == '>')
            {
                var q = l.Substring(1).Split(';'); n = q[0]; var pu = q.Skip(1).Select(x => x.Split(',')).Where(x => x.Length == 3).Select(x => M(x[0], x[1], x[2])).ToList(); Stan = "ścieżka " + n; g.TravelTo(pu[0] + Vector3.up * .15f, 0f); yield return new WaitForSeconds(1.2f); int i = 1; float stoi = 0f, naj = 0f, dr = 0f; var os = g.transform.position; float t0 = Time.time; while (i < pu.Count && Time.time - t0 < 150f)
                {
                    var p = g.transform.position; var d = pu[i] - p; float dy = p.y - pu[i].y; d.y = 0f; if (d.magnitude < Mathf.Clamp((pu[i] - pu[i - 1]).magnitude * .8f, .42f * K, 1.1f * K)) { naj = Mathf.Max(naj, Mathf.Abs(dy)); if (Mathf.Abs(dy) > 1.3f * K) uw += " pkt" + i + " " + (dy / K).ToString("F1") + " m"; i++; stoi = 0f; continue; } Yaw?.SetValue(g, Quaternion.LookRotation(d).eulerAngles.y + 180f); g.LookDelta(0f, 0f);      /* bez tego gałka trzyma kierunek z chwili wciśnięcia i Brax szedł prosto zamiast ścieżką */ BraxGymPlayer.Proba = new Vector2(0f, .86f); BraxGymPlayer.ProbaDo = Time.time + .2f; yield return null; float kr = (g.transform.position - p).magnitude; dr += kr; stoi = kr < Time.deltaTime * .6f ? stoi + Time.deltaTime : 0f; if (stoi > 2.5f) { uw += " UTKNĄŁ przy punkcie " + i + " " + ((g.transform.position - Poz) / K).ToString("F1"); break; }
                }
                BraxGymPlayer.Proba = Vector2.zero; if (i < pu.Count && !uw.Contains("UTKN")) uw += " NIE DOSZEDŁ, punkt " + i + " z " + pu.Count; if (uw != "") zle++; op.Add("> " + n + ": " + (dr / K).ToString("F0") + " m, najdalej od linii w pionie " + (naj / K).ToString("F1") + " m" + uw); File.WriteAllLines(Path.Combine(katalog, "obchod_" + nazwa + ".txt"), op); continue;
            }
            var c = l.Split(';'); n = c[0]; Stan = nr + " " + n; var m0 = M(c[1], c[2], c[3]); var cel = M(c[4], c[5], c[6]); string fl = c.Length > 7 ? c[7].Trim() : ""; bool woda = fl.Contains('w'), stoj = fl.Contains('s'); if (!woda && !fl.Contains('d')) { if (Physics.Raycast(m0 + Vector3.up * 1.6f * K, Vector3.down, out var h, 9f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) m0 = h.point; else uw += " NIE MA PODŁOGI"; } g.TravelTo(m0 + Vector3.up * .1f, 0f); yield return null; Kamera(g, cel); yield return new WaitForSeconds(2.2f); var p0 = g.transform.position;
            if (!stoj) { BraxGymPlayer.Proba = new Vector2(0f, 1f); BraxGymPlayer.ProbaDo = Time.time + .7f; yield return new WaitForSeconds(1f); } var p1 = g.transform.position; if (!woda && p1.y < p0.y - 1.6f) uw += " SPADŁ " + (p0.y - p1.y).ToString("F1"); if (!woda && Mathf.Abs(p0.y - m0.y) > .8f) uw += " LĄDOWANIE " + (p0.y - m0.y).ToString("F1"); if (!stoj && !woda && (p1 - p0).magnitude < .2f) uw += " NIE MOŻE RUSZYĆ"; Kamera(g, cel); yield return new WaitForSeconds(.8f); int kl = 0; float tt = 0f, naj2 = 0f; while (tt < 1.2f) { yield return null; tt += Time.unscaledDeltaTime; naj2 = Mathf.Max(naj2, Time.unscaledDeltaTime); kl++; }
            if (uw != "") zle++; op.Add(nr + " " + n + " " + (kl / tt).ToString("F0") + " kl/s (najdłuższa " + (naj2 * 1000f).ToString("F0") + " ms) " + ((p1 - Poz) / K).ToString("F1") + uw + " | " + BraxRoslinyMM.Rysowan);
            yield return new WaitForEndOfFrame(); var o = ScreenCapture.CaptureScreenshotAsTexture(); if (fl.Contains('D')) File.WriteAllBytes(Path.Combine(katalog, "duze_" + n.Replace(' ', '_') + ".jpg"), o.EncodeToJPG(88)); var m = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, o.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); Graphics.Blit(o, m); int j = nr % (Kol * Rz); if (j == 0) { Zapisz(); a = new Texture2D(W * Kol, H * Rz, TextureFormat.RGB24, false); }
            var by = RenderTexture.active; RenderTexture.active = m; a.ReadPixels(new Rect(0, 0, W, H), j % Kol * W, (Rz - 1 - j / Kol) * H, false); RenderTexture.active = by; RenderTexture.ReleaseTemporary(m); Destroy(o); nr++; File.WriteAllLines(Path.Combine(katalog, "obchod_" + nazwa + ".txt"), op);
        }
        Zapisz(); File.WriteAllLines(Path.Combine(katalog, "obchod_" + nazwa + ".txt"), op); Stan = "obchód gotowy (" + nazwa + "): miejsc " + nr + ", z uwagami " + zle; Destroy(gameObject);
    }
}
/// <summary>PRZELOT: kamera staje w punktach z pilot/przelot.txt (nazwa;x;y;z;x;y;z w metrach planu) i zapisuje pilot/prz_NAZWA.jpg. Brax stoi, gdzie stał. Do sprawdzania wyspy z góry (właściciel 29.12.2026: „całą wyspę przelatujesz”).</summary>
[DefaultExecutionOrder(32000)]
public sealed class BraxPrzelot : MonoBehaviour
{
    public string katalog = "", plik = "przelot.txt"; public static string Stan = "nie było przelotu"; Vector3 od, na; bool jest;
    void LateUpdate() { var k = Camera.main; if (!jest || !k) return; k.transform.SetPositionAndRotation(od, Quaternion.LookRotation(na - od)); }
    IEnumerator Start()
    {
        string pl = Path.Combine(katalog, plik); if (!File.Exists(pl)) { Stan = "nie ma listy"; Destroy(gameObject); yield break; } int nr = 0; var K = 1.2944444f; var P = new Vector3(700f, -2.59f, -6500f); float L(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture);
        foreach (var l in File.ReadAllLines(pl).Select(x => x.Trim()).Where(x => x.Length > 3 && x[0] != '#'))
        {
            var c = l.Split(';'); if (c.Length < 7) continue; Stan = "lecę: " + c[0]; od = P + new Vector3(L(c[1]), L(c[2]), L(c[3])) * K; na = P + new Vector3(L(c[4]), L(c[5]), L(c[6])) * K; if (Physics.Raycast(od + Vector3.up * 60f, Vector3.down, out var h, 200f, ~(1 << 8), QueryTriggerInteraction.Ignore) && h.point.y > od.y - 2f) { float g = h.point.y + 2.2f - od.y; od.y += g; na.y += g * .7f; } jest = true;
            yield return new WaitForSeconds(3f); yield return new WaitForEndOfFrame(); var o = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(katalog, (plik == "przelot.txt" ? "prz_" : "prz2_") + c[0].Replace(' ', '_') + ".jpg"), o.EncodeToJPG(86)); Destroy(o); nr++;
        }
        jest = false; Stan = "przelot gotowy: " + nr; Destroy(gameObject);
    }
}
/// <summary>PASEK KLATEK: kilka zdjęć ruchu na jednym obrazie (pilot/pasek_NAZWA.jpg). Z „bieg” Brax w tym czasie biegnie w podaną stronę.</summary>
public sealed class BraxPasek : MonoBehaviour
{
    public string plik, klawisz = ""; public int ile = 12; public float co = .2f, yaw = -1f, zwloka = 0f; static readonly FieldInfo Yaw = typeof(BraxGymPlayer).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    IEnumerator Start()
    {
        const int W = 960, H = 540, Kol = 3; int rz = (ile + Kol - 1) / Kol; var a = new Texture2D(W * Kol, H * rz, TextureFormat.RGB24, false); var g = BraxChampionsGry.Gracz; if (yaw >= 0f && g) { Yaw?.SetValue(g, yaw + 180f); g.LookDelta(0f, 0f); } float t0 = Time.time; while (Time.time - t0 < zwloka) { Bieg(); yield return null; } if (klawisz != "" && g) { File.AppendAllText(Path.Combine(Path.GetDirectoryName(plik), "wynik.txt"), "    " + Path.GetFileName(plik) + ": podpis " + (g.GetComponent<BraxChampionsWater>() ? g.GetComponent<BraxChampionsWater>().Prompt() : "?") + ", miejsce " + g.transform.position.ToString("F1") + "\n"); g.Command(klawisz); yaw = -1f; }
        for (int i = 0; i < ile; i++) { float t = Time.time; while (Time.time - t < co) { Bieg(); yield return null; } yield return new WaitForEndOfFrame(); var o = ScreenCapture.CaptureScreenshotAsTexture(); var m = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, o.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); Graphics.Blit(o, m); var by = RenderTexture.active; RenderTexture.active = m; a.ReadPixels(new Rect(0, 0, W, H), i % Kol * W, (rz - 1 - i / Kol) * H, false); RenderTexture.active = by; RenderTexture.ReleaseTemporary(m); Destroy(o); }
        BraxGymPlayer.Proba = Vector2.zero; a.Apply(false); File.WriteAllBytes(plik, a.EncodeToJPG(88)); Destroy(a); Destroy(gameObject);
    }
    void Bieg() { if (yaw < 0f) return; BraxGymPlayer.Proba = new Vector2(0f, 1f); BraxGymPlayer.ProbaDo = Time.time + .3f; }
}
/// <summary>POMIAR DRGAŃ (właściciel 29.12.2026, 14:33 i 14:35: „obliczaj, nic na oko”, „jak Brax się trzęsie, nogi, stopy”). „pomiar nazwa 6”: przez 6 s w każdej klatce zapisuje miejsce korzenia, bioder, stóp i palców Braxa oraz grający klip
/// (pilot/nazwa.csv). „seria nazwa 6”: sześć kolejnych klatek w pełnej wielkości (pilot/nazwa_0.png…), do liczenia migotania i rozmazania.</summary>
[DefaultExecutionOrder(31000)]
public sealed class BraxPomiar : MonoBehaviour
{
    public string katalog, nazwa; public float ile = 4f; public bool obrazy; readonly System.Text.StringBuilder b = new System.Text.StringBuilder(); Transform[] ko; Animation an; Transform gr; float t0; static readonly string[] Nazwy = { "Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase", "Head" };
    IEnumerator Start()
    {
        if (obrazy) { var l = new List<Texture2D>(); int n = Mathf.Clamp((int)ile, 2, 12); for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); l.Add(ScreenCapture.CaptureScreenshotAsTexture()); } for (int i = 0; i < n; i++) { File.WriteAllBytes(Path.Combine(katalog, nazwa + "_" + i + ".png"), l[i].EncodeToPNG()); Destroy(l[i]); yield return null; } Destroy(gameObject); yield break; }
        var g = BraxChampionsGry.Gracz; if (!g) { Destroy(gameObject); yield break; } gr = g.transform; var sk = gr.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(x => x.enabled && x.bones.Length > 20).OrderByDescending(x => x.bones.Length).FirstOrDefault(); var wsz = sk ? sk.bones.Where(x => x).ToArray() : gr.GetComponentsInChildren<Transform>(); ko = Nazwy.Select(n => wsz.FirstOrDefault(x => x.name.EndsWith(n))).ToArray(); an = gr.GetComponentsInChildren<Animation>().FirstOrDefault(x => x.isActiveAndEnabled && x.clip || x.GetClipCount() > 0);
        b.Append("t;dt;rx;ry;rz;ryaw;wx;wy;wz"); foreach (var n in Nazwy) b.Append(';').Append(n).Append("x;").Append(n).Append("y;").Append(n).Append('z'); b.AppendLine(";kamx;kamy;kamz;klipy"); t0 = Time.time;
    }
    void LateUpdate()
    {
        if (ko == null || !gr) return; var ci = CultureInfo.InvariantCulture; void P(Vector3 v) => b.Append(';').Append(v.x.ToString("F5", ci)).Append(';').Append(v.y.ToString("F5", ci)).Append(';').Append(v.z.ToString("F5", ci)); b.Append((Time.time - t0).ToString("F4", ci)).Append(';').Append(Time.deltaTime.ToString("F4", ci)); P(gr.position); b.Append(';').Append(gr.eulerAngles.y.ToString("F3", ci)); P(an ? an.transform.position : Vector3.zero); foreach (var k in ko) P(k ? k.position : Vector3.zero); P(Camera.main ? Camera.main.transform.position : Vector3.zero); b.Append(';');
        if (an) foreach (AnimationState s in an) if (s.enabled && s.weight > .001f) b.Append(s.name).Append('@').Append(s.weight.ToString("F2", ci)).Append('@').Append(s.time.ToString("F3", ci)).Append(' '); b.AppendLine(); if (Time.time - t0 < ile) return; File.WriteAllText(Path.Combine(katalog, nazwa + ".csv"), b.ToString()); ko = null; Destroy(gameObject);
    }
}
#endif
