using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Samodzielny prezenter. Stan walki i dostęp do sterowania należą do gry.
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(AudioSource))]
public sealed class BraxSedzia : MonoBehaviour
{
    [Serializable]
    public sealed class Ruch
    {
        public string nazwa;
        public AnimationClip klip;
        public AudioClip glos;
        public float opoznienie;
        public string sygnal;
        public float czasSygnalu;
    }

    [SerializeField] Ruch[] ruchy = Array.Empty<Ruch>();
    public event Action<string> Sygnal;
    public event Action<string> Koniec;
    public string Aktualny => aktualny?.nazwa;
    Animator animator;
    AudioSource zrodlo;
    PlayableGraph graf;
    AnimationClipPlayable poza;
    Ruch aktualny;
    double poczatek;
    bool przekazano;
    bool zakonczono;

#if UNITY_EDITOR
    public void Ustaw(Ruch[] dane) { ruchy = dane; }
#endif

    void OnEnable()
    {
        if (ruchy != null && ruchy.Length > 0) Odtworz("Watch");
    }

    public bool Odtworz(string nazwa) => Odtworz(nazwa, 0);

    // Wejście na halę w trakcie gali nie cofa kwestii i nie powtarza minionych sygnałów.
    public bool Odtworz(string nazwa, double uplynelo)
    {
        if (!isActiveAndEnabled || ruchy == null || string.IsNullOrEmpty(nazwa)) return false;
        Ruch nowy = null;
        foreach (var r in ruchy)
            if (r != null && r.nazwa == nazwa) { nowy = r; break; }
        if (nowy == null || !nowy.klip || nowy.klip.length <= 0f) return false;
        if (nazwa == "Watch") uplynelo %= nowy.klip.length;
        else if (uplynelo >= nowy.klip.length) return Odtworz("Watch");
        if (!animator) animator = GetComponent<Animator>();
        if (!zrodlo) zrodlo = GetComponent<AudioSource>();
        if (!animator || !zrodlo) return false;
        Zatrzymaj();
        aktualny = nowy;
        przekazano = uplynelo > nowy.czasSygnalu;
        zakonczono = false;
        graf = PlayableGraph.Create("BRAXHORN.Sedzia");
        graf.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var wyjscie = AnimationPlayableOutput.Create(graf, "Gest", animator);
        poza = AnimationClipPlayable.Create(graf, nowy.klip);
        wyjscie.SetSourcePlayable(poza);
        graf.Play();
        poza.SetTime(uplynelo);
        graf.Evaluate(0f);
        poczatek = AudioSettings.dspTime - uplynelo;
        double odGlosu = uplynelo - nowy.opoznienie;
        if (nowy.glos && odGlosu < nowy.glos.length)
        {
            zrodlo.clip = nowy.glos;
            if (odGlosu <= 0) zrodlo.PlayScheduled(poczatek + nowy.opoznienie);
            else
            {
                zrodlo.timeSamples = Math.Min(nowy.glos.samples - 1, (int)(odGlosu * nowy.glos.frequency));
                zrodlo.Play();
            }
        }
        return true;
    }

    void Update()
    {
        if (aktualny == null || zakonczono || !graf.IsValid()) return;
        double t = Math.Max(0.0, AudioSettings.dspTime - poczatek);
        double dlugosc = aktualny.klip.length;
        bool petla = aktualny.nazwa == "Watch";
        poza.SetTime(petla ? t % dlugosc : Math.Min(t, dlugosc));
        graf.Evaluate(0f);
        if (!przekazano && !string.IsNullOrEmpty(aktualny.sygnal) && t >= aktualny.czasSygnalu)
        {
            przekazano = true;
            Sygnal?.Invoke(aktualny.sygnal);
            return;
        }
        if (!petla && t >= dlugosc)
        {
            zakonczono = true;
            Koniec?.Invoke(aktualny.nazwa);
        }
    }

    public void Zatrzymaj()
    {
        if (zrodlo) { zrodlo.Stop(); zrodlo.clip = null; }
        if (graf.IsValid()) graf.Destroy();
        aktualny = null;
    }

    void OnDisable() { Zatrzymaj(); }
    void OnDestroy() { Zatrzymaj(); }
}
