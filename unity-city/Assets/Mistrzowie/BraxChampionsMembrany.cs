using UnityEngine;

// MIASTO MISTRZÓW — membrany głośników dyskoteki PULS pracują z muzyką (właściciel 1.12.2026 17:52: „robisz wiszące dwa
// duże wyżej, z bębnami widocznymi i pracującymi, jak muzyka gra, i tak samo te stojące”).
// Muzyka gra z jednego źródła (BraxClaudeMuzyka sali, jego AudioSource powstaje w Start). Ten komponent raz na klatkę czyta
// widmo tego źródła (512 pasm), liczy obwiednię basu (40–160 Hz) i średnich (200–2500 Hz) i przesuwa membrany:
//  • każda membrana to obiekt, którego oś Z wychodzi z głośnika, a obręcz leży w płaszczyźnie z = 0 — skala Z zmienia
//    głębokość stożka, więc środek z kopułką wychodzi do przodu i cofa się, a obręcz zostaje na zawieszeniu (bez szczeliny);
//  • basy i duże głośniki idą za basem (stopa w muzyce), górne paczki za średnimi;
//  • automatyczne wzmocnienie (szczyt opada w 3 s): ruch jest widoczny i przy cichszej muzyce, i za ścianą przez filtr;
//  • muzyka nie gra (gracz daleko, pauza) albo gracz dalej niż `zasieg` — membrany wracają do spoczynku i nic nie jest liczone.
// Bez alokacji w Update; jedno FFT na klatkę dla wszystkich membran.
public sealed class BraxChampionsMembrany : MonoBehaviour
{
    public Behaviour muzyka;                       // BraxClaudeMuzyka sali
    public Transform[] membrany = new Transform[0];
    public float[] skok = new float[0];            // ruch membrany jako część głębokości stożka (0.4 = 40 %)
    public int[] pasmo = new int[0];               // 0 bas, 1 średnie
    public float zasieg = 70f;                     // m świata od tego obiektu

    AudioSource src; Transform gracz; float szukaj, aktywny = 0f;
    readonly float[] widmo = new float[512];
    readonly float[] obw = new float[2], szczyt = { 1e-4f, 1e-4f };
    int b0 = 1, b1 = 3, s0 = 4, s1 = 53;
    bool wSpoczynku = true;

    void Start()
    {
        float pas = AudioSettings.outputSampleRate * .5f / widmo.Length;          // Hz na pasmo
        if (pas <= 0f) pas = 46.875f;
        b0 = Mathf.Max(1, Mathf.FloorToInt(40f / pas)); b1 = Mathf.Max(b0, Mathf.CeilToInt(160f / pas));
        s0 = Mathf.Max(b1 + 1, Mathf.FloorToInt(200f / pas)); s1 = Mathf.Min(widmo.Length - 1, Mathf.Max(s0, Mathf.CeilToInt(2500f / pas)));
    }

    bool Blisko()
    {
        if (!gracz && Time.unscaledTime >= szukaj)
        {
            szukaj = Time.unscaledTime + 1f;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb && mb.GetType().Name == "BraxGymPlayer") { gracz = mb.transform; break; }
        }
        return gracz && (gracz.position - transform.position).sqrMagnitude < zasieg * zasieg;
    }

    void Update()
    {
        if (!src && muzyka) src = muzyka.GetComponent<AudioSource>();
        bool gra = src && src.isPlaying && src.volume > .002f && Blisko();
        float dt = Time.deltaTime;
        aktywny = Mathf.MoveTowards(aktywny, gra ? 1f : 0f, dt * 2f);
        if (!gra && aktywny <= 0f)
        {
            if (!wSpoczynku) { Ustaw(0f, 0f, 0f); wSpoczynku = true; }
            obw[0] = obw[1] = 0f;
            return;
        }
        if (gra)
        {
            src.GetSpectrumData(widmo, 0, FFTWindow.BlackmanHarris);
            Pasmo(0, b0, b1, dt, .012f, .11f);
            Pasmo(1, s0, s1, dt, .008f, .07f);
        }
        else { obw[0] *= Mathf.Exp(-dt / .1f); obw[1] *= Mathf.Exp(-dt / .1f); }
        Ustaw(Mathf.Clamp01(obw[0] / szczyt[0]) * aktywny, Mathf.Clamp01(obw[1] / szczyt[1]) * aktywny, aktywny);
        wSpoczynku = false;
    }

    // obwiednia pasma: szybkie narastanie (uderzenie stopy), wolniejsze opadanie; szczyt pamiętany przez kilka sekund
    void Pasmo(int k, int a, int e, float dt, float narastanie, float opadanie)
    {
        float s = 0f;
        for (int i = a; i <= e; i++) s += widmo[i] * widmo[i];
        float poziom = Mathf.Sqrt(s);
        float t = poziom > obw[k] ? narastanie : opadanie;
        obw[k] += (poziom - obw[k]) * (1f - Mathf.Exp(-dt / t));
        szczyt[k] = Mathf.Max(obw[k], szczyt[k] * Mathf.Exp(-dt / 3f), 1e-5f);
    }

    // n = 0: cisza w utworze (membrana lekko cofnięta), n = 1: wypchnięta do przodu; akt = 0: spoczynek (skala 1), płynnie
    void Ustaw(float bas, float srednie, float akt)
    {
        for (int i = 0; i < membrany.Length; i++)
        {
            var t = membrany[i]; if (!t) continue;
            float n = (i < pasmo.Length && pasmo[i] == 1) ? srednie : bas;
            float a = i < skok.Length ? skok[i] : .3f;
            float z = 1f + a * (.3f * akt - n);              // od +30 % (cofnięta) do -70 % (wypchnięta) skoku
            t.localScale = new Vector3(1f, 1f, z);
        }
    }

    void OnDisable() { Ustaw(0f, 0f, 0f); wSpoczynku = true; }
}
