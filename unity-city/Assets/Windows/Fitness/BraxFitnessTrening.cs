#if BRAX_WINDOWS
using System.Collections.Generic;
using Braxhorn.FitnessV5;
using UnityEngine;

// TRENING NA SPRZĘCIE V5 („ten sprzęt ma być funkcjonalny”). AKCJA przy stanowisku ustawia postać na sprzęcie, a ruchome części i ciało
// idą razem: dłonie i stopy trafiają w punkty uchwytów z H4_Stations.json (te punkty poruszają się z gryfem, pedałem, dźwignią).
// Ruch jest liczony z kodu (IK dwóch kości, jak BraxCwiczenie z Osiedla), więc nie potrzebuje osobnych animacji na 27 rodzajów sprzętu.
// Unieruchomienie i wstawanie: zwykłe BraxSeat (AKCJA drugi raz albo teleport kończy ćwiczenie i odkłada sprzęt).
[DefaultExecutionOrder(300)]
[DisallowMultipleComponent]
public sealed class BraxFitnessTrening : MonoBehaviour, IBraxInterakcja
{
    enum Poza { Stoi, Siedzi, Lezy }
    sealed class R { public Poza poza; public float okres; public bool ciagly; public float oparcie; public string nazwa; }
    static readonly Dictionary<string, R> Rodzaje = new Dictionary<string, R>
    {
        { "Bench", new R { poza = Poza.Lezy, okres = 2.6f, nazwa = "WYCISKANIE" } }, { "InclinePress", new R { poza = Poza.Lezy, okres = 2.6f, oparcie = 32f, nazwa = "WYCISKANIE SKOS" } },
        { "Squat", new R { okres = 3f, nazwa = "PRZYSIAD" } }, { "Leg", new R { poza = Poza.Siedzi, okres = 2.8f, oparcie = 40f, nazwa = "SUWNICA NA NOGI" } },
        { "Press", new R { poza = Poza.Siedzi, okres = 2.6f, nazwa = "ŚCIĄGANIE DRĄŻKA" } }, { "Chest", new R { poza = Poza.Siedzi, okres = 2.4f, oparcie = 8f, nazwa = "WYCISKANIE SIEDZĄC" } },
        { "Shoulder", new R { poza = Poza.Siedzi, okres = 2.4f, oparcie = 6f, nazwa = "BARKI" } }, { "Extend", new R { poza = Poza.Siedzi, okres = 2.4f, oparcie = 12f, nazwa = "PROSTOWANIE NÓG" } },
        { "Hip", new R { poza = Poza.Siedzi, okres = 2.4f, oparcie = 10f, nazwa = "ODWODZENIE UD" } }, { "HipLift", new R { poza = Poza.Lezy, okres = 2.4f, nazwa = "HIP THRUST" } },
        { "Row", new R { poza = Poza.Siedzi, okres = 2.6f, nazwa = "WIOSŁA" } }, { "Cable", new R { okres = 2.8f, nazwa = "BRAMA" } },
        { "Dumb", new R { okres = 2.2f, nazwa = "HANTLE" } }, { "Kettle", new R { okres = 1.8f, nazwa = "KETTLEBELL" } }, { "Plate", new R { okres = 2.6f, nazwa = "TALERZ" } },
        { "Incline", new R { poza = Poza.Siedzi, okres = 2.4f, oparcie = 32f, nazwa = "ŁAWKA SKOŚNA" } }, { "Mat", new R { poza = Poza.Lezy, okres = 2.4f, nazwa = "BRZUSZKI" } },
        { "Camp_abdominal_bench", new R { poza = Poza.Lezy, okres = 2.4f, nazwa = "BRZUSZKI" } }, { "Reformer", new R { poza = Poza.Lezy, okres = 2.8f, nazwa = "REFORMER" } },
        { "Camp_pull_up_rack", new R { okres = 2.6f, nazwa = "PODCIĄGANIE" } }, { "Camp_parallel_bars_1", new R { okres = 2.4f, nazwa = "POMPKI NA PORĘCZACH" } }, { "Camp_step_platform", new R { okres = 1.6f, nazwa = "STEP" } },
        { "Run", new R { ciagly = true, okres = .72f, nazwa = "BIEŻNIA" } }, { "Bike", new R { ciagly = true, okres = .85f, poza = Poza.Siedzi, nazwa = "ROWER" } },
        { "Cross", new R { ciagly = true, okres = 1.15f, nazwa = "ORBITREK" } }, { "Stair", new R { ciagly = true, okres = 1.5f, nazwa = "SCHODY" } }
    };

    public H4Fitness sprzet;
    /// <summary>Brax właśnie ćwiczy na sprzęcie (zadanie ligi)</summary>
    public static bool Cwiczy => Time.time < cwiczyDo; static float cwiczyDo;
    BraxGymPlayer gracz; BraxSeat miejsce; H4Driver st; R rodzaj; float t0, nast; H4Driver bliski; bool trwa;
    int powt; string napis = ""; int napisKlucz = -1; GUIStyle styl; float skala = 1f, biodraNad = 1.25f;
    Transform hips, spine, chest, head, lUp, lLeg, lFoot, rUp, rLeg, rFoot, lArm, lFore, lHand, rArm, rFore, rHand;
    readonly Dictionary<string, Vector3> punkty = new Dictionary<string, Vector3>();

    void Awake()
    {
        var g = new GameObject("miejsce treningu"); g.transform.SetParent(transform, false);
        miejsce = g.AddComponent<BraxSeat>(); miejsce.enabled = false; miejsce.label = "TRENING";
        if (!sprzet) sprzet = GetComponent<H4Fitness>();
    }
    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); Koniec(); }

    H4Driver Najblizszy(Vector3 p)
    {
        if (!sprzet) return null;
        H4Driver best = null; float k = Mathf.Max(.01f, transform.lossyScale.x), bd = 1.15f * 1.15f * k * k;
        foreach (var s in sprzet.Stations)
        {
            if (s.User || !Rodzaje.ContainsKey(s.Spec.kind)) continue;
            var a = s.Approach - p; if (Mathf.Abs(a.y) > 1.6f) continue; a.y = 0f; var m = s.Mount - p; m.y = 0f;
            float d = Mathf.Min(a.sqrMagnitude, m.sqrMagnitude); if (d < bd) { bd = d; best = s; }
        }
        return best;
    }
    public string Kontekst(Vector3 p)
    {
        if (trwa) return "";
        if (!gracz) gracz = BraxChampionsGry.Gracz;
        if (!gracz || gracz.seat || gracz.vessel || gracz.championsCar) return "";
        if (Time.time >= nast) { nast = Time.time + .2f; bliski = Najblizszy(p); }
        return bliski != null && !bliski.User ? "TRENUJ · " + Rodzaje[bliski.Spec.kind].nazwa : "";
    }
    public bool Wykonaj(Vector3 p)
    {
        bliski = Najblizszy(p);
        if (trwa || bliski == null || !gracz || !sprzet.TryBegin(bliski.Spec.id, gracz.transform)) return false;
        st = bliski; rodzaj = Rodzaje[st.Spec.kind]; skala = Mathf.Max(.01f, transform.lossyScale.x);
        miejsce.label = rodzaj.nazwa; miejsce.transform.SetPositionAndRotation(st.Mount, st.Facing); miejsce.surfaceY = st.Mount.y;
        miejsce.Use(gracz);
        if (gracz.seat != miejsce) { sprzet.End(gracz.transform); st = null; return false; }
        BraxPose.Get(gracz).Set(BraxPose.Mode.None, null);
        Szukaj(); biodraNad = hips ? Mathf.Clamp(hips.position.y - gracz.transform.position.y, .5f, 1.6f) : 1.2f;
        trwa = true; t0 = Time.time; powt = 0;
        return true;
    }
    void Koniec()
    {
        if (!trwa) return; trwa = false;
        if (sprzet && gracz) sprzet.End(gracz.transform);
        st = null;
    }

    Transform Kosc(string k)
    {
        Transform z = null; var v = gracz.visual ? gracz.visual : gracz.transform;
        foreach (var t in v.GetComponentsInChildren<Transform>(true)) { var n = t.name; int i = n.LastIndexOf(':'); if (i >= 0) n = n.Substring(i + 1); if (n == k) return t; if (!z && n.EndsWith(k)) z = t; }
        return z;
    }
    void Szukaj()
    {
        hips = Kosc("Hips"); spine = Kosc("Spine"); chest = Kosc("Spine2"); if (!chest) chest = Kosc("Spine1"); head = Kosc("Head");
        lUp = Kosc("LeftUpLeg"); lLeg = Kosc("LeftLeg"); lFoot = Kosc("LeftFoot"); rUp = Kosc("RightUpLeg"); rLeg = Kosc("RightLeg"); rFoot = Kosc("RightFoot");
        lArm = Kosc("LeftArm"); lFore = Kosc("LeftForeArm"); lHand = Kosc("LeftHand"); rArm = Kosc("RightArm"); rFore = Kosc("RightForeArm"); rHand = Kosc("RightHand");
    }

    static void Celuj(Transform a, Transform b, Vector3 kier)
    {
        if (!a || !b || kier.sqrMagnitude < 1e-6f) return; var c = b.position - a.position; if (c.sqrMagnitude < 1e-8f) return;
        a.rotation = Quaternion.FromToRotation(c, kier) * a.rotation;
    }
    // dwie kości do punktu; kolano / łokieć w stronę „zgiecie”
    static void Ik(Transform a, Transform b, Transform c, Vector3 cel, Vector3 zgiecie)
    {
        if (!a || !b || !c) return;
        float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position);
        var d = cel - a.position; float m = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .01f, (l1 + l2) * .998f); if (d.sqrMagnitude < 1e-6f) return; d.Normalize();
        float x = (l1 * l1 - l2 * l2 + m * m) / (2f * m), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
        var z = Vector3.ProjectOnPlane(zgiecie, d); if (z.sqrMagnitude < 1e-4f) z = Vector3.ProjectOnPlane(Vector3.forward, d); z.Normalize();
        var kolano = a.position + d * x + z * h; var koniec = a.position + d * m;
        Celuj(a, b, kolano - a.position); Celuj(b, c, koniec - b.position);
    }
    bool Pkt(string id, out Vector3 p) => punkty.TryGetValue(id, out p);

    void LateUpdate()
    {
        if (!trwa) return; cwiczyDo = Time.time + .3f;
        if (!gracz || gracz.seat != miejsce || st == null || !st.Root) { Koniec(); return; }
        float k = skala, t = (Time.time - t0) / rodzaj.okres, faza = Mathf.Repeat(t, 1f), p = .5f - .5f * Mathf.Cos(t * Mathf.PI * 2f);
        string kind = st.Spec.kind; powt = Mathf.FloorToInt(t);
        // maszyna
        float ile = !rodzaj.ciagly ? p : kind == "Run" ? t * 1.9f : kind == "Stair" ? t * 2f : t;
        sprzet.Sample(gracz.transform, ile);
        punkty.Clear(); foreach (var q in st.Spec.points) punkty[q.id] = st.Point(q.id);
        Vector3 U = Vector3.up, F = Vector3.ProjectOnPlane(st.Facing * Vector3.forward, U).normalized, P = Vector3.Cross(U, F), m = st.Mount;
        float podloga = st.Root.position.y;
        var tr = gracz.transform; float bh = biodraNad;
        Vector3 bio = m + U * (.10f * k);
        if (Pkt("Hip", out var hip)) bio = hip + U * (.08f * k);
        Vector3 tulow = U; Quaternion obrot = Quaternion.LookRotation(F);
        // ---- ułożenie ciała ----
        if (rodzaj.poza == Poza.Lezy)
        {
            if (kind == "HipLift") { if (Pkt("Pad", out var pad)) bio = pad - U * (.13f * k); }
            if (kind == "InclinePress") tulow = Quaternion.AngleAxis(-(90f - rodzaj.oparcie), P) * U;
            else if (kind == "Mat" || kind == "Camp_abdominal_bench") tulow = Quaternion.AngleAxis(-Mathf.Lerp(86f, 38f, p), P) * U;
            else tulow = -F + U * (kind == "HipLift" ? .28f * (1f - p) : .02f);
            tulow.Normalize(); obrot = Quaternion.LookRotation(Vector3.Cross(P, tulow) * -1f, tulow);
            if (Vector3.Dot(obrot * Vector3.forward, U) < 0f) obrot = Quaternion.LookRotation(Vector3.Cross(P, tulow), tulow);
        }
        else if (rodzaj.poza == Poza.Siedzi)
        {
            float pochyl = -rodzaj.oparcie; if (kind == "Row") pochyl = Mathf.Lerp(24f, -22f, p); if (kind == "Bike") pochyl = 26f;
            tulow = Quaternion.AngleAxis(pochyl, P) * U; obrot = Quaternion.LookRotation(Vector3.Cross(P, tulow) * -1f, tulow);
            if (Vector3.Dot(obrot * Vector3.forward, F) < 0f) obrot = Quaternion.LookRotation(Vector3.Cross(P, tulow), tulow);
        }
        else
        {
            float dol = 0f, stopy = Mathf.Max(podloga, m.y);
            if (kind == "Squat") { dol = .42f * k * p; tulow = Quaternion.AngleAxis(30f * p, P) * U; }
            else if (kind == "Kettle") { dol = .16f * k * p; tulow = Quaternion.AngleAxis(42f * p, P) * U; }
            else if (kind == "Camp_pull_up_rack") stopy = podloga + (.12f + .52f * p) * k;
            else if (kind == "Camp_parallel_bars_1") stopy = podloga + (.42f - .32f * p) * k;
            else if (kind == "Camp_step_platform") stopy = podloga + .2f * k * p;
            else if (kind == "Run") { stopy = m.y + .03f * k * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)); tulow = Quaternion.AngleAxis(6f, P) * U; }
            else if (kind == "Cross" && Pkt("FootIKL", out var f1) && Pkt("FootIKR", out var f2)) stopy = Mathf.Min(f1.y, f2.y) + .06f * k;
            bio = new Vector3(m.x, stopy + bh - dol, m.z) - F * (kind == "Squat" ? .16f * k * p : 0f);
            obrot = Quaternion.LookRotation(F);
        }
        tr.rotation = obrot; tr.position = Vector3.zero;
        if (hips) tr.position = bio - (hips.position - tr.position); else tr.position = bio - U * bh;
        if (spine) Celuj(spine, chest ? chest : head, rodzaj.poza == Poza.Stoi ? tulow : tulow);
        // ---- nogi ----
        Vector3 sL = bio - P * (.13f * k), sR = bio + P * (.13f * k), kol = F + U * .35f;
        if (kind == "Extend") { if (Pkt("ShinL", out var a1) && Pkt("ShinR", out var a2)) { Strony(ref a1, ref a2, P); sL = a1 - U * (.06f * k); sR = a2 - U * (.06f * k); } }
        else if (kind == "Hip" && Pkt("KneeL", out var k1) && Pkt("KneeR", out var k2)) { Strony(ref k1, ref k2, P); sL = new Vector3(k1.x, podloga + .1f * k, k1.z) + F * (.04f * k); sR = new Vector3(k2.x, podloga + .1f * k, k2.z) + F * (.04f * k); kol = F; }
        else if (Pkt("FootL", out var n1) && Pkt("FootR", out var n2)) { Strony(ref n1, ref n2, P); sL = n1 + U * (.09f * k); sR = n2 + U * (.09f * k); kol = kind == "Leg" ? U + F * .3f : F + U * .6f; }
        else if (Pkt("FootIKL", out var c1) && Pkt("FootIKR", out var c2)) { Strony(ref c1, ref c2, P); sL = c1 + U * (.09f * k); sR = c2 + U * (.09f * k); }
        else if (kind == "Run" || kind == "Stair" || kind == "Camp_step_platform")
        {
            float kr = kind == "Run" ? .42f : .10f, wys = kind == "Run" ? .24f : .20f, f0 = t * Mathf.PI * 2f * (kind == "Stair" ? .5f : 1f);
            Vector3 St(float s, float znak) => new Vector3(m.x, (kind == "Camp_step_platform" ? podloga + .2f * k * p : m.y) + .09f * k, m.z) + P * (znak * .11f * k) + F * (Mathf.Cos(s) * kr * k) + U * (Mathf.Max(0f, -Mathf.Sin(s)) * wys * k);
            sL = St(f0, -1f); sR = St(f0 + Mathf.PI, 1f);
        }
        else if (kind == "Camp_pull_up_rack" || kind == "Camp_parallel_bars_1") { sL = bio - P * (.1f * k) - U * (bh * .72f) - F * (.22f * k); sR = bio + P * (.1f * k) - U * (bh * .72f) - F * (.22f * k); kol = F; }
        else if (rodzaj.poza == Poza.Stoi) { float roz = kind == "Squat" || kind == "Kettle" ? .22f : .15f; sL = new Vector3(m.x, podloga + .09f * k, m.z) - P * (roz * k) + F * (.03f * k); sR = new Vector3(m.x, podloga + .09f * k, m.z) + P * (roz * k) + F * (.03f * k); kol = F; }
        else if (kind == "Row") { sL = m + F * (.62f * k) - P * (.12f * k) - U * (.18f * k); sR = m + F * (.62f * k) + P * (.12f * k) - U * (.18f * k); kol = U + F * .2f; }
        else if (kind == "Reformer") { sL = m + F * (.86f * k) - P * (.13f * k) + U * (.22f * k); sR = m + F * (.86f * k) + P * (.13f * k) + U * (.22f * k); kol = U; }
        else { float d = rodzaj.poza == Poza.Lezy ? .52f : .44f, h = podloga + .09f * k; if (kind == "Mat") h = m.y + .07f * k; sL = new Vector3(m.x, h, m.z) + F * (d * k) - P * (.2f * k); sR = new Vector3(m.x, h, m.z) + F * (d * k) + P * (.2f * k); kol = U + F * .4f; }
        Ik(lUp, lLeg, lFoot, sL, kol - P * .25f); Ik(rUp, rLeg, rFoot, sR, kol + P * .25f);
        // ---- ręce ----
        Vector3 bL = lArm ? lArm.position : bio, bR = rArm ? rArm.position : bio, przod = obrot * Vector3.forward, rL, rR, lok = -U * .6f;
        if (Pkt("HandL", out rL) && Pkt("HandR", out rR)) { Strony(ref rL, ref rR, P); if (kind == "Squat") lok = -U - F * .4f; if (rodzaj.poza == Poza.Lezy) lok = -U + F * .2f; }
        else if (kind == "Dumb" || kind == "Incline" || kind == "Plate")
        {
            float a = Mathf.Lerp(-80f, 48f, p); if (kind == "Incline") { var g0 = Vector3.Lerp(tulow * .06f + przod * .16f, przod * .56f, p) * k; rL = bL - P * (.10f * k * (1f - p)) + g0; rR = bR + P * (.10f * k * (1f - p)) + g0; }
            else if (kind == "Plate") { var g0 = Vector3.Lerp(-U * .5f + F * .16f, F * .52f + U * .02f, p) * k; var sr = (bL + bR) * .5f; rL = sr + g0 - P * (.16f * k); rR = sr + g0 + P * (.16f * k); }
            else { var l0 = -U * (.27f * k); var g0 = (F * Mathf.Cos(a * Mathf.Deg2Rad) + U * Mathf.Sin(a * Mathf.Deg2Rad)) * (.26f * k); rL = bL + l0 - P * (.05f * k) + g0; rR = bR + l0 + P * (.05f * k) + g0; lok = -F - U * .2f; }
        }
        else if (kind == "Kettle") { var sr = (bL + bR) * .5f; var g0 = Vector3.Lerp(F * .52f + U * .05f, -U * .5f + F * .1f, p) * k; rL = sr + g0 - P * (.05f * k); rR = sr + g0 + P * (.05f * k); }
        else if (kind == "Mat" || kind == "Camp_abdominal_bench") { var gl = head ? head.position : bio + tulow * .6f; rL = gl - P * (.12f * k) - tulow * (.02f * k); rR = gl + P * (.12f * k) - tulow * (.02f * k); lok = przod; }
        else if (kind == "Run" || kind == "Stair" || kind == "Camp_step_platform")
        { float s = Mathf.Cos(t * Mathf.PI * 2f * (kind == "Stair" ? .5f : 1f)); rL = bL - U * (.22f * k) - F * (s * .2f * k) + F * (.12f * k); rR = bR - U * (.22f * k) + F * (s * .2f * k) + F * (.12f * k); lok = -F; }
        else { rL = bio + F * (.1f * k) - P * (.27f * k); rR = bio + F * (.1f * k) + P * (.27f * k); }
        Ik(lArm, lFore, lHand, rL, lok - P * .6f); Ik(rArm, rFore, rHand, rR, lok + P * .6f);
        // ---- wolny ciężar w dłoniach (wraca na stojak po End) ----
        if (kind == "Dumb" && lHand && rHand) { Daj("DB4", lHand.position, P, F); Daj("DB5", rHand.position, P, F); }
        else if (kind == "Kettle" && lHand && rHand) Daj("KB2", (lHand.position + rHand.position) * .5f - U * (.16f * k), P, F);
        else if (kind == "Plate" && lHand && rHand) Daj("red0L", (lHand.position + rHand.position) * .5f, P, F);
    }
    void Daj(string czesc, Vector3 p, Vector3 bok, Vector3 przod) { try { st.Part(czesc).SetPositionAndRotation(p, Quaternion.LookRotation(przod, Vector3.up)); } catch (KeyNotFoundException) { } }
    // lewy punkt = po lewej stronie ćwiczącego, niezależnie od tego, jak obrócono maszynę
    static void Strony(ref Vector3 l, ref Vector3 r, Vector3 prawo) { if (Vector3.Dot(l - r, prawo) > 0f) { var x = l; l = r; r = x; } }

    void OnGUI()
    {
        if (!trwa || Event.current.type != EventType.Repaint) return;
        float s = Mathf.Min(Screen.width, Screen.height); int sek = Mathf.FloorToInt(Time.time - t0), klucz = rodzaj.ciagly ? 100000 + sek : powt;
        if (klucz != napisKlucz) { napisKlucz = klucz; napis = rodzaj.nazwa + (rodzaj.ciagly ? "  ·  " + (sek / 60) + ":" + (sek % 60).ToString("00") : "  ·  " + powt + " POWT."); }
        var st1 = BraxGui.Styl(Mathf.RoundToInt(s * .034f), true, TextAnchor.MiddleCenter); float w = BraxGui.Szerokosc(napis, st1) + s * .08f;
        var r = new Rect((Screen.width - w) * .5f, s * .09f, w, s * .065f);
        BraxGui.Pigulka(r, new Color(0f, 0f, 0f, .55f)); BraxGui.Napis(r, napis, st1, BraxGui.Biel);
    }
}
#endif
