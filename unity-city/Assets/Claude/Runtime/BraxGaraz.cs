using System;
using System.Collections.Generic;
using UnityEngine;

// BRAXHORN — GARAŻ GRACZA: AUTA KUPOWANE ZA PRAWDZIWE PIENIĄDZE (właściciel 5.12: „za wszystko trzeba płacić, ... kupno
// samochodów”, „Auto Braxhorn i helikopter przelot też płatne i to sporo”). Jak w dużych grach: auto, którego gracz nie
// kupił, stoi — AKCJA przy drzwiach kierowcy pokazuje KUP · MODEL · CENA, zakup z portfela (BraxPortfel) robi je jego na
// zawsze (zapisane w telefonie), dopiero wtedy WSIĄDŹ. Ceny rynkowe 2026 w złotych (nowe / kolekcjonerskie):
//   Lamborghini Revuelto 2 900 000, Porsche 918 Spyder (kolekcjonerski) 6 500 000, Audi R8 890 000, Dodge Challenger
//   360 000; klasyki PRL wg modelu 25 000 – 140 000 (Polonez, Fiat 125p, Syrena, Warszawa, Star, Nysa, Żuk, Wołga …).
// Nazwa modelu z nazwy auta w scenie (generatory: KolekcjaAut „A1 | KOLEKCJA | MODEL | …”, Klasyki „KLASYK | MODEL | …”,
// StajniaAuta „STAJNIA PRL | MODEL | …”, CarBuilder — Revuelto).
public static class BraxGaraz
{
    const string Klucz = "braxhorn_garaz_auta";
    static HashSet<string> posiadane;

    static readonly (string klucz, long cena)[] Ceny =
    {
        ("REVUELTO", 2900000L), ("918", 6500000L), ("R8", 890000L), ("CHALLENGER", 360000L),
        ("POLONEZ", 45000L), ("125P", 60000L), ("126P", 35000L), ("MALUCH", 35000L), ("SYRENA", 50000L), ("WARSZAWA", 90000L),
        ("STAR", 110000L), ("JELCZ", 140000L), ("NYSA", 55000L), ("ŻUK", 45000L), ("ZUK", 45000L), ("TARPAN", 40000L),
        ("WOŁGA", 85000L), ("WOLGA", 85000L), ("WARTBURG", 30000L), ("TRABANT", 25000L), ("ŁADA", 30000L), ("LADA", 30000L),
        ("MERCEDES", 120000L), ("SKODA", 35000L), ("DACIA", 25000L),
    };

    /// <summary>The model's name from the car's object name in the scene ("A1 | KOLEKCJA | AUDI R8 | …" → "AUDI R8").</summary>
    public static string Model(string obiekt)
    {
        string n = obiekt ?? "";
        if (n.StartsWith("A1 | ORIGINAL estate sports car", StringComparison.Ordinal)) return "LAMBORGHINI REVUELTO";
        foreach (var p in new[] { "A1 | KOLEKCJA | ", "KLASYK | ", "STAJNIA PRL | " })
            if (n.StartsWith(p, StringComparison.Ordinal)) { n = n.Substring(p.Length); break; }
        int bar = n.IndexOf(" | ", StringComparison.Ordinal); if (bar > 0) n = n.Substring(0, bar);
        n = n.Trim().ToUpperInvariant();
        return n.Length > 0 ? n : "AUTO";
    }

    public static long Cena(string obiekt)
    {
        string m = Model(obiekt);
        foreach (var (k, c) in Ceny) if (m.Contains(k)) return c;
        string n = obiekt ?? "";
        return n.StartsWith("KLASYK", StringComparison.Ordinal) || n.StartsWith("STAJNIA PRL", StringComparison.Ordinal) ? 60000L : 650000L;
    }

    static HashSet<string> Posiadane()
    {
        if (posiadane != null) return posiadane;
        posiadane = new HashSet<string>();
        foreach (var s in PlayerPrefs.GetString(Klucz, "").Split('\n')) if (s.Length > 0) posiadane.Add(s);
        return posiadane;
    }

    public static bool Ma(string obiekt) => Posiadane().Contains(obiekt ?? "");
    public static int Ile => Posiadane().Count;

    /// <summary>Buys the car for its price from the wallet; false (BRAK ŚRODKÓW on the screen) when the money is short.</summary>
    public static bool Kup(string obiekt)
    {
        if (Ma(obiekt)) return true;
        string m = Model(obiekt); long c = Cena(obiekt);
        if (!BraxPortfel.Zaplac(c, "zakup auta · " + m)) return false;
        Posiadane().Add(obiekt ?? "");
        PlayerPrefs.SetString(Klucz, string.Join("\n", Posiadane())); PlayerPrefs.Save();
        Debug.Log("BRAXHORN_GARAZ kupione " + m + " za " + c + " zł · aut w garażu " + Ile);
        return true;
    }
}
