using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// BRAXHORN 10.12.2026 - the game's data beside the APK, the build's side (one mechanism for every region; the region only
// switches it on before BraxContentBuild.Baseline and gives its zone and scenes as before - nothing of a region is in here).
// Owner 17:16 "będziemy jeszcze więksi ważyć bo dojdzie fabuła ludzie auta itd a na jakości nie tracimy"; 17:19 "Jeżeli tak
// jest ok to tak" (a small APK, the data in files beside it). Android installs no APK over 4 GiB.
//   PozaApk = true  -> the base's bundles are NOT copied into StreamingAssets; they go into data files
//                      BraxContentBuild/dane/braxhorn-<zone>-dane-<8 of the base>-<i>z<n>.zip of under 1.9 GB each (plain
//                      ZIPs, stored), and Resources/BraxContentDane.json lists them (BraxContentDane reads it in the game);
//                      the catalog stays in the APK. A bundle bigger than one data file stays in the APK (logged).
//   anything failing here -> everything goes into the APK as before (logged): the data files never stop a build.
public static class BraxContentDaneBuild
{
    public static bool PozaApk;
    public const string Katalog = BraxContentBuild.Work + "/dane";
    public const string Spis = "Assets/Resources/BraxContentDane.json";

    /// <summary>The names of the base's files that travel in data files (not to be copied into the APK); empty = none.</summary>
    public static HashSet<string> Zapisz(BraxContentManifest m, string zrodlo)
    {
        var poza = new HashSet<string>();
        Usun();
        if (!PozaApk) return poza;
        try
        {
            var paczki = m.files.Where(f => f.name.EndsWith(".bundle", StringComparison.Ordinal)).OrderBy(f => f.name, StringComparer.Ordinal).ToArray();
            var czesc = new int[paczki.Length];
            int ile = BraxContentDanePaczka.Podziel(paczki.Select(f => f.bytes).ToList(), BraxContentDanePaczka.LimitCzesci, czesc);
            if (ile == 0) { Debug.LogWarning("BRAX_CONTENT_DANE nic do wyniesienia poza APK"); return poza; }
            for (int i = 0; i < paczki.Length; i++)
                if (czesc[i] == 0) Debug.LogWarning("BRAX_CONTENT_DANE paczka większa niż jeden plik danych, zostaje w APK: " + paczki[i].name + " " + paczki[i].bytes);
            Directory.CreateDirectory(Katalog);
            string osiem = m.baseId.Substring(m.baseId.Length - 8);
            var spis = new BraxDaneSpis { baseId = m.baseId, parts = new BraxDaneCzesc[ile] };
            var pliki = new List<BraxDanePlik>();
            for (int c = 1; c <= ile; c++)
            {
                string nazwa = "braxhorn-" + m.zone + "-dane-" + osiem + "-" + c + "z" + ile + ".zip", zip = Katalog + "/" + nazwa;
                var tej = Enumerable.Range(0, paczki.Length).Where(i => czesc[i] == c).Select(i => paczki[i]).ToArray();
                BraxContentDanePaczka.Zapisz(zip, tej.Select(f => new KeyValuePair<string, string>(f.name, zrodlo + "/" + f.name)));
                spis.parts[c - 1] = new BraxDaneCzesc { name = nazwa, bytes = new FileInfo(zip).Length, sha256 = BraxContentDanePaczka.Sha(zip) };
                pliki.AddRange(tej.Select(f => new BraxDanePlik { name = f.name, sha256 = f.sha256, bytes = f.bytes, part = c }));
                // read back as the game will: the data file must name itself and hold exactly its files
                spis.files = pliki.ToArray();
                if (BraxContentDanePaczka.KtoraCzesc(zip, spis) != c) throw new InvalidDataException("plik danych nie czyta się z powrotem: " + nazwa);
                Debug.Log("BRAX_CONTENT_DANE plik " + c + "/" + ile + " " + nazwa + " paczek=" + tej.Length + " bajtów=" + spis.parts[c - 1].bytes);
            }
            spis.files = pliki.ToArray();
            BraxContentDanePaczka.Sprawdz(spis);
            Directory.CreateDirectory(Path.GetDirectoryName(Spis));
            File.WriteAllText(Spis, JsonUtility.ToJson(spis, true));
            File.WriteAllText(Katalog + "/spis.json", JsonUtility.ToJson(spis, true));
            foreach (var f in pliki) poza.Add(f.name);
            long wApk = m.files.Where(f => !poza.Contains(f.name)).Sum(f => f.bytes);
            Debug.Log("BRAX_CONTENT_DANE poza APK: plików danych=" + ile + " paczek=" + pliki.Count + " bajtów=" + pliki.Sum(f => f.bytes) +
                      " · z bazy w APK zostaje bajtów=" + wApk);
            return poza;
        }
        catch (Exception e)
        {
            Debug.LogWarning("BRAX_CONTENT_DANE nieudane (" + e.GetType().Name + ": " + e.Message + ") - wszystko idzie do APK jak dotąd");
            Usun(); poza.Clear(); return poza;
        }
    }

    static void Usun()
    {
        if (Directory.Exists(Katalog)) Directory.Delete(Katalog, true);
        if (File.Exists(Spis)) AssetDatabase.DeleteAsset(Spis);
        if (File.Exists(Spis)) File.Delete(Spis);
        if (File.Exists(Spis + ".meta")) File.Delete(Spis + ".meta");
    }
}
