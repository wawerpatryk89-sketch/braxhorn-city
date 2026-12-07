using UnityEngine;

// THE AUTOMATIC CAR WASH of the petrol station moved from the estate (owner 7.12.2026 17:56 "stację benzynową z myjnią trzeba
// przenieść"; on the estate, owner 3.11 15:02: "myjnia ma być funkcjonalna"). The estate's BraxMyjnia in the city's terms: when
// a car stands in the hall, the gantry rides its rails from the door to the hall's end and back (24 s) and the three brushes
// turn; then it waits until the car has left. Everything in the frame of the gantry's parent (the station may stand turned
// and moved): strefaSrodek, zStart and zKoniec are that parent's local coordinates, as the estate's builder gives them.
// 7.12 (owner 20:48: "a ta myjnia jest normalnie funkcjonalna? Woda tam leci, wszystko jest?" - it had no water): while it
// washes the gantry's water jets run (woda: the whole cycle), its foam jets on the way in (piana: the first half), and one
// sound plays from the gantry - the jets' hiss and the brushes' slapping, made here once (a 3 s loop, no recording), faded
// in and out.
public sealed class BraxChampionsMyjnia : MonoBehaviour
{
    public Transform portal, poziom;
    public Transform[] pion;
    public GameObject woda, piana;
    public Vector3 strefaSrodek, strefaRozmiar;
    public float zStart, zKoniec, cykl = 24f;
    public float glosnosc = .55f;
    float faza, doSprawdzenia, glos; bool myje, zrobione, jest;
    AudioSource dzwiek;
    static AudioClip klip;
    static readonly Collider[] bufor = new Collider[24];

    // a car = anything of a BraxChampionsCar (the city's cars) or a BraxAuto standing in the hall
    bool AutoWHali()
    {
        var rama = portal.parent;
        var srodek = rama ? rama.TransformPoint(strefaSrodek) : strefaSrodek;
        int n = Physics.OverlapBoxNonAlloc(srodek, strefaRozmiar * .5f, bufor, rama ? rama.rotation : Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (bufor[i] && (bufor[i].GetComponentInParent<BraxChampionsCar>() || bufor[i].GetComponentInParent<BraxAuto>())) return true;
        return false;
    }

    /// <summary>The wash's sound: high hiss (white noise with its lows taken off) for the jets, a low rumble slapped 7 times a
    /// second for the brushes; 3 s, its end blended into its start (no click in the loop).</summary>
    public static float[] Probki(int sr, float sekundy)
    {
        int n = Mathf.RoundToInt(sr * sekundy), f = sr / 5; var x = new float[n + f]; var r = new System.Random(7);
        float lp = 0f, lpWolny = 0f, dud = 0f;
        for (int i = 0; i < x.Length; i++)
        {
            float bialy = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += (bialy - lp) * .55f; lpWolny += (bialy - lpWolny) * .04f;
            float syk = lp - lpWolny;                                              // the jets: the noise without its lows
            dud += (bialy - dud) * .012f;                                         // the brushes: a deep rumble
            float t = i / (float)sr, klap = .55f + .45f * Mathf.Sin(2f * Mathf.PI * 7f * t);
            x[i] = .42f * syk + 1.6f * dud * klap;
        }
        for (int i = 0; i < f; i++) { float u = i / (float)f; x[i] = x[i] * u + x[n + i] * (1f - u); }
        var o = new float[n]; float max = 1e-4f;
        for (int i = 0; i < n; i++) { o[i] = x[i]; max = Mathf.Max(max, Mathf.Abs(x[i])); }
        for (int i = 0; i < n; i++) o[i] *= .8f / max;
        return o;
    }

    void Start()
    {
        if (!portal) return;
        if (!klip) { const int sr = 22050; var d = Probki(sr, 3f); klip = AudioClip.Create("myjnia: woda i szczotki", d.Length, 1, sr, false); klip.SetData(d, 0); }
        dzwiek = portal.gameObject.AddComponent<AudioSource>();
        dzwiek.clip = klip; dzwiek.loop = true; dzwiek.playOnAwake = false; dzwiek.spatialBlend = 1f; dzwiek.rolloffMode = AudioRolloffMode.Logarithmic;
        dzwiek.minDistance = 4f; dzwiek.maxDistance = 45f; dzwiek.dopplerLevel = 0f; dzwiek.volume = 0f;
        if (woda) woda.SetActive(false);
        if (piana) piana.SetActive(false);
    }

    void Update()
    {
        if (!portal) return;
        doSprawdzenia -= Time.deltaTime;
        if (doSprawdzenia <= 0f) { doSprawdzenia = .25f; jest = AutoWHali(); }
        if (!jest) zrobione = false;
        if (!myje && jest && !zrobione) { myje = true; faza = 0f; Debug.Log("MISTRZOWIE_MYJNIA mycie: start (woda, piana, szczotki, dźwięk)"); }
        // the sound fades in and out over ~0.7 s
        glos = Mathf.MoveTowards(glos, myje ? glosnosc : 0f, Time.deltaTime * 1.5f);
        if (dzwiek)
        {
            dzwiek.volume = glos;
            if (glos > 0f && !dzwiek.isPlaying) dzwiek.Play(); else if (glos <= 0f && dzwiek.isPlaying) dzwiek.Stop();
        }
        if (woda && woda.activeSelf != myje) woda.SetActive(myje);
        bool pianaTeraz = myje && faza < .5f;
        if (piana && piana.activeSelf != pianaTeraz) piana.SetActive(pianaTeraz);
        if (!myje) return;
        faza += Time.deltaTime / Mathf.Max(4f, cykl);
        float k = faza < .5f ? faza * 2f : 2f - faza * 2f;
        var p0 = portal.localPosition; p0.z = Mathf.Lerp(zStart, zKoniec, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k))); portal.localPosition = p0;
        float w = 420f * Time.deltaTime;
        if (pion != null) for (int i = 0; i < pion.Length; i++) if (pion[i]) pion[i].Rotate(0f, i % 2 == 0 ? w : -w, 0f, Space.Self);
        if (poziom) poziom.Rotate(0f, w, 0f, Space.Self);
        if (faza >= 1f) { myje = false; zrobione = true; Debug.Log("MISTRZOWIE_MYJNIA mycie: koniec"); }
    }
}
