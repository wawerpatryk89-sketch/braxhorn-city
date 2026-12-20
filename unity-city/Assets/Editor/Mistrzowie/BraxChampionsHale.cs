using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Arena 2, klub przy X1130 oraz Akademia MMA przy Z70 mają osobne modele z Blendera.
// Wnętrze A2 80 × 60 m, ściany 40 cm. Wejście i aleja skierowane na południe.
// Położenie fasady w lokalnej osi Z nie zmienia się. Budynek rośnie w stronę północną.
// Oryginalny oktagon Osiedla pozostaje w starym generatorze.
public static partial class BraxClaudeOsiedle
{
    public const float HalaZ0 = 49.18f, HalaZ1 = 78.82f, BoksX0 = 66.18f, BoksX1 = 105.82f, ArenaX0 = -105.82f, ArenaX1 = -66.18f;
    public const float HalaSciana = .4f, HalaBok = 4f, HalaTyl = 3f, HalaPlacY = .05f;
    public const float Arena2Szer = 80f, Arena2Gleb = 60f;
    public static Vector2 PlacA2(float front) => new Vector2(Arena2Szer + 2f * (HalaSciana + HalaBok), Arena2Gleb + 2f * HalaSciana + front + HalaTyl);
    // parking przy hali: szerokość (miejsca 5 m + jezdnia 6.64 m + miejsca 5 m), miejsce 2.5 m, asfalt 11 cm pod płytami placu
    public const float ParkingSzer = 23.2f, ParkingJezdnia = 8.6f, ParkingMiejsce = 4.1f, ParkingGleb = 7.3f, ParkingNizej = .11f;
    public static int HaleMiejsca;
    public static int HaleDetale;

    public static float HalaSrodekX(bool arena) => arena ? (ArenaX0 + ArenaX1) * .5f : (BoksX0 + BoksX1) * .5f;
    /// <summary>szerokość i głębokość placu hali w metrach (plac przed frontem: front)</summary>
    public static Vector2 HalaPlac(float front) => new Vector2(BoksX1 - BoksX0 + 2f * HalaSciana + 2f * HalaBok, HalaTyl + HalaZ1 - HalaZ0 + 2f * HalaSciana + front);

    public static Transform ArenaDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot, float front, float alejaDl, float alejaPol,
                                          int strona, float dojazdDl)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>
        {
            HaleDetale = 0; HaleMiejsca = 0;
            float g = HalaSciana, cx = HalaSrodekX(true);
            float X0 = cx - Arena2Szer / 2f, X1 = cx + Arena2Szer / 2f;
            float tyl = HalaZ1 - Arena2Gleb;
            float px0 = X0 - g - HalaBok, px1 = X1 + g + HalaBok, pz0 = tyl - g - HalaTyl, pz1 = HalaZ1 + g + front;
            string co = "Arena 2";
            // plac: płyty wokół bryły (pod halą leży posadzka wnętrza), obrzeże, kolizja
            group = co + " / plac";
            var plyty = Pbr("plac hali płyty betonowe", "concrete_pavement_02", 2.4f, new Color(.78f, .78f, .77f));
            Top(plyty, px0, px1, HalaZ1 + g, pz1, HalaPlacY); Top(plyty, px0, px1, pz0, tyl - g, HalaPlacY);
            Top(plyty, px0, X0 - g, tyl - g, HalaZ1 + g, HalaPlacY); Top(plyty, X1 + g, px1, tyl - g, HalaZ1 + g, HalaPlacY);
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
            }
            Guard(co + ": parking i dojazd", () => HalaParking(co, strona > 0 ? px1 : px0 - ParkingSzer, pz0, pz1, strona, dojazdDl));
            HaleTekstur = BraxArena2Blender.Wstaw(root, new Vector3(cx, HalaPlacY, HalaZ1 - Arena2Gleb * .5f));
            Braxhorn.Mistrzowie.ZielenA2.Wstaw(root, new Vector3(cx, HalaPlacY, HalaZ1 - Arena2Gleb * .5f));
            rep.arenaSeats = 1196 + 6;
            rep.notes.Add("Arena 2 • Blender • 1124 + 72 VIP oraz 6 miejsc obsługi");
        });
    }

    public static int HaleTekstur;
    /// <summary>środek jezdni parkingu na osi x Osiedla (tędy wjeżdża się z ulicy)</summary>
    public static float OsWjazduBoks1 => BoksX1 + HalaSciana + HalaBok + 8f;
    public static float HalaParkingOs(bool arena, int strona)
    {
        float X0 = arena ? HalaSrodekX(true) - Arena2Szer / 2f : BoksX0, X1 = arena ? HalaSrodekX(true) + Arena2Szer / 2f : BoksX1;
        return strona > 0 ? X1 + HalaSciana + HalaBok + ParkingSzer * .5f : X0 - HalaSciana - HalaBok - ParkingSzer * .5f;
    }

    // Parking wzdłuż boku hali (x lx0..lx0+ParkingSzer, z pz0..pz1): asfalt 11 cm pod płytami placu, krawężniki (od strony hali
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
        // miejsca: białe linie co 4.1 jednostki po obu stronach jezdni, od tyłu; 1 m wolnego przy tylnym krawężniku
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
            // droga dojazdowa od parkingu do chodnika ulicy: jezdnia 6.64 m, krawężniki po obu stronach, linia środkowa przerywana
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
        rep.notes.Add(co + ": parking " + HaleMiejsca + " miejsc (2 × " + rzad + ", 3.09 × 5.64 m w świetle linii, jezdnia 6.64 m)" + (dojazdDl > 0f ? ", droga dojazdowa " + dojazdDl.ToString("0") + " m" : ", zjazd prosto z ulicy"));
    }

}

/// <summary>Trzy obiekty sportowe i zjazdy. Współrzędne działek w jednostkach planu.</summary>
public static class BraxChampionsHale
{
    static float K => BraxClaudeOsiedle.K;
    public const float ChodnikMiasta = .16f;                                             // layout.PAVING_Y
    public const string NazwaAreny = "MIASTO MISTRZÓW | ARENA 2", NazwaBoks1 = "MIASTO MISTRZÓW | SALA BOKSERSKA 1", NazwaMma = "MIASTO MISTRZÓW | AKADEMIA MMA";
    public const string NazwaZjazdow = "MIASTO MISTRZÓW | ZJAZDY DO HAL";                 // zostają w głównej scenie (jak zjazdy stacji)
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Hale";
    // krawężniki jezdni, przez które wjeżdża się na parkingi: północny Z330, zachodni X1130, południowy Z70; chodnik 7
    public const float KrawedzZ330 = 340f, KrawedzX1130 = 1120f, KrawedzZ70 = 60f, GlebChodnika = 7f;
    public const float ObrzezeWjazdu = .25f;                                             // BraxChampionsDriveMouth.Edging (plan units)
    // po której stronie hali parking (oś x Osiedla): Arena 2 - zachód świata, sala 1 - południe, MMA - wschód
    public const int ArenaStrona = 1, Boks1Strona = 1;
    // ARENA 2 (działka A2): środek x, front bryły (lico ściany z drzwiami) na z, drzwi na południe; plac 10 m; aleja 2 x 7 m
    // do wewnętrznej krawędzi północnego chodnika Z330
    public const float ArenaX = 244f, ArenaFrontZ = 455f, ArenaPlac = 10f, ArenaAlejaPol = 7f, ChodnikZ330 = 347f;
    // SALA 1: wewnętrzna krawędź zachodniego chodnika X1130, środek na z; drzwi na wschód; plac 6 m
    public const float Boks1ChodnikX = 1113f, Boks1Z = 765f, BoksPlac = 6f;
    // MMA: wewnętrzna krawędź południowego chodnika Z70, środek na x; drzwi na północ
    public const float MmaChodnikZ = 53f, MmaX = 235f;
    public static int Zbudowane;

    static float FrontE => BraxClaudeOsiedle.HalaZ1 + BraxClaudeOsiedle.HalaSciana;          // lico frontu we współrzędnych Osiedla
    static float PoziomY => ChodnikMiasta * K - BraxClaudeOsiedle.HalaPlacY;
    public static float ArenaAlejaDl => (ArenaFrontZ - ChodnikZ330) * K - ArenaPlac;
    // obrót 180: świat = przesunięcie - Osiedle (x, z)
    public static Vector3 PrzesuniecieAreny => new Vector3(ArenaX * K + BraxClaudeOsiedle.HalaSrodekX(true), PoziomY, ArenaFrontZ * K + FrontE);
    // obrót 90: świat x = p.x + z Osiedla, świat z = p.z - x Osiedla
    public static Vector3 PrzesuniecieBoks1 => new Vector3(Boks1ChodnikX * K - (FrontE + BoksPlac), PoziomY, Boks1Z * K + BraxClaudeOsiedle.HalaSrodekX(false));
    // Początek modelu MMA leży w osi wejścia. Plac i parking są częścią eksportu.
    public static Vector3 WejscieMma => new Vector3(MmaX * K, ChodnikMiasta * K, MmaChodnikZ * K - BoksPlac);

    /// <summary>place w jednostkach planu (x0, z0, szerokość, głębokość) - te same co layout.HALE_SITES</summary>
    public static Vector4 PlacAreny { get { var p = BraxClaudeOsiedle.PlacA2(ArenaPlac) / K; return new Vector4(ArenaX - p.x * .5f, ArenaFrontZ - ArenaPlac / K, p.x, p.y); } }
    public static Vector4 AlejaAreny => new Vector4(ArenaX - ArenaAlejaPol / K, ChodnikZ330, 2f * ArenaAlejaPol / K, ArenaFrontZ - ArenaPlac / K - ChodnikZ330);
    public static Vector4 PlacBoks1 { get { var p = BraxClaudeOsiedle.HalaPlac(BoksPlac) / K; return new Vector4(Boks1ChodnikX - p.y, Boks1Z - p.x * .5f, p.y, p.x); } }
    public static Vector4 PlacMma { get { var p = BraxClaudeOsiedle.HalaPlac(BoksPlac) / K; return new Vector4(MmaX - p.x * .5f, MmaChodnikZ - p.y, p.x, p.y); } }
    /// <summary>parkingi (jednostki planu): obok placu, po stronie *Strona; środek jezdni parkingu na ulicy</summary>
    static float ParkingPlan => BraxClaudeOsiedle.ParkingSzer / K;
    public static Vector4 ParkingAreny { get { var p = PlacAreny; return new Vector4(p.x - ParkingPlan, p.y, ParkingPlan, p.w); } }
    public static Vector4 ParkingBoks1 { get { return BraxBoks1Montaz.Parking; } }
    public static Vector4 ParkingMma { get { var p = PlacMma; return new Vector4(p.x + p.z, p.y, ParkingPlan, p.w); } }
    public static float ArenaWjazdX => (PrzesuniecieAreny.x - BraxClaudeOsiedle.HalaParkingOs(true, ArenaStrona)) / K;
    public static float Boks1WjazdZ => (PrzesuniecieBoks1.z - BraxClaudeOsiedle.OsWjazduBoks1) / K;
    public static float MmaWjazdX => ParkingMma.x + ParkingMma.z * .5f;
    public static float PolWjazdu => BraxClaudeOsiedle.ParkingJezdnia * .5f / K + ObrzezeWjazdu;
    public static Vector4 DrogaAreny => new Vector4(ArenaWjazdX - PolWjazdu, ChodnikZ330, 2f * PolWjazdu, ArenaFrontZ - ArenaPlac / K - ChodnikZ330);

    public static void Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        BraxChampionsFoundation.Optional("zjazdy do hal", () => Zjazdy(parent));
        ZbudujArene(parent, NazwaAreny, " — hala murowana 80 × 60, Blender | działka A2, aleja od Z330", PrzesuniecieAreny, 180f, ArenaPlac, ArenaAlejaDl, ArenaAlejaPol,
              "arena2", ArenaStrona, ArenaAlejaDl, PlacAreny, AlejaAreny, ParkingAreny, DrogaAreny);
        if (BraxBoks1Montaz.Wstaw(parent)) Zbudowane++;
        BraxMmaImporter.Postaw(parent, NazwaMma, WejscieMma);
        Zbudowane++;
        Debug.Log("MISTRZOWIE_HALE built=" + Zbudowane + "/3 arena plot " + Opis(PlacAreny) + " avenue " + Opis(AlejaAreny) + " car park " + Opis(ParkingAreny) + " road " + Opis(DrogaAreny)
                  + " boxing 1 " + Opis(BraxBoks1Montaz.Plac) + " car park " + Opis(BraxBoks1Montaz.Parking) + " MMA Z70 " + Opis(PlacMma) + " car park " + Opis(ParkingMma)
                  + " mouths: Z330 x " + ArenaWjazdX.ToString("F1") + ", X1130 z " + Boks1WjazdZ.ToString("F1") + ", Z70 x " + MmaWjazdX.ToString("F1"));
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
                     ("SALA BOKSERSKA 1 (X1130 west sidewalk)", false, KrawedzX1130, -1f, Boks1WjazdZ), ("AKADEMIA MMA (Z70 south sidewalk)", true, KrawedzZ70, -1f, MmaWjazdX) })
            BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec
            {
                id = "HALA " + id, alongX = wzdluzX, edge = krawedz, dir = kier, u0 = srodek - (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), u1 = srodek + (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), R = 3f, depth = GlebChodnika,
                topEnd = top, unit = K, assetDir = Folder
            }, asfalt, chodnik, kraweznik);
    }

    static string Opis(Vector4 p) => "x " + p.x.ToString("F1") + ".." + (p.x + p.z).ToString("F1") + " z " + p.y.ToString("F1") + ".." + (p.y + p.w).ToString("F1");

    static void ZbudujArene(Transform parent, string nazwa, string dopisek, Vector3 przesuniecie, float obrot, float front, float alejaDl, float alejaPol,
                      string plik, int strona, float dojazdDl, Vector4 plac, Vector4? aleja, Vector4 parking, Vector4? droga)
    {
        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try
            {
                var g = BraxClaudeOsiedle.ArenaDlaMiasta(nazwa + dopisek, przesuniecie, obrot, front, alejaDl, alejaPol, strona, dojazdDl);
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
        BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | parking: sam trawnik", "hala_" + plik + "_parking_trawnik_zastepczy", parking.x, parking.y, parking.z, parking.w);
        if (droga is Vector4 d) BraxChampionsParkCentralny.TrawnikMiasta(parent, nazwa + " | droga: sam trawnik", "hala_" + plik + "_droga_trawnik_zastepczy", d.x, d.y, d.z, d.w);
    }
}
