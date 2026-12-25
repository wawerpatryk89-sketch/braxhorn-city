using UnityEngine;

// WYJŚCIE Z KAŻDEJ WODY (właściciel 25.12.2026 21:45 „Nie mogę wyjść z basenów… łapiesz się do góry, podciągasz”).
// Build stawia brzegi tylko przy prostych bokach basenów, z posadzką najwyżej 75 cm nad wodą. Tu, gdy pływak nie ma pod
// ręką takiego brzegu ani drabinki łodzi, szukamy krawędzi wokół niego w samej scenie: basen o dowolnym kształcie, murek,
// pomost, burta. Podciąganie jest to samo co przy łodzi (WaterEdge → WaterPull → Idle), tylko układ brzegu stawiany w biegu.
public static class BraxWyjscieZWody
{
    public const float Zasieg = 1.9f, NajNizej = -.06f, NajWyzej = 1.6f, Glowa = 1.95f, Krok = .1f;
    const int Maska = ~((1 << 8) | (1 << 29));
    static readonly float[] Katy = { 0, 25, -25, 50, -50, 80, -80, 115, -115, 150, -150, 180 };
    static BraxChampionsBrzegBasenu brzeg;
    static float nastepny; static bool jest; static Vector3 gdzie;

    /// <summary>brzeg w zasięgu rąk pływaka; wynik ważny 0,15 s, bo pyta o niego i podpis na ekranie, i przycisk</summary>
    public static BraxChampionsBrzegBasenu Szukaj(BraxGymPlayer gracz, float tafla)
    {
        Vector3 p = gracz.transform.position;
        if (brzeg && Time.unscaledTime < nastepny && (p - gdzie).sqrMagnitude < .04f) return jest ? brzeg : null;
        nastepny = Time.unscaledTime + .15f; gdzie = p; jest = false;
        // głowa musi być przy powierzchni; z dna basenu najpierw się wypływa
        if (p.y < tafla - 3.1f) return null;
        float naj = float.PositiveInfinity; Vector3 chwyt = default, na = default; float glab = 0f; Transform rodzic = null;
        foreach (float kat in Katy)
        {
            Vector3 k = Quaternion.Euler(0, kat, 0) * Vector3.ProjectOnPlane(gracz.transform.forward, Vector3.up).normalized;
            if (!Krawedz(new Vector3(p.x, tafla, p.z), k, gracz.body.radius, out float d, out var c, out var n, out float g, out var t)) continue;
            float koszt = d + Mathf.Abs(kat) * .008f;          // najpierw to, na co patrzy
            if (koszt >= naj) continue;
            naj = koszt; chwyt = c; na = n; glab = g; rodzic = t;
        }
        if (float.IsPositiveInfinity(naj)) return null;
        if (!brzeg)
        {
            brzeg = new GameObject("Brzeg pod ręką pływaka").AddComponent<BraxChampionsBrzegBasenu>();
            BraxChampionsBrzegBasenu.Wszystkie.Remove(brzeg);  // nie jest stałym miejscem na skok
        }
        // na łodzi brzeg płynie razem z nią
        var lodz = rodzic ? rodzic.GetComponentInParent<BraxVessel>() : null;
        brzeg.transform.SetParent(lodz ? lodz.transform : null, true);
        brzeg.transform.SetPositionAndRotation(chwyt, Quaternion.LookRotation(na));
        var s = lodz ? lodz.transform.lossyScale : Vector3.one;
        brzeg.transform.localScale = new Vector3(1f / Mathf.Max(.001f, s.x), 1f / Mathf.Max(.001f, s.y), 1f / Mathf.Max(.001f, s.z));
        brzeg.lip = Vector3.zero; brzeg.polSzer = .05f; brzeg.glab = glab; brzeg.tafla = tafla; brzeg.drabinka = false; brzeg.strefa = null;
        if (!brzeg.Lad(Vector3.zero, out _)) return null;
        jest = true; return brzeg;
    }

    static bool Krawedz(Vector3 p, Vector3 k, float promien, out float d, out Vector3 chwyt, out Vector3 na, out float glab, out Transform t)
    {
        d = glab = 0f; chwyt = na = default; t = null;
        Vector3 gora = p + Vector3.up * Glowa;
        // ściana wyższa niż zasięg rąk zamyka ten kierunek
        float wolne = Physics.Raycast(gora, k, out var mur, Zasieg + 1f, Maska, QueryTriggerInteraction.Ignore) ? mur.distance : Zasieg + 1f;
        for (float x = .1f; x <= Zasieg && x < wolne; x += Krok)
        {
            if (!Physics.Raycast(gora + k * x, Vector3.down, out var h, Glowa - NajNizej, Maska, QueryTriggerInteraction.Ignore)) continue;   // dalej woda
            if (h.point.y > p.y + NajWyzej || h.normal.y < .68f) return false;
            // dokładne miejsce krawędzi
            float a = x - Krok, b = x;
            for (int i = 0; i < 4; i++)
            {
                float m = (a + b) * .5f;
                if (Physics.Raycast(gora + k * m, Vector3.down, out var hm, Glowa - NajNizej, Maska, QueryTriggerInteraction.Ignore)) { b = m; h = hm; } else a = m;
            }
            d = b; t = h.collider.transform; chwyt = h.point; na = k;
            // prostopadle do ścianki basenu, nie na ukos
            Vector3 podKrawedzia = new Vector3(p.x, h.point.y - .06f, p.z);
            if (Physics.Raycast(podKrawedzia, k, out var bok, b + .4f, Maska, QueryTriggerInteraction.Ignore) && Mathf.Abs(bok.normal.y) < .5f)
            {
                Vector3 n = -Vector3.ProjectOnPlane(bok.normal, Vector3.up).normalized;
                if (Vector3.Dot(n, k) > .35f) na = n;
            }
            // miejsce do stania: równa posadzka i nic na wysokości ciała
            foreach (float g in new[] { .7f, .55f, .9f, .42f })
            {
                Vector3 s = chwyt + na * g;
                if (!Physics.Raycast(s + Vector3.up * .5f, Vector3.down, out var pod, .8f, Maska, QueryTriggerInteraction.Ignore) || pod.normal.y < .68f || Mathf.Abs(pod.point.y - chwyt.y) > .28f) continue;
                Vector3 dol = pod.point + Vector3.up * (promien + .1f);
                if (Physics.CheckCapsule(dol, pod.point + Vector3.up * (2.2f - promien), promien * .85f, Maska, QueryTriggerInteraction.Ignore)) continue;
                glab = g; return true;
            }
            return false;
        }
        return false;
    }
}
