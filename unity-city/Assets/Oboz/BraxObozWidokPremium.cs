using UnityEngine;

// Nowy wygląd obozu z Blendera. Zastąpione bryły gasną przy starcie sceny, a nie w zapisanej scenie: kontrole budowy,
// kolizje, kotwice i miejsca ćwiczeń dalej mierzą te same obiekty co wcześniej.
[DefaultExecutionOrder(-6000)]
public sealed class BraxObozWidokPremium : MonoBehaviour
{
    public Renderer[] zastapione = new Renderer[0];
    public Texture2D mapaSwiatla; public Vector4 mapaZakres;
    static readonly int Zmierzch = Shader.PropertyToID("_ObozZmierzch"), Wnetrza = Shader.PropertyToID("_ObozWnetrza"),
        Mapa = Shader.PropertyToID("_ObozMapaSwiatla"), Zakres = Shader.PropertyToID("_ObozMapaZakres"), Moc = Shader.PropertyToID("_ObozMapaMoc");
    void Awake()
    {
        Shader.SetGlobalFloat(Zmierzch, 0f); Shader.SetGlobalFloat(Wnetrza, 1f); // dalej steruje BraxObozPoraDnia
        Swiatla(); Pokaz(true);
    }
    // Kręgi światła lamp na kostce, asfalcie i bieżni — ta sama mapa, którą ma trawnik.
    public void Swiatla()
    {
        if (mapaSwiatla) Shader.SetGlobalTexture(Mapa, mapaSwiatla);
        Shader.SetGlobalVector(Zakres, mapaZakres); Shader.SetGlobalFloat(Moc, mapaSwiatla ? 1f : 0f);
    }
    public void Pokaz(bool nowy) { foreach (var r in zastapione) if (r) r.enabled = !nowy; }
}
