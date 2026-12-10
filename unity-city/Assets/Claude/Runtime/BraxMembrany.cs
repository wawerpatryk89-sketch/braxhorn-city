using System.Collections.Generic;
using UnityEngine;

// MIASTO R1 — membrany kolumn BRAXHORN AUDIO (modele właściciela z 10.12: PULSE 1200, THUNDER XL, STAGE 1800; węzły MEMBRANE_*)
// pracują w rytm muzyki. Właściciel 10.12, 04:52: „mają membrany funkcjonować w rytm muzyki”.
// Poziom: widmo dołu pasma (bas, do ok. 350 Hz) ze źródła muzyki BraxClaudeMuzyka obok (balkon z DJ-em) — jedno liczenie na klatkę
// na źródło, wspólne dla wszystkich kolumn. Ruch: membrana wysuwa się wzdłuż osi +Z modelu (przód kolumny), szybki atak, wolniejsze
// opadanie. Bez źródła albo gdy muzyka nie gra (gracz daleko) — membrany stoją. Liczone tylko do `zasieg` m od kamery.
public class BraxMembrany : MonoBehaviour
{
    public Transform[] membrany = new Transform[0];
    public BraxClaudeMuzyka muzyka;
    public AudioSource zrodlo;           // 10.12: źródło podane wprost (NOVA — BraxNovaMusic.venueSource, podpina BraxNovaMusicBuild)
    public string grupa = "";            // „balkon”, „tor”, „nova”
    public float skok = .012f;           // m w układzie modelu (obiekt ma skalę × K) — wychylenie przy pełnym basie
    public float zasieg = 70f;           // m: dalej nie liczymy (i tak nie widać)

    Vector3[] baza; AudioSource src; float poziom; float szukaj;
    static readonly float[] widmo = new float[256];
    static readonly Dictionary<int, (int klatka, float bas)> pamiec = new Dictionary<int, (int, float)>();

    void Start()
    {
        baza = new Vector3[membrany.Length];
        for (int i = 0; i < membrany.Length; i++) if (membrany[i]) baza[i] = membrany[i].localPosition;
    }

    static float Bas(AudioSource s)
    {
        int id = s.GetInstanceID(), f = Time.frameCount;
        if (pamiec.TryGetValue(id, out var w) && w.klatka == f) return w.bas;
        s.GetSpectrumData(widmo, 0, FFTWindow.BlackmanHarris);
        float suma = 0f;
        for (int k = 1; k < 8; k++) suma += widmo[k];          // przy 48 kHz: pasma po ok. 94 Hz → 94–750 Hz, głównie stopa i bas
        float bas = Mathf.Clamp01(Mathf.Sqrt(suma) * 2.2f / Mathf.Max(.15f, s.volume));
        pamiec[id] = (f, bas);
        return bas;
    }

    void Update()
    {
        if (baza == null || membrany.Length == 0) return;
        var kam = Camera.main;
        if (kam && (kam.transform.position - transform.position).sqrMagnitude > zasieg * zasieg) return;
        if (!src && zrodlo) src = zrodlo;
        if (!src && muzyka && Time.unscaledTime > szukaj) { src = muzyka.GetComponent<AudioSource>(); szukaj = Time.unscaledTime + 1f; }
        float cel = src && src.isPlaying && src.volume > .002f ? Bas(src) : 0f;
        float dt = Time.deltaTime;
        poziom = cel > poziom ? Mathf.Lerp(poziom, cel, 1f - Mathf.Exp(-dt * 40f)) : Mathf.Lerp(poziom, cel, 1f - Mathf.Exp(-dt * 9f));
        for (int i = 0; i < membrany.Length; i++)
            if (membrany[i]) membrany[i].localPosition = baza[i] + Vector3.forward * (skok * poziom);
    }
}
