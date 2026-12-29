// STARY RYNEK I BARTODZIEJE OD WYKONAWCY (właściciel 27.12, 00:16–00:27: „wrzuć mnie tam, żebym poprawki mógł mu wysłać”). Paczka leży w BRAXHORN\paczki\miasto-r1, modele zostają takie, jak je oddał.
// Pilot: r1 tekstury → r1 modele → r1 scena → r1 gra → r1 graj; w grze r1 rynek | r1 bartodzieje. Bez lasu dookoła, stadionu, wież i syntetycznego komentatora.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxMiastoR1
{
    const string R = "Assets/R1/", SO = R + "R1_Osiedle.unity", SG = R + "R1_Gra.unity"; const float K = 1.2944f; static readonly Vector3 Poz = new Vector3(0f, 0f, 6000f);
    static string Zr => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki", "miasto-r1", "Assets", "R1"));
    static Vector3 W(Vector3 m) => Poz + m * K;

    // wszystko, co wykonawca oddał w próbce i ustawkach, i po kilka zwykłych miejsc z obu dzielnic; „+” znaczy środek
    const string Trasa = "Studzienka,kamienica_414,kamienica_415,pierzeja_pn_sr5,pierzeja_pn_sr7,+lokale_Rynek_5_i_7,SR8_Ogrodek_21_polnoc,SR8_Ogrodek_22_polnoc,SR8_Ogrodek_23_polnoc,SR8_Ogrodek_24_polnoc,SR8_Zielen_i_miejsca_w_sloncu,teren_plac_chroniony,podworko_32a,Sklodowskiej_32a,+Sklodowskiej_32a,Sklodowskiej_30a,+Sklodowskiej_30a,ustawka_garaze,ustawka_polana,lipa_1,lipa_5";
    public static string Krok(string co)
    {
        if (co == "obchod") { if (!Application.isPlaying) return "najpierw graj"; var o = new GameObject("obchód").AddComponent<BraxR1Obchod>(); o.lista = Trasa; o.katalog = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot")); return "idę po dzielnicach"; }
        if (co == "trasa") { if (!Application.isPlaying) return "najpierw graj"; var o = new GameObject("obchód R1").AddComponent<BraxWyspaObchod>(); o.plik = "trasa_r1.txt"; o.nazwa = "R1"; o.katalog = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot")); return "idę po dzielnicach"; }
        if (co == "stan") return Application.isPlaying ? BraxR1Obchod.Stan : "gra nie chodzi";
        if (co == "rynek" || co == "bartodzieje") return Idz(co);
        if (co == "wieze:0" || co == "wieze:1") { int n = 0; for (int i = 0; i < SceneManager.sceneCount; i++) { var sc = SceneManager.GetSceneAt(i); if (sc.path == SW) foreach (var g in sc.GetRootGameObjects()) { g.SetActive(co.EndsWith("1")); n++; } } return "korzeni " + n; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop";
        if (co.StartsWith("fontanna:")) return BraxParkWiez.Chwila(float.Parse(co.Substring(9), CultureInfo.InvariantCulture)); if (co.StartsWith("wieze")) return Wieze(co);
        switch (co) { case "tekstury": return Tekstury(); case "modele": return Modele(); case "scena": return Scena(); case "nakladka": return Nakladka(); case "zielen": { var sz = EditorSceneManager.OpenScene(SO, OpenSceneMode.Single); string w = BraxR1Rosliny.Zrob(sz, Poz, K); EditorSceneManager.SaveScene(sz); return w; } case "gra": return Gra(); case "graj": return Graj(); default: return "tekstur " + Ile("*.jpg") + "+" + Ile("*.png") + ", modeli " + Ile("*.glb") + ", scena " + File.Exists(SO) + ", gra " + File.Exists(SG); }
    }
    static int Ile(string w) => Directory.Exists(R) ? Directory.GetFiles(R, w, SearchOption.AllDirectories).Length : 0;

    // ---------------- wieżowce z R1 (właściciel 28.12.2026, 16:30–16:31: „wszystkie takie wieżowce powstawiać”, „park tych wieżowców, żeby koło siebie stały”) ----------------
    // Pilot: r1 wieze-tekstury → r1 wieze-modele → r1 wieze-scena. Miejsca: pilot/wieze_plan.txt, pierwsza linia: środek dzielnicy w świecie i obrót (x y z obrót), dalej: nazwa x z obrót (metry od środka).
    static bool wieze; const string SW = R + "R1_Wieze.unity";
    static string Wieze(string co)
    {
        wieze = true; try { if (co == "wieze-tekstury") return Tekstury(); if (co == "wieze-modele") return Modele(); if (co != "wieze-scena") return "nie znam " + co; } finally { wieze = false; }
        AssetDatabase.DeleteAsset(R + "_wieze_siatki"); string pl = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "wieze_plan.txt")); if (!File.Exists(pl)) return "nie ma pilot/wieze_plan.txt"; var li = File.ReadAllLines(pl).Select(x => x.Trim()).Where(x => x.Length > 0 && x[0] != '#').Select(x => x.Split(' ')).ToList(); float F(string x) => float.Parse(x, CultureInfo.InvariantCulture); wzory.Clear(); wspolne.Clear(); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kor = new GameObject("Dzielnica wieżowców").transform; kor.position = new Vector3(F(li[0][0]), F(li[0][1]), F(li[0][2])); kor.rotation = Quaternion.Euler(0f, F(li[0][3]), 0f); kor.localScale = Vector3.one * K; var op = new List<string>(); int kol = 0, lz = 0;
        foreach (var c in li.Skip(1))
        {
            var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + c[0] + "/" + c[0] + ".glb"); if (!z) { op.Add("BRAK " + c[0]); continue; } var g = Object.Instantiate(z, kor); g.name = c[0]; g.transform.localPosition = new Vector3(F(c[1]), 0f, F(c[2])); g.transform.localRotation = Quaternion.Euler(0f, F(c[3]), 0f); kol += Kolizje(g.transform); long razem = Tr(g.transform), wn = 0; Lody(g.transform, 9f, 22f, 60f); string cz = "";
            foreach (var q in g.transform.Cast<Transform>().ToList()) { cz += q.name + " "; if (Sciany(q.name)) { var (sc, sr) = Dalej(q, Obrys(g.transform)); lz += sc; wn += sr; continue; } if (q.GetComponentInChildren<LODGroup>(true) || Poz_LOD.IsMatch(q.name)) continue; long n = Tr(q); if (n < 300) continue; Zasieg(q, q.name.StartsWith("postac") ? 60f : 70f); wn += n; } op.Add(c[0] + " " + razem / 1000 + "k, w środku " + wn / 1000 + "k, części: " + (cz.Length > 160 ? cz.Substring(0, 160) : cz));
        }
        foreach (var r in kor.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = Wspolny(m[i]); r.sharedMaterials = m; } string park = BraxParkWiez.Zrob(kor, K); EditorSceneManager.SaveScene(s, SW); AssetDatabase.SaveAssets(); return park + " | ścian w częściach mieszanych " + lz + " | wieżowców " + (li.Count - 1) + ", kolizji " + kol + ", materiałów " + wspolne.Count + " → " + wzory.Count + " | " + string.Join(" | ", op);
    }

    // Ściany wież muszą być widać z każdej odległości (29.12, 17:39: biała wieża z 300 j. świeciła środkiem). Wykonawca trzyma je w częściach „Wieza_…”, „W10_C5U12”, „MUZEUM”, a nie tylko w „bryla”.
    static bool Sciany(string n) => Skorupa(n) || n.StartsWith("Wieza_") || n.StartsWith("SZKLO") || n.StartsWith("RING") || n == "MUZEUM" || System.Text.RegularExpressions.Regex.IsMatch(n, "^W[0-9]+_C5U");
    // W tych częściach obok ścian leżą też meble, rośliny i sprzęt. Ściana to coś wysokiego na ponad jedną trzecią wieży albo dużego i przy samym brzegu bryły; reszta jest wnętrzem i znika 70 m za ścianą.
    // Automatycznego upraszczania (Unity Mesh LOD) tu nie używać: 29.12, 18:09, podarło elewacje w długie trójkąty, okna to za dużo osobnych płaskich kawałków.
    static (int, long) Dalej(Transform t, Bounds cala)
    {
        int n = 0; long wn = 0; var srodek = new List<Renderer>(); bool ma = t.GetComponentInChildren<LODGroup>(true);
        foreach (var f in t.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = f.sharedMesh; var r = f.GetComponent<MeshRenderer>(); if (!m || !r) continue; var b = r.bounds; float br = 1.2f * K, naj = Mathf.Max(b.size.x, b.size.y, b.size.z); bool brzeg = b.min.x < cala.min.x + br || b.max.x > cala.max.x - br || b.min.z < cala.min.z + br || b.max.z > cala.max.z - br;
            if (!Skorupa(t.name) && !(b.size.y > cala.size.y * .35f || brzeg && naj > 4f * K || b.min.y > cala.max.y - 14f * K && naj > 4f * K)) { if (!f.GetComponentInParent<LODGroup>()) { srodek.Add(r); wn += Tr(m); } continue; }
            n++;
        }
        if (srodek.Count > 0 && !ma) { var g = t.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(.5f, srodek.ToArray()) }); g.RecalculateBounds(); g.SetLODs(new[] { new LOD(Wys(g, 70f), srodek.ToArray()) }); } return (n, wn);
    }

    // ---------------- pliki ----------------
    static List<string> Pliki()
    {
        if (wieze) return Directory.GetDirectories(Zr).Where(k => Path.GetFileName(k).StartsWith("Wieza_") || Path.GetFileName(k).StartsWith("Muzeum")).SelectMany(k => Directory.GetFiles(k, "*.glb", SearchOption.AllDirectories)).ToList();
        var l = new List<string>(); foreach (var k in new[] { "Stary_Rynek", "Bartodzieje", "Teren_i_las/teren", "Teren_i_las/_wzory/zapora", "Teren_i_las/_wzory/blok_betonowy" }) if (Directory.Exists(Path.Combine(Zr, k))) l.AddRange(Directory.GetFiles(Path.Combine(Zr, k), "*.glb", SearchOption.AllDirectories)); return l;
    }
    [Serializable] class GTex { public int index = -1; } [Serializable] class GPbr { public GTex baseColorTexture = new GTex(), metallicRoughnessTexture = new GTex(); } [Serializable] class GMat { public string alphaMode; public GPbr pbrMetallicRoughness = new GPbr(); public GTex normalTexture = new GTex(), occlusionTexture = new GTex(), emissiveTexture = new GTex(); }
    [Serializable] class GZr { public int source = -1; } [Serializable] class GObr { public string uri; } [Serializable] class GPlik { public GMat[] materials; public GZr[] textures; public GObr[] images; }
    static GPlik Naglowek(string f) { using (var b = new BinaryReader(File.OpenRead(f))) { b.ReadBytes(12); int n = b.ReadInt32(); b.ReadInt32(); return JsonUtility.FromJson<GPlik>(Encoding.UTF8.GetString(b.ReadBytes(n))); } }
    static string Tekstury()
    {
        if (!Directory.Exists(Zr)) return "nie ma paczki " + Zr; var pr = JsonUtility.FromJson<GPlik>("{\"materials\":[{\"alphaMode\":\"MASK\",\"pbrMetallicRoughness\":{}}]}"); if (pr.materials[0].normalTexture == null || pr.materials[0].normalTexture.index != -1 || pr.materials[0].pbrMetallicRoughness.baseColorTexture.index != -1) return "czytanie materiałów myli brak tekstury z teksturą 0";
        var uz = new Dictionary<string, int>(); /* 1 barwa, 2 normalna, 4 dane, 8 wycinana */ int maks = 0; foreach (var f in Pliki())
        {
            var g = Naglowek(f); if (g?.materials == null || g.textures == null || g.images == null) continue; maks++;
            void U(GTex t, int r) { if (t == null || t.index < 0 || t.index >= g.textures.Length) return; int s = g.textures[t.index].source; if (s < 0 || s >= g.images.Length || string.IsNullOrEmpty(g.images[s].uri)) return; string n = Path.GetFileName(Uri.UnescapeDataString(g.images[s].uri)); uz[n] = (uz.TryGetValue(n, out int j) ? j : 0) | r; }
            foreach (var m in g.materials) { U(m.pbrMetallicRoughness?.baseColorTexture, m.alphaMode == "MASK" ? 9 : 1); U(m.emissiveTexture, 1); U(m.normalTexture, 2); U(m.pbrMetallicRoughness?.metallicRoughnessTexture, 4); U(m.occlusionTexture, 4); }
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect();
        Directory.CreateDirectory(R + "_tekstury"); int brak = 0, no = 0, da = 0; long b = 0; foreach (var u in uz)
        {
            string z = Path.Combine(Zr, "_tekstury", u.Key), c = R + "_tekstury/" + u.Key; if (!File.Exists(z)) { brak++; continue; } if (!File.Exists(c)) { File.Copy(z, c); b += new FileInfo(c).Length; }
            int ro = (u.Value & 1) != 0 ? 1 : (u.Value & 2) != 0 ? 2 : 4; if (ro == 2) no++; if (ro == 4) da++; if (!File.Exists(c + ".meta")) File.WriteAllText(c + ".meta", Meta("R1/" + u.Key, ro, (u.Value & 8) != 0));
        }
        var t0 = DateTime.Now; Wczytaj(); return "z modeli " + maks + " tekstur " + uz.Count + " (normalnych " + no + ", danych " + da + ", brak " + brak + "), " + (b >> 20) + " MB, wczytanie " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s";
    }
    internal static void Wczytaj()
    {
        var tr = EditorSettings.refreshImportMode; int il = AssetDatabase.DesiredWorkerCount; try { EditorSettings.refreshImportMode = AssetDatabase.RefreshImportMode.OutOfProcessPerQueue; AssetDatabase.DesiredWorkerCount = 3; AssetDatabase.Refresh(); } finally { EditorSettings.refreshImportMode = tr; AssetDatabase.DesiredWorkerCount = il; AssetDatabase.ForceToDesiredWorkerCount(); }
    }
    static string Guid(string n) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(Encoding.UTF8.GetBytes(n)).Select(x => x.ToString("x2"))); }
    internal static string Meta(string n, int ro, bool wycinana) => "fileFormatVersion: 2\nguid: " + Guid(n) + "\nTextureImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 13\n  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 1\n    sRGBTexture: " + (ro == 1 ? 1 : 0) + "\n    linearTexture: 0\n    fadeOut: 0\n    borderMipMap: 0\n    mipMapsPreserveCoverage: " + (wycinana ? 1 : 0) + "\n    alphaTestReferenceValue: 0.5\n    mipMapFadeDistanceStart: 1\n    mipMapFadeDistanceEnd: 3\n  bumpmap:\n    convertToNormalMap: 0\n    externalNormalMap: 0\n    heightScale: 0.25\n    normalMapFilter: 0\n    flipGreenChannel: 0\n  isReadable: 0\n  streamingMipmaps: 1\n  streamingMipmapsPriority: 0\n  textureFormat: 1\n  maxTextureSize: 2048\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 2\n    aniso: 8\n    mipBias: 0\n    wrapU: 0\n    wrapV: 0\n    wrapW: 0\n  nPOTScale: 1\n  compressionQuality: 50\n  spriteMode: 0\n  alphaUsage: 1\n  alphaIsTransparency: " + (wycinana ? 1 : 0) + "\n  textureType: " + (ro == 2 ? 1 : 0) + "\n  textureShape: 1\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    resizeAlgorithm: 0\n    textureFormat: -1\n    textureCompression: 1\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n";
    static string Modele()
    {
        if (Ile("*.jpg") < 5) return "najpierw r1 tekstury"; int n = 0; long b = 0; foreach (var f in Pliki()) { string c = R + f.Substring(Zr.Length + 1).Replace('\\', '/'); if (File.Exists(c)) continue; Directory.CreateDirectory(Path.GetDirectoryName(c)); File.Copy(f, c); n++; b += new FileInfo(c).Length; }
        foreach (var p in new[] { "plan_ustawienia.json", "miejsca_na_misje.json", "SPIS.csv", "CZYTAJ_NAJPIERW.md" }) if (File.Exists(Path.Combine(Zr, p)) && !File.Exists(R + p)) File.Copy(Path.Combine(Zr, p), R + p);
        var t0 = DateTime.Now; Wczytaj(); int zle = Pliki().Count(f => !AssetDatabase.LoadAssetAtPath<GameObject>(R + f.Substring(Zr.Length + 1).Replace('\\', '/'))); EditorUtility.UnloadUnusedAssetsImmediate(); return "modeli " + n + ", " + (b >> 20) + " MB, wczytanie " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s, niewczytanych " + zle;
    }

    // poprawione rzeczy wykonawcy (właściciel, 27.12, 22:13–22:24: „wgrałeś te poprawione?”): próbka i ustawki idą na wierzch pierwszej paczki, te same nazwy plików
    static string Nakladka()
    {
        var co = new Dictionary<string, string>(); foreach (var pk in Directory.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki", "miasto-r1-realizm", "Assets", "R1"))) ? new[] { "miasto-r1-realizm" } : new[] { "miasto-r1-probka", "miasto-r1-ustawki" }) { string z = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki", pk, "Assets", "R1")); if (!Directory.Exists(z)) return "nie ma paczki " + z; foreach (var f in Directory.GetFiles(z, "*", SearchOption.AllDirectories)) { string w = f.Substring(z.Length + 1).Replace('\\', '/'); if (!w.Contains("~") && (!w.Contains('/') || w.StartsWith("Stary_Rynek/") || w.StartsWith("Bartodzieje/") || w.StartsWith("Teren_i_las/") || w.StartsWith("_tekstury/"))) co[w] = f; } }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var uz = new Dictionary<string, int>(); foreach (var f in co.Where(q => q.Key.EndsWith(".glb")).Select(q => q.Value))
        {
            var g = Naglowek(f); if (g?.materials == null || g.textures == null || g.images == null) continue; void U(GTex t, int r) { if (t == null || t.index < 0 || t.index >= g.textures.Length) return; int s = g.textures[t.index].source; if (s < 0 || s >= g.images.Length || string.IsNullOrEmpty(g.images[s].uri)) return; string n = Path.GetFileName(Uri.UnescapeDataString(g.images[s].uri)); uz[n] = (uz.TryGetValue(n, out int j) ? j : 0) | r; }
            foreach (var m in g.materials) { U(m.pbrMetallicRoughness?.baseColorTexture, m.alphaMode == "MASK" ? 9 : 1); U(m.emissiveTexture, 1); U(m.normalTexture, 2); U(m.pbrMetallicRoughness?.metallicRoughnessTexture, 4); U(m.occlusionTexture, 4); }
        }
        foreach (var k in co.Keys.Where(k => k.StartsWith("_tekstury/") && !uz.ContainsKey(k.Substring(10))).ToList()) co.Remove(k); int n1 = 0, brak = 0; long b = 0; foreach (var u in uz) { string c = R + "_tekstury/" + u.Key; if (File.Exists(c)) { if (!co.ContainsKey("_tekstury/" + u.Key)) continue; } else if (!co.ContainsKey("_tekstury/" + u.Key)) { string st = Path.Combine(Zr, "_tekstury", u.Key); if (File.Exists(st)) File.Copy(st, c); else { brak++; continue; } } if (!File.Exists(c + ".meta")) File.WriteAllText(c + ".meta", Meta("R1/" + u.Key, (u.Value & 1) != 0 ? 1 : (u.Value & 2) != 0 ? 2 : 4, (u.Value & 8) != 0)); }
        foreach (var q in co) { string c = R + q.Key; var i = new FileInfo(q.Value); if (File.Exists(c) && new FileInfo(c).Length == i.Length && File.GetLastWriteTimeUtc(c) == i.LastWriteTimeUtc) continue; Directory.CreateDirectory(Path.GetDirectoryName(c)); File.Copy(q.Value, c, true); n1++; b += i.Length; }
        string sw = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "r1_swiatla.txt")); if (File.Exists(sw)) File.Copy(sw, R + "swiatla.txt", true);
        var t0 = DateTime.Now; Wczytaj(); int zle = co.Keys.Count(k => k.EndsWith(".glb") && !AssetDatabase.LoadAssetAtPath<GameObject>(R + k)); EditorUtility.UnloadUnusedAssetsImmediate(); return "plików " + n1 + ", " + (b >> 20) + " MB, brak tekstur " + brak + ", niewczytanych modeli " + zle + ", wczytanie " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s";
    }
    [Serializable] class PLipa { public string wzor; public float[] pozycja; public float obrot_y, skala = 1f; } [Serializable] class PLipy { public PLipa[] lista; } [Serializable] class PDod { public Ob[] nowe_obiekty; public PLipy lipy; }
    static readonly System.Text.RegularExpressions.Regex Poz_LOD = new System.Text.RegularExpressions.Regex("^(.*)_LOD([0-3])$");
    // wnętrza i lipy mają w pliku po kilka dokładności naraz: rysuje się zawsze tylko jedna
    static int Lody(Transform t, params float[] m)
    {
        var gr = t.GetComponentsInChildren<Transform>(true).Select(q => (q, w: Poz_LOD.Match(q.name))).Where(q => q.w.Success).GroupBy(q => (q.q.parent, q.w.Groups[1].Value)).Where(g => g.Count() > 1).ToList(); foreach (var g in gr)
        {
            var o = new GameObject("lod | " + g.Key.Value); o.transform.SetParent(g.Key.parent, false); var l = o.AddComponent<LODGroup>(); var rs = g.OrderBy(q => q.w.Groups[2].Value).Select(q => q.q.GetComponentsInChildren<Renderer>(true)).Where(q => q.Length > 0).ToList(); if (rs.Count < 2) { Object.DestroyImmediate(o); continue; }
            l.SetLODs(rs.Select((r, i) => new LOD(.9f / (i + 1), r)).ToArray()); l.RecalculateBounds(); float pop = 1f; var ls = new LOD[rs.Count]; for (int i = 0; i < rs.Count; i++) { pop = Mathf.Min(pop - .003f, Wys(l, m[Mathf.Min(i + m.Length - rs.Count < 0 ? i : i == rs.Count - 1 ? m.Length - 1 : i, m.Length - 1)])); ls[i] = new LOD(Mathf.Max(.001f, pop), rs[i]); } l.SetLODs(ls);
        }
        return gr.Count;
    }

    // ---------------- ustawienie ----------------
    [Serializable] class Ob { public string nazwa, plik; public float[] pozycja; public float obrot_y; } [Serializable] class Plan { public Ob[] obiekty; }
    static readonly Dictionary<string, Material> wzory = new Dictionary<string, Material>(); static readonly Dictionary<Material, Material> wspolne = new Dictionary<Material, Material>();
    // te same materiały powtarzają się w setkach plików: jeden wspólny na każdy wygląd, żeby karta rysowała je razem
    static Material Wspolny(Material m)
    {
        if (!m) return m; if (wspolne.TryGetValue(m, out var w)) return w; var s = m.shader; var b = new StringBuilder(s.name).Append('|').Append(m.renderQueue).Append('|').Append(string.Join(",", m.shaderKeywords.OrderBy(x => x)));
        for (int i = 0; i < s.GetPropertyCount(); i++) { int n = s.GetPropertyNameId(i); b.Append('|'); switch (s.GetPropertyType(i)) { case ShaderPropertyType.Color: b.Append(m.GetColor(n).ToString("F3")); break; case ShaderPropertyType.Vector: b.Append(m.GetVector(n).ToString("F3")); break; case ShaderPropertyType.Texture: var t = m.GetTexture(n); b.Append(t ? AssetDatabase.GetAssetPath(t) + ":" + t.name : "-").Append(m.GetTextureScale(n).ToString("F3")).Append(m.GetTextureOffset(n).ToString("F3")); break; case ShaderPropertyType.Int: b.Append(m.GetInteger(n)); break; default: b.Append(m.GetFloat(n).ToString("F4", CultureInfo.InvariantCulture)); break; } }
        string k = b.ToString(); if (!wzory.TryGetValue(k, out w)) wzory[k] = w = m; return wspolne[m] = w;
    }
    static long Tr(Mesh m) { long n = 0; if (m) for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; return n; }
    static long Tr(Transform t) => t.GetComponentsInChildren<MeshFilter>(true).Sum(x => Tr(x.sharedMesh));
    static Bounds Obrys(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return new Bounds(t.position, Vector3.zero); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
    // obiekt widać z „metry” od jego brzegu, dalej karta go nie liczy
    public static void Zasieg(Transform t, float metry)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0 || t.GetComponent<LODGroup>()) return; var g = t.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(.5f, rs) }); g.RecalculateBounds(); g.SetLODs(new[] { new LOD(Wys(g, metry), rs) });
    }
    static float Wys(LODGroup g, float metry) { float s = g.size * Mathf.Abs(g.transform.lossyScale.y); return Mathf.Clamp(s / ((s * .5f + metry * K) * 1.1547f) * Mathf.Max(.1f, QualitySettings.lodBias), .002f, .985f); }
    static bool Skorupa(string n) { n = n.ToLowerInvariant(); return n.Contains("bryla") || n.StartsWith("szklo") || n.StartsWith("szyld") || n.StartsWith("woda") || n.StartsWith("drzwi_") || n.Contains("witryn") || n.Contains("elewac") || n.Contains("dach") || n.Contains("balkon") || n.Contains("ulic") || n.Contains("chodnik"); }
    static readonly string[] BezKolizji = { "postac", "szyld", "napis", "plakat", "woda", "linie", "lisc", "trawa", "kwiat", "roslin", "zielen", "firan", "kabel", "neon", "naklejk", "swiatl", "girland", "nakladka", "kaluza", "pranie", "emit_", "miejsce_" };
    static bool DalszyLod(Transform q, Transform kon) { while (q && q != kon) { var w = Poz_LOD.Match(q.name); if (w.Success && w.Groups[2].Value != "0") return true; q = q.parent; } return false; }
    static int Kolizje(Transform t)
    {
        int n = 0; foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) { var m = f.sharedMesh; if (!m || f.GetComponent<Collider>()) continue; if (DalszyLod(f.transform, t)) continue; string q = (f.name + " " + t.name).ToLowerInvariant(); if (BezKolizji.Any(q.Contains) || Mathf.Max(m.bounds.size.x, m.bounds.size.y, m.bounds.size.z) < .35f || Tr(m) > 400000) continue; f.gameObject.AddComponent<MeshCollider>().sharedMesh = m; n++; } return n;
    }
    static string Scena()
    {
        if (!File.Exists(R + "plan_ustawienia.json") || !File.Exists(R + "rozstawienie.txt")) return "brak planu"; wzory.Clear(); wspolne.Clear(); var t0 = DateTime.Now; var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(R + "plan_ustawienia.json")); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kor = new GameObject("R1").transform; kor.position = Poz; kor.localScale = Vector3.one * K; kor.gameObject.AddComponent<BraxR1Podpis>(); var dz = new Dictionary<string, Transform>(); Transform Dz(string plik) { string n = plik.StartsWith("Stary") ? "Stary Rynek" : plik.StartsWith("Barto") ? "Bartodzieje" : "Teren"; if (!dz.TryGetValue(n, out var t)) { t = new GameObject(n).transform; t.SetParent(kor, false); dz[n] = t; } return t; }
        int ile = 0, brak = 0, kol = 0, gr = 0, drz = 0, wz = 0; long tro = 0, wne = 0;
        var dod = new[] { "plan_probka.json", "plan_ustawki.json" }.Where(f => File.Exists(R + f)).Select(f => JsonUtility.FromJson<PDod>(File.ReadAllText(R + f))).ToList(); var lipy = dod.Where(q => q.lipy?.lista != null).SelectMany(q => q.lipy.lista).ToList(); int lod = 0;
        bool zielen = File.Exists(R + "rosliny_r1.bytes") || File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "rosliny_r1.bytes"))); var slady = new[] { "slady_ulic_poludnie", "slady_ulic_polnoc" }.Select(n => new Ob { nazwa = n, plik = "Teren_i_las/" + n + "/" + n + ".glb", pozycja = new[] { 0f, 0f, 0f } }).Where(q => File.Exists(R + q.plik)).ToList();
        foreach (var o in plan.obiekty.Concat(dod.Where(q => q.nowe_obiekty != null).SelectMany(q => q.nowe_obiekty)).Concat(slady))
        {
            if (!(o.plik.StartsWith("Stary_Rynek/") || o.plik.StartsWith("Bartodzieje/") || o.plik.StartsWith("Teren_i_las/teren/") || o.plik.StartsWith("Teren_i_las/slady_"))) continue; var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + o.plik); if (!z) { brak++; continue; }
            var g = Object.Instantiate(z, Dz(o.plik)); g.name = o.nazwa; g.transform.localPosition = new Vector3(o.pozycja[0], o.pozycja[1], o.pozycja[2]); g.transform.localRotation = Quaternion.Euler(0f, o.obrot_y, 0f); ile++; tro += Tr(g.transform); if (!o.nazwa.StartsWith("slady_")) kol += Kolizje(g.transform);
            int lo = Lody(g.transform, 9f, 22f, 60f); lod += lo; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("nakladka") || r.name.StartsWith("kaluza") || o.nazwa.StartsWith("slady_")) r.shadowCastingMode = ShadowCastingMode.Off;
            var ob = Obrys(g.transform); bool bryla = g.transform.Cast<Transform>().Any(c => Skorupa(c.name)); if (lo == 0 && !bryla && ob.size.magnitude < 45f * K) { Zasieg(g.transform, 140f); gr++; continue; }
            foreach (var c in g.transform.Cast<Transform>().ToList()) { if (Skorupa(c.name) || c.GetComponentInChildren<LODGroup>(true) || Poz_LOD.IsMatch(c.name)) continue; long n = Tr(c); if (n < 300) continue; var b = Obrys(c); bool nisko = b.min.y - Poz.y < 1.8f * K; Zasieg(c, c.name.StartsWith("postac") ? 60f : nisko ? 65f : 26f); gr++; wne += n; }
        }
        foreach (var l in File.ReadAllLines(R + "rozstawienie.txt"))
        {
            var c = l.Split(' '); if (c.Length < 9) continue; var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + c[0]); if (!z) { brak++; continue; } float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture); string nz = Path.GetFileNameWithoutExtension(c[0]); bool drzewo = nz.StartsWith("drzewo") || nz.StartsWith("Conifer"); if (zielen && (drzewo || nz.StartsWith("liscie"))) continue; var ro = Dz(c[0]); if (drzewo && lipy.Any(q => new Vector2(q.pozycja[0] - F(1), q.pozycja[2] - F(3)).magnitude < 1f)) continue;
            var g = Object.Instantiate(z, ro); g.name = nz; g.transform.localPosition = new Vector3(F(1), F(2), F(3)); g.transform.localRotation = new Quaternion(F(4), F(5), F(6), F(7)); g.transform.localScale = Vector3.one * F(8); wz++;
            if (drzewo) { Drzewo(g, nz); drz++; continue; } var b = Obrys(g.transform); float w = b.size.magnitude / K; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (w < .8f || nz.StartsWith("lisc") || nz == "wlaz" || nz == "zasuwa" || nz == "wpust") r.shadowCastingMode = ShadowCastingMode.Off; Zasieg(g.transform, Mathf.Clamp(w * 55f, 35f, 220f));
            if (w > .6f && !nz.StartsWith("lisc") && nz != "wlaz" && nz != "wpust") foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) { var bc = f.gameObject.AddComponent<BoxCollider>(); bc.center = f.sharedMesh.bounds.center; bc.size = f.sharedMesh.bounds.size; }
        }
        if (!zielen) foreach (var q in lipy) { string f = "Bartodzieje/_wzory/" + q.wzor + "/" + q.wzor + ".glb"; var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + f); if (!z) { brak++; continue; } var g = Object.Instantiate(z, Dz(f)); g.name = q.wzor; g.transform.localPosition = new Vector3(q.pozycja[0], q.pozycja[1], q.pozycja[2]); g.transform.localRotation = Quaternion.Euler(0f, q.obrot_y, 0f); g.transform.localScale = Vector3.one * q.skala; lod += Lody(g.transform, 24f, 60f, 140f, 420f); var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .2f; cc.height = 5f; cc.center = new Vector3(0f, 2.5f, 0f); drz++; }
        // jezdnia Rynku jest teraz 7,5 cm niżej: włazy i zasuwy siadają na swojej nawierzchni
        Physics.SyncTransforms(); int osad = 0; foreach (var q in kor.GetComponentsInChildren<Transform>(true)) if ((q.name == "wlaz" || q.name == "zasuwa" || q.name == "wpust") && Physics.Raycast(q.position + Vector3.up * .5f, Vector3.down, out var h, .8f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - q.position.y) is float dy && dy > .02f && dy < .16f) { q.position = new Vector3(q.position.x, h.point.y + .004f, q.position.z); osad++; }
        int lamp = 0; if (File.Exists(R + "swiatla.txt")) { var ko = new GameObject("światła").transform; ko.SetParent(kor, false); var ls = new List<Light>(); foreach (var l in File.ReadAllLines(R + "swiatla.txt")) { var c = l.Split(' '); if (c.Length < 8) continue; float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture); var o = new GameObject("lampa"); o.transform.SetParent(ko, false); o.transform.localPosition = new Vector3(F(0), F(1), F(2)); var li = o.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(F(3), F(4), F(5)); li.intensity = F(6); li.range = F(7) * K; li.shadows = LightShadows.None; li.enabled = false; ls.Add(li); } var mo = kor.gameObject.AddComponent<BraxStatekMost>(); mo.nazwa = "Rynek i Bartodzieje"; mo.swiatla = ls.ToArray(); mo.swiatlaPoz = ls.Select(q => q.transform.localPosition).ToArray(); mo.srodek = new Vector3(280f, 20f, -620f); mo.polowa = new Vector3(400f, 80f, 500f); mo.zasiegSwiatel = 24f; lamp = ls.Count; }
        int przed = 0; foreach (var r in kor.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; przed += m.Length; for (int i = 0; i < m.Length; i++) m[i] = Wspolny(m[i]); r.sharedMaterials = m; }
        string la = BraxR1Lawki.Popraw(kor, K);
        Physics.SyncTransforms(); var op = new StringBuilder(); foreach (var (n, m) in new[] { ("rynek", new Vector3(385f, 0f, -875f)), ("bartodzieje", new Vector3(140f, 0f, -412f)) }) { var p = Wolne(m); op.Append(n).Append(' ').Append(string.Join(" ", new[] { p.x, p.y, p.z }.Select(v => v.ToString("F2", CultureInfo.InvariantCulture)))).Append('\n'); } File.WriteAllText(R + "miejsca.txt", op.ToString());
        string zi = zielen ? BraxR1Rosliny.Zrob(s, Poz, K) : "bez zieleni na karcie"; EditorSceneManager.SaveScene(s, SO); AssetDatabase.SaveAssets(); return la + " | " + zi + " | obiektów " + ile + ", powtarzanych " + wz + " (drzew " + drz + "), brak " + brak + ", trójkątów w budynkach " + (tro / 1000000f).ToString("F1") + " mln, z tego wnętrza " + (wne / 1000000f).ToString("F1") + " mln, grup z zasięgiem " + gr + ", kolizji " + kol + ", grup dokładności " + lod + ", lamp " + lamp + ", osadzonych włazów " + osad + ", materiałów " + wspolne.Count + " → " + wzory.Count + " (użyć " + przed + "), " + op.ToString().Replace("\n", "; ") + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s";
    }
    // najbliższe wolne miejsce na ziemi, pod gołym niebem
    static Vector3 Wolne(Vector3 m)
    {
        Vector3 naj = W(m) + Vector3.up; float d = 1e9f; for (int x = -20; x <= 20; x++) for (int z = -20; z <= 20; z++) { float q = x * x + z * z; if (q >= d) continue; var p = W(m + new Vector3(x * 2.5f, 0f, z * 2.5f)); if (!Physics.Raycast(p + Vector3.up * 90f, Vector3.down, out var h, 120f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - Poz.y) > 1.6f || h.normal.y < .97f) continue; if (Physics.CheckCapsule(h.point + Vector3.up * 2.4f, h.point + Vector3.up * 5f, 2f, ~0, QueryTriggerInteraction.Ignore)) continue; d = q; naj = h.point + Vector3.up * .25f; }
        return naj;
    }

    // ---------------- drzewa: dalsze wersje robi gra z modelu wykonawcy (co któraś gałązka, za to większa), sam model zostaje ----------------
    static readonly Dictionary<string, Mesh[]> dalsze = new Dictionary<string, Mesh[]>();
    static void Drzewo(GameObject g, string nz)
    {
        var fs = g.GetComponentsInChildren<MeshFilter>(true); if (fs.Length == 0) return; var r0 = new List<Renderer>(); var r1 = new List<Renderer>(); var r2 = new List<Renderer>();
        foreach (var f in fs)
        {
            var mr = f.GetComponent<MeshRenderer>(); if (!f.sharedMesh || !mr) continue; string k = AssetDatabase.GetAssetPath(f.sharedMesh) + ":" + f.sharedMesh.name; if (!dalsze.TryGetValue(k, out var d) || !d[0]) dalsze[k] = d = new[] { Rzadsza(f.sharedMesh, nz, 3, 1.55f), Rzadsza(f.sharedMesh, nz, 8, 2.45f) };
            Renderer Dalsza(Mesh m, string n) { var o = new GameObject(n); o.transform.SetParent(f.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mr.sharedMaterials; return r; }
            r0.Add(mr); r1.Add(Dalsza(d[0], "dalej")); r2.Add(Dalsza(d[1], "daleko"));
        }
        var lg = g.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.6f, r0.ToArray()), new LOD(.3f, r1.ToArray()), new LOD(.01f, r2.ToArray()) }); lg.RecalculateBounds(); float a = Wys(lg, 32f), b = Mathf.Min(Wys(lg, 85f), a - .02f), c = Mathf.Min(Wys(lg, 420f), b - .02f); lg.SetLODs(new[] { new LOD(a, r0.ToArray()), new LOD(b, r1.ToArray()), new LOD(Mathf.Max(.002f, c), r2.ToArray()) });
        var o2 = Obrys(g.transform); var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .2f; cc.height = 5f; cc.center = new Vector3(0f, 2.5f, 0f);
    }
    static Mesh Rzadsza(Mesh z, string nz, int co, float pow)
    {
        string p = R + "_lod/" + nz + "_" + Guid(AssetDatabase.GetAssetPath(z) + z.name).Substring(0, 6) + "_" + co + ".asset"; var jest = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (jest) return jest; Directory.CreateDirectory(R + "_lod"); var v = z.vertices; var o = new int[v.Length]; for (int i = 0; i < o.Length; i++) o[i] = i; int Z(int i) { while (o[i] != i) { o[i] = o[o[i]]; i = o[i]; } return i; }
        var tt = Enumerable.Range(0, z.subMeshCount).Select(i => z.GetTriangles(i)).ToArray(); foreach (var t in tt) for (int i = 0; i < t.Length; i += 3) { int a = Z(t[i]), b = Z(t[i + 1]), c = Z(t[i + 2]); o[b] = a; o[Z(c)] = a; } var ile = new Dictionary<int, int>(); foreach (var t in tt) for (int i = 0; i < t.Length; i += 3) { int k = Z(t[i]); ile[k] = (ile.TryGetValue(k, out int q) ? q : 0) + 1; }
        var sr = new Dictionary<int, (Vector3 s, int n)>(); for (int i = 0; i < v.Length; i++) { int k = Z(i); if (!ile.ContainsKey(k)) continue; sr.TryGetValue(k, out var e); sr[k] = (e.s + v[i], e.n + 1); } var zost = new HashSet<int>(); int nr = 0; foreach (var k in ile.Keys.OrderBy(k => Mathf.Repeat(Mathf.Sin(k * 12.9898f) * 43758.547f, 1f))) if (ile[k] > 60 || nr++ % co == 0) zost.Add(k);
        var w = (Vector3[])v.Clone(); for (int i = 0; i < v.Length; i++) { int k = Z(i); if (!zost.Contains(k) || ile[k] > 60) continue; var c = sr[k].s / sr[k].n; w[i] = c + (v[i] - c) * pow; } var m = Object.Instantiate(z); m.name = nz + " co " + co; m.vertices = w; for (int i = 0; i < tt.Length; i++) { var t = tt[i]; var l = new List<int>(); for (int j = 0; j < t.Length; j += 3) if (zost.Contains(Z(t[j]))) { l.Add(t[j]); l.Add(t[j + 1]); l.Add(t[j + 2]); } m.SetTriangles(l, i, false); }
        m.RecalculateBounds(); MeshUtility.Optimize(m); m.UploadMeshData(false); AssetDatabase.CreateAsset(m, p); return m;
    }

    // ---------------- gra: Brax bez miasta i bez wyspy ----------------
    static Dictionary<string, Vector3> Miejsca() => File.Exists(R + "miejsca.txt") ? File.ReadAllLines(R + "miejsca.txt").Select(l => l.Split(' ')).Where(c => c.Length >= 4).ToDictionary(c => c[0], c => new Vector3(float.Parse(c[1], CultureInfo.InvariantCulture), float.Parse(c[2], CultureInfo.InvariantCulture), float.Parse(c[3], CultureInfo.InvariantCulture))) : new Dictionary<string, Vector3>();
    static string Gra()
    {
        const string zr = "Assets/WyspaZwierzat/Wyspa_Gra.unity"; if (!File.Exists(zr)) return "nie ma " + zr; AssetDatabase.DeleteAsset(SG); if (!AssetDatabase.CopyAsset(zr, SG)) return "nie skopiowałem sceny"; var s = EditorSceneManager.OpenScene(SG, OpenSceneMode.Single); int us = 0;
        foreach (var t in s.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).ToList()) if (t && (t.name == "Wyspa | kolory" || t.name.Contains("far sea"))) { Object.DestroyImmediate(t.gameObject); us++; }
        var gr = s.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<BraxGymPlayer>(true)).FirstOrDefault(); if (!gr) return "nie ma gracza"; if (!Miejsca().TryGetValue("rynek", out var p)) return "najpierw r1 scena"; gr.transform.position = p; gr.transform.rotation = Quaternion.identity; gr.initialCameraYaw = 180f; EditorUtility.SetDirty(gr); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); return "scena gotowa, usunięte " + us + ", gracz " + p.ToString("F1");
    }
    static string Graj() { if (!File.Exists(SG) || !File.Exists(SO)) return "najpierw r1 scena i r1 gra"; var s = EditorSceneManager.OpenScene(SG, OpenSceneMode.Single); EditorSceneManager.OpenScene(SO, OpenSceneMode.Additive); SceneManager.SetActiveScene(s); EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true; return "włączam Rynek i Bartodzieje"; }
    static string Idz(string co) { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; if (!Miejsca().TryGetValue(co, out var p)) return "nie znam miejsca"; g.TravelTo(p, 180f); return "przeniesiony " + p.ToString("F1"); }
}
