using System.Collections;
using UnityEngine;

// KASYNO WAWER B2. Gift reveal, stage and cage performances.
// Uses the existing AKCJA interaction. This component does not control the PIN door.
public sealed class BraxChampionsPrivateShow : MonoBehaviour, IBraxInterakcja
{
    public Animation kurtyna, prezent;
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
        "Gift_Pole_Line", "Gift_Pole_Scissors", "Gift_Pole_Double", "Gift_Pole_Swan"
    };
    public const string Wejscie = "Cage_Enter_Close", Taniec = "Cage_Rhythm";
    public static readonly string[] Klatka = {
        Taniec, "Cage_Sway", "Cage_Twist", "Cage_Hair_Wave", "Cage_Profile", "Cage_Knee_Rise"
    };
    // Play all six solos before repeating one. The door sequence runs only on entry.
    static readonly int[] Kolejnosc = { 0, 1, 2, 3, 4, 5, 2, 4, 1, 5, 0, 3 };
    int krokKlatki = -1;
    static void ZmienUklad(Animation aktorka, string[] czesci, ref int krok)
    {
        if (krok < 0 || !aktorka) return;
        string teraz = czesci[Kolejnosc[krok]];
        if (!Ma(aktorka, teraz)) { krok = -1; return; }
        var stanRuchu = aktorka[teraz];
        if (stanRuchu.time < stanRuchu.length - .0001f && aktorka.IsPlaying(teraz)) return;
        float reszta = Mathf.Max(0f, stanRuchu.time - stanRuchu.length);
        for (int i = 0; i < Kolejnosc.Length; i++)
        {
            krok = (krok + 1) % Kolejnosc.Length;
            string dalej = czesci[Kolejnosc[krok]];
            if (!Ma(aktorka, dalej)) continue;
            Graj(aktorka, dalej, false);
            aktorka[dalej].time = Mathf.Min(reszta, .05f);
            return;
        }
        krok = -1;
    }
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
        var parkiet = aktorka["Floor_Dance"];
        // Legacy loop time can exceed the clip length. Finish only the current cycle.
        parkiet.time = Mathf.Repeat(parkiet.time, parkiet.length);
        parkiet.wrapMode = WrapMode.ClampForever;
        BraxChampionsGry.Pokaz("PO TYM UKŁADZIE PRZEJDZIE NA SCENĘ", 3f);
        while (parkiet.time < parkiet.length - .0001f && aktorka.IsPlaying("Floor_Dance")) yield return null;

        if (twarze[0]) twarze[0].rozmowa = false;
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

    // Eight consecutive authored segments. Preserve sub-frame overshoot without blending
    // unlike poses across the pole or showing a clamp frame at every boundary.
    void KrokRury(float delta)
    {
        var aktorka = tancerki[0];
        czasFigury += delta;
        while (ruchRury == null || czasFigury >= ruchRury.length)
        {
            if (ruchRury != null)
            {
                czasFigury -= ruchRury.length;
                ruchRury.enabled = false;
                figura = (figura + 1) % Rura.Length;
            }
            ruchRury = aktorka[Rura[figura]];
            ruchRury.enabled = true;
            ruchRury.weight = 1f;
            ruchRury.speed = 0f;
        }
        ruchRury.time = czasFigury;
        aktorka.Sample();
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
        foreach (var twarz in twarze) if (twarz) twarz.pokaz = true;
        if (szef) szef.Rozpocznij();
        if (MaWejscie) czasWejscia = 0f;
        else if (tancerki.Length > 2 && Ma(tancerki[2], Taniec)) { krokKlatki = 0; Graj(tancerki[2], Taniec, false); }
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
        krokKlatki = 0;
        Graj(aktorka, Taniec, false);
        if (twarze[2]) twarze[2].rozmowa = true;
    }

    void Update()
    {
        if (ruchRury != null) KrokRury(Time.deltaTime);
        if (tancerki.Length > 2) ZmienUklad(tancerki[2], Klatka, ref krokKlatki);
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
        czasWejscia = -1f; powitanie = false; krokKlatki = -1;
        if (szef) szef.Resetuj();
        foreach (var twarz in twarze) if (twarz) twarz.Wycisz();
        if (klatka) klatka.Przygotuj(MaWejscie);
        Poza(kurtyna, "Curtain_Close", 1f); kurtynaOtwarta = false;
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
