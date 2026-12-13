using UnityEditor;
using UnityEngine;

// Tekstury modeli ze Sketchfaba w mieście (Assets/Source/Prywatne/Miasto/<paczka>/_tekstury/…, odszyfrowane w CI).
// Obrazy są już zmniejszone offline (budynki ≤ 2048, pojazdy/wyposażenie/siłownia ≤ 1024) — tu kompresja platformy
// (ETC2 na Androidzie, DXT w przeglądarce), mipmapy, bez kopii do odczytu, limit 2048. „__lin” w nazwie = obraz danych
// (normalne, chropowatość/metal, okluzja) → bez sRGB (tak czyta glTFast). Alfa z pliku (PNG tylko tam, gdzie jest maska).
public sealed class BraxMiastoAssetyTekstury : AssetPostprocessor
{
    public override int GetPostprocessOrder() { return 100; }   // po ogólnych postprocesorach Prywatne/ (BraxPrywatneImport pomija Miasto/)

    // Te pakiety zawierają elewacje oraz wyposażenie oglądane z bliska.
    // Wspólne dla plików Sketchfab i obrazów wydzielonych z GLB.
    internal static bool BliskieR1(string path)
    {
        const string miasto = "Assets/Source/Prywatne/Miasto/";
        if (!path.StartsWith(miasto, System.StringComparison.Ordinal) || BraxRejonBuildu.Rejon != "miasto") return false;
        int koniec = path.IndexOf('/', miasto.Length);
        if (koniec < 0) return false;
        switch (path.Substring(miasto.Length, koniec - miasto.Length))
        {
            case "miasto_centrum":
            case "miasto_kamienice":
            case "miasto_wiezowce":
            case "miasto_sklepy":
            case "bydgoszcz_market":
            case "osiedle_wnetrza":
                return true;
            default: return false;
        }
    }

    internal static void ProfilAndroid(TextureImporterPlatformSettings ps)
    {
        ps.maxTextureSize = 2048;
        ps.format = TextureImporterFormat.ASTC_6x6;
        ps.textureCompression = TextureImporterCompression.CompressedHQ;
        ps.compressionQuality = 100;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Source/Prywatne/Miasto/") || !assetPath.Contains("/_tekstury/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("__lin");
        t.mipmapEnabled = true; t.streamingMipmaps = true;
        t.isReadable = false; t.textureShape = TextureImporterShape.Texture2D;
        t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear;
        t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
        // 3.11 (właściciel: „kontenerowiec… jest 4K”): statki HD (paczki miasto_statki*) — kolory 4096, dane 2048, wyższa jakość kompresji
        bool hd = assetPath.Contains("/Miasto/miasto_statki"), dane = System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("__lin");
        int maks = hd && !dane ? 4096 : 2048;
        t.maxTextureSize = maks; t.textureCompression = hd ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        foreach (var platform in new[] { "Android", "WebGL" })
        {
            var ps = t.GetPlatformTextureSettings(platform);
            ps.name = platform; ps.overridden = true; ps.maxTextureSize = maks;
            ps.format = TextureImporterFormat.Automatic; ps.textureCompression = TextureImporterCompression.Compressed;
            // 3.11 18:35: jakość kompresji 100 („najlepsza”) liczyła JEDEN obraz statku 4K 10–12 min (log ed77a39: ~3 h z 6 h
            // buildu, APK ucięte limitem GitHuba). 50 = normalna — rozdzielczość 4K zostaje, różnica na telefonie niewidoczna.
            ps.compressionQuality = 50;
            if (platform == "Android" && BliskieR1(assetPath)) ProfilAndroid(ps);
            t.SetPlatformTextureSettings(ps);
        }
    }
}
