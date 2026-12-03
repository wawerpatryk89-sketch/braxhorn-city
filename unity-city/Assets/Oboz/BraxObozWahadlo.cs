using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(220)]
public sealed class BraxObozWahadlo : MonoBehaviour
{
    static readonly List<BraxObozWahadlo> Gruszki = new List<BraxObozWahadlo>();
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public float dlugosc;
    Transform glowa, lewa, prawa;
    Quaternion spoczynek;
    bool dotyka, cios;
    float kat, predkosc;
    Vector3 os, kierunekCiosu;

    void Cios(Vector3 skad, Vector3 kierunek, bool kop)
    {
        if (kop || !gracz || !brax || brax.Przejete || BraxMinigra.Trwa) return;
        if ((skad - gracz.transform.position).sqrMagnitude > .01f ||
            (skad - transform.position + Vector3.up * dlugosc).sqrMagnitude > 3f * 3f) return;
        cios = true;
        kierunekCiosu = Vector3.ProjectOnPlane(kierunek, Vector3.up).normalized;
    }

    public static bool Blisko(Vector3 p)
    {
        foreach (var gruszka in Gruszki)
        {
            Vector3 odstep = p - gruszka.transform.position;
            odstep.y = 0f;
            if (odstep.sqrMagnitude < 2.4f * 2.4f) return true;
        }
        return false;
    }

    void OnEnable()
    {
        spoczynek = transform.localRotation;
        Gruszki.Add(this);
        BraxGymPlayer.OnCios += Cios;
    }

    void OnDisable()
    {
        BraxGymPlayer.OnCios -= Cios;
        Gruszki.Remove(this);
        transform.localRotation = spoczynek;
        dotyka = cios = false;
        kat = predkosc = 0f;
    }

    void LateUpdate()
    {
        if (!gracz || gracz.Paused || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa) return;

        if (!glowa)
        {
            foreach (var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
            {
                if (kosc.name == "mixamorigHead") glowa = kosc;
                if (kosc.name == "mixamorigLeftHand") lewa = kosc;
                if (kosc.name == "mixamorigRightHand") prawa = kosc;
            }
            if (!glowa || !lewa || !prawa) { enabled = false; return; }
        }

        Vector3 srodek = transform.position - transform.up * dlugosc;
        if (cios)
        {
            cios = false;
            float zasiegDloni = .21f * BraxObozZawodnik.K;
            if (kierunekCiosu.sqrMagnitude > .5f &&
                Mathf.Min((lewa.position - srodek).sqrMagnitude, (prawa.position - srodek).sqrMagnitude)
                <= zasiegDloni * zasiegDloni)
            {
                Vector3 nowaOs = Vector3.Cross(kierunekCiosu, Vector3.up);
                if (Mathf.Abs(kat) < 1f && Mathf.Abs(predkosc) < 2f) os = nowaOs;
                predkosc = Mathf.Clamp(predkosc + 145f * Vector3.Dot(nowaOs, os), -145f, 145f);
            }
        }

        float dt = Mathf.Min(Time.deltaTime, .035f);
        predkosc -= (9.81f / dlugosc * Mathf.Sin(kat * Mathf.Deg2Rad) * Mathf.Rad2Deg + 1.1f * predkosc) * dt;
        kat += predkosc * dt;
        if (Mathf.Abs(kat) < .1f && Mathf.Abs(predkosc) < .25f) kat = predkosc = 0f;
        Quaternion baza = transform.parent ? transform.parent.rotation * spoczynek : spoczynek;
        transform.rotation = kat == 0f ? baza : Quaternion.AngleAxis(kat, os) * baza;

        srodek = transform.position - transform.up * dlugosc;
        Vector3 glowaSrodek = glowa.position + Vector3.up * (.08f * BraxObozZawodnik.K);
        float zasieg = .23f * BraxObozZawodnik.K;
        bool kontakt = Mathf.Abs(predkosc) > 4f && (srodek - glowaSrodek).sqrMagnitude <= zasieg * zasieg;
        if (kontakt && !dotyka) BraxSport.Pokaz("TRAFIENIE GRUSZKĄ", 1f);
        dotyka = kontakt;
    }
}
