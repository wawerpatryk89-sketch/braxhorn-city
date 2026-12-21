using UnityEngine;

// MIASTO R1 — dźwięk motoru żużlowego (10.12.2026, właściciel 08:12–08:14: „dźwięki speedwayów… możesz robić prawidłowo… jeszcze
// lepszy”). Syntezator BraxSilnikZuzelSynth gra na bieżąco (OnAudioFilterRead) z obrotami liczonymi z jazdy:
//  • jeden bieg: obroty rosną z prędkością (wolne ~2 200, pełne ~12 000 obr./min przy prędkości maksymalnej);
//  • w ślizgu tylne koło buksuje — obroty o kilka–kilkanaście procent wyżej, im więcej gazu w ślizgu;
//  • na postoju gaz = wkręcanie silnika na sprzęgle (jak w parku maszyn); pod taśmą (BraxZuzelBieg: dojazd, pod taśmą, zielone)
//    zawodnik trzyma silnik na wysokich obrotach seriami, jak na prawdziwym starcie;
//  • odpuszczony gaz przy wysokich obrotach — strzały w wydechu (w syntezatorze).
// Gra tylko, gdy ktoś siedzi na motorze albo motor jedzie; dźwięk 3D (słychać z trybun, cichnie z odległością).
[RequireComponent(typeof(BraxVessel))]
public sealed class BraxSilnikZuzel : MonoBehaviour
{
    public float obrotyWolne = 2200f, obrotyMax = 12000f;
    public float glosnosc = .9f;

    BraxVessel v; AudioSource src; BraxSilnikZuzelSynth syn;
    float nastSeria, seriaRpm = 9000f, seriaGaz = .9f;

    void Awake() { v = GetComponent<BraxVessel>(); if (v) v.silnikZuzel = this; }

    void Utworz()
    {
        syn = new BraxSilnikZuzelSynth(AudioSettings.outputSampleRate, GetInstanceID());
        src = gameObject.AddComponent<AudioSource>();
        // nośnik: stała 1 w pętli — filtr OnAudioFilterRead i tak nadpisuje próbki (źródło musi grać, żeby filtr był wołany)
        var nosnik = AudioClip.Create("żużel: nośnik syntezatora", 1024, 1, AudioSettings.outputSampleRate, false);
        var jedynki = new float[1024]; for (int i = 0; i < jedynki.Length; i++) jedynki[i] = 1f; nosnik.SetData(jedynki, 0);
        src.clip = nosnik; src.loop = true; src.playOnAwake = false; src.spatialBlend = 1f; src.dopplerLevel = .6f;
        src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 5f; src.maxDistance = 260f; src.priority = 64; src.volume = glosnosc;
    }

    void Update()
    {
        if (!v) return;
        var relacja = R1Transmisja.Biezaca;
        bool dojazdCzworki = relacja && relacja.PodTasma(v);
        bool gra = v.Occupied || dojazdCzworki || Mathf.Abs(v.Speed) > .3f;
        if (!gra) { if (src && src.isPlaying) src.Pause(); return; }
        if (!src) Utworz();
        float v01 = Mathf.Clamp01(Mathf.Abs(v.Speed) / Mathf.Max(.1f, v.maxSpeed));
        float gaz = v.Occupied ? v.Gaz : 0f;
        float slizg = Mathf.Clamp01(Mathf.Abs(v.Slizg) / 30f);
        float rpm = obrotyWolne + v01 * (obrotyMax - obrotyWolne);
        rpm *= 1f + .14f * slizg * gaz;                                  // buksowanie w ślizgu
        if (v01 < .1f) rpm = Mathf.Max(rpm, obrotyWolne + gaz * 8500f);  // na postoju: wkręcanie na sprzęgle
        else rpm += gaz * 600f;
        var bieg = BraxZuzelBieg.Bieg;
        if ((dojazdCzworki || (bieg && bieg.Motor == v && (bieg.Stan == BraxZuzelBieg.Faza.PodTasma || bieg.Stan == BraxZuzelBieg.Faza.Zielone || bieg.Stan == BraxZuzelBieg.Faza.Dojazd))) && v01 < .1f)
        {   // pod taśmą: serie wysokich obrotów (sprzęgło wciśnięte)
            if (Time.time > nastSeria)
            {
                bool wysoko = seriaRpm < 9000f || Random.value < .35f;
                seriaRpm = wysoko ? Random.Range(10200f, 11600f) : Random.Range(6200f, 7600f);
                seriaGaz = wysoko ? .95f : .35f;
                nastSeria = Time.time + Random.Range(.28f, .6f);
            }
            rpm = Mathf.Max(rpm, seriaRpm); gaz = Mathf.Max(gaz, seriaGaz);
        }
        syn.ObrotyCel = rpm; syn.Gaz = gaz;
        src.volume = glosnosc;
        if (!src.isPlaying) src.Play();
    }

    void OnAudioFilterRead(float[] data, int kanaly)
    {
        var s = syn;
        if (s == null) { System.Array.Clear(data, 0, data.Length); return; }
        s.Generuj(data, kanaly, true);   // × nośnik (1,0) — działa i przed, i po przestrzennym tłumieniu Unity
    }
}
