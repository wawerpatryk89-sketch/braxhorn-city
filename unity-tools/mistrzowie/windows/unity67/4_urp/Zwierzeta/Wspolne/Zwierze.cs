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

    /// Stado, do ktorego nalezy sztuka (ustawia Stado.cs)
    [NonSerialized] public Stado stado; protected float skala = 1f;
    protected string stan = ""; protected float t, koniec, spokoj; protected Vector3 dom, cel; protected AudioSource au;
    readonly Dictionary<string, int> nr = new Dictionary<string, int>(); readonly Dictionary<string, AudioClip[]> glosy = new Dictionary<string, AudioClip[]>();
    PlayableGraph graf; AnimationMixerPlayable mikser; AnimationClipPlayable[] odtwarzane; float[] wagi; int teraz = -1; float przejscie = .2f; Animation stare;

    // ---- charakter (Charakter.cs): zwierze samo decyduje, co robi; te metody to jedyne, czego mozg uzywa
    public static readonly List<Zwierze> Wszystkie = new List<Zwierze>(); [NonSerialized] public Charakter mozg; protected float mnoznik = 1f; float zamroz = -1f, przewrot, przewrotOd = -1f, bokiem; Quaternion prosto; SlonWoda trabaZWoda; float omijaj, omijajNast;
    protected virtual void OnEnable() { if (!Wszystkie.Contains(this)) Wszystkie.Add(this); } protected virtual void OnDisable() { Wszystkie.Remove(this); }
    string gatunek; public string Gatunek_ { get { return gatunek ?? (gatunek = GetType().Name); } } public bool mozg_Zyje { get { return mozg == null || mozg.Zyje; } }
    public float Skala { get { return skala; } } public string Stan { get { return stan; } } public bool Skonczone { get { return t >= koniec || zlecone != "" && stan != zlecone; } } public Vector3 DomP { get { return dom; } } public Vector3 CelP { get { return cel; } } string zlecone = "";
    public void Rozkaz(string s, float czas, float plynnie = .3f) { mnoznik = 1f; if (stan == s && !Jednorazowa(s) && s != "Reaguje") koniec = t + czas; else Graj(s, czas, plynnie); zlecone = s; }
    public void RozkazIdz(Vector3 p, bool biegiem, float tempo = 1f) { cel = Ziemia(p); string s = biegiem ? "Biegnie" : "Chodzi"; if (stan != s) Graj(s, 60f, biegiem ? .2f : .35f); else koniec = t + 60f; mnoznik = tempo; zlecone = s; }
    public void CelTeraz(Vector3 p) { cel = p; } public void ObrocDo(Vector3 p, float stopnie) { Skret(p, stopnie); } public void GlosZ(string n, float sila) { Glos(n, sila); } public Vector3 LosoweP(float r) { return Losowe(r); }
    public bool Grunt(Vector3 p, out Vector3 w) { if (stado) return stado.Grunt(p, out w); w = Ziemia(p); return true; }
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
        Poziomy(gameObject); var gat = Gatunek.Dla(Gatunek_); if (gat != null && samodzielne) mozg = new Charakter(this, gat);
        stare = GetComponentInChildren<Animation>(true);
        if (stare) { foreach (AnimationState s in stare) s.wrapMode = Jednorazowa(s.name) ? WrapMode.ClampForever : WrapMode.Loop; return; }
        var an = GetComponentInChildren<Animator>(true);
        if (!an || klipy == null || klipy.Length == 0) { Debug.LogError(name + ": brak animacji. Uzyj menu Zwierzeta > Zbuduj prefaby.", this); enabled = false; return; }
        an.applyRootMotion = false; graf = PlayableGraph.Create(name); mikser = AnimationMixerPlayable.Create(graf, klipy.Length); odtwarzane = new AnimationClipPlayable[klipy.Length]; wagi = new float[klipy.Length];
        for (int i = 0; i < klipy.Length; i++) { odtwarzane[i] = AnimationClipPlayable.Create(graf, klipy[i]); graf.Connect(odtwarzane[i], 0, mikser, i); nr[klipy[i].name] = i; }
        var wy = AnimationPlayableOutput.Create(graf, "ruch", an); wy.SetSourcePlayable(mikser); graf.Play();
    }
    protected virtual void OnDestroy() { if (graf.IsValid()) graf.Destroy(); }

    protected virtual void Graj(string s, float czas, float plynnie = .22f)
    {
        stan = s; t = 0; koniec = czas; mnoznik = 1f; zlecone = "";
        if (stare) { stare[s].time = 0; stare.CrossFade(s, plynnie); return; }
        int i; if (!nr.TryGetValue(s, out i)) { Debug.LogWarning(name + ": nie ma animacji " + s, this); return; }
        if (i != teraz || Jednorazowa(s)) { odtwarzane[i].SetTime(0); odtwarzane[i].SetTime(0); odtwarzane[i].SetSpeed(1); }
        teraz = i; przejscie = plynnie; if (plynnie <= 0f) for (int k = 0; k < wagi.Length; k++) wagi[k] = k == i ? 1 : 0;
    }

    protected virtual void Update()
    {
        float dt = Time.deltaTime; bool idzie = teraz >= 0 && (stan == "Chodzi" || stan == "Biegnie"); t += idzie ? dt * mnoznik : dt; spokoj -= dt; if (idzie) odtwarzane[teraz].SetSpeed(mnoznik); Upadek(dt);
        if (teraz >= 0)
        {
            float suma = 0; for (int k = 0; k < wagi.Length; k++) { wagi[k] = Mathf.MoveTowards(wagi[k], k == teraz ? 1 : 0, przejscie > 0 ? dt / przejscie : 1); suma += wagi[k]; }
            for (int k = 0; k < wagi.Length; k++) mikser.SetInputWeight(k, suma > 0 ? wagi[k] / suma : (k == teraz ? 1 : 0));
            if (Jednorazowa(stan) && odtwarzane[teraz].GetTime() >= klipy[teraz].length - .002f) { odtwarzane[teraz].SetTime(klipy[teraz].length - .002f); odtwarzane[teraz].SetSpeed(0); }
        }
        Zachowanie(dt);
    }
    protected abstract void Zachowanie(float dt);

    // ---- dzwieki
    protected AudioClip[] Klipy(string nazwa) { AudioClip[] k; return glosy.TryGetValue(nazwa, out k) ? k : null; }
    protected void Glos(string nazwa, float sila)
    {
        var k = Klipy(nazwa); if (k == null || k.Length == 0) return; var c = k[UnityEngine.Random.Range(0, k.Length)]; if (!c) return;
        au.pitch = UnityEngine.Random.Range(.97f, 1.03f); au.PlayOneShot(c, sila * glosnosc);
    }
    protected void Krok(float sila) { Glos(poPiasku && Klipy("Krok_piasek") != null ? "Krok_piasek" : "Krok", sila * UnityEngine.Random.Range(.75f, 1f)); }

    // ---- teren i ruch
    protected Vector3 Ziemia(Vector3 p)
    {
        var tr = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 60f, podloze, QueryTriggerInteraction.Ignore); float naj = 1e9f; Vector3 w = new Vector3(p.x, dom.y, p.z);
        foreach (var h in tr) if (h.distance < naj && !h.transform.IsChildOf(transform)) { naj = h.distance; w = h.point; }
        return w;
    }
    protected Vector3 Losowe(float r)
    {
        if (stado) for (int i = 0; i < 8; i++) { var q = UnityEngine.Random.insideUnitCircle * Mathf.Min(r, stado.rozrzut); Vector3 g; if (stado.Grunt(dom + new Vector3(q.x, 0, q.y), out g)) return g; }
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
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), stopnieNaSek * Time.deltaTime);
    }
    /// Idzie do celu z predkoscia zgodna z animacja. Zwraca true, gdy doszlo.
    protected bool IdzDoCelu(float predkosc, float stopnieNaSek, float dt)
    {
        predkosc *= skala * mnoznik; var ku = cel; float przed = Omijanie(dt, predkosc); if (przed != 0f) ku = transform.position + Quaternion.Euler(0f, przed, 0f) * (cel - transform.position); if (stado) { var od = stado.Odstep(this, transform.position, 2.2f * skala); if (od.sqrMagnitude > .0004f) ku = transform.position + (cel - transform.position).normalized + od * 2.5f; }
        Skret(ku, stopnieNaSek); var p = transform.position + transform.forward * predkosc * dt; if (stado && p.y > stado.poziomWody && Ziemia(p).y < stado.poziomWody + .1f) return true; // brzeg: dalej nie idzie
        p.y = Mathf.Lerp(transform.position.y, Ziemia(p).y, Mathf.Clamp01(dt * 14f)); transform.position = p;
        var r = cel - p; r.y = 0; return r.magnitude < .15f || t > koniec;
    }
    // drzewo, skala albo mur na drodze: szuka wolnego kierunku z tej strony, z ktorej blizej do celu, i trzyma go chwile, zeby nie dreptac w miejscu
    float Omijanie(float dt, float predkosc)
    {
        omijajNast -= dt; if (omijajNast > 0f) return omijaj; omijajNast = UnityEngine.Random.Range(.16f, .26f); var d = cel - transform.position; d.y = 0f; float dl = Mathf.Min(d.magnitude, Mathf.Max(2.2f * skala, predkosc * .8f)); if (dl < .4f) return omijaj = 0f; d.Normalize(); float w = Gatunek_ == "Slon" ? 1.1f : Gatunek_ == "Zyrafa" ? .8f : .4f;
        for (int i = 0; i < 7; i++) { float k = i == 0 ? 0f : (i % 2 == 1 ? 1f : -1f) * (omijaj < 0f ? -1f : 1f) * 28f * ((i + 1) / 2); RaycastHit h; var o = transform.position + Vector3.up * (w + .35f) * skala; if (!Physics.SphereCast(o, w * .75f * skala, Quaternion.Euler(0f, k, 0f) * d, out h, dl, podloze, QueryTriggerInteraction.Ignore) || h.normal.y > .55f || h.collider.GetComponentInParent<Zwierze>() || h.collider is CharacterController) return omijaj = k; } return omijaj = 110f;
    }
    protected Transform Gracz() { return gracz ? gracz : Camera.main ? Camera.main.transform : null; }

    // ---- LOD: siatki w GLB maja w nazwie _LOD0, _LOD1, _LOD2
    public static void Poziomy(GameObject go)
    {
        if (go.GetComponentInChildren<LODGroup>()) return; var l = new List<Renderer>[3]; for (int i = 0; i < 3; i++) l[i] = new List<Renderer>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) for (var o = r.transform; o && o != go.transform; o = o.parent) { int k = o.name.IndexOf("_LOD"); if (k >= 0) { int n = o.name[k + 4] - '0'; if (n >= 0 && n < 3) l[n].Add(r); break; } }
        if (l[0].Count == 0) return; var lg = go.AddComponent<LODGroup>();
        lg.SetLODs(new[] { new LOD(.30f, l[0].ToArray()), new LOD(.10f, l[1].ToArray()), new LOD(.012f, l[2].ToArray()) }); lg.RecalculateBounds();
    }
}
