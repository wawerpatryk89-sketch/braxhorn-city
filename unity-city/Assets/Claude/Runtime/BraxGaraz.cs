using System;
using System.Collections.Generic;
using UnityEngine;

// BRAXHORN — GARAŻ GRACZA: AUTA KUPIONE ZA PRAWDZIWE PIENIĄDZE (właściciel 5.12: „za wszystko trzeba płacić, ... kupno
// samochodów”, „Auto Braxhorn ... też płatne i to sporo”; „w salonie nie ma tych aut, co wymieniłeś — one stoją przed areną
// tymczasowo dla mnie do poruszania się”). Auta kupuje się w salonie BRAXHORN AUTO PREMIUM (BraxChampionsSalonSprzedaz:
// cena z salonu, zapłata z portfela BraxPortfel); kupione zostają w telefonie na zawsze. Auta przed areną, klasyki i stajnia
// PRL są właściciela — wolne do jazdy. Model() daje nazwę auta z jego nazwy w scenie (napis WSIĄDŹ · MODEL).
public static class BraxGaraz
{
    const string Klucz = "braxhorn_garaz_auta";
    static HashSet<string> posiadane;

    /// <summary>The model's name from the car's object name in the scene ("A1 | KOLEKCJA | AUDI R8 | …" → "AUDI R8").</summary>
    public static string Model(string obiekt)
    {
        string n = obiekt ?? "";
        if (n.StartsWith("A1 | ORIGINAL estate sports car", StringComparison.Ordinal)) return "LAMBORGHINI REVUELTO";
        foreach (var p in new[] { "A1 | KOLEKCJA | ", "KLASYK | ", "STAJNIA PRL | ", "SALON KUPIONE | " })
            if (n.StartsWith(p, StringComparison.Ordinal)) { n = n.Substring(p.Length); break; }
        int bar = n.IndexOf(" | ", StringComparison.Ordinal); if (bar > 0) n = n.Substring(0, bar);
        n = n.Trim().ToUpperInvariant();
        return n.Length > 0 ? n : "AUTO";
    }

    static HashSet<string> Posiadane()
    {
        if (posiadane != null) return posiadane;
        posiadane = new HashSet<string>();
        foreach (var s in PlayerPrefs.GetString(Klucz, "").Split('\n')) if (s.Length > 0) posiadane.Add(s);
        return posiadane;
    }

    public static bool Ma(string id) => Posiadane().Contains(id ?? "");
    public static int Ile => Posiadane().Count;

    /// <summary>Buys the car (id: the salon's "SALON | plik") for cena from the wallet; false (BRAK ŚRODKÓW on the screen)
    /// when the money is short.</summary>
    public static bool Kup(string id, string model, long cena)
    {
        if (Ma(id)) return true;
        if (!BraxPortfel.Zaplac(cena, "zakup auta · " + model)) return false;
        Posiadane().Add(id ?? "");
        PlayerPrefs.SetString(Klucz, string.Join("\n", Posiadane())); PlayerPrefs.Save();
        Debug.Log("BRAXHORN_GARAZ kupione " + model + " za " + cena + " zł · aut w garażu " + Ile);
        return true;
    }
}
