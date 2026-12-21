using System;
using UnityEngine;

// Jeden szkielet na zwierzę. Metry z animacji są prowadzone po łuku przez
// jeden uchwyt. Skala miasta jest ustawiona wyłącznie na jego rodzicu.
public sealed class BraxFauna : MonoBehaviour
{
    [Serializable] public sealed class Ruch
    {
        public AnimationClip klip;
        public AudioClip dzwiek;
        public float metry;
    }

    public Transform widz, nosnik, kosc;
    public GameObject cel;
    public AudioSource glos;
    public Ruch[] biblioteka;
    public int[] program;
    public float promien, znak, skalaKroku;
    public bool dach, golab, bocian, stalyLot;
    public float faza;
    float cykl;
    const float LotGolebia = 26f / 24f * 4f;

    void Awake()
    {
        foreach (int i in program) cykl += biblioteka[i].klip.length;
        if (golab) cykl = 2f * cykl + LotGolebia;
        czas = Mathf.Repeat(faza, 1f) * cykl;
        if (stalyLot) przebieg = faza * Tau * promien;
    }
    int nr, obieg;
    float czas, przebieg;
    bool blisko;
    const float Tau = 2f * Mathf.PI;

    void OnDisable()
    {
        if (glos) glos.Stop();
        blisko = false;
    }

    void Dzwiek(Ruch r)
    {
        glos.Stop();
        // Ten sam odgłos nie może uruchomić się dwa razy przy nawrocie.
        if (stalyLot || !r.dzwiek || czas >= r.dzwiek.length) return;
        if (nr != 0 && program[nr] == program[nr-1] &&
            (r.klip.name.EndsWith("_Nest") || r.klip.name.EndsWith("_Perch"))) return;
        if (r.klip.name.EndsWith("_Sit_Bark") && obieg % 3 != 0) return;
        glos.clip = r.dzwiek;
        glos.time = czas;
        glos.Play();
    }

    void Update()
    {
        if (!widz || Time.deltaTime <= 0f) return;
        float odleglosc = (widz.position - transform.position).sqrMagnitude;
        // Histereza utrzymuje stan przy granicy strefy. W oddali nie próbkuj kości.
        float zasieg = (dach ? 245f : 165f) + (blisko ? 15f : 0f);
        if (odleglosc > zasieg * zasieg)
        {
            if (blisko) glos.Stop();
            blisko = false;
            if (nosnik.gameObject.activeSelf) nosnik.gameObject.SetActive(false);
            return;
        }
        bool start = !blisko;
        if (start) nosnik.gameObject.SetActive(true);
        blisko = true;
        var ruch = biblioteka[program[nr]];
        czas += Time.deltaTime;
        if (golab) { Golab(ruch, start); return; }
        while (czas >= ruch.klip.length)
        {
            czas -= ruch.klip.length;
            przebieg = dach ? przebieg + ruch.metry : Mathf.Repeat(przebieg + ruch.metry, Tau * promien);
            if (++nr == program.Length) { nr = 0; obieg++; if (dach) przebieg = 0; }
            ruch = biblioteka[program[nr]];
            start = true;
        }
        if (start) Dzwiek(ruch);
        ruch.klip.SampleAnimation(cel, czas);
        Vector3 p = kosc.localPosition;
        float droga = przebieg + znak * p.x * skalaKroku;
        kosc.localPosition = new Vector3(0f, p.y, p.z);
        if (dach)
        {
            int startLotu = bocian ? 4 : 3;
            float yaw;
            float dystans = nr < startLotu ? 0 : droga;
            nosnik.localPosition = PetlaPtaka(dystans, Tau * promien, biblioteka[program[startLotu]].metry,
                biblioteka[program[program.Length - 1]].metry, nr - startLotu, program.Length - startLotu - 1,
                bocian ? 10.5f : 16.5f, out yaw);
            Obroc(yaw);
            return;
        }
        float y = ruch.klip.name == "Mewa_Land_Sea" ? 3.033f : 0f;
        if (stalyLot) y += .65f * Mathf.Sin(2f * droga / promien);
        float kat = droga / promien;
        nosnik.localPosition = new Vector3(promien * Mathf.Sin(kat), y,
            promien * Mathf.Cos(kat));
        Obroc(kat);
    }

    void Obroc(float kat)
    {
        nosnik.localRotation = Quaternion.Euler(0f, kat * Mathf.Rad2Deg + (znak < 0f ? 180f : 0f), 0f);
    }

    // Dwa odcinki proste i dwa nawroty. Parametr d jest drogą z klipów w metrach.
    // Start i lądowanie mają własną składową Y. Wysokość dodajemy dopiero na przelocie.
    public static Vector3 PetlaPtaka(float d, float obwod, float start, float koniec, int etap, int ostatni, float pulap, out float kat)
    {
        const float r = 14f;
        float prosta = .5f * obwod - Mathf.PI * r;
        float luk = Mathf.PI * .5f * r;
        d = Mathf.Clamp(d, 0, obwod);
        float y = 0;
        if (etap == ostatni) y = 1.964f;
        else if (etap > 0)
        {
            float lot = obwod - koniec - start;
            float s = d - start;
            y = Mathf.SmoothStep(2.41f, 1.964f, s / lot) + pulap * Mathf.SmoothStep(0, 1, Mathf.Min(s, lot - s) / 21f);
        }
        if (d < luk) kat = d / r;
        else if (d < luk + prosta) { kat = .5f*Mathf.PI; return new Vector3(r,y,-r-(d-luk)); }
        else if (d < 3f*luk + prosta) kat = (d - prosta) / r;
        else if (d < obwod - luk) { kat = 1.5f*Mathf.PI; return new Vector3(-r,y,-r-(obwod-luk-d)); }
        else kat = Tau - (obwod - d) / r;
        return new Vector3(r * Mathf.Sin(kat), y, r * (Mathf.Cos(kat) - 1f) -
            (d >= luk && d < obwod - luk ? prosta : 0f));
    }

    // Końcowe 26 klatek to trzy uderzenia skrzydeł. W locie nie odtwarzaj odgłosów dziobania.
    void Golab(Ruch r, bool wejscie)
    {
        if (czas >= cykl) { czas = Mathf.Repeat(czas, cykl); wejscie = true; }
        if (wejscie) Dzwiek(r);
        float t = r.klip.length;
        float postep = (czas - t) / LotGolebia;
        bool leci = postep >= 0 && postep < 1;
        bool wraca = postep >= 1;
        float probka = leci ? t - 26f/24f + Mathf.Repeat(czas - t, 26f/24f) : wraca ? cykl - czas : czas;
        r.klip.SampleAnimation(cel, probka);
        var p = kosc.localPosition;
        float obwod = 2f*r.metry + 3.6f*LotGolebia;
        float kat = Tau * (leci ? r.metry + (czas-t)*3.6f :
            (wraca ? obwod - znak*p.x*skalaKroku : znak*p.x*skalaKroku)) / obwod;
        float wysokosc = leci ? 1.029f + 2.4f*Mathf.Sin(Mathf.PI*postep) : p.y;
        kosc.localPosition = new Vector3(0f, wysokosc, p.z);
        float radius = obwod / Tau;
        nosnik.localPosition = new Vector3(radius*Mathf.Sin(kat), 0f, radius*(Mathf.Cos(kat)-1f));
        Obroc(kat);
    }
}
