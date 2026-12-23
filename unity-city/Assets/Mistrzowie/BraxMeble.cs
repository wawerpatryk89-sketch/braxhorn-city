using System;
using System.Collections.Generic;
using UnityEngine;

// KOLEKCJA MEBLI BRAXHORN — katalog i zapis (właściciel 23.12.2026: „iść do sklepu, kupić sobie nowe i podmienić w swoim mieszkaniu”,
// „jak kupi, to z automatu mu się będzie usuwało i będzie się wstawiało nowe”). Kupuje się w salonie mebli w galerii (BraxSalonMebli),
// mebel staje w mieszkaniu gracza (BraxMojDom) w miejscu starego mebla tego samego rodzaju. Zapis w PlayerPrefs, zapłata z BraxPortfel.
// Wymiary w metrach w układzie modelu: x w prawo, y w górę, z do przodu.
public static class BraxMeble
{
    public sealed class Wzor
    {
        public string id, rodzaj, nazwa, mat = "", siad = "";
        public long cena;
        public float dlugosc;                      // na wymiar: długość w metrach, 0 = jedna wielkość
        public float[] pudla = new float[0];       // kolizje: po 6 liczb (środek x y z, wymiar x y z)
        public float[] siedzenia = new float[0];   // miejsca do siedzenia: po 4 liczby (x y z, obrót)
    }
    /// <summary>"SOFA MONACO · WELUR BORDO"</summary>
    public static string Pelna(Wzor w) => w == null ? "" : w.mat.Length > 0 ? w.nazwa + " · " + w.mat : w.nazwa;
    // ta sama bryła w innym materiale: kolizje i siedzenia z pierwszego wzoru
    static Wzor V(Wzor b, string id, string mat, long cena) => new Wzor { id = id, rodzaj = b.rodzaj, nazwa = b.nazwa, mat = mat, cena = cena, pudla = b.pudla, siad = b.siad, siedzenia = b.siedzenia };
    static Wzor W(string id, string rodzaj, string nazwa, string mat, long cena, float[] pudla, string siad = "", float[] siedzenia = null)
        => new Wzor { id = id, rodzaj = rodzaj, nazwa = nazwa, mat = mat, cena = cena, pudla = pudla ?? new float[0], siad = siad, siedzenia = siedzenia ?? new float[0] };

    static readonly Wzor sofa_monaco = W("SOFA_MONACO", "SOFA", "SOFA MONACO", "BOUCLE GRAFIT", 24900, new[] { 0f, .24f, -.08f, 2.7f, .48f, .80f, 0f, .46f, -.52f, 2.4f, .90f, .36f, -1.36f, .45f, -.10f, .50f, .86f, .90f, 1.36f, .45f, -.10f, .50f, .86f, .90f },
            "sofa", new[] { -.78f, .52f, .03f, 22f, 0f, .52f, -.12f, 0f, .78f, .52f, .03f, -22f }),
        sofa_dubai = W("SOFA_DUBAI", "SOFA", "SOFA DUBAI", "CZARNA SKÓRA", 32900, new[] { 0f, .43f, -.03f, 3.34f, .86f, 1.0f, 1.05f, .21f, .92f, 1.10f, .43f, .90f },
            "sofa", new[] { -1.03f, .46f, .10f, 0f, 0f, .46f, .10f, 0f, 1.03f, .46f, .10f, 0f }),
        fotel_orbit = W("FOTEL_ORBIT", "FOTEL", "FOTEL ORBIT", "WELUR CZERWONY", 7900, new[] { 0f, .45f, -.05f, .90f, .90f, .84f }, "fotel", new[] { 0f, .52f, .02f, 0f }),
        stol_atlas = W("STOL_ATLAS", "STOL", "STÓŁ ATLAS", "BIAŁY MARMUR, 6 KRZESEŁ", 28900, new[] { 0f, .38f, 0f, 2.3f, .76f, 1.0f },
            "krzesło", new[] { -.78f, .51f, .79f, 180f, 0f, .51f, .79f, 180f, .78f, .51f, .79f, 180f, -.78f, .51f, -.79f, 0f, 0f, .51f, -.79f, 0f, .78f, .51f, -.79f, 0f }),
        lozko_royal = W("LOZKO_ROYAL", "LOZKO", "ŁÓŻKO ROYAL", "BOUCLE GRAFIT", 26900, new[] { 0f, .27f, .02f, 2.02f, .54f, 2.16f, 0f, .73f, -1.09f, 3.0f, 1.46f, .16f, -1.27f, .24f, -.80f, .47f, .48f, .43f, 1.27f, .24f, -.80f, .47f, .48f, .43f },
            "łóżko", new[] { -.47f, .56f, .20f, 0f, .47f, .56f, .20f, 0f });

    // na wymiar (właściciel 23.12 04:52: „z możliwością na wymiar, różne modele”): ta sama rodzina w kilku długościach, każda z własną ceną
    static string Metry(float l) => l.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " M";
    static IEnumerable<Wzor> Kuchnie(string styl, string mat, long c18, long c24, long c30)
    {
        foreach (var (l, c) in new[] { (1.8f, c18), (2.4f, c24), (3.0f, c30) })
        {
            float t = l > 2.9f ? 1.2f : .6f;         // słupek z lodówką i piekarnikiem stoi po stronie +x
            yield return new Wzor { id = "KUCHNIA_" + styl + "_" + Mathf.RoundToInt(l * 10f), rodzaj = "KUCHNIA", nazwa = "KUCHNIA " + styl, mat = mat + " · " + Metry(l), cena = c, dlugosc = l,
                pudla = new[] { 0f, .45f, .31f, l + .04f, .90f, .64f, (l - t) * .5f, 1.11f, .30f, t, 2.22f, .60f, -t * .5f, 1.83f, .18f, l - t, .78f, .36f } };
        }
    }
    static IEnumerable<Wzor> Szafy(string styl, string mat, long c14, long c21, long c28)
    {
        foreach (var (l, c) in new[] { (1.4f, c14), (2.1f, c21), (2.8f, c28) })
            yield return new Wzor { id = "SZAFA_" + styl + "_" + Mathf.RoundToInt(l * 10f), rodzaj = "SZAFA", nazwa = "SZAFA " + styl, mat = mat + " · " + Metry(l), cena = c, dlugosc = l, pudla = new[] { 0f, 1.2f, .01f, l, 2.4f, .66f } };
    }
    static Wzor Wyspa(string styl, string mat, long cena) => W("WYSPA_" + styl, "WYSPA", "WYSPA " + styl, mat, cena, new[] { 0f, .45f, 0f, 1.5f, .90f, .82f });

    static readonly Wzor sofa_roma = W("SOFA_ROMA", "SOFA", "SOFA ROMA", "CZARNA SKÓRA", 16900, new[] { 0f, .43f, 0f, 2.18f, .86f, 1.0f }, "sofa", new[] { -.44f, .53f, .10f, 0f, .44f, .53f, .10f, 0f }),
        fotel_milano = W("FOTEL_MILANO", "FOTEL", "FOTEL MILANO", "CZARNA SKÓRA, PODNÓŻEK", 11900, new[] { 0f, .55f, -.08f, .80f, 1.10f, .92f, 0f, .22f, .80f, .54f, .44f, .46f }, "fotel", new[] { 0f, .47f, .06f, 0f }),
        lozko_nuvola = W("LOZKO_NUVOLA", "LOZKO", "ŁÓŻKO NUVOLA", "JASNE BOUCLE", 27900, new[] { 0f, .27f, .02f, 2.06f, .54f, 2.16f, 0f, .60f, -1.0f, 2.2f, 1.20f, .24f, -1.30f, .22f, -.82f, .46f, .44f, .46f, 1.30f, .22f, -.82f, .46f, .44f, .46f },
            "łóżko", new[] { -.45f, .57f, .20f, 0f, .45f, .57f, .20f, 0f }),
        pufy_bolla = W("PUFY_BOLLA", "PUFA", "PUFY BOLLA", "BOUCLE I WELUR, 2 SZT.", 3900, new[] { .22f, .21f, 0f, .64f, .42f, .64f, -.42f, .18f, .16f, .48f, .36f, .48f }, "pufa", new[] { .22f, .42f, 0f, 0f });
    static Wzor[] Dodatki() => new[]
    {
        sofa_roma, V(sofa_roma, "SOFA_ROMA_WELUR", "WELUR CZERWONY", 15900), V(sofa_roma, "SOFA_ROMA_BOUCLE", "JASNE BOUCLE", 15900),
        fotel_milano, V(fotel_milano, "FOTEL_MILANO_BIALY", "BIAŁA SKÓRA, PODNÓŻEK", 12900),
        lozko_nuvola, V(lozko_nuvola, "LOZKO_NUVOLA_GRANAT", "WELUR GRANAT", 28900),
        pufy_bolla, V(pufy_bolla, "PUFY_BOLLA_CZARNE", "GRAFIT I CZERWIEŃ, 2 SZT.", 3900),
        W("BIURKO_ALTO", "BIURKO", "BIURKO ALTO", "CZARNY MARMUR, Z FOTELEM", 18900, new[] { 0f, .38f, 0f, 1.9f, .76f, .82f }, "krzesło", new[] { 0f, .53f, .80f, 180f }),
        W("REGAL_LIBRA", "REGAL", "REGAŁ LIBRA", "CZARNY MAT, Z KSIĄŻKAMI", 9900, new[] { 0f, 1.12f, 0f, 1.9f, 2.25f, .36f }),
        W("ZYRANDOL_KASKADA", "ZYRANDOL", "ŻYRANDOL KASKADA", "KRYSZTAŁ I OPAL", 15900, null),
        W("LAMPA_PALLA", "LAMPA", "LAMPA PALLA", "OPALOWE KULE", 3900, new[] { 0f, .80f, 0f, .34f, 1.60f, .34f }),
        W("STOLIK_NOX", "STOLIK", "STOLIK NOX", "SZKŁO I MARMUR", 4900, new[] { 0f, .20f, 0f, 1.2f, .40f, .66f }),
        W("WANNA_OPAL", "WANNA", "WANNA OPAL", "BIAŁY AKRYL, Z BATERIĄ", 13900, new[] { 0f, .29f, 0f, 1.62f, .58f, .74f }),
        W("UMYWALKA_ONYX", "UMYWALKA", "UMYWALKA ONYX", "MARMUR, LUSTRO ZE ŚWIATŁEM", 7900, new[] { 0f, .58f, .25f, .92f, .50f, .50f }),
        W("DYWAN_LUNA", "DYWAN", "DYWAN LUNA", "OKRĄGŁY, POPIEL", 5900, null),
        W("DYWAN_ONDA", "DYWAN", "DYWAN ONDA", "WEŁNA BORDO", 6900, null),
        W("OBRAZY_ASTRA", "OBRAZY", "OBRAZY ASTRA", "TRZY W CHROMIE", 4900, null),
        W("SZAFKA_VISTA_BIALA", "SZAFKA", "SZAFKA VISTA", "BIAŁY LAKIER", 9900, new[] { 0f, .24f, 0f, 2.62f, .48f, .46f }),
        W("KOMODA_LINEA_CZARNA", "KOMODA", "KOMODA LINEA", "CZARNY LAKIER", 8900, new[] { 0f, .41f, 0f, 1.92f, .82f, .46f }),
    };

    public static readonly Wzor[] Wzory = Zbuduj();
    static Wzor[] Zbuduj()
    {
        var l = new List<Wzor>(Meble()); l.AddRange(Dodatki());
        l.AddRange(Kuchnie("NERO", "CZARNY MAT", 29900, 36900, 44900)); l.AddRange(Kuchnie("BIANCA", "BIAŁY POŁYSK", 31900, 38900, 46900));
        l.AddRange(Kuchnie("ROSSO", "CZERWONY LAKIER", 33900, 41900, 49900)); l.AddRange(Kuchnie("TITAN", "TYTAN I STAL", 35900, 43900, 52900));
        l.Add(Wyspa("NERO", "CZARNY MARMUR", 12900)); l.Add(Wyspa("BIANCA", "BIAŁY MARMUR", 13900)); l.Add(Wyspa("ROSSO", "CZERWONY LAKIER", 14900)); l.Add(Wyspa("TITAN", "TYTAN I MARMUR", 15900));
        l.AddRange(Szafy("NERO", "DYMIONE SZKŁO", 14900, 19900, 24900)); l.AddRange(Szafy("BIANCA", "BIAŁE LAMELE", 11900, 15900, 19900)); l.AddRange(Szafy("LUSTRO", "LUSTRZANE DRZWI", 10900, 14900, 18900));
        return l.ToArray();
    }
    static Wzor[] Meble() => new[]
    {
        sofa_monaco,
        V(sofa_monaco, "SOFA_MONACO_WELUR", "WELUR BORDO", 27900),
        sofa_dubai,
        V(sofa_dubai, "SOFA_DUBAI_BIALA", "BIAŁA SKÓRA", 34900),
        V(sofa_dubai, "SOFA_DUBAI_WELUR", "WELUR GRANAT", 30900),
        fotel_orbit,
        V(fotel_orbit, "FOTEL_ORBIT_SKORA", "CZARNA SKÓRA", 8900),
        V(fotel_orbit, "FOTEL_ORBIT_BOUCLE", "JASNE BOUCLE", 7900),
        V(fotel_orbit, "FOTEL_ORBIT_GRANAT", "WELUR GRANAT", 7900),
        W("STOLIK_LUNA", "STOLIK", "STOLIK LUNA", "MARMUR", 5900, new[] { .22f, .17f, 0f, .92f, .33f, .92f, -.48f, .23f, .24f, .58f, .46f, .58f }),
        W("SZAFKA_VISTA", "SZAFKA", "SZAFKA VISTA", "CZARNY LAKIER", 9900, new[] { 0f, .24f, 0f, 2.62f, .48f, .46f }),
        stol_atlas,
        V(stol_atlas, "STOL_ATLAS_CZARNY", "CZARNY MARMUR, 6 KRZESEŁ", 29900),
        lozko_royal,
        V(lozko_royal, "LOZKO_ROYAL_WELUR", "WELUR BORDO", 28900),
        V(lozko_royal, "LOZKO_ROYAL_SKORA", "BIAŁA SKÓRA", 29900),
        W("KOMODA_LINEA", "KOMODA", "KOMODA LINEA", "BIAŁY LAKIER", 8900, new[] { 0f, .41f, 0f, 1.92f, .82f, .46f }),
        W("ZYRANDOL_HALO", "ZYRANDOL", "ŻYRANDOL HALO", "CHROM I SZKŁO", 12900, null),
        W("LAMPA_ARCO", "LAMPA", "LAMPA ARCO", "CHROM I MARMUR", 4900, new[] { .75f, .30f, 0f, .36f, .60f, .26f }),
        W("DYWAN_WAVE", "DYWAN", "DYWAN WAVE", "WEŁNA", 6900, null),
        W("LUSTRO_ECLIPSE", "LUSTRO", "LUSTRO ECLIPSE", "ŚWIATŁO WOKÓŁ", 3900, null),
    };
    public static Wzor Znajdz(string id) { foreach (var w in Wzory) if (w.id == id) return w; return null; }

    const string KluczKupione = "braxhorn_meble_kupione", KluczDom = "braxhorn_meble_dom";
    static HashSet<string> kupione;
    static Dictionary<string, string> wDomu;
    /// <summary>Raised after a purchase or a swap; the player's flat rebuilds itself when it is loaded.</summary>
    public static event Action Zmiana;

    static void Wczytaj()
    {
        if (kupione != null) return;
        kupione = new HashSet<string>(); wDomu = new Dictionary<string, string>();
        foreach (var s in PlayerPrefs.GetString(KluczKupione, "").Split('\n')) if (Znajdz(s) != null) kupione.Add(s);
        foreach (var s in PlayerPrefs.GetString(KluczDom, "").Split('\n'))
        {
            var w = Znajdz(s); if (w != null && kupione.Contains(s)) wDomu[w.rodzaj] = s;
        }
    }
    static void Zapisz()
    {
        PlayerPrefs.SetString(KluczKupione, string.Join("\n", kupione));
        PlayerPrefs.SetString(KluczDom, string.Join("\n", wDomu.Values));
        PlayerPrefs.Save();
    }
    public static bool Ma(string id) { Wczytaj(); return kupione.Contains(id ?? ""); }
    /// <summary>The bought piece standing in the flat for this kind, or "" (the old one stands there).</summary>
    public static string WDomu(string rodzaj) { Wczytaj(); return wDomu.TryGetValue(rodzaj ?? "", out var id) ? id : ""; }

    // miejsca przestawione przez gracza: rodzaj, x, z, obrót (w układzie mieszkania)
    const string KluczMiejsca = "braxhorn_meble_miejsca";
    static Dictionary<string, Vector3> miejsca;
    static Dictionary<string, Vector3> Miejsca()
    {
        if (miejsca != null) return miejsca;
        miejsca = new Dictionary<string, Vector3>(); var c = System.Globalization.CultureInfo.InvariantCulture; var f = System.Globalization.NumberStyles.Float;
        foreach (var s in PlayerPrefs.GetString(KluczMiejsca, "").Split('\n'))
        {
            var p = s.Split('\t');
            if (p.Length == 4 && float.TryParse(p[1], f, c, out float x) && float.TryParse(p[2], f, c, out float z) && float.TryParse(p[3], f, c, out float o)) miejsca[p[0]] = new Vector3(x, z, o);
        }
        return miejsca;
    }
    public static bool Miejsce(string rodzaj, out Vector3 xzo) => Miejsca().TryGetValue(rodzaj ?? "", out xzo);
    public static void Przestaw(string rodzaj, float x, float z, float obrot)
    {
        Miejsca()[rodzaj] = new Vector3(x, z, obrot); var c = System.Globalization.CultureInfo.InvariantCulture; var l = new List<string>();
        foreach (var kv in Miejsca()) l.Add(kv.Key + "\t" + kv.Value.x.ToString("0.###", c) + "\t" + kv.Value.y.ToString("0.###", c) + "\t" + kv.Value.z.ToString("0.#", c));
        PlayerPrefs.SetString(KluczMiejsca, string.Join("\n", l)); PlayerPrefs.Save();
    }

    /// <summary>Pays and puts the piece in the flat; false when the money is short (BRAK ŚRODKÓW).</summary>
    public static bool Kup(Wzor w)
    {
        if (w == null) return false;
        if (!Ma(w.id) && !BraxPortfel.Zaplac(w.cena, "meble · " + Pelna(w))) return false;
        Wstaw(w); return true;
    }
    public static void Wstaw(Wzor w)
    {
        Wczytaj(); kupione.Add(w.id); wDomu[w.rodzaj] = w.id; Zapisz();
        Debug.Log("BRAXHORN_MEBLE w domu: " + w.id + " (" + w.rodzaj + "), kupionych " + kupione.Count);
        Zmiana?.Invoke();
    }
}
