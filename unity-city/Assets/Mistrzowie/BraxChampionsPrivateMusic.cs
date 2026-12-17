using UnityEngine;
using System;

// All three stems have the same sample grid. No decoding, seeking or track swaps at either join.
[DefaultExecutionOrder(-110)]
[DisallowMultipleComponent]
public sealed class BraxChampionsPrivateMusic : MonoBehaviour
{
    public BraxChampionsPrivateAccess dostep;
    public AudioClip[] kanaly;
    public Transform[] kolumny, membrany;
    public Bounds salaLokalnie;
    public const int Rate = 44100, Samples = 12474567, Beats = 522;
    public const double Period = (double)Samples / Rate;
    static readonly int[] SamplesAtBeat = { 0, 460404, 920323, 1380462, 1840381, 2300697, 2761189, 3221770, 3681953, 4142445, 4603202, 4948770, 5006320, 5267833, 5526612, 5785655, 6131532, 6477364, 6823240, 7168764, 7514287, 7859061, 8203570, 8547727, 8891530, 9235202, 9578035, 9920074, 10261144, 10600405, 10939931, 11281177, 11622379, 11963757, 12304385, 12474567 };
    static readonly int[] BeatNumber = { 0, 16, 32, 48, 64, 80, 96, 112, 128, 144, 160, 172, 174, 186, 198, 210, 226, 242, 258, 274, 290, 306, 322, 338, 354, 370, 386, 402, 418, 434, 450, 466, 482, 498, 514, 522 };

    // The first track runs near 92 BPM. Track two speeds up, so interpolate measured anchors.
    static double ConvertTime(double v, int[] from, int[] to)
    {
        int last = from.Length - 1;
        double cycle = Math.Floor(v / from[last]);
        double x = v - from[last] * cycle;
        int a = 0, b = last;
        while (b > a + 1)
        {
            int m = (a + b) / 2;
            if (x < from[m]) b = m; else a = m;
        }
        return cycle * to[last] + to[a] + (to[b] - to[a]) * ((x - from[a]) / (from[b] - from[a]));
    }
    public static double BeatAt(double seconds) => ConvertTime(seconds * Rate, SamplesAtBeat, BeatNumber);
    public static double SecondsAt(double beat) => ConvertTime(beat, BeatNumber, SamplesAtBeat) / Rate;

    readonly AudioSource[] sources = new AudioSource[3];
    readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[2];
    readonly Vector3[] nominal = new Vector3[3], axis = new Vector3[3];
    readonly float[] waveform = new float[256];
    double scheduled, heldAt;
    bool running, held;
    float aperture, duck = 1f, energy, peak = .05f, radiusGain;
    int session;
    public int Session => session;
    public double Seconds => Math.Max(0, (held ? heldAt : AudioSettings.dspTime) - scheduled);
    public bool Active => running && (held ? heldAt : AudioSettings.dspTime) >= scheduled;

    void Awake()
    {
        if (!dostep || !dostep.drzwi || kanaly == null || kanaly.Length != 3 || kolumny == null || kolumny.Length != 3)
        { Debug.LogError("B2 – brak odwołania do wejścia lub nagłośnienia"); enabled = false; return; }
        for (int i = 0; i < 3; i++)
        {
            if (!kolumny[i] || !kanaly[i] || kanaly[i].channels != 1 || kanaly[i].frequency != Rate ||
                Math.Abs(kanaly[i].samples - Samples) > 1 || kanaly[i].samples != kanaly[0].samples)
            { Debug.LogError("B2 – niezgodny kanał " + i); enabled = false; return; }
        }
        for (int i = 0; i < 3; i++)
        {
            var emitter = new GameObject("B2 | " + (i == 2 ? "SUB" : i == 0 ? "L" : "R"));
            emitter.transform.SetParent(kolumny[i], false);
            emitter.transform.localPosition = Vector3.up * (i == 2 ? .275f : .7f);
            var s = sources[i] = emitter.AddComponent<AudioSource>();
            s.clip = kanaly[i]; s.playOnAwake = false; s.loop = true; s.volume = 0f;
            // Manual distance and direction in nominal casino metres, including the acoustical portal at the bar.
            s.spatialBlend = 0f; s.dopplerLevel = 0f; s.priority = 44;
            if (i < 2)
            {
                filters[i] = emitter.AddComponent<AudioLowPassFilter>();
                filters[i].cutoffFrequency = 650f; filters[i].lowpassResonanceQ = .707f;
            }
            if (Application.platform != RuntimePlatform.WebGLPlayer) emitter.AddComponent<BraxGlosnoscKanalu>();
            if (membrany != null && i < membrany.Length && membrany[i])
            {
                var cone = membrany[i];
                nominal[i] = cone.localPosition;
                axis[i] = cone.parent.InverseTransformVector(kolumny[i].TransformVector(Vector3.forward));
            }
        }
    }

    void StartTogether()
    {
        scheduled = AudioSettings.dspTime + .16;
        for (int i = 0; i < 3; i++) sources[i].PlayScheduled(scheduled);
        running = true; held = false; session++;
    }
    void StopTogether()
    {
        for (int i = 0; i < 3; i++)
        {
            if (sources[i]) { sources[i].Stop(); sources[i].volume = 0f; }
            if (membrany != null && i < membrany.Length && membrany[i] && axis[i] != Vector3.zero)
                membrany[i].localPosition = nominal[i];
        }
        running = held = false; energy = radiusGain = 0f; peak = .05f;
    }
    void OnDisable() { StopTogether(); aperture = 0f; }
    void OnDestroy()
    {
        foreach (var s in sources) if (s) Destroy(s.gameObject);
    }
    void Update()
    {
        if (AudioListener.pause) return; // Unity also suspends its DSP clock during listener pause.
        if (Time.timeScale <= 0f)
        {
            if (running && !held)
            {
                if (!Active) { StopTogether(); return; }
                heldAt = AudioSettings.dspTime; held = true;
                foreach (var s in sources) s.Pause();
            }
            return;
        }
        if (held)
        {
            scheduled += AudioSettings.dspTime - heldAt;
            foreach (var s in sources) s.UnPause();
            held = false;
        }
        var player = BraxChampionsGry.Gracz;
        if (!player || !dostep || !dostep.drzwi) { if (running) StopTogether(); return; }
        float dt = Time.unscaledDeltaTime;
        bool open = dostep.drzwi.Otwarta;
        aperture = Mathf.MoveTowards(aperture, open ? 1f : 0f, dt / 1.2f);
        Vector3 pos = player.transform.position;
        Vector3 p = transform.InverseTransformPoint(pos);
        bool hall = salaLokalnie.Contains(p);
        bool top = p.z >= 27.12f && p.z < 29.45f && p.x >= -31.84f && p.x <= -30.36f && p.y >= -.16f && p.y < 2.9f;
        bool shaft = p.z >= 29.45f && p.z <= 36.78f && p.x >= -31.84f && p.x <= -28.76f && p.y >= -8.85f && p.y < 2.9f;
        bool path = p.z >= 26.42f && p.z < 29.45f && p.x >= -30.24f && p.x <= -28.76f && p.y >= -8.85f && p.y < -5.65f;
        bool vip = p.z >= 15.4f && p.z < 27.35f && p.x >= -33f && p.x <= -25f && p.y >= -.18f && p.y <= 4.6f;
        bool inside = hall || top || shaft || path;
        if (!running)
        {
            if (!(inside || (open && vip))) return;
            StartTogether();
        }
        if (!held && Seconds > .45 && (!sources[0].isPlaying || !sources[1].isPlaying || !sources[2].isPlaying))
        {
            StopTogether(); return; // recover on the next update after an audio device reset
        }
        float depth = Mathf.InverseLerp(.25f, -8.6f, p.y);
        float toRoom = Mathf.InverseLerp(36.6f, 26.5f, p.z);
        Vector3 door = new Vector3(-31.10f, 1.40f, 27.15f);
        float toBar = Mathf.Clamp01(1f - Vector3.Distance(p, door) / 11f);
        float gain = 0f, cutoff = 580f;
        if (hall) { gain = 1f; cutoff = 20500f; }
        else if (path) { gain = Mathf.Lerp(.53f, .95f, toRoom); cutoff = Mathf.Lerp(3000f, 16000f, toRoom * toRoom); }
        else if (shaft || top) { gain = .225f + depth * .305f; cutoff = 820f + 2180f * depth * depth; }
        else if (vip) gain = aperture * (.048f + .174f * toBar);
        float fade = 1f - Mathf.Exp(-dt * 5.5f);
        radiusGain = Mathf.Lerp(radiusGain, gain, fade);
        duck = Mathf.MoveTowards(duck, BraxChampionsPrivateFace.RozmowaTrwa ? .41f : 1f, dt * 3f);
        if (!inside && !(vip && open) && gain < .0001f && radiusGain < .001f) { StopTogether(); return; }
        Camera cam = Camera.main;
        Vector3 right = cam ? cam.transform.right : transform.right;
        float sub = 0f;
        for (int i = 0; i < 3; i++)
        {
            var s = sources[i];
            Vector3 dir = s.transform.position - pos;
            float dist = transform.InverseTransformVector(dir).magnitude;
            float near = hall ? .48f + .52f / (1f + dist * dist / 16f) : 1f;
            if (vip && !inside) dir = transform.TransformPoint(door) - pos;
            float side = Vector3.Dot(dir.normalized, right);
            float pan = i == 2 ? .13f * side : Mathf.Clamp(.74f * side + (i == 0 ? -.14f : .14f), -.95f, .95f);
            s.panStereo = Mathf.Lerp(s.panStereo, pan, fade);
            float volume = radiusGain * duck * near * (i == 2 ? .72f : .45f);
            if (Application.platform == RuntimePlatform.WebGLPlayer) volume *= BraxUstawienia.Muzyka;
            s.volume = volume;
            if (i < 2)
            {
                var f = filters[i];
                f.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(f.cutoffFrequency), Mathf.Log(cutoff), fade));
            }
            else sub = volume;
        }
        float rms = 0f;
        if (hall && Active && sub > .001f && BraxUstawienia.Muzyka > .001f)
        {
            sources[2].GetOutputData(waveform, 0);
            for (int i = 0; i < waveform.Length; i++) rms += waveform[i] * waveform[i];
            rms = Mathf.Sqrt(rms / waveform.Length);
        }
        peak = Mathf.Max(.004f, Mathf.Max(rms, peak * Mathf.Exp(-dt * .6f)));
        energy = Mathf.Lerp(energy, Mathf.Clamp01(rms / peak), 1f - Mathf.Exp(-dt * (rms > energy * peak ? 60f : 16f)));
        if (membrany != null)
            for (int i = 0; i < Mathf.Min(3, membrany.Length); i++)
                if (membrany[i]) membrany[i].localPosition = nominal[i] + axis[i] * ((i == 2 ? .004f : .0025f) * energy);
    }
}
