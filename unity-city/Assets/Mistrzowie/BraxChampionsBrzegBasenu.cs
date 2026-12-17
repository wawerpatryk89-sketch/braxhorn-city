using System.Collections.Generic;
using UnityEngine;

// BRZEG BASENU: miejsce, z którego Brax skacze do wody na główkę i przez które z niej wychodzi (właściciel 7.12.2026 23:31
// "wody na główkę i wychodzenie z wody", 23:34 "O właśnie, w basenie tak samo"). Do tej pory robił to tylko przy łodziach
// (BraxChampionsWater szukał łodzi z platformą kąpielową). Brzeg basenu daje temu samemu kodowi to samo, co daje łódź:
// układ (oś +z od wody na ląd), krawędź niecki na poziomie posadzki (lip), miejsce do stanięcia za krawędzią.
// Jeden brzeg = jeden prosty bok basenu; chwyt przesuwa się wzdłuż boku za pływakiem (albo stoi przy drabince).
// Stawia je build przy każdym basenie, w którym wolno pływać (BraxChampionsBrzegiBasenow).
public sealed class BraxChampionsBrzegBasenu : MonoBehaviour
{
    public static readonly List<BraxChampionsBrzegBasenu> Wszystkie = new List<BraxChampionsBrzegBasenu>();
    public Vector3 lip;                 // w układzie brzegu: krawędź niecki na poziomie posadzki
    public float polSzer = 1f;          // pół długości boku, wzdłuż którego można wyjść / skoczyć
    public float glab = .7f;            // jak daleko za krawędzią staje po wyjściu
    public float tafla;                 // poziom wody (świat)
    public bool drabinka;
    public BraxChampionsPoolSwimVolume strefa;
    const int Maska = ~((1 << 8) | (1 << 29));

    void OnEnable() { if (!Wszystkie.Contains(this)) Wszystkie.Add(this); }
    void OnDisable() { Wszystkie.Remove(this); }

    public const float MinSkok = .6f, OdSciany = 1f, Zapas = .5f;

    /// <summary>strefa wody TEGO basenu pod punktem (baseny aquaparku mają wodę w pasach: kilka stref o jednym basinId,
    /// każda cofnięta od ścian), z zapasem w poziomie</summary>
    public BraxChampionsPoolSwimVolume Woda(Vector3 p, float zapas)
    {
        if (!strefa) return null;
        foreach (var z in BraxChampionsPodWoda.Strefy)
        {
            if (!z || !z.allowsSwimming || z.basinId != strefa.basinId || !z.waterSurface || Mathf.Abs(z.waterSurface.position.y - tafla) > .05f) continue;
            if (!z.WObrysie(p, Mathf.Min(0f,zapas-.35f))) continue;
            var o = z.Obszar;
            if (p.x >= o.min.x - zapas && p.x <= o.max.x + zapas && p.z >= o.min.z - zapas && p.z <= o.max.z + zapas) return z;
        }
        return null;
    }

    /// <summary>skok na główkę: ile z toru skoku (droga metrów w głąb basenu) mieści się w wodzie tego basenu - 1 = cały,
    /// krótszy basen = krótszy skok (nie mniej niż MinSkok), 0 = nie ma gdzie skoczyć; nad wodą na torze nic nie stoi</summary>
    public float MiejsceNaSkok(Vector3 anchor, Vector3 feet, float droga)
    {
        if (!strefa) return 0f;
        Vector3 aft = -Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, edge = transform.TransformPoint(anchor);
        float doWody = Vector3.Dot(edge - feet, aft) + .65f, wolne = doWody;
        if (!Woda(feet + aft * doWody, Zapas)) return 0f;
        while (wolne < droga + OdSciany && Woda(feet + aft * (wolne + .25f), Zapas)) wolne += .25f;
        float skala = Mathf.Min(1f, (wolne - OdSciany) / droga);
        if (skala < MinSkok) return 0f;
        Vector3 first = feet + aft * doWody, end = feet + aft * (droga * skala);
        Vector3 c = (first + end) * .5f; c.y = tafla + .95f;
        return Physics.CheckBox(c, new Vector3(.40f, .85f, Vector3.Distance(first, end) * .5f + .22f), Quaternion.LookRotation(aft), Maska, QueryTriggerInteraction.Ignore) ? 0f : skala;
    }

    /// <summary>posadzka za krawędzią, na której staje po wyjściu (w układzie brzegu)</summary>
    public bool Lad(Vector3 anchor, out Vector3 local)
    {
        local = anchor; local.z += glab;
        Vector3 p = transform.TransformPoint(local);
        if (!Physics.Raycast(p + Vector3.up * .65f, Vector3.down, out var hit, 1.3f, Maska, QueryTriggerInteraction.Ignore) || hit.normal.y < .68f) return false;
        local = transform.InverseTransformPoint(hit.point);
        return true;
    }
}
