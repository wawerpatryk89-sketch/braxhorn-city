using UnityEngine;

// Nowy wygląd obozu z Blendera. Zastąpione bryły gasną przy starcie sceny, a nie w zapisanej scenie: kontrole budowy,
// kolizje, kotwice i miejsca ćwiczeń dalej mierzą te same obiekty co wcześniej.
[DefaultExecutionOrder(-6000)]
public sealed class BraxObozWidokPremium : MonoBehaviour
{
    public Renderer[] zastapione = new Renderer[0];
    static readonly int Zmierzch = Shader.PropertyToID("_ObozZmierzch"), Wnetrza = Shader.PropertyToID("_ObozWnetrza");
    void Awake()
    {
        Shader.SetGlobalFloat(Zmierzch, 0f); Shader.SetGlobalFloat(Wnetrza, 1f); // dalej steruje BraxObozPoraDnia
        Pokaz(true);
    }
    public void Pokaz(bool nowy) { foreach (var r in zastapione) if (r) r.enabled = !nowy; }
}
