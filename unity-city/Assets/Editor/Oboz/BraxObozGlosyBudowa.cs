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
        yield return BraxObozKierowca.Glos;   // kierowca autokaru (przyjazd, 19.12)
    }

    // Existing voice libraries keep their original paths and Unity GUIDs.
    // Only the clips in the current script are linked to the scene.
    static string FolderNagran(string profil)
    {
        if (profil == "STOL_BULDOG") return "STOL_BEAR";
        if (profil == "STOL_GORYL") return "STOL_DEMON";
        return profil;
    }

    static bool WScenariuszu(string profil, string tekst)
    {
        if (profil == BraxObozRozmowy.GlosOgniska)
            return BraxObozRozmowy.MowaWieczorna.Contains(tekst) || BraxObozRozmowy.Wyroznieni.Contains(tekst);
        if (!profil.StartsWith("STOL_", StringComparison.Ordinal)) return true;
        if (profil == BraxObozRozmowy.GlosKucharki)
            return BraxObozRozmowy.ObslugaStolu.Any(d => d.kucharka == tekst);
        if (profil == BraxObozRozmowy.ProfilStolu(0) && BraxObozRozmowy.ObslugaStolu.Any(d => d.brax == tekst)) return true;
        foreach (var d in BraxObozRozmowy.DialogiStolu)
            if ((d.poczatek == tekst && profil == BraxObozRozmowy.ProfilStolu(d.kto)) ||
                (d.odpowiedz == tekst && profil == BraxObozRozmowy.ProfilStolu(d.kto ^ 1))) return true;
        for (int i = 0; i < BraxObozRozmowy.ReakcjeWieczorne.Length; i++)
            if (tekst == BraxObozRozmowy.ReakcjeWieczorne[i] && profil == BraxObozRozmowy.ProfilStolu(i)) return true;
        return false;
    }

    public static void Podepnij(GameObject scena)
    {
        try
        {
            var postacie = new List<BraxObozGlosy.Postac>();
            int nagran = 0;
            foreach (var kto in Banki())
            {
                string zrodlo = FolderNagran(kto);
                string spisPlik = Folder + zrodlo + "/spis.json";
                if (!File.Exists(spisPlik)) { BraxBuildQuality.Warn("OBOZ_GLOSY brak spisu " + spisPlik); continue; }
                var spis = JsonUtility.FromJson<Spis>(File.ReadAllText(spisPlik));
                if (spis == null || spis.kto != zrodlo || spis.pozycje == null) { BraxBuildQuality.Warn("OBOZ_GLOSY błędny spis " + spisPlik); continue; }
                var teksty = new List<string>(); var klipy = new List<AudioClip>();
                foreach (var p in spis.pozycje)
                {
                    if (!WScenariuszu(kto, p.tekst)) continue;
                    var klip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + p.plik);
                    if (!klip) { BraxBuildQuality.Warn("OBOZ_GLOSY brak nagrania " + p.plik); continue; }
                    int poprzedni = teksty.IndexOf(p.tekst);
                    if (poprzedni >= 0)
                    {
                        if (klipy[poprzedni] != klip) BraxBuildQuality.Warn("OBOZ_GLOSY różne nagrania tej samej kwestii " + p.plik);
                        continue;
                    }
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
