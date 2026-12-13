using System;
using System.IO;
using UnityEditor;

// Panorama i kopie skanów R1. Rola stoi przed ostatnim polem, którym jest skrót pliku.
// Wstępna konfiguracja unika ponownej kompresji każdej mapy 2K po CopyAsset.
public sealed class BraxR1PbrImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        var t = assetImporter as TextureImporter;
        if (!t) return;
        if (BraxR1Niebo.Import(assetPath, t)) return;
        if (BraxCityMaterials.KopiaModeluR1(assetPath) && BraxMiastoAssetyTekstury.AndroidR1)
        {
            BraxMiastoAssetyTekstury.UstawModelR1(t);
            return;
        }
        if (!BraxCityMaterials.BliskaKopiaR1(assetPath)) return;
        string nazwa = Path.GetFileNameWithoutExtension(assetPath);
        int i = nazwa.LastIndexOf('_');
        if (i <= 0) return;
        string mapa = nazwa.Substring(0, i);
        bool kolor = mapa.EndsWith("_colour", StringComparison.Ordinal);
        if (!kolor && !mapa.EndsWith("_normal", StringComparison.Ordinal) &&
                      !mapa.EndsWith("_linear", StringComparison.Ordinal)) return;
        BraxCityMaterials.UstawSkanR1(t, kolor);
    }
}
