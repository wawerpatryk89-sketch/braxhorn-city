using System;
using System.Threading.Tasks;
using Braxhorn.Arena;
using Braxhorn.Arena.Domain;
using UnityEngine;

/// <summary>
/// OBÓZ — NYXA Z GRY ARENA: partnerka do treningu i sparingów Braxa (właściciel 1.12: „masz stawić Braxa i jeszcze
/// jednego przeciwnika, z którym będę trenował sobie i robił sparingi” — wybór: Nyxa). Postać, PBR i 169 akcji
/// z eksportu Areny. Poza walką stoi przy swoim miejscu walki w postawie, obraca się do Braxa, gdy ten podchodzi;
/// rozmowa z nią (AKCJA) zaczyna trening, sparing albo turniej zależnie od planu dnia. W walce pozę prowadzi mecz Areny.
/// </summary>
public sealed class BraxObozNyxa : MonoBehaviour, IBraxInterakcja
{
    public const float K = 1.294f;
    public FighterDefinition postac;
    public FighterPosePlayer poza;
    public Transform ramka;               // ramka Areny: lokalne +X = przód Nyxy, skala K
    public BraxGymPlayer gracz;
    public BraxObozWalka walka;
    public BraxObozMiejsceWalki dom;      // tu walczy, gdy zaczepi się ją poza ringiem
    public float zasieg = 3.2f;

    public CombatConfiguration Konfiguracja { get; private set; }
    // 1.12 wieczór: TRENING NA ŁAPACH (BraxObozTarcze) — Nyxa stoi na macie stanowiska w gardzie i trzyma łapy.
    public bool NaLapach { get; private set; }
    public Transform DlonL { get; private set; }
    public Transform DlonP { get; private set; }
    Vector3 domPozycja; Quaternion domObrot; string jednorazowa; bool rucham;
    // 2.12.2026 (właściciel: „trener ma wołać zawodników, my musimy przybiegać, wykonywać polecenia, tam gdzie mówi mamy
    // iść”): Nyxa biegnie tam, gdzie trener każe (do niego, na worki, na matę tarcz, do ringu). Bieg = ruch RUN z Areny;
    // przeszkoda albo daleka droga poza kadrem = Nyxa pojawia się na miejscu, gdy gracz na nią nie patrzy.
    Vector3 celDrogi, celPatrz; bool wDrodze, cien; float drogaOd, zablokowana, cienCo;
    public bool WDrodze => wDrodze;
    public bool NaMiejscu { get; private set; }
    public bool Gotowa => Konfiguracja != null && poza;
    public bool Przejeta { get; private set; }

    readonly ActionClock zegar = new ActionClock();
    Task<CombatConfiguration> wczytywanie;
    double czas;
    string akcja;
    string campPadPose;
    float campPadSeconds;
    Vector3 campRigScale=Vector3.one;
    Renderer[] rendery; bool widoczna = true;
    // Wydajność (właściciel 1.12: „gra muli”): siatka Areny ma ogromne granice (nie znika poza kadrem), więc daleko od
    // Braxa Nyxa nie jest rysowana ani animowana. 70 jednostek ≈ 54 m — z dalszej odległości i tak jej nie widać za halą.
    public float zasiegRysowania = 70f;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    void Start()
    {
        if (!postac || !postac.configuration || !poza) { Debug.LogError("BRAXHORN_OBOZ_NYXA brak postaci z Areny"); return; }
        campRigScale=poza.transform.localScale;
        poza.Initialize(postac);
        var bajty = postac.configuration.bytes; var id = postac.baseId;
        wczytywanie = Task.Run(() => CombatConfiguration.Read(id, bajty));
    }

    void Update()
    {
        if (wczytywanie != null && wczytywanie.IsCompleted)
        {
            if (wczytywanie.IsFaulted) Debug.LogError("BRAXHORN_OBOZ_NYXA " + wczytywanie.Exception?.GetBaseException().Message);
            else { Konfiguracja = wczytywanie.Result; Debug.Log("BRAXHORN_OBOZ_NYXA gotowa: " + Konfiguracja.Actions.Count + " akcji Areny"); }
            wczytywanie = null;
        }
        if (!Gotowa || Przejeta || (gracz && gracz.Paused)) { Widoczna(true); return; }
        float dt = Mathf.Min(Time.deltaTime, .1f);
        if (NaLapach) { PozaNaLapach(dt); return; }
        if (wDrodze) { Droga(dt); return; }
        if (cien) { Cien(dt); return; }
        bool blisko = false;
        if (gracz)
        {
            var d = gracz.transform.position - transform.position; d.y = 0f;
            bool wZasiegu = d.sqrMagnitude < zasiegRysowania * zasiegRysowania;
            Widoczna(wZasiegu);
            if (!wZasiegu) return;
            blisko = d.sqrMagnitude < 64f;
            if (blisko && d.sqrMagnitude > .04f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-dt * 4f));
        }
        string cel = blisko || !Konfiguracja.Has("PREFIGHT_IDLE") ? "IDLE" : "PREFIGHT_IDLE";
        if (akcja != cel) { akcja = cel; var a = Konfiguracja[cel]; zegar.Start(a, a.StartFrame); }
        zegar.Advance(dt * 1000.0, f => CombatRules.ActionSpeed, f => true, true);
        czas += dt;
        var c = zegar.Action;
        poza.Sample(c.Id, zegar.PoseSeconds, czas, (float)c.TransitionMs / 1000f);
        poza.transform.localPosition = ObozArenaWidok.Przesuniecie(c, zegar.Frame, 1);
        poza.transform.localRotation = Quaternion.identity;
        poza.transform.localScale = Vector3.one * (float)c.Scale;
    }

    // ---------------- polecenia trenera: bieg na miejsce, trening w cieniu ----------------
    /// <summary>Nyxa biegnie na wskazane miejsce i staje przodem do punktu `patrz`. Po dojściu: cien = trening w cieniu.</summary>
    public bool Idz(Vector3 cel, Vector3 patrz, bool potemCien = false)
    {
        if (!Gotowa || Przejeta || NaLapach) return false;
        celDrogi = cel; celPatrz = patrz; wDrodze = true; cien = potemCien; NaMiejscu = false;
        drogaOd = Time.time; zablokowana = 0f; akcja = null; jednorazowa = null; Widoczna(true);
        return true;
    }

    public void Stoj() { wDrodze = false; cien = false; akcja = null; jednorazowa = null; }

    /// <summary>Ustawienie na miejscu bez biegu (zbiórka przy trenerze na starcie obozu), przodem do punktu `patrz`.</summary>
    public bool Postaw(Vector3 miejsce, Vector3 patrz)
    {
        if (Przejeta || NaLapach) return false;
        wDrodze = false; cien = false; NaMiejscu = true; akcja = null; jednorazowa = null;
        transform.position = NaGruncie(miejsce);
        var p = patrz - transform.position; p.y = 0f;
        if (p.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(p);
        return true;
    }

    // 2.12 noc (film IMG_3339): bieg 3 m/s z klipem w tempie 1.1 (klip „Bieg” Nyxy ma 6,2 m/s) = stopy młóciły w miejscu.
    // Teraz tempo klipu = prędkość / naturalna prędkość klipu (próbki korzenia z Areny), jak u Braxa — stopy bez ślizgania.
    // Bieg 4 m/s (Brax biega do 4,2 m/s — nadąża za nią), chód krokiem przygodowym (ADVENTURE_WALK), nie bokserskim.
    public const float BiegMs = 4.0f, ChodMs = 1.35f;
    // Znika w drodze (pojawia się na miejscu) tylko poza kadrem i daleko od Braxa — przy Braxie zawsze biegnie widocznie.
    public const float ZnikaDalejNiz = 30f;
    float naturalnyBieg = -1f, naturalnyChod = -1f;

    void Naturalne()
    {
        if (naturalnyBieg > 0f) return;
        naturalnyBieg = Konfiguracja.Has("ENTRY_RUN") ? ObozArenaWidok.PredkoscNaturalna(Konfiguracja["ENTRY_RUN"], 4.6f) : 4.6f;
        naturalnyChod = Konfiguracja.Has("ADVENTURE_WALK") ? ObozArenaWidok.PredkoscNaturalna(Konfiguracja["ADVENTURE_WALK"], 1.35f) : 1.35f;
    }

    bool DalekoOdBraxa(float metry)
    {
        if (!gracz) return true;
        var d = gracz.transform.position - transform.position; d.y = 0f;
        return d.sqrMagnitude > metry * K * metry * K;
    }

    void Droga(float dt)
    {
        Naturalne();
        Vector3 d = celDrogi - transform.position; d.y = 0f;
        float dl = d.magnitude;
        if (dl < .35f * K) { Dojdz(); return; }
        // zablokowana albo daleko od Braxa, a gracz nie patrzy — pojawia się na miejscu (bez przenikania przez ściany)
        if (!Widac() && (zablokowana > .4f || Time.time - drogaOd > 25f || dl > 7f * K && DalekoOdBraxa(ZnikaDalejNiz))) { Dojdz(); return; }
        Vector3 kier = d / dl;
        float vm = dl > 1.6f * K ? BiegMs : ChodMs, v = vm * K;
        float krok = Mathf.Min(dl, v * dt);
        var start = transform.position + Vector3.up * (.9f * K);
        if (Physics.SphereCast(start, .26f * K, kier, out RaycastHit h, krok + .25f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
        {
            zablokowana += dt;
            // spróbuj obejść bokiem
            var bok = Quaternion.Euler(0f, zablokowana % 1.2f < .6f ? 50f : -50f, 0f) * kier;
            if (!Physics.SphereCast(start, .26f * K, bok, out h, krok + .25f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            { transform.position += bok * krok; kier = bok; }
        }
        else { zablokowana = Mathf.Max(0f, zablokowana - dt); transform.position += kier * krok; }
        transform.position = NaGruncie(transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(kier), 1f - Mathf.Exp(-dt * 10f));
        bool bieg = vm > 2f;
        string cel = bieg ? (Konfiguracja.Has("ENTRY_RUN") ? "ENTRY_RUN" : Konfiguracja.Has("RUN") ? "RUN" : "IDLE")
            : Konfiguracja.Has("ADVENTURE_WALK") ? "ADVENTURE_WALK" : Konfiguracja.Has("WALK_FORWARD") ? "WALK_FORWARD" : "IDLE";
        float tempo = cel == "ENTRY_RUN" || cel == "RUN" ? vm / naturalnyBieg : cel == "ADVENTURE_WALK" ? vm / naturalnyChod : (float)CombatRules.ActionSpeed;
        Graj(cel, dt, false, Mathf.Clamp(tempo, .5f, 1.6f));
    }

    void Dojdz()
    {
        wDrodze = false; NaMiejscu = true; akcja = null;
        transform.position = NaGruncie(celDrogi);
        var p = celPatrz - transform.position; p.y = 0f;
        if (p.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(p);
        cienCo = Time.time + 1.2f;
    }

    /// Trening w cieniu przy workach: garda z Areny i co chwilę cios/kopnięcie w powietrze, z dala od worka (bez dotyku).
    void Cien(float dt)
    {
        if (jednorazowa == null && Time.time >= cienCo)
        {
            string[] ciosy = { "LIGHT_PUNCH", "DOUBLE_PUNCH", "LIGHT_KICK", "HOOK", "LIGHT_PUNCH", "TEEP" };
            var c = ciosy[UnityEngine.Random.Range(0, ciosy.Length)];
            if (Konfiguracja.Has(c)) jednorazowa = c;
            cienCo = Time.time + UnityEngine.Random.Range(1.6f, 3.2f);
        }
        Graj(jednorazowa ?? (Konfiguracja.Has("PREFIGHT_IDLE") ? "PREFIGHT_IDLE" : "IDLE"), dt, jednorazowa != null);
    }

    void Graj(string cel, float dt, bool cios, float tempo = -1f)
    {
        if (akcja != cel) { akcja = cel; var a = Konfiguracja[cel]; zegar.Start(a, a.StartFrame); rucham = cios; }
        double t = tempo > 0f ? tempo : CombatRules.ActionSpeed;
        zegar.Advance(dt * 1000.0, f => rucham ? CombatRules.ActionTempo(Konfiguracja.Character, zegar.Action, f) : t, f => true, !rucham);
        if (rucham && zegar.Finished) { jednorazowa = null; rucham = false; akcja = null; }
        czas += dt;
        var c = zegar.Action;
        poza.Sample(c.Id, zegar.PoseSeconds, czas, (float)c.TransitionMs / 1000f);
        poza.transform.localPosition = Vector3.zero;          // w miejscu: ruch prowadzi obóz, nie przesunięcie z Areny
        poza.transform.localRotation = Quaternion.identity;
        poza.transform.localScale = Vector3.one * (float)c.Scale;
    }

    static Vector3 NaGruncie(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * (1.2f * K), Vector3.down, out RaycastHit g, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            p.y = g.point.y + .004f * K;
        return p;
    }

    bool Widac()
    {
        var kam = Camera.main;
        if (!kam) return false;
        var v = kam.WorldToViewportPoint(transform.position + Vector3.up * (1f * K));
        return v.z > 0f && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f && v.z < 45f * K;
    }

    // ---------------- trening na łapach ----------------
    /// <summary>Nyxa przechodzi na matę stanowiska (pozycja, przodem do Braxa) i staje w gardzie z łapami.</summary>
    public bool Lapy(Vector3 pozycja, Vector3 doBraxa)
    {
        if (!Gotowa || Przejeta || NaLapach) return false;
        wDrodze = false; cien = false;
        domPozycja = transform.position; domObrot = transform.rotation;
        transform.position = pozycja; doBraxa.y = 0f;
        if (doBraxa.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(doBraxa);
        if (!DlonL) DlonL = Znajdz("mixamorigLeftHand"); if (!DlonP) DlonP = Znajdz("mixamorigRightHand");
        NaLapach = true; Widoczna(true); akcja = null; jednorazowa = null;
        campPadPose=null; campPadSeconds=0f;
        PozaNaLapach(0f);
        return true;
    }

    /// <summary>Koniec treningu: Nyxa wraca na swoje miejsce przy ringu.</summary>
    public void KoniecLap()
    {
        if (!NaLapach) return;
        KroczyZTarczami = false; NaLapach = false; transform.position = domPozycja; transform.rotation = domObrot; akcja = null; jednorazowa = null;
        campPadPose=null; campPadSeconds=0f;
    }

    /// <summary>Jednorazowy ruch Areny (np. zamach łapą przy „DÓŁ”), potem z powrotem garda.</summary>
    public void Zagraj(string id) { if (NaLapach && Konfiguracja != null && Konfiguracja.Has(id)) jednorazowa = id; }

    public bool KroczyZTarczami { get; set; }
    void PozaNaLapach(float dt)
    {
        // Original clips only; the Camp owns the pad stance and follow timing.
        // Reapply a fresh base pose every frame before the pad IK, so arm
        // corrections never accumulate from the previous frame.
        string cel = jednorazowa ?? (KroczyZTarczami && postac.FindAction("ADVENTURE_WALK") != null
            ? "ADVENTURE_WALK" : postac.FindAction("IDLE") != null ? "IDLE" : "PREFIGHT_IDLE");
        var data=postac.FindAction(cel);
        if(data==null || !data.clip || data.clip.length<=0f)return;
        if(campPadPose!=cel){campPadPose=cel;campPadSeconds=0f;}
        if(jednorazowa!=null)
        {
            campPadSeconds=Mathf.Min(data.clip.length,campPadSeconds+dt);
            if(campPadSeconds>=data.clip.length)jednorazowa=null;
        }
        else if(cel=="ADVENTURE_WALK")campPadSeconds=(campPadSeconds+dt)%data.clip.length;
        else campPadSeconds=0f;
        data.clip.SampleAnimation(poza.gameObject,campPadSeconds);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=Quaternion.identity;
        poza.transform.localScale=campRigScale;
    }

    /// <summary>Tarcze (1.12 noc): pozycja Nyxy na macie prowadzona przez scenę treningu (krok bliżej przy haku).</summary>
    public void UstawNaMacie(Vector3 pozycja, Quaternion obrot) { if (NaLapach) { transform.position = pozycja; transform.rotation = obrot; } }

    readonly System.Collections.Generic.Dictionary<string, Transform> kosci = new System.Collections.Generic.Dictionary<string, Transform>();
    /// <summary>Kość szkieletu Areny po nazwie (np. „mixamorigLeftForeArm”) — do IK rąk z tarczami.</summary>
    public Transform Kosc(string nazwa)
    {
        if (!kosci.TryGetValue(nazwa, out var t) || !t) kosci[nazwa] = t = Znajdz(nazwa);
        return t;
    }

    Transform Znajdz(string nazwa)
    {
        if (!poza) return null;
        foreach (var t in poza.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
        return null;
    }

    void Widoczna(bool v)
    {
        if (v == widoczna) return;
        widoczna = v;
        if (rendery == null && poza) rendery = poza.GetComponentsInChildren<Renderer>(true);
        if (rendery != null) foreach (var r in rendery) if (r) r.enabled = v;
    }

    // Walka przejmuje szkielet (dziecko aktora meczu) i oddaje go po wyjściu.
    public void Przejmij(Transform aktor)
    {
        Przejeta = true; wDrodze = false; cien = false;
        poza.transform.SetParent(aktor, false);
        poza.transform.localPosition = Vector3.zero; poza.transform.localRotation = Quaternion.identity; poza.transform.localScale = Vector3.one;
    }

    public void Oddaj()
    {
        if (poza) poza.transform.SetParent(ramka, false);
        Przejeta = false; akcja = null;
    }

    public string Kontekst(Vector3 p)
    {
        if (!Gotowa || Przejeta || NaLapach || !walka || walka.Aktywna || !gracz || !gracz.ready || gracz.Paused || BraxMinigra.Trwa) return "";
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > zasieg * zasieg) return "";
        return walka.Napis(dom);
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        return walka.Rozpocznij(dom, walka.RodzajDla(dom));
    }
}
