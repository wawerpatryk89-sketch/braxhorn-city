#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// ŚWIADKOWIE, POLICJA I ARESZT (właściciel 22.12: „ktoś zauważy, dzwoni na policję, policja przyjeżdża, trzeba uciekać; kto da się złapać, idzie do więzienia”).
// Bójkę musi ktoś zobaczyć: w centrum prawie zawsze, w lesie tylko wtedy, gdy akurat ktoś przechodzi. Sparing i liga policji nie obchodzą.
public sealed class BraxPolicjaMM : MonoBehaviour
{
    public static BraxPolicjaMM Jest { get; private set; } enum Etap { Spokoj, Dzwoni, Jedzie, Poscig, Wraca } Etap etap; float t, blisko, daleko, nastKrok, areszt, nastGlos; BraxOsoba swiadek; BraxPojazdyMM.Woz woz; readonly List<BraxOsoba> patrol = new List<BraxOsoba>(); readonly List<BraxOsoba> bijacy = new List<BraxOsoba>(); BraxZycie z; Vector3 gdzie; AudioSource syrena; float zgloszonoDo;
    static readonly Dictionary<string, int> zamknieci = new Dictionary<string, int>(); public static bool WAreszcie(BraxOsoba o) => zamknieci.TryGetValue(o.id, out int d) && d == BraxZycie.Dzien; public bool GraczSiedzi => areszt > 0f; public bool Poszukiwany => etap == Etap.Poscig || etap == Etap.Jedzie;
    public string Status => areszt > 0f ? "ARESZT · wychodzisz za " + Mathf.CeilToInt(areszt) + " s" : etap == Etap.Dzwoni ? "Ktoś dzwoni na policję" : etap == Etap.Jedzie ? "POLICJA JEDZIE · uciekaj" : etap == Etap.Poscig ? "POLICJA CIĘ GONI" : "";
    float K => z.K; static BraxGymPlayer Gr => BraxChampionsGry.Gracz; void Awake() { Jest = this; z = GetComponent<BraxZycie>(); } void OnDestroy() { if (Jest == this) Jest = null; }

    /// <summary>każda bójka z udziałem Braxa trafia tutaj; bez świadka nikt nie dzwoni</summary>
    public void Bojka(BraxWalkaMM.Walka w)
    {
        if (etap != Etap.Spokoj || areszt > 0f || Time.time < zgloszonoDo || w.sparing || w.klatka || !w.zGraczem) return; gdzie = w.srodek.sqrMagnitude > .1f ? w.srodek : Gr.transform.position; bijacy.Clear(); foreach (var q in w.z) if (q.o) bijacy.Add(q.o); t = 0f; etap = Etap.Dzwoni; swiadek = null;
    }
    BraxOsoba SzukajSwiadka()
    {
        BraxOsoba b = null; float bd = 34f * K; foreach (var o in z.osoby) if (o && !o.schowana && !o.wAucie && o.stan != BraxOsoba.Stan.Ukryta && !bijacy.Contains(o) && o.rola != "zadymiarz" && o.rola != "policja" && (o.przejeta == null || o.przejeta is string) && Mathf.Abs(o.transform.position.y - gdzie.y) < 6f * K) { float d = Vector3.Distance(o.transform.position, gdzie); if (d < bd) { bd = d; b = o; } }
        return b;
    }
    void Update()
    {
        float dt = Time.deltaTime; var g = Gr; if (dt <= 0f || !g || g.Wstrzymany || z.Gracz == null) return; t += dt; if (areszt > 0f) { Areszt(g, dt); return; } if (syrena && (etap == Etap.Spokoj || etap == Etap.Dzwoni) && syrena.isPlaying) syrena.Stop();
        switch (etap)
        {
            case Etap.Dzwoni:
                if (!swiadek) { if (Time.frameCount % 20 == 0) swiadek = SzukajSwiadka(); if (swiadek) { t = 0f; swiadek.Przejmij("swiadek"); swiadek.PatrzTeraz(gdzie); BraxRekwizyty.Daj(swiadek, "telefon", true); if (swiadek.Widoczna) swiadek.cialo.Graj("Dzwoni", .3f); swiadek.Powiedz("swiadek"); } else if (t > 45f && !BraxWalkaMM.Aktywna) Koniec(false); return; }
                if (t > 7f) { if (swiadek.przejeta is string) swiadek.Oddaj(); BraxRekwizyty.Zdejmij(swiadek); Wyslij(g); } return;
            case Etap.Jedzie:
                Syrena(); if (nastGlos > 0f && t > nastGlos) { nastGlos = 0f; foreach (var o in z.osoby) if (o && o.Widoczna && BraxEkipaMM.Jest && BraxEkipaMM.Jest.WEkipie(o)) { o.Powiedz("w_nogi"); break; } }
                if (!woz.a.jedzie && t > 1f || t > 75f) Wysiadka(g); return;
            case Etap.Poscig: Poscig(g, dt); return;
            case Etap.Wraca: { bool w = true; foreach (var o in patrol) if (o.Idzie) w = false; if (w || t > 30f) { foreach (var o in patrol) { o.wAucie = false; o.Oddaj(); } patrol.Clear(); woz.syrena = false; var m = z.M("PRZED_KOMISARIAT"); if (m != null) { int s = BraxPojazdyMM.Jest.SlotPrzy(m.wejscie, 300f); if (s >= 0) BraxPojazdyMM.Jest.Jedz(woz, s); } etap = Etap.Spokoj; } return; }
        }
    }
    void Koniec(bool uciekl) { if (uciekl) BraxChampionsGry.Pokaz("Zgubiłeś ich", 4f); zgloszonoDo = Time.time + 40f; swiadek = null; if (patrol.Count > 0) { etap = Etap.Wraca; t = 0f; foreach (var o in patrol) { if (uciekl) { o.Powiedz("policja_uciekl"); uciekl = false; } o.Idz(woz.t.position, null, 1.1f); } } else etap = Etap.Spokoj; }

    void Wyslij(BraxGymPlayer g)
    {
        var pj = BraxPojazdyMM.Jest; woz = null; if (pj) foreach (var w in pj.wozy) if (w.rodzaj == 3) woz = w; if (woz == null || woz.a == null) { etap = Etap.Spokoj; return; } patrol.Clear(); foreach (var id in new[] { "posterunkowy", "dzielnicowy", "komendant" }) { var o = z.O(id); if (o && patrol.Count < 2 && o.przejeta == null && (!o.Widoczna || !z.Widac(o.transform.position))) patrol.Add(o); } if (patrol.Count == 0) { Koniec(false); return; }
        // radiowóz rusza spoza kadru i podjeżdża jak najbliżej
        int cel = pj.SlotPrzy(gdzie, 420f); if (cel < 0) { Koniec(false); return; } var cp = pj.SlotPoz(cel); int od = -1; float naj = 1e9f; for (int i = 0; i < pj.postoje.Length; i += 3) { var p = pj.SlotPoz(i); float d = Vector3.Distance(p, cp) / K; if (d < 130f || d > 420f || z.Widac(p)) continue; float oc = Mathf.Abs(d - 230f); if (oc < naj) { naj = oc; od = i; } }
        if (od >= 0 && !z.Widac(woz.t.position)) pj.Postaw(woz, od); if (!pj.Jedz(woz, cel) && Vector3.Distance(woz.t.position, cp) > 5f * K) { Koniec(false); return; } woz.syrena = true; foreach (var o in patrol) { o.Przejmij(this); o.wAucie = true; o.schowana = true; o.UstawBryle(false); o.transform.position = woz.t.position; } etap = Etap.Jedzie; t = 0f; nastGlos = 2.5f; BraxChampionsGry.Pokaz("Policja jedzie. Uciekaj!", 4f);
    }
    void Syrena() { if (!syrena) { syrena = new GameObject("Życie | syrena").AddComponent<AudioSource>(); syrena.clip = Dzwiek(); syrena.loop = true; syrena.spatialBlend = 1f; syrena.minDistance = 12f; syrena.maxDistance = 330f; syrena.rolloffMode = AudioRolloffMode.Linear; syrena.dopplerLevel = .7f; syrena.volume = .55f; } syrena.transform.position = woz.t.position + Vector3.up * 1.6f; if (!syrena.isPlaying) syrena.Play(); }
    static AudioClip dz; static AudioClip Dzwiek() { if (dz) return dz; const int sr = 22050; int n = sr * 4; var x = new float[n]; float f = 0f; for (int i = 0; i < n; i++) { float t = i / (float)sr, h = 900f + 380f * Mathf.Sin(2f * Mathf.PI * t / 4f - Mathf.PI * .5f); f += h / sr; float s = Mathf.Repeat(f, 1f) * 2f - 1f; x[i] = (s * .4f + Mathf.Sin(2f * Mathf.PI * f) * .5f) * .5f; } dz = AudioClip.Create("syrena", n, 1, sr, false); dz.SetData(x, 0); return dz; }

    void Wysiadka(BraxGymPlayer g)
    {
        etap = Etap.Poscig; t = blisko = daleko = 0f; int i = 0; foreach (var o in patrol) { o.wAucie = false; o.schowana = false; var p = woz.t.position + woz.t.right * (i == 0 ? -1.8f : 1.8f) * K; o.Przestaw(p, woz.t.eulerAngles.y); o.UstawBryle(true); i++; } patrol[0].Powiedz("policja_stoj"); foreach (var w in new List<BraxWalkaMM.Walka>(BraxWalkaMM.Jest.walki)) if (w.zGraczem && !w.klatka && !w.sparing) BraxWalkaMM.Jest.Przerwij(w, -1);
        // reszta ucieka; kto jest najbliżej radiowozu, może wpaść
        BraxOsoba zlapany = null; float bd = 11f * K; foreach (var o in bijacy) { if (!o) continue; float d = Vector3.Distance(o.transform.position, woz.t.position); if (d < bd && (o.Ziarno + BraxZycie.Dzien) % 2 == 0) { bd = d; zlapany = o; } } foreach (var o in bijacy) if (o && o != zlapany && o.Widoczna && (o.przejeta == null)) BraxWalkaMM.Ucieka(o, woz.t.position); if (zlapany) { zamknieci[zlapany.id] = BraxZycie.Dzien; BraxChampionsGry.Pokaz(zlapany.imie + " złapany, siedzi do jutra", 4f); }
    }
    void Poscig(BraxGymPlayer g, float dt)
    {
        Syrena(); syrena.volume = Mathf.MoveTowards(syrena.volume, .12f, dt * .2f); var p = g.transform.position; float naj = 1e9f; nastKrok -= dt; bool krok = nastKrok <= 0f; if (krok) nastKrok = .4f;
        for (int i = 0; i < patrol.Count; i++) { var o = patrol[i]; float d = Vector3.Distance(o.transform.position, p); naj = Mathf.Min(naj, d); if (d < 1.7f * K) { o.Stoj(); o.PatrzTeraz(p); if (o.Widoczna) o.cialo.Graj("Zatrzymuje", .2f); } else if (krok) { var c = p + (i == 0 ? Vector3.zero : Vector3.Cross(Vector3.up, (p - o.transform.position).normalized) * 1.2f * K); o.Gon(c, 4.75f); } if (!o.Mowi && Random.value < dt * .12f && d < 25f * K) o.Powiedz("policja_stoj"); }
        bool pojazd = g.championsCar || g.vessel || BraxPojazdyMM.Jest && BraxPojazdyMM.Jest.GraczJedzie; blisko = naj < 1.75f * K && !pojazd ? blisko + dt : 0f; daleko = naj > (pojazd ? 34f : 46f) * K ? daleko + dt : Mathf.Max(0f, daleko - dt); if (blisko > .7f) { Zlap(g); return; } if (daleko > 5f || t > 100f) Koniec(true);
    }

    // ---------------- areszt ----------------
    void Zlap(BraxGymPlayer g)
    {
        patrol[0].Powiedz("policja_mam"); BraxWyborMM.Zamknij(); var c = z.M("CELE"); if (c == null || c.punkty.Length == 0) { BraxChampionsGry.Pokaz("Pouczenie. Rozejść się.", 4f); Koniec(false); return; } BraxZycieHud.Sciemnij(1.2f, () =>
        {
            foreach (var o in patrol) { o.wAucie = false; o.schowana = false; o.Oddaj(); } patrol.Clear(); woz.syrena = false; if (syrena) syrena.Stop(); etap = Etap.Spokoj; zgloszonoDo = Time.time + 90f; areszt = 60f; BraxEkipaMM.Jest?.Rozpusc(); g.TravelTo(c.punkty[0] + Vector3.up * .08f, 180f);
            var w = new BraxWyborMM { tytul = "ZATRZYMANY", tekst = "Za bójkę na ulicy. Siedzisz minutę albo płacisz kaucję." }; w.Dodaj("Poczekam", () => { }); w.Dodaj("Kaucja 500 zł", () => { if (BraxPortfel.Zaplac(500, "Kaucja, komisariat")) areszt = .5f; else BraxChampionsGry.Pokaz("Nie masz 500 zł", 3f); }); w.Pokaz(20f);
        });
    }
    void Areszt(BraxGymPlayer g, float dt)
    {
        areszt -= dt; var c = z.M("CELE"); if ((g.transform.position - c.punkty[0]).sqrMagnitude > 5f * 5f * K * K) g.TravelTo(c.punkty[0] + Vector3.up * .08f, 180f); if (areszt > 0f) return; areszt = 0f; BraxZycieHud.Sciemnij(1f, () => { var m = z.M("PRZED_KOMISARIAT"); var p = m.punkty.Length > 0 ? m.punkty[0] : m.wejscie; g.TravelTo(p + Vector3.up * .08f, 90f); BraxChampionsGry.Pokaz("Jesteś wolny", 3f); });
    }
}
#endif
