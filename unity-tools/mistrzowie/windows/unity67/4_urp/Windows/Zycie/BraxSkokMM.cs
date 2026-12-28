#if BRAX_WINDOWS
using UnityEngine;

// SKOK W BIEGU I PRZESKAKIWANIE PRZESZKÓD W CAŁEJ GRZE (właściciel 28.12.2026, 18:33 i 19:00: „albo przeskakujesz normalnie w biegu, albo ręką się zapierasz i ciało przerzucasz”).
// Ruchy to jego nagrania Jump (1) i Jump (2): wybicie z jednej nogi, lot, lądowanie i dalszy bieg. Gra mierzy przeszkodę przed nim (wysokość, głębokość, co jest za nią) i dobiera sposób:
// nic albo niska → zwykły skok w biegu; do pasa → wysoki skok; wyższa → ręka na wierzchu, nogi bokiem; za szeroka → wskakuje na nią i biegnie dalej.
[DefaultExecutionOrder(5310)]
public sealed class BraxSkokMM : MonoBehaviour
{
    static BraxSkokMM j; public static bool Trwa => j && j.stan != 0; public static float SpadV => j && j.stan == 3 ? j.spadV : 0f; public static void Porzuc() { if (j && j.stan != 0) { j.stan = 0; j.zapisana = false; } } public static string Opis = "nie było skoku";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Czysto() { j = null; Opis = "nie było skoku"; }
    BraxGymPlayer g; BraxCialo c; int stan; /* 1 dobieg, 2 lot, 3 spada, 4 wyjście */ float t, v, od, extra, y0, yL, T, wzl, lad, katReki, dobieg; bool reka, lewa, daleki; Vector3 kier, chwyt, start; float K, spadV; readonly RaycastHit[] tr = new RaycastHit[16];
    Quaternion[] poza; Vector3 bio; float wyj; bool zapisana;
    static bool Bryla(RaycastHit h, Transform ja) => h.collider && !h.transform.IsChildOf(ja) && !(h.collider is CharacterController) && !h.collider.isTrigger && h.collider.gameObject.layer != 8 && h.collider.gameObject.layer != 29;
    bool Promien(Vector3 a, Vector3 k, float ile, out RaycastHit w) { w = default; float naj = ile; bool jest = false; int n = Physics.RaycastNonAlloc(a, k, tr, ile, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (tr[i].distance <= naj && Bryla(tr[i], g.transform)) { naj = tr[i].distance; w = tr[i]; jest = true; } return jest; }
    bool Dol(Vector3 p, float zGory, float ile, out float y) { bool q = Promien(p + Vector3.up * zGory, Vector3.down, zGory + ile, out var h); y = q ? h.point.y : p.y - ile; return q; }

    /// <summary>gracz nacisnął skok w biegu; true, gdy ten skok przejmuje ruch</summary>
    public static bool Sprobuj(BraxGymPlayer g, float speed)
    {
        if (!g || speed < 2.4f || j && j.stan > 0 && j.stan < 4 || BraxWalkaMM.Aktywna || BraxWejscieMM.Trwa || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy) return false; if (!j) { var o = new GameObject("BRAXHORN skok"); DontDestroyOnLoad(o); j = o.AddComponent<BraxSkokMM>(); }
        j.g = g; j.c = g.GetComponent<BraxCialo>(); if (!j.c) j.c = g.GetComponentInChildren<BraxCialo>(true); if (!j.c || !j.c.gotowe) { Opis = "Brax nie ma ciała do ruchów"; return false; } if ( BraxRuchy.R("SkokBieg") == null || BraxRuchy.R("SkokDaleki") == null) return false; j.K = g.body.height / 1.8f; return j.Zmierz(speed);
    }
    bool Zmierz(float speed)
    {
        kier = g.transform.forward; kier.y = 0f; kier.Normalize(); var p = g.transform.position; y0 = p.y; v = Mathf.Max(speed, 3.6f); extra = 0f; reka = false; dobieg = 0f; katReki = 0f; daleki = speed > 4.4f; T = 0f; string co = "wolna droga";
        // najbliższa ściana przeszkody: promienie od łydki do piersi
        float d = 99f; for (int i = 0; i < 5; i++) if (Promien(p + Vector3.up * (.28f + i * .26f) * K, kier, 3.4f * K, out var h) && h.normal.y < .62f && h.distance < d) d = h.distance;
        // obły głaz, kłoda i kopczyk nie mają pionowej ściany, więc promień z przodu ich nie widział („wolna droga” przy głazach 0,42 i 0,90 m): drugi pomiar idzie z góry, po profilu terenu
        { float s0 = 0f; if (Dol(p + kier * .35f * K, 1.6f * K, 1.6f * K, out float yb)) s0 = Mathf.Clamp((yb - y0) / (.35f * K), -.9f, .9f); float pop = y0; for (float x = .35f * K; x < 3.4f * K && x < d; x += .12f * K) { if (!Dol(p + kier * x, 2.4f * K, 2.4f * K, out float y)) break; if (y - (y0 + s0 * x) > .27f * K && y - y0 > .24f * K && y - pop > .035f * K) { d = Mathf.Min(d, Mathf.Max(.2f * K, x - .10f * K)); break; } pop = y; } }
        float dal = d + 9f; if (d < 90f)
        {
            float szcz = 0f; dal = d; bool koniec = false; for (float x = .06f; x < 2.9f * K; x += .16f * K) { if (!Dol(p + kier * (d + x), 2.6f * K, 2.6f * K, out float y)) { koniec = true; break; } float w = (y - y0) / K; if (w > szcz) szcz = w; if (x > .2f * K && w < Mathf.Max(.30f, szcz * .45f)) { koniec = true; break; } dal = d + x; }
            float gl = (dal - d) / K; if (szcz > 1.42f) return false;      // za wysoka: zwykły skok w miejscu
            Promien(p + kier * (d - .1f) + Vector3.up * (szcz + .35f) * K, kier, 1.6f * K, out var nad); if (nad.collider) return false;      // coś wisi nad przeszkodą
            if (szcz > .16f)
            {
                daleki = szcz > .34f || gl > .55f; bool wskok = !koniec || gl > 1.55f; if (wskok && szcz > 1.12f) return false; reka = szcz > .62f && szcz < 1.42f;
                if (wskok) { dal = d + .75f * K; co = "wskakuje na " + szcz.ToString("F2") + " m"; } else co = (reka ? "z ręką przez " : "przez ") + szcz.ToString("F2") + " m, głęboką " + gl.ToString("F2") + " m"; var r = BraxRuchy.R(daleki ? "SkokDaleki" : "SkokBieg"); float ma = 0f; foreach (var q in r.stopa) ma = Mathf.Max(ma, q); extra = Mathf.Max(0f, (reka ? szcz * .80f : szcz + .10f) * K - ma * c.biodraY * c.Skala);
                if (reka) { Dol(p + kier * (d + .22f * K), 2.6f * K, 2.6f * K, out float gy); chwyt = new Vector3(0f, gy + .04f * K, 0f) + new Vector3(p.x, 0f, p.z) + kier * (d + .22f * K); lewa = Random.value < .5f; katReki = 27f; }
            }
            else d = 99f;
        }
        string kl = daleki ? "SkokDaleki" : "SkokBieg"; float cz = BraxRuchy.R(kl).Czas; T = daleki ? cz * 1.06f : cz * 1.08f; wzl = (daleki ? .07f : .10f) / cz * T; lad = (daleki ? .60f : .40f) / cz * T; if (extra > .25f * K) { float r = 1f + Mathf.Min(.28f, extra / K * .35f); T *= r; wzl *= r; lad *= r; }
        if (d < 90f)
        {
            float trzeba = dal + .42f * K; v = Mathf.Clamp(trzeba / lad, Mathf.Min(v, 3.4f), 8.2f); if (v * lad < trzeba - .02f) return false; float wys = v * wzl + .22f * K; if (d < .3f * K) v = Mathf.Max(3f, v);
            float zysk = v * lad - trzeba; if (d - zysk > wys && zysk > 0f) dobieg = 0f; if (dal - d < 1.2f * K && d > 1.5f * K) { dobieg = d - 1.05f * K; v = Mathf.Clamp((trzeba - dobieg) / lad, 3.2f, 8.2f); }
        }
        start = p; float dl = v * lad; if (!Dol(p + kier * (dobieg + dl), 2.4f * K, 4.2f * K, out yL)) yL = y0 - 4.2f * K; Opis = co + ", " + kl + ", v " + v.ToString("F1") + ", dobieg " + dobieg.ToString("F2") + ", dodane " + extra.ToString("F2") + ", ląduje " + (yL - y0).ToString("F2"); stan = dobieg > .05f ? 1 : 2; t = 0f; od = 0f; if (stan == 2) Ruszaj(); return true;
    }
    void Ruszaj() { start = g.transform.position; y0 = start.y; stan = 2; t = 0f; c.enabled = true; c.PrzejmijPoze(); string kl = daleki ? "SkokDaleki" : "SkokBieg"; c.Graj(kl, .10f, BraxRuchy.R(kl).Czas / T, true); if (g.body.enabled) g.body.enabled = false; zapisana = false; BraxGlosy.Zagraj(BraxGlosy.Cios, start, .12f); }

    /// <summary>jeden krok; true, gdy ruchem gracza rządzi skok</summary>
    public static bool Krok(BraxGymPlayer g, float dt) { if (!j || j.g != g || j.stan == 0 || j.stan == 4) return false; if (g.Martwy || g.championsCar || g.vessel || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy) { j.Przerwij(); return false; } return j.Dalej(dt); }
    bool Dalej(float dt)
    {
        var tf = g.transform; tf.rotation = Quaternion.Slerp(tf.rotation, Quaternion.LookRotation(kier), 1f - Mathf.Exp(-dt * 16f)); g.PredkoscMM = v;
        if (stan == 1) { float ile = Mathf.Min(dobieg - od, Mathf.Max(4.4f, v) * dt); g.body.Move(kier * ile + Vector3.down * 2f * dt); od += ile; if (od >= dobieg - .02f) Ruszaj(); return true; }
        if (stan == 3) { spadV += 18f * dt; if (!g.body.enabled) g.body.enabled = true; g.body.Move((kier * v * .8f + Vector3.down * spadV) * dt); if (g.Swimming || g.body.isGrounded || spadV > 40f) { g.PionMM = -2f; if (g.body.isGrounded && !g.Swimming) { stan = 2; g.body.enabled = false; t = lad; start = tf.position - kier * v * lad; y0 = yL = tf.position.y; extra = 0f; c.Tempo = c.Dlugosc / T; } else Zakoncz(); } return true; }
        t += dt; var p = tf.position; float u = Mathf.Clamp01((t - wzl) / (lad - wzl)), x = v * t, kr = v * dt;
        // ściana na drodze lotu: koniec skoku, resztę robi zwykły ruch
        float nad = .45f * K + 4f * u * (1f - u) * extra + (daleki ? .5f : .3f) * K * 4f * u * (1f - u); if (Promien(p + Vector3.up * (nad + (reka ? .45f : .15f) * K), kier, kr + .42f * K, out var h) && h.normal.y < .45f && u < .92f) { Zakoncz(); return true; }
        var n = start + kier * x; n.y = Mathf.Lerp(y0, yL, u * u * (3f - 2f * u)) + 4f * u * (1f - u) * extra;
        if (yL < y0 - 1.7f * K && u > .55f) { stan = 3; spadV = 1.5f; c.Tempo = .0001f; tf.position = n; return true; }      // za krawędzią nic nie ma: dalej spada zwyczajnie
        if (u >= 1f) { if (Dol(n, 1.1f * K, 1.6f * K, out float y)) n.y = Mathf.MoveTowards(p.y, y, dt * 7f); if (t - dt < lad + 1e-4f) { BraxGlosy.Zagraj(BraxGlosy.Cios, n, .16f); } } tf.position = n; if (t >= T - .02f || u >= 1f && t > lad + .16f) Zakoncz(); return true;
    }
    void Zakoncz() { stan = 4; wyj = .20f; g.body.enabled = true; g.PionMM = -2f; g.PredkoscMM = v; if (poza == null || poza.Length != c.kosc.Length) poza = new Quaternion[c.kosc.Length]; for (int i = 0; i < poza.Length; i++) poza[i] = c.kosc[i] ? c.kosc[i].localRotation : Quaternion.identity; bio = c.kosc[0] ? c.kosc[0].localPosition : Vector3.zero; zapisana = true; c.enabled = false; g.PoSkokuMM(); }
    void Przerwij() { stan = 0; if (c && !BraxZdrowieMM.Lezy && !BraxZdrowieMM.Trzymany) c.enabled = false; if (g && g.body && !g.Martwy && !g.championsCar && !g.vessel && !BraxZdrowieMM.Trzymany && !BraxZdrowieMM.Lezy) g.body.enabled = true; }

    void LateUpdate()
    {
        if (stan == 0) return; if (!g || !c) { stan = 0; return; }
        if (stan == 4) { wyj -= Time.deltaTime; float w = Mathf.Clamp01(wyj / .20f); w = w * w * (3f - 2f * w); if (zapisana && !c.enabled) { for (int i = 0; i < poza.Length; i++) if (c.kosc[i]) c.kosc[i].localRotation = Quaternion.Slerp(c.kosc[i].localRotation, poza[i], w); if (c.kosc[0]) c.kosc[0].localPosition = Vector3.Lerp(c.kosc[0].localPosition, bio, w); } if (wyj <= 0f) stan = 0; return; }
        if (!reka || stan != 2) return; float u = Mathf.Clamp01((t - wzl) / (lad - wzl)), si = Mathf.SmoothStep(0f, 1f, u / .22f) * Mathf.SmoothStep(0f, 1f, (.84f - u) / .30f); if (si < .01f) return;
        // ciało przewraca się bokiem nad oparciem: nogi idą w stronę przeciwną do ręki, barki zostają nad dłonią
        var hi = c.kosc[0]; if (!hi) return; var prawo = Vector3.Cross(Vector3.up, kier); float zn = lewa ? 1f : -1f; var os = g.transform.position + Vector3.up * 1.42f * K; var R = Quaternion.AngleAxis(katReki * si * zn, kier); hi.position = os + R * (hi.position - os); hi.rotation = R * hi.rotation;
        int a = lewa ? 7 : 15; Transform ra = c.kosc[a], lo = c.kosc[a + 1], dl = c.kosc[a + 2]; if (!ra || !lo || !dl) return; var cel = chwyt - prawo * (.30f * K * zn); cel.y = chwyt.y + .06f * K; Ramie(ra, lo, dl, cel, si);
    }
    // dwie kości ramienia sięgają do punktu, łokieć zostaje po tej stronie, po której był
    static void Ramie(Transform a, Transform b, Transform c, Vector3 cel, float w)
    {
        var A = a.position; var B = b.position; var C = c.position; float l1 = (B - A).magnitude, l2 = (C - B).magnitude; var k = cel - A; float L = Mathf.Clamp(k.magnitude, Mathf.Abs(l1 - l2) * 1.05f, (l1 + l2) * .985f); k.Normalize(); var n = B - A; n -= k * Vector3.Dot(n, k); if (n.sqrMagnitude < 1e-7f) n = Vector3.Cross(k, Vector3.up); n.Normalize(); float x = (l1 * l1 + L * L - l2 * l2) / (2f * L), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var B2 = A + k * x + n * y; var C2 = A + k * L;
        var ra = Quaternion.FromToRotation(B - A, B2 - A) * a.rotation; a.rotation = Quaternion.Slerp(a.rotation, ra, w); var rb = Quaternion.FromToRotation(c.position - b.position, C2 - b.position) * b.rotation; b.rotation = Quaternion.Slerp(b.rotation, rb, w); var dol = Quaternion.FromToRotation(c.position - b.position, Vector3.down); c.rotation = Quaternion.Slerp(c.rotation, Quaternion.Slerp(Quaternion.identity, dol, .15f) * c.rotation, w);
    }
}
#endif
