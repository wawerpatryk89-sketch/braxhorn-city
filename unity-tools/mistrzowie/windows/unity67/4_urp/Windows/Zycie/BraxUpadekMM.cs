#if BRAX_WINDOWS
using UnityEngine;

// UPADEK ZE SKAŁY (właściciel 28.12.2026, 21:44: „gdzie spada z tego, to wiadomo, się turla”). Gdy Brax spada z wysoka na ziemię albo stok, ciało przejmuje fizyka (BraxLotMM): uderza, koziołkuje w dół zbocza,
// zatrzymuje się dopiero tam, gdzie jest płasko, leży chwilę i wstaje swoim nagranym ruchem. Obrażenia zależą od siły uderzenia. Skok do wody zostaje skokiem. Działa na wyspie.
[DefaultExecutionOrder(5320)]
public sealed class BraxUpadekMM : MonoBehaviour
{
    static BraxUpadekMM j; public static bool Trwa => j && j.stan != 0; public static string Opis = "nie było upadku";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { j = null; Opis = "nie było upadku"; var o = new GameObject("BRAXHORN upadek"); DontDestroyOnLoad(o); j = o.AddComponent<BraxUpadekMM>(); }
    int stan; /* 1 leci i się turla, 2 leży, 3 wstaje */ float t, bylaV, spokoj, moc; BraxGymPlayer g; BraxCialo c; BraxLotMM lot; float K; bool smierc; readonly RaycastHit[] tr = new RaycastHit[12];

    bool Grunt(Vector3 p, Vector3 k, float ile, out RaycastHit w)
    {
        w = default; float naj = ile; bool jest = false; int n = Physics.RaycastNonAlloc(p, k, tr, ile, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var h = tr[i]; if (h.distance > naj || h.rigidbody || h.collider is CharacterController || g && h.transform.IsChildOf(g.transform)) continue; naj = h.distance; w = h; jest = true; } return jest;
    }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; if (stan != 0) { Dalej(dt); return; }
        g = BraxChampionsGry.Gracz; if (!g || !BraxWyspaGra.NaWyspie || g.Martwy || g.championsCar || g.vessel || g.Swimming || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy || BraxWalkaMM.Aktywna || BraxWejscieMM.Trwa) return;
        float v = Mathf.Max(-g.PionMM, BraxSkokMM.SpadV); if (v < 7f || g.body.enabled && g.body.isGrounded) return; var p = g.transform.position; if (!Grunt(p + Vector3.up * .6f, Vector3.down, .6f + v * .07f + .35f, out var h)) return;
        if (BraxWyspaGra.Woda(h.point, out float ta) && ta - h.point.y > 1.1f) return; bool stok = h.normal.y < .74f; if (v < (stok ? 8.5f : 11.5f)) return; Zacznij(v, h);
    }
    void Zacznij(float v, RaycastHit h)
    {
        c = g.GetComponent<BraxCialo>(); if (!c) c = g.GetComponentInChildren<BraxCialo>(true); if (!c || !c.gotowe) return; K = g.body.height / 1.8f; BraxSkokMM.Porzuc(); var przod = g.transform.forward * Mathf.Max(1.6f, g.PredkoscMM); var ped = przod + Vector3.down * v; if (h.normal.y < .74f) ped += Vector3.ProjectOnPlane(Vector3.down, h.normal).normalized * 2.5f;
        c.enabled = true; if (c.Ruch == null) c.PrzejmijPoze(); c.PrzejmijPoze(); if (g.body.enabled) g.body.enabled = false; g.MoveInput("0,0"); lot = BraxLotMM.Rzuc(c, g.transform, ped, g.transform.right * 4.5f, K); if (!lot) { g.body.enabled = true; c.enabled = false; return; }
        lot.trzymaj = true; lot.stoki = true; stan = 1; t = spokoj = 0f; bylaV = ped.magnitude; moc = v; smierc = false; lagodnie = false; Opis = "spadł z prędkością " + v.ToString("F1") + ", stok " + (h.normal.y < .74f); Uderz(v, true);
    }
    /// <summary>wyrzucony z auta (29.12.2026, 00:25): to samo koziołkowanie i wstawanie co po upadku ze skały, ale sam lot nie zabija</summary>
    public static bool Wyrzuc(BraxGymPlayer kto, Vector3 v, Collider auto)
    {
        if (!j || !kto || j.stan != 0 || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy) return false; j.g = kto; j.c = kto.GetComponent<BraxCialo>(); if (!j.c) j.c = kto.GetComponentInChildren<BraxCialo>(true); var c = j.c; if (!c || !c.gotowe) return false; j.K = kto.body.height / 1.8f; BraxSkokMM.Porzuc(); c.enabled = true; if (c.Ruch == null) c.PrzejmijPoze(); c.PrzejmijPoze();
        if (kto.body.enabled) kto.body.enabled = false; kto.MoveInput("0,0"); j.lot = BraxLotMM.Rzuc(c, kto.transform, v, kto.transform.right * 5.5f + Vector3.up * 2f, j.K, default, 0f, auto); if (!j.lot) { kto.body.enabled = true; c.enabled = false; return false; } j.lot.trzymaj = true; j.lot.stoki = true; j.stan = 1; j.t = j.spokoj = 0f; j.bylaV = v.magnitude; j.moc = 13f; j.smierc = false; j.lagodnie = true; Opis = "wypadł z auta z prędkością " + v.magnitude.ToString("F1"); return true;
    }
    bool lagodnie;
    void Uderz(float v, bool pierwszy)
    {
        if (lagodnie) { var q = BraxLot(); BraxGlosy.Zagraj(BraxGlosy.Upadek, q, Mathf.Clamp01(.35f + v * .04f)); if (v > 9f) BraxGlosy.Zagraj(BraxGlosy.Cios, q, .7f); BraxKamAtak.Wstrzas(Mathf.Clamp(v * .04f, .12f, .8f)); if (BraxZdrowieMM.Hp > 42f) BraxZdrowieMM.Potluczony(Mathf.Min(BraxZdrowieMM.Hp - 40f, Mathf.Lerp(3f, 26f, Mathf.InverseLerp(4f, 18f, v)))); return; }
        float ile = pierwszy ? Mathf.Lerp(5f, 78f, Mathf.InverseLerp(9f, 27f, v)) : Mathf.Lerp(1f, 14f, Mathf.InverseLerp(5f, 16f, v)); var p = BraxLot(); BraxGlosy.Zagraj(BraxGlosy.Upadek, p, Mathf.Clamp01(.35f + v * .04f)); if (v > 9f) BraxGlosy.Zagraj(BraxGlosy.Cios, p, .7f); BraxKamAtak.Wstrzas(Mathf.Clamp(v * .04f, .12f, .8f)); if (!smierc && BraxZdrowieMM.Upadl(ile, lot)) smierc = true;
    }
    Vector3 BraxLot() => lot ? lot.Miednica : g ? g.transform.position : Vector3.zero;
    void Dalej(float dt)
    {
        t += dt; if (!g || !c || g.championsCar || g.vessel || g.Martwy) { Koniec(); return; } g.MoveInput("0,0"); g.PionMM = 0f; g.PredkoscMM = 0f;
        if (stan == 1)
        {
            var v = lot.Predkosc; float m = v.magnitude; if (bylaV - m > 3.6f && t > .12f) Uderz(bylaV - m, false); bylaV = m; spokoj = m < .55f * K ? spokoj + dt : 0f;
            // wpadł do wody: dalej pływa
            var q = BraxLot(); if (BraxWyspaGra.Woda(q, out float ta) && ta > q.y + .15f && !Grunt(q, Vector3.down, 1.2f, out _)) { Koniec(); return; }
            if (smierc) { if (t > .3f && BraxZdrowieMM.Zyje) { stan = 0; lot = null; } return; }      // dalej prowadzi go zdrowie: ściemnienie i ratownicy
            if (spokoj > .5f || t > 14f) { stan = 2; t = 0f; } return;
        }
        if (stan == 2) { if (t > .5f + Mathf.InverseLerp(9f, 24f, moc) * 1.4f) Wstan(); return; }
        if (c.Koniec || t > 3.2f) Koniec();
    }
    // wstawanie: korzeń przechodzi pod biodra i obraca się tak, żeby głowa została tam, gdzie leżała (tak samo jak w walce)
    void Wstan()
    {
        lot.Skoncz(); lot = null; float k = c.KierunekLezenia(); var b = c.Biodra; var t0 = g.transform; var r = BraxRuchy.R("WstajeZ"); if (r == null) { Koniec(); return; } float s = c.Skala, y0 = t0.eulerAngles.y, nowy = k + 180f; Vector3 h0 = r.h[0] * c.biodraY; var q = Quaternion.Euler(0f, nowy, 0f); var p = b - q * new Vector3(h0.x, 0f, h0.z) * s; p.y = Grunt(b + Vector3.up * .5f * K, Vector3.down, 4f * K, out var h) ? h.point.y : t0.position.y; t0.SetPositionAndRotation(p, q);
        c.PrzejmijKorzen(Mathf.DeltaAngle(y0, nowy), new Vector3(h0.x, 0f, h0.z) / c.biodraY); c.Graj("WstajeZ", .55f, 1.25f, true); stan = 3; t = 0f;
    }
    void Koniec() { if (lot) lot.Skoncz(); lot = null; stan = 0; if (c) c.enabled = false; if (g) { if (g.visual) g.visual.localRotation = Quaternion.identity; if (g.body && !g.Martwy && !g.championsCar && !g.vessel) g.body.enabled = true; g.PionMM = -2f; } }
}
#endif
