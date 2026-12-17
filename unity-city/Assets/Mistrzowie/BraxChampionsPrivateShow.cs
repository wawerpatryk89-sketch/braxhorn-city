using System.Collections;
using UnityEngine;

// KASYNO WAWER B2. Gift reveal, stage and cage performances.
// Uses the existing AKCJA interaction. This component does not control the PIN door.
public sealed class BraxChampionsPrivateShow : MonoBehaviour, IBraxInterakcja
{
    public Animation kurtyna, prezent;
    public BraxChampionsPrivateMusic muzyka;
    // Measured motion accents in the unchanged 60 Hz clips. Last number is the neutral end pose.
    static readonly int[][] Akcenty = {
        new[] { 242, 309, 400 },
        new[] { 170, 280 },
        new[] { 147, 248 },
        new[] { 149, 259, 340 },
        new[] { 90, 178, 264, 369, 498 },
        new[] { 162, 274, 384, 496, 554 },
        new[] { 159, 278 },
        new[] { 100, 218 },
        new[] { 106, 252 },
        new[] { 99, 322 },
        new[] { 258, 530, 826, 1052 },
        new[] { 86, 234, 381, 480 },
        new[] { 130, 281, 434, 548 },
        new[] { 144, 308, 397, 490 },
        new[] { 76, 227, 331, 412, 492 },
        new[] { 183, 373, 528 },
        new[] { 133, 205, 318, 398, 510 },
        new[] { 96, 154, 230, 280, 356, 460, 522, 618, 706, 768 },
    };
    // Four independent clocks: 01, 02, 03 and the dance beside the gift box.
    sealed class Takt
    {
        public int sesja = -1;
        public double start, koniec;
        public readonly double[] punkty = new double[12];
        public void Planuj(int id, double od, float dlugosc)
        {
            start = od;
            int[] key = Akcenty[id];
            int last = key.Length - 1;
            double endBeat = System.Math.Round(BraxChampionsPrivateMusic.BeatAt(od + dlugosc));
            koniec = punkty[last] = BraxChampionsPrivateMusic.SecondsAt(endBeat);
            double previous = od;
            for (int i = 0; i < last; i++)
            {
                double sec = od + (koniec - od) * key[i] / key[last];
                double beat = BraxChampionsPrivateMusic.BeatAt(sec);
                double hit = BraxChampionsPrivateMusic.SecondsAt(System.Math.Round(beat));
                if (System.Math.Abs(hit - sec) > .165 || hit - previous < .52 || koniec - hit < .52)
                    hit = BraxChampionsPrivateMusic.SecondsAt(System.Math.Round(beat * 2) * .5);
                punkty[i] = hit;
                previous = hit;
            }
        }
        public float Czas(int id, double now, float length)
        {
            int[] key = Akcenty[id];
            if (now <= start) return 0f;
            if (now >= koniec) return length;
            double a = start;
            int prev = 0;
            for (int i = 0; i < key.Length; i++)
            {
                double b = punkty[i];
                if (now < b)
                {
                    // Linear resampling of source time only. No editing bone transforms or root motion.
                    double frame = prev + (key[i] - prev) * ((now - a) / (b - a));
                    return (float)(length * frame / key[key.Length - 1]);
                }
                prev = key[i]; a = b;
            }
            return length;
        }
    }
    readonly Takt[] rytm = { new Takt(), new Takt(), new Takt(), new Takt() };
    AnimationState taniecPrzyPudle;

    bool TaktMuzyki(Takt takt, int id, float length, float czas, out double teraz)
    {
        teraz = 0;
        if (!muzyka || !muzyka.Active)
        {
            takt.sesja = -1;
            return false;
        }
        teraz = muzyka.Seconds;
        if (takt.sesja != muzyka.Session)
        {
            double start = teraz - czas;
            if (czas <= .0001f)
                start = BraxChampionsPrivateMusic.SecondsAt(System.Math.Ceiling(BraxChampionsPrivateMusic.BeatAt(teraz) - .00001));
            takt.Planuj(id, start, length);
            takt.sesja = muzyka.Session;
        }
        return true;
    }
    void KrokParkietu(float dt)
    {
        var state = taniecPrzyPudle;
        if (state == null || !state.enabled || dt <= 0f || AudioListener.pause) return;
        var clock = rytm[3];
        bool ostatni = state.wrapMode == WrapMode.ClampForever;
        float time = state.time + dt;
        if (TaktMuzyki(clock, 17, state.length, state.time, out double now))
        {
            while (!ostatni && now >= clock.koniec) clock.Planuj(17, clock.koniec, state.length);
            time = clock.Czas(17, now, state.length);
        }
        state.time = ostatni ? Mathf.Min(state.length, time) : Mathf.Repeat(time, state.length);
        tancerki[0].Sample();
    }

    public Animation[] tancerki = new Animation[0];
    public Transform tancerkaPrezent, pudlo, punktPrezent;
    public Transform korzenTancerkiPrezent, biodraPrezent;
    public Vector3 korzenPozycjaSpoczynkowa;
    public Quaternion korzenRotacjaSpoczynkowa = Quaternion.identity;
    public Bounds salaLokalnie;
    public Vector3 startPrezentLokalnie, koniecPrezentLokalnie, scenaLokalnie;
    public const string Dojscie = "Gift_To_Pole";
    public static readonly string[] Rura = {
        "Gift_Pole", "Gift_Pole_Hook", "Gift_Pole_Fan", "Gift_Pole_Slide",
        "Gift_Pole_HipCircle", "Gift_Pole_Alternating", "Gift_Pole_Straddle",
        "Gift_Pole_Scissors", "Gift_Pole_Double", "Gift_Pole_Swan"
    };
    public const string Wejscie = "Cage_Enter_Close", Taniec = "Cage_TripleDip";
    public static readonly string[] Klatka = {
        Taniec, "Cage_Rhythm", "Cage_Sway", "Cage_Twist", "Cage_Hair_Wave", "Cage_Profile", "Cage_Knee_Rise"
    };
    // Each pass uses all seven dances. The door only moves on entry.
    static readonly int[] Kolejnosc = { 0, 1, 2, 3, 4, 5, 6, 1, 3, 0, 5, 2, 6, 4 };
    int krokKlatki;
    float czasKlatki;
    AnimationState ruchKlatki;
    public BraxChampionsPrivateCage klatka;
    public BraxChampionsPrivateBoss szef;
    public BraxChampionsPrivateFace[] twarze = new BraxChampionsPrivateFace[3];
    public bool MaWejscie => klatka && klatka.zawias && tancerki.Length > 2 &&
        Ma(tancerki[2], Wejscie) && Ma(tancerki[2], Taniec);
    float czasWejscia = -1f;
    bool powitanie;

    public float czasBezGosci = 10f;
    enum Stan { ZamknietyGotowy, Pokaz, Otwarty, Zamykanie, ZamknietyPoPokazie }
    Stan stan;
    bool wSali, kurtynaOtwarta, started;
    float odliczanie, kontrola;
    Coroutine sekwencja, przejscie;
    bool zaproszona;
    int figura;
    float czasFigury;
    AnimationState ruchRury;
    public GameObject tancerkaScena;
    AnimationState ruchOtwarcia;
    int figuraOtwarcia;
    float czasOtwarcia;
    bool oddajScene;
    public Transform[] polowyKurtyny = new Transform[0];
    public Vector3[] parkowanieKurtyny = new Vector3[0];
    float otwarcieDo;
    // On the two side returns, the leaves move from the back to the front
    // before the edges pass the widest end pose. The animated X scale is untouched.
    void UstawKurtyne()
    {
        for (int i = 0; i < polowyKurtyny.Length && i < parkowanieKurtyny.Length; ++i)
        {
            Transform panel = polowyKurtyny[i];
            if (!panel) continue;
            float u = Mathf.InverseLerp(.109091f, .265f, panel.localScale.x);
            panel.localPosition = parkowanieKurtyny[i] + Vector3.forward * (1.285f * Mathf.SmoothStep(0f, 1f, u));
        }
    }
    void LateUpdate() { if (kurtynaOtwarta) UstawKurtyne(); }

    bool GotowaDruga()
    {
        if (!tancerkaScena || polowyKurtyny.Length != 2 || !polowyKurtyny[0] || !polowyKurtyny[1] || tancerki.Length < 2 || !tancerki[1] ||
            !Ma(kurtyna, "Curtain_Open") || !Ma(kurtyna, "Curtain_Close")) return false;
        foreach (var klip in Rura)
            if (!Ma(tancerki[1], klip) || tancerki[1].GetClip(klip).length <= 0f) return false;
        return true;
    }
    void KrokOtwarcia(float delta)
    {
        KrokTanca(tancerki[1], Rura, null, delta, ref ruchOtwarcia, ref figuraOtwarcia, ref czasOtwarcia);
    }
    void SchowajDruga()
    {
        if (ruchOtwarcia != null && tancerki.Length > 1 && tancerki[1]) ruchOtwarcia.enabled = false;
        ruchOtwarcia = null;
        figuraOtwarcia = 0;
        czasOtwarcia = 0f;
        oddajScene = false;
        if (tancerkaScena) tancerkaScena.SetActive(false);
    }
    IEnumerator ZmianaNaScenie()
    {
        if (!tancerkaScena || !tancerkaScena.activeSelf) yield break;
        var twarz = twarze[1];
        if (twarz) twarz.rozmowa = false;
        while (twarz && twarz.Mowi) yield return null;
        oddajScene = true;
        while (ruchOtwarcia != null) yield return null;
        Graj(kurtyna, "Curtain_Close", false);
        yield return new WaitForSeconds(kurtyna.GetClip("Curtain_Close").length);
        Poza(kurtyna, "Curtain_Close", 1f);
        SchowajDruga();
        yield return null;
        Graj(kurtyna, "Curtain_Open", false);
        yield return new WaitForSeconds(kurtyna.GetClip("Curtain_Open").length);
    }
    bool MaScene
    {
        get
        {
            if (!biodraPrezent || tancerki.Length == 0 || !Ma(tancerki[0], Dojscie)) return false;
            foreach (string klip in Rura)
                if (!Ma(tancerki[0], klip) || tancerki[0].GetClip(klip).length <= 0f) return false;
            return true;
        }
    }

    void OnEnable() { useGUILayout = false; BraxInterakcje.Dodaj(this); if (started) ResetPoWyjsciu(); }
    void OnGUI() { if (wSali) BraxChampionsPrivateFace.PokazNapis(); }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (sekwencja != null) StopCoroutine(sekwencja);
        if (przejscie != null) StopCoroutine(przejscie);
        sekwencja = przejscie = null; wSali = false;
        SchowajDruga();
        if (szef) szef.Resetuj();
        foreach (var twarz in twarze) if (twarz) twarz.Wycisz();
    }
    void Start() { started = true; ResetPoWyjsciu(); }

    static bool Ma(Animation anim, string clip) => anim && anim.GetClip(clip);
    static void Poza(Animation anim, string clip, float normalised)
    {
        if (!Ma(anim, clip)) return;
        anim.Stop();
        var state = anim[clip]; state.enabled = true; state.weight = 1f;
        state.speed = 1f; state.normalizedTime = normalised; anim.Sample(); state.enabled = false;
    }
    static void Graj(Animation anim, string clip, bool loop)
    {
        if (!Ma(anim, clip)) return;
        anim[clip].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
        anim[clip].speed = 1f; anim[clip].time = 0f; anim.Play(clip);
    }
    bool Blisko(Vector3 gracz)
    {
        if (!punktPrezent || !pudlo) return false;
        // Seats have priority over AKCJA on the sofa side. Allow the same action by the wall.
        Vector3 p = pudlo.InverseTransformPoint(gracz);
        Vector3 punkt = pudlo.InverseTransformPoint(punktPrezent.position);
        p.x = Mathf.Abs(p.x) - Mathf.Abs(punkt.x);
        p.z -= punkt.z;
        p.y -= punkt.y;
        return Mathf.Abs(p.y) < 1.65f && p.x * p.x + p.z * p.z < 1.10f * 1.10f;
    }
    bool PrzyScenie(Vector3 gracz)
    {
        if (zaproszona || (stan != Stan.Otwarty && stan != Stan.ZamknietyPoPokazie)) return false;
        // In front of the left corner of the stage, opposite her approach from the gift.
        Vector3 p = transform.InverseTransformPoint(gracz) - scenaLokalnie - new Vector3(-1f, 0f, -1.55f);
        return Mathf.Abs(p.y) < 1.65f && p.x * p.x + p.z * p.z < .60f * .60f && MaScene;
    }
    bool GraczWObszarzeRuchu()
    {
        var player = BraxChampionsGry.Gracz;
        if (!player || !pudlo) return false;
        Vector3 p = pudlo.InverseTransformPoint(player.transform.position);
        // The lid sweeps back to -.77 m and the flap reaches +1.59 m.
        // Keep the side aisle accessible while reserving room for the dancer at +2.62 m.
        float polSzerokosci = p.z > 1.90f ? 1.15f : .87f;
        return Mathf.Abs(p.x) < polSzerokosci && p.z > -1.15f && p.z < 3.28f &&
               p.y < 2.45f && p.y + 1.85f > 0f;
    }
    public string Kontekst(Vector3 gracz)
    {
        if (!wSali || BraxChampionsStanowisko.Aktywne) return "";
        if (PrzyScenie(gracz)) return "SCENA · ZAPROŚ DO TAŃCA NA RURZE";
        if (!Blisko(gracz)) return "";
        if (stan == Stan.ZamknietyGotowy) return "PREZENT · ROZPOCZNIJ POKAZ";
        if (stan == Stan.Otwarty) return "PREZENT · ZAMKNIJ PUDEŁKO";
        return "";
    }
    public bool Wykonaj(Vector3 gracz)
    {
        if (Kontekst(gracz).Length == 0) return false;
        if (PrzyScenie(gracz))
        {
            przejscie = StartCoroutine(PrzejdzNaScene());
            return true;
        }
        if (GraczWObszarzeRuchu())
        {
            BraxChampionsGry.Pokaz("ODEJDŹ OD KLAPY I DROGI WYJŚCIA", 2f); return true;
        }
        if (stan == Stan.ZamknietyGotowy) sekwencja = StartCoroutine(Pokaz());
        else if (stan == Stan.Otwarty) sekwencja = StartCoroutine(Zamknij());
        return true;
    }

    IEnumerator Pokaz()
    {
        if (!Ma(prezent, "GiftBox_Open") || tancerki.Length == 0 || !Ma(tancerki[0], "Gift_Reveal")) yield break;
        stan = Stan.Pokaz;
        Graj(prezent, "GiftBox_Open", false);
        // Gift_Reveal has a crouching start, waits for the lid, then walks through the open flap.
        Graj(tancerki[0], "Gift_Reveal", false);
        float duration = Mathf.Max(prezent.GetClip("GiftBox_Open").length, tancerki[0].GetClip("Gift_Reveal").length);
        float elapsed = 0f; bool wasBlocked = false;
        while (elapsed < duration)
        {
            bool blocked = GraczWObszarzeRuchu();
            if (blocked && !wasBlocked) BraxChampionsGry.Pokaz("ZWOLNIJ DROGĘ WYJŚCIA Z PREZENTU", 2f);
            prezent["GiftBox_Open"].speed = blocked ? 0f : 1f;
            tancerki[0]["Gift_Reveal"].speed = blocked ? 0f : 1f;
            if (!blocked) elapsed += Time.deltaTime;
            wasBlocked = blocked; yield return null;
        }
        Graj(prezent, "GiftBox_Hold_Open", true);
        // Transfer the authored clip's displacement to its outer transform before looping an in-place dance.
        // No visible transport of an unanimated, rigid character is used for the reveal.
        tancerkaPrezent.localPosition = koniecPrezentLokalnie;
        ResetKorzenia();
        Graj(tancerki[0], "Floor_Dance", true);
        taniecPrzyPudle = tancerki[0]["Floor_Dance"];
        if (taniecPrzyPudle != null) taniecPrzyPudle.speed = 0f;
        rytm[3].sesja = -1;
        if (twarze[0])
        {
            twarze[0].rozmowa = true;
            // Let the other performer finish her greeting.
            for (float czekaj = 0f; czekaj < 5f && !twarze[0].Powiedz(0); czekaj += Time.deltaTime)
                yield return null;
        }
        stan = Stan.Otwarty; sekwencja = null;
        if (MaScene) BraxChampionsGry.Pokaz("TANIEC NA RURZE · AKCJA PRZY LEWYM ROGU SCENY", 4f);
    }

    bool DrogaZajeta()
    {
        var widz = BraxChampionsGry.Gracz;
        if (!widz) return false;
        Vector3 p = transform.InverseTransformPoint(widz.transform.position);
        if (!salaLokalnie.Contains(p)) return false;
        // The holder stays by the box throughout the walk. Track the sampled skeleton instead.
        Vector3 odAktorki = p - transform.InverseTransformPoint(biodraPrezent.position);
        Vector3 odRury = p - scenaLokalnie;
        // Include the corners of the 2.8656 x 1.50 m deck, centred .125 m behind the pole.
        bool naScenie = Mathf.Abs(odRury.x) < 1.65f && Mathf.Abs(odRury.z - .125f) < .97f;
        return naScenie || odAktorki.x * odAktorki.x + odAktorki.z * odAktorki.z < .85f * .85f ||
               odRury.x * odRury.x + odRury.z * odRury.z < 1.2f * 1.2f;
    }

    IEnumerator PrzejdzNaScene()
    {
        zaproszona = true;
        var aktorka = tancerki[0];
        BraxChampionsGry.Pokaz("ANA WEJDZIE PO ZMIANIE NA SCENIE", 3f);
        yield return ZmianaNaScenie();
        var parkiet = aktorka["Floor_Dance"];
        // Legacy loop time can exceed the clip length. Finish only the current cycle.
        parkiet.time = Mathf.Repeat(parkiet.time, parkiet.length);
        parkiet.wrapMode = WrapMode.ClampForever;
        BraxChampionsGry.Pokaz("PO TYM UKŁADZIE PRZEJDZIE NA SCENĘ", 3f);
        while (parkiet.time < parkiet.length - .0001f && aktorka.IsPlaying("Floor_Dance")) yield return null;

        if (twarze[0]) twarze[0].rozmowa = false;
        taniecPrzyPudle = null;
        Graj(aktorka, Dojscie, false);
        var krok = aktorka[Dojscie];
        krok.speed = 0f;
        aktorka.Sample();
        float czas = 0f;
        bool czeka = false;
        while (czas < krok.length)
        {
            bool blokada = DrogaZajeta();
            if (blokada && !czeka) BraxChampionsGry.Pokaz("ZWOLNIJ SCENĘ I DROGĘ DO NIEJ", 2f);
            czeka = blokada;
            if (!blokada)
            {
                czas = Mathf.Min(krok.length, czas + Mathf.Min(Time.deltaTime, .05f));
                krok.time = czas;
                aktorka.Sample();
            }
            if (czas < krok.length) yield return null;
        }

        // The final authored root offset and yaw now belong to the holder. Swap in one frame.
        aktorka.Stop();
        tancerkaPrezent.localPosition = scenaLokalnie;
        tancerkaPrezent.localRotation = Quaternion.Euler(0f, 180f, 0f);
        ResetKorzenia();
        figura = 0;
        czasFigury = 0f;
        KrokRury(0f);
        if (twarze[0]) twarze[0].rozmowa = true;
        przejscie = null;
    }

    // Poses match at the seams. Carry elapsed time through every crossed boundary
    // and sample just once so a frame hitch never repeats a landing or drops a beat.
    void KrokTanca(Animation aktorka, string[] klipy, int[] kolejnosc, float delta,
        ref AnimationState ruch, ref int krok, ref float czas)
    {
        int liczba = kolejnosc == null ? klipy.Length : kolejnosc.Length;
        int slot = aktorka == tancerki[0] ? 0 : aktorka == tancerki[1] ? 1 : 2;
        Takt clock = rytm[slot];
        bool synced = false;
        double now = 0;
        if (ruch == null) clock.sesja = -1;
        else if (delta <= 0f || AudioListener.pause) return;
        else
        {
            int id = kolejnosc == null ? krok : Rura.Length + kolejnosc[krok];
            synced = TaktMuzyki(clock, id, ruch.length, czas, out now);
            czas = synced ? clock.Czas(id, now, ruch.length) : czas + delta;
        }
        while (ruch == null || czas >= ruch.length)
        {
            if (ruch != null)
            {
                // End on both heels even when an invitation arrives between beats.
                if (slot == 1 && oddajScene)
                {
                    ruch.time = ruch.length;
                    aktorka.Sample();
                    ruch.enabled = false;
                    ruch = null;
                    return;
                }
                czas -= ruch.length;
                ruch.enabled = false;
                krok = (krok + 1) % liczba;
            }
            string klip = klipy[kolejnosc == null ? krok : kolejnosc[krok]];
            if (!Ma(aktorka, klip) || aktorka.GetClip(klip).length <= 0f)
            {
                ruch = null;
                Debug.LogWarning("WAWER B2 – brak animacji " + klip);
                return;
            }
            ruch = aktorka[klip];
            ruch.enabled = true;
            ruch.weight = 1f;
            ruch.speed = 0f;
            ruch.wrapMode = WrapMode.ClampForever;
            if (synced)
            {
                int id = kolejnosc == null ? krok : Rura.Length + kolejnosc[krok];
                clock.Planuj(id, clock.koniec, ruch.length);
                czas = clock.Czas(id, now, ruch.length);
            }
        }
        ruch.time = czas;
        aktorka.Sample();
    }

    void KrokRury(float delta)
    {
        KrokTanca(tancerki[0], Rura, null, delta, ref ruchRury, ref figura, ref czasFigury);
    }

    void KrokKlatki(float delta)
    {
        KrokTanca(tancerki[2], Klatka, Kolejnosc, delta, ref ruchKlatki, ref krokKlatki, ref czasKlatki);
    }

    IEnumerator Zamknij()
    {
        if (stan != Stan.Otwarty || GraczWObszarzeRuchu()) yield break;
        stan = Stan.Zamykanie;
        Graj(prezent, "GiftBox_Close", false);
        float duration = prezent.GetClip("GiftBox_Close").length, elapsed = 0f;
        while (elapsed < duration)
        {
            if (GraczWObszarzeRuchu())
            {
                // Reverse from the matching opening pose instead of jumping to a closed lid.
                float closeTime = prezent["GiftBox_Close"].time;
                float openingTime = closeTime <= 1.2f ? 2.8f - closeTime : 1.6f - (closeTime - 1.2f) * 1.2f;
                var open = prezent["GiftBox_Open"];
                open.wrapMode = WrapMode.ClampForever;
                prezent.Play("GiftBox_Open"); open.time = Mathf.Clamp(openingTime, .4f, open.length);
                yield return new WaitForSeconds(Mathf.Max(0f, open.length - open.time));
                Graj(prezent, "GiftBox_Hold_Open", true);
                // A blocked lid reverses. The performer is already outside the box.
                stan = Stan.Otwarty; sekwencja = null; yield break;
            }
            elapsed += Time.deltaTime; yield return null;
        }
        Poza(prezent, "GiftBox_Close", 1f);
        stan = Stan.ZamknietyPoPokazie; sekwencja = null;
    }
    void Rozpocznij()
    {
        Graj(kurtyna, "Curtain_Open", false);
        kurtynaOtwarta = true;
        if (GotowaDruga())
        {
            tancerkaScena.SetActive(true);
            otwarcieDo = Time.time + kurtyna.GetClip("Curtain_Open").length;
            KrokOtwarcia(0f);
            if (twarze[1]) twarze[1].rozmowa = true;
        }
        foreach (var twarz in twarze) if (twarz && twarz.gameObject.activeSelf) twarz.pokaz = true;
        if (szef) szef.Rozpocznij();
        if (MaWejscie) czasWejscia = 0f;
        else if (tancerki.Length > 2 && Ma(tancerki[2], Taniec)) KrokKlatki(0f);
    }

    void WejdzDoKlatki(Vector3 pozycja)
    {
        var aktorka = tancerki[2];
        float czas = Mathf.Min(aktorka.GetClip(Wejscie).length, czasWejscia + Mathf.Min(Time.deltaTime, .05f));
        if (!klatka.Krok(czas, pozycja)) return;
        czasWejscia = czas;
        var ruch = aktorka[Wejscie];
        ruch.wrapMode = WrapMode.ClampForever;
        ruch.time = czas; ruch.weight = 1f; ruch.enabled = true;
        aktorka.Sample();
        ruch.enabled = false;
        if (!powitanie && czas >= 3.8f && czas < 4.5f && twarze[2])
            powitanie = twarze[2].Powiedz(0);
        if (czas < ruch.length) return;
        klatka.Przygotuj(false);
        czasWejscia = -1f;
        KrokKlatki(0f);
        if (twarze[2]) twarze[2].rozmowa = true;
    }

    void Update()
    {
        KrokParkietu(Time.deltaTime);
        if (ruchOtwarcia != null && Time.time >= otwarcieDo) KrokOtwarcia(Time.deltaTime);
        if (ruchRury != null) KrokRury(Time.deltaTime);
        if (ruchKlatki != null) KrokKlatki(Time.deltaTime);
        if (czasWejscia >= 0f && MaWejscie)
        {
            var widz = BraxChampionsGry.Gracz;
            if (widz) WejdzDoKlatki(widz.transform.position);
        }
        if (Time.time < kontrola) return;
        kontrola = Time.time + .2f;
        var player = BraxChampionsGry.Gracz;
        bool inside = player && salaLokalnie.Contains(transform.InverseTransformPoint(player.transform.position));
        if (inside)
        {
            odliczanie = 0f;
            if (!kurtynaOtwarta) Rozpocznij();
            if (szef && czasWejscia < 0f) szef.Przywitaj(player.transform.position);
        }
        else if (wSali || odliczanie > 0f)
        {
            odliczanie += .2f;
            if (odliczanie >= czasBezGosci && sekwencja == null && przejscie == null)
            {
                // Reset only after the visitor has left B2 and the visible sequence has completed.
                ResetPoWyjsciu(); odliczanie = 0f;
            }
        }
        wSali = inside;
    }
    void ResetPoWyjsciu()
    {
        taniecPrzyPudle = null;
        foreach (var takt in rytm) takt.sesja = -1;
        czasWejscia = -1f; powitanie = false;
        SchowajDruga();
        ruchKlatki = null; krokKlatki = 0; czasKlatki = 0f;
        if (szef) szef.Resetuj();
        foreach (var twarz in twarze) if (twarz) twarz.Wycisz();
        if (klatka) klatka.Przygotuj(MaWejscie);
        Poza(kurtyna, "Curtain_Close", 1f); UstawKurtyne(); kurtynaOtwarta = false;
        Poza(prezent, "GiftBox_Close", 1f);
        zaproszona = false;
        ruchRury = null;
        if (tancerkaPrezent)
        {
            tancerkaPrezent.localPosition = startPrezentLokalnie;
            tancerkaPrezent.localRotation = Quaternion.identity;
        }
        ResetKorzenia();
        if (tancerki.Length > 0) Poza(tancerki[0], "Gift_Reveal", 0f);
        if (tancerki.Length > 2) Poza(tancerki[2], MaWejscie ? Wejscie : "Idle_Club", 0f);
        stan = Stan.ZamknietyGotowy;
    }
    void ResetKorzenia()
    {
        if (!korzenTancerkiPrezent) return;
        korzenTancerkiPrezent.localPosition = korzenPozycjaSpoczynkowa;
        korzenTancerkiPrezent.localRotation = korzenRotacjaSpoczynkowa;
    }
}
