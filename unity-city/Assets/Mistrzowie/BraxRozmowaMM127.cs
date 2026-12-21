using UnityEngine;

// Ten sam czas prowadzi kości, krzywe twarzy i rekwizyty, również po spadku FPS.
public sealed class BraxRozmowaMM127 : MonoBehaviour, IBraxInterakcja
{
    public string imie;
    public GameObject model;
    public AnimationClip ruch;
    public AudioSource glos;
    public AudioClip powitanie;
    public bool biuro, plaza;
    static readonly System.Collections.Generic.List<BraxRozmowaMM127> ekipa=new System.Collections.Generic.List<BraxRozmowaMM127>();
    public float zasieg=3.6f;
    public bool Trwa { get; private set; }
    public float Sekundy { get; private set; }
    double start;
    float od, dlugosc, audioOd;
    bool zDzwiekiem;

    void OnEnable()
    {
        if (biuro || plaza) BraxInterakcje.Dodaj(this);
        if (plaza && !ekipa.Contains(this)) ekipa.Add(this);
        if (model && ruch) ruch.SampleAnimation(model,0);
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        ekipa.Remove(this);
        Trwa=false;
        if (glos) glos.Stop();
    }
    public string Kontekst(Vector3 p)
    {
        if ((!biuro && !plaza) || Trwa) return "";
        float d=(p-transform.position).sqrMagnitude;
        if (d>=zasieg*zasieg) return "";
        if (plaza)
            foreach (var a in ekipa)
            {
                if (!a || a==this) continue;
                float other=(p-a.transform.position).sqrMagnitude;
                if (other<d || (a.Trwa && other<a.zasieg*a.zasieg)) return "";
            }
        return "ROZMOWA · "+imie.ToUpperInvariant();
    }
    void Dystans()
    {
        var gracz=BraxChampionsGry.Gracz;
        glos.spatialBlend=gracz ? 0f : 1f;
        glos.volume=gracz ? 1f-Mathf.InverseLerp(zasieg,10f,Vector3.Distance(gracz.transform.position,transform.position)) : 1f;
    }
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
        Dystans();
        glos.Play();
    }
    void LateUpdate()
    {
        if (!Trwa)
        {
            // Po kwestii nagrano dalszą pracę przy konsolecie, barze i ladzie.
            if (!plaza || !powitanie || !model || !ruch) return;
            var gracz=BraxChampionsGry.Gracz;
            if (!gracz || (gracz.transform.position-transform.position).sqrMagnitude>40f*40f) return;
            float poGlosie=powitanie.length+.2f;
            float petla=ruch.length-poGlosie;
            if (petla>.1f) ruch.SampleAnimation(model,poGlosie+Mathf.Repeat(Time.time,petla));
            return;
        }
        if (zDzwiekiem) Dystans();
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
