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
        new Cios { id = "RG_lewy", napis = "LEWY PROSTY", typ = 0, akcja = "LIGHT_PUNCH", kosc = "LeftHand", klatka = 26, klatkaKonca = 33, d = 1.328f, z = 0.250f, przysiad = 0.000f, kontakt = new Vector3(0.1704f, 1.2407f, 0.8479f),
            czasKonca = 0.5457f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f },
            wgnLewa = false, wgn = new Vector4(0.0639f, -0.0730f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(0.0377f, 1.2941f, 0.4166f), lokiec = new Vector3(0.0370f, 1.0513f, 0.3714f), U = new Vector3(0.0026f, 0.9831f, 0.1831f), N = new Vector3(-0.0000f, -0.1831f, 0.9831f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2505f, 1.3072f, 0.2559f), lokiec = new Vector3(0.2991f, 1.0939f, 0.1522f), U = new Vector3(-0.2010f, 0.8810f, 0.4283f), N = new Vector3(0.3697f, -0.3366f, 0.8660f) } },
        new Cios { id = "RG_prawy", napis = "PRAWY PROSTY", typ = 1, akcja = "DOUBLE_PUNCH", kosc = "RightHand", klatka = 13, klatkaKonca = 30, d = 1.403f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.1047f, 1.2939f, 0.9227f),
            czasKonca = 0.4909f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0677f, -0.1041f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2652f, 1.3268f, 0.2631f), lokiec = new Vector3(0.1879f, 1.0923f, 0.2661f), U = new Vector3(0.3129f, 0.9497f, -0.0123f), N = new Vector3(0.0038f, 0.0117f, 0.9999f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.4321f, 1.2900f, 0.1695f), lokiec = new Vector3(0.3228f, 1.0770f, 0.1333f), U = new Vector3(0.4512f, 0.8798f, 0.1494f), N = new Vector3(0.5264f, -0.3976f, 0.7515f) } },
        new Cios { id = "RD_hak", napis = "LEWY HAK", typ = 2, akcja = "HOOK", kosc = "LeftHand", klatka = 61, klatkaKonca = 61, d = 1.239f, z = 0.500f, przysiad = 0.070f, kontakt = new Vector3(0.2446f, 0.8546f, 0.8189f),
            czasKonca = 1.0097f, ugiecie = new float[] { 0.0000f },
            wgnLewa = false, wgn = new Vector4(0.0097f, -0.0865f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(0.0767f, 1.1890f, 0.4890f), lokiec = new Vector3(-0.0711f, 1.0152f, 0.3945f), U = new Vector3(0.5983f, 0.7040f, 0.3827f), N = new Vector3(-0.2462f, -0.2930f, 0.9239f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.3145f, 0.9391f, 0.2745f), lokiec = new Vector3(0.2675f, 0.8903f, 0.0421f), U = new Vector3(0.1941f, 0.2018f, 0.9600f), N = new Vector3(0.8455f, -0.5307f, -0.0594f) } },
        new Cios { id = "RD_podbrodkowy", napis = "LEWY PODBRÓDKOWY", typ = 3, akcja = "UPPERCUT", kosc = "LeftHand", klatka = 41, klatkaKonca = 41, d = 0.819f, z = 0.120f, przysiad = 0.070f, kontakt = new Vector3(0.0639f, 0.7664f, 0.3347f),
            czasKonca = 0.6833f, ugiecie = new float[] { 0.0000f },
            wgnLewa = false, wgn = new Vector4(0.0441f, 0.0554f, 0.0400f, 0.0250f),
            lewa = new Reka { rola = "garda", nadgarstek = new Vector3(-0.0261f, 1.2383f, 0.4965f), lokiec = new Vector3(-0.0369f, 1.0122f, 0.3979f), U = new Vector3(0.0435f, 0.9157f, 0.3995f), N = new Vector3(-0.3805f, -0.3546f, 0.8541f) },
            prawa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2096f, 0.8891f, 0.3059f), lokiec = new Vector3(0.2985f, 0.9289f, 0.0843f), U = new Vector3(-0.3673f, -0.1645f, 0.9154f), N = new Vector3(0.8718f, -0.4039f, 0.2772f) } },
        new Cios { id = "NG", napis = "PRAWY HIGH KICK", typ = 4, akcja = "HEAVY_KICK", kosc = "RightFoot", klatka = 39, klatkaKonca = 42, d = 1.539f, z = 0.120f, przysiad = 0.000f, kontakt = new Vector3(0.0877f, 1.3695f, 0.9387f),
            czasKonca = 0.7000f, ugiecie = new float[] { 0.0000f, 0.0208f, 0.0427f, 0.0531f },
            wgnLewa = true, wgn = new Vector4(-0.0850f, -0.1178f, 0.0550f, 0.0300f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.2339f, 1.4792f, 0.4330f), lokiec = new Vector3(0.1547f, 1.2659f, 0.3370f), U = new Vector3(0.3206f, 0.8637f, 0.3888f), N = new Vector3(0.3732f, -0.4924f, 0.7863f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.3601f, 1.2856f, 0.1695f), lokiec = new Vector3(0.2917f, 1.0558f, 0.1363f), U = new Vector3(0.2828f, 0.9493f, 0.1371f), N = new Vector3(0.5920f, -0.2852f, 0.7538f) } },
        new Cios { id = "ND", napis = "PRAWY LOW KICK", typ = 5, akcja = "LIGHT_KICK", kosc = "RightFoot", klatka = 36, klatkaKonca = 42, d = 1.590f, z = -0.200f, przysiad = 0.160f, kontakt = new Vector3(-0.0721f, 0.5793f, 1.1103f),
            czasKonca = 0.7000f, ugiecie = new float[] { 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f, 0.0000f },
            wgnLewa = true, wgn = new Vector4(-0.0850f, -0.0809f, 0.0400f, 0.0300f),
            lewa = new Reka { rola = "cel", nadgarstek = new Vector3(0.1842f, 0.6491f, 0.3349f), lokiec = new Vector3(0.0113f, 0.7922f, 0.2320f), U = new Vector3(0.7002f, -0.5797f, 0.4168f), N = new Vector3(-0.4360f, 0.1152f, 0.8925f) },
            prawa = new Reka { rola = "garda", nadgarstek = new Vector3(0.2559f, 1.1418f, 0.2355f), lokiec = new Vector3(0.3026f, 0.9219f, 0.1457f), U = new Vector3(-0.1928f, 0.9084f, 0.3709f), N = new Vector3(0.4302f, -0.2615f, 0.8641f) } },
    };
}
