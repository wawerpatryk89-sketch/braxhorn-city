// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py z eksportu Areny v271 (BRAX, NYXA). Nie edytować ręcznie.
// Trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije dwa ciosy z Areny.
// Ramki: (prawo, góra, przód) postaci, metry Areny (×K w świecie). Brax: korzeń Braxa. Ręce Nyxy: korzeń Nyxy,
// która stoi w punkcie (z, 0, d) ramki Braxa przodem do niego. Kontakt = przód pięści / goleni w klatce trafienia.
// przysiad = o ile Nyxa obniża biodra (stopy w miejscu, IK nóg), żeby sięgnąć tarczą nisko.
using UnityEngine;

public static class BraxObozTarczeDane
{
    public sealed class Reka { public string rola; public Vector3 nadgarstek, lokiec, U, N; }
    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad; public Vector3 kontakt; public Reka lewa, prawa; }
    public const float PrzodTarczy = 0.145f, SrodekPoduszki = 0.110f, Chwyt = 0.075f, ZNyxy = 0.120f, DGardy = 1.220f;
    public static readonly Reka GardaLewa = new Reka { rola = "garda", nadgarstek = new Vector3(-0.1061f, 1.1945f, 0.2150f), lokiec = new Vector3(-0.0666f, 0.9507f, 0.2168f), U = new Vector3(-0.1598f, 0.9871f, -0.0071f), N = new Vector3(-0.0011f, 0.0070f, 1.0000f) };
    public static readonly Reka GardaPrawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1195f, 1.2601f, 0.2357f), lokiec = new Vector3(0.2157f, 1.0548f, 0.1510f), U = new Vector3(-0.3974f, 0.8483f, 0.3498f), N = new Vector3(0.1479f, -0.3171f, 0.9368f) };
    public static readonly Cios[] Ciosy =
    {
        new Cios { id = "RG_lewy", napis = "LEWY PROSTY", typ = 0, akcja = "LIGHT_PUNCH", kosc = "LeftHand", klatka = 27, klatkaKonca = 33, d = 1.240f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.2017f, 1.2457f, 0.8256f),
            lewa = new Reka { rola = "obok", nadgarstek = new Vector3(-0.1631f, 1.2349f, 0.2550f), lokiec = new Vector3(-0.1418f, 0.9889f, 0.2552f), U = new Vector3(-0.0860f, 0.9963f, -0.0007f), N = new Vector3(-0.0001f, 0.0007f, 1.0000f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(-0.0151f, 1.2553f, 0.2491f), lokiec = new Vector3(0.1211f, 1.0832f, 0.1469f), U = new Vector3(-0.5628f, 0.7108f, 0.4220f), N = new Vector3(0.2461f, -0.3433f, 0.9064f) } },
        new Cios { id = "RG_prawy", napis = "PRAWY PROSTY", typ = 0, akcja = "DOUBLE_PUNCH", kosc = "RightHand", klatka = 13, klatkaKonca = 30, d = 1.260f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.1121f, 1.2957f, 0.8803f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.0079f, 1.2163f, 0.2465f), lokiec = new Vector3(0.0076f, 0.9731f, 0.2888f), U = new Vector3(0.0009f, 0.9852f, -0.1713f), N = new Vector3(-0.0000f, 0.1713f, 0.9852f) },
            prawa = new Reka { rola = "obok", nadgarstek = new Vector3(0.1600f, 1.2825f, 0.2757f), lokiec = new Vector3(0.1672f, 1.0723f, 0.1559f), U = new Vector3(-0.0299f, 0.8685f, 0.4948f), N = new Vector3(0.0051f, -0.4949f, 0.8689f) } },
        new Cios { id = "RD_hak", napis = "HAK NA KORPUS", typ = 1, akcja = "COMBO", kosc = "LeftHand", klatka = 33, klatkaKonca = 52, d = 1.080f, z = 0.120f, przysiad = 0.070f, kontakt = new Vector3(0.1087f, 0.7293f, 0.8235f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(-0.1000f, 1.1350f, 0.2150f), lokiec = new Vector3(-0.0980f, 0.8881f, 0.2139f), U = new Vector3(-0.0080f, 1.0000f, 0.0043f), N = new Vector3(0.0000f, -0.0043f, 1.0000f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(-0.0804f, 0.8395f, 0.1394f), lokiec = new Vector3(-0.0075f, 1.0483f, 0.0411f), U = new Vector3(-0.3013f, -0.8626f, 0.4063f), N = new Vector3(0.8711f, -0.0757f, 0.4853f) } },
        new Cios { id = "NG", napis = "KOPNIĘCIE GÓRA", typ = 2, akcja = "HEAVY_KICK", kosc = "RightFoot", klatka = 42, klatkaKonca = 70, d = 1.260f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.0442f, 1.3964f, 0.9059f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1728f, 1.4309f, 0.2461f), lokiec = new Vector3(0.2065f, 1.1883f, 0.2774f), U = new Vector3(-0.1364f, 0.9825f, -0.1268f), N = new Vector3(-0.6983f, -0.0046f, 0.7158f) },
            prawa = new Reka { rola = "para", nadgarstek = new Vector3(0.3031f, 1.4086f, 0.3446f), lokiec = new Vector3(0.2835f, 1.2495f, 0.1632f), U = new Vector3(0.0808f, 0.6571f, 0.7495f), N = new Vector3(-0.6949f, -0.5019f, 0.5149f) } },
        new Cios { id = "ND", napis = "KOPNIĘCIE DÓŁ", typ = 3, akcja = "LIGHT_KICK", kosc = "RightFoot", klatka = 36, klatkaKonca = 60, d = 1.260f, z = 0.120f, przysiad = 0.100f, kontakt = new Vector3(0.0357f, 0.6314f, 1.0057f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(-0.1000f, 1.1050f, 0.2150f), lokiec = new Vector3(-0.0980f, 0.8581f, 0.2139f), U = new Vector3(-0.0080f, 1.0000f, 0.0043f), N = new Vector3(0.0000f, -0.0043f, 1.0000f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1894f, 0.7164f, 0.1545f), lokiec = new Vector3(0.1897f, 0.9584f, 0.1521f), U = new Vector3(-0.0010f, -0.9999f, 0.0100f), N = new Vector3(-0.7254f, 0.0076f, 0.6883f) } },
    };
}
