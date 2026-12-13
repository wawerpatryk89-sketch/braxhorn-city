using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// OBÓZ — GŁOSY trenera, Braxa i Nyxy (właściciel 2.12.2026, 04:56: „musisz im od razu głosy dać … nie chcę byle jakich
/// głosów”). Nagrania kwestii z BraxObozKwestie (unity-tools/oboz/glosy: synteza wybranym przez właściciela głosem, offline,
/// bez płatnych usług) leżą w Assets/Oboz/Glosy/&lt;KTO&gt;/ ze spisem tekst → plik; build podpina je tutaj.
/// Kwestia bez nagrania = sam napis i ruch ust (BraxObozTwarzRuch), bez błędu. Usta z nagraniem idą za głośnością.
/// </summary>
public sealed class BraxObozGlosy : MonoBehaviour
{
    [System.Serializable]
    public sealed class Postac
    {
        public string kto;
        public string[] teksty = new string[0];
        public AudioClip[] klipy = new AudioClip[0];
    }

    public Postac[] postacie = new Postac[0];
    static BraxObozGlosy ten;
    static AudioSource ostatnieZrodlo;
    readonly Dictionary<string, AudioClip> spis = new Dictionary<string, AudioClip>();

    void Awake()
    {
        ten = this;
        ostatnieZrodlo = null;
        spis.Clear();
        foreach (var p in postacie ?? new Postac[0])
        {
            if (p == null || p.teksty == null || p.klipy == null) continue;
            for (int i = 0; i < p.teksty.Length && i < p.klipy.Length; i++)
                if (p.klipy[i] && p.klipy[i].length > .05f) spis[Klucz(p.kto, p.teksty[i])] = p.klipy[i];
        }
        Debug.Log("BRAXHORN_OBOZ_GLOSY nagrań: " + spis.Count);
    }

    void OnDestroy()
    {
        if (ten != this) return;
        ten = null; ostatnieZrodlo = null;
    }

    static string Klucz(string kto, string tekst) => kto + "|" + (tekst ?? "").Trim();

    public static bool MowiKtos => ostatnieZrodlo && ostatnieZrodlo.isPlaying;
    public static bool MaNagranie(string kto, string tekst) => ten &&
        ten.spis.TryGetValue(Klucz(kto, tekst), out var klip) && klip;

    /// Używane przez kolejkę rozmowy: odpowiedź zaczyna się po faktycznym końcu głosu.
    public static float Dlugosc(string kto, string tekst) => ten &&
        ten.spis.TryGetValue(Klucz(kto, tekst), out var klip) && klip ? klip.length : 0f;

    /// <summary>Puszcza nagranie kwestii (jeśli jest) ze źródła postaci; zwraca długość w sekundach albo 0.</summary>
    public static float Mow(string kto, string tekst, AudioSource zrodlo)
    {
        if (!ten || !zrodlo || string.IsNullOrEmpty(tekst)) return 0f;
        if (!ten.spis.TryGetValue(Klucz(kto, tekst), out var klip) || !klip) return 0f;
        zrodlo.Stop(); zrodlo.clip = klip; zrodlo.Play();
        ostatnieZrodlo = zrodlo;
        return klip.length;
    }

    /// <summary>Źródło dźwięku głosu na postaci (tworzone raz): słychać z bliska, ciszej z daleka.</summary>
    public static AudioSource Zrodlo(GameObject postac, float zasieg)
    {
        if (!postac) return null;
        var t = postac.transform.Find("Głos");
        AudioSource a = t ? t.GetComponent<AudioSource>() : null;
        if (a) return a;
        var go = new GameObject("Głos"); go.transform.SetParent(postac.transform, false); go.transform.localPosition = Vector3.up * 1.6f;
        a = go.AddComponent<AudioSource>();
        a.playOnAwake = false; a.spatialBlend = .75f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 3f; a.maxDistance = zasieg; a.volume = 1f;
        return a;
    }
}
