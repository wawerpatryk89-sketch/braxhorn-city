#if UNITY_ANDROID
// MIASTO MISTRZÓW - the APK packed without Android's release lint (owner 10.12.2026 17:03, with Miasto R1's report of its
// failed build: "Przeczytaj by u ciebie to się nie powtórzyło").
// Miasto R1's Gradle failed in :unityLibrary:bundleReleaseLocalLintAar - "Archive's size exceeds the limit of 4GByte": the
// release lint packs the whole Unity library with the game's data once more, uncompressed, into an archive of its own.
// Our build runs the very same task (build 95: lintVitalAnalyzeRelease, bundleReleaseLocalLintAar) and its APK was already
// 4 186 296 720 bytes - 109 MB under 4 GiB; the cruise ships, yachts, cars and music added since would cross it.
// As Miasto R1 (its own file, read only there): the release lint off (the game needs no lint report), Gradle's archives
// zip64. Nothing of the game's look or data changes.
// NOT solved here: Android installs no APK over 4 GiB - if the game's data itself crosses it, the APK has to get smaller.
using System.IO;
using UnityEditor.Android;
using UnityEngine;

public class BraxChampionsGradleBezLintu : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    public const string Znacznik = "// BRAXHORN MISTRZOWIE: bez lintu przy release (archiwum lintu z danymi gry > 4 GB)";
    public const string Dopisek =
        "\n" + Znacznik + "\n" +
        "android {\n" +
        "    lint {\n" +
        "        checkReleaseBuilds false\n" +
        "        abortOnError false\n" +
        "    }\n" +
        "}\n" +
        "tasks.withType(Zip).configureEach { zip64 = true }\n";

    public void OnPostGenerateGradleAndroidProject(string sciezka)
    {
        try
        {
            string biblioteka = sciezka.TrimEnd('/', '\\');
            string korzen = Path.GetDirectoryName(biblioteka);
            foreach (var modul in new[] { biblioteka, Path.Combine(korzen ?? biblioteka, "launcher") })
            {
                string plik = Path.Combine(modul, "build.gradle");
                if (!File.Exists(plik)) { Debug.LogWarning("BRAX_GRADLE_BEZ_LINTU brak pliku " + plik); continue; }
                if (File.ReadAllText(plik).Contains(Znacznik)) continue;
                File.AppendAllText(plik, Dopisek);
                Debug.Log("BRAX_GRADLE_BEZ_LINTU lint przy release wyłączony, archiwa zip64: " + plik);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("BRAX_GRADLE_BEZ_LINTU " + e.GetType().Name + ": " + e.Message); }
    }
}
#endif
