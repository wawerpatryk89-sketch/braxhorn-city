using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// BRAXHORN — GARAŻ GRACZA: AUTA KUPIONE ZA PRAWDZIWE PIENIĄDZE (właściciel 5.12: „za wszystko trzeba płacić, ... kupno
// samochodów”, „Auto Braxhorn ... też płatne i to sporo”; „w salonie nie ma tych aut, co wymieniłeś — one stoją przed areną
// tymczasowo dla mnie do poruszania się”). Auta kupuje się w salonie BRAXHORN AUTO PREMIUM (BraxChampionsSalonSprzedaz:
// cena z salonu, zapłata z portfela BraxPortfel); kupione zostają w telefonie na zawsze. Auta przed areną są właściciela —
// wolne do jazdy. KLASYKI STAJNI PRL SĄ NA WYNAJEM (właściciel 5.12: „A auta klasyki mają być na wynajem”): przy aucie
// WYNAJMIJ · MODEL · STAWKA ZA GODZINĘ, zapłata z portfela, wynajem na godzinę według zegara telefonu (zapisany w telefonie);
// w czasie jazdy każda kolejna rozpoczęta godzina dolicza się sama jak w wypożyczalni, po końcu wynajmu auto wraca na swoje
// miejsce w stajni (BraxChampionsCar). Model() daje nazwę auta z jego nazwy w scenie (napis WSIĄDŹ · MODEL).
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

    // ---------------------------------------------------------------- the classics' rent
    const string KluczWynajmu = "braxhorn_wynajem_klasykow";
    public const int MinutWynajmu = 60;
    // zł for an hour of the classic (PRL classic rentals: 300-1 000 zł for a few hours); tuning +60, milicja +40
    static readonly (string klucz, int zl)[] Stawki =
    {
        ("STAR", 280), ("BOSNA", 200), ("WARSZAWA", 180), ("NYSA", 170), ("ŻUK", 170), ("POLONEZ", 150), ("125P", 150),
        ("SYRENA", 140), ("126P", 120), ("TRABANT", 120),
    };
    static Dictionary<string, DateTime> wynajete;

    /// <summary>A classic of the STAJNIA PRL (the owner's classics and his own PRL cars): rented, not bought.</summary>
    public static bool Klasyk(string obiekt) => obiekt != null && (obiekt.StartsWith("KLASYK | ", StringComparison.Ordinal) || obiekt.StartsWith("STAJNIA PRL | ", StringComparison.Ordinal));

    /// <summary>The classic's rate in zł for an hour.</summary>
    public static int Stawka(string obiekt)
    {
        string m = Model(obiekt); int zl = 150;
        foreach (var (k, c) in Stawki) if (m.Contains(k)) { zl = c; break; }
        if (m.Contains("TUNING")) zl += 60;
        if (m.Contains("MILICJA")) zl += 40;
        return zl;
    }

    static Dictionary<string, DateTime> Wynajete()
    {
        if (wynajete != null) return wynajete;
        wynajete = new Dictionary<string, DateTime>();
        long teraz = DateTime.UtcNow.Ticks;
        foreach (var s in PlayerPrefs.GetString(KluczWynajmu, "").Split('\n'))
        {
            int tab = s.LastIndexOf('\t');
            if (tab > 0 && long.TryParse(s.Substring(tab + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out long t) && t > teraz)
                wynajete[s.Substring(0, tab)] = new DateTime(t, DateTimeKind.Utc);
        }
        return wynajete;
    }

    /// <summary>Minutes of the rent left (id: the classic's name and its bay in the stable); 0 when not rented.</summary>
    public static double Zostalo(string id) => Wynajete().TryGetValue(id ?? "", out var d) ? Math.Max(0.0, (d - DateTime.UtcNow).TotalMinutes) : 0.0;
    public static bool Wynajety(string id) => Zostalo(id) > 0.0;

    /// <summary>Rents the classic for the next hour (from now, or from the end of the hour it still has) at its rate from the
    /// wallet; false (BRAK ŚRODKÓW) when the money is short.</summary>
    public static bool Wynajmij(string id, string obiekt)
    {
        int zl = Stawka(obiekt); string m = Model(obiekt);
        if (!BraxPortfel.Zaplac(zl, "wynajem klasyka · " + m + " · " + MinutWynajmu + " min")) return false;
        var od = Wynajete().TryGetValue(id ?? "", out var d) && d > DateTime.UtcNow ? d : DateTime.UtcNow;
        Wynajete()[id ?? ""] = od.AddMinutes(MinutWynajmu);
        var linie = new List<string>();
        foreach (var kv in Wynajete()) if (kv.Value > DateTime.UtcNow) linie.Add(kv.Key + "\t" + kv.Value.Ticks.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(KluczWynajmu, string.Join("\n", linie)); PlayerPrefs.Save();
        Debug.Log("BRAXHORN_WYNAJEM " + m + " " + zl + " zł · do " + Wynajete()[id ?? ""].ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture));
        return true;
    }
}
