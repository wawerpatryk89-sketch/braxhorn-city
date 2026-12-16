using System;
using System.Collections.Generic;
using UnityEngine;
using Duel = BraxWalka25D;

// The same contact/animation engine drives player bouts and observable NPC bouts.
// A result is committed only after the actual simulated rounds finish on the mat.
public sealed partial class BraxObozLiga
{
    public enum StanWalki { Dojscie, Walka, Przerwa, Wynik }
    public sealed class WalkaObozu
    {
        public int ZawodnikA, ZawodnikB, Dzien, Numer, Mecz = -1;
        public BraxObozMiejsceWalki Miejsce;
        public StanWalki Stan;
        public Vector3 Srodek => aktor[0] && aktor[1] ? (aktor[0].position + aktor[1].position) * .5f : Miejsce ? Miejsce.transform.position : Vector3.zero;
        internal Transform korzen;
        internal readonly Transform[] aktor = new Transform[2], model = new Transform[2], rodzic = new Transform[2];
        internal readonly Vector3[] lokalna = new Vector3[2], skala = new Vector3[2];
        internal readonly Quaternion[] obrot = new Quaternion[2];
        internal readonly Vector3[] start = new Vector3[2];
        internal readonly bool[] doszedl = new bool[2];
        internal readonly int[] etapDojscia = new int[2];
        internal readonly BraxObozAiWalki.Pamiec[] ai = { new BraxObozAiWalki.Pamiec(), new BraxObozAiWalki.Pamiec() };
        internal BraxPojedynek3D pojedynek;
        internal int runda = 1, wygraneA, wygraneB;
        internal float odliczanie = 3f, pozostalo = 90f, przerwa, dojscie;
        internal bool zapisano;
    }
    readonly List<WalkaObozu> walkiNpc = new List<WalkaObozu>();
    readonly bool[] oczekujaNaWalke = new bool[BraxLigaTabela.Limit];
    readonly Vector3[] oczekiwanieWalk = new Vector3[BraxLigaTabela.Limit];
    readonly Quaternion[] patrzaNaRing = new Quaternion[BraxLigaTabela.Limit];
    readonly RaycastHit[] przeszkodyWalk = new RaycastHit[48];
    readonly Collider[] kolizjeWalk = new Collider[48];
    BraxObozMiejsceWalki[] miejscaWalk;
    bool obslugaWalk;
    int dzienWalk, edycjaWalk;
    BraxObozMiejsceWalki niedostepnyRing;
    float sprobojPonownie;
    float kolejkaZa;
    public IReadOnlyList<WalkaObozu> BiezaceWalki => walkiNpc;
    public bool WalkiDniaAktywne => obslugaWalk;
    public string OstatniBladWalk { get; private set; } = "";
    public bool ZawodnikWalczy(int kto)
    {
        foreach (var w in walkiNpc) if (w.ZawodnikA == kto || w.ZawodnikB == kto) return true;
        return false;
    }
    public bool MiejsceZajetePrzezNpc(BraxObozMiejsceWalki miejsce)
    {
        foreach (var w in walkiNpc) if (w.Miejsce == miejsce) return true;
        return false;
    }
    public bool UruchomWalkiDnia()
    {
        if (ScenaDnia || ZbiorkaTrwa || !BraxObozPlan.PoranekZakonczony ||
            !(BraxObozPlan.DzienTurniejowy ? BraxObozPlan.DzisWalki : BraxObozPlan.MoznaSparowac)) return false;
        if (obslugaWalk) return true;
        miejscaWalk = FindObjectsByType<BraxObozMiejsceWalki>(FindObjectsSortMode.None);
        niedostepnyRing = null;
        Array.Sort(miejscaWalk, (a, b) => string.CompareOrdinal(a.nazwa, b.nazwa));
        dzienWalk = BraxObozPlan.Dzien; edycjaWalk = BraxObozPlan.Oboz; kolejkaZa = 0f; obslugaWalk = true;
        return true;
    }
    public void ZatrzymajWalkiDnia()
    {
        obslugaWalk = false;
        for (int i = walkiNpc.Count - 1; i >= 0; i--) OddajWalke(walkiNpc[i]);
        walkiNpc.Clear();
        for (int i = 0; i < oczekujaNaWalke.Length; i++) OddajOczekiwanie(i);
    }
    void Update()
    {
        if (!obslugaWalk || !walka || !walka.gracz || walka.gracz.Paused || BraxEkranStartowy.Czeka) return;
        if (dzienWalk != BraxObozPlan.Dzien || edycjaWalk != BraxObozPlan.Oboz || ScenaDnia)
        { ZatrzymajWalkiDnia(); return; }
        float dt = Mathf.Min(Time.deltaTime, .15f);
        for (int i = walkiNpc.Count - 1; i >= 0; i--)
        {
            var bout = walkiNpc[i];
            if (KrokWalki(bout, dt)) continue;
            if (bout.Stan == StanWalki.Dojscie) ZglosBrakDojscia(bout);
            OddajWalke(bout); walkiNpc.RemoveAt(i);
        }
        for (int i = 0; i < T.N; i++) if (oczekujaNaWalke[i])
            PodejdzDoBiegu(i, oczekiwanieWalk[i], patrzaNaRing[i], dt);
        kolejkaZa -= dt;
        if (kolejkaZa > 0f) return;
        kolejkaZa = 1f;
        if (BraxObozPlan.DzienTurniejowy)
        {
            if (walkiNpc.Count > 0 || walka.Aktywna) return;
            foreach (var mecz in T.PozostaleWalki(dzienWalk))
            {
                if (!BraxObozPlan.MoznaWalke(mecz)) continue;
                if (mecz.zawodnikA == T.zawodnik || mecz.zawodnikB == T.zawodnik) { UstawTurniej(); break; }
                var arena = WolneMiejsceWalki(true);
                if (arena) ZacznijWalkeNpc(mecz.zawodnikA, mecz.zawodnikB, arena, 0, mecz.id);
                break; // One ordered, observable queue on the main arena.
            }
        }
        else if (BraxObozPlan.MoznaSparowac)
        {
            UstawSparing();
            foreach (var para in T.PozostaleSparingi(dzienWalk))
            {
                if (para.zawodnikA == T.zawodnik || para.zawodnikB == T.zawodnik ||
                    T.SparingiDzis(para.zawodnikA, dzienWalk) != para.numer || T.SparingiDzis(para.zawodnikB, dzienWalk) != para.numer) continue;
                var ring = WolneMiejsceWalki(false);
                if (!ring) break;
                ZacznijWalkeNpc(para.zawodnikA, para.zawodnikB, ring, para.numer, -1);
            }
        }
        PrzygotujOczekiwanie();
    }
    void ZglosBrakDojscia(WalkaObozu bout)
    {
        if (!bout.Miejsce) return;
        niedostepnyRing = bout.Miejsce;
        sprobojPonownie = Time.time + 12f;
        Debug.LogWarning($"OBOZ_DOJSCIE niedostępne={bout.Miejsce.nazwa} para={bout.ZawodnikA},{bout.ZawodnikB} odcinki={bout.etapDojscia[0]},{bout.etapDojscia[1]}");
    }
    BraxObozMiejsceWalki RingGracza()
    {
        if (miejscaWalk == null) return null;
        foreach (var m in miejscaWalk) if (m && m.turniejowa == BraxObozPlan.DzienTurniejowy) return m;
        return null;
    }
    BraxObozMiejsceWalki WolneMiejsceWalki(bool turniej)
    {
        if (miejscaWalk == null) return null;
        var zarezerwowany = !turniej && BraxObozPlan.SparingiDzis < 2 ? RingGracza() : null;
        foreach (var m in miejscaWalk)
            if (m && m.turniejowa == turniej && m != zarezerwowany &&
                (turniej || m != niedostepnyRing || Time.time >= sprobojPonownie) &&
                m != walka.MiejsceTeraz && !MiejsceZajetePrzezNpc(m)) return m;
        return null;
    }
    public bool KolejGracza(BraxObozMiejsceWalki m)
    {
        if (!m || MiejsceZajetePrzezNpc(m)) return false;
        if (!BraxObozPlan.DzienTurniejowy) return BraxObozPlan.MoznaSparowac && BraxObozPlan.NastepnySparing >= 0 && !ZawodnikWalczy(BraxObozPlan.NastepnySparing);
        if (!m.turniejowa) return false;
        foreach (var mecz in T.PozostaleWalki(BraxObozPlan.Dzien))
            if (BraxObozPlan.MoznaWalke(mecz)) return mecz.zawodnikA == T.zawodnik || mecz.zawodnikB == T.zawodnik;
        return false;
    }
    public bool UstawSparing()
    {
        int next = BraxObozPlan.NastepnySparing;
        if (wRingu || !BraxObozPlan.MoznaSparowac || next < 0 || ZawodnikWalczy(next) || ZawodnikWalczy(T.partner)) return false;
        OddajOczekiwanie(next);
        if (T.partner == next) return true;
        PrzygotujPartneraDoInterakcji(); ZachowajPozycje(next); ZwolnijZajecia(rywal); ZwolnijZajecia(next);
        T.partner = next; Obsada(true); BraxObozPlan.ZapiszTeraz(); return true;
    }
    void OddajOczekiwanie(int i)
    {
        if (i < 0 || i >= oczekujaNaWalke.Length || !oczekujaNaWalke[i]) return;
        oczekujaNaWalke[i] = false; OddajPoBiegu(i);
    }
    void PrzygotujOczekiwanie()
    {
        var m = RingGracza(); if (!m) return;
        for (int i = 0; i < T.N; i++)
        {
            if (i == T.zawodnik || i == T.partner || ZawodnikWalczy(i) || oczekujaNaWalke[i] || ZawodyPrzejely(i)) continue;
            // Fixed distinct spectator marks leave the central entry aisle clear.
            float bok = i % 2 == 0 ? -1f : 1f;
            var p = m.transform.position + m.transform.right * bok * (m.obszar.x + 1.8f * K) + m.transform.forward * ((i / 2 - 2) * 1.2f * K);
            // Spectators stand at the foot of the stairs. Wolne rejects
            // targets more than 35 cm above the floor, including mat level.
            if (m.wejscie && m.wejscie.przed) p.y = m.wejscie.przed.position.y;
            if (!Wolne(ref p) || !ZajmijDoBiegu(i, out var actor, out var motion, true)) continue;
            if (!DrogaDoBiegu(i, p)) { OddajPoBiegu(i); continue; }
            oczekiwanieWalk[i] = p; patrzaNaRing[i] = Quaternion.LookRotation(Vector3.ProjectOnPlane(m.transform.position - p, Vector3.up));
            oczekujaNaWalke[i] = true;
        }
    }
    bool ZacznijWalkeNpc(int a, int b, BraxObozMiejsceWalki m, int numer, int id)
    {
        if (wRingu && (a == T.partner || b == T.partner)) return false;
        if (a == T.zawodnik || b == T.zawodnik || ZawodnikWalczy(a) || ZawodnikWalczy(b) || MiejsceZajetePrzezNpc(m)) return false;
        OddajOczekiwanie(a); OddajOczekiwanie(b);
        if (!ZajmijDoBiegu(a, out var actorA, out var ruchA, true)) return false;
        if (!ZajmijDoBiegu(b, out var actorB, out var ruchB, true)) { OddajPoBiegu(a); return false; }
        var w = new WalkaObozu { ZawodnikA = a, ZawodnikB = b, Dzien = dzienWalk, Numer = numer, Mecz = id, Miejsce = m };
        w.korzen = m.RamaWalki("OBÓZ · " + T.Imie(a) + " — " + T.Imie(b));
        for (int side = 0; side < 2; side++)
        {
            w.aktor[side] = new GameObject(side == 0 ? T.Imie(a) : T.Imie(b)).transform;
            w.aktor[side].SetParent(w.korzen, false); w.aktor[side].localPosition = new Vector3(side == 0 ? -.85f : .85f, 0f, 0f);
            w.start[side] = w.aktor[side].position;
            w.etapDojscia[side] = m.wejscie && m.wejscie.przed && m.wejscie.za ? 0 : 2;
        }
        if (!DrogaDoBiegu(a, CelDojsciaWalki(w, 0)) || !DrogaDoBiegu(b, CelDojsciaWalki(w, 1)))
        { ZglosBrakDojscia(w); OddajWalke(w); OstatniBladWalk = "BRAK DROGI DO " + m.nazwa + " · " + T.Imie(a) + " / " + T.Imie(b); kolejkaZa = 5f; Debug.LogWarning("OBÓZ · " + OstatniBladWalk + " · wynik nie został wpisany"); return false; }
        walkiNpc.Add(w); OstatniBladWalk = ""; return true;
    }
    Vector3 CelDojsciaWalki(WalkaObozu w, int side) => w.etapDojscia[side] == 0 ? w.Miejsce.wejscie.przed.position :
        w.etapDojscia[side] == 1 ? w.Miejsce.wejscie.za.position : w.start[side];
    bool KrokWalki(WalkaObozu w, float dt)
    {
        if (!w.Miejsce || !w.korzen) return false;
        if (w.Stan == StanWalki.Dojscie)
        {
            w.dojscie += dt;
            for (int i = 0; i < 2; i++)
            {
                int kto = i == 0 ? w.ZawodnikA : w.ZawodnikB;
                if (w.doszedl[i]) continue;
                if (w.etapDojscia[i] == 1 && w.Miejsce.wejscie)
                {
                    w.Miejsce.wejscie.PodtrzymajOtwarcie();
                    if (!w.Miejsce.wejscie.Otwarte) { RuchSceny(kto)?.Spoczynek(dt); continue; }
                }
                var q = w.korzen.rotation * Quaternion.Euler(0f, i == 0 ? 90f : -90f, 0f);
                if (PodejdzDoBiegu(kto, CelDojsciaWalki(w, i), q, dt))
                {
                    if (w.etapDojscia[i] < 2) { w.etapDojscia[i]++; if (!DrogaDoBiegu(kto, CelDojsciaWalki(w, i))) return false; }
                    else w.doszedl[i] = true;
                }
                if (BiegZablokowany(kto) && !DrogaDoBiegu(kto, CelDojsciaWalki(w, i))) return false;
            }
            if (!w.doszedl[0] || !w.doszedl[1])
            {
                if (w.dojscie < 120f) return true;
                OstatniBladWalk = "DOJŚCIE DO RINGU ZABLOKOWANE · " + T.Imie(w.ZawodnikA) + " / " + T.Imie(w.ZawodnikB);
                kolejkaZa = 5f; Debug.LogWarning("OBÓZ · " + OstatniBladWalk); return false;
            }
            for (int i = 0; i < 2; i++)
            {
                w.model[i] = ModelZawodnika(i == 0 ? w.ZawodnikA : w.ZawodnikB); if (!w.model[i]) return false;
                w.rodzic[i] = w.model[i].parent; w.lokalna[i] = w.model[i].localPosition; w.obrot[i] = w.model[i].localRotation; w.skala[i] = w.model[i].localScale;
                w.model[i].SetParent(w.aktor[i], false); w.model[i].localPosition = Vector3.zero; w.model[i].localRotation = Quaternion.identity; w.model[i].localScale = Vector3.one;
            }
            return RundaNpc(w);
        }
        if (w.Stan == StanWalki.Wynik) { w.przerwa -= dt; w.pojedynek.ShowResult(dt); return w.przerwa > 0f; }
        if (w.Stan == StanWalki.Przerwa)
        {
            w.pojedynek.ShowResult(dt); w.przerwa -= dt;
            if (w.przerwa > 0f) return true;
            if (KoniecMeczuNpc(w))
            {
                int zwyciezca = w.wygraneA == w.wygraneB ? -1 : w.wygraneA > w.wygraneB ? 0 : 1;
                w.zapisano = w.Mecz < 0 ? BraxObozPlan.ZapiszSparing(w.ZawodnikA, w.ZawodnikB, w.Dzien, w.Numer, zwyciezca, w.wygraneA, w.wygraneB) : BraxObozPlan.ZapiszWalke(w.Mecz, w.wygraneA, w.wygraneB);
                if (!w.zapisano) Debug.LogWarning("OBÓZ · wynik walki odrzucony przez plan: " + T.Imie(w.ZawodnikA) + " / " + T.Imie(w.ZawodnikB));
                if (Rozmowy) Rozmowy.WynikWalki(w.ZawodnikA, w.ZawodnikB, zwyciezca);
                w.Stan = StanWalki.Wynik; w.przerwa = 3f; return true;
            }
            w.runda++; return RundaNpc(w);
        }
        if (w.odliczanie > 0f) { w.odliczanie -= dt; w.pojedynek.Step(dt); return true; }
        for (int i = 0; i < 2; i++) BraxObozAiWalki.Krok(w.pojedynek, i, i == 0 ? w.ZawodnikA : w.ZawodnikB, w.ai[i], dt, w.Mecz >= 0);
        // Same sampling policy as player vs. AI. Contact and paired
        // moves keep the original 90 Hz substeps for both skeletons.
        bool exchange = w.pojedynek.InPair || w.pojedynek[0].Attack != null || w.pojedynek[1].Attack != null;
        int steps = exchange ? Mathf.Max(1, Mathf.CeilToInt(dt * 90f)) : 1;
        for (int j = 0; j < steps; j++) { w.pojedynek.Step(dt / steps); if (w.pojedynek.Knockout) break; }
        for (int i = 0; i < 2; i++) UstawDoBiegu(i == 0 ? w.ZawodnikA : w.ZawodnikB, w.aktor[i].position, w.aktor[i].rotation);
        w.pozostalo -= dt;
        if (w.pozostalo > 0f && !w.pojedynek.Knockout) return true;
        int won = w.pojedynek[0].Hp == w.pojedynek[1].Hp ? -1 : w.pojedynek[0].Hp > w.pojedynek[1].Hp ? 0 : 1;
        if (won == 0) w.wygraneA++; else if (won == 1) w.wygraneB++;
        bool koniec = KoniecMeczuNpc(w);
        int wynik = koniec ? w.wygraneA == w.wygraneB ? -1 : w.wygraneA > w.wygraneB ? 0 : 1 : won;
        w.przerwa = w.pojedynek.EndRound(wynik, koniec); w.Stan = StanWalki.Przerwa; return true;
    }
    bool KoniecMeczuNpc(WalkaObozu w) => (w.wygraneA >= 2 || w.wygraneB >= 2 || w.runda >= 3) &&
        !(w.Mecz >= 0 && w.Dzien == 7 && T.formatTurnieju == 2 && w.wygraneA == w.wygraneB);
    bool RundaNpc(WalkaObozu w)
    {
        for (int i = 0; i < 2; i++)
        {
            w.aktor[i].localPosition = new Vector3(i == 0 ? -.85f : .85f, 0f, 0f);
            w.aktor[i].localRotation = Quaternion.Euler(0f, i == 0 ? 90f : -90f, 0f); w.ai[i].Reset();
        }
        float granica = w.Miejsce.polowa / K - .30f;
        bool readyA = w.pojedynek != null && w.pojedynek.CombatStarted(0), readyB = w.pojedynek != null && w.pojedynek.CombatStarted(1);
        w.pojedynek = new BraxPojedynek3D(K, false, (side, metres) => RuchWalkiNpc(w, side, metres),
            (side, zone, blocked) => KontaktWalkiNpc(w, side, zone, blocked), -granica, granica, true,
            side => RuchSceny(side == 0 ? w.ZawodnikA : w.ZawodnikB)?.ZadanyCios());
        if (!w.pojedynek.Begin(dane[w.ZawodnikA], w.model[0], dane[w.ZawodnikB], w.model[1], 100f, readyA, readyB))
        { OstatniBladWalk = "BRAK KOŚCI LUB ANIMACJI WALKI · " + T.Imie(w.ZawodnikA) + " / " + T.Imie(w.ZawodnikB); kolejkaZa = 5f; Debug.LogError("OBÓZ · " + OstatniBladWalk); return false; }
        if (w.runda == 1 && Rozmowy) Rozmowy.PrzedWalka(w.ZawodnikA, w.ZawodnikB);
        w.odliczanie = 3f; w.pozostalo = 90f; w.Stan = StanWalki.Walka; return true;
    }
    void KontaktWalkiNpc(WalkaObozu w, int side, Duel.Zone zone, bool blocked)
    {
        int a = side == 0 ? w.ZawodnikA : w.ZawodnikB, b = side == 0 ? w.ZawodnikB : w.ZawodnikA;
        RuchSceny(a)?.ZadanyCios();
        // The duel already owns the hit animation; retain guard memory without
        // asking a second sampler to overwrite the same bones during contact.
        if (!blocked) RuchSceny(b)?.OtrzymajCios(zone == Duel.Zone.Head, false);
    }
    bool PrzeszkodaWalki(WalkaObozu w, Collider c)
    {
        if (!c) return false;
        return !c.transform.IsChildOf(w.korzen) && !c.transform.IsChildOf(Aktor(w.ZawodnikA)) && !c.transform.IsChildOf(Aktor(w.ZawodnikB));
    }
    void RuchWalkiNpc(WalkaObozu w, int side, float metres)
    {
        var actor = w.aktor[side]; float limit = w.Miejsce.polowa / K - .30f;
        var p = actor.position; var next = w.korzen.InverseTransformPoint(p + actor.forward * (metres * K));
        next.x = Mathf.Clamp(next.x, -limit, limit); next.y = next.z = 0f;
        float gap = Mathf.Min(.60f, Mathf.Abs(actor.localPosition.x - w.aktor[1 - side].localPosition.x));
        next.x = Duel.StopAtOpponent(w.pojedynek.FacingRight(side) ? 0 : 1, next.x, w.aktor[1 - side].localPosition.x, gap);
        Vector3 delta = w.korzen.TransformPoint(next) - p; float length = delta.magnitude; if (length < 1e-6f) return;
        float radius = .30f * K; Vector3 low = p + Vector3.up * (radius + .08f * K), high = p + Vector3.up * (1.55f * K - radius);
        int n = Physics.CapsuleCastNonAlloc(low, high, radius, delta.normalized, przeszkodyWalk, length, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore);
        if (n == przeszkodyWalk.Length) return;
        float allowed = length;
        for (int i = 0; i < n; i++) if (PrzeszkodaWalki(w, przeszkodyWalk[i].collider)) allowed = Mathf.Min(allowed, Mathf.Max(0f, przeszkodyWalk[i].distance - .015f * K));
        var shift = delta.normalized * allowed;
        int overlap = Physics.OverlapCapsuleNonAlloc(low + shift, high + shift, radius * .98f, kolizjeWalk, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore);
        if (overlap == kolizjeWalk.Length) return;
        for (int i = 0; i < overlap; i++) if (PrzeszkodaWalki(w, kolizjeWalk[i])) return;
        actor.position += shift;
    }
    void OddajWalke(WalkaObozu w)
    {
        int[] ids = { w.ZawodnikA, w.ZawodnikB };
        for (int i = 0; i < 2; i++)
        {
            if (w.model[i] && w.rodzic[i])
            {
                UstawDoBiegu(ids[i], w.aktor[i].position, w.aktor[i].rotation);
                w.model[i].SetParent(w.rodzic[i], false); w.model[i].localPosition = w.lokalna[i]; w.model[i].localRotation = w.obrot[i]; w.model[i].localScale = w.skala[i];
            }
            OddajPoBiegu(ids[i]);
        }
        if (w.korzen) Destroy(w.korzen.gameObject);
    }
}

// Shared tactical controller: personality changes decisions, never the verdict.
internal static class BraxObozAiWalki
{
    internal sealed class Pamiec
    {
        internal float opoznienie, garda;
        internal bool widzialCios, niska;
        internal int wybor;
        internal readonly System.Random los = new System.Random();
        internal void Reset() { opoznienie = garda = 0f; widzialCios = niska = false; wybor = 0; }
    }
    static readonly Duel.Button[] Ciosy = { Duel.Button.P1, Duel.Button.P2, Duel.Button.K1, Duel.Button.K2, Duel.Button.P1, Duel.Button.P2 };
    internal static void Krok(BraxPojedynek3D duel, int side, int kto, Pamiec p, float dt, bool turniej)
    {
        var f = duel[side]; if (!f.Free || duel.InPair || duel.TakingExitStep(side)) return;
        var charakter = BraxObozCharaktery.Dla(kto); bool atak = duel[1 - side].Attack != null;
        p.opoznienie = Mathf.Max(0f, p.opoznienie - dt); p.garda = Mathf.Max(0f, p.garda - dt);
        if (atak && !p.widzialCios)
        {
            double reakcja = p.los.NextDouble();
            if (reakcja < charakter.ProgUniku) duel.Press(side, charakter.PreferujeUnik ? Duel.Button.Dodge : Duel.Button.Retreat);
            else if (reakcja < charakter.ProgGardy)
            { p.garda = charakter.CzasGardy; p.niska = p.los.NextDouble() < .3; }
        }
        p.widzialCios = atak;
        bool combo = f.Energy == 100 && charakter.LubiCombo;
        float desired = combo ? f.Style.Combo.Distance : f.Style.Attacks[p.wybor].Distance;
        float speed = charakter.TempoPodejscia;
        float step = Mathf.Clamp(duel.Gap - desired, -speed * dt, speed * dt);
        if (Mathf.Abs(duel.Gap - desired) < .04f) step = 0f;
        duel.Walk(side, step, false, p.garda > 0f, p.niska);
        if (p.garda > 0f || !f.Free || p.opoznienie > 0f || !duel[1 - side].Targetable || duel.Gap > desired + .10f) return;
        bool grab = f.Style.Throws.Length > 0 && !combo && duel.Gap <= .85f && p.los.NextDouble() < charakter.SzansaRzutu;
        _ = grab ? duel.Press(side, p.los.Next(2) == 0 ? Duel.Button.P1 : Duel.Button.P2, false, false, true) :
            combo ? duel.Press(side, Duel.Button.Combo) : duel.Press(side, Ciosy[p.wybor], p.wybor >= 4);
        p.wybor = p.los.NextDouble() < charakter.SzansaMocnegoCiosu ? 4 + p.los.Next(2) : p.los.Next(Ciosy.Length);
        p.opoznienie = charakter.OpoznienieAtaku(turniej);
    }
}
