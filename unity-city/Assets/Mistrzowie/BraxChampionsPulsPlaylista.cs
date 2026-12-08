using UnityEngine;

// MIASTO MISTRZÓW — PULS: JEGO MUZYKA NA ZMIANĘ (właściciel 8.12.2026 21:12: "Tu masz muzykę, którą musimy dać do pulsa.
// Wszystko ma być zapętlone, ale żeby nie leciała tylko jedna muzyka zawsze, nie wiem, za każdym razem jak się wejdzie, to
// leci inna"; "Jak powiedzmy wejście i wyjście, przełącza muzykę. Ale jest wszystko razem zapętlone"; 21:28 "Ten jeden set, co
// mieliśmy i tamte muzyczki krótsze" - his four short tracks and the set from R1's balcony, the hour-long HYSTERIA set left out).
//
// The hall's one music source (BraxClaudeMuzyka: full inside, muffled through the walls) plays a LIST, the balcony's set
// first (owner 21:33: "Nie, set ma być pierwszy, tak jak był"), then his tracks:
//  - a game starts with the set, and the first entry into the hall hears it (as the hall always had it);
//  - every later time Brax ENTERS the hall (from outside its box) the next track starts from its beginning - a track
//    already heard inside is never the one he walks back into;
//  - when a track ends, the next one starts; after the last the first - the whole list round and round;
//  - the light show (BraxChampionsPulsSwiatla) gets each track's kick drum map and tempo, the lights hit with it.
// The source pauses far away (BraxClaudeMuzyka, as before) and goes on where it was when Brax comes back near - without
// entering, the track does not change.
public sealed class BraxChampionsPulsPlaylista : MonoBehaviour
{
    public BraxClaudeMuzyka muzyka;
    public AudioClip[] utwory = new AudioClip[0];
    public string[] tytuly = new string[0];
    public float[] bpm = new float[0];
    public float[] mapy = new float[0];                     // every track's map, one after another
    public int[] mapaOd = new int[0], mapaIle = new int[0];
    static int biezacy = -1;                                // this game's track (outlives the hall's area being unloaded)
    static bool slyszany;                                   // the current track was heard inside the hall
    AudioSource src; BraxChampionsPulsSwiatla swiatla; BraxGymPlayer gracz; float szukaj, ostatniCzas;
    bool wSrodku, pierwszy = true; float[][] mapyUtworow;

    public static int Biezacy => biezacy;

    void Start()
    {
        int n = utwory != null ? utwory.Length : 0;
        if (n == 0 || !muzyka) { enabled = false; return; }
        mapyUtworow = new float[n][];
        for (int i = 0; i < n; i++)
        {
            int od = i < mapaOd.Length ? mapaOd[i] : 0, ile = i < mapaIle.Length ? mapaIle[i] : 0;
            if (ile > 1 && od + ile <= mapy.Length) { mapyUtworow[i] = new float[ile]; System.Array.Copy(mapy, od, mapyUtworow[i], 0, ile); }
        }
        foreach (var s in FindObjectsByType<BraxChampionsPulsSwiatla>(FindObjectsSortMode.None)) if (s && s.muzyka == gameObject) swiatla = s;
        if (biezacy < 0) { biezacy = 0; slyszany = false; }  // a new game: the set, first, as it always was
        bool juz = slyszany; Ustaw(biezacy, false); slyszany = juz;   // the hall's area loaded again: what was heard stays heard
    }

    int Nastepny() => (biezacy + 1) % utwory.Length;

    void Ustaw(int i, bool graj)
    {
        int n = utwory.Length; biezacy = ((i % n) + n) % n;
        var klip = utwory[biezacy];
        muzyka.utwor = klip;                                // BraxClaudeMuzyka's source takes it when it is made
        if (!src) src = muzyka.GetComponent<AudioSource>();
        if (src && src.clip != klip)
        {
            bool gralo = src.isPlaying;
            src.Stop(); src.clip = klip; src.time = 0f;
            if (gralo || graj && src.volume > .001f) src.Play();
        }
        ostatniCzas = 0f;
        slyszany = wSrodku;                                 // a track that changed while Brax was outside is still to hear
        if (swiatla) { swiatla.mapa = mapyUtworow[biezacy]; swiatla.bpmMapy = biezacy < bpm.Length && bpm[biezacy] > 0f ? bpm[biezacy] : swiatla.bpmMapy; }
        Debug.Log("MISTRZOWIE_PULS_UTWOR " + (biezacy + 1) + "/" + n + " " + (biezacy < tytuly.Length ? tytuly[biezacy] : klip ? klip.name : "?"));
    }

    void Update()
    {
        if (!src) { src = muzyka.GetComponent<AudioSource>(); if (src && src.clip != utwory[biezacy]) { src.clip = utwory[biezacy]; src.time = 0f; } }
        // ENTERING the hall: the next track
        if (!gracz && Time.unscaledTime >= szukaj) { szukaj = Time.unscaledTime + .5f; gracz = FindAnyObjectByType<BraxGymPlayer>(); }
        if (gracz)
        {
            bool teraz = muzyka.wnetrze.Contains(gracz.transform.position);
            if (teraz && !wSrodku && !pierwszy && slyszany) Ustaw(Nastepny(), true);
            wSrodku = teraz; pierwszy = false;
            if (teraz) slyszany = true;
        }
        // a track's END: the next one (the source loops a clip by itself - its last moment, or its time running back, is caught)
        if (src && src.clip && src.isPlaying)
        {
            float t = src.time, L = src.clip.length;
            if (t >= L - .15f || t + 5f < ostatniCzas) { Ustaw(Nastepny(), true); return; }
            ostatniCzas = t;
        }
    }
}
