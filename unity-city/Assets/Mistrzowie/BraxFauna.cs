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
    public bool dach, golab;
    int nr, obieg;
    float czas, przebieg;
    bool powrot, blisko;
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
        if (powrot || !r.dzwiek || czas >= r.dzwiek.length) return;
        if (nr != 0 && program[nr] == program[nr-1] &&
            (r.klip.name.EndsWith("_Nest") || r.klip.name.EndsWith("_Perch"))) return;
        if (r.klip.name.EndsWith("_Sit_Bark") && obieg % 3 != 0) return;
        glos.clip = r.dzwiek;
        glos.time = czas;
        glos.Play();
    }

    void Update()
    {
        if (!widz) return;
        float odleglosc = (widz.position - transform.position).sqrMagnitude;
        // Histereza utrzymuje stan przy granicy strefy. W oddali nie próbkuj kości.
        if (odleglosc > (blisko ? 180f*180f : 165f*165f))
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
        while (czas >= ruch.klip.length)
        {
            czas -= ruch.klip.length;
            przebieg = Mathf.Repeat(przebieg + ruch.metry, Tau * promien);
            if (golab) powrot = !powrot;
            if (++nr == program.Length) { nr = 0; obieg++; }
            ruch = biblioteka[program[nr]];
            start = true;
        }
        if (start) Dzwiek(ruch);
        // Gołąb ma tylko start. Wraca drugą połową okręgu, składając skrzydła
        // w odwróconej sekwencji. Nie resetujemy pozycji w powietrzu.
        ruch.klip.SampleAnimation(cel, powrot ? ruch.klip.length - czas : czas);
        Vector3 p = kosc.localPosition;
        float krok = znak * p.x * skalaKroku;
        float droga = powrot ? ruch.metry - krok : krok;
        float kat = (przebieg + droga) / promien;
        float y = 0f;
        if (dach)
        {
            if (ruch.klip.name.EndsWith("_Land")) y = 1.964f;
            else if (ruch.klip.name.EndsWith("_Flight_Glide"))
                y = Mathf.SmoothStep(2.41f, 1.964f, czas / ruch.klip.length);
        }
        else if (ruch.klip.name == "Mewa_Land_Sea") y = 3.033f;
        // Przesunięcie do przodu jest już w drodze. Zostaw pion i ruch boczny,
        // w tym zanurzenie, wybicie i lądowanie. Oś X glTF może być odwrócona.
        kosc.localPosition = new Vector3(0f, p.y, p.z);
        nosnik.localPosition = new Vector3(promien * Mathf.Sin(kat), y,
            promien * (Mathf.Cos(kat) - (dach ? 1f : 0f)));
        nosnik.localRotation = Quaternion.Euler(0f, kat * Mathf.Rad2Deg + (znak < 0f ? 180f : 0f), 0f);
    }
}
