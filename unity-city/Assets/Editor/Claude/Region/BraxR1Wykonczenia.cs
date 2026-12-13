using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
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

    internal static Material Akustyczne(string nazwa, Color kolor, float szorstkosc)
    {
        // Odbarwiony splot z zachowaniem mapy normalnych i szorstkości.
        var mat = Skan(nazwa, .85f, kolor, szorstkosc, "plotno_parasol", "rough_linen", "white_stucco");
        Kasetony(mat, .60f, 1.20f);
        return mat;
    }

    // Światło i panorama pochodzą z głównej sceny także dla obiektów
    // z załadowanych sektorów. Gdy badamy sam sektor, nie znamy stanu nieba.
    static bool? PanoramaHDR(Scene scena)
    {
        Scene glowna = SceneManager.GetSceneByName("BraxhornCity");
        bool osobnySektor = scena.name.StartsWith("BraxhornCity_", StringComparison.Ordinal);
        if (!glowna.IsValid() || !glowna.isLoaded)
        {
            if (osobnySektor) return null;
            glowna = scena; // również przed pierwszym zapisem BraxhornCity.unity
        }
        foreach (var root in glowna.GetRootGameObjects())
        foreach (var obraz in root.GetComponentsInChildren<BraxObrazRejonu>(false))
            if (obraz.enabled && obraz.gameObject.activeInHierarchy && obraz.nieboHDR) return true;
        return false;
    }

    static bool PanoramaJPG(Material m, bool okno, bool fasada)
    {
        string mapa = okno || fasada ? "_NieboTex" : "_R1Panorama";
        if (!m.HasProperty(mapa) || !m.GetTexture(mapa)) return false;
        if (fasada) return true;
        string flaga = okno ? "_MaPanorame" : "_R1MaJPG";
        return m.HasProperty(flaga) && m.GetFloat(flaga) > .5f;
    }

    static bool Powierzchnia(Material m, string nazwa)
    {
        if (nazwa.Contains("led") || nazwa.Contains("opraw") || nazwa.Contains("lampa")) return false;
        if (m.IsKeywordEnabled("_BRAX_R1_MODUL") || m.IsKeywordEnabled("_BRAX_R1_TYNK")) return true;
        return nazwa.Contains("ścian") || nazwa.Contains("sciana") || nazwa.Contains("sufit") ||
            nazwa.Contains("tynk") || nazwa.Contains("strop hali") || nazwa.Contains("akustyczne") ||
            nazwa.Contains("st_pawilon") || nazwa.Contains("st_beton_trybuny") ||
            nazwa.Contains("st_dach") || nazwa.Contains("st_front_") || nazwa.Contains("st_schody") ||
            nazwa.Contains("st_park_posadzka") || nazwa.Contains("st_hol") || nazwa.Contains("st_murawa") ||
            nazwa.StartsWith("market r1 ", StringComparison.Ordinal) || nazwa.StartsWith("market_r1_", StringComparison.Ordinal);
    }

    // Kontrola po obróbce siatek i po wznowieniu. Każdy materiał liczymy raz
    // również dla rendererów składających się z wielu części.
    internal static void Sprawdz(Scene scena)
    {
        bool? hdr = PanoramaHDR(scena);
        var sprawdzone = new HashSet<Material>();
        var brak = new List<string>();
        int szklo = 0, pbr = 0, jpg = 0, pominiete = 0;
        foreach (var root in scena.GetRootGameObjects())
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        foreach (var m in renderer.sharedMaterials)
        {
            if (!m || !m.shader)
            {
                brak.Add(renderer.name + " (materiał lub shader)");
                continue;
            }
            if (!sprawdzone.Add(m)) continue;
            string nazwa = m.name.ToLowerInvariant();
            bool okno = m.shader.name == "Braxhorn/BydgoszczOkno";
            bool tafla = m.IsKeywordEnabled("_BRAX_R1_SZKLO");
            bool fasada = m.shader.name == "Braxhorn/SzkloFasady";
            if (okno || tafla || fasada)
            {
                szklo++;
                if (hdr != true)
                {
                    if (PanoramaJPG(m, okno, fasada)) jpg++;
                    else if (hdr == false) brak.Add(m.name + " (panorama HDR/JPG)");
                    else pominiete++;
                }
                if (okno && m.GetFloat("_Meble") > .5f && !m.GetTexture("_Rooms")) brak.Add(m.name + " (atlas)");
                continue;
            }
            if (!BraxCityMaterials.IsCityMaterial(m) || m.renderQueue >= 2900 || !Powierzchnia(m, nazwa)) continue;
            pbr++;
            if (!Pelny(m)) brak.Add(m.name + " (" + (!m.GetTexture("_MainTex") ? "kolor " : "") +
                (!m.GetTexture("_BumpMap") ? "normalna " : "") + (!m.GetTexture("_ARM") ? "ARM" : "") + ")");
        }
        Debug.Log("BRAXHORN_R1_WYKONCZENIA sprawdzono_PBR=" + pbr + " szyby=" + szklo + " braki=" + brak.Count +
            " HDR=" + (hdr.HasValue ? hdr.Value.ToString() : "poza_sceną") + " JPG=" + jpg + " nieustalone=" + pominiete);
        for (int i = 0; i < brak.Count; i += 16)
            Debug.LogWarning("BRAXHORN_R1_WYKONCZENIA sprawdź " + string.Join(" | ", brak.GetRange(i, Math.Min(16, brak.Count - i))));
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
