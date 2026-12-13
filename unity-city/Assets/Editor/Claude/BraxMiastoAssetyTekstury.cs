using UnityEditor;
using UnityEngine;

// Modele z gotowymi mapami oraz obrazy wydzielone z GLB używają wspólnego profilu R1.
// Limit 4096 chroni oryginał. Kompresja ani import nie powiększają mniejszych plików.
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

    internal const int LimitModeluR1 = 4096;
    internal static bool AndroidR1 => BraxRejonBuildu.Rejon == "miasto" &&
        EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;

    internal static bool ZrodloModelu(string path) =>
        path.Contains("/_tekstury_glb/") ||
        (path.StartsWith("Assets/Source/Prywatne/Miasto/", System.StringComparison.Ordinal) &&
         path.Contains("/_tekstury/")) ||
        // Kolejność 100 zachowuje typ normalnej i alfę nadane przez BraxRocketboxImport.
        path.StartsWith("Assets/Source/Rocketbox/Avatars/", System.StringComparison.Ordinal) ||
        path.StartsWith("Assets/Source/City/Images/", System.StringComparison.Ordinal) ||
        path.StartsWith("Assets/Source/CityRebuild/models/", System.StringComparison.Ordinal) ||
        path.StartsWith("Assets/Source/Claude/PolyHaven/models/", System.StringComparison.Ordinal) ||
        path.StartsWith("Assets/Source/Claude/Osiedle/models/", System.StringComparison.Ordinal);

    // Zachowujemy rolę obrazu, alfę, maskę krycia i sposób zawijania UV nadane przez importer modelu.
    // Jak w Mistrzach dla GLB stosujemy ASTC 6x6. Dotychczasowe wyjątki jakości 100 pozostają.
    internal static bool UstawModelR1(TextureImporter t)
    {
        var ps = t.GetPlatformTextureSettings("Android");
        bool blisko = BliskieR1(t.assetPath) ||
            (t.assetPath.Contains("/bydgoszcz_elektronika/") && t.sRGBTexture);
        int jakosc = blisko ? 100 : 50;
        var kompresja = blisko ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        if (t.maxTextureSize == LimitModeluR1 && t.npotScale == TextureImporterNPOTScale.None &&
            t.mipmapEnabled && t.streamingMipmaps && !t.isReadable && t.anisoLevel == 8 &&
            t.filterMode == FilterMode.Trilinear && ps.overridden && ps.maxTextureSize == LimitModeluR1 &&
            ps.format == TextureImporterFormat.ASTC_6x6 && ps.compressionQuality == jakosc &&
            ps.textureCompression == kompresja) return false;
        t.maxTextureSize = LimitModeluR1;
        t.npotScale = TextureImporterNPOTScale.None;
        t.mipmapEnabled = true;
        t.streamingMipmaps = true;
        t.isReadable = false;
        t.anisoLevel = 8;
        t.filterMode = FilterMode.Trilinear;
        ps.name = "Android";
        ps.overridden = true;
        ps.maxTextureSize = LimitModeluR1;
        ps.format = TextureImporterFormat.ASTC_6x6;
        ps.textureCompression = kompresja;
        ps.compressionQuality = jakosc;
        t.SetPlatformTextureSettings(ps);
        return true;
    }

    void OnPreprocessTexture()
    {
        if (!ZrodloModelu(assetPath) || assetPath.Contains("/_tekstury_glb/")) return;
        if (!assetPath.Contains("/_tekstury/"))
        {
            if (AndroidR1 && assetImporter is TextureImporter model) UstawModelR1(model);
            return;
        }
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
            if (platform == "Android" && AndroidR1)
            {
                UstawModelR1(t);
                continue;
            }
            var ps = t.GetPlatformTextureSettings(platform);
            ps.name = platform; ps.overridden = true; ps.maxTextureSize = maks;
            ps.format = TextureImporterFormat.Automatic; ps.textureCompression = TextureImporterCompression.Compressed;
            // 3.11 18:35: jakość kompresji 100 („najlepsza”) liczyła JEDEN obraz statku 4K 10–12 min (log ed77a39: ~3 h z 6 h
            // buildu, APK ucięte limitem GitHuba). 50 = normalna — rozdzielczość 4K zostaje, różnica na telefonie niewidoczna.
            ps.compressionQuality = 50;
            t.SetPlatformTextureSettings(ps);
        }
    }
}
