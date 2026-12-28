#if BRAX_WINDOWS
using UnityEngine;

// POWALENIE (wlasciciel, 28.12.2026, 22:10: "lew moze na dwoch lapach stanac, przewrocic postac, zaczac go gryzc i wtedy juz umierasz"). Wielki kot staje na zadnich lapach, opiera przednie o klatke, przewraca,
// staje nad lezacym i gryzie. Cialo Braxa od pchniecia liczy fizyka (BraxLotMM), wiec szarpie sie przy kazdym ugryzieniu i lezy na prawdziwym gruncie. Na razie tygrys; lew dostanie to samo, gdy bedzie model.
public sealed class Powalenie : MonoBehaviour
{
    public static bool Trwa { get; private set; } enum E { Staje, Wali, Gryzie, Konczy } E e; Zwierze z; float od, nast, K, S; int gryzien; Vector3 kier; bool pchnal, dobity; float strona = 1f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Czysto() { Trwa = false; }
    public static bool Zacznij(Zwierze z)
    {
        var g = BraxChampionsGry.Gracz; if (Trwa || !z || !z.postawa || !g || !Natura.GraczPieszo || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy || BraxSkokMM.Trwa || Mathf.Abs(g.transform.position.y - z.transform.position.y) > 1.2f * z.Skala) return false;
        var p = z.gameObject.AddComponent<Powalenie>(); p.z = z; p.S = z.Skala; p.K = g.body.height / 1.8f; p.od = Time.time; p.e = E.Staje; Trwa = true; z.KoniecLotu(); if (z.mozg != null) { if (z.mozg.dzien != null) z.mozg.dzien.Przerwij(); z.mozg.Komenda = true; } z.NaAucie = true; z.Rozkaz("Stoi", 30f, .12f); z.GlosZ("Ryk", 1f); return true;
    }
    void Nowy(E n) { e = n; od = Time.time; }
    // stoi na ziemi, przodem do celu; "ile" to odleglosc od piersi tygrysa do ciala
    void Stan(Vector3 cel, float ile, float szyb, float dt)
    {
        var d = cel - z.transform.position; d.y = 0f; if (d.sqrMagnitude > .04f) kier = d.normalized; else if (kier.sqrMagnitude < .1f) kier = z.transform.forward; var m = cel - kier * ile; var p = Vector3.MoveTowards(z.transform.position, new Vector3(m.x, z.transform.position.y, m.z), szyb * S * dt); p.y = Mathf.Lerp(p.y, z.GruntY(p), 1f - Mathf.Exp(-dt * 14f)); z.transform.SetPositionAndRotation(p, Quaternion.RotateTowards(z.transform.rotation, Quaternion.LookRotation(kier), 420f * dt));
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime, T = Time.time - od; if (dt <= 0f) return; var g = BraxChampionsGry.Gracz; if (!z || !z.mozg_Zyje || !g || !z.postawa) { Destroy(this); return; } var po = z.postawa;
        if (e == E.Staje)
        {
            if (BraxZdrowieMM.Lezy || g.championsCar) { Destroy(this); return; } po.Deba = Mathf.SmoothStep(0f, 1f, T / .42f); po.PatrzNa = g.transform.position + Vector3.up * 1.5f * K; po.Patrz = .8f; Stan(g.transform.position, z.Tyl * .35f + .62f * K, 5.5f, dt); g.MoveInput("0,0");
            if (T < .56f) return; if (!BraxZdrowieMM.Powal(z.transform, (kier * 5.4f + Vector3.up * 1.5f) * K, z.Gatunek_)) { Destroy(this); return; } BraxKamAtak.Zacznij(z.transform, K * .72f); BraxKamAtak.Wstrzas(.5f); z.GlosZ("Lup", 1f); Nowy(E.Wali); return;
        }
        var kl = BraxZdrowieMM.Klatka_;
        if (e == E.Wali) { po.Deba = 1f - Mathf.SmoothStep(0f, 1f, (T - .12f) / .55f); po.PatrzNa = kl; po.Patrz = 1f; Stan(kl, z.Przod * .80f, 3.6f, dt); if (T > .75f) { nast = Time.time + .25f; Nowy(E.Gryzie); } return; }
        if (e == E.Gryzie)
        {
            if (!BraxZdrowieMM.Trzymany) { Nowy(E.Konczy); return; } po.Deba = 0f; float f = Mathf.Clamp01((nast - Time.time) / .78f); po.Przysiad = .75f; po.SzyjaDol = Mathf.Lerp(1.15f, .75f, Mathf.Sin(f * Mathf.PI)); po.PatrzNa = kl + z.transform.right * (Mathf.Sin(Time.time * 17f) * .30f * K * (f > .55f ? 1f : .15f)); po.Patrz = .55f; po.OgonGora = .5f; Stan(kl, z.Przod * .80f, 2.4f, dt);
            if (Time.time < nast) return; nast = Time.time + Random.Range(.68f, .92f); gryzien++; strona = -strona; z.GlosZ("Kes", 1f); if (gryzien % 2 == 1) z.GlosZ("Warczenie", 1f); BraxZdrowieMM.Szarpnij(z.transform.right * strona + Vector3.up * .35f - kier * .25f, .30f + .09f * gryzien); BraxKamAtak.Wstrzas(.22f + .05f * gryzien); if (gryzien >= 6) { BraxZdrowieMM.Dobij(); dobity = true; Nowy(E.Konczy); } return;
        }
        // chwila z pyskiem przy ziemi, potem glowa w gore, ryk i odchodzi
        po.Przysiad = Mathf.MoveTowards(po.Przysiad, 0f, dt); po.SzyjaDol = Mathf.MoveTowards(po.SzyjaDol, 0f, dt * .8f); po.Patrz = 0f; if (T > 1.4f && !pchnal) { pchnal = true; z.GlosZ("Ryk", 1f); po.Glos("Ryk", 1.6f); } if (T > (dobity ? 4.2f : 1.2f)) Destroy(this);
    }
    void OnDisable() { Destroy(this); }
    void OnDestroy() { Trwa = false; if (BraxZdrowieMM.Trzymany && !dobity) BraxZdrowieMM.Pusc(); if (!z) return; z.NaAucie = false; if (z.postawa) { z.postawa.Deba = 0f; z.postawa.Zeruj(); } if (z.mozg != null) z.mozg.Luz(); }
}
#endif
