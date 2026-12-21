using UnityEngine;

// MIASTO R1 — ŻUŻEL: maszyna startowa i światła toru (stadion przy Sportowej).
// 8.12.2026, 23:49 właściciel: „musisz zaprogramować potem taśmę do startu, prawdziwą i cały przebieg”; 9.12, 00:03: „Taśma musi
// być startowa dobrze… Wszystko jak w prawdziwym żużlu”.
// Ten komponent stoi w scenie przy linii startu (stawia go BraxR1Zuzel.Start z danych osiedle_punkty.json „zuzel_tor”):
//  - niesie wymiary toru dla biegu (BraxZuzelBieg kopiuje je przy włączeniu — bieg trwa także wtedy, gdy ten kawałek świata
//    jest chwilowo zwolniony z pamięci),
//  - podnosi i opuszcza taśmy (grupa siatek „stadion_tasma” z generatora: dwie taśmy z suwakami; zwolnione idą w górę w ok. 0,2 s),
//  - zapala światła emisją ich materiałów: zielone startu, czerwone przerwania biegu (migają), pomarańczowe wezwania na start
//    (miga), światło wykluczenia w kolorze zawodnika. Stan świateł i taśmy podaje BraxZuzelBieg.
public sealed class BraxZuzelStart : MonoBehaviour
{
    [Header("Tor (jednostki gry)")]
    public Vector3 srodek;                    // środek toru, wysokość nawierzchni przy krawężniku
    public Vector3 osA = Vector3.forward;     // wzdłuż prostych; na prostej startowej = kierunek jazdy
    public Vector3 osB = Vector3.right;       // w poprzek; prosta startowa leży po stronie ujemnej
    public float hs = 33f, ae = 29.93279f, bw = 36.65318f, szProsta = 12f, szLuk = 14.7f, startV;
    public float skala = 1f;                  // jednostek gry na metr
    public int okrazen = 4;
    public float rekordToru = 59.64f;         // rekord prawdziwego toru w Bydgoszczy (4 okrążenia, 8.05.2011)
    [Header("Maszyna startowa i światła")]
    public Transform tasma;
    public float podniesienie = 2.3f;         // o ile taśmy idą w górę (jednostki gry)
    public Material zielone, czerwone, zolte;
    public Material[] wykluczenia = new Material[0];
    public string[] kolory = new string[0];   // kolory zawodników w kolejności świateł wykluczenia
    [Header("Spiker zawodów (komentator)")]
    // 10.12 (właściciel 05:02 „stanowisko komentatora… którego będzie zawsze słychać, jak będzie jakiś Grand Prix”, 07:27 „z komentatorem”):
    // kwestie spikera (Assets/Claude/Audio/Zuzel/komentator_*.ogg, klucze jak w unity-tools/claude/zuzel/komentator.txt) — gra BraxZuzelBieg
    public AudioClip[] komentarz = new AudioClip[0];
    public string[] komentarzKlucze = new string[0];
    [Header("Kask na głowie zawodnika")]
    // 10.12 (właściciel 07:54: „najlepiej, jakby Brax mógł kask założyć… z automatu, żeby mu się zakładał, jak wsiada na motor”):
    // szablony kasków właściciela w kolorach drużyn (nieaktywne; przód = +Z, środek obrysu w punkcie 0, prawdziwa wielkość)
    public GameObject[] kaski = new GameObject[0];
    public string[] kaskiKolory = new string[0];

    static readonly int Emisja = Shader.PropertyToID("_EmissionColor");
    Vector3 tasmaDol; bool tasmaOk; float tasmaY; int stanSwiatel = -1;

    void OnEnable() { BraxZuzelBieg.Podlacz(this); }

    R1Transmisja relacja;
    float nastepnaKontrola;
    static readonly int[] Obsada = { 1, 5, 9, 16 };

    void OnDisable()
    {
        if (relacja) relacja.Wylacz();
        Swiatla(false, false, false, -1);
        stanSwiatel = -1;
    }

    // Nie wystarczy sama obecność motocykli w parku maszyn.
    // Czwórka musi wspólnie podjeżdżać pod taśmę po stronie prostej startowej.
    void KontrolaObsady(BraxZuzelBieg b)
    {
        if (relacja && R1Transmisja.Biezaca == relacja)
        {
            if (!b.Motor || !relacja.WObsadzie(b.Motor) || b.Stan == BraxZuzelBieg.Faza.Brak)
                relacja.Wylacz();
            return;
        }
        if (R1Transmisja.Aktywna || !b.Motor || skala <= 0f || Time.time < nastepnaKontrola ||
            (b.Stan != BraxZuzelBieg.Faza.Dojazd && b.Stan != BraxZuzelBieg.Faza.PodTasma)) return;
        nastepnaKontrola = Time.time + .4f;
        if (System.Array.IndexOf(Obsada, b.Motor.zuzelNumer) < 0) return;
        var motory = new BraxVessel[4];
        foreach (var m in FindObjectsByType<BraxVessel>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!m || !m.zuzel || !m.isActiveAndEnabled) continue;
            int i = System.Array.IndexOf(Obsada, m.zuzelNumer);
            if (i < 0) continue;
            var d = m.transform.position - srodek;
            float doTasmy = (startV - Vector3.Dot(d, osA.normalized)) / skala;
            float odWewnetrznej = (-Vector3.Dot(d, osB.normalized) - bw) / skala;
            if (doTasmy < 0 || doTasmy > 33f || odWewnetrznej < 0 || odWewnetrznej > szProsta / skala ||
                Vector3.Dot(m.transform.forward, osA.normalized) < .8f) continue;
            if (motory[i]) return;
            motory[i] = m;
        }
        if (System.Array.IndexOf(motory, b.Motor) < 0) return;
        foreach (var motor in motory) if (!motor) return;
        if (!relacja) relacja = GetComponent<R1Transmisja>();
        if (!relacja) relacja = gameObject.AddComponent<R1Transmisja>();
        relacja.tor = this;
        relacja.motory = motory;
        relacja.NowyBieg();
    }

    public int IndeksKoloru(string kolor)
    {
        for (int i = 0; i < kolory.Length; i++) if (kolory[i] == kolor) return i;
        return -1;
    }

    void Update()
    {
        var b = BraxZuzelBieg.Bieg;
        if (!b) return;
        KontrolaObsady(b);
        if (tasma)
        {
            if (!tasmaOk) { tasmaDol = tasma.localPosition; tasmaOk = true; tasmaY = b.TasmaWGorze ? podniesienie : 0f; }
            float cel = b.TasmaWGorze ? podniesienie : 0f;
            tasmaY = Mathf.MoveTowards(tasmaY, cel, Time.deltaTime * podniesienie / (b.TasmaWGorze ? .2f : 1.6f));
            tasma.localPosition = tasmaDol + Vector3.up * tasmaY;
        }
        bool mig = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < .5f;
        bool cz = b.Czerwone && mig, zo = b.Zolte && mig;
        int stan = (b.Zielone ? 1 : 0) | (cz ? 2 : 0) | (zo ? 4 : 0) | ((b.Wykluczony + 1) << 3);
        if (stan == stanSwiatel) return;
        stanSwiatel = stan;
        Swiatla(b.Zielone, cz, zo, b.Wykluczony);
    }

    void Swiatla(bool z, bool c, bool p, int wykluczony)
    {
        Swiec(zielone, z ? new Color(.1f, 1f, .25f) * 3f : Color.black);
        Swiec(czerwone, c ? new Color(1f, .08f, .05f) * 3f : Color.black);
        Swiec(zolte, p ? new Color(1f, .6f, .05f) * 3f : Color.black);
        for (int i = 0; i < wykluczenia.Length; i++) Swiec(wykluczenia[i], i == wykluczony ? Barwa(i < kolory.Length ? kolory[i] : "") * 3f : Color.black);
    }

    static Color Barwa(string kolor)
    {
        switch (kolor)
        {
            case "czerwony": return new Color(1f, .08f, .05f);
            case "niebieski": return new Color(.1f, .3f, 1f);
            case "zielony": return new Color(.1f, 1f, .25f);
            default: return new Color(1f, .85f, .1f);
        }
    }

    static void Swiec(Material m, Color c)
    {
        if (!m) return;
        if (c.maxColorComponent > 0f) m.EnableKeyword("_EMISSION");
        m.SetColor(Emisja, c);
    }
}
