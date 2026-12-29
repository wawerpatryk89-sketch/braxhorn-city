#if BRAX_WINDOWS
using UnityEngine;

// POWALENIE (wlasciciel, 28.12.2026, 22:10: "lew moze na dwoch lapach stanac, przewrocic postac, zaczac go gryzc i wtedy juz umierasz"; 22:55: "reakcja Braxa to jest tragedia"). Wielki kot staje na zadnich lapach, Brax cofa sie
// i zaslania, kot opiera lapy o klatke i pada razem z nim. Na ziemi trwa walka: kot lapie za reke, bark, szyje i szarpie, Brax odpycha pysk, kopie i ryczy, coraz slabiej. Na razie tygrys; lew dostanie to samo.
public sealed class Powalenie : MonoBehaviour
{
    public static bool Trwa { get; private set; } enum E { Staje, Wali, Gryzie, Konczy } E e; Zwierze z; float od, nast, K, S, gryzOd = -9f, gryzIle, glosPo; int gryzien, co = -1; Vector3 kier, bok; bool pchnal, dobity, wzial; float strona = 1f;
    const int Ile = 7;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Czysto() { Trwa = false; }
    public static bool Zacznij(Zwierze z)
    {
        var g = BraxChampionsGry.Gracz; if (Trwa || !z || !z.postawa || !g || !Natura.GraczPieszo || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy || BraxSkokMM.Trwa || Mathf.Abs(g.transform.position.y - z.transform.position.y) > 1.2f * z.Skala) return false;
        var p = z.gameObject.AddComponent<Powalenie>(); p.z = z; p.S = z.Skala; p.K = g.body.height / 1.8f; p.od = Time.time; p.e = E.Staje; Trwa = true; z.KoniecLotu(); if (z.mozg != null) { if (z.mozg.dzien != null) z.mozg.dzien.Przerwij(); z.mozg.Komenda = true; } z.NaAucie = true; z.Rozkaz("Stoi", 30f, .12f); z.GlosZ("Ryk", 1f); return true;
    }
    void Nowy(E n) { e = n; od = Time.time; }
    void Bol(int a, int b, float sila) { if (Time.time < glosPo) return; glosPo = Time.time + .5f; BraxGlosy.Zagraj(BraxGlosy.Bol(Random.Range(a, b + 1)), BraxZdrowieMM.Klatka_ + Vector3.up * .3f, sila, Random.Range(.94f, 1.06f), 60f); }
    // stoi na ziemi, przodem do celu; "ile" to odleglosc od srodka tygrysa do ciala
    void Stan(Vector3 cel, float ile, float szyb, float dt, float kat = 0f)
    {
        var d = cel - z.transform.position; d.y = 0f; if (d.sqrMagnitude > .04f) kier = Vector3.Slerp(kier.sqrMagnitude < .1f ? d.normalized : kier, d.normalized, 1f - Mathf.Exp(-dt * 7f)).normalized; else if (kier.sqrMagnitude < .1f) kier = z.transform.forward; var ku = Quaternion.Euler(0f, kat, 0f) * kier; var m = cel - ku * ile; var p = Vector3.MoveTowards(z.transform.position, new Vector3(m.x, z.transform.position.y, m.z), szyb * S * dt); p.y = Mathf.Lerp(p.y, z.GruntY(p), 1f - Mathf.Exp(-dt * 14f)); z.transform.SetPositionAndRotation(p, Quaternion.RotateTowards(z.transform.rotation, Quaternion.LookRotation(ku), 420f * dt));
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime, T = Time.time - od; if (dt <= 0f) return; var g = BraxChampionsGry.Gracz; if (!z || !z.mozg_Zyje || !g || !z.postawa) { Destroy(this); return; } var po = z.postawa; var lot = BraxZdrowieMM.Lot_;
        if (e == E.Staje)
        {
            // staje, a w drugiej polowie przechyla sie na Braxa i klaedzie lapy na barkach
            if (BraxZdrowieMM.Lezy || g.championsCar) { Destroy(this); return; } BraxZdrowieMM.Zaslon(z.transform.position, dt); if (T > .18f) Bol(3, 3, .7f); po.Deba = Mathf.SmoothStep(0f, 1f, T / .42f); po.PatrzNa = g.transform.position + Vector3.up * 1.5f * K; po.Patrz = .8f; float na = Mathf.InverseLerp(.38f, .66f, T); Stan(g.transform.position, Mathf.Lerp(.48f, .12f, na) * K + .41f * z.Skala * Mathf.Clamp01(T / .42f), 6.5f, dt); g.MoveInput("0,0");
            if (T < .68f) return; if (!BraxZdrowieMM.Powal(z.transform, (kier * 2.7f + Vector3.down * .2f) * K, z.Gatunek_, 2.6f)) { Destroy(this); return; } BraxKamAtak.Zacznij(z.transform, K * .80f); BraxKamAtak.Wstrzas(.35f); glosPo = 0f; Bol(1, 1, 1f); bok = Vector3.Cross(Vector3.up, kier); Nowy(E.Wali); return;
        }
        var kl = BraxZdrowieMM.Klatka_; float sil = dobity ? 0f : Mathf.Clamp01(1.08f - gryzien / (float)Ile);
        if (e == E.Wali)
        {
            // pada razem z nim: lapy zostaja na klatce az do ziemi
            po.Deba = 1f - Mathf.SmoothStep(0f, 1f, (T - .16f) / .40f); po.PatrzNa = kl; po.Patrz = 1f; po.Przysiad = Mathf.InverseLerp(.3f, .6f, T) * .7f; Stan(kl, Mathf.Lerp(.12f * K + .41f * z.Skala, z.Przod * .74f, Mathf.InverseLerp(.12f, .55f, T)), 7f, dt); BraxZdrowieMM.Bron(po.Pysk, T > .3f ? 1f : .35f, -1); if (T > .45f && !pchnal) { pchnal = true; BraxKamAtak.Wstrzas(.6f); z.GlosZ("Lup", 1f); BraxGlosy.Zagraj(BraxGlosy.Upadek, kl, .9f); } if (T > .85f) { pchnal = false; nast = Time.time + .15f; Nowy(E.Gryzie); } return;
        }
        if (e == E.Gryzie)
        {
            if (!BraxZdrowieMM.Trzymany || !lot) { Nowy(E.Konczy); return; } po.Deba = 0f; po.OgonGora = .5f; float G = Time.time - gryzOd; bool trzyma = co >= 0 && G < gryzIle; var cel = lot.Czesc(co >= 0 ? co : 1);
            // miedzy ugryzieniami pysk cofa sie i szuka, dokad siegnac; przy ugryzieniu dopada i trzesie glowa
            if (trzyma) { float sz = Mathf.Sin(G * 21f) * Mathf.Clamp01(G * 6f) * Mathf.Clamp01((gryzIle - G) * 5f); po.PatrzNa = cel + z.transform.right * (sz * .42f * K) + Vector3.up * (Mathf.Abs(sz) * .12f * K); po.Patrz = .75f; po.SzyjaDol = Mathf.Lerp(1.05f, .72f, Mathf.Clamp01(G * 2.5f)); po.Przysiad = .85f; Stan(kl, z.Przod * .72f, 2.6f, dt, sz * 9f); BraxZdrowieMM.Bron(po.Pysk, sil, co); if (G > .12f && !wzial) { wzial = true; z.GlosZ("Kes", 1f); BraxZdrowieMM.Ugryz(cel, bok * strona + Vector3.up * .4f, 13f); BraxKamAtak.Wstrzas(.28f + .04f * gryzien); if (gryzien < Ile - 1) Bol(gryzien < 3 ? 0 : 2, gryzien < 3 ? 2 : 2, Mathf.Lerp(1f, .55f, gryzien / (float)Ile)); } return; }
            if (co >= 0) { co = -1; gryzien++; if (gryzien >= Ile) { BraxZdrowieMM.Bron(po.Pysk, 0f, -1); BraxZdrowieMM.Dobij(); dobity = true; Nowy(E.Konczy); return; } nast = Time.time + Random.Range(.28f, .60f); if (Random.value < .5f) z.GlosZ("Warczenie", 1f); }
            po.PatrzNa = kl + bok * (Mathf.Sin(Time.time * 4.3f) * .25f * K) + Vector3.up * .15f * K; po.Patrz = .8f; po.SzyjaDol = .45f; po.Przysiad = .65f; Stan(kl, z.Przod * .84f, 2.4f, dt); BraxZdrowieMM.Bron(po.Pysk, sil, -1); if (gryzien >= 3 && Time.time > glosPo + .4f && Random.value < dt * 1.4f) Bol(3, 4, .6f);
            if (Time.time < nast) return; strona = -strona; wzial = false; gryzOd = Time.time; gryzIle = Random.Range(.62f, .95f); int reka = lot.BlizszaReka(); co = gryzien == 0 || gryzien == 2 ? reka : gryzien == 1 || gryzien == 4 ? reka - 1 : gryzien == 3 ? 1 : 2; return;
        }
        // chwila z pyskiem przy ziemi, potem glowa w gore, ryk i odchodzi
        po.Przysiad = Mathf.MoveTowards(po.Przysiad, 0f, dt); po.SzyjaDol = Mathf.MoveTowards(po.SzyjaDol, 0f, dt * .8f); po.Patrz = 0f; if (T > 1.4f && !pchnal) { pchnal = true; z.GlosZ("Ryk", 1f); po.Glos("Ryk", 1.6f); } if (T > (dobity ? 4.6f : 1.2f)) Destroy(this);
    }
    void OnDisable() { Destroy(this); }
    void OnDestroy() { Trwa = false; if (BraxZdrowieMM.Trzymany && !dobity) BraxZdrowieMM.Pusc(); if (!z) return; z.NaAucie = false; if (z.postawa) { z.postawa.Deba = 0f; z.postawa.Zeruj(); } if (z.mozg != null) z.mozg.Luz(); }
}
#endif
