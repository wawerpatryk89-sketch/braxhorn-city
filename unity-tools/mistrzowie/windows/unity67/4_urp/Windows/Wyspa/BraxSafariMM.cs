#if BRAX_WINDOWS
using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;

// KAMERA SAFARI (właściciel 26.12, 23:45: „tak po kolei zwierzęta sprawdzić, jak wyglądają”): Y na padzie albo K. Krzyżak w lewo i prawo przeskakuje od zwierzęcia do zwierzęcia, w górę i w dół zmienia sztukę w stadzie,
// prawa gałka ogląda dookoła, RT / LT bliżej i dalej, B kończy. Zwierzęta gracza wtedy nie widzą i żyją po swojemu. Napisy znikają po chwili, więc nadaje się do nagrywania.
// Pokazy (tylko z pilota): „safari pokaz” = tygrysy bawią się, ryczą i polują na hieny.
[DefaultExecutionOrder(250)]
public sealed class BraxSafariMM : MonoBehaviour
{
    static BraxSafariMM jest; public static bool Trwa => jest && jest.trwa; bool trwa; readonly List<Component> grupy = new List<Component>(); int nr, sztuka; float yaw, pitch = 9f, dal = 4f, chceDal = 4f, odZmiany; Vector3 cel, predk; Zwierze z; Coroutine pokaz; string tytul = ""; float tytulDo; int galkaX, galkaY; bool zPilota;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Start0() { var g = new GameObject("BRAXHORN safari"); DontDestroyOnLoad(g); jest = g.AddComponent<BraxSafariMM>(); }
    static readonly Dictionary<string, string> Nazwy = new Dictionary<string, string> { { "Slon", "SŁOŃ" }, { "Zyrafa", "ŻYRAFA" }, { "Zebra", "ZEBRA" }, { "Tygrys", "TYGRYS" }, { "Hiena", "HIENA" }, { "Krokodyl", "KROKODYL" }, { "Malpa", "MAŁPA" }, { "Ara", "PAPUGA ARA" }, { "WazBoa", "BOA" }, { "PytonZielony", "PYTON ZIELONY" }, { "WazKoralowy", "WĄŻ KORALOWY" }, { "ZolwOlbrzymi", "ŻÓŁW OLBRZYMI" }, { "ZolwMorski", "ŻÓŁW MORSKI" }, { "Krab", "KRAB" }, { "Rekin", "REKIN" }, { "Puchacz", "PUCHACZ" }, { "Bielik", "BIELIK" } };

    public static string Polecenie(string co)
    {
        if (!jest || !Application.isPlaying) return "najpierw graj"; var c = co.Split(' ', ':'); if (co == "safari koniec" || c.Length > 1 && c[1] == "koniec") { jest.Koniec(); return "koniec"; } if (!jest.trwa && !jest.Wlacz()) return "nie ma zwierząt albo gracz zajęty";
        if (c.Length > 2 && c[1] == "scena") { if (!jest.z || jest.z.DzienZ == null) return "to zwierzę nie ma scen"; return jest.z.DzienZ.Wymus(c[2]) ? jest.z.name + ": " + jest.z.DzienZ.scena : "nie ma sceny " + c[2]; }
        if (c.Length > 2 && c[1] == "seria") { int ile = c.Length > 3 && int.TryParse(c[3], out int q1) ? Mathf.Clamp(q1, 1, 12) : 6; float co2 = c.Length > 4 && float.TryParse(c[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float q2) ? Mathf.Clamp(q2, .05f, 5f) : .25f; jest.StartCoroutine(jest.Seria(c[2], ile, co2)); return "seria " + ile + " zdjęć co " + co2 + " s"; }
        if (c.Length > 1 && c[1] == "pokaz") { if (jest.pokaz != null) jest.StopCoroutine(jest.pokaz); jest.zPilota = true; jest.pokaz = jest.StartCoroutine(jest.Pokaz(c.Length > 2 ? c[2] : "")); return "pokaz"; }
        if (c.Length > 1) { int i = jest.grupy.FindIndex(x => x && x.name.Contains(c[1])); if (i < 0) return "nie ma " + c[1]; jest.nr = i; jest.sztuka = 0; jest.Na(); if (c.Length > 2 && float.TryParse(c[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)) jest.yaw = y; if (c.Length > 3 && float.TryParse(c[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float od)) jest.dal = jest.chceDal = od; if (c.Length > 4 && int.TryParse(c[4], out int szt)) { jest.sztuka = szt; jest.Na(); } if (c.Length > 5 && float.TryParse(c[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pi)) jest.pitch = pi; return jest.grupy[i].name + (jest.z ? " / " + jest.z.name + " " + jest.z.Stan : ""); } return "safari, grup " + jest.grupy.Count + ", teraz " + jest.grupy[jest.nr].name;
    }
    // kilka zdjęć jedno po drugim, żeby obejrzeć ruch klatka po klatce (tylko do sprawdzania)
    System.Collections.IEnumerator Seria(string n, int ile, float co) { string kat = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot")); n = new string(n.Where(ch => char.IsLetterOrDigit(ch) || ch == '_').ToArray()); for (int i = 0; i < ile; i++) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kat, n + (i + 1) + ".png")); yield return new WaitForSeconds(co); } }
    bool Wlacz()
    {
        var g = BraxChampionsGry.Gracz; if (!g || !BraxWyspaGra.NaWyspie || g.Martwy) return false; grupy.Clear(); var kam = Camera.main.transform.position; var st = FindObjectsByType<Stado>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Cast<Component>().ToList(); foreach (var r in FindObjectsByType<Rozproszone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) foreach (var q in r.GetComponentsInChildren<Zwierze>(true).GroupBy(x => x.GetType())) st.AddRange(q.Take(3)); if (st.Count == 0) return false;
        // najpierw najbliższe, a gatunki na zmianę
        var kol = st.GroupBy(x => Gat(x)).Select(q => q.OrderBy(x => (x.transform.position - kam).sqrMagnitude).ToList()).OrderBy(q => (q[0].transform.position - kam).sqrMagnitude).ToList(); for (int i = 0; kol.Any(q => q.Count > i); i++) foreach (var q in kol) if (q.Count > i) grupy.Add(q[i]);
        trwa = true; nr = 0; sztuka = 0; Natura.Ukryty = true; Na(); return true;
    }
    static string Gat(Component c) { var s = c as Stado; var w = s && s.wzor ? s.wzor.name : c.GetType().Name; return w; }
    void Koniec() { if (!trwa) return; trwa = false; Natura.Ukryty = false; if (pokaz != null) StopCoroutine(pokaz); pokaz = null; tytul = ""; }
    Zwierze Sztuka() { var c = grupy[nr]; if (!c) return null; if (c is Stado s) { var l = s.Sztuki.Where(x => x).ToList(); return l.Count == 0 ? null : l[((sztuka % l.Count) + l.Count) % l.Count]; } return c as Zwierze; }
    Vector3 Srodek(Zwierze q) => q.transform.position + Vector3.up * q.B.srodek * 1.05f * q.Skala + q.transform.forward * (q.Przod - q.Tyl) * .3f;
    void Na(bool ciecie = true)
    {
        z = Sztuka(); if (!z) return; float dl = z.Przod + z.Tyl; chceDal = dal = Mathf.Clamp(dl * 1.55f + .9f, 1.3f, 13f); cel = Srodek(z); predk = Vector3.zero; pitch = 9f; tytul = Nazwy.TryGetValue(z.GetType().Name, out var n) ? n : z.GetType().Name.ToUpperInvariant(); tytulDo = Time.unscaledTime + 5f; odZmiany = Time.unscaledTime;
        // z której strony widać najlepiej: najmniej pni na drodze wzroku, najchętniej z przodu i z boku, ze słońcem w plecy
        float oc = -1e9f, b = yaw; var sl = RenderSettings.sun ? -RenderSettings.sun.transform.forward : Vector3.up; for (int i = 0; i < 24; i++) { float y = i * 15f; var k = Quaternion.Euler(0f, y, 0f) * Vector3.forward; float w = Vector3.Dot(k, z.transform.forward) * .6f + Vector3.Dot(k, new Vector3(sl.x, 0f, sl.z)) * .8f; var p = cel + k * dal + Vector3.up * dal * .16f; if (Physics.Linecast(cel, p, out var h, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore)) w -= 3f; for (int q = 1; q <= 3; q++) if (Natura.Drzewo(cel + k * dal * q / 3f, 2.2f, out _, out _)) w -= .7f; if (w > oc) { oc = w; b = y; } } yaw = b;
    }
    void Update()
    {
        if (!trwa) { if (BraxWyspaGra.NaWyspie && !BraxInterfejs.Widoczny && !BraxMapaMM.Otwarta && (Input.GetKeyDown(KeyCode.K) || BraxPad.Wcisnal(BraxPad.P.Y))) { var g = BraxChampionsGry.Gracz; if (g && !g.championsCar && !g.vessel && !g.seat && !g.Wstrzymany && !BraxZdrowieMM.Lezy) Wlacz(); } return; }
        if (!BraxWyspaGra.NaWyspie) { Koniec(); return; } if (Time.unscaledTime > odZmiany + .3f && (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Escape) || BraxPad.Wcisnal(BraxPad.P.B) || BraxPad.Wcisnal(BraxPad.P.Y))) { Koniec(); return; }
        // właściciel 27.12, 05:46: „widzę jedno zwierzę, żółwia, nic więcej”: krzyżak na jego padzie nie przełączał. Gatunek zmienia też LB/RB i lewa gałka w bok, sztukę X i lewa gałka góra/dół (Brax i tak wtedy stoi)
        var lg = BraxPad.L; int gx = Mathf.Abs(lg.x) > .6f ? (lg.x > 0f ? 1 : -1) : 0, gy = Mathf.Abs(lg.y) > .6f ? (lg.y > 0f ? 1 : -1) : 0; int fx = gx != 0 && galkaX == 0 ? gx : 0, fy = gy != 0 && galkaY == 0 ? gy : 0; if (Mathf.Abs(lg.x) < .3f || gx != 0) galkaX = gx; if (Mathf.Abs(lg.y) < .3f || gy != 0) galkaY = gy;
        int d = (Input.GetKeyDown(KeyCode.RightArrow) || BraxPad.Wcisnal(BraxPad.P.Prawo) || BraxPad.Wcisnal(BraxPad.P.RB) || fx > 0 ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || BraxPad.Wcisnal(BraxPad.P.Lewo) || BraxPad.Wcisnal(BraxPad.P.LB) || fx < 0 ? 1 : 0), s = (Input.GetKeyDown(KeyCode.UpArrow) || BraxPad.Wcisnal(BraxPad.P.Gora) || BraxPad.Wcisnal(BraxPad.P.X) || fy > 0 ? 1 : 0) - (Input.GetKeyDown(KeyCode.DownArrow) || BraxPad.Wcisnal(BraxPad.P.Dol) || fy < 0 ? 1 : 0); if ((d != 0 || s != 0) && pokaz != null) { StopCoroutine(pokaz); pokaz = null; }
        if (d != 0) { for (int i = 0; i < grupy.Count; i++) { nr = (nr + d + grupy.Count) % grupy.Count; if (Sztuka()) break; } sztuka = 0; Na(); } else if (s != 0) { sztuka += s; Na(); }
        var g2 = BraxPad.R; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); yaw += g2.x * 120f * dt; pitch = Mathf.Clamp(pitch - g2.y * 80f * dt, -6f, 62f); if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) { var m = Input.mousePositionDelta; yaw += m.x * .2f; pitch = Mathf.Clamp(pitch - m.y * .15f, -6f, 62f); } chceDal = Mathf.Clamp(chceDal * (1f + (BraxPad.LT - BraxPad.RT) * dt * 1.2f - Input.mouseScrollDelta.y * .08f), .8f, 26f); dal = Mathf.Lerp(dal, chceDal, 1f - Mathf.Exp(-dt * 6f));
    }
    void LateUpdate()
    {
        if (!trwa) return; var k = Camera.main; if (!k) return; if (!z) { Na(); if (!z) return; } cel = Vector3.SmoothDamp(cel, Srodek(z), ref predk, z.Stan == "Biegnie" ? .10f : .22f); var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-pitch, 0f, 0f) * Vector3.forward; var p = cel + q * dal; if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var h, 7f, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore) && h.collider is TerrainCollider && p.y < h.point.y + .35f) p.y = h.point.y + .35f; k.transform.SetPositionAndRotation(p, Quaternion.LookRotation(cel - p));
    }
    void OnGUI()
    {
        if (!trwa || Event.current.type != EventType.Repaint) return; float a = Mathf.Clamp01(tytulDo - Time.unscaledTime); if (a <= 0f) return; float H = Screen.height, W = Screen.width; var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, a); var st = BraxGui.Styl(Mathf.RoundToInt(H * .034f), true, TextAnchor.MiddleCenter); BraxGui.Napis(new Rect(0f, H * .84f, W, H * .05f), tytul, st, new Color(1f, 1f, 1f, a)); var s2 = BraxGui.Styl(Mathf.RoundToInt(H * .021f), false, TextAnchor.MiddleCenter); BraxGui.Napis(new Rect(0f, H * .89f, W, H * .04f), BraxPC.Pad ? BraxPad.Podpisz("{LB} {RB} albo lewa gałka w bok: inne zwierzę  ·  {X}: następna sztuka  ·  prawa gałka: dookoła  ·  {RT} bliżej  {LT} dalej  ·  {B} koniec") : "strzałki: inne zwierzę  ·  myszka: dookoła  ·  kółko: bliżej  ·  K koniec", s2, new Color(.9f, .95f, .92f, a)); GUI.color = c;
    }
    void Tytul(string t) { tytul = t; tytulDo = Time.unscaledTime + 4f; }

    // ---------------- pokaz: zabawa, ryk, polowanie na hieny ----------------
    IEnumerator Pokaz(string co)
    {
        var ty = grupy.OfType<Stado>().Where(x => x.wzor && x.wzor.name == "Tygrys").OrderBy(x => (x.transform.position - Poz(co)).sqrMagnitude).FirstOrDefault(); if (!ty) { Tytul("nie ma tygrysów"); yield break; } nr = grupy.IndexOf(ty); sztuka = 0; Na(); float cz = Time.time + 12f; while (Time.time < cz && (!z || !z.isActiveAndEnabled)) { Na(); yield return new WaitForSeconds(.3f); } yield return new WaitForSeconds(1.5f);
        if (co == "" || co == "zabawa") { Tytul("TYGRYSY: ZABAWA"); if (z.mozg?.dzien is TygrysDzien d) { d.Zacznij("zabawa (pokaz)", d.Pokaz_Zabawa()); chceDal = 7f; pitch = 14f; cz = Time.time + 95f; while (Time.time < cz && d.scena != "") yield return null; } }
        if (co == "" || co == "ryk") { Tytul("TYGRYS: RYK"); if (z.mozg?.dzien is TygrysDzien d) { Na(); chceDal = 4.2f; d.Zacznij("ryk (pokaz)", d.Pokaz_Ryk()); cz = Time.time + 20f; while (Time.time < cz && d.scena != "") yield return null; } }
        if (co == "" || co == "polowanie")
        {
            for (int proba = 0; proba < 4; proba++)
            {
                var hi = grupy.OfType<Stado>().Where(x => x.wzor && x.wzor.name == "Hiena").OrderBy(x => (x.transform.position - ty.transform.position).sqrMagnitude).FirstOrDefault(); if (!hi) break; if (Vector3.Distance(hi.transform.position, z.transform.position) > 75f * z.Skala) { Vector3 q = hi.transform.position; bool ok = false; for (int i = 0; i < 40 && !ok; i++) { var u = Quaternion.Euler(0f, i * 47f, 0f) * Vector3.forward * (46f + i * .3f) * z.Skala; ok = ty.Grunt(hi.transform.position + u, out q); } if (ok) { ty.Przenies(q); Na(); yield return new WaitForSeconds(1.5f); } }
                var of = hi.Sztuki.Where(x => x && x.mozg_Zyje).OrderBy(x => (x.transform.position - z.transform.position).sqrMagnitude).FirstOrDefault(); if (!of) break; Tytul("TYGRYS POLUJE NA HIENY"); Na(); chceDal = 9f; pitch = 27f; /* z gory: przy 12 stopniach kamera siedziala w wysokiej trawie i nic nie bylo widac */ z.mozg.Zapoluj(of); cz = Time.time + 80f; while (Time.time < cz && (z.mozg.co == Charakter.Zamiar.Skrada || z.mozg.co == Charakter.Zamiar.Goni || z.mozg.co == Charakter.Zamiar.Skok)) yield return null; if (z.mozg.co == Charakter.Zamiar.Zer) { Tytul("ZDOBYCZ"); yield return new WaitForSeconds(25f); break; } Tytul("UCIEKŁA"); yield return new WaitForSeconds(7f);
            }
        }
        pokaz = null; if (zPilota) { zPilota = false; yield return new WaitForSeconds(6f); if (pokaz == null && trwa) Koniec(); }      // pokaz puszczony z pilota: kamera sama oddaje Braxa (27.12, 05:45 właściciel został z zablokowanym padem w liściach)
    }
    static Vector3 Poz(string co) => Camera.main ? Camera.main.transform.position : Vector3.zero;
}
#endif
