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
        if (!jest || !Application.isPlaying) return "najpierw graj"; var c = co.Split(' ', ':'); if (c.Length > 1 && c[1] == "slizg") { string w0 = slizgi.Length == 0 ? "brak pomiarów" : "ślizg stóp" + slizgi; slizgi.Clear(); return w0; } if (co == "safari koniec" || c.Length > 1 && c[1] == "koniec") { jest.Koniec(); return "koniec"; } if (!jest.trwa && !jest.Wlacz()) return "nie ma zwierząt albo gracz zajęty";
        if (c.Length > 2 && c[1] == "scena") { if (!jest.z || jest.z.DzienZ == null) return "to zwierzę nie ma scen"; return jest.z.DzienZ.Wymus(c[2]) ? jest.z.name + ": " + jest.z.DzienZ.scena : "nie ma sceny " + c[2]; }
        if (c.Length > 2 && c[1] == "seria") { int ile = c.Length > 3 && int.TryParse(c[3], out int q1) ? Mathf.Clamp(q1, 1, 12) : 6; float co2 = c.Length > 4 && float.TryParse(c[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float q2) ? Mathf.Clamp(q2, .05f, 5f) : .25f; jest.StartCoroutine(jest.Seria(c[2], ile, co2)); return "seria " + ile + " zdjęć co " + co2 + " s"; }
        // do zdjęć: całe stado rusza w jedną stronę: safari idz Slon 1 (1 = biegiem)
        if (c.Length > 2 && c[1] == "idz") { if (jest.pokaz != null) { jest.StopCoroutine(jest.pokaz); jest.pokaz = null; } int gi = jest.grupy.FindIndex(x => x && x.name.Contains(c[2])); if (gi < 0) return "nie ma " + c[2]; jest.nr = gi; jest.sztuka = 0; jest.Na(); return jest.Rusz(c.Length > 3 && c[3] == "1"); }
        if (c.Length > 2 && c[1] == "przeglad") { if (jest.pokaz != null) jest.StopCoroutine(jest.pokaz); jest.pokaz = jest.StartCoroutine(jest.Przeglad(c[2], c.Length > 3 && int.TryParse(c[3], out int ps) ? ps : 0)); return "przegląd ruchów " + c[2]; }
        if (c.Length > 1 && c[1] == "pien")
        {
            float pr = c.Length > 2 && float.TryParse(c[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float p0) ? Mathf.Clamp(p0, .15f, 2f) : .22f; int pile = c.Length > 3 && int.TryParse(c[3], out int p1) ? Mathf.Clamp(p1, 1, 60) : 24; float pco = c.Length > 4 && float.TryParse(c[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float p2) ? Mathf.Clamp(p2, .1f, 6f) : .75f;
            var wz = FindObjectsByType<Malpa>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(x => x.mozg_Zyje && x.MaDrzewa && x.Drzewo_ == Malpa.Dr.Nie); if (!wz) return "nie ma małpy z klipami drzewnymi"; var gr = BraxChampionsGry.Gracz; if (!gr) return "nie ma gracza";
            if (jest.pokaz != null) jest.StopCoroutine(jest.pokaz); jest.Sprzatnij(); jest.zPilota = true; jest.pokaz = jest.StartCoroutine(jest.ProbaPnia(wz, gr.transform, pr, pile, pco)); return "próba na pniu o promieniu " + pr.ToString("F2") + " m, wzór " + wz.name + ", skala " + wz.Skala.ToString("F2");
        }
        if (c.Length > 1 && c[1] == "drzewo")
        {
            int ds = c.Length > 2 && int.TryParse(c[2], out int ds0) ? ds0 : -1; Malpa ma = null; int gi = -1;
            // -1: ta małpa, która ma najbliżej do pnia (żeby nie czekać, aż przejdzie pół dżungli)
            if (ds < 0) { float naj = 1e9f; for (int g2 = 0; g2 < jest.grupy.Count; g2++) { var st2 = jest.grupy[g2] as Stado; if (!st2) continue; var l2 = st2.Sztuki.Where(x => x).ToList(); for (int k2 = 0; k2 < l2.Count; k2++) { var m2 = l2[k2] as Malpa; if (!m2 || !m2.mozg_Zyje) continue; float d2 = m2.DoPnia(60f); if (d2 < naj) { naj = d2; ma = m2; gi = g2; ds = k2; } } } if (!ma) return "żadna małpa nie ma pnia w pobliżu"; }
            else { gi = jest.grupy.FindIndex(x => x && x.name.Contains("Malpa")); if (gi < 0) return "nie ma małp"; }
            jest.nr = gi; jest.sztuka = ds; jest.Na(); ma = jest.z as Malpa; if (!ma) return "to nie małpa";
            int ile = c.Length > 3 && int.TryParse(c[3], out int di) ? Mathf.Clamp(di, 1, 40) : 12; float co3 = c.Length > 4 && float.TryParse(c[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dc) ? Mathf.Clamp(dc, .1f, 6f) : 1.5f;
            if (ma.mozg != null && ma.mozg.dzien != null) ma.mozg.dzien.Przerwij(); float dp = ma.DoPnia(60f); bool ok = ma.Drzewo_ != Malpa.Dr.Nie || ma.NaDrzewo(null, 60f, true); if (jest.pokaz != null) jest.StopCoroutine(jest.pokaz); jest.zPilota = true; jest.pokaz = jest.StartCoroutine(jest.NaDrzewie(ma, ile, co3));
            return ma.name + ": klipy drzewne " + ma.MaDrzewa + ", do pnia " + dp.ToString("F1") + " m, " + (ok ? "stan " + ma.Drzewo_ : "nie znalazła pnia w pobliżu");
        }
        if (c.Length > 1 && c[1] == "pokaz") { if (jest.pokaz != null) jest.StopCoroutine(jest.pokaz); jest.zPilota = true; jest.pokaz = jest.StartCoroutine(jest.Pokaz(c.Length > 2 ? c[2] : "")); return "pokaz"; }
        if (c.Length > 1) { int i = jest.grupy.FindIndex(x => x && x.name.Contains(c[1])); if (i < 0) return "nie ma " + c[1]; jest.nr = i; jest.sztuka = 0; jest.Na(); if (c.Length > 2 && float.TryParse(c[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y)) jest.yaw = y; if (c.Length > 3 && float.TryParse(c[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float od)) jest.dal = jest.chceDal = od; if (c.Length > 4 && int.TryParse(c[4], out int szt)) { jest.sztuka = szt; jest.Na(); } if (c.Length > 5 && float.TryParse(c[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pi)) jest.pitch = pi; return jest.grupy[i].name + (jest.z ? " / " + jest.z.name + " " + jest.z.Stan : ""); } return "safari, grup " + jest.grupy.Count + ", teraz " + jest.grupy[jest.nr].name;
    }
    // kilka zdjęć jedno po drugim, żeby obejrzeć ruch klatka po klatce (tylko do sprawdzania)
    System.Collections.IEnumerator Seria(string n, int ile, float co) { string kat = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot")); n = new string(n.Where(ch => char.IsLetterOrDigit(ch) || ch == '_').ToArray()); for (int i = 0; i < ile; i++) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kat, n + (i + 1) + ".png")); yield return new WaitForSeconds(co); } }
    // POMIAR ŚLIZGU STÓP (27.12.2026): ile stopa przesuwa się po ziemi w chwili, gdy na niej stoi. 0% = stoi jak wbita. Plus: ciało idzie szybciej niż krok (stopa jedzie do przodu),
    // minus: wolniej (stopa cofa się). Stopy wybiera sam: do czterech najniższych kości, które leżą daleko od siebie i chodzą w przód i w tył. Wynik: zwyspa safari:slizg
    static readonly System.Text.StringBuilder slizgi = new System.Text.StringBuilder();
    System.Collections.IEnumerator Slizg(Zwierze q, string ruch, float czas)
    {
        var sk = q.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => x.bones != null).OrderByDescending(x => x.bones.Length).FirstOrDefault(); if (!sk) yield break; var ko = sk.bones.Where(b => b).ToArray(); int n = ko.Length; if (n == 0) yield break;
        var prob = new List<Vector3[]>(); var cialo = new List<Vector3>(); var doCiala = new List<Matrix4x4>(); float kon = Time.time + czas, t0 = Time.time; var ter = Terrain.activeTerrain; string gat = q.GetType().Name;
        while (Time.time < kon && q && (q.Stan == "Chodzi" || q.Stan == "Biegnie")) { var kl = new Vector3[n]; for (int i = 0; i < n; i++) kl[i] = ko[i].position; prob.Add(kl); cialo.Add(q.transform.position); doCiala.Add(q.transform.worldToLocalMatrix); yield return null; }
        float trwalo = Time.time - t0; int K = prob.Count; if (!q || K < 20) { slizgi.Append(" | ").Append(gat).Append(' ').Append(ruch).Append(": za krótko (").Append(K).Append(" klatek)"); yield break; }
        float dl = q.Przod + q.Tyl, sk_ = q.Skala, prog = Mathf.Clamp(dl * .03f, .012f, .07f); var minH = new float[n]; var hh = new float[K][]; var lz0 = new float[n]; var lz1 = new float[n]; var sr = new Vector3[n];
        for (int i = 0; i < n; i++) { minH[i] = 1e9f; lz0[i] = 1e9f; lz1[i] = -1e9f; }
        for (int k = 0; k < K; k++) { hh[k] = new float[n]; for (int i = 0; i < n; i++) { var p = prob[k][i]; float g = ter ? ter.SampleHeight(p) + ter.transform.position.y : cialo[k].y; if (Mathf.Abs(g - cialo[k].y) > dl) g = cialo[k].y; float h = p.y - g; hh[k][i] = h; if (h < minH[i]) minH[i] = h; var l = doCiala[k].MultiplyPoint3x4(p) * sk_; sr[i] += l / K; if (l.z < lz0[i]) lz0[i] = l.z; if (l.z > lz1[i]) lz1[i] = l.z; } }
        var kol = Enumerable.Range(0, n).Where(i => lz1[i] - lz0[i] > dl * .08f).OrderBy(i => minH[i]).ToList(); var st = new List<int>(); foreach (int i in kol) { if (st.Count >= 4) break; if (st.All(j => (sr[i] - sr[j]).magnitude > dl * .16f)) st.Add(i); }
        float droga = 0f; for (int k = 1; k < K; k++) { var b = cialo[k] - cialo[k - 1]; b.y = 0f; droga += b.magnitude; } float v = droga / Mathf.Max(.01f, trwalo), wzdluz = 0f, pod = 0f; int klatek = 0; var opis = new List<string>();
        foreach (int i in st)
        {
            float a1 = 0f, b1 = 0f; int kl = 0; for (int k = 1; k < K; k++) { if (hh[k][i] > minH[i] + prog || hh[k - 1][i] > minH[i] + prog) continue; var b = cialo[k] - cialo[k - 1]; b.y = 0f; float bm = b.magnitude; if (bm < 1e-5f) continue; var d = prob[k][i] - prob[k - 1][i]; d.y = 0f; a1 += Vector3.Dot(d, b) / bm; b1 += bm; kl++; }
            if (kl < 4 || b1 < 1e-4f) continue; wzdluz += a1; pod += b1; klatek += kl; opis.Add(ko[i].name + " " + (a1 / b1 * 100f).ToString("+0;-0") + "%");
        }
        slizgi.Append(" | ").Append(gat).Append(' ').Append(ruch).Append(": ").Append(v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(" m/s (").Append((v * 3.6f).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append(" km/h), skala ").Append(sk_.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        if (pod > 0f) slizgi.Append(", ślizg ").Append((wzdluz / pod * 100f).ToString("+0;-0")).Append("% [").Append(string.Join(", ", opis)).Append("], podparcie ").Append((klatek * 100 / Mathf.Max(1, st.Count * K)).ToString()).Append("%"); else slizgi.Append(", nie znalazłem stóp na ziemi");
    }
    // STANOWISKO PRÓB (właściciel 27.12.2026, 05:55: „masz każde ruchy sprawdzać… w Unity, czy to dobrze wygląda”; 05:56 o gorylu: „musi sprawdzić, jak on funkcjonuje po drzewach”):
    // w dżungli zwierzę zasłania trawa i krzaki, więc ruch na pniu oglądam na czystym miejscu: 7 m przed graczem staje próbny pień (walec), obok kopia małpy z gry.
    // Kopia robi to samo, co w dżungli (ten sam kod: wskok, wspinanie, wiszenie, zejście). Zdjęcia: pilot\dr_<nr>.png. Sprząta „zwyspa safari:koniec”.
    readonly List<GameObject> proby = new List<GameObject>(); void Sprzatnij() { foreach (var o in proby) if (o) Destroy(o); proby.Clear(); grupy.RemoveAll(x => !x || x.name == "Malpa próbna"); }
    System.Collections.IEnumerator ProbaPnia(Malpa wz, Transform gr, float r, int ile, float co)
    {
        string kat = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot")); var f = gr.forward; f.y = 0f; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; var os = gr.position + f * 7f; if (Physics.Raycast(os + Vector3.up * 4f, Vector3.down, out var h, 30f, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore)) os.y = h.point.y;
        float wys = 6f; var pien = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pien.name = "próbny pień"; pien.transform.position = os + Vector3.up * wys * .5f; pien.transform.localScale = new Vector3(r * 2f, wys * .5f, r * 2f); pien.GetComponent<Renderer>().material.color = new Color(.33f, .24f, .16f); proby.Add(pien);
        var kl = Instantiate(wz.gameObject, os - f * (r + 1.5f) + Vector3.Cross(Vector3.up, f) * .5f, Quaternion.LookRotation(f)); kl.name = "Malpa próbna"; kl.transform.localScale = wz.transform.lossyScale; proby.Add(kl); var m = kl.GetComponent<Malpa>(); m.NowaSkala(kl.transform.lossyScale.y);
        yield return null; if (!trwa) { Wlacz(); } grupy.Add(m); nr = grupy.Count - 1; sztuka = 0; Na(); Tytul("MAŁPA NA PNIU (PRÓBA)"); chceDal = dal = 2.6f; pitch = 4f; float baza = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        yield return new WaitForSeconds(.6f); bool ok = m && m.NaPien(os, r, wys, false, true, 3.2f); if (!ok) Tytul("małpa nie weszła na próbny pień");
        var katy = new[] { 90f, -90f, 180f, 135f, -135f };
        for (int j = 1; j <= ile && m; j++) { yaw = baza + katy[(j - 1) / 2 % katy.Length]; yield return new WaitForSeconds(co * .5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kat, "dr_" + j + ".png")); yield return new WaitForSeconds(co * .5f); }
        pokaz = null;      // kopia i pień zostają do „safari:koniec”, żeby dało się jeszcze odczytać ślad (zwyspa malpy)
    }
    // MAŁPA NA DRZEWIE (właściciel 27.12.2026, 05:54: „róbcie te ruchy odpowiednio po drzewu… dopiero powiedz mi”): wybrana sztuka wchodzi na najbliższy pień,
    // kamera patrzy na przemian z boku i ze skosu, zdjęcia idą do pilot\dr_<nr>.png. Tylko do sprawdzania.
    System.Collections.IEnumerator NaDrzewie(Malpa q, int ile, float co)
    {
        string kat = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot")); Tytul("MAŁPA NA DRZEWIE"); chceDal = dal = 4.2f; pitch = 14f;
        // na czas sprawdzania trawa jest wyłączona: z poziomu małpy zasłania wszystko
        var tereny = Terrain.activeTerrains; var trawa = tereny.Select(x => x.detailObjectDistance).ToArray(); foreach (var x in tereny) x.detailObjectDistance = 0f;
        try { for (int j = 1; j <= ile && q; j++) { yaw = q.transform.eulerAngles.y + (j % 3 == 0 ? 150f : j % 3 == 1 ? 90f : -90f); yield return new WaitForSeconds(co * .5f); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kat, "dr_" + j + ".png")); yield return new WaitForSeconds(co * .5f); } }
        finally { for (int k = 0; k < tereny.Length; k++) if (tereny[k]) tereny[k].detailObjectDistance = trawa[k]; }
        pokaz = null; Koniec();
    }
    // PRZEGLĄD RUCHÓW (właściciel 27.12.2026, 05:55: „masz każde ruchy sprawdzać, każdej postaci, czy zwierzęta, w Unity, czy to dobrze wygląda”):
    // wybrana sztuka robi po kolei każdy swój ruch, kamera patrzy z boku, zdjęcia idą do pilot\rv_<gatunek>_<ruch><nr>.png. Na końcu zwierzę wraca do swojego życia, a kamera oddaje sterowanie.
    string Rusz(bool bieg)
    {
        var q0 = z; if (!q0) return "brak"; var stado = grupy[nr] as Stado; var l = stado ? stado.Sztuki.Where(x => x && (x.transform.position - q0.transform.position).magnitude < 45f).ToList() : new List<Zwierze> { q0 }; Vector3 kier = Vector3.zero; float naj = 0f;
        for (int k = 0; k < 24; k++) { var d = Quaternion.Euler(0f, k * 15f, 0f) * q0.transform.forward; float m = 0f; for (int j = 1; j <= 8; j++) { float x = j * 5f; if (!q0.Grunt(q0.transform.position + d * x, out var g) || Physics.Linecast(q0.transform.position + Vector3.up * 1.2f, g + Vector3.up * 1.2f, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore)) break; m = x; } m -= k * .01f; if (m > naj) { naj = m; kier = d; } }
        if (naj < 8f) return "brak drogi dla " + q0.name; int n = 0; foreach (var q in l) { if (q.mozg != null) { q.mozg.dzien?.Przerwij(); q.mozg.Komenda = true; } else if (q.DzienZ != null) q.DzienZ.Przerwij(); if (q.Grunt(q.transform.position + kier * (naj - 1f), out var cel)) { q.RozkazIdz(cel, bieg, 1f); n++; } }
        return q0.name + " i stado " + n + ", droga " + naj.ToString("F0") + " m, kierunek " + Quaternion.LookRotation(kier).eulerAngles.y.ToString("F0") + ", miejsce " + q0.transform.position.ToString("F0");
    }
    System.Collections.IEnumerator Przeglad(string gat, int szt)
    {
        int i = grupy.FindIndex(x => x && x.name.Contains(gat)); if (i < 0) { pokaz = null; yield break; } nr = i; sztuka = szt; Na(); var q = z; if (!q) { pokaz = null; yield break; }
        string kat = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot")); System.Action<string> Zdj = n => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(kat, "rv_" + gat + "_" + n + ".png"));
        Tytul("PRZEGLĄD RUCHÓW: " + (Nazwy.TryGetValue(q.GetType().Name, out var nz) ? nz : gat.ToUpperInvariant())); if (q.mozg != null) { q.mozg.dzien?.Przerwij(); q.mozg.Komenda = true; } else if (q.DzienZ != null) q.DzienZ.Przerwij();
        float dl = q.Przod + q.Tyl; chceDal = dal = Mathf.Clamp(dl * 2.1f + 1.2f, 1.6f, 17f); pitch = 9f;
        if (q is Czworonog || q is Malpa)
        {
            foreach (var st in new[] { "Stoi", "Rozglada_sie", "Je", "Spi", "Reaguje" })
            {
                if (!q) break; yaw = q.transform.eulerAngles.y + 50f; q.Rozkaz(st, 7f, .3f); yield return new WaitForSeconds(2.3f); Zdj(st + "1"); yield return new WaitForSeconds(2.3f); if (!q) break; yaw = q.transform.eulerAngles.y + 110f; yield return new WaitForSeconds(.5f); Zdj(st + "2"); yield return new WaitForSeconds(.3f);
            }
            foreach (var (n, bieg, m, co) in new[] { ("Chodzi", false, 7f, .3f), ("Biegnie", true, 24f, .11f) })
            {
                if (!q) break; Vector3 c2 = default; bool ok = false; for (int k = 0; k < 12 && !ok; k++) { var kier = Quaternion.Euler(0f, k * 30f, 0f) * q.transform.forward; ok = q.Grunt(q.transform.position + kier * m * q.Skala, out c2) && !Physics.Linecast(q.transform.position + Vector3.up * q.Skala, c2 + Vector3.up * q.Skala, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore); }
                if (!ok) continue; q.RozkazIdz(c2, bieg, 1f); yield return new WaitForSeconds(bieg ? 1.1f : 1.8f); StartCoroutine(Slizg(q, n, bieg ? 1.6f : 3f));
                for (int j = 1; j <= 5 && q; j++) { yaw = q.transform.eulerAngles.y + 90f; yield return null; Zdj(n + j); yield return new WaitForSeconds(co); }
                yield return new WaitForSeconds(1.5f);
            }
        }
        else for (int j = 1; j <= 10 && q; j++) { yield return new WaitForSeconds(2.2f); Zdj("zycie" + j); }      // ptaki, węże, to co pływa: ich własne życie w odstępach
        if (q && q.mozg != null) q.mozg.Luz(); pokaz = null; Koniec();
    }
    bool Wlacz()
    {
        var g = BraxChampionsGry.Gracz; if (!g || !BraxWyspaGra.NaWyspie || g.Martwy) return false; grupy.Clear(); var kam = Camera.main.transform.position; var st = FindObjectsByType<Stado>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Cast<Component>().ToList(); foreach (var r in FindObjectsByType<Rozproszone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) foreach (var q in r.GetComponentsInChildren<Zwierze>(true).GroupBy(x => x.GetType())) st.AddRange(q.Take(3)); if (st.Count == 0) return false;
        // najpierw najbliższe, a gatunki na zmianę
        var kol = st.GroupBy(x => Gat(x)).Select(q => q.OrderBy(x => (x.transform.position - kam).sqrMagnitude).ToList()).OrderBy(q => (q[0].transform.position - kam).sqrMagnitude).ToList(); for (int i = 0; kol.Any(q => q.Count > i); i++) foreach (var q in kol) if (q.Count > i) grupy.Add(q[i]);
        trwa = true; nr = 0; sztuka = 0; Natura.Ukryty = true; Na(); return true;
    }
    static string Gat(Component c) { var s = c as Stado; var w = s && s.wzor ? s.wzor.name : c.GetType().Name; return w; }
    void Koniec() { Sprzatnij(); if (!trwa) return; trwa = false; Natura.Ukryty = false; if (pokaz != null) StopCoroutine(pokaz); pokaz = null; tytul = ""; }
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
