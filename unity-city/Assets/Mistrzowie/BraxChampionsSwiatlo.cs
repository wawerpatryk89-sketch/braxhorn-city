using UnityEngine;

// MIASTO MISTRZÓW — JEDNO ŚWIATŁO DLA CAŁEGO REJONU (właściciel 5.12: „zrób wszystko tak jak powinno być, jak to robią duże
// gry”, „ty jesteś od jakości”). Rejon miał dwa różne oświetlenia naraz:
//  - budynki, bruk, auta, meble (Braxhorn/ChampionsPBR) świeciły własnym słońcem 2,4/π (białe ściana pod słońcem 0,73) i własnym
//    niebem × 0,65 (0,27 na powierzchni do góry);
//  - piasek, trawa, morze, Brax i ludzie (shadery z prawdziwym słońcem Unity) — słońcem 1,08 (1,02) i otoczeniem 0,34;
//  piasek przy promenadzie był o 35 % jaśniejszy od bruku obok przy tym samym albedo, postać jaśniejsza od ścian.
// Teraz jedno: słońce i niebo sceny (BraxChampionsExplorer: biała powierzchnia zwrócona do słońca 1,0, niebo na powierzchni do
// góry 0,30, cienie 0,9 — w cieniu nie świeci już 33 % słońca), a ten komponent mnoży słońce i niebo ChampionsPBR tak, żeby
// dawały dokładnie to samo (globalny _ChampionsSwiatlo; przy wyłączeniu 0 = shader jak dawniej). Na słońcu 18 % szarości
// = środkowa szarość zdjęcia; cień ok. 2,9 razy ciemniejszy od słońca (było 1,8 — cienie wyblakłe); biel pod słońcem nie
// przepala się.
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class BraxChampionsSwiatlo : MonoBehaviour
{
    public float slonce = 1f, otoczenie = 1f;
    static readonly int Id = Shader.PropertyToID("_ChampionsSwiatlo");

    void OnEnable()
    {
        Shader.SetGlobalVector(Id, new Vector4(slonce, otoczenie, 0f, 0f));
        if (Application.isPlaying) Debug.Log("MISTRZOWIE_SWIATLO ChampionsPBR słońce ×" + slonce.ToString("F3") + " niebo ×" + otoczenie.ToString("F3"));
    }

    void OnDisable() { Shader.SetGlobalVector(Id, Vector4.zero); }

    // 24.12.2026 (właściciel, zdjęcie z #147: całe miasto białe): PanoramaV2.glb przyniosła osiem lamp z Blendera (1176–4273 kandeli),
    // a lampa bez wpisanego zasięgu dostaje przy wczytaniu modelu 100 000 m. Latarnia uliczna gry ma 2,6, więc każda z ośmiu oświetlała
    // całe miasto ponad tysiąc razy za mocno. Lampy zostają na swoich miejscach, z mocą i zasięgiem zwykłych lamp gry.
    // Start działa po wczytaniu całej sceny, przed jej pierwszym narysowaniem.
    void Start() { if (Application.isPlaying) Lampy(); }

    const float NajwyzszaMoc = 8f, NajdluzszyZasieg = 120f;
    static readonly (string nazwa, float moc, float zasieg)[] LampyModeli =
        { ("Kaskada", 2.2f, 14f), ("Wnętrze Sky Lounge", 1.8f, 12f), ("Taras huśtawek", 1.6f, 12f) };

    static void Lampy()
    {
        int ile = 0;
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional || l.intensity <= NajwyzszaMoc && l.range <= NajdluzszyZasieg) continue;
            float moc = 2f, zasieg = 14f;
            foreach (var w in LampyModeli) if (l.name.StartsWith(w.nazwa, System.StringComparison.Ordinal)) { moc = w.moc; zasieg = w.zasieg; break; }
            l.intensity = moc; l.range = zasieg; l.renderMode = LightRenderMode.ForceVertex; l.shadows = LightShadows.None; ile++;
        }
        Debug.Log("MISTRZOWIE_SWIATLO lampy z modeli za mocne na całe miasto, poprawione: " + ile);
    }
}
