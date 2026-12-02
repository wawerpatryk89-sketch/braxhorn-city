using UnityEngine;

// PULS (Miasto Mistrzów) — the hall's light show, 1:1 with R1's club NOVA (owner 2.12 00:29 "kula i lasery mają być tak samo
// ... mrugająca, tak jak są tam w R1 dokładnie. Ma być tak samo, dokładnie 1 do 1"; 04:04 "pamiętaj o oświetleniu, lasery i
// ta kula. Dokładnie to samo 1:1 z miasta R1 z dyskoteki"). R1's own BraxNovaEfekty in its newest form (branch
// claude/miasto-opus-20261031, 10-11.11: the lasers dark but for short flashes, the PAR LED cans and strobes blinking in
// their patterns, the distance counted from the hall's middle - the root stands at the world's origin) copied here whole,
// so R1's file stays R1's; one thing added: the BEAT comes from the music that plays in the hall (04:04 "w mieście R1 na
// Starym Rynku na balkonie jest set. Puść go w tej dyskotece") - the set's own beat map (its kick drums measured from the
// recording, as R1's BraxRytm) at the music's position, so the lasers, the cans, the strobes, the lamps and the LED floor
// (_NovaBeat) hit with the music; without the music the fixed tempo, as R1.
// Class = file, public fields without #if (rules 1-2). No particles.
public sealed class BraxChampionsPulsSwiatla : MonoBehaviour
{
    public Transform kula;
    public float obrotyNaMinute = 7f;
    public Transform[] lasery = new Transform[0];
    public Transform[] glowice = new Transform[0];
    public Transform[] migacze = new Transform[0];   // 10.11: reflektory PAR LED i stroboskopy (mrugają — soczewka świecąca włącz/wyłącz)
    public Light[] swiatla = new Light[0];
    public float bpm = 124f;
    public float zasieg = 48f;
    // 11.11 (właściciel 19:35: „światełka w klubie Nowa… stoją jak martwe”): PRZYCZYNA — korzeń klubu stoi w (0,0,0) świata
    // (BraxRegion.Root), a sala jest ~66 m dalej, więc odległość gracza liczona od transform.position nigdy nie spadała poniżej
    // 48 m: efekty nie startowały (lasery wyłączone od Awake, kula stała). Teraz odległość od środka sali (pole ustawiane przez
    // generator klubu); gdy pole puste — od transform.position jak dawniej.
    public Vector3 srodekSali;
    public bool maSrodekSali;
    // PULS: the music the beat follows (the object with BraxClaudeMuzyka: its AudioSource) and the set's beat map
    public GameObject muzyka;
    public float[] mapa;
    public float bpmMapy = 139.7f;
    AudioSource zrodlo;

    static readonly int idCzas = Shader.PropertyToID("_NovaCzas"), idBeat = Shader.PropertyToID("_NovaBeat"),
                        idAkt = Shader.PropertyToID("_NovaAktywny"), idKat = Shader.PropertyToID("_NovaKat");
    static readonly Color[] Barwy = { new Color(1f, .15f, .75f), new Color(.25f, .45f, 1f), new Color(.6f, .2f, 1f), new Color(.15f, .95f, .85f), new Color(1f, .35f, .2f) };

    Quaternion[] laserStart, glowStart;
    BraxStrob strob;   // 3.11 15:58 (właściciel): lasery i snopy głowic mrugają w zmiennym tempie (wspólny wzór z PULS CLUB)
    Renderer[][] laserR, migR; bool[] strobo;   // 10.11: lasery osobno — tylko krótkie błyski; migacze — własny wzór
    Transform gracz; float szukaj, czas, aktywny, kat;

    void Awake()
    {
        laserStart = new Quaternion[lasery.Length];
        for (int i = 0; i < lasery.Length; i++) if (lasery[i]) laserStart[i] = lasery[i].localRotation;
        glowStart = new Quaternion[glowice.Length];
        for (int i = 0; i < glowice.Length; i++) if (glowice[i]) glowStart[i] = glowice[i].localRotation;
        Shader.SetGlobalFloat(idAkt, 0f);
        strob = new BraxStrob();
        // 10.11 (właściciel 10:45: „lasery — nie że świeci ten laser, jak było, tylko ewentualnie może mrugać”): wiązki laserów
        // poza wspólnym stroboskopem — przez większość czasu zgaszone, krótkie błyski (LaserBlysk)
        laserR = new Renderer[lasery.Length][];
        for (int i = 0; i < lasery.Length; i++) { laserR[i] = BraxStrob.Wiazki(lasery[i], "wachlarz", "promie", "wiązk", "laser beam"); foreach (var r in laserR[i]) if (r) r.enabled = false; }
        foreach (var x in glowice) strob.Dodaj(BraxStrob.Wiazki(x, "snop", "stożek", "promie", "wiązk", "wachlarz", "beam"));
        migR = new Renderer[migacze.Length][]; strobo = new bool[migacze.Length];
        for (int i = 0; i < migacze.Length; i++)
        {
            migR[i] = BraxStrob.Wiazki(migacze[i], "soczewka świecąca"); strobo[i] = migacze[i] && migacze[i].name.Contains("stroboskop");
            foreach (var r in migR[i]) if (r) r.enabled = false;
        }
        Debug.Log("BRAXHORN_PULS_SWIATLA mruganie: źródeł " + strob.Ile + ", laserów (krótkie błyski) " + laserR.Length + ", migaczy " + migR.Length);
    }

    bool Blisko()
    {
        if (!gracz && Time.unscaledTime >= szukaj)
        {
            szukaj = Time.unscaledTime + 1f;
            var p = FindAnyObjectByType<BraxGymPlayer>(); if (p) gracz = p.transform;
        }
        if (!gracz) return false;
        var c = maSrodekSali ? srodekSali : transform.position;
        return (gracz.position - c).sqrMagnitude < zasieg * zasieg;
    }

    void Update()
    {
        bool b = Blisko();
        aktywny = Mathf.MoveTowards(aktywny, b ? 1f : 0f, Time.deltaTime * 1.5f);
        Shader.SetGlobalFloat(idAkt, aktywny);
        if (aktywny <= 0f) return;
        czas += Time.deltaTime;
        strob.Krok(czas, Time.deltaTime);
        float beat = Beat();
        Shader.SetGlobalFloat(idCzas, czas);
        Shader.SetGlobalFloat(idBeat, beat);
        // kula: obrót wokół pionu (kąt w radianach do shadera plamek — ten sam kierunek co obrót siatki kuli)
        kat = Mathf.Repeat(kat + Time.deltaTime * obrotyNaMinute / 60f * Mathf.PI * 2f, Mathf.PI * 2f);
        Shader.SetGlobalFloat(idKat, kat);
        if (kula) kula.localRotation = Quaternion.Euler(0f, -kat * Mathf.Rad2Deg, 0f);
        // lasery: omiatanie (wachlarz wokół osi pionowej) + kiwanie (wokół osi poprzecznej); tempo zmienia się co 8 bitów
        float tryb = Mathf.Floor(beat / 8f) % 3f;
        float tempo = tryb == 0f ? .35f : tryb == 1f ? .7f : .2f;
        for (int i = 0; i < lasery.Length; i++)
        {
            var t = lasery[i]; if (!t) continue;
            float f = i * 1.7f;
            float yaw = Mathf.Sin(czas * tempo * 2.1f + f) * 38f;
            float pitch = Mathf.Sin(czas * tempo * 1.3f + f * .6f) * 16f + (tryb == 2f ? Mathf.Sin(beat * Mathf.PI) * 6f : 0f);
            t.localRotation = laserStart[i] * Quaternion.Euler(pitch, yaw, 0f);
        }
        // lasery: krótki błysk (1/8 uderzenia) na co drugie uderzenie, tylko w co trzecim takcie (8 uderzeń); poza tym ciemno
        int takt = (int)(beat / 8f), ud = (int)beat % 8; float fb = beat - Mathf.Floor(beat);
        for (int i = 0; i < laserR.Length; i++)
        {
            bool on = takt % 3 == 2 && (ud + i) % 2 == 0 && fb < .12f;
            foreach (var r in laserR[i]) if (r && r.enabled != on) r.enabled = on;
        }
        // migacze: PAR LED — co takt inny wzór (gonitwa, błysk na uderzenie, na przemian), stroboskopy — 3 błyski w ostatnim uderzeniu taktu
        int wz = takt % 3, n = migR.Length;
        for (int i = 0; i < n; i++)
        {
            bool on;
            if (strobo[i]) on = ud == 7 && (fb * 6f) % 1f < .3f;
            else if (wz == 0) on = ((int)(beat * 2f) % Mathf.Max(1, n)) == i || ((int)(beat * 2f) + n / 2) % Mathf.Max(1, n) == i;
            else if (wz == 1) on = fb < .3f && (i + ud) % 3 != 0;
            else on = ((ud + i) % 2 == 0) ? fb < .55f : fb >= .5f && fb < .8f;
            foreach (var r in migR[i]) if (r && r.enabled != on) r.enabled = on;
        }
        for (int i = 0; i < glowice.Length; i++)
        {
            var t = glowice[i]; if (!t) continue;
            float f = i * 2.3f, s = czas * .45f;
            t.localRotation = glowStart[i] * Quaternion.Euler(Mathf.Sin(s * 2f + f) * 28f, Mathf.Sin(s + f) * 55f, 0f);
        }
        // światła sali: barwa w rytm (zmiana na każdy takt), jasność z pulsem bitu
        float puls = 1f - Mathf.Repeat(beat, 1f);
        for (int i = 0; i < swiatla.Length; i++)
        {
            var l = swiatla[i]; if (!l) continue;
            int k = ((int)(beat / 4f) + i) % Barwy.Length;
            l.color = Color.Lerp(l.color, Barwy[k], Time.deltaTime * 6f);
            l.intensity = (.55f + .65f * puls) * aktywny;   // 11.11: sala ciemniejsza (właściciel 19:35)
        }
    }

    // the beat at the music's position (the set's map: the last kick drum's number + the way to the next one); without the
    // music or its map the fixed tempo, as R1's NOVA
    float Beat()
    {
        if (!zrodlo && muzyka) zrodlo = muzyka.GetComponent<AudioSource>();
        if (!zrodlo || !zrodlo.clip || !zrodlo.isPlaying) return czas * bpm / 60f;
        return Uderzenie(zrodlo.time, mapa != null && mapa.Length > 1 ? bpmMapy : bpm, mapa);
    }
    public static float Uderzenie(float t, float bpm, float[] mapa)
    {
        if (mapa == null || mapa.Length < 2) return t * bpm / 60f;
        int n = mapa.Length;
        if (t <= mapa[0]) return (t - mapa[0]) * bpm / 60f;
        if (t >= mapa[n - 1]) return n - 1 + (t - mapa[n - 1]) * bpm / 60f;
        int lo = 0, hi = n - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (mapa[m] <= t) lo = m; else hi = m; }
        return lo + (t - mapa[lo]) / Mathf.Max(1e-3f, mapa[hi] - mapa[lo]);
    }

    void OnDisable() { Shader.SetGlobalFloat(idAkt, 0f); }
}
