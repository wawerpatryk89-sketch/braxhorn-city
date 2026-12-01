using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;

/// <summary>REAL PIECES INSTEAD OF BOXES (owner 30.11.2026 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone
/// teksturą? ... Zero sztucznych rzeczy"): the Poly Haven CC0 models of the region - scanned boulders and plants, leather
/// seats, tables, shelving, cabinets, pendant lamps - stood at their real size (x K) by one function, shared by the
/// BRAXHORN QUAD PARK and the BRAXHORN AUTO PREMIUM showroom. The files come from prepare_premium_models.py (Premium/),
/// prepare_hotel_sobczak_models.py (HotelSobczak/) and prepare_arena_lobby_models.py (ArenaLobby/); a missing file is a
/// build warning, never a crash. Positions in nominal metres (the caller's world is x K).</summary>
public static class BraxChampionsRekwizyt
{
    static float K => BraxClaudeOsiedle.K;
    const string Zrodla = "Assets/Source/Mistrzowie/";
    const string A = "ArenaLobby/", H = "HotelSobczak/", P = "Premium/";
    // seats and tables (their fronts to +z at yaw 0)
    public const string Sofa = A + "sofa_02/sofa_02_2k.gltf";                                   // black tufted leather, 2.2 m (x1.22)
    public const string Fotel = A + "modern_arm_chair_01/modern_arm_chair_01_2k.gltf";           // black leather on an oak frame
    public const string FotelKoniak = H + "mid_century_lounge_chair/mid_century_lounge_chair_2k.gltf";
    public const string Krzeslo = H + "dining_chair_02/dining_chair_02_2k.gltf";                 // a leather chair
    public const string Puf = H + "Ottoman_01/Ottoman_01_2k.gltf";
    public const string Hoker = H + "bar_chair_round_01/bar_chair_round_01_1k.gltf";
    public const string Stolik = H + "modern_coffee_table_01/modern_coffee_table_01_2k.gltf";    // 0.6 x 1.2 m, stone on oak
    public const string StolikOkragly = H + "coffee_table_round_01/coffee_table_round_01_2k.gltf";
    public const string StolikBoczny = H + "side_table_01/side_table_01_1k.gltf";
    public const string ZestawOgrodowy = H + "outdoor_table_chair_set_01/outdoor_table_chair_set_01_1k.gltf";   // a bistro table, two chairs
    public const string LampaWiszaca = H + "modern_ceiling_lamp_01/modern_ceiling_lamp_01_1k.gltf";
    // plants in their pots: 1.35 m, 0.84 m, 0.27 m (a desk's)
    public const string Roslina = A + "potted_plant_01/potted_plant_01_1k.gltf";
    public const string RoslinaNiska = A + "potted_plant_02/potted_plant_02_1k.gltf";
    public const string RoslinaMala = H + "potted_plant_04/potted_plant_04_1k.gltf";
    // storage and the workshop
    public const string Regal = P + "steel_frame_shelves_03/steel_frame_shelves_03_1k.gltf";     // 2.35 x 2.31 x 0.72 m, steel and oak
    public const string Komoda = P + "drawer_cabinet/drawer_cabinet_1k.gltf";                    // 1.14 x 1.88 x 0.49 m
    public const string Kredens = P + "modern_wooden_cabinet/modern_wooden_cabinet_1k.gltf";     // 2.44 x 0.68 x 0.52 m
    public const string SkrzynkaNarzedzi = P + "metal_tool_chest/metal_tool_chest_1k.gltf";
    public const string Kanister = P + "metal_jerrycan/metal_jerrycan_1k.gltf";
    // the planted beds: mossy boulders 1.2-2.2 m, ferns (one piece each, its base centre at the origin)
    public static readonly string[] Glazy = { "rock07", "rock08", "rock09", "rock10", "rock11", "rock12", "rock13" };
    public static readonly string[] Paprocie = { "a", "b", "c", "d" };
    // the bar's wine bottles (0.30-0.33 m): one piece each
    public static readonly string[] Butelki = { "alsace", "bordeaux", "burgundy", "champagne" };
    public static string Butelka(int i) => P + "wine_bottles_01/wine_bottles_01__" + Butelki[Mod(i, Butelki.Length)] + ".gltf";
    public static string Glaz(int i) => P + "rock_moss_set_02/rock_moss_set_02__" + Glazy[Mod(i, Glazy.Length)] + ".gltf";
    public static string Paproc(int i) => P + "fern_02/fern_02__" + Paprocie[Mod(i, Paprocie.Length)] + ".gltf";
    static int Mod(int i, int n) => ((i % n) + n) % n;

    public static int Postawione, Brak;
    // alloy rims WITHOUT tyres (owner 30.11 13:05 "mają być felgi bez opon ... na regałach", 14:08 "Tak, felgi możesz zrobić
    // z aut"): each is the rim of a car of the collection, cut out of that car's own model (its vertices, materials and
    // textures; unity-tools/mistrzowie/salon/felgi_z_aut.mjs) - stood upright, its face to +z, at its real diameter
    public static readonly string[] Felgi = { "s4", "r8" };   // AUDI S4, AUDI R8 (the 918's rim read bent and jagged - owner 14:24 - and is out)
    public static string Felga(int i) => P + "felgi/felga_" + Felgi[((i % Felgi.Length) + Felgi.Length) % Felgi.Length] + ".glb";

    public static void Zeruj() { Postawione = 0; Brak = 0; HokeryWlasciciela = HokeryZKodu = 0; hokerStal = null; }

    /// <summary>The model `sciezka` under g at p (nominal metres): its lowest point on p.y (podSufit: its highest point under
    /// p.y), its front (+z) turned by yaw; kolizja: a box collider round it; skala only for natural pieces (a rock, a plant) -
    /// furniture keeps its real size.</summary>
    public static GameObject Postaw(Transform g, string sciezka, string nazwa, Vector3 p, float yaw, bool kolizja = false, float skala = 1f, bool podSufit = false)
    {
        string full = Zrodla + sciezka;
        var zrodlo = AssetDatabase.LoadAssetAtPath<GameObject>(full);
        if (!zrodlo) { Brak++; BraxBuildQuality.Warn("DO POPRAWKI REKWIZYT_BRAK " + full + " (prepare_premium_models.py / prepare_hotel_sobczak_models.py / prepare_arena_lobby_models.py)"); return null; }
        if (!MaTekstury(zrodlo))   // the import-order guard (as in the arena and the hotel): once more, so the model gets its maps
        {
            AssetDatabase.ImportAsset(full, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            zrodlo = AssetDatabase.LoadAssetAtPath<GameObject>(full);
            if (!zrodlo) { Brak++; return null; }
        }
        var go = PrefabUtility.InstantiatePrefab(zrodlo) as GameObject;
        if (!go) { Brak++; return null; }
        go.name = nazwa + (sciezka.Contains("/felgi/") ? " | felga z auta kolekcji, real size" : " | Poly Haven CC0, real size");
        go.transform.SetParent(g, false);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        go.transform.localScale = go.transform.localScale * (K * BraxChampionsRealSize.Scale(sciezka) * skala);
        go.transform.localPosition = p * K;
        var cel = g.TransformPoint(p * K);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            go.transform.position += Vector3.up * (podSufit ? cel.y - bb.max.y : cel.y - bb.min.y);
            if (kolizja)
            {
                bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                W.Kolizja(bb.center, bb.size, Quaternion.identity);
            }
        }
        if (!MaTekstury(go)) BraxBuildQuality.Warn("DO POPRAWKI REKWIZYT_BEZ_TEKSTUR " + full);
        Postawione++;
        return go;
    }

    // ================================================================ the leather bar stool
    // Owner 30.11.2026 14:09: "Hokery robiliśmy takie ładne, zrobione w miasto mistrzów ... w dyskotece ... to ja mam ci
    // ściągać hokery?" - the region HAS its bar stool: at the E1 club's bar stands the owner's own model from his library
    // (the pack osiedle_wnetrza: NosTeam's "Leather High Bar Stool", CC BY 4.0, Assets/Source/Mistrzowie/E1/CREDITS.md)
    // and, where the pack is not restored, the E1's own stool (a domed base, a column with its sleeve, a foot ring on
    // four spokes, a round black leather cushion with a red welt, no backrest). The same stool, the same way, here.
    public const string Biblioteka = "osiedle_wnetrza", HokerWlasciciela = "bar_hoker_skora_nosteam";
    public static int HokeryWlasciciela, HokeryZKodu;
    static Material hokerStal, hokerSkora, hokerLamowka;

    /// <summary>A leather bar stool, its seat h over p (nominal metres): the owner's model, else the E1's stool into b (its
    /// steel, or the caller's `stal`).</summary>
    public static void HokerSkorzany(Transform g, BraxChampionsMeshBatch b, string nazwa, Vector3 p, float yaw = 0f, float h = .78f, Material stal = null)
    {
        if (BraxMiastoAssety.Jest(Biblioteka))
        {
            var src = BraxMiastoAssety.Model(Biblioteka, HokerWlasciciela);
            if (src)
                try
                {
                    var o = (GameObject)Object.Instantiate(src, g, false);
                    o.name = nazwa + " | " + HokerWlasciciela + " (biblioteka właściciela, CC BY)";
                    o.transform.position = Vector3.zero; o.transform.rotation = g.rotation * Quaternion.Euler(0f, yaw, 0f) * src.transform.localRotation;
                    o.transform.localScale = src.transform.localScale * (K * .99f * h / .78f);
                    var bb = BraxMiastoAssety.Granice(o); var t = g.TransformPoint(p * K);
                    o.transform.position += new Vector3(t.x - bb.center.x, t.y - bb.min.y, t.z - bb.center.z);
                    BraxMiastoAssety.Przygotuj(o, true, true);
                    HokeryWlasciciela++; return;
                }
                catch (System.Exception e) { BraxBuildQuality.Warn("DO POPRAWKI REKWIZYT_HOKER " + nazwa + ": " + e.Message); }
        }
        if (!hokerStal)
        {
            hokerStal = BraxChampionsFoundation.LibraryMetal("rekwizyt_hoker_stal", new Color(.30f, .31f, .33f));
            hokerSkora = BraxChampionsFoundation.LibraryLeather("rekwizyt_hoker_skora", new Color(.30f, .52f, .70f));
            hokerLamowka = BraxChampionsFoundation.SourceMaterial("rekwizyt_hoker_lamowka", "leather_white", .5f, new Color(.78f, .06f, .06f));
        }
        var st = stal ? stal : hokerStal;   // (PULS 1.12 22:04: the caller's metal - black there, grey is banned in the club)
        float x = p.x, z = p.z;
        b.Lathe(st, p, new[] { new Vector2(0, 0), new Vector2(.215f, 0), new Vector2(.225f, .006f), new Vector2(.222f, .016f), new Vector2(.15f, .030f), new Vector2(.06f, .040f), new Vector2(.030f, .056f) }, 40, Quaternion.identity, true, false);
        b.Cylinder(st, p + Vector3.up * .05f, .026f, h - .26f, 20);
        b.Lathe(st, p + Vector3.up * (h - .30f), new[] { new Vector2(.041f, 0), new Vector2(.041f, .12f), new Vector2(.03f, .14f) }, 24, Quaternion.identity, true, false);
        float yr = p.y + .30f; const int seg = 24;
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            b.Tube(st, new Vector3(x + Mathf.Cos(a0) * .19f, yr, z + Mathf.Sin(a0) * .19f), new Vector3(x + Mathf.Cos(a1) * .19f, yr, z + Mathf.Sin(a1) * .19f), .011f, 8);
        }
        for (int i = 0; i < 4; i++) { float a = (45f + i * 90f) * Mathf.Deg2Rad; b.Tube(st, new Vector3(x, yr, z), new Vector3(x + Mathf.Cos(a) * .19f, yr, z + Mathf.Sin(a) * .19f), .008f, 8); }
        var s0 = p + Vector3.up * (h - .16f);
        b.Lathe(st, s0, new[] { new Vector2(.03f, 0), new Vector2(.16f, .03f), new Vector2(.175f, .05f), new Vector2(0, .05f) }, 32, Quaternion.identity, false, false);
        b.Lathe(hokerSkora, s0 + Vector3.up * .05f, new[] { new Vector2(0, 0), new Vector2(.178f, 0), new Vector2(.196f, .010f), new Vector2(.203f, .035f), new Vector2(.199f, .070f), new Vector2(.186f, .090f), new Vector2(.15f, .102f), new Vector2(.08f, .108f), new Vector2(0, .110f) }, 40, Quaternion.identity, true, false);
        for (int i = 0; i < 40; i++)
        {
            float a0 = i * Mathf.PI * 2f / 40, a1 = (i + 1) * Mathf.PI * 2f / 40; float yw = s0.y + .05f + .072f;
            b.Tube(hokerLamowka, new Vector3(x + Mathf.Cos(a0) * .198f, yw, z + Mathf.Sin(a0) * .198f), new Vector3(x + Mathf.Cos(a1) * .198f, yw, z + Mathf.Sin(a1) * .198f), .0065f, 6);
        }
        HokeryZKodu++;
    }

    static bool MaTekstury(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m) foreach (var n in m.GetTexturePropertyNames()) if (m.GetTexture(n)) return true;
        return false;
    }
}
