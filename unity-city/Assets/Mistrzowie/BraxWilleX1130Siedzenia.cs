// Opcja dla wykonawcy. Do katalogu runtime gry z referencjami do
// BraxGymPlayer, BraxSeat oraz obu komponentów Braxhorn.Coast.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Braxhorn.Coast;
using Sesja = Braxhorn.Coast.BraxhornHome.Use;

[DisallowMultipleComponent]
public sealed class BraxWilleX1130Siedzenia : MonoBehaviour, IBraxhornHomeActions
{
    // Dalsze rodzaje akcji (prysznic, leżaki ze skośnym oparciem itp.)
    // może obsłużyć komponent gry implementujący IBraxhornHomeActions.
    public MonoBehaviour pozostaleAkcje;
    readonly Dictionary<Sesja, BraxSeat> miejsca = new Dictionary<Sesja, BraxSeat>();
    readonly Dictionary<Sesja, MonoBehaviour> inne = new Dictionary<Sesja, MonoBehaviour>();

    static bool Miejsce(Sesja s)
    {
        return s.point.kind == "Sofa" || s.point.kind == "Chair"
            || (s.point.kind == "Sleep" && s.point.id == "Bed");
    }

    public bool TryBegin(Sesja s)
    {
        if (s == null || !s.home || !s.player || !isActiveAndEnabled) return false;
        if (s.point.kind == "TV" || s.point.kind == "Music") return false;
        if (!Miejsce(s))
        {
            var dalej = pozostaleAkcje;
            if (!dalej || !dalej.isActiveAndEnabled || dalej == this || !(dalej is IBraxhornHomeActions)) return false;
            inne.Add(s, dalej);
            bool przyjeto = false;
            try { przyjeto = ((IBraxhornHomeActions)dalej).TryBegin(s); return przyjeto; }
            finally { if (!przyjeto) inne.Remove(s); }
        }

        var p = s.player.GetComponent<BraxGymPlayer>();
        if (!p || !p.isActiveAndEnabled || !p.ready || p.Wstrzymany || p.Martwy || p.Swimming ||
            p.seat || p.vessel || p.championsCar || (p.waterMotion && p.waterMotion.Busy) ||
            BraxChampionsStanowisko.Aktywne || !p.body || !p.body.enabled || !p.clips || !p.visual ||
            p.clips["Idle"] == null || !BraxPose.Get(p).Ready) return false;
        // BraxSeat.Nearest rozpoznaje miejsca w poziomie bez filtra piętra.
        // Tworzymy tylko zajęty punkt po sprawdzeniu wysokości w BraxhornHome.
        var g = new GameObject("X1130 | " + s.point.id);
        g.transform.SetParent(s.home.transform, false);
        g.transform.SetPositionAndRotation(s.Anchor, s.Facing);
        var seat = g.AddComponent<BraxSeat>();
        seat.label = s.point.label;
        seat.lie = s.point.kind == "Sleep";
        seat.surfaceY = s.Anchor.y;
        bool ok = false;
        try
        {
            seat.Use(p);
            if (p.seat != seat || !seat.Occupied) return false;
            miejsca.Add(s, seat);
            StartCoroutine(Pilnuj(s, p, seat));
            ok = true;
            return true;
        }
        finally
        {
            if (!ok) { miejsca.Remove(s); Zwolnij(s, seat); }
        }
    }

    IEnumerator Pilnuj(Sesja s, BraxGymPlayer p, BraxSeat seat)
    {
        // AKCJA, ruch lub reset w oryginalnym kontrolerze wywołuje Leave().
        while (miejsca.ContainsKey(s) && s.home && p && p.isActiveAndEnabled &&
               seat && seat.isActiveAndEnabled && p.seat == seat && seat.Occupied)
            yield return null;
        if (miejsca.ContainsKey(s)) Zamknij(s, !p || !p.isActiveAndEnabled);
    }

    public bool TryAction(Sesja s, string akcja)
    {
        if (s == null) return false;
        if (miejsca.ContainsKey(s)) return akcja == "Wstan" && s.home && s.home.Exit(s.player);
        MonoBehaviour dalej;
        return inne.TryGetValue(s, out dalej) && dalej && dalej.isActiveAndEnabled &&
            ((IBraxhornHomeActions)dalej).TryAction(s, akcja);
    }

    public void End(Sesja s, bool anulowano)
    {
        if (s == null) return;
        BraxSeat seat;
        if (miejsca.TryGetValue(s, out seat))
        {
            miejsca.Remove(s);
            Zwolnij(s, seat);
            return;
        }
        MonoBehaviour dalej;
        if (inne.TryGetValue(s, out dalej))
        {
            inne.Remove(s);
            if (dalej) ((IBraxhornHomeActions)dalej).End(s, anulowano);
        }
    }

    static void Zwolnij(Sesja s, BraxSeat seat)
    {
        if (!seat) return;
        try
        {
            var p = s.player ? s.player.GetComponent<BraxGymPlayer>() : null;
            if (p && p.seat == seat) seat.Leave();
        }
        finally
        {
            seat.enabled = false;
            Destroy(seat.gameObject);
        }
    }

    void Zamknij(Sesja s, bool anulowano)
    {
        Sesja obecna;
        if (s.home && s.player && s.home.TryGetUse(s.player, out obecna) && obecna == s)
        {
            if (anulowano) s.home.Cancel(s.player);
            else s.home.Exit(s.player);
        }
        else End(s, true);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        foreach (var s in new List<Sesja>(miejsca.Keys)) Zamknij(s, true);
        foreach (var s in new List<Sesja>(inne.Keys)) Zamknij(s, true);
    }
}
