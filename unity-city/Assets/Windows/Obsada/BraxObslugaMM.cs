#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// OBSŁUGA GALERII (właściciel 23.12.2026: „do wszystkich sklepów pracowników odpowiednio z mimiką i rozmową”). Gdy gracz podchodzi do lady, pracownik
// patrzy mu w oczy, uśmiecha się i wita. Rozmowa jest pod tym samym klawiszem co z każdym mieszkańcem (BraxEkipaMM). Po pracy ci sami ludzie są na mieście.
[DefaultExecutionOrder(-40), DisallowMultipleComponent]
public sealed class BraxObslugaMM : MonoBehaviour
{
    BraxZycie z; float co; readonly Dictionary<BraxOsoba, float> witany = new Dictionary<BraxOsoba, float>(); readonly HashSet<BraxOsoba> patrza = new HashSet<BraxOsoba>();
    public static bool Pracuje(BraxOsoba o) => o && o.rola == "pracownik" && o.co.StartsWith("praca");
    public static BraxTwarz Twarz(BraxOsoba o) => o && o.cialo ? o.cialo.GetComponent<BraxTwarz>() : null;
    /// <summary>odpowiedź z branży sklepu i mina do niej</summary>
    public static float Odpowiedz(BraxOsoba o, string kategoria, BraxTwarz.Mina mina, float sekund = 3.5f) { var t = Twarz(o); if (t) t.Pokaz(mina, sekund); return o.Powiedz(BraxGlosy.Ma(kategoria) ? kategoria : "obsluga"); }
    void Awake() { z = GetComponent<BraxZycie>(); }
    void Start() { foreach (var o in z.osoby) if (o && (o.rola == "pracownik" || o.stPraca >= 0) && !o.GetComponent<BraxWRekach>()) o.gameObject.AddComponent<BraxWRekach>(); }
    void Update()
    {
        co -= Time.deltaTime; if (co > 0f || !z || z.osoby == null) return; co = .25f; var g = BraxChampionsGry.Gracz; if (!g || g.championsCar || !z.Kamera) return; float K = z.K; var p = g.transform.position; var oczy = p + Vector3.up * 1.62f * K;
        foreach (var o in z.osoby)
        {
            if (!o || o.rola != "pracownik" || !o.Widoczna || !o.cialo) continue; var d = o.transform.position - p; bool blisko = Mathf.Abs(d.y) < 1.5f * K && new Vector2(d.x, d.z).sqrMagnitude < 4.2f * 4.2f * K * K && o.przejeta == null && !o.Idzie && !o.para;
            if (blisko) { o.cialo.patrz = oczy; o.cialo.maPatrzec = true; patrza.Add(o); } else if (patrza.Remove(o) && !o.para) o.cialo.maPatrzec = false;
            if (!blisko || !Pracuje(o) || o.stan != BraxOsoba.Stan.Zajeta || d.sqrMagnitude > 3.3f * 3.3f * K * K || o.Mowi) continue; if (witany.TryGetValue(o, out float t) && Time.time < t) continue;
            witany[o] = Time.time + 120f; o.cialo.Graj(o.co == "praca_kasa" ? "WitaKlienta" : "WitaSklep", .35f, 1f, true); o.Zmiana = 3.2f; Odpowiedz(o, "sklep_wita", BraxTwarz.Mina.Radosc, 3f); o.kwestiaZa = 45f; break;
        }
    }
}
#endif
