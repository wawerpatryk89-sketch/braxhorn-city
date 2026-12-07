using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ARENA 2 I DWIE SALE BOKSERSKIE z Osiedla w Mieście Mistrzów (właściciel 7.12.2026: "Na środku tam daje arenę tą drugą",
// "trochę bardziej premium"; 18:03 "Salka bokserska może być ... Tam są 2 salki bokserskie na osiedlu, nie? To może 2
// weźmiemy, co? Jedną gdzieś w drugim końcu miasta ... Bo to będzie może dużo ludzi, wiesz, na salki będzie chodzić").
//
// Z Osiedla przychodzi WNĘTRZE, zbudowane kodem generatora Osiedla bez zmian (BraxClaudeOsiedle.ArenaInterior: oktagon na
// podeście, trybuny z 4 stron, fotele VIP, stoły komentatorów i sędziów, kratownica, telebim; SalaBokserska: ring 6 x 6 m
// z linami, 6 worków, gruszka, lustro, szatnia z prysznicami i WC). BRYŁY tych hal na Osiedlu pochodzą ze starego modelu
// Osiedla, którego w tym rejonie nie ma - tu każda hala dostaje nową bryłę z kodu (HalaSkorupa): ściany 40 cm z kolizją,
// dach z attyką, cokół z czarnego granitu, pas na elewacji, żyletki na froncie, portal z rozsuniętymi szklanymi drzwiami,
// daszek na słupach, litery 3D. Arena 2 "trochę bardziej premium": wyższa, czarne polerowane płyty, mosiądz zamiast
// czerwieni, większy daszek, czerwony chodnik od drzwi, aleja z iglakami w donicach od ulicy Z330.
// Hala ma 39.6 x 29.6 m w środku (to "duże" sale: ring / oktagon i miejsce dla ludzi dookoła).
//
// Gdzie (jednostki planu; layout.HALE_SITES wycina place z podłoża miasta):
//   - ARENA 2: działka A2 planu, środek x 215, front na z 455, drzwi na południe, aleja do chodnika Z330 (między działką
//     T19 a stacją paliw);
//   - SALA BOKSERSKA 1: przy ulicy X1130 (wschód, koło hoteli, 45 m od przystanku tramwaju TR07), z 765, drzwi na wschód, plac do chodnika;
//   - SALA BOKSERSKA 2: w drugim końcu miasta, przy ulicy Z70 (nad promenadą), x 235, drzwi na północ, plac do chodnika.
// Kwartał wskazany przez właściciela 7.12 18:56 (x 87..383, z 667..918: T17, T18, H1, H2) zostaje wolny.
// Nie uruchomiono w Unity, gdy to pisano.
public static partial class BraxClaudeOsiedle
{
    // lica wewnętrzne hal - z kodu wnętrz Osiedla (ArenaInterior, SalaBokserska)
    public const float HalaZ0 = 49.18f, HalaZ1 = 78.82f, BoksX0 = 66.18f, BoksX1 = 105.82f, ArenaX0 = -105.82f, ArenaX1 = -66.18f;
    public const float BoksDrzwiA = 84f, BoksDrzwiB = 88f, ArenaDrzwiA = -88.05f, ArenaDrzwiB = -83.95f, HalaDrzwiH = 3.1f;
    // nowa bryła i plac (metry)
    public const float HalaSciana = .4f, HalaBok = 4f, HalaTyl = 3f, HalaPlacY = .05f, HalaDach = 7.3f, HalaStropNad = 6.95f;
    public const float HalaWysBoks = 8.4f, HalaWysArena = 9.6f;
    public static int HaleDetale;

    public static float HalaSrodekX(bool arena) => arena ? (ArenaX0 + ArenaX1) * .5f : (BoksX0 + BoksX1) * .5f;
    /// <summary>szerokość i głębokość placu hali w metrach (plac przed frontem: front)</summary>
    public static Vector2 HalaPlac(float front) => new Vector2(BoksX1 - BoksX0 + 2f * HalaSciana + 2f * HalaBok, HalaTyl + HalaZ1 - HalaZ0 + 2f * HalaSciana + front);

    /// <summary>Hala z Osiedla w mieście: plac, nowa bryła, wnętrze Osiedla. front: głębokość placu przed drzwiami (m);
    /// alejaDl / alejaPol: aleja od placu do ulicy (0 = bez). Część budowana we współrzędnych Osiedla, potem obrócona i
    /// przesunięta; plac (y HalaPlacY) trafia na poziom chodnika miasta.</summary>
    public static Transform HalaDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot, bool arena, float front, float alejaDl, float alejaPol, string napis)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>
        {
            HaleDetale = 0;
            float X0 = arena ? ArenaX0 : BoksX0, X1 = arena ? ArenaX1 : BoksX1, g = HalaSciana, cx = HalaSrodekX(arena);
            float px0 = X0 - g - HalaBok, px1 = X1 + g + HalaBok, pz0 = HalaZ0 - g - HalaTyl, pz1 = HalaZ1 + g + front;
            string co = arena ? "Arena 2" : "Sala bokserska";
            // plac: płyty wokół bryły (pod halą leży posadzka wnętrza), obrzeże, kolizja
            group = co + " / plac";
            var plyty = Pbr("plac hali płyty betonowe", "concrete_pavement_02", 2.4f, new Color(.78f, .78f, .77f));
            Top(plyty, px0, px1, HalaZ1 + g, pz1, HalaPlacY); Top(plyty, px0, px1, pz0, HalaZ0 - g, HalaPlacY);
            Top(plyty, px0, X0 - g, HalaZ0 - g, HalaZ1 + g, HalaPlacY); Top(plyty, X1 + g, px1, HalaZ0 - g, HalaZ1 + g, HalaPlacY);
            var pod = new GameObject("podłoże placu hali"); pod.transform.SetParent(colliders, false);
            pod.transform.position = new Vector3((px0 + px1) * .5f, HalaPlacY - .2f, (pz0 + pz1) * .5f);
            pod.AddComponent<BoxCollider>().size = new Vector3(px1 - px0, .4f, pz1 - pz0);
            const float e = .12f, e0 = -.35f;
            BoxMinMax(KerbStone, px0, px0 + e, e0, HalaPlacY, pz0, pz1, false); BoxMinMax(KerbStone, px1 - e, px1, e0, HalaPlacY, pz0, pz1, false);
            BoxMinMax(KerbStone, px0 + e, px1 - e, e0, HalaPlacY, pz0, pz0 + e, false);
            if (alejaDl > 0f)
            {
                // aleja od placu do chodnika ulicy: płyty, obrzeża, kolizja; front placu po bokach alei zamknięty obrzeżem
                float ax0 = cx - alejaPol, ax1 = cx + alejaPol, az1 = pz1 + alejaDl;
                Top(plyty, ax0, ax1, pz1, az1, HalaPlacY);
                var al = new GameObject("podłoże alei hali"); al.transform.SetParent(colliders, false);
                al.transform.position = new Vector3(cx, HalaPlacY - .2f, (pz1 + az1) * .5f);
                al.AddComponent<BoxCollider>().size = new Vector3(ax1 - ax0, .4f, az1 - pz1);
                BoxMinMax(KerbStone, ax0, ax0 + e, e0, HalaPlacY, pz1, az1, false); BoxMinMax(KerbStone, ax1 - e, ax1, e0, HalaPlacY, pz1, az1, false);
                BoxMinMax(KerbStone, px0 + e, ax0, e0, HalaPlacY, pz1 - e, pz1, false); BoxMinMax(KerbStone, ax1, px1 - e, e0, HalaPlacY, pz1 - e, pz1, false);
                // iglaki w donicach po obu stronach alei co 12 m (przejście środkiem alei wolne: 2 x alejaPol - 2 x 1.5 m)
                int donice = 0;
                for (float z = pz1 + 8f; z < az1 - 6f; z += 12f)
                    foreach (float sx in new[] { -1f, 1f }) { HalaDonica(new Vector3(cx + sx * (alejaPol - .9f), HalaPlacY, z), 2.6f, donice * 47f); donice++; }
                HaleDetale += donice;
            }
            Guard(co + ": nowa bryła (ściany, dach, portal, daszek, litery)", () => HalaSkorupa(arena, napis, front));
            // wnętrze z Osiedla: jego kod wycina stare wnętrze ze starego modelu - tu modelu nie ma (pusty obiekt, bez kolizji)
            var pusty = new GameObject("(brak starego modelu Osiedla)").transform;
            try
            {
                if (arena) Guard("hala walk — oktagon premium (wnętrze z Osiedla)", () => ArenaInterior(pusty, null));
                else
                {
                    // worki premium: ich siatkę i materiały robi kod siłowni Osiedla (GymAWorki), wieszając przy tym cztery worki
                    // siłowni - siłowni tu nie ma, więc te cztery są zdejmowane, zostaje sama siatka dla sali
                    Guard("worki premium (siatka z siłowni Osiedla)", () =>
                    {
                        const string silownia = "Osiedle A / siłownia BRAXHORN — worki";
                        GymAWorki(null, 0f, 0f);
                        if (groups.TryGetValue(silownia, out var t) && t) UnityEngine.Object.DestroyImmediate(t.gameObject);
                        groups.Remove(silownia);
                        rep.notes.RemoveAll(n => n.StartsWith("siłownia A: 4 worki premium"));
                    });
                    Guard("sala bokserska — klub (wnętrze z Osiedla: ring z linami, worki, szatnia z WC)", () => SalaBokserska(pusty, null));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(pusty.gameObject); }
        });
    }

    static void HalaDonica(Vector3 at, float wys, float yaw)
    {
        BoxMinMax(Concrete, at.x - .55f, at.x + .55f, at.y, at.y + .6f, at.z - .55f, at.z + .55f, true);
        Top(Plain("ziemia w donicy", new Color(.13f, .10f, .08f), .05f), at.x - .47f, at.x + .47f, at.z - .47f, at.z + .47f, at.y + .56f);
        Conifer(new Vector3(at.x, at.y + .56f, at.z), wys, .9f, false, yaw);
    }

    // Nowa bryła hali wokół wnętrza z Osiedla: front = ściana +z (HalaZ1) z drzwiami dA..dB do 3.1 m; otwór w ścianie
    // tylnej (wyjście na Osiedlu) zamknięty: stalowe drzwi techniczne od środka. Wszystkie ściany i dach z kolizją.
    static void HalaSkorupa(bool arena, string napis, float front)
    {
        float X0 = arena ? ArenaX0 : BoksX0, X1 = arena ? ArenaX1 : BoksX1, Z0 = HalaZ0, Z1 = HalaZ1, g = HalaSciana;
        float dA = arena ? ArenaDrzwiA : BoksDrzwiA, dB = arena ? ArenaDrzwiB : BoksDrzwiB, dH = HalaDrzwiH;
        float H = arena ? HalaWysArena : HalaWysBoks, yF = arena ? .055f : .06f, cxd = (dA + dB) * .5f, zf = Z1 + g;
        string co = arena ? "Arena 2" : "Sala bokserska";
        group = co + " / bryła";
        var elew = arena ? Pbr("elewacja Areny 2 (płyty czarne, poler)", "large_grey_tiles", 2.4f, new Color(.20f, .20f, .22f), .8f)
                         : Pbr("elewacja sali bokserskiej (płyty grafitowe)", "large_grey_tiles", 2.4f, new Color(.42f, .43f, .46f), .45f);
        var cokol = Plain("cokół hali granit czarny", new Color(.05f, .05f, .055f), .7f);
        var mosiadz = Plain("mosiądz szczotkowany (hale)", new Color(.80f, .63f, .28f), .7f, .85f);
        var pas = arena ? mosiadz : Plain("czerwień BRAXHORN (pas)", new Color(.58f, .05f, .05f), .45f);
        var dach = Plain("dach hali membrana grafit", new Color(.16f, .16f, .17f), .15f);
        // ściany (pełne, z kolizją) i dach; ściany powyżej dachu to attyka
        BoxMinMax(elew, X0 - g, X0, 0f, H, Z0 - g, zf, true); BoxMinMax(elew, X1, X1 + g, 0f, H, Z0 - g, zf, true);
        BoxMinMax(elew, X0, X1, 0f, H, Z0 - g, Z0, true);
        BoxMinMax(elew, X0, dA, 0f, H, Z1, zf, true); BoxMinMax(elew, dB, X1, 0f, H, Z1, zf, true);
        BoxMinMax(elew, dA, dB, dH, H, Z1, zf, true, true);
        BoxMinMax(dach, X0, X1, HalaStropNad, HalaDach, Z0, Z1, true, true);
        // obróbka attyki (aluminium), cokół (3 cm przed lico), pas na elewacji (2.5 cm przed lico)
        const float o = .03f;
        BoxMinMax(Frame, X0 - g - o, X0 + o, H, H + .06f, Z0 - g - o, zf + o, false, true); BoxMinMax(Frame, X1 - o, X1 + g + o, H, H + .06f, Z0 - g - o, zf + o, false, true);
        BoxMinMax(Frame, X0 + o, X1 - o, H, H + .06f, Z0 - g - o, Z0 + o, false, true); BoxMinMax(Frame, X0 + o, X1 - o, H, H + .06f, Z1 - o, zf + o, false, true);
        void Opaska(Material m, float y0, float y1, float d, float przerwaA, float przerwaB)
        {
            BoxMinMax(m, X0 - g - d, X0 - g, y0, y1, Z0 - g - d, zf + d, false); BoxMinMax(m, X1 + g, X1 + g + d, y0, y1, Z0 - g - d, zf + d, false);
            BoxMinMax(m, X0 - g, X1 + g, y0, y1, Z0 - g - d, Z0 - g, false);
            if (przerwaB > przerwaA) { BoxMinMax(m, X0 - g, przerwaA, y0, y1, zf, zf + d, false); BoxMinMax(m, przerwaB, X1 + g, y0, y1, zf, zf + d, false); }
            else BoxMinMax(m, X0 - g, X1 + g, y0, y1, zf, zf + d, false);
        }
        Opaska(cokol, HalaPlacY, .7f, .03f, dA - .25f, dB + .25f);
        Opaska(pas, H - 1.9f, H - 1.6f, .025f, 0f, 0f);
        // żyletki na froncie (rytm co 3 m, poza strefą wejścia)
        int zyletki = 0; float dw = arena ? 6.6f : 4.1f;
        for (float x = X0 + 1.2f; x < X1 - .6f; x += 3f)
        {
            if (x > cxd - dw && x < cxd + dw) continue;
            BoxMinMax(arena ? mosiadz : Frame, x - .03f, x + .03f, .7f, H - 2.1f, zf, zf + .22f, false); zyletki++;
        }
        // portal: opaska otworu, próg, szklane boczne tafle (stałe, z kolizją), rozsunięte skrzydła za nimi, kaseta napędu.
        // Przejście zawsze otwarte: 2.2 m szerokości, 2.85 m wysokości
        BoxMinMax(Frame, dA - .2f, dA, 0f, dH + .2f, zf, zf + .08f, false); BoxMinMax(Frame, dB, dB + .2f, 0f, dH + .2f, zf, zf + .08f, false);
        BoxMinMax(Frame, dA - .2f, dB + .2f, dH, dH + .2f, zf, zf + .08f, false, true);
        BoxMinMax(Plain("próg aluminiowy hali", new Color(.6f, .61f, .63f), .5f, .7f), dA, dB, 0f, yF, Z1, zf, true);
        foreach (var (a, b) in new[] { (dA, dA + .9f), (dB - .9f, dB) })
        {
            BoxMinMax(GlassClear, a, b, yF, dH - .25f, Z1 + .19f, Z1 + .21f, true);
            BoxMinMax(GlassClear, a + .04f, b - .04f, yF + .02f, dH - .27f, Z1 + .24f, Z1 + .255f, false);       // skrzydło rozsunięte
            BoxMinMax(Frame, a, b, yF, yF + .06f, Z1 + .17f, Z1 + .27f, false);
        }
        BoxMinMax(Frame, dA, dB, dH - .25f, dH, Z1 + .12f, Z1 + .32f, false, true);
        // tylny otwór (na Osiedlu wyjście): ściana pełna, od środka stalowe drzwi techniczne w opasce
        BoxMinMax(Plain("drzwi techniczne stal grafit", new Color(.14f, .145f, .15f), .4f, .6f), dA + .15f, dB - .15f, yF, dH - .1f, Z0, Z0 + .03f, false);
        BoxMinMax(Frame, cxd - .02f, cxd + .02f, yF, dH - .1f, Z0 + .03f, Z0 + .04f, false);
        // daszek nad wejściem na dwóch słupach
        float dz = arena ? 5f : 3.2f, dpol = arena ? 6f : 3.5f, dy = dH + .55f;
        BoxMinMax(Frame, cxd - dpol, cxd + dpol, dy, dy + .2f, zf, zf + dz, false, true);
        BoxMinMax(pas, cxd - dpol - .01f, cxd + dpol + .01f, dy + .05f, dy + .15f, zf + dz, zf + dz + .02f, false);
        foreach (float sx in new[] { -1f, 1f }) Cylinder(Steel, new Vector3(cxd + sx * (dpol - .35f), HalaPlacY, zf + dz - .35f), .1f, dy - HalaPlacY, 16, false, true);
        // litery 3D: nazwa hali wysoko na froncie, BRAXHORN nad daszkiem
        float cap = arena ? 1.3f : 1.0f;
        Napis3D(napis, new Vector3(cxd, H - 3.6f, zf + .03f), Vector3.forward, cap, .08f, mosiadz, Steel, .15f, .14f, true);
        Napis3D("BRAXHORN", new Vector3(cxd, dy + .75f, zf + .03f), Vector3.forward, .5f, .05f, mosiadz, Steel, .15f, .14f, true);
        // przy wejściu: dwa iglaki w donicach; Arena 2: czerwony chodnik od drzwi przez plac
        foreach (float sx in new[] { -1f, 1f }) HalaDonica(new Vector3(cxd + sx * (dpol + 1.4f), HalaPlacY, zf + 1.2f), arena ? 3.0f : 2.4f, sx * 30f);
        if (arena) Top(Plain("hala walk chodnik czerwony", new Color(.45f, .03f, .04f), .1f), cxd - 1.5f, cxd + 1.5f, zf, zf + front, HalaPlacY + .004f);
        HaleDetale += zyletki + 12;
        rep.notes.Add(co + ": nowa bryła " + (X1 - X0 + 2f * g).ToString("0.0") + " × " + (Z1 - Z0 + 2f * g).ToString("0.0") + " m, attyka " + H.ToString("0.0") + " m, żyletek " + zyletki
                      + ", portal 2.2 × 2.85 m zawsze otwarty, daszek " + (2f * dpol).ToString("0.0") + " × " + dz.ToString("0.0") + " m, litery \"" + napis + "\"");
    }
}

/// <summary>Arena 2 i dwie sale bokserskie z Osiedla w mieście (owner 7.12). Miejsca w jednostkach planu.</summary>
public static class BraxChampionsHale
{
    static float K => BraxClaudeOsiedle.K;
    public const float ChodnikMiasta = .16f;                                             // layout.PAVING_Y
    public const string NazwaAreny = "MIASTO MISTRZÓW | ARENA 2", NazwaBoks1 = "MIASTO MISTRZÓW | SALA BOKSERSKA 1", NazwaBoks2 = "MIASTO MISTRZÓW | SALA BOKSERSKA 2";
    // ARENA 2 (działka A2): środek x, front bryły (lico ściany z drzwiami) na z, drzwi na południe; plac 10 m; aleja 2 x 7 m
    // do wewnętrznej krawędzi północnego chodnika Z330
    public const float ArenaX = 215f, ArenaFrontZ = 455f, ArenaPlac = 10f, ArenaAlejaPol = 7f, ChodnikZ330 = 347f;
    // SALA 1: wewnętrzna krawędź zachodniego chodnika X1130, środek na z; drzwi na wschód; plac 6 m
    public const float Boks1ChodnikX = 1113f, Boks1Z = 765f, BoksPlac = 6f;
    // SALA 2: wewnętrzna krawędź południowego chodnika Z70, środek na x; drzwi na północ
    public const float Boks2ChodnikZ = 53f, Boks2X = 235f;
    public static int Zbudowane;

    static float FrontE => BraxClaudeOsiedle.HalaZ1 + BraxClaudeOsiedle.HalaSciana;          // lico frontu we współrzędnych Osiedla
    static float PoziomY => ChodnikMiasta * K - BraxClaudeOsiedle.HalaPlacY;
    public static float ArenaAlejaDl => (ArenaFrontZ - ChodnikZ330) * K - ArenaPlac;
    // obrót 180: świat = przesunięcie - Osiedle (x, z)
    public static Vector3 PrzesuniecieAreny => new Vector3(ArenaX * K + BraxClaudeOsiedle.HalaSrodekX(true), PoziomY, ArenaFrontZ * K + FrontE);
    // obrót 90: świat x = p.x + z Osiedla, świat z = p.z - x Osiedla
    public static Vector3 PrzesuniecieBoks1 => new Vector3(Boks1ChodnikX * K - (FrontE + BoksPlac), PoziomY, Boks1Z * K + BraxClaudeOsiedle.HalaSrodekX(false));
    // bez obrotu
    public static Vector3 PrzesuniecieBoks2 => new Vector3(Boks2X * K - BraxClaudeOsiedle.HalaSrodekX(false), PoziomY, Boks2ChodnikZ * K - (FrontE + BoksPlac));

    /// <summary>place w jednostkach planu (x0, z0, szerokość, głębokość) - te same co layout.HALE_SITES</summary>
    public static Vector4 PlacAreny { get { var p = BraxClaudeOsiedle.HalaPlac(ArenaPlac) / K; return new Vector4(ArenaX - p.x * .5f, ArenaFrontZ - ArenaPlac / K, p.x, p.y); } }
    public static Vector4 AlejaAreny => new Vector4(ArenaX - ArenaAlejaPol / K, ChodnikZ330, 2f * ArenaAlejaPol / K, ArenaFrontZ - ArenaPlac / K - ChodnikZ330);
    public static Vector4 PlacBoks1 { get { var p = BraxClaudeOsiedle.HalaPlac(BoksPlac) / K; return new Vector4(Boks1ChodnikX - p.y, Boks1Z - p.x * .5f, p.y, p.x); } }
    public static Vector4 PlacBoks2 { get { var p = BraxClaudeOsiedle.HalaPlac(BoksPlac) / K; return new Vector4(Boks2X - p.x * .5f, Boks2ChodnikZ - p.y, p.x, p.y); } }

    public static void Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        Jedna(parent, NazwaAreny, " — OKTAGON (wnętrze z osiedla, nowa bryła; owner 7.12) | działka A2, aleja od Z330", PrzesuniecieAreny, 180f, true, ArenaPlac, ArenaAlejaDl, ArenaAlejaPol,
              "ARENA 2 · OKTAGON", "arena2", PlacAreny, AlejaAreny);
        Jedna(parent, NazwaBoks1, " (wnętrze z osiedla, nowa bryła; owner 7.12) | X1130, wschód", PrzesuniecieBoks1, 90f, false, BoksPlac, 0f, 0f, "SALA BOKSERSKA", "boks1", PlacBoks1, null);
        Jedna(parent, NazwaBoks2, " (wnętrze z osiedla, nowa bryła; owner 7.12) | Z70, nad promenadą", PrzesuniecieBoks2, 0f, false, BoksPlac, 0f, 0f, "SALA BOKSERSKA", "boks2", PlacBoks2, null);
        Debug.Log("MISTRZOWIE_HALE built=" + Zbudowane + "/3 arena plot " + Opis(PlacAreny) + " avenue " + Opis(AlejaAreny) + " boxing 1 " + Opis(PlacBoks1) + " boxing 2 " + Opis(PlacBoks2));
    }

    static string Opis(Vector4 p) => "x " + p.x.ToString("F1") + ".." + (p.x + p.z).ToString("F1") + " z " + p.y.ToString("F1") + ".." + (p.y + p.w).ToString("F1");

    static void Jedna(Transform parent, string nazwa, string dopisek, Vector3 przesuniecie, float obrot, bool arena, float front, float alejaDl, float alejaPol, string napis,
                      string plik, Vector4 plac, Vector4? aleja)
    {
        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try
            {
                var g = BraxClaudeOsiedle.HalaDlaMiasta(nazwa + dopisek, przesuniecie, obrot, arena, front, alejaDl, alejaPol, napis);
                if (parent) g.SetParent(parent, true);
                Zbudowane++;
                foreach (var u in BraxClaudeOsiedle.UwagiCzesci)
                    if (u.StartsWith("BŁĄD") || u.StartsWith("brak") || u.Contains("nie zaimportował")) BraxBuildQuality.Warn("DO POPRAWKI HALE " + nazwa + ": " + u);
                return;
            }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        // the plots are cut out of the foundation: without the hall the city's lawn closes them
        BraxBuildQuality.Warn("DO POPRAWKI HALE " + nazwa + ": " + brak + " - hali nie ma, na jej placu sam trawnik miasta");
        BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | sam trawnik (hali nie zbudowano)", "hala_" + plik + "_trawnik_zastepczy", plac.x, plac.y, plac.z, plac.w);
        if (aleja is Vector4 a) BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | aleja: sam trawnik", "hala_" + plik + "_aleja_trawnik_zastepczy", a.x, a.y, a.z, a.w);
    }
}
