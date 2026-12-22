#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// SAMOLOT Z BANEREM „Monika Kocham Cię” (właściciel 22.12.2026: „żeby ten samolot raz dziennie przelatywał nad miastem”, potem: „albo co drugi
// dzień niech przelatuje. Pierwszy dzień, który będę rozpoczynał na pewno”). Pierwszy dzień po włączeniu gry: półtorej minuty po wejściu
// (w nocy: po świcie). Dalej co drugi dzień gry, 20 minut po wschodzie.
// Leci znad morza nad graczem i dalej nad miastem, zakręca i wraca nad morze. F8 = przelot od razu (do obejrzenia).
// Przytrzymane V (na padzie RB) obraca kamerę na samolot i przybliża go; po chwili kadr przechodzi na sam baner. Puszczenie oddaje widok.
[DisallowMultipleComponent, DefaultExecutionOrder(9500)]      // po kamerze gracza, przed BraxClaudeKamera
public sealed class BraxSamolot : MonoBehaviour
{
    public Transform samolot, baner, wentylatorL, wentylatorP; public Bounds miasto; public float pulap = 230f, predkosc = 46f, lina = 34f; public LineRenderer hol, uzdaG, uzdaD; public Vector3 zaczep = new Vector3(0f, .66f, -12.95f);
    public const float Skala = 2.3f;      // baner: tak wysoki jak samolot, trochę od niego krótszy
    public const float Pora = 1200f, OstatniaChwila = 3450f;
    int dzien, dzienLotu = -1; bool bylDzien, leci, widac; float zblizenie, trzyma, nastWidac, fovGracza; float droga, dlugosc, wejscie = -1f; AudioSource dzwiek; readonly List<Vector3> tor = new List<Vector3>(1400); const float Krok = 8f; Vector3 kierP; float przechyl;
    public bool Leci => leci;
    /// <summary>samolot jest blisko i nic go nie zasłania: na ekranie pokazuje się podpowiedź o zbliżeniu</summary>
    public static bool Podpowiedz { get; private set; }
    public static bool Zbliza { get; private set; }
    public static BraxSamolot Jedyny { get; private set; }

    void Awake() { Jedyny = this; }
    void OnDestroy() { if (Jedyny == this) { Jedyny = null; Podpowiedz = Zbliza = false; } }
    void Start()
    {
        if (!samolot || !baner) { enabled = false; return; }
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.clip = Szum(); dzwiek.loop = true; dzwiek.playOnAwake = false; dzwiek.spatialBlend = 1f; dzwiek.minDistance = 90f; dzwiek.maxDistance = 1500f; dzwiek.rolloffMode = AudioRolloffMode.Logarithmic; dzwiek.dopplerLevel = .5f; dzwiek.volume = .75f; dzwiek.priority = 60;
        foreach (var r in baner.GetComponentsInChildren<MeshRenderer>(true)) { var o = r.localBounds; o.Expand(1.6f); r.localBounds = o; }      // tkanina faluje poza siatkę
        Pokaz(false);
    }
    void Pokaz(bool v) { samolot.gameObject.SetActive(v); baner.gameObject.SetActive(v); foreach (var l in new[] { hol, uzdaG, uzdaD }) if (l) l.gameObject.SetActive(v); if (!v && dzwiek) dzwiek.Stop(); leci = v; if (!v) { widac = Podpowiedz = false; } }

    void Update()
    {
        var g = BraxChampionsGry.Gracz; if (!g) return;
        if (wejscie < 0f) wejscie = Time.time;
        if (leci) { if (Time.deltaTime > 0f) Lot(); return; }
        bool jasno = BraxChampionsNiebo.Dzien; if (jasno && !bylDzien) dzien++; bylDzien = jasno; if (!jasno) return;
        if (Input.GetKeyDown(KeyCode.F8)) { Startuj(g.transform.position); return; }
        float t = BraxChampionsNiebo.Zegar; if (t > OstatniaChwila || Time.time - wejscie < 90f) return;
        if (dzienLotu >= 0 && (dzien - dzienLotu < 2 || t < Pora)) return;      // pierwszy raz od razu, dalej co drugi dzień
        dzienLotu = dzien; Startuj(g.transform.position);
    }

    void Startuj(Vector3 gracz)
    {
        // Morze jest na południu (malejące z). Trasa z prostych i łagodnych łuków, jak lata prawdziwy samolot: z zachodu prosto obok gracza
        // (co najmniej 270 od strony morza, żeby napis był z boku, nie pod brzuchem), nawrót nad miasto, przelot z powrotem na zachód i w morze.
        var c = miasto.center; float rx = miasto.extents.x, rz = miasto.extents.z, gx = Mathf.Clamp(gracz.x, miasto.min.x, miasto.max.x), gz = Mathf.Clamp(gracz.z, miasto.min.z, miasto.max.z);
        float z0 = gz - Mathf.Max(270f, pulap * 1.15f), xt = Mathf.Max(gx + 750f, c.x), r = Mathf.Clamp((c.z + rz * .4f - z0) * .5f, 380f, 750f), x2 = Mathf.Min(gx - 700f, c.x - rx - 300f);
        tor.Clear(); var q = new Vector3(gx - 2500f, 0f, z0); float kat = 0f;
        void Prosto(float ile) { for (int i = Mathf.Max(1, Mathf.RoundToInt(ile / Krok)); i > 0; i--) { tor.Add(q); q += new Vector3(Mathf.Cos(kat), 0f, Mathf.Sin(kat)) * Krok; } }
        void Luk(float promien, float stopni) { int n = Mathf.RoundToInt(stopni * Mathf.Deg2Rad * promien / Krok); float d = stopni * Mathf.Deg2Rad / n; for (int i = 0; i < n; i++) { tor.Add(q); kat += d * .5f; q += new Vector3(Mathf.Cos(kat), 0f, Mathf.Sin(kat)) * Krok; kat += d * .5f; } }
        Prosto(xt - q.x); Luk(r, 180f); Prosto(q.x - x2); Luk(450f, 80f); Prosto(q.z - miasto.min.z + 1300f); tor.Add(q);
        float y = pulap; int blisko = Mathf.RoundToInt(1500f / Krok); for (int i = 0; i < tor.Count; i++) { float w = Mathf.SmoothStep(60f, 0f, i / (float)blisko) + Mathf.SmoothStep(0f, 90f, (i - tor.Count + 260f) / 260f); tor[i] = new Vector3(tor[i].x, y + w, tor[i].z); }
        dlugosc = (tor.Count - 1) * Krok; droga = lina + 120f; przechyl = 0f; Pokaz(true); kierP = Kierunek(droga); Lot(); dzwiek.Play();
        Debug.Log("BRAX_SAMOLOT przelot: trasa " + dlugosc.ToString("F0") + " m, pułap " + y.ToString("F0") + ", godzina dnia " + BraxChampionsNiebo.Zegar.ToString("F0") + " s");
    }

    Vector3 NaDrodze(float s) { s = Mathf.Clamp(s / Krok, 0f, tor.Count - 1.001f); int i = (int)s; return Vector3.LerpUnclamped(tor[i], tor[i + 1], s - i); }
    Vector3 Kierunek(float s) => (NaDrodze(s + 18f) - NaDrodze(s - 18f)).normalized;

    void Lot()
    {
        float dt = Time.deltaTime; droga += predkosc * dt; if (droga >= dlugosc - 25f) { Pokaz(false); return; }
        float t = Time.time; var kier = Kierunek(droga); var kolysz = Vector3.up * (Mathf.Sin(t * .7f) * 1.1f);
        // przechył w zakręcie: tyle, ile wymaga skręt przy tej prędkości
        float skret = dt > 0f ? Vector3.SignedAngle(new Vector3(kierP.x, 0f, kierP.z), new Vector3(kier.x, 0f, kier.z), Vector3.up) * Mathf.Deg2Rad / dt : 0f; kierP = kier;
        przechyl = Mathf.Lerp(przechyl, Mathf.Clamp(Mathf.Atan(skret * predkosc / 9.81f) * Mathf.Rad2Deg * 1.3f, -28f, 28f), 1f - Mathf.Exp(-dt * .8f));
        samolot.SetPositionAndRotation(NaDrodze(droga) + kolysz, Quaternion.LookRotation(kier) * Quaternion.Euler(-1.5f + Mathf.Sin(t * .5f) * .5f, 0f, -przechyl + Mathf.Sin(t * .9f) * .8f));
        float zb = droga - lina; var kb = Kierunek(zb);
        baner.SetPositionAndRotation(NaDrodze(zb) + kolysz * .6f - Vector3.up * 2.2f, Quaternion.LookRotation(kb) * Quaternion.Euler(0f, Mathf.Sin(t * .8f) * 1.2f, -przechyl * .35f + Mathf.Sin(t * 1.1f) * 1.5f));
        if (wentylatorL) wentylatorL.Rotate(Vector3.forward, 1400f * dt, Space.Self); if (wentylatorP) wentylatorP.Rotate(Vector3.forward, 1400f * dt, Space.Self);
        transform.position = samolot.position;
        Lina();
    }

    // lina od ogona do banera i dwie linki do końców listwy; nigdy cieńsza niż ok. 2,5 piksela, żeby baner nie wyglądał jak oderwany
    void Lina()
    {
        if (!hol) return; var k = Camera.main; Vector3 a = samolot.TransformPoint(zaczep), b = baner.TransformPoint(new Vector3(0f, .05f, -2.6f * Skala)); const int n = 12;
        float px = k ? Vector3.Distance(k.transform.position, b) * 2f * Mathf.Tan(k.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Max(1, k.pixelHeight) : 0f, gr = Mathf.Max(.26f, px * 2.5f);
        if (hol.positionCount != n) hol.positionCount = n; hol.widthMultiplier = gr;
        for (int i = 0; i < n; i++) { float u = i / (n - 1f); hol.SetPosition(i, Vector3.Lerp(a, b, u) - Vector3.up * (2.6f * u * (1f - u))); }
        Uzda(uzdaG, b, 1f, gr); Uzda(uzdaD, b, -1f, gr);
    }
    void Uzda(LineRenderer l, Vector3 b, float s, float gr) { if (!l) return; if (l.positionCount != 2) l.positionCount = 2; l.widthMultiplier = gr * .8f; l.SetPosition(0, b); l.SetPosition(1, baner.TransformPoint(new Vector3(0f, 2.02f * Skala * s, -4f * Skala))); }

    // ZBLIŻENIE: kamera gracza liczy swój widok od nowa w każdej klatce, więc tu tylko nakładamy na niego obrót i kąt widzenia.
    void LateUpdate()
    {
        var k = Camera.main; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); var gr = BraxChampionsGry.Gracz;
        bool wolno = leci && k && !k.targetTexture && !BraxPadKreator.Otwarty && !BraxPC.KursorWolny && !(gr && gr.Wstrzymany);
        if (wolno && Time.unscaledTime >= nastWidac)
        {
            nastWidac = Time.unscaledTime + .35f; var cel = Vector3.Lerp(samolot.position, baner.position, .5f); var o = k.transform.position; float d = Vector3.Distance(o, cel);
            widac = d < 950f && !Physics.Linecast(o + (cel - o) / d * 3f, cel, ~(1 << 8), QueryTriggerInteraction.Ignore);
        }
        bool chce = wolno && (Input.GetKey(KeyCode.V) || BraxPad.Trzyma(BraxPad.P.RB)); Podpowiedz = wolno && widac && !chce; Zbliza = chce;
        if (!k || !leci && zblizenie < .001f) { Oddaj(k); return; }
        if (zblizenie <= 0f) { if (!chce) return; fovGracza = k.fieldOfView; trzyma = 0f; }
        zblizenie = Mathf.MoveTowards(zblizenie, chce ? 1f : 0f, dt / (chce ? .9f : .55f)); trzyma = chce ? trzyma + dt : trzyma;
        if (zblizenie <= 0f) { Oddaj(k); return; }
        // najpierw cały zestaw od dziobu do końca banera, po 2,5 s sam baner
        float naBaner = Mathf.SmoothStep(0f, 1f, (trzyma - 2.5f) / 1.6f), z = Mathf.SmoothStep(0f, 1f, zblizenie); Vector3 dziob = samolot.position + samolot.forward * 17f, koniec = baner.position - baner.forward * 37f, przod = baner.position - baner.forward * 8f;
        Vector3 a2 = Vector3.Lerp(dziob, przod, naBaner), srodek = (a2 + koniec) * .5f, doCelu = srodek - k.transform.position; float odl = Mathf.Max(20f, doCelu.magnitude);
        float szer = Vector3.ProjectOnPlane(a2 - koniec, doCelu / odl).magnitude * 1.22f + 6f, fov = Mathf.Clamp(2f * Mathf.Atan(szer * .5f / odl / Mathf.Max(.5f, k.aspect)) * Mathf.Rad2Deg, 4.5f, fovGracza);
        k.transform.rotation = Quaternion.Slerp(k.transform.rotation, Quaternion.LookRotation(doCelu), z); k.fieldOfView = Mathf.Exp(Mathf.Lerp(Mathf.Log(fovGracza), Mathf.Log(fov), z));
    }
    void Oddaj(Camera k) { if (fovGracza > 0f && k) k.fieldOfView = fovGracza; fovGracza = 0f; zblizenie = 0f; }

    // szum odrzutowca liczony raz: niski łoskot, szum powietrza i cichy świst turbiny; początek i koniec pętli zlane
    static AudioClip Szum()
    {
        const int hz = 22050, n = hz * 4, z = hz / 4; var d = new float[n + z]; uint s = 2463534242u; float a = 0f, b = 0f, c = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5; float r = s / 4294967295f * 2f - 1f; a += (r - a) * .018f; b += (r - b) * .12f; c += (a - c) * .5f; float t = i / (float)hz;
            d[i] = c * 3.4f + b * .32f + Mathf.Sin(t * 6.2831853f * 1730f) * .012f + Mathf.Sin(t * 6.2831853f * 2590f) * .006f;
        }
        var w = new float[n]; float max = .001f; for (int i = 0; i < n; i++) { w[i] = i < z ? Mathf.Lerp(d[n + i], d[i], i / (float)z) : d[i]; max = Mathf.Max(max, Mathf.Abs(w[i])); }
        for (int i = 0; i < n; i++) w[i] *= .8f / max; var k = AudioClip.Create("samolot", n, 1, hz, false); k.SetData(w, 0); return k;
    }
}
#endif
