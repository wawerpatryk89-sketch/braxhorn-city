using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class BraxChampionsKasynoSprzet
{
    const string PrivateAudio = "Assets/Source/Mistrzowie/CasinoT11/PrivateClub/Audio/";

    static AudioClip PrivateMusicClip(string filename)
    {
        string path = PrivateAudio + filename;
        if (!File.Exists(path)) { BraxBuildQuality.Warn("T11_PRIVATE_MUSIC_PENDING " + path); return null; }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer)
        {
            var settings = importer.defaultSampleSettings;
            if (settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate || settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                Mathf.Abs(settings.quality - .7f) > .01f || !importer.loadInBackground || importer.forceToMono || settings.preloadAudioData)
            {
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .7f;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = true; importer.forceToMono = false;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static void PrivateOwnerMusic(Transform room, float floor)
    {
        var stems = new[] {
            PrivateMusicClip("WAWER_Muzyka_01_Unity.ogg"),
            PrivateMusicClip("WAWER_Muzyka_02_Unity.ogg"),
            PrivateMusicClip("WAWER_B2_Sub_Unity.ogg")
        };
        var gate = room.parent.GetComponentInChildren<BraxChampionsPrivateAccess>(true);
        var show = room.GetComponentInChildren<BraxChampionsPrivateShow>(true);
        var speakers = new Transform[3];
        var cones = new Transform[3];
        var names = new[] { "01_Tower_L", "02_Tower_R", "03_Subwoofer" };
        if (!gate || !gate.drzwi) { BraxBuildQuality.Warn("T11_B2_AUDIO_MISSING_GATE"); return; }
        for (int i = 0; i < 3; i++)
        {
            speakers[i] = room.Find("T11 B2 | oryginalny zestaw audio 8 grup/" + names[i]);
            if (!speakers[i] || !stems[i] || stems[i].channels != 1 || stems[i].frequency != BraxChampionsPrivateMusic.Rate ||
                Mathf.Abs(stems[i].samples - BraxChampionsPrivateMusic.Samples) > 1 || stems[i].samples != stems[0].samples)
            { BraxBuildQuality.Warn("T11_B2_AUDIO_BAD_CHANNEL " + names[i]); return; }
            cones[i] = PrivateShowNamed(speakers[i], names[i] + "__Carbon_cone");
            if (!cones[i]) BraxBuildQuality.Warn("T11_B2_CONE_MISSING " + names[i]);
            else GameObjectUtility.SetStaticEditorFlags(cones[i].gameObject, 0);
        }
        var host = new GameObject("T11 B2 | nagłośnienie sceny");
        host.transform.SetParent(room, false);
        var player = host.AddComponent<BraxChampionsPrivateMusic>();
        player.dostep = gate;
        player.kanaly = stems;
        player.kolumny = speakers;
        player.membrany = cones;
        player.salaLokalnie = new Bounds(new Vector3(-30.5f, floor + 1.55f, 21.7f), new Vector3(11f, 3.4f, 10f));
        if (show) show.muzyka = player;
        Debug.Log("T11_PRIVATE_MUSIC songs=2 channels=L,R,SUB loop=true beats=" + BraxChampionsPrivateMusic.Beats + " show=" + (show != null));
    }
}
