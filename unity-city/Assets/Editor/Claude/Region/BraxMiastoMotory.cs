using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// MOTOCYKLE I ROWERY WŁAŚCICIELA (12.11.2026, 01:30: „Tu masz motory globalnie do wszystkich miast, rejonów”; 01:32: „rowery
// globalnie dla całej gry”; 02:05: „dokończ to, co masz”). Modele z paczek globalnych Tripo (pojazdy_motory_01: sportowy,
// naked, adventure z kuframi, cruiser, turystyczny; pojazdy_rowery_01: fatbike, trekkingowy elektryczny) — prawdziwe metry
// × K, przód +Z, podstawa w środku obrysu na y = 0.
//  • Motocykle na stanowiskach parkingu: dwa obok siebie w poprzek stanowiska (kierownice się nie stykają), tyłem do
//    krawężnika, przodem do alejki; pochylone 6° na stopce bocznej (obrót wokół osi wzdłużnej przez styk kół).
//  • Rowery: stoją w lokalu (warsztat rowerowy) — nie na chodniku (zasada 11.11: na chodnikach tylko kosze).
// Bez paczki (brak klucza w CI): 0 i miejsce wraca do aut. Kolizja z obrysu, LOD (znikają przy ~1.5 % ekranu).
// Wspólne dla innych rejonów (kopiować): NaStanowisku, Motor, RowerJazda, Hulajnoga, Stacja, Rower (statyczny).
internal static class BraxMiastoMotory
{
    static float K => BraxClaudeOsiedle.K;
    public const string PaczkaMotory = "pojazdy_motory_01", PaczkaRowery = "pojazdy_rowery_01";
    public static readonly string[] Motory = { "motor_sportowy_czerwony", "motor_naked_grafitowy", "motor_adventure_bezowy_kufry", "motor_cruiser_bordowy", "motor_turystyczny_granatowy" };
    public static readonly string[] Rowery = { "rower_fatbike_czarny", "rower_trekking_elektryczny_czarny" };
    public static bool SaMotory => BraxMiastoAssety.Jest(PaczkaMotory);
    // 18.11 15:13 (właściciel, zip z dwoma GLB: „To jest samochód. Popraw go… I ten motor wstaw i ten samochód wstawisz tak samo…
    // do jeżdżenia po mieście”): paczka pojazdy_wlasciciela_01 — ścigacz z kołami jako węzły modelu (kolo_przednie / kolo_tylne,
    // oś w piaście) i auto BRAXHORN (skret_lp / skret_pp z kolo_lp / kolo_pp, kolo_lt / kolo_pt). Przygotowane poza Unity skryptami
    // z paczki (oryginal/pojazd_motor_scigacz.py, pojazd_auto_braxhorn.py).
    public const string PaczkaWlasciciela = "pojazdy_wlasciciela_01", ScigaczWlasciciela = "motor_scigacz_czerwony", AutoWlasciciela = "auto_braxhorn_czarne";
    public static bool SaPojazdyWlasciciela => BraxMiastoAssety.Jest(PaczkaWlasciciela);

    /// <summary>Motocykle na stanowisku (c = środek stanowiska na nawierzchni, przod = kierunek wjazdu auta, rozmiar.x = szerokość
    /// w poprzek): ile ≤ 2 sztuk od modelu nr od — DO JAZDY (12.11 02:32). Zwraca liczbę postawionych.</summary>
    public static int NaStanowisku(Transform rodzic, Vector3 c, Vector3 przod, Vector2 rozmiar, int od, int ile)
    {
        if (!SaMotory) return 0;
        przod.y = 0f; przod.Normalize(); var bok = Vector3.Cross(Vector3.up, przod).normalized;
        ile = Mathf.Clamp(ile, 1, 2); int n = 0; float krok = rozmiar.x / ile;
        for (int i = 0; i < ile; i++)
        {
            var p = c + bok * ((i + .5f) * krok - rozmiar.x * .5f) + przod * ((i % 2 == 0 ? .2f : -.2f) * K);
            if (Motor(rodzic, (od + i) % Motory.Length, p, Quaternion.LookRotation(-przod, Vector3.up).eulerAngles.y + (i == 0 ? -5f : 6f))) n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ JAZDA (właściciel 12.11 02:32: „Zrób tak, żeby Brax mógł nim
    // jeździć. Żeby nie musiał chodzić pieszo. Hulajnogi, motory, rowery. Zrób to i puszczamy”). Pojazd = korzeń z BraxVessel
    // (tryb lad), w nim model (z paczki Tripo albo z kodu), kolizja, uchwyty kierownicy (cele dłoni), siedzisko. Akcja: WSIĄDŹ
    // przy pojeździe (3.2 m), joystick: gaz / hamulec / kierownica, ZEJDŹ — pojazd zostaje na stopce tam, gdzie go zostawiono.
    static BraxVessel Korzen(Transform rodzic, string nazwa, Vector3 p, float yaw, string label, float dl, float szer)
    {
        var g = new GameObject(nazwa); g.transform.SetParent(rodzic, true); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        var v = g.AddComponent<BraxVessel>();
        v.lad = true; v.label = label; v.waterY = -1000f; v.draft = 0f; v.length = dl; v.width = szer; v.wejscie = Vector3.zero;
        return v;
    }
    static Transform Marker(Transform v, string n, Vector3 lokalnie)
    { var t = new GameObject(n).transform; t.SetParent(v, false); t.localPosition = lokalnie; return t; }
    static void Kolizja(Transform v, Vector3 lo, Vector3 hi)
    { var c = new GameObject("kolizja pojazdu").AddComponent<BoxCollider>(); c.transform.SetParent(v, false); c.center = (lo + hi) * .5f; c.size = hi - lo; }

    /// <summary>Motocykl do jazdy (nr modelu 0–4). null = brak paczki.</summary>
    public static BraxVessel Motor(Transform rodzic, int nr, Vector3 p, float yaw) => Motor(rodzic, PaczkaMotory, Motory[Mathf.Abs(nr) % Motory.Length], p, yaw);

    static BraxVessel Motor(Transform rodzic, string paczka, string plik, Vector3 p, float yaw)
    {
        var m = BraxMiastoAssety.Jest(paczka) ? BraxMiastoAssety.Model(paczka, plik) : null; if (!m) return null;
        var o = BraxMiastoAssety.Postaw(rodzic, m, "model · " + plik, p, yaw, 1f, false, true); if (!o) return null;
        var b = BraxMiastoAssety.Granice(o); float L = b.size.z > b.size.x ? b.size.z : b.size.x, H = b.size.y;
        var v = Korzen(rodzic, "Motocykl do jazdy · " + plik, p, yaw, "MOTOR", L, .9f * K);
        o.transform.SetParent(v.transform, true);
        v.maxSpeed = 24f; v.accel = 6.5f; v.turnRate = 72f; v.maxPrzechyl = 40f; v.stopka = 7f; v.dzwiek = "MOTOR"; v.sit = true;
        v.rozstaw = .68f * L; v.rKola = .31f * K;
        bool scigacz = plik == ScigaczWlasciciela;
        // ścigacz właściciela: siodło i kierownica zmierzone na jego modelu (siodło 0.85 m, z −0.27; manetki ±0.30, 0.84, z 0.45)
        v.seat = scigacz ? new Vector3(0f, .85f * K, -.27f * K) : new Vector3(0f, .6f * H, -.08f * L);
        v.leftGrip = Marker(v.transform, "uchwyt lewy", scigacz ? new Vector3(-.30f * K, .84f * K, .45f * K) : new Vector3(-.32f * K, .76f * H, .3f * L));
        v.rightGrip = Marker(v.transform, "uchwyt prawy", scigacz ? new Vector3(.30f * K, .84f * K, .45f * K) : new Vector3(.32f * K, .76f * H, .3f * L));
        Kolizja(v.transform, new Vector3(-.3f * K, .1f, -.45f * L), new Vector3(.3f * K, .85f * H, .45f * L));
        // 18.11 (właściciel 14:49: „Zrób mi motor, w którym się kręcą koła”): koła = węzły modelu kolo_przednie / kolo_tylne (oś
        // w piaście) — przygotowane poza Unity na jego modelu. Motocykle paczki pojazdy_motory_01 to jedna bryła: wycinanie kół
        // przy buildzie (BraxKolaMotoru) okazało się niepewne na modelach Tripo (opona spłaszczona u dołu → oś 15–19 mm za nisko,
        // opona zrośnięta z wahaczem i błotnikiem) — nie jest używane; te motocykle jeżdżą jak dotąd, koła w bryle.
        var kp = BraxMiastoAssety.Znajdz(o.transform, "kolo_przednie"); var kt = BraxMiastoAssety.Znajdz(o.transform, "kolo_tylne");
        if (kp && kt)
        {
            v.kolP = kp; v.kolT = kt;
            Vector3 lp = v.transform.InverseTransformPoint(kp.position), lt = v.transform.InverseTransformPoint(kt.position);
            v.rozstaw = lp.z - lt.z; v.rKola = (Promien(kp) + Promien(kt)) * .5f; KolaKreca++;
            Debug.Log("BRAXHORN_MOTOR_KOLA " + plik + ": koła się kręcą (węzły modelu) — rozstaw osi " + v.rozstaw.ToString("0.00") + " m, R koła " + v.rKola.ToString("0.000") + " m");
        }
        else Debug.Log("BRAXHORN_MOTOR_KOLA " + plik + ": koła w bryle (model bez węzłów kół)");
        Lod(v.gameObject, .012f);
        return v;
    }
    public static int KolaKreca;

    // promień koła z obrysu jego brył (oś obrotu = lokalne X, więc wysokość obrysu = średnica)
    static float Promien(Transform kolo)
    {
        var rs = kolo.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return .3f * K;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.extents.y;
    }

    /// <summary>Auto właściciela do jazdy (paczka pojazdy_wlasciciela_01, auto_braxhorn_czarne): 4 koła kręcą się, przednie
    /// skręcają (węzły skret_lp / skret_pp), kierowca siedzi z lewej (kierownica jego modelu), wsiadanie przy drzwiach kierowcy.
    /// null = brak paczki.</summary>
    public static BraxVessel Auto(Transform rodzic, Vector3 p, float yaw)
    {
        var m = SaPojazdyWlasciciela ? BraxMiastoAssety.Model(PaczkaWlasciciela, AutoWlasciciela) : null; if (!m) return null;
        var o = BraxMiastoAssety.Postaw(rodzic, m, "model · " + AutoWlasciciela, p, yaw, 1f, false, true); if (!o) return null;
        var b = BraxMiastoAssety.Granice(o); float L = b.size.z > b.size.x ? b.size.z : b.size.x, W = b.size.z > b.size.x ? b.size.x : b.size.z, H = b.size.y;
        var v = Korzen(rodzic, "Auto do jazdy BRAXHORN · " + AutoWlasciciela, p, yaw, "AUTO", L, W);
        o.transform.SetParent(v.transform, true);
        v.auto = true; v.maxSpeed = 30f; v.accel = 5.2f; v.turnRate = 52f; v.maxPrzechyl = 3f; v.stopka = 0f; v.dzwiek = "MOTOR"; v.sit = true;
        string[] kola = { "kolo_lp", "kolo_pp", "kolo_lt", "kolo_pt" };
        var t = new List<Transform>(); foreach (var n in kola) { var k = BraxMiastoAssety.Znajdz(o.transform, n); if (k) t.Add(k); }
        v.kolaAuta = t.ToArray();
        var sl = BraxMiastoAssety.Znajdz(o.transform, "skret_lp"); var sp = BraxMiastoAssety.Znajdz(o.transform, "skret_pp");
        v.skretAuta = sl && sp ? new[] { sl, sp } : new Transform[0];
        if (t.Count == 4)
        {
            Vector3 lp = v.transform.InverseTransformPoint(t[0].position), lt = v.transform.InverseTransformPoint(t[2].position);
            v.rozstaw = lp.z - lt.z; v.rKola = Promien(t[0]);
        }
        else { v.rozstaw = .59f * L; v.rKola = .363f * K; }
        // kierowca z lewej (kierownica jego modelu: x −0.405, y 0.887, z 0.425 m; siedzisko fotela 0.68 m, z −0.155) — dłonie na wieńcu
        v.seat = new Vector3(-.405f * K, .68f * K, -.155f * K);
        v.leftGrip = Marker(v.transform, "kierownica: lewa dłoń", new Vector3(-.575f * K, .887f * K, .41f * K));
        v.rightGrip = Marker(v.transform, "kierownica: prawa dłoń", new Vector3(-.235f * K, .887f * K, .41f * K));
        v.wejscie = new Vector3(-(W * .5f + .5f * K), 0f, .05f * K);                    // przy drzwiach kierowcy, na zewnątrz
        Kolizja(v.transform, new Vector3(-.47f * W, .18f * K, -.49f * L), new Vector3(.47f * W, .86f * H, .49f * L));
        Debug.Log("BRAXHORN_AUTO_WLASCICIELA " + AutoWlasciciela + ": " + L.ToString("0.00") + " × " + W.ToString("0.00") + " × " + H.ToString("0.00") + " m, kół " + t.Count +
                  ", skręt " + v.skretAuta.Length + ", rozstaw osi " + v.rozstaw.ToString("0.00") + " m, R koła " + v.rKola.ToString("0.000") + " m");
        Lod(v.gameObject, .01f);
        return v;
    }

    /// <summary>Ścigacz właściciela (motor_sportowy_czerwony) pod siłownią BRAXHORN (18.11 14:49: „Podstaw go pod siłownię,
    /// żebym mógł jeździć, bo to za dużo chodzenia”): pierwsze wolne miejsce z listy (płaska nawierzchnia, wolne 1.1 × 3.5 m).</summary>
    public static BraxVessel PodSilownia(Transform rodzic, IList<Vector3> miejsca, Vector3 przodem)
    {
        if (!SaMotory && !SaPojazdyWlasciciela) { Debug.Log("DO POPRAWKI: BRAXHORN_MOTOR_SILOWNIA brak paczki " + PaczkaMotory + " — ścigacza pod siłownią nie ma"); return null; }
        przodem.y = 0f; przodem.Normalize(); float yaw = Quaternion.LookRotation(przodem).eulerAngles.y;
        Physics.SyncTransforms();
        for (int i = 0; i < miejsca.Count; i++)
        {
            var p = miejsca[i];
            if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 4f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) || h.normal.y < .95f) continue;
            p.y = h.point.y;
            if (Physics.CheckBox(p + Vector3.up * 1.0f, new Vector3(.55f, .8f, 1.35f * K), Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore)) continue;
            // 18.11 15:13: ścigacz właściciela z zipa (gdy paczka jest), inaczej sportowy z paczki motocykli
            bool wl = SaPojazdyWlasciciela; string plik = wl ? ScigaczWlasciciela : Motory[0];
            var v = wl ? Motor(rodzic, PaczkaWlasciciela, ScigaczWlasciciela, p, yaw) : Motor(rodzic, 0, p, yaw);
            if (!v && wl && SaMotory) { plik = Motory[0]; v = Motor(rodzic, 0, p, yaw); }
            if (!v) continue;
            v.name = "Ścigacz pod siłownią BRAXHORN · " + plik;
            Physics.SyncTransforms();
            Debug.Log("BRAXHORN_MOTOR_SILOWNIA ścigacz " + plik + " w miejscu " + (i + 1) + "/" + miejsca.Count + " (" + p.x.ToString("0.0") + ", " + p.z.ToString("0.0") + "), koła " + (v.kolP && v.kolT ? "kręcą się" : "w bryle"));
            return v;
        }
        Debug.Log("DO POPRAWKI: BRAXHORN_MOTOR_SILOWNIA żadne z " + miejsca.Count + " miejsc pod siłownią nie jest wolne — ścigacza nie postawiono");
        return null;
    }

    /// <summary>Auto właściciela pod siłownią BRAXHORN („ten samochód wstawisz tak samo”): pierwsze płaskie i wolne miejsce
    /// z listy (obrys auta + 15 cm), przodem w kierunku przodem.</summary>
    public static BraxVessel AutoPodSilownia(Transform rodzic, IList<Vector3> miejsca, Vector3 przodem)
    {
        if (!SaPojazdyWlasciciela) { Debug.Log("DO POPRAWKI: BRAXHORN_AUTO_SILOWNIA brak paczki " + PaczkaWlasciciela + " — auta właściciela pod siłownią nie ma"); return null; }
        przodem.y = 0f; przodem.Normalize(); float yaw = Quaternion.LookRotation(przodem).eulerAngles.y;
        Physics.SyncTransforms();
        for (int i = 0; i < miejsca.Count; i++)
        {
            var p = miejsca[i];
            if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 4f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) || h.normal.y < .95f) continue;
            p.y = h.point.y;
            // płasko pod całym autem (cztery narożniki ± 3 cm) i wolne 2.35 × 1.5 × 5.2 m × K
            var q = Quaternion.Euler(0f, yaw, 0f); bool plasko = true;
            foreach (var r in new[] { new Vector3(-1.05f, 0f, -2.35f), new Vector3(1.05f, 0f, -2.35f), new Vector3(-1.05f, 0f, 2.35f), new Vector3(1.05f, 0f, 2.35f) })
            {
                var c = p + q * (r * K);
                if (!Physics.Raycast(c + Vector3.up * 2f, Vector3.down, out var hc, 4f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) || Mathf.Abs(hc.point.y - p.y) > .03f) { plasko = false; break; }
            }
            if (!plasko) continue;
            if (Physics.CheckBox(p + Vector3.up * (.85f * K), new Vector3(1.2f * K, .75f * K, 2.6f * K), q, ~0, QueryTriggerInteraction.Ignore)) continue;
            var v = Auto(rodzic, p, yaw);
            if (!v) continue;
            v.name = "Auto pod siłownią BRAXHORN · " + AutoWlasciciela;
            Physics.SyncTransforms();
            Debug.Log("BRAXHORN_AUTO_SILOWNIA auto " + AutoWlasciciela + " w miejscu " + (i + 1) + "/" + miejsca.Count + " (" + p.x.ToString("0.0") + ", " + p.z.ToString("0.0") + ")");
            return v;
        }
        Debug.Log("DO POPRAWKI: BRAXHORN_AUTO_SILOWNIA żadne z " + miejsca.Count + " miejsc pod siłownią nie jest wolne — auta nie postawiono");
        return null;
    }

    /// <summary>Rower do jazdy (0 fatbike, 1 trekkingowy elektryczny). null = brak paczki.</summary>
    public static BraxVessel RowerJazda(Transform rodzic, int nr, Vector3 p, float yaw)
    {
        string plik = Rowery[Mathf.Abs(nr) % Rowery.Length];
        var m = BraxMiastoAssety.Jest(PaczkaRowery) ? BraxMiastoAssety.Model(PaczkaRowery, plik) : null; if (!m) return null;
        var o = BraxMiastoAssety.Postaw(rodzic, m, "model · " + plik, p, yaw, 1f, false, true); if (!o) return null;
        var b = BraxMiastoAssety.Granice(o); float L = Mathf.Max(b.size.z, b.size.x), H = b.size.y;
        var v = Korzen(rodzic, "Rower do jazdy · " + plik, p, yaw, "ROWER", L, .7f * K);
        o.transform.SetParent(v.transform, true);
        v.maxSpeed = 9.5f; v.accel = 2.8f; v.turnRate = 88f; v.maxPrzechyl = 26f; v.stopka = 6f; v.dzwiek = ""; v.sit = true;
        v.rozstaw = .58f * L; v.rKola = .34f * K;
        v.seat = new Vector3(0f, .86f * H, -.17f * L);
        v.leftGrip = Marker(v.transform, "uchwyt lewy", new Vector3(-.3f * K, .88f * H, .28f * L));
        v.rightGrip = Marker(v.transform, "uchwyt prawy", new Vector3(.3f * K, .88f * H, .28f * L));
        Kolizja(v.transform, new Vector3(-.2f * K, .1f, -.45f * L), new Vector3(.2f * K, .8f * H, .45f * L));
        Lod(v.gameObject, .012f);
        return v;
    }

    /// <summary>Hulajnoga elektryczna Z KODU (właściciel nie przysłał modelu — prawdziwe materiały, bez klocków): deska z gumą,
    /// kolumna kierownicy z widelcem, kierownica z chwytami, lampka, nóżka, koła z oponą i felgą (kręcą się), kierownica
    /// skręca. Wymiary hulajnogi miejskiej: dł. 1.15 m, kierownica 1.05 m × K.</summary>
    public static BraxVessel Hulajnoga(Transform rodzic, Vector3 p, float yaw, int kolor)
    {
        var v = Korzen(rodzic, "Hulajnoga elektryczna do jazdy " + (kolor + 1), p, yaw, "HULAJNOGA", 1.15f * K, .55f * K);
        var czern = BraxMiastoA.Mat("hulajnoga: rama czarny mat", new Color(.05f, .05f, .055f), .45f, .4f);
        var akcent = kolor % 2 == 0 ? BraxMiastoA.Mat("hulajnoga: akcent czerwony", new Color(.62f, .05f, .05f), .35f, .3f) : BraxMiastoA.Mat("hulajnoga: akcent grafit", new Color(.32f, .33f, .35f), .3f, .7f);
        var guma = BraxMiastoA.Mat("hulajnoga: guma (opony, chwyty, deska)", new Color(.025f, .025f, .028f), .9f, 0f);
        var stal = BraxMiastoA.Mat("hulajnoga: aluminium szczotkowane", new Color(.72f, .73f, .75f), .28f, .9f);
        var lampa = BraxMiastoA.Swieci("hulajnoga: lampka LED", Color.white, new Color(1.6f, 1.6f, 1.5f));
        Vector3 L(float x, float y, float z) => new Vector3(x, y, z) * K;
        float rk = .11f, zt = -.44f, zp = .45f;
        // deska z gumą (górny pas z gumy osobną bryłą NAD aluminium — przeciwne normalne na styku), błotnik tylny
        var deska = new UlSiatka(); deska.Poducha(L(-.075f, .085f, -.36f), L(.075f, .118f, .33f), .012f * K, 0f, 3);
        BraxMiastoA.Obiekt(v.transform, "Hulajnoga: deska", deska, czern, true);
        var gumaD = new UlSiatka(); gumaD.Poducha(L(-.065f, .118f, -.33f), L(.065f, .126f, .3f), .004f * K, 0f, 2);
        BraxMiastoA.Obiekt(v.transform, "Hulajnoga: guma na desce", gumaD, guma, true);
        var bl = new UlSiatka(); bl.Rura(L(0f, .275f, zt - .02f), L(0f, .245f, zt + .16f), .04f * K, 10); bl.Rura(L(0f, .118f, -.34f), L(0f, .24f, zt + .14f), .02f * K, 8);
        bl.Rura(L(0f, .118f, .31f), L(0f, .2f, zp - .04f), .03f * K, 10);                              // szyjka składania (stała, przy desce)
        BraxMiastoA.Obiekt(v.transform, "Hulajnoga: błotnik", bl, akcent, true);
        var nozka = new UlSiatka(); nozka.Rura(L(-.07f, .09f, -.05f), L(-.2f, .01f, -.12f), .012f * K, 8);
        BraxMiastoA.Obiekt(v.transform, "Hulajnoga: nóżka", nozka, stal, true);
        // koło tylne (osobny obiekt — kręci się)
        Transform Kolo(Transform rodzicK, string n, Vector3 os)
        {
            var t = new GameObject(n).transform; t.SetParent(rodzicK, false); t.position = rodzicK.TransformPoint(os); t.localRotation = Quaternion.identity;
            var op = new UlSiatka(); op.Rura(L(-.022f, 0f, 0f), L(.022f, 0f, 0f), rk * K, 24);
            BraxMiastoA.Obiekt(t, n + ": opona", op, guma, true);
            // piasta wystaje 2.4 cm za lico opony z obu stron (zero migotania: żadnych równoległych lic bliżej niż 2 cm)
            var fe = new UlSiatka(); fe.Rura(L(-.046f, 0f, 0f), L(.046f, 0f, 0f), .032f * K, 14);
            BraxMiastoA.Obiekt(t, n + ": piasta", fe, stal, true);
            return t;
        }
        v.kolT = Kolo(v.transform, "Hulajnoga: koło tylne", L(0f, rk, zt));
        // przód (skręca): widelec, kolumna, kierownica z chwytami, lampka, koło przednie
        var przod = new GameObject("Hulajnoga: kierownica i przód (skręca)").transform; przod.SetParent(v.transform, false); przod.localPosition = L(0f, 0f, zp);
        var kol = new UlSiatka();
        kol.Rura(L(0f, .2f, -.05f), L(0f, 1.0f, -.12f), .021f * K, 12);                                 // kolumna kierownicy
        kol.Rura(L(-.042f, rk, 0f), L(-.042f, .22f, -.05f), .012f * K, 8); kol.Rura(L(.042f, rk, 0f), L(.042f, .22f, -.05f), .012f * K, 8);   // widelec (poza oponą)
        kol.Rura(L(-.24f, 1.02f, -.12f), L(.24f, 1.02f, -.12f), .014f * K, 10);                         // kierownica
        BraxMiastoA.Obiekt(przod, "Hulajnoga: kolumna i kierownica", kol, czern, true);
        var szyja = new UlSiatka(); szyja.Rura(L(0f, .17f, -.04f), L(0f, .27f, -.06f), .03f * K, 12);                     // główka ramy
        BraxMiastoA.Obiekt(przod, "Hulajnoga: szyjka (akcent)", szyja, akcent, true);
        var chw = new UlSiatka(); chw.Rura(L(-.27f, 1.02f, -.12f), L(-.15f, 1.02f, -.12f), .019f * K, 12); chw.Rura(L(.15f, 1.02f, -.12f), L(.27f, 1.02f, -.12f), .019f * K, 12);
        BraxMiastoA.Obiekt(przod, "Hulajnoga: chwyty", chw, guma, true);
        var la = new UlSiatka(); la.Rura(L(0f, .86f, -.08f), L(0f, .86f, -.065f), .026f * K, 14);
        BraxMiastoA.Obiekt(przod, "Hulajnoga: lampka", la, lampa, false);
        v.kolP = Kolo(przod, "Hulajnoga: koło przednie", L(0f, rk, 0f));
        v.przod = przod;
        v.leftGrip = Marker(przod, "uchwyt lewy", L(-.21f, 1.02f, -.12f));
        v.rightGrip = Marker(przod, "uchwyt prawy", L(.21f, 1.02f, -.12f));
        v.seat = L(0f, .126f, -.08f);
        v.maxSpeed = 7f; v.accel = 3f; v.turnRate = 110f; v.maxPrzechyl = 16f; v.stopka = 5f; v.dzwiek = "ELEKTRYK"; v.sit = false;
        v.rozstaw = (zp - zt) * K; v.rKola = rk * K;
        Kolizja(v.transform, L(-.1f, .05f, -.5f), L(.1f, 1.05f, .5f));
        Lod(v.gameObject, .01f);
        return v;
    }

    /// <summary>Stacja jednośladów (2 hulajnogi, 2 rowery, gdy są): w rzędzie wzdłuż kierunku wzdluz co 1.25 m, przodem w stronę
    /// przodem; każde miejsce sprawdzane (płaska nawierzchnia, wolne 1 × 2.6 m). Zwraca liczbę postawionych.</summary>
    public static int Stacja(Transform rodzic, string nazwa, Vector3 start, Vector3 wzdluz, Vector3 przodem)
    {
        var g = new GameObject("Jednoślady do jazdy · " + nazwa).transform; g.SetParent(rodzic, true); g.position = Vector3.zero;
        wzdluz.y = 0f; wzdluz.Normalize(); przodem.y = 0f; przodem.Normalize(); float yaw = Quaternion.LookRotation(przodem).eulerAngles.y;
        Physics.SyncTransforms();
        int n = 0;
        for (int i = 0; i < 4; i++)
        {
            var p = start + wzdluz * (i * 1.25f * K);
            if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 4f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) || h.normal.y < .95f) continue;
            p.y = h.point.y;
            if (!BraxRegion.Free(p + Vector3.up * 1.0f, new Vector3(.9f, 1.6f, 2.5f * K))) continue;
            var v = i < 2 ? Hulajnoga(g, p, yaw, i) : RowerJazda(g, i - 2, p, yaw);
            if (v) { n++; Physics.SyncTransforms(); }
        }
        Debug.Log("BRAXHORN_JEDNOSLADY " + nazwa + ": do jazdy " + n + " (hulajnogi z kodu, rowery z paczki właściciela)");
        return n;
    }

    /// <summary>Rower (nr 0 fatbike, 1 trekkingowy elektryczny) stojący w punkcie p, przodem w kierunku przod; pochylony 5°
    /// na nóżce. null = brak paczki.</summary>
    public static GameObject Rower(Transform rodzic, int nr, Vector3 p, Vector3 przod, bool kolizja = true)
    {
        if (!BraxMiastoAssety.Jest(PaczkaRowery)) return null;
        string plik = Rowery[Mathf.Abs(nr) % Rowery.Length];
        var m = BraxMiastoAssety.Model(PaczkaRowery, plik); if (!m) return null;
        przod.y = 0f; float yaw = Quaternion.LookRotation(przod.normalized, Vector3.up).eulerAngles.y;
        var o = BraxMiastoAssety.Postaw(rodzic, m, "Rower · " + plik, p, yaw, 1f, true, true);
        if (!o) return null;
        o.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 5f);
        if (kolizja) BraxMiastoAssety.Kolizja(rodzic, o, "kolizja: rower " + plik, .05f);
        Lod(o, .012f);
        return o;
    }

    static void Lod(GameObject o, float prog)
    {
        var rs = o.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
        // NIE „GetComponent ?? AddComponent”: w edytorze brak komponentu to fałszywy null (obiekt Unity, nie C# null) — „??” go
        // przepuszcza i SetLODs rzuca MissingComponentException (bolid 43141049997: padły pierzeje ulicy i parking z ruchem aut)
        var lod = o.GetComponent<LODGroup>(); if (!lod) lod = o.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(prog, rs) }); lod.RecalculateBounds();
        foreach (var r in rs) r.shadowCastingMode = ShadowCastingMode.On;
    }
}
