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
    public bool Gotowa => Konfiguracja != null && poza;
    public bool Przejeta { get; private set; }

    readonly ActionClock zegar = new ActionClock();
    Task<CombatConfiguration> wczytywanie;
    double czas;
    string akcja;
    Renderer[] rendery; bool widoczna = true;
    // Wydajność (właściciel 1.12: „gra muli”): siatka Areny ma ogromne granice (nie znika poza kadrem), więc daleko od
    // Braxa Nyxa nie jest rysowana ani animowana. 70 jednostek ≈ 54 m — z dalszej odległości i tak jej nie widać za halą.
    public float zasiegRysowania = 70f;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    void Start()
    {
        if (!postac || !postac.configuration || !poza) { Debug.LogError("BRAXHORN_OBOZ_NYXA brak postaci z Areny"); return; }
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
        Przejeta = true;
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
        if (!Gotowa || Przejeta || !walka || walka.Aktywna || !gracz || !gracz.ready || gracz.Paused || BraxMinigra.Trwa) return "";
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
