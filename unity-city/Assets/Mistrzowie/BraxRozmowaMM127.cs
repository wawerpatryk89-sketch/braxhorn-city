using UnityEngine;

// Ten sam czas prowadzi kości, krzywe twarzy i rekwizyty, również po spadku FPS.
public sealed class BraxRozmowaMM127 : MonoBehaviour, IBraxInterakcja
{
    public string imie;
    public GameObject model;
    public AnimationClip ruch;
    public AudioSource glos;
    public AudioClip powitanie;
    public bool biuro;
    public float zasieg=3.6f;
    public bool Trwa { get; private set; }
    public float Sekundy { get; private set; }
    double start;
    float od, dlugosc, audioOd;
    bool zDzwiekiem;

    void OnEnable()
    {
        if (biuro) BraxInterakcje.Dodaj(this);
        if (model && ruch) ruch.SampleAnimation(model,0);
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        Trwa=false;
        if (glos) glos.Stop();
    }
    public string Kontekst(Vector3 p) =>
        biuro && !Trwa && Vector3.Distance(p,transform.position)<zasieg ? "ROZMOWA · "+imie.ToUpperInvariant() : "";
    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        Odtworz(0,ruch.length,powitanie);
        return true;
    }
    public void Odtworz(float odSekundy,float czas,AudioClip nagranie,float dzwiekOd=0)
    {
        od=odSekundy; dlugosc=czas; audioOd=dzwiekOd;
        Sekundy=0; Trwa=true; zDzwiekiem=nagranie;
        glos.Stop();
        ruch.SampleAnimation(model,od);
        start=AudioSettings.dspTime;
        if (!zDzwiekiem) return;
        glos.clip=nagranie;
        glos.timeSamples=Mathf.Clamp(Mathf.RoundToInt(audioOd*nagranie.frequency),0,nagranie.samples-1);
        glos.Play();
    }
    void LateUpdate()
    {
        if (!Trwa) return;
        float t=(float)(AudioSettings.dspTime-start);
        if (zDzwiekiem && glos.isPlaying && glos.clip)
        {
            float sample=(float)glos.timeSamples/glos.clip.frequency-audioOd;
            if (sample>=0 && sample<glos.clip.length) t=sample;
        }
        Sekundy=Mathf.Clamp(t,0,dlugosc);
        ruch.SampleAnimation(model,Mathf.Min(od+Sekundy,ruch.length));
        if (t<dlugosc) return;
        glos.Stop();
        Trwa=false;
    }
}
