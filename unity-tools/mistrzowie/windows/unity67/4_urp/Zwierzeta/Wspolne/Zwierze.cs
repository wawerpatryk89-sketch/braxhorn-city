// Wspolna czesc wszystkich zwierzat: przejscia miedzy animacjami z GLB, dzwieki, chodzenie po terenie, poziomy szczegolow.
// Nie uzywa zadnych wlasnych shaderow ani materialow. Wyglad bierze sie w calosci z pliku GLB.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public abstract class Zwierze : MonoBehaviour
{
    [Serializable] public class Dzwiek { public string nazwa; public AudioClip[] klipy; }

    [Header("Zachowanie")]
    [Tooltip("Odznacz, jesli zwierzeciem steruje inny skrypt")] public bool samodzielne = true;
    [Tooltip("Puste = kamera glowna")] public Transform gracz;
    public float zauwaza = 4f, ucieka = 1.8f, promien = 12f;
    public LayerMask podloze = ~0;
    [Header("Dzwieki")]
    [Range(0f, 1f)] public float glosnosc = 1f;
    [Tooltip("Miekkie kroki po piasku zamiast twardych")] public bool poPiasku = false;
    [Header("Wypelnia menu Zwierzeta > Zbuduj prefaby")]
    public AnimationClip[] klipy;
    public Dzwiek[] dzwieki;

    // ---- bryla ciala zmierzona z siatek GLB (metry modelu od punktu zero): przod, tyl, polowa szerokosci, wysokosc srodka. Od niej zalezy omijanie, odstep i zderzenia (wlasciciel, 26.12.2026, 22:21: "slonie wchodza miedzy drzewa, wchodza w siebie")
    public struct Bryla { public float przod, tyl, szer, srodek; public Bryla(float p, float t, float s, float y) { przod = p; tyl = t; szer = s; srodek = y; } }
    static readonly Dictionary<string, Bryla> Bryly = new Dictionary<string, Bryla> { { "Slon", new Bryla(2.25f, 1.75f, .86f, 1.75f) }, { "Zyrafa", new Bryla(1.15f, 1.15f, .42f, 1.75f) }, { "Zebra", new Bryla(1.2f, .84f, .27f, .95f) }, { "Tygrys", new Bryla(.92f, .8f, .24f, .55f) }, { "Hiena", new Bryla(.72f, .48f, .18f, .55f) }, { "Krokodyl", new Bryla(1.35f, 2.4f, .36f, .32f) }, { "Malpa", new Bryla(.14f, .2f, .13f, .22f) }, { "ZolwOlbrzymi", new Bryla(.75f, .8f, .42f, .42f) }, { "ZolwMorski", new Bryla(.55f, .6f, .4f, .2f) } };
    public static Bryla BrylaDla(string n) { Bryla b; return Bryly.TryGetValue(n, out b) ? b : new Bryla(.3f, .3f, .15f, .2f); }
    [NonSerialized] public Bryla B; bool zBryla; protected bool wMiejscu; float zatkany;
    public float Przod { get { return B.przod * skala; } } public float Tyl { get { return B.tyl * skala; } } public float Szer { get { return B.szer * skala; } }
    /// wielkosc wzgledem modelu; ustawia ja tez Stado, bo skaluje sztuke dopiero po jej stworzeniu (przedtem krok byl za krotki o 30 procent i stopy sie slizgaly)
    public void NowaSkala(float s)
    {
        skala = s; if (!zBryla) return; var c = GetComponent<CapsuleCollider>(); if (!c) { c = gameObject.AddComponent<CapsuleCollider>(); var rb = GetComponent<Rigidbody>(); if (!rb) rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; gameObject.layer = 2; }
        c.direction = 2; c.radius = B.szer; c.height = B.przod + B.tyl; c.center = new Vector3(0f, B.srodek, (B.przod - B.tyl) * .5f);
    }

    // ---- ruch jak u zywego: zadne zwierze nie rusza ani nie staje w jednej chwili i nie obraca sie jak na talerzu (wlasciciel, 26.12.2026, 23:48: "zle sie ruszaja")
    [NonSerialized] public Postawa postawa; [NonSerialized] public bool WPowietrzu; [NonSerialized] public float LotKat, LotU = -1f;
    /// <summary>jedna klatka lotu: łapy odrywają się od ziemi, przód idzie w górę przy wybiciu i w dół przy lądowaniu, zegar biegu stoi (właściciel 28.12.2026: „tygrys skacze jak zepsuty”)</summary>
    public void KlatkaLotu(float u, float vy, float vh)
    {
        WPowietrzu = u > .02f && u < .97f; LotU = u; LotKat = Mathf.Clamp(-Mathf.Atan2(vy, Mathf.Max(.5f, vh)) * Mathf.Rad2Deg * .85f, -36f, 30f); if (teraz >= 0 && stan == "Biegnie" && !stare) { odtwarzane[teraz].SetTime(Mathf.Lerp(.07f, .24f, u)); odtwarzane[teraz].SetSpeed(0); }
    }
    public void KoniecLotu() { if (LotU < 0f) return; WPowietrzu = false; LotU = -1f; LotKat = 0f; if (teraz >= 0 && !stare) odtwarzane[teraz].SetSpeed(1); }
    /// <summary>jak zwawo chodzi (animacja i predkosc razem, stopy sie nie slizgaja)</summary>
    protected virtual float Zwawosc { get { return 1f; } }
    protected virtual bool Miekko { get { return false; } } float tempoT, katV; protected float rozped = 1f; public float GruntY(Vector3 p) { return Ziemia(p).y; }
    Vector3 skokOd, skokDo; float skokT = -1f, skokIle, skokWys; Action skokPo; public bool Skacze_ { get { return skokT >= 0f || czekaOd > 0f; } }
    /// skok po luku: wybicie, lot z wyciagnietym cialem i miekkie ladowanie; po wszystkim wola "po"
    /// Najpierw na cztery nogi i przodem do celu, dopiero potem wybicie: skok z lezenia albo bokiem wygladal, jakby tygrys lecial na boku w powietrzu (wlasciciel, 28.12.2026, 19:00)
    protected virtual bool NaNogach { get { return stan != "Spi"; } } float czekaOd = -1f, czWys, czPr; Vector3 czDo; Action czPo;
    void PrzedSkokiem(float dt)
    {
        var d = czDo - transform.position; d.y = 0f; float kat = d.sqrMagnitude < .01f ? 0f : Vector3.Angle(transform.forward, d); bool stoi = NaNogach; if (!stoi && stan == "Spi") Graj("Stoi", 3f, .5f); if (stoi && kat > 26f) { katV = 0f; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 330f * dt); }
        if ((!stoi || kat > 26f) && Time.time - czekaOd < 3f) return; czekaOd = -1f; if (stoi) Wybij(czDo, czWys, czPr, czPo); else { var po = czPo; if (po != null) po(); }
    }
    public void Skocz(Vector3 dokad, float wysoko, float predkosc, Action po = null)
    {
        if (skokT >= 0f) return; var d = dokad - transform.position; d.y = 0f; if (NaNogach && (d.sqrMagnitude < .01f || Vector3.Angle(transform.forward, d) <= 26f)) { czekaOd = -1f; Wybij(dokad, wysoko, predkosc, po); return; }
        czDo = dokad; czWys = wysoko; czPr = predkosc; czPo = po; czekaOd = Mathf.Max(.001f, Time.time); if (stan == "Spi") Graj("Stoi", 3f, .5f); else if (stan != "Stoi") Graj("Stoi", 3f, .16f); else koniec = t + 3f; zlecone = "Stoi"; tempoT = 0f;
    }
    void Wybij(Vector3 dokad, float wysoko, float predkosc, Action po) { skokOd = transform.position; skokDo = dokad; float d = Vector3.Distance(skokOd, skokDo); skokIle = Mathf.Clamp(d / Mathf.Max(1f, predkosc * skala), .26f, .95f); skokWys = wysoko * skala; skokT = 0f; skokPo = po; if (stan != "Biegnie") Graj("Biegnie", 9f, .12f); else koniec = t + 9f; zlecone = "Biegnie"; }
    void Lot(float dt)
    {
        skokT += dt; float u = Mathf.Clamp01(skokT / skokIle); var p = Vector3.Lerp(skokOd, skokDo, u); p.y = Mathf.Lerp(skokOd.y, skokDo.y, u) + 4f * u * (1f - u) * skokWys; var v = skokDo - skokOd; v.y = 0f; if (v.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 420f * dt); transform.position = p;
        // w locie cialo zostaje wyciagniete: klatka z pelnego wybicia, przy ladowaniu lapy schodza sie do ziemi
        KlatkaLotu(u, (4f * skokWys * (1f - 2f * u) + skokDo.y - skokOd.y) / skokIle, v.magnitude / skokIle); if (u < 1f) return; skokT = -1f; KoniecLotu(); var po = skokPo; skokPo = null; tempoT = predkoscPoSkoku; if (po != null) po(); else Graj("Stoi", 1.2f, .25f);
    }
    float predkoscPoSkoku { get { return Vector3.Distance(skokOd, skokDo) / skokIle * .5f; } }

    /// Stado, do ktorego nalezy sztuka (ustawia Stado.cs)
    [NonSerialized] public Stado stado; protected float skala = 1f;
    protected string stan = ""; protected float t, koniec, spokoj; protected Vector3 dom, cel; protected AudioSource au;
    readonly Dictionary<string, int> nr = new Dictionary<string, int>(); readonly Dictionary<string, AudioClip[]> glosy = new Dictionary<string, AudioClip[]>();
    PlayableGraph graf; AnimationMixerPlayable mikser; AnimationClipPlayable[] odtwarzane; float[] wagi; int teraz = -1; float przejscie = .2f; Animation stare;

    // ---- charakter (Charakter.cs): zwierze samo decyduje, co robi; te metody to jedyne, czego mozg uzywa
    public static readonly List<Zwierze> Wszystkie = new List<Zwierze>(); [NonSerialized] public Charakter mozg; protected float mnoznik = 1f; float zamroz = -1f, przewrot, przewrotOd = -1f, bokiem; Quaternion prosto; SlonWoda trabaZWoda; float omijaj, omijajNast;
    protected virtual void OnEnable() { if (!Wszystkie.Contains(this)) Wszystkie.Add(this); } protected virtual void OnDisable() { Wszystkie.Remove(this); }
    [System.NonSerialized] string gatunek; public string Gatunek_ { get { return string.IsNullOrEmpty(gatunek) ? gatunek = GetType().Name : gatunek; } } /* po przeladowaniu kodu Unity wpisuje we wzorcu pusty napis zamiast niczego i tygrys przestawal byc tygrysem: zakaz plazy go nie dotyczyl (29.12.2026, 17:10) */ public bool mozg_Zyje { get { return mozg == null || mozg.Zyje; } } /// <summary>dzien z zycia tej sztuki, takze u gatunkow bez Charakteru (ara, zolw, waz)</summary>
    public virtual Dzien DzienZ { get { return mozg != null ? mozg.dzien : null; } }
    public float Skala { get { return skala; } } public string Stan { get { return stan; } } public bool Skonczone { get { return t >= koniec || zlecone != "" && stan != zlecone; } } public Vector3 DomP { get { return dom; } } public Vector3 CelP { get { return cel; } } string zlecone = "";
    public void Rozkaz(string s, float czas, float plynnie = .3f) { mnoznik = 1f; wMiejscu = false; if (stan == s && !Jednorazowa(s) && s != "Reaguje") koniec = t + czas; else Graj(s, czas, plynnie); zlecone = s; if (s != "Chodzi" && s != "Biegnie") tempoT = 0f; }
    /// drobnymi krokami w miejscu odwraca sie w strone punktu (duze zwierze nie kreci sie jak na talerzu)
    float wMiejscuDo; public void StanPrzodem(Vector3 p) { wMiejscuDo = Time.time + 6f; cel = p; if (stan != "Chodzi") Graj("Chodzi", 9f, .3f); else koniec = t + 9f; mnoznik = .9f; zlecone = "Chodzi"; wMiejscu = true; }
    public float KatDo(Vector3 p) { var d = p - transform.position; d.y = 0f; return d.sqrMagnitude < 1e-4f ? 0f : Vector3.Angle(transform.forward, d); }
    public void RozkazIdz(Vector3 p, bool biegiem, float tempo = 1f) { wMiejscu = false; cel = Ziemia(p); if (!biegiem) tempo = Rozpedz(p, tempo); string s = biegiem ? "Biegnie" : "Chodzi"; if (stan != s) Graj(s, 60f, biegiem ? .2f : .35f); else koniec = t + 60f; mnoznik = tempo * (biegiem ? 1f : Zwawosc); zlecone = s; }
    public void CelTeraz(Vector3 p) { cel = p; } public void ObrocDo(Vector3 p, float stopnie) { Skret(p, stopnie); } public void GlosZ(string n, float sila) { Glos(n, sila); } public Vector3 LosoweP(float r) { return Losowe(r); }
    public bool Grunt(Vector3 p, out Vector3 w) { if (stado) return stado.Grunt(p, out w) && Wolno(w); w = Ziemia(p); return Wolno(w); }
    /// po upadku zwierze nieruchomieje; te, ktore spia na stojaco, przewracaja sie na bok
    public void Zamroz(float po) { zamroz = po; string g = Gatunek_; bokiem = g == "Zebra" ? .30f : g == "Zyrafa" ? .42f : g == "Malpa" ? .06f : g == "Flaming" ? .09f : g == "Pelikan" ? .14f : 0f; if (bokiem > 0f) { przewrotOd = 0f; prosto = Quaternion.Euler(0f, transform.eulerAngles.y, 0f); przewrot = UnityEngine.Random.value < .5f ? 87f : -87f; } }
    public void Odmroz() { zamroz = -1f; przewrotOd = -1f; transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f); if (teraz >= 0) odtwarzane[teraz].SetSpeed(1); }
    void Upadek(float dt) { if (zamroz > 0f) { zamroz -= dt; if (zamroz <= 0f && teraz >= 0) odtwarzane[teraz].SetSpeed(0); } if (przewrotOd < 0f || przewrotOd >= 1f) return; przewrotOd = Mathf.Min(1f, przewrotOd + dt / .85f); float u = przewrotOd * przewrotOd; transform.rotation = prosto * Quaternion.AngleAxis(przewrot * u, Vector3.forward); var p = transform.position; p.y = Ziemia(p).y + bokiem * skala * u; transform.position = p; }
    public void Tryska() { if (!trabaZWoda) trabaZWoda = gameObject.AddComponent<SlonWoda>(); Rozkaz("Reaguje", 4.6f, .3f); trabaZWoda.Trysnij(); }

    /// Animacje, ktore maja sie zatrzymac na ostatniej klatce. Pozostale sa zapetlone.
    protected virtual bool Jednorazowa(string s) { return false; }

    protected virtual void Awake()
    {
        dom = transform.position; skala = transform.lossyScale.y; au = GetComponent<AudioSource>();
        if (!au) { au = gameObject.AddComponent<AudioSource>(); au.playOnAwake = false; au.spatialBlend = 1; au.minDistance = 1.5f; au.maxDistance = 35; }
        if (dzwieki != null) foreach (var d in dzwieki) if (d != null && d.nazwa != null) glosy[d.nazwa] = d.klipy;
        zBryla = Bryly.ContainsKey(Gatunek_); B = BrylaDla(Gatunek_); NowaSkala(skala); Poziomy(gameObject); var gat = Gatunek.Dla(Gatunek_); if (gat != null && samodzielne) mozg = new Charakter(this, gat); if (Miekko || Postawa.Wlaczona(Gatunek_)) postawa = Postawa.Dla(this);
        stare = GetComponentInChildren<Animation>(true);
        if (stare) { foreach (AnimationState s in stare) s.wrapMode = Jednorazowa(s.name) ? WrapMode.ClampForever : WrapMode.Loop; return; }
        var an = GetComponentInChildren<Animator>(true);
        if (!an || klipy == null || klipy.Length == 0) { Debug.LogError(name + ": brak animacji. Uzyj menu Zwierzeta > Zbuduj prefaby.", this); enabled = false; return; }
        an.applyRootMotion = false; graf = PlayableGraph.Create(name); mikser = AnimationMixerPlayable.Create(graf, klipy.Length); odtwarzane = new AnimationClipPlayable[klipy.Length]; wagi = new float[klipy.Length];
        for (int i = 0; i < klipy.Length; i++) { odtwarzane[i] = AnimationClipPlayable.Create(graf, klipy[i]); graf.Connect(odtwarzane[i], 0, mikser, i); nr[klipy[i].name] = i; }
        if (Odmiany) { chody = new bool[klipy.Length]; for (int i = 0; i < klipy.Length; i++) chody[i] = Array.IndexOf(KlipyChodu, klipy[i].name) >= 0; }
        var wy = AnimationPlayableOutput.Create(graf, "ruch", an); wy.SetSourcePlayable(mikser); graf.Play();
    }
    protected virtual void OnDestroy() { if (graf.IsValid()) graf.Destroy(); }

    protected virtual void Graj(string s, float czas, float plynnie = .22f)
    {
        stan = s; t = 0; koniec = czas; mnoznik = 1f; zlecone = ""; wMiejscu = false; stoiKlip = false; ruchM = 1f; stoiCzas = 0f;
        if (stare) { stare[s].time = 0; stare.CrossFade(s, plynnie); return; }
        int i; if (!nr.TryGetValue(odm = Klip(s), out i)) { Debug.LogWarning(name + ": nie ma animacji " + s, this); return; }
        if (i != teraz || Jednorazowa(s)) { odtwarzane[i].SetTime(0); odtwarzane[i].SetTime(0); odtwarzane[i].SetSpeed(1); }
        teraz = i; przejscie = plynnie; if (plynnie <= 0f) for (int k = 0; k < wagi.Length; k++) wagi[k] = k == i ? 1 : 0;
    }

    // ---- ODMIANY RUCHU (wlasciciel, 29.12.2026, 14:41 i 14:45: "ruch naturalny, bez deformacji", proba na tygrysach). Jeden stan ma kilka klipow: chod, skradanie, klus; sen i lezenie z podniesiona glowa.
    // Wszystkie chody maja wspolna faze (0 = lewa tylna dotyka ziemi) i ida w jednym takcie, wiec przy zmianie kroku nogi sie nie placza (dokumentacja Unity, Blend Trees: klipy musza miec te same chwile stop w czasie znormalizowanym).
    protected virtual bool Odmiany { get { return false; } } static readonly string[] KlipyChodu = { "Chodzi", "Skrada", "Trucht", "Biegnie" }; bool[] chody; string odm = ""; double faza; protected float Faza { get { return (float)faza; } }
    /// ktory klip gra teraz w tym stanie
    protected virtual string Klip(string s) { return s; }
    /// ile razy szybciej gra klip, zeby lapy nie jechaly po ziemi (predkosc chodu / predkosc klipu)
    protected virtual float TempoKlipu { get { return 1f; } }
    /// daleka droga: moze pojsc klusem zamiast chodem
    protected virtual float Rozpedz(Vector3 p, float tempo) { return tempo; }
    public float WagaKlipu(string s) { int i; return wagi != null && nr.TryGetValue(s, out i) ? wagi[i] : 0f; }
    void Kroki_(float dt, float tm)
    {
        if (teraz < 0 || chody == null) return; if (klipy[teraz].name == odm) { string n = Klip(stan); int j; if (n != odm && nr.TryGetValue(n, out j)) { odm = n; if (!chody[j]) { odtwarzane[j].SetTime(0); odtwarzane[j].SetTime(0); odtwarzane[j].SetSpeed(1); } teraz = j; przejscie = chody[j] ? .45f : 1.1f; } }
        if (chody[teraz] && !stoiKlip) { float w = 0f; for (int k = 0; k < chody.Length; k++) if (chody[k]) w += wagi[k]; if (w <= 0f) faza = .58; /* rusza od tej chwili kroku, w ktorej lapy sa najblizej postawy stojacej */ faza += dt * tm * TempoKlipu / Mathf.Max(.1f, klipy[teraz].length); faza -= Math.Floor(faza); }
        for (int k = 0; k < chody.Length; k++) if (chody[k] && (k == teraz || wagi[k] > 0f)) { odtwarzane[k].SetSpeed(0); odtwarzane[k].SetTime(faza * klipy[k].length); }
    }

    // stan juz jest nowy (np. bieg), ale cialo najpierw robi cos innego (np. staje na nogi)
    protected void NajpierwKlip(string s, float plynnie) { if (stare) { if (stare[s]) stare.CrossFade(s, plynnie); return; } int i; if (s == stan) s = odm = Klip(s); if (!nr.TryGetValue(s, out i)) return; if (i != teraz) { odtwarzane[i].SetTime(0); odtwarzane[i].SetTime(0); } odtwarzane[i].SetSpeed(1); teraz = i; przejscie = plynnie; }
    protected virtual void Update()
    {
        float dt = Time.deltaTime; bool idzie = teraz >= 0 && (stan == "Chodzi" || stan == "Biegnie"); float tm = Miekko && idzie ? mnoznik * Mathf.Clamp(rozped, .25f, 1.15f) : mnoznik; t += idzie ? dt * tm : dt; spokoj -= dt; if (idzie && skokT < 0f && !Odmiany) odtwarzane[teraz].SetSpeed(tm); if (Odmiany) Kroki_(dt, idzie && skokT < 0f ? tm : 0f); Upadek(dt);
        if (teraz >= 0)
        {
            float suma = 0; for (int k = 0; k < wagi.Length; k++) { wagi[k] = Mathf.MoveTowards(wagi[k], k == teraz ? 1 : 0, przejscie > 0 ? dt / przejscie : 1); suma += wagi[k]; }
            for (int k = 0; k < wagi.Length; k++) mikser.SetInputWeight(k, suma > 0 ? wagi[k] / suma : (k == teraz ? 1 : 0));
            if (Jednorazowa(stan) && odtwarzane[teraz].GetTime() >= klipy[teraz].length - .002f) { odtwarzane[teraz].SetTime(klipy[teraz].length - .002f); odtwarzane[teraz].SetSpeed(0); }
        }
        if (skokT >= 0f) { Lot(dt); if (mozg != null) mozg.Mysl(dt); stoiKlip = false; return; } if (czekaOd > 0f) PrzedSkokiem(dt); if (NaAucie) return; var bylo = transform.position; Zachowanie(dt); NieWMiejscu(bylo, dt); Rozejdz(); Rozpychaj(dt); ZBudowli(); ZAut(dt);
    }
    // ---- zadne zwierze nie przebiera nogami w miejscu (wlasciciel, 28.12.2026, 21:03: "chodzi w miejscu"): zablokowane staje, a gdy ruszy, wraca do kroku
    bool stoiKlip; float ruchM = 1f, stoiCzas; float obejdzDo = -1f, obejdzKat; public bool StoiKlip { get { return stoiKlip; } }
    void NieWMiejscu(Vector3 bylo, float dt)
    {
        if (dt <= 0f || stare || SamoSteruje || Skacze_ || stan != "Chodzi" && stan != "Biegnie" || !nr.ContainsKey("Stoi")) { stoiKlip = false; ruchM = 1f; stoiCzas = 0f; return; }
        var d = transform.position - bylo; d.y = 0f; ruchM = Mathf.Lerp(ruchM, d.magnitude / dt / Mathf.Max(.2f, skala), 1f - Mathf.Exp(-dt * 7f));
        // obrot w miejscu: kto ma lapy trzymajace ziemie (Postawa), ten stoi i przestawia je krokami, zamiast przebierac nimi w zwolnionym chodzie (29.12.2026, 00:40: "slizgaja sie")
        if (wMiejscu) { stoiCzas = 0f; if (postawa && Postawa.L[0] > .5f) { if (!stoiKlip) { stoiKlip = true; NajpierwKlip("Stoi", .25f); } } else if (stoiKlip) { stoiKlip = false; NajpierwKlip(stan, .3f); } return; }
        stoiCzas = ruchM < .16f ? stoiCzas + dt : 0f; if (!stoiKlip && stoiCzas > .22f) { stoiKlip = true; NajpierwKlip("Stoi", .32f); } else if (stoiKlip && ruchM > .24f) { stoiKlip = false; NajpierwKlip(stan, .28f); }
    }
    /// poza zasiegiem drapieznika (malpa wysoko na pniu): nie wybiera sie go na zdobycz, a poscig za nim sie konczy
    public virtual bool Niedostepne { get { return false; } }
    /// jak gleboko moze wejsc do wody, w wysokosciach zwierzecia (tygrys lubi wode i w upal kladzie sie w niej po szyje)
    [NonSerialized] public float Brodz;
    /// samo prowadzi swoj ruch (malpa na pniu albo w drodze na pien): stado go nie rozsuwa i nie „ratuje” z drzewa
    public virtual bool SamoSteruje { get { return false; } }
    protected bool MaKlip(string s) { return stare ? stare[s] != null : nr.ContainsKey(s); }
    /// predkosc odtwarzania biezacego klipu (wspinanie: krok musi sie zgadzac z droga po pniu)
    protected void Tempo(float ile) { if (stare) { if (stare[stan] != null) stare[stan].speed = ile; } else if (teraz >= 0) odtwarzane[teraz].SetSpeed(ile); }
    /// zwierze jedzie na masce auta: pozycje ustawia SkokNaMaske
    [NonSerialized] public bool NaAucie;
    protected abstract void Zachowanie(float dt);

    // ---- dzwieki
    AudioSource gardlo; protected AudioClip[] Klipy(string nazwa) { AudioClip[] k; return glosy.TryGetValue(nazwa, out k) ? k : null; }
    protected void Glos(string nazwa, float sila)
    {
        var k = Klipy(nazwa); if (k == null || k.Length == 0) return; var c = k[UnityEngine.Random.Range(0, k.Length)]; if (!c) return;
        if (postawa) postawa.Glos(nazwa, c.length); if (nazwa == "Ryk" || nazwa == "Warczenie" || nazwa == "Syk" || nazwa == "Pomruk" || nazwa == "Trabienie") { if (!gardlo) { gardlo = gameObject.AddComponent<AudioSource>(); gardlo.playOnAwake = false; gardlo.spatialBlend = 1f; gardlo.dopplerLevel = 0f; gardlo.minDistance = 6f; gardlo.maxDistance = 120f; gardlo.priority = 40; } gardlo.pitch = UnityEngine.Random.Range(.93f, 1.03f); gardlo.PlayOneShot(c, Mathf.Clamp01(sila * glosnosc * (nazwa == "Ryk" ? 1.5f : 1.25f))); return; }
        au.pitch = UnityEngine.Random.Range(.97f, 1.03f); au.PlayOneShot(c, sila * glosnosc);
    }
    protected void Krok(float sila) { Glos(poPiasku && Klipy("Krok_piasek") != null ? "Krok_piasek" : "Krok", sila * UnityEngine.Random.Range(.75f, 1f)); }

    // ---- teren i ruch
    static readonly RaycastHit[] trafy = new RaycastHit[32]; static readonly Collider[] blisko_ = new Collider[24]; static TerrainCollider terenZ; static Terrain teren_;
    /// prawdziwy grunt, a nie drzewo z terenu, inne zwierze, gracz albo auto
    public static bool JestZiemia(RaycastHit h)
    {
        if (h.rigidbody || h.collider is CharacterController || h.collider is CapsuleCollider) return false; var tc = h.collider as TerrainCollider; if (!tc) return true;
        if (tc != terenZ) { terenZ = tc; teren_ = tc.GetComponent<Terrain>(); } return !teren_ || h.point.y < teren_.SampleHeight(h.point) + teren_.transform.position.y + .4f;
    }
    protected Vector3 Ziemia(Vector3 p)
    {
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, trafy, 60f, podloze, QueryTriggerInteraction.Ignore); float naj = 1e9f; Vector3 w = new Vector3(p.x, dom.y, p.z);
        for (int i = 0; i < n; i++) { var h = trafy[i]; if (h.distance < naj && JestZiemia(h) && !h.transform.IsChildOf(transform)) { naj = h.distance; w = h.point; } }
        return w;
    }
    /// dwa ciala w tym samym miejscu (wlasciciel, 28.12.2026, 21:44, film: malpy wchodza jedna w druga po zejsciu z drzewa): jedno wstaje i odchodzi obok
    float nastRozejscie;
    // CIALA NIE WCHODZA NA SIEBIE (wlasciciel 28.12.2026, 23:54: "slonie sie koliduja"): takze w marszu; dwa duze ciala, ktore sie stykaja, lagodnie zsuwaja sie na boki
    void Rozpychaj(float dt)
    {
        if (!zBryla || SamoSteruje || NaAucie || Skacze_ || Gatunek_ == "Malpa" || !Natura.Blisko(transform.position, 110f) || mozg != null && !mozg.Zyje) return; float R = 7f * skala;
        foreach (var o in Wszystkie)
        {
            if (o == this || !o.zBryla || o.SamoSteruje || o.Skacze_ || !o.isActiveAndEnabled || o.mozg != null && !o.mozg.Zyje || o.Gatunek_ != Gatunek_) continue; bool zab = mozg != null && mozg.Bawi || o.mozg != null && o.mozg.Bawi; /* w zabawie ciala sie dotykaja, ale nie wchodza jedno w drugie */ var d = transform.position - o.transform.position; d.y = 0f; if (d.sqrMagnitude > R * R) continue; float luz = MiedzyCialami(this, o), chce = (zab ? .02f : .16f) * (Szer + o.Szer); if (luz > chce) continue;
            var bok = d.sqrMagnitude > .04f ? d.normalized : transform.right; var pop = Vector3.Cross(Vector3.up, transform.forward); bok = Vector3.Slerp(bok, pop * Mathf.Sign(Vector3.Dot(bok, pop) + (GetHashCode() < o.GetHashCode() ? .01f : -.01f)), .55f); Vector3 g; var cel = transform.position + bok * Mathf.Min((chce - luz) * .5f, 1.15f * skala * dt); if (Grunt(cel, out g)) transform.position = new Vector3(cel.x, transform.position.y, cel.z);
        }
    }
    void Rozejdz()
    {
        if (Time.time < nastRozejscie) return; nastRozejscie = Time.time + UnityEngine.Random.Range(.6f, .9f); if (!zBryla || SamoSteruje || NaAucie || Skacze_ || stan == "Chodzi" || stan == "Biegnie" || !Natura.Blisko(transform.position, 70f) || mozg != null && (mozg.Poluje || !mozg.Zyje || mozg.mlode && Gatunek_ != "Malpa")) return;
        foreach (var o in Wszystkie)
        {
            if (o == this || !o.zBryla || o.SamoSteruje || !o.isActiveAndEnabled || o.mozg != null && !o.mozg.Zyje || o.Gatunek_ != Gatunek_ || GetHashCode() < o.GetHashCode() || (o.transform.position - transform.position).sqrMagnitude > 9f * skala * skala || MiedzyCialami(this, o) > -.30f * Mathf.Min(Szer, o.Szer)) continue;
            for (int i = 0; i < 10; i++) { var k = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * (Przod + o.Przod + Szer) * UnityEngine.Random.Range(1.2f, 2.2f); Vector3 g; if (!Grunt(transform.position + k, out g)) continue; if (mozg != null && mozg.dzien != null) mozg.dzien.Przerwij(); RozkazIdz(g, false, 1f); nastRozejscie = Time.time + 4f; return; }
        }
    }
    /// STROMA SKALA TO SCIANA (wlasciciel 28.12.2026, 21:44, film: tygrysy wbiegaly po pionowym klifie). Mierzy grunt przed piersia; gdy jest za stromo, zwierze staje i obchodzi, a tygrys wskakuje na niska, plaska polke.
    bool JestGrunt(Vector3 p, out Vector3 w)
    {
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, trafy, 40f, podloze, QueryTriggerInteraction.Ignore); float naj = 1e9f; w = p; for (int i = 0; i < n; i++) { var h = trafy[i]; if (h.distance < naj && JestZiemia(h) && !h.transform.IsChildOf(transform)) { naj = h.distance; w = h.point; } } return naj < 1e8f;
    }
    float nastPolka;
    bool Stromo(Vector3 ja, out Vector3 polka)
    {
        polka = default; var f = transform.forward; float L = Mathf.Max(Przod * .9f, .7f * skala); Vector3 a; bool jest = JestGrunt(ja + f * L, out a); float na = jest ? (a.y - ja.y) / L : 9f; if (na < .82f && na > -1.25f) return false;
        if (na < 0f) { Vector3 t; if (JestGrunt(ja - f * (.45f * skala), out t) && t.y - ja.y > .40f * skala) return false; return true; }      // juz na zboczu: w dol wolno zejsc
        if (Gatunek_ == "Tygrys" && Time.time > nastPolka && skokT < 0f && czekaOd < 0f) { nastPolka = Time.time + .6f; for (int i = 0; i < 4; i++) { Vector3 b, c; float x = L + (.5f + i * .7f) * skala; if (!JestGrunt(ja + f * x, out b)) continue; float h = b.y - ja.y; if (h < .45f * skala || h > 2.1f * skala || !JestGrunt(ja + f * (x + .9f * skala), out c) || Mathf.Abs(c.y - b.y) > .38f * skala || !Wolno(b)) continue; polka = b; return true; } }
        return true;
    }
    /// czy zwierze stoi w pniu albo w skale
    public bool Uwiezlo { get { if (!zBryla || SamoSteruje) return false; var f = transform.forward; for (int k = 0; k < 3; k++) { var p = transform.position + f * (k == 0 ? Przod - Szer : k == 1 ? 0f : -(Tyl - Szer)); int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * (Szer + .5f * skala), Szer * .55f, blisko_, podloze, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!blisko_[i].attachedRigidbody && !(blisko_[i] is CharacterController) && !blisko_[i].transform.IsChildOf(transform)) return true; } return false; } }
    /// czy cale cialo zmiesci sie w tym miejscu: zadnego drzewa, skaly ani innego zwierzecia, takze takiego, ktore dopiero tam idzie
    // BUDYNKI, TARASY, POMOSTY I SCHODY NIE SA DLA ZWIERZAT (wlasciciel, 29.12.2026, 00:40: tygrysy na tarasie przystani, leb w slupie). Podloga z pliku kolizje_budowli nie jest dla nich ziemia: nie wybieraja tam celu,
    // nie wchodza na nia w marszu, a kto juz tam stoi, schodzi najblizsza droga. Malpy i ptaki moga.
    static readonly Dictionary<Collider, bool> budowle = new Dictionary<Collider, bool>(); static readonly RaycastHit[] trafyB = new RaycastHit[12]; int ladowe = -1; float nastBud;
    static bool Budowla(Collider c) { bool w; if (budowle.TryGetValue(c, out w)) return w; w = false; for (var t = c.transform; t; t = t.parent) if (t.name.StartsWith("KOL_") && (t.name.Contains("most_") && !t.name.Contains("pomost") || t.name.Contains("ruiny") || t.name.Contains("obozowisko") || t.name.Contains("parking") || t.name.Contains("lezaki"))) break; /* po mostach, w ruinach i miedzy belkami parkingu zwierzeta chodza */ else if (t.name.StartsWith("kolizje_budowli") || t.name.StartsWith("kolizje_dojscia") || t.name.StartsWith("kolizje_skoki") || t.name.Contains("deski pomostu") || t.name.StartsWith("KOL_") && (t.name.Contains("pomost") || t.name.Contains("wieza") || t.name.Contains("schody") || t.name.Contains("widok") || t.name.Contains("wyjscie"))) { w = true; break; } budowle[c] = w; return w; }
    public static bool NieDlaZwierzat(Collider c) { return Budowla(c); }
    public bool Ladowe { get { if (ladowe < 0) { string g = Gatunek_; ladowe = g == "Tygrys" || g == "Hiena" || g == "Zebra" || g == "Zyrafa" || g == "Slon" ? 1 : 0; } return ladowe == 1; } }
    public bool NaBudowli(Vector3 p) { if (!Ladowe) return false; int n = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, trafyB, 14f, podloze, QueryTriggerInteraction.Ignore); float naj = 1e9f; bool w = false; for (int i = 0; i < n; i++) { var h = trafyB[i]; if (h.distance < naj && JestZiemia(h) && !h.transform.IsChildOf(transform)) { naj = h.distance; w = Budowla(h.collider); } } return w; }
#if BRAX_WINDOWS
    // AUTO JEST DLA ZWIERZECIA LITE, OD ZIEMI PO DACH (wlasciciel, 29.12.2026, 00:59: "glowa temu na ziemi wchodzila w kolo"). Kolizja jeepa zaczyna sie nad kolami, wiec tu liczy sie caly obrys auta:
    // zadna czesc ciala, od nosa po zad, nie wchodzi do srodka; stojacy odsuwa sie, a jadace auto spycha go na bok.
    static BraxChampionsCar[] auta = new BraxChampionsCar[0]; static float autaNast;
    void ZAut(float dt)
    {
        if (!zBryla || NaAucie || Skacze_ || Gatunek_ == "Malpa" || !Natura.Blisko(transform.position, 80f)) return; if (Time.time > autaNast) { autaNast = Time.time + 2.5f; auta = FindObjectsByType<BraxChampionsCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); }
        var p = transform.position; var f = transform.forward; float r = Szer * 1.05f;
        foreach (var a in auta)
        {
            if (!a || (a.transform.position - p).sqrMagnitude > 90f * a.worldScale * a.worldScale) continue; var bc = a.bodyCollider as BoxCollider; if (!bc) continue; var t = bc.transform; var sk = t.lossyScale; float hx = bc.size.x * .5f * Mathf.Abs(sk.x) + .12f * a.worldScale, hz = bc.size.z * .5f * Mathf.Abs(sk.z), hy = bc.size.y * Mathf.Abs(sk.y) + 1f; var c = t.TransformPoint(bc.center); if (Mathf.Abs(p.y - c.y) > hy) continue;
            Vector3 xo = t.right, zo = t.forward, pcha = Vector3.zero; float naj = 0f;
            for (int i = 0; i < 4; i++) { var q = p + f * (i == 0 ? Przod * 1.10f : i == 1 ? Przod * .5f : i == 2 ? 0f : -Tyl * .85f) - c; float lx = Vector3.Dot(q, xo), lz = Vector3.Dot(q, zo), dx = hx + r - Mathf.Abs(lx), dz = hz + r - Mathf.Abs(lz); if (dx <= 0f || dz <= 0f) continue; float g = Mathf.Min(dx, dz); if (g <= naj) continue; naj = g; pcha = dx < dz ? xo * (lx < 0f ? -dx : dx) : zo * (lz < 0f ? -dz : dz); }
            if (naj <= 0f) continue; pcha.y = 0f; p += Vector3.ClampMagnitude(pcha, 9f * skala * dt); p.y = transform.position.y; transform.position = p;
        }
    }
#else
    void ZAut(float dt) { }
#endif
    void ZBudowli()
    {
        if (Time.time < nastBud) return; nastBud = Time.time + UnityEngine.Random.Range(.7f, 1.1f); if (!Ladowe || NaAucie || Skacze_ || !Natura.Blisko(transform.position, 170f) || mozg != null && (!mozg.Zyje || mozg.Komenda) || !NaBudowli(transform.position)) return;
        if ((stan == "Chodzi" || stan == "Biegnie") && !wMiejscu && !NaBudowli(cel)) return;      // juz schodzi
        for (int i = 0; i < 44; i++) { var k = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * (3f + i * .7f) * skala; Vector3 g; if (!Grunt(transform.position + k, out g)) continue; if (mozg != null && mozg.dzien != null) mozg.dzien.Przerwij(); RozkazIdz(g, false, 1.2f); nastBud = Time.time + 5f; return; }
    }
    public bool Wolno(Vector3 p)
    {
        if (NaBudowli(p)) return false; if (!zBryla) return true; float r = Mathf.Max(B.szer * 1.15f, B.przod * .6f) * skala; int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * (r * 1.15f + .45f * skala), r, blisko_, podloze, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!blisko_[i].transform.IsChildOf(transform) && !(blisko_[i] is CharacterController)) return false;
        foreach (var o in Wszystkie) { if (o == this || !o.zBryla) continue; float m = r + Mathf.Max(o.B.szer * 1.15f, o.B.przod * .6f) * o.skala; var d = o.transform.position - p; d.y = 0f; if (d.sqrMagnitude < m * m) return false; if (o.stan != "Chodzi" && o.stan != "Biegnie") continue; d = o.cel - p; d.y = 0f; if (d.sqrMagnitude < m * m) return false; }
        return true;
    }
    /// jak daleko siegnie czolo zwierzecia w tym kierunku, zanim trafi na drzewo, skale, inne zwierze, auto albo czlowieka
    float Wolne(Vector3 o, Vector3 k, float r, float dl)
    {
        var od = o + Vector3.up * Mathf.Max(B.srodek * skala * .6f, r + .35f * skala); float ile = Mathf.Max(.1f, dl - r); var d = new Vector3(k.x * ile, Ziemia(o + k * ile).y - o.y, k.z * ile); float L = d.magnitude, naj = dl; bool atak = mozg != null && mozg.Poluje;
        int n = Physics.SphereCastNonAlloc(od, r, d / L, trafy, L, podloze, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = trafy[i]; if (h.collider.transform.IsChildOf(transform) || atak && (h.collider is CharacterController || mozg.Ofiara && h.collider.transform.IsChildOf(mozg.Ofiara.transform))) continue;
            if (h.distance <= 0f) { if (h.collider is TerrainCollider) continue; var q = h.collider.bounds.center - o; q.y = 0f; if (Vector3.Dot(q.normalized, k) > .35f) naj = Mathf.Min(naj, Mathf.Max(0f, q.magnitude - r)); continue; }      // juz sie stykaja: liczy sie tylko to, co z przodu
            if (h.normal.y > .6f && !h.rigidbody) continue; naj = Mathf.Min(naj, h.distance * ile / L + r);
        }
        return naj;
    }
    /// odstep miedzy dwoma cialami w metrach (ujemny = jedno w drugim); cialo to odcinek od zadu do piersi z polowa szerokosci
    public static float MiedzyCialami(Zwierze a, Zwierze b) { Vector2 p, q, u, w; a.Os(out p, out q); b.Os(out u, out w); return Odcinki(p, q, u, w) - a.Szer - b.Szer; }
    void Os(out Vector2 p, out Vector2 q) { var c = transform.position; var f = transform.forward; float a = Mathf.Max(0f, Przod - Szer), b = Mathf.Max(0f, Tyl - Szer); p = new Vector2(c.x + f.x * a, c.z + f.z * a); q = new Vector2(c.x - f.x * b, c.z - f.z * b); }
    /// odstep ciala od stojacego czlowieka (promien ramion 0,55 j.)
    public float OdCzlowieka(Vector3 g) { Vector2 p, q; Os(out p, out q); return Od(new Vector2(g.x, g.z), p, q) - Szer - .55f; }
    // sprawdza nowe ustawienie; gdy cialo weszloby glebiej niz przed krokiem, wraca do starego i zwraca true
    bool Zderza(Vector3 p0, Quaternion r0)
    {
        var p1 = transform.position; var r1 = transform.rotation; foreach (var o in Wszystkie)
        {
            if (o == this || !o.zBryla || !o.mozg_Zyje) continue; var od = o.transform.position - p1; float za = Przod + Tyl + o.Przod + o.Tyl; if (od.x * od.x + od.z * od.z > za * za) continue; float po = MiedzyCialami(this, o); if (po > -.02f) continue;
            transform.SetPositionAndRotation(p0, r0); if (po < MiedzyCialami(this, o) - 1e-4f) return true; transform.SetPositionAndRotation(p1, r1);
        }
        if (Natura.GraczPieszo) { var g = Natura.Gracz; if (Mathf.Abs(g.y - p1.y) < 2.5f * skala) { float po = OdCzlowieka(g); if (po < 0f) { transform.SetPositionAndRotation(p0, r0); if (po < OdCzlowieka(g) - 1e-4f) return true; transform.SetPositionAndRotation(p1, r1); } } }
        return false;
    }
    static float Od(Vector2 p, Vector2 a, Vector2 b) { var k = b - a; float l = k.sqrMagnitude; return (p - a - k * (l < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, k) / l))).magnitude; }
    static float Odcinki(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float X(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x; float s1 = X(b - a, c - a), s2 = X(b - a, d - a), s3 = X(d - c, a - c), s4 = X(d - c, b - c); if (s1 * s2 < 0f && s3 * s4 < 0f) return 0f; return Mathf.Min(Mathf.Min(Od(a, c, d), Od(b, c, d)), Mathf.Min(Od(c, a, b), Od(d, a, b)));
    }
    protected Vector3 Losowe(float r)
    {
        if (stado) for (int i = 0; i < 12; i++) { var q = UnityEngine.Random.insideUnitCircle * Mathf.Min(r, stado.rozrzut); Vector3 g; if (Grunt(dom + new Vector3(q.x, 0, q.y), out g)) return g; }
        if (stado) return Ziemia(dom); var k = UnityEngine.Random.insideUnitCircle * r; return Ziemia(dom + new Vector3(k.x, 0, k.y));
    }
    /// Nowe miejsce, wokol ktorego zwierze chodzi
    public void Dom(Vector3 p) { dom = p; }
    /// Ucieczka od punktu (wolane tez przez stado)
    public abstract void Uciekaj(Vector3 od);
    protected Vector3 Dokad(Vector3 od, float ile)
    {
        if (stado) return stado.Ucieczka(transform.position, od, ile);
        var d = transform.position - od; d.y = 0; d = d.sqrMagnitude < .01f ? transform.forward : d.normalized; for (int i = 0; i < 8; i++) { var p = transform.position + Quaternion.Euler(0, UnityEngine.Random.Range(-22f, 22f) * (1 + i), 0) * d * ile * UnityEngine.Random.Range(.8f, 1.2f); Vector3 g; if (!stado) return Ziemia(p); if (stado.Grunt(p, out g)) return g; }
        return Ziemia(dom);
    }
    protected void Skret(Vector3 dokad, float stopnieNaSek)
    {
        var d = dokad - transform.position; d.y = 0; if (d.sqrMagnitude < 1e-4f) return;
        if (Miekko) { float dt = Time.deltaTime, k = Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(d).eulerAngles.y), ch = Mathf.Clamp(k * 3.2f, -stopnieNaSek, stopnieNaSek); katV = Mathf.MoveTowards(katV, ch, stopnieNaSek * 3.4f * dt); float o = katV * dt; if (Mathf.Abs(o) > Mathf.Abs(k)) { o = k; katV = 0f; } transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + o, 0f); return; }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), stopnieNaSek * Time.deltaTime);
    }
    /// Idzie do celu z predkoscia zgodna z animacja. Zwraca true, gdy doszlo.
    protected bool IdzDoCelu(float predkosc, float stopnieNaSek, float dt)
    {
        predkosc *= skala * mnoznik; var ja = transform.position; var obrot0 = transform.rotation;
        if (wMiejscu) { if (KatDo(cel) < 9f || t > koniec || Time.time > wMiejscuDo) { wMiejscu = false; return true; } Skret(cel, postawa ? Mathf.Min(stopnieNaSek * 1.6f, 88f) : stopnieNaSek * 1.6f); predkosc *= postawa ? 0f : .2f; }
        else
        {
            var ku = cel; float przed = Omijanie(dt, predkosc, stopnieNaSek); if (Time.time < obejdzDo) przed = obejdzKat; if (przed != 0f) ku = ja + Quaternion.Euler(0f, przed, 0f) * (cel - ja); if (stado) { var od = stado.Odstep(this); if (od.sqrMagnitude > .0004f) ku = ja + (ku - ja).normalized + od; }
            Skret(ku, stopnieNaSek);
        }
        if (Miekko)
        {
            bool bieg = stan == "Biegnie"; float pelna = Mathf.Max(.01f, predkosc), chce = pelna; float doc = new Vector2(cel.x - ja.x, cel.z - ja.z).magnitude, ham = (bieg ? 7.5f : 1.6f) * skala; if (!(mozg != null && mozg.Poluje)) chce = Mathf.Min(chce, Mathf.Sqrt(2f * ham * Mathf.Max(0f, doc - .1f)) + .12f * skala); float ka = KatDo(cel); if (!wMiejscu && ka > 55f) chce *= bieg ? .55f : .45f;
            tempoT = Mathf.MoveTowards(tempoT, chce, (chce > tempoT ? (bieg ? 8.5f : 1.5f) : (bieg ? 11f : 2.4f)) * skala * dt); predkosc = tempoT; rozped = tempoT / pelna;
        }
        // piers nie wchodzi w pien, w skale ani w drugie zwierze: staje i skreca, az znajdzie droge
        float krok = predkosc * dt; if (zBryla && krok > 0f && Natura.Blisko(ja, 130f)) { float r = Szer * .92f, zapas = .12f * skala + krok; if (Wolne(ja, transform.forward, r, Przod + zapas + .3f) < Przod + zapas) krok = 0f; }
        if (krok > 0f && Ladowe && Natura.Blisko(ja, 130f) && NaBudowli(ja + transform.forward * (Przod * .7f + krok)) && !NaBudowli(ja)) krok = 0f;
        Vector3 polka_; if (krok > 0f && !NaAucie && Natura.Blisko(ja, 130f) && Stromo(ja, out polka_)) { krok = 0f; tempoT = Mathf.MoveTowards(tempoT, 0f, 14f * skala * dt); if (polka_ != default(Vector3)) { var c0 = cel; bool b0 = stan == "Biegnie"; Skocz(polka_, .55f, 7.5f, () => RozkazIdz(c0, b0, 1f)); return false; } }
        if (krok <= 0f) { zatkany += dt; if (zatkany > .8f && Time.time > obejdzDo + 1.2f) { obejdzDo = Time.time + UnityEngine.Random.Range(1.3f, 2.2f); obejdzKat = (UnityEngine.Random.value < .5f ? -1f : 1f) * UnityEngine.Random.Range(65f, 125f); }      /* ktos stoi na drodze: obchodzi go bokiem */ if (zatkany > 4f) { zatkany = 0f; return true; } } else zatkany = Mathf.Max(0f, zatkany - dt * .5f);
        var p = ja + transform.forward * krok; if (stado && p.y > stado.poziomWody - Brodz * skala && Ziemia(p).y < stado.poziomWody + .1f - Brodz * skala) return true; // brzeg: dalej nie idzie
        p.y = Mathf.Lerp(ja.y, Ziemia(p).y, Mathf.Clamp01(dt * 14f)); transform.position = p;
        // zaden krok ani obrot nie wprowadza ciala glebiej w drugie zwierze ani w czlowieka (26.12, 23:39: slon zawracal i zadem nakrywal gracza)
        if (zBryla && !(mozg != null && mozg.Poluje) && Zderza(ja, obrot0)) { zatkany += dt; if (zatkany > 1.6f) { zatkany = 0f; return true; } return t > koniec; }
        var rr = cel - p; rr.y = 0; return !wMiejscu && rr.magnitude < Mathf.Max(.15f, .3f * Przod) || t > koniec;
    }
    // drzewo, skala, mur albo inne zwierze na drodze: patrzy tak daleko, ile potrzebuje, zeby skrecic calym cialem, i wybiera wolny kierunek najblizszy celowi
    float Omijanie(float dt, float predkosc, float zwrot)
    {
        omijajNast -= dt; if (omijajNast > 0f) return omijaj; omijajNast = UnityEngine.Random.Range(.16f, .26f); var d = cel - transform.position; d.y = 0f; float doc = d.magnitude; if (doc < .4f) return omijaj = 0f; d /= doc; if (!Natura.Blisko(transform.position, 150f)) return omijaj = 0f;
        float r = Szer + .16f * skala, luk = predkosc / Mathf.Max(.2f, zwrot * Mathf.Deg2Rad), daleko = Przod + Mathf.Min(doc, Mathf.Max(1.3f * skala, luk * 1.3f + predkosc * .5f)), strona = omijaj < 0f ? -1f : 1f, wyb = 0f, oc = -1e9f;
        for (int i = 0; i < 9; i++) { float k = i == 0 ? 0f : (i % 2 == 1 ? strona : -strona) * 24f * ((i + 1) / 2), w = Wolne(transform.position, Quaternion.Euler(0f, k, 0f) * d, r, daleko); if (w >= daleko - .02f) return omijaj = k; float q = w - Mathf.Abs(k) * .012f * Przod; if (q > oc) { oc = q; wyb = k; } }
        return omijaj = wyb;
    }
    // sam gracz, a nie kamera: kamera wisi kilka metrow za nim i zwierze reagowalo na nia
    protected Transform Gracz()
    {
        if (gracz) return gracz;
#if BRAX_WINDOWS
        var g = BraxChampionsGry.Gracz; if (g) return g.transform;
#endif
        return Camera.main ? Camera.main.transform : null;
    }

    // ---- LOD: siatki w GLB maja w nazwie _LOD0, _LOD1, _LOD2
    public static void Poziomy(GameObject go)
    {
        if (go.GetComponentInChildren<LODGroup>()) return; var l = new List<Renderer>[3]; for (int i = 0; i < 3; i++) l[i] = new List<Renderer>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) for (var o = r.transform; o && o != go.transform; o = o.parent) { int k = o.name.IndexOf("_LOD"); if (k >= 0) { int n = o.name[k + 4] - '0'; if (n >= 0 && n < 3) l[n].Add(r); break; } }
        if (l[0].Count == 0) return; var lg = go.AddComponent<LODGroup>();
        lg.SetLODs(new[] { new LOD(.30f, l[0].ToArray()), new LOD(.10f, l[1].ToArray()), new LOD(.012f, l[2].ToArray()) }); lg.RecalculateBounds();
    }
}
