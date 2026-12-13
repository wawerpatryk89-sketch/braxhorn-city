using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// ARENA BRAXHORN PREMIUM (3.11; właściciel o starej: „z kwadratów, wypierdol”; o nowej: „Arenę można zbudować zajebistą, tak jak
// policja, szpital szklany… premium”). Standard szpitala i komisariatu (BraxRegionTylyB.Wiezowiec): ściana kurtynowa — szkło
// przezroczyste w głębi 0.18 m × k za licem lizen, lizeny aluminiowe co 1.5 m × k, rygle, pas stropowy ze szkła emaliowanego,
// cokół z granitu 0.4 m × k, attyka z gzymsem (narożniki fazowane — bez nakładania brył), okrągłe słupy narożne; drzwi
// automatyczne bez progu (podjazd 1:10). Ośmiobok R 24 m w miejscu starej areny (z mariny prowadzi tu deptak, wejście od zachodu).
// Dach: membrana PTFE między 8 kratownicami stalowymi (pas dolny, górny, krzyżulce) do pierścienia ściskanego ze świetlikiem.
// JEDNO wejście dla gości (2 pary drzwi automatycznych) → hol (kamień, kasy, bramki — model metro_bramka z paczki
// miasto_silownia_metro, bez paczki z kodu) → widownia. Pozostałe drzwi zamknięte: 2 wyjścia ewakuacyjne (płn., płd.)
// i drzwi służbowe do tunelu (wsch.), z kolizją i znakami WYJŚCIE.
// Trybuny: 6 sektorów, krzesełka kształtowane (profilowane siedzisko, gięte oparcie, noga z kotwą) — JEDNA siatka (2 materiały)
// powielona instancjami GPU, LODGroup na sektor; przejścia ze stopniami, balustrady szklane, barierki, loże VIP z fotelami
// klubowymi. Oktagon z kodu: model silownia_klatka z paczki to klatka do przysiadów (siłownia), NIE oktagon — nie nadaje się.
// Podest, fartuch, pas słupków, mata z wycięciem (strefy obok siebie, nie na sobie), słupki w osłonach, siatka z tekstury ogniw
// (maska alfa, nie nakładka), drzwiczki od tunelu ze schodkami. Telebim 4-stronny i rampa (kratownica skrzynkowa z reflektorami).
// Tunel zawodników, 2 szatnie z sufitem (LED we wnękach), szafki, ławki, stół do masażu, lustro; toalety damska i męska.
// Detale: listwy, ościeżnice, oprawy, gaśnice, znaki wyjścia, gniazdka (detale bez cieni, LODGroup). Kibice ≤ 150 na PRAWDZIWYCH
// siedziskach (format „osoba: siedzi · kibic · …” → BraxRegionRuchMiasta.LudzieZMiejsc). Log BRAXHORN_ARENA.
internal static partial class BraxMiastoWyspa
{
    static Vector3 apC; static float apY0, apF, apAp; static int apWej, apTun, apKol, apElem, apMiejsc, apKibice;
    const float ApHg = 12.0f, ApHa = 14.2f, ApColR = .35f, ApColRad = .44f, ApWew = .6f, ApSufit = 13.4f;
    static float ApG => .18f * K;
    static float ApTr1 => apY0 + 3.0f;
    static Material apSzklo, apAlu, apGranit, apPanel, apAkust, apBeton, apPosadzka, apKamien, apStal, apCzarny, apBialy, apLed, apLit, apBoki,
        apZnak, apTynk, apPlytki, apCeram, apChrom, apHpl, apSufitM, apLedSufit, apGuma, apDab, apCzerw, apLustro, apStrop;
    static readonly Dictionary<Material, UlSiatka> apDrobne = new Dictionary<Material, UlSiatka>();
    static UlSiatka D(Material m) { if (!apDrobne.TryGetValue(m, out var s)) apDrobne[m] = s = new UlSiatka(); return s; }

    static void ArenaPremium()
    {
        apDrobne.Clear(); apKol = apElem = apMiejsc = apKibice = 0; int rootKol0 = root.GetComponentsInChildren<Collider>(true).Length, rootObj0 = root.GetComponentsInChildren<Transform>(true).Length;
        apC = AC; apY0 = apC.y; apC.y = 0f; apF = apY0 + .15f; apAp = ArenaR * Mathf.Cos(Mathf.PI / 8f);
        apWej = 3; float best = 1f;
        for (int i = 0; i < 8; i++) { var mid = ((Wk(i, ArenaR) + Wk(i + 1, ArenaR)) * .5f - apC).normalized; if (mid.x < best) { best = mid.x; apWej = i; } }
        apTun = (apWej + 4) % 8;
        BraxWyspaOdbior.Krok("arena / materiały", ApMaterialy);
        void Krok(string n, System.Action a) => BraxWyspaOdbior.Krok("arena / " + n, a);
        Krok("bryła i fasada", ApBryla);
        Krok("dach z kratownicami", ApDach);
        int miejsc = 0; Krok("trybuny", () => miejsc = ApTrybuny());
        Krok("klatka", ApKlatka);
        Krok("rampa i telebim", ApRampa);
        Krok("hol (kasy, bramki)", ApHol);
        Krok("toalety", ApToalety);
        Krok("tunel i szatnie", ApSzatnie);
        Krok("plac przed wejściem", ApPlacPrzed);
        Krok("walka pokazowa", ApWalkaPokazowa);
        Krok("detale (zapis)", ApZapiszDrobne);
        BraxRegion.Warm(root, "Arena: światło nad klatką", apC + Vector3.up * (apY0 + 8f), 2.6f, 14f);
        foreach (int i in new[] { 1, 5 }) BraxRegion.Warm(root, "Arena: światło trybun", Wk(i, 14f) + Vector3.up * (apY0 + 9f), 1.3f, 14f);
        BraxRegion.Warm(root, "Arena: światło holu", ApHolP(18f, 0f, 4f), 1.2f, 10f);
        Miejsca["arena_srodek"] = apC + Vector3.up * (apF + .9f * K);
        int nKol = root.GetComponentsInChildren<Collider>(true).Length - rootKol0;   // kolizje areny (ściany, trybuny, klatka, drzwi, bramki, meble)
        Debug.Log("BRAXHORN_ARENA premium: miejsc " + miejsc + " (krzesełka instancje GPU), kibiców " + apKibice + " (≤150), kolizji " + nKol + ", elementów " + apElem + " (obiektów sceny " + (root.GetComponentsInChildren<Transform>(true).Length - rootObj0) + "), miejsc ludzi/punktów " + apMiejsc + ", wejście bok " + apWej + ", tunel bok " + apTun);
        BraxMiastoA.Log("WYSPA arena PREMIUM: miejsc " + miejsc + ", kibiców " + apKibice + ", kolizji " + nKol + ", elementów " + apElem);
    }
    static int kolLicz() => kol ? kol.GetComponentsInChildren<Collider>(true).Length : 0;

    // ---------------- geometria ośmioboku ----------------
    static Vector3 Wk(int i, float r) { float a = (i + .5f) * Mathf.PI / 4f; return new Vector3(apC.x + Mathf.Cos(a) * r, 0f, apC.z + Mathf.Sin(a) * r); }
    /// <summary>Narożnik ośmioboku przesunięty o d od lica (d &lt; 0 do środka) — fazowanie bez nakładania.</summary>
    static Vector3 Pk(int i, float d) => Wk(i, ArenaR + d / Mathf.Cos(Mathf.PI / 8f));
    static void ApBok(int i, out Vector3 a, out Vector3 b, out Vector3 Rr, out Vector3 N, out float dl)
    {
        a = Wk(i, ArenaR); b = Wk(i + 1, ArenaR); dl = Vector3.Distance(a, b); Rr = (b - a) / dl;
        N = Vector3.Cross(Rr, Vector3.up).normalized; if (Vector3.Dot(N, (a + b) * .5f - apC) < 0) N = -N;
    }
    static Vector3 ApHolP(float v, float u, float y) => new Vector3(apC.x - v, apF + y, apC.z + u);   // hol: v od środka na zachód, u = z

    static void KolA(string n, Vector3 srodek, Vector3 przod, Vector3 rozmiar)
    {
        var g = new GameObject("kolizja: " + n); g.transform.SetParent(kol, false); g.transform.position = srodek;
        przod.y = 0f; if (przod.sqrMagnitude < 1e-6f) przod = Vector3.forward;
        g.transform.rotation = Quaternion.LookRotation(przod.normalized, Vector3.up); g.AddComponent<BoxCollider>().size = rozmiar; apKol++;
    }
    static void KolAA(string n, Vector3 a, Vector3 b) { BraxMiastoA.Kol(kol, n, a, b); apKol++; }

    // ---------------- kształty (wyciągnięcie profilu, toczenie, prostokąt zaokrąglony) ----------------
    /// <summary>Profil zamknięty (a wzdłuż wprzod, b wzdłuż gora) wyciągnięty wzdłuż os na długość dl; dekle wachlarzem od środka.</summary>
    internal static void Wyciag(UlSiatka s, Vector2[] pr, Vector3 o, Vector3 os, Vector3 gora, Vector3 wprzod, float dl, bool dekle = true)
    {
        float pole = 0; for (int i = 0; i < pr.Length; i++) { var p = pr[i]; var q = pr[(i + 1) % pr.Length]; pole += p.x * q.y - q.x * p.y; }
        float zn = pole >= 0 ? 1f : -1f;
        Vector3 P(Vector2 p, float t) => o + wprzod * p.x + gora * p.y + os * t;
        var sr = Vector2.zero; foreach (var p in pr) sr += p; sr /= pr.Length;
        for (int i = 0; i < pr.Length; i++)
        {
            var p = pr[i]; var q = pr[(i + 1) % pr.Length]; var e = q - p; if (e.sqrMagnitude < 1e-10f) continue;
            var n2 = new Vector2(e.y, -e.x) * zn; var nn = (wprzod * n2.x + gora * n2.y).normalized;
            s.Quad(P(p, 0), P(q, 0), P(q, dl), P(p, dl), nn);
            if (dekle) { s.Tri(P(sr, 0), P(p, 0), P(q, 0), -os); s.Tri(P(sr, dl), P(q, dl), P(p, dl), os); }
        }
    }
    internal static Vector2[] PZ(float w, float h, float r, Vector2 sr, int seg = 3)
    {
        r = Mathf.Min(r, Mathf.Min(w, h) * .5f - .0005f); var l = new List<Vector2>();
        var c = new[] { new Vector2(w * .5f - r, h * .5f - r), new Vector2(-w * .5f + r, h * .5f - r), new Vector2(-w * .5f + r, -h * .5f + r), new Vector2(w * .5f - r, -h * .5f + r) };
        for (int k = 0; k < 4; k++) for (int j = 0; j <= seg; j++) { float a = (k * 90f + j * 90f / seg) * Mathf.Deg2Rad; l.Add(sr + c[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
        return l.ToArray();
    }
    internal static Vector2[] Obrot(Vector2[] p, float stopnie, Vector2 wokol)
    {
        float c = Mathf.Cos(stopnie * Mathf.Deg2Rad), s = Mathf.Sin(stopnie * Mathf.Deg2Rad);
        return p.Select(q => { var d = q - wokol; return wokol + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c); }).ToArray();
    }
    /// <summary>Bryła obrotowa: profil (r, y) od dołu przez bok po wierzch, oś pionowa w p; sx/sz — owal.</summary>
    internal static void Toczenie(UlSiatka s, Vector2[] pr, Vector3 p, int seg, float sx = 1f, float sz = 1f, Vector3? przod = null)
    {
        var f = przod ?? Vector3.forward; f.y = 0; f.Normalize(); var r = Vector3.Cross(Vector3.up, f);
        Vector3 Dd(float t) => r * (Mathf.Cos(t) * sx) + f * (Mathf.Sin(t) * sz);
        for (int k = 0; k < seg; k++)
        {
            float t0 = k * Mathf.PI * 2f / seg, t1 = (k + 1) * Mathf.PI * 2f / seg; var rad = Dd((t0 + t1) * .5f).normalized;
            for (int j = 0; j < pr.Length - 1; j++)
            {
                var a = pr[j]; var b = pr[j + 1]; var e = b - a; if (e.sqrMagnitude < 1e-10f || (a.x < 1e-4f && b.x < 1e-4f)) continue;
                var nn = rad * e.y - Vector3.up * e.x;
                s.Quad(p + Dd(t0) * a.x + Vector3.up * a.y, p + Dd(t1) * a.x + Vector3.up * a.y, p + Dd(t1) * b.x + Vector3.up * b.y, p + Dd(t0) * b.x + Vector3.up * b.y, nn);
            }
        }
    }

    // ---------------- materiały ----------------
    static void ApMaterialy()
    {
        apSzklo = BraxMiastoA.Mat("Arena premium: szyba fasady (przezroczysta)", new Color(.70f, .80f, .84f, .22f), .06f, .1f);
        apAlu = BraxMiastoA.Mat("Arena premium: aluminium lizen (anodowane)", new Color(.56f, .58f, .60f), .35f, .8f);
        apGranit = BraxMiastoA.Tex("Arena premium: granit cokołu (grafit)", 1.6f, new Color(.9f, .9f, .9f), new Color(.45f, .45f, .45f), .7f, "granite_tile", "granite_tile_04");   // 12.11: bez brązowych płytek granite_tile_02
        apPanel = BraxMiastoA.Mat("Arena premium: szkło emaliowane grafit (pas, attyka)", new Color(.16f, .19f, .22f), .3f, .3f);
        apAkust = BraxR1Wykonczenia.Akustyczne("Arena premium: panele akustyczne ścian (grafit)", new Color(.12f, .125f, .13f), .9f);
        apStrop = BraxR1Wykonczenia.Akustyczne("Arena premium: strop hali (czarny akustyczny)", new Color(.035f, .035f, .04f), .95f);
        apBeton = BraxMiastoA.Tex("Arena premium: beton prefabrykatów trybun", 2.4f, new Color(.80f, .80f, .78f), new Color(.55f, .55f, .54f), .85f, "concrete_wall_008", "concrete_floor_02");
        apPosadzka = BraxMiastoA.Mat("Arena premium: posadzka hali (żywica grafit)", new Color(.15f, .15f, .16f), .5f);
        apKamien = BraxMiastoA.Tex("Arena premium: posadzka holu (płyty wielkoformatowe)", 2.4f, new Color(1.0f, 1.0f, 1.0f), new Color(.75f, .74f, .72f), .45f, "large_floor_tiles_02", "marble_01", "granite_tile_04");
        apStal = BraxMiastoA.Mat("Arena premium: stal kratownic (grafit)", new Color(.17f, .18f, .19f), .45f, .7f);
        apCzarny = BraxMiastoA.Mat("Arena premium: czarny mat (klatka, obudowy)", new Color(.04f, .04f, .045f), .5f, .3f);
        apBialy = BraxMiastoA.Mat("Arena premium: biel (osprzęt)", new Color(.93f, .93f, .91f), .4f);
        apLed = BraxMiastoA.Swieci("Arena: pas LED zielony (marka)", new Color(.45f, 1f, .2f), new Color(.8f, 2.2f, .3f));
        apLit = BraxMiastoA.Swieci("Arena: litery szyldu (podświetlane)", Color.white, new Color(2f, 2f, 2f));
        apBoki = BraxMiastoA.Mat("Arena: boki liter (grafit)", new Color(.05f, .05f, .06f), .45f, .6f);
        apZnak = BraxMiastoA.Swieci("Arena premium: znak wyjścia (zielony)", new Color(.05f, .7f, .25f), new Color(.1f, 1.4f, .45f));
        apTynk = BraxR1Wykonczenia.Tynk("Arena premium: ściany wnętrz (farba biała)", new Color(.9f, .9f, .88f), .9f);
        apPlytki = BraxMiastoA.Tex("Arena WC: płytki ścian (białe, długie — long_white_tiles)", 1.0f, new Color(1.05f, 1.05f, 1.05f), new Color(.92f, .92f, .9f), .25f, "long_white_tiles", "floor_tiles_02");
        apCeram = BraxMiastoA.Mat("Arena premium: ceramika sanitarna", new Color(.96f, .96f, .95f), .15f);
        apChrom = BraxMiastoA.Mat("Arena premium: chrom", new Color(.84f, .85f, .87f), .12f, .95f);
        apHpl = BraxMiastoA.Mat("Arena premium: płyty HPL kabin (grafit)", new Color(.16f, .17f, .18f), .5f, .1f);
        apSufitM = BraxR1Wykonczenia.Sufit("Arena premium: sufit podwieszany (biały)", new Color(.92f, .92f, .9f), .9f, true);
        apLedSufit = BraxMiastoA.Swieci("Arena premium: panel LED sufitowy", new Color(.95f, .95f, .92f), new Color(1.6f, 1.6f, 1.5f));
        apGuma = BraxMiastoA.Tex("Arena premium: posadzka sportowa (guma grafit)", 1.0f, new Color(1.5f, 1.5f, 1.5f), new Color(.12f, .12f, .13f), .85f, "rubber_tiles");   // 12.11: płyty gumowe z fugą (było: gładki kolor)
        apDab = BraxMiastoA.Tex("Arena premium: dąb olejowany (ławki, blaty)", 1.8f, new Color(.82f, .74f, .62f), new Color(.62f, .48f, .32f), .55f, "wood_floor", "wooden_planks");
        apCzerw = BraxMiastoA.Mat("Arena premium: czerwień gaśnic (lakier)", new Color(.75f, .06f, .05f), .35f);
        apLustro = BraxMiastoA.Mat("Arena premium: lustro", new Color(.8f, .85f, .88f), .02f, 1f);
        // R1: brak tekstury = ostrzeżenie (materiał zostaje z kolorem bazowym), arena buduje się dalej
        foreach (var mat in new[] { apGranit, apBeton, apKamien, apPlytki, apDab })
            if (!mat || !mat.HasProperty("_MainTex") || !mat.GetTexture("_MainTex")) Ostrzez("BRAXHORN_WYSPA_DO_POPRAWKI brak tekstury architektury areny: " + (mat ? mat.name : "NULL") + " (zostaje kolor bazowy)");
    }

    // =====================================================================================================================
    // BRYŁA: fasada kurtynowa jak szpital, słupy narożne, attyka i gzyms fazowane, ściana wewnętrzna, posadzka, strop, kolizje
    static void ApBryla()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — bryła i fasada");
        float y0 = apY0, F = apF, g = ApG, cok = .4f * K, yG = y0 + ApHg, yA = y0 + ApHa, yC = y0 + ApSufit;
        float tr1 = ApTr1, sp0 = y0 + 6.0f, sp1 = y0 + 6.8f, tr2 = y0 + 9.4f, lzF = .14f * K, lzW = .155f, hd = 2.81f;
        float tg = Mathf.Tan(Mathf.PI / 8f);
        var szk = BraxUliceKit.S(apSzklo); var al = BraxUliceKit.S(apAlu); var pn = BraxUliceKit.S(apPanel); var gr = BraxUliceKit.S(apGranit);
        for (int i = 0; i < 8; i++)
        {
            ApBok(i, out var a, out var b, out var Rr, out var N, out float dl);
            Vector3 P(float s, float y, float d) => a + Rr * s + Vector3.up * y + N * d;
            const int nBay = 9; float bay = (dl - 2f * ApColR) / nBay;
            bool wej = i == apWej, ewak = i == (apWej + 2) % 8 || i == (apWej + 6) % 8, sluz = i == apTun;
            float S(int k) => ApColR + k * bay;
            bool Portal(int k) => wej && k >= 3 && k <= 5;
            bool DrzwiB(int k) => (ewak || sluz) && k == 4;
            // przęsła: szyby (2 cm w głębi g), rygle, pas stropowy (grafit)
            for (int k = 0; k < nBay; k++)
            {
                float u0 = S(k) + lzW * .5f + .001f, u1 = S(k + 1) - lzW * .5f - .001f, w = u1 - u0, um = (u0 + u1) * .5f;
                if (k == 0) u0 = .3f; if (k == nBay - 1) u1 = dl - .3f;   // skraj przęsła w słupie narożnym (bez szczeliny)
                w = u1 - u0; um = (u0 + u1) * .5f;                         // (przegląd 3.11: przeliczenie było w komentarzu — szczelina przy słupie)
                void Szyba(float ya, float yb) { if (yb - ya > .02f) szk.OBox(P(um, (ya + yb) * .5f, -g - .01f), Rr, Vector3.up, N, w, yb - ya, .02f); }
                if (!(Portal(k) || DrzwiB(k))) Szyba(y0 + cok, tr1 - .04f);
                Szyba(tr1 + .04f, sp0); Szyba(sp1, tr2 - .04f); Szyba(tr2 + .04f, yG);
                foreach (float yt in new[] { tr1, tr2 }) al.OBox(P(um, yt, -g + .01f), Rr, Vector3.up, N, w, .08f, .1f);
                pn.OBox(P(um, (sp0 + sp1) * .5f, -g * .5f - .021f), Rr, Vector3.up, N, w, sp1 - sp0, g - .02f);
            }
            // lizeny (na całą wysokość szkła; nad wejściem od rygla)
            for (int k = 1; k < nBay; k++)
            {
                float yb = wej && (k == 4 || k == 5) ? tr1 + .04f : (wej && (k == 3 || k == 6)) || ((ewak || sluz) && (k == 4 || k == 5)) ? y0 : y0 + cok;
                al.OBox(P(S(k), (yb + yG) * .5f, (lzF - g - .03f) * .5f), Rr, Vector3.up, N, lzW, yG - yb, lzF + g + .03f);
            }
            // cokół granitowy z przerwami na drzwi
            var przerwy = new List<(float, float)>();
            if (wej) przerwy.Add((S(3), S(6))); if (ewak || sluz) przerwy.Add((S(4), S(5)));
            float c0 = 0f;
            foreach (var (pa, pb) in przerwy.Concat(new[] { (dl, dl) }))
            {
                if (pa - c0 > .05f) gr.OBox(P((c0 + pa) * .5f, y0 - .05f + (cok + .05f) * .5f, -.125f), Rr, Vector3.up, N, pa - c0, cok + .05f, .35f);
                c0 = pb;
            }
            // attyka (szkło emaliowane) i gzyms aluminiowy — pryzmy fazowane w narożnikach
            void Pryzma(UlSiatka sm, float d0, float d1, float ya, float yb, bool spod, bool tyl)
            {
                Vector3 A0 = Pk(i, d0), B0 = Pk(i + 1, d0), A1 = Pk(i, d1), B1 = Pk(i + 1, d1);
                sm.Quad(A1 + Vector3.up * ya, B1 + Vector3.up * ya, B1 + Vector3.up * yb, A1 + Vector3.up * yb, N);
                if (tyl) sm.Quad(A0 + Vector3.up * ya, B0 + Vector3.up * ya, B0 + Vector3.up * yb, A0 + Vector3.up * yb, -N);
                sm.Quad(A0 + Vector3.up * yb, B0 + Vector3.up * yb, B1 + Vector3.up * yb, A1 + Vector3.up * yb, Vector3.up);
                if (spod) sm.Quad(A0 + Vector3.up * ya, B0 + Vector3.up * ya, B1 + Vector3.up * ya, A1 + Vector3.up * ya, Vector3.down);
            }
            Pryzma(pn, -ApWew, lzF, yG, yA, true, true);
            Pryzma(al, -ApWew, lzF + .32f, yA, yA + .22f, true, true);
            BraxUliceKit.S(apLed).OBox(P(dl * .5f, yG + .35f, lzF + .02f), Rr, Vector3.up, N, dl - 2f * ApColRad - .2f, .08f, .04f, true);
            // słup narożny (aluminium polerowane) — zakrywa styk przęseł dwóch boków
            al.Rura(Wk(i, ArenaR) + Vector3.up * (y0 - .05f), Wk(i, ArenaR) + Vector3.up * yA, ApColRad, 18);   // wierzch pod gzymsem (nie w jego płaszczyźnie)
            // ściana wewnętrzna (grafit akustyczny) 0.6 m za licem — oprócz boku wejścia (hol widać przez szkło)
            float dIn = dl - 2f * ApWew * tg; float sIn(float s) => s - ApWew * tg;
            var otwIn = new List<Rect>(); if (ewak || sluz) otwIn.Add(Rect.MinMaxRect(sIn(S(4) + lzW * .5f), F, sIn(S(5) - lzW * .5f), F + hd));
            if (!wej)
            {
                var A = Pk(i, -ApWew); var B = Pk(i + 1, -ApWew);
                BraxMiastoA.Sciana(BraxUliceKit.S(apAkust), A, Rr, N, dIn, F, yG, otwIn);
                var otwM = otwIn.Select(o => Rect.MinMaxRect(dIn - o.xMax, o.yMin, dIn - o.xMin, o.yMax)).ToList();
                BraxMiastoA.Sciana(BraxUliceKit.S(apAkust), B, -Rr, -N, dIn, F, yG, otwM, ApWew - g - .02f, BraxUliceKit.S(apAlu));
            }
            // kolizje ściany (między szkłem a ścianą wewn.) z przerwami na drzwi
            var otwK = new List<(float a, float b, float h)>();
            if (wej) otwK.Add((S(3) + lzW * .5f, S(6) - lzW * .5f, tr1 - y0)); if (ewak || sluz) otwK.Add((S(4) + lzW * .5f, S(5) - lzW * .5f, F + hd - y0));
            float k0 = 0f;
            foreach (var (oa, ob, oh) in otwK.OrderBy(o => o.a).Select(o => (o.a, o.b, o.h)).Concat(new[] { (dl, dl, 0f) }))
            {
                if (oa - k0 > .05f) KolA("ściana areny " + i, P((k0 + oa) * .5f, y0 + ApHa * .5f, -.42f), N, new Vector3(oa - k0, ApHa, .5f));
                if (ob - oa > .05f) KolA("nadproże areny " + i, P((oa + ob) * .5f, y0 + oh + (ApHa - oh) * .5f, -.42f), N, new Vector3(ob - oa, ApHa - oh, .5f));
                k0 = ob;
            }
            // posadzka: wachlarz do szkła; w sektorze wejścia hol z kamienia od linii bramek
            Vector3 Q0 = Pk(i, -.25f) + Vector3.up * F, Q1 = Pk(i + 1, -.25f) + Vector3.up * F, Cc = apC + Vector3.up * F;
            if (wej)
            {
                float f = 13.8f / (apAp - .25f); var M0 = Vector3.Lerp(Cc, Q0, f); var M1 = Vector3.Lerp(Cc, Q1, f);
                BraxUliceKit.S(apPosadzka).Tri(Cc, M1, M0, Vector3.up); BraxUliceKit.S(apKamien).Quad(M0, M1, Q1, Q0, Vector3.up);
            }
            else BraxUliceKit.S(apPosadzka).Tri(Cc, Q1, Q0, Vector3.up);
            BraxUliceKit.S(apStrop).Tri(apC + Vector3.up * yC, Pk(i, -ApWew) + Vector3.up * yC, Pk(i + 1, -ApWew) + Vector3.up * yC, Vector3.down);
            // DRZWI
            if (wej) ApWejscie(a, Rr, N, dl, S(3) + lzW * .5f, S(6) - lzW * .5f);
            if (ewak) ApDrzwiZamkniete(P((S(4) + S(5)) * .5f, F, -g - .01f), Rr, N, S(5) - S(4) - lzW, hd, "WYJŚCIE EWAKUACYJNE",
                Pk(i, -ApWew) + Rr * sIn((S(4) + S(5)) * .5f) + Vector3.up * (F + hd + .25f), -N, true);
            if (sluz) ApWejscieZawodnikow(a, Rr, N, S(4) + lzW * .5f, S(5) - lzW * .5f);
            apElem++;
        }
        // kolizja posadzki (wypukły ośmiobok), stropu
        var fm = new UlSiatka(); for (int i = 0; i < 8; i++) { var a = Pk(i, -.1f); var b = Pk(i + 1, -.1f); fm.Quad(a + Vector3.up * (y0 - .1f), b + Vector3.up * (y0 - .1f), b + Vector3.up * F, a + Vector3.up * F, Vector3.up); }
        var fmesh = fm.Zbuduj("A: arena premium — posadzka (kolizja)"); BraxZapisAssetu.Utworz(fmesh, AssetDatabase.GenerateUniqueAssetPath(BraxMiastoA.Out + "/Wyspa/arena_posadzka_kolizja.asset"));
        var kd = new GameObject("kolizja: posadzka areny"); kd.transform.SetParent(kol, false); var kdm = kd.AddComponent<MeshCollider>(); kdm.sharedMesh = fmesh; kdm.convex = true; apKol++;
        var ks = new GameObject("kolizja: strop areny"); ks.transform.SetParent(kol, false); ks.transform.position = apC + Vector3.up * (yC + .2f); ks.AddComponent<BoxCollider>().size = new Vector3(ArenaR * 2f, .4f, ArenaR * 2f); apKol++;
    }

    // Wejście na osi przystani: jedna para drzwi, boczne ościeża, podjazd 1:12, zachowany szklany daszek.
    static void ApWejscie(Vector3 a, Vector3 Rr, Vector3 N, float dl, float p0, float p1)
    {
        float y0 = apY0, F = apF, g = ApG, hd = 2.81f;
        Vector3 P(float s, float y, float d) => a + Rr * s + Vector3.up * y + N * d;
        float center = (p0 + p1) * .5f;
        // Jedna para drzwi: środek dojścia jest przejściem, nie słupkiem.
        var drzwi = BraxMiastoA.DrzwiPrzesuwne(root, "BRAXHORN ARENA — wejście",
            P(center, F, -g - .01f), Rr, p1 - p0, hd, BraxUliceKit.SzkloPrzezroczyste, apAlu);
        drzwi.promien = 5.5f; drzwi.czasRuchu = .65f;
        var al = BraxUliceKit.S(apAlu); var gr = BraxUliceKit.S(apGranit);
        // Portal poza światłem wejścia; żadnej kolizji słupa na osi pomostu.
        foreach (float edge in new[] { p0 - .28f, p1 + .28f })
        {
            gr.OBox(P(edge, y0 + 1.85f, .16f), Rr, Vector3.up, N, .4f, 3.7f, .6f);
            KolA("ościeże portalu", P(edge, y0 + 1.85f, .16f), N, new Vector3(.4f, 3.7f, .6f));
            D(apLedSufit).OBox(P(edge, y0 + 1.9f, .467f), Rr, Vector3.up, N, .025f, 2.8f, .012f);
        }
        gr.OBox(P(center, y0 + 3.55f, .16f), Rr, Vector3.up, N, p1 - p0 + .96f, .3f, .6f);
        // Góra rampy i jej collider to TE SAME wierzchołki (1:12); próg do posadzki bez szczeliny.
        var ramp = new UlSiatka(); const float length = 1.8f;
        var lowL = P(p0, y0, length - .25f); var lowR = P(p1, y0, length - .25f);
        var highL = P(p0, F, -.25f); var highR = P(p1, F, -.25f);
        ramp.Quad(lowL, lowR, highR, highL, (Vector3.up * length + N * .15f).normalized);
        var rampObject = BraxMiastoA.Obiekt(root, "Arena: podjazd wejścia (wspólna geometria i kolizja)", ramp, apGranit);
        rampObject.AddComponent<MeshCollider>().sharedMesh = rampObject.GetComponent<MeshFilter>().sharedMesh; apKol++;
        Miejsca["arena_prog"] = P(center, F, -.25f);
        // daszek: szkło na wspornikach stalowych (profil zbieżny) i cięgnach
        float yd = y0 + 3.9f, wD = p1 - p0 + 3.2f, wys = 3.6f, sm = (p0 + p1) * .5f;
        var st = BraxUliceKit.S(apStal);
        for (int q = 0; q <= 4; q++)
        {
            float s = sm - wD * .5f + .3f + q * (wD - .6f) / 4f;
            var prof = new[] { new Vector2(0f, -.34f), new Vector2(wys, -.08f), new Vector2(wys, 0f), new Vector2(0f, 0f) };
            Wyciag(st, prof, P(s - .06f, yd, .0f + lzFace()), Rr, Vector3.up, N, .12f);
            st.Rura(P(s, yd + 2.6f, lzFace()), P(s, yd + .02f, wys - .25f + lzFace()), .025f, 8);
        }
        D(BraxUliceKit.SzkloPrzezroczyste).OBox(P(sm, yd + .012f, wys * .5f + lzFace() + .02f), Rr, Vector3.up, N, wD, .024f, wys - .04f);
        D(apLed).OBox(P(sm, yd - .2f, wys + lzFace() + .021f), Rr, Vector3.up, N, wD - .6f, .06f, .04f, true);
        float cap = .42f, w = BraxUliceKit.SzerokoscNapisu("BRAXHORN ARENA", cap); if (w > wD - .6f) cap *= (wD - .6f) / w;
        float dL = wys - .45f + lzFace(); D(apAlu).OBox(P(sm, yd + .024f + (cap + .14f) * .5f, dL - .01f), Rr, Vector3.up, N, BraxUliceKit.SzerokoscNapisu("BRAXHORN ARENA", cap) + .3f, cap + .14f, .02f);
        BraxUliceKit.Napis3D("BRAXHORN ARENA", P(sm, yd + .03f + .05f, dL), N, cap, .08f, apLit, apBoki);
        // litery na attyce nad wejściem
        float capA = 1.3f, wA = BraxUliceKit.SzerokoscNapisu("BRAXHORN ARENA", capA); if (wA > dl - 2.4f) capA *= (dl - 2.4f) / wA;
        BraxUliceKit.Napis3D("BRAXHORN ARENA", P(dl * .5f, y0 + ApHg + .5f, lzFace()), N, capA, .22f, apLit, apBoki);
        // znak WYJŚCIE nad drzwiami od środka (na ryglu)
        ApZnakWyjscia(P(sm, ApTr1 + .3f, -g - .06f), -N);
        Miejsca["arena_wejscie"] = P(sm, y0, 3f); apMiejsc++;
        foreach (float s in new[] { p0 - 1.1f, p1 + 1.1f }) Czlowiek("Wejście ARENY", "ochrona", "stoi", P(s, y0, 2.2f), N, KlStoi);
    }
    static float lzFace() => .14f * K;

    // WEJŚCIE ZAWODNIKÓW od tyłu areny (12.11, właściciel 13:35: „szatnie… od tyłu wejście, tak jak powinno być”): drzwi
    // automatyczne (szkło w czarnych ramach, jak główne wejście), podjazd 1:12 z granitu do posadzki hali, zadaszenie ze szkła na
    // czarnych wspornikach z pasem LED, napis 3D „WEJŚCIE ZAWODNIKÓW” na płycie zadaszenia, kinkiety, ochrona, wycieraczka.
    // Za drzwiami: przejście w ścianie areny → korytarz tunelu → drzwi szatni Braxa i gości → tunel do klatki.
    static void ApWejscieZawodnikow(Vector3 a, Vector3 Rr, Vector3 N, float p0, float p1)
    {
        float y0 = apY0, F = apF, g = ApG, hd = 2.81f, sm = (p0 + p1) * .5f;
        Vector3 P(float s, float y, float d) => a + Rr * s + Vector3.up * y + N * d;
        var drzwi = BraxMiastoA.DrzwiPrzesuwne(root, "ARENA — wejście zawodników", P(sm, F, -g - .01f), Rr, p1 - p0, hd, BraxUliceKit.SzkloPrzezroczyste, apCzarny);
        drzwi.promien = 4.5f; drzwi.czasRuchu = .6f;
        var ramp = new UlSiatka(); const float length = 1.8f;
        var lowL = P(p0, y0, length - .25f); var lowR = P(p1, y0, length - .25f); var highL = P(p0, F, -.25f); var highR = P(p1, F, -.25f);
        ramp.Quad(lowL, lowR, highR, highL, (Vector3.up * length + N * .15f).normalized);
        var ro = BraxMiastoA.Obiekt(root, "Arena: podjazd wejścia zawodników (wspólna geometria i kolizja)", ramp, apGranit);
        ro.AddComponent<MeshCollider>().sharedMesh = ro.GetComponent<MeshFilter>().sharedMesh; apKol++;
        // boki podjazdu (granit) do terenu
        foreach (float e in new[] { p0, p1 })
        {
            var s0 = P(e, y0, -.25f); var s1 = P(e, y0, length - .25f); var s2 = P(e, F, -.25f);
            BraxUliceKit.S(apGranit).Tri(s0, s1, s2, Rr * (e == p0 ? -1f : 1f));
        }
        // zadaszenie: szkło na 3 czarnych wspornikach (profil zbieżny) z cięgnami, pas LED, płyta z literami
        float yd = y0 + 3.5f, wD = p1 - p0 + 2.4f, wys = 2.6f;
        for (int q = 0; q <= 2; q++)
        {
            float s = sm - wD * .5f + .3f + q * (wD - .6f) / 2f;
            Wyciag(D(apCzarny), new[] { new Vector2(0f, -.26f), new Vector2(wys, -.06f), new Vector2(wys, 0f), new Vector2(0f, 0f) }, P(s - .05f, yd, lzFace()), Rr, Vector3.up, N, .1f);
            D(apCzarny).Rura(P(s, yd + 2.0f, lzFace()), P(s, yd + .02f, wys - .2f + lzFace()), .02f, 8);
        }
        D(BraxUliceKit.SzkloPrzezroczyste).OBox(P(sm, yd + .012f, wys * .5f + lzFace() + .02f), Rr, Vector3.up, N, wD, .024f, wys - .04f);
        D(apLed).OBox(P(sm, yd - .17f, wys + lzFace() + .021f), Rr, Vector3.up, N, wD - .5f, .05f, .04f, true);
        const string NAPIS = "WEJŚCIE ZAWODNIKÓW";
        float cap = .26f, w = BraxUliceKit.SzerokoscNapisu(NAPIS, cap); if (w > wD - .4f) cap *= (wD - .4f) / w;
        float dL = wys - .3f + lzFace();
        D(apCzarny).OBox(P(sm, yd + .024f + (cap + .12f) * .5f, dL - .012f), Rr, Vector3.up, N, BraxUliceKit.SzerokoscNapisu(NAPIS, cap) + .24f, cap + .12f, .024f);
        BraxUliceKit.Napis3D(NAPIS, P(sm, yd + .024f + .06f, dL), N, cap, .05f, apLit, apBoki);
        // kinkiety po bokach drzwi (czarne, ciepłe światło w dół), wycieraczka wpuszczona w podjazd nie — leży na posadzce za drzwiami
        foreach (float e in new[] { p0 - .45f, p1 + .45f })
        {
            { var k0 = P(e, y0 + 2.45f, .02f) - Rr * .07f; var k1 = P(e, y0 + 2.75f, .16f) + Rr * .07f; D(apCzarny).Poducha(Vector3.Min(k0, k1), Vector3.Max(k0, k1), .02f, 0f, 2); }
            D(apLedSufit).OBox(P(e, y0 + 2.44f, .09f), Rr, N, Vector3.down, .1f, .1f, .004f, true);
        }
        BraxRegion.Warm(root, "Arena: światło wejścia zawodników", P(sm, y0 + 3.2f, 1.6f), .9f, 7f);
        Miejsca["arena_wejscie_zawodnikow"] = P(sm, y0, 3.2f); Miejsca["arena_wejscie_zawodnikow_prog"] = P(sm, F, -.6f); apMiejsc += 2;
        Czlowiek("Wejście zawodników", "ochrona", "stoi", P(p1 + 1.1f, y0, 1.6f), N, KlStoi);
        BraxMiastoA.Akcja(root, "arena_wejscie_zawodnikow", "WEJŚCIE ZAWODNIKÓW", "Tylne wejście ARENY BRAXHORN: korytarz do szatni Braxa i gości, dalej tunel do klatki.", P(sm, y0, 2.2f), 1.8f);
        apElem += 6;
    }

    // STREFA MOKRA szatni (sg: +1 Braxa, −1 gości): x xM…x1, z zIn (lico ściany szatni) … zOut (lico ściany dalekiej). Ściany
    // z płytek (long_white_tiles) od środka, grafit od zewnątrz; posadzka antypoślizgowa 2.5 cm nad posadzką hali; 2 natryski za
    // szkłem w czarnych ramach (deszczownica, bateria, odpływ), kabina WC (HPL dąb, miska wisząca), wieszaki na ręczniki, LED.
    static void ApStrefaMokra(float sg, float F, float h, float t, float xM, float x1, float zIn, float zOut, float x0)
    {
        float zA = Mathf.Min(zIn, zOut), zB = Mathf.Max(zIn, zOut);
        // lica równoległe bez nakładania: ściana zachodnia kończy się na licu ściany dalekiej, ściany poprzeczne kończą się na x1
        // (dalej okładzina tylna 9.5 cm do ściany areny — jej czoło styka się licem przeciwnym z okładziną tunelu)
        ApSciana(false, xM - t * .5f, zA, zB, t, F, F + h, null, apAkust, apPlytki);
        ApSciana(true, zOut + sg * t * .5f, xM - t, x1, t, F, F + h, null, sg > 0 ? apPlytki : apAkust, sg > 0 ? apAkust : apPlytki);
        float zt0 = zIn - sg * t, zt1 = zOut + sg * t;
        ApSciana(false, x1 + .0475f, Mathf.Min(zt0, zt1), Mathf.Max(zt0, zt1), .095f, F, F + h, null, apPlytki, apAkust, false);
        ApSufitPom(xM, x1, zA, zB, F + h, F + h + .15f, new List<Rect> { Rect.MinMaxRect(xM + .3f, (zA + zB) * .5f - .25f, xM + 1.6f, (zA + zB) * .5f + .25f) }, xM - t, x1 + .095f, zA - (sg < 0 ? t : 0f), zB + (sg > 0 ? t : 0f));
        var podl = BraxMiastoA.Tex("Arena: posadzka natrysków (płyty szare, antypoślizgowe)", 1.2f, new Color(.92f, .92f, .94f), new Color(.6f, .6f, .62f), .7f, "large_floor_tiles_02", "anti_skid_tiles");
        BraxUliceKit.S(podl).Quad(new Vector3(xM, F + .025f, zA), new Vector3(x1, F + .025f, zA), new Vector3(x1, F + .025f, zB), new Vector3(xM, F + .025f, zB), Vector3.up);
        float yP = F + .025f; var ws = new Vector3(0, 0, -sg);
        // natryski: 2 × 0.9 m przy ścianie dalekiej, przegrody szklane 0.95 m w czarnych profilach
        for (int k = 0; k < 2; k++)
        {
            float xa = xM + k * .92f, xb = xa + .9f, xc = (xa + xb) * .5f;
            var glowica = new Vector3(xc, F + 2.18f, zOut + ws.z * .38f);
            D(apChrom).Rura(new Vector3(xc, F + 2.22f, zOut), new Vector3(xc, F + 2.22f, zOut + ws.z * .38f), .012f, 8);
            Toczenie(D(apChrom), new[] { new Vector2(0f, 0f), new Vector2(.12f, 0f), new Vector2(.125f, .012f), new Vector2(.03f, .03f), new Vector2(0f, .03f) }, glowica, 24);
            { var m0 = new Vector3(xc - .09f, F + 1.0f, zOut + ws.z * .002f); var m1 = new Vector3(xc + .09f, F + 1.18f, zOut + ws.z * .03f); D(apChrom).Poducha(Vector3.Min(m0, m1), Vector3.Max(m0, m1), .01f, 0f, 2); }
            D(apChrom).Rura(new Vector3(xc, F + 1.09f, zOut + ws.z * .03f), new Vector3(xc + .08f, F + 1.09f, zOut + ws.z * .09f), .009f, 6);
            Toczenie(D(apChrom), new[] { new Vector2(.06f, 0f), new Vector2(0f, .005f) }, new Vector3(xc, yP, zOut + ws.z * .45f), 16);
            float xg = xb + .01f;   // szkło między natryskami / przed WC
            D(BraxUliceKit.SzkloPrzezroczyste).OBox(new Vector3(xg, F + 1.1f, zOut + ws.z * .475f), Vector3.forward, Vector3.up, Vector3.right, .95f, 2.0f, .01f);
            D(apCzarny).OBox(new Vector3(xg, F + 2.115f, zOut + ws.z * .475f), Vector3.forward, Vector3.up, Vector3.right, .95f, .03f, .03f);
            D(apCzarny).OBox(new Vector3(xg, F + .085f, zOut + ws.z * .475f), Vector3.forward, Vector3.up, Vector3.right, .95f, .03f, .03f);
            D(apCzarny).OBox(new Vector3(xg, F + 1.1f, zOut + ws.z * .965f), Vector3.forward, Vector3.up, Vector3.right, .03f, 2.06f, .03f);
            KolAA("szkło natrysku", new Vector3(xg - .02f, F, Mathf.Min(zOut, zOut + ws.z * .95f)), new Vector3(xg + .02f, F + 2.13f, Mathf.Max(zOut, zOut + ws.z * .95f)));
            BraxRegion.Warm(root, "Arena: światło natrysku", glowica + Vector3.up * .5f, .35f, 2.5f);
        }
        // kabina WC (HPL dąb) w narożniku przy ścianie tylnej areny
        var hplDab = BraxMiastoA.Tex("Arena WC: płyty HPL kabin (dąb)", 1.2f, new Color(1f, .97f, .92f), new Color(.62f, .48f, .32f), .5f, "oak_veneer_01", "wood_floor");
        float wx0 = xM + 1.86f, wx1 = x1, wc = (wx0 + wx1) * .5f, kd = 1.4f;
        D(hplDab).OBox(new Vector3(wx0 + .02f, F + 1.15f, zOut + ws.z * kd * .5f), Vector3.forward, Vector3.up, Vector3.right, kd - .01f, 2.0f, .03f);
        var front = zOut + ws.z * kd;
        D(hplDab).OBox(new Vector3(wx1 - .07f, F + 1.15f, front), Vector3.right, Vector3.up, ws, .12f, 2.0f, .03f);
        float dwid = (wx1 - .13f) - (wx0 + .04f);
        DrzwiObrotowe((sg > 0 ? "szatnia Braxa" : "szatnia gości") + " WC kabina", new Vector3(wx0 + .04f, F, front), Vector3.right, ws, dwid - .01f, 2.0f, .15f, hplDab);
        BraxCeramika.MiskaWiszaca(new Vector3(wc, yP, zOut), Vector3.right, ws);
        KolAA("miska WC", new Vector3(wc - .22f, F, Mathf.Min(zOut, zOut + ws.z * .6f)), new Vector3(wc + .22f, F + .45f, Mathf.Max(zOut, zOut + ws.z * .6f)));
        // wieszaki na ręczniki na ścianie od strony szatni (płytki), ręczniki
        for (int k = 0; k < 3; k++)
        {
            var hp = new Vector3(xM + .35f + k * .3f, F + 1.65f, zIn - sg * .0f);
            D(apChrom).Rura(hp, hp + ws * -.0f + new Vector3(0, 0, sg * .07f), .01f, 6);
        }
        BraxRegion.Warm(root, "Arena: światło strefy mokrej", new Vector3((xM + x1) * .5f, F + h - .4f, (zA + zB) * .5f), .6f, 4f);
        Miejsca[sg > 0 ? "arena_natryski_braxa" : "arena_natryski_gosci"] = new Vector3(xM + 1.0f, yP, zIn + sg * .7f); apMiejsc++;
        apElem += 8;
    }

    // drzwi zamknięte (ewakuacyjne / służbowe): dwa skrzydła stalowe w ościeżnicy, pochwyt antypaniczny od środka, kolizja, znak
    static void ApDrzwiZamkniete(Vector3 c, Vector3 Rr, Vector3 N, float w, float h, string nazwa, Vector3 znak, Vector3 znakN, bool zZnakiem)
    {
        var lak = D(BraxMiastoA.Mat("Arena premium: drzwi stalowe (lakier grafit)", new Color(.2f, .21f, .22f), .45f, .3f)); var ch = D(apChrom);
        foreach (float sg in new[] { -1f, 1f })
        {
            var sc = c + Rr * (sg * w * .25f) + Vector3.up * (h * .5f);
            lak.OBox(sc, Rr, Vector3.up, N, w * .5f - .012f, h - .01f, .05f);
            var pz = sc - N * .1f + Vector3.down * (h * .5f - 1.0f * K);
            ch.Rura(pz - Rr * (w * .2f), pz + Rr * (w * .2f), .02f, 8);
            foreach (float e in new[] { -1f, 1f }) ch.Rura(pz + Rr * (e * w * .19f), pz + Rr * (e * w * .19f) + N * .075f, .012f, 6);
        }
        KolA(nazwa, c + Vector3.up * (h * .5f), N, new Vector3(w, h, .12f));
        if (zZnakiem) ApZnakWyjscia(znak, znakN);
        apElem++;
    }

    static void ApZnakWyjscia(Vector3 p, Vector3 n)
    {
        n.y = 0; n.Normalize(); var r = Vector3.Cross(Vector3.up, n);
        D(apZnak).OBox(p + n * .015f, r, Vector3.up, n, .44f, .18f, .03f, true);
        BraxUliceKit.Napis3D("WYJŚCIE", p + n * .03f + Vector3.down * .045f, n, .085f, .006f, apLit, apBoki);
        apElem++;
    }
    static void ApGasnica(Vector3 p, Vector3 n)   // p: punkt na ścianie (wys. uchwytu), n: lico
    {
        n.y = 0; n.Normalize(); var r = Vector3.Cross(Vector3.up, n); float s = K;
        var b = p + n * (.1f * s) + Vector3.down * (.5f * s);
        Toczenie(D(apCzerw), new[] { new Vector2(0, 0), new Vector2(.066f * s, 0), new Vector2(.074f * s, .006f * s), new Vector2(.078f * s, .02f * s), new Vector2(.078f * s, .37f * s), new Vector2(.076f * s, .41f * s), new Vector2(.069f * s, .445f * s), new Vector2(.055f * s, .472f * s), new Vector2(.037f * s, .49f * s), new Vector2(.022f * s, .5f * s), new Vector2(0, .5f * s) }, b, 28);   // 12.11: zaokrąglone ramię i dno (było kanciaste)
        D(apCzarny).Rura(b + Vector3.up * .5f * s, b + Vector3.up * .58f * s, .018f * s, 8);
        D(apCzarny).Rura(b + Vector3.up * .57f * s, b + Vector3.up * .57f * s + r * .1f * s, .012f * s, 6);
        D(apCzarny).Rura(b + Vector3.up * .54f * s - r * .02f, b + Vector3.up * .2f * s - r * .09f * s, .011f * s, 6);
        D(apChrom).Rura(p - n * .002f + Vector3.down * .2f * s, p + n * .03f * s + Vector3.down * .2f * s, .03f * s, 8);
        apElem++;
    }
    static void ApGniazdko(Vector3 p, Vector3 n)
    {
        n.y = 0; n.Normalize(); var r = Vector3.Cross(Vector3.up, n); float w = .085f * K;
        Wyciag(D(apBialy), PZ(w, w, .012f, Vector2.zero), p, n, Vector3.up, r, .011f);
        D(apBialy).Rura(p + n * .011f, p + n * .017f, w * .3f, 12);
        apElem++;
    }

    // ściana pomieszczenia w osiach świata (wzdX — wzdłuż x na z = cc, inaczej wzdłuż z na x = cc), otwory (od, do, wys.) w osi a;
    // lico „−” i „+” osobnymi materiałami, ościeża po stronie „+”, wierzch, czoła, kolizje, listwy i ościeżnice
    static void ApSciana(bool wzdX, float cc, float a0, float a1, float t, float y0, float y1, (float a, float b, float h)[] otw, Material mMinus, Material mPlus, bool listwy = true)
    {
        var rects = new List<Rect>(); if (otw != null) foreach (var o in otw) rects.Add(Rect.MinMaxRect(o.a - a0, y0, o.b - a0, y0 + o.h));
        Vector3 R = wzdX ? Vector3.right : Vector3.forward, Nn = wzdX ? Vector3.forward : Vector3.right;
        Vector3 A(float d) => wzdX ? new Vector3(a0, 0, cc + d) : new Vector3(cc + d, 0, a0);
        float L = a1 - a0;
        BraxMiastoA.Sciana(BraxUliceKit.S(mPlus), A(t * .5f), R, Nn, L, y0, y1, rects, t, BraxUliceKit.S(mPlus));
        BraxMiastoA.Sciana(BraxUliceKit.S(mMinus), A(-t * .5f), R, -Nn, L, y0, y1, rects);
        var sg = BraxUliceKit.S(mPlus);
        sg.Quad(A(-t * .5f) + Vector3.up * y1, A(t * .5f) + Vector3.up * y1, A(t * .5f) + R * L + Vector3.up * y1, A(-t * .5f) + R * L + Vector3.up * y1, Vector3.up);
        sg.Quad(A(-t * .5f) + Vector3.up * y0, A(t * .5f) + Vector3.up * y0, A(t * .5f) + Vector3.up * y1, A(-t * .5f) + Vector3.up * y1, -R);
        sg.Quad(A(-t * .5f) + R * L + Vector3.up * y0, A(t * .5f) + R * L + Vector3.up * y0, A(t * .5f) + R * L + Vector3.up * y1, A(-t * .5f) + R * L + Vector3.up * y1, R);
        Vector3 W(float a, float y, float d) => wzdX ? new Vector3(a, y, cc + d) : new Vector3(cc + d, y, a);
        float k0 = a0; var sorted = (otw ?? new (float, float, float)[0]).OrderBy(o => o.a).ToList();
        var lst = D(BraxMiastoA.Mat("Arena premium: listwy przypodłogowe (grafit)", new Color(.14f, .14f, .15f), .5f));
        var osc = D(BraxMiastoA.Mat("Arena premium: ościeżnice (stal szczotkowana)", new Color(.6f, .61f, .62f), .35f, .8f));
        foreach (var o in sorted.Concat(new[] { (a1, a1, 0f) }))
        {
            if (o.Item1 - k0 > .05f)
            {
                KolAA("ściana pomieszczenia", W(k0, y0, -t * .5f), W(o.Item1, y1, t * .5f));
                if (listwy) foreach (float sd in new[] { -1f, 1f }) lst.OBox(W((k0 + o.Item1) * .5f, y0 + .04f, sd * (t * .5f + .011f)), R, Vector3.up, Nn * sd, o.Item1 - k0, .08f, .022f, true);   // listwa 2.2 cm (lico ≥ 2 cm od ściany — zero migotania)
            }
            if (o.Item2 - o.Item1 > .05f)
            {
                KolAA("nadproże", W(o.Item1, y0 + o.Item3, -t * .5f), W(o.Item2, y1, t * .5f));
                foreach (float sd in new[] { -1f, 1f })   // ościeżnica: opaski na obu licach (nie w płaszczyźnie ściany — 1 cm przed nią)
                {
                    var nn = Nn * sd; float dd = sd * (t * .5f + .011f);   // opaska 2.2 cm (lico ≥ 2 cm od ściany)
                    osc.OBox(W(o.Item1 - .03f, y0 + o.Item3 * .5f, dd), R, Vector3.up, nn, .06f, o.Item3, .022f, true);
                    osc.OBox(W(o.Item2 + .03f, y0 + o.Item3 * .5f, dd), R, Vector3.up, nn, .06f, o.Item3, .022f, true);
                    osc.OBox(W((o.Item1 + o.Item2) * .5f, y0 + o.Item3 + .03f, dd), R, Vector3.up, nn, o.Item2 - o.Item1 + .12f, .06f, .022f, true);
                }
            }
            k0 = Mathf.Max(k0, o.Item2);
        }
        apElem++;
    }
    // DRZWI DZIAŁAJĄCE (12.11, właściciel 15:27: „co z tymi drzwiami do WC — rozpierdolone”): dawniej skrzydła stały na sztywno
    // uchylone pod kątem (wyglądały jak wyrwane). Teraz każde skrzydło jest ZAMKNIĘTE w otworze i otwiera się samo przy podejściu
    // (BraxCityDoor — jak drzwi lokali R1: od gracza, zamyka się samo po 3 s, AKCJA), z klamkami po obu stronach i kolizją
    // jadącą ze skrzydłem. zawias = punkt na posadzce w osi zawiasu, wzdluz = od zawiasu wzdłuż zamkniętego skrzydła, n = normalna
    // ściany; skrzydło w = szerokość, h = wysokość, yDol = prześwit pod skrzydłem (kabiny 15 cm).
    internal static void DrzwiObrotowe(string label, Vector3 zawias, Vector3 wzdluz, Vector3 n, float w, float h, float yDol, Material m, Material klamkaM = null)
    {
        n.y = 0f; n.Normalize(); wzdluz.y = 0f; wzdluz.Normalize();
        var r = new GameObject("Drzwi: " + label).transform; r.SetParent(root, false);
        r.position = zawias; r.rotation = Quaternion.LookRotation(n, Vector3.up);
        float dir = Vector3.Dot(wzdluz, Vector3.Cross(Vector3.up, n)) >= 0f ? 1f : -1f;
        var z = new GameObject(label + " — skrzydło (zawias)").transform; z.SetParent(r, false);
        var sk = new UlSiatka(); var kl = new UlSiatka();
        Vector3 A = new Vector3(dir * .005f, yDol, -.02f), B = new Vector3(dir * (w - .005f), yDol + h, .02f);
        sk.Poducha(Vector3.Min(A, B), Vector3.Max(A, B), .006f, 0f, 2);
        float xk = dir * (w - .09f), yk = 1.0f * K;
        foreach (float sz in new[] { -1f, 1f })
        {
            var rz = new Vector3(xk, yk, sz * .02f);
            kl.Rura(rz, rz + new Vector3(0, 0, sz * .05f), .009f, 8);
            kl.Rura(rz + new Vector3(0, 0, sz * .05f), rz + new Vector3(-dir * .12f, 0, sz * .05f), .009f, 8);
        }
        BraxMiastoA.Obiekt(z, label + " — skrzydło", sk, m, true);
        BraxMiastoA.Obiekt(z, label + " — klamki", kl, klamkaM ? klamkaM : (apChrom ? apChrom : BraxMiastoA.Mat("Arena premium: chrom", new Color(.84f, .85f, .87f), .12f, .95f)), true);
        var col = z.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(dir * w * .5f, yDol + h * .5f, 0f); col.size = new Vector3(w - .01f, h, .04f);
        var d = r.gameObject.AddComponent<BraxCityDoor>(); d.id = "wyspa_drzwi_" + BraxUliceKit.Bezpieczna(label); d.label = label; d.leaves = new[] { z }; d.sides = new[] { dir };
        apElem++;
    }
    // drzwi wewnętrzne w otworze ściany osiowej (wzdX — ściana wzdłuż x na z = cc, inaczej wzdłuż z na x = cc), zawias w a,
    // skrzydło szerokości w; zamknięte w osi ściany, otwierają się przy podejściu (DrzwiObrotowe). sd i kier — zgodność wywołań.
    static void ApSkrzydlo(bool wzdX, float cc, float a, float w, float h, float sd, float kier, Material m)
    {
        Vector3 R = wzdX ? Vector3.right : Vector3.forward, Nn = wzdX ? Vector3.forward : Vector3.right;
        var zaw = (wzdX ? new Vector3(a, apF, cc) : new Vector3(cc, apF, a)) + R * .01f;
        DrzwiObrotowe("drzwi " + (wzdX ? "z" : "x") + cc.ToString("F2") + "_" + a.ToString("F2"), zaw, R, Nn, w - .02f, h - .02f, .005f, m);
    }
    // sufit z wnękami na panele LED (płaszczyzna sufitu wycięta, panel 3 cm wyżej, ościeża wnęki) + daszek pomieszczenia (wierzch i opaska)
    static void ApSufitPom(float x0, float x1, float z0, float z1, float y, float yTop, List<Rect> panele, float ox0, float ox1, float oz0, float oz1)
    {
        var xs = new SortedSet<float> { x0, x1 }; var zs = new SortedSet<float> { z0, z1 };
        foreach (var p in panele) { xs.Add(p.xMin); xs.Add(p.xMax); zs.Add(p.yMin); zs.Add(p.yMax); }
        var X = xs.ToArray(); var Z = zs.ToArray(); var s = BraxUliceKit.S(apSufitM);
        for (int i = 0; i < X.Length - 1; i++) for (int j = 0; j < Z.Length - 1; j++)
        {
            var cc = new Vector2((X[i] + X[i + 1]) * .5f, (Z[j] + Z[j + 1]) * .5f); if (panele.Any(p => p.Contains(cc))) continue;
            s.Quad(new Vector3(X[i], y, Z[j]), new Vector3(X[i + 1], y, Z[j]), new Vector3(X[i + 1], y, Z[j + 1]), new Vector3(X[i], y, Z[j + 1]), Vector3.down);
        }
        foreach (var p in panele)
        {
            float yl = y + .03f;
            D(apLedSufit).Quad(new Vector3(p.xMin, yl, p.yMin), new Vector3(p.xMax, yl, p.yMin), new Vector3(p.xMax, yl, p.yMax), new Vector3(p.xMin, yl, p.yMax), Vector3.down);
            var o = D(apAlu);
            o.Quad(new Vector3(p.xMin, y, p.yMin), new Vector3(p.xMax, y, p.yMin), new Vector3(p.xMax, yl, p.yMin), new Vector3(p.xMin, yl, p.yMin), Vector3.forward);
            o.Quad(new Vector3(p.xMin, y, p.yMax), new Vector3(p.xMax, y, p.yMax), new Vector3(p.xMax, yl, p.yMax), new Vector3(p.xMin, yl, p.yMax), Vector3.back);
            o.Quad(new Vector3(p.xMin, y, p.yMin), new Vector3(p.xMin, y, p.yMax), new Vector3(p.xMin, yl, p.yMax), new Vector3(p.xMin, yl, p.yMin), Vector3.right);
            o.Quad(new Vector3(p.xMax, y, p.yMin), new Vector3(p.xMax, y, p.yMax), new Vector3(p.xMax, yl, p.yMax), new Vector3(p.xMax, yl, p.yMin), Vector3.left);
            apElem++;
        }
        var b = BraxUliceKit.S(apAkust);
        b.Quad(new Vector3(ox0, yTop, oz0), new Vector3(ox1, yTop, oz0), new Vector3(ox1, yTop, oz1), new Vector3(ox0, yTop, oz1), Vector3.up);
        b.Quad(new Vector3(ox0, y, oz0), new Vector3(ox1, y, oz0), new Vector3(ox1, yTop, oz0), new Vector3(ox0, yTop, oz0), Vector3.back);
        b.Quad(new Vector3(ox0, y, oz1), new Vector3(ox1, y, oz1), new Vector3(ox1, yTop, oz1), new Vector3(ox0, yTop, oz1), Vector3.forward);
        b.Quad(new Vector3(ox0, y, oz0), new Vector3(ox0, y, oz1), new Vector3(ox0, yTop, oz1), new Vector3(ox0, yTop, oz0), Vector3.left);
        b.Quad(new Vector3(ox1, y, oz0), new Vector3(ox1, y, oz1), new Vector3(ox1, yTop, oz1), new Vector3(ox1, yTop, oz0), Vector3.right);
        KolAA("dach pomieszczenia", new Vector3(ox0, y, oz0), new Vector3(ox1, yTop, oz1));
    }

    // =====================================================================================================================
    // DACH: membrana PTFE w siodło między 8 kratownicami (pas dolny po żebrze, pas górny, krzyżulce), belka obwodowa, pierścień, świetlik
    static void ApDach()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — dach");
        float yE = apY0 + 13.9f, rE = (apAp - ApWew - .02f) / Mathf.Cos(Mathf.PI / 8f), rP = 6.5f, hP = 3.6f, ug = .9f; const int ns = 8, nt = 8;
        var sm = BraxUliceKit.S(BraxMiastoA.Mat("Arena: membrana dachu (PTFE)", new Color(.93f, .93f, .91f), .5f)); var st = BraxUliceKit.S(apStal);
        for (int i = 0; i < 8; i++)
        {
            int ii = i;
            Vector3 Mb(float s, float t)
            {
                var q = Vector3.Lerp(Vector3.Lerp(Wk(ii, rE), Wk(ii + 1, rE), s), Vector3.Lerp(Wk(ii, rP), Wk(ii + 1, rP), s), t);
                q.y = yE + t * hP - ug * Mathf.Sin(Mathf.PI * s) * Mathf.Sin(Mathf.PI * t); return q;
            }
            for (int a = 0; a < ns; a++) for (int b = 0; b < nt; b++)
            {
                Vector3 p00 = Mb(a / (float)ns, b / (float)nt), p10 = Mb((a + 1) / (float)ns, b / (float)nt), p11 = Mb((a + 1) / (float)ns, (b + 1) / (float)nt), p01 = Mb(a / (float)ns, (b + 1) / (float)nt);
                var nn = Vector3.Cross(p10 - p00, p01 - p00).normalized; if (nn.y < 0f) nn = -nn; sm.Quad(p00, p10, p11, p01, nn);
            }
            // kratownica nad żebrem: pas dolny (na żebrze), pas górny, krzyżulce (Warren)
            const int np = 10; Vector3 Dn(float t) => Mb(0f, t) + Vector3.up * .14f; Vector3 Up(float t) => Dn(t) + Vector3.up * (1.5f - .7f * t);
            st.Rura(Dn(0), Dn(1), .1f, 8); st.Rura(Up(0), Up(1), .09f, 8);
            for (int k = 0; k < np; k++) { float t0 = k / (float)np, t1 = (k + 1) / (float)np; st.Rura(Dn(t0), Up(t0), .045f, 6, false); st.Rura(Up(t0), Dn(t1), .045f, 6, false); }
            st.Rura(Dn(1), Up(1), .045f, 6, false); st.Rura(Dn(0), Dn(0) + Vector3.down * .6f, .12f, 8);
            st.Rura(Wk(i, rE) + Vector3.up * (yE + .05f), Wk(i + 1, rE) + Vector3.up * (yE + .05f), .22f, 8);
            st.Rura(Wk(i, rP) + Vector3.up * (yE + hP + .05f), Wk(i + 1, rP) + Vector3.up * (yE + hP + .05f), .28f, 8);
            // świetlik: szkło na szprosach
            var top = apC + Vector3.up * (yE + hP + 1.7f);
            BraxUliceKit.S(apSzklo).Tri(Wk(i, rP) + Vector3.up * (yE + hP + .33f), Wk(i + 1, rP) + Vector3.up * (yE + hP + .33f), top, Vector3.up);
            st.Rura(Wk(i, rP) + Vector3.up * (yE + hP + .3f), top, .05f, 6);
        }
        apElem += 8;
    }

    // =====================================================================================================================
    // KRZESEŁKO TRYBUN: profilowane siedzisko, gięte oparcie (niecka), noga z kotwą i poprzeczką — jedna siatka, 2 podsiatki
    static Mesh ApKrzeselko()
    {
        var pl = new UlSiatka(); var me = new UlSiatka(); float h = .45f * K, bw = .44f * K * .5f, sw = .46f * K;
        // siedzisko: profil z niecką i zaokrąglonym noskiem (budżet telefonu: ~150 trójkątów na krzesełko)
        var prof = new[] { new Vector2(-.25f, h - .032f), new Vector2(-.2f, h - .01f), new Vector2(.12f, h - .002f), new Vector2(.22f, h), new Vector2(.262f, h - .024f), new Vector2(.245f, h - .056f), new Vector2(-.24f, h - .05f) };
        Wyciag(pl, prof, new Vector3(-sw * .5f, 0, 0), Vector3.right, Vector3.up, Vector3.forward, sw);
        // oparcie: powłoka gięta (wklęsła ku siedzącemu), grubość 3 cm, pochylona do tyłu
        const int nu = 6, nv = 2; float gr = .03f;
        Vector3 Op(float s, float t) => new Vector3(s * bw, h + .07f + t * .36f * K, -.23f - t * .11f + .055f * s * s);
        Vector3 Nf(float s, float t) { var ds = new Vector3(bw, 0, .11f * s); var dt = new Vector3(0, .36f * K, -.11f); return Vector3.Cross(ds, dt).normalized; }
        for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++)
        {
            float s0 = -1f + 2f * i / nu, s1 = -1f + 2f * (i + 1) / nu, t0 = j / (float)nv, t1 = (j + 1) / (float)nv;
            var n = Nf((s0 + s1) * .5f, (t0 + t1) * .5f);
            pl.Quad(Op(s0, t0), Op(s1, t0), Op(s1, t1), Op(s0, t1), n);
            pl.Quad(Op(s0, t0) - n * gr, Op(s1, t0) - n * gr, Op(s1, t1) - n * gr, Op(s0, t1) - n * gr, -n);
        }
        for (int i = 0; i < nu; i++)
        {
            float s0 = -1f + 2f * i / nu, s1 = -1f + 2f * (i + 1) / nu;
            foreach (var (t, nn) in new[] { (1f, Vector3.up), (0f, Vector3.down) }) pl.Quad(Op(s0, t), Op(s1, t), Op(s1, t) - Nf(s1, t) * gr, Op(s0, t) - Nf(s0, t) * gr, nn);
        }
        for (int j = 0; j < nv; j++)
        {
            float t0 = j / (float)nv, t1 = (j + 1) / (float)nv;
            foreach (var (s, nn) in new[] { (1f, Vector3.right), (-1f, Vector3.left) }) pl.Quad(Op(s, t0), Op(s, t1), Op(s, t1) - Nf(s, t1) * gr, Op(s, t0) - Nf(s, t0) * gr, nn);
        }
        // stal: noga z kotwą (płyta), poprzeczka pod siedziskiem, wspornik oparcia
        me.Rura(new Vector3(0, .022f, -.14f), new Vector3(0, h - .055f, -.07f), .032f, 6, false);
        me.Walec(new Vector3(0, 0, -.14f), .085f, .022f, 6);   // kotwa 2.2 cm (wierzch ponad 2 cm nad betonem stopnia — zero migotania)
        me.Rura(new Vector3(-sw * .38f, h - .068f, -.06f), new Vector3(sw * .38f, h - .068f, -.06f), .016f, 4, false);
        me.Rura(new Vector3(0, h - .06f, -.2f), Op(0, .25f) - Nf(0, .25f) * (gr + .012f), .018f, 4, false);
        var m1 = pl.Zbuduj("plastik"); var m2 = me.Zbuduj("stal");
        var m = new Mesh { name = "A: arena premium — krzesełko trybun (siedzisko + stal)" };
        m.CombineMeshes(new[] { new CombineInstance { mesh = m1, transform = Matrix4x4.identity }, new CombineInstance { mesh = m2, transform = Matrix4x4.identity } }, false, false);
        m.RecalculateBounds(); Object.DestroyImmediate(m1); Object.DestroyImmediate(m2);
        Directory.CreateDirectory(BraxMiastoA.Out + "/Wyspa");
        BraxZapisAssetu.Utworz(m, BraxMiastoA.Out + "/Wyspa/arena_krzeselko.asset");
        return m;
    }
    static Material ApInst(Material m) { if (m && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); } return m; }

    // fotel klubowy (loże VIP): cokół, poducha siedziska, oparcie pochylone, podłokietniki — profile zaokrąglone
    static void ApFotelKlubowy(UlSiatka s, Vector3 p, Vector3 przod)
    {
        przod.y = 0; przod.Normalize(); var r = Vector3.Cross(Vector3.up, przod); float w = .84f, d = .82f, hs = .45f * K, h0 = hs - .2f;
        Wyciag(s, PZ(d - .1f, h0, .02f, new Vector2(.0f, h0 * .5f)), p - r * (w * .5f - .06f), r, Vector3.up, przod, w - .12f);
        Wyciag(s, PZ(d - .14f, .2f, .07f, new Vector2(.03f, h0 + .1f)), p - r * (w * .5f - .14f), r, Vector3.up, przod, w - .28f);
        Wyciag(s, Obrot(PZ(.2f, .6f, .08f, new Vector2(-d * .5f + .13f, hs + .26f)), 12f, new Vector2(-d * .5f + .13f, hs)), p - r * (w * .5f - .14f), r, Vector3.up, przod, w - .28f);
        foreach (float sg in new[] { -1f, 1f }) Wyciag(s, PZ(d - .04f, hs + .16f, .07f, new Vector2(0f, (hs + .16f) * .5f)), p + r * (sg < 0 ? -w * .5f : w * .5f - .14f), r, Vector3.up, przod, .14f);
    }

    // =====================================================================================================================
    // TRYBUNY (cięciwy ośmioboku jak w starej arenie — rzędy, przejścia i loże VIP), krzesełka instancjami, kibice ≤ 150
    static int ApTrybuny()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — trybuny");
        float F = apF; var c = apC; const int nb = 8; int wej = apWej, tunel = apTun;
        var tb = BraxUliceKit.S(apBeton); var tk = new UlSiatka();
        var stopM = BraxUliceKit.S(BraxMiastoA.Mat("Arena: stopnie przejść (beton jasny)", new Color(.56f, .57f, .58f), .85f));
        var nosek = D(BraxMiastoA.Mat("Arena premium: noski stopni (aluminium ryflowane)", new Color(.62f, .63f, .62f), .5f, .7f));
        float r0 = 9.5f, rz = .9f * K, hz = .42f * K; const int rzedy = 9, rzVip = 6;
        int Mod(int i) => ((i % nb) + nb) % nb;
        bool Jest(int i) => Mod(i) != wej && Mod(i) != tunel;
        bool Vip(int i) => Mod(i) == Mod(wej + 1) || Mod(i) == Mod(wej - 1);
        int Rzedow(int i) => !Jest(i) ? 0 : Vip(i) ? rzVip + 1 : rzedy;
        int Szczyt(int i, int j) => Vip(i) || Vip(j) ? rzVip : rzedy;
        float RA(int q) => r0 + q * rz;
        float RB(int i, int q) => Vip(i) && q == rzVip ? r0 + rzedy * rz : r0 + (q + 1) * rz;
        Vector3 P(float r, float ang, float y) => new Vector3(c.x + Mathf.Cos(ang) * r, y, c.z + Mathf.Sin(ang) * r);
        var por = D(apAlu); var szkP = D(BraxUliceKit.SzkloPrzezroczyste);
        var skora = D(BraxMiastoA.Mat("Arena: fotele lóż VIP (skóra)", new Color(.09f, .09f, .1f), .45f));
        var szron = D(BraxMiastoA.Mat("Arena: przegrody lóż (szkło satynowe)", new Color(.8f, .85f, .86f, .55f), .2f));
        var orzech = D(BraxMiastoA.Mat("Arena: stoliki lóż (orzech)", new Color(.32f, .2f, .12f), .45f));
        void Barierka(Vector3 a, Vector3 b, Vector3 przod)
        {
            float L = Vector3.Distance(a, b); int np = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
            por.Rura(a + Vector3.up * 1.1f, b + Vector3.up * 1.1f, .03f, 8); por.Rura(a + Vector3.up * .55f, b + Vector3.up * .55f, .015f, 6);
            for (int s = 0; s <= np; s++) { var p = Vector3.Lerp(a, b, s / (float)np); por.Rura(p, p + Vector3.up * 1.1f, .025f, 6); }
            KolA("barierka trybun", (a + b) * .5f + Vector3.up * .55f, przod, new Vector3(L, 1.1f, .1f));
        }
        void Balustrada(Vector3 a, Vector3 b, Vector3 przod, float hb)   // szkło w stopce aluminiowej z poręczą
        {
            float L = Vector3.Distance(a, b); var rr = (b - a) / L;
            por.OBox((a + b) * .5f + Vector3.up * .05f, rr, Vector3.up, przod, L, .1f, .07f, false, true);
            szkP.OBox((a + b) * .5f + Vector3.up * (.1f + (hb - .14f) * .5f), rr, Vector3.up, przod, L - .02f, hb - .14f, .016f);
            por.Rura(a + Vector3.up * hb, b + Vector3.up * hb, .032f, 10);
            KolA("balustrada szklana", (a + b) * .5f + Vector3.up * hb * .5f, przod, new Vector3(L, hb, .08f));
        }
        var krz = ApKrzeselko();
        var mGraf = ApInst(BraxMiastoA.Mat("Arena premium: krzesełko (polipropylen grafit, instancje)", new Color(.09f, .09f, .1f), .5f));
        var mZiel = ApInst(BraxMiastoA.Mat("Arena premium: krzesełko (polipropylen zielony, instancje)", new Color(.22f, .6f, .14f), .5f));
        var mStal = ApInst(BraxMiastoA.Mat("Arena premium: noga krzesełka (stal, instancje)", new Color(.35f, .36f, .38f), .4f, .7f));
        var gK = new GameObject("Arena premium: krzesełka (instancje GPU, LOD na sektor)").transform; gK.SetParent(root, false);
        var widownia = new List<(Vector3 p, Vector3 f)>(); int nKrz = 0, nVip = 0;
        for (int i = 0; i < nb; i++)
        {
            if (!Jest(i)) continue;
            var sekt = new GameObject("sektor " + (char)('A' + Mod(i - wej - 1))).transform; sekt.SetParent(gK, false);
            float a0 = (i + .5f) * Mathf.PI * 2f / nb, a1 = (i + 1.5f) * Mathf.PI * 2f / nb, am = (a0 + a1) * .5f, ch = Mathf.Cos((a1 - a0) * .5f);
            var dm = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
            var e0 = Vector3.Cross(Vector3.up, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0))).normalized;
            var e1 = -Vector3.Cross(Vector3.up, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1))).normalized;
            int nq = Rzedow(i);
            for (int q = 0; q < nq; q++)
            {
                float ra = RA(q), rb = RB(i, q), yt = F + (q + 1) * hz;
                Vector3 A0 = P(ra, a0, yt), A1 = P(ra, a1, yt), B0 = P(rb, a0, yt), B1 = P(rb, a1, yt), A0d = P(ra, a0, yt - hz), A1d = P(ra, a1, yt - hz);
                tb.Quad(A0, A1, B1, B0, Vector3.up); tk.Quad(A0, A1, B1, B0, Vector3.up);
                tb.Quad(A0d, A1d, A1, A0, -dm); tk.Quad(A0d, A1d, A1, A0, -dm);
                if (q == nq - 1) { tb.Quad(P(rb, a0, F), P(rb, a1, F), B1, B0, dm); tk.Quad(P(rb, a0, F), P(rb, a1, F), B1, B0, dm); }
                bool k0 = Rzedow(i - 1) <= q, k1 = Rzedow(i + 1) <= q;
                if (k0) { tb.Quad(P(ra, a0, F), P(rb, a0, F), B0, A0, e0); tk.Quad(P(ra, a0, F), P(rb, a0, F), B0, A0, e0); Barierka(P(ra + .1f, a0, yt) - e0 * .08f, P(rb - .1f, a0, yt) - e0 * .08f, e0); }
                if (k1) { tb.Quad(P(ra, a1, F), P(rb, a1, F), B1, A1, e1); tk.Quad(P(ra, a1, F), P(rb, a1, F), B1, A1, e1); Barierka(P(ra + .1f, a1, yt) - e1 * .08f, P(rb - .1f, a1, yt) - e1 * .08f, e1); }
                float dl = Vector3.Distance(A0, A1); var rr = (A1 - A0) / dl;
                if (Vip(i) && q == rzVip)
                {
                    // LOŻE VIP: parapet szklany, przegrody z szkła satynowego, fotele klubowe, stoliki toczone
                    float gl = (rb - ra) * ch, m0 = Jest(i - 1) ? .85f : .25f, m1 = Jest(i + 1) ? .85f : .25f;
                    Balustrada(A0 + rr * m0 + dm * .1f, A1 - rr * m1 + dm * .1f, dm, 1.0f * K);
                    int nl = Mathf.Max(1, Mathf.FloorToInt((dl - m0 - m1) / 3.0f)); float wl = (dl - m0 - m1) / nl, lp = gl - 1.25f;
                    for (int L = 0; L < nl; L++)
                    {
                        float s0 = m0 + L * wl;
                        if (L > 0) { var pc = A0 + rr * s0 + dm * (.12f + lp * .5f) + Vector3.up * .8f * K; szron.OBox(pc, dm, Vector3.up, rr, lp, 1.6f * K, .03f); KolA("przegroda loży", pc, rr, new Vector3(lp, 1.6f * K, .08f)); }
                        foreach (float fx in new[] { .24f, .76f })
                        {
                            var sp = A0 + rr * (s0 + wl * fx) + dm * 1.0f;
                            ApFotelKlubowy(skora, sp, -dm);
                            BraxMiastoA.Siedzisko(root, "FOTEL VIP", sp + Vector3.up * .45f * K, -dm);
                            KolA("fotel VIP", sp + Vector3.up * .3f * K, dm, new Vector3(.8f, .6f * K, .8f));
                            Czlowiek("Loża VIP", "gość VIP", "siedzi", sp + Vector3.up * .45f * K, -dm, KlSiedzi); nVip++;
                        }
                        var st = A0 + rr * (s0 + wl * .5f) + dm * .75f;
                        Toczenie(orzech, new[] { new Vector2(0, 0), new Vector2(.2f, 0), new Vector2(.2f, .02f), new Vector2(.05f, .04f), new Vector2(.045f, .5f * K), new Vector2(.28f, .5f * K), new Vector2(.3f, .52f * K + .01f), new Vector2(.28f, .52f * K + .03f), new Vector2(0, .52f * K + .03f) }, st, 18);
                    }
                    Barierka(P(rb - .1f, a0, yt) + rr * .3f, P(rb - .1f, a1, yt) - rr * .3f, dm);
                    Miejsca["arena_loze_vip_" + i] = A0 + rr * dl * .5f + dm * (gl - .55f); apMiejsc++;
                    continue;
                }
                float mm0 = Jest(i - 1) && q <= Szczyt(i, i - 1) ? .8f : .2f, mm1 = Jest(i + 1) && q <= Szczyt(i, i + 1) ? .8f : .2f;
                float sp0 = .55f * K; int nf = Mathf.FloorToInt((dl - mm0 - mm1) / sp0); float rest = (dl - mm0 - mm1 - nf * sp0) * .5f;
                var mPl = q % 4 == 1 ? mZiel : mGraf;
                for (int f = 0; f < nf; f++)
                {
                    var sp = A0 + rr * (mm0 + rest + (f + .5f) * sp0) + dm * (rz * ch - .4f);
                    var go = new GameObject("krzesełko " + (q + 1) + "/" + (f + 1)); go.transform.SetParent(sekt, false);
                    go.transform.position = sp; go.transform.rotation = Quaternion.LookRotation(-dm, Vector3.up);
                    go.AddComponent<MeshFilter>().sharedMesh = krz; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { mPl, mStal };
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);   // BEZ BatchingStatic — batching zjadłby instancing
                    var siad = sp + Vector3.up * (.45f * K) - dm * .02f;
                    // Pierwszy rząd ma interakcje BraxSeat: pozostaje wolny dla gracza.
                    if (q > 0) widownia.Add((siad, -dm)); nKrz++;
                    if (q == 0) BraxMiastoA.Siedzisko(go.transform, "KRZESEŁKO TRYBUN", siad, -dm);
                }
                if (q == 0 && nf > 0) Balustrada(A0 + rr * (mm0 - .1f) + dm * .04f, A1 - rr * (mm1 - .1f) + dm * .04f, dm, .82f * K);
                if (q == nq - 1) Barierka(B0 + rr * .1f - dm * .08f, B1 - rr * .1f - dm * .08f, dm);
            }
            var rs = sekt.GetComponentsInChildren<Renderer>(); if (rs.Length > 0)
            {
                var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                var lod = sekt.gameObject.AddComponent<LODGroup>(); float roz = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                lod.SetLODs(new[] { new LOD(Mathf.Clamp(roz / (2f * 75f * .52f), .01f, .6f), rs) }); lod.RecalculateBounds();
            }
            apElem++;
        }
        // PRZEJŚCIA na stykach sektorów: stopnie (pół rzędu) z noskami
        int nPrz = 0;
        for (int i = 0; i < nb; i++)
        {
            if (!Jest(i) || !Jest(i + 1)) continue;
            int szczyt = Szczyt(i, i + 1); nPrz++;
            float ab = (i + 1.5f) * Mathf.PI * 2f / nb; var dr = new Vector3(Mathf.Cos(ab), 0, Mathf.Sin(ab)); var tg = Vector3.Cross(Vector3.up, dr);
            void Stopien(float rA, float rB, float ys0, float ys1)
            {
                var cS = c + dr * ((rA + rB) * .5f) + Vector3.up * ((ys0 + ys1) * .5f);
                stopM.OBox(cS, tg, Vector3.up, dr, 1.3f, ys1 - ys0, rB - rA, false, true); tk.OBox(cS, tg, Vector3.up, dr, 1.3f, ys1 - ys0, rB - rA, false, true);
                nosek.OBox(c + dr * (rA + .025f) + Vector3.up * (ys1 + .004f), tg, Vector3.up, dr, 1.2f, .008f, .05f, false, true);
            }
            Stopien(r0 - rz * .5f, r0, F, F + hz * .5f);
            for (int q = 0; q < szczyt; q++) Stopien(RA(q) + rz * .5f, RA(q + 1), F + (q + 1) * hz, F + (q + 1.5f) * hz);
            Miejsca["arena_przejscie_" + i] = c + dr * (r0 - .6f) + Vector3.up * F; apMiejsc++;
        }
        var tkm = tk.Zbuduj("A: arena premium — trybuny (kolizja)"); BraxZapisAssetu.Utworz(tkm, AssetDatabase.GenerateUniqueAssetPath(BraxMiastoA.Out + "/Wyspa/arena_trybuny_kolizja.asset"));
        var tkg = new GameObject("kolizja: trybuny (bryła)"); tkg.transform.SetParent(kol, false); tkg.AddComponent<MeshCollider>().sharedMesh = tkm; apKol++;
        // KIBICE ≤ 150 — równomiernie po wszystkich krzesełkach (BraxRegionRuchMiasta.LudzieZMiejsc sadza każdego)
        int nKib = Mathf.Min(150, widownia.Count);
        for (int k = 0; k < nKib; k++) { var w = widownia[Mathf.Min(widownia.Count - 1, Mathf.FloorToInt((k + .37f) * widownia.Count / (float)nKib))]; Czlowiek("Trybuny ARENY", "kibic", "siedzi", w.p, w.f, KlKibic); }
        apKibice = nKib;
        BraxMiastoA.Log("WYSPA arena premium: trybuny — krzesełek " + nKrz + " (1 siatka, instancje), przejść " + nPrz + ", foteli VIP " + nVip + ", kibiców " + nKib);
        return nKrz + nVip;
    }

    // =====================================================================================================================
    // KLATKA (oktagon) z kodu: podest z fartuchem, pas słupków (stal), mata z wycięciem, słupki w osłonach, siatka ogniw, drzwiczki
    static Material ApSiatkaMat()
    {
        string path = BraxMiastoA.Out + "/Wyspa/arena_siatka_ogniwa.png";
        if (!File.Exists(path))
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int u = (x + y) % 32, v = ((x - y) % 32 + 32) % 32; bool drut = u < 3 || v < 3;
                px[y * n + x] = drut ? new Color(.62f, .63f, .64f, 1f) : new Color(.1f, .1f, .1f, 0f);
            }
            t.SetPixels(px); t.Apply(); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is TextureImporter imp)
        {
            imp.alphaIsTransparency = true; imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
            imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = .5f; imp.maxTextureSize = 64; imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return BraxMiastoA.ZShadera(BraxCityMaterials.ShaderName, "Arena premium: siatka klatki (ogniwa, maska alfa)", m =>
        {
            m.SetTexture("_MainTex", tex); m.SetColor("_Color", new Color(.2f, .2f, .21f, 1f)); m.SetFloat("_Roughness", .45f); m.SetFloat("_Metallic", .6f);
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .5f); m.SetFloat("_Cull", 0f); m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout");
        });
    }
    static Material ApLogoMaty()
    {
        try
        {
            string path = BraxMiastoA.Out + "/Wyspa/arena_mata_logo.png"; const int n = 512;
            var px = new Color[n * n]; var tlo = new Color(.2f, .52f, .12f); var bial = new Color(.95f, .95f, .93f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x - n * .5f, dy = y - n * .5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * n + x] = r > n * .44f && r < n * .46f ? bial : tlo;   // okrąg logo
            }
            BraxUliceKit.NapisWTeksturze(px, n, n, "BRAXHORN", n * .5f, n * .5f - 22f, 46f, bial);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.SetPixels(px); t.Apply(); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter imp) { imp.wrapMode = TextureWrapMode.Clamp; imp.maxTextureSize = 512; imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!tex) throw new System.InvalidOperationException("Nie zaimportowano logo maty");
            return BraxMiastoA.ZShadera(BraxCityMaterials.ShaderName, "Arena premium: środek maty (logo BRAXHORN w teksturze)", m => { m.SetTexture("_MainTex", tex); m.SetColor("_Color", Color.white); m.SetFloat("_Roughness", .7f); m.SetFloat("_Metallic", 0f); });
        }
        // R1: logo maty to detal — bez niego środek maty dostaje zwykły materiał maty, ostrzeżenie, build idzie dalej
        catch (System.Exception e) { Ostrzez("BRAXHORN_WYSPA_DO_POPRAWKI logo maty (środek maty w zieleni BRAXHORN bez logo): " + e); return BraxMiastoA.Mat("Arena premium: środek maty (zieleń BRAXHORN, bez logo)", new Color(.2f, .52f, .12f), .7f); }
    }
    static void ApKlatka()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — klatka");
        var c = apC; float F = apF, ri = 4.55f * K, rc = ri / Mathf.Cos(Mathf.PI / 8f), hp = .9f * K, hf = 1.8f * K, ps = .15f, fa = .6f;
        float yT = F + hp; int tunel = apTun, czerw = (tunel + 3) % 8, nieb = (tunel + 6) % 8;
        Vector3 Kw(int i, float r) { float a = (i + .5f) * Mathf.PI * 2f / 8f; return new Vector3(c.x + Mathf.Cos(a) * r, 0, c.z + Mathf.Sin(a) * r); }
        var cz = BraxUliceKit.S(apCzarny); var winyl = BraxUliceKit.S(BraxMiastoA.Mat("Arena premium: fartuch podestu (winyl czarny)", new Color(.05f, .05f, .055f), .7f));
        var stalP = BraxUliceKit.S(BraxMiastoA.Mat("Arena premium: pas słupków (stal grafit)", new Color(.2f, .2f, .21f), .5f, .6f));
        var mata = BraxMiastoA.Mat("Arena: mata klatki (winyl)", new Color(.88f, .88f, .86f), .7f);
        var mataZ = BraxMiastoA.Mat("Arena premium: środek maty (zieleń BRAXHORN)", new Color(.2f, .52f, .12f), .7f);
        var mm = new UlSiatka(); var mz = new UlSiatka(); float rZ = 2.4f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 Y(Vector3 v) => v + Vector3.up * yT;
            winyl.Quad(Kw(i, rc + fa) + Vector3.up * F, Kw(i + 1, rc + fa) + Vector3.up * F, Kw(i + 1, rc + fa) + Vector3.up * yT, Kw(i, rc + fa) + Vector3.up * yT, ((Kw(i, 1) + Kw(i + 1, 1)) * .5f - c).normalized);
            winyl.Quad(Y(Kw(i, rc + ps)), Y(Kw(i + 1, rc + ps)), Y(Kw(i + 1, rc + fa)), Y(Kw(i, rc + fa)), Vector3.up);       // fartuch
            stalP.Quad(Y(Kw(i, rc - ps)), Y(Kw(i + 1, rc - ps)), Y(Kw(i + 1, rc + ps)), Y(Kw(i, rc + ps)), Vector3.up);        // pas słupków
            mm.Quad(Y(Kw(i, rZ)), Y(Kw(i + 1, rZ)), Y(Kw(i + 1, rc - ps)), Y(Kw(i, rc - ps)), Vector3.up);                    // mata (pierścień)
            int kz = mz.v.Count; mz.Tri(new Vector3(c.x, yT, c.z), Y(Kw(i + 1, rZ)), Y(Kw(i, rZ)), Vector3.up);               // środek maty (logo w teksturze)
            for (int q = kz; q < mz.v.Count; q++) mz.uv[q] = new Vector2((mz.v[q].x - c.x) / (2f * rZ) + .5f, (mz.v[q].z - c.z) / (2f * rZ) + .5f);
            cz.Rura(Kw(i, rc + fa) + Vector3.up * (yT - .03f), Kw(i + 1, rc + fa) + Vector3.up * (yT - .03f), .045f, 8);     // obrzeże fartucha (wałek)
        }
        BraxMiastoA.Obiekt(root, "Klatka: mata (z wycięciem pod pas słupków)", mm, mata, true); BraxMiastoA.Obiekt(root, "Klatka: środek maty (logo BRAXHORN)", mz, ApLogoMaty(), true);
        var siat = new UlSiatka(); var sMat = ApSiatkaMat(); const float oko = .13f;
        var gb = BraxUliceKit.S(BraxMiastoA.Mat("Arena: osłony klatki (pianka)", new Color(.06f, .06f, .06f), .8f));
        var gbC = BraxUliceKit.S(BraxMiastoA.Mat("Arena: osłona narożnika czerwonego", new Color(.72f, .07f, .07f), .7f));
        var gbN = BraxUliceKit.S(BraxMiastoA.Mat("Arena: osłona narożnika niebieskiego", new Color(.08f, .2f, .7f), .7f));
        void Panel(Vector3 p, Vector3 q, float ya, float yb)
        {
            int k = siat.v.Count; var nn = Vector3.Cross(q - p, Vector3.up).normalized;
            siat.Quad(p + Vector3.up * ya, q + Vector3.up * ya, q + Vector3.up * yb, p + Vector3.up * yb, nn);
            float L = Vector3.Distance(p, q);
            siat.uv[k] = new Vector2(0, ya / oko); siat.uv[k + 1] = new Vector2(L / oko, ya / oko); siat.uv[k + 2] = new Vector2(L / oko, yb / oko); siat.uv[k + 3] = new Vector2(0, yb / oko);
        }
        for (int i = 0; i < 8; i++)
        {
            var a = Kw(i, rc); var b = Kw(i + 1, rc); var dd = (b - a).normalized; float L = Vector3.Distance(a, b);
            var nrm = ((a + b) * .5f - c).normalized;
            (i == czerw ? gbC : i == nieb ? gbN : gb).Rura(a + Vector3.up * yT, a + Vector3.up * (yT + hf + .06f), .13f, 14);
            gb.Rura(a + dd * .12f + Vector3.up * (yT + hf), b - dd * .12f + Vector3.up * (yT + hf), .09f, 12);
            cz.Rura(a + dd * .12f + Vector3.up * (yT + .12f), b - dd * .12f + Vector3.up * (yT + .12f), .045f, 8);
            bool drzwi = i == tunel;
            if (!drzwi)
            {
                Panel(a + dd * .13f, b - dd * .13f, yT + .17f, yT + hf - .09f);
                KolA("siatka klatki", (a + b) * .5f + Vector3.up * (yT + hf * .5f), nrm, new Vector3(L, hf, .1f));
            }
            else
            {
                float dw = 1.0f * K; var m0 = a + dd * (L * .5f - dw * .5f); var m1 = a + dd * (L * .5f + dw * .5f);
                Panel(a + dd * .13f, m0, yT + .17f, yT + hf - .09f); Panel(m1, b - dd * .13f, yT + .17f, yT + hf - .09f);
                var open = m0 + (Quaternion.AngleAxis(-70f, Vector3.up) * dd) * (dw - .04f);
                Panel(m0 + (open - m0).normalized * .03f, open, yT + .1f, yT + hf - .1f);
                foreach (var (p, q) in new[] { (m0, open) }) { cz.Rura(p + Vector3.up * (yT + .08f), q + Vector3.up * (yT + .08f), .022f, 6); cz.Rura(p + Vector3.up * (yT + hf - .08f), q + Vector3.up * (yT + hf - .08f), .022f, 6); cz.Rura(q + Vector3.up * (yT + .08f), q + Vector3.up * (yT + hf - .08f), .022f, 6); }
                cz.Rura(m0 + Vector3.up * yT, m0 + Vector3.up * (yT + hf), .035f, 8); cz.Rura(m1 + Vector3.up * yT, m1 + Vector3.up * (yT + hf), .035f, 8);
                foreach (var (p, q) in new[] { (a, m0), (m1, b) }) KolA("siatka klatki", (p + q) * .5f + Vector3.up * (yT + hf * .5f), nrm, new Vector3(Vector3.Distance(p, q), hf, .1f));
                // schodki do drzwiczek: 4 stopnie z noskiem zaokrąglonym i poręcze
                var st = BraxUliceKit.S(apCzarny); var por = D(apChrom); var mid = (m0 + m1) * .5f;
                for (int s = 0; s < 4; s++)
                {
                    float hs = hp * (s + 1) / 4f, out0 = fa + (3 - s) * .35f;
                    var pr = new[] { new Vector2(0, 0), new Vector2(.35f, 0), new Vector2(.35f, hs - .03f), new Vector2(.34f, hs - .008f), new Vector2(.32f, hs), new Vector2(0, hs) };
                    Wyciag(st, pr, mid + nrm * out0 - dd * ((dw + .4f) * .5f) + Vector3.up * F, dd, Vector3.up, nrm, dw + .4f);
                    KolA("schodek klatki", mid + nrm * (out0 + .175f) + Vector3.up * (F + hs * .5f), nrm, new Vector3(dw + .4f, hs, .35f));
                }
                foreach (float sg in new[] { -1f, 1f })
                {
                    var b0 = mid + dd * (sg * (dw * .5f + .25f)) + nrm * (fa + 1.4f) + Vector3.up * F; var b1 = mid + dd * (sg * (dw * .5f + .25f)) + nrm * (fa + .05f) + Vector3.up * yT;
                    por.Rura(b0 + Vector3.up * .9f * K, b1 + Vector3.up * .9f * K, .02f, 8); por.Rura(b0, b0 + Vector3.up * .9f * K, .02f, 6); por.Rura(b1, b1 + Vector3.up * .9f * K, .02f, 6);
                }
                Miejsca["arena_klatka"] = mid + nrm * .3f + Vector3.up * yT; apMiejsc++;
                Miejsca["arena_schody_klatka"] = mid + nrm * (fa + 1.6f) + Vector3.up * F;
                Miejsca["arena_klatka_wnetrze"] = mid - nrm * .8f + Vector3.up * yT;
                BraxMiastoA.Akcja(root, "arena_klatka", "WEJDŹ DO KLATKI", "Sędzia: Do narożnika — walka o pas mistrza ARENY BRAXHORN.", mid + nrm * (fa + 2.0f) + Vector3.up * F, 2.0f);
                Czlowiek("Klatka", "sędzia", "stoi", mid - nrm * 1.3f + dd * 1.5f + Vector3.up * yT, -nrm, KlStoi);
            }
            KolA("słupek klatki", a + Vector3.up * (yT + hf * .5f), nrm, new Vector3(.26f, hf, .26f));
        }
        BraxMiastoA.Obiekt(root, "Klatka: siatka (ogniwa, maska alfa)", siat, sMat, false);
        var pm = new UlSiatka(); for (int i = 0; i < 8; i++) { var a = Kw(i, rc + fa); var b = Kw(i + 1, rc + fa); pm.Quad(a + Vector3.up * F, b + Vector3.up * F, b + Vector3.up * yT, a + Vector3.up * yT, Vector3.up); }
        var pmesh = pm.Zbuduj("A: arena premium — podest klatki (kolizja)"); BraxZapisAssetu.Utworz(pmesh, AssetDatabase.GenerateUniqueAssetPath(BraxMiastoA.Out + "/Wyspa/arena_podest_kolizja.asset"));
        var pc0 = new GameObject("kolizja: podest klatki"); pc0.transform.SetParent(kol, false); var mc = pc0.AddComponent<MeshCollider>(); mc.sharedMesh = pmesh; mc.convex = true; apKol++;
        // narożniki: stołek trenera (toczony) i wiaderko
        foreach (var (kat, czer) in new[] { (czerw, true), (nieb, false) })
        {
            // Narożnik bliżej podestu: pozostawia drożny pas widowni o promieniu 8.2 m.
            var dk = (Kw(kat, 1f) - c).normalized; var bk = Vector3.Cross(Vector3.up, dk); var pS = new Vector3(c.x, F, c.z) + dk * (rc + fa + .35f);
            var mS = D(BraxMiastoA.Mat(czer ? "Arena: osłona narożnika czerwonego" : "Arena: osłona narożnika niebieskiego", czer ? new Color(.72f, .07f, .07f) : new Color(.08f, .2f, .7f), .7f));
            float hS = .44f * K;
            Toczenie(mS, new[] { new Vector2(0, hS), new Vector2(.2f, hS), new Vector2(.215f, hS + .03f), new Vector2(.2f, hS + .065f), new Vector2(0, hS + .07f) }, pS, 18);
            for (int l = 0; l < 3; l++) { var o = Quaternion.AngleAxis(l * 120f, Vector3.up) * dk; D(apChrom).Rura(pS + o * .2f, pS + o * .06f + Vector3.up * hS, .016f, 6); }
            Toczenie(D(apCzarny), new[] { new Vector2(0, 0), new Vector2(.13f, 0), new Vector2(.155f, .3f), new Vector2(.14f, .3f), new Vector2(.12f, .02f), new Vector2(0, .02f) }, pS + bk * .55f, 16);
            BraxMiastoA.Siedzisko(root, "STOŁEK TRENERA", pS + Vector3.up * (hS + .07f), -dk);
            KolA("stołek trenera", pS + Vector3.up * hS * .5f, dk, new Vector3(.4f, hS, .4f));
            Miejsca[czer ? "arena_naroznik_czerwony" : "arena_naroznik_niebieski"] = pS; apMiejsc++;
            Czlowiek(czer ? "Narożnik czerwony" : "Narożnik niebieski", "trener narożnika", "stoi", pS + dk * .1f - bk * .6f, -dk, KlStoi);
        }
        apElem += 10;
    }

    // =====================================================================================================================
    // RAMPA (kratownica skrzynkowa ośmiokątna z reflektorami na jarzmach) i TELEBIM 4-stronny nad klatką; podwieszenie do stropu
    static void ApRampa()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — rampa i telebim");
        var c = apC; float yR = apY0 + 10.6f, rT = 8.4f, a = .4f, yC = apY0 + ApSufit; var st = BraxUliceKit.S(apStal);
        var obud = D(apCzarny); var socz = D(BraxMiastoA.Swieci("Arena premium: soczewki reflektorów", new Color(1f, .97f, .9f), new Color(3f, 2.9f, 2.6f)));
        Vector3 Kw(int i, float r) { float t = (i + .5f) * Mathf.PI * 2f / 8f; return new Vector3(c.x + Mathf.Cos(t) * r, 0, c.z + Mathf.Sin(t) * r); }
        var cel = c + Vector3.up * (apF + .9f * K); int nRefl = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector3[] pas = { Kw(i, rT - a * .5f) + Vector3.up * yR, Kw(i, rT + a * .5f) + Vector3.up * yR, Kw(i, rT - a * .5f) + Vector3.up * (yR + a), Kw(i, rT + a * .5f) + Vector3.up * (yR + a) };
            Vector3[] pas2 = { Kw(i + 1, rT - a * .5f) + Vector3.up * yR, Kw(i + 1, rT + a * .5f) + Vector3.up * yR, Kw(i + 1, rT - a * .5f) + Vector3.up * (yR + a), Kw(i + 1, rT + a * .5f) + Vector3.up * (yR + a) };
            for (int k = 0; k < 4; k++) st.Rura(pas[k], pas2[k], .025f, 6);
            const int np = 12;
            foreach (var (p0, p1) in new[] { (0, 1), (2, 3), (0, 2), (1, 3) })
                for (int s = 0; s < np; s++)
                {
                    float t0 = s / (float)np, t1 = (s + 1) / (float)np;
                    var A = Vector3.Lerp(pas[p0], pas2[p0], t0); var B = Vector3.Lerp(pas[p1], pas2[p1], (t0 + t1) * .5f);
                    st.Rura(A, B, .011f, 4, false); st.Rura(B, Vector3.Lerp(pas[p0], pas2[p0], t1), .011f, 4, false);
                }
            st.Rura(Kw(i, rT) + Vector3.up * (yR + a), Kw(i, rT) + Vector3.up * yC, .008f, 4);
            for (int q = 0; q < 2; q++)
            {
                var m = Vector3.Lerp(pas[0], pas2[0], (q + 1) / 3f) + Vector3.down * .02f; var dir = (cel - m).normalized;
                var yoke = m + Vector3.down * .1f; var bok = Vector3.Cross(dir, Vector3.up).normalized; var hb = yoke + Vector3.down * .2f;
                obud.Rura(m, yoke, .03f, 6);
                foreach (float sg in new[] { -1f, 1f }) { obud.Rura(yoke + bok * (sg * .15f), yoke - bok * 0f, .015f, 6); obud.Rura(yoke + bok * (sg * .15f), hb + bok * (sg * .15f), .015f, 6); }
                obud.Rura(hb - dir * .18f, hb + dir * .16f, .11f, 12); socz.Rura(hb + dir * .16f, hb + dir * .166f, .09f, 12);
                nRefl++;
            }
        }
        // telebim: ekrany (obraz JEST ścianą kostki), krawędzie wałkami, góra i dół czarne z pasami LED, podwieszenie
        var tc = c + Vector3.up * (apY0 + 8.9f); string zap = Zapowiedz(); float hw = 2.6f, hh = 1.6f;
        var cz = BraxUliceKit.S(apCzarny);
        cz.Box(new Vector3(tc.x - hw, tc.y - hh, tc.z - hw), new Vector3(tc.x + hw, tc.y + hh, tc.z + hw), 1 | 2 | 16 | 32);
        foreach (var ox in new[] { -1f, 1f }) foreach (var oz in new[] { -1f, 1f }) cz.Rura(new Vector3(tc.x + ox * hw, tc.y - hh - .04f, tc.z + oz * hw), new Vector3(tc.x + ox * hw, tc.y + hh + .04f, tc.z + oz * hw), .06f, 8);
        foreach (var (n, r) in new[] { (Vector3.forward, Vector3.left), (Vector3.back, Vector3.right), (Vector3.left, Vector3.back), (Vector3.right, Vector3.forward) })
        {
            BraxMiastoA.Obraz(root, "telebim nad klatką " + n, zap, tc + n * hw - r * (hw - .06f) - Vector3.up * hh, r, 2f * hw - .12f, 2f * hh, n, .9f);
            D(apLed).OBox(tc + n * (hw + .02f) + Vector3.up * (hh + .1f), r, Vector3.up, n, 2f * hw, .12f, .04f, true);
            D(apLed).OBox(tc + n * (hw + .02f) - Vector3.up * (hh + .1f), r, Vector3.up, n, 2f * hw, .12f, .04f, true);
            cz.OBox(tc + n * (hw - .1f) + Vector3.up * (hh + .1f), r, Vector3.up, n, 2f * hw - .2f, .2f, .2f, false, false);
            cz.OBox(tc + n * (hw - .1f) - Vector3.up * (hh + .1f), r, Vector3.up, n, 2f * hw - .2f, .2f, .2f, false, false);
        }
        foreach (var ox in new[] { -1f, 1f }) foreach (var oz in new[] { -1f, 1f }) st.Rura(new Vector3(tc.x + ox * (hw - .3f), tc.y + hh + .2f, tc.z + oz * (hw - .3f)), new Vector3(tc.x + ox * (hw - .3f), yC, tc.z + oz * (hw - .3f)), .01f, 4);
        BraxMiastoA.Log("WYSPA arena premium: rampa ośmiokątna (kratownica skrzynkowa " + a + " m), reflektorów " + nRefl + ", telebim 4 ekrany");
        apElem += 2 + nRefl;
    }

    // =====================================================================================================================
    // HOL: kasy (lada kształtowana, szyba, monitor, krzesło), bramki biletowe, przegrody szklane do trybun, gaśnice, gniazdka
    static void ApHol()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — hol");
        float F = apF, vB = 13.8f, uS = vB * Mathf.Tan(Mathf.PI / 8f) - .12f;
        // bramki: model metra (paczka) albo z kodu
        float zA, zB; bool model = false;
        // R1: brak modelu bramek = ostrzeżenie; hol buduje się dalej — w miejscu 3 bramek zostaje WOLNE przejście tej samej szerokości
        // (żadnego zamiennika z brył — właściciel: „brakuje modelu → lista, nie kostki”), przegrody szklane od ścian do tego przejścia.
        try { model = BraxMiastoAssety.BramkiMetra(root, apC.x - vB, F, apC.z, 3, out zA, out zB); } catch (System.Exception e) { Ostrzez("BRAXHORN_WYSPA_DO_POPRAWKI bramki biletowe areny: " + e); model = false; zA = zB = apC.z; }
        if (!model)
        {
            Ostrzez("BRAXHORN_WYSPA_DO_POPRAWKI nie załadowano istniejących modeli bramek biletowych (metro_bramka) — hol z wolnym przejściem bez bramek, brak zamiennika z brył");
            float przejscie = 3 * .62f * K + 4 * .24f; zA = apC.z - przejscie * .5f; zB = apC.z + przejscie * .5f;
        }
        BraxWyspaOdbior.SprawdzBramki(root, model ? 3 : 0);
        // przegrody szklane od bramek do trybun (słupki, szkło, poręcz)
        foreach (var (z0, z1) in new[] { (apC.z - uS, zA - .02f), (zB + .02f, apC.z + uS) })
        {
            if (z1 - z0 < .2f) continue;
            var a = new Vector3(apC.x - vB - .3f, F, z0); var b = new Vector3(apC.x - vB - .3f, F, z1); float hb = 1.1f * K;
            D(BraxUliceKit.SzkloPrzezroczyste).OBox((a + b) * .5f + Vector3.up * (hb * .5f), Vector3.forward, Vector3.up, Vector3.right, z1 - z0 - .1f, hb - .1f, .016f);
            D(apAlu).Rura(a + Vector3.up * hb, b + Vector3.up * hb, .03f, 10);
            for (int s = 0; s <= 3; s++) { var p = Vector3.Lerp(a, b, s / 3f); D(apAlu).Rura(p, p + Vector3.up * hb, .028f, 8); }
            KolAA("przegroda szklana holu", a + new Vector3(-.05f, 0, 0), b + new Vector3(.05f, hb, 0));
        }
        // KASY: 2 stanowiska przodem do przejścia (u = 0), lada z profilem (cokół cofnięty, front wybrzuszony, blat z noskiem)
        var lam = D(BraxMiastoA.Mat("Arena premium: front lady kas (corian grafit)", new Color(.13f, .135f, .14f), .35f, .1f));
        var blat = D(BraxMiastoA.Mat("Arena premium: blat kas (kamień jasny)", new Color(.86f, .85f, .82f), .3f));
        foreach (float su in new[] { -1f, 1f })
        {
            float uF = su * 3.3f; var ws = new Vector3(0, 0, -su);   // do gościa
            var prof = new[] { new Vector2(-.7f, 0), new Vector2(-.08f, 0), new Vector2(-.08f, .1f), new Vector2(-.03f, .14f), new Vector2(0f, .55f), new Vector2(-.02f, .95f * K), new Vector2(-.7f, .95f * K) };
            var start = new Vector3(apC.x - 16.9f, F, apC.z + uF);
            Wyciag(lam, prof, start, Vector3.right, Vector3.up, ws, 2.0f);
            Wyciag(blat, PZ(.42f, .04f, .015f, new Vector2(-.12f, .95f * K + .02f)), start - Vector3.right * .03f, Vector3.right, Vector3.up, ws, 2.06f);
            Wyciag(blat, PZ(.6f, .035f, .01f, new Vector2(-.5f, .76f * K)), start, Vector3.right, Vector3.up, ws, 2.0f);
            D(BraxUliceKit.SzkloPrzezroczyste).OBox(start + Vector3.right * 1.0f + ws * (-.14f) + Vector3.up * (.95f * K + .45f), Vector3.right, Vector3.up, ws, 1.9f, .78f, .012f);
            foreach (float x in new[] { .02f, 1.98f }) D(apChrom).Rura(start + Vector3.right * x + ws * -.14f + Vector3.up * (.95f * K + .04f), start + Vector3.right * x + ws * -.14f + Vector3.up * (.95f * K + .86f), .012f, 6);
            KolAA("lada kas", start, start + new Vector3(2.0f, .95f * K, su * .7f));
            for (int k = 0; k < 2; k++)
            {
                var sp = start + Vector3.right * (.5f + k * 1.0f) - ws * .45f;
                var mon = sp + Vector3.up * (.76f * K + .02f);
                D(apCzarny).Walec(mon, .09f, .012f, 10); D(apCzarny).Rura(mon, mon + Vector3.up * .22f, .015f, 6);
                Wyciag(D(apCzarny), new[] { new Vector2(-.015f, 0), new Vector2(.015f, 0), new Vector2(.01f, .3f), new Vector2(-.01f, .3f) }, mon + Vector3.up * .2f - Vector3.right * .26f, Vector3.right, Vector3.up, ws, .52f);
                var kr = sp - ws * .55f;   // krzesło obrotowe kasjera: podstawa 5-ramienna, kolumna, siedzisko i oparcie toczone/wyciągane
                for (int l = 0; l < 5; l++) { var d5 = Quaternion.AngleAxis(l * 72f, Vector3.up) * Vector3.forward; D(apCzarny).Rura(kr + Vector3.up * .06f, kr + d5 * .3f + Vector3.up * .04f, .018f, 6); }
                D(apChrom).Rura(kr + Vector3.up * .06f, kr + Vector3.up * .5f * K, .025f, 8);
                Toczenie(D(apCzarny), new[] { new Vector2(0, .5f * K), new Vector2(.22f, .5f * K), new Vector2(.24f, .5f * K + .04f), new Vector2(.22f, .5f * K + .08f), new Vector2(0, .5f * K + .08f) }, kr, 14);
                Wyciag(D(apCzarny), Obrot(PZ(.05f, .42f, .02f, new Vector2(-.25f, .5f * K + .35f)), 8f, new Vector2(-.25f, .5f * K + .1f)), kr - Vector3.Cross(Vector3.up, ws) * .2f, Vector3.Cross(Vector3.up, ws), Vector3.up, ws, .4f);
                Czlowiek("Kasa ARENY", "kasjer", "siedzi", kr + Vector3.up * (.5f * K + .08f), ws, KlSiedzi);
            }
            BraxMiastoA.Akcja(root, su < 0 ? "arena_kasa" : "arena_kasa_2", "KUP BILET", "Kasa ARENY BRAXHORN: bilety na galę mistrzowską — sektor A–F.", start + Vector3.right * 1.0f + ws * .9f, 1.6f);
            Czlowiek("Kasa ARENY", "kibic w kolejce", "stoi", start + Vector3.right * 1.2f + ws * .75f, -ws, KlStoi);
            // tablica KASY podwieszona
            var tp = start + Vector3.right * 1.0f + Vector3.up * 3.2f + ws * -.3f;
            D(apAlu).OBox(tp, Vector3.forward, Vector3.up, Vector3.left, 1.6f, .45f, .05f);
            BraxUliceKit.Napis3D("KASY", tp + Vector3.left * .025f + Vector3.down * .12f, Vector3.left, .24f, .02f, apLit, apBoki);
            foreach (float zz in new[] { -.6f, .6f }) D(apChrom).Rura(tp + Vector3.forward * zz + Vector3.up * .225f, new Vector3(tp.x, apY0 + ApSufit, tp.z + zz), .006f, 4);
        }
        Miejsca["arena_hol"] = ApHolP(18.5f, 0f, 0f); Miejsca["arena_bramki"] = ApHolP(vB + 1.5f, 0f, 0f); apMiejsc += 2;
        BraxMiastoA.Log("WYSPA arena premium: hol — bramki " + (model ? "z modelu metro_bramka" : "z kodu") + ", 2 kasy, przegrody szklane");
        apElem += 6;
    }

    // TOALETY damska (+z) i męska (−z) w narożnikach holu — OD NOWA (12.11, właściciel 13:35: „kible w arenie… tragedia”).
    // Dawniej 3 × 3 m: brązowe płytki w kratkę, ciemne przegrody, miska toczona i „lustro” z płaskiej płyty. Teraz jak w prawdziwej
    // hali: pomieszczenie 4.2 × 5.0 m (od ściany areny do 25 cm przed kasami, do skosu ściany), płytki wielkoformatowe jasny
    // marmur (Poly Haven floor_tiles_02) do sufitu, kabiny z płyt HPL w dębie (oak_veneer_01) na nóżkach chrom, z drzwiami
    // uchylonymi do środka, zamkiem i wieszakiem; w każdej kabinie miska WC wisząca z przyciskiem spłuczki i uchwyt papieru;
    // w męskiej 2 pisuary z przegrodą z HPL; umywalki nablatowe na blacie dębowym z baterią (woda leci — BraxKran) i lustrami
    // z prawdziwym odbiciem (BraxCeramika — wspólne R1), suszarka do rąk, kosz, dozownik mydła; sufit z panelami LED.
    static void ApToalety()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — toalety");
        float F = apF, t = .12f, h = 3.0f;
        var hplDab = BraxMiastoA.Tex("Arena WC: płyty HPL kabin (dąb)", 1.2f, new Color(1f, .97f, .92f), new Color(.62f, .48f, .32f), .5f, "oak_veneer_01", "wood_floor");
        foreach (float su in new[] { 1f, -1f })
        {
            bool dam = su > 0; string nz = dam ? "WC DAMSKA" : "WC MĘSKA";
            float xi0 = apC.x - 21.38f, xi1 = apC.x - 18.75f;   // do x −18.75: dalej narożnik trybuny (ściana boczna sektora wchodzi w pomieszczenie)
            float zN = apC.z + su * 3.72f, zF = apC.z + su * 8.75f, zi0 = Mathf.Min(zN, zF), zi1 = Mathf.Max(zN, zF);
            float dA = xi1 - 1.45f, dB = xi1 - .3f;   // drzwi w ścianie od wejścia (przy ścianie wschodniej)
            var wewn = apPlytki; var zew = apAkust;
            ApSciana(true, zN - su * t * .5f, xi0 - t, xi1 + t, t, F, h + F, new[] { (dA, dB, 2.3f) }, su > 0 ? zew : wewn, su > 0 ? wewn : zew);
            ApSciana(true, zF + su * t * .5f, xi0 - t, xi1 + t, t, F, h + F, null, su > 0 ? wewn : zew, su > 0 ? zew : wewn);
            ApSciana(false, xi0 - t * .5f, zi0, zi1, t, F, h + F, null, zew, wewn);
            ApSciana(false, xi1 + t * .5f, zi0, zi1, t, F, h + F, null, wewn, zew);
            ApSkrzydlo(true, zN, dA, dB - dA, 2.3f, su, 1f, hplDab);
            var led = new List<Rect>();
            for (int i = 0; i < 2; i++) for (int j = 0; j < 3; j++) { float cx = xi0 + (i + .5f) * (xi1 - xi0) / 2f, cz = zi0 + (j + .5f) * (zi1 - zi0) / 3f; led.Add(Rect.MinMaxRect(cx - .3f, cz - .3f, cx + .3f, cz + .3f)); }
            ApSufitPom(xi0, xi1, zi0, zi1, F + h, F + h + .15f, led, xi0 - t, xi1 + t, zi0 - t, zi1 + t);
            BraxUliceKit.Napis3D(nz, new Vector3((dA + dB) * .5f, F + 2.55f, zN - su * (t + .005f)), new Vector3(0, 0, -su), .14f, .015f, apLit, apBoki);
            var ex = Vector3.right; var en = new Vector3(0, 0, -su);    // wzdłuż ściany dalekiej / od ściany dalekiej do środka
            // KABINY przy ścianie dalekiej, od ściany zachodniej: HPL dąb 3 cm, 15 cm nad posadzką do 2.15 m, nóżki chrom, front z drzwiami
            int nk = dam ? 3 : 2; float kw = dam ? (xi1 - xi0) / 3f : .95f, kd = 1.5f, zK = zF - su * kd;   // zK: lico frontów kabin
            var hpl = D(hplDab);
            for (int k = 0; k <= nk; k++)
            {
                float xp = xi0 + k * kw;
                if (k > 0 && xp < xi1 - .05f) { hpl.OBox(new Vector3(xp, F + 1.15f, zF - su * kd * .5f), Vector3.forward, Vector3.up, Vector3.right, kd - .01f, 2.0f, .03f); KolAA("przegroda kabiny", new Vector3(xp - .02f, F, Mathf.Min(zF, zK)), new Vector3(xp + .02f, F + 2.15f, Mathf.Max(zF, zK))); }
                if (k > 0) D(apChrom).Rura(new Vector3(xp, F, zK + su * .04f), new Vector3(xp, F + .15f, zK + su * .04f), .016f, 8);
            }
            for (int k = 0; k < nk; k++)
            {
                float x0 = xi0 + k * kw, x1 = x0 + kw, xc = (x0 + x1) * .5f, dw = .64f;
                // front: słupki boczne obok drzwi, nadświetle otwarte (jak w prawdziwych kabinach — 15 cm pod drzwiami)
                float sl = (kw - dw) * .5f;
                foreach (float sx in new[] { x0 + sl * .5f, x1 - sl * .5f }) hpl.OBox(new Vector3(sx, F + 1.15f, zK), Vector3.right, Vector3.up, new Vector3(0, 0, -su), sl - .012f, 2.0f, .03f);
                // drzwi kabiny ZAMKNIĘTE w froncie, otwierają się przy podejściu (DrzwiObrotowe), 15 cm prześwitu pod skrzydłem
                DrzwiObrotowe(nz + " kabina " + (k + 1), new Vector3(x0 + sl + .005f, F, zK), Vector3.right, new Vector3(0, 0, -su), dw - .01f, 2.0f, .15f, hplDab);
                // miska wisząca z przyciskiem (BraxCeramika), uchwyt papieru na przegrodzie, szczotka
                BraxCeramika.MiskaWiszaca(new Vector3(xc, F, zF), ex, en);
                var up0 = new Vector3(x0 + .02f, F + .75f, zF - su * .55f);
                D(apChrom).Rura(up0, up0 + Vector3.right * .09f, .008f, 6); D(apBialy).Rura(up0 + Vector3.right * .015f, up0 + Vector3.right * .085f, .055f, 14);
                KolAA("miska WC", new Vector3(xc - .22f, F, Mathf.Min(zF, zF - su * .6f)), new Vector3(xc + .22f, F + .45f, Mathf.Max(zF, zF - su * .6f)));
                apElem += 3;
            }
            if (!dam)   // 2 pisuary (BraxCeramika) na ścianie wschodniej (lico xi1, przodem do zachodu) z przegrodą HPL między nimi
            {
                foreach (float dz in new[] { 1.75f, 2.5f }) { float zc = zN + su * dz; BraxCeramika.Pisuar(new Vector3(xi1, F, zc), Vector3.forward, Vector3.left); KolAA("pisuar", new Vector3(xi1 - .4f, F + .4f, zc - .2f), new Vector3(xi1, F + 1.1f, zc + .2f)); }
                float zp = zN + su * 2.125f;
                hpl.OBox(new Vector3(xi1 - .3f, F + 1.05f, zp), Vector3.right, Vector3.up, Vector3.forward, .58f, 1.0f, .025f);
            }
            // UMYWALKI przy ścianie zachodniej (lico xi0): 2 zestawy (blat dębowy, umywalka nablatowa, bateria z wodą, lustro z odbiciem)
            float zU0 = zN + su * .2f, zU1 = zK - su * .9f; float lU = Mathf.Abs(zU1 - zU0); int nu = lU > 2.1f ? 2 : 1; float szU = Mathf.Min(1.0f, lU / nu - .05f);
            for (int k = 0; k < nu; k++)
            {
                float zc = zU0 + su * (lU / nu) * (k + .5f);
                BraxCeramika.ZestawUmywalkowy(root, "Arena " + nz + " umywalka " + (k + 1), new Vector3(xi0, F, zc), Vector3.forward * su, Vector3.right, szU);
                KolAA("blat umywalki", new Vector3(xi0, F, zc - szU * .5f), new Vector3(xi0 + .5f * K, F + .85f * K, zc + szU * .5f));
            }
            // suszarka do rąk (obudowa zaokrąglona, stal szczotkowana) i dozownik mydła, kosz na ręczniki — przy umywalkach
            var sz = new Vector3(xi0, F + 1.1f * K, zU1 + su * .45f);
            D(apChrom).Poducha(sz + new Vector3(.005f, -.13f, -.14f), sz + new Vector3(.2f, .13f, .14f), .04f, 0f, 4);
            D(apCzarny).Poducha(sz + new Vector3(.04f, -.18f, -.06f), sz + new Vector3(.16f, -.13f, .06f), .015f, 0f, 2);
            Toczenie(D(apChrom), new[] { new Vector2(0, 0), new Vector2(.16f, 0), new Vector2(.165f, .02f), new Vector2(.17f, .62f), new Vector2(0, .62f) }, new Vector3(xi0 + .25f, F, zU1 + su * .1f), 18);
            KolAA("kosz", new Vector3(xi0 + .08f, F, zU1 + su * .1f - .17f), new Vector3(xi0 + .42f, F + .62f, zU1 + su * .1f + .17f));
            BraxRegion.Warm(root, "Arena WC: światło (" + nz + ")", new Vector3((xi0 + xi1) * .5f, F + h - .4f, (zi0 + zi1) * .5f), .7f, 6f);
            Miejsca[dam ? "arena_wc_damska" : "arena_wc_meska"] = new Vector3(xi1 - .6f, F, zN + su * 1.2f); apMiejsc++;
            string wcId = dam ? "arena_wc_damska" : "arena_wc_meska";
            Miejsca[wcId + "_prog"] = new Vector3((dA + dB) * .5f, F, zN - su * .6f);
            Miejsca[wcId + "_wnetrze"] = new Vector3((dA + dB) * .5f, F, zN + su * 1f);
            ApGasnica(new Vector3(xi1 + t + .002f, F + 1.2f, zN + su * .9f), Vector3.right);
            ApGniazdko(new Vector3(xi1 + t + .001f, F + .3f * K, zN + su * 2.2f), Vector3.right);
            apElem += 6;
        }
        BraxMiastoA.Log("WYSPA arena premium: toalety od nowa — damska 3 kabiny, męska 2 kabiny + 2 pisuary, umywalki z wodą, lustra z odbiciem, płytki jasny marmur, HPL dąb");
    }

    // TUNEL ZAWODNIKÓW i 2 SZATNIE (blok przy ścianie wschodniej): sufit z wnękami LED, szafki z drzwiczkami, ławki, stół do masażu
    static void ApSzatnie()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — tunel i szatnie");
        float F = apF, t = .15f, h = 3.2f, x0 = apC.x + 15.97f, xW = apC.x + apAp - ApWew, x1 = xW - .1f, zt = 1.3f, zs = 6.4f, cz = apC.z;
        // 12.11 (właściciel 13:35: „szatnie dla zawodników… od tyłu wejście, tak jak powinno być… jak w normalnym życiu”):
        // strefa mokra za każdą szatnią (2 natryski za szkłem w czarnych ramach + kabina WC) między trybuną a ścianą areny,
        // drzwi z szatni; wejście zawodników od tyłu areny (ApWejscieZawodnikow: drzwi automatyczne, podjazd, zadaszenie)
        float xM = apC.x + 18.75f, zs2 = 8.7f, xD0 = apC.x + 19.2f;
        var graf = apAkust;
        // 12.11 („premium, zero klocków”): ściany szatni od środka w panelach dębowych (było: biała farba)
        var szat = BraxMiastoA.Tex("Arena premium: ściany szatni (panele dębowe)", 1.4f, new Color(1f, .97f, .92f), new Color(.62f, .48f, .32f), .5f, "oak_veneer_01", "wood_floor");
        // front (z otworem tunelu), boki zewnętrzne, ściany tunelu z drzwiami do szatni, okładzina tylna (z drzwiami służbowymi w tunelu)
        ApSciana(false, x0 + t * .5f, cz - zs - t, cz + zs + t, t, F, F + h, new[] { (cz - zt, cz + zt, 2.85f) }, graf, szat);
        foreach (float sg in new[] { -1f, 1f })
        {
            // ściana zewnętrzna szatni: do strefy mokrej (natryski + WC) — od xM płytki od strony natrysków, drzwi 1.0 m
            ApSciana(true, cz + sg * (zs + t * .5f), x0 + t, xM - t, t, F, F + h, null, sg > 0 ? szat : graf, sg > 0 ? graf : szat);
            ApSciana(true, cz + sg * (zs + t * .5f), xM - t, x1, t, F, F + h, new[] { (xD0, xD0 + 1.0f, 2.3f) }, sg > 0 ? szat : apPlytki, sg > 0 ? apPlytki : szat);
            ApSkrzydlo(true, cz + sg * (zs + t * .5f), xD0, 1.0f, 2.3f, -sg, 1f, BraxMiastoA.Mat("Arena premium: drzwi szatni (laminat grafit)", new Color(.085f, .085f, .095f), .45f));   // otwarte do szatni (natryski wolne)
            ApStrefaMokra(sg, F, h, t, xM, x1, cz + sg * (zs + t), cz + sg * zs2, x0);
            ApSciana(true, cz + sg * (zt + t * .5f), x0 + t, x1, t, F, F + h, new[] { (apC.x + 17.0f, apC.x + 18.15f, 2.75f) }, sg > 0 ? graf : szat, sg > 0 ? szat : graf);
            ApSkrzydlo(true, cz + sg * (zt + t * .5f), apC.x + 17.0f, 1.15f, 2.75f, sg, 1f, BraxMiastoA.Mat("Arena premium: drzwi szatni (laminat grafit)", new Color(.085f, .085f, .095f), .45f));
        }
        ApSciana(false, x1 + .0475f, cz - zs, cz + zs, .095f, F, F + h, new[] { (cz - .82f, cz + .82f, 2.81f) }, szat, graf, true);
        ApSufitPom(x0 + t, x1, cz - zs, cz + zs, F + h, F + h + .15f, new List<Rect>
        {
            Rect.MinMaxRect(x0 + .8f, cz - .2f, x1 - .8f, cz + .2f),
            Rect.MinMaxRect(x0 + 1.4f, cz + 2.6f, x0 + 2.6f, cz + 3.2f), Rect.MinMaxRect(x1 - 2.4f, cz + 3.6f, x1 - 1.2f, cz + 4.2f),
            Rect.MinMaxRect(x0 + 1.4f, cz - 3.2f, x0 + 2.6f, cz - 2.6f), Rect.MinMaxRect(x1 - 2.4f, cz - 4.2f, x1 - 1.2f, cz - 3.6f),
        }, x0, xW - .01f, cz - zs - t, cz + zs + t);
        // posadzka sportowa w bloku (nad posadzką hali: 2 cm, z fazą)
        BraxUliceKit.S(apGuma).Quad(new Vector3(x0 + t, F + .02f, cz - zs), new Vector3(x1, F + .02f, cz - zs), new Vector3(x1, F + .02f, cz + zs), new Vector3(x0 + t, F + .02f, cz + zs), Vector3.up);
        // portal tunelu: litery BRAXHORN nad wylotem, pas LED w tunelu
        BraxUliceKit.Napis3D("BRAXHORN", new Vector3(x0 - .005f, F + 2.9f, cz), Vector3.left, .22f, .03f, apLit, apBoki);
        foreach (float sg in new[] { -1f, 1f }) D(apLed).OBox(new Vector3((x0 + x1) * .5f, F + .35f, cz + sg * (zt - .006f)), Vector3.right, Vector3.up, new Vector3(0, 0, -sg), x1 - x0 - .6f, .04f, .012f, true);
        ApZnakWyjscia(new Vector3(x1 - .005f, F + 3.05f, cz), Vector3.left);
        // wybieg do klatki między barierkami
        float xk = apC.x + 8.95f; // poprzeczne przejście przed barierkami tunelu
        foreach (float sg in new[] { -1f, 1f })
        {
            var a = new Vector3(xk, F, cz + sg * 1.45f); var b = new Vector3(x0 - .1f, F, cz + sg * 1.45f); float hb = 1.0f * K;
            D(apAlu).Rura(a + Vector3.up * hb, b + Vector3.up * hb, .03f, 8); D(apAlu).Rura(a + Vector3.up * hb * .5f, b + Vector3.up * hb * .5f, .018f, 6);
            int np = Mathf.CeilToInt((b.x - a.x) / 1.6f); for (int s = 0; s <= np; s++) { var p = Vector3.Lerp(a, b, s / (float)np); D(apAlu).Rura(p, p + Vector3.up * hb, .026f, 6); }
            KolAA("barierka wybiegu", a + new Vector3(0, 0, -.05f), b + new Vector3(0, hb, .05f));
        }
        // wyposażenie szatni
        var stol = D(BraxMiastoA.Mat("Arena premium: stół do masażu (skaj czarny)", new Color(.07f, .07f, .075f), .55f));
        var boksSkora = D(BraxMiastoA.Tex("Arena premium: siedziska boksów (skóra ciemny brąz)", .8f, new Color(.75f, .7f, .68f), new Color(.2f, .12f, .07f), .5f, "brown_leather", "fabric_leather_02"));
        var boksLed = D(BraxMiastoA.Swieci("Arena premium: LED boksów szatni", new Color(1f, .95f, .85f), new Color(1.6f, 1.45f, 1.2f)));
        var boksCyfry = BraxMiastoA.Mat("Arena premium: numery boksów (biel)", new Color(.93f, .93f, .91f), .4f);
        foreach (float sg in new[] { 1f, -1f })
        {
            bool brax = sg > 0; string kto = brax ? "SZATNIA BRAXA" : "SZATNIA GOŚCI";
            float zw = cz + sg * zs;   // lico ściany zewnętrznej od środka
            var ws = new Vector3(0, 0, -sg);
            var lakD = D(brax ? BraxMiastoA.Mat("Arena premium: drzwiczki szafek Braxa (czerwień)", new Color(.55f, .07f, .06f), .4f, .3f) : BraxMiastoA.Mat("Arena premium: drzwiczki szafek gości (granat)", new Color(.08f, .15f, .42f), .4f, .3f));
            // BOKSY ZAWODNIKÓW (12.11 — było: płaskie drzwiczki na klocku): przegrody z czarnego laminatu z zaokrągloną krawędzią,
            // plecy w kolorze drużyny, siedzisko z dębu z poduchą ze skóry, szuflada pod siedziskiem, drążek i haczyki, szafka górna
            // z drzwiczkami i numerem 3D, listwa LED pod szafką. Wymiary × K. Lica równoległe ≥ 2 cm od siebie albo rozłączne.
            float dp = .6f, hl = 1.85f * K, hs = .45f * K, yT = 1.5f * K, b0 = .025f, yF = F + .02f; int nrBoksu = 0; Vector3 siad = Vector3.zero;
            void Pd(UlSiatka q, float xa, float xb, float ya, float yb, float d0, float d1, float r, float puf = 0f)
            { var A = new Vector3(xa, yF + ya, zw - sg * d0); var B = new Vector3(xb, yF + yb, zw - sg * d1); q.Poducha(Vector3.Min(A, B), Vector3.Max(A, B), r, puf, 3); }
            foreach (var (lx0, lx1) in new[] { (x0 + t + .5f, xD0 - .15f), (xD0 + 1.15f, x1 - .3f) })   // dwa rzędy — przerwa na drzwi do natrysków
            {
                int nl = Mathf.Max(1, Mathf.RoundToInt((lx1 - lx0) / .8f)); float lw = (lx1 - lx0) / nl, gp = .036f;
                Pd(D(apCzarny), lx0, lx1, 0f, .08f, b0, dp - .06f, .004f);                               // cokół cofnięty 6 cm
                Pd(lakD, lx0, lx1, .09f, hl - .01f, 0f, b0, .003f);                                      // plecy w kolorze drużyny (nad listwą ściany)
                for (int k = 0; k <= nl; k++) Pd(D(apCzarny), lx0 + k * lw - gp * .5f, lx0 + k * lw + gp * .5f, 0f, hl, b0, dp, .008f);   // przegrody
                for (int k = 0; k < nl; k++)
                {
                    float xa = lx0 + k * lw + gp * .5f, xb = lx0 + (k + 1) * lw - gp * .5f, xc = (xa + xb) * .5f; nrBoksu++;
                    Pd(D(apDab), xa, xb, hs - .05f, hs, b0, dp - .012f, .006f);                           // siedzisko (dąb)
                    Pd(boksSkora, xa + .03f, xb - .03f, hs, hs + .05f, b0 + .04f, dp - .04f, .02f, .012f); // poducha ze skóry
                    Pd(lakD, xa + .02f, xb - .02f, .1f, hs - .07f, dp - .05f, dp - .03f, .006f);          // front szuflady
                    D(apChrom).Rura(new Vector3(xc - .09f, yF + hs * .5f, zw - sg * (dp - .005f)), new Vector3(xc + .09f, yF + hs * .5f, zw - sg * (dp - .005f)), .008f, 8);
                    foreach (float e in new[] { -.09f, .09f }) D(apChrom).Rura(new Vector3(xc + e, yF + hs * .5f, zw - sg * (dp - .03f)), new Vector3(xc + e, yF + hs * .5f, zw - sg * (dp - .005f)), .006f, 6);
                    Pd(D(apCzarny), xa, xb, yT, yT + .03f, b0, dp - .012f, .004f);                        // półka — spód szafki górnej
                    Pd(D(apCzarny), xa, xb, hl - .04f, hl - .01f, b0, dp - .012f, .004f);                 // wieniec górny
                    Pd(lakD, xa + .008f, xb - .008f, yT + .034f, hl - .044f, dp - .05f, dp - .02f, .006f); // drzwiczki szafki górnej (3 cm)
                    D(apChrom).Rura(new Vector3(xb - .07f, yF + yT + .09f, zw - sg * (dp - .012f)), new Vector3(xb - .07f, yF + yT + .21f, zw - sg * (dp - .012f)), .008f, 8);   // uchwyt styczny do drzwiczek
                    BraxUliceKit.Napis3D(nrBoksu.ToString(), new Vector3(xc, yF + hl - .16f, zw - sg * (dp - .02f)), ws, .07f, .026f, boksCyfry, apBoki);
                    D(apChrom).Rura(new Vector3(xa, yF + 1.42f * K, zw - sg * dp * .5f), new Vector3(xb, yF + 1.42f * K, zw - sg * dp * .5f), .012f, 10, false);   // drążek na wieszaki
                    foreach (float e in new[] { -.25f, .25f })                                            // haczyki na plecach
                    {
                        var hk = new Vector3(xc + e * lw, yF + 1.25f * K, zw - sg * b0);
                        D(apChrom).Rura(hk, hk + ws * .07f, .007f, 8); D(apChrom).Rura(hk + ws * .07f, hk + ws * .07f + Vector3.up * .035f, .007f, 8);
                    }
                    Pd(boksLed, xa + .05f, xb - .05f, yT - .055f, yT - .025f, b0, b0 + .025f, .004f);      // listwa LED pod szafką (2.5 cm przed plecami)
                    if (nrBoksu == 2) siad = new Vector3(xc, yF + hs + .05f, zw - sg * dp * .55f);
                }
                KolAA("szafki szatni", new Vector3(lx0, F, Mathf.Min(zw, zw - sg * dp)), new Vector3(lx1, F + hl + .02f, Mathf.Max(zw, zw - sg * dp)));
            }
            // siedzisko dla gracza: w boksie nr 2 (twarzą do szatni) — osobnej ławki na środku już nie ma (wolna podłoga do rozgrzewki)
            BraxMiastoA.Siedzisko(root, "ŁAWKA — " + kto, siad, ws);
            // stół do masażu: blat tapicerowany (profil zaokrąglony), nogi, poprzeczki
            float tz = cz + sg * 3.0f, tx0 = x0 + 2.2f, tx1 = tx0 + 1.9f, th = .75f * K;
            Wyciag(stol, PZ(.7f, .1f, .04f, new Vector2(0, th - .05f)), new Vector3(tx0, F, tz), Vector3.right, Vector3.up, Vector3.forward, tx1 - tx0);
            foreach (float xx in new[] { tx0 + .12f, tx1 - .12f }) foreach (float e in new[] { -.27f, .27f }) D(apChrom).Rura(new Vector3(xx, F, tz + e), new Vector3(xx, F + th - .1f, tz + e), .022f, 8);
            D(apChrom).Rura(new Vector3(tx0 + .12f, F + .25f, tz), new Vector3(tx1 - .12f, F + .25f, tz), .018f, 6);
            KolAA("stół do masażu", new Vector3(tx0, F, tz - .35f), new Vector3(tx1, F + th, tz + .35f));
            // lustro z ramą na froncie (od środka), gaśnica, gniazdka
            // lustro z prawdziwym odbiciem (BraxCeramika.Lustro — zasada „lustro to lustro”) w czarnej ramie 4.5 cm (szkło 3 cm od ściany, w ramie)
            BraxCeramika.Lustro(root, kto + " lustro", new Vector3(x0 + t + .03f, F + 1.5f, cz + sg * 4.4f), Vector3.right, 1.04f, 1.44f);
            foreach (float e in new[] { -1f, 1f }) { D(apCzarny).OBox(new Vector3(x0 + t + .0225f, F + 1.5f, cz + sg * 4.4f + e * .55f), Vector3.forward, Vector3.up, Vector3.right, .06f, 1.56f, .045f, true); D(apCzarny).OBox(new Vector3(x0 + t + .0225f, F + 1.5f + e * .75f, cz + sg * 4.4f), Vector3.forward, Vector3.up, Vector3.right, 1.04f, .06f, .045f, true); }
            // telewizor na ścianie frontowej (analiza walki) — czarne szkło w ramie, wspornik
            D(apCzarny).Poducha(new Vector3(x0 + t + .06f, F + 1.75f, cz + sg * 2.0f - .62f), new Vector3(x0 + t + .1f, F + 2.45f, cz + sg * 2.0f + .62f), .01f, 0f, 2);
            D(apCzarny).Rura(new Vector3(x0 + t, F + 2.1f, cz + sg * 2.0f), new Vector3(x0 + t + .07f, F + 2.1f, cz + sg * 2.0f), .03f, 8);
            ApGasnica(new Vector3(apC.x + 18.6f, F + 1.2f, cz + sg * (zt + t + .002f)), new Vector3(0, 0, sg));
            ApGniazdko(new Vector3(x0 + t + .001f, F + .3f * K, cz + sg * 2.0f), Vector3.right);
            ApGniazdko(new Vector3(x1 - .001f, F + .3f * K, cz + sg * 2.4f), Vector3.left);
            BraxUliceKit.Napis3D(kto, new Vector3(apC.x + 17.575f, F + 2.95f, cz + sg * (zt - .005f)), new Vector3(0, 0, -sg), .12f, .015f, apLit, apBoki);
            BraxRegion.Warm(root, "Arena: światło " + kto.ToLowerInvariant(), new Vector3((x0 + x1) * .5f, F + h - .45f, cz + sg * 3.8f), 1.0f, 7f);
            Miejsca[brax ? "arena_szatnia_braxa" : "arena_szatnia_gosci"] = new Vector3((x0 + x1) * .5f, F, cz + sg * 3.8f); apMiejsc++;
            string room = brax ? "arena_szatnia_braxa" : "arena_szatnia_gosci";
            Miejsca[room + "_prog"] = new Vector3(apC.x + 17.575f, F, cz + sg * .7f);
            Miejsca[room + "_wnetrze"] = new Vector3(apC.x + 17.575f, F, cz + sg * 2.2f);
            Czlowiek(kto, "trener", "stoi", new Vector3(tx1 + .5f, F, tz), Vector3.left, KlStoi);
            apElem += 6;
            ApRozgrzewka(brax, sg, x0 + t, x1, cz, F, h);
        }
        BraxRegion.Warm(root, "Arena: światło tunelu", new Vector3((x0 + x1) * .5f, F + 2.6f, cz), .9f, 6f);
        Miejsca["arena_tunel"] = new Vector3(x0 + .5f, F, cz); Miejsca["arena_szatnie"] = new Vector3((x0 + x1) * .5f, F, cz); apMiejsc += 2;
        BraxMiastoA.Log("WYSPA arena premium: tunel zawodników + szatnia Braxa i gości (szafki, ławki, stół do masażu, lustro, sufit z LED)");
    }

    // ROZGRZEWKA W SZATNI (właściciel 12.11 01:18: „tak samo masz wyposażyć szatnie w arenie. Żeby były dostępne worki do
    // treningu, gruszki i takie inne rzeczy”; 01:47 „zapisz to na gałęzi… albo na siłowni”): sprzęt właściciela z Tripo
    // (paczki globalne silownia_boks_01/02, sklep_walka_01). Worek czarno-złoty na łańcuchach spod sufitu, gruszka refleksowa
    // przed lustrem, gruszka podwójnie zaczepiona na linkach (sufit–podłoga), regał na ścianie tylnej: półka z rękawicami
    // i łapami, półka z kaskami, pod nimi tarcze thai. Szatnia Braxa w czerwieni, gości w czerni ze złotem. Bez paczek — nic
    // (miejsce zostaje wolne, szatnia działa jak dotąd). Wszystko w wolnym pasie między stołem do masażu a ławką.
    static void ApRozgrzewka(bool brax, float sg, float xs, float x1, float cz, float F, float h)
    {
        GameObject M(string paczka, string plik) => BraxMiastoAssety.Model(paczka, plik);
        Vector3 P(float x, float y, float o) => new Vector3(x, y, cz + sg * o);
        void BoxP(UlSiatka q, Vector3 a, Vector3 b) => q.Box(Vector3.Min(a, b), Vector3.Max(a, b));   // szatnia gości: oś z odwrócona
        string kto = brax ? "szatnia Braxa" : "szatnia gości";
        int n = 0;
        // worek wiszący: łańcuchy pod sam sufit, dół worka ok. 0.9 m nad posadzką
        var worek = M("silownia_boks_01", "worek_wiszacy_czarno_zloty");
        if (worek)
        {
            float hw = 1.75f * K;
            if (BraxRegion.Put(root, worek, "Arena " + kto + ": worek wiszący (Tripo właściciela)", P(x1 - 1.0f, F + h - .03f - hw, 4.15f), sg > 0 ? 200f : 20f, 1f, true)) n++;
        }
        // gruszka refleksowa na stojaku przed lustrem
        var refleks = M("silownia_boks_02", "gruszka_refleks_na_stojaku");
        if (refleks && BraxRegion.Put(root, refleks, "Arena " + kto + ": gruszka refleksowa (Tripo właściciela)", P(xs + .85f, F + .02f, 4.0f), 90f, 1f, true)) n++;
        // gruszka podwójnie zaczepiona: kula na wys. ok. 1.55 m, linki gumowe do sufitu i do kotwy w posadzce
        var dwu = M("silownia_boks_02", "gruszka_podwojnie_zaczepiona");
        if (dwu)
        {
            float hd = .6f * K, yd = F + 1.55f - hd * .5f; var pd = P(x1 - 2.4f, yd, 4.15f);
            if (BraxRegion.Put(root, dwu, "Arena " + kto + ": gruszka podwójnie zaczepiona (Tripo właściciela)", pd, 0f, 1f, false))
            {
                var linka = D(apCzarny);
                linka.Rura(new Vector3(pd.x, yd + hd - .01f, pd.z), new Vector3(pd.x, F + h - .03f, pd.z), .006f, 6);   // do sufitu
                linka.Rura(new Vector3(pd.x, F + .04f, pd.z), new Vector3(pd.x, yd + .01f, pd.z), .006f, 6);           // do kotwy
                D(apChrom).Rura(new Vector3(pd.x, F + .02f, pd.z), new Vector3(pd.x, F + .045f, pd.z), .035f, 12);    // kotwa w posadzce
                D(apChrom).Rura(new Vector3(pd.x, F + h - .055f, pd.z), new Vector3(pd.x, F + h - .03f, pd.z), .03f, 12); // zaczep w suficie
                KolAA("gruszka podwójna", new Vector3(pd.x - .15f, F, pd.z - .15f), new Vector3(pd.x + .15f, F + h, pd.z + .15f));
                n++;
            }
        }
        // regał na ścianie tylnej (x1): dwie półki dębowe na wspornikach ze stali, rękawice i łapy, kaski; tarcze thai pod spodem
        float rz0 = 1.65f, rz1 = 3.15f, gl = .32f, y1 = F + .95f * K, y2 = F + 1.4f * K;
        string zestaw = brax ? "silownia_boks_02" : "silownia_boks_01", kolor = brax ? "czerwona" : "czarno_zlota";
        var rek1 = M(zestaw, "rekawica_" + kolor + "_1"); var kask = M("sklep_walka_01", brax ? "kask_bokserski_czerwony" : "kask_bokserski_niebieski");
        if (rek1 || kask)
        {
            foreach (float y in new[] { y1, y2 })
            {
                BoxP(D(apDab), P(x1 - gl, y - .03f, rz0), P(x1 - .006f, y, rz1));                               // półka
                foreach (float o in new[] { rz0 + .12f, rz1 - .12f })
                {
                    BoxP(D(apStal), P(x1 - .04f, y - .25f, o - .015f), P(x1 - .006f, y - .03f, o + .015f));    // listwa ścienna
                    D(apStal).Rura(P(x1 - .03f, y - .22f, o), P(x1 - gl + .05f, y - .035f, o), .012f, 6);        // wspornik skośny
                }
            }
            { Vector3 ka = P(x1 - gl - .02f, F, rz0), kb = P(x1, y2 + .5f, rz1); KolAA("regał sprzętu", Vector3.Min(ka, kb), Vector3.Max(ka, kb)); }
            Vector3 Na(float y, float o) => P(x1 - gl * .5f, y + .003f, o);
            string[] dol = brax ? new[] { "rekawica_czerwona_1", "rekawica_czerwona_2", "rekawica_czerwona_1" } : new[] { "rekawica_czarno_zlota_1", "rekawica_czarno_zlota_2", "lapa_bokserska_czarno_zlota_1", "lapa_bokserska_czarno_zlota_2" };
            for (int i = 0; i < dol.Length; i++)
            {
                var m = M(zestaw, dol[i]); if (!m) continue;
                if (BraxRegion.Put(root, m, "Arena " + kto + ": " + dol[i].Replace('_', ' ') + " na półce (Tripo właściciela)", Na(y1, rz0 + .22f + i * ((rz1 - rz0 - .44f) / Mathf.Max(1, dol.Length - 1))), -90f, 1f, false, .27f)) n++;
            }
            string[] gora = brax ? new[] { "kask_bokserski_czerwony", "kask_z_krata_czarno_zloty" } : new[] { "kask_bokserski_niebieski", "kask_z_krata_czarno_zloty" };
            for (int i = 0; i < gora.Length; i++)
            {
                var m = M("sklep_walka_01", gora[i]); if (!m) continue;
                if (BraxRegion.Put(root, m, "Arena " + kto + ": " + gora[i].Replace('_', ' ') + " (Tripo właściciela)", Na(y2, rz0 + .45f + i * .6f), -90f, 1f, false, .3f)) n++;
            }
            string[] tarcze = { "tarcza_thai_" + kolor + "_1", "tarcza_thai_" + kolor + "_2" };
            for (int i = 0; i < 2; i++)
            {
                var m = M(zestaw, tarcze[i]); if (!m) continue;
                if (BraxRegion.Put(root, m, "Arena " + kto + ": tarcza thai (Tripo właściciela)", P(x1 - .32f, F + .02f, rz0 + .4f + i * .7f), -90f, 1f, false)) n++;
            }
        }
        if (brax)
        {   // ochraniacz tułowia trenera na ławce przy regale (szatnia Braxa)
            var och = M("silownia_boks_02", "ochraniacz_tulowia_czerwony");
            if (och && BraxRegion.Put(root, och, "Arena szatnia Braxa: ochraniacz tułowia (Tripo właściciela)", P(x1 - 1.2f, F + .45f * K, 5.15f), 180f, 1f, false)) n++;
        }
        apElem += n;
        BraxMiastoA.Log("WYSPA arena premium: " + kto + " — rozgrzewka, sprzętu właściciela " + n + (n == 0 ? " (brak paczek Tripo w buildzie)" : ""));
    }

    // PLAC PRZED WEJŚCIEM (właściciel 10:47: bez food trucków, pojazdów i budek z brył): nawierzchnia (plac terenu), ławki,
    // latarnie, zieleń w donicach — w dwóch rzędach po bokach osi wejścia, z dala od deptaka
    static void ApPlacPrzed()
    {
        BraxUliceKit.UstawGrupe("Wyspa: arena premium — plac przed wejściem");
        float y = apY0, xw = apC.x - apAp; int n = 0;
        var dab = D(apDab); var stal = D(apStal);
        foreach (float sz in new[] { -1f, 1f })
            for (int k = 0; k < 3; k++)
            {
                // Meble ustawione ZA zewnętrzną krawędzią okrągłego chodnika z kostki (R1 24d2ba25; kostka 26..31.5 m od środka
                // ARENY apC — Teren()), 34.5 m od apC: żadna ławka, latarnia ani donica nie stoi na kostce ani w osi dojścia od pomostu.
                float kat = sz * (.25f + k * .35f);
                var promien = new Vector3(-Mathf.Cos(kat), 0f, Mathf.Sin(kat));
                var styczna = new Vector3(-promien.z, 0f, promien.x);
                var p = new Vector3(apC.x + promien.x * 34.5f, y, apC.z + promien.z * 34.5f);
                // roślina w donicy: PRAWDZIWY model Poly Haven (przegląd 3.11: krzew toczony z jednolitej zieleni = „kulka” — zdjęty);
                // bez modelu nie stawiamy nic (żadnych zastępczych brył)
                var rosl = BraxRegion.Model("potted_plant_04", "potted_plant_02", "potted_plant_01");
                if (rosl && BraxRegion.Put(root, rosl, "Arena premium: plac — roślina w donicy", p, k * 47f + (sz > 0 ? 20f : 200f), 1f, true, 1.6f * K)) n++;
                // ławka: siedzisko z listew na wspornikach stalowych, przodem do osi
                var b = p + styczna * 2.6f; var fw = new Vector3(0, 0, -sz); float hb = .45f * K;
                for (int s = 0; s < 4; s++) Wyciag(dab, PZ(.09f, .04f, .012f, new Vector2(0, hb - .02f)), b + Vector3.left * .9f + fw * (s - 1.5f) * .11f, Vector3.right, Vector3.up, Vector3.forward, 1.8f);
                foreach (float e in new[] { -.7f, .7f }) Wyciag(stal, new[] { new Vector2(-.24f, 0), new Vector2(.24f, 0), new Vector2(.2f, hb - .04f), new Vector2(-.2f, hb - .04f) }, b + Vector3.right * (e - .03f), Vector3.right, Vector3.up, fw, .06f);
                KolAA("ławka placu", b + new Vector3(-.9f, 0, -.25f), b + new Vector3(.9f, hb, .25f));
                // latarnia (słup stożkowy, oprawa, świeci)
                var l = p - styczna * 2.6f;
                Toczenie(stal, new[] { new Vector2(0, 0), new Vector2(.12f, 0), new Vector2(.12f, .05f), new Vector2(.07f, .1f), new Vector2(.05f, 4.6f), new Vector2(0, 4.6f) }, l, 10);
                Toczenie(D(BraxMiastoA.Swieci("Arena premium: klosz latarni", new Color(1f, .95f, .85f), new Color(1.8f, 1.6f, 1.3f))), new[] { new Vector2(0, 4.45f), new Vector2(.22f, 4.5f), new Vector2(.24f, 4.62f), new Vector2(0, 4.66f) }, l, 14);
                KolA("latarnia placu", l + Vector3.up * 2.3f, Vector3.forward, new Vector3(.25f, 4.6f, .25f));
            }
        if (n == 0) Ostrzez("BRAXHORN_WYSPA: brak oryginalnych roślin w donicach przy wejściu — raport kosmetyczny, nie blokuje APK, brak zamienników");
        var furnishings = new BraxNabrzeze.Zbior(); var materials = BraxNabrzezeMebel.Materialy();
        foreach (float side in new[] { -1f, 1f })
        {
            // kosze i tablice kierunkowe tuż ZA zewnętrzną krawędzią kostki (31.5 m od apC), po obu stronach łącznika od deptaka
            BraxNabrzezeMebel.Kosz(furnishings, root, materials, new Vector3(xw - 10.4f, y, apC.z + side * 7f));
            var sign = new Vector3(xw - 10.6f, y + 2.1f, apC.z + side * 5.2f);
            D(apPanel).OBox(sign, Vector3.forward, Vector3.up, Vector3.left, 2.6f, .85f, .10f);
            D(apStal).Rura(sign - Vector3.up * 2.1f, sign - Vector3.up * .425f, .045f, 8);
            BraxUliceKit.Napis3D("BRAXHORN ARENA", sign + Vector3.left * .06f, Vector3.left, .16f, .015f, apLit, apBoki);
            BraxUliceKit.Napis3D("WEJŚCIE GŁÓWNE", sign + Vector3.left * .06f - Vector3.up * .27f, Vector3.left, .12f, .015f, apLit, apBoki);
        }
        furnishings.Emit(root, "Wyspa: kosze przy arenie");
        BraxMiastoA.Log("WYSPA arena premium: plac przed wejściem — 6 × (ławka, latarnia), roślin w donicach (model Poly Haven) " + n + "; bez food trucków i budek");
        apElem += 12 + n;
    }

    static void ApZapiszDrobne()
    {
        var g = new GameObject("Arena premium: detale (bez cieni, LOD)").transform; g.SetParent(root, false);
        var rs = new List<Renderer>();
        foreach (var kv in apDrobne)
        {
            if (kv.Value.Wierzcholki == 0) continue;
            var o = BraxMiastoA.Obiekt(g, "detale: " + kv.Key.name, kv.Value, kv.Key, false);
            GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
            rs.Add(o.GetComponent<Renderer>());
        }
        if (rs.Count > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var lod = g.gameObject.AddComponent<LODGroup>(); float roz = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            lod.SetLODs(new[] { new LOD(Mathf.Clamp(roz / (2f * 90f * .52f), .01f, .9f), rs.ToArray()) }); lod.RecalculateBounds();
        }
        apDrobne.Clear();
    }
}

