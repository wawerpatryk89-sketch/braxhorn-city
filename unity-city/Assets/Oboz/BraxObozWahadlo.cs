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
    const int CelUnikow = 12;
    static BraxObozWahadlo aktywnaSeria;
    int uniki, bledy, seria, najlepsza, rozbujania;
    bool przejscie, trafionyWPrzejsciu, skonczone;
    Vector3 korzenSerii, glowaNeutralna, poprzedniSrodek, poprzedniaGlowa;
    bool poprzedniaProba;
    float ostatniImpuls;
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
            { bag.ZakonczSerie(); continue; }
            target = (p + bag.punktSpoczynku - Vector3.up * bag.dlugosc) * .5f + Vector3.up * .55f;
            side = Quaternion.AngleAxis(40f, Vector3.up) * -delta.normalized;
            return true;
        }
        return false;
    }

    bool aktywnaKamera;
    void ZacznijSerie()
    {
        if (aktywnaSeria && aktywnaSeria != this) aktywnaSeria.ZakonczSerie();
        aktywnaSeria = this;
        uniki = bledy = seria = najlepsza = rozbujania = 0;
        przejscie = trafionyWPrzejsciu = skonczone = poprzedniaProba = false;
        korzenSerii = gracz.transform.position;
        // The actual standing head region, sampled from the character/controller.
        glowaNeutralna = korzenSerii + Vector3.up * (gracz.body.height * .88f);
    }

    void ZakonczSerie()
    {
        aktywnaKamera = false; przejscie = poprzedniaProba = false;
        if (aktywnaSeria == this) aktywnaSeria = null;
    }

    // Swept distance in world coordinates; does not award points for button taps.
    static float OdlegloscOdcinka(Vector3 a, Vector3 b, Vector3 p)
    {
        var ab = b-a;
        float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p-a,ab)/ab.sqrMagnitude);
        return Vector3.Distance(a+ab*t,p);
    }

    void RozliczUnik(Vector3 srodek, Vector3 glowaSrodek, float zasieg)
    {
        if (aktywnaSeria != this || skonczone) return;
        var odstep = gracz.transform.position-korzenSerii; odstep.y=0f;
        // Stay in the drill, rather than earning dodges by walking away.
        if (odstep.sqrMagnitude > .8f*.8f) { ZakonczSerie(); return; }
        if (!poprzedniaProba)
        {
            poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek; poprzedniaProba=true; return;
        }
        float neutralna = OdlegloscOdcinka(poprzedniSrodek,srodek,glowaNeutralna);
        float rzeczywista = OdlegloscOdcinka(poprzedniSrodek-poprzedniaGlowa,srodek-glowaSrodek,Vector3.zero);
        poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek;
        bool ruch = Mathf.Abs(predkosc)>4f;
        // One threat window per actual passage, with hysteresis at the boundary.
        if (!przejscie && ruch && neutralna <= zasieg)
        { przejscie=true; trafionyWPrzejsciu=false; }
        if (przejscie)
        {
            if (rzeczywista <= zasieg) trafionyWPrzejsciu=true;
            if (Vector3.Distance(srodek,glowaNeutralna)>zasieg+.10f || !ruch)
            {
                przejscie=false;
                if (trafionyWPrzejsciu) { bledy++; seria=0; }
                else if (ruch)
                {
                    uniki++; seria++; najlepsza=Mathf.Max(najlepsza,seria);
                    BraxSport.Pokaz("UNIK "+uniki+"/"+CelUnikow+" · SERIA "+seria,1.2f);
                }
                if (uniki >= CelUnikow)
                {
                    skonczone=true;
                    BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika,6f);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc,3f);
                    BraxSport.Pokaz("TRENING UKOŃCZONY · UNIKI "+uniki+" · BŁĘDY "+bledy,4f);
                    ZakonczSerie();
                }
            }
        }
    }

    void OnGUI()
    {
        if (aktywnaSeria != this || !gracz || gracz.Paused || skonczone) return;
        var r = BraxGui.BezpiecznyProstokat();
        float h = Mathf.Min(Screen.height,Screen.width);
        BraxGui.Napis(new Rect(r.xMin+h*.03f,r.yMin+h*.15f,r.width*.65f,h*.07f),
            "UNIKI "+uniki+"/"+CelUnikow+" · BŁĘDY "+bledy+" · SERIA "+seria+" · ROZBUJANIA "+rozbujania,
            BraxGui.Styl(Mathf.RoundToInt(h*.032f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
    }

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
        ZakonczSerie();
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
        if (!gracz || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa)
        { ZakonczSerie(); return; }
        if (gracz.Paused) return;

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
                if (tryb == Tryb.Uniki)
                {
                    if (aktywnaSeria != this)
                    {
                        if (!BraxStatystyki.MaEnergie()) { BraxSport.Pokaz("ZA MAŁO ENERGII",2f); return; }
                        ZacznijSerie();
                    }
                    rozbujania++; ostatniImpuls=Time.time;
                    // Do not count the outgoing punch as an incoming dodge.
                    przejscie = poprzedniaProba = false;
                }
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
            if (aktywnaSeria == this && przejscie) trafionyWPrzejsciu = true;
            brax.Reakcja("HeadHit");
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ", 1f);
        }
        dotyka = kontakt;
        if (Time.time - ostatniImpuls > .35f) RozliczUnik(srodek,glowaSrodek,zasieg);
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
