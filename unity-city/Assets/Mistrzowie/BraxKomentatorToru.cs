using System.Collections.Generic;
using UnityEngine;

// MIASTO MISTRZÓW - the quad track's commentator over its speakers (10.12.2026 owner 04:53: "możesz jakieś głośniki dać też na
// kładach, żeby jakiś komentator był"). His lines (Assets/Source/Mistrzowie/Audio/Komentator: a speech synthesiser's Polish
// voice made to sound like a track's PA - unity-tools/mistrzowie/komentator/komentator_01.py) come out of the track's
// speakers (3D sources at each, heard round them) and, while the player rides the track or races, from the PA's "air" in his
// ears too (2D, quieter), so he hears the commentator anywhere on the loop. What he says follows the game:
//   - the lap timer (BraxChampionsTorCzas): a rider on the track (powitanie), the clock started (start), a lap (okrazenie),
//     a new record (rekord), the TOP 10 (top10), riding against the way (podprad), put back on the track (powrot), and while
//     riding free every 14-24 s something to cheer him (doping);
//   - the race (BraxChampionsWyscig): the countdown (three, two, one, start - fitted to its 3.6 s), the bars down, every
//     16-24 s who leads (prowadzi / goni), a new lap and the last lap, the result (wygrana, podium, przegrana; a record after
//     it), stopped (przerwany);
//   - nobody riding and the player by the track: every 50-80 s an invitation (zapowiedz).
// An important line cuts a cheer short; the same line never twice running. Nothing when the player is far from the track.
// Class = file, public fields without #if. No allocation in Update.
public sealed class BraxKomentatorToru : MonoBehaviour
{
    public BraxChampionsTorCzas czas;
    public BraxChampionsWyscig wyscig;
    public AudioSource[] glosniki = new AudioSource[0];   // 3D, one at each of the track's speakers
    public Vector3 srodek;                                 // world: the start / finish area
    public float zasieg = 450f;                            // world units: beyond it nothing is said
    public float glosnoscPowietrza = .55f;                 // the 2D share while he rides or races
    public string[] zdarzenia = new string[0];             // the events' names
    public int[] od = new int[0], ile = new int[0];        // each event's clips in `klipy`
    public AudioClip[] klipy = new AudioClip[0];

    AudioSource powietrze; Transform gracz; float szukaj, nastepny, mowiDo; int priorytet;
    string ostatniKomunikat = ""; float ostatniKomunikatDo; bool bylPodPrad; int bylaFaza, byloOkrazenie;
    readonly Dictionary<string, int> indeks = new Dictionary<string, int>(); readonly Dictionary<string, int> ostatni = new Dictionary<string, int>();

    void Start()
    {
        for (int i = 0; i < zdarzenia.Length; i++) indeks[zdarzenia[i]] = i;
        powietrze = gameObject.AddComponent<AudioSource>();
        powietrze.playOnAwake = false; powietrze.spatialBlend = 0f; powietrze.volume = glosnoscPowietrza; powietrze.priority = 40;
        foreach (var s in glosniki) if (s) { s.playOnAwake = false; s.loop = false; }
        if (!wyscig) wyscig = FindAnyObjectByType<BraxChampionsWyscig>();
        if (!czas) czas = FindAnyObjectByType<BraxChampionsTorCzas>();
        nastepny = Time.time + 8f;
        Debug.Log("BRAXHORN_KOMENTATOR zdarzen=" + zdarzenia.Length + " klipow=" + klipy.Length + " glosnikow=" + glosniki.Length + " wyscig=" + (bool)wyscig);
    }

    bool Blisko()
    {
        if (!gracz && Time.unscaledTime >= szukaj)
        {
            szukaj = Time.unscaledTime + 1f;
            var p = FindAnyObjectByType<BraxGymPlayer>(); if (p) gracz = p.transform;
        }
        return gracz && (gracz.position - srodek).sqrMagnitude < zasieg * zasieg;
    }

    void Update()
    {
        if (!Blisko()) return;
        bool jedzie = czas && czas.Jedzie, wyscigTrwa = wyscig && (wyscig.FazaNr == 1 || wyscig.FazaNr == 2);
        if (powietrze) powietrze.volume = (jedzie || wyscigTrwa) ? glosnoscPowietrza : 0f;
        // ---- the race
        int faza = wyscig ? wyscig.FazaNr : 0;
        if (faza != bylaFaza)
        {
            if (faza == 1) Powiedz("wyscig_odliczanie", 3);
            else if (faza == 2) { Powiedz("wyscig_start", 2); nastepny = Time.time + 9f; byloOkrazenie = 1; }
            else if (faza == 3)
            {
                int m = wyscig.WynikMiejsce;
                Powiedz(m == 1 ? "wyscig_wygrana" : m <= 3 ? "wyscig_podium" : "wyscig_przegrana", 3);
                if (wyscig.WynikRekord) nastepny = Time.time + 4.6f;           // the record after the result (below)
            }
            else if (faza == 0) { if (bylaFaza == 1 || bylaFaza == 2) Powiedz("wyscig_przerwany", 3); nastepny = Time.time + 20f; }
            bylaFaza = faza;
        }
        if (faza == 2)
        {
            int okr = wyscig.OkrazenieGracza;
            if (okr > byloOkrazenie) { Powiedz(okr >= wyscig.okrazen ? "wyscig_ostatnie" : "wyscig_okrazenie", 2); byloOkrazenie = okr; nastepny = Time.time + 10f; }
            else if (Time.time >= nastepny) { Powiedz(wyscig.MiejsceGracza == 1 ? "wyscig_prowadzi" : "wyscig_goni", 1); nastepny = Time.time + Random.Range(16f, 24f); }
            return;
        }
        if (faza == 3)
        {
            if (wyscig.WynikRekord && nastepny > 0f && Time.time >= nastepny) { Powiedz("rekord", 2); nastepny = float.MaxValue; }
            return;
        }
        // ---- the lap timer (free riding)
        if (czas)
        {
            if (czas.KomunikatDo != ostatniKomunikatDo || czas.Komunikat != ostatniKomunikat)
            {
                string k = czas.Komunikat ?? "";
                ostatniKomunikat = k; ostatniKomunikatDo = czas.KomunikatDo;
                if (k.StartsWith("NOWY REKORD")) { Powiedz("rekord", 3); if (k.Contains("TOP 10")) nastepny = Time.time + 4f; }
                else if (k.StartsWith("OKRĄŻENIE")) { Powiedz(k.Contains("TOP 10") ? "top10" : "okrazenie", 2); nastepny = Time.time + 12f; }
                else if (k.StartsWith("START")) { Powiedz("start", 2); nastepny = Time.time + 12f; }
                else if (k.StartsWith("TOR BRAXHORN")) { Powiedz("powitanie", 2); nastepny = Time.time + 14f; }
                else if (k.StartsWith("Z POWROTEM")) Powiedz("powrot", 2);
            }
            bool pp = czas.PodPrad;
            if (pp && !bylPodPrad) Powiedz("podprad", 3);
            bylPodPrad = pp;
        }
        if (Time.time < nastepny) return;
        if (jedzie) { Powiedz("doping", 0); nastepny = Time.time + Random.Range(14f, 24f); }
        else { Powiedz("zapowiedz", 0); nastepny = Time.time + Random.Range(50f, 80f); }
    }

    // one of the event's lines (never the last one again), on every speaker and in the air; a more important line cuts a
    // less important one short, never the other way
    void Powiedz(string zd, int prio)
    {
        if (!indeks.TryGetValue(zd, out int e) || e >= ile.Length || ile[e] <= 0) return;
        bool mowi = Time.time < mowiDo;
        if (mowi && prio <= priorytet) return;
        int n = ile[e], wyb = Random.Range(0, n);
        if (n > 1 && ostatni.TryGetValue(zd, out int byl) && wyb == byl) wyb = (wyb + 1) % n;
        ostatni[zd] = wyb;
        var klip = klipy[od[e] + wyb]; if (!klip) return;
        foreach (var s in glosniki) if (s) { s.clip = klip; s.Play(); }
        if (powietrze) { powietrze.clip = klip; powietrze.Play(); }
        mowiDo = Time.time + klip.length + .4f; priorytet = prio;
        Debug.Log("BRAXHORN_KOMENTATOR " + zd + " " + klip.name);
    }
}
