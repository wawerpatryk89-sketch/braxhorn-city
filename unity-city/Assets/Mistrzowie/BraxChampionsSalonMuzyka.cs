using UnityEngine;

// Jeden zegar DSP, cztery rzeczywiste miejsca emisji. Nie mnożymy głośności przez liczbę kolumn.
[DisallowMultipleComponent]
public sealed class BraxChampionsSalonMuzyka : MonoBehaviour
{
    public AudioClip utwor;
    public Transform[] kolumny;
    [Range(0f,.32f)] public float poziom = .16f;
    readonly AudioSource[] glosniki = new AudioSource[4];
    readonly float[] wagi = new float[4];
    bool gra, pauza;
    float obwiednia;
    double start;
    void Awake()
    {
        if (!utwor || kolumny == null || kolumny.Length != 4) { enabled = false; return; }
        for (int i = 0; i < 4; ++i)
        {
            if (!kolumny[i]) { enabled = false; return; }
            var z = glosniki[i] = kolumny[i].gameObject.AddComponent<AudioSource>();
            z.playOnAwake = false; z.loop = true; z.clip = utwor; z.volume = 0;
            z.spatialBlend = .72f; z.spread = 48f; z.dopplerLevel = 0f; z.priority = 152;
            // Distance is handled below in hall coordinates. Keep Unity's direction and stereo panning.
            z.rolloffMode = AudioRolloffMode.Linear; z.minDistance = 150f; z.maxDistance = 151f;
            if (Application.platform != RuntimePlatform.WebGLPlayer) z.gameObject.AddComponent<BraxGlosnoscKanalu>();
        }
    }
    void ResetAudio(bool changed) { Stop(); }
    void OnEnable() { AudioSettings.OnAudioConfigurationChanged += ResetAudio; }
    void OnDisable() { AudioSettings.OnAudioConfigurationChanged -= ResetAudio; Stop(); }
    void Stop()
    {
        foreach (var z in glosniki) if (z) { z.Stop(); z.volume = 0f; }
        obwiednia = 0f; gra = pauza = false;
    }
    public static float Strefa(Vector3 p)
    {
        if (p.y < -.15f || p.y > 5.5f || Mathf.Abs(p.x) > 37.8f || p.z > 27.62f || p.z < -36.28f) return 0f;
        if (p.x <= -25f && p.x >= -33f && p.z >= 15.4f && p.z <= 27.35f) return 0f;
        if (p.x >= 26f && p.x <= 33f && p.z >= 19f && p.z <= 27.35f) return .12f;
        if (p.z < -27.8f)
        {
            float z = Mathf.Max(0f, -28f - p.z) / 8f;
            if (p.x * p.x / 289f + z * z > 1f && Mathf.Abs(p.x) > 2.80f) return 0f;
        }
        return Mathf.SmoothStep(.06f,1f,Mathf.InverseLerp(-36.28f,-21.5f,p.z));
    }
    void Update()
    {
        if (AudioListener.pause) return;
        bool hold = Time.timeScale <= .001f;
        if (hold != pauza && gra)
            foreach (var z in glosniki) { if (hold) z.Pause(); else z.UnPause(); }
        pauza = hold; if (hold) return;
        var g = BraxChampionsGry.Gracz;
        if (!g || g.Martwy) { if (gra) Stop(); return; }
        Vector3 here = g.transform.position;
        float cel = Strefa(transform.InverseTransformPoint(here));
        if (!gra)
        {
            if (cel <= 0f) return;
            start = AudioSettings.dspTime + .25;
            foreach (var z in glosniki) z.PlayScheduled(start);
            gra = true;
        }
        if (AudioSettings.dspTime > start + 1.0)
            foreach (var z in glosniki) if (!z.isPlaying) { Stop(); return; }
        if (BraxChampionsStanowisko.Aktywne) cel *= .49f;
        obwiednia = Mathf.MoveTowards(obwiednia, cel, Time.unscaledDeltaTime * (cel > obwiednia ? .72f : 1.55f));
        if (obwiednia <= 0f && cel <= 0f) { Stop(); return; }
        float suma = 0f;
        for (int i = 0; i < 4; ++i) {
            wagi[i] = 1f / (100f + (here - kolumny[i].position).sqrMagnitude);
            suma += wagi[i];
        }
        float gain = poziom * obwiednia / suma;
        if (Application.platform == RuntimePlatform.WebGLPlayer) gain *= BraxUstawienia.Muzyka;
        for (int i = 0; i < 4; ++i) glosniki[i].volume = gain * wagi[i];
    }
}
