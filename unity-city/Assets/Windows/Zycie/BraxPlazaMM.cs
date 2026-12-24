#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// PLAŻA: siatkówka 3 na 3 z prawdziwym lotem piłki, pływacy, DJ Leon (dzień na plaży, noc w PULS) i akcja ratownicza co drugi dzień.
public sealed class BraxPlazaMM : MonoBehaviour
{
    public Transform pilka; public Vector3 srodekBoiska; public Vector3 osBoiska = Vector3.right; public float polDlugosci = 8f, polSzer = 4f, piasekY; BraxZycie z; float K => z.K; static BraxGymPlayer Gr => BraxChampionsGry.Gracz;
    void Awake() { z = GetComponent<BraxZycie>(); }

    // ---------------- siatkówka ----------------
    readonly List<BraxOsoba> gracze = new List<BraxOsoba>(); Vector3 p0, p1; float tl, T; int odb, strona; BraxOsoba nast, ost; bool zamach, lezy, trwa; float przerwa = 2f; int punktA, punktB, nrPilki;
    Vector3 Boczna => Vector3.Cross(Vector3.up, osBoiska).normalized; int StronaOsoby(int i) => i % 2; Vector3 Pozycja(int i) { int s = StronaOsoby(i) == 0 ? -1 : 1, r = i / 2; return srodekBoiska + osBoiska * s * (r == 0 ? .38f : .68f) * polDlugosci + Boczna * (r == 0 ? 0f : r == 1 ? .5f : -.5f) * polSzer; }
    void Siatkowka(float dt)
    {
        var m = z.M("SIATKA"); if (m == null || !pilka) return; gracze.Clear(); foreach (var o in m.osoby) if (o && o.co == "siatka" && o.przejeta == null && o.stan == BraxOsoba.Stan.Zajeta && gracze.Count < 6) gracze.Add(o); gracze.Sort((a, b) => string.CompareOrdinal(a.id, b.id)); bool jest = gracze.Count >= 4 && z.OdlKamery(srodekBoiska) < 140f; if (!jest) { trwa = false; if (pilka.gameObject.activeSelf != (gracze.Count > 0)) pilka.gameObject.SetActive(gracze.Count > 0); if (gracze.Count > 0) { pilka.position = srodekBoiska + osBoiska * 1.4f * K + Vector3.up * .12f * K; foreach (var o in gracze) { o.PatrzW(srodekBoiska); if (o.Widoczna) o.cialo.Graj(BraxZajecia.Postawa(o), .3f); } } return; }
        if (!pilka.gameObject.activeSelf) pilka.gameObject.SetActive(true);
        for (int i = 0; i < gracze.Count; i++) { var o = gracze[i]; if (o == nast && trwa) continue; var c = Pozycja(i); var d = c - o.transform.position; d.y = 0f; if (d.magnitude > .5f * K) Biegnij(o, c, 2.6f * K, dt); else { o.PatrzTeraz(trwa ? pilka.position : srodekBoiska); if (o.Widoczna && (o.cialo.Koniec || o.cialo.Nazwa.StartsWith("Trucht") || o.cialo.Nazwa == "BiegT")) o.cialo.Graj(BraxZajecia.Postawa(o), .25f); } }
        if (!trwa) { przerwa -= dt; if (przerwa > 0f) return; int s = nrPilki++ % gracze.Count; ost = gracze[s]; strona = StronaOsoby(s); odb = 3; trwa = true; lezy = false; Odbij(ost, true); return; }
        tl += dt; float u = tl / T; var q = Vector3.Lerp(p0, p1, u); q.y += 4f * wys * u * (1f - u); pilka.position = q; pilka.Rotate(Vector3.right, 320f * dt, Space.World);
        if (lezy) { if (u >= 1f) { trwa = false; przerwa = 3.2f; BraxGlosy.Zagraj(BraxGlosy.Pilka, p1, .5f, .7f, 40f); foreach (var o in gracze) if (o.Widoczna && StronaOsoby(gracze.IndexOf(o)) != strona) { o.cialo.Graj("Wygrana", .25f, 1.2f, true); break; } } return; }
        if (nast) { bool dol = p1.y < srodekBoiska.y + 1.35f * K; string r = dol ? nast.glos == "k1" ? "SiatkaDolK" : "SiatkaDol" : nast.glos == "k1" ? "SiatkaGoraK" : "SiatkaGora"; float mom = nast.glos == "k1" ? 60f / 30f : 18f / 30f, tempo = nast.glos == "k1" ? 2.6f : 1.35f; float zost = T - tl; var stop = new Vector3(p1.x, nast.transform.position.y, p1.z) - (nast.transform.forward * .28f * K); var d = stop - nast.transform.position; d.y = 0f; if (!zamach && d.magnitude > .12f * K) Biegnij(nast, stop, Mathf.Max(2.4f * K, d.magnitude / Mathf.Max(.15f, zost - mom / tempo)), dt); else nast.PatrzTeraz(p0); if (!zamach && zost <= mom / tempo) { zamach = true; if (nast.Widoczna) nast.cialo.Graj(r, .12f, tempo, true); } if (u >= 1f) { ost = nast; Odbij(nast, false); } }
    }
    float wys;
    void Odbij(BraxOsoba o, bool zagrywka)
    {
        BraxGlosy.Zagraj(BraxGlosy.Pilka, pilka.position, .8f, 1f, 45f); int i = gracze.IndexOf(o); int s = StronaOsoby(i); if (s != strona) { strona = s; odb = 0; } odb++; bool przez = zagrywka || odb >= 3; float los = Random.value; p0 = zagrywka ? o.Glowa + Vector3.up * .25f * K : pilka.position; tl = 0f; zamach = false; if (zagrywka && o.Widoczna) o.cialo.Graj(o.glos == "k1" ? "SiatkaGoraK" : "SiatkaGora", .1f, 1.6f, true, .3f);
        int cel = przez ? 1 - s : s; var kandydaci = new List<BraxOsoba>(); foreach (var q in gracze) if (q != o && StronaOsoby(gracze.IndexOf(q)) == cel) kandydaci.Add(q); if (kandydaci.Count == 0) { trwa = false; przerwa = 2f; return; } nast = kandydaci[Random.Range(0, kandydaci.Count)]; var baza = Pozycja(gracze.IndexOf(nast)); bool dol = przez; p1 = baza + new Vector3(Random.Range(-.7f, .7f), 0f, Random.Range(-.7f, .7f)) * K; p1.y = srodekBoiska.y + (dol ? 1.0f : 1.95f) * K; wys = (przez ? 2.6f : 2.1f) * K; T = przez ? 1.45f : 1.25f; if (przez && los < .16f) { lezy = true; nast = null; p1 += osBoiska * (cel == 0 ? -1f : 1f) * 2.2f * K; p1.y = srodekBoiska.y + .12f * K; strona = s; }
        if (Random.value < .22f && o.Widoczna && !o.Mowi) o.Powiedz("siatka", false);
    }
    void Biegnij(BraxOsoba o, Vector3 c, float v, float dt) { var d = c - o.transform.position; d.y = 0f; float m = d.magnitude; if (m < .02f) return; var k = d / m; o.transform.rotation = Quaternion.Slerp(o.transform.rotation, Quaternion.LookRotation(k), 1f - Mathf.Exp(-dt * 12f)); v = Mathf.Min(v, 6f * K); o.Przesun(k * Mathf.Min(m, v * dt)); if (o.Widoczna) { string r = v > 3.5f * K ? "BiegT" : "Trucht"; o.cialo.Graj(r, .14f, Mathf.Clamp(v / Mathf.Max(.5f, o.cialo.PredkoscRuchu(r)), .5f, 1.5f)); } }

    // ---------------- pływacy: wchodzą z brzegu, płyną wzdłuż plaży i wracają ----------------
    sealed class Pl { public Vector3 brzeg, a, b; public int faza; public float s; } readonly Dictionary<BraxOsoba, Pl> plywacy = new Dictionary<BraxOsoba, Pl>(); readonly List<BraxOsoba> usun = new List<BraxOsoba>();
    void Plywacy(float dt)
    {
        var m = z.M("MORZE"); if (m == null || m.punkty.Length < 2) return; foreach (var o in m.osoby) if (o && o.co == "plywa" && o.przejeta == null && o.stan == BraxOsoba.Stan.Zajeta && !plywacy.ContainsKey(o)) { int n = m.punkty.Length; o.Przejmij(this); plywacy[o] = new Pl { brzeg = o.transform.position, a = m.siedzenia[o.Ziarno % m.siedzenia.Length].p, b = m.siedzenia[(o.Ziarno + 3) % m.siedzenia.Length].p }; break; }
        usun.Clear(); foreach (var kv in plywacy)
        {
            var o = kv.Key; var p = kv.Value; if (o.przejeta != (object)this) { usun.Add(o); continue; } bool dosc = p.faza < 3 && o.Teraz().a != "plywa"; if (dosc) p.faza = 3; var c = p.faza == 0 || p.faza == 2 ? p.a : p.faza == 1 ? p.b : p.brzeg; var d = c - o.transform.position; d.y = 0f; float m0 = d.magnitude; if (m0 < .8f * K) { if (p.faza == 3) { o.Przestaw(p.brzeg); o.Oddaj(); usun.Add(o); continue; } p.faza = p.faza == 0 ? 1 : p.faza == 1 ? 2 : 1; continue; }
            var pos = o.transform.position; float dno = -99f; if (Physics.Raycast(pos + Vector3.up * 2.4f * K, Vector3.down, out var h, 9f * K, ~0, QueryTriggerInteraction.Ignore)) dno = h.point.y; float glab = z.poziomMorza - dno; bool plynie = glab > 1.12f * K; bool brodzi = glab > .1f; float v = plynie ? .85f * K : brodzi ? .95f * K : 1.3f * K; var k = d / m0; o.transform.rotation = Quaternion.Slerp(o.transform.rotation, Quaternion.LookRotation(k), 1f - Mathf.Exp(-dt * 3f)); pos += o.transform.forward * v * dt; var c0 = o.cialo; float yp = z.poziomMorza + BraxVessel.Wave(pos.x, pos.z, Time.time) * .3f - (c0 ? c0.biodra0.y * c0.Skala * 1f : K) + .02f * K; if (plynie) { var r = BraxRuchy.R(c0 ? c0.model : "", "Plywa"); yp = z.poziomMorza - .10f * K - (c0 && r != null ? (c0.biodra0.y + r.h[0].y * c0.biodraY) * c0.Skala : .1f); }
            float cy = plynie ? yp : Mathf.Max(dno, -90f); pos.y = Mathf.Lerp(pos.y, cy, 1f - Mathf.Exp(-dt * 4f)); o.transform.position = pos; if (o.Widoczna) { string r = plynie ? "Plywa" : o.chod; c0.Graj(r, .6f, plynie ? 1f : Mathf.Clamp(v / Mathf.Max(.4f, c0.PredkoscRuchu(r)), .4f, 1.3f), false, o.Ziarno % 9 / 9f); }
        }
        foreach (var o in usun) plywacy.Remove(o);
    }

    // ---------------- DJ Leon: do zmroku na plaży, od 22:00 do 5:00 za konsolą PULS ----------------
    BraxRozmowaMM127 leon; Vector3 lp, mp; Quaternion lr, mr; bool wPuls; float szukaj, nastP; BraxChampionsPulsPlaylista puls; AudioSource pulsSrc; Braxhorn.Ratownictwo.BraxAkcjaWodna akcja; int dzienAkcji = -1; bool ruszyla;
    public static bool PulsOtwarty => BraxZycie.Godzina >= 22f && BraxZycie.Godzina < 29f;
    void DJ()
    {
        if (Time.time < szukaj) return; szukaj = Time.time + 2f; if (!leon) foreach (var q in FindObjectsByType<BraxRozmowaMM127>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.imie == "Leon" && q.model) { leon = q; lp = q.transform.position; lr = q.transform.rotation; mp = q.model.transform.position; mr = q.model.transform.rotation; }
        if (!puls) { puls = FindAnyObjectByType<BraxChampionsPulsPlaylista>(); pulsSrc = null; } if (puls && puls.muzyka) { if (!pulsSrc) pulsSrc = puls.muzyka.GetComponent<AudioSource>(); if (pulsSrc) pulsSrc.mute = !PulsOtwarty; }
        if (!leon) return; var m = z.M("DJ_PULS"); bool noc = PulsOtwarty && m != null; bool dzien = BraxChampionsNiebo.Dzien; if (noc != wPuls && !z.Widac(leon.transform.position)) { wPuls = noc; leon.transform.SetPositionAndRotation(lp, lr); leon.model.transform.SetPositionAndRotation(mp, mr); if (noc) Przenies(m.srodek, 180f); } bool wid = wPuls || dzien; if (leon.model.activeSelf != wid && !z.Widac(leon.transform.position)) { leon.model.SetActive(wid); leon.enabled = wid; }
    }
    void Przenies(Vector3 cel, float kat)
    {
        Transform L = null, P = null, S = null; foreach (var t in leon.model.GetComponentsInChildren<Transform>(true)) { string n = t.name; if (n.EndsWith("LeftUpLeg") || n.EndsWith("UpperLeg_L") || n.EndsWith("L Thigh")) L = t; else if (n.EndsWith("RightUpLeg") || n.EndsWith("UpperLeg_R") || n.EndsWith("R Thigh")) P = t; else if (n.EndsWith("Hips") || n.EndsWith("Pelvis")) S = t; } float kat0 = leon.transform.eulerAngles.y; Vector3 srod = leon.transform.position; if (L && P) { var r = P.position - L.position; r.y = 0f; var f = Vector3.Cross(r.normalized, Vector3.up); kat0 = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; srod = (L.position + P.position) * .5f; }
        float yStopy = 1e9f; foreach (var t in leon.model.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("ToeBase") || t.name.EndsWith("Foot")) yStopy = Mathf.Min(yStopy, t.position.y); if (yStopy > 1e8f) yStopy = srod.y - .95f * K; yStopy -= .03f * K; var q = Quaternion.Euler(0f, kat - kat0, 0f); var od = new Vector3(srod.x, yStopy, srod.z); void Rusz(Transform t) { t.position = cel + q * (t.position - od); t.rotation = q * t.rotation; } if (!leon.model.transform.IsChildOf(leon.transform)) Rusz(leon.model.transform); Rusz(leon.transform);
    }

    // ---------------- topielec: co drugi dzień, raz, między 13:00 a 17:00 ----------------
    void Ratunek()
    {
        if (!akcja) { if (Time.frameCount % 90 == 0) akcja = FindAnyObjectByType<Braxhorn.Ratownictwo.BraxAkcjaWodna>(FindObjectsInactive.Include); return; } float h = BraxZycie.Godzina; bool pora = BraxZycie.Dzien % 2 == 0 && dzienAkcji != BraxZycie.Dzien && h > 13f && h < 17f; if (akcja.TrwaAkcja) { ruszyla = true; return; } if (ruszyla) { ruszyla = false; dzienAkcji = BraxZycie.Dzien; pora = false; } if (akcja.enabled != pora) akcja.enabled = pora;
    }
    void Update() { float dt = Time.deltaTime; var g = Gr; if (dt <= 0f || !g || g.Wstrzymany || z.Gracz == null) return; dt = Mathf.Min(dt, .1f); Siatkowka(dt); Plywacy(dt); DJ(); Ratunek(); }
}

/// <summary>PROGRAM DNIA: jedna lista tego, co i o której się dzieje. Z niej korzysta mapa, przypomnienia i ludzie, którzy przychodzą popatrzeć.</summary>
public sealed class BraxProgramMM : MonoBehaviour
{
    public struct Punkt { public float od, @do; public string co, m; } static BraxZycie Z => BraxZycie.Jest; public const float Byki = 17f; BraxChampionsPokazWawer pokaz; int dzienPokazu = -1; float szukaj;
    public static List<Punkt> Dzisiaj()
    {
        var l = new List<Punkt> { new Punkt { od = 7f, @do = 21f, co = "Tor kładów: zawodnicy jeżdżą, możesz się ścigać", m = "TOR" }, new Punkt { od = 10f, @do = 20.5f, co = "DJ Leon na plaży", m = "DJ_PLAZA" }, new Punkt { od = 11f, @do = 12.8f, co = "Siatkówka plażowa", m = "SIATKA" }, new Punkt { od = 11f, @do = 12.6f, co = "Rejs P&M AURELIA za wyspy", m = "REJS" }, new Punkt { od = 15f, @do = 16.8f, co = "Siatkówka plażowa", m = "SIATKA" }, new Punkt { od = 16f, @do = 17.6f, co = "Rejs P&M AURELIA za wyspy", m = "REJS" }, new Punkt { od = Byki, @do = 17.6f, co = "Pokaz byków u Wawerów", m = "BYKI" }, new Punkt { od = 22f, @do = 29f, co = "Dyskoteka PULS, gra DJ Leon", m = "PRZED_PULS" } };
        var liga = BraxLigaMM.Jest; if (liga) for (int g = 0; g < 3; g++) if (liga.GalaDzis(g)) l.Add(new Punkt { od = BraxLigaMM.GodzinaGali(g), @do = BraxLigaMM.GodzinaGali(g) + .6f, co = "Liga: " + liga.Para(g), m = BraxLigaMM.ArenaGali(g) }); l.Sort((a, b) => a.od.CompareTo(b.od)); return l;
    }
    static int Los(BraxOsoba o, int s) => (o.Ziarno * 13 + BraxZycie.Dzien * 7 + s * 5) % 10;
    /// <summary>kto dziś idzie na pokaz byków albo na rejs</summary>
    public static bool Zmien(BraxOsoba o, float h, out BraxOsoba.Poz p)
    {
        p = default; bool widz = (o.rola == "mieszkaniec" || o.rola == "impreza") && o.stMiasto >= 0; for (int i = 0; i < BraxMorzeMM.Rejsy.Length; i++) { float r = BraxMorzeMM.Rejsy[i]; if (h > r - .7f && h < r + .35f && (o.id == "kapitan2" || widz && Los(o, i) < 4)) { p = new BraxOsoba.Poz { h = r, m = "REJS", a = "stoi" }; return true; } }
        if (h > Byki - .7f && h < Byki + .55f) { if (o.id == "wiechu" || o.id == "ewa" || o.id == "martyna") { p = new BraxOsoba.Poz { h = Byki, m = "RANCZO", a = "stoi" }; return true; } if (widz && Los(o, 9) >= 6) { p = new BraxOsoba.Poz { h = Byki, m = "BYKI", a = "kibic" }; return true; } }
        return false;
    }
    void Update()
    {
        var g = BraxChampionsGry.Gracz; if (!g || g.Wstrzymany || Z == null || Time.time < szukaj) return; szukaj = Time.time + 1.5f; float h = BraxZycie.Godzina; if (h < Byki || h > Byki + .55f || dzienPokazu == BraxZycie.Dzien) return; if (!pokaz) pokaz = FindAnyObjectByType<BraxChampionsPokazWawer>(); if (!pokaz || pokaz.Trwa) return; if (pokaz.MoznaReset) { pokaz.ResetPokazu(); return; }
        if (pokaz.MoznaStart && pokaz.StartKlasyczny()) { dzienPokazu = BraxZycie.Dzien; if (Vector3.Distance(g.transform.position, pokaz.transform.position) < 90f * Z.K) BraxChampionsGry.Pokaz("Pokaz byków. Zaczynamy!", 4f); }
    }
}
#endif
