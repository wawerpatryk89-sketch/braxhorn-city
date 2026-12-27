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

// CAŁA NOWA WYSPA (właściciel 28.12.2026, 00:00: „wgrywaj tą wyspę, daj mi tą wyspę”): osiem paczek kolegi na wierzch starej wyspy, w jego kolejności, potem moja droga z parkingu.
public static class BraxWyspaNowa
{
    const string R = "Assets/WyspaZwierzat/"; const float K = 1.2944444f; static Vector3 Poz => BraxWyspaZw.Poz; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] Paczki = { "jaskinia-koro", "drzewa-sawanna-2", "dzungla-i-dojscia", "woda-i-wodospady", "rosliny-reszta", "wyspa-komplet", "wjazd2" };

    // ---------------- pliki ----------------
    [Serializable] sealed class GAc { public int bufferView, byteOffset, componentType, count; public string type; }
    [Serializable] sealed class GBv { public int byteOffset, byteLength; }
    [Serializable] sealed class GAt { public int POSITION = -1, NORMAL = -1; }
    [Serializable] sealed class GPr { public GAt attributes; public int indices = -1; }
    [Serializable] sealed class GMe { public GPr[] primitives; }
    [Serializable] sealed class GGl { public GAc[] accessors; public GBv[] bufferViews; public GMe[] meshes; }
    /// <summary>poprawka liści kolegi (strony_lisci.py): trójkąty odwrócone względem normalnych dostają odwrotną kolejność wierzchołków</summary>
    static int Liscie(byte[] d)
    {
        int n = BitConverter.ToInt32(d, 12), b0 = 28 + n, il = 0; var j = JsonUtility.FromJson<GGl>(System.Text.Encoding.UTF8.GetString(d, 20, n)); var byl = new HashSet<int>(); int Pocz(int i) => b0 + j.bufferViews[j.accessors[i].bufferView].byteOffset + j.accessors[i].byteOffset;
        foreach (var m in j.meshes) foreach (var q in m.primitives)
        {
            if (q.indices < 0 || !byl.Add(q.indices)) continue; int pv = Pocz(q.attributes.POSITION), pn = Pocz(q.attributes.NORMAL), pi = Pocz(q.indices), ile = j.accessors[q.indices].count; bool u4 = j.accessors[q.indices].componentType == 5125; int Nr(int k) => u4 ? BitConverter.ToInt32(d, pi + k * 4) : BitConverter.ToUInt16(d, pi + k * 2); Vector3 V(int o, int k) => new Vector3(BitConverter.ToSingle(d, o + k * 12), BitConverter.ToSingle(d, o + k * 12 + 4), BitConverter.ToSingle(d, o + k * 12 + 8));
            for (int t = 0; t + 2 < ile; t += 3)
            {
                int a = Nr(t), b = Nr(t + 1), c = Nr(t + 2); var A = V(pv, a); double ux = V(pv, b).x - (double)A.x, uy = V(pv, b).y - (double)A.y, uz = V(pv, b).z - (double)A.z, vx = V(pv, c).x - (double)A.x, vy = V(pv, c).y - (double)A.y, vz = V(pv, c).z - (double)A.z; var N = V(pn, a) + V(pn, b) + V(pn, c);
                if ((float)(uy * vz - uz * vy) * N.x + (float)(uz * vx - ux * vz) * N.y + (float)(ux * vy - uy * vx) * N.z >= 0f) continue; il++; int sz = u4 ? 4 : 2; for (int k = 0; k < sz; k++) { byte x = d[pi + t * sz + k]; d[pi + t * sz + k] = d[pi + (t + 2) * sz + k]; d[pi + (t + 2) * sz + k] = x; }
            }
        }
        return il;
    }
    public static string Pliki()
    {
        string kat = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki")); var co = new Dictionary<string, string>(); foreach (var pk in Paczki)
        {
            string z = Path.Combine(kat, pk, "WyspaZwierzat"); if (!Directory.Exists(z)) return "nie ma paczki " + z; foreach (var f in Directory.GetFiles(z, "*", SearchOption.AllDirectories))
            {
                string w = f.Substring(z.Length + 1).Replace('\\', '/'); if (w.StartsWith("Tekstury/") || w.StartsWith("Zdjecia/") || w.StartsWith("Narzedzia/") || w.StartsWith("Kolizje/rosliny/") || w.StartsWith("Teren/maska_") || w.EndsWith("_czastki.glb") || w.EndsWith(".md") || w == "Teren/wysokosc_4097_16bit.png") continue; co[w] = f;
            }
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); int n = 0, li = 0, zle = 0; long b = 0; string ins = File.ReadAllText(Path.Combine(kat, "poprawka-lisci", "WyspaZwierzat", "INSTRUKCJA_LISCIE.md")); var niezg = new List<string>(); foreach (var q in co)
        {
            string c = R + q.Key, nz = Path.GetFileName(q.Key); var i = new FileInfo(q.Value); bool lisc = nz.EndsWith(".glb") && q.Key.StartsWith("Modele/rosliny/") && ins.Contains("`" + nz + "`"); if (File.Exists(c) && new FileInfo(c).Length == i.Length && File.GetLastWriteTimeUtc(c) == i.LastWriteTimeUtc) continue; Directory.CreateDirectory(Path.GetDirectoryName(c));
            if (lisc) { var d = File.ReadAllBytes(q.Value); li += Liscie(d); zle += Liscie(d); File.WriteAllBytes(c, d); File.SetLastWriteTimeUtc(c, i.LastWriteTimeUtc); using (var h = SHA256.Create()) { string s = string.Concat(h.ComputeHash(d).Select(x => x.ToString("x2"))); if (!ins.Contains(s)) niezg.Add(nz); } } else File.Copy(q.Value, c, true); n++; b += i.Length;
        }
        // obrazy wyjęte ze starych plików, których nikt już nie używa, znikną w kroku „obrazy”
        var t0 = DateTime.Now; BraxMiastoR1.Wczytaj(); var nie = co.Keys.Where(k => k.EndsWith(".glb") && !AssetDatabase.LoadAssetAtPath<GameObject>(R + k)).ToList(); EditorUtility.UnloadUnusedAssetsImmediate();
        return "plików " + n + ", " + (b >> 20) + " MB, liści obróconych " + li + " (zostało " + zle + ", inna suma: " + string.Join(" ", niezg) + "), wczytanie " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s, niewczytanych " + nie.Count + (nie.Count > 0 ? ": " + string.Join(", ", nie.Take(8)) : "");
    }

    // ---------------- kamienie i pnie, o które można się oprzeć ----------------
    public static string Skaly(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | kolizje kamieni").ToList()) Object.DestroyImmediate(x); string js = File.ReadAllText(R + "Dane/rosliny_spis.json"); var kor = new GameObject("Wyspa | kolizje kamieni").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); kor.position = Poz; kor.localScale = Vector3.one * K; int n = 0; var sia = new Dictionary<string, Mesh>(); var bez = new HashSet<string>(); float F(string x) => float.Parse(x, Inv);
        foreach (var l in File.ReadAllLines(R + "Dane/rozmieszczenie_roslin.csv").Skip(1).Select(x => x.Trim().Split(';')).Where(x => x.Length == 6))
        {
            if (!sia.TryGetValue(l[0], out var m)) { int a = js.IndexOf("\"" + l[0] + "\""), k = a < 0 ? -1 : js.IndexOf("kolizja_pien", a); m = null; if (k > 0 && js.Substring(k, 40).Contains("siatka")) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/rosliny/" + l[0] + ".glb"); var f = g ? g.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x => x.name.EndsWith("_LOD1")) : null; if (f) m = f.sharedMesh; else bez.Add(l[0]); } sia[l[0]] = m; }
            if (!m) continue; var o = new GameObject(l[0]).transform; o.SetParent(kor, false); o.localPosition = new Vector3(F(l[1]), F(l[2]), F(l[3])); o.localRotation = Quaternion.Euler(0f, F(l[4]), 0f); o.localScale = Vector3.one * F(l[5]); o.gameObject.AddComponent<MeshCollider>().sharedMesh = m; o.gameObject.isStatic = true; n++;
        }
        return "kamieni i pni z kolizją " + n + ", rodzajów " + sia.Values.Count(x => x) + (bez.Count > 0 ? ", bez siatki " + string.Join(" ", bez) : "");
    }

    // ---------------- jeziora: dokładny brzeg zamiast prostokąta ----------------
    [Serializable] sealed class JLiczby { public float[] p; }
    public static string Jeziora(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | jeziora").ToList()) Object.DestroyImmediate(x); var go = new GameObject("Wyspa | jeziora"); SceneManager.MoveGameObjectToScene(go, s); var c = go.AddComponent<BraxWyspaJeziora>(); string js = File.ReadAllText(R + "Dane/jeziora.json"); var li = new List<BraxWyspaJeziora.Jezioro>();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(js, "\"nazwa\"\\s*:\\s*\"(woda_[a-z_]+)\"")) { int a = m.Index, po = js.IndexOf("poziom_y", a), br = js.IndexOf("brzeg_xz", a); var t = js.Substring(br); int kon = 0, gl = 0; for (int i = t.IndexOf('['); i < t.Length; i++) { if (t[i] == '[') gl++; else if (t[i] == ']' && --gl == 0) { kon = i; break; } } var q = System.Text.RegularExpressions.Regex.Matches(t.Substring(0, kon), @"-?\d+(\.\d+)?").Cast<System.Text.RegularExpressions.Match>().Select(x => float.Parse(x.Value, Inv)).ToArray(); var pu = new Vector2[q.Length / 2]; for (int i = 0; i < pu.Length; i++) pu[i] = new Vector2(Poz.x + q[i * 2] * K, Poz.z + q[i * 2 + 1] * K); float yy = float.Parse(System.Text.RegularExpressions.Regex.Match(js.Substring(po + 9), @"-?\d+(\.\d+)?").Value, Inv); li.Add(new BraxWyspaJeziora.Jezioro { nazwa = m.Groups[1].Value, tafla = Poz.y + yy * K, brzeg = pu }); }
        c.jeziora = li.ToArray(); EditorUtility.SetDirty(c); return "jezior " + li.Count + ": " + string.Join(", ", li.Select(x => x.nazwa.Substring(5) + " " + x.tafla.ToString("F1") + " punktów " + x.brzeg.Length));
    }

    // ---------------- prawdziwe tory wody z obliczeń kolegi: 4096 kłębów na wodospad, każdy leci tak, jak policzył ----------------
    static void Tor(string p, bool exr)
    {
        if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) throw new Exception("brak " + p); var ps = i.GetPlatformTextureSettings("Standalone"); var f = exr ? TextureImporterFormat.RGBAHalf : TextureImporterFormat.RGBA32; if (!i.mipmapEnabled && !i.sRGBTexture && ps.overridden && ps.format == f && i.filterMode == FilterMode.Point) return;
        i.textureType = TextureImporterType.Default; i.sRGBTexture = false; i.alphaIsTransparency = false; i.alphaSource = TextureImporterAlphaSource.FromInput; i.mipmapEnabled = false; i.filterMode = FilterMode.Point; i.wrapMode = TextureWrapMode.Clamp; i.npotScale = TextureImporterNPOTScale.None; i.maxTextureSize = 4096; i.streamingMipmaps = false; ps.overridden = true; ps.format = f; ps.maxTextureSize = 4096; i.SetPlatformTextureSettings(ps); i.SaveAndReimport();
    }
    static Texture2D Arkusz(string p) { if (AssetImporter.GetAtPath(p) is TextureImporter i && (!i.alphaIsTransparency || i.wrapMode != TextureWrapMode.Clamp || i.maxTextureSize != 2048)) { i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 2048; i.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
    public static string Tory(Scene s)
    {
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | tory wody" || x.name == "Wyspa | cząsteczki").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | tory wody").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); var d = JsonUtility.FromJson<BraxWyspaWyglad.CPlik>(File.ReadAllText(R + "Efekty/wodospady_czasteczki.json")); var sh = Shader.Find("Braxhorn/WyspaTory"); if (!sh) return "nie ma shadera WyspaTory"; var op = new List<string>();
        const int N = 4096; var v = new Vector3[N * 4]; var u = new Vector2[N * 4]; var tr = new int[N * 6]; for (int i = 0; i < N; i++) { for (int k = 0; k < 4; k++) { v[i * 4 + k] = new Vector3(k == 1 || k == 2 ? .5f : -.5f, k > 1 ? .5f : -.5f, 0f); u[i * 4 + k] = new Vector2((i + .5f) / N, i); } int t = i * 6, w = i * 4; tr[t] = w; tr[t + 1] = w + 2; tr[t + 2] = w + 1; tr[t + 3] = w; tr[t + 4] = w + 3; tr[t + 5] = w + 2; }
        foreach (var w in d.wodospady)
        {
            string n = w.nazwa.Replace("woda_", ""), pl = R + "Efekty/" + n + "_tory_polozenie.exr", wy = R + "Efekty/" + n + "_tory_wyglad.png"; Tor(pl, true); Tor(wy, false); string sc = R + "Efekty/" + n + "_siatka.asset"; var m = new Mesh { name = n, vertices = v, uv = u, triangles = tr }; float h = w.wysokosc + 14f; m.bounds = new Bounds(new Vector3(0f, -h * .5f + 6f, 0f) * K, new Vector3(90f, h + 20f, 90f) * K); AssetDatabase.DeleteAsset(sc); AssetDatabase.CreateAsset(m, sc);
            string pm = R + "Materialy/tory_" + n + ".mat"; AssetDatabase.DeleteAsset(pm); var q = new Material(sh); q.SetTexture("_Tory", AssetDatabase.LoadAssetAtPath<Texture2D>(pl)); q.SetTexture("_Wyglad", AssetDatabase.LoadAssetAtPath<Texture2D>(wy)); q.SetTexture("_Kleby", Arkusz(R + "Efekty/wodospad_kleby_4x4.png")); q.SetTexture("_Krople", Arkusz(R + "Efekty/krople_4x4.png")); q.SetTexture("_Mgla", Arkusz(R + "Efekty/mgla_wodospadu_4x4.png")); q.SetFloat("_Skala", K); q.renderQueue = 3004; AssetDatabase.CreateAsset(q, pm);
            var go = new GameObject(n); go.transform.SetParent(kor, false); go.transform.position = Poz + new Vector3(w.prog.x, w.prog.y, w.prog.z) * K; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = q; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; op.Add(n + " " + q.GetTexture("_Tory").width + "×" + q.GetTexture("_Tory").height);
        }
        return "tory: " + string.Join(", ", op);
    }
}
#endif
