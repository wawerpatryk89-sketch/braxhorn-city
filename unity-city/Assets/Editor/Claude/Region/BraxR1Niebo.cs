using System.IO;
using UnityEditor;
using UnityEngine;

// Parametry importu i radiancji z BraxChampionsSky oraz BraxChampionsPanorama.
// Poprzednia panorama R1 zostaje jako zabezpieczenie instalacji bez zasobów HDR.
public static class BraxR1Niebo
{
    const string Folder = "Assets/Source/Claude/Miasto/sky/";
    const string Niebo = "sunflowers_puresky_4k.hdr";
    const string Gory = "panorama_gory.png";

    // Drugi przebieg może odtworzyć tylko plik i GUID, bez ustawień importu.
    // Ten sam profil działa wtedy przed pierwszą kompresją i przy generowaniu.
    internal static bool Import(string plik, TextureImporter imp)
    {
        if (plik != Folder + Niebo && plik != Folder + Gory) return false;
        Ustaw(imp, plik == Folder + Niebo);
        return true;
    }

    static Texture2D Wczytaj(string nazwa, bool hdr)
    {
        string plik = Folder + nazwa;
        if (!File.Exists(plik)) return null;
        AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(plik) as TextureImporter;
        if (imp == null) return null;
        imp.GetSourceTextureWidthAndHeight(out int x, out int y);
        if (x != 4096 || y != (hdr ? 2048 : 512)) return null;
        if (!Poprawny(imp, hdr))
        {
            Ustaw(imp, hdr);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(plik);
    }

    static bool Poprawny(TextureImporter imp, bool hdr)
    {
        var a = imp.GetPlatformTextureSettings("Android");
        return imp.textureType == TextureImporterType.Default && imp.textureShape == TextureImporterShape.Texture2D &&
            imp.sRGBTexture == !hdr && imp.mipmapEnabled == hdr && (!hdr || imp.ignoreMipmapLimit) &&
            imp.alphaSource == (hdr ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput) &&
            !imp.alphaIsTransparency && imp.npotScale == TextureImporterNPOTScale.None &&
            !imp.streamingMipmaps && !imp.isReadable && imp.maxTextureSize == 4096 &&
            imp.wrapModeU == (hdr ? TextureWrapMode.Repeat : TextureWrapMode.Clamp) &&
            imp.wrapModeV == TextureWrapMode.Clamp && imp.filterMode == (hdr ? FilterMode.Trilinear : FilterMode.Bilinear) &&
            a.overridden && a.maxTextureSize == 4096 && a.compressionQuality == 100 &&
            a.format == (hdr ? TextureImporterFormat.ASTC_HDR_6x6 : TextureImporterFormat.ASTC_4x4);
    }

    static void Ustaw(TextureImporter imp, bool hdr)
    {
        imp.textureType = TextureImporterType.Default;
        imp.textureShape = TextureImporterShape.Texture2D;
        imp.sRGBTexture = !hdr;
        imp.alphaSource = hdr ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 4096;
        imp.wrapModeU = hdr ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.wrapModeV = TextureWrapMode.Clamp;
        imp.mipmapEnabled = hdr;
        // Brak renderera odpowiadającego za żądanie mipa w globalnym samplerze nieba.
        imp.streamingMipmaps = false;
        // Tylko ta jedna panorama 360°. Globalna redukcja poziomu na telefonie
        // ma nadal obowiązywać wszystkie pozostałe tekstury świata.
        imp.ignoreMipmapLimit = hdr;
        imp.isReadable = false;
        imp.filterMode = hdr ? FilterMode.Trilinear : FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        foreach (string platforma in new[] { "Android", "iPhone", "Standalone" })
        {
            var t = imp.GetPlatformTextureSettings(platforma);
            t.name = platforma; t.maxTextureSize = 4096; t.overridden = true;
            t.format = platforma == "Standalone"
                ? (hdr ? TextureImporterFormat.BC6H : TextureImporterFormat.BC7)
                : (hdr ? TextureImporterFormat.ASTC_HDR_6x6 : TextureImporterFormat.ASTC_4x4);
            t.compressionQuality = 100;
            imp.SetPlatformTextureSettings(t);
        }
    }

    // Weryfikacja rzeczywistej kopii sceny jedynie podczas pakowania.
    // Nie importujemy i nie zapisujemy żadnego assetu w trakcie BuildPlayer.
    static Texture2D Odzyskaj(Texture2D teraz, string nazwa, bool hdr)
    {
        string plik = Folder + nazwa;
        if (teraz && AssetDatabase.GetAssetPath(teraz) != plik) return teraz;
        var imp = AssetImporter.GetAtPath(plik) as TextureImporter;
        if (!imp || !Poprawny(imp, hdr))
        {
            Debug.LogWarning("BRAX_R1_HDR sprawdź import " + plik);
            return teraz;
        }
        imp.GetSourceTextureWidthAndHeight(out int x, out int y);
        if (x != 4096 || y != (hdr ? 2048 : 512)) return teraz;
        return teraz ? teraz : AssetDatabase.LoadAssetAtPath<Texture2D>(plik);
    }

    internal static void SprawdzPakowanie(BraxObrazRejonu obraz)
    {
        bool bylo = obraz.nieboHDR;
        obraz.nieboHDR = Odzyskaj(obraz.nieboHDR, Niebo, true);
        if (!obraz.nieboHDR)
        {
            Debug.LogWarning("BRAX_R1_HDR PAKOWANIE brak panoramy HDR w scenie");
            return;
        }
        obraz.alpy = Odzyskaj(obraz.alpy, Gory, false);
        Debug.Log("BRAX_R1_HDR PAKOWANIE " + (bylo ? "przypisane " : "odtworzone ") +
                  obraz.nieboHDR.width + "x" + obraz.nieboHDR.height + " " + obraz.nieboHDR.format +
                  " pasmo=" + (bool)obraz.alpy);
    }

    public static void Przypisz(BraxObrazRejonu obraz)
    {
        obraz.nieboHDR = Wczytaj(Niebo, true);
        if (!obraz.nieboHDR)
        {
            Debug.LogWarning("DO POPRAWKI BRAX_R1_HDR brak HDR 4096x2048, zachowano panoramę JPG");
            return;
        }
        obraz.alpy = Wczytaj(Gory, false);
        if (!obraz.alpy) Debug.LogWarning("DO POPRAWKI BRAX_R1_HDR brak pasma 4096x512");
        Debug.Log("BRAX_R1_HDR sunflowers_puresky 4K, ekspozycja 0.89, pasmo Alps Field " + (bool)obraz.alpy);
    }
}

// Działa również dla miasta wznowionego z zapisu, gdy generator nie jest uruchamiany.
internal sealed class BraxR1SprawdzNiebo : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
    {
        if (report == null || scene.name != "BraxhornCity" || report.summary.platform != BuildTarget.Android) return;
        try
        {
            foreach (var korzen in scene.GetRootGameObjects())
            foreach (var obraz in korzen.GetComponentsInChildren<BraxObrazRejonu>(true))
                if (obraz && obraz.enabled && obraz.gameObject.activeInHierarchy)
                {
                    BraxR1Niebo.SprawdzPakowanie(obraz);
                    return;
                }
            Debug.LogWarning("BRAX_R1_HDR PAKOWANIE brak aktywnego sterownika obrazu");
        }
        catch (System.Exception e) { Debug.LogWarning("BRAX_R1_HDR PAKOWANIE " + e.Message); }
    }
}
