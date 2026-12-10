#if UNITY_ANDROID
// MIASTO R1 — pakowanie APK bez lintu Androida (10.12.2026, build 48534521833).
// Gradle padł w :unityLibrary:bundleReleaseLocalLintAar: „Archive's size exceeds the limit of 4GByte”. To NIE był APK:
// przy buildzie release Android uruchamia lint („lintVital”), który pakuje całą bibliotekę Unity razem z danymi gry
// do osobnego archiwum bez kompresji. Dane miasta (3,1 GB) + biblioteki przekroczyły 4 GB. Sam APK jest ściskany
// (30.11: 2,44 GB danych → APK 1,36 GB), więc gra mieści się dalej. Lint przy release wyłączony (gra nie potrzebuje
// raportu lintu), archiwa Gradle z zip64 na zapas. Bez zmiany wyglądu i bez zmiany danych gry.
//
// Ten plik NIE leży w Assets w repozytorium: workflow kopiuje go do Assets/Editor/Claude PO policzeniu klucza świata
// (unity-tools/claude/rejon_buildu.py), więc nie unieważnia zapisanego miasta — build z gotowego świata robi tylko APK.
using System.IO;
using UnityEditor.Android;
using UnityEngine;

public class BraxGradleBezLintu : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    public const string Znacznik = "// BRAXHORN: bez lintu przy release (dane gry > 4 GB w archiwum lintu)";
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
                if (!File.Exists(plik)) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_GRADLE brak pliku " + plik); continue; }
                if (File.ReadAllText(plik).Contains(Znacznik)) continue;
                File.AppendAllText(plik, Dopisek);
                Debug.Log("BRAXHORN_GRADLE lint przy release wyłączony, archiwa zip64: " + plik);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_GRADLE " + e.GetType().Name + ": " + e.Message); }
    }
}
#endif
