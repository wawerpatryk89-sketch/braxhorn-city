#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// KONTROLA NOWOŚCI („sprawdzić, czy tam jest wszystko: nowy komisariat, nowy szpital, nowe sale”). Czyta gotowe, zapisane sceny miasta i szuka każdej
// nowości po nazwie obiektu nadanej przez jej montaż, z niepustą geometrią. Brak czegokolwiek zatrzymuje build i podaje pełną listę.
public static class BraxWindowsNowosci
{
    // nazwa dla właściciela | sceny, w których może stać (puste = dowolna) | początki nazw obiektów (wystarczy jeden) | najmniej siatek
    static readonly (string co, string scena, string[] nazwy, int siatek)[] Lista =
    {
        ("Komisariat X400 z więzieniem i depozytem", "Mistrzowie_Komisariat_X400", new[] { "MIASTO MISTRZÓW | KOMISARIAT X400" }, 20),
        ("Szpital Z650", "Mistrzowie_Szpital_Z650", new[] { "MIASTO MISTRZÓW | SZPITAL Z650" }, 20),
        ("Holownik przy komisariacie", "", new[] { "BRAXHORN H4 | postój" }, 5),
        ("Sala Bokserska 1", "Mistrzowie_Sala_Bokserska_1", new[] { "MIASTO MISTRZÓW | SALA BOKSERSKA 1" }, 20),
        ("Akademia MMA", "Mistrzowie_Akademia_MMA", new[] { "MIASTO MISTRZÓW | AKADEMIA MMA" }, 10),
        ("Arena 2", "Mistrzowie_Arena_2", new[] { "MIASTO MISTRZÓW | ARENA 2" }, 20),
        // miasto trzyma te cztery budynki w scenie głównej (montaż pomija ich osobne sceny: brak dużych płaszczyzn na widok z daleka)
        ("Apartamenty Perla", "", new[] { "MIASTO MISTRZÓW | APARTAMENTY Perla" }, 5),
        ("Apartamenty Onice", "", new[] { "MIASTO MISTRZÓW | APARTAMENTY Onice" }, 5),
        ("Apartamenty Ravello", "", new[] { "MIASTO MISTRZÓW | APARTAMENTY Ravello" }, 5),
        ("Apartamenty Sora", "", new[] { "MIASTO MISTRZÓW | APARTAMENTY Sora" }, 5),
        ("Wieża T15", "", new[] { "T15 | " }, 3), ("Wieża T16", "", new[] { "T16 | " }, 3), ("Wieża T19", "", new[] { "T19 | " }, 3),
        ("Stacja paliw Z330", "Mistrzowie_Stacja_Paliw", new[] { "MIASTO MISTRZÓW | STACJA PALIW" }, 10),
        ("Aquapark V10", "Mistrzowie_Aquapark", new[] { "AQUAPARK BRAXHORN" }, 10),
        ("Panorama V2 nad promenadą", "", new[] { "PANORAMA V2 | wiadukt" }, 5),
        ("Bar FALA", "", new[] { "PROMENADA | FALA | Beach Bar 02" }, 10),
        ("Salon Braxhorn Auto", "Mistrzowie_Salon_BraxhornAuto", new[] { "MIASTO MISTRZÓW | SALON " }, 20),
        ("Dyskoteka PULS", "Mistrzowie_PULS_Dyskoteka", new[] { "MIASTO MISTRZÓW | DYSKOTEKA " }, 20),
        ("Kasyno T11", "Mistrzowie_T11_Kasyno", new[] { "T11 | KASYNO WAWER" }, 20),
        ("Hotel Sobczak T03", "Mistrzowie_T03_HotelSobczak", new[] { "T03 | HOTEL SOBCZAK" }, 20),
        ("Galeria G1", "Mistrzowie_G1_Galeria", new[] { "G1 | GALERIA" }, 20),
        ("Arena A1", "Mistrzowie_A1_Arena", new[] { "A1 | BRAXHORN CHAMPION ARENA" }, 20),
        ("Centrum Fitness V5", BraxWindowsFitness.Scena, new[] { BraxWindowsFitness.Nazwa }, 400),
        ("Restauracja Marina z załogą", BraxWindowsRestauracja.Scena, new[] { BraxWindowsRestauracja.Nazwa }, 200),
        ("Samolot z banerem", "", new[] { BraxWindowsSamolot.Nazwa }, 8),
        ("Życie miasta: mieszkańcy i auta", "", new[] { BraxWindowsZycie.Nazwa }, 150),
    };
    // osoby z obsadą: liczone po skryptach w całym mieście
    public static List<string> Sprawdz()
    {
        var braki = new List<string>(); var raport = new List<string>(); var znalezione = new bool[Lista.Length];
        var sceny = new[] { BraxChampionsExplorer.ScenePath }.Concat(BraxChampionsPodzial.Sceny()).ToArray(); var nazwyScen = sceny.Select(Path.GetFileNameWithoutExtension).ToArray();
        int ludzi = 0, zwierzat = 0;
        foreach (var p in sceny)
        {
            var s = EditorSceneManager.OpenScene(p, OpenSceneMode.Single); string n = Path.GetFileNameWithoutExtension(p);
            foreach (var g in s.GetRootGameObjects())
            {
                ludzi += g.GetComponentsInChildren<MonoBehaviour>(true).Count(m => m && m.GetType().Name.IndexOf("Zalog", StringComparison.OrdinalIgnoreCase) >= 0);
                zwierzat += g.GetComponentsInChildren<MonoBehaviour>(true).Count(m => m && m.GetType().Name.StartsWith("BraxFauna", StringComparison.Ordinal));
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < Lista.Length; i++)
                    {
                        if (znalezione[i] || Lista[i].scena.Length > 0 && Lista[i].scena != n || !Lista[i].nazwy.Any(x => t.name.StartsWith(x, StringComparison.Ordinal))) continue;
                        int ile = t.GetComponentsInChildren<MeshFilter>(true).Count(m => m.sharedMesh && m.sharedMesh.vertexCount > 0) + t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(m => m.sharedMesh);
                        if (ile < Lista[i].siatek) continue;
                        znalezione[i] = true; raport.Add("OK    " + Lista[i].co + " · " + n + " · siatek " + ile);
                    }
            }
        }
        for (int i = 0; i < Lista.Length; i++) if (!znalezione[i]) { braki.Add(Lista[i].co); raport.Add("BRAK  " + Lista[i].co + (Lista[i].scena.Length > 0 && !nazwyScen.Contains(Lista[i].scena) ? " · nie ma sceny " + Lista[i].scena : "")); }
        raport.Add("sceny " + sceny.Length + " · skrypty załogi " + ludzi + " · zwierzęta " + zwierzat);
        if (ludzi == 0) braki.Add("załoga lokali"); if (zwierzat == 0) braki.Add("zwierzęta");
        Directory.CreateDirectory("../mistrzowie-evidence"); File.WriteAllLines("../mistrzowie-evidence/nowosci.txt", raport);
        Debug.Log("BRAX_WINDOWS_NOWOSCI\n" + string.Join("\n", raport));
        return braki;
    }
}
#endif
