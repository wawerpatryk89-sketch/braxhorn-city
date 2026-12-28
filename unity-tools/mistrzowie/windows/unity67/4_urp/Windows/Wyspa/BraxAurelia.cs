#if BRAX_WINDOWS
using UnityEngine;

// MAGICZNY KWIAT AURELIA (właściciel 28.12.2026, 18:45 i 18:51). Rośnie tylko przy jaskini Koro. Zerwany działa tydzień gry: mniej zmęczenia, mocniejsze ciosy, rany goją się szybciej i mniej bolą. Potem trzeba czekać: nowy zakwita po dwóch tygodniach.
// Nie da się go wziąć od razu: pierwszy raz zakwita po trzech dniach gry, a po nieudanej próbie zamyka się na dobę. Liczy się czas spędzony w grze (doba = 96 minut), zapisany między uruchomieniami.
public sealed class BraxAurelia : MonoBehaviour, IBraxInterakcja
{
    public static BraxAurelia Jest { get; private set; } public const float Tydzien = 168f, Odrasta = 336f, Pierwszy = 72f, PoNieudanej = 24f; const string KZ = "BraxAureliaZegar", KD = "BraxAureliaDziala", KK = "BraxAureliaKwitnieOd";
    static double zegar = -1; static float dziala = -1f, kwitnieOd = -1f; static float zapis;
    static void Wczytaj() { if (zegar >= 0) return; zegar = PlayerPrefs.GetFloat(KZ, 0f); dziala = PlayerPrefs.GetFloat(KD, -1f); kwitnieOd = PlayerPrefs.GetFloat(KK, Pierwszy); } static void Zapisz() { PlayerPrefs.SetFloat(KZ, (float)zegar); PlayerPrefs.SetFloat(KD, dziala); PlayerPrefs.SetFloat(KK, kwitnieOd); }
    /// <summary>godziny gry od początku</summary>
    public static float Zegar { get { Wczytaj(); return (float)zegar; } }
    public static bool Zdobyta { get { Wczytaj(); return zegar < dziala; } } public static float ZostaloDni => Zdobyta ? (dziala - (float)zegar) / 24f : 0f; public static bool Kwitnie { get { Wczytaj(); return zegar >= kwitnieOd; } } public static float ZakwitnieZaDni => Mathf.Max(0f, (kwitnieOd - Zegar) / 24f);
    /// <summary>ile razy mocniejszy cios, ile energii zużywa wysiłek, ile razy szybciej goją się rany</summary>
    public static float SilaCiosu => Zdobyta ? 1.5f : 1f; public static float ZuzycieEnergii => Zdobyta ? .55f : 1f; public static float Gojenie => Zdobyta ? 2.2f : 1f;
    public static bool WRece => Jest && Jest.zrywa > 0f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Start_() { zegar = -1; Wczytaj(); var g = new GameObject("BRAXHORN zegar Aurelii"); DontDestroyOnLoad(g); g.AddComponent<BraxAureliaCzas>(); }
    internal static void Tyknij(float dt) { Wczytaj(); zegar += dt / 240.0; if (Time.unscaledTime > zapis) { zapis = Time.unscaledTime + 20f; Zapisz(); } }
    // sam kwiat stoi w scenie przy jaskini: oddycha turkusowym światłem, nocą widać go z daleka, a gdy nie kwitnie, nie ma go wcale
    public Light pylek; public float moc = .7f; float zrywa; Vector3 skad; Renderer[] rs; bool? widac;
    void OnEnable() { Jest = this; zapis = 0f; rs = GetComponentsInChildren<Renderer>(true); widac = null; BraxInterakcje.Dodaj(this); } void OnDisable() { BraxInterakcje.Usun(this); if (Jest == this) Jest = null; Zapisz(); }
    void Start() { int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 2.4f, Vector3.down, grunt, 7f, ~((1 << 2) | (1 << 8)), QueryTriggerInteraction.Ignore); float y = -1e9f; for (int i = 0; i < n; i++) if (grunt[i].normal.y > .5f && !grunt[i].rigidbody && grunt[i].point.y > y) y = grunt[i].point.y; if (y > -1e8f) transform.position = new Vector3(transform.position.x, y - .03f, transform.position.z); if (BraxKoro.Jest) BraxKoro.Jest.kwiat = transform.position; }
    static readonly RaycastHit[] grunt = new RaycastHit[12];
    void Update()
    {
        bool jest = Kwitnie; if (widac != jest) { widac = jest; foreach (var r in rs) if (r) r.enabled = jest; if (pylek) pylek.enabled = jest; } if (pylek && jest) { bool noc = Natura.Godzina < 6.6f || Natura.Godzina > 18.8f; pylek.intensity = moc * (noc ? 1.6f : .55f) * (1f + .16f * Mathf.Sin(Time.time * 2.1f)); }
        if (zrywa <= 0f) return; var g = BraxChampionsGry.Gracz; if (!g || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy || (g.transform.position - skad).sqrMagnitude > .5f) { zrywa = 0f; return; } zrywa += Time.deltaTime; if (BraxKoro.Jest) BraxKoro.Jest.Zly(Time.deltaTime * .5f); if (zrywa < 1.6f) return;
        zrywa = 0f; dziala = (float)zegar + Tydzien; kwitnieOd = (float)zegar + Odrasta; BraxKoro.Uraza = true; Zapisz(); BraxZdrowieMM.Hp = 100f; BraxChampionsGry.Pokaz(T("Masz Aurelię.", "You have Aurelia."), 4f);
    }
    static string T(string pl, string en) => BraxTeksty.Kod == "pl" ? pl : BraxTeksty.Swiat(en);
    /// <summary>goryl go dorwał: kwiat zamyka się na dobę, a Koro się uspokaja</summary>
    public static void Nieudana() { Wczytaj(); if (kwitnieOd < zegar + PoNieudanej) kwitnieOd = (float)zegar + PoNieudanej; BraxKoro.Uraza = false; Zapisz(); }
    /// <summary>do sprawdzania</summary>
    public static string Ustaw(string co) { Wczytaj(); if (co == "teraz") kwitnieOd = (float)zegar; else if (co == "nowa") { zegar = 0; dziala = -1f; kwitnieOd = Pierwszy; } Zapisz(); return "godzin gry " + Zegar.ToString("F1") + ", kwitnie " + Kwitnie + " (za " + ZakwitnieZaDni.ToString("F1") + " dni), działa " + Zdobyta + " (zostało " + ZostaloDni.ToString("F1") + " dni)"; }
    /// <summary>opis misji na mapę i do planu zadań: co kwiat daje i kto go pilnuje; bez żadnych rad (właściciel, 18:54 i 19:16)</summary>
    public static string Tytul => T("Magiczny kwiat Aurelia", "The magic flower Aurelia"); public static string Opis_ => T("Rośnie w jaskini w dżungli. Pilnuje go goryl Koro. Kto zdobędzie kwiat, przez tydzień bije mocniej, mniej się męczy i szybciej goi rany.", "It grows inside a cave in the jungle. It is guarded by Koro the gorilla. Whoever gets it hits harder, tires less and heals faster for a week.");
    public static string StanOpis { get { if (Zdobyta) return T("Kwiat działa jeszcze ", "The flower works for ") + Dni(ZostaloDni); return Kwitnie ? T("Kwitnie", "In bloom") : T("Zakwitnie za ", "Blooms in ") + Dni(ZakwitnieZaDni); } } static string Dni(float d) { int g = Mathf.CeilToInt(d * 24f); return g < 24 ? g + T(" godz.", " h") : Mathf.CeilToInt(d) + (Mathf.CeilToInt(d) == 1 ? T(" dzień", " day") : T(" dni", " days")); }
    public string Kontekst(Vector3 p) { if (zrywa > 0f || (transform.position - p).sqrMagnitude > 5.8f) return ""; return Kwitnie ? T("ZERWIJ AURELIĘ", "PICK AURELIA") : ""; }
    public bool Wykonaj(Vector3 p) { if (Kontekst(p) == "" || !Kwitnie) return false; zrywa = .001f; var g = BraxChampionsGry.Gracz; skad = g ? g.transform.position : p; return true; }
}

/// <summary>liczy czas gry także wtedy, gdy gracza nie ma na wyspie</summary>
public sealed class BraxAureliaCzas : MonoBehaviour { void Update() { BraxAurelia.Tyknij(Time.deltaTime); } }
#endif
