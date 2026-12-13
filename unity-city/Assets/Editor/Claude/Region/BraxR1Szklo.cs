using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Materiały R1 korzystają z tego samego zdjęcia 360° co horyzont miasta.
// Wyłącznie gładkie tafle. Oznakowanie, folie, lustra i ramy mają własne materiały.
internal static class BraxR1Szklo
{
    const string Tryb = "_BRAX_R1_SZKLO";

    internal static bool Przezroczyste(string n) =>
        n == "gd_szyba" || n == "market_szyba" || n == "mk_szyba" ||
        n == "sor_szyba" || n == "st_szklo" || n == "szyba_wiata" ||
        n == "d76_szyba" || n == "gb_szklo_zadaszenie" || n == "mo_szyba_lodziarnia";

    internal static bool Powlekane(string n) =>
        n == "market_szklo" || n == "szyba_drzwi" || n == "szyba_piwnica" ||
        n == "sor_szyba_pas" || n == "gb_szklo" || n == "sp_czarne_szklo" || n == "sp_szklo_hotel";

    internal static Material Ustaw(Material m, bool przezroczyste, bool bryla = false, bool mieszane = false)
    {
        if (!m || !m.shader || m.shader.name != "Braxhorn/CityStaticPBR" || !m.HasProperty("_R1Panorama")) return m;
        // Materiały powstają przed przypisaniem globalnego HDR. JPG jest
        // niezależnym zapasem, jego brak nie może wyłączać odbić ani transmisji.
        var cull = bryla ? CullMode.Back : CullMode.Off;
        if (m.IsKeywordEnabled(Tryb) && (m.GetFloat("_Transparent") > .5f) == przezroczyste &&
            (m.GetFloat("_R1Bryly") > .5f) == mieszane && (!przezroczyste || m.GetFloat("_Cull") == (float)cull) &&
            m.GetTexture("_R1Panorama") && m.GetFloat("_R1MaJPG") > .5f) return m;
        var tlo = BraxRegion.TeksturaRaz(BraxRegionHoryzont.PanoramaMiasta);
        m.SetTexture("_R1Panorama", tlo);
        m.SetFloat("_R1MaJPG", tlo ? 1f : 0f);
        m.SetFloat("_R1Obrot", -Mathf.PI * .5f);
        m.SetFloat("_R1Bryly", mieszane ? 1f : 0f);
        m.DisableKeyword("_BRAX_R1_TYNK");
        m.EnableKeyword(Tryb);
        m.SetFloat("_Transparent", przezroczyste ? 1f : 0f);
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.One);
        m.SetFloat("_DstBlend", (float)(przezroczyste ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
        m.SetFloat("_ZWrite", przezroczyste ? 0f : 1f);
        if (przezroczyste) m.SetFloat("_Cull", (float)cull);
        m.renderQueue = (int)(przezroczyste ? RenderQueue.Transparent : RenderQueue.Geometry);
        m.SetOverrideTag("RenderType", przezroczyste ? "Transparent" : "Opaque");
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static void OknoUlicy(Material m)
    {
        var tlo = BraxRegion.TeksturaRaz(BraxRegionHoryzont.PanoramaMiasta);
        if (tlo) m.SetTexture("_NieboTex", tlo);
        m.SetFloat("_MaPanorame", tlo ? 1f : 0f);
        m.SetFloat("_NieboObrot", -Mathf.PI * .5f);
        m.SetFloat("_Ulica", 1f);
        m.SetFloat("_RoomLight", .48f);
        m.SetFloat("_Firanki", 0f);
    }
}
