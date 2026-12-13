using System;
using System.Collections.Generic;
using UnityEngine;

// TRAMWAJ T1 — LINIA W PĘTLI, SKŁAD PRZEGUBOWY (9.11, właściciel 18:21: „drzwi się źle otwierają”, „nie łamie się na
// zakrętach”, „żeby elegancko kursował”). Dotąd: sztywny model 44 m wahadłowo na prostym odcinku 130 m (rewers na kozłach),
// drzwi CAF nierozpoznane (audyt sceny: „drzwi CAF: 0”) — nic się nie otwierało.
// Teraz (dane liczone przy buildzie, BraxRegionMiastoB.NdTramwaj):
//  • trasa: zamknięta pętla po prawych pasach ulic wokół kwartału C2–C3 (Tramwajowa → C2 → Aleja Centralna → C3), łuki R 16 m
//    na skrzyżowaniach, punkty co 0.5 m (`trasa`, `trasaS`), limit prędkości w łukach (`vLimit`, przyspieszenie boczne ≤ 1.1 m/s²);
//  • skład: człony modelu CAF rozcięte w przegubach (harmonijkach); każdy człon stoi końcami NA TORZE w odległościach
//    `czlonPrzod`/`czlonTyl` od czoła — na łuku człony łamią się w przegubach jak prawdziwy tramwaj;
//  • jazda: rozruch 1.0 m/s², hamowanie 1.3 m/s², 25 km/h na prostych, w łukach wolniej (patrzy przed czoło i pod cały skład),
//    zatrzymanie co do centymetra na przystankach (`przystanki`), postój z drzwiami po prawej stronie;
//  • drzwi odskokowo-przesuwne (jak w CAF Urbos): najpierw odsunięcie na zewnątrz (`drzwiWysun`), potem przesuw wzdłuż
//    pudła (`drzwiPrzesun`), zamykanie odwrotnie, dźwięk drzwi;
//  • skrzyżowania: przed wjazdem tramwaj czeka, aż auta z pola skrzyżowania zjadą, potem auta stoją (strefa zatrzymania
//    BraxStrefyZatrzymania — ta sama, której słuchają auta i piesi), dopóki tył składu nie opuści skrzyżowania;
//  • gracz na torze: hamuje przed nim (dzwonek = dźwięk ostrzegawczy drzwi), rusza, gdy zejdzie.
// 9.12 (właściciel 20:11–20:19: „nie ma kolizji… przejeżdża przeze mnie”, „tramwaj ma być funkcjonalny… wsiadam do niego
// i mogę nim jechać”):
//  • kolizja: człony mają BoxCollider + kinematyczne ciało, ale CharacterController gracza nie jest odpychany przez ruchome
//    bryły — teraz co klatkę (LateUpdate) Physics.ComputePenetration gracz ↔ każdy człon i odsunięcie gracza body.Move
//    (z kolizją ze ścianami); przed graczem na torze tramwaj hamuje jak dotąd (20 m przed czołem);
//  • wsiadanie: na przystanku przy otwartych drzwiach (do 2,6 m od skrzydła) AKCJA „WSIĄDŹ · TRAMWAJ” — gracz staje w członie
//    za tymi drzwiami (CharacterController wyłączony, pozycja co klatkę z członu, przodem do kierunku jazdy), w czasie jazdy
//    napis z następnym przystankiem; na kolejnym postoju z otwartymi drzwiami AKCJA „WYSIĄDŹ” — gracz wychodzi 1,3 m za drzwi
//    na peron (wysokość z raycastu w dół), CharacterController włączony.
public sealed class BraxTramT1 : MonoBehaviour, IBraxInterakcja
{
    public Vector3[] trasa = new Vector3[0];
    public float[] trasaS = new float[0];
    public float[] vLimit = new float[0];
    public float dlugosc;
    // T-R1 ma dwa krańce. Współrzędna s zawsze opisuje ten sam koniec
    // modelu, po zmianie kierunku drugi koniec prowadzi. Drzwi zostają
    // po fizycznej stronie peronu. T1 i T2 zachowują obieg zamknięty.
    public bool wahadlo;
    int kierunek = 1;
    float Czolo => kierunek > 0 ? s : s - DlugoscSkladu;
    Vector3[] progi;
    int[] segmentyDrzwi;
    float brakWyjsciaDo;
    const float ZapasWyjscia = .06f;
    public Transform[] czlony = new Transform[0];
    public float[] czlonPrzod = new float[0], czlonTyl = new float[0];
    public float s;
    public float[] przystanki = new float[0];
    public string[] przystankiNazwy = new string[0];
    public float[] skrzyzowanieOd = new float[0], skrzyzowanieDo = new float[0];
    public Vector3[] skrzyzowanieSrodek = new Vector3[0];
    public float skrzyzowaniePromien = 9.5f;
    public float vmax = 7f, przysp = 1f, ham = 1.3f, postoj = 14f;
    public Transform[] drzwi = new Transform[0];
    public Vector3[] drzwiDom = new Vector3[0], drzwiWysun = new Vector3[0], drzwiPrzesun = new Vector3[0];

    // zgodność ze starymi kontrolami sceny (jeden odcinek, oś na torze)
    public float zachodX, wschodX, torZ, peronX0, peronX1, peronZ;

    float v, postojDo = -1f, drzwiStan, nastSzukaj;
    int celPrzystanek = -1;
    bool naPostoju;
    BraxAuto[] auta = new BraxAuto[0];
    Transform gracz;
    BraxGymPlayer graczP, pasazer;
    int pasCzlon = -1;
    Vector3 pasLokal;
    BoxCollider[] pudla = new BoxCollider[0];
    const float ZasiegDrzwi = 2.6f;
    int[] strefaAut, strefaPieszych;
    bool[] zajete;

    public float DlugoscSkladu => czlonTyl.Length > 0 ? czlonTyl[czlonTyl.Length - 1] : 0f;

    void Start()
    {
        if (trasa.Length < 4 || dlugosc < 50f || czlony.Length == 0)
        { Debug.LogWarning(EtykietaLogu + " DO POPRAWKI: brak trasy lub członów — tramwaj stoi"); enabled = false; return; }
        if (wahadlo && (przystanki.Length < 2 || przystanki[0] < DlugoscSkladu ||
            przystanki[przystanki.Length - 1] > dlugosc || skrzyzowanieOd.Length > 0))
        { Debug.LogWarning(EtykietaLogu + " błędny zakres wahadła albo skrzyżowanie z ruchem T1"); enabled = false; return; }
        int n = skrzyzowanieOd.Length;
        strefaAut = new int[n]; strefaPieszych = new int[n]; zajete = new bool[n];
        for (int i = 0; i < n; i++)
        {
            int k = i;
            strefaAut[i] = BraxStrefyZatrzymania.Dodaj(new BraxStrefyZatrzymania.Strefa { srodek = skrzyzowanieSrodek[i], promien = skrzyzowaniePromien + 4f, dlaPieszych = false, aktywna = () => zajete[k] });
            strefaPieszych[i] = BraxStrefyZatrzymania.Dodaj(new BraxStrefyZatrzymania.Strefa { srodek = skrzyzowanieSrodek[i], promien = skrzyzowaniePromien + 6f, dlaPieszych = true, aktywna = () => zajete[k] });
        }
        UstawCzlony();
        pudla = new BoxCollider[czlony.Length];
        for (int i = 0; i < czlony.Length; i++) pudla[i] = czlony[i] ? czlony[i].GetComponent<BoxCollider>() : null;
        // Środek skrzydła przed przesunięciem. Początek układu GLB może
        // leżeć daleko poza drzwiami, a samo skrzydło odsuwa się na postoju.
        progi = new Vector3[drzwi.Length]; segmentyDrzwi = new int[drzwi.Length];
        for (int i = 0; i < drzwi.Length; i++)
        {
            int c = segmentyDrzwi[i] = CzlonDrzwi(i);
            if (c < 0) continue;
            var r = drzwi[i].GetComponent<Renderer>();
            progi[i] = czlony[c].InverseTransformPoint(r ? r.bounds.center : drzwi[i].position);
        }
        BraxInterakcje.Dodaj(this);
        // start na przystanku: postój z otwartymi drzwiami, potem kurs
        for (int i = 0; i < przystanki.Length; i++)
            if ((wahadlo ? Mathf.Abs(s - przystanki[i]) : Mathf.Abs(Mathf.DeltaAngle(0f, (s - przystanki[i]) / dlugosc * 360f)) * dlugosc / 360f) < .15f) { naPostoju = true; postojDo = Time.time + postoj; celPrzystanek = i; s = Zawin(przystanki[i]); }
        Debug.Log(EtykietaLogu + (wahadlo ? " wahadło " : " pętla ") + dlugosc.ToString("F0") + " m, członów " + czlony.Length + " (skład " + DlugoscSkladu.ToString("F1") + " m), drzwi " + drzwi.Length +
                  ", przystanki " + przystanki.Length + ", skrzyżowania " + n);
    }

    void OnDestroy()
    {
        BraxInterakcje.Usun(this);
        if (pasazer) Wysiadz(true);
        if (strefaAut != null) foreach (var id in strefaAut) BraxStrefyZatrzymania.Usun(id);
        if (strefaPieszych != null) foreach (var id in strefaPieszych) BraxStrefyZatrzymania.Usun(id);
    }

    float Zawin(float x) { if (wahadlo) return Mathf.Clamp(x, 0f, dlugosc); x %= dlugosc; return x < 0f ? x + dlugosc : x; }
    float DoPrzodu(float cel) => wahadlo ? (cel - s) * kierunek : Zawin(cel - s);   // odległość czoła do punktu trasy w kierunku jazdy

    int Indeks(float x)
    {
        if (wahadlo && x >= dlugosc) return trasaS.Length - 1;
        x = Zawin(x);
        int lo = 0, hi = trasaS.Length - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (trasaS[m] <= x) lo = m; else hi = m; }
        return lo;
    }

    public Vector3 Punkt(float x)
    {
        x = Zawin(x);
        if (wahadlo && x >= dlugosc) return trasa[trasa.Length - 1];
        int i = Indeks(x); int j = (i + 1) % trasa.Length;
        float a = trasaS[i], b = j == 0 ? dlugosc : trasaS[j];
        return Vector3.LerpUnclamped(trasa[i], trasa[j], b > a ? (x - a) / (b - a) : 0f);
    }

    float Limit(float x) => vLimit.Length == trasa.Length ? vLimit[Indeks(x)] : vmax;

    public void UstawCzlony()
    {
        for (int i = 0; i < czlony.Length; i++)
        {
            if (!czlony[i]) continue;
            var f = Punkt(s - czlonPrzod[i]); var r = Punkt(s - czlonTyl[i]);
            var d = f - r; // człon podąża za podjazdem na Most Bernardyński
            czlony[i].position = (f + r) * .5f;
            if (d.sqrMagnitude > 1e-6f) czlony[i].rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .1f);
        if (Time.unscaledTime > nastSzukaj) { nastSzukaj = Time.unscaledTime + 1.5f; auta = FindObjectsByType<BraxAuto>(FindObjectsSortMode.None); if (!gracz) { var p = FindAnyObjectByType<BraxGymPlayer>(); if (p) { gracz = p.transform; graczP = p; } } }
        float L = DlugoscSkladu;
        // ---- skrzyżowania: zajęte, gdy czoło jest 18 m przed polem albo skład jeszcze w nim ----
        bool czekajSkrz = false; float doSkrz = 1e9f;
        for (int i = 0; i < skrzyzowanieOd.Length; i++)
        {
            float doWjazdu = DoPrzodu(skrzyzowanieOd[i]);
            float dlPola = Zawin(skrzyzowanieDo[i] - skrzyzowanieOd[i]);
            bool czoloWPolu = Zawin(s - skrzyzowanieOd[i]) <= dlPola;
            bool tylWPolu = Zawin(s - L - skrzyzowanieOd[i]) <= dlPola;
            bool skladWPolu = czoloWPolu || tylWPolu || (Zawin(s - skrzyzowanieOd[i]) < dlPola + L);
            bool blisko = doWjazdu < 18f;
            if (!skladWPolu && blisko && !zajete[i])
            {
                // przed wjazdem: auta, które już są w polu skrzyżowania, muszą z niego zjechać
                bool autoWPolu = false;
                foreach (var a in auta)
                {
                    if (!a) continue;
                    var d = a.transform.position - skrzyzowanieSrodek[i]; d.y = 0f;
                    if (d.sqrMagnitude < skrzyzowaniePromien * skrzyzowaniePromien) { autoWPolu = true; break; }
                }
                if (autoWPolu) { czekajSkrz = true; doSkrz = Mathf.Min(doSkrz, doWjazdu); }
                else zajete[i] = true;
            }
            else if (!skladWPolu && !blisko) zajete[i] = false;
            else if (skladWPolu) zajete[i] = true;
        }
        // ---- przystanek ----
        if (naPostoju)
        {
            float t = Time.time;
            bool otworz = t < postojDo - 2.2f && t > postojDo - postoj + .8f;
            Drzwi(otworz ? 1f : 0f, dt);
            if (t < postojDo || drzwiStan > .01f) { UstawCzlony(); return; }
            if (wahadlo)
            {
                if (celPrzystanek == przystanki.Length - 1) kierunek = -1;
                else if (celPrzystanek == 0) kierunek = 1;
            }
            naPostoju = false; celPrzystanek = -1;
        }
        Drzwi(0f, dt);
        if (drzwiStan > .01f) return;
        // ---- prędkość docelowa: łuki przed czołem i pod składem, przystanek, skrzyżowanie, gracz ----
        float cel = vmax;
        for (float d = -L; d <= 0f; d += 2f) cel = Mathf.Min(cel, Limit(s + d));
        for (float d = 2f; d <= 40f; d += 2f)
        {
            float ograniczenie = Limit(Czolo + kierunek * d);
            cel = Mathf.Min(cel, Mathf.Sqrt(ograniczenie * ograniczenie + 2f * ham * d));
        }
        int nast = -1; float doPrz = 1e9f;
        for (int i = 0; i < przystanki.Length; i++) { float d = DoPrzodu(przystanki[i]); if (d > .02f && d < doPrz) { doPrz = d; nast = i; } }
        if (nast >= 0 && doPrz < 60f) cel = Mathf.Min(cel, Mathf.Sqrt(2f * ham * Mathf.Max(0f, doPrz - .03f)));
        if (czekajSkrz) cel = Mathf.Min(cel, Mathf.Sqrt(2f * ham * Mathf.Max(0f, doSkrz - 1.5f)));
        if (gracz && !pasazer)
        {
            float zasieg = Mathf.Max(20f, v * v / (2f * ham) + 4f);
            for (float d = 1f; d <= zasieg; d += 1f)
            {
                var q = Punkt(Czolo + kierunek * d) - gracz.position;
                if (q.y > 2.35f || q.y < -4.5f) continue;
                q.y = 0f;
                if (q.sqrMagnitude < 2.1f * 2.1f) { cel = Mathf.Min(cel, Mathf.Sqrt(2f * ham * Mathf.Max(0f, d - 3f))); break; }
            }
        }
        float a2 = cel > v ? przysp : ham * 1.4f;
        v = Mathf.MoveTowards(v, cel, a2 * dt);
        float krok = v * dt;
        if (nast >= 0 && doPrz < 1f && (doPrz < .12f || krok >= doPrz))
        {
            s = Zawin(przystanki[nast]); v = 0f; naPostoju = true; postojDo = Time.time + postoj; celPrzystanek = nast;
            Debug.Log(EtykietaLogu + " przystanek " + (nast < przystankiNazwy.Length ? przystankiNazwy[nast] : nast.ToString()));
        }
        else if (wahadlo) s = Mathf.Clamp(s + kierunek * krok, DlugoscSkladu, dlugosc);
        else s = Zawin(s + krok);
        UstawCzlony();
    }

    // ------------------------------------------------------------------ 9.12: kolizja z graczem, wsiadanie i jazda
    void LateUpdate()
    {
        if (pasazer)
        {
            if (pasCzlon < 0 || pasCzlon >= czlony.Length || !czlony[pasCzlon]) { Wysiadz(true); return; }
            var cz = czlony[pasCzlon];
            pasazer.transform.SetPositionAndRotation(cz.TransformPoint(pasLokal), Quaternion.LookRotation(Vector3.ProjectOnPlane(cz.forward * kierunek, Vector3.up).normalized, Vector3.up));
            return;
        }
        if (!graczP || !graczP.body || !graczP.body.enabled) return;
        var cc = graczP.body;
        for (int i = 0; i < pudla.Length; i++)
        {
            var b = pudla[i]; if (!b) continue;
            if (Physics.ComputePenetration(cc, cc.transform.position, cc.transform.rotation, b, b.transform.position, b.transform.rotation, out Vector3 kier, out float dl))
            {
                kier.y = 0f;
                if (kier.sqrMagnitude > 1e-6f && dl > 0f) cc.Move(kier.normalized * (dl + .03f));
            }
        }
    }

    int NajblizszeDrzwi(Vector3 p, out float odl)
    {
        int best = -1; odl = 1e9f;
        for (int i = 0; i < drzwi.Length; i++)
        {
            if (!drzwi[i] || segmentyDrzwi == null || segmentyDrzwi[i] < 0) continue;
            var cz = czlony[segmentyDrzwi[i]];
            if (!cz) continue;
            var lok = cz.InverseTransformPoint(p);
            if (lok.x < .3f || Mathf.Abs(lok.y) > 1.35f) continue;
            var d = cz.TransformPoint(progi[i]) - p; d.y = 0f;
            if (d.magnitude < odl) { odl = d.magnitude; best = i; }
        }
        return best;
    }

    int CzlonDrzwi(int i)
    {
        if (i < 0 || i >= drzwi.Length || !drzwi[i]) return -1;
        for (var t = drzwi[i]; t; t = t.parent)
            for (int c = 0; c < czlony.Length; c++) if (czlony[c] == t) return c;
        // drzwi poza hierarchią członu: najbliższy środek członu
        int best = -1; float bd = 1e9f;
        for (int c = 0; c < czlony.Length; c++) { if (!czlony[c]) continue; float d = (czlony[c].position - drzwi[i].position).sqrMagnitude; if (d < bd) { bd = d; best = c; } }
        return best;
    }

    bool DrzwiOtwarte => naPostoju && drzwiStan > .9f;
    // Ten sam komponent obsługuje T1 i T2. Pierwszą tablicę przystanku
    // zapisuje budowniczy trasy. Starsze sceny bez tablic zachowują T1.
    bool LiniaT2 => przystankiNazwy != null && przystankiNazwy.Length > 0 &&
        przystankiNazwy[0] != null && przystankiNazwy[0].StartsWith("T2 · ", StringComparison.Ordinal);
    string EtykietaLogu => wahadlo ? "BRAXHORN_TRAM_R1" : LiniaT2 ? "BRAXHORN_TRAM_T2" : "BRAXHORN_TRAM_T1";
    string Nazwa(int i) => i >= 0 && i < przystankiNazwy.Length ? przystankiNazwy[i] : "PRZYSTANEK";

    public string Kontekst(Vector3 g)
    {
        if (pasazer && DrzwiOtwarte && Time.time < brakWyjsciaDo) return "PERON ZAJĘTY · SPRÓBUJ PONOWNIE";
        if (pasazer && naPostoju && !DrzwiOtwarte) return Nazwa(celPrzystanek);
        if (pasazer && wahadlo && !DrzwiOtwarte) return "TRAMWAJ T-R1 · NASTĘPNY: " + Nazwa(NastepnyPrzystanek());
        if (pasazer) return DrzwiOtwarte ? "WYSIĄDŹ · " + Nazwa(celPrzystanek) : (LiniaT2 ? "TRAMWAJ T2 · NASTĘPNY: " : "TRAMWAJ T1 · NASTĘPNY: ") + Nazwa(NastepnyPrzystanek());
        if (!DrzwiOtwarte || drzwi.Length == 0) return "";
        NajblizszeDrzwi(g, out float d);
        if (d >= ZasiegDrzwi) return "";
        if (wahadlo) return "WSIĄDŹ · TRAMWAJ T-R1";
        return LiniaT2 ? "WSIĄDŹ · TRAMWAJ T2" : "WSIĄDŹ · TRAMWAJ T1";
    }

    public bool Wykonaj(Vector3 g)
    {
        if (pasazer) { if (DrzwiOtwarte) Wysiadz(false); return true; }
        if (!DrzwiOtwarte || !graczP || !graczP.body || !graczP.body.enabled ||
            graczP.tramwaj || graczP.vessel || graczP.seat) return false;
        int i = NajblizszeDrzwi(g, out float d); if (i < 0 || d >= ZasiegDrzwi) return false;
        int c = CzlonDrzwi(i); if (c < 0) return false;
        var cz = czlony[c];
        var lok = progi[i];
        float podloga = 0f;
        if (c < pudla.Length && pudla[c]) podloga = pudla[c].center.y - pudla[c].size.y * .5f + .45f;   // niska podłoga ok. 35 cm nad główką szyny × K
        pasLokal = new Vector3(0f, podloga, lok.z);
        pasazer = graczP; pasCzlon = c; brakWyjsciaDo = 0f;
        pasazer.body.enabled = false; pasazer.tramwaj = this;
        LateUpdate(); Physics.SyncTransforms();
        Debug.Log(EtykietaLogu + " wsiadł gracz (człon " + (c + 1) + ") na przystanku " + Nazwa(celPrzystanek));
        return true;
    }

    /// <summary>Wysiadanie: na peron za drzwiami (natychmiast = bez szukania drzwi, np. reset gracza).</summary>
    public void Wysiadz(bool natychmiast)
    {
        var p = pasazer; if (!p) return;
        if (!natychmiast)
        {
            Physics.SyncTransforms();
            if (!WolnyPeron(p, out Vector3 cel))
            {
                // Przy opóźnionym wczytaniu podłoża gracz zostaje w wagonie.
                if (Time.time >= brakWyjsciaDo) postojDo = Mathf.Max(postojDo, Time.time + 4f);
                brakWyjsciaDo = Time.time + 1.2f;
                return;
            }
            p.transform.position = cel;
        }
        pasazer = null; p.tramwaj = null;
        p.body.enabled = true; Physics.SyncTransforms();
        pasCzlon = -1;
        Debug.Log(EtykietaLogu + " wysiadł gracz na przystanku " + Nazwa(celPrzystanek));
    }

    bool WolnyPeron(BraxGymPlayer p, out Vector3 cel)
    {
        cel = default;
        if (pasCzlon < 0 || pasCzlon >= czlony.Length || !czlony[pasCzlon] || !p.body) return false;
        var cz = czlony[pasCzlon];
        var pudlo = pudla[pasCzlon];
        float bok = pudlo ? pudlo.center.x + pudlo.size.x * .5f : 1.4f;
        var cc = p.body;
        float r = cc.radius + .015f;
        float h = Mathf.Max(cc.height, 2f * r);
        // Najpierw naprzeciw wejścia, dalej po obu stronach progu.
        // Nie stawiaj gracza na wiacie, aucie, drugim torze ani za murem.
        for (int i = 0; i < 5; i++)
        {
            float dz = i == 0 ? 0 : ((i + 1) / 2) * (i % 2 == 1 ? .7f : -.7f);
            Vector3 q = cz.TransformPoint(new Vector3(bok + 1.3f, 0f, pasLokal.z + dz));
            if (!Physics.Raycast(q + Vector3.up * .92f, Vector3.down, out RaycastHit hit, 1.8f,
                ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < .75f || hit.rigidbody ||
                hit.collider.transform.IsChildOf(transform) || Mathf.Abs(hit.point.y - q.y) > .7f) continue;
            var stopa = hit.point + Vector3.up * ZapasWyjscia;
            if (Physics.CheckCapsule(stopa + Vector3.up * r, stopa + Vector3.up * (h - r), r,
                ~0, QueryTriggerInteraction.Ignore)) continue;
            var od = cz.TransformPoint(new Vector3(bok + .2f, 1.1f, pasLokal.z));
            if (Physics.Linecast(od, stopa + Vector3.up * 1.1f, ~0, QueryTriggerInteraction.Ignore)) continue;
            cel = stopa - Vector3.up * (cc.center.y - cc.height * .5f);
            return true;
        }
        return false;
    }

    int NastepnyPrzystanek()
    {
        int nast = -1; float doPrz = 1e9f;
        for (int i = 0; i < przystanki.Length; i++) { float d = DoPrzodu(przystanki[i]); if (d > .02f && d < doPrz) { doPrz = d; nast = i; } }
        return nast;
    }

    void Drzwi(float cel, float dt)
    {
        float przed = drzwiStan;
        drzwiStan = Mathf.MoveTowards(drzwiStan, cel, dt / 1.6f);
        if (przed <= .001f && drzwiStan > .001f && drzwi.Length > 0) BraxDzwiekiSwiata.Drzwi(czlony.Length > 0 && czlony[0] ? czlony[0].position : transform.position, true);
        if (przed >= .999f && drzwiStan < .999f && drzwi.Length > 0) BraxDzwiekiSwiata.Drzwi(czlony.Length > 0 && czlony[0] ? czlony[0].position : transform.position, false);
        // odskok (0–30 %), przesuw (30–100 %)
        float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(drzwiStan / .3f));
        float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((drzwiStan - .3f) / .7f));
        for (int i = 0; i < drzwi.Length; i++)
            if (drzwi[i]) drzwi[i].localPosition = drzwiDom[i] + drzwiWysun[i] * w + drzwiPrzesun[i] * p;
    }
}
