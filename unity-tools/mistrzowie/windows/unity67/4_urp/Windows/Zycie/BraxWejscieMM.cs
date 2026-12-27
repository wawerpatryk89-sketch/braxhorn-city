#if BRAX_WINDOWS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// WEJŚCIE ZAWODNIKÓW NA ARENĘ JAK W FILMIE (właściciel 26.12.2026, 15:32 i 15:39; punkt 195). Zapowiadający podaje prawdziwy bilans z ligi, gaśnie światło, wchodzi muzyka Braxa,
// on wychodzi z dymu, biegnie czerwonym chodnikiem z kamerą przed sobą, wita się z trybunami, wbiega do klatki i podskakuje. Potem tak samo przeciwnik, stają twarzą w twarz, gong
// i dopiero wtedy sterowanie wraca do gracza. Wszystkie ruchy to nagrania z biblioteki właściciela; tu jest tylko kolejność, droga, kamera, światło i dźwięk.
[DefaultExecutionOrder(31000), DisallowMultipleComponent]
public sealed class BraxWejscieMM : MonoBehaviour
{
    public static BraxWejscieMM Jest { get; private set; }
    /// <summary>film trwa: gracz nie steruje, a zwykłe napisy i pasek są schowane</summary>
    public static bool Trwa => Jest && Jest.film != null;

    sealed class Kto { public string id, imie; public BraxOsoba o; public BraxGymPlayer g; public BraxCialo c; public float v; public bool ona; public string chod = "ChodTwardy"; public Vector3? patrzNa; public Transform T => g ? g.transform : o.transform; }
    BraxZycie z; Coroutine film; Kto brax, rywal; Action koniec; int arena; Vector3 srodek, kDrzwi, bok; float promien, K = 1.2944444f, t0; BraxSedziaGali stanowisko; BraxSedzia sedzia; Camera kam; float fov0; bool kryj0;
    static BraxGymPlayer G => BraxChampionsGry.Gracz; float DT => !G || G.Wstrzymany ? 0f : Mathf.Min(Time.deltaTime, .05f);

    void Awake() { Jest = this; z = GetComponent<BraxZycie>(); } void OnDestroy() { if (Jest == this) Jest = null; GUI.Film = false; }

    // ---------------- początek i koniec ----------------
    /// <summary>Film przed walką Braxa. Zwraca false, gdy hala nie jest gotowa (wtedy walka zaczyna się po staremu).</summary>
    public bool Zagraj(int nrAreny, BraxOsoba przeciwnik, Action poFilmie)
    {
        if (film != null || !przeciwnik || przeciwnik.przejeta != null || !G || !BraxWalkaMM.Jest || !BraxWalkaMM.Jest.cialoGracza || !Znajdz(nrAreny)) return false;
        K = z.K; arena = nrAreny; koniec = poFilmie; brax = new Kto { id = "brax", imie = "Brax", g = G, c = BraxWalkaMM.Jest.cialoGracza, chod = "ChodLuzny" }; przeciwnik.Przejmij(this); przeciwnik.PokazTeraz();
        przeciwnik.UstawStroj(przeciwnik.stTrening >= 0 ? przeciwnik.stTrening : przeciwnik.stMiasto); rywal = new Kto { id = przeciwnik.id, imie = przeciwnik.imie, o = przeciwnik, c = przeciwnik.cialo, ona = przeciwnik.id == "nyxa" || przeciwnik.id == "vexa" || przeciwnik.id == "nina" }; if (rywal.ona) rywal.chod = "ChodK1";
        film = StartCoroutine(Film()); return true;
    }
    /// <summary>środek maty i kierunek do drzwi zawodników bierze z hali: sędzia stoi w środku, schody klatki są od strony drzwi</summary>
    bool Znajdz(int nr)
    {
        stanowisko = null; foreach (var q in FindObjectsByType<BraxSedziaGali>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.arena == nr && q.prefab) stanowisko = q; if (!stanowisko) return false; srodek = stanowisko.transform.position; promien = stanowisko.promien * Mathf.Abs(stanowisko.transform.lossyScale.x);
        K = z.K; rampa = null; if (nr == 2)
        {
            // Arena 2: brama zawodników jest zawsze za plecami stanowiska sędziego; chodnik schodzi z tunelu po pochylni, więc wysokość podłogi mierzę co metr
            kDrzwi = Quaternion.Euler(0f, stanowisko.transform.eulerAngles.y + 180f, 0f) * Vector3.forward; bok = Vector3.Cross(Vector3.up, kDrzwi); var ra = new float[24]; int dobre = 0; for (int i = 0; i < ra.Length; i++) { var o = srodek + kDrzwi * i * K + Vector3.up * 2.3f * K; ra[i] = i < 6 ? 0f : i > 0 ? ra[i - 1] : 0f; if (i >= 7 && Physics.Raycast(o, Vector3.down, out var h, 5f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) && h.normal.y > .5f) { ra[i] = (h.point.y - srodek.y) / K - Podloga; dobre++; } } if (dobre < 8) return false; rampa = ra; return true;
        }
        if (nr != 1) return false;
        // schody do klatki są tylko z jednej strony: pięć metrów od środka grunt jest tam wyżej niż podłoga hali
        kDrzwi = Vector3.zero; for (int i = 0; i < 4; i++) { var k = Quaternion.Euler(0f, stanowisko.transform.eulerAngles.y + 180f + i * 90f, 0f) * Vector3.forward; float h = (srodek.y - NaZiemi(srodek + k * 4.93f * K).y) / K; if (h > .1f && h < .52f) { kDrzwi = k; break; } } if (kDrzwi == Vector3.zero) return false; bok = Vector3.Cross(Vector3.up, kDrzwi); return true;
    }
    /// <summary>punkt hali w metrach: w bok, nad matą, w stronę drzwi zawodników</summary>
    Vector3 P(float b, float w, float d) { if (rampa != null && d > 4f) { float d0 = d; d = Skroc(d); int i = Mathf.Clamp((int)d, 0, rampa.Length - 2); if (d0 > 5f) w += Mathf.Lerp(rampa[i], rampa[i + 1], d - i); } return srodek + (bok * b + Vector3.up * w + kDrzwi * d) * K; }
    // Arena 2 jest krótsza od Champion Areny: te same miejsca drogi wypadają bliżej klatki
    float[] rampa; static readonly float[] DlugoA1 = { 4f, 5.9f, 7.4f, 11f, 15.9f, 21.5f, 26.8f, 29.4f, 34.1f, 36.2f, 60f }, DlugoA2 = { 4f, 5.5f, 7.1f, 8.6f, 10.2f, 12.6f, 15.4f, 16.9f, 19.4f, 21.6f, 30f };
    static float Skroc(float d) { for (int i = 1; i < DlugoA1.Length; i++) if (d <= DlugoA1[i]) return Mathf.Lerp(DlugoA2[i - 1], DlugoA2[i], (d - DlugoA1[i - 1]) / (DlugoA1[i] - DlugoA1[i - 1])); return d; }
    const float Podloga = -.6f;

    IEnumerator Film()
    {
        t0 = Time.time; zdarzenia.Clear(); pominiete = 0f; GUI.Film = true; kam = G.view; fov0 = kam.fieldOfView; kryj0 = G.hideWhenCameraClose; G.hideWhenCameraClose = false; G.MoveInput("0,0"); czern = 0f;
        for (float t = 0f; t < .45f; t += Time.deltaTime) { czern = t / .45f; yield return null; } czern = 1f;
        brax.c.enabled = true; brax.c.Graj("StoiTwardo", 0f, 1f, true); Przenies(brax, P(0f, Podloga, 34.1f), -kDrzwi); rywal.o.Ustaw(NaZiemi(P(0f, Podloga, 34.1f)), Kat(-kDrzwi)); rywal.o.schowana = true; Widownia(); Swiatla(); Dzwieki(); Sedzia(); yield return null;

        // 1. hala i powitanie
        Ciecie(t => Kadr(P(Mathf.Lerp(-15f, -10.5f, Gladko(t / 15f)), Mathf.Lerp(5.6f, 4.3f, Gladko(t / 15f)), Mathf.Lerp(-11.5f, -9f, Gladko(t / 15f))), P(0f, .9f, 2.5f), 46f, 0f)); letter = 1f; StartCoroutine(Przyciemnij(.25f, .1f));
        for (float t = 0f; t < .9f; t += DT) { czern = 1f - t / .9f; yield return null; } czern = 0f; yield return Mow(arena == 1 ? "wstep1" : "wstep2"); Krzyk("wiwat2", .8f); yield return Czekaj(.5f);
        Zapowiadacz(); Gest("First"); yield return Mow("wieczor", "halas"); Krzyk("wiwat1", 1f); Tlum(1f); yield return Czekaj(1.1f);

        // 2. zapowiedź i wejście Braxa
        yield return Wejscie(brax, "pierwszy", true); yield return Czekaj(.3f);
        // 3. zapowiedź i wejście przeciwnika
        rywal.o.schowana = false; yield return Wejscie(rywal, "rywal", false);

        // 4. twarzą w twarz, sędzia między nimi
        brax.patrzNa = rywal.patrzNa = null; Muzyka(null, 1.6f); StartCoroutine(Przyciemnij(.45f, 1.5f)); Tlum(.55f); Naprzeciw(.98f); Kto a = brax, b = rywal; a.c.Graj("StoiTwardo", 0f, 1f, true); b.c.Graj(b.ona ? "StoiTwardo2" : "StoiTwardo", 0f, 1f, true, .4f); Spojrz(a, b); Spojrz(b, a); if (sedzia) { sedzia.transform.position = P(0f, 0f, -.42f); sedzia.transform.rotation = Quaternion.LookRotation(kDrzwi); Gest("Ready"); }
        Ciecie(t => Kadr(srodek + Quaternion.AngleAxis(Mathf.Lerp(-34f, 24f, Gladko(t / 9f)), Vector3.up) * kDrzwi * Mathf.Lerp(3.1f, 2.35f, Gladko(t / 9f)) * K + Vector3.up * 1.5f * K, srodek + Vector3.up * 1.5f * K, 36f, 2.6f)); yield return Mow("s:czysto");
        Ciecie(t => Kadr(b.c.GlowaPoz + (a.c.GlowaPoz - b.c.GlowaPoz).normalized * -.75f * K + bok0(a, b) * .42f * K + Vector3.up * .06f * K, a.c.GlowaPoz, 30f, 1.7f)); yield return Czekaj(1.5f);
        Ciecie(t => Kadr(a.c.GlowaPoz + (b.c.GlowaPoz - a.c.GlowaPoz).normalized * -.75f * K - bok0(b, a) * -.42f * K + Vector3.up * .06f * K, b.c.GlowaPoz, 30f, 1.7f)); yield return Czekaj(1.5f);
        // rękawice, każdy do tyłu, sędzia daje znak
        Naprzeciw(.95f); a.c.Graj("Garda", .25f, 1f, true); b.c.Graj("Garda2", .25f, 1f, true); Ciecie(t => Kadr(P(Mathf.Lerp(-.5f, .3f, Gladko(t / 3f)), 1.35f, Mathf.Lerp(2.9f, 2.5f, Gladko(t / 3f))), P(0f, 1.4f, 0f), 38f, 2.7f)); yield return Czekaj(.4f); a.c.Graj("Jab", .2f, .5f, true); b.c.Graj("Jab", .2f, .5f, true); yield return Czekaj(1.5f); a.c.Graj("Garda", .3f, 1f, true); b.c.Graj("Garda2", .3f, 1f, true); Krzyk("wiwat1", 1f); yield return Czekaj(.5f); Naprzeciw(1.9f); Gest("Ready");
        Zapowiadacz(); yield return Mow("gotowi"); Krzyk("wiwat3", 1f); Tlum(1f); yield return Mow("zaczynamy"); Zagraj_("gong", 1f); StartCoroutine(Przyciemnij(0f, .8f)); Zakoncz();
    }
    static Vector3 bok0(Kto a, Kto b) => Vector3.Cross(Vector3.up, (b.T.position - a.T.position).normalized);

    IEnumerator Wejscie(Kto k, string zapowiedz, bool pierwszy)
    {
        var L = BraxLigaMM.Jest; var bil = L ? L.Bilans(k.id) : (0, 0, 0); var ost = L ? L.Ostatnia(k.id) : ("", false, false); Kolory(k);
        StartCoroutine(Przyciemnij(1f, 1.6f)); Ciecie(t => Kadr(P(Mathf.Lerp(1.5f, .6f, Gladko(t / 9f)), Podloga + Mathf.Lerp(1.5f, 1.25f, Gladko(t / 9f)), Mathf.Lerp(20f, 24.5f, Gladko(t / 9f))), P(0f, Podloga + 1.75f, 35f), 40f, 0f)); Tlum(.4f);
        yield return Mow(zapowiedz + (pierwszy ? "" : brax.ona ? "ka" : "")); if (!pierwszy) Muzyka("Arena/Dzwiek/rywal", .8f, true); Karta(k, bil, ost); dymStale = 26f; yield return Mow(k.id + "_wzrost", k.id + "_waga");
        // bilans naprawdę z ligi: wygrane, porażki, nokauty i ostatnia walka
        Zapowiadacz(); var l = new List<string>(); int w = bil.Item1, p = bil.Item2, n = bil.Item3; if (w + p == 0) l.Add("debiut"); else { l.Add("bilans"); l.Add("wyg_" + Mathf.Min(w, 30)); if (p == 0) l.Add(k.ona ? "niepokonana" : "niepokonany"); else l.Add("por_" + Mathf.Min(p, 30)); if (n > 0) l.Add("ko_" + Mathf.Min(n, 25)); }
        if (ost.Item1 != "") l.Add((ost.Item2 ? ost.Item3 ? k.ona ? "nokautk_" : "nokaut_" : k.ona ? "pokonala_" : "pokonal_" : k.ona ? "przegrala_" : "przegral_") + ost.Item1); yield return Mow(l.ToArray());
        Ciecie(t => Kadr(P(-.5f, Podloga + Mathf.Lerp(.75f, .95f, t / 6f), Mathf.Lerp(28.6f, 29.2f, Gladko(t / 6f))), P(0f, Podloga + 1.5f, 35f), 42f, 0f)); Tlum(.7f); yield return Mow(k.id + "_opis"); karta = null; Slup(); yield return Mow(k.id + "_ksywa");

        // drzwi: dym, światło w plecy, wychodzi
        if (pierwszy) { yield return Czekaj(.35f); Muzyka("BraxStartMuzyka", .1f, false); } MuzykaPelna(); if (pierwszy) ZejdzSedzia(); Krzyk(pierwszy ? "wiwat3" : "wiwat4", 1f); if (!pierwszy) Zagraj_("buczenie", .5f); Tlum(1f); Trybuny(true); Patrza(k); Przenies(k, P(0f, Podloga, 34.1f), -kDrzwi); k.v = 0f; dymStale = 60f; float wolno = pierwszy ? 1.78f : 1.6f, szybko = pierwszy ? 2.4f : k.id == "goryl" ? 3.4f : 4.1f; // Brax (właściciel, 27.12, 21:37–21:40): najpierw idzie luźno, potem powolny truchcik, nie sprint
        yield return Dojdz(k, P(0f, Podloga, 29.4f), wolno, false);
        Vector3 sp = k.T.position; Ciecie(t => { sp = Vector3.Lerp(sp, k.T.position, 1f - Mathf.Exp(-DT * 9f)); float s = Mathf.Lerp(3.7f, 2.7f, Gladko(t / 3f)); Kadr(sp - kDrzwi * s * K + bok * Mathf.Sin(t * .55f) * .8f * K + Vector3.up * 1.42f * K, sp + Vector3.up * 1.36f * K, 40f, s); });
        yield return Dojdz(k, P(0f, Podloga, 26.8f), wolno, false); yield return Dojdz(k, P(0f, Podloga, pierwszy ? 21.5f : 15.9f), pierwszy ? wolno : szybko, !pierwszy);

        // przy trybunach: klaszcze i wita ludzi, potem przecinka na widownię
        float str = pierwszy ? 1f : -1f; if (pierwszy)
        {
            // zza pleców: rusza truchtem do jasnej klatki, publiczność po bokach
            Ciecie(t => { sp = Vector3.Lerp(sp, k.T.position, 1f - Mathf.Exp(-DT * 9f)); Kadr(sp + kDrzwi * Mathf.Lerp(2.9f, 2.5f, Gladko(t / 4f)) * K + bok * .4f * K + Vector3.up * Mathf.Lerp(2.1f, 1.7f, Gladko(t / 4f)) * K, sp - kDrzwi * 1.2f * K + Vector3.up * 1.3f * K, 50f, 2.8f); });
        }
        else
        {
        k.patrzNa = P(str * 6f, 0f, 16.6f); Vector3 stoi = k.T.position; Ciecie(t => Kadr(stoi + bok * str * -Mathf.Lerp(2.6f, 2.2f, t / 4f) * K - kDrzwi * Mathf.Lerp(2.1f, 1.3f, t / 4f) * K + Vector3.up * 1.05f * K, stoi + Vector3.up * 1.3f * K, 46f, 3.1f)); k.c.Graj(pierwszy ? "Klaszcze" : "Prowokuje", .35f, 1f, true); yield return Czekaj(2.1f);
        var wid = Widz(k.T.position); if (wid) { var gl = wid.Glowa; var od = k.T.position - gl; od.y = 0f; od.Normalize(); Ciecie(t => Kadr(gl + od * Mathf.Lerp(3.4f, 2.9f, t / 2f) * K + Vector3.up * .15f * K, gl - Vector3.up * .2f * K, 44f, 3.1f)); Krzyk("wiwat1", .9f); yield return Czekaj(1.7f); }
        k.c.Graj(pierwszy ? "Wiwat" : k.ona ? "Macha" : "Napina", .3f, 1f, true); sp = k.T.position; Ciecie(t => { sp = Vector3.Lerp(sp, k.T.position, 1f - Mathf.Exp(-DT * 9f)); Kadr(sp - kDrzwi * 3f * K + bok * -str * .9f * K + Vector3.up * 1.3f * K, sp + Vector3.up * 1.36f * K, 41f, 3f); }); yield return Czekaj(1.9f); k.patrzNa = null;
        }
        yield return Dojdz(k, P(0f, Podloga, 7.4f), szybko, false);

        // schody i klatka: kamera czeka w środku
        Ciecie(t => Kadr(P(-1.9f * str, 1.25f, .4f), k.T.position + Vector3.up * 1.25f * K, 50f, Mathf.Max(1.5f, Vector3.Distance(kam.transform.position, k.T.position) / K))); yield return Dojdz(k, P(0f, Podloga, 5.9f), szybko * .8f, false); yield return Dojdz(k, P(0f, 0f, 4f), szybko * .62f, false);
        var cel = pierwszy ? P(0f, 0f, .3f) : P(-1.4f, 0f, .6f); yield return Dojdz(k, cel, szybko * .75f, true); Krzyk("wiwat2", 1f); k.patrzNa = P(8f * str, 0f, 6f);
        float od0 = 205f * str; Ciecie(t => { float kt = od0 + str * t * 17f; var c = k.T.position; var q = c + Quaternion.AngleAxis(kt, Vector3.up) * kDrzwi * 3.05f * K; q = srodek + Vector3.ClampMagnitude(q - srodek, promien - .55f * K); q.y = c.y + Mathf.Lerp(.9f, 1.5f, Gladko(t / 6f)) * K; Kadr(q, c + Vector3.up * 1.22f * K, 47f, 3f); });
        if (pierwszy)
        {
            // bokserska pokazówka: serie w powietrze
            Krzyk("wiwat1", 1f); k.patrzNa = null; k.c.Graj("CienBoks", .35f, 1f, true); yield return Czekaj(5.6f);
            Ciecie(t => { var c = k.T.position; var f = -k.T.forward; Kadr(c + Quaternion.AngleAxis(Mathf.Lerp(38f, -22f, Gladko(t / 5.5f)), Vector3.up) * -f * 2.35f * K + Vector3.up * 1.2f * K, c + Vector3.up * 1.32f * K, 38f, 2.3f); }); Krzyk("wiwat2", .8f); yield return Czekaj(5.7f);
            // obiega klatkę dookoła, kamera kręci się ze środka razem z nim
            float r = Mathf.Min(3.35f, promien / K - 1.15f); const int ile = 14; Krzyk("wiwat3", 1f); Ciecie(t => Kadr(srodek + Vector3.up * 1.25f * K, k.T.position + Vector3.up * 1.3f * K, 54f, 3.2f)); for (int i = 0; i < ile; i++) { float kt = (25f + (i + 1) * 360f / ile) * Mathf.Deg2Rad; if (i == ile / 2) Ciecie(t => Kadr(P(Mathf.Lerp(-3.4f, 1.6f, Gladko(t / 4f)), Mathf.Lerp(3.9f, 3.3f, Gladko(t / 4f)), Mathf.Lerp(-6.6f, -6.2f, Gladko(t / 4f))), P(0f, .9f, .4f), 52f, 6f)); yield return Dojdz(k, P(Mathf.Sin(kt) * r, 0f, Mathf.Cos(kt) * r), 2.6f, false); }
            // swój narożnik i ręce do góry
            var nar = P(2.45f, 0f, -1.9f); Ciecie(t => Kadr(P(Mathf.Lerp(-.4f, .5f, Gladko(t / 5f)), Mathf.Lerp(1.0f, .55f, Gladko(t / 3f)), Mathf.Lerp(.8f, -.1f, Gladko(t / 5f))), k.T.position + Vector3.up * 1.45f * K, 54f, 3f)); yield return Dojdz(k, nar, 2.2f, true); var doSr = P(0f, 0f, 0f) - k.T.position; doSr.y = 0f; for (float t = 0f; t < .5f; t += DT) { k.T.rotation = Quaternion.Slerp(k.T.rotation, Quaternion.LookRotation(doSr), 1f - Mathf.Exp(-DT * 9f)); yield return null; }
            Krzyk("wiwat4", 1f); k.patrzNa = P(-3f, 0f, 9f); yield return Ruch(k, "Wygrana", 3.4f); k.c.Graj("Garda2", .4f, 1f, true); k.patrzNa = P(0f, 0f, 6f); Zapowiada();
        }
        else { yield return Ruch(k, "Rozgrzewka", 2.7f); k.patrzNa = brax.T.position; Spojrz(brax, k); yield return Ruch(k, "Ostrzega", 2.3f); k.patrzNa = null; }
        Muzyka(null, 2.2f); Trybuny(false); dymStale = 8f; Tlum(.6f);
    }
    void Zapowiadacz() { if (!sedzia) return; Gest("Second"); Ciecie(t => Kadr(srodekSedziego + Quaternion.AngleAxis(Mathf.Lerp(16f, -10f, t / 11f), Vector3.up) * Przod(sedzia) * Mathf.Lerp(2.7f, 2.3f, t / 11f) * K + Vector3.up * 1.4f * K, srodekSedziego + Vector3.up * 1.45f * K, 33f, 2.6f)); }
    void Naprzeciw(float m) { Przenies(brax, P(-m, 0f, 0f), bok); Przenies(rywal, P(m, 0f, 0f), -bok); brax.v = rywal.v = 0f; }

    /// <summary>pominięty albo skończony: obaj stoją na swoich miejscach w klatce, światła wracają, zaczyna się walka</summary>
    void Zakoncz()
    {
        if (film == null) return; StopAllCoroutines(); film = null; Naprzeciw(1.15f); rywal.o.schowana = false; brax.c.maPatrzec = rywal.c.maPatrzec = false; karta = null; napis = ""; letter = 0f; czern = 0f; GUI.Film = false; G.hideWhenCameraClose = kryj0; if (muz) { muzCel = 0f; muzZmiana = .8f; } if (glos) glos.Stop(); if (sedzia) Destroy(sedzia.gameObject); sedzia = null; oddajStanowisko = true;
        przygasCel = 0f; oddajKamere = 1f; if (kam) { odP = kam.transform.position; odQ = kam.transform.rotation; odF = kam.fieldOfView; } kadr = null; poWalce = -1f; dymStale = 0f; Trybuny(true); Tlum(.8f); foreach (var k in kibice) k.cialo.maPatrzec = false; Zapis(); rywal.o.Oddaj(); var a = koniec; koniec = null; a?.Invoke(); Debug.Log("BRAX_WEJSCIE koniec filmu po " + (Time.time - t0).ToString("0.0") + " s");
    }

    // ---------------- chodzenie: prędkość narasta i opada, kroki mają tempo z prędkości ----------------
    static float Kat(Vector3 f) => Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; static float Gladko(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static readonly RaycastHit[] traf = new RaycastHit[32];
    Vector3 NaZiemi(Vector3 p) { int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.1f * K, Vector3.down, traf, 3.6f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore); float y = -1e9f; for (int i = 0; i < n; i++) if (traf[i].normal.y > .5f && traf[i].point.y > y && !traf[i].collider.GetComponentInParent<BraxOsoba>()) y = traf[i].point.y; if (y > -1e8f) p.y = y; return p; }
    void Przenies(Kto k, Vector3 p, Vector3 f) { p = NaZiemi(p); if (k.g) { k.g.body.enabled = false; k.T.SetPositionAndRotation(p + Vector3.up * .03f, Quaternion.LookRotation(f)); k.g.body.enabled = true; } else k.o.Ustaw(p, Kat(f)); }
    IEnumerator Dojdz(Kto k, Vector3 cel, float predkosc, bool stan)
    {
        for (float t = 0f; t < 14f;)
        {
            float dt = DT; t += dt; if (dt <= 0f) { yield return null; continue; } var p = k.T.position; var d = cel - p; d.y = 0f; float l = d.magnitude, ham = stan ? Mathf.Sqrt(2f * 3.1f * K * Mathf.Max(0f, l - .03f * K)) : 99f; k.v = Mathf.MoveTowards(k.v, Mathf.Min(predkosc * K, ham), dt * (k.v > ham ? 9f : 3.2f) * K);
            if (l < .07f * K || !stan && l < .25f * K || l <= k.v * dt) { if (stan) k.v = 0f; yield break; }
            var f = d / l; k.T.rotation = Quaternion.Slerp(k.T.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-dt * 7f)); var q = p + f * (k.v * dt * Mathf.Lerp(.25f, 1f, Vector3.Dot(k.T.forward, f))); var ziem = NaZiemi(q); q.y = Mathf.Lerp(p.y, ziem.y, 1f - Mathf.Exp(-dt * 16f)); if (k.g) { if (k.g.body.enabled) k.g.body.Move(q - p); } else k.T.position = q;
            float m = k.v / K; string n = m < 2f ? k.chod : m < 3f ? "Truchcik" : m < 3.5f || k.id == "goryl" ? "Trucht" : k.ona ? "BiegK" : "BiegT"; if (k.c.Nazwa != n) { float faza = k.c.Nazwa == k.chod || k.c.Nazwa == "Trucht" || k.c.Nazwa == "Truchcik" || k.c.Nazwa.StartsWith("Bieg") ? k.c.Czas / Mathf.Max(.01f, k.c.Dlugosc) % 1f : 0f; k.c.Graj(n, .38f, 1f, true, faza); } float w = k.c.PredkoscRuchu(n); k.c.Tempo = Mathf.Clamp(k.v / (w > .1f ? w : 1.4f * K), .5f, 1.6f); yield return null;
        }
        Debug.LogWarning("BRAX_WEJSCIE " + k.id + " nie doszedł do " + cel);
    }
    IEnumerator Ruch(Kto k, string n, float s) { k.c.Graj(n, .38f, 1f, true); yield return Czekaj(k.c.Ruch != null && !k.c.Ruch.petla ? Mathf.Min(s + .8f, Mathf.Max(1.2f, k.c.Dlugosc - .35f)) : s); }
    IEnumerator Czekaj(float s) { for (float t = 0f; t < s; t += DT) yield return null; }
    static void Spojrz(Kto a, Kto b) { a.c.patrz = b.c.GlowaPoz; a.c.maPatrzec = true; }

    // ---------------- widownia: mieszkańcy miasta wstają w pierwszych rzędach ----------------
    readonly List<BraxOsoba> kibice = new List<BraxOsoba>(); float tlumSila = .5f, poWalce = -1f; Vector3 ogniska; bool szal; float zmianaKibica; int nrKibica;
    /// <summary>ktoś z miasta stoi na trybunach dla zawodników</summary>
    public static bool Kibicuja => Jest && Jest.kibice.Count > 0;
    /// <summary>wszystkie fotele hali nr 1 albo 2; null, gdy hala nie jest wczytana</summary>
    public List<BraxTrybunyMM.Fotel> Fotele(int nr) { K = z.K; if (nr == 2) { var l = BraxTrybunyMM.FoteleA2(K); return l.Count > 0 ? l : null; } return Znajdz(1) ? BraxTrybunyMM.FoteleA1(srodek, -bok, -kDrzwi, K) : null; }
    void Widownia()
    {
        kibice.Clear(); var m = z.M(arena == 1 ? "ARENA1" : "ARENA2"); if (m == null) return; var lu = new List<BraxOsoba>(m.osoby); lu.RemoveAll(o => o.co != "kibic"); foreach (var o in z.osoby) if (o && !lu.Contains(o) && BraxLigaMM.Widz(o) && !o.BezUbrania && o != rywal.o) lu.Add(o); lu.RemoveAll(o => !o || o.przejeta != null || o.wAucie); int nr = 0;
        void Daj(Vector3 p, float kat) { while (nr < lu.Count) { var o = lu[nr++]; o.Przejmij(this); o.PokazTeraz(); if (o.stMiasto >= 0) o.UstawStroj(o.stMiasto); if (!o.cialo) { o.Oddaj(); continue; } o.Ustaw(p, kat); kibice.Add(o); int i = kibice.Count; o.cialo.Graj(Postawy[(o.Ziarno + i) % Postawy.Length], 0f, .92f + i % 7 * .03f, true, i * .137f % 1f); return; } }
        // prawdziwi mieszkańcy tam, gdzie patrzy kamera: brzegi trybun wzdłuż chodnika zawodników i fotele przy klatce; resztę zapełnia lekka publiczność
        var f = Fotele(arena); if (f != null) { var kol = new List<int>(); for (int i = 0; i < f.Count; i++) kol.Add(i); float W(int i) { var d = f[i].stopa - srodek; float a = Vector3.Dot(d, kDrzwi) / K, b = Mathf.Abs(Vector3.Dot(d, bok)) / K; return a > 12f && b < 10f ? (b - 3f) * 1.4f + f[i].rzad * .55f : 900f; } kol.Sort((a, b) => W(a).CompareTo(W(b))); for (int i = 0; i < 28 && i < kol.Count && nr < lu.Count && W(kol[i]) < 900f; i++) { var q = f[kol[i]]; Daj(q.stopa + Quaternion.Euler(0f, q.kat, 0f) * Vector3.forward * .36f * K, q.kat); q.uzyty = true; f[kol[i]] = q; } }
        var s = new List<BraxZycie.Siedz>(m.siedzenia); s.RemoveAll(q => q.lezy); s.Sort((a, b) => (a.p - srodek).sqrMagnitude.CompareTo((b.p - srodek).sqrMagnitude)); for (int i = 0; i < s.Count && kibice.Count < 44 && nr < lu.Count; i++) Daj(s[i].dojscie, s[i].kat); if (f != null && BraxTrybunyMM.Jest) Debug.Log("BRAX_WEJSCIE mieszkańców " + kibice.Count + ", " + BraxTrybunyMM.Jest.Posadz(arena, f, K));
    }
    static readonly string[] Postawy = { "StoiLuz", "Stoi1", "Oglada", "Klaszcze", "Stoi2", "StoiK1", "Telefon", "Stoi3" }, Szal = { "Wiwat", "Klaszcze", "Swietuje", "Klaszcze2", "Macha", "Wiwat", "Klaszcze2" };
    void Trybuny(bool s) { szal = s; BraxTrybunyMM.Nastroj = s ? .8f : .32f; for (int i = 0; i < kibice.Count; i++) if (i % 3 != 1 || s) Zmien(kibice[i], i); }
    void Zmien(BraxOsoba o, int i) { if (!o || o.przejeta != this as object || !o.cialo) return; var l = szal ? Szal : Postawy; o.cialo.Graj(l[(o.Ziarno + i + nrKibica) % l.Length], .35f, .92f + (o.Ziarno + i) % 7 * .03f, true, i * .137f % 1f); }
    void Patrza(Kto k) { patrzaNa = k; } Kto patrzaNa;
    BraxOsoba Widz(Vector3 p) { BraxOsoba b = null; float bd = 14f * 14f * K * K; foreach (var o in kibice) if (o && o.Widoczna) { float d = (o.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; b = o; } } return b; }
    void Kibice(float dt)
    {
        if (kibice.Count == 0) return; if (patrzaNa != null && film != null) foreach (var o in kibice) if (o && o.cialo) { o.cialo.patrz = patrzaNa.c.GlowaPoz; o.cialo.maPatrzec = true; }
        BraxTrybunyMM.MaOgnisko = patrzaNa != null && film != null && szal; if (BraxTrybunyMM.MaOgnisko) BraxTrybunyMM.Ognisko = patrzaNa.T.position;
        zmianaKibica -= dt; if (zmianaKibica <= 0f) { zmianaKibica = .23f; int i = ++nrKibica % kibice.Count; Zmien(kibice[i], i); }
        if (film != null) return; if (BraxWalkaMM.Aktywna) { poWalce = 0f; return; } poWalce += dt; if (poWalce > 14f) { foreach (var o in kibice) if (o && o.przejeta == this as object) o.Oddaj(); kibice.Clear(); Tlum(0f); BraxTrybunyMM.Nastroj = .15f; }
    }

    // ---------------- zapowiadający ----------------
    static Dictionary<string, (string pl, string en)> teksty; string napis = ""; AudioSource glos;
    static (string pl, string en) Tekst(string id) { if (teksty == null) { teksty = new Dictionary<string, (string, string)>(); var t = Resources.Load<TextAsset>("ZycieMM/zapowiedzi"); if (t) foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split('|'); if (f.Length > 2 && !f[0].StartsWith("#")) teksty[f[0]] = (f[1], f[2]); } } return teksty.TryGetValue(id, out var w) ? w : ("", ""); }
    static AudioClip Nagranie(string id) { string n = "ZycieMM/Glosy/" + (id.StartsWith("s:") ? "sedzia_" + id.Substring(2) : "zap_" + id); if (BraxTeksty.Mowa == "en") { var a = Resources.Load<AudioClip>(n + "_en"); if (a) return a; } return Resources.Load<AudioClip>(n); }
    IEnumerator Mow(params string[] id)
    {
        foreach (var i in id)
        {
            var t = Tekst(i); var c = Nagranie(i); if (t.pl == "" && !c) { Debug.LogWarning("BRAX_WEJSCIE brak kwestii " + i); continue; } napis = BraxTeksty.Kod == "pl" ? t.pl : BraxTeksty.Swiat(t.en); float s = c ? c.length : .9f + t.pl.Length * .055f; bool hala = !i.StartsWith("s:");
            if (c && glos) { glos.clip = c; glos.volume = hala ? 1f : .9f; glos.GetComponent<AudioEchoFilter>().enabled = glos.GetComponent<AudioReverbFilter>().enabled = hala; glos.Play(); Zdarzenie(hala ? "hala" : "sedzia", c.name, hala ? 1f : .9f, 0f); } yield return Czekaj(s + (i.StartsWith("wyg_") || i.StartsWith("por_") || i == "bilans" ? .06f : i.EndsWith("_ksywa") ? .05f : .32f));
        }
        napis = "";
    }

    // ---------------- dźwięk: prawdziwe nagrania widowni (CC0), muzyka przez głośniki hali ----------------
    AudioSource muz, szmer, wrzask; AudioLowPassFilter muzF; float muzCel, muzZmiana = 1f, muzOtwarcie; bool muzNarasta; readonly List<string> zdarzenia = new List<string>(); readonly List<AudioSource> jednorazowe = new List<AudioSource>(); GameObject dzw; float muzOd = -99f, bpm = 139f;
    AudioSource Zr(string n, AudioClip c, bool petla) { var g = new GameObject(n); g.transform.SetParent(dzw.transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = petla; a.clip = c; a.spatialBlend = 0f; a.dopplerLevel = 0f; a.priority = 10; return a; }
    static AudioClip D(string n) => Resources.Load<AudioClip>("Arena/Dzwiek/" + n);
    void Dzwieki()
    {
        if (!dzw) { dzw = new GameObject("Arena | dźwięk wejścia"); dzw.transform.SetParent(transform, false); glos = Zr("mikrofon", null, false); glos.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 110f; var e = glos.gameObject.AddComponent<AudioEchoFilter>(); e.delay = 120f; e.decayRatio = .24f; e.wetMix = .2f; e.dryMix = 1f; glos.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Arena; szmer = Zr("szmer", D("szmer"), true); wrzask = Zr("wrzask", D("wrzask"), true); muz = Zr("muzyka", null, true); muzF = muz.gameObject.AddComponent<AudioLowPassFilter>(); }
        szmer.volume = 0f; szmer.Play(); wrzask.volume = 0f; wrzask.Play(); Zdarzenie("petla", "szmer", 0f, 0f); Zdarzenie("petla", "wrzask", 0f, 0f); Tlum(.35f);
    }
    void Tlum(float s) { tlumSila = s; Zdarzenie("tlum", "", s, 0f); }
    void Krzyk(string n, float g) => Zagraj_(n, g); void Zagraj_(string n, float g) { var c = D(n); if (!c || !dzw) return; AudioSource a = null; foreach (var q in jednorazowe) if (q && !q.isPlaying) { a = q; break; } if (!a) { a = Zr("nagranie", null, false); jednorazowe.Add(a); } a.clip = c; a.volume = g * BraxUstawienia.Efekty; a.Play(); Zdarzenie("raz", n, g, 0f); }
    /// <summary>muzyka wchodzi stłumiona jak zza ściany i otwiera się dopiero po wykrzyczanym imieniu; null = wycisz</summary>
    void Muzyka(string n, float czas, bool narasta = false) { if (n == null) { muzCel = 0f; muzZmiana = czas; Zdarzenie("muzyka", "cisza", 0f, czas); return; } if (n.EndsWith("rywal")) { bpm = 134.16f; } else bpm = 139f; muz.clip = Resources.Load<AudioClip>(n); muz.time = 0f; muz.volume = 0f; muzOtwarcie = 0f; muzNarasta = narasta; muzF.cutoffFrequency = 240f; muz.Play(); muzCel = .55f; muzZmiana = 3f; muzOd = -99f; Zdarzenie("muzyka", n, .55f, 3f); }
    void MuzykaPelna() { muz.time = 0f; if (!muz.isPlaying) muz.Play(); muz.volume = muzCel = 1f; muzF.cutoffFrequency = 22000f; muzNarasta = false; muzOd = Time.time; Zdarzenie("muzyka", "pelna", 1f, 0f); }
    void Zdarzenie(string co, string n, float g, float c) => zdarzenia.Add((Time.time - t0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "|" + co + "|" + n + "|" + g.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "|" + c.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
    void Zapis() { Zdarzenie("koniec", "", 0f, 0f);
#if UNITY_EDITOR
        try { System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "../../pilot/wejscie_dzwiek.txt"), zdarzenia); } catch (Exception) { }
#endif
    }
    void Graj_(float dt)
    {
        if (!dzw) return; float ef = BraxUstawienia.Efekty; szmer.volume = Mathf.MoveTowards(szmer.volume, (film != null || kibice.Count > 0 ? .5f : 0f) * ef, dt * .6f); wrzask.volume = Mathf.MoveTowards(wrzask.volume, Mathf.Max(0f, tlumSila - .35f) * .55f * ef, dt * .5f); if (film == null && kibice.Count == 0 && szmer.volume <= 0f && szmer.isPlaying) { szmer.Stop(); wrzask.Stop(); }
        // gdy mówi, widownia i muzyka cichną
        bool mowi = glos.isPlaying; if (muz.clip) { if (muzNarasta) { muzOtwarcie += dt; muzF.cutoffFrequency = 240f * Mathf.Pow(5f, Mathf.Clamp01(muzOtwarcie / 16f)); } muz.volume = Mathf.MoveTowards(muz.volume, muzCel * (mowi ? .5f : 1f) * BraxUstawienia.Muzyka, dt / Mathf.Max(.05f, muzZmiana) + (mowi ? 0f : dt * .2f)); if (muzCel <= 0f) { muzF.cutoffFrequency = Mathf.Max(300f, muzF.cutoffFrequency * Mathf.Exp(-dt * 1.8f)); if (muz.volume <= .001f && muz.isPlaying) muz.Stop(); } }
    }

    // ---------------- światło, dym, snopy ----------------
    GameObject rig; Light prowadzi, plecy, drzwi, naMowiacym; Material mKotara; Volume obraz; ColorAdjustments barwy; DepthOfField ostrosc; float przygas, przygasCel, ekspo0, dymStale, dymZa, blysk; readonly List<(Light l, float i)> domowe = new List<(Light, float)>(); readonly List<(Light l, Transform t, MeshRenderer m, float faza)> glowice = new List<(Light, Transform, MeshRenderer, float)>(); Color kA = Color.white, kB = Color.white; readonly Klaby klaby = new Klaby(); float dymReszta; Material mSnop, mDym; MaterialPropertyBlock blok;
    static Color Barwa(string id, bool druga) { switch (id) { case "brax": return druga ? new Color(.92f, 1f, .94f) : new Color(.42f, 1f, .2f); case "nyxa": return druga ? new Color(.75f, .55f, 1f) : new Color(.55f, .12f, 1f); case "krov": return druga ? new Color(1f, .75f, .7f) : new Color(1f, .07f, .05f); case "vexa": return druga ? new Color(1f, .7f, .95f) : new Color(1f, .1f, .62f); case "nina": return druga ? new Color(.75f, 1f, .9f) : new Color(.05f, .9f, .6f); case "danny": return druga ? new Color(.75f, .85f, 1f) : new Color(.1f, .35f, 1f); default: return druga ? new Color(.85f, .92f, 1f) : new Color(.12f, .5f, 1f); } }
    void Kolory(Kto k) { kA = Barwa(k.id, false); kB = Barwa(k.id, true); prowadzony = k; } Kto prowadzony;
    /// <summary>W tym projekcie lampy gasną jak przed URP (zależnie od zasięgu), a nie z kwadratem odległości: tyle mocy trzeba, żeby w odległości d było jasno na „e”.</summary>
    public static float Moc(float e, float d, float zasieg) { float x = d / Mathf.Max(.01f, zasieg); return e * (1f + 25f * x * x) / Mathf.Clamp((1f - x) * 5f, .05f, 1f); }
    Light Lampa(string n, LightType t, Vector3 p, float zasieg, float kat, bool cien) { var g = new GameObject(n); g.transform.SetParent(rig.transform, false); g.transform.position = p; var l = g.AddComponent<Light>(); l.type = t; l.range = zasieg; l.spotAngle = kat; l.innerSpotAngle = kat * .55f; l.intensity = 0f; l.shadows = cien ? LightShadows.Soft : LightShadows.None; l.shadowStrength = .85f; l.renderMode = LightRenderMode.ForcePixel; return l; }
    void Swiatla()
    {
        if (rig) Destroy(rig); rig = new GameObject("Arena | światła wejścia"); rig.transform.SetParent(transform, false); domowe.Clear(); glowice.Clear(); blok ??= new MaterialPropertyBlock(); przygas = przygasCel = 0f; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional && l.enabled && (l.transform.position - srodek).sqrMagnitude < 75f * 75f * K * K) domowe.Add((l, l.intensity));
        prowadzi = Lampa("reflektor na zawodniku", LightType.Spot, P(-7f, 11f, 10f), 60f * K, 13f, true); plecy = Lampa("światło w plecy", LightType.Spot, P(5f, 8.5f, 30f), 50f * K, 24f, false); drzwi = Lampa("światło zza drzwi", LightType.Spot, P(0f, Podloga + 3.3f, 34.6f), 22f * K, 78f, false); drzwi.transform.rotation = Quaternion.LookRotation(-kDrzwi * 1f + Vector3.down * .22f);
        mSnop = new Material(Resources.Load<Shader>("Arena/Snop")); mDym = new Material(Resources.Load<Shader>("Arena/Dym")); mDym.SetTexture("_MainTex", Klab()); var stozek = Stozek(); for (int i = 0; i < 10; i++) { float a = i < 6 ? (i % 2 == 0 ? -1f : 1f) * 4.6f : (i % 2 == 0 ? -1f : 1f) * 9f, d = i < 6 ? 12f + i / 2 * 7.5f : i < 8 ? -8f : 6f; var l = Lampa("głowica " + i, LightType.Spot, P(a, 9.6f, d), 34f * K, 11f, false); var g = new GameObject("snop"); g.transform.SetParent(l.transform, false); float dl = 17f * K; g.transform.localScale = new Vector3(dl * Mathf.Tan(5.2f * Mathf.Deg2Rad), dl * Mathf.Tan(5.2f * Mathf.Deg2Rad), dl); g.AddComponent<MeshFilter>().sharedMesh = stozek; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mSnop; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; glowice.Add((l, l.transform, r, i * 1.7f)); }
        var v = new GameObject("obraz filmu"); v.transform.SetParent(rig.transform, false); obraz = v.AddComponent<Volume>(); obraz.isGlobal = true; obraz.priority = 90f; obraz.weight = 1f; var pr = ScriptableObject.CreateInstance<VolumeProfile>(); obraz.profile = pr; var st = VolumeManager.instance.stack; ekspo0 = st != null && st.GetComponent<ColorAdjustments>() is ColorAdjustments c0 && c0 ? c0.postExposure.value : 0f; barwy = pr.Add<ColorAdjustments>(); barwy.postExposure.Override(ekspo0); var wi = pr.Add<Vignette>(); wi.intensity.Override(.27f); wi.smoothness.Override(.55f); ostrosc = pr.Add<DepthOfField>(); ostrosc.mode.Override(DepthOfFieldMode.Off); ostrosc.focusDistance.Override(4f); ostrosc.aperture.Override(3.4f); ostrosc.focalLength.Override(62f);
        naMowiacym = Lampa("światło na zapowiadającym", LightType.Spot, P(2.3f, 3.5f, .9f), 13f * K, 44f, true); naMowiacym.color = new Color(1f, .95f, .88f);
        var kot = GameObject.CreatePrimitive(PrimitiveType.Cube); kot.name = "kotara za drzwiami"; Destroy(kot.GetComponent<Collider>()); kot.transform.SetParent(rig.transform, false); kot.transform.SetPositionAndRotation(P(0f, Podloga + 2.4f, 36.2f), Quaternion.LookRotation(kDrzwi)); kot.transform.localScale = new Vector3(7.5f, 5.2f, .04f) * K; var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh) { mKotara = new Material(sh) { name = "kotara" }; mKotara.SetColor("_BaseColor", new Color(.012f, .012f, .014f)); mKotara.SetFloat("_Smoothness", .05f); mKotara.SetFloat("_SpecularHighlights", 0f); mKotara.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); mKotara.SetFloat("_EnvironmentReflections", 0f); mKotara.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); kot.GetComponent<Renderer>().sharedMaterial = mKotara; } else Destroy(kot);
        klaby.Wyczysc();
    }
    // miękki kłąb liczony raz: szum w kilku skalach, ku brzegom zanika
    static Texture2D klab; static Texture2D Klab() { if (klab) return klab; const int n = 128; klab = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "kłąb dymu", wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = x / (float)n, v = y / (float)n, r = new Vector2(u - .5f, v - .5f).magnitude * 2f, s = 0f, a = .5f, f = 3.1f; for (int i = 0; i < 5; i++) { s += Mathf.PerlinNoise(u * f + 7.3f * i, v * f + 3.1f * i) * a; a *= .5f; f *= 2.05f; } float k = Mathf.Clamp01(1f - r); k = k * k * (3f - 2f * k); float al = Mathf.Clamp01((s - .22f) * 1.9f) * k; byte j = (byte)(170 + 85 * Mathf.Clamp01(s)); p[y * n + x] = new Color32(j, j, j, (byte)(al * 255f)); } klab.SetPixels32(p); klab.Apply(true, true); return klab; }
    /// <summary>Kłęby dymu jako jedna siatka prostokątów zwróconych do kamery, od najdalszego do najbliższego. Moduł cząstek Unity jest w tym projekcie wyłączony.</summary>
    sealed class Klaby
    {
        struct C { public Vector3 p, v; public float t, dl, r0, r1, kat, om, alfa, opor; } readonly List<C> l = new List<C>(900); Mesh m; readonly List<Vector3> v = new List<Vector3>(); readonly List<Color32> k = new List<Color32>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>();
        public void Wyczysc() => l.Clear(); public void Dodaj(Vector3 p, Vector3 pr, float zycie, float r0, float r1, float alfa, float opor) { if (l.Count < 900) l.Add(new C { p = p, v = pr, dl = zycie, r0 = r0, r1 = r1, kat = UnityEngine.Random.value * 6.28f, om = UnityEngine.Random.Range(-.25f, .25f), alfa = alfa, opor = opor }); }
        public void Rysuj(float dt, Camera ka, Material mat)
        {
            if (!ka) return; for (int i = l.Count - 1; i >= 0; i--) { var c = l[i]; c.t += dt; if (c.t >= c.dl) { l[i] = l[l.Count - 1]; l.RemoveAt(l.Count - 1); continue; } if (c.opor > 0f) c.v *= Mathf.Exp(-dt * c.opor); c.p += c.v * dt; c.kat += c.om * dt; l[i] = c; } if (l.Count == 0) return; var o = ka.transform.position; var f = ka.transform.forward; l.Sort((a, b) => Vector3.Dot(b.p - o, f).CompareTo(Vector3.Dot(a.p - o, f)));
            v.Clear(); k.Clear(); u.Clear(); t.Clear(); var x = ka.transform.right; var y = ka.transform.up; foreach (var c in l) { float w = c.t / c.dl, r = Mathf.Lerp(c.r0, c.r1, 1f - (1f - w) * (1f - w)) * .5f, a = c.alfa * Mathf.Clamp01(w / .14f) * (1f - Mathf.SmoothStep(0f, 1f, (w - .3f) / .7f)), co = Mathf.Cos(c.kat) * r, si = Mathf.Sin(c.kat) * r; var e = x * co + y * si; var g = y * co - x * si; int b = v.Count; v.Add(c.p - e - g); v.Add(c.p + e - g); v.Add(c.p + e + g); v.Add(c.p - e + g); u.Add(new Vector2(0f, 0f)); u.Add(new Vector2(1f, 0f)); u.Add(new Vector2(1f, 1f)); u.Add(new Vector2(0f, 1f)); var q = new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f, 0f, 255f)); k.Add(q); k.Add(q); k.Add(q); k.Add(q); t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); }
            if (!m) { m = new Mesh { name = "kłęby dymu" }; m.MarkDynamic(); } m.Clear(); m.SetVertices(v); m.SetColors(k); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); Graphics.RenderMesh(new RenderParams(mat) { worldBounds = m.bounds, shadowCastingMode = ShadowCastingMode.Off }, m, 0, Matrix4x4.identity);
        }
    }
    static Mesh stoz; static Mesh Stozek() { if (stoz) return stoz; const int n = 40; var v = new List<Vector3>(); var no = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); v.Add(d * .02f); v.Add(d + Vector3.forward); no.Add(d); no.Add(d); uv.Add(new Vector2(i / (float)n, 0f)); uv.Add(new Vector2(i / (float)n, 1f)); if (i < n) { int b = i * 2; t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); } } stoz = new Mesh { name = "snop światła" }; stoz.SetVertices(v); stoz.SetNormals(no); stoz.SetUVs(0, uv); stoz.SetTriangles(t, 0); stoz.RecalculateBounds(); return stoz; }
    void Slup() { slupOd = Time.time; blysk = 1f; Zagraj_("para", .9f); } float slupOd = -99f;
    IEnumerator Przyciemnij(float ile, float czas) { float a = przygasCel; for (float t = 0f; t < czas; t += DT) { przygasCel = Mathf.Lerp(a, ile, Gladko(t / czas)); yield return null; } przygasCel = ile; }
    void Swiec(float dt)
    {
        if (!rig) return; przygas = film != null ? przygasCel : Mathf.MoveTowards(przygas, 0f, dt * .8f); foreach (var (l, i) in domowe) if (l) l.intensity = i * Mathf.Lerp(1f, .38f, przygas); barwy.postExposure.value = ekspo0 - .35f * przygas; if (film == null && przygas <= 0f) { Destroy(rig); rig = null; Destroy(mSnop); Destroy(mDym); if (mKotara) Destroy(mKotara); return; }
        // takt muzyki: światła tętnią równo z nią
        float takt = muz && muzOd > 0f ? Mathf.Repeat((Time.time - muzOd) * bpm / 60f, 1f) : 1f, puls = muzOd > 0f && muzCel > 0f ? Mathf.Exp(-takt * 4.2f) : 0f; blysk = Mathf.MoveTowards(blysk, 0f, dt * .5f); float moc = Mathf.Clamp01(przygas * 1.2f); int nr = muzOd > 0f ? (int)((Time.time - muzOd) * bpm / 60f / 4f) : 0;
        for (int i = 0; i < glowice.Count; i++) { var (l, t, m, f) = glowice[i]; float w = muzOd > 0f ? 1.15f : .4f, a = Mathf.Sin(Time.time * w + f) * 26f, b = 58f + Mathf.Sin(Time.time * w * .73f + f * 1.9f) * 17f; t.rotation = Quaternion.AngleAxis(a + (i % 2 == 0 ? 90f : -90f) + Kat(kDrzwi), Vector3.up) * Quaternion.Euler(b, 0f, 0f); var k = (i + nr) % 3 == 0 ? kB : kA; float j = moc * (.45f + .75f * puls + blysk); l.color = k; l.intensity = j * Moc(.75f, 13f * K, l.range); blok.SetColor("_Kolor", k * j * .5f); m.SetPropertyBlock(blok); }
        if (naMowiacym) { bool on = film != null && sedzia; if (sedzia) { var cs = srodekSedziego + Vector3.up * 1.3f * K; naMowiacym.transform.position = cs + Przod(sedzia) * 3.6f * K + bok * 2.2f * K + Vector3.up * 2.1f * K; naMowiacym.transform.rotation = Quaternion.LookRotation(cs - naMowiacym.transform.position); } float cm = on ? Moc(.95f, 4.7f * K, naMowiacym.range) : 0f; naMowiacym.intensity = Mathf.MoveTowards(naMowiacym.intensity, cm, dt * 3f); }
        if (prowadzony != null) { var c = prowadzony.T.position + Vector3.up * 1.15f * K; void Na(Light l, float e, Color k, Vector3 zk) { l.transform.position = zk; var d = c - zk; l.transform.rotation = Quaternion.Slerp(l.transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-dt * 10f)); l.color = k; float cel = Moc(e, d.magnitude, l.range); l.intensity = Mathf.MoveTowards(l.intensity, cel, dt * 3f * Mathf.Max(cel, l.intensity)); } bool na = muzOd > 0f && muzCel > 0f && film != null; var kd = Mathf.Max(0f, Vector3.Dot(c - srodek, kDrzwi) / K); Na(prowadzi, na ? 2.3f : 0f, new Color(1f, .96f, .9f), P(-6f, 10.5f, Mathf.Max(-2f, kd - 11f))); Na(plecy, na ? 2.6f : 0f, kA, P(4.5f, 8f, kd + 9f)); }
        drzwi.color = kB; drzwi.intensity = Mathf.MoveTowards(drzwi.intensity, moc * Moc(muzOd > 0f ? 2.6f : 1f, 4.5f * K, drzwi.range) * (1f + blysk * 1.2f), dt * 12f); dymStale = Mathf.Max(0f, dymStale); dymReszta += dymStale * dt; for (; dymReszta >= 1f; dymReszta -= 1f) { float R(float a, float b) => UnityEngine.Random.Range(a, b); klaby.Dodaj(P(R(-2.1f, 2.1f), Podloga + R(.05f, .35f), R(33.5f, 34.7f)), -kDrzwi * R(.35f, 1.3f) * K + bok * R(-.22f, .22f) * K + Vector3.up * R(.04f, .34f) * K, R(4.6f, 7.6f), R(.6f, 1.2f) * K, R(2.1f, 3.6f) * K, R(.13f, .21f), 0f); } mDym.SetColor("_Swiatlo", Color.Lerp(Color.white * .55f, kB, moc) * (.5f + .5f * moc + .35f * puls + blysk * .6f)); mDym.SetFloat("_Tlo", .35f * (1f - .6f * przygas));
        // cztery słupy przy chodniku, wyrzut trwa półtorej sekundy
        if (Time.time - slupOd < 1.6f && dt > 0f) for (int i = 0; i < 4; i++) { var p = P(i % 2 == 0 ? -2.1f : 2.1f, Podloga + .1f, i < 2 ? 32.4f : 27.6f); for (int j = 0; j < 4; j++) klaby.Dodaj(p + UnityEngine.Random.insideUnitSphere * .08f, (Vector3.up * UnityEngine.Random.Range(7.5f, 11f) + UnityEngine.Random.insideUnitSphere * .9f) * K, UnityEngine.Random.Range(.8f, 1.35f), UnityEngine.Random.Range(.16f, .3f) * K, UnityEngine.Random.Range(1.2f, 2f) * K, .44f, 3.2f); }
    }

    // ---------------- zapowiadający w klatce: gotowa postać właściciela z jego gestami ----------------
    Vector3 srodekSedziego => sedzia ? sedzia.transform.position : srodek; Vector3 Przod(BraxSedzia s) => s ? s.transform.forward : kDrzwi; string gest = "";
    // zapowiada mieszkaniec w garniturze z mikrofonem (właściciel 27.12, 19:01: stary sędzia wygląda strasznie); sędzia stoi z boku i wchodzi dopiero między zawodników
    // właściciel, 27.12, 20:13: zapowiada sędzia, na środku, z mikrofonem
    void Zapowiada() { if (!sedzia) return; sedzia.transform.position = P(0f, 0f, .2f); sedzia.transform.rotation = Quaternion.LookRotation(-kDrzwi); }
    // na czas wejścia sędzia oddaje środek klatki
    void ZejdzSedzia() { if (sedzia) { sedzia.transform.position = P(-.6f, 0f, -4.1f); sedzia.transform.rotation = Quaternion.LookRotation(kDrzwi); Gest("Watch"); } }
    void Sedzia() { stanowisko.enabled = false; sedzia = Instantiate(stanowisko.prefab, stanowisko.transform, false); sedzia.GetComponent<AudioSource>().volume = 0f; gest = ""; Zapowiada(); }
    void Gest(string n) { if (!sedzia) return; gest = n; sedzia.Odtworz(n); }

    // ---------------- kamera ----------------
    Action<float> kadr; float kadrT, oddajKamere, odF; Vector3 kP, kL, odP; Quaternion odQ; float kF = 45f, kO; bool nowyKadr;
    void Ciecie(Action<float> u) { kadr = u; kadrT = 0f; nowyKadr = true; } void Kadr(Vector3 p, Vector3 na, float kat, float ostroscNa) { kP = p; kL = na; kF = kat; kO = ostroscNa; }
    bool oddajStanowisko; Vector3 kamKl; bool byloKl;
    /// <summary>Walka w klatce: siatka za plecami dociskała kamerę do Braxa i było widać jego środek. Tu kamera zostaje wewnątrz klatki, a gdy brakuje miejsca, idzie w górę i patrzy na obu.</summary>
    void KameraKlatki(float dt)
    {
        var w = BraxWalkaMM.Jest ? BraxWalkaMM.Jest.Gracza : null; if (w == null || !w.klatka || !G || !G.view || oddajKamere > 0f) { byloKl = false; return; } var t = G.view.transform; var br = G.transform.position + Vector3.up * 1.35f * K; var z = BraxWalkaMM.Jest.ZGracz; var on = z != null && z.cel != null ? z.cel.P + Vector3.up * 1.25f * K : br + t.forward * 2f * K;
        var f = t.forward; f.y = 0f; if (f.sqrMagnitude < .001f) return; f.Normalize(); var p = br - f * 3.5f * K; var r = p - w.srodek; r.y = 0f; float maks = w.promien - .32f * K; if (r.magnitude > maks) { r = r.normalized * maks; p.x = w.srodek.x + r.x; p.z = w.srodek.z + r.z; }
        var po = p - br; po.y = 0f; float od = po.magnitude; p.y = br.y + Mathf.Lerp(1.55f, .35f, Mathf.InverseLerp(.9f * K, 2.8f * K, od)) * K; if (!byloKl) { kamKl = p; byloKl = true; } else kamKl = Vector3.Lerp(kamKl, p, 1f - Mathf.Exp(-dt * 7f)); var na = Vector3.Lerp(br, on, .5f); t.SetPositionAndRotation(kamKl, Quaternion.LookRotation(na - kamKl));
    }
    void LateUpdate()
    {
        if (oddajStanowisko && film == null && !BraxWalkaMM.Aktywna) { oddajStanowisko = false; if (stanowisko) stanowisko.enabled = true; } if (film == null) KameraKlatki(Time.deltaTime);
        float dt = DT; Swiec(dt); if (rig && mDym) klaby.Rysuj(dt, G ? G.view : null, mDym); Graj_(dt); Kibice(dt); foreach (var k in new[] { brax, rywal }) if (film != null && k != null && k.patrzNa.HasValue && k.v < .1f && dt > 0f) { var d = k.patrzNa.Value - k.T.position; d.y = 0f; if (d.sqrMagnitude > .01f) k.T.rotation = Quaternion.Slerp(k.T.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-dt * 3.4f)); }
        if (film != null && kadr != null && kam)
        {
            kadrT += dt; kadr(kadrT); float t = Time.time; var drg = new Vector3(Mathf.PerlinNoise(t * .9f, 1.3f) - .5f, Mathf.PerlinNoise(4.1f, t * .8f) - .5f, 0f) * 1.1f; kam.transform.SetPositionAndRotation(kP, Quaternion.LookRotation(kL - kP) * Quaternion.Euler(drg)); kam.fieldOfView = kF; if (ostrosc) { bool o = kO > .1f; ostrosc.mode.value = o ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off; if (o) ostrosc.focusDistance.value = Mathf.Max(.4f, Vector3.Distance(kP, kL)); }
            if (nowyKadr) { nowyKadr = false; var u = kam.GetUniversalAdditionalCameraData(); if (u) u.resetHistory = true; } Pomijanie();
        }
        else if (oddajKamere > 0f && kam) { oddajKamere = Mathf.Max(0f, oddajKamere - Time.deltaTime / 1.25f); float w = Gladko(1f - oddajKamere); kam.transform.SetPositionAndRotation(Vector3.Lerp(odP, kam.transform.position, w), Quaternion.Slerp(odQ, kam.transform.rotation, w)); kam.fieldOfView = Mathf.Lerp(odF, fov0, w); if (oddajKamere <= 0f) kam.fieldOfView = fov0; }
        GUI.Film = film != null && G && !G.Wstrzymany;
    }
    float pominiete; void Pomijanie() { bool t = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E) || Input.GetMouseButton(0) || BraxPad.Trzyma(BraxPad.P.A); pominiete = t && !G.Wstrzymany ? pominiete + Time.unscaledDeltaTime : 0f; if (pominiete > 1.1f) { Debug.Log("BRAX_WEJSCIE pominięte"); Zakoncz(); } }

    // ---------------- ekran: pasy filmowe, napisy, karta zawodnika jak w transmisji ----------------
    sealed class KartaZ { public string imie, opis; public string[] nazwa, wart; public float od; } KartaZ karta; float letter, letterT, czern; GUIStyle sN, sD, sM, sW; int rozm;
    static string J(string pl, string en) => BraxTeksty.Kod == "pl" ? pl : BraxTeksty.Swiat(en);
    void Karta(Kto k, (int, int, int) b, (string kto, bool wygral, bool ko) o)
    {
        var to = Tekst(k.id + "_opis"); string opis = J(to.pl, to.en);
        var l = new List<string>(); var w = new List<string>(); l.Add(J("BILANS", "RECORD")); w.Add(b.Item1 + " – " + b.Item2); l.Add(J("NOKAUTY", "KNOCKOUTS")); w.Add(b.Item3.ToString()); if (o.kto != "") { l.Add(J("OSTATNIA WALKA", "LAST FIGHT")); w.Add((o.wygral ? J("wygrana", "win") : J("porażka", "loss")) + (o.ko ? J(" przez nokaut", " by KO") : "") + ", " + BraxLigaMM.Jest.ImieZ(o.kto)); } karta = new KartaZ { imie = k.imie.ToUpperInvariant(), opis = opis.TrimEnd('!'), nazwa = l.ToArray(), wart = w.ToArray(), od = Time.time };
    }
    void OnGUI()
    {
        if (film == null && letterT <= .001f && czern <= 0f || Event.current.type != EventType.Repaint) return; float H = Screen.height, W = Screen.width; if (rozm != (int)H) { rozm = (int)H; sN = new GUIStyle(UnityEngine.GUI.skin.label) { fontSize = Mathf.RoundToInt(H * .034f), alignment = TextAnchor.MiddleCenter, wordWrap = true }; sN.normal.textColor = Color.white; sD = new GUIStyle(sN) { fontSize = Mathf.RoundToInt(H * .062f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false }; sM = new GUIStyle(sD) { fontSize = Mathf.RoundToInt(H * .0195f), fontStyle = FontStyle.Normal }; sM.normal.textColor = new Color(.8f, .82f, .84f); sW = new GUIStyle(sD) { fontSize = Mathf.RoundToInt(H * .029f) }; }
        UnityEngine.GUI.depth = -60; letterT = Mathf.MoveTowards(letterT, letter, Time.unscaledDeltaTime * 1.4f); float pas = Mathf.Max(0f, (H - W / 2.2f) * .5f) * Gladko(letterT); void R(Rect r, Color c) { UnityEngine.GUI.color = c; UnityEngine.GUI.DrawTexture(r, Texture2D.whiteTexture); UnityEngine.GUI.color = Color.white; } if (pas > 0f) { R(new Rect(0f, 0f, W, pas), Color.black); R(new Rect(0f, H - pas, W, pas), Color.black); }
        if (karta != null) { float a = Gladko((Time.time - karta.od) * 2.2f), sz = H * .56f, w = H * .245f, x = H * .07f - (1f - a) * H * .16f, y = H - pas - w - H * .055f; R(new Rect(x, y, sz, w), new Color(.02f, .024f, .03f, .76f * a)); R(new Rect(x, y, H * .006f, w), new Color(kA.r, kA.g, kA.b, a)); UnityEngine.GUI.color = new Color(1f, 1f, 1f, a); float lx = x + H * .028f; UnityEngine.GUI.Label(new Rect(lx, y + H * .012f, sz, H * .07f), karta.imie, sD); UnityEngine.GUI.Label(new Rect(lx, y + H * .076f, sz, H * .028f), karta.opis, sM); for (int i = 0; i < karta.nazwa.Length; i++) { float ky = y + H * .118f, kx = lx + (i == 0 ? 0f : i == 1 ? H * .13f : H * .25f); UnityEngine.GUI.Label(new Rect(kx, ky, sz, H * .03f), karta.nazwa[i], sM); UnityEngine.GUI.Label(new Rect(kx, ky + H * .032f, sz, H * .045f), karta.wart[i], i < 2 ? sW : new GUIStyle(sW) { fontSize = Mathf.RoundToInt(H * .021f) }); } UnityEngine.GUI.color = Color.white; }
        if (napis != "") { var r = new Rect(W * .18f, H - Mathf.Max(pas, H * .03f) - H * .085f, W * .64f, H * .08f); if (karta != null) r = new Rect(H * .68f, r.y, W - H * .75f, r.height); UnityEngine.GUI.color = new Color(0f, 0f, 0f, .85f); UnityEngine.GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), napis, sN); UnityEngine.GUI.color = Color.white; UnityEngine.GUI.Label(r, napis, sN); }
        if (film != null && Time.time - t0 > 3f && Time.time - t0 < 9f || pominiete > .05f) { sM.alignment = TextAnchor.MiddleRight; UnityEngine.GUI.Label(new Rect(0f, pas + H * .015f, W - H * .04f, H * .03f), J("Przytrzymaj SPACJĘ, żeby pominąć", "Hold SPACE to skip"), sM); sM.alignment = TextAnchor.MiddleLeft; if (pominiete > .05f) R(new Rect(W - H * .24f, pas + H * .05f, H * .2f * Mathf.Clamp01(pominiete / 1.1f), H * .004f), Color.white); }
        if (czern > 0f) R(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, czern));
    }

    // ---------------- próba (pilot): bez ligi, sama prezentacja i walka na próbę ----------------
    public string Proba(string id)
    {
        var o = z.O(id); if (!o) return "nie ma zawodnika " + id; if (!Znajdz(1)) return "hala jeszcze się nie wczytała"; if (o.przejeta != null) o.Oddaj(); return Zagraj(1, o, () => { var w = BraxWalkaMM.Jest.Zacznij("CHAMPION ARENA · PRÓBA", new BraxOsoba[0], new[] { o }, true, srodek, promien, (q, zw) => { }, false, true); w.granica = 180f; w.przerwa = 1.6f; }) ? "film ruszył, widownia " + kibice.Count : "film nie ruszył";
    }
}
#endif
