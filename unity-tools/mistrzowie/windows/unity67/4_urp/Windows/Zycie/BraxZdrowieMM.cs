#if BRAX_WINDOWS
using UnityEngine;

// RANY OD ZWIERZĄT: tygrys, hieny, krokodyl, słoń, wąż. Zdrowie to to samo, co po bójce (samo wraca). Trafiony Brax zatacza się swoim nagranym ruchem, ekran na chwilę czerwienieje, a przy zerze pada
// i budzi się w szpitalu kilka godzin później. Ciosy i kopnięcia gracza trafiają też zwierzęta.
public sealed class BraxZdrowieMM : MonoBehaviour
{
    public static BraxZdrowieMM Jest { get; private set; } public static bool Lezy => Jest && Jest.padl > 0f || BraxUpadekMM.Trwa; public static bool Zyje => !Jest || Jest.padl <= 0f;
    float blysk, trafiony, padl, czern, ostatni = -99f; Vector3 skad; string kto = ""; bool obudz;
    void Awake() { Jest = this; } void OnDestroy() { if (Jest == this) Jest = null; } void OnEnable() { BraxGymPlayer.OnCios += Cios; } void OnDisable() { BraxGymPlayer.OnCios -= Cios; }
    void Cios(Vector3 p, Vector3 f, bool noga) { if (!BraxWalkaMM.Aktywna) if (Natura.Cios(p, f, noga)) BraxGlosy.Zagraj(noga ? BraxGlosy.Kop : BraxGlosy.Cios, p + f + Vector3.up, .8f); }

    // WYSPA GRA BEZ LUDZI MIASTA (BraxZycie): zdrowie i ciało gracza muszą działać same. Bez tego żadne zwierzę na wyspie nie robiło Braxowi krzywdy (właściciel 28.12.2026, 18:39: „atakują, to atakują”).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Czysto() { Jest = null; }
    static BraxZdrowieMM Daj() { if (!Jest) { var o = new GameObject("BRAXHORN zdrowie"); DontDestroyOnLoad(o); o.AddComponent<BraxZdrowieMM>(); } return Jest; }
    float wlasne = 100f; public static float Hp { get { var w = BraxWalkaMM.Jest; return w ? w.Zdrowie : Jest ? Jest.wlasne : 100f; } set { var w = BraxWalkaMM.Jest; if (w) w.Zdrowie = value; else Daj().wlasne = Mathf.Clamp(value, 0f, 100f); } }
    /// <summary>nagroda za Aurelię: przez tydzień rany bolą o połowę mniej</summary>
    public static float Twardy => BraxAurelia.Zdobyta ? .55f : 1f;
    BraxCialo wC; BraxGymPlayer wG; BraxCialo Cialo(BraxGymPlayer g) { var w = BraxWalkaMM.Jest; if (w && w.cialoGracza) return w.cialoGracza; if (wG != g) { wG = g; wC = g ? g.GetComponentInChildren<BraxCialo>(true) : null; } return wC; }
    static float KK => BraxZycie.Jest ? BraxZycie.Jest.K : 1.2944444f; static bool Poza(BraxGymPlayer g) => !g || g.Martwy || g.championsCar || g.vessel || BraxWalkaMM.Aktywna || BraxWejscieMM.Trwa;

    /// <summary>spadł ze skały: ciało już liczy fizyka; true, gdy tego nie przeżył i dalej prowadzi go zdrowie (ściemnienie, ratownicy)</summary>
    public static bool Upadl(float ile, BraxLotMM l) { var j = Daj(); if (j.padl > 0f) return true; j.ostatni = Time.time; j.kto = "Upadek"; Hp -= ile * Twardy; j.blysk = Mathf.Max(j.blysk, Mathf.Clamp01(.2f + ile / 55f)); if (ile > 22f) Krew.Sprysk(Klatka_, Vector3.up, Mathf.Clamp(ile / 45f, .4f, 1.2f)); if (Hp > 0f) return false; j.lot = l; j.padl = .001f; j.czernOd = 3.8f; j.wstajeOd = 5.8f; Krew.Rozlej(l ? l.Miednica : Cialo_, 1.6f * KK, 120f); return true; }
    // odskok po ciosie rozłożony na ćwierć sekundy: wcześniej ciało przeskakiwało o metr w jednej klatce (właściciel 28.12.2026, 21:14: „trochę odskok może być”)
    Vector3 pcha; public static void Odepchnij(Vector3 o) { var j = Daj(); j.pcha = Vector3.ClampMagnitude(j.pcha + o, 1.9f * KK); }
    void Pchnij(BraxGymPlayer g, float dt) { if (pcha.sqrMagnitude < 1e-5f) return; if (!g.body || !g.body.enabled || trzyma || g.championsCar || g.vessel) { pcha = Vector3.zero; return; } var k = pcha * (1f - Mathf.Exp(-dt * 10f)); pcha -= k; g.body.Move(k + Vector3.down * (dt * .6f)); }
    /// <summary>uderzenie w aucie (koziołkowanie, spadek ze skarpy): boli, ale kierowca zostaje za kierownicą</summary>
    public static void Potluczony(float ile) { var j = Daj(); if (j.padl > 0f || Time.time - j.ostatni < .35f) return; j.ostatni = Time.time; Hp = Mathf.Max(6f, Hp - ile * Twardy); j.blysk = Mathf.Max(j.blysk, Mathf.Clamp01(.25f + ile / 45f)); }

    /// <summary>zwierzę trafiło gracza; true, gdy Brax padł</summary>
    // KTO MOŻE ZABIĆ (właściciel 28.12.2026, 23:54: „tygrys zabija, to nie znaczy, że też słoń zabija”). Reszta zwierząt najwyżej odepchnie i potłucze: zdrowie nie schodzi od nich poniżej 25. Nie zmieniać bez jego słowa.
    static readonly string[] Zabojcy = { "Tygrys", "Hiena", "Koro", "Rekin", "Krokodyl" };
    public static bool Zran(float ile, Vector3 skad, string kto)
    {
        var g = BraxChampionsGry.Gracz; if (Poza(g)) return false; var j = Daj(); if (j.padl > 0f || j.trzyma || Time.time - j.ostatni < .5f) return false; ile *= Twardy; if (Natura.GraczAuto || System.Array.IndexOf(Zabojcy, kto) < 0) { if (kto == "Slon") { var od = g.transform.position - skad; od.y = 0f; Odepchnij(od.normalized * 1.7f * KK); } ile = Mathf.Clamp(Mathf.Min(ile, 16f), 0f, Mathf.Max(0f, Hp - 25f)); }
        j.ostatni = Time.time; j.skad = skad; j.kto = kto; Hp -= ile; j.blysk = 1f; BraxGlosy.Zagraj(BraxGlosy.Cios, g.transform.position + Vector3.up * 1.2f, 1f); var d = g.transform.position - skad; d.y = 0f; d.Normalize(); Odepchnij(d * Mathf.Clamp(ile * .016f, .12f, .9f) * KK); Krew.Sprysk(g.transform.position + Vector3.up * 1.25f * KK, d, Mathf.Clamp(ile / 30f, .4f, 1.4f)); if (ile > 9f) Krew.Rozlej(g.transform.position + d * .4f, Mathf.Lerp(.35f, 1.1f, ile / 50f) * KK, 90f);
        var c = j.Cialo(g); bool koniec = Hp <= 0f;
        // śmierć na stoku: nagrany upadek jest zrobiony na płaskiej podłodze, więc na zboczu ciało chowało się w ziemi (właściciel 28.12.2026, 22:09: „pod ziemię się zapadł”). Teraz pada bezwładnie na prawdziwy grunt.
        if (koniec && c && c.gotowe && !BraxUpadekMM.Trwa) { c.enabled = true; if (c.Ruch == null) c.PrzejmijPoze(); c.PrzejmijPoze(); var l = BraxLotMM.Rzuc(c, g.transform, (d * 2.9f + Vector3.up * 1.3f) * KK, Vector3.Cross(Vector3.up, d) * 3.2f, KK); if (l) { l.trzymaj = l.stoki = true; j.lot = l; if (g.body) g.body.enabled = false; j.trafiony = 0f; j.padl = .001f; j.czernOd = 4.4f; j.wstajeOd = 6.4f; g.MoveInput("0,0"); Krew.Rozlej(g.transform.position, 1.8f * KK, 120f); BraxGlosy.Zagraj(BraxGlosy.Upadek, g.transform.position, .8f); return true; } }
        if (c) { c.enabled = true; c.Graj(koniec ? "Pada" : ile > 30f ? "TrafCialo" : "TrafGlowa2", .07f, koniec ? 1.4f : 1.3f, true); c.Wstrzasnij(d, .9f); j.trafiony = koniec ? 0f : .62f; } if (koniec) { j.padl = .001f; g.MoveInput("0,0"); Krew.Rozlej(g.transform.position, 2.2f * KK, 120f); return true; } return false;
    }

    // ---------------- KORO: taranuje, tłucze, podnosi, szarpie, rzuca (właściciel 28.12.2026, 18:45, 19:15–19:16) ----------------
    // Całą sceną rządzi BraxKoro, tu jest tylko ciało gracza: od pierwszego uderzenia liczy je fizyka (BraxLotMM), aż do ściemnienia.
    Transform trzyma; float trzymaOd, czernOd = 3.4f, wstajeOd = 5.4f; BraxLotMM lot; bool plama; public static bool Trzymany => Jest && Jest.trzyma; public static Vector3 Klatka_ => Jest && Jest.lot ? Jest.lot.Klatka : BraxChampionsGry.Gracz ? BraxChampionsGry.Gracz.transform.position + Vector3.up * (1.35f * KK) : Vector3.zero; public static Vector3 Cialo_ => Jest && Jest.lot ? Jest.lot.Miednica : BraxChampionsGry.Gracz ? BraxChampionsGry.Gracz.transform.position + Vector3.up : Vector3.zero;
    /// <summary>początek sceny: cios barkiem zwala z nóg; false, gdy gracza nie można teraz złapać</summary>
    public static bool Powal(Transform kto_, Vector3 v, string gatunek, float obrot = -3f)
    {
        var g = BraxChampionsGry.Gracz; if (Poza(g)) return false; var j = Daj(); if (j.padl > 0f || j.trzyma) return false; var c = j.Cialo(g); if (!c || !c.gotowe) return false; j.trzyma = kto_; j.trzymaOd = Time.time; j.kto = gatunek; j.ostatni = Time.time; j.skad = kto_.position; j.plama = false; g.MoveInput("0,0"); if (g.body) g.body.enabled = false;
        c.enabled = true; if (c.Ruch == null) c.PrzejmijPoze(); c.PrzejmijPoze(); j.lot = BraxLotMM.Rzuc(c, g.transform, v, Vector3.Cross(Vector3.up, v.normalized) * obrot, KK); if (!j.lot) { j.trzyma = null; if (g.body) g.body.enabled = true; return false; } j.lot.trzymaj = true; j.Rana(v.normalized, .5f, 14f); return true;
    }
    void Rana(Vector3 kier, float sila, float ile) { blysk = Mathf.Max(blysk, .35f + .5f * sila); ostatni = Time.time; Hp = Mathf.Max(1f, Hp - ile * Twardy); var p = lot ? lot.Klatka : Cialo_; for (int i = 0; i < 2; i++) Krew.Sprysk(p + Random.insideUnitSphere * .22f * KK, (kier + Random.insideUnitSphere * .8f).normalized, 1.25f * sila); Krew.Rozlej(new Vector3(p.x, p.y, p.z) + kier * .3f, Mathf.Lerp(.5f, 1.5f, sila) * KK, 150f); BraxGlosy.Zagraj(BraxGlosy.Cios, p, Mathf.Clamp01(.6f + .5f * sila)); }
    /// <summary>cios pięściami w leżącego</summary>
    public static void Tlucz(Vector3 kier, float sila) { var j = Jest; if (!j || !j.trzyma || !j.lot) return; j.lot.Impuls((Vector3.down * 2.2f + Vector3.up * 3.4f * sila + kier * 1.1f) * KK, 1.35f, .55f); j.Rana(kier, sila, 16f); }
    /// <summary>goryl bierze go w obie dłonie; od tej chwili ciało wisi i macha</summary>
    public static void Podnies(Transform a, Transform b) { var j = Jest; if (!j || !j.lot) return; j.lot.uA = a; j.lot.uB = b; j.ostatni = Time.time; }
    /// <summary>widzi, że zwierzę staje na łapach: podnosi ręce, cofa się i odwraca przodem do niego</summary>
    public static void Zaslon(Vector3 skad, float dt) { var g = BraxChampionsGry.Gracz; var j = Daj(); if (!g || j.trzyma || j.padl > 0f) return; var c = j.Cialo(g); var d = skad - g.transform.position; d.y = 0f; if (d.sqrMagnitude > .01f) g.transform.rotation = Quaternion.RotateTowards(g.transform.rotation, Quaternion.LookRotation(d), 620f * dt); if (g.body && g.body.enabled) g.body.Move(-d.normalized * (1.15f * KK * dt) + Vector3.down * dt); if (c && c.gotowe && j.trafiony <= 0f) { c.enabled = true; if (c.Ruch == null) c.PrzejmijPoze(); c.Graj("Blok", .10f, 1.25f, true); c.Wstrzasnij(-d.normalized, .35f); j.trafiony = .9f; } }
    /// <summary>walka o życie na ziemi: gdzie jest pysk, ile Brax ma siły i co zwierzę trzyma w zębach (-1 nic)</summary>
    public static void Bron(Vector3 pysk, float sila, int gryzie) { var j = Jest; if (!j || !j.lot || !j.trzyma) return; j.lot.pysk = pysk; j.lot.sila = sila; j.lot.gryzie = gryzie; }
    public static BraxLotMM Lot_ => Jest ? Jest.lot : null;
    /// <summary>ugryzienie bez szarpania całym ciałem: rana i krew w złapanym miejscu</summary>
    public static void Ugryz(Vector3 p, Vector3 kier, float ile) { var j = Jest; if (!j || !j.trzyma) return; j.blysk = Mathf.Max(j.blysk, .7f); j.ostatni = Time.time; Hp = Mathf.Max(1f, Hp - ile * Twardy); for (int i = 0; i < 2; i++) Krew.Sprysk(p, (kier + Random.insideUnitSphere * .8f).normalized, .55f); Krew.Rozlej(new Vector3(p.x, p.y, p.z) + kier * .2f, .75f * KK, 150f); BraxGlosy.Zagraj(BraxGlosy.Cios, p, .7f); }
    /// <summary>ostatnie ugryzienie: ciało zostaje tam, gdzie leży, dalej ściemnienie i ratownicy</summary>
    public static void Dobij() { var j = Jest; if (!j || !j.trzyma) return; if (j.lot) { j.lot.sila = 0f; j.lot.gryzie = -1; } j.trzyma = null; Hp = 0f; j.padl = .001f; j.czernOd = 3.8f; j.wstajeOd = 5.8f; Krew.Rozlej(Cialo_, 2.4f * KK, 160f); }
    /// <summary>szarpnięcie w dłoniach</summary>
    public static void Szarpnij(Vector3 kier, float sila) { var j = Jest; if (!j || !j.trzyma || !j.lot) return; j.lot.Impuls(kier.normalized * (3.2f * sila * KK), 1.5f, 1.9f); j.Rana(kier.normalized, sila, 12f); }
    public static void Pusc() { var j = Jest; if (!j || !j.trzyma) return; j.trzyma = null; if (j.lot) j.lot.Skoncz(); j.lot = null; var g = BraxChampionsGry.Gracz; var c = j.Cialo(g); if (c) c.enabled = false; if (g && g.body) g.body.enabled = true; }
    /// <summary>wyrzut w powietrze: ciało leci bezwładnie, spada, toczy się i już nie wstaje</summary>
    public static void Rzuc(Vector3 v)
    {
        var j = Jest; var g = BraxChampionsGry.Gracz; if (!j || !j.trzyma || !g) return; j.trzyma = null; Hp = 0f; j.padl = .001f; j.czernOd = 6.6f; j.wstajeOd = 8.4f; BraxAurelia.Nieudana(); if (!j.lot) return; j.Rana(v.normalized, 1f, 0f); j.lot.Wypusc(v, Vector3.Cross(Vector3.up, v.normalized) * 7f + Random.insideUnitSphere * 3f); BraxLotMM.Zwolnij(.36f, 1.5f);
        j.lot.naUderzenie = si => { var p = Cialo_; BraxGlosy.Zagraj(BraxGlosy.Cios, p, 1f); Krew.Rozlej(p, 2.7f * KK, 180f); Krew.Sprysk(p, Vector3.up, 1.5f); BraxKamAtak.Wstrzas(.9f); };
    }
    void Update()
    {
        BraxLotMM.Zegar(); if (trzyma && Time.time - trzymaOd > 22f) Pusc(); float dt = Time.deltaTime; blysk = Mathf.MoveTowards(blysk, 0f, dt * 1.1f); var g = BraxChampionsGry.Gracz; if (!g) return; Pchnij(g, dt); if (!BraxWalkaMM.Jest && padl <= 0f && !trzyma && Time.time - ostatni > 9f) wlasne = Mathf.Min(100f, wlasne + dt * 4f * BraxAurelia.Gojenie); if (trafiony > 0f && padl <= 0f && !trzyma) { trafiony -= dt; if (trafiony <= 0f && !BraxWalkaMM.Aktywna && !BraxWejscieMM.Trwa) { var c0 = Cialo(g); if (c0) c0.enabled = false; } }
        if (padl <= 0f) { czern = Mathf.MoveTowards(czern, 0f, dt * .7f); return; } padl += dt; g.MoveInput("0,0"); czern = Mathf.Clamp01((padl - czernOd) / 1.1f); if (padl < wstajeOd || obudz) return; obudz = true;
        if (lot) lot.Skoncz(); lot = null; if (g.visual) g.visual.localRotation = Quaternion.identity; var c1 = Cialo(g); if (c1) c1.enabled = false; string ran = kto == "Upadek" ? "Spadłeś ze skały." : Kto() + " cię pokiereszował" + (kto == "Hiena" || kto == "Zebra" || kto == "Zyrafa" || kto == "Zmija" ? "a" : "") + ".";
        if (BraxZycie.Jest)
        {   // szpital: kilka godzin później, zdrowy, z rachunkiem
            var m = BraxZycie.Jest.M("SZPITAL"); var p = m != null ? m.wejscie : g.transform.position; float h = BraxZycie.Godzina + 4f; bool jutro = h >= 30f; BraxZycie.Jest.Przeskocz(jutro ? h - 24f : h, jutro); g.TravelTo(p + Vector3.up * .1f); BraxChampionsGry.Pokaz("Obudziłeś się w szpitalu. " + ran, 6f);
        }
        else { var p = new Vector3(476.1f, 3.4f, -6868.0f); if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hp, 14f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore)) p = hp.point; g.TravelTo(p + Vector3.up * .15f, 0f); bool pol = BraxTeksty.Kod == "pl"; BraxChampionsGry.Pokaz(kto == "Koro" ? pol ? "Koro cię dorwał. Ratownicy znaleźli cię na skraju dżungli." : BraxTeksty.Swiat("Koro got you. The rescuers found you at the edge of the jungle.") : "Ratownicy znaleźli cię w dżungli. " + ran, 6f); }
        Hp = 100f; padl = 0f; czernOd = 3.4f; wstajeOd = 5.4f; obudz = false; czern = 1f; blysk = 0f; ostatni = Time.time;
    }
    string Kto() { switch (kto) { case "Tygrys": return "Tygrys"; case "Hiena": return "Hiena"; case "Krokodyl": return "Krokodyl"; case "Slon": return "Słoń"; case "Zebra": return "Zebra"; case "Zyrafa": return "Żyrafa"; case "Pyton": return "Pyton"; case "Zmija": return "Żmija"; case "Waran": return "Waran"; case "Rekin": return "Rekin"; case "Waz": return "Wąż"; case "Koro": return "Goryl Koro"; default: return "Dziki zwierz"; } }

    static Texture2D ramka; static Texture2D Ramka() { if (ramka) return ramka; const int n = 96; ramka = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = Mathf.Abs(x / (n - 1f) * 2f - 1f), b = Mathf.Abs(y / (n - 1f) * 2f - 1f), r = Mathf.Clamp01((Mathf.Sqrt(a * a * a + b * b * b) - .62f) / .75f); p[y * n + x] = new Color32(255, 255, 255, (byte)(r * r * 255f)); } ramka.SetPixels32(p); ramka.Apply(false, true); return ramka; }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || BraxWejscieMM.Trwa) return; float zdr = Hp, slab = BraxWalkaMM.Aktywna ? 0f : Mathf.Clamp01((45f - zdr) / 45f) * (.45f + .15f * Mathf.Sin(Time.time * 4.6f)), a = Mathf.Max(blysk * .85f, slab); var r = new Rect(0f, 0f, Screen.width, Screen.height); var c = GUI.color;
        if (a > .01f) { GUI.color = new Color(.55f, .02f, .01f, a); GUI.DrawTexture(r, Ramka()); } if (Time.time - ostatni < 12f && zdr < 99f && padl <= 0f && !BraxWalkaMM.Aktywna) { float H = Screen.height, s = H * .22f, x = (Screen.width - s) * .5f, y = H * .93f; GUI.color = new Color(0f, 0f, 0f, .55f); GUI.DrawTexture(new Rect(x - 2f, y - 2f, s + 4f, H * .009f + 4f), Texture2D.whiteTexture); GUI.color = zdr > 50f ? new Color(.85f, .9f, .88f) : new Color(.92f, .24f, .2f); GUI.DrawTexture(new Rect(x, y, s * zdr / 100f, H * .009f), Texture2D.whiteTexture); }
        if (czern > 0f) { GUI.color = new Color(0f, 0f, 0f, czern); GUI.DrawTexture(r, Texture2D.whiteTexture); } GUI.color = c;
    }
}
#endif
