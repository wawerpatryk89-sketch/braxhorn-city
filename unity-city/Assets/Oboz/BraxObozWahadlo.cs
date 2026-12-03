using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(220)]
public sealed class BraxObozWahadlo : MonoBehaviour
{
    static readonly List<BraxObozWahadlo> Gruszki = new List<BraxObozWahadlo>();
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public enum Tryb { Uniki, Szybka, Refleks }
    public Tryb tryb;
    public float dlugosc;
    public Transform gumaGora, gumaDol;
    public float gumaGoraDlugosc, gumaDolDlugosc;
    Vector3 punktSpoczynku, predkoscGumy;
    int trafienia;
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
            if (gruszka.tryb != Tryb.Uniki) continue;
            Vector3 odstep = p - gruszka.transform.position;
            odstep.y = 0f;
            if (odstep.sqrMagnitude < 2.4f * 2.4f) return true;
        }
        return false;
    }

    // Only activate the dedicated camera during a deliberate bag interaction,
    // never merely because the player walks past the station.
    public static bool KameraCwiczenia(BraxGymPlayer player, out Vector3 target, out Vector3 side)
    {
        target = side = Vector3.zero;
        if (!player || player.ruchy == null || player.ruchy.Przejete || BraxMinigra.Trwa) return false;
        foreach (var bag in Gruszki)
        {
            if (!bag || bag.gracz != player || !bag.aktywnaKamera) continue;
            var p = player.transform.position;
            var delta = bag.punktSpoczynku - p; delta.y = 0f;
            if (delta.sqrMagnitude > 2.6f * 2.6f || delta.sqrMagnitude < .01f)
            { bag.aktywnaKamera = false; continue; }
            target = (p + bag.punktSpoczynku - Vector3.up * bag.dlugosc) * .5f + Vector3.up * .55f;
            side = Quaternion.AngleAxis(40f, Vector3.up) * -delta.normalized;
            return true;
        }
        return false;
    }

    bool aktywnaKamera;
    void OnEnable()
    {
        spoczynek = transform.localRotation;
        punktSpoczynku = transform.position;
        Gruszki.Add(this);
        BraxGymPlayer.OnCios += Cios;
    }

    void OnDisable()
    {
        BraxGymPlayer.OnCios -= Cios;
        Gruszki.Remove(this);
        transform.localRotation = spoczynek;
        dotyka = cios = aktywnaKamera = false;
        kat = predkosc = 0f;
        predkoscGumy = Vector3.zero;
        if (tryb == Tryb.Refleks)
        {
            transform.position = punktSpoczynku;
            UstawGumy();
        }
    }

    void LateUpdate()
    {
        if (!gracz || gracz.Paused || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa)
        { aktywnaKamera = false; return; }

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
                aktywnaKamera = true;
                if (tryb == Tryb.Refleks)
                    predkoscGumy = Vector3.ClampMagnitude(predkoscGumy + kierunekCiosu * 3.2f, 4.5f);
                else
                {
                    Vector3 nowaOs = Vector3.Cross(kierunekCiosu, Vector3.up);
                    float impuls = tryb == Tryb.Szybka ? 320f : 145f;
                    if (Mathf.Abs(kat) < 1f && Mathf.Abs(predkosc) < 2f) os = nowaOs;
                    predkosc = Mathf.Clamp(predkosc + impuls * Vector3.Dot(nowaOs, os), -impuls, impuls);
                }
                if (tryb != Tryb.Uniki)
                    BraxSport.Pokaz("GRUSZKA · TRAFIENIA " + ++trafienia, 1.2f);
            }
        }

        float dt = Mathf.Min(Time.deltaTime, .035f);
        if (tryb == Tryb.Refleks)
        {
            Vector3 odchylenie = transform.position - punktSpoczynku;
            predkoscGumy -= (90f * odchylenie + 4.5f * predkoscGumy) * dt;
            transform.position = punktSpoczynku + Vector3.ClampMagnitude(odchylenie + predkoscGumy * dt, .48f);
            UstawGumy();
            return;
        }

        predkosc -= (9.81f / dlugosc * Mathf.Sin(kat * Mathf.Deg2Rad) * Mathf.Rad2Deg + 1.1f * predkosc) * dt;
        kat += predkosc * dt;
        if (tryb == Tryb.Szybka && Mathf.Abs(kat) > 76f)
        {
            kat = Mathf.Sign(kat) * 76f;
            predkosc *= -.76f;
        }
        if (Mathf.Abs(kat) < .1f && Mathf.Abs(predkosc) < .25f) kat = predkosc = 0f;
        if (tryb == Tryb.Uniki && aktywnaKamera && Mathf.Abs(kat) < 4f && Mathf.Abs(predkosc) < 12f)
            BraxSport.Pokaz("UDERZ GRUSZKĘ, ABY JĄ ROZBUJAĆ", .2f);
        Quaternion baza = transform.parent ? transform.parent.rotation * spoczynek : spoczynek;
        transform.rotation = kat == 0f ? baza : Quaternion.AngleAxis(kat, os) * baza;

        if (tryb != Tryb.Uniki) return;
        srodek = transform.position - transform.up * dlugosc;
        Vector3 glowaSrodek = glowa.position + Vector3.up * (.08f * BraxObozZawodnik.K);
        float zasieg = .23f * BraxObozZawodnik.K;
        bool kontakt = Mathf.Abs(predkosc) > 4f && (srodek - glowaSrodek).sqrMagnitude <= zasieg * zasieg;
        if (kontakt && !dotyka)
        {
            brax.Reakcja("HeadHit");
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ", 1f);
        }
        dotyka = kontakt;
    }

    void UstawGumy()
    {
        UstawGume(gumaGora, gumaGoraDlugosc, transform.position + Vector3.up * (.15f * BraxObozZawodnik.K), -1f);
        UstawGume(gumaDol, gumaDolDlugosc, transform.position - Vector3.up * (.16f * BraxObozZawodnik.K), 1f);
    }

    static void UstawGume(Transform guma, float dlugosc, Vector3 doPunktu, float zwrot)
    {
        if (!guma || dlugosc <= 0f) return;
        Vector3 odcinek = doPunktu - guma.position;
        guma.rotation = Quaternion.FromToRotation(Vector3.up * zwrot, odcinek);
        guma.localScale = new Vector3(1f, odcinek.magnitude / dlugosc, 1f);
    }
}
