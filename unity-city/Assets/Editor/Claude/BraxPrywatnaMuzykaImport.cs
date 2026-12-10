using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// 10.12 (bolid 48411020264, ETAP 1 zabity, exit code 137): Unity padł z braku pamięci (RAM 14,9/15,7 GB + swap 22,9 GB) na
// imporcie 71-minutowego seta z balkonu DJ (Prywatne/Miasto/bydgoszcz_balkon_dj/chometowo_club_mix_2003_cd1.ogg) — na samym
// końcu generowania miasta. BraxBydgoszcz.Muzyka importowała set domyślnie (rozpakowany, Vorbis 100 %), a potem zmieniała
// ustawienia i importowała drugi raz (SaveAndReimport), gdy pamięć edytora była już pełna.
// Teraz: (1) ustawienia docelowe (strumień z pliku, Vorbis 0,3, wczytywanie w tle) są nadawane PRZED każdym importem, więc
// nie ma drugiego importu; (2) set jest importowany na samym początku buildu (BraxGymBuild.BuildInternal), gdy edytor zajmuje
// ok. 1–2 GB, a nie po 2 godzinach generowania.
public sealed class BraxPrywatnaMuzykaImport : AssetPostprocessor
{
    public const string KatalogBalkonu = "/Prywatne/Miasto/bydgoszcz_balkon_dj/";
    public const float JakoscSetu = .3f;                     // ta sama co w BraxBydgoszcz.Muzyka (ok. 60 MB w APK)

    void OnPreprocessAudio()
    {
        if (assetPath.Replace('\\', '/').IndexOf(KatalogBalkonu, StringComparison.Ordinal) < 0) return;
        var ai = (AudioImporter)assetImporter;
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = JakoscSetu;
        ai.defaultSampleSettings = s; ai.loadInBackground = true;
    }

    /// <summary>Import prywatnej muzyki rejonu na starcie buildu (mało zajętej pamięci). Bez paczki — nic.</summary>
    public static void ImportujWczesnie()
    {
        string kat = "Assets/Source" + KatalogBalkonu.TrimEnd('/');
        if (!Directory.Exists(kat)) { Debug.Log("BRAXHORN_MUZYKA_IMPORT brak katalogu " + kat + " — pominięte"); return; }
        foreach (var f in Directory.GetFiles(kat, "*.ogg"))
        {
            string p = f.Replace('\\', '/');
            var t = DateTime.UtcNow;
            // 10.12 (bolid 48451123164: set importowany 2 × po 79 s — raz przez odświeżenie bazy, raz tutaj): jawny import tylko wtedy,
            // gdy klipu jeszcze nie ma albo ma inne ustawienia niż docelowe (ImportAsset importuje od nowa nawet aktualny plik)
            var jest = AssetImporter.GetAtPath(p) as AudioImporter;
            bool gotowy = AssetDatabase.LoadAssetAtPath<AudioClip>(p) && jest && jest.defaultSampleSettings.loadType == AudioClipLoadType.Streaming &&
                          jest.defaultSampleSettings.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Abs(jest.defaultSampleSettings.quality - JakoscSetu) < .01f;
            if (!gotowy) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(p) as AudioImporter;
            string st = imp == null ? "brak importera" : imp.defaultSampleSettings.loadType + " " + imp.defaultSampleSettings.compressionFormat + " " + imp.defaultSampleSettings.quality.ToString("F2");
            Debug.Log("BRAXHORN_MUZYKA_IMPORT " + p + (gotowy ? " (już zaimportowany — bez ponownego importu)" : "") + " (" + st + ") w " + (DateTime.UtcNow - t).TotalSeconds.ToString("F0") + " s, pamięć edytora "
                      + (GC.GetTotalMemory(false) / 1048576) + " MB zarządzanej");
        }
    }
}
