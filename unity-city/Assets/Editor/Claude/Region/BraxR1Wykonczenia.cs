using System;
using UnityEditor;
using UnityEngine;

// Metry skanu i rozstaw profili są niezależne. Tę samą fakturę można zastosować
// na gładzi i na panelach bez pieczenia kolejnych atlasów do aplikacji.
internal static class BraxR1Wykonczenia
{
    static float K => BraxClaudeOsiedle.K;
    internal static bool Pelny(Material m) => m && m.HasProperty("_MainTex") && m.GetTexture("_MainTex")
        && m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") && m.HasProperty("_ARM") && m.GetTexture("_ARM");

    internal static Material Skan(string nazwa, float metry, Color kolor, float szorstkosc, params string[] skany)
    {
        Material czesciowy = null;
        foreach (string skan in skany)
        {
            if (!BraxRegion.HasTexture(skan)) continue;
            try
            {
                var m = BraxRegion.Pbr(nazwa, metry * K, kolor, skan);
                if (!Pelny(m)) { if (!czesciowy) czesciowy = m; continue; }
                m.SetFloat("_BumpScale", 1.08f);
                m.SetFloat("_Roughness", szorstkosc);
                m.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(m);
                return m;
            }
            catch (Exception e) { BraxRegion.Note("R1 " + nazwa + " / " + skan + " — " + e.Message); }
        }
        var zapas = czesciowy ? czesciowy : BraxRegionMeble.Tex(nazwa, metry, kolor, szorstkosc, skany);
        if (!Pelny(zapas)) Debug.LogWarning("BRAXHORN_R1_WYKONCZENIA niepełny zestaw PBR " + nazwa + " / " + string.Join(", ", skany));
        return zapas;
    }

    internal static Material Tynk(string nazwa, Color kolor, float szorstkosc)
        => Skan(nazwa, 1.45f, kolor, szorstkosc, "white_stucco", "plastered_wall_05", "white_plaster_02");

    internal static Material Sufit(string nazwa, Color kolor, float szorstkosc, bool podwieszany = false)
    {
        var mat = Skan(nazwa, 1.20f, kolor, szorstkosc, "white_plaster_02", "white_stucco", "plastered_wall_05");
        if (podwieszany) Kasetony(mat);
        return mat;
    }

    internal static void Kasetony(Material mat, float szerokosc = .60f, float dlugosc = .60f)
    {
        if (!mat || !mat.HasProperty("_R1Modul") || !mat.GetTexture("_MainTex")) return;
        mat.SetVector("_R1Modul", new Vector4(szerokosc * K, dlugosc * K, .003f * K, .32f));
        // Wariant paneli używa tej samej korekty koloru co tynk.
        mat.DisableKeyword("_BRAX_R1_TYNK");
        mat.EnableKeyword("_BRAX_R1_MODUL");
        EditorUtility.SetDirty(mat);
    }
}
