using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// NAPIS BRAXHORN ISLAND Z DALEKA (właściciel 29.12.2026, 15:57: „jak chodzi mi ogólnie o ten obraz, o ten napis”; na zdjęciu z telewizora ISLAND czytelne, a BRAXHORN zlany w białą plamę).
// Litery stoją w logo tak ciasno, że z pomostu zielona obwódka wypełnia odstępy i oka liter. Z bliska zostaje jego logo bez zmian (poziom 0 obrazka).
// Tylko pomniejszone poziomy, te oglądane z daleka, mają w odstępach czerń i litery chudsze o 5 punktów; zielony brzeg całego napisu zostaje. Policzone: czytelność (rozrzut jasności w wierszu liter) z 0,17–0,22 rośnie do 0,29–0,32.
public static class BraxNapisDal
{
    const string Zrodlo = "Assets/WyspaZwierzat/Obrazy/k_c85805716990fc.jpg", Cel = "Assets/WyspaZwierzat/Obrazy/szyld_island_dal.asset";
    public static Texture2D Obraz()
    {
        var jest = AssetDatabase.LoadAssetAtPath<Texture2D>(Cel); if (jest) return jest; if (!File.Exists(Zrodlo)) return null;
        var zr = new Texture2D(2, 2, TextureFormat.RGBA32, false, false); if (!zr.LoadImage(File.ReadAllBytes(Zrodlo)) || zr.width != 1536 || zr.height != 570) { Object.DestroyImmediate(zr); return null; }
        int W = zr.width, H = zr.height; var p = zr.GetPixels(); Object.DestroyImmediate(zr); bool[] srebro = new bool[W * H], rej = new bool[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int i = y * W + x, g = H - 1 - y; float dx = x - W / 2, dy = g - 233; rej[i] = g > 135 && g < 325 && dx * dx + dy * dy > 186f * 186f; var c = p[i];
            srebro[i] = rej[i] && Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > .35f && Mathf.Abs(c.r - c.g) < .12f && Mathf.Abs(c.g - c.b) < .14f;
        }
        var ob = Neg(Rozszerz(Neg(Rozszerz(srebro, W, H, 16)), W, H, 16)); var chude = Neg(Rozszerz(Neg(srebro), W, H, 5));
        var lin = p.Select(c => c.linear).ToArray(); var dal = (Color[])lin.Clone(); var czern = new Color(.0009f, .0009f, .0009f, 1f); var blask = new Color(.62f, .62f, .62f, 1f);
        for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++)
        {
            int i = y * W + x; if (!rej[i] || !ob[i]) continue; float s = 0f, w = 0f; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { float q = (a == 0 ? 2f : 1f) * (b == 0 ? 2f : 1f); w += q; if (chude[(y + a) * W + x + b]) s += q; }
            dal[i] = Color.Lerp(czern, srebro[i] ? lin[i] : blask, s / w);
        }
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true, false) { name = "szyld_island_dal", anisoLevel = 16, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; t.SetPixels(p, 0);
        for (int m = 1; m < t.mipmapCount; m++)
        {
            int w = Mathf.Max(1, W >> m), h = Mathf.Max(1, H >> m); var o = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int x0 = (int)((long)x * W / w), x1 = Mathf.Max(x0 + 1, (int)((long)(x + 1) * W / w)), y0 = (int)((long)y * H / h), y1 = Mathf.Max(y0 + 1, (int)((long)(y + 1) * H / h)); Color s = Color.clear; for (int b = y0; b < y1; b++) for (int a = x0; a < x1; a++) s += dal[b * W + a];
                s /= (x1 - x0) * (y1 - y0); var q = s.gamma; q.a = 1f; o[y * w + x] = q;
            }
            t.SetPixels(o, m);
        }
        t.Apply(false, false); AssetDatabase.CreateAsset(t, Cel); return t;
    }
    static bool[] Neg(bool[] a) { var b = new bool[a.Length]; for (int i = 0; i < a.Length; i++) b[i] = !a[i]; return b; }
    // koło o promieniu r, liczone wierszami z sum narastających
    static bool[] Rozszerz(bool[] a, int W, int H, int r)
    {
        var s = new int[(W + 1) * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) s[y * (W + 1) + x + 1] = s[y * (W + 1) + x] + (a[y * W + x] ? 1 : 0); var o = new bool[W * H]; var sz = new int[2 * r + 1]; for (int d = -r; d <= r; d++) sz[d + r] = (int)Mathf.Sqrt(r * r - d * d);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) for (int d = -r; d <= r; d++) { int q = y + d; if (q < 0 || q >= H) continue; int k = sz[d + r], x0 = Mathf.Max(0, x - k), x1 = Mathf.Min(W, x + k + 1); if (s[q * (W + 1) + x1] > s[q * (W + 1) + x0]) { o[y * W + x] = true; break; } } return o;
    }

    public static bool Zaloz(Material m) { var t = Obraz(); if (!m || !t) return false; m.SetTexture("_MainTex", t); m.SetTexture("_EmissionMap", t); m.SetFloat("_Roughness", .95f); m.SetFloat("_ReflectionStrength", 0f); /* tablica matowa: w słońcu odbijała niebo i czerń robiła się szara */ EditorUtility.SetDirty(m); return true; }
    public static string Wszystko()
    {
        AssetDatabase.DeleteAsset(Cel); int n = 0; foreach (var f in Directory.GetFiles("Assets/WyspaZwierzat/Materialy", "bud_szyldisland_*.mat")) if (Zaloz(AssetDatabase.LoadAssetAtPath<Material>(f.Replace('\\', '/')))) n++; AssetDatabase.SaveAssets(); return "napis z daleka: materiałów " + n;
    }
}
