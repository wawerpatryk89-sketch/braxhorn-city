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
// PODJAZD I PARKING (właściciel 7.12 21:51: "Dlaczego do hali nie ma podjazdu ani parkingu? To trzeba zrobić."): przy każdej
// hali parking wzdłuż jej boku - jezdnia 6 m, po obu stronach miejsca prostopadłe 2.5 x 5 m z białymi liniami, krawężniki,
// znak P - i zjazd z ulicy przez chodnik (BraxChampionsDriveMouth, jak do stacji paliw). Sale bokserskie: 2 x 14 miejsc,
// zjazd prosto z ulicy (X1130, Z70). Arena 2: 2 x 16 miejsc po zachodniej stronie hali i droga dojazdowa 6 m od ulicy Z330
// (130 m, na zachód od alei, obok działki T19; daleko od zjazdów stacji paliw). Parkingi i droga wycięte z podłoża miasta (layout.HALE_PARKINGI).
// TEKSTURY WNĘTRZ (właściciel 7.12 21:51 / 22:01: "Są wykończone teksturami, wszystko jest premium", "sprawdź ... czy to w
// ogóle ma tekstury, czy to się nadaje"): kod wnętrz Osiedla maluje prawie wszystko gładkim kolorem (sala: 14 materiałów bez
// tekstury, 3 z teksturą; hala walk: 23 bez, 1 z). Generator Osiedla bierze materiał po nazwie, więc zanim zbuduje wnętrze,
// pod TYMI SAMYMI nazwami powstają materiały z fotoskanów Osiedla (HalaTekstury; tylko te, które pobiera fetch_osiedle.py) - kod wnętrz dostaje je bez żadnej zmiany:
// podłoga sali z gumy (granulat), boazeria z ciemnego drewna do 1.2 / 2.4 m, tynk na ścianach i stropie, płótno ringu,
// dębowe ławki; w Arenie 2 posadzka z ciemnego gresu, betonowe trybuny, marmurowe blaty, skórzane fotele VIP, chodnik.
// Gładkie zostają rzeczy gładkie z natury: lakier szafek, porcelana, lustro, chrom, stal, plastik krzesełek, winyl.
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
    // parking przy hali: szerokość (miejsca 5 m + jezdnia 6 m + miejsca 5 m), miejsce 2.5 m, asfalt 11 cm pod płytami placu
    public const float ParkingSzer = 16f, ParkingJezdnia = 6f, ParkingMiejsce = 2.5f, ParkingGleb = 5f, ParkingNizej = .11f;
    public static int HaleMiejsca;
    public static int HaleDetale;

    public static float HalaSrodekX(bool arena) => arena ? (ArenaX0 + ArenaX1) * .5f : (BoksX0 + BoksX1) * .5f;
    /// <summary>szerokość i głębokość placu hali w metrach (plac przed frontem: front)</summary>
    public static Vector2 HalaPlac(float front) => new Vector2(BoksX1 - BoksX0 + 2f * HalaSciana + 2f * HalaBok, HalaTyl + HalaZ1 - HalaZ0 + 2f * HalaSciana + front);

    /// <summary>Hala z Osiedla w mieście: plac, nowa bryła, wnętrze Osiedla. front: głębokość placu przed drzwiami (m);
    /// alejaDl / alejaPol: aleja od placu do ulicy (0 = bez). Część budowana we współrzędnych Osiedla, potem obrócona i
    /// przesunięta; plac (y HalaPlacY) trafia na poziom chodnika miasta.</summary>
    /// strona: po której stronie hali parking (+1: większe x Osiedla, -1: mniejsze); dojazdDl: droga od parkingu do ulicy (m).
    public static Transform HalaDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot, bool arena, float front, float alejaDl, float alejaPol, string napis,
                                          int strona, float dojazdDl)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>
        {
            HaleDetale = 0; HaleMiejsca = 0;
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
            Guard(co + ": parking i dojazd", () => HalaParking(co, strona > 0 ? px1 : px0 - ParkingSzer, pz0, pz1, strona, dojazdDl));
            // Skorupa też pobiera chodnik po nazwie. Przygotuj komplet map przed pierwszym Plain.
            Guard(co + ": tekstury wnętrza", () => { HalaTekstury(arena); });
            HalaSkorupa(arena, napis, front);
            // wnętrze z Osiedla: jego kod wycina stare wnętrze ze starego modelu - tu modelu nie ma (pusty obiekt, bez kolizji)
            var pusty = new GameObject("(brak starego modelu Osiedla)").transform;
            try
            {
                if (arena) ArenaInterior(pusty, null);
                else
                {
                    // worki premium: ich siatkę i materiały robi kod siłowni Osiedla (GymAWorki), wieszając przy tym cztery worki
                    // siłowni - siłowni tu nie ma, więc te cztery są zdejmowane, zostaje sama siatka dla sali
                    Guard("worki premium (siatka z siłowni Osiedla)", () =>
                    {
                        const string silownia = "Osiedle A / siłownia BRAXHORN — worki";
                        worekMesh = null; worekMats = null;
                        try { GymAWorki(null, 0f, 0f); }
                        finally
                        {
                            if (groups.TryGetValue(silownia, out var t) && t) UnityEngine.Object.DestroyImmediate(t.gameObject);
                            groups.Remove(silownia);
                        }
                        rep.notes.RemoveAll(n => n.StartsWith("siłownia A: 4 worki premium"));
                    });
                    SalaBokserska(pusty, null);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(pusty.gameObject); }
        });
    }

    public static int HaleTekstur;
    // materiał z fotoskanu pod nazwą, o którą kod wnętrza Osiedla poprosi przez Plain(nazwa, ...); bez fotoskanu nic - wtedy
    // wnętrze robi swój gładki kolor
    static void HalaTekstura(string nazwa, string id, float metry, Color barwa, float gladkosc = 1f)
    {
        if (!File.Exists(Tex + id + "/albedo.jpg")) { rep.notes.Add("brak tekstury " + id + " — " + nazwa + " zostaje gładkim kolorem"); return; }
        string folder = Tex + id + "/";
        if (!File.Exists(folder + "normal.jpg") || !File.Exists(folder + "mg.png") || !File.Exists(folder + "ao.jpg"))
        { rep.notes.Add("brak kompletu map " + id + " — " + nazwa + " zostaje gładkim kolorem"); return; }
        Material mat = null;
        Guard("mapy " + nazwa, () => { mat = Pbr(nazwa, id, metry, barwa, gladkosc); });
        if (mat && mat.mainTexture && mat.GetTexture("_BumpMap") && mat.GetTexture("_MetallicGlossMap") && mat.GetTexture("_OcclusionMap"))
            HaleTekstur++;
        else rep.notes.Add("brak przypisania kompletu map " + id + " — " + nazwa);
    }
    static void HalaTekstury(bool arena)
    {
        HaleTekstur = 0;
        if (arena)
        {
            HalaTekstura("hala walk posadzka żywica grafit", "large_grey_tiles", 1.2f, new Color(.36f, .36f, .38f));
            HalaTekstura("hala walk panele akustyczne", "weathered_planks", 2.4f, new Color(.28f, .25f, .23f), .8f);
            HalaTekstura("hala walk ściana grafit", "white_stucco_02", 2.5f, new Color(.19f, .19f, .21f));
            HalaTekstura("hala walk sufit czarny mat", "white_stucco_02", 2.5f, new Color(.09f, .09f, .10f));
            HalaTekstura("trybuny beton grafit", "concrete_pavement_02", 2.8f, new Color(.20f, .20f, .21f));
            HalaTekstura("marmur czarny polerowany", "marble_01", 1.6f, new Color(.10f, .10f, .11f), .9f);
            HalaTekstura("hala walk chodnik czerwony", "white_stucco_02", .8f, new Color(.45f, .03f, .04f));
            var skora = File.Exists(Tex + "leather_red_02/normal.jpg")
                ? Skora("fotel VIP skóra czarna", new Color(.05f, .045f, .045f), .6f) : null;
            if (skora && skora.GetTexture("_BumpMap")) HaleTekstur++;
            else rep.notes.Add("brak mapy normalnych leather_red_02 — fotel VIP");
        }
        else
        {
            HalaTekstura("sala bokserska posadzka guma czarna", "asphalt_04", 1.8f, new Color(.20f, .20f, .21f));
            HalaTekstura("mata gumowa siłowni", "asphalt_04", 1.2f, new Color(.14f, .14f, .15f));
            HalaTekstura("sala bokserska panele", "weathered_planks", 2.4f, new Color(.26f, .24f, .23f), .8f);
            HalaTekstura("sala bokserska ściany grafit", "white_stucco_02", 2.5f, new Color(.22f, .22f, .24f));
            HalaTekstura("sala bokserska strop czarny", "white_stucco_02", 2.5f, new Color(.07f, .07f, .08f));
            HalaTekstura("płótno ringu", "white_stucco_02", 1.0f, new Color(.80f, .82f, .84f));
            HalaTekstura("ławka dąb", "wood_floor", 1.2f, new Color(.80f, .68f, .56f));
        }
        rep.notes.Add((arena ? "Arena 2" : "Sala bokserska") + ": " + HaleTekstur + " powierzchni wnętrza z fotoskanów zamiast gładkiego koloru");
    }

    /// <summary>środek jezdni parkingu na osi x Osiedla (tędy wjeżdża się z ulicy)</summary>
    public static float HalaParkingOs(bool arena, int strona)
    {
        float X0 = arena ? ArenaX0 : BoksX0, X1 = arena ? ArenaX1 : BoksX1;
        return strona > 0 ? X1 + HalaSciana + HalaBok + ParkingSzer * .5f : X0 - HalaSciana - HalaBok - ParkingSzer * .5f;
    }

    // Parking wzdłuż boku hali (x lx0..lx0+16, z pz0..pz1): asfalt 11 cm pod płytami placu, krawężniki (od strony hali
    // krawężnik placu), miejsca prostopadłe po obu stronach jezdni, znak P przy wjeździe; dojazd: jezdnia do ulicy.
    static void HalaParking(string co, float lx0, float pz0, float pz1, int strona, float dojazdDl)
    {
        group = co + " / parking";
        float lx1 = lx0 + ParkingSzer, ya = HalaPlacY - ParkingNizej, os = (lx0 + lx1) * .5f, pj = ParkingJezdnia * .5f, kon = pz1 + dojazdDl;
        const float e = .12f, e0 = -.35f;
        Top(Asphalt, lx0, lx1, pz0, pz1, ya);
        var pod = new GameObject("podłoże parkingu hali"); pod.transform.SetParent(colliders, false);
        pod.transform.position = new Vector3(os, ya - .2f, (pz0 + pz1) * .5f);
        pod.AddComponent<BoxCollider>().size = new Vector3(ParkingSzer, .4f, pz1 - pz0);
        // krawężniki: bok daleki od hali, tył, przód po obu stronach wjazdu
        float zewn = strona > 0 ? lx1 - e : lx0;
        BoxMinMax(KerbStone, zewn, zewn + e, e0, HalaPlacY, pz0, pz1, false);
        BoxMinMax(KerbStone, lx0, lx1, e0, HalaPlacY, pz0, pz0 + e, false);
        BoxMinMax(KerbStone, lx0, os - pj, e0, HalaPlacY, pz1 - e, pz1, false); BoxMinMax(KerbStone, os + pj, lx1, e0, HalaPlacY, pz1 - e, pz1, false);
        // miejsca: białe linie co 2.5 m po obu stronach jezdni, od tyłu; 1 m wolnego przy tylnym krawężniku
        var linia = Plain("linie parkingu białe", new Color(.88f, .88f, .86f), .15f);
        int rzad = Mathf.FloorToInt((pz1 - pz0 - 2f) / ParkingMiejsce);
        for (int i = 0; i <= rzad; i++)
        {
            float z = pz0 + 1f + i * ParkingMiejsce;
            Top(linia, lx0 + .3f, lx0 + ParkingGleb, z - .05f, z + .05f, ya + .006f); Top(linia, lx1 - ParkingGleb, lx1 - .3f, z - .05f, z + .05f, ya + .006f);
        }
        HaleMiejsca = 2 * rzad;
        if (dojazdDl > 0f)
        {
            // droga dojazdowa od parkingu do chodnika ulicy: jezdnia 6 m, krawężniki po obu stronach, linia środkowa przerywana
            Top(Asphalt, os - pj, os + pj, pz1, kon, ya);
            var dr = new GameObject("podłoże drogi do parkingu hali"); dr.transform.SetParent(colliders, false);
            dr.transform.position = new Vector3(os, ya - .2f, (pz1 + kon) * .5f);
            dr.AddComponent<BoxCollider>().size = new Vector3(ParkingJezdnia, .4f, dojazdDl);
            BoxMinMax(KerbStone, os - pj - e, os - pj, e0, HalaPlacY, pz1, kon, false); BoxMinMax(KerbStone, os + pj, os + pj + e, e0, HalaPlacY, pz1, kon, false);
            for (float z = pz1 + 2f; z < kon - 4f; z += 6f) Top(linia, os - .06f, os + .06f, z, z + 3f, ya + .006f);
        }
        // znak P na słupku przy wjeździe (po stronie dalekiej od hali), twarzą do ulicy
        float sx = strona > 0 ? os + pj + .6f : os - pj - .6f, sz = kon - .8f;
        Cylinder(Steel, new Vector3(sx, HalaPlacY, sz), .04f, 2.6f, 10, true, true);
        var blekit = Plain("znak P niebieski", new Color(.05f, .22f, .62f), .4f);
        BoxMinMax(blekit, sx - .32f, sx + .32f, HalaPlacY + 2.0f, HalaPlacY + 2.64f, sz + .04f, sz + .07f, false, true);
        Napis3D("P", new Vector3(sx, HalaPlacY + 2.14f, sz + .072f), Vector3.forward, .36f, .01f, linia, linia, .15f, .14f, true);
        HaleDetale += rzad * 2 + 3;
        rep.notes.Add(co + ": parking " + HaleMiejsca + " miejsc (2 × " + rzad + ", 2.5 × 5 m, jezdnia 6 m)" + (dojazdDl > 0f ? ", droga dojazdowa " + dojazdDl.ToString("0") + " m" : ", zjazd prosto z ulicy"));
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
        // Zachowaj szerokość liter Osiedla. Odsuń żebra i kasetony od całego napisu także nad daszkiem.
        float cap = arena ? 1.3f : 1.0f;
        float polNapisu = SzerokoscNapisu(napis, cap) * .5f;
        float osKasetonu = polNapisu + 1.2f;
        int zyletki = 0; float dw = arena ? osKasetonu + .9f : polNapisu + .3f;
        for (float x = X0 + 1.2f; x < X1 - .6f; x += 3f)
        {
            if (x > cxd - dw && x < cxd + dw) continue;
            BoxMinMax(arena ? mosiadz : Frame, x - .03f, x + .03f, .7f, H - 2.1f, zf, zf + .22f, false); zyletki++;
        }
        if (arena)
        {
            // Dwa symetryczne kasetony poza światłem wejścia. Trzy uskoki mosiądzu nad głęboką czerwienią.
            var rubin = Plain("Arena 2 / emalia bordowa", new Color(.32f, .022f, .041f), .64f, .23f);
            foreach (float strona in new[] { -1f, 1f })
            {
                float cx = cxd + strona * osKasetonu;
                BoxMinMax(rubin, cx - .71f, cx + .71f, .71f, H - 2.12f, zf, zf + .075f, false);
                for (int i = -2; i <= 2; i++)
                {
                    float x = cx + i * .31f;
                    float uskok = Mathf.Abs(i) * .22f;
                    BoxMinMax(mosiadz, x - .025f, x + .025f, .72f + uskok, H - 2.13f - uskok, zf + .075f, zf + .16f, false);
                }
            }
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
    public const string NazwaZjazdow = "MIASTO MISTRZÓW | ZJAZDY DO HAL";                 // zostają w głównej scenie (jak zjazdy stacji)
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Hale";
    // krawężniki jezdni, przez które wjeżdża się na parkingi: północny Z330, zachodni X1130, południowy Z70; chodnik 7
    public const float KrawedzZ330 = 340f, KrawedzX1130 = 1120f, KrawedzZ70 = 60f, GlebChodnika = 7f;
    public const float ObrzezeWjazdu = .25f;                                             // BraxChampionsDriveMouth.Edging (plan units)
    // po której stronie hali parking (oś x Osiedla): Arena 2 - zachód świata, sala 1 - południe, sala 2 - wschód
    public const int ArenaStrona = 1, Boks1Strona = 1, Boks2Strona = 1;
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
    /// <summary>parkingi (jednostki planu): obok placu, po stronie *Strona; środek jezdni parkingu na ulicy</summary>
    static float ParkingPlan => BraxClaudeOsiedle.ParkingSzer / K;
    public static Vector4 ParkingAreny { get { var p = PlacAreny; return new Vector4(p.x - ParkingPlan, p.y, ParkingPlan, p.w); } }
    public static Vector4 ParkingBoks1 { get { var p = PlacBoks1; return new Vector4(p.x, p.y - ParkingPlan, p.z, ParkingPlan); } }
    public static Vector4 ParkingBoks2 { get { var p = PlacBoks2; return new Vector4(p.x + p.z, p.y, ParkingPlan, p.w); } }
    public static float ArenaWjazdX => (PrzesuniecieAreny.x - BraxClaudeOsiedle.HalaParkingOs(true, ArenaStrona)) / K;
    public static float Boks1WjazdZ => (PrzesuniecieBoks1.z - BraxClaudeOsiedle.HalaParkingOs(false, Boks1Strona)) / K;
    public static float Boks2WjazdX => (PrzesuniecieBoks2.x + BraxClaudeOsiedle.HalaParkingOs(false, Boks2Strona)) / K;
    public static float PolWjazdu => BraxClaudeOsiedle.ParkingJezdnia * .5f / K + ObrzezeWjazdu;
    public static Vector4 DrogaAreny => new Vector4(ArenaWjazdX - PolWjazdu, ChodnikZ330, 2f * PolWjazdu, ArenaFrontZ - ArenaPlac / K - ChodnikZ330);

    public static void Zbuduj(Transform parent)
    {
        Zbudowane = 0; BraxChampionsSprzetObozu.Postawione = BraxChampionsSprzetObozu.Dzialajace = 0;
        BraxChampionsFoundation.Optional("zjazdy do hal", () => Zjazdy(parent));
        Jedna(parent, NazwaAreny, " — OKTAGON (wnętrze z osiedla, nowa bryła; owner 7.12) | działka A2, aleja od Z330", PrzesuniecieAreny, 180f, true, ArenaPlac, ArenaAlejaDl, ArenaAlejaPol,
              "ARENA 2 · OKTAGON", "arena2", ArenaStrona, ArenaAlejaDl, PlacAreny, AlejaAreny, ParkingAreny, DrogaAreny);
        Jedna(parent, NazwaBoks1, " (wnętrze z osiedla, nowa bryła; owner 7.12) | X1130, wschód", PrzesuniecieBoks1, 90f, false, BoksPlac, 0f, 0f, "SALA BOKSERSKA", "boks1",
              Boks1Strona, 0f, PlacBoks1, null, ParkingBoks1, null);
        Jedna(parent, NazwaBoks2, " (wnętrze z osiedla, nowa bryła; owner 7.12) | Z70, nad promenadą", PrzesuniecieBoks2, 0f, false, BoksPlac, 0f, 0f, "SALA BOKSERSKA", "boks2",
              Boks2Strona, 0f, PlacBoks2, null, ParkingBoks2, null);
        Debug.Log("MISTRZOWIE_HALE built=" + Zbudowane + "/3 arena plot " + Opis(PlacAreny) + " avenue " + Opis(AlejaAreny) + " car park " + Opis(ParkingAreny) + " road " + Opis(DrogaAreny)
                  + " boxing 1 " + Opis(PlacBoks1) + " car park " + Opis(ParkingBoks1) + " boxing 2 " + Opis(PlacBoks2) + " car park " + Opis(ParkingBoks2)
                  + " camp equipment placed=" + BraxChampionsSprzetObozu.Postawione + "/4 treadmills working=" + BraxChampionsSprzetObozu.Dzialajace + "/2"
                  + " mouths: Z330 x " + ArenaWjazdX.ToString("F1") + ", X1130 z " + Boks1WjazdZ.ToString("F1") + ", Z70 x " + Boks2WjazdX.ToString("F1"));
    }

    // the three street mouths (the city's own asphalt, paving and kerb; they stay in the main scene): from the carriageway
    // across the sidewalk down to the car park's asphalt
    static void Zjazdy(Transform parent)
    {
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var g = new GameObject(NazwaZjazdow + " | Z330, X1130, Z70 (owner 7.12 21:51)").transform; g.SetParent(parent, false);
        var asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("hale_wjazd_asfalt", "clean_asphalt", 2.1f, Color.white);
        var chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("hale_wjazd_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        var kraweznik = BraxChampionsPromenadeFurniture.Kerb;
        if (!kraweznik) kraweznik = BraxChampionsFoundation.SourceMaterial("hale_wjazd_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        float top = (ChodnikMiasta * K - BraxClaudeOsiedle.ParkingNizej) / K;             // the car parks' asphalt (plan units)
        foreach (var (id, wzdluzX, krawedz, kier, srodek) in new[] { ("ARENA 2 (Z330 north sidewalk)", true, KrawedzZ330, 1f, ArenaWjazdX),
                     ("SALA BOKSERSKA 1 (X1130 west sidewalk)", false, KrawedzX1130, -1f, Boks1WjazdZ), ("SALA BOKSERSKA 2 (Z70 south sidewalk)", true, KrawedzZ70, -1f, Boks2WjazdX) })
            BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec
            {
                id = "HALA " + id, alongX = wzdluzX, edge = krawedz, dir = kier, u0 = srodek - PolWjazdu, u1 = srodek + PolWjazdu, R = 3f, depth = GlebChodnika,
                topEnd = top, unit = K, assetDir = Folder
            }, asfalt, chodnik, kraweznik);
    }

    static string Opis(Vector4 p) => "x " + p.x.ToString("F1") + ".." + (p.x + p.z).ToString("F1") + " z " + p.y.ToString("F1") + ".." + (p.y + p.w).ToString("F1");

    static void Jedna(Transform parent, string nazwa, string dopisek, Vector3 przesuniecie, float obrot, bool arena, float front, float alejaDl, float alejaPol, string napis,
                      string plik, int strona, float dojazdDl, Vector4 plac, Vector4? aleja, Vector4 parking, Vector4? droga)
    {
        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try
            {
                var g = BraxClaudeOsiedle.HalaDlaMiasta(nazwa + dopisek, przesuniecie, obrot, arena, front, alejaDl, alejaPol, napis, strona, dojazdDl);
                if (parent) g.SetParent(parent, true);
                // owner 7.12 22:13: the camp's treadmill (working, its screen live) and exercise bike in the boxing halls
                try
                {
                    if (!arena) BraxChampionsSprzetObozu.DoSali(g, przesuniecie, obrot, nazwa);
                }
                catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": " + ex.Message); }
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
        BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | parking: sam trawnik", "hala_" + plik + "_parking_trawnik_zastepczy", parking.x, parking.y, parking.z, parking.w);
        if (droga is Vector4 d) BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | droga: sam trawnik", "hala_" + plik + "_droga_trawnik_zastepczy", d.x, d.y, d.z, d.w);
    }
}
