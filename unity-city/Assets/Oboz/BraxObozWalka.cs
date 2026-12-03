using System;
using Braxhorn.Arena;
using Braxhorn.Arena.Domain;
using UnityEngine;

/// <summary>
/// OBÓZ — WALKA BRAXA Z NYXĄ: TRENING, SPARING, TURNIEJ. To jest mecz Areny 1:1 — ArenaMatch (rundy, ciosy, bloki,
/// uniki, chwyty, combo, energia, nokdauny, wstawanie) i CpuOpponent (siedem trybów treningu Areny i sparing), te same
/// klasy co w grze Arena, bez przerabiania. Obóz daje tylko miejsce (ring / arena), kamerę z boku i przyciski.
///  • TRENING: zdrowie nie spada do zera, energia pełna; tryby jak w Arenie: RUCH I DYSTANS, POWTARZANIE CIOSU,
///    ĆWICZENIE KONTRY, ĆWICZENIE CHWYTÓW, NIERUCHOMY CEL, OBRONA, SPARING (lekki). Plan dnia liczy trafienia i obrony.
///  • SPARING (dzień 2, 4, 6): walka na rundy do końca; Nyxa coraz trudniejsza (ŁATWY → ŚREDNI → TRUDNY).
///  • TURNIEJ (dzień 7, arena turniejowa): finał z Nyxą, TRUDNY; zdrowie Braxa na start = forma z obozu (60–100).
/// Przyciski jak w Arenie (BraxObozPrzyciski): ◀ ▶ (dwa razy szybko wstecz = odskok), BIEG, GARDA, DÓŁ, CHWYT, UNIK,
/// P1 P2 K1 K2, COMBO, ENERGIA. Klawiatura w edytorze: A/D, Ctrl, S, Shift, G, J K U I L O P — jak Arena.
/// </summary>
public sealed class BraxObozWalka : MonoBehaviour
{
    public const float K = 1.294f;
    public enum Rodzaj { Trening, Sparing, Turniej }
    static readonly TrainingBehavior[] Tryby = { TrainingBehavior.Move, TrainingBehavior.Repeat, TrainingBehavior.Counter, TrainingBehavior.Grab, TrainingBehavior.Bag, TrainingBehavior.Block, TrainingBehavior.Spar };
    static readonly string[] NazwyTrybow = { "RUCH I DYSTANS", "POWTARZANIE CIOSU", "ĆWICZENIE KONTRY", "ĆWICZENIE CHWYTÓW", "NIERUCHOMY CEL", "OBRONA", "SPARING LEKKI" };

    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    public BraxObozNyxa nyxa;

    public static bool Trwa { get; private set; }
    /// <summary>Koniec walki z wynikiem: rodzaj, zwycięzca (0 = Brax, 1 = Nyxa, −1 = remis). Słucha tego trener obozu.</summary>
    public static event System.Action<Rodzaj, int> Koniec;
    /// <summary>Start walki (miejsce, rodzaj) — trener wchodzi do ringu jako sędzia (właściciel 2.12.2026).</summary>
    public static event System.Action<BraxObozMiejsceWalki, Rodzaj> Startuje;
    public BraxObozMiejsceWalki MiejsceTeraz => mecz != null ? miejsce : null;
    /// <summary>Środek między zawodnikami (świat) — sędzia patrzy na parę.</summary>
    public Vector3 SrodekPary
    {
        get
        {
            if (aktor[0] && aktor[1]) return (aktor[0].position + aktor[1].position) * .5f;
            return miejsce ? miejsce.transform.position : transform.position;
        }
    }
    public bool Aktywna => mecz != null;
    public bool WynikNaEkranie => wynik.Length > 0;
    public bool MaChwyty { get; private set; }
    public bool MaCombo { get; private set; }
    public bool MaEnergie { get; private set; }

    ArenaMatch mecz;
    Rodzaj rodzaj;
    BraxObozMiejsceWalki miejsce;
    Transform ramka;
    readonly Transform[] aktor = new Transform[2];
    readonly FighterPosePlayer[] poza = new FighterPosePlayer[2];
    readonly DirectionTap kierunek = new DirectionTap();
    readonly System.Random los = new System.Random();
    int tryb = 1, cios;
    string status = "", wynik = "";
    float statusDo;
    Vector3 kamPoz, kamCel; bool kamGotowa;
    Camera kameraWalki;
    BraxClaudeKamera helperKamery;
    float poprzedniaNear;
    bool helperBylWlaczony;
    readonly Transform[] glowy = new Transform[2];
    readonly Transform[][] kosciWalki = new Transform[2][];
    BraxLina[] linyWalki=Array.Empty<BraxLina>();
    float[] graniceLin=new float[2];
    AudioSource dzwiek; AudioClip uderzenie, blok;
    // prostokąty górnego paska (IMGUI)
    Rect rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec;

    void Awake()
    {
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.playOnAwake = false; dzwiek.spatialBlend = 0f; dzwiek.volume = .7f;
        uderzenie = Klip("Walka: trafienie", 70f, 55f, 1.5f); blok = Klip("Walka: blok", 140f, 80f, .7f);
    }

    static AudioClip Klip(string nazwa, float ton, float zanik, float szum)
    {
        const int rate = 22050; var d = new float[rate / 5]; var r = new System.Random(nazwa.Length * 31); float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * .25f;
            d[i] = Mathf.Clamp((lp * Mathf.Exp(-t * zanik) * szum + Mathf.Sin(2f * Mathf.PI * (ton - ton * .6f * t) * t) * Mathf.Exp(-t * 18f)) * .75f, -1f, 1f);
        }
        var c = AudioClip.Create(nazwa, d.Length, 1, rate, false); c.SetData(d, 0); return c;
    }

    // ---------------- co i gdzie ----------------
    public Rodzaj RodzajDla(BraxObozMiejsceWalki m)
    {
        if (BraxObozPlan.DzienTurniejowy && !BraxObozPlan.TurniejRozegrany && m && m.turniejowa) return Rodzaj.Turniej;
        if (BraxObozPlan.DzienSparingu && !BraxObozPlan.Zrobione(BraxObozPlan.Zadanie.Sparing)) return Rodzaj.Sparing;
        return Rodzaj.Trening;
    }

    public string Napis(BraxObozMiejsceWalki m)
    {
        if (!m) return "";
        switch (RodzajDla(m))
        {
            case Rodzaj.Turniej: return "TURNIEJ · FINAŁ Z NYXĄ";
            case Rodzaj.Sparing: return "SPARING Z NYXĄ · " + m.nazwa;
            default: return "TRENING Z NYXĄ · " + m.nazwa;
        }
    }

    public bool Rozpocznij(BraxObozMiejsceWalki m, Rodzaj r)
    {
        if (Aktywna || !m || !gracz || !brax || !nyxa || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa) return false;
        if (!brax.Gotowy || !nyxa.Gotowa) { BraxSport.Pokaz("BRAX I NYXA JESZCZE SIĘ WCZYTUJĄ", 2.5f); return true; }
        if (r != Rodzaj.Turniej && !BraxStatystyki.MaEnergie())
        { BraxSport.Pokaz("ZA MAŁO ENERGII NA " + (r == Rodzaj.Sparing ? "SPARING" : "TRENING") + " · ŚPIJ W DOMKU", 3f); return true; }
        if (r == Rodzaj.Turniej && BraxObozPlan.TurniejRozegrany) r = Rodzaj.Trening;
        miejsce = m; rodzaj = r;
        ramka = new GameObject("Walka Areny — " + m.nazwa).transform;
        ramka.SetParent(m.transform, false); ramka.localPosition = Vector3.zero; ramka.localRotation = Quaternion.identity;
        ramka.localScale = Vector3.one * K / Mathf.Max(.001f, m.transform.lossyScale.x);
        for (int i = 0; i < 2; i++) { aktor[i] = new GameObject(i == 0 ? "BRAX" : "NYXA").transform; aktor[i].SetParent(ramka, false); }
        brax.WRingu = true;
        poza[0] = brax.poza; poza[0].transform.SetParent(aktor[0], false);
        poza[0].transform.localPosition = Vector3.zero; poza[0].transform.localRotation = Quaternion.identity; poza[0].transform.localScale = Vector3.one;
        nyxa.Przejmij(aktor[1]); poza[1] = nyxa.poza;
        var c = brax.Konfiguracja;
        MaChwyty = ObozArenaWidok.MaChwyty(c); MaCombo = ObozArenaWidok.MaCombo(c); MaEnergie = c.Has("ENERGY_SPECIAL");
        // Gracz (kapsuła, kamera, dźwięk) stoi na środku ringu — świat wokół doczytuje się jak przy chodzeniu.
        gracz.TravelTo(m.transform.position + Vector3.up * .05f, m.transform.eulerAngles.y);
        if (r != Rodzaj.Turniej) BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
        Trwa = true; kamGotowa = false; wynik = "";
        PrzejmijKamereWalki();
        NowyMecz();
        Pokaz(); // first visible frame already has both fighters in their correct places
        Debug.Log("BRAXHORN_OBOZ_WALKA start " + r + " · " + m.nazwa + " · szerokość " + mecz.Width.ToString("0") + " px");
        Startuje?.Invoke(m, r);
        return true;
    }

    void NowyMecz()
    {
        // Linia walki = użyteczna szerokość miejsca (lina ringu / ogrodzenie areny), w pikselach logicznych Areny.
        double metry = Math.Max(4.0, miejsce.polowa * 2.0 / K);
        double szer = Math.Max(640, Math.Min(1024, metry * .96 / ObozArenaWidok.Piksel));
        double hp = rodzaj == Rodzaj.Turniej ? Math.Max(1, Math.Min(100, BraxObozPlan.ZdrowieNaTurniej)) : 100;
        mecz = new ArenaMatch(brax.Konfiguracja, nyxa.Konfiguracja, () => los.NextDouble(), training: rodzaj == Rodzaj.Trening,
            singleRound: false, playerHp: hp, width: szer, height: 576, groundRatio: .81);
        var poziom = rodzaj == Rodzaj.Turniej ? CpuLevel.Hard : rodzaj == Rodzaj.Sparing
            ? (BraxObozPlan.Dzien <= 2 ? CpuLevel.Easy : BraxObozPlan.Dzien <= 4 ? CpuLevel.Normal : CpuLevel.Hard) : CpuLevel.Normal;
        mecz.UseCpu(1, poziom, rodzaj == Rodzaj.Trening ? Tryby[tryb] : TrainingBehavior.Spar, Drill);
        kierunek.Reset(); wynik = "";
        Status(rodzaj == Rodzaj.Trening ? "TRENING · " + NazwyTrybow[tryb] : rodzaj == Rodzaj.Sparing ? "SPARING · NYXA " + Poziom(poziom) : "TURNIEJ · FINAŁ · ZDROWIE " + hp.ToString("0"), 3f);
    }

    static string Poziom(CpuLevel l) => l == CpuLevel.Easy ? "ŁATWA" : l == CpuLevel.Hard ? "TRUDNA" : "ŚREDNIA";
    string[] Drille => ArenaMatch.BasicMoves(nyxa && nyxa.Konfiguracja != null ? nyxa.Konfiguracja.Character : "NYXA");
    string Drill { get { var m = Drille; return m.Length == 0 ? "LIGHT_PUNCH" : m[cios % m.Length]; } }

    public void Zakoncz()
    {
        OddajKamereWalki();
        if (!Aktywna) return;
        mecz = null; Trwa = false; wynik = "";
        if (brax) { brax.poza.transform.SetParent(brax.ramka, false); brax.PoWalce(); }
        if (nyxa) nyxa.Oddaj();
        if (ramka) Destroy(ramka.gameObject);
        ramka = null; aktor[0] = aktor[1] = null; poza[0] = poza[1] = null;
        if (gracz && miejsce)
        {
            // Wyjście przy krawędzi ringu, przodem do środka; kamera wraca za plecy.
            var p = miejsce.transform.position - miejsce.transform.forward * (miejsce.polowa * .6f) + Vector3.up * .05f;
            float yaw = miejsce.transform.eulerAngles.y + 180f;
            if (miejsce.nazwa == "ARENA 2 · HALA")
            {
                // 1.12: ring w hali ma liny z kolizją — po walce zawodnik schodzi na chodnik za schodami (nie zostaje
                // zamknięty w linach), przodem do ringu.
                p = miejsce.transform.position + miejsce.transform.forward * (miejsce.obszar.y + .6f * K);
                if (Physics.Raycast(p + Vector3.up * (.5f * K), Vector3.down, out var podloga, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
                    p = podloga.point;
                p += Vector3.up * .05f;
                yaw = miejsce.transform.eulerAngles.y;
            }
            gracz.TravelTo(p, yaw);
        }
        miejsce = null;
    }

    void OnDisable() { Zakoncz(); }

    // ---------------- wejście (przyciski obozu + klawiatura) ----------------
    public void Nacisniety(int b)
    {
        if (!Aktywna || mecz.Paused || wynik.Length > 0) return;
        switch (b)
        {
            case BraxObozPrzyciski.Lewo: Kierunek(-1); break;
            case BraxObozPrzyciski.Prawo: Kierunek(1); break;
            case BraxObozPrzyciski.P1: Wcisnij(FightButton.Punch); break;
            case BraxObozPrzyciski.P2: Wcisnij(FightButton.Heavy); break;
            case BraxObozPrzyciski.K1: Wcisnij(FightButton.Kick); break;
            case BraxObozPrzyciski.K2: Wcisnij(FightButton.HeavyKick); break;
            case BraxObozPrzyciski.Combo: Wcisnij(FightButton.Combo); break;
            case BraxObozPrzyciski.Energia: Wcisnij(FightButton.Energy); break;
            case BraxObozPrzyciski.Unik: Wcisnij(FightButton.Evade); break;
            case BraxObozPrzyciski.Chwyt: Wcisnij(FightButton.Grab); break;
        }
    }

    public void Puszczony(int b)
    {
        if (b == BraxObozPrzyciski.Lewo) kierunek.Release(-1);
        else if (b == BraxObozPrzyciski.Prawo) kierunek.Release(1);
    }

    void Wcisnij(FightButton b) { CzytajWejscie(); mecz.Press(0, b); }

    void Kierunek(int d)
    {
        if (mecz.Phase != MatchPhase.Fighting) { kierunek.Reset(); return; }
        if (kierunek.Press(d, Time.realtimeSinceStartupAsDouble * 1000.0, mecz.Player.Face)) mecz.Press(0, FightButton.Retreat);
    }

    void CzytajWejscie()
    {
        bool klaw = !Application.isMobilePlatform;
        if (klaw)
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Kierunek(-1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Kierunek(1);
            if (Input.GetKeyUp(KeyCode.A) || Input.GetKeyUp(KeyCode.LeftArrow)) kierunek.Release(-1);
            if (Input.GetKeyUp(KeyCode.D) || Input.GetKeyUp(KeyCode.RightArrow)) kierunek.Release(1);
        }
        bool prawo = BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Prawo) || klaw && (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow));
        bool lewo = BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Lewo) || klaw && (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow));
        var input = new FightInput((prawo ? 1 : 0) - (lewo ? 1 : 0),
            BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Garda) || klaw && Input.GetKey(KeyCode.LeftControl),
            BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Dol) || klaw && Input.GetKey(KeyCode.S),
            BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Bieg) || klaw && Input.GetKey(KeyCode.LeftShift) || kierunek.SprintHeld,
            BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Chwyt) || klaw && Input.GetKey(KeyCode.G));
        mecz.SetInput(0, input);
    }

    // ---------------- pętla ----------------
    void Update()
    {
        if (!Aktywna) return;
        if (!brax || !nyxa || !gracz) { Zakoncz(); return; }
        bool pauza = gracz.Paused || wynik.Length > 0;
        if (pauza != mecz.Paused) mecz.SetPaused(pauza);
        if (!pauza)
        {
            CzytajWejscie();
            if (!Application.isMobilePlatform)
            {
                var keys = new[] { KeyCode.J, KeyCode.K, KeyCode.U, KeyCode.I, KeyCode.L, KeyCode.Space, KeyCode.O, KeyCode.P };
                for (int i = 0; i < keys.Length; i++) if (Input.GetKeyDown(keys[i])) mecz.Press(0, (FightButton)i);
                if (Input.GetKeyDown(KeyCode.G)) mecz.Press(0, FightButton.Grab);
                if (Input.GetKeyDown(KeyCode.Escape)) { Zakoncz(); return; }
            }
            mecz.Advance(Math.Min(100.0, Time.unscaledDeltaTime * 1000.0));
        }
        Pokaz();
        Zdarzenia();
        if (mecz.Phase == MatchPhase.Complete && wynik.Length == 0) Wynik();
    }

    void Pokaz()
    {
        double swiat = ObozArenaWidok.Piksel / mecz.Scale;
        for (int i = 0; i < 2; i++)
        {
            var f = mecz.Presentation(i); var c = f.Action;
            poza[i].Sample(c.Id, f.Seconds, mecz.SimulationMs / 1000.0, mecz.HoldingContact ? 0f : (float)c.TransitionMs / 1000f);
            aktor[i].localScale = Vector3.one * (float)c.Scale;
            aktor[i].localRotation = Quaternion.Euler(0f, ObozArenaWidok.ObrotY(c, f.Face), 0f);
            aktor[i].localPosition = new Vector3((float)((f.X - mecz.Width / 2) * swiat), (float)(f.Height * swiat), 0f) + ObozArenaWidok.Przesuniecie(c, f.Frame, f.Face);
        }
        for (int i = 0; i < 2; i++)
        {
            var f = mecz.Fighter(i);
            poza[i].ApplyMovingGait(f.MovingGait, f.MovingGaitSeconds, f.MovingGaitWeight);
        }
        if (mecz.ClinchActive)
            for (int i = 0; i < 2; i++)
            {
                var self = mecz.Fighter(i); var other = mecz.Fighter(1 - i);
                var gap = Math.Abs(self.X - other.X) / mecz.Scale / self.Action.Scale * 3.25 / 640;
                poza[i].ApplyClinchContact(self.Action, other.Action, gap, self.Clock.PoseSeconds);
            }
        OgraniczDoRingu(swiat);
        foreach(var lina in linyWalki)if(lina)lina.NaciskZawodnikow(kosciWalki);
    }

    void OgraniczDoRingu(double swiat)
    {
        if(linyWalki.Length==0)return;
        // ArenaMatch bypasses CharacterController. Enforce the real inner rope
        // boundary against the animated torso as well as the logical arena limits.
        for(int i=0;i<2;i++)
        {
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            foreach(var bone in kosciWalki[i])
            {
                if(!bone || !(bone.name.Contains("Hips")||bone.name.Contains("Spine")||bone.name.Contains("Head")))continue;
                float x=ramka.InverseTransformPoint(bone.position).x;
                min=Mathf.Min(min,x-.16f);max=Mathf.Max(max,x+.16f);
            }
            if(float.IsInfinity(min))continue;
            float dx=Mathf.Max(0f,-graniceLin[0]-min)-Mathf.Max(0f,max-graniceLin[1]);
            if(Mathf.Abs(dx)<.0001f)continue;
            var f=mecz.Fighter(i);
            double corrected=Math.Max(0,Math.Min(mecz.Width,f.X+dx/swiat));
            float delta=(float)((corrected-f.X)*swiat);
            f.X=corrected;
            aktor[i].localPosition+=Vector3.right*delta;
        }
    }

    void Zdarzenia()
    {
        while (!mecz.Paused && mecz.TryDequeue(out var e))
        {
            switch (e.Kind)
            {
                case "three": Status("3", .9f); break;
                case "two": Status("2", .9f); break;
                case "one": Status("1", .9f); break;
                case "fight": Status("WALKA!", 1f); break;
                case "hit":
                case "slam":
                    dzwiek.pitch = e.Damage >= 12 ? .8f : 1f + (float)(los.NextDouble() * .1 - .05); dzwiek.PlayOneShot(uderzenie, e.Damage >= 12 ? 1f : .75f);
                    if (e.Actor == 0) { Status("TRAFIENIE · " + (e.Region == "head" ? "GŁOWA" : e.Region == "leg" ? "NOGI" : "KORPUS") + " · " + e.Damage.ToString("0"), 1.2f); if (rodzaj == Rodzaj.Trening) BraxObozPlan.Nyxa(true, false); }
                    else Status("NYXA TRAFIA · " + e.Damage.ToString("0"), 1.2f);
                    break;
                case "block":
                    dzwiek.pitch = 1.1f; dzwiek.PlayOneShot(blok, .6f);
                    break;
                case "objective:block":
                case "objective:evade":
                    Status(e.Kind == "objective:block" ? "BLOK!" : "UNIK!", 1f);
                    if (rodzaj == Rodzaj.Trening) BraxObozPlan.Nyxa(false, true);
                    break;
            }
        }
    }

    void Wynik()
    {
        bool wygrana = mecz.Winner == 0, remis = mecz.Winner < 0;
        string tekst = remis ? "REMIS" : wygrana ? "WYGRYWASZ" : "WYGRYWA NYXA";
        tekst += "  " + mecz.PlayerWins + " : " + mecz.OpponentWins;
        if (rodzaj == Rodzaj.Sparing)
        {
            if (!remis) tekst += "\n" + BraxStatystyki.Sparing(wygrana);
            BraxObozPlan.Sparing();
        }
        else if (rodzaj == Rodzaj.Turniej) tekst += "\n" + BraxObozPlan.Turniej(wygrana && !remis);
        wynik = tekst;
        if (Koniec != null) Koniec(rodzaj, remis ? -1 : wygrana ? 0 : 1);
        Debug.Log("BRAXHORN_OBOZ_WALKA koniec " + rodzaj + " · " + tekst.Replace('\n', ' '));
    }

    void Status(string s, float sekundy) { status = s; statusDo = Time.unscaledTime + sekundy; }

    // ---------------- kamera ringu ----------------
    void PrzejmijKamereWalki()
    {
        kameraWalki = gracz.view;
        if (!kameraWalki) return;
        poprzedniaNear = kameraWalki.nearClipPlane;
        helperKamery = kameraWalki.GetComponent<BraxClaudeKamera>();
        helperBylWlaczony = helperKamery && helperKamery.enabled;
        if (helperKamery) helperKamery.enabled = false;
        // Locate only the physical rope sides of this ring, not those of another arena.
        var strony=new System.Collections.Generic.List<BraxLina>();
        foreach(var lina in FindObjectsByType<BraxLina>(FindObjectsSortMode.None))
        {
            if(!lina.oboz)continue;
            Vector3 mid=(lina.a+lina.b)*.5f;mid.y=miejsce.transform.position.y;
            if(Vector3.Distance(mid,miejsce.transform.position)>5.2f*K)continue;
            strony.Add(lina);lina.PrzejmijNaciskWalki(true);
        }
        linyWalki=strony.ToArray();
        graniceLin[0]=graniceLin[1]=miejsce.polowa/K;
        foreach(var lina in linyWalki)
        {
            float znak=Vector3.Dot(lina.naZewnatrz,ramka.right);
            if(Mathf.Abs(znak)<.8f)continue;
            float x=Mathf.Abs(ramka.InverseTransformPoint((lina.a+lina.b)*.5f).x);
            graniceLin[znak<0?0:1]=x+(lina.maksUgiecie-lina.promien)/K;
        }
        for (int i=0;i<2;i++)
        {
            // Arena renderers deliberately have huge culling bounds. Use the
            // actual articulated skeleton, including hands/feet, instead.
            var bones=new System.Collections.Generic.List<Transform>();
            foreach (var bone in poza[i].GetComponentsInChildren<Transform>(true))
            {
                if(bone.name.StartsWith("mixamorig",StringComparison.Ordinal)) bones.Add(bone);
                if(bone.name=="mixamorigHead") glowy[i]=bone;
            }
            kosciWalki[i]=bones.ToArray();
        }
    }

    void OddajKamereWalki()
    {
        foreach(var lina in linyWalki)if(lina)lina.PrzejmijNaciskWalki(false);
        linyWalki=Array.Empty<BraxLina>();
        if (kameraWalki) kameraWalki.nearClipPlane = poprzedniaNear;
        if (helperKamery) helperKamery.enabled = helperBylWlaczony;
        kameraWalki=null; helperKamery=null;
        for (int i=0;i<2;i++) { kosciWalki[i]=null; glowy[i]=null; }
    }

    // Camera-only clipping: keep a safe distance before the closest fighter
    // (including outstretched limbs). The foreground ropes/mesh never collide
    // with, or change, the actual arena or the character controllers.
    internal static float BezpiecznaNear(float minDepth,float scale,float fallback)
        => Mathf.Max(fallback,minDepth-.45f*scale);

    float NajblizszyZawodnik(Camera cam)
    {
        float depth=float.PositiveInfinity;
        for(int i=0;i<2;i++)
        {
            if(kosciWalki[i]==null || kosciWalki[i].Length==0) return float.PositiveInfinity;
            foreach(var bone in kosciWalki[i])
            {
                if(!bone) continue;
                depth=Mathf.Min(depth,Vector3.Dot(bone.position-cam.transform.position,cam.transform.forward));
            }
        }
        return depth;
    }

    void LateUpdate()
    {
        if (!Aktywna || !gracz || !gracz.view || !aktor[0] || !aktor[1]) return;
        var cam = gracz.view; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        Vector3 a = aktor[0].position, b = aktor[1].position, srodek = (a + b) * .5f;
        float odstep = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
        // Frame both full bodies with a primarily side-on fighting camera.
        float top = ramka.position.y + 1.95f*K;
        for (int i=0;i<2;i++) if(glowy[i]) top=Mathf.Max(top,glowy[i].position.y+.30f*K);
        float height=Mathf.Max(2.25f*K,top-ramka.position.y+.30f*K);
        float pole=odstep+1.6f*K;
        float tanV=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        float tanH=tanV*Mathf.Max(.5f,cam.aspect);
        float d=Mathf.Clamp(Mathf.Max(pole*.5f/tanH,height*.5f/tanV)*1.12f,2.45f*K,9f*K);
        var cel=new Vector3(srodek.x,ramka.position.y+height*.48f,srodek.z);
        Vector3 bok=Quaternion.AngleAxis(8f,Vector3.up)*-ramka.forward;
        var poz=cel+bok*d+Vector3.up*(.50f*K);
        if (!kamGotowa) { kamPoz = poz; kamCel = cel; kamGotowa = true; }
        float k = 1f - Mathf.Exp(-dt * 6f);
        kamPoz = Vector3.Lerp(kamPoz, poz, k); kamCel = Vector3.Lerp(kamCel, cel, k);
        cam.transform.position = kamPoz; cam.transform.LookAt(kamCel);
        float depth=NajblizszyZawodnik(cam);
        if (!float.IsInfinity(depth) && !float.IsNaN(depth))
            cam.nearClipPlane=BezpiecznaNear(depth,K,Mathf.Max(.15f,poprzedniaNear));
    }

    // ---------------- HUD walki ----------------
    public bool Zajmuje(Vector2 ekran)
    {
        if (!Aktywna) return false;
        foreach (var r in new[] { rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec }) if (BraxDotyk.W(ekran, r)) return true;
        return false;
    }

    void OnGUI()
    {
        if (!Aktywna || gracz.Paused) return;
        GUI.depth = 1;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        bool rys = Event.current.type == EventType.Repaint;
        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var stP = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleRight);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter);
        // paski zdrowia i energii
        float pw = sa.width * .34f, ph = s * .03f, top = sa.y + s * .03f;
        var l = new Rect(sa.x + s * .03f, top + s * .045f, pw, ph);
        var p = new Rect(sa.xMax - s * .03f - pw - s * .1f, top + s * .045f, pw, ph);
        if (rys)
        {
            BraxGui.Napis(new Rect(l.x, top, pw, s * .045f), "BRAX", st, BraxGui.Biel);
            BraxGui.Napis(new Rect(p.x, top, pw, s * .045f), "NYXA", stP, BraxGui.Biel);
            Pasek(l, (float)(mecz.Player.Hp / 100), new Color(.36f, .82f, .3f), false);
            Pasek(p, (float)(mecz.Opponent.Hp / 100), new Color(.86f, .3f, .3f), true);
            Pasek(new Rect(l.x, l.yMax + s * .008f, pw * .7f, ph * .45f), (float)(mecz.Player.Energy / 100), new Color(.95f, .8f, .22f), false);
            string srodek = rodzaj == Rodzaj.Trening ? "TRENING" : (rodzaj == Rodzaj.Turniej ? "FINAŁ · " : "SPARING · ") + "RUNDA " + mecz.Round + " · " + mecz.PlayerWins + ":" + mecz.OpponentWins + " · " + Mathf.CeilToInt((float)mecz.RemainingSeconds);
            BraxGui.Napis(new Rect(l.xMax, top, p.x - l.xMax, s * .05f), srodek, maly, BraxGui.Biel);
            if (Time.unscaledTime < statusDo)
            {
                var duzy = BraxGui.Styl(Mathf.RoundToInt(s * (status.Length <= 6 ? .09f : .04f)), true, TextAnchor.MiddleCenter);
                BraxGui.Napis(new Rect(sa.x, sa.y + sa.height * .2f, sa.width, s * .12f), status, duzy, BraxGui.Biel);
            }
        }
        // górne przyciski: WYJDŹ, tryb treningu, ćwiczony cios Nyxy, TRENING ↔ SPARING
        float bh = s * .065f, by = l.yMax + s * .05f, x = sa.x + s * .03f;
        rWyjdz = new Rect(x, by, s * .2f, bh); x += rWyjdz.width + s * .015f;
        bool trening = rodzaj == Rodzaj.Trening;
        rTryb = trening ? new Rect(x, by, s * .42f, bh) : Brak; if (trening) x += rTryb.width + s * .015f;
        bool ciosNyxy = trening && (Tryby[tryb] == TrainingBehavior.Repeat || Tryby[tryb] == TrainingBehavior.Counter);
        rCios = ciosNyxy ? new Rect(x, by, s * .36f, bh) : Brak; if (ciosNyxy) x += rCios.width + s * .015f;
        rZmien = rodzaj != Rodzaj.Turniej ? new Rect(x, by, s * .26f, bh) : Brak;
        if (Pigulka(rWyjdz, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        if (trening && Pigulka(rTryb, "TRYB: " + NazwyTrybow[tryb], BraxGui.SzkloMocne, s)) { tryb = (tryb + 1) % Tryby.Length; mecz.ConfigureTraining(Tryby[tryb], Drill); Status(NazwyTrybow[tryb], 1.5f); }
        if (ciosNyxy && Pigulka(rCios, "CIOS NYXY: " + Drill.Replace('_', ' '), BraxGui.SzkloMocne, s)) { cios = (cios + 1) % Math.Max(1, Drille.Length); mecz.ConfigureTraining(Tryby[tryb], Drill); }
        if (rodzaj != Rodzaj.Turniej && Pigulka(rZmien, trening ? "SPARING" : "TRENING", BraxGui.AkcentCiemny, s))
        { rodzaj = trening ? Rodzaj.Sparing : Rodzaj.Trening; NowyMecz(); return; }
        // wynik sparingu / turnieju
        if (wynik.Length > 0)
        {
            var panel = new Rect(Screen.width * .5f - s * .46f, Screen.height * .5f - s * .22f, s * .92f, s * .44f);
            if (rys)
            {
                BraxGui.Zaokraglony(panel, s * .03f, BraxGui.Panel);
                BraxGui.Napis(new Rect(panel.x + s * .03f, panel.y + s * .02f, panel.width - s * .06f, s * .22f), wynik,
                    BraxGui.Styl(Mathf.RoundToInt(s * .036f), true, TextAnchor.MiddleCenter, true), BraxGui.Biel);
            }
            rDalej = rodzaj == Rodzaj.Turniej ? Brak : new Rect(panel.x + s * .04f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            rKoniec = new Rect(panel.x + panel.width * .5f + s * .02f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            if (rodzaj != Rodzaj.Turniej && Pigulka(rDalej, "JESZCZE RAZ", BraxGui.AkcentCiemny, s))
            {
                if (BraxStatystyki.MaEnergie()) { BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu); NowyMecz(); }
                else Status("ZA MAŁO ENERGII · ŚPIJ W DOMKU", 2.5f);
                return;
            }
            if (Pigulka(rKoniec, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        }
        else rDalej = rKoniec = Brak;
    }

    static readonly Rect Brak = new Rect(-1000, -1000, 0, 0);

    static bool Pigulka(Rect r, string tekst, Color kolor, float s)
    {
        if (Event.current.type == EventType.Repaint)
        {
            BraxGui.Pigulka(r, kolor);
            BraxGui.Napis(r, tekst, BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        }
        return BraxDotyk.Klik(r);
    }

    static void Pasek(Rect r, float v, Color c, bool odPrawej)
    {
        v = Mathf.Clamp01(v);
        BraxGui.Pigulka(r, BraxGui.Ciemny);
        if (v <= .001f) return;
        float w = Mathf.Max(r.height, r.width * v);
        BraxGui.Pigulka(new Rect(odPrawej ? r.xMax - w : r.x, r.y, w, r.height), c);
    }
}
