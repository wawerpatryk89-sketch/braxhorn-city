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
            if (settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                Mathf.Abs(settings.quality - .7f) > .01f || !importer.loadInBackground || importer.forceToMono || settings.preloadAudioData)
            {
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
        var first = PrivateMusicClip("WAWER_Muzyka_01_Unity.ogg");
        var second = PrivateMusicClip("WAWER_Muzyka_02_Unity.ogg");
        if (!first && !second) return;
        var host = new GameObject("T11 B2 | muzyka właściciela, dwa nagrania");
        host.transform.SetParent(room, false);
        var music = host.AddComponent<BraxClaudeMuzyka>();
        music.utwor = first ? first : second;
        music.glosnosc = .48f; music.przyGlosniku = 1.4f;
        music.przezSciane = .12f; music.zasiegZewn = 8f; music.pasmoZewn = 500f;
        var playlist = host.AddComponent<BraxChampionsPrivateMusic>();
        playlist.muzyka = music; playlist.utwory = new[] { first, second };
        playlist.salaLokalnie = new Bounds(new Vector3(-30.5f, floor + 1.6f, 21.7f), new Vector3(10.6f, 3.2f, 9.6f));
        playlist.glosnikiLokalnie = new[] { new Vector3(-32.35f, floor + .7f, 24.38f), new Vector3(-28.65f, floor + .7f, 24.38f) };
        Debug.Log("T11_PRIVATE_MUSIC ownerRecordings=" + ((first ? 1 : 0) + (second ? 1 : 0)) + " streaming=true existingMusicChannel=true");
    }
}
