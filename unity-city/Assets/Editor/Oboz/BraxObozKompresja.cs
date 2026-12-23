using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

// OBÓZ — tekstury zaszyte w plikach GLB (zasady §0A.2, właściciel 2.12: „czy jest dobra kompresja zrobiona pod wszystko … żadnego
// migotania”). Unity nie daje im ustawień importu, więc szły do telefonu surowe i bez mipmap: 143 sztuki, ok. 1,36 GB pamięci,
// z daleka migotały. Tu powstaje techniczna kopia: ten sam obraz, pełne mipmapy, ASTC (kolor 5×5, normalne 4×4), najwyżej 2K.
// Pliki właściciela, siatki i materiały źródłowe zostają bez zmian; modele Menu zostają na oryginałach (porównuje je próba dnia).
public static class BraxObozKompresja
{
    const string Folder = BraxObozCharacters.Generated + "/Kompresja/";
    static readonly HashSet<TextureFormat> Surowe = new HashSet<TextureFormat> { TextureFormat.RGB24, TextureFormat.RGBA32, TextureFormat.ARGB32, TextureFormat.BGRA32, TextureFormat.RGB48, TextureFormat.RGBA64, TextureFormat.R8, TextureFormat.RG16 };

    public static void Zastosuj(Transform root)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { BraxBuildQuality.Warn("OBOZ_KOMPRESJA pominięta: edytor bez urządzenia graficznego"); return; }
        Directory.CreateDirectory(Folder);
        // Plansze tablicy 3840×2160 nie są potęgą dwójki: z mipmapami szły na telefon bez kompresji (44 MB każda). 4096×2048 = ASTC 4×4.
        foreach (string p in Directory.GetFiles("Assets/Resources/Oboz/TablicaPlansze", "*.png"))
            if (AssetImporter.GetAtPath(p.Replace('\\', '/')) is TextureImporter i && i.npotScale != TextureImporterNPOTScale.ToNearest) { i.npotScale = TextureImporterNPOTScale.ToNearest; i.SaveAndReimport(); }
        var tekstury = new Dictionary<Texture2D, Texture2D>(); var materialy = new Dictionary<Material, Material>(); var raport = new StringBuilder();
        long przed = 0, po = 0; int zmienione = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r.GetComponent<TextMesh>()) continue; // atlas liter dorysowuje się w czasie gry — kopia zamroziłaby napisy
            var m = r.sharedMaterials; bool zmiana = false;
            for (int i = 0; i < m.Length; i++)
            {
                if (!m[i]) continue;
                if (!materialy.TryGetValue(m[i], out var nowy))
                {
                    nowy = null;
                    foreach (string p in m[i].GetTexturePropertyNames())
                    {
                        if (!(m[i].GetTexture(p) is Texture2D t) || !Potrzebna(t)) continue;
                        if (!tekstury.TryGetValue(t, out var k))
                        {
                            try { k = Kopia(t, p); przed += Bajty(t); po += Bajty(k); raport.Append("\n  ").Append(t.name).Append(' ').Append(t.width).Append('×').Append(t.height).Append(' ').Append(t.format).Append(" → ").Append(k.width).Append('×').Append(k.height).Append(' ').Append(k.format).Append(" mip=").Append(k.mipmapCount); }
                            catch (Exception ex) { k = null; BraxBuildQuality.Warn("OBOZ_KOMPRESJA " + t.name + ": " + ex.Message); }
                            tekstury[t] = k;
                        }
                        if (!k) continue;
                        if (!nowy) nowy = new Material(m[i]) { name = m[i].name };
                        nowy.SetTexture(p, k);
                    }
                    if (nowy) { string plik = Folder + "mat-" + materialy.Count.ToString("D3") + ".mat"; AssetDatabase.DeleteAsset(plik); AssetDatabase.CreateAsset(nowy, plik); }
                    materialy[m[i]] = nowy;
                }
                if (nowy) { m[i] = nowy; zmiana = true; }
            }
            if (zmiana) { r.sharedMaterials = m; zmienione++; }
        }
        Debug.Log("OBOZ_KOMPRESJA tekstury=" + tekstury.Count(x => x.Value) + " materialy=" + materialy.Count(x => x.Value) + " renderery=" + zmienione + " MB przed=" + przed / 1048576 + " po=" + po / 1048576 + raport);
    }
    static bool Potrzebna(Texture2D t)
    {
        if (Mathf.Max(t.width, t.height) < 128 || !(Surowe.Contains(t.format) || t.mipmapCount == 1)) return false;
        string p = AssetDatabase.GetAssetPath(t);
        if (t.format == TextureFormat.Alpha8 || AssetImporter.GetAtPath(p) is TrueTypeFontImporter) return false;
        return !string.IsNullOrEmpty(p) && !(AssetImporter.GetAtPath(p) is TextureImporter) && !p.Contains("/Oboz/Menu/") && !p.StartsWith(BraxObozCharacters.Generated, StringComparison.Ordinal);
    }
    static long Bajty(Texture2D t) => (long)GraphicsFormatUtility.ComputeMipmapSize(t.width, t.height, t.graphicsFormat) * (t.mipmapCount > 1 ? 4 : 3) / 3;
    static Texture2D Kopia(Texture2D t, string wlasciwosc)
    {
        bool srgb = GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat), normalna = !srgb && (wlasciwosc.IndexOf("bump", StringComparison.OrdinalIgnoreCase) >= 0 || wlasciwosc.IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0);
        int w = Potega(t.width), h = Potega(t.height);
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); var stary = RenderTexture.active; var filtr = t.filterMode;
        var k = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb) { name = t.name, wrapMode = t.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        try { Graphics.Blit(t, rt); RenderTexture.active = rt; k.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); k.Apply(true, false); }
        finally { RenderTexture.active = stary; RenderTexture.ReleaseTemporary(rt); }
        EditorUtility.CompressTexture(k, normalna ? TextureFormat.ASTC_4x4 : TextureFormat.ASTC_5x5, UnityEditor.TextureCompressionQuality.Normal);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(t, out string guid, out long id);
        string plik = Folder + "tex-" + guid + "-" + id.ToString("x") + ".asset"; AssetDatabase.DeleteAsset(plik); AssetDatabase.CreateAsset(k, plik);
        // Kopia dla procesora niepotrzebna — na telefonie zostaje tylko wersja w pamięci grafiki.
        var so = new SerializedObject(k); var odczyt = so.FindProperty("m_IsReadable"); if (odczyt != null) { odczyt.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
        return k;
    }
    static int Potega(int x) => Mathf.Clamp(Mathf.ClosestPowerOfTwo(x), 4, 2048);
}
