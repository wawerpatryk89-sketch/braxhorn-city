using UnityEngine;

public static class BraxChampionsLakierSalonu
{
    static readonly int Kolor = Shader.PropertyToID("_Color");
    static readonly int KolorAtlasu = Shader.PropertyToID("_SalonKolor");
    static readonly int ZmienAtlas = Shader.PropertyToID("_SalonLakierAktywny");

    public static void Ustaw(MaterialPropertyBlock blok, Material mat, Color kolor, bool seryjny)
    {
        if (mat.IsKeywordEnabled("BRAX_SALON_LAKIER"))
        {
            blok.SetFloat(ZmienAtlas, seryjny ? 0f : 1f);
            blok.SetColor(KolorAtlasu, kolor);
        }
        else blok.SetColor(Kolor, kolor);
    }
}
