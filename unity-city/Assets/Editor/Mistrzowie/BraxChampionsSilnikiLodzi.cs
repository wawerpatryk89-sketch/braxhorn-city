using UnityEditor;
using UnityEngine;

// MIASTO MISTRZÓW - every marina motorboat its own engine (owner 9.12.2026 21:31: "I daje im takie zajebiste dźwięki, nie? Pod
// te konie. Każda inne"): three loops per berth (idle, cruise, full - unity-tools/mistrzowie/motorowki/silniki_lodzi.py,
// synthesised for the berth's card: the classics' wet small-block V8s, the RACER's big blocks, the APEX X12's twin-turbo
// V12s, the SPEEDSTER's straight sixes, the GT's long-piped V8), put on the berth's BraxVessel, which crossfades them with
// its speed. Not run in Unity when it was written.
public static class BraxChampionsSilnikiLodzi
{
    public const string Folder = "Assets/Source/Mistrzowie/Audio/Motorowki/";
    public static int Ustawione, Brak;
    public static string Plik(int miejsce, string petla) => Folder + "lodz_" + (miejsce + 1).ToString("00") + "_" + petla + ".ogg";

    /// <summary>The berth's three engine loops onto its vessel (a DO POPRAWKI and the old synthesised tone if one is missing).</summary>
    public static void Ustaw(BraxVessel v, int miejsce)
    {
        if (!v) return;
        var b = AssetDatabase.LoadAssetAtPath<AudioClip>(Plik(miejsce, "bieg"));
        var s = AssetDatabase.LoadAssetAtPath<AudioClip>(Plik(miejsce, "sredni"));
        var p = AssetDatabase.LoadAssetAtPath<AudioClip>(Plik(miejsce, "pelny"));
        if (!b || !s || !p)
        {
            Brak++;
            BraxBuildQuality.Warn("DO POPRAWKI SILNIK_LODZI miejsce " + (miejsce + 1).ToString("00") + ": brak " + Plik(miejsce, "*") + " (silniki_lodzi.py) - stary ton");
            return;
        }
        v.silnikBieg = b; v.silnikSredni = s; v.silnikPelny = p;
        Ustawione++;
    }
}

// Android import of the boats' engine loops: mono, compressed in memory (short loops, several at once), Vorbis
public sealed class BraxChampionsSilnikiLodziImporter : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(BraxChampionsSilnikiLodzi.Folder, System.StringComparison.Ordinal)) return;
        var importer = assetImporter as AudioImporter;
        if (importer == null) return;
        importer.forceToMono = true;
        importer.loadInBackground = false;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .6f;
        settings.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
        importer.defaultSampleSettings = settings;
        importer.SetOverrideSampleSettings("Android", settings);
    }
}
