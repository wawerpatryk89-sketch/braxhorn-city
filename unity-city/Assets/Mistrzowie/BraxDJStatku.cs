using UnityEngine;

// Each ship has its own player, speaker positions, music and beat map. Never change
// the current track in PULS on shore or in the club on the other cruise ship.
[DefaultExecutionOrder(-50)]
public sealed class BraxDJStatku : MonoBehaviour, IBraxInterakcja
{
    [System.Serializable]
    public struct Utwor
    {
        public AudioClip klip;
        public string tytul;
        public float[] mapa;
        public float bpm;
    }

    public BraxDyskotekaStatku klub;
    public BraxClaudeMuzyka muzyka;
    public Vector3[] glosniki;
    public Vector3 sala;
    public Bounds pulpit;
    public Utwor[] utwory;
    public int numer;

    AudioSource zrodlo;
    float czas;
    Vector3 pozycja;
    Quaternion obrot;

    void OnEnable() { BraxInterakcje.Dodaj(this); UstawSale(); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    void UstawSale()
    {
        if (!muzyka || !klub) return;
        pozycja = transform.position;
        obrot = transform.rotation;
        klub.srodek = transform.TransformPoint(new Vector3(0f, 0f, sala.z));
        muzyka.wnetrze.center = transform.TransformPoint(sala);
        for (int i = 0; i < glosniki.Length; i++) muzyka.glosniki[i] = transform.TransformPoint(glosniki[i]);
    }

    public bool PrzyPulpicie(Vector3 p) => utwory != null && utwory.Length > 1 &&
        pulpit.Contains(transform.InverseTransformPoint(p));

    public string Kontekst(Vector3 p)
    {
        if (!PrzyPulpicie(p)) return "";
        var g = BraxChampionsGry.Gracz;
        return g && !g.Martwy && !g.Wstrzymany && !g.seat && !g.vessel && !g.championsCar && !g.Swimming
            ? "DJ · ZMIEŃ UTWÓR" : "";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        Dalej();
        BraxChampionsGry.Pokaz(utwory[numer].tytul, 3f);
        return true;
    }

    void Dalej()
    {
        numer = (numer + 1) % utwory.Length;
        var u = utwory[numer];
        muzyka.utwor = u.klip;
        klub.mapa = u.mapa;
        klub.bpm = klub.bpmMapy = u.bpm > 0f ? u.bpm : 126f;
        if (!zrodlo) zrodlo = muzyka.GetComponent<AudioSource>();
        if (zrodlo)
        {
            zrodlo.Stop();
            zrodlo.clip = u.klip;
            if (zrodlo.volume > .001f) zrodlo.Play();
        }
        czas = 0f;
    }

    void Update()
    {
        if (!muzyka || !klub) return;
        if (pozycja != transform.position || obrot != transform.rotation) UstawSale();
        if (utwory == null || utwory.Length < 2) return;
        if (!zrodlo) zrodlo = muzyka.GetComponent<AudioSource>();
        if (!zrodlo || !zrodlo.clip || !zrodlo.isPlaying) return;
        float teraz = zrodlo.time;
        if (teraz >= zrodlo.clip.length - .1f || teraz + 5f < czas) Dalej();
        else czas = teraz;
    }
}
