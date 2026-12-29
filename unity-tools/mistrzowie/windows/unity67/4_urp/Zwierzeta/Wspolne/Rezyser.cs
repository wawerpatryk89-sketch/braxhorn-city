// REZYSER ZWIERZAT (wlasciciel, 28.12.2026, 22:45: "kazde zwierze osobny charakter... tygrys ma sie czaic, polowac, zeby widac, jak poluje na inne zwierzeta... tygrysy bawia sie razem... ma byc bogato w tych zwierzetach w tej dzungli").
// Zwierzeta maja swoje zycie (Charakter, Dzien), ale dzialo sie ono tam, gdzie nikt nie patrzyl. Rezyser pilnuje tylko dwoch rzeczy: zeby przy czlowieku ktos w ogole byl i zeby co kilkanascie sekund dzialo sie cos widocznego.
// Nic nie wyskakuje z powietrza: stado przenosi sie tylko wtedy, gdy ani stare, ani nowe miejsce nie jest widoczne. Sceny sa te same, ktore zwierzeta graja same.
#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

public sealed class Rezyser : MonoBehaviour
{
    static Rezyser j; public static string Opis = "", Ostatnie = ""; public static int Scen, Przeniesien; Stado[] stada; float nastStada, nast, spokojDo, pustoOd, nastTygrys; readonly Dictionary<string, float> kiedy = new Dictionary<string, float>(); readonly Dictionary<Stado, float> przeniesione = new Dictionary<Stado, float>(); Vector3 kier = Vector3.forward, byl;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (j) return; var o = new GameObject("BRAXHORN rezyser zwierzat"); DontDestroyOnLoad(o); j = o.AddComponent<Rezyser>(); }
    static float Pl(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    const float S = 1.2944444f;
    void Update()
    {
        if (!BraxWyspaGra.NaWyspie || Time.time < nast) return; nast = Time.time + .8f; var kam = Camera.main; if (!kam || Time.timeScale < .5f || !Natura.GraczPieszo && !Natura.GraczAuto) return; var g = Natura.Gracz; var v = Natura.GraczPredkosc; v.y = 0f; var kf = kam.transform.forward; kf.y = 0f; kier = v.magnitude > 1.5f ? v.normalized : kf.normalized; bool auto = Natura.GraczAuto; float sz = v.magnitude;
        if (stada == null || Time.time > nastStada) { nastStada = Time.time + 20f; stada = FindObjectsByType<Stado>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); } if (Powalenie.Trwa || BraxZdrowieMM.Trzymany || SkokNaMaske.Trwa_) Natura.SpokojDo = Time.time + 180f; if (stada.Length == 0 || Powalenie.Trwa || BraxZdrowieMM.Lezy || BraxZdrowieMM.Trzymany) return;

        if (auto && SkokNaMaske.Pora && Time.time > nastTygrys && Time.time > Natura.SpokojDo && !Natura.Spokoj_(g))
        {
            nastTygrys = Time.time + 6f; var m0 = (g - new Vector3(700f, -2.59f, -6500f)) / S; bool sawanna = m0.x > -410f && m0.x < -135f && m0.z > -165f && m0.z < 65f, jest = false; foreach (var z in Zwierze.Wszystkie) if (z is Tygrys && z.isActiveAndEnabled && z.mozg_Zyje && z.mozg != null && !z.mozg.mlode && Pl(z.transform.position, g) < 90f * S) jest = true;
            if (!jest && !sawanna && m0.y > 2f && !Natura.Noc) { var st = Wolne("Tygrys", g, g); if (st && Przed(g, 46f, 75f, st, out var pt)) { Przenies(st, pt); Zagrane("tygrys przychodzi do stojacego jeepa"); } }
        }

        // 1. czy ktos jest w poblizu, najlepiej przed czlowiekiem
        int blisko = 0; Zwierze akcja = null; foreach (var z in Zwierze.Wszystkie) { if (!z || !z.isActiveAndEnabled || !z.mozg_Zyje || !(z.stado)) continue; float d = Pl(z.transform.position, g); if (d > 85f * S) continue; if (d < 70f * S) blisko++; if (d < 60f * S && Zywe(z) && Natura.Widac(z.transform.position)) akcja = z; }
        if (akcja) { spokojDo = Mathf.Max(spokojDo, Time.time + (auto ? 5f : 9f)); Opis = "dzieje sie: " + akcja.name + " " + (akcja.DzienZ != null ? akcja.DzienZ.scena : "") + (akcja.mozg != null ? " " + akcja.mozg.co : ""); }
        if (blisko >= 4) pustoOd = Time.time; else if (Time.time - pustoOd > (auto ? 7f : 16f)) { if (Sprowadz(g, auto, sz)) pustoOd = Time.time + 6f; else pustoOd = Time.time - (auto ? 4f : 10f); }
        // 2. nic sie nie dzieje: zaczyna sie scena
        if (Time.time < spokojDo || Natura.Noc && Random.value < .6f) return; if (Zacznij(g, auto, sz)) { Scen++; spokojDo = Time.time + (auto ? Random.Range(12f, 20f) : Random.Range(20f, 34f)); } else spokojDo = Time.time + 3f;
    }
    // czy to zwierze robi teraz cos, na co milo popatrzec
    static bool Zywe(Zwierze z) { if (z.GetComponent<NaLapach>()) return true; if (z is Ara) return ((Ara)z).WLocie; if (z.mozg != null && (z.mozg.Poluje || z.mozg.co == Charakter.Zamiar.Zabawa || z.mozg.co == Charakter.Zamiar.Czlowiek)) return true; var d = z.DzienZ; if (d == null || d.scena == "") return false; foreach (var n in Sceny) if (d.scena.StartsWith(n)) return true; return false; }
    static readonly string[] Sceny = { "zabaw", "zapasy", "czajka", "boks", "gonit", "galop", "walka", "przepych", "berek", "szalony", "polowanie", "zasadzka", "kapiel", "prysznic", "udawana", "proba", "brykan", "klotnia", "przeciag", "zabranie" };
    bool Minelo(string n, float s) { float t; return !kiedy.TryGetValue(n, out t) || Time.time - t > s; } bool Zagrane(string n) { kiedy[n] = Time.time; Ostatnie = n + " " + Time.time.ToString("F0"); Opis = "scena: " + n; return true; }
    // kandydat: wolny, przed czlowiekiem albo z boku, w zasiegu wzroku
    bool Dobry(Zwierze z, Vector3 g, float od, float doIlu) { if (!z || !z.isActiveAndEnabled || !z.mozg_Zyje) return false; if (z.mozg != null && (!z.mozg.Wolny || z.mozg.mlode)) return false; var d = z.transform.position - g; d.y = 0f; float m = d.magnitude; return m > od * S && m < doIlu * S && Vector3.Dot(d / Mathf.Max(.1f, m), kier) > -.15f; }
    List<Zwierze> Kto<T>(Vector3 g, float od, float doIlu) where T : Zwierze { var l = new List<Zwierze>(); foreach (var z in Zwierze.Wszystkie) if (z is T && Dobry(z, g, od, doIlu)) l.Add(z); return l; }

    bool Zacznij(Vector3 g, bool auto, float sz)
    {
        // co moze sie wydarzyc, w losowej kolejnosci, kazde z wlasna przerwa; polowanie i tygrysy najchetniej
        var l = new List<(float w, System.Func<bool> f)> { (3.2f, () => Lowy(g, auto)), (2.0f, () => Boks(g)), (auto && Time.time > Natura.SpokojDo && !Natura.Spokoj_(g) ? 2f : .0f, () => Zasadzka(g, sz)), (1.6f, () => Papugi(g)), (1.5f, () => Scena<Slon>("slonie", g, 12f, 80f, 60f, "przepychanka", "zabawa sloniat", "prysznic", "powitanie", "udawana szarza", "lamanie galezi")), (1.4f, () => Scena<Malpa>("malpy", g, 7f, 50f, 40f, "gonitwa", "zabranie owocu", "wspinaczka na drzewo", "klotnia")), (1.3f, () => Scena<Zebra>("zebry", g, 12f, 85f, 45f, "galop dla zabawy", "proba sil", "gonitwa zrebiat", "kapiel w kurzu", "brykanie")), (1.1f, () => Scena<Zyrafa>("zyrafy", g, 14f, 95f, 70f, "walka szyjami", "bieganie w zlobku", "spacer we dwie")), (1.3f, () => Scena<Hiena>("hieny", g, 12f, 75f, 45f, "zabawa", "klotnia o kosc", "przeciaganie", "podchody do stada")), (1.1f, () => Waz_(g)), (1f, () => PrzezDroge(g)) };
        while (l.Count > 0) { float s = 0f; foreach (var x in l) s += x.w; float r = Random.value * s; int k = l.Count - 1; for (int i = 0; i < l.Count; i++) { r -= l[i].w; if (r <= 0f) { k = i; break; } } var q = l[k]; l.RemoveAt(k); if (q.w > 0f && q.f()) return true; } return false;
    }
    // jedna z podanych scen u gatunku, ktory jest w poblizu
    bool Scena<T>(string n, Vector3 g, float od, float doIlu, float przerwa, params string[] sceny) where T : Zwierze
    {
        if (!Minelo(n, przerwa)) return false; var l = new List<Zwierze>(); foreach (var z in Zwierze.Wszystkie) { if (!(z is T) || !z.isActiveAndEnabled || !z.mozg_Zyje || z.mozg != null && !z.mozg.Wolny) continue; var d = z.transform.position - g; d.y = 0f; float m = d.magnitude; if (m > od * S && m < doIlu * S && Vector3.Dot(d / m, kier) > -.15f) l.Add(z); }
        for (int p = 0; p < 6 && l.Count > 0; p++) { var z = l[Random.Range(0, l.Count)]; l.Remove(z); if (z.DzienZ == null) continue; string s = sceny[Random.Range(0, sceny.Length)]; if (z.DzienZ.Wymus(s)) return Zagrane(n + ": " + s) && Zapisz(n); } return false;
    }
    bool Zapisz(string n) { kiedy[n] = Time.time; return true; }
    // POLOWANIE NA OCZACH: drapieznik podkrada sie do zwierzyny, ktora czlowiek widzi. Gdy zwierzyna jest, a tygrysa nie ma, najblizszy tygrys przychodzi z krzakow za nia
    bool Lowy(Vector3 g, bool auto)
    {
        if (!Minelo("lowy", auto ? 45f : 80f)) return false; Zwierze lowca = null, of = null; float naj = 1e9f; foreach (var z in Zwierze.Wszystkie) { if (!(z is Tygrys || z is Hiena) || !Dobry(z, g, 10f, 95f)) continue; foreach (var o in Zwierze.Wszystkie) { if (!o || !o.isActiveAndEnabled || !o.mozg_Zyje || o.mozg == null || o.Niedostepne || !z.mozg.g.Zje(o.Gatunek_)) continue; float d = Pl(z.transform.position, o.transform.position), dg = Pl(o.transform.position, g); if (d < 9f * S || d > 62f * S || dg < 9f * S || dg > 75f * S) continue; float w = d * .5f + dg + (z is Hiena ? 14f : 0f) + (Vector3.Dot((o.transform.position - g).normalized, kier) < 0f ? 40f : 0f); if (w < naj) { naj = w; lowca = z; of = o; } } }
        if (lowca) { lowca.mozg.Zapoluj(of); return Zagrane("polowanie: " + lowca.name + " na " + of.name) && Zapisz("lowy"); }
        // zwierzyna jest, lowcy brak
        Zwierze cel = null; foreach (var o in Zwierze.Wszystkie) if ((o is Zebra || o is Malpa || o is Hiena) && o.stado && Dobry(o, g, 14f, 70f) && Random.value < .5f) { cel = o; break; } if (!cel) return false; var st = Wolne("Tygrys", g, cel.transform.position); if (!st) return false; var od = cel.transform.position - g; od.y = 0f; od.Normalize(); for (int i = 0; i < 14; i++) { var p = cel.transform.position + Quaternion.Euler(0f, Random.Range(-75f, 75f), 0f) * od * Random.Range(26f, 44f) * S; Vector3 q; if (!st.Grunt(p, out q) || Natura.Widac(q) || Pl(q, g) < 34f * S) continue; Przenies(st, q); return Zagrane("tygrys podchodzi pod " + cel.name); } return false;
    }
    // dwa tygrysy na lapach
    bool Boks(Vector3 g)
    {
        if (!Minelo("boks", 70f)) return false; foreach (var z in Kto<Tygrys>(g, 13f, 75f)) { if (!z.stado) continue; Zwierze b = null; foreach (var o in z.stado.Sztuki) if (o && o != z && o is Tygrys && o.isActiveAndEnabled && o.mozg != null && o.mozg.Wolny && !o.mozg.mlode && Pl(o.transform.position, z.transform.position) < 45f * S) b = o; if (!b || z.DzienZ == null) continue; if (z.DzienZ.Wymus("boks na lapach")) return Zagrane("boks: " + z.name) && Zapisz("boks"); }
        // para jest dalej na wyspie: przychodzi przed czlowieka, poza jego wzrokiem
        var st = Wolne("Tygrys", g, g, 2); if (!st) return false; if (!Przed(g, 45f, 80f, st, out var p)) return false; Przenies(st, p); return Zagrane("para tygrysow przychodzi");
    }
    // przy drodze, w krzakach: czeka na jeepa, a potem biegnie rownolegle
    bool Zasadzka(Vector3 g, float sz) { if (!Minelo("zasadzka", 40f) || sz < 2f) return false; foreach (var z in Kto<Tygrys>(g, 18f, 90f)) if (DrogiWyspy.Od(z.transform.position) < 34f * S && z.DzienZ != null && z.DzienZ.Wymus("zasadzka na auto")) return Zagrane("zasadzka: " + z.name) && Zapisz("zasadzka"); return false; }
    // cale stado ar zrywa sie i przelatuje nad glowa
    bool Papugi(Vector3 g) { if (!Minelo("papugi", 38f)) return false; foreach (var st in stada) { if (!st || Pl(st.Srodek, g) > 130f * S) continue; if (st.Sztuki.Count == 0 || !(st.Sztuki[0] is Ara)) continue; if (LotStada(st, g)) return Zagrane("przelot ar") && Zapisz("papugi"); } return false; }
    public static bool LotStada(Stado st, Vector3 przez)
    {
        int n = 0; var a = st.Srodek; var ku = przez - a; ku.y = 0f; ku = ku.sqrMagnitude < 9f ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward : ku.normalized; float bok = Random.value < .5f ? 1f : -1f; var tr = new List<Vector3> { przez + Quaternion.Euler(0f, 90f * bok, 0f) * ku * Random.Range(6f, 16f) * S }; for (int i = 1; i <= 4; i++) tr.Add(przez + Quaternion.Euler(0f, bok * (35f + i * 62f), 0f) * ku * Random.Range(45f, 80f) * S); tr.Add(a);
        foreach (var z in st.Sztuki) { var q = z as Ara; if (!q || !q.isActiveAndEnabled || q.WLocie) continue; q.LecTrasa(tr, n * .28f + Random.value * .3f, new Vector3(Random.Range(-1f, 1f) * (1.2f + n * .5f), 0f, Random.Range(-1f, 1f) * (1.2f + n * .5f))); n++; } return n > 0;
    }
    // waz przepelza przez droge albo sciezke
    bool Waz_(Vector3 g) { if (!Minelo("waz", 55f)) return false; foreach (var w in FindObjectsByType<Waz>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (w.NaDrzewie || !w.isActiveAndEnabled) continue; float d = Pl(w.transform.position, g); if (d < 7f * S || d > 34f * S || Vector3.Dot((w.transform.position - g).normalized, kier) < .2f) continue; Vector3 cel; if (DrogiWyspy.Od(w.transform.position) < 12f * S) { var dr = DrogiWyspy.Najblizszy(w.transform.position); cel = dr + (dr - w.transform.position).normalized * 6f * S; } else cel = w.transform.position + Vector3.Cross(Vector3.up, kier) * (Random.value < .5f ? 7f : -7f) * S; w.Pelznij(cel); return Zagrane("waz przez droge") && Zapisz("waz"); } return false; }
    // stado przechodzi przez droge przed czlowiekiem
    bool PrzezDroge(Vector3 g) { if (!Minelo("przez droge", 60f)) return false; foreach (var st in stada) { if (!st || st.Sztuki.Count < 2 || st.Wedruje || st.Zajete || st.Sztuki[0] is Ara || st.Sztuki[0] is Tygrys) continue; var s = st.Srodek; float d = Pl(s, g); if (d < 22f * S || d > 95f * S || Vector3.Dot((s - g).normalized, kier) < .35f || DrogiWyspy.Od(s) > 30f * S) continue; var dr = DrogiWyspy.Najblizszy(s); var k = dr - s; k.y = 0f; if (k.sqrMagnitude < 1f) continue; for (int i = 0; i < 8; i++) if (st.Grunt(dr + Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f) * k.normalized * Random.Range(10f, 20f) * S, out var q)) { st.PrzejdzDo(q, st.Sztuki[0] is Zebra && Random.value < .5f); return Zagrane("przez droge: " + st.name) && Zapisz("przez droge"); } } return false; }

    // ---- sprowadzanie: nikogo tu nie ma, wiec stado z innego konca wyspy przechodzi w to miejsce, poza wzrokiem
    Stado Wolne(string gatunek, Vector3 g, Vector3 cel, int min = 1) { Stado b = null; float bd = 1e9f; foreach (var st in stada) { if (!st || !st.wzor || !st.wzor.name.StartsWith(gatunek) || st.ile < min || Pl(st.Srodek, g) < 170f * S || przeniesione.TryGetValue(st, out float t) && Time.time - t < 90f) continue; bool wid = false; foreach (var z in st.Sztuki) if (z && z.isActiveAndEnabled && Natura.Widac(z.transform.position)) wid = true; if (wid) continue; float d = Pl(st.Srodek, cel) * Random.Range(.7f, 1.3f); if (d < bd) { bd = d; b = st; } } return b; }
    void Przenies(Stado st, Vector3 p) { st.Przenies(p); przeniesione[st] = Time.time; Przeniesien++; foreach (var z in st.Sztuki) if (z && !z.gameObject.activeSelf) z.gameObject.SetActive(true); }
    // suche, rowne miejsce przed czlowiekiem, przy drodze, niewidoczne
    bool Przed(Vector3 g, float od, float doIlu, Stado st, out Vector3 w) { w = g; for (int i = 0; i < 26; i++) { var p = g + Quaternion.Euler(0f, Random.Range(-48f, 48f), 0f) * kier * Random.Range(od, doIlu) * S; if (DrogiWyspy.Sa && Natura.GraczAuto) { var dr = DrogiWyspy.Najblizszy(p); p = dr + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(9f, 22f) * S; } if (!st.Grunt(p, out w) || Pl(w, g) < od * .8f * S || Mathf.Abs(w.y - g.y) > 16f * S || Zasloniete(w) == false) continue; return true; } return false; }
    static readonly RaycastHit[] tr1 = new RaycastHit[6];
    static bool Zasloniete(Vector3 p) { if (!Natura.Widac(p)) return true; var k = Camera.main; if (!k) return true; float d = Vector3.Distance(k.transform.position, p); return d > 60f * S && (Physics.Linecast(k.transform.position, p + Vector3.up * 1.2f, ~(1 << 2 | 1 << 8 | 1 << 29), QueryTriggerInteraction.Ignore) || d > 85f * S && BraxRoslinyMM.Jest); }
    bool Sprowadz(Vector3 g, bool auto, float sz)
    {
        var m = (g - new Vector3(700f, -2.59f, -6500f)) / S; bool saw = m.x > -410f && m.x < -135f && m.z > -165f && m.z < 65f; if (m.y < 1.2f || new Vector2(m.x - 46f, m.z + 126f).magnitude < 60f) return false; /* plaza i wioska maja swoich */ var gat = saw ? new[] { "Zebra", "Zyrafa", "Slon", "Hiena" } : new[] { "Malpa", "Tygrys", "Ara", "Malpa", "Slon", "Zebra", "Hiena" }; int s = Random.Range(0, gat.Length); for (int i = 0; i < gat.Length; i++) { var st = Wolne(gat[(s + i) % gat.Length], g, g); if (!st) continue; if (!Przed(g, auto ? Mathf.Lerp(48f, 80f, sz / 16f) : 36f, auto ? 110f : 70f, st, out var p)) return false; Przenies(st, p); Opis = "sprowadzone: " + st.name; return true; } return false;
    }
}
#endif
