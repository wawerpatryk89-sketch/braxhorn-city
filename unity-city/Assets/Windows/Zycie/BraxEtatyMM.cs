#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// KTOŚ JUŻ TU STOI: Monika i Ewa w swoich biurach oraz Aneta w recepcji siłowni mają w mieście własne, nagrane sceny. Gdy według planu są w pracy, widać tamte
// sceny (z ich głosem i rozmową), a poza pracą te same osoby chodzą po mieście. Nikt nie jest w dwóch miejscach naraz.
public sealed class BraxEtatyMM : MonoBehaviour
{
    BraxZycie z; float nast; readonly Dictionary<string, BraxRozmowaMM127> biura = new Dictionary<string, BraxRozmowaMM127>(); BraxFitnessRecepcja recepcja; void Awake() { z = GetComponent<BraxZycie>(); }
    static readonly (string id, string imie, string m)[] Biura = { ("monika", "Monika", "BIURO"), ("ewa", "Ewa", "BIURO_T12") };
    void Update()
    {
        if (Time.time < nast || !z || z.Gracz == null) return; nast = Time.time + .7f; if (Time.frameCount % 5 == 0 || biura.Count == 0) foreach (var q in FindObjectsByType<BraxRozmowaMM127>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.biuro) biura[q.imie] = q; if (!recepcja) recepcja = FindAnyObjectByType<BraxFitnessRecepcja>();
        foreach (var b in Biura) { var o = z.O(b.id); if (!o) continue; biura.TryGetValue(b.imie, out var s); Zamien(o, o.gdzie == b.m && !o.Idzie && o.przejeta == null, s ? s.model : null, s); } var a = z.O("aneta"); if (a) Zamien(a, a.gdzie == "SILOWNIA" && a.co == "praca_lada" && !a.Idzie && a.przejeta == null, recepcja && recepcja.aneta ? recepcja.aneta.gameObject : null, null);
    }
    void Zamien(BraxOsoba o, bool wPracy, GameObject scena, Behaviour skrypt)
    {
        if (!scena) { if (!wPracy) o.schowana = false; return; } var r = scena.GetComponentsInChildren<Renderer>(true); bool jest = r.Length > 0 && r[0].enabled; if (jest != wPracy && !(z.Widac(scena.transform.position) && z.OdlKamery(r.Length > 0 ? r[0].bounds.center : scena.transform.position) < 30f)) { foreach (var q in r) q.enabled = wPracy; if (skrypt) skrypt.enabled = wPracy; jest = wPracy; } o.schowana = wPracy && jest;
    }
}
#endif
