#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// WYGLĄD WYSPY 1 DO 1 ZE ZDJĘĆ KOLEGI (właściciel 26.12.2026, 20:17–20:24). Kroki „zwyspa …”: obrazy (tekstury z plików GLB na kartę, ostre pod kątem), grunt, morze2, zielen, budowle, woda, trawa2, niebo.
public static class BraxWyspaWyglad
{
    const string R = "Assets/WyspaZwierzat/", O = R + "Obrazy/", MA = R + "Materialy/"; const float K = 1.2944444f, Bok = 2048f; const int N = 4097; static Vector3 Poz => BraxWyspaZw.Poz; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static void Katalog(string p) { p = p.TrimEnd('/'); if (AssetDatabase.IsValidFolder(p)) return; int i = p.LastIndexOf('/'); Katalog(p.Substring(0, i)); AssetDatabase.CreateFolder(p.Substring(0, i), p.Substring(i + 1)); }
    static Material Mat(string nazwa, string shader) { Katalog(MA); string p = MA + nazwa + ".mat"; var sh = Shader.Find(shader); if (!sh) throw new Exception("nie ma shadera " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else if (m.shader != sh) m.shader = sh; m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }

    // ---------------- pliki GLB: opis materiałów i obrazy ----------------
    [Serializable] public sealed class JTex { public int index = -1; public float scale = 1f; public float strength = 1f; }
    [Serializable] public sealed class JPbr { public float[] baseColorFactor; public JTex baseColorTexture; public JTex metallicRoughnessTexture; public float metallicFactor = 1f, roughnessFactor = 1f; }
    [Serializable] public sealed class JEm { public float emissiveStrength = 1f; }
    [Serializable] public sealed class JLak { public float clearcoatFactor; }
    [Serializable] public sealed class JRoz { public JEm KHR_materials_emissive_strength; public JLak KHR_materials_clearcoat; }
    [Serializable] public sealed class JMat { public string name, alphaMode; public float alphaCutoff = .5f; public bool doubleSided; public JPbr pbrMetallicRoughness; public JTex normalTexture, occlusionTexture, emissiveTexture; public float[] emissiveFactor; public JRoz extensions; }
    [Serializable] public sealed class JObr { public int bufferView = -1; public string mimeType, name; }
    [Serializable] public sealed class JWid { public int byteOffset, byteLength; }
    [Serializable] public sealed class JT { public int source = -1; }
    [Serializable] public sealed class JGlb { public JMat[] materials; public JObr[] images; public JWid[] bufferViews; public JT[] textures; [NonSerialized] public byte[] dane; [NonSerialized] public int pocz; [NonSerialized] public string[] pliki; }
    static JGlb Czytaj(string p)
    {
        var b = File.ReadAllBytes(p); int n = BitConverter.ToInt32(b, 12); string js = System.Text.Encoding.UTF8.GetString(b, 20, n); var g = JsonUtility.FromJson<JGlb>(js); g.dane = b; g.pocz = 20 + n + 8; g.pliki = new string[g.images?.Length ?? 0];
        // JsonUtility daje pusty obiekt tam, gdzie go nie było: rozpoznaję po tekście
        return g;
    }
    static string Skrot(byte[] d, int o, int l) { using (var h = MD5.Create()) { var x = h.ComputeHash(d, o, l); return BitConverter.ToString(x, 0, 7).Replace("-", "").ToLowerInvariant(); } }
    static string Obraz(JGlb g, JTex t, char rola)
    {
        if (t == null || t.index < 0 || g.textures == null || t.index >= g.textures.Length) return null; int s = g.textures[t.index].source; if (s < 0) return null; var im = g.images[s]; var v = g.bufferViews[im.bufferView]; return O + rola + "_" + Skrot(g.dane, g.pocz + v.byteOffset, v.byteLength) + (im.mimeType == "image/png" ? ".png" : ".jpg");
    }
    static string Zapisz(JGlb g, JTex t, char rola) { string p = Obraz(g, t, rola); if (p == null || File.Exists(p)) return p; var v = g.bufferViews[g.images[g.textures[t.index].source].bufferView]; var d = new byte[v.byteLength]; Buffer.BlockCopy(g.dane, g.pocz + v.byteOffset, d, 0, v.byteLength); File.WriteAllBytes(p, d); return p; }
    static IEnumerable<string> Glby() => Directory.GetFiles(R + "Modele", "*.glb", SearchOption.AllDirectories).Select(x => x.Replace('\\', '/')).Where(x => !x.Contains("znacznik")).OrderBy(x => x);
    public static string Obrazy()
    {
        Katalog(O); int plikow = 0; foreach (var p in Glby()) { var g = Czytaj(p); foreach (var m in g.materials ?? new JMat[0]) { Zapisz(g, m.pbrMetallicRoughness?.baseColorTexture, 'k'); Zapisz(g, m.pbrMetallicRoughness?.metallicRoughnessTexture, 'o'); Zapisz(g, m.normalTexture, 'n'); Zapisz(g, m.emissiveTexture, 'e'); } plikow++; }
        AssetDatabase.Refresh(); int ile = 0; AssetDatabase.StartAssetEditing(); try { foreach (var f in Directory.GetFiles(O).Select(x => x.Replace('\\', '/')).Where(x => x.EndsWith(".png") || x.EndsWith(".jpg"))) { char r = Path.GetFileName(f)[0]; Import(f, r == 'k' || r == 'e', r == 'k' || r == 'e' ? TextureImporterFormat.BC7 : r == 'n' ? TextureImporterFormat.BC7 : TextureImporterFormat.DXT1, false, 2048); ile++; } } finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh(); return "plików GLB " + plikow + ", obrazów " + ile;
    }
    // obraz z pliku: na kartę skompresowany, ostry pod kątem (16×), z wygładzaniem z daleka
    static bool Import(string p, bool kolor, TextureImporterFormat f, bool czytelny, int maks, bool relief = false)
    {
        if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) return false; var ps = i.GetPlatformTextureSettings("Standalone"); var typ = relief ? TextureImporterType.NormalMap : TextureImporterType.Default; if (i.textureType == typ && i.sRGBTexture == kolor && i.anisoLevel == 16 && i.isReadable == czytelny && ps.overridden && ps.format == f && ps.maxTextureSize == maks) return false;
        i.textureType = typ; i.sRGBTexture = kolor; i.alphaIsTransparency = kolor && p.EndsWith(".png"); i.mipmapEnabled = true; i.mipMapsPreserveCoverage = false; i.anisoLevel = 16; i.filterMode = FilterMode.Trilinear; i.wrapMode = TextureWrapMode.Repeat; i.npotScale = TextureImporterNPOTScale.None; i.isReadable = czytelny; i.streamingMipmaps = !czytelny; i.maxTextureSize = maks; ps.overridden = true; ps.format = f; ps.maxTextureSize = maks; i.SetPlatformTextureSettings(ps); AssetDatabase.WriteImportSettingsIfDirty(p); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); return true;
    }
    static Texture2D T(string p) => p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);

    // ---------------- grunt ----------------
    static readonly string[] Grunty = { "trawa", "piasek", "sciolka", "trawa_sucha", "ziemia_sucha", "skala", "droga", "mokry_piasek" };
    public static string Grunt(Scene s)
    {
        string W = R + "Teren/warstwy/"; AssetDatabase.StartAssetEditing(); try { foreach (var n in Grunty) { Import(W + n + "_kolor.jpg", true, TextureImporterFormat.BC7, true, 2048); Import(W + n + "_normalna.jpg", false, TextureImporterFormat.BC5, true, 2048, true); Import(W + n + "_orm.jpg", false, TextureImporterFormat.DXT1, true, 2048); } foreach (var n in new[] { "splat_1_RGBA", "splat_2_RGBA" }) ImportMaski(R + "Teren/" + n + ".png", TextureImporterFormat.BC7); ImportMaski(R + "Teren/dziury_4096.png", TextureImporterFormat.BC4); } finally { AssetDatabase.StopAssetEditing(); }
        string Tab(string kon, TextureFormat f, bool lin, string plik)
        {
            Texture2DArray t = null; for (int k = 0; k < Grunty.Length; k++) { var z = T(W + Grunty[k] + kon); if (!z) return "brak " + Grunty[k] + kon; if (z.width != 2048 || z.format != f || !z.isReadable) return Grunty[k] + kon + ": " + z.width + " " + z.format + " czytelny " + z.isReadable; if (!t) t = new Texture2DArray(2048, 2048, Grunty.Length, f, z.mipmapCount, lin) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, name = plik }; for (int m = 0; m < z.mipmapCount; m++) t.SetPixelData(z.GetPixelData<byte>(m), m, k); }
            t.Apply(false, true); AssetDatabase.DeleteAsset(R + "Teren/" + plik + ".asset"); AssetDatabase.CreateAsset(t, R + "Teren/" + plik + ".asset"); return null;
        }
        string bl = Tab("_kolor.jpg", TextureFormat.BC7, false, "Grunt_kolory") ?? Tab("_normalna.jpg", TextureFormat.BC5, true, "Grunt_reliefy") ?? Tab("_orm.jpg", TextureFormat.DXT1, true, "Grunt_ormy"); if (bl != null) return bl;
        var g = Mat("Wyspa_Ziemia", "Braxhorn/WyspaTeren"); foreach (var (p, a) in new[] { ("_Kolory", "Grunt_kolory"), ("_Reliefy", "Grunt_reliefy"), ("_Ormy", "Grunt_ormy") }) g.SetTexture(p, AssetDatabase.LoadAssetAtPath<Texture2DArray>(R + "Teren/" + a + ".asset")); g.SetTexture("_Maski1", T(R + "Teren/splat_1_RGBA.png")); g.SetTexture("_Maski2", T(R + "Teren/splat_2_RGBA.png")); g.SetTexture("_Dziury", T(R + "Teren/dziury_4096.png")); g.SetFloat("_MaDziury", 1f);
        float b = Bok * K; g.SetVector("_Obszar", new Vector4(Poz.x - b * .5f, Poz.z - b * .5f, 1f / b, 1f / b)); g.SetVector("_Kafle1", new Vector4(2.6f, 2.2f, 2.4f, 2.5f) * K); g.SetVector("_Kafle2", new Vector4(3f, 18f, 2.4f, 4.4f) * K); g.SetFloat("_Poziom", Poz.y); Odcienie(g);
        var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; te.materialTemplate = g; te.drawInstanced = true; te.basemapDistance = 20000f; te.heightmapPixelError = 3f; te.shadowCastingMode = ShadowCastingMode.On; EditorUtility.SetDirty(te); return "grunt: osiem rodzajów w jednym przebiegu, materiał " + te.materialTemplate.shader.name;
    }
    static void Odcienie(Material g) { void O(string n, float r, float q, float b) => g.SetColor(n, new Color(r, q, b)); O("_O0", .80f, .88f, .62f); O("_O1", 1.03f, 1.04f, 1.10f); O("_O2", .86f, .82f, .76f); O("_O3", .97f, .95f, .86f); O("_O4", .93f, .91f, .88f); O("_O5", 1f, 1f, 1f); O("_O6", .94f, .88f, .82f); O("_O7", .80f, .82f, .86f); }
    /// <summary>same barwy ziemi i roślin, bez składania od nowa</summary>
    public static string Barwy2()
    {
        foreach (var nm in new[] { "morze_wyspa", "morze_plaza_przystan" }) { var mo = AssetDatabase.LoadAssetAtPath<Material>(MA + nm + ".mat"); if (mo) { mo.renderQueue = 2510; EditorUtility.SetDirty(mo); } }      // morze nie ma własnej głębi, więc przy „najpierw głębia” musi iść po rzeczach nieprzezroczystych
        var g = AssetDatabase.LoadAssetAtPath<Material>(MA + "Wyspa_Ziemia.mat"); if (g) { Odcienie(g); EditorUtility.SetDirty(g); } int n = 0; pamiec.Clear(); foreach (var f in Directory.GetFiles(MA, "ros_*.mat").Select(x => x.Replace('\\', '/')))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(f); string z = Path.GetFileNameWithoutExtension(f).Substring(4); var ro = Directory.GetFiles(R + "Modele/rosliny", "*.glb").Select(Path.GetFileNameWithoutExtension).Where(x => z.StartsWith(x + "_")).OrderByDescending(x => x.Length).FirstOrDefault(); if (ro == null || !m) continue; string pg = R + "Modele/rosliny/" + ro + ".glb"; if (!pamiec.TryGetValue(pg, out var q)) pamiec[pg] = q = Czytaj(pg); var j = q.materials.FirstOrDefault(x => x.name == z.Substring(ro.Length + 1)); if (j == null) continue; Rodzaj(ro, out var w, out float ku, out float pr, out bool tr, out bool st, out var odc); var c = Kol(j.pbrMetallicRoughness.baseColorFactor); bool wyc = j.alphaMode == "MASK"; if (wyc || tr) c *= odc; c.a = 1f; m.SetColor("_Color", c); m.SetFloat("_Przeswit", wyc || tr ? pr * (j.name.StartsWith("dal_") ? .7f : 1f) : 0f); m.SetFloat("_Kula", wyc && !tr ? ku : 0f); var wi = m.GetVector("_Wiatr"); m.SetVector("_Wiatr", new Vector4(w.x, w.y, wyc && !j.name.StartsWith("dal_") ? w.z : 0f, wi.w)); EditorUtility.SetDirty(m); n++;
        }
        AssetDatabase.SaveAssets(); return "barwy ziemi i " + n + " materiałów roślin";
    }
    static void ImportMaski(string p, TextureImporterFormat f) { if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) return; var ps = i.GetPlatformTextureSettings("Standalone"); if (!i.sRGBTexture && ps.overridden && ps.format == f && i.wrapMode == TextureWrapMode.Clamp) return; i.textureType = TextureImporterType.Default; i.sRGBTexture = false; i.alphaIsTransparency = false; i.alphaSource = TextureImporterAlphaSource.FromInput; i.mipmapEnabled = true; i.filterMode = FilterMode.Bilinear; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 4096; i.isReadable = false; ps.overridden = true; ps.format = f; ps.maxTextureSize = 4096; i.SetPlatformTextureSettings(ps); i.SaveAndReimport(); }

    // ---------------- morze: nasza woda z miasta, z prawdziwym dnem i brzegiem wyspy ----------------
    static float[] wys; static float Wys(float x, float z)      // metry wyspy
    {
        if (wys == null) { var r = File.ReadAllBytes(R + "Teren/wysokosc_4097_16bit.raw"); wys = new float[N * N]; for (int i = 0; i < wys.Length; i++) wys[i] = (r[i * 2] | (r[i * 2 + 1] << 8)) / 65535f * 250f - 50f; }
        float u = Mathf.Clamp((x + 1024f) * 2f, 0f, N - 1.001f), v = Mathf.Clamp((z + 1024f) * 2f, 0f, N - 1.001f); int a = (int)u, b = (int)v; u -= a; v -= b; int q = b * N + a; return Mathf.Lerp(Mathf.Lerp(wys[q], wys[q + 1], u), Mathf.Lerp(wys[q + N], wys[q + N + 1], u), v);
    }
    // odległość od najbliższego punktu maski (Felzenszwalb), w pikselach do kwadratu
    static void Edt(float[] f, int w, int h)
    {
        int m = Mathf.Max(w, h); var d = new float[m]; var v = new int[m]; var z = new float[m + 1]; var g = new float[m];
        void L(int n) { int k = 0; v[0] = 0; z[0] = -1e20f; z[1] = 1e20f; for (int q = 1; q < n; q++) { float s; do { int r = v[k]; s = ((g[q] + (float)q * q) - (g[r] + (float)r * r)) / (2f * q - 2f * r); } while (s <= z[k] && --k >= 0); k++; v[k] = q; z[k] = s; z[k + 1] = 1e20f; } k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; int r = v[k]; d[q] = (float)(q - r) * (q - r) + g[r]; } }
        for (int x = 0; x < w; x++) { for (int y = 0; y < h; y++) g[y] = f[y * w + x]; L(h); for (int y = 0; y < h; y++) f[y * w + x] = d[y]; } for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) g[x] = f[y * w + x]; L(w); for (int x = 0; x < w; x++) f[y * w + x] = d[x]; }
    }
    static Texture2D Pole(string plik, float x0, float z0, float sz, float dl, int w, int h)
    {
        var bed = new float[w * h]; var a = new float[w * h]; var b = new float[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; float q = bed[i] = Wys(x0 + (x + .5f) / w * sz, z0 + (y + .5f) / h * dl); a[i] = q >= 0f ? 0f : 1e9f; b[i] = q < 0f ? 0f : 1e9f; } Edt(a, w, h); Edt(b, w, h); float j = sz / w * K;
        var px = new ushort[w * h * 2]; for (int i = 0; i < bed.Length; i++) { float od = bed[i] < 0f ? (Mathf.Sqrt(a[i]) - .5f) * j : -(Mathf.Sqrt(b[i]) - .5f) * j; float str = Mathf.Abs(bed[i]) * K / .05f; if (Mathf.Abs(od) < 2.5f * j) od = Mathf.Lerp(-Mathf.Sign(bed[i]) * Mathf.Min(str, 3f * j), od, Mathf.InverseLerp(.8f * j, 2.5f * j, Mathf.Abs(od))); px[i * 2] = Mathf.FloatToHalf(od); px[i * 2 + 1] = Mathf.FloatToHalf(Poz.y + bed[i] * K); }
        var t = new Texture2D(w, h, TextureFormat.RGHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = plik }; t.SetPixelData(px, 0); t.Apply(false, true); AssetDatabase.DeleteAsset(R + plik + ".asset"); AssetDatabase.CreateAsset(t, R + plik + ".asset"); return t;
    }
    static Vector4 Obszar(float x0, float z0, float sz, float dl) => new Vector4(Poz.x + x0 * K, Poz.z + z0 * K, 1f / (sz * K), 1f / (dl * K));
    public static string Morze(Scene s)
    {
        // materiał morza z miasta (zaakceptowana woda): biorę ten, który ma wszystkie obrazy
        var zr = AssetDatabase.FindAssets("t:Material").Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(R)).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m && m.shader && m.shader.name == "Braxhorn/ChampionsMorze" && m.GetTexture("_Szum") && m.GetTexture("_Dno")).OrderByDescending(m => m.IsKeywordEnabled("_PLYCIZNA") ? 1 : 0).ThenBy(m => m.name).ToList(); if (zr.Count == 0) return "nie ma materiału morza z miasta"; var wz = zr.FirstOrDefault(m => m.name.ToLowerInvariant().Contains("wyspa")) ?? zr[0];
        Katalog(MA); Material Kop(string n) { string p = MA + n + ".mat"; AssetDatabase.DeleteAsset(p); var q = new Material(wz) { name = n }; AssetDatabase.CreateAsset(q, p); return q; }
        var g = Kop("morze_wyspa"); g.EnableKeyword("_PLYCIZNA"); g.SetTexture("_Brzeg", Pole("Brzeg_wyspy", -1024f, -1024f, Bok, Bok, 2048, 2048)); g.SetVector("_BrzegRect", Obszar(-1024f, -1024f, Bok, Bok)); g.SetFloat("_Poziom", Poz.y); g.SetFloat("_WzdluzZ", 1f); g.SetFloat("_Boki", 0f); g.SetFloat("_Krata", 0f);
        var f = Kop("morze_plaza_przystan"); f.EnableKeyword("_PLYCIZNA"); f.SetTexture("_Brzeg", Pole("Brzeg_przystani", -345f, -480f, 520f, 260f, 2048, 1024)); f.SetVector("_BrzegRect", Obszar(-345f, -480f, 520f, 260f)); f.SetFloat("_Poziom", Poz.y); f.SetFloat("_WzdluzZ", 0f); f.SetFloat("_Boki", 0f); f.SetFloat("_Krata", 0f);
        foreach (var r in s.GetRootGameObjects().Where(x => x.name == "Wyspa | morze" || x.name == "Wyspa | fale przy pomoście").ToList()) Object.DestroyImmediate(r);
        // siatka: gęsta nad całym terenem, dalej coraz rzadsza aż po horyzont
        var os = new List<float>(); float kr = 10f, pol = Mathf.Ceil(1024f * K / kr) * kr; for (float x = -pol; x <= pol + .1f; x += kr) os.Add(x); float da = 20f, u = pol; while (u < 30000f) { u += da; os.Add(u); os.Insert(0, -u); da *= 1.45f; } int n = os.Count; var v = new Vector3[n * n]; var no = new Vector3[n * n]; var tr = new int[(n - 1) * (n - 1) * 6]; for (int z = 0, i = 0; z < n; z++) for (int x = 0; x < n; x++, i++) { v[i] = new Vector3(os[x], 0f, os[z]); no[i] = Vector3.up; } for (int z = 0, t = 0; z < n - 1; z++) for (int x = 0; x < n - 1; x++) { int i = z * n + x; tr[t++] = i; tr[t++] = i + n; tr[t++] = i + 1; tr[t++] = i + 1; tr[t++] = i + n; tr[t++] = i + n + 1; }
        Mesh Siatka(string p, Vector3[] a, Vector3[] b, int[] c, Bounds o) { var m = new Mesh { name = p, indexFormat = IndexFormat.UInt32, vertices = a, normals = b, triangles = c }; m.bounds = o; AssetDatabase.DeleteAsset(R + p + ".asset"); AssetDatabase.CreateAsset(m, R + p + ".asset"); return m; }
        GameObject Ob(string nz, Mesh m, Material q) { var o = new GameObject(nz); SceneManager.MoveGameObjectToScene(o, s); o.transform.position = Poz; o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = q; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return o; }
        Ob("Wyspa | morze", Siatka("morze_wyspy", v, no, tr, new Bounds(Vector3.zero, new Vector3(u * 2f, 8f, u * 2f))), g);
        // tu fale z filmu liczą się na prawdziwym dnie plaży przy pomoście (BraxMorzeFale): siatka tylko pokazuje mu, gdzie jest brzeg
        var ob = new Bounds(); ob.SetMinMax(new Vector3(-300f, -1f, -372f) * K, new Vector3(128f, 1f, -318f) * K); Ob("Wyspa | fale przy pomoście", Siatka("fale_przystani", new[] { ob.center, ob.center + Vector3.right * .001f, ob.center + Vector3.forward * .001f }, new[] { Vector3.up, Vector3.up, Vector3.up }, new[] { 0, 2, 1 }, ob), f);
        wys = null; return "morze z materiału " + wz.name + " (do wyboru " + zr.Count + "), siatka " + (n * n) + " punktów, płytka " + g.GetVector("_Plytka").ToString("F2") + ", średnia " + g.GetVector("_Srednia").ToString("F2") + ", głęboka " + g.GetVector("_Gleboka").ToString("F2") + ", fala " + g.GetVector("_Fala");
    }

    // ---------------- materiały roślin ----------------
    public static void Rodzaj(string n, out Vector3 wiatr, out float kula, out float przeswit, out bool trawa, out bool stoi, out Color odc)
    {
        wiatr = new Vector3(.055f, .125f, .050f); kula = .34f; przeswit = .95f; trawa = stoi = false; odc = Color.white;
        if (n.StartsWith("trawa_") && !n.StartsWith("trawa_morska")) { trawa = true; kula = 0f; przeswit = .9f; odc = n.Contains("sucha") ? new Color(.84f, .82f, .76f) : new Color(.80f, .88f, .60f); }
        else if (n.StartsWith("s_skala") || n.StartsWith("s_klif") || n.StartsWith("s_pien")) { stoi = true; wiatr = Vector3.zero; kula = 0f; przeswit = 0f; }
        else if (n.StartsWith("skala_") || n.StartsWith("kamien_") || n.StartsWith("kamyki_") || n.StartsWith("drewno_") || n.StartsWith("muszle") || n.StartsWith("koral_mozg") || n.StartsWith("koral_stol") || n.StartsWith("koral_tal") || n.StartsWith("koral_gal") || n.StartsWith("gabka")) { stoi = true; wiatr = Vector3.zero; kula = 0f; przeswit = 0f; }
        else if (n.StartsWith("wodna_") || n.StartsWith("rdestnica") || n.StartsWith("rogatek") || n.StartsWith("trawa_morska")) { wiatr = new Vector3(.16f, .10f, .010f); kula = 0f; przeswit = 1f; }
        else if (n.StartsWith("koral_wach")) { wiatr = new Vector3(.05f, .03f, 0f); kula = 0f; przeswit = .5f; }
        else if (n.StartsWith("lilia") || n.StartsWith("wodorosty")) { wiatr = Vector3.zero; kula = 0f; przeswit = .6f; }
        else if (n.StartsWith("trzcina")) { wiatr = new Vector3(.090f, .080f, .012f); kula = 0f; przeswit = .8f; odc = new Color(.92f, .94f, .82f); }
        else if (n.StartsWith("trawka_drogowa")) { trawa = true; kula = 0f; przeswit = .9f; odc = new Color(.84f, .88f, .66f); }
        else if (n.StartsWith("palma")) { wiatr = new Vector3(.075f, .150f, .045f); kula = .14f; przeswit = 1.05f; odc = new Color(.86f, .92f, .74f); }
        else if (n.StartsWith("dz_")) { odc = new Color(.92f, .98f, .84f); }
        else if (n.StartsWith("baobab")) { wiatr = new Vector3(.006f, .080f, .050f); odc = new Color(.90f, .96f, .80f); }
        else if (n.StartsWith("akacja")) { wiatr = new Vector3(.030f, .100f, .050f); odc = new Color(.90f, .96f, .78f); }
        else if (n.StartsWith("liany")) { wiatr = new Vector3(.120f, .060f, .035f); kula = .20f; }
        else if (n.StartsWith("s_podszyt")) { wiatr = new Vector3(.050f, .090f, .016f); kula = 0f; przeswit = 1.4f; odc = new Color(2.35f, 3.1f, 1.15f); }
        else if (n.StartsWith("banan") || n.StartsWith("paproc") || n.StartsWith("s_paprotka") || n.StartsWith("papirus")) { wiatr = new Vector3(.080f, .150f, .025f); kula = .20f; przeswit = .95f; odc = new Color(.86f, .92f, .76f); }
        else if (n.StartsWith("krzew")) { wiatr = new Vector3(.070f, .140f, .038f); kula = .34f; odc = new Color(.88f, .94f, .76f); }
        else if (n.StartsWith("s_suchy")) { wiatr = new Vector3(.030f, .055f, .010f); kula = .15f; przeswit = .3f; }
    }
    static readonly Dictionary<string, JGlb> pamiec = new Dictionary<string, JGlb>();
    static Color Kol(float[] f) => f == null || f.Length < 3 ? Color.white : new Color(Mathf.LinearToGammaSpace(f[0]), Mathf.LinearToGammaSpace(f[1]), Mathf.LinearToGammaSpace(f[2]), f.Length > 3 ? f[3] : 1f);
    /// <summary>materiał rośliny z pliku GLB; „ob” to obrys modelu, „lisc” obrys samych liści</summary>
    public static Material Roslinny(string roslina, string nazwaMat, Bounds ob, Bounds lisc)
    {
        string pg = R + "Modele/rosliny/" + roslina + ".glb"; if (!pamiec.TryGetValue(pg, out var g)) pamiec[pg] = g = Czytaj(pg); var j = g.materials.FirstOrDefault(x => x.name == nazwaMat) ?? g.materials.FirstOrDefault(x => nazwaMat.StartsWith(x.name)); if (j == null) return null; Rodzaj(roslina, out var w, out float kula, out float prz, out bool trawa, out bool stoi, out var odc);
        var m = Mat("ros_" + roslina + "_" + j.name, "Braxhorn/WyspaRoslina"); bool wyc = j.alphaMode == "MASK", dal = j.name.StartsWith("dal_"); var pb = j.pbrMetallicRoughness; m.SetTexture("_MainTex", T(Obraz(g, pb.baseColorTexture, 'k'))); var nt = T(Obraz(g, j.normalTexture, 'n')); m.SetTexture("_BumpMap", nt); m.SetFloat("_Relief", nt ? 1f : 0f); m.SetTexture("_Orm", T(Obraz(g, pb.metallicRoughnessTexture, 'o')));
        var c = Kol(pb.baseColorFactor); if (wyc || trawa) c *= odc; c.a = 1f; m.SetColor("_Color", c); m.SetFloat("_AlphaClip", wyc ? 1f : 0f); m.SetFloat("_Cutoff", wyc ? j.alphaCutoff : .5f); m.SetFloat("_Szorstkosc", pb.roughnessFactor); m.SetFloat("_Przeswit", wyc || trawa ? prz * (dal ? .7f : 1f) : 0f); m.SetFloat("_Kula", wyc && !trawa ? kula : 0f); m.SetFloat("_Trawa", trawa ? 1f : 0f); m.SetFloat("_Cull", j.doubleSided || wyc ? 0f : 2f); m.doubleSidedGI = wyc;
        float H = Mathf.Max(Mathf.Abs(ob.max.y), Mathf.Abs(ob.min.y), .1f); m.SetVector("_Wiatr", new Vector4(w.x, w.y, wyc && !dal ? w.z : 0f, H)); m.SetVector("_Srodek", new Vector4(lisc.center.x, lisc.center.y, lisc.center.z, Mathf.Max(lisc.extents.x, lisc.extents.y * .8f, lisc.extents.z))); m.renderQueue = wyc ? 2450 : 2000; m.SetOverrideTag("RenderType", wyc ? "TransparentCutout" : "Opaque"); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    /// <summary>zakłada roślinie nowe materiały: wszystkie jej poziomy szczegółów</summary>
    public static int Ubierz(GameObject ko, string roslina, Func<Material, string> czyj = null)
    {
        var ob = new Bounds(); var li = new Bounds(); bool a = false, b = false; foreach (var f in ko.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh) continue; var r = f.GetComponent<MeshRenderer>(); if (!r) continue; var ms = r.sharedMaterials; for (int i = 0; i < f.sharedMesh.subMeshCount && i < ms.Length; i++) { var q = f.sharedMesh.GetSubMesh(i).bounds; if (f.name.EndsWith("LOD2") || f.name.EndsWith("LOD3")) continue; if (!a) { ob = q; a = true; } else ob.Encapsulate(q); if (ms[i] && (ms[i].name.StartsWith("lisc") || ms[i].name.StartsWith("lisć") || ms[i].name.Contains("lisc"))) { if (!b) { li = q; b = true; } else li.Encapsulate(q); } } }
        if (!b) li = ob; int n = 0; foreach (var r in ko.GetComponentsInChildren<MeshRenderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; var q = Roslinny(roslina, ms[i].name, ob, li); if (q) { ms[i] = q; n++; } } r.sharedMaterials = ms; } return n;
    }

    // ---------------- budowle, skały, pojazdy: materiały miasta zamiast materiałów z pliku ----------------
    public static Material Budowlany(string glb, string nazwaMat)
    {
        if (!pamiec.TryGetValue(glb, out var g)) pamiec[glb] = g = Czytaj(glb); var j = g.materials.FirstOrDefault(x => x.name == nazwaMat); if (j == null) return null; var pb = j.pbrMetallicRoughness ?? new JPbr(); string ok = Obraz(g, pb.baseColorTexture, 'k'), oo = Obraz(g, pb.metallicRoughnessTexture, 'o'), on = Obraz(g, j.normalTexture, 'n'), oe = Obraz(g, j.emissiveTexture, 'e'); bool przez = j.alphaMode == "BLEND", wyc = j.alphaMode == "MASK";
        var c = Kol(pb.baseColorFactor); string kl = string.Join("|", ok, oo, on, oe, c.ToString("F3"), pb.roughnessFactor.ToString("F3", Inv), pb.metallicFactor.ToString("F3", Inv), przez, wyc, j.alphaCutoff, j.doubleSided, string.Join(",", j.emissiveFactor ?? new float[0]), j.extensions?.KHR_materials_emissive_strength?.emissiveStrength ?? 1f); var by = System.Text.Encoding.UTF8.GetBytes(kl); string nz = "bud_" + string.Concat(j.name.Where(char.IsLetterOrDigit)) + "_" + Skrot(by, 0, by.Length).Substring(0, 6); string sc = MA + nz + ".mat"; var jest = AssetDatabase.LoadAssetAtPath<Material>(sc); if (jest && zrobione.Contains(nz)) return jest;
        var m = Mat(nz, "Braxhorn/ChampionsPBR"); zrobione.Add(nz); m.SetTexture("_MainTex", T(ok)); m.SetColor("_Color", c); m.SetTexture("_BumpMap", T(on)); m.SetFloat("_BumpScale", on == null ? 0f : j.normalTexture.scale <= 0f ? 1f : j.normalTexture.scale); m.SetFloat("_NormalEncoding", on == null ? 1f : 0f); m.SetTexture("_ARM", T(oo)); m.SetFloat("_Roughness", pb.roughnessFactor); m.SetFloat("_Metallic", pb.metallicFactor); m.SetFloat("_UseARMForAO", oo != null && j.occlusionTexture != null && j.occlusionTexture.index >= 0 ? 1f : 0f); m.SetFloat("_VertexTint", 0f);
        m.SetFloat("_AlphaClip", wyc ? 1f : 0f); m.SetFloat("_Cutoff", wyc ? j.alphaCutoff : 0f); m.SetFloat("_Cull", j.doubleSided ? 0f : 2f); m.SetFloat("_Transparent", przez ? 1f : 0f); m.SetFloat("_SrcBlend", przez ? 5f : 1f); m.SetFloat("_DstBlend", przez ? 10f : 0f); m.SetFloat("_ZWrite", przez ? 0f : 1f); m.renderQueue = przez ? 3000 : wyc ? 2450 : 2000; m.SetOverrideTag("RenderType", przez ? "Transparent" : wyc ? "TransparentCutout" : "Opaque");
        if (j.name == "tynk") { m.SetColor("_Color", new Color(.86f, .78f, .66f)); m.SetFloat("_BumpScale", 2f); } else if (on != null) m.SetFloat("_BumpScale", Mathf.Max(1.25f, m.GetFloat("_BumpScale"))); var em = j.emissiveFactor; float si = Mathf.Max(1f, j.extensions?.KHR_materials_emissive_strength?.emissiveStrength ?? 1f); if (em != null && em.Length == 3 && em[0] + em[1] + em[2] > .001f) { m.SetTexture("_EmissionMap", T(oe)); m.SetColor("_EmissionColor", new Color(em[0] * si, em[1] * si, em[2] * si)); } else m.SetColor("_EmissionColor", Color.black); EditorUtility.SetDirty(m); return m;
    }
    static readonly HashSet<string> zrobione = new HashSet<string>();
    public static string Budowle(Scene s)
    {
        zrobione.Clear(); pamiec.Clear(); var kor = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | modele"); if (!kor) return "nie ma modeli"; int n = 0, wo = 0, bez = 0; foreach (Transform t in kor.transform)
        {
            var zr = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject); string p = zr ? AssetDatabase.GetAssetPath(zr) : ""; if (!p.EndsWith(".glb")) continue; foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var org = PrefabUtility.GetCorrespondingObjectFromOriginalSource(r); var ms = (org ? org : r).sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; string nm = ms[i].name; Material q = nm.StartsWith("woda_") ? Woda(p, nm) : nm.StartsWith("flaga") ? Flaga(p, nm) : Budowlany(p, nm); if (nm.StartsWith("woda_")) wo++; if (q) { ms[i] = q; n++; } else bez++; }
                r.sharedMaterials = ms; if (ms.Length > 0 && ms[0] && ms[0].shader.name == "Braxhorn/WyspaWoda") { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
            }
        }
        return "materiałów na budowlach i skałach " + n + ", wody " + wo + ", nieprzerobionych " + bez + ", różnych " + zrobione.Count;
    }
    static Material Flaga(string glb, string n)
    {
        if (!pamiec.TryGetValue(glb, out var g)) pamiec[glb] = g = Czytaj(glb); var j = g.materials.First(x => x.name == n); var m = Mat("wyspa_" + n, "Braxhorn/WyspaRoslina"); m.SetTexture("_MainTex", T(Obraz(g, j.pbrMetallicRoughness?.baseColorTexture, 'k'))); m.SetFloat("_Trawa", 2f); m.SetFloat("_AlphaClip", 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_Szorstkosc", .8f); m.SetFloat("_Przeswit", .35f); m.SetFloat("_Relief", 0f); m.SetVector("_Wiatr", new Vector4(0f, 0f, 0f, 4f)); m.renderQueue = 2000; EditorUtility.SetDirty(m); return m;
    }
    static Material Woda(string glb, string n)
    {
        if (!pamiec.TryGetValue(glb, out var g)) pamiec[glb] = g = Czytaj(glb); var j = g.materials.First(x => x.name == n); var m = Mat("wyspa_" + n, "Braxhorn/WyspaWoda"); m.SetTexture("_MainTex", T(Obraz(g, j.pbrMetallicRoughness?.baseColorTexture, 'k'))); m.SetTexture("_BumpMap", T(Obraz(g, j.normalTexture, 'n'))); float ty = n.Contains("jezioro") ? 0f : n.Contains("rzeka") ? 1f : n.Contains("wodospad") ? 2f : 3f; m.SetFloat("_Typ", ty); m.SetFloat("_Plyn", ty == 2f ? .62f : .45f); m.renderQueue = ty > 1.5f ? 2960 : 2940; EditorUtility.SetDirty(m); return m;
    }

    // ---------------- niebo i światło jak na zdjęciach ----------------
    public static string Niebo(Scene s)
    {
        var sk = RenderSettings.skybox; if (!sk) return "scena nie ma nieba"; string p = MA + "Wyspa_Niebo.mat"; Katalog(MA); if (AssetDatabase.GetAssetPath(sk) != p) { AssetDatabase.DeleteAsset(p); var q = new Material(sk); AssetDatabase.CreateAsset(q, p); sk = q; RenderSettings.skybox = sk; }
        // góry stoją przy mieście, tutaj dookoła jest otwarte morze: wycinek krajobrazu zostaje pusty, a poniżej horyzontu dalej jest mgła
        sk.SetVector("_GoryZakres", new Vector4(0f, 360f, -91f, -90.5f)); EditorUtility.SetDirty(sk); int daleko = 0; foreach (var r in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true))) if (r.name.Contains("far sea")) { r.gameObject.SetActive(false); daleko++; } EditorSceneManager.MarkSceneDirty(s); return "niebo bez gór miasta (jest " + sk.GetFloat("_GoryJest") + "), dalekie morze miasta schowane " + daleko + ", słońce " + (RenderSettings.sun ? RenderSettings.sun.intensity.ToString("F2") + " " + RenderSettings.sun.color : "brak") + ", niebo " + RenderSettings.ambientMode + " " + RenderSettings.ambientSkyColor + " " + RenderSettings.ambientEquatorColor + " " + RenderSettings.ambientGroundColor + ", mgła " + RenderSettings.fog + " " + RenderSettings.fogMode + " " + RenderSettings.fogDensity + " " + RenderSettings.fogColor;
    }

    // ---------------- wypożyczalnia: jeepy, skutery i łodzie tam, gdzie postawił je kolega ----------------
    [Serializable] public sealed class PMiejsce { public float x, y, z, obrot_y; public string model; }
    [Serializable] public sealed class PPlik { public PMiejsce[] jeepy, skutery, lodzie; }
    static readonly Dictionary<string, string> Barwy = new Dictionary<string, string> { { "piaskowy", "PIASKOWY" }, { "oliwkowy", "OLIWKOWY" }, { "czarny", "CZARNY" }, { "czerwony", "CZERWONY" }, { "turkus", "TURKUSOWY" }, { "bialy", "BIAŁY" }, { "pomaranczowy", "POMARAŃCZOWY" }, { "granatowy", "GRANATOWY" }, { "mietowy", "MIĘTOWY" }, { "zolty", "ŻÓŁTY" }, { "niebieski", "NIEBIESKI" }, { "rozowy", "RÓŻOWY" }, { "zielony", "ZIELONY" } };
    public static string Pojazdy(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | pojazdy").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | pojazdy").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); var d = JsonUtility.FromJson<PPlik>(File.ReadAllText(R + "Dane/punkty_startowe.json")); Physics.SyncTransforms(); int j = 0, sk = 0, lo = 0; var brak = new List<string>();
        foreach (var m in d.jeepy) if (Jeep(kor, m)) j++; else brak.Add(m.model); foreach (var m in d.skutery) if (Stojacy(kor, m, "Modele/pojazdy/skuter_braxhorn_island_8_kolorow.glb", "SKUTER ", true)) sk++; else brak.Add(m.model); foreach (var m in d.lodzie) if (Stojacy(kor, m, "Modele/pojazdy/lodz_braxhorn_laguna_4_kolory.glb", "ŁÓDŹ ", false)) lo++; else brak.Add(m.model);
        return "jeepów do jazdy " + j + ", skuterów " + sk + ", łodzi " + lo + (brak.Count > 0 ? ", brak " + string.Join(", ", brak) : "");
    }
    static string Barwa(string m) { string b = m.Substring(m.LastIndexOf('_') + 1); return Barwy.TryGetValue(b, out var n) ? n : b.ToUpperInvariant(); }
    static Transform Znajdz(Transform t, string n) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n);
    // sam model z pliku, z materiałami miasta i trzema poziomami szczegółów
    static GameObject Model(string glb, string nazwa, Transform rodzic)
    {
        var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + glb); if (!z) return null; var w = Znajdz(z.transform, nazwa); if (!w) return null; var g = Object.Instantiate(w.gameObject, rodzic, false); g.name = nazwa; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one * K; var b = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i]) ms[i] = Budowlany(R + glb, ms[i].name) ?? ms[i]; r.sharedMaterials = ms; b[r.name.EndsWith("_LOD1") ? 1 : r.name.EndsWith("_LOD2") ? 2 : 0].Add(r); if (r.name.StartsWith("szklo")) r.shadowCastingMode = ShadowCastingMode.Off; }
        var l = rodzic.gameObject.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(.16f, b[0].ToArray()), new LOD(.045f, b[1].ToArray()), new LOD(.004f, b[2].ToArray()) }); l.RecalculateBounds(); return g;
    }
    static Bounds Lokalnie(Transform t) { var b = new Bounds(); bool a = false; foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh || f.name.Contains("_LOD")) continue; var q = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = t.InverseTransformPoint(f.transform.TransformPoint(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))); if (!a) { b = new Bounds(p, Vector3.zero); a = true; } else b.Encapsulate(p); } } return b; }
    static float Ziemia(Vector3 p) => Physics.Raycast(p + Vector3.up * 2.2f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : p.y;
    static bool Jeep(Transform kor, PMiejsce m)
    {
        var root = new GameObject("BRAXHORN SAFARI " + Barwa(m.model)); root.transform.SetParent(kor, false); var p = Poz + new Vector3(m.x, m.y, m.z) * K; p.y = Ziemia(p); root.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, m.obrot_y, 0f)); var g = Model("Modele/pojazdy/jeep_braxhorn_safari_8_kolorow.glb", m.model, root.transform); if (!g) { Object.DestroyImmediate(root); return false; }
        if (Znajdz(g.transform, "kolo_przod_lewe") is Transform kp && root.transform.InverseTransformPoint(kp.position).z < 0f) g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); var b = Lokalnie(root.transform); var box = root.AddComponent<BoxCollider>(); float spod = .46f * K; /* prześwit: kłoda z parkingu i próg przechodzą pod spodem, koła po nich przejeżdżają (20:56: „jest kolizja i nie mogę wyjechać”) */ box.center = new Vector3(0f, (b.max.y + spod) * .5f, b.center.z); box.size = new Vector3(Mathf.Min(b.size.x, 1.86f * K), b.max.y - spod, b.size.z); var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        Transform W(string n) => Znajdz(g.transform, n); Transform Pusty(string n, Vector3 q, Transform r = null) { var t = new GameObject(n).transform; t.SetParent(r ? r : root.transform, false); t.localPosition = q; return t; } float lewo = -1f; if (W("kierownica") is Transform k0) lewo = Mathf.Sign(root.transform.InverseTransformPoint(k0.position).x);
        // koła: w pliku kolegi oś koła idzie wzdłuż Z i jest obrócona, a auto miasta kręci wokół X (20:51: „koła kręcą się bokiem”). Każde koło dostaje prostą oś auta, a samo zostaje tak, jak stało
        var toczy = new List<Transform>(); var skreca = new List<Transform>(); foreach (var n in new[] { "kolo_przod_lewe", "kolo_przod_prawe", "kolo_tyl_lewe", "kolo_tyl_prawe" }) { var kw = W(n); if (!kw) continue; var m0 = root.transform.InverseTransformPoint(kw.position); Transform rodz = root.transform; if (n.Contains("przod")) { rodz = Pusty("skręt " + n, m0); skreca.Add(rodz); m0 = Vector3.zero; } var os = Pusty("oś " + n, m0, rodz); kw.SetParent(os, true); toczy.Add(os); }
        var car = root.AddComponent<BraxChampionsCar>(); car.bodyCollider = box; car.przeswit = spod; car.kameraDal = 1.55f; car.kameraWyzej = .75f; car.driverSeat = Pusty("fotel kierowcy", new Vector3(lewo * .37f, .95f, -.22f) * K); car.doorApproach = Pusty("podejście do drzwi kierowcy", new Vector3(lewo * 1.62f, .04f, -.22f) * K); car.doorAxis = Vector3.down; car.worldScale = K; car.wheelbase = 2.72f * K; car.maxSpeed = 105f / 3.6f * K; car.reverseMaxSpeed = 25f / 3.6f * K; car.acceleration = 5.2f * K; car.braking = 10f * K; car.coastDecel = 4f * K; car.interactionRadius = 2.6f * K; car.climbStep = .55f; car.climbRate = 5.5f; car.dropRate = 9f; car.maxGroundStep = 1.4f; car.maxSteer = 27f; car.promienToczenia = .425f; car.rollingWheels = toczy.ToArray(); car.steeringWheels = skreca.ToArray();
        // kierownica kręci się wokół swojej kolumny
        if (W("kierownica") is Transform ki) { var o = ki.up; if (Vector3.Dot(o, root.transform.forward) < 0f) o = -o; var sp = Pusty("kierownica oś", root.transform.InverseTransformPoint(ki.position)); sp.rotation = Quaternion.LookRotation(o, root.transform.up); ki.SetParent(sp, true); car.kierownicaModelu = sp; }
        var zaw = Drzwi(root.transform, W("nadwozie"), lewo); if (zaw) { car.doorHinge = zaw; var lg = root.GetComponent<LODGroup>(); var ls = lg.GetLODs(); ls[0].renderers = ls[0].renderers.Concat(zaw.GetComponentsInChildren<Renderer>(true)).ToArray(); lg.SetLODs(ls); }
        car.engineAudioAnchor = Pusty("silnik (dźwięk 3D)", new Vector3(0f, .9f, 1.5f) * K); AudioClip Dz(string q) => AssetDatabase.LoadAssetAtPath<AudioClip>(q); /* prawdziwe nagrania silnika z miasta; pętle z paczki są liczone, nie nagrane */ car.engineIdleClip = Dz("Assets/Source/Mistrzowie/Audio/BraxCar/v8_idle_850.ogg"); car.engineRevClip = Dz("Assets/Source/Mistrzowie/Audio/BraxCar/v8_low_2200.ogg"); car.engineHighClip = Dz("Assets/Source/Mistrzowie/Audio/BraxCar/v8_high_4800.ogg"); return true;
    }
    // ---------------- drzwi kierowcy: wycięte z nadwozia dokładnie po szczelinach, które narysował kolega ----------------
    static Mesh cialoCiete, drzwiCiete; static int wierzchCiete;
    static readonly Vector2[] Zarys = { new Vector2(.44f, .598f), new Vector2(-.38f, .598f), new Vector2(-.47f, .68f), new Vector2(-.52f, .80f), new Vector2(-.52f, 1.12f), new Vector2(-.445f, 1.32f), new Vector2(.44f, 1.32f) };   // (przód–tył, wysokość) w metrach auta
    struct Wz { public Vector3 p, n; public Vector2 u; public Vector4 t; public static Wz L(Wz a, Wz b, float k) => new Wz { p = Vector3.Lerp(a.p, b.p, k), n = Vector3.Lerp(a.n, b.n, k), u = Vector2.Lerp(a.u, b.u, k), t = Vector4.Lerp(a.t, b.t, k) }; }
    static Transform Drzwi(Transform root, Transform nad, float lewo)
    {
        if (!nad) return null; var mf = nad.GetComponent<MeshFilter>(); var mr = nad.GetComponent<MeshRenderer>(); var me = mf.sharedMesh; if (!me || !me.isReadable) return null; var na = root.worldToLocalMatrix * nad.localToWorldMatrix; var od = na.inverse; var zaw0 = new Vector3(lewo * .855f, .95f, .44f) * K; string pc = R + "jeep_nadwozie_bez_drzwi.asset", pd = R + "jeep_drzwi.asset";
        if (!cialoCiete || wierzchCiete != me.vertexCount)
        {
            var P = me.vertices; var N1 = me.normals; var U = me.uv; var T1 = me.tangents; bool ma = T1 != null && T1.Length == P.Length; var A = new Vector3[P.Length]; for (int i = 0; i < P.Length; i++) A[i] = na.MultiplyPoint3x4(P[i]) / K; Wz V(int i) => new Wz { p = P[i], n = N1[i], u = U.Length > 0 ? U[i] : Vector2.zero, t = ma ? T1[i] : new Vector4(1f, 0f, 0f, 1f) }; Vector2 Rz(Vector3 p) { var q = na.MultiplyPoint3x4(p) / K; return new Vector2(q.z, q.y); }
            var kr = new List<(Vector2 a, Vector2 n)>(); for (int i = 0; i < Zarys.Length; i++) { var a = Zarys[i]; var b = Zarys[(i + 1) % Zarys.Length]; var n = new Vector2(-(b - a).y, (b - a).x).normalized; var sr = Zarys.Aggregate(Vector2.zero, (x, y) => x + y) / Zarys.Length; if (Vector2.Dot(sr - a, n) < 0f) n = -n; kr.Add((a, n)); } bool Wew(Vector2 q, float z = 0f) => kr.All(e => Vector2.Dot(q - e.a, e.n) >= z);
            var bC = new Bud(me.subMeshCount); var bD = new Bud(me.subMeshCount);
            for (int s = 0; s < me.subMeshCount; s++)
            {
                var t = me.GetTriangles(s); var kl = new Dictionary<Vector3, int>(); var ro = new List<int>(); int Id(int v) { var q = new Vector3(Mathf.Round(P[v].x * 5000f), Mathf.Round(P[v].y * 5000f), Mathf.Round(P[v].z * 5000f)); if (!kl.TryGetValue(q, out int k)) { k = ro.Count; kl[q] = k; ro.Add(k); } return k; } int F(int a) { while (ro[a] != a) { ro[a] = ro[ro[a]]; a = ro[a]; } return a; }
                var gd = new int[t.Length / 3]; for (int i = 0; i < t.Length; i += 3) { int a = F(Id(t[i])), b = F(Id(t[i + 1])); ro[b] = a; int c = F(Id(t[i + 2])); ro[c] = F(a); gd[i / 3] = Id(t[i]); } var ob = new Dictionary<int, Bounds>(); for (int i = 0; i < t.Length; i += 3) { int g = F(gd[i / 3]); for (int q = 0; q < 3; q++) { var w = A[t[i + q]]; if (!ob.TryGetValue(g, out var bb)) ob[g] = new Bounds(w, Vector3.zero); else { bb.Encapsulate(w); ob[g] = bb; } } }
                for (int i = 0; i < t.Length; i += 3)
                {
                    var bb = ob[F(gd[i / 3])]; float mb = Mathf.Min(A[t[i]].x * lewo, Mathf.Min(A[t[i + 1]].x * lewo, A[t[i + 2]].x * lewo)); bool caly = bb.size.z < 1.02f && bb.size.y < .75f; bool bok = bb.center.x * lewo > .5f || !caly;
                    if (mb < .70f || !bok) { bC.Troj(s, V(t[i]), V(t[i + 1]), V(t[i + 2])); continue; }
                    // drobne części (klamka, naklejka, ramka, boczek) idą w całości tam, gdzie mają środek; lusterko i zawiasy zostają na aucie
                    if (caly) { (Wew(new Vector2(bb.center.z, bb.center.y)) && bb.max.y < 1.34f && bb.min.z > -.56f && bb.max.z < .47f ? bD : bC).Troj(s, V(t[i]), V(t[i + 1]), V(t[i + 2])); continue; }
                    var w0 = new List<Wz> { V(t[i]), V(t[i + 1]), V(t[i + 2]) }; foreach (var (a, n) in kr) { if (w0.Count < 3) break; var w1 = new List<Wz>(); var w2 = new List<Wz>(); for (int q = 0; q < w0.Count; q++) { var x = w0[q]; var y = w0[(q + 1) % w0.Count]; float dx = Vector2.Dot(Rz(x.p) - a, n), dy = Vector2.Dot(Rz(y.p) - a, n); if (dx >= 0f) w1.Add(x); if (dx <= 0f) w2.Add(x); if (dx > 0f && dy < 0f || dx < 0f && dy > 0f) { var c = Wz.L(x, y, dx / (dx - dy)); w1.Add(c); w2.Add(c); } } for (int q = 1; q + 1 < w2.Count; q++) bC.Troj(s, w2[0], w2[q], w2[q + 1]); w0 = w1; } for (int q = 1; q + 1 < w0.Count; q++) bD.Troj(s, w0[0], w0[q], w0[q + 1]);
                }
            }
            // grubość blachy: brzeg drzwi i brzeg otworu (dół, tył, przód)
            int la = 0; for (int s = 0; s < mr.sharedMaterials.Length; s++) if (mr.sharedMaterials[s] && mr.sharedMaterials[s].name.Contains("lakier") && !mr.sharedMaterials[s].name.Contains("dach")) la = s; float x0 = lewo * .765f, x1 = lewo * .853f; for (int i = 0; i < Zarys.Length; i++)
            {
                var a = Zarys[i]; var b = Zarys[(i + 1) % Zarys.Length]; if (a.y > 1.3f && b.y > 1.3f) continue; if (a.y > 1.29f) a = Vector2.Lerp(b, a, (1.29f - b.y) / (a.y - b.y)); if (b.y > 1.29f) b = Vector2.Lerp(a, b, (1.29f - a.y) / (b.y - a.y)); var n = kr[i].n; Wz Q(float x, Vector2 q, Vector3 nn) => new Wz { p = od.MultiplyPoint3x4(new Vector3(x, q.y, q.x) * K), n = od.MultiplyVector(nn).normalized, u = q, t = new Vector4(1f, 0f, 0f, 1f) }; void Pas(Bud c, Vector2 pa, Vector2 pb, Vector3 nn) { var q = new[] { Q(x0, pa, nn), Q(x1, pa, nn), Q(x1, pb, nn), Q(x0, pb, nn) }; bool pr = Vector3.Dot(Vector3.Cross(q[1].p - q[0].p, q[2].p - q[0].p), q[0].n) > 0f; if (pr) { c.Troj(la, q[0], q[1], q[2]); c.Troj(la, q[0], q[2], q[3]); } else { c.Troj(la, q[0], q[2], q[1]); c.Troj(la, q[0], q[3], q[2]); } }
                Pas(bC, a - n * .004f, b - n * .004f, new Vector3(0f, n.y, n.x)); Pas(bD, a + n * .004f, b + n * .004f, new Vector3(0f, -n.y, -n.x));
            }
            cialoCiete = bC.Siatka("jeep_nadwozie_bez_drzwi", Matrix4x4.identity); drzwiCiete = bD.Siatka("jeep_drzwi", Matrix4x4.Translate(-zaw0) * na); if (bD.T.Sum(x => x.Count) < 300) { cialoCiete = drzwiCiete = null; Debug.LogWarning("BRAX_WYSPA drzwi jeepa: za mało trójkątów"); return null; } wierzchCiete = me.vertexCount; AssetDatabase.DeleteAsset(pc); AssetDatabase.CreateAsset(cialoCiete, pc); AssetDatabase.DeleteAsset(pd); AssetDatabase.CreateAsset(drzwiCiete, pd);
        }
        mf.sharedMesh = cialoCiete; var z = new GameObject("zawias drzwi kierowcy").transform; z.SetParent(root, false); z.localPosition = zaw0; z.gameObject.AddComponent<MeshFilter>().sharedMesh = drzwiCiete; z.gameObject.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials; return z;
    }
    sealed class Bud
    {
        readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<Vector4> tg = new List<Vector4>(); public readonly List<int>[] T; readonly Dictionary<(Vector3, Vector3, Vector2), int> d = new Dictionary<(Vector3, Vector3, Vector2), int>();
        public Bud(int k) { T = new List<int>[k]; for (int i = 0; i < k; i++) T[i] = new List<int>(); }
        int W(Wz w) { var q = (w.p, w.n, w.u); if (d.TryGetValue(q, out int i)) return i; i = p.Count; p.Add(w.p); n.Add(w.n.normalized); u.Add(w.u); tg.Add(w.t); d[q] = i; return i; }
        public void Troj(int s, Wz a, Wz b, Wz c) { T[s].Add(W(a)); T[s].Add(W(b)); T[s].Add(W(c)); }
        public Mesh Siatka(string nz, Matrix4x4 m) { var r = new Mesh { name = nz, indexFormat = IndexFormat.UInt32 }; bool id = m.isIdentity; if (!id) for (int i = 0; i < p.Count; i++) { p[i] = m.MultiplyPoint3x4(p[i]); n[i] = m.MultiplyVector(n[i]).normalized; var v = m.MultiplyVector(tg[i]).normalized; tg[i] = new Vector4(v.x, v.y, v.z, tg[i].w); } r.SetVertices(p); r.SetNormals(n); r.SetUVs(0, u); r.SetTangents(tg); r.subMeshCount = T.Length; for (int i = 0; i < T.Length; i++) r.SetTriangles(T[i], i); r.RecalculateBounds(); return r; }
    }
    static bool Stojacy(Transform kor, PMiejsce m, string glb, string nazwa, bool naZiemi)
    {
        var root = new GameObject("BRAXHORN " + nazwa + Barwa(m.model)); root.transform.SetParent(kor, false); var p = Poz + new Vector3(m.x, m.y, m.z) * K; if (naZiemi) p.y = Ziemia(p); root.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, m.obrot_y, 0f)); var g = Model(glb, m.model, root.transform); if (!g) { Object.DestroyImmediate(root); return false; }
        var b = Lokalnie(root.transform); var c = root.AddComponent<BoxCollider>(); c.center = b.center; c.size = naZiemi ? b.size : new Vector3(b.size.x, b.size.y * .45f, b.size.z); if (!naZiemi) c.center = new Vector3(b.center.x, b.min.y + b.size.y * .225f, b.center.z); return true;
    }

    // ---------------- pomost z prawdziwych desek (właściciel 26.12, 20:18: „mostek tragedia, strasznie sztuczny”) ----------------
    static readonly int[] Rzedy = { 40, 118, 197, 276, 355, 434, 512, 590, 669, 748, 826, 906, 986 };   // gdzie na zdjęciu drewna kończą się deski (piksele z 1024)
    public static string Pomost(Scene s)
    {
        const string glb = R + "Modele/budowle/1_przystan.glb"; var kor = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | modele"); if (!kor) return "nie ma modeli"; var mf = kor.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x => x.name == "pomost_przystan"); if (!mf) return "nie ma pomostu"; var org = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); var zr = org && org.sharedMesh ? org.sharedMesh : mf.sharedMesh; if (!zr.isReadable) return "siatka pomostu nieczytelna"; var nazwy = (org ? org : mf).GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "").ToArray();
        // stare deski (jedna deska na 8,5 m, trzy różne na jednej) znikają, reszta pomostu zostaje
        var ko = Object.Instantiate(zr); ko.name = "pomost_bez_desek"; var v = zr.vertices; var w = new bool[v.Length]; for (int i = 0; i < v.Length; i++) { var q = (mf.transform.TransformPoint(v[i]) - Poz) / K; w[i] = q.x > -24.5f && q.x < -15.5f && q.z > -456.2f && q.z < -325.8f && q.y > 3.36f && q.y < 3.52f; } int wyc = 0; for (int k = 0; k < zr.subMeshCount; k++) { if (k >= nazwy.Length || nazwy[k] != "deska") continue; var t = zr.GetTriangles(k); var l = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (w[t[i]] && w[t[i + 1]] && w[t[i + 2]]) wyc++; else { l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); } ko.SetTriangles(l, k); }
        if (wyc < 3000) return "nie poznaję starych desek (trójkątów " + wyc + ")"; AssetDatabase.DeleteAsset(R + "pomost_bez_desek.asset"); AssetDatabase.CreateAsset(ko, R + "pomost_bez_desek.asset"); mf.sharedMesh = ko;
        var P = new List<Vector3>(); var N0 = new List<Vector3>(); var U = new List<Vector2>(); var C = new List<Color>(); var T0 = new List<int>(); var los = new System.Random(26); float L(float a, float b) => a + (float)los.NextDouble() * (b - a);
        void Cz(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color kl) { int i = P.Count; P.Add(a); P.Add(b); P.Add(c); P.Add(d); for (int q = 0; q < 4; q++) { N0.Add(n); C.Add(kl); } U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud); bool pr = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f; T0.Add(i); T0.Add(pr ? i + 1 : i + 2); T0.Add(pr ? i + 2 : i + 1); T0.Add(i); T0.Add(pr ? i + 2 : i + 3); T0.Add(pr ? i + 3 : i + 2); }
        const float sz = .186f, krok = .203f, faz = .007f, gr = .045f; int desek = 0; static float Kladka(float z) => z < -326f ? 3.482f : Mathf.Lerp(3.482f, 3.945f, (z + 326f) / 32.4f); for (float z = -455.86f; z < -293.6f; z += krok)
        {
            float x = -24.27f, kon = -15.73f, pierwsza = L(1.5f, 3.4f); bool pocz = true; while (x < kon - .05f)
            {
                float dl = pocz ? pierwsza : L(2.5f, 3.6f); pocz = false; if (kon - x - dl < 1.1f) dl = kon - x; float x0 = x + .003f, x1 = x + dl - .003f; x += dl; desek++;
                float y = Kladka(z) + L(-.006f, .005f), pz = z + L(-.003f, .003f), ob = L(-.004f, .004f), kr = L(-.0035f, .0035f), ja = L(.70f, 1.10f), cz = L(0f, 1f); var kl = new Color(ja * Mathf.Lerp(1.03f, .96f, cz), ja, ja * Mathf.Lerp(.94f, 1.05f, cz), 1f);
                int rz = los.Next(Rzedy.Length - 1); float v0 = 1f - (Rzedy[rz] + 5f) / 1024f, v1 = 1f - (Rzedy[rz + 1] - 5f) / 1024f, vb0 = 1f - (Rzedy[rz] + 1f) / 1024f, vb1 = 1f - (Rzedy[rz + 1] - 1f) / 1024f, u0 = L(0f, 1f), du = (x1 - x0) / 2.47f * (los.Next(2) == 0 ? 1f : -1f);
                Vector3 G(float px, float bok, float dol) { float yy = y + ob * bok / (sz * .5f) + kr * ((px - x0) / (x1 - x0) * 2f - 1f) - dol; return new Vector3(px, yy, pz + bok); } float h = sz * .5f; Vector2 q0 = new Vector2(u0, v0), q1 = new Vector2(u0 + du, v0), q2 = new Vector2(u0 + du, v1), q3 = new Vector2(u0, v1), b0 = new Vector2(u0, vb0), b1 = new Vector2(u0 + du, vb0), b2 = new Vector2(u0 + du, vb1), b3 = new Vector2(u0, vb1);
                Cz(G(x0 + faz, -h + faz, 0f), G(x1 - faz, -h + faz, 0f), G(x1 - faz, h - faz, 0f), G(x0 + faz, h - faz, 0f), Vector3.up, q0, q1, q2, q3, kl); var n1 = new Vector3(0f, .7f, -.7f); var n2 = new Vector3(0f, .7f, .7f); var ci = kl * .62f; ci.a = 1f; var cb = kl * .42f; cb.a = 1f;
                Cz(G(x0, -h, faz), G(x1, -h, faz), G(x1 - faz, -h + faz, 0f), G(x0 + faz, -h + faz, 0f), n1, b0, b1, q1, q0, ci); Cz(G(x0, h, faz), G(x1, h, faz), G(x1 - faz, h - faz, 0f), G(x0 + faz, h - faz, 0f), n2, b3, b2, q2, q3, ci); Cz(G(x0, -h, faz), G(x1, -h, faz), G(x1, -h, gr), G(x0, -h, gr), Vector3.back, b0, b1, b1, b0, cb); Cz(G(x0, h, faz), G(x1, h, faz), G(x1, h, gr), G(x0, h, gr), Vector3.forward, b3, b2, b2, b3, cb);
                Cz(G(x0, -h, faz), G(x0, h, faz), G(x0 + faz, h - faz, 0f), G(x0 + faz, -h + faz, 0f), new Vector3(-.7f, .7f, 0f), q0, q3, q3, q0, ci); Cz(G(x1, -h, faz), G(x1, h, faz), G(x1 - faz, h - faz, 0f), G(x1 - faz, -h + faz, 0f), new Vector3(.7f, .7f, 0f), q1, q2, q2, q1, ci); Cz(G(x0, -h, faz), G(x0, h, faz), G(x0, h, gr), G(x0, -h, gr), Vector3.left, q0, q3, q3, q0, cb); Cz(G(x1, -h, faz), G(x1, h, faz), G(x1, h, gr), G(x1, -h, gr), Vector3.right, q1, q2, q2, q1, cb);
                // łby gwoździ przy końcach i na legarach
                foreach (float gx in new[] { x0 + .055f, x1 - .055f, (x0 + x1) * .5f }) foreach (float gb in new[] { -h * .52f, h * .52f }) { float a = L(0f, 1.5f), r = .0075f; Vector3 O(float k) => G(gx + L(-.004f, .004f) * 0f + Mathf.Cos(a + k) * r, gb + Mathf.Sin(a + k) * r, -.0016f); var ck = new Color(.16f, .13f, .115f, 1f); var uu = new Vector2(u0 + .1f, v0); Cz(O(0f), O(1.571f), O(3.1416f), O(4.712f), Vector3.up, uu, uu, uu, uu, ck); }
            }
        }
        var m0 = new Mesh { name = "deski_pomostu", indexFormat = IndexFormat.UInt32 }; m0.SetVertices(P); m0.SetNormals(N0); m0.SetUVs(0, U); m0.SetColors(C); m0.SetTriangles(T0, 0); m0.RecalculateTangents(); m0.RecalculateBounds(); AssetDatabase.DeleteAsset(R + "deski_pomostu.asset"); AssetDatabase.CreateAsset(m0, R + "deski_pomostu.asset");
        var dr = Budowlany(glb, "drewno"); if (!dr) return "nie ma materiału drewna"; string sc = MA + "pomost_deski.mat"; AssetDatabase.DeleteAsset(sc); var mat = new Material(dr) { name = "pomost_deski" }; mat.SetFloat("_VertexTint", 1f); mat.SetFloat("_BumpScale", 1.25f); mat.SetColor("_Color", new Color(.60f, .57f, .53f)); /* 28.12.2026: szare, spłowiałe deski, w słońcu nie świecą na biało */ AssetDatabase.CreateAsset(mat, sc);
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | deski pomostu").ToList()) Object.DestroyImmediate(x); var go = new GameObject("Wyspa | deski pomostu"); SceneManager.MoveGameObjectToScene(go, s); go.transform.position = Poz; go.transform.localScale = Vector3.one * K; go.AddComponent<MeshFilter>().sharedMesh = m0; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        // pomost kolegi kończył się trzy metry nad piaskiem, a brama wisiała w powietrzu (właściciel 26.12, 21:22, zdjęcie): kładka idzie dalej, prosto pod budynek powitalny, słupy stoją w ziemi
        var bal = Budowlany(glb, "bal"); var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).First(x => x); float Zie(float x, float z) { var p = Poz + new Vector3(x, 0f, z) * K; return (te.SampleHeight(p) + te.transform.position.y - Poz.y) / K; } int sl = 0;
        void Bal(Vector3 a, Vector3 b, float gru, bool zderz = false) { var o = GameObject.CreatePrimitive(PrimitiveType.Cylinder); o.name = "bal"; Object.DestroyImmediate(o.GetComponent<Collider>()); o.transform.SetParent(go.transform, false); o.transform.localPosition = (a + b) * .5f; o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); o.transform.localScale = new Vector3(gru, (b - a).magnitude * .5f, gru); o.GetComponent<MeshRenderer>().sharedMaterial = bal; if (zderz) { var c = o.AddComponent<CapsuleCollider>(); c.radius = .5f; c.height = 2f; } sl++; }
        foreach (float x in new[] { -25f, -15f }) Bal(new Vector3(x, Zie(x, -324f) - .7f, -324f), new Vector3(x, 2.75f, -324f), .56f, true);
        for (float z = -325.2f; z < -295f; z += 3.6f) { float gora = Kladka(z) - .05f; foreach (float x in new[] { -23.7f, -20f, -16.3f }) { float zi = Zie(x, z); if (gora - zi > .15f) Bal(new Vector3(x, zi - .6f, z), new Vector3(x, gora - .2f, z), .34f, gora - zi > 1f); } Bal(new Vector3(-24.4f, gora - .13f, z), new Vector3(-15.6f, gora - .13f, z), .24f); }
        foreach (float x in new[] { -23.7f, -20f, -16.3f }) Bal(new Vector3(x, Kladka(-326.2f) - .30f, -326.2f), new Vector3(x, Kladka(-294f) - .30f, -294f), .22f);
        foreach (float x in new[] { -24.35f, -15.65f }) { float o = -322.9f; for (float z = o; z < -299f; z += 2.6f) Bal(new Vector3(x, Kladka(z) - .25f, z), new Vector3(x, Kladka(z) + 1.08f, z), .15f); foreach (float h in new[] { .55f, 1.05f }) Bal(new Vector3(x, Kladka(-323.6f) + h, -323.6f), new Vector3(x, Kladka(-299.5f) + h, -299.5f), .11f); var br = new GameObject("poręcz").AddComponent<BoxCollider>(); br.transform.SetParent(go.transform, false); br.center = new Vector3(x, Kladka(-311.5f) + .55f, -311.5f); br.size = new Vector3(.14f, 1.3f, 24.2f); }
        { var d0 = new GameObject("kładka"); d0.transform.SetParent(go.transform, false); float dl = 33f, sr = -309.8f; d0.transform.localPosition = new Vector3(-20f, Kladka(sr) - .15f, sr); d0.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(3.945f - 3.482f, 32.4f) * Mathf.Rad2Deg, 0f, 0f); d0.AddComponent<BoxCollider>().size = new Vector3(8.54f, .30f, dl); }
        return "bali " + sl + ", nowych desek " + desek + ", trójkątów " + (T0.Count / 3) + ", starych wycięto " + wyc;
    }

    // ---------------- cząsteczki przy wodospadach: krople z progu, pluski i mgiełka na dole (liczby kolegi) ----------------
    [Serializable] public sealed class CP { public float x, y, z; }
    [Serializable] public sealed class CC { public string gdzie, tekstura; public float[] predkosc_mps, rozmiar_m; public float grawitacja, na_sekunde, czas_zycia_s, przezroczystosc; }
    [Serializable] public sealed class CW { public string nazwa; public CP prog, podstawa; public float[] kierunek; public float szerokosc, wysokosc; public CC[] czasteczki; }
    [Serializable] public sealed class CPlik { public CW[] wodospady; }
    static Material Czastka(string tek, float al, bool mgla)
    {
        string t = R + "Efekty/" + tek; if (!File.Exists(t)) { var q = Directory.GetFiles(R + "Efekty", tek, SearchOption.AllDirectories).FirstOrDefault(); if (q == null) return null; t = q.Replace('\\', '/'); }
        if (AssetImporter.GetAtPath(t) is TextureImporter i && (!i.alphaIsTransparency || i.wrapMode != TextureWrapMode.Clamp)) { i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 2048; i.SaveAndReimport(); }
        var m = Mat("cz_" + Path.GetFileNameWithoutExtension(tek), "Braxhorn/WyspaCzastka"); m.SetTexture("_MainTex", T(t)); m.SetFloat("_Alfa", al); m.SetFloat("_Miekko", mgla ? 3.5f : .8f); m.renderQueue = mgla ? 3010 : 3005; return m;
    }
    public static string Czasteczki(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | cząsteczki").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | cząsteczki").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); var d = JsonUtility.FromJson<CPlik>(File.ReadAllText(R + "Efekty/wodospady_czasteczki.json")); int n = 0; var brak = new List<string>();
        foreach (var w in d.wodospady) foreach (var c in w.czasteczki)
        {
            bool dol = c.gdzie == "podstawa", mgla = c.tekstura.StartsWith("mgla"), krople = c.tekstura.StartsWith("krople"); var mat = Czastka(c.tekstura, mgla ? .30f : krople ? .55f : .70f, mgla); if (!mat) { brak.Add(c.tekstura); continue; } var q = dol ? w.podstawa : w.prog; var ki = new Vector3(w.kierunek[0], 0f, w.kierunek[2]).normalized;
            var go = new GameObject(w.nazwa + " " + Path.GetFileNameWithoutExtension(c.tekstura)); go.transform.SetParent(kor, false); go.transform.SetPositionAndRotation(Poz + new Vector3(q.x, q.y, q.z) * K, Quaternion.LookRotation(ki, Vector3.up)); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.prewarm = true; m.playOnAwake = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Local; m.startLifetime = new ParticleSystem.MinMaxCurve(c.czas_zycia_s * .8f, c.czas_zycia_s); m.startSize = new ParticleSystem.MinMaxCurve((c.rozmiar_m?.Length > 1 ? c.rozmiar_m[0] : 1f) * K, (c.rozmiar_m?.Length > 1 ? c.rozmiar_m[1] : 2f) * K); m.startSpeed = c.predkosc_mps != null && c.predkosc_mps.Length > 1 ? new ParticleSystem.MinMaxCurve(c.predkosc_mps[0] * K, c.predkosc_mps[1] * K) : new ParticleSystem.MinMaxCurve(.4f * K, 1.6f * K); m.gravityModifier = c.grawitacja * K * .92f; m.startRotation = new ParticleSystem.MinMaxCurve(0f, krople ? .3f : 6.28f); float il = c.na_sekunde * (krople ? .55f : 1f); m.maxParticles = Mathf.CeilToInt(il * c.czas_zycia_s * 1.2f); m.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            var e = ps.emission; e.rateOverTime = il; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(w.szerokosc * (dol ? 1.05f : .9f), dol ? .3f : .5f, dol ? 3.5f : .6f) * K; if (dol) sh.rotation = new Vector3(-62f, 0f, 0f); sh.randomDirectionAmount = dol ? .35f : .08f;
            var tx = ps.textureSheetAnimation; tx.enabled = true; tx.numTilesX = 4; tx.numTilesY = 4; if (krople) { tx.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); tx.frameOverTime = new ParticleSystem.MinMaxCurve(0f); }
            var kl = ps.colorOverLifetime; kl.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, mgla ? .3f : .12f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0f, 1f) }); kl.color = g; var ro = ps.sizeOverLifetime; ro.enabled = true; ro.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, mgla ? .45f : .7f, 1f, mgla ? 1.25f : 1.15f)); if (mgla) { var rv = ps.rotationOverLifetime; rv.enabled = true; rv.z = new ParticleSystem.MinMaxCurve(-.12f, .12f); }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortMode = ParticleSystemSortMode.None; r.maxParticleSize = 3f; if (krople) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1.6f; } n++;
        }
        return "źródeł cząsteczek " + n + (brak.Count > 0 ? ", brak obrazów " + string.Join(", ", brak.Distinct()) : "");
    }

    // ---------------- spis roślin dla karty graficznej ----------------
    // daleki obraz rośliny ma mieć tę samą jasność i barwę co jej liście z bliska (27.12, 00:03: z daleka kępy były jaśniejsze i nagle ciemniały)
    static readonly Dictionary<Texture, Color[]> maleKolory = new Dictionary<Texture, Color[]>();
    static Color[] Male(Texture t) { if (maleKolory.TryGetValue(t, out var w)) return w; var rt = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt); var st = RenderTexture.active; RenderTexture.active = rt; var q = new Texture2D(256, 256, TextureFormat.RGBA32, false); q.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); RenderTexture.active = st; RenderTexture.ReleaseTemporary(rt); w = q.GetPixels(); for (int i = 0; i < w.Length; i++) { var l = w[i].linear; l.a = w[i].a; w[i] = l; } Object.DestroyImmediate(q); return maleKolory[t] = w; }
    static bool Srednia(BraxRoslinySpis.Poziom po, out Vector3 sr)
    {
        sr = default; double r = 0, g = 0, b = 0, w = 0; var m = po.siatka; if (!m.isReadable) return false; var P = m.vertices; var U = m.uv; if (U.Length != P.Length) return false; for (int s = 0; s < m.subMeshCount && s < po.mat.Length; s++) { var t = po.mat[s] ? po.mat[s].GetTexture("_MainTex") : null; if (!t) return false; var k = Male(t); bool wyc = po.mat[s].GetFloat("_AlphaClip") > .5f; float pr = wyc ? po.mat[s].GetFloat("_Cutoff") : -1f; var tr = m.GetTriangles(s); int krok = Mathf.Max(1, tr.Length / 3 / 4000) * 3; for (int i = 0; i + 2 < tr.Length; i += krok) { float pole = Vector3.Cross(P[tr[i + 1]] - P[tr[i]], P[tr[i + 2]] - P[tr[i]]).magnitude; for (int a = 0; a < 5; a++) { float x = a == 0 ? .333f : .15f + .2f * a - (a > 2 ? .35f : 0f), y = a == 0 ? .333f : a % 2 == 0 ? .2f : .45f; if (x + y > .97f) { x *= .6f; y *= .6f; } var u = U[tr[i]] * (1f - x - y) + U[tr[i + 1]] * x + U[tr[i + 2]] * y; var c = k[(int)(Mathf.Repeat(u.y, 1f) * 255.99f) * 256 + (int)(Mathf.Repeat(u.x, 1f) * 255.99f)]; if (c.a < pr) continue; r += c.r * pole; g += c.g * pole; b += c.b * pole; w += pole; } } }
        if (w < 1e-6) return false; sr = new Vector3((float)(r / w), (float)(g / w), (float)(b / w)); return sr.x + sr.y + sr.z > .003f;
    }
    static string Dopasuj(string n, List<BraxRoslinySpis.Poziom> po)
    {
        if (po.Count < 3 || n.StartsWith("s_skala") || n.StartsWith("s_klif") || n.StartsWith("s_nad")) return ""; if (!Srednia(po[1], out var a) || !Srednia(po[2], out var b)) return n + "?"; if (po[2].mat.Length != 1 || po[1].mat.Contains(po[2].mat[0])) return n + " wspólny"; var m = po[2].mat[0]; var c = new Color(Mathf.Clamp(a.x / b.x, .45f, 1.9f), Mathf.Clamp(a.y / b.y, .45f, 1.9f), Mathf.Clamp(a.z / b.z, .45f, 1.9f), 1f); m.SetColor("_Color", new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b), 1f)); EditorUtility.SetDirty(m); return n + " " + c.r.ToString("F2") + "/" + c.g.ToString("F2") + "/" + c.b.ToString("F2");
    }
    public static string Karta(Scene s)
    {
        maleKolory.Clear(); var barwy = new List<string>();
        var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; var d = te.terrainData; var pr = d.treePrototypes; var ins = d.treeInstances; string js = File.ReadAllText(R + "Dane/rosliny_spis.json"); string sc = R + "Wyspa_Rosliny.asset"; AssetDatabase.DeleteAsset(sc); var sp = ScriptableObject.CreateInstance<BraxRoslinySpis>(); var rl = new List<BraxRoslinySpis.Rodzaj>(); var szt = new List<Vector4>(ins.Length * 2); var uwagi = new List<string>();
        float[] Odl(string n) { int a = js.IndexOf("\"" + n + "\""); int i = a < 0 ? -1 : js.IndexOf("odleglosci_LOD_m", a); if (i < 0) return new[] { 20f, 60f, 200f }; int x = js.IndexOf('[', i), y = js.IndexOf(']', x); return js.Substring(x + 1, y - x - 1).Split(',').Select(q => float.Parse(q.Trim(), Inv)).ToArray(); }
        for (int i = 0; i < pr.Length; i++)
        {
            var g = pr[i].prefab; if (!g) continue; string n = g.name; var od = Odl(n); bool drzewo = n.StartsWith("dz_") || n.StartsWith("palma") || n.StartsWith("akacja") || n.StartsWith("baobab") || n.StartsWith("namorzyn"); if (od.Length > 3) { if (drzewo || n.StartsWith("liany")) { od[1] *= 1.7f; od[2] *= 1.7f; od[3] = 1700f; /* 28.12.2026: z pomostu drzewa miały liście jak plamy farby */ } else if (n.StartsWith("krzew")) od[3] = Mathf.Max(od[3], 420f); } else if (drzewo) { od[0] *= 1.15f; od[1] *= 2.4f; od[od.Length - 1] = 1700f; } else if (n.StartsWith("krzew") || n.StartsWith("liany")) { od[0] *= 1.2f; od[1] *= 2.2f; od[od.Length - 1] = Mathf.Max(od[od.Length - 1], 420f); } else if (n.StartsWith("s_skala") || n.StartsWith("s_klif")) od[od.Length - 1] = Mathf.Max(od[od.Length - 1], 500f); var po = new List<BraxRoslinySpis.Poziom>(); var ob = new Bounds(); bool a = false;
            for (int l = 0; l < 4; l++) { var mf = g.GetComponentsInChildren<MeshFilter>(true).Where(x => x.name.EndsWith("_LOD" + l) && x.sharedMesh).ToList(); if (mf.Count == 0) break; if (mf.Count > 1) uwagi.Add(n + " LOD" + l + " ma " + mf.Count + " siatek"); var t = mf[0].transform; var m = g.transform.worldToLocalMatrix * t.localToWorldMatrix; if ((m.GetColumn(3) - new Vector4(0f, 0f, 0f, 1f)).magnitude > .002f || Quaternion.Angle(m.rotation, Quaternion.identity) > .1f || Mathf.Abs(m.lossyScale.x - 1f) > .002f) uwagi.Add(n + " LOD" + l + " przesunięty"); po.Add(new BraxRoslinySpis.Poziom { siatka = mf[0].sharedMesh, mat = mf[0].GetComponent<MeshRenderer>().sharedMaterials }); if (!a) { ob = mf[0].sharedMesh.bounds; a = true; } else ob.Encapsulate(mf[0].sharedMesh.bounds); }
            if (po.Count == 0) { uwagi.Add("pusty " + n); continue; } if (po.Count < 4) { var q0 = Dopasuj(n, po); if (q0 != "") barwy.Add(q0); } while (od.Length < 3) od = od.Append(od[od.Length - 1]).ToArray(); if (po.Count == 2) od[1] = od[2]; if (po.Count == 1) od[0] = od[1] = od[2]; float ra = new Vector3(Mathf.Max(Mathf.Abs(ob.min.x), Mathf.Abs(ob.max.x)), ob.extents.y, Mathf.Max(Mathf.Abs(ob.min.z), Mathf.Abs(ob.max.z))).magnitude; var r = new BraxRoslinySpis.Rodzaj { nazwa = n, poziomy = po.ToArray(), odl = new Vector4(od[0], od[1], od[2], ra), srodek = ob.center.y, koniec = po.Count > 3 && od.Length > 3 ? od[3] : 0f, pierwszy = szt.Count / 2, cien = !n.StartsWith("trawa_") && !n.StartsWith("trawka_") && !n.StartsWith("s_paprotka") && !n.StartsWith("muszle") && !n.StartsWith("kamyki_") && !n.StartsWith("wodn") && !n.StartsWith("wodor") && !n.StartsWith("koral_") && !n.StartsWith("gabka") && !n.StartsWith("rogatek") && !n.StartsWith("rdest") && !n.StartsWith("lilia") };
            foreach (var q in ins) { if (q.prototypeIndex != i) continue; var p = te.transform.position + Vector3.Scale(q.position, d.size); szt.Add(new Vector4(p.x, p.y, p.z, q.heightScale)); szt.Add(new Vector4(q.rotation, rl.Count, 0f, 0f)); } r.ile = szt.Count / 2 - r.pierwszy; rl.Add(r);
        }
        // trawa z map gęstości: rodzaje bez miejsc, sztuki dorabia BraxRoslinyMM przy starcie
        var dt = d.detailPrototypes; for (int i = 0; i < dt.Length; i++)
        {
            string n = dt[i].prototype ? dt[i].prototype.name.Replace("det_", "") : ""; var glb = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/rosliny/" + n + ".glb"); if (!glb) { uwagi.Add("brak trawy " + n); continue; } var g = Object.Instantiate(glb); g.name = n; Ubierz(g, n); var po = new List<BraxRoslinySpis.Poziom>(); var ob = new Bounds(); bool a = false;
            for (int l = 0; l < 4; l++) { var mf = g.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x => x.name.EndsWith("_LOD" + l) && x.sharedMesh); if (!mf) break; po.Add(new BraxRoslinySpis.Poziom { siatka = mf.sharedMesh, mat = mf.GetComponent<MeshRenderer>().sharedMaterials }); if (!a) { ob = mf.sharedMesh.bounds; a = true; } else ob.Encapsulate(mf.sharedMesh.bounds); } Object.DestroyImmediate(g); if (po.Count < 3) { uwagi.Add("trawa " + n + " ma poziomów " + po.Count); continue; }
            if (po.Any(x => x.mat.Any(m => !m || !EditorUtility.IsPersistent(m)))) { uwagi.Add("trawa " + n + " bez zapisanego materiału"); continue; } if (po.Count < 4) { var q0 = Dopasuj(n, po); if (q0 != "") barwy.Add(q0); } bool pap = n.StartsWith("s_"); rl.Add(new BraxRoslinySpis.Rodzaj { nazwa = n, poziomy = po.ToArray(), odl = new Vector4(pap ? 5f : 7f, pap ? 18f : 19f, po.Count > 3 ? 42f : 58f, new Vector3(Mathf.Max(Mathf.Abs(ob.min.x), Mathf.Abs(ob.max.x)), ob.extents.y, Mathf.Max(Mathf.Abs(ob.min.z), Mathf.Abs(ob.max.z))).magnitude), srodek = ob.center.y, koniec = po.Count > 3 ? 84f : 0f, pierwszy = szt.Count / 2, ile = 0, cien = false, detal = i });
        }
        sp.rodzaje = rl.ToArray(); sp.sztuki = szt.ToArray(); AssetDatabase.CreateAsset(sp, sc); foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | rośliny na karcie").ToList()) Object.DestroyImmediate(x); var go = new GameObject("Wyspa | rośliny na karcie"); SceneManager.MoveGameObjectToScene(go, s); go.AddComponent<BraxRoslinyMM>().spis = sp; AssetDatabase.SaveAssets(); return "rodzajów " + rl.Count + ", sztuk " + szt.Count / 2 + " | barwy dali: " + string.Join(", ", barwy) + (uwagi.Count > 0 ? " | uwagi: " + string.Join(", ", uwagi.Take(12)) : "");
    }

    // ---------------- wjazd z parkingu na pętlę i drogowskazy (właściciel 26.12, 20:53: „gdzie jest droga na dżunglę, bo jej nie widzę”; na planie kolegi jej nie było) ----------------
    /// <summary>wysokości terenu z pliku na nowo, bez składania całej wyspy</summary>
    public static string Wysokosci(Scene s)
    {
        var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; var d = te.terrainData; var r = File.ReadAllBytes(R + "Teren/wysokosc_4097_16bit.raw"); if (r.Length != N * N * 2) return "zły plik wysokości"; string la = R + "Dane/wjazd_wysokosci.bytes"; if (File.Exists(la)) { var q = File.ReadAllBytes(la); int x0 = System.BitConverter.ToInt32(q, 0), zz = System.BitConverter.ToInt32(q, 4), sz = System.BitConverter.ToInt32(q, 8), wy = System.BitConverter.ToInt32(q, 12); for (int z = 0; z < wy; z++) System.Buffer.BlockCopy(q, 16 + z * sz * 2, r, ((zz + z) * N + x0) * 2, sz * 2); File.WriteAllBytes(R + "Teren/wysokosc_4097_16bit.raw", r); } const int Pas = 256; for (int z0 = 0; z0 < N; z0 += Pas) { int ile = Mathf.Min(Pas, N - z0); var h = new float[ile, N]; for (int z = 0; z < ile; z++) for (int x = 0; x < N; x++) { int i = ((z0 + z) * N + x) * 2; h[z, x] = (r[i] | (r[i + 1] << 8)) / 65535f; } d.SetHeightsDelayLOD(0, z0, h); } d.SyncHeightmap(); string wj = R + "Dane/wjazd_z_parkingu.json"; if (File.Exists(wj)) { var li = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(wj), @"-?\d+(\.\d+)?").Cast<System.Text.RegularExpressions.Match>().Select(x => float.Parse(x.Value, Inv)).ToArray(); int am = d.alphamapResolution, L = d.alphamapLayers; float km = am / Bok; for (int i = 0; i + 2 < li.Length; i += 3) { int cx = (int)((li[i] + Bok * .5f) * km), cz = (int)((li[i + 2] + Bok * .5f) * km); var m = d.GetAlphamaps(cx - 3, cz - 3, 7, 7); for (int z = 0; z < 7; z++) for (int x = 0; x < 7; x++) if ((x - 3) * (x - 3) + (z - 3) * (z - 3) < 10) for (int k = 0; k < L; k++) m[z, x, k] = k == L - 1 ? 1f : 0f; d.SetAlphamaps(cx - 3, cz - 3, m); } } EditorUtility.SetDirty(d); wys = null; return "wysokości wczytane, na wjeździe " + (te.SampleHeight(Poz + new Vector3(82.5f, 0f, -280.5f) * K) + te.transform.position.y - Poz.y).ToString("F1");
    }
    static GameObject Kloc(Transform r, string n, Vector3 poz, Vector3 roz, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(r, false); g.transform.localPosition = poz; g.transform.localScale = roz; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    public static string Znaki(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | drogowskazy").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | drogowskazy").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); foreach (var f in Directory.GetFiles(R + "Znaki", "*.png")) Import(f.Replace('\\', '/'), true, TextureImporterFormat.BC7, false, 2048); var bal = Budowlany(R + "Modele/budowle/1_przystan.glb", "bal"); var sh = Shader.Find("Braxhorn/ChampionsPBR"); int n = 0; Physics.SyncTransforms(); var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).First(x => x);
        Material Tab(string z) { var m = Mat("znak_" + z, "Braxhorn/ChampionsPBR"); var t = T(R + "Znaki/" + z + ".png"); m.SetTexture("_MainTex", t); m.SetColor("_Color", Color.white); m.SetFloat("_Roughness", .45f); m.SetFloat("_Metallic", 0f); m.SetFloat("_VertexTint", 0f); m.SetFloat("_BumpScale", 0f); m.SetFloat("_NormalEncoding", 1f); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(.35f, .35f, .35f)); EditorUtility.SetDirty(m); return m; } var czarny = Mat("znak_tyl", "Braxhorn/ChampionsPBR"); czarny.SetColor("_Color", new Color(.08f, .09f, .08f)); czarny.SetFloat("_Roughness", .6f); czarny.SetFloat("_Metallic", 0f);
        // x, z, w którą stronę patrzy tablica (0 = na północ), tablice od góry
        void Znak(float x, float z, float yaw, params string[] tab) { var g = new GameObject("drogowskaz " + tab[0]).transform; g.SetParent(kor, false); var p = Poz + new Vector3(x, 0f, z) * K; p.y = te.SampleHeight(p) + te.transform.position.y; g.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f)); g.localScale = Vector3.one * K; float h = 1.35f + tab.Length * .66f; foreach (float sx in new[] { -1.02f, 1.02f }) Kloc(g, "słup", new Vector3(sx, h * .5f - .15f, 0f), new Vector3(.14f, h + .3f, .14f), bal); for (int i = 0; i < tab.Length; i++) { float y = h - .34f - i * .66f; Kloc(g, "tył", new Vector3(0f, y, .06f), new Vector3(2.36f, .60f, .05f), czarny); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = tab[i]; Object.DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(g, false); q.transform.localPosition = new Vector3(0f, y, .0875f); q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); q.transform.localScale = new Vector3(2.3f, .575f, 1f); q.GetComponent<MeshRenderer>().sharedMaterial = Tab(tab[i]); } var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, h * .5f, 0f); c.size = new Vector3(2.2f, h, .2f); n++; }
        Znak(91.5f, -296.2f, 78f, "znak_dzungla_prosto"); Znak(-12.6f, -297.2f, 200f, "znak_jeepy_prawo", "znak_bar_lewo"); Znak(40f, -297f, 262f, "znak_jeepy_prosto"); Znak(90.6f, -243.6f, 180f, "znak_sawanna_lewo", "znak_dzungla_prawo"); Znak(80.2f, -240.6f, 285f, "znak_przystan_prawo"); Znak(93.6f, -241.4f, 80f, "znak_przystan_lewo"); return "drogowskazów " + n;
    }
}
#endif
