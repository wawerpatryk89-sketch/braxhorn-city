using System.Collections;
using UnityEngine;

// KASYNO WAWER B2. Owner's stage with three new rigs and retargeted skeletal animation.
// Uses the existing AKCJA interaction. This component does not control the PIN door.
public sealed class BraxChampionsPrivateShow : MonoBehaviour, IBraxInterakcja
{
    public Animation kurtyna, prezent;
    public Animation[] tancerki = new Animation[0];
    public Transform tancerkaPrezent, pudlo, punktPrezent;
    public Transform korzenTancerkiPrezent;
    public Vector3 korzenPozycjaSpoczynkowa;
    public Quaternion korzenRotacjaSpoczynkowa = Quaternion.identity;
    public Bounds salaLokalnie;
    public Vector3 startPrezentLokalnie, koniecPrezentLokalnie;
    public const string Rura = "Pole_Pirouette", Wejscie = "Cage_Enter_Close", Taniec = "Cage_Party";
    public static readonly string[] Scena = { Rura, "Pole_Slow_Dip", "Pole_Leg_Sweep" };
    public static readonly string[] Klatka = { Taniec, "Cage_Sway", "Cage_Groove" };
    // Each set has the same boundary pose. Alternate permutations with no consecutive duplicates.
    static readonly int[] Kolejnosc = { 0, 1, 2, 1, 0, 2, 0, 2, 1 };
    int krokSceny = -1, krokKlatki = -1;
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
    Coroutine sekwencja;

    void OnEnable() { BraxInterakcje.Dodaj(this); if (started) ResetPoWyjsciu(); }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (sekwencja != null) StopCoroutine(sekwencja);
        sekwencja = null; wSali = false;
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
        if (!punktPrezent || !wSali) return false;
        Vector3 p = punktPrezent.InverseTransformPoint(gracz);
        return Mathf.Abs(p.y) < 1.65f && p.x * p.x + p.z * p.z < 1.10f * 1.10f;
    }
    bool GraczWObszarzeRuchu()
    {
        var player = BraxChampionsGry.Gracz;
        if (!player || !pudlo) return false;
        Vector3 p = pudlo.InverseTransformPoint(player.transform.position);
        // Nominal metres, including the opened front flap and a character-width margin.
        return p.x > -1.30f && p.x < 1.30f && p.z > -1.35f && p.z < 2.95f &&
               p.y < 3.10f && p.y + 1.85f > 0f;
    }
    public string Kontekst(Vector3 gracz)
    {
        if (!Blisko(gracz) || BraxChampionsStanowisko.Aktywne) return "";
        if (stan == Stan.ZamknietyGotowy) return "PREZENT · ROZPOCZNIJ POKAZ";
        if (stan == Stan.Otwarty) return "PREZENT · ZAMKNIJ PUDEŁKO";
        return "";
    }
    public bool Wykonaj(Vector3 gracz)
    {
        if (Kontekst(gracz).Length == 0) return false;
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
            // A greeting must not interrupt either of the other performers.
            for (float czekaj = 0f; czekaj < 5f && !twarze[0].Powiedz(0); czekaj += Time.deltaTime)
                yield return null;
        }
        stan = Stan.Otwarty; sekwencja = null;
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
                if (twarze[0])
        {
            twarze[0].rozmowa = true;
            // A greeting must not interrupt either of the other performers.
            for (float czekaj = 0f; czekaj < 5f && !twarze[0].Powiedz(0); czekaj += Time.deltaTime)
                yield return null;
        }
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
        if (tancerki.Length > 1 && Ma(tancerki[1], Rura))
        {
            krokSceny = 0;
            Graj(tancerki[1], Rura, false);
        }
        if (twarze[1]) { twarze[1].rozmowa = true; twarze[1].Powiedz(0); }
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
        if (tancerki.Length > 1) ZmienUklad(tancerki[1], Scena, ref krokSceny);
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
        }
        else if (wSali || odliczanie > 0f)
        {
            odliczanie += .2f;
            if (odliczanie >= czasBezGosci && sekwencja == null)
            {
                // Reset only after the visitor has left B2 and the visible sequence has completed.
                ResetPoWyjsciu(); odliczanie = 0f;
            }
        }
        wSali = inside;
    }
    void ResetPoWyjsciu()
    {
        czasWejscia = -1f; powitanie = false; krokSceny = krokKlatki = -1;
        foreach (var twarz in twarze) if (twarz) twarz.Wycisz();
        if (klatka) klatka.Przygotuj(MaWejscie);
        Poza(kurtyna, "Curtain_Close", 1f); kurtynaOtwarta = false;
        Poza(prezent, "GiftBox_Close", 1f);
        if (tancerkaPrezent) tancerkaPrezent.localPosition = startPrezentLokalnie;
        ResetKorzenia();
        if (tancerki.Length > 0) Poza(tancerki[0], "Gift_Reveal", 0f);
        // Start from the first pose of the actual selected loop; stage dancer is already beside the pole.
        if (tancerki.Length > 1) Poza(tancerki[1], Rura, 0f);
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
