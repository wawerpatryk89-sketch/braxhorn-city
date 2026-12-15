using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// OBÓZ — podpięcie nagrań kwestii (Assets/Oboz/Glosy/<KTO>/spis.json + pliki .ogg) do sceny: BraxObozGlosy na obiekcie
// sceny obozu. Brak nagrań = postacie mówią napisami i ruchem ust; build idzie dalej (ostrzeżenie tylko informacyjne).
public static class BraxObozGlosyBudowa
{
    const string Folder = "Assets/Oboz/Glosy/";

    [Serializable] sealed class Pozycja { public string tekst, plik; }
    [Serializable] sealed class Spis { public string kto; public Pozycja[] pozycje = new Pozycja[0]; }

    static IEnumerable<string> Banki()
    {
        foreach (var kto in new[] { "TRENER", "BRAX", "NYXA" }) yield return kto;
        foreach (var id in BraxLigaTabela.Id) yield return "STOL_"+id;
        yield return BraxObozRozmowy.GlosKucharki;
        yield return BraxObozRozmowy.GlosOgniska;
    }

    public static void Podepnij(GameObject scena)
    {
        try
        {
            var postacie = new List<BraxObozGlosy.Postac>();
            int nagran = 0;
            foreach (var kto in Banki())
            {
                string spisPlik = Folder + kto + "/spis.json";
                if (!File.Exists(spisPlik)) { BraxBuildQuality.Warn("OBOZ_GLOSY brak spisu " + spisPlik); continue; }
                var spis = JsonUtility.FromJson<Spis>(File.ReadAllText(spisPlik));
                if (spis == null || spis.kto != kto || spis.pozycje == null) { BraxBuildQuality.Warn("OBOZ_GLOSY błędny spis " + spisPlik); continue; }
                var teksty = new List<string>(); var klipy = new List<AudioClip>();
                foreach (var p in spis.pozycje)
                {
                    var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + p.plik);
                    if (!klip) { BraxBuildQuality.Warn("OBOZ_GLOSY brak nagrania " + p.plik); continue; }
                    teksty.Add(p.tekst); klipy.Add(klip); nagran++;
                }
                postacie.Add(new BraxObozGlosy.Postac { kto = kto, teksty = teksty.ToArray(), klipy = klipy.ToArray() });
            }
            if (postacie.Count == 0) { Debug.Log("BRAXHORN_OBOZ_GLOSY brak nagrań — kwestie napisami i ruchem ust"); return; }
            var g = scena.GetComponent<BraxObozGlosy>();
            if (!g) g = scena.AddComponent<BraxObozGlosy>();
            g.postacie = postacie.ToArray();
            Debug.Log("BRAXHORN_OBOZ_GLOSY podpięto nagrań: " + nagran + " (" + string.Join(", ", postacie.Select(p => p.kto + " " + p.klipy.Length)) + ")");
        }
        catch (Exception e) { BraxBuildQuality.Warn("OBOZ_GLOSY pominięte: " + e.Message); }
    }
}
