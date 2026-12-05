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
}
