// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py z eksportu Areny v271 (BRAX, NYXA). Nie edytować ręcznie.
// Trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije dwa ciosy z Areny.
// Ramki: (prawo, góra, przód) postaci, metry Areny (×K w świecie). Brax: korzeń Braxa. Ręce Nyxy: korzeń Nyxy,
// która stoi w punkcie (z, 0, d) ramki Braxa i patrzy w kierunku PrzodNyxy (ramka Braxa).
// Kontakt = przód pięści / goleni w klatce trafienia. przysiad = o ile Nyxa obniża biodra (stopy w miejscu).
using UnityEngine;

public static class BraxObozTarczeDane
{
    public sealed class Reka { public string rola; public Vector3 nadgarstek, lokiec, U, N; }
    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad; public Vector3 kontakt; public Reka lewa, prawa; }
    public const float PrzodTarczy = 0.145f, SrodekPoduszki = 0.110f, Chwyt = 0.075f, ZNyxy = 0.120f, DGardy = 1.450f;
    public static readonly Vector3 PrzodNyxy = new Vector3(0.5000f, 0.0000f, -0.8660f);
    public static readonly Reka GardaLewa = new Reka { rola = "garda", nadgarstek = new Vector3(0.0794f, 1.2415f, 0.5490f), lokiec = new Vector3(-0.0785f, 1.1169f, 0.4058f), U = new Vector3(0.6397f, 0.5045f, 0.5799f), N = new Vector3(-0.4486f, -0.3675f, 0.8147f) };
    public static readonly Reka GardaPrawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.2485f, 0.2794f), lokiec = new Vector3(0.3207f, 1.0974f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) };
    public static readonly Cios[] Ciosy =
    {
        new Cios { id = "RG_lewy", napis = "LEWY PROSTY", typ = 0, akcja = "LIGHT_PUNCH", kosc = "LeftHand", klatka = 27, klatkaKonca = 33, d = 1.366f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.2017f, 1.2457f, 0.8256f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2418f, 1.3193f, 0.3635f), lokiec = new Vector3(0.1176f, 1.1059f, 0.3625f), U = new Vector3(0.5029f, 0.8644f, 0.0038f), N = new Vector3(-0.0019f, -0.0033f, 1.0000f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.2485f, 0.2794f), lokiec = new Vector3(0.3207f, 1.0974f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) } },
        new Cios { id = "RG_prawy", napis = "PRAWY PROSTY", typ = 0, akcja = "DOUBLE_PUNCH", kosc = "RightHand", klatka = 13, klatkaKonca = 30, d = 1.420f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.1121f, 1.2957f, 0.8803f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2943f, 1.3260f, 0.3187f), lokiec = new Vector3(0.1681f, 1.1138f, 0.3165f), U = new Vector3(0.5113f, 0.8593f, 0.0092f), N = new Vector3(-0.0047f, -0.0079f, 1.0000f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.2485f, 0.2794f), lokiec = new Vector3(0.3207f, 1.0974f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) } },
        new Cios { id = "RD_hak", napis = "HAK NA KORPUS", typ = 1, akcja = "COMBO", kosc = "LeftHand", klatka = 33, klatkaKonca = 52, d = 1.243f, z = 0.120f, przysiad = 0.070f, kontakt = new Vector3(0.1087f, 0.7293f, 0.8235f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.0821f, 0.6834f, 0.3439f), lokiec = new Vector3(-0.0239f, 0.8835f, 0.2455f), U = new Vector3(0.4292f, -0.8105f, 0.3986f), N = new Vector3(0.8787f, 0.4768f, 0.0232f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.1785f, 0.2794f), lokiec = new Vector3(0.3207f, 1.0274f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) } },
        new Cios { id = "NG", napis = "KOPNIĘCIE GÓRA", typ = 2, akcja = "HEAVY_KICK", kosc = "RightFoot", klatka = 42, klatkaKonca = 70, d = 1.506f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.0442f, 1.3964f, 0.9059f),
            lewa = new Reka { rola = "para", nadgarstek = new Vector3(0.2790f, 1.3761f, 0.3193f), lokiec = new Vector3(0.2058f, 1.1461f, 0.2674f), U = new Vector3(0.2962f, 0.9318f, 0.2100f), N = new Vector3(-0.4605f, -0.0533f, 0.8861f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.3937f, 1.3395f, 0.2978f), lokiec = new Vector3(0.2844f, 1.1634f, 0.1728f), U = new Vector3(0.4517f, 0.7275f, 0.5164f), N = new Vector3(-0.2190f, -0.4707f, 0.8547f) } },
        new Cios { id = "ND", napis = "KOPNIĘCIE DÓŁ", typ = 3, akcja = "LIGHT_KICK", kosc = "RightFoot", klatka = 36, klatkaKonca = 60, d = 1.486f, z = 0.120f, przysiad = 0.100f, kontakt = new Vector3(0.0357f, 0.6314f, 1.0057f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2487f, 0.7232f, 0.2146f), lokiec = new Vector3(0.0385f, 0.8515f, 0.1963f), U = new Vector3(0.8513f, -0.5193f, 0.0742f), N = new Vector3(-0.0045f, 0.1343f, 0.9909f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.1485f, 0.2794f), lokiec = new Vector3(0.3207f, 0.9974f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) } },
    };
}
