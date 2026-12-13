using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Oryginalne odcienie sprzed doboru skanu (osiedle_bdg/paleta.py, _KOL0).
// Osobno od odcieni już obciętych w osiedle.bin. Bez modyfikacji plików tekstur.
internal static class BraxR1Barwa
{
    static readonly Dictionary<string, Color32> Osiedle = new Dictionary<string, Color32>(StringComparer.Ordinal)
    {
        { "b40_cokol", new Color32(184, 132, 112, 255) },
        { "b40_losos", new Color32(192, 118, 96, 255) },
        { "b40_opaska", new Color32(232, 230, 224, 255) },
        { "b40_pomarancz", new Color32(198, 140, 46, 255) },
        { "cokol_36", new Color32(186, 136, 104, 255) },
        { "cokol_mieta", new Color32(168, 214, 176, 255) },
        { "garaz_a", new Color32(214, 172, 142, 255) },
        { "garaz_b", new Color32(222, 204, 170, 255) },
        { "garaz_szary", new Color32(184, 186, 182, 255) },
        { "gd_sciana_jasna", new Color32(228, 224, 214, 255) },
        { "gd_sufit", new Color32(238, 236, 230, 255) },
        { "hala_zolta", new Color32(226, 202, 136, 255) },
        { "kamienica_oliwka", new Color32(206, 202, 174, 255) },
        { "klatka_30", new Color32(203, 186, 173, 255) },
        { "klatka_bez", new Color32(224, 206, 156, 255) },
        { "klatka_ochra", new Color32(228, 196, 122, 255) },
        { "klatka_oliwka", new Color32(188, 180, 120, 255) },
        { "klatka_pest", new Color32(222, 148, 60, 255) },
        { "klatka_wrzos", new Color32(226, 200, 192, 255) },
        { "nowy_bez", new Color32(226, 206, 160, 255) },
        { "nowy_szary", new Color32(176, 178, 178, 255) },
        { "opaska", new Color32(198, 194, 184, 255) },
        { "p38_slup", new Color32(140, 144, 148, 255) },
        { "p38_sufit", new Color32(190, 190, 186, 255) },
        { "p38_zebro", new Color32(170, 173, 177, 255) },
        { "pas_dol_1", new Color32(200, 182, 166, 255) },
        { "pas_dol_2", new Color32(204, 184, 168, 255) },
        { "pas_dol_3", new Color32(234, 218, 170, 255) },
        { "pas_dol_4", new Color32(170, 160, 140, 255) },
        { "pas_dol_5", new Color32(212, 208, 198, 255) },
        { "pas_dol_6", new Color32(224, 206, 156, 255) },
        { "pas_dol_7", new Color32(206, 203, 194, 255) },
        { "pas_zolty_36", new Color32(224, 206, 156, 255) },
        { "pilaster", new Color32(226, 224, 216, 255) },
        { "pole_a_1", new Color32(226, 208, 176, 255) },
        { "pole_a_2", new Color32(238, 226, 200, 255) },
        { "pole_a_3", new Color32(234, 218, 170, 255) },
        { "pole_a_4", new Color32(226, 214, 186, 255) },
        { "pole_a_5", new Color32(216, 212, 202, 255) },
        { "pole_a_6", new Color32(214, 212, 206, 255) },
        { "pole_a_7", new Color32(208, 205, 196, 255) },
        { "pole_a_8", new Color32(222, 188, 112, 255) },
        { "pole_b_1", new Color32(224, 206, 174, 255) },
        { "pole_b_2", new Color32(212, 180, 136, 255) },
        { "pole_b_3", new Color32(232, 216, 168, 255) },
        { "pole_b_4", new Color32(214, 200, 160, 255) },
        { "pole_b_5", new Color32(208, 204, 194, 255) },
        { "pole_b_6", new Color32(210, 208, 202, 255) },
        { "pole_b_7", new Color32(206, 203, 194, 255) },
        { "pole_b_8", new Color32(220, 186, 110, 255) },
        { "przedszkole", new Color32(218, 204, 176, 255) },
        { "r14_cokol", new Color32(176, 170, 158, 255) },
        { "r14_pomarancz", new Color32(222, 150, 84, 255) },
        { "r14_rowek", new Color32(240, 238, 230, 255) },
        { "r14_tynk_18", new Color32(234, 216, 170, 255) },
        { "r14_tynk_20", new Color32(236, 231, 216, 255) },
        { "r14_tynk_22", new Color32(228, 216, 178, 255) },
        { "r14_tynk_aneks", new Color32(236, 216, 166, 255) },
        { "r14_tynk_wiezy", new Color32(236, 236, 232, 255) },
        { "r14_zolty_24", new Color32(204, 186, 108, 255) },
        { "rowek_36", new Color32(196, 196, 192, 255) },
        { "sor_dol", new Color32(214, 150, 84, 255) },
        { "szczyt4_1", new Color32(240, 237, 232, 255) },
        { "szczyt4_2", new Color32(238, 236, 232, 255) },
        { "szczyt4_3", new Color32(236, 236, 232, 255) },
        { "szczyt4_4", new Color32(222, 210, 180, 255) },
        { "szczyt4_5", new Color32(214, 210, 200, 255) },
        { "szczyt4_6", new Color32(238, 238, 234, 255) },
        { "szczyt4_7", new Color32(216, 214, 208, 255) },
        { "szczyt4_8", new Color32(224, 192, 118, 255) },
        { "szczyt_30a", new Color32(206, 186, 122, 255) },
        { "szczyt_32a", new Color32(200, 182, 136, 255) },
        { "szczyt_34a", new Color32(214, 184, 110, 255) },
        { "szkola_ziel", new Color32(166, 192, 146, 255) },
        { "szpital_bialy", new Color32(226, 228, 226, 255) },
        { "szpital_brzoskwinia", new Color32(222, 178, 142, 255) },
        { "szpital_krem", new Color32(226, 216, 196, 255) },
        { "szpital_szary", new Color32(196, 198, 200, 255) },
        { "tynk_28a", new Color32(172, 186, 160, 255) },
        { "tynk_30a", new Color32(214, 182, 98, 255) },
        { "tynk_32a", new Color32(208, 168, 104, 255) },
        { "tynk_34a", new Color32(202, 186, 150, 255) },
        { "tynk_attyka", new Color32(180, 178, 172, 255) },
        { "tynk_bar", new Color32(222, 196, 120, 255) },
        { "tynk_kremowy", new Color32(222, 210, 180, 255) },
        { "tynk_paw_a", new Color32(232, 232, 228, 255) },
        { "tynk_paw_b", new Color32(226, 214, 170, 255) },
        { "tynk_szary", new Color32(196, 194, 186, 255) },
        { "willa_szara", new Color32(170, 172, 172, 255) },
        { "willa_zolta", new Color32(214, 188, 128, 255) },
        { "wysz_bez", new Color32(220, 200, 182, 255) },
        { "wysz_lawenda", new Color32(180, 180, 198, 255) },
        { "wysz_losos", new Color32(218, 166, 128, 255) },
        { "wysz_ziel", new Color32(190, 200, 140, 255) },
        { "wysz_zolty", new Color32(212, 204, 140, 255) },
    };

    // Średnie sRGB mierzone w liniowej przestrzeni, za paleta.SREDNIE.
    static readonly Dictionary<string, Color> Srednie = new Dictionary<string, Color>(StringComparer.Ordinal)
    {
        { "herringbone_pavement_03", new Color(.264f, .232f, .195f) },
        { "granite_tile", new Color(.306f, .307f, .308f) },
        { "concrete_pavers", new Color(.409f, .372f, .328f) },
        { "stone_wall_04", new Color(.436f, .403f, .371f) },
        { "rustic_stone_wall", new Color(.466f, .401f, .300f) },
        { "blue_plaster_wall", new Color(0.450f, 0.592f, 0.668f) },
        { "blue_plaster_weathered", new Color(0.530f, 0.645f, 0.626f) },
        { "medieval_wall_01", new Color(0.789f, 0.693f, 0.567f) },
        { "preconcrete_wall_001", new Color(0.715f, 0.615f, 0.516f) },
        { "red_plaster_weathered", new Color(0.583f, 0.405f, 0.320f) },
        { "rough_concrete", new Color(0.723f, 0.710f, 0.613f) },
        { "rough_plaster_03", new Color(0.568f, 0.502f, 0.439f) },
        { "rough_plaster_brick", new Color(0.473f, 0.410f, 0.304f) },
        { "rough_plaster_brick_02", new Color(0.503f, 0.424f, 0.321f) },
        { "rough_plaster_broken", new Color(0.599f, 0.494f, 0.349f) },
        { "white_rough_plaster", new Color(0.716f, 0.710f, 0.681f) },
        { "blue_metal_plate", new Color(0.161f, 0.244f, 0.300f) },
        { "brushed_concrete_04", new Color(0.409f, 0.368f, 0.327f) },
        { "concrete_wall_001", new Color(0.575f, 0.559f, 0.529f) },
        { "corrugated_iron", new Color(0.666f, 0.701f, 0.684f) },
        { "exterior_wall_cladding_03", new Color(0.677f, 0.654f, 0.607f) },
        { "grass004", new Color(0.384f, 0.431f, 0.197f) },
        // MeanSparseGrass w BraxChampionsFoundation. Tylko rezerwa murawy sportowej.
        { "sparse_grass", new Color(81f / 255f, 63f / 255f, 23f / 255f) },
        { "gravelly_sand", new Color(0.572f, 0.434f, 0.299f) },
        { "lakier_blacha", new Color(0.745f, 0.745f, 0.745f) },
        { "large_floor_tiles_02", new Color(0.461f, 0.464f, 0.451f) },
        { "leather_white", new Color(0.587f, 0.575f, 0.501f) },
        { "metal_plate", new Color(0.241f, 0.196f, 0.110f) },
        { "metal_plate_02", new Color(0.330f, 0.285f, 0.241f) },
        { "oak_wood_planks", new Color(0.636f, 0.461f, 0.328f) },
        { "painted_concrete", new Color(0.284f, 0.415f, 0.310f) },
        { "painted_concrete_02", new Color(0.336f, 0.325f, 0.300f) },
        { "painted_plaster_wall", new Color(0.670f, 0.638f, 0.626f) },
        { "plastered_wall_02", new Color(0.731f, 0.695f, 0.641f) },
        { "rusty_painted_metal", new Color(0.426f, 0.233f, 0.171f) },
        { "white_planks_clean", new Color(0.708f, 0.653f, 0.617f) },
        { "white_stucco", new Color(0.843f, 0.827f, 0.814f) },
    };

    // Dla betonu, ram i stadionu projektowe wartości RGB są wprost w nagłówku BYD2.
    // Skan samych schodów nie powinien barwić na brązowo cokołu i płyty balkonu.
    static readonly HashSet<string> Detale = new HashSet<string>(StringComparer.Ordinal)
    {
        "cokol", "cokol4", "beton_schody", "beton_balkon",
        "beton_daszek", "boisko", "ladowisko", "posadzka", "kostka_jezdnia",
        "st_maszt_bialy", "st_porecz_biala",
        "pcv", "market_elewacja", "market_rama_okna", "market_parter",
        "st_banda_biala", "st_banda_czerw", "st_banda_dmuch_b", "st_banda_tyl",
        "st_banda_zolta", "st_bramka", "st_dach", "st_front_szary",
        "st_front_tryb", "st_hol", "st_kratownica", "st_kraweznik",
        "st_krzeslo_biale", "st_krzeslo_bordo", "st_krzeslo_czerw", "st_krzeslo_nieb",
        "st_krzeslo_roz", "st_krzeslo_szare", "st_linia_startu", "st_murawa",
        "st_park_czerwony", "st_park_dab", "st_park_niebieski", "st_park_panel",
        "st_park_posadzka", "st_park_sciana", "st_park_stal", "st_park_zolty",
        "st_rama_biala", "st_tasma", "st_tynk_klub", "st_wejscie_czerw",
        "st_pawilon", "st_beton_trybuny", "st_dach_spod", "st_schody", "st_zuzel",
    };

    internal static void Detal(Material mt, string nazwa, string skan, float[] kol)
    {
        if (kol == null || kol.Length < 3 || !Detale.Contains(nazwa)) return;
        Ustaw(mt, skan, new Color(kol[0] / 255f, kol[1] / 255f, kol[2] / 255f));
    }

    static readonly HashSet<string> Rynek = new HashSet<string>(StringComparer.Ordinal)
    {
        "opaska", "mur_nabrzeza", "rr_parking", "s_ochra", "s_rozowy", "beton_opera",
    };

    internal static void DetalRynku(Material mt, string nazwa, string skan, float[] kol)
    {
        if (kol == null || kol.Length < 3 || !Rynek.Contains(nazwa)) return;
        Ustaw(mt, skan, new Color(kol[0] / 255f, kol[1] / 255f, kol[2] / 255f));
    }

    internal static bool KolorOsiedla(string nazwa, out Color c)
    {
        bool jest = Osiedle.TryGetValue(nazwa, out var rgb);
        c = rgb;
        return jest;
    }

    // Dla 0<a<1 krzywa a / (a + b * (1-a)) jest rosnąca i pozostaje
    // w 0..1. Parametr b dobieramy tak, aby środek skanu trafił w odcień fasady.
    static float Parametr(float z, float cel)
    {
        cel = Mathf.Clamp(cel, .005f, .94f);
        return z * (1f - cel) / ((1f - z) * cel);
    }

    internal static void Ustaw(Material material, string skan, Color docelowy)
    {
        if (!material || string.IsNullOrEmpty(skan) || !Srednie.TryGetValue(skan, out var sr)) return;
        if (!material.HasProperty("_R1Parametr") || !material.GetTexture("_MainTex"))
        {
            Debug.LogWarning("BRAXHORN_R1_BARWA brak skanu lub właściwości shadera " + material.name);
            return;
        }
        var a = sr.linear;
        var c = docelowy.linear;
        material.SetVector("_R1Parametr", new Vector4(Parametr(a.r, c.r), Parametr(a.g, c.g), Parametr(a.b, c.b), 0f));
        material.SetColor("_Color", Color.white);
        material.EnableKeyword("_BRAX_R1_TYNK");
        EditorUtility.SetDirty(material);
    }
}
