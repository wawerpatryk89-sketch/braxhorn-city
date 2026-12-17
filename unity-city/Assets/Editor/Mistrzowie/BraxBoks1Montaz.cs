// Adapter wyłącznie dla HALA_BOKS1. Włączany w generatorze przed zapisem i podziałem miasta.
#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using H = BraxChampionsHale;
using O = BraxClaudeOsiedle;

public static partial class BraxClaudeOsiedle
{
    // Lokalna geometria HALA_BOKS1. Wspólny HalaParking nadal obsługuje Arenę 2 i BOKS2.
    public static Transform ParkingHaliBoks1()
    {
        return CzescDlaMiasta(H.NazwaBoks1 + " | HALA_BOKS1", H.PrzesuniecieBoks1, 90f, () =>
        {
            HaleDetale = 0;
            HaleMiejsca = 0;
            ParkingBoks1Geometria(BoksX1 + HalaSciana + HalaBok, HalaZ0 - HalaSciana - HalaTyl,
                                  HalaZ1 + HalaSciana + H.BoksPlac);
        });
    }

    static void ParkingBoks1Geometria(float lx0, float pz0, float pz1)
    {
        group = "Sala bokserska / parking";
        // Wzrost lokalnego X przy obrocie +90° zmniejsza Z miasta. Krawędź przy hali jest stała.
        float szerokosc = BraxBoks1Montaz.SzerokoscParkingu * K;
        float lx1 = lx0 + szerokosc, ya = HalaPlacY - ParkingNizej;
        float os = HalaParkingOs(false, H.Boks1Strona), pj = ParkingJezdnia * .5f;
        const float e = .12f, e0 = -.35f;
        Top(Asphalt, lx0, lx1, pz0, pz1, ya);
        var pod = new GameObject("podłoże parkingu hali");
        pod.transform.SetParent(colliders, false);
        pod.transform.position = new Vector3((lx0 + lx1) * .5f, ya - .2f, (pz0 + pz1) * .5f);
        pod.AddComponent<BoxCollider>().size = new Vector3(szerokosc, .4f, pz1 - pz0);
        // Wjazd pozostaje na dawnej osi, 8 jednostek świata od placu. Otwór ma 6 jednostek.
        BoxMinMax(KerbStone, lx1 - e, lx1, e0, HalaPlacY, pz0, pz1, false);
        BoxMinMax(KerbStone, lx0, lx1, e0, HalaPlacY, pz0, pz0 + e, false);
        BoxMinMax(KerbStone, lx0, os - pj, e0, HalaPlacY, pz1 - e, pz1, false);
        BoxMinMax(KerbStone, os + pj, lx1, e0, HalaPlacY, pz1 - e, pz1, false);

        var linia = Plain("linie parkingu białe", new Color(.88f, .88f, .86f), .15f);
        // Prześwit między farbą przekracza 1,5 szerokości car_mus na każdym stanowisku.
        float glebokosc = 5.60f * K;
        // Miejsca prostopadłe. Pierwsza linia od ulicy wyznacza początek rzędu.
        // Odsunięcie farby od krawężnika pozostaje takie jak w parkingu miasta.
        for (int i = 0; i <= 8; i++)
        {
            float z = pz1 - (2.00f + i * 3.10f) * K;
            Top(linia, lx1 - glebokosc, lx1 - .3f, z - .05f, z + .05f, ya + .006f);
            if (i > 0) HaleMiejsca++;
        }
        for (int i = 0; i <= 6; i++)
        {
            float z = pz1 - (8.20f + i * 3.10f) * K;
            Top(linia, lx0 + .3f, lx0 + glebokosc, z - .05f, z + .05f, ya + .006f);
            if (i > 0) HaleMiejsca++;
        }

        // Oryginalny znak P na zewnętrznym brzegu wjazdu, zwrócony do ulicy.
        float sx = os + pj + .6f, sz = pz1 - .8f;
        Cylinder(Steel, new Vector3(sx, HalaPlacY, sz), .04f, 2.6f, 10, true, true);
        var blekit = Plain("znak P niebieski", new Color(.05f, .22f, .62f), .4f);
        BoxMinMax(blekit, sx - .32f, sx + .32f, HalaPlacY + 2.0f, HalaPlacY + 2.64f, sz + .04f, sz + .07f, false, true);
        Napis3D("P", new Vector3(sx, HalaPlacY + 2.14f, sz + .072f), Vector3.forward, .36f, .01f, linia, linia, .15f, .14f, true);
        HaleDetale += HaleMiejsca + 3;
        rep.notes.Add("BOKS1 | parking " + HaleMiejsca + " miejsc (8 + 6), każde 3,10 × 5,60 m planu, przejazd 5,80 m, zjazd bez zmian");
    }
}

public static class BraxBoks1Montaz
{
    const string Katalog = "Assets/Braxhorn/Boks1/";
    const string Siatki = "Assets/PlayableGenerated/Mistrzowie/Meshes/Boks1";
    public const float SzerokoscParkingu = 17f;
    public static Vector4 Parking
    {
        get
        {
            var p = H.PlacBoks1;
            return new Vector4(p.x, p.y - SzerokoscParkingu, p.z, SzerokoscParkingu);
        }
    }
    public static Vector4 Plac => new Vector4(1064f, H.PlacBoks1.y, 49f, 60f);

    public static bool Wstaw(Transform parent)
    {
        Transform grupa = null;
        bool gotowa = false;
        BraxChampionsFoundation.Optional("BOKS1 | parking", () =>
        {
            var p = O.ParkingHaliBoks1();
            if (parent) p.SetParent(parent, true);
            if ((p.lossyScale - Vector3.one).sqrMagnitude > .000001f)
                throw new InvalidOperationException("Niewłaściwa skala nadrzędna parkingu BOKS1.");
            if (O.HaleMiejsca != 14)
                throw new InvalidOperationException("BOKS1 | oczekiwano 14 miejsc, wygenerowano " + O.HaleMiejsca);
            grupa = p;
        });
        if (grupa)
            BraxChampionsFoundation.Optional("BOKS1 | budynek", () =>
            {
                int przed = grupa.childCount;
                try { Budynek(grupa); }
                catch
                {
                    for (int i = grupa.childCount - 1; i >= przed; i--)
                        UnityEngine.Object.DestroyImmediate(grupa.GetChild(i).gameObject);
                    throw;
                }
                gotowa = true;
            });
        // Brak hali nie usuwa prawidłowo wygenerowanego parkingu.
        if (!grupa) Trawa(parent, "parking", Parking);
        if (!gotowa) Trawa(parent, "plac", Plac);
        return gotowa;
    }

    static void Trawa(Transform parent, string czesc, Vector4 p)
    {
        BraxChampionsFoundation.Optional("BOKS1 | domknięcie gruntu " + czesc, () =>
            BraxChampionsParkCentralny.TrawnikMiasta(parent, H.NazwaBoks1 + " | sam trawnik " + czesc,
                "boks1_awaryjny_" + czesc, p.x, p.y, p.z, p.w));
    }

    static void Budynek(Transform grupa)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + "BOKS1.glb");
        var dane = AssetDatabase.LoadAssetAtPath<TextAsset>(Katalog + "BOKS1.json");
        if (!model || !dane)
            throw new InvalidOperationException("Zaimportuj BOKS1.glb jako GameObject i BOKS1.json jako TextAsset.");
        var t = UnityEngine.Object.Instantiate(model, grupa, false).transform;
        t.name = "BOKS1";
        // glTFast odwraca X. Yaw +90° przenosi X Blendera na +Z i Y Blendera na -X miasta.
        t.SetPositionAndRotation(new Vector3(H.Boks1ChodnikX, H.ChodnikMiasta, H.Boks1Z) * O.K,
                                 Quaternion.Euler(0f, 90f, 0f));
        t.localScale = Vector3.one * O.K;
        var prog = t.TransformPoint(new Vector3(0f, 0f, -5f)) / O.K;
        var lewe = t.GetComponentsInChildren<Transform>(true).SingleOrDefault(n => n.name == "DoorL");
        var prawe = t.GetComponentsInChildren<Transform>(true).SingleOrDefault(n => n.name == "DoorR");
        if ((prog - new Vector3(1108f, H.ChodnikMiasta, 765f)).sqrMagnitude > .000004f ||
            !lewe || !prawe || !NaOsi(t, lewe, 1.05f) || !NaOsi(t, prawe, -1.05f))
            throw new InvalidOperationException("BOKS1 | sprawdź pozycję i orientację importu.");
        if (t.GetComponentsInChildren<Collider>(true).Length > 0)
            throw new InvalidOperationException("BOKS1 | wyłącz w importerze automatyczne kolidery.");
        var klub = t.gameObject.AddComponent<BraxhornBoxingHall>();
        if (!klub.Initialize(dane))
            throw new InvalidOperationException("BOKS1 | nie udało się powiązać konfiguracji z modelem.");
        Pochylnia(t);
        if (!klub.Timer || klub.Points.Count(p => p.kind == "Timer") != 1 ||
            klub.Points.Count(p => p.kind == "Seat") != 40)
            throw new InvalidOperationException("BOKS1 | sprawdź zegar i siedzenia.");
        t.gameObject.AddComponent<BraxBoks1Zegar>();
        foreach (var punkt in klub.Points.Where(p => p.kind == "Seat"))
        {
            var miejsce = new GameObject(punkt.id).AddComponent<BraxSeat>();
            miejsce.transform.SetParent(t, false);
            miejsce.transform.localPosition = punkt.Anchor;
            miejsce.transform.localRotation = Quaternion.Euler(0f, punkt.yaw, 0f);
            miejsce.label = punkt.label;
            miejsce.surfaceY = miejsce.transform.position.y;
        }
        EditorUtility.SetDirty(klub);
        // Wyłącz statyczne scalanie także dla ruchomych potomków pod nieruchomą obudową.
        foreach (var n in t.GetComponentsInChildren<Transform>(true))
        {
            var f = GameObjectUtility.GetStaticEditorFlags(n.gameObject);
            if ((f & StaticEditorFlags.BatchingStatic) != 0)
                GameObjectUtility.SetStaticEditorFlags(n.gameObject, f & ~StaticEditorFlags.BatchingStatic);
        }
        BraxChampionsMeshBatch.Folder(Siatki);
        int zapis = 0;
        foreach (var lina in t.GetComponentsInChildren<Boks1Lina>(true))
        {
            var mf = lina.GetComponent<MeshFilter>();
            if (!mf || !mf.sharedMesh) throw new InvalidOperationException("BOKS1 | brak siatki " + lina.name);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mf.sharedMesh)))
                BraxZapisAssetu.Utworz(mf.sharedMesh, BraxZapisAssetu.Wolna(Siatki + "/lina_" + zapis + ".asset"));
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mf.sharedMesh)))
                throw new InvalidOperationException("BOKS1 | siatka bez zapisu " + lina.name);
            EditorUtility.SetDirty(mf);
            zapis++;
        }
        if (zapis != 8 || !Komplet(grupa.gameObject))
            throw new InvalidOperationException("BOKS1 | niekompletne wyposażenie lub kolizje.");
        Debug.Log("BOKS1 | parking " + O.HaleMiejsca + " | boki ringów " + zapis +
            " | worki " + t.GetComponentsInChildren<BraxWorek>(true).Length);
    }

    static bool NaOsi(Transform t, Transform drzwi, float x)
    {
        return (t.InverseTransformPoint(drzwi.position) - new Vector3(x, 0f, -4.81f)).sqrMagnitude < .000004f;
    }

    const string Dojscie = "BOKS1 | pochylnia chodnika";

    static void Pochylnia(Transform t)
    {
        // Od krawędzi chodnika do placu. Góra kolidera powtarza położenie i spadek płyty Site.
        const float dlugosc = 1.28f, spadek = .0198f;
        var obiekt = new GameObject(Dojscie);
        obiekt.layer = t.gameObject.layer;
        var tr = obiekt.transform;
        tr.SetParent(t, false);
        tr.localPosition = new Vector3(-11.28927f, -.5f * spadek, -.5f * dlugosc);
        var kierunek = new Vector3(0f, spadek, dlugosc);
        tr.localRotation = Quaternion.LookRotation(kierunek, Vector3.up);
        var pod = obiekt.AddComponent<BoxCollider>();
        pod.size = new Vector3(60f, .10f, kierunek.magnitude);
        pod.center = new Vector3(0f, -.05f, 0f);
    }

    public static bool Komplet(GameObject g)
    {
        if (!g || g.GetComponentsInChildren<BraxhornBoxingHall>().Length != 1) return false;
        var timer = g.GetComponentsInChildren<BoksRoundTimer>();
        if (timer.Length != 1 || !timer[0].enabled || !timer[0].lightMaterial) return false;
        var liny = g.GetComponentsInChildren<Boks1Lina>();
        var worki = g.GetComponentsInChildren<BraxWorek>();
        return liny.Length == 8 && liny.All(l => l.enabled && l.wysokosci != null && l.wysokosci.Length == 4)
            && worki.Length == 16 && worki.All(w => w.enabled &&
               w.GetComponentsInChildren<CapsuleCollider>().Any(c => c.enabled && !c.isTrigger))
            && g.GetComponentsInChildren<BoxCollider>().Count(c => c.enabled && !c.isTrigger &&
               c.name.StartsWith("kolizja lin ", StringComparison.Ordinal)) == 8
            && g.GetComponentsInChildren<BoxCollider>().Any(c => c.enabled && !c.isTrigger &&
               c.name == "podłoże parkingu hali" && Mathf.Abs(c.size.x - SzerokoscParkingu * O.K) < .001f)
            && g.GetComponentsInChildren<BoxCollider>().Any(c => c.enabled && !c.isTrigger && c.name == Dojscie);
    }
}
#endif
