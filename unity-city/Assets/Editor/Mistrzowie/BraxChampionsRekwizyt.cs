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
    public static void Zeruj() { Postawione = 0; Brak = 0; }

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
        go.name = nazwa + " | Poly Haven CC0, real size";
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

    static bool MaTekstury(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m) foreach (var n in m.GetTexturePropertyNames()) if (m.GetTexture(n)) return true;
        return false;
    }
}
