#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// OBÓZ — LUSTRO MAVEN CENTRAL DLA GRADLE (2.12.2026 noc, build 46972607157). Gradle pobiera wtyczkę Androida 8.7.2
/// i jej zależności przy każdym buildzie (kontener Unity nie trzyma pamięci Gradle). Maven Central odpowiedział runnerowi
/// GitHub „429 Too Many Requests” i build padł po 75 minutach, już po kompilacji i scenie. Tu, tylko w APK obozu
/// (com.braxhorn.oboz), do obu bloków `repositories` w wygenerowanym settings.gradle dochodzi na pierwszym miejscu
/// oficjalne lustro Maven Central od Google; dotychczasowe repozytoria zostają jako zapas. Miasto i osiedle bez zmian.
/// </summary>
public sealed class BraxObozGradleLustro : IPostGenerateGradleAndroidProject
{
    public const string Pakiet = "com.braxhorn.oboz";
    public const string Lustro = "https://maven-central.storage-download.googleapis.com/maven2/";
    public int callbackOrder => 900;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != Pakiet) return;
        var root = Directory.GetParent(path)?.FullName;
        foreach (var nazwa in new[] { "settings.gradle", "settings.gradle.kts" })
        {
            var plik = root == null ? null : Path.Combine(root, nazwa);
            if (plik == null || !File.Exists(plik)) continue;
            var tekst = File.ReadAllText(plik);
            var nowy = Wstaw(tekst, nazwa.EndsWith(".kts"));
            if (nowy != tekst) File.WriteAllText(plik, nowy);
            Debug.Log("BRAXHORN_OBOZ_GRADLE_LUSTRO " + nazwa + ": bloków repositories z lustrem " + Policz(nowy) + " (" + Lustro + ")");
            return;
        }
        Debug.LogWarning("BRAXHORN_OBOZ_GRADLE_LUSTRO brak settings.gradle obok " + path + " — Gradle bez lustra");
    }

    /// <summary>Lustro jako pierwsze repozytorium w każdym bloku `repositories {`. Idempotentne.</summary>
    public static string Wstaw(string tekst, bool kts = false)
    {
        if (string.IsNullOrEmpty(tekst) || tekst.Contains(Lustro)) return tekst;
        string wpis = kts ? "maven { url = uri(\"" + Lustro + "\") }" : "maven { url \"" + Lustro + "\" }";
        return Regex.Replace(tekst, @"(\brepositories\s*\{)", "$1\n        " + wpis);
    }

    public static int Policz(string tekst) => Regex.Matches(tekst ?? "", Regex.Escape(Lustro)).Count;
}
#endif
