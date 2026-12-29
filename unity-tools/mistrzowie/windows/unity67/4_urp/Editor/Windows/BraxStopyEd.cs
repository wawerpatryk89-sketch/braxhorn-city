#if UNITY_EDITOR && BRAX_WINDOWS
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using Object = UnityEngine.Object;

/// <summary>STOPY BRAXA (właściciel 29.12.2026, 14:35: „zwróć uwagę, jak Brax się trzęsie, nogi, stopy”). Pomiar w grze: biodra idą gładko, stopy zmieniały kierunek 15 razy na sekundę i skakały do 20 mm na klatkę.
/// Przyczyna: przy imporcie z ok. 220 klatek zostało 35 kluczy z linią prostą między nimi (dokumentacja Unity, Animation tab: Keyframe Reduction, Rotation Error), a błąd bioder i kolan sumuje się w stopie.
/// Naprawa: biodra i góra ciała bez zmian. Stopa, która w klipie stoi, dostaje jedno stałe miejsce, a udo i podudzie liczone są odwrotną kinematyką dwóch kości, klucz w każdej klatce.
/// „zwyspa stopyspis” mierzy wszystkie klipy Braxa, „zwyspa stopy” naprawia klipy, w których stoi. Kopia pliku sprzed naprawy: BRAXHORN\Kopie\ruch_braxa.</summary>
public static class BraxStopyEd
{
    const float FPS = 60f; static readonly string[] Stojace = { "Idle", "CombatIdle" };
    sealed class Noga { public string n; public Transform u, l, f, t; }
    sealed class Cialo : IDisposable { public GameObject o; public Animation an; public Transform h; public Noga[] n; public Dictionary<string, AnimationClip> k = new Dictionary<string, AnimationClip>(); public void Dispose() { if (o) Object.DestroyImmediate(o); } }
    static Cialo Otworz(out string blad)
    {
        blad = null; if (EditorApplication.isPlayingOrWillChangePlaymode) { blad = "najpierw stop"; return null; } var g = Object.FindObjectsByType<BraxGymPlayer>(FindObjectsInactive.Include).FirstOrDefault(); if (!g) { blad = "nie ma Braxa w otwartej scenie"; return null; }
        var wz = g.GetComponentsInChildren<Animation>(true).FirstOrDefault(x => x.GetClip("Idle")); if (!wz) { blad = "nie ma klipu Idle"; return null; } var c = new Cialo(); foreach (AnimationState s in wz) if (s.clip) c.k[s.name] = s.clip;
        c.o = Object.Instantiate(wz.gameObject); c.o.name = "pomiar stóp"; c.o.hideFlags = HideFlags.HideAndDontSave; c.o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); c.o.transform.localScale = wz.transform.lossyScale; foreach (var m in c.o.GetComponentsInChildren<MonoBehaviour>(true)) if (m) Object.DestroyImmediate(m); c.o.SetActive(true);
        var ko = c.o.GetComponentsInChildren<Transform>(true); Transform Z(string n) => ko.FirstOrDefault(x => x.name.EndsWith(n)); c.h = Z("Hips"); c.n = new[] { "Left", "Right" }.Select(s => new Noga { n = s, u = Z(s + "UpLeg"), l = Z(s + "Leg"), f = Z(s + "Foot"), t = Z(s + "ToeBase") }).ToArray(); if (!c.h || c.n.Any(x => !x.u || !x.l || !x.f)) { blad = "nie znam kości nóg"; c.Dispose(); return null; } return c;
    }
    static string Droga(Transform t, Transform od) { var l = new List<string>(); for (; t && t != od; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
    // drżenie: ile stopa odbiega od własnego toru wygładzonego w 0,1 s (mm) i ile razy na sekundę zawraca
    static string Miara(Cialo c, AnimationClip k, out float naj)
    {
        int N = Mathf.Max(8, Mathf.RoundToInt(k.length * FPS)); naj = 0f; var w = new List<string>(); var tor = c.n.Select(x => new Vector3[N]).ToArray(); for (int i = 0; i < N; i++) { k.SampleAnimation(c.o, i * k.length / N); for (int q = 0; q < 2; q++) tor[q][i] = c.n[q].f.position; }
        for (int q = 0; q < 2; q++) { var g = Gladko(tor[q], 3f, k.isLooping || k.wrapMode == WrapMode.Loop); float s = 0f, m = 0f; int zw = 0; for (int i = 0; i < N; i++) { float d = (tor[q][i] - g[i]).magnitude * 1000f; s += d; m = Mathf.Max(m, d); if (i > 1) { var a = tor[q][i] - tor[q][i - 1]; var b = tor[q][i - 1] - tor[q][i - 2]; if (a.magnitude > .0003f && b.magnitude > .0003f && Vector3.Dot(a, b) < 0f) zw++; } } naj = Mathf.Max(naj, s / N); w.Add((q == 0 ? "L " : "P ") + (s / N).ToString("F1") + "/" + m.ToString("F1") + " mm, zawraca " + (zw / k.length).ToString("F0") + "/s"); } return string.Join(" | ", w);
    }
    static Vector3[] Gladko(Vector3[] v, float sig, bool petla) { int n = v.Length, r = Mathf.CeilToInt(sig * 3f); var o = new Vector3[n]; for (int i = 0; i < n; i++) { var s = Vector3.zero; float w = 0f; for (int k = -r; k <= r; k++) { int j = petla ? ((i + k) % n + n) % n : Mathf.Clamp(i + k, 0, n - 1); float g = Mathf.Exp(-.5f * k * k / (sig * sig)); s += v[j] * g; w += g; } o[i] = s / w; } return o; }
    static Quaternion[] Gladko(Quaternion[] v, float sig, bool petla) { int n = v.Length, r = Mathf.CeilToInt(sig * 3f); var o = new Quaternion[n]; for (int i = 0; i < n; i++) { var s = Vector4.zero; var q0 = v[i]; for (int k = -r; k <= r; k++) { int j = petla ? ((i + k) % n + n) % n : Mathf.Clamp(i + k, 0, n - 1); float g = Mathf.Exp(-.5f * k * k / (sig * sig)); var q = v[j]; if (Quaternion.Dot(q, q0) < 0f) g = -g; s += new Vector4(q.x, q.y, q.z, q.w) * g; } s.Normalize(); o[i] = new Quaternion(s.x, s.y, s.z, s.w); } return o; }
    static Quaternion Srednia(Quaternion[] v) { var s = Vector4.zero; foreach (var q in v) { float g = Quaternion.Dot(q, v[0]) < 0f ? -1f : 1f; s += new Vector4(q.x, q.y, q.z, q.w) * g; } s.Normalize(); return new Quaternion(s.x, s.y, s.z, s.w); }

    public static string Spis() { using var c = Otworz(out var b); if (c == null) return b; return string.Join("\n    ", c.k.OrderBy(x => x.Key).Select(x => x.Key + " (" + x.Value.length.ToString("F2") + " s): " + Miara(c, x.Value, out _))); }
    public static string Popraw()
    {
        using var c = Otworz(out var bl); if (c == null) return bl; var op = new List<string>(); foreach (string nz in Stojace)
        {
            if (!c.k.TryGetValue(nz, out var k)) { op.Add(nz + ": nie ma"); continue; } string pl = AssetDatabase.GetAssetPath(k); if (!pl.EndsWith(".anim")) { op.Add(nz + ": klip w pliku modelu " + pl); continue; } string przed = Miara(c, k, out float d0); if (d0 < .35f) { op.Add(nz + ": już gładko, " + przed); continue; }
            string kop = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Kopie", "ruch_braxa")); Directory.CreateDirectory(kop); string kp = Path.Combine(kop, Path.GetFileName(pl)); if (!File.Exists(kp)) File.Copy(pl, kp);
            int N = Mathf.RoundToInt(k.length * FPS); var ko = c.n.SelectMany(x => new[] { x.u, x.l, x.f, x.t }).ToArray(); var lok = ko.Select(x => x ? new Quaternion[N] : null).ToArray(); var fp = c.n.Select(x => new Vector3[N]).ToArray(); var fr = c.n.Select(x => new Quaternion[N]).ToArray();
            for (int i = 0; i < N; i++) { k.SampleAnimation(c.o, i * k.length / N); for (int q = 0; q < ko.Length; q++) if (ko[q]) lok[q][i] = ko[q].localRotation; for (int q = 0; q < 2; q++) { fp[q][i] = c.n[q].f.position; fr[q][i] = c.n[q].f.rotation; } }
            var gl = lok.Select(x => x == null ? null : Gladko(x, 5f, true)).ToArray(); var cel = new Vector3[2]; var obr = new Quaternion[2]; bool stoi = true; string roz = ""; for (int q = 0; q < 2; q++) { var g = Gladko(fp[q], 8f, true); var s = Vector3.zero; foreach (var p in fp[q]) s += p; cel[q] = s / N; float r = g.Max(p => (p - cel[q]).magnitude) * 1000f; roz += (q == 0 ? "L " : " P ") + r.ToString("F1"); if (r > 30f) stoi = false; obr[q] = Srednia(fr[q]); }
            if (!stoi) { op.Add(nz + ": stopy w tym ruchu kroczą (" + roz + " mm), nie blokuję"); continue; }
            var wy = ko.Select(x => new Quaternion[N + 1]).ToArray(); float wypr = 0f, bladN = 0f; for (int i = 0; i <= N; i++)
            {
                int j = i % N; k.SampleAnimation(c.o, j * k.length / N); for (int q = 0; q < ko.Length; q++) if (ko[q]) ko[q].localRotation = gl[q][j];
                for (int q = 0; q < 2; q++)
                {
                    var n = c.n[q]; var A = n.u.position; float a = (n.l.position - A).magnitude, b = (n.f.position - n.l.position).magnitude; var D = cel[q] - A; float dl = D.magnitude; wypr = Mathf.Max(wypr, dl / (a + b)); float dd = Mathf.Min(dl, (a + b) * .999f); var u = D / dl; var ku = n.l.position - A; ku -= Vector3.Dot(ku, u) * u; ku.Normalize(); float ca = Mathf.Clamp((a * a + dd * dd - b * b) / (2f * a * dd), -1f, 1f); var B = A + u * (a * ca) + ku * (a * Mathf.Sqrt(1f - ca * ca));
                    n.u.rotation = Quaternion.FromToRotation(n.l.position - A, B - A) * n.u.rotation; n.l.rotation = Quaternion.FromToRotation(n.f.position - n.l.position, cel[q] - n.l.position) * n.l.rotation; n.f.rotation = obr[q]; bladN = Mathf.Max(bladN, (n.f.position - cel[q]).magnitude * 1000f);
                }
                for (int q = 0; q < ko.Length; q++) if (ko[q]) { var r = ko[q].localRotation; if (i > 0 && Quaternion.Dot(r, wy[q][i - 1]) < 0f) r = new Quaternion(-r.x, -r.y, -r.z, -r.w); wy[q][i] = r; }
            }
            for (int q = 0; q < ko.Length; q++) if (ko[q])
            {
                string dr = Droga(ko[q], c.o.transform); k.SetCurve(dr, typeof(Transform), "localRotation", null); for (int os = 0; os < 4; os++) { var kl = new Keyframe[N + 1]; float dt = k.length / N; for (int i = 0; i <= N; i++) { float v = wy[q][i][os], p = wy[q][i > 0 ? i - 1 : N - 1][os], z = wy[q][i < N ? i + 1 : 1][os]; float s = Mathf.Abs(p - v) > .5f || Mathf.Abs(z - v) > .5f ? 0f : (z - p) / (2f * dt); kl[i] = new Keyframe(i * dt, v, s, s); } k.SetCurve(dr, typeof(Transform), "localRotation." + "xyzw"[os], new AnimationCurve(kl)); }
            }
            k.legacy = true; k.wrapMode = WrapMode.Loop; EditorUtility.SetDirty(k); AssetDatabase.SaveAssetIfDirty(k); op.Add(nz + ": przed " + przed + " → po " + Miara(c, k, out _) + ", noga wyprostowana najwyżej w " + (wypr * 100f).ToString("F1") + "%, stopa od celu " + bladN.ToString("F2") + " mm, tor bioder bez zmian");
        }
        return string.Join("\n    ", op);
    }
}
#endif
