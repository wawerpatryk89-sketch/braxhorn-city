// PRZEJŚCIA NA WYSPIE (właściciel 28.12.2026, 15:36–15:37: „te poręcze miały problem”, „jakby z lin, sztuczny”, „poprawiaj od razu”).
// 1. Ziemia i skały nie wchodzą na ścieżki ani w schody (pomiar: 17 schodów miało w sobie teren, przy schronieniu nad morzem i przy szybie drogę zamykała skała).
// 2. Poręcze z lin: skręcona lina konopna ze zwisem, owinięta na słupkach, zamiast białych rurek. 3. Brakujące stopnie na podest domku i ruin.
// Dane: pilot/przejscia.bytes (punkty ścieżek i stopni z plików kolegi), pilot/rozmieszczenie_roslin.csv (bez krzaków na przejściach).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxWyspaPrzejscia
{
    const string R = "Assets/WyspaZwierzat/", KA = R + "Przejscia/"; const float K = 1.2944444f, Bok = 1024f; const int N = 4097; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f);
    static string Pilot(string n) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", n));
    static Vector4[] pu; static Dictionary<Vector2Int, List<int>> kr;
    static bool Wczytaj()
    {
        string f = Pilot("przejscia.bytes"); if (!File.Exists(f)) return false; using (var b = new BinaryReader(File.OpenRead(f))) { int n = b.ReadInt32(); pu = new Vector4[n * 2]; for (int i = 0; i < n; i++) { pu[i * 2] = new Vector4(b.ReadSingle(), b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); pu[i * 2 + 1] = new Vector4(b.ReadSingle(), 0f, 0f, 0f); } }
        kr = new Dictionary<Vector2Int, List<int>>(); for (int i = 0; i < pu.Length / 2; i++) { if (pu[i * 2 + 1].x > 2.5f) continue;      /* łagodny brzeg jeziora: tylko dla terenu */ var k = new Vector2Int(Mathf.FloorToInt(pu[i * 2].x / 4f), Mathf.FloorToInt(pu[i * 2].z / 4f)); if (!kr.TryGetValue(k, out var l)) kr[k] = l = new List<int>(); l.Add(i); } return true;
    }
    static IEnumerable<int> Blisko(float x, float z) { int a = Mathf.FloorToInt(x / 4f), b = Mathf.FloorToInt(z / 4f); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (kr.TryGetValue(new Vector2Int(a + i, b + j), out var l)) foreach (int q in l) yield return q; }
    public static string Teren(Scene s)
    {
        if (!Wczytaj()) return "nie ma pilot/przejscia.bytes"; string ra = R + "Teren/wysokosc_4097_16bit.raw", za = Pilot("wysokosc_przed_przejsciami.raw"); if (!File.Exists(za)) File.Copy(ra, za); var r = File.ReadAllBytes(za); float H(int i) => (r[i * 2] | (r[i * 2 + 1] << 8)) / 65535f * 250f - 50f; var lim = new Dictionary<int, float>();
        for (int p = 0; p < pu.Length / 2; p++)
        {
            var c = pu[p * 2]; float typ = pu[p * 2 + 1].x, tol = typ < .5f ? .22f : typ < 1.5f ? -.12f : -.05f, sz = c.w + (typ > .5f && typ < 1.5f ? .65f : .1f), ro = sz + 2.6f;      /* przy schodach płasko także obok stopni: ziemia wychodziła szpicami przez deski (właściciel 28.12.2026, 18:41) */ int x0 = Mathf.CeilToInt((c.x - ro + Bok) * 2f), x1 = Mathf.FloorToInt((c.x + ro + Bok) * 2f), z0 = Mathf.CeilToInt((c.z - ro + Bok) * 2f), z1 = Mathf.FloorToInt((c.z + ro + Bok) * 2f);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float d = new Vector2(x * .5f - Bok - c.x, z * .5f - Bok - c.z).magnitude; if (d > ro) continue; float l = c.y + tol + Mathf.Max(0f, d - sz) * (typ > .5f && typ < 1.5f ? 1.5f : 2.6f); int k = z * N + x; if (!lim.TryGetValue(k, out float o) || l < o) lim[k] = l; }
        }
        int n = 0; float naj = 0f; foreach (var q in lim) { float h = H(q.Key); if (h <= q.Value + .02f || h - q.Value > 6f) continue; naj = Mathf.Max(naj, h - q.Value); int v = Mathf.Clamp(Mathf.RoundToInt((q.Value + 50f) / 250f * 65535f), 0, 65535); r[q.Key * 2] = (byte)v; r[q.Key * 2 + 1] = (byte)(v >> 8); n++; }
        // PODSYPKA: pierwszy stopień wisiał nad dziurą i kapsuła gracza klinowała się pod schodami (właściciel 28.12.2026, 18:33–18:34, schody przy wiacie nad morzem)
        void Pisz(int k, float h) { int v = Mathf.Clamp(Mathf.RoundToInt((h + 50f) / 250f * 65535f), 0, 65535); r[k * 2] = (byte)v; r[k * 2 + 1] = (byte)(v >> 8); } int pod = 0;
        foreach (var (px, pz, hx, hz, y) in new[] { (501.7f, 36.4f, 2.0f, 1.7f, 48.86f) })
            for (int z = Mathf.CeilToInt((pz - hz - 1.5f + Bok) * 2f); z <= (pz + hz + 1.5f + Bok) * 2f; z++) for (int x = Mathf.CeilToInt((px - hx - 1.5f + Bok) * 2f); x <= (px + hx + 1.5f + Bok) * 2f; x++) { float d = Mathf.Max(Mathf.Abs(x * .5f - Bok - px) - hx, Mathf.Abs(z * .5f - Bok - pz) - hz), w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 1.5f)); int k = z * N + x; float h = H(k); if (h >= y || w <= 0f) continue; Pisz(k, Mathf.Lerp(h, y, w)); pod++; }
        // linia wody: siatka co pół metra dawała poszarpany brzeg; trzy lekkie wygładzenia tylko tam, gdzie ziemia spotyka wodę (właściciel 28.12.2026, 18:22)
        for (int prz = 0; prz < 3; prz++) { var kopia = (byte[])r.Clone(); float S(int i) => (kopia[i * 2] | (kopia[i * 2 + 1] << 8)) / 65535f * 250f - 50f; for (int z = 1; z < N - 1; z++) for (int x = 1; x < N - 1; x++) { int k = z * N + x; float h = S(k); if (h > 1.5f || h < -1.2f) continue; float g = (S(k) * 4f + (S(k - 1) + S(k + 1) + S(k - N) + S(k + N)) * 2f + S(k - N - 1) + S(k - N + 1) + S(k + N - 1) + S(k + N + 1)) / 16f; float w = 1f - Mathf.Abs((h - .15f) / 1.35f); if (w > 0f) Pisz(k, Mathf.Lerp(h, g, Mathf.Clamp01(w * 1.6f))); } }
        // WZGÓRZE NAD LEGOWISKIEM PANTERY (właściciel 28.12.2026, 18:42: „ona powinna być w ziemi, a nie takie sztuczne”): ziemia przykrywa kamienną bryłę, zostaje samo wejście w zboczu; dziury są tylko w świetle otworu
        int wz = 0; var dziury = new List<Vector2Int>(); string lk = Pilot("latka_legowisko.bytes"); if (File.Exists(lk)) using (var b = new BinaryReader(File.OpenRead(lk))) { int m = b.ReadInt32(); for (int i = 0; i < m; i++) { int k = b.ReadInt32(); float h = b.ReadSingle(); if (h > H(k)) { Pisz(k, h); wz++; } } m = b.ReadInt32(); for (int i = 0; i < m; i++) dziury.Add(new Vector2Int(b.ReadInt32(), b.ReadInt32())); }
        File.WriteAllBytes(ra, r);
        var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; var da = te.terrainData; const int Pas = 256; for (int z0 = 0; z0 < N; z0 += Pas) { int ile = Mathf.Min(Pas, N - z0); var h = new float[ile, N]; for (int z = 0; z < ile; z++) for (int x = 0; x < N; x++) { int i = ((z0 + z) * N + x) * 2; h[z, x] = (r[i] | (r[i + 1] << 8)) / 65535f; } da.SetHeightsDelayLOD(0, z0, h); } da.SyncHeightmap(); foreach (var q in dziury) if (q.x < da.holesResolution && q.y < da.holesResolution) da.SetHoles(q.x, q.y, new bool[1, 1] { { false } }); EditorUtility.SetDirty(da);
        string cs = Pilot("rozmieszczenie_roslin.csv"); if (File.Exists(cs)) File.Copy(cs, R + "Dane/rozmieszczenie_roslin.csv", true); return "wzgórze " + wz + ", dziur " + dziury.Count + " | teren obniżony w " + n + " punktach, najwięcej " + naj.ToString("F1") + " m";
    }
    /// <summary>wydeptane ścieżki w spisie gruntu: kroki, kurz i ślady wiedzą, że to ziemia, a nie trawa (właściciel 28.12.2026, 18:28)</summary>
    public static string Sciezki(Scene s)
    {
        var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; string p = R + "Teren/splat_2_RGBA.png"; AssetDatabase.ImportAsset(R + "Teren/splat_1_RGBA.png", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); var o = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); o.LoadImage(File.ReadAllBytes(p)); var px = o.GetPixels32(); int w = o.width, hh = o.height; Object.DestroyImmediate(o);
        var d = te.terrainData; int a = d.alphamapResolution, L = d.alphamapLayers, nr = System.Array.FindIndex(d.terrainLayers, x => x && x.name.Contains("droga")); if (nr < 0) return "nie ma warstwy drogi"; var m = d.GetAlphamaps(0, 0, a, a); int n = 0; for (int z = 0; z < a; z++) for (int x = 0; x < a; x++) { int q = 0; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) q = Mathf.Max(q, px[Mathf.Min(hh - 1, z * hh / a + i) * w + Mathf.Min(w - 1, x * w / a + j)].b); if (q < 100 || m[z, x, nr] > .5f) continue; for (int l = 0; l < L; l++) m[z, x, l] = l == nr ? 1f : 0f; n++; } d.SetAlphamaps(0, 0, m); EditorUtility.SetDirty(d); return "ścieżki: " + n + " kratek ziemi";
    }
    static void Katalog() { if (!AssetDatabase.IsValidFolder(KA.TrimEnd('/'))) AssetDatabase.CreateFolder(R.TrimEnd('/'), "Przejscia"); }
    static readonly Dictionary<Mesh, Mesh> wzor = new Dictionary<Mesh, Mesh>();
    static Mesh Oryginal(Mesh m, Dictionary<string, Mesh> spis) { string p = AssetDatabase.GetAssetPath(m); return p.StartsWith(KA) && spis.TryGetValue(m.name, out var o) ? o : m; }
    // skała, która wchodzi w przejście, cofa się: punkty w korytarzu schodzą pod ścieżkę, obok zostaje stroma ściana
    public static string Skaly(Scene s)
    {
        if (!Wczytaj()) return "nie ma pilot/przejscia.bytes"; Katalog(); var spis = new Dictionary<string, Mesh>(); foreach (var f in new[] { "Modele/skaly/klify.glb", "Modele/skaly/skany_na_klifach.glb", "Modele/skaly/skaly_wodospadow.glb", "Kolizje/kolizje_klify.glb", "Kolizje/kolizje_skany_na_klifach.glb", "Kolizje/kolizje_skaly_wodospadow.glb" }) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(R + f).OfType<Mesh>()) spis[f.Substring(f.LastIndexOf('/') + 1) + ":" + m.name] = m;
        int zm = 0, zn = 0, nr = 0, pun = 0, bezWz = 0; var op = new List<string>(); var goto_ = new List<Transform>(); foreach (var go in s.GetRootGameObjects()) goto_.AddRange(go.GetComponentsInChildren<Transform>(true));
        foreach (var t in goto_)
        {
            var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>(); var m = mf ? mf.sharedMesh : mc ? mc.sharedMesh : null; if (!m) continue; string sc = AssetDatabase.GetAssetPath(m); bool moje = sc.StartsWith(KA + "skala_") || sc.StartsWith(KA + "ciecie_"); if (!moje && !(sc.Contains("klify") || sc.Contains("skany_na_klifach") || sc.Contains("skaly_wodospadow"))) continue;
            // zawsze od nietkniętej skały z pliku: zapisana siatka gubi swoją nazwę, więc pierwowzór bierze się z prefabu albo z nazwy obiektu
            if (moje) { Mesh wz0 = null; if (mf) { var or = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); if (or) wz0 = or.sharedMesh; } else { var or = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mc); if (or) wz0 = or.sharedMesh; } if (!wz0 || AssetDatabase.GetAssetPath(wz0).StartsWith(KA)) wz0 = spis.Where(q => q.Key.EndsWith(":" + t.name) && q.Key.StartsWith("kolizje") == !mf).Select(q => q.Value).FirstOrDefault(); if (!wz0) { bezWz++; continue; } m = wz0; sc = AssetDatabase.GetAssetPath(m); }
            if (t.name.Contains("glaz_wielki") && !t.gameObject.activeSelf) { t.gameObject.SetActive(true); EditorUtility.SetDirty(t.gameObject); } string na = sc.Substring(sc.LastIndexOf('/') + 1) + ":" + m.name; bool klif = sc.Contains("klify");
            var b = m.bounds; var l2w = t.localToWorldMatrix; Vector3 W(Vector3 v) => (l2w.MultiplyPoint3x4(v) - Poz) / K; var bw = new Bounds(W(b.center), Vector3.zero); for (int i = 0; i < 8; i++) bw.Encapsulate(W(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))); bool moze = false; for (float x = bw.min.x - 2f; x <= bw.max.x + 6f && !moze; x += 4f) for (float z = bw.min.z - 2f; z <= bw.max.z + 6f && !moze; z += 4f) moze = kr.ContainsKey(new Vector2Int(Mathf.FloorToInt(x / 4f), Mathf.FloorToInt(z / 4f))); if (!moze) continue;
            var v0 = m.vertices; var w2l = t.worldToLocalMatrix; int ruszone = 0; var v1 = (Vector3[])v0.Clone(); for (int i = 0; i < v0.Length; i++) { var p = W(v0[i]); float naj = p.y; foreach (int q in Blisko(p.x, p.z)) { var c = pu[q * 2]; bool rz = pu[q * 2 + 1].x > 1.5f; if (rz && !klif) continue;      /* głazy na progu wodospadu stoją w wodzie, jak ustawił je kolega; cofa się tylko sam klif */ if (p.y < c.y - .1f || p.y > c.y + (rz ? 5f : 2.9f)) continue; float d = new Vector2(p.x - c.x, p.z - c.z).magnitude, w = c.w + .25f; if (d > w + 1.3f) continue; float l = c.y - .22f + Mathf.Max(0f, d - w) * 2.6f; if (l < naj) naj = l; } if (naj < p.y - .02f) { p.y = naj; v1[i] = w2l.MultiplyPoint3x4(Poz + p * K); ruszone++; } }
            if (ruszone == 0) { if (moje) { if (mf) mf.sharedMesh = m; if (mc) mc.sharedMesh = m; } continue; } pun += ruszone; if (Mathf.Max(bw.size.x, bw.size.z) < 4.5f && ruszone > v0.Length * .12f && !sc.Contains("klify")) { t.gameObject.SetActive(false); zn++; continue; }
            var nm = Object.Instantiate(m); nm.name = na; nm.vertices = v1; nm.RecalculateNormals(); nm.RecalculateBounds(); AssetDatabase.CreateAsset(nm, AssetDatabase.GenerateUniqueAssetPath(KA + "skala_" + nr++ + ".asset")); if (mf) mf.sharedMesh = nm; if (mc) mc.sharedMesh = nm; EditorUtility.SetDirty(t.gameObject); zm++; if (op.Count < 12) op.Add(m.name + " " + ruszone);
        }
        return "bez wzoru " + bezWz + ", skał cofniętych " + zm + ", małych schowanych " + zn + ", punktów " + pun + ": " + string.Join(", ", op);
    }

    // ---------------- progi wodospadów ----------------
    // Tafla jeziora nie wystaje poza krawędź skały (wisiała 10 m w powietrzu jako turkusowa płyta), przed progiem opada i przyspiesza (właściciel 28.12.2026, 16:08–16:09). Osobne potoki pod tą samą taflą są zbędne.
    public static string Progi(Scene s)
    {
        Katalog(); var d = JsonUtility.FromJson<BraxWyspaWyglad.CPlik>(File.ReadAllText(R + "Efekty/wodospady_czasteczki.json"));
        var wz = new Dictionary<string, Mesh>(); foreach (var m in AssetDatabase.LoadAllAssetsAtPath(R + "Modele/woda/jeziora_rzeka_wodospady.glb").OfType<Mesh>()) wz[m.name] = m; var op = new List<string>(); int potoki = 0;
        foreach (var f in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).ToList())
        {
            if (f.name == "woda_potok_gorny" || f.name == "woda_potok_srodkowy") { f.gameObject.SetActive(false); potoki++; continue; } var r = f.GetComponent<MeshRenderer>(); if (!r || !r.sharedMaterial || r.sharedMaterial.shader.name != "Braxhorn/WyspaWoda" || r.sharedMaterial.GetFloat("_Typ") > .5f) continue; var m = f.sharedMesh; if (!m) continue; if (AssetDatabase.GetAssetPath(m).StartsWith(KA) && wz.TryGetValue(m.name, out var o)) m = o; r.sharedMaterial.SetFloat("_Prad", 1f); EditorUtility.SetDirty(r.sharedMaterial);
            var l2w = f.transform.localToWorldMatrix; var w2l = f.transform.worldToLocalMatrix; var v = m.vertices; var q = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) q[i] = (l2w.MultiplyPoint3x4(v[i]) - Poz) / K; var uv = new Vector2[v.Length]; var tr = new List<int>(m.triangles); int bylo = tr.Count; float tafla = q[0].y;
            foreach (var w in d.wodospady)
            {
                if (w.kierunek == null || w.kierunek.Length < 3 || Mathf.Abs(tafla - w.prog.y) > 1f) continue; var k = new Vector2(w.kierunek[0], w.kierunek[2]).normalized; var bok = new Vector2(-k.y, k.x); float sz = Mathf.Max(8f, w.szerokosc) * .5f; Vector2 SL(Vector3 p) { var a = new Vector2(p.x - w.prog.x, p.z - w.prog.z); return new Vector2(Vector2.Dot(a, k), Vector2.Dot(a, bok)); } bool Blisko(Vector2 a) => Mathf.Abs(a.y) < 40f && a.x < 40f && a.x > -45f;
                var zo = new List<int>(tr.Count); for (int i = 0; i < tr.Count; i += 3) { var a = SL(q[tr[i]]); var b = SL(q[tr[i + 1]]); var c = SL(q[tr[i + 2]]); if (Blisko(a) && a.x >= 0f && b.x >= 0f && c.x >= 0f) continue; zo.Add(tr[i]); zo.Add(tr[i + 1]); zo.Add(tr[i + 2]); } tr = zo;
                for (int i = 0; i < q.Length; i++) { var a = SL(q[i]); if (!Blisko(a)) continue; if (a.x > 0f) { q[i].x -= k.x * a.x; q[i].z -= k.y * a.x; a.x = 0f; } float na = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(a.y) - sz) / 4f); q[i].y = Mathf.Lerp(q[i].y, w.prog.y + .05f, Mathf.SmoothStep(0f, 1f, 1f + a.x / 10f) * na); float pr = 3.2f * Mathf.Exp(a.x / 6.5f) * (1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(a.y) - sz) / 9f)); if (pr < .05f) pr = 0f; uv[i] += (k * pr - bok * (a.y / sz) * pr * .3f) * K; }
                // brzeg jeziora sięga teraz progu: brodzi się i pływa także w korycie
                var je = s.GetRootGameObjects().Select(g => g.GetComponentInChildren<BraxWyspaJeziora>(true)).FirstOrDefault(x => x); if (je) foreach (var j in je.jeziora) { if (j.brzeg == null || j.brzeg.Length < 3 || Mathf.Abs((j.tafla - Poz.y) / K - tafla) > .3f) continue; var br = j.brzeg.Select(p => SL(new Vector3((p.x - Poz.x) / K, 0f, (p.y - Poz.z) / K))).ToList(); if (br.Any(a => a.x > -.6f && Mathf.Abs(a.y) < sz + 1f)) continue; int n = br.Count, od = -1; for (int i = 0; i < n; i++) { bool t = br[i].x > -22f && Mathf.Abs(br[i].y) < sz, p = br[(i + n - 1) % n].x > -22f && Mathf.Abs(br[(i + n - 1) % n].y) < sz; if (t && !p) { od = i; break; } } if (od < 0) continue; var no = new List<Vector2>(); int ile = 0; while (ile < n && br[(od + ile) % n].x > -22f && Mathf.Abs(br[(od + ile) % n].y) < sz) ile++; float z0 = Mathf.Sign(br[od].y - br[(od + ile - 1) % n].y); if (z0 == 0f) z0 = 1f; no.Add(new Vector2(-.1f, z0 * sz)); no.Add(new Vector2(-.1f, -z0 * sz)); for (int i = ile; i < n; i++) no.Add(br[(od + i) % n]); j.brzeg = no.Select(a => { var p = new Vector2(w.prog.x, w.prog.z) + k * a.x + bok * a.y; return new Vector2(Poz.x + p.x * K, Poz.z + p.y * K); }).ToArray(); EditorUtility.SetDirty(je); op.Add("brzeg " + j.nazwa + " punktów " + n + "→" + j.brzeg.Length); }
            }
            for (int i = 0; i < v.Length; i++) v[i] = w2l.MultiplyPoint3x4(Poz + q[i] * K); var nm = Object.Instantiate(m); nm.name = m.name; nm.vertices = v; nm.uv = uv; nm.triangles = tr.ToArray(); nm.RecalculateBounds(); string pa = KA + "tafla_" + f.name.Replace(' ', '_') + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(nm, pa); f.sharedMesh = nm; EditorUtility.SetDirty(f); op.Add(f.name + " " + bylo / 3 + "→" + tr.Count / 3);
        }
        return "tafle: " + string.Join(", ", op) + ", potoków schowanych " + potoki;
    }

    // ---------------- liny ----------------
    static Material konopie; static Material Konopie()
    {
        if (konopie) return konopie; foreach (var n in new[] { "lina_kolor.png", "lina_relief.png" }) { string c = KA + n; if (File.Exists(Pilot(n))) { File.Copy(Pilot(n), c, true); AssetDatabase.ImportAsset(c); } if (AssetImporter.GetAtPath(c) is TextureImporter i) { i.textureType = n.Contains("relief") ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !n.Contains("relief"); i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 8; i.maxTextureSize = 1024; i.SaveAndReimport(); } }
        string p = KA + "lina_konopna.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("Braxhorn/ChampionsPBR")); AssetDatabase.CreateAsset(m, p); } m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(KA + "lina_kolor.png")); m.SetColor("_Color", Color.white); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(KA + "lina_relief.png")); m.SetFloat("_BumpScale", 1f); m.SetFloat("_NormalEncoding", 0f); m.SetFloat("_Roughness", .95f); m.SetFloat("_Metallic", 0f); m.SetFloat("_VertexTint", 0f); m.SetFloat("_UseARMForAO", 0f); m.SetColor("_EmissionColor", Color.black); m.enableInstancing = true; EditorUtility.SetDirty(m); return konopie = m;
    }
    sealed class Siatka { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<int> t = new List<int>(); public Mesh M(string na) { var m = new Mesh { name = na, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m; } }
    // trzy skręcone żyły: pierścień obraca się razem ze skrętem, więc krawędzie siatki biegną wzdłuż żył
    static void Rura(Siatka s, List<Vector3> os, float ro, bool blisko)
    {
        const float Skok = .17f; int kol = blisko ? 12 : 5; float dl = 0f; var pun = new List<(Vector3 p, float s)>(); float krok = blisko ? Skok / 10f : .28f; for (int i = 0; i + 1 < os.Count; i++) { float d = Vector3.Distance(os[i], os[i + 1]); int n = Mathf.Max(1, Mathf.CeilToInt(d / krok)); for (int j = 0; j < n; j++) pun.Add((Vector3.Lerp(os[i], os[i + 1], j / (float)n), dl + d * j / n)); dl += d; } pun.Add((os[os.Count - 1], dl)); if (pun.Count < 2) return; int b = s.v.Count; var up = Vector3.up;
        for (int i = 0; i < pun.Count; i++)
        {
            var k = (pun[Mathf.Min(i + 1, pun.Count - 1)].p - pun[Mathf.Max(i - 1, 0)].p).normalized; var bo = Vector3.Cross(up, k); if (bo.sqrMagnitude < 1e-4f) bo = Vector3.Cross(Vector3.right, k); bo.Normalize(); up = Vector3.Cross(k, bo); float ob = blisko ? pun[i].s / Skok * 2f * Mathf.PI : 0f; for (int j = 0; j <= kol; j++) { float f = j / (float)kol, a = f * 2f * Mathf.PI, z = blisko ? .74f + .28f * Mathf.Abs(Mathf.Cos(1.5f * a)) : .93f; var q = bo * Mathf.Cos(a + ob) + up * Mathf.Sin(a + ob); s.v.Add(pun[i].p + q * (ro * z)); float sk = blisko ? Mathf.Sin(3f * a) * .55f : 0f; var st = Vector3.Cross(k, q); s.n.Add((q + st * sk).normalized); s.u.Add(new Vector2(f, pun[i].s / Skok)); }
            if (i == 0) continue; int w = kol + 1; for (int j = 0; j < kol; j++) { int A = b + (i - 1) * w + j, B = A + 1, C = A + w, D = C + 1; s.t.Add(A); s.t.Add(B); s.t.Add(C); s.t.Add(B); s.t.Add(D); s.t.Add(C); }
        }
    }
    static List<List<int>> Czesci(Vector3[] v, int[] t)
    {
        var o = new Dictionary<int, int>(); var ten = new Dictionary<(int, int, int), int>(); var id = new Dictionary<int, int>(); int Id(int i) { if (id.TryGetValue(i, out int j)) return j; var k = (Mathf.RoundToInt(v[i].x * 2000f), Mathf.RoundToInt(v[i].y * 2000f), Mathf.RoundToInt(v[i].z * 2000f)); if (!ten.TryGetValue(k, out j)) { ten[k] = j = i; o[i] = i; } return id[i] = j; } int Z(int i) { while (o[i] != i) { o[i] = o[o[i]]; i = o[i]; } return i; }
        for (int i = 0; i < t.Length; i += 3) { int a = Z(Id(t[i])), b = Z(Id(t[i + 1])); o[b] = a; int c = Z(Id(t[i + 2])); o[c] = Z(a); } var w = new Dictionary<int, List<int>>(); foreach (int i in ten.Values) { int k = Z(i); if (!w.TryGetValue(k, out var l)) w[k] = l = new List<int>(); l.Add(i); } return w.Values.ToList();
    }
    public static string Liny(Scene s)
    {
        Katalog(); var mat = Konopie(); foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | liny").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | liny").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); int nr = 0, ob = 0, lin = 0, owi = 0, tylko = 0; long tr = 0; var spis = new Dictionary<string, Mesh>(); foreach (var f in Directory.GetFiles(R + "Modele/budowle", "*.glb")) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/')).OfType<Mesh>()) spis[Path.GetFileName(f) + ":" + m.name] = m;
        foreach (var mf in s.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MeshFilter>(true)).ToList())
        {
            var mr = mf.GetComponent<MeshRenderer>(); if (!mr || !mf.sharedMesh || !mr.sharedMaterials.Any(q => q && (q.name.StartsWith("bud_lina_") || q == mat))) continue; string sc = AssetDatabase.GetAssetPath(mf.sharedMesh); var m = mf.sharedMesh; if (sc.StartsWith(KA)) { if (!spis.TryGetValue(m.name, out m)) continue; } string na = sc.StartsWith(KA) ? mf.sharedMesh.name : Path.GetFileName(sc) + ":" + m.name; var ms = mr.sharedMaterials; int si = Array.FindIndex(ms, q => q && (q.name.StartsWith("bud_lina_") || q == mat)); if (si < 0 || si >= m.subMeshCount) continue; string ln = mf.name.ToLowerInvariant();
            if (ln.StartsWith("stopnie_")) continue;      /* te mają własne poręcze po obu stronach, od dołu do samej góry: Porecze() */
            if (!(ln.Contains("schody") || ln.Contains("stopnie") || ln.Contains("widok") || ln.Contains("kladka"))) { ms[si] = mat; mr.sharedMaterials = ms; tylko++; continue; }
            var v = m.vertices; if (!ln.EndsWith("_lod1") && !ln.EndsWith("_lod2"))
            {
                // słupki: wąskie i wysokie części drewna
                var sl = new List<(Vector3 sr, float r, float dol, float gora)>(); for (int i = 0; i < m.subMeshCount; i++) if (i != si) foreach (var c in Czesci(v, m.GetTriangles(i))) { var b = new Bounds(v[c[0]], Vector3.zero); foreach (int q in c) b.Encapsulate(v[q]); var t = mf.transform; float sy = b.size.y; if (sy > .5f && Mathf.Max(b.size.x, b.size.z) < .36f && sy > 2.4f * Mathf.Max(b.size.x, b.size.z)) sl.Add((b.center, Mathf.Max(b.extents.x, b.extents.z), b.min.y, b.max.y)); }
                var bl = new Siatka(); var da = new Siatka(); foreach (var c in Czesci(v, m.GetTriangles(si)))
                {
                    if (c.Count < 6) continue; int i0 = c[0]; foreach (int q in c) if ((v[q] - v[c[0]]).sqrMagnitude > (v[i0] - v[c[0]]).sqrMagnitude) i0 = q; int i1 = c[0]; foreach (int q in c) if ((v[q] - v[i0]).sqrMagnitude > (v[i1] - v[i0]).sqrMagnitude) i1 = q; Vector3 Sr(Vector3 k) { var w = Vector3.zero; int n = 0; foreach (int q in c) if ((v[q] - k).sqrMagnitude < .06f * .06f) { w += v[q]; n++; } return w / Mathf.Max(1, n); } Vector3 A = Sr(v[i0]), B = Sr(v[i1]); float L = Vector3.Distance(A, B); if (L < .45f || L > 16f) { continue; }
                    const float ro = .025f; (Vector3 sr, float r, float dol, float gora)? Slup(Vector3 e) { float naj = .34f; (Vector3, float, float, float)? w = null; foreach (var q in sl) { float d = new Vector2(q.sr.x - e.x, q.sr.z - e.z).magnitude; if (d < naj && e.y > q.dol - .1f && e.y < q.gora + .25f) { naj = d; w = q; } } return w; }
                    void Owin(ref Vector3 e, Siatka gdzie, bool dok) { var q = Slup(e); if (q == null) return; var w = q.Value; e = new Vector3(w.sr.x, Mathf.Min(e.y, w.gora - .11f), w.sr.z); float r = w.r * 1.12f + ro * .8f; var he = new List<Vector3>(); int kr2 = dok ? 44 : 14; for (int i = 0; i <= kr2; i++) { float f = i / (float)kr2, a = f * Mathf.PI * 2f * 2.35f; he.Add(e + new Vector3(Mathf.Cos(a) * r, (f - .5f) * .105f, Mathf.Sin(a) * r)); } Rura(gdzie, he, ro * .92f, dok); if (dok) owi++; }
                    Vector3 a1 = A, b1 = B; Owin(ref a1, bl, true); Owin(ref b1, bl, true); var a2 = A; var b2 = B; Owin(ref a2, da, false); Owin(ref b2, da, false); float zw = Mathf.Clamp(.05f * L + .02f, .04f, .34f); var os = new List<Vector3>(); int n0 = Mathf.Max(6, Mathf.CeilToInt(L / .2f)); for (int i = 0; i <= n0; i++) { float f = i / (float)n0; os.Add(Vector3.Lerp(a1, b1, f) + Vector3.down * (zw * 4f * f * (1f - f))); } Rura(bl, os, ro, true); Rura(da, os, ro, false); lin++;
                }
                if (bl.v.Count > 0) { var o = new GameObject("liny " + mf.name).transform; o.SetParent(kor, false); o.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); o.localScale = mf.transform.lossyScale; Renderer D(Siatka x, string n) { var g = new GameObject(n); g.transform.SetParent(o, false); var me = x.M("liny_" + nr + "_" + n); AssetDatabase.CreateAsset(me, AssetDatabase.GenerateUniqueAssetPath(KA + "liny_" + nr++ + ".asset")); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; tr += x.t.Count / 3; return r; } var r0 = D(bl, "blisko"); var r1 = D(da, "daleko"); var lg = o.gameObject.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.5f, new[] { r0 }), new LOD(.01f, new[] { r1 }) }); lg.RecalculateBounds(); float wi = lg.size * K; float Pr(float d) => Mathf.Clamp(wi / ((wi * .35f + d) * 1.1547f), .003f, .97f); float p0 = Pr(16f * K); lg.SetLODs(new[] { new LOD(p0, new[] { r0 }), new LOD(Mathf.Min(p0 - .01f, Pr(150f)), new[] { r1 }) }); ob++; }
            }
            var nm = Object.Instantiate(m); nm.name = na; nm.SetTriangles(new int[0], si); AssetDatabase.CreateAsset(nm, AssetDatabase.GenerateUniqueAssetPath(KA + "bez_lin_" + nr++ + ".asset")); mf.sharedMesh = nm; EditorUtility.SetDirty(mf);
        }
        string pore = Porecze(s, mat, spis, ref nr); return pore + " | lin " + lin + ", owinięć na słupkach " + owi + ", obiektów " + ob + ", tylko nowa barwa " + tylko + ", trójkątów " + tr / 1000 + " tys. | " + Stopnie(s);
    }
    // PORĘCZE Z LINY PO OBU STRONACH, OD PIERWSZEGO DO OSTATNIEGO STOPNIA (właściciel 28.12.2026, 18:40, zdjęcie: lina kończyła się w połowie schodów, a dziewięć schodów nie miało jej wcale).
    // Stare słupki i liny tych schodów znikają. Nowy słupek co ok. 1,3 m; tam, gdzie obok jest lita skała, słupka nie ma, a lina kończy się na ostatnim wolnym.
    static string Porecze(Scene s, Material mat, Dictionary<string, Mesh> spis, ref int nr)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | poręcze").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | poręcze").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); Physics.SyncTransforms(); int sch = 0, slup = 0, skala = 0, lin = 0; float razem = 0f; var ph = s.GetPhysicsScene(); var tr = new RaycastHit[32];
        foreach (var mf in s.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MeshFilter>(true)).Where(x => x.name.StartsWith("stopnie_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            var mr = mf.GetComponent<MeshRenderer>(); if (!mr || !mf.sharedMesh) continue; string sc = AssetDatabase.GetAssetPath(mf.sharedMesh); var m = mf.sharedMesh; if (sc.StartsWith(KA)) { if (!spis.TryGetValue(m.name, out m)) continue; } string na = sc.StartsWith(KA) ? mf.sharedMesh.name : Path.GetFileName(sc) + ":" + m.name; var ms = mr.sharedMaterials; var v = m.vertices; var T = mf.transform;
            // siatka bez starych lin i słupków; przy okazji belki stopni
            var nm = Object.Instantiate(m); nm.name = na; bool zm = false; var belki = new List<(Vector3 a, Vector3 b)>(); Material drewno = null; for (int i = 0; i < m.subMeshCount && i < ms.Length; i++)
            {
                if (ms[i] && (ms[i].name.StartsWith("bud_lina_") || ms[i] == mat)) { nm.SetTriangles(new int[0], i); zm = true; continue; } if (ms[i] && ms[i].name.Contains("drewno")) drewno = ms[i]; var tj = m.GetTriangles(i); var zly = new HashSet<int>(); foreach (var c in Czesci(v, tj))
                {
                    var b = new Bounds(v[c[0]], Vector3.zero); foreach (int q in c) b.Encapsulate(v[q]); float sz = Mathf.Max(b.size.x, b.size.z), sy = b.size.y; if (sy > .5f && sz < .36f && sy > 2.4f * sz) { foreach (int q in c) zly.Add(q); continue; }
                    if (ms[i] != null && ms[i].name.Contains("drewno") && sz > .7f && sy < .6f) { int i0 = c[0], i1 = c[0]; foreach (int q in c) if ((v[q] - v[c[0]]).sqrMagnitude > (v[i0] - v[c[0]]).sqrMagnitude) i0 = q; foreach (int q in c) if ((v[q] - v[i0]).sqrMagnitude > (v[i1] - v[i0]).sqrMagnitude) i1 = q; belki.Add((T.TransformPoint(v[i0]), T.TransformPoint(v[i1]))); }
                }
                if (zly.Count > 0) { var pk = new HashSet<Vector3Int>(); Vector3Int Kl(Vector3 q) => new Vector3Int(Mathf.RoundToInt(q.x * 2000f), Mathf.RoundToInt(q.y * 2000f), Mathf.RoundToInt(q.z * 2000f)); foreach (int q in zly) pk.Add(Kl(v[q])); var nt = new List<int>(); for (int k = 0; k < tj.Length; k += 3) { if (pk.Contains(Kl(v[tj[k]])) && pk.Contains(Kl(v[tj[k + 1]])) && pk.Contains(Kl(v[tj[k + 2]]))) continue; nt.Add(tj[k]); nt.Add(tj[k + 1]); nt.Add(tj[k + 2]); } nm.SetTriangles(nt, i); zm = true; }
            }
            if (zm) { AssetDatabase.CreateAsset(nm, AssetDatabase.GenerateUniqueAssetPath(KA + "bez_lin_" + nr++ + ".asset")); mf.sharedMesh = nm; EditorUtility.SetDirty(mf); } else Object.DestroyImmediate(nm);
            string ln = mf.name.ToLowerInvariant(); if (ln.EndsWith("_lod1") || ln.EndsWith("_lod2") || ln.EndsWith("_lod3") || belki.Count < 4 || !drewno) continue;
            // belki od najniższej w górę, jedna po drugiej; lewa i prawa krawędź schodów
            var li = belki.Select(b => (sr: (b.a + b.b) * .5f, os: b.b - b.a)).OrderBy(b => b.sr.y).ToList(); var kol = new List<(Vector3 sr, Vector3 os)> { li[0] }; li.RemoveAt(0); while (li.Count > 0) { var o = kol[kol.Count - 1].sr; int j = 0; float nj = 1e9f; for (int i = 0; i < li.Count; i++) { var d = li[i].sr - o; float w = new Vector2(d.x, d.z).magnitude + Mathf.Abs(d.y) * .6f + (d.y < -.25f ? 3f : 0f); if (w < nj) { nj = w; j = i; } } if (nj < 3.4f * K) kol.Add(li[j]); li.RemoveAt(j); } if (kol.Count < 4) continue; sch++;
            var ds = new Siatka(); var bl = new Siatka(); var da = new Siatka(); var los = new System.Random(ln.GetHashCode()); float Lo() => (float)los.NextDouble();
            for (int bok = -1; bok <= 1; bok += 2)
            {
                var kr = new List<Vector3>(); for (int i = 0; i < kol.Count; i++) { var k = kol[Mathf.Min(i + 1, kol.Count - 1)].sr - kol[Mathf.Max(i - 1, 0)].sr; k.y = 0f; k.Normalize(); var pr = Vector3.Cross(Vector3.up, k); var o = kol[i].os; o.y = 0f; float pol = Mathf.Clamp(o.magnitude * .5f, .5f * K, 1.3f * K); kr.Add(kol[i].sr + pr * (bok * (pol + .10f * K))); }
                // słupki w równych odstępach wzdłuż krawędzi
                float dl = 0f; for (int i = 1; i < kr.Count; i++) dl += Vector3.Distance(kr[i], kr[i - 1]); int n = Mathf.Max(1, Mathf.RoundToInt(dl / (1.35f * K))); razem += dl; (Vector3 p, Vector3 k) W(float d) { for (int i = 1; i < kr.Count; i++) { float e = Vector3.Distance(kr[i], kr[i - 1]); if (d <= e || i == kr.Count - 1) return (Vector3.LerpUnclamped(kr[i - 1], kr[i], e < 1e-4f ? 0f : Mathf.Min(d / e, 1f)), kr[i] - kr[i - 1]); d -= e; } return (kr[0], Vector3.forward); }
                Vector3? pop = null; for (int i = 0; i <= n; i++)
                {
                    var (p, k) = W(dl * i / n); k.y = 0f; k.Normalize(); var od = Vector3.Cross(Vector3.up, k) * -bok; var we = p + od * (.55f * K) + Vector3.up * (.75f * K); bool Skala(Vector3 a, Vector3 d, float ile) { int q = ph.Raycast(a, d, tr, ile, ~0, QueryTriggerInteraction.Ignore); for (int w = 0; w < q; w++) if (!(tr[w].collider is TerrainCollider) && !tr[w].collider.name.Contains("stopnie")) return true; return false; }
                    if (Skala(we, -od, .72f * K) || Skala(we + Vector3.up * .35f * K, -od, .72f * K)) { skala++; pop = null; continue; }
                    float gr = p.y; { int q = ph.Raycast(p + Vector3.up * 1.6f * K, Vector3.down, tr, 4f * K, ~0, QueryTriggerInteraction.Ignore); float nj = -1e9f; for (int w = 0; w < q; w++) if (tr[w].point.y > nj) nj = tr[w].point.y; if (nj > -1e8f) gr = nj; } float dol = Mathf.Min(gr, p.y) - .30f * K, gora = Mathf.Max(p.y + 1.02f * K, gr + .80f * K); if (gora - gr > 2.2f * K) { dol = p.y - .5f * K; }
                    float ro = (.058f + .016f * Lo()) * K; var prz = new Vector3((Lo() - .5f) * .07f, 0f, (Lo() - .5f) * .07f) * K; Slupek(ds, new Vector3(p.x, dol, p.z), new Vector3(p.x, gora, p.z) + prz, ro, Lo()); slup++;
                    var e0 = new Vector3(p.x, gora - .13f * K, p.z) + prz * .9f; var he = new List<Vector3>(); for (int q = 0; q <= 40; q++) { float f = q / 40f, a = f * Mathf.PI * 2f * 2.35f; he.Add(e0 + new Vector3(Mathf.Cos(a) * (ro + .024f * K), (f - .5f) * .12f * K, Mathf.Sin(a) * (ro + .024f * K))); } Rura(bl, he, .026f * K, true); if (pop.HasValue) { var A = pop.Value; float L = Vector3.Distance(A, e0), zw = Mathf.Clamp(.07f * L, .05f, .24f) * (.8f + .4f * Lo()); var os = new List<Vector3>(); for (int q = 0; q <= 10; q++) { float f = q / 10f; os.Add(Vector3.Lerp(A, e0, f) + Vector3.down * (zw * 4f * f * (1f - f))); } Rura(bl, os, .027f * K, true); Rura(da, os, .027f * K, false); lin++; } pop = e0;
                }
            }
            if (ds.v.Count == 0) continue; var g0 = new GameObject("poręcz " + mf.name).transform; g0.SetParent(kor, false); Renderer D(Siatka x, string n, Material q) { var o = x.v[0]; var g = new GameObject(n); g.transform.SetParent(g0, false); g.transform.position = o; for (int i = 0; i < x.v.Count; i++) x.v[i] -= o; var me = x.M("porecz_" + n); AssetDatabase.CreateAsset(me, AssetDatabase.GenerateUniqueAssetPath(KA + "porecz_" + n + "_" + sch + ".asset")); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = q; return r; }
            var rs = D(ds, "slupki", drewno); var lod0 = new List<Renderer> { rs }; var lod1 = new List<Renderer> { rs }; if (bl.v.Count > 0) lod0.Add(D(bl, "lina", mat)); if (da.v.Count > 0) lod1.Add(D(da, "lina_dal", mat)); var lg = g0.gameObject.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.5f, lod0.ToArray()), new LOD(.01f, lod1.ToArray()) }); lg.RecalculateBounds(); float wi = lg.size; float Pr(float d) => Mathf.Clamp(wi / ((wi * .35f + d) * 1.1547f), .003f, .97f); float p0 = Pr(18f * K); lg.SetLODs(new[] { new LOD(p0, lod0.ToArray()), new LOD(Mathf.Min(p0 - .01f, Pr(150f)), lod1.ToArray()) });
        }
        return "poręcze: schodów " + sch + ", słupków " + slup + ", odcinków liny " + lin + ", w skale pominiętych " + skala + ", razem " + (razem / K).ToString("F0") + " m";
    }
    // słupek z okrągłego drewna: lekko zwężony, z ociosaną głową
    static void Slupek(Siatka s, Vector3 a, Vector3 b, float r, float los)
    {
        const int kol = 9; var k = (b - a).normalized; var bo = Vector3.Cross(k, Vector3.forward).normalized; var dr = Vector3.Cross(k, bo); float H = Vector3.Distance(a, b); var pr = new[] { (0f, 1.12f), (.5f, 1f), (1f - .05f / H, .93f), (1f - .015f / H, .74f), (1f, .30f) }; int b0 = s.v.Count; for (int i = 0; i < pr.Length; i++) for (int j = 0; j <= kol; j++) { float f = j / (float)kol, x = f * 2f * Mathf.PI; var q = bo * Mathf.Cos(x) + dr * Mathf.Sin(x); float ne = 1f + .07f * Mathf.Sin(x * 3f + los * 20f); s.v.Add(Vector3.Lerp(a, b, pr[i].Item1) + q * (r * pr[i].Item2 * ne)); s.n.Add(i >= 3 ? (q * .5f + k).normalized : q); s.u.Add(new Vector2(f * .45f + los, pr[i].Item1 * H * .8f)); }
        for (int i = 0; i + 1 < pr.Length; i++) for (int j = 0; j < kol; j++) { int A = b0 + i * (kol + 1) + j, B = A + 1, C = A + kol + 1, D = C + 1; s.t.Add(A); s.t.Add(B); s.t.Add(C); s.t.Add(B); s.t.Add(D); s.t.Add(C); }
    }
    // dwa stopnie na podest domku strażnika i kamień przed ruinami: bez nich trzeba było podskoczyć
    static string Stopnie(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | dodatkowe stopnie").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | dodatkowe stopnie").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); kor.position = Poz; kor.localScale = Vector3.one * K; Material M(string f, params string[] n) => n.Select(q => BraxWyspaWyglad.Budowlany(R + "Modele/budowle/" + f, q)).FirstOrDefault(q => q); var de = M("3_sawanna_i_las.glb", "deska", "drewno", "bal"); var ka = M("4_dzungla_i_gory.glb", "kamien_stary", "kamien");
        void Klocek(string n, Vector3 p, Vector3 roz, float yaw, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(kor, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = roz; g.GetComponent<MeshRenderer>().sharedMaterial = m; g.isStatic = true; }
        // krawędź podestu biegnie (-0,5; 0,866), na zewnątrz (-0,866; -0,5)
        var na = new Vector3(-.866f, 0f, -.5f); float y = Mathf.Atan2(-.5f, .866f) * Mathf.Rad2Deg; var sr = new Vector3(-197.67f, 0f, -144.31f); Klocek("stopień górny", sr + na * .17f + Vector3.up * 15.96f, new Vector3(.36f, .26f, 1.9f), y, de); Klocek("stopień dolny", sr + na * .50f + Vector3.up * 15.80f, new Vector3(.36f, .24f, 2f), y, de); Klocek("kamień przed ruinami", new Vector3(122.15f, 30.16f, 322.44f), new Vector3(2.1f, .30f, .56f), 3f, ka); return "stopnie: 3";
    }
}
