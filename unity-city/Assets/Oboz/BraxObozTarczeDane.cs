// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py z eksportu Areny v271 (BRAX, NYXA). Nie edytować ręcznie.
// Trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije dwa ciosy z Areny.
// Ramki: (prawo, góra, przód) postaci, metry Areny (×K w świecie). Brax: korzeń Braxa. Ręce Nyxy: korzeń Nyxy,
// która stoi w punkcie (z, 0, d) ramki Braxa i patrzy w kierunku PrzodNyxy (ramka Braxa).
// Kontakt = przód pięści / goleni w klatce trafienia. przysiad = o ile Nyxa obniża biodra (stopy w miejscu).
using UnityEngine;

public static class BraxObozTarczeDane
{
    public sealed class Reka { public string rola; public Vector3 nadgarstek, lokiec, U, N; }
    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad, czasKonca; public float[] ugiecie; public bool wgnLewa; public Vector4 wgn; public Vector3 kontakt; public Reka lewa, prawa; }
    public const float PrzodTarczy = 0.145f, SrodekPoduszki = 0.110f, Chwyt = 0.075f, ZNyxy = 0.120f, DGardy = 1.450f;
    // BLOKADA CIAŁA (zasada globalna 1.12): przód tarczy jest styczny do pięści / stopy w klatce trafienia; potem
    // tarcza z ręką ustępuje o ugiecie[klatka − klatka trafienia] (metry Areny, z siatki Braxa), najwyżej MaksUgiecia;
    // głębiej cios się kończy: po klatkaKonca poza Braxa nie idzie dalej (czasKonca = sekunda klipu).
    public const float MaksUgiecia = 0.120f;
    // Wgniecenie poduszki pod ciosem: wgn = (x, y środka w układzie uchwytu tarczy, promień płaskiego dna, głębokość) w metrach
    // Areny; wgnLewa = tarcza w lewej ręce Nyxy. Głębokość policzona z siatki Braxa — brzeg dołka nie wchodzi w kończynę.
    public const float WgnSigma = 0.040f, WgnNarastanie = 0.035f, WgnPowrot = 0.220f;
    public static readonly Vector3 PrzodNyxy = new Vector3(0.5000f, 0.0000f, -0.8660f);
    public static readonly Reka GardaLewa = new Reka { rola = "garda", nadgarstek = new Vector3(0.0794f, 1.2415f, 0.5490f), lokiec = new Vector3(-0.0785f, 1.1169f, 0.4058f), U = new Vector3(0.6397f, 0.5045f, 0.5799f), N = new Vector3(-0.4486f, -0.3675f, 0.8147f) };
    public static readonly Reka GardaPrawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.1890f, 1.2485f, 0.2794f), lokiec = new Vector3(0.3207f, 1.0974f, 0.1437f), U = new Vector3(-0.5439f, 0.6243f, 0.5607f), N = new Vector3(0.6293f, -0.1386f, 0.7647f) };
    public static readonly Cios[] Ciosy =
    {
        new Cios { id = "RG_lewy", napis = "LEWY PROSTY", typ = 0, akcja = "LIGHT_PUNCH", kosc = "LeftHand", klatka = 27, klatkaKonca = 33, d = 1.383f, z = -0.060f, przysiad = 0.000f, kontakt = new Vector3(0.1744f, 1.2398f, 0.8426f),
            czasKonca = 0.5457f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0070f, 0.0153f, 0.0000f, 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0115f, -0.1293f, 0.1000f, 0.0148f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1054f, 1.2855f, 0.4481f), lokiec = new Vector3(-0.0509f, 1.0995f, 0.4044f), U = new Vector3(0.6331f, 0.7536f, 0.1771f), N = new Vector3(-0.1138f, -0.1357f, 0.9842f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.2559f, 1.3018f, 0.2355f), lokiec = new Vector3(0.3026f, 1.0819f, 0.1457f), U = new Vector3(-0.1928f, 0.9084f, 0.3709f), N = new Vector3(0.4302f, -0.2615f, 0.8641f) } },
        new Cios { id = "RG_prawy", napis = "PRAWY PROSTY", typ = 0, akcja = "DOUBLE_PUNCH", kosc = "RightHand", klatka = 13, klatkaKonca = 30, d = 1.460f, z = -0.060f, przysiad = 0.000f, kontakt = new Vector3(0.1009f, 1.2915f, 0.9204f),
            czasKonca = 0.4909f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0606f, -0.0895f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1482f, 1.3218f, 0.4031f), lokiec = new Vector3(0.0252f, 1.1077f, 0.4045f), U = new Vector3(0.4982f, 0.8671f, -0.0058f), N = new Vector3(0.0029f, 0.0050f, 1.0000f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.3635f, 1.3082f, 0.2560f), lokiec = new Vector3(0.2896f, 1.0996f, 0.1579f), U = new Vector3(0.3054f, 0.8617f, 0.4053f), N = new Vector3(0.2283f, -0.4794f, 0.8474f) } },
        new Cios { id = "RD_hak", napis = "HAK NA KORPUS", typ = 1, akcja = "COMBO", kosc = "LeftHand", klatka = 33, klatkaKonca = 33, d = 1.145f, z = 0.380f, przysiad = 0.070f, kontakt = new Vector3(0.1526f, 0.7532f, 0.8455f),
            czasKonca = 0.5487f, ugiecie = new float[] { 0.0000f },
            wgnLewa = false, wgn = new Vector4(-0.0031f, -0.0672f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(0.0767f, 1.1890f, 0.4890f), lokiec = new Vector3(-0.0711f, 1.0152f, 0.3945f), U = new Vector3(0.5983f, 0.7040f, 0.3827f), N = new Vector3(-0.2462f, -0.2930f, 0.9239f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2162f, 0.8114f, 0.1884f), lokiec = new Vector3(0.2201f, 0.8589f, -0.0489f), U = new Vector3(-0.0161f, -0.1965f, 0.9804f), N = new Vector3(0.8976f, -0.4348f, -0.0724f) } },
        new Cios { id = "NG", napis = "KOPNIĘCIE GÓRA", typ = 2, akcja = "HEAVY_KICK", kosc = "RightFoot", klatka = 39, klatkaKonca = 39, d = 1.484f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.0863f, 1.3730f, 0.9444f),
            czasKonca = 0.6500f, ugiecie = new float[] { 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0790f, -0.1582f, 0.0400f, 0.0300f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2781f, 1.5179f, 0.3684f), lokiec = new Vector3(0.1650f, 1.3116f, 0.2934f), U = new Vector3(0.4580f, 0.8355f, 0.3036f), N = new Vector3(0.4229f, -0.5052f, 0.7523f) },
            prawa = new Reka { rola = "para", nadgarstek = new Vector3(0.4611f, 1.3904f, 0.2187f), lokiec = new Vector3(0.3811f, 1.1853f, 0.1179f), U = new Vector3(0.3306f, 0.8470f, 0.4163f), N = new Vector3(0.6797f, -0.5197f, 0.5176f) } },
        new Cios { id = "ND", napis = "KOPNIĘCIE DÓŁ", typ = 3, akcja = "LIGHT_KICK", kosc = "RightFoot", klatka = 36, klatkaKonca = 60, d = 1.590f, z = -0.200f, przysiad = 0.160f, kontakt = new Vector3(-0.0721f, 0.5793f, 1.1103f),
            czasKonca = 1.0000f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0850f, -0.0809f, 0.0400f, 0.0300f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1842f, 0.6491f, 0.3349f), lokiec = new Vector3(0.0113f, 0.7922f, 0.2320f), U = new Vector3(0.7002f, -0.5797f, 0.4168f), N = new Vector3(-0.4360f, 0.1152f, 0.8925f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.2559f, 1.1418f, 0.2355f), lokiec = new Vector3(0.3026f, 0.9219f, 0.1457f), U = new Vector3(-0.1928f, 0.9084f, 0.3709f), N = new Vector3(0.4302f, -0.2615f, 0.8641f) } },
    };
}
