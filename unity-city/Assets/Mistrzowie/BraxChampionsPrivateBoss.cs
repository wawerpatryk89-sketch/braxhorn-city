using System.Collections;
using UnityEngine;

// One host in the hall's nominal frame. B2 playback may stop while he is still upstairs.
public sealed class BraxChampionsPrivateBoss : MonoBehaviour
{
    public const string Stoi = "Boss_Idle";
    const string Siedzi = "Boss_Seated", Siada = "Boss_Sit", Idzie = "Boss_Walk",
        Obraca = "Boss_Turn_90", Krok = "Boss_Step", Pije = "Boss_Drink_Stand",
        PijeSiedzac = "Boss_Drink_Sit", Mowi = "Boss_Talk", MowiSiedzac = "Boss_Talk_Sit";
    public static readonly string[] Klipy =
        { Stoi, Siedzi, Siada, Idzie, Obraca, Krok, Pije, PijeSiedzac, Mowi, MowiSiedzac };
    public static bool Petla(string klip) => klip == Stoi || klip == Siedzi || klip == Idzie;

    public Animation ruch;
    public BraxChampionsPrivateFace twarz;
    public Vector3 miejsce;
    // A short step clears the sofa before turning. Two complete strides per straight aisle.
    const float OdSofy = .32f, Odcinek = 2f * 1.20f;
    public static readonly Vector3 DoBaru = new Vector3(OdSofy - Odcinek, 0f, Odcinek);

    const float Hol = .231f, Vip = .247f, Dol = -8.6f;
    const float Spocznik1 = Vip - (Vip - Dol) / 3f, Spocznik2 = Dol + (Vip - Dol) / 3f;
    static readonly Vector3[] Sala = {
        new Vector3(0f, Hol, -20f), new Vector3(-3.45f, Hol, -10.1f),
        new Vector3(-7.35f, Hol, -2.3f), new Vector3(-10f, Hol, 2f),
        new Vector3(-18f, Hol, 5f), new Vector3(-17.1f, Hol, 6.95f),
        new Vector3(-17.1f, Hol, 14.3f), new Vector3(-17.7f, Hol, 16.1f),
        new Vector3(-21.9f, Hol, 20f), new Vector3(-22.8f, Hol, 20.3f)
    };
    public static Vector3 Poczatek => Sala[0];
    static readonly Vector3[] Salon = {
        new Vector3(-25f, Vip, 20.3f), new Vector3(-28.6f, Vip, 21.95f),
        new Vector3(-32.40f, Vip, 23.9f), new Vector3(-32.40f, Vip, 26.16f),
        new Vector3(-31.1f, Vip, 26.16f)
    };
    // Landings are shared by the outbound and return journey. Three flights, 16 treads each.
    static readonly Vector3[] Schody = {
        new Vector3(-31.1f, Vip, 28.8f), new Vector3(-31.1f, Vip, 30.85f),
        new Vector3(-31.1f, Spocznik1, 35.33f), new Vector3(-31.1f, Spocznik1, 36.03f),
        new Vector3(-29.5f, Spocznik1, 36.03f), new Vector3(-29.5f, Spocznik1, 35.33f),
        new Vector3(-29.5f, Spocznik2, 30.85f), new Vector3(-29.5f, Spocznik2, 30.15f),
        new Vector3(-31.1f, Spocznik2, 30.15f), new Vector3(-31.1f, Spocznik2, 30.85f),
        new Vector3(-31.1f, Dol, 35.33f), new Vector3(-31.1f, Dol, 36.03f),
        new Vector3(-29.5f, Dol, 36.03f), new Vector3(-29.5f, Dol, 25.82f),
        new Vector3(-33.54f, Dol, 25.82f), new Vector3(-33.54f, Dol, 23.15f)
    };

    BraxChampionsPrivateAccess dostep;
    float nastepnaKwestia, sprawdzGoscia;
    bool wystartowal;
    int runda;

    void Start()
    {
        // Start runs after all references have been assigned, including in a restored scene.
        Transform pokaz = transform.parent;
        Transform pokoj = pokaz ? pokaz.parent : null;
        Transform salon = pokoj ? pokoj.parent : null;
        if (salon) dostep = salon.GetComponentInChildren<BraxChampionsPrivateAccess>(true);
        wystartowal = true;
        Rozpocznij();
    }
    void OnEnable() { if (wystartowal) Rozpocznij(); }
    void OnDisable()
    {
        StopAllCoroutines();
        if (dostep && dostep.gospodarz == this) dostep.gospodarz = null;
        if (twarz) twarz.Wycisz();
    }
    void Rozpocznij()
    {
        if (!ruch || !transform.parent) return;
        foreach (var nazwa in Klipy) if (!ruch.GetClip(nazwa)) return;
        ruch.Stop();
        foreach (AnimationState stan in ruch) stan.speed = stan.weight = 1f;
        transform.localPosition = Poczatek;
        transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        if (dostep) dostep.gospodarz = this;
        if (twarz) twarz.pokaz = true;
        runda = spotkania = 0;
        ostatniGosc = null;
        nastepneSpotkanie = sprawdzOtoczenie = 0f;
        nastepnaKwestia = sprawdzGoscia = 0f;
        StartCoroutine(Wieczor());
    }

    // Host recognises the visitor by sight, including from the side. Do not call through
    // a wall, to another floor or over somebody else's dialogue.
    public bool Widzi(Vector3 gracz, Transform osoba = null)
    {
        Vector3 d = transform.InverseTransformPoint(gracz);
        if (Mathf.Abs(d.y) > 1.15f || d.x * d.x + d.z * d.z > 2.55f * 2.55f) return false;
        Vector3 oczy = transform.TransformPoint(Vector3.up * 1.42f);
        Vector3 cel = gracz + transform.parent.TransformVector(Vector3.up * 1.37f);
        if (!Physics.Linecast(oczy, cel, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        var gosc = BraxChampionsGry.Gracz;
        if (osoba) return hit.transform.IsChildOf(osoba);
        return gosc && hit.transform.IsChildOf(gosc.transform);
    }
    bool PodejdzDoRozmowy(bool siedzi, out Quaternion kierunek)
    {
        kierunek = transform.localRotation;
        if (!twarz || !twarz.pokaz || BraxChampionsStanowisko.Aktywne || AudioListener.pause ||
            BraxChampionsPrivateFace.RozmowaTrwa || Time.time < nastepnaKwestia) return false;
        var gosc = BraxChampionsGry.Gracz;
        if (!gosc || gosc.Martwy || !Widzi(gosc.transform.position)) return false;
        Vector3 doGoscia = transform.parent.InverseTransformPoint(gosc.transform.position) - transform.localPosition;
        doGoscia.y = 0f;
        if (doGoscia.sqrMagnitude < .12f) return false;
        Quaternion spojrzenie = Quaternion.LookRotation(doGoscia);
        if (!siedzi) kierunek = spojrzenie;
        return !siedzi || Quaternion.Angle(kierunek, spojrzenie) < 60f;
    }
    IEnumerator Obroc(Quaternion cel)
    {
        while (Quaternion.Angle(transform.localRotation, cel) > .1f)
        {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, cel, 190f * Time.deltaTime);
            yield return null;
        }
        transform.localRotation = cel;
    }
    IEnumerator Spotkanie(bool siedzi, int temat)
    {
        if (!PodejdzDoRozmowy(siedzi, out var kat)) yield break;
        twarz.rozmowa = false;
        if (!siedzi) yield return Obroc(kat);
        twarz.rozmowa = true;
        if (!PodejdzDoRozmowy(siedzi, out kat)) yield break;
        int kwestia = twarz.CzekaNaPowitanie ? 0 : temat;
        if (kwestia < 0 || !twarz.Powiedz(kwestia)) yield break;
        nastepneSpotkanie = Mathf.Max(nastepneSpotkanie, Time.time + 36f);
        nastepnaKwestia = Time.time + Random.Range(48f, 78f);
        yield return DokonczZdanie(siedzi);
    }
    IEnumerator DokonczZdanie(bool siedzi)
    {
        ruch.CrossFade(siedzi ? MowiSiedzac : Mowi, .16f);
        while (twarz && twarz.Mowi) yield return null;
        ruch.CrossFade(siedzi ? Siedzi : Stoi, .20f);
        yield return new WaitForSeconds(.24f);
    }
    IEnumerator Postoj(bool siedzi, float czas, int temat, bool drink)
    {
        string odpoczynek = siedzi ? Siedzi : Stoi;
        ruch.CrossFade(odpoczynek, .18f);
        if (twarz) twarz.rozmowa = true;
        bool zagadal = false;
        for (float zostalo = czas; zostalo > 0f || (twarz && twarz.Mowi); zostalo -= Time.deltaTime)
        {
            if (twarz && twarz.Mowi)
            {
                zagadal = true;
                nastepnaKwestia = Time.time + 60f;
                yield return DokonczZdanie(siedzi);
            }
            else if (!zagadal && Time.time >= sprawdzGoscia)
            {
                sprawdzGoscia = Time.time + .25f;
                if (twarz && (twarz.CzekaNaPowitanie || temat > 0))
                {
                    yield return Spotkanie(siedzi, temat);
                    zagadal = Time.time < nastepnaKwestia;
                }
            }
            yield return null;
        }
        if (twarz) twarz.rozmowa = false;
        if (!drink) yield break;
        string picie = siedzi ? PijeSiedzac : Pije;
        ruch.CrossFade(picie, .18f);
        yield return new WaitForSeconds(ruch[picie].length);
        ruch.CrossFade(odpoczynek, .18f);
        yield return new WaitForSeconds(.25f);
    }

    BraxMieszkaniec ostatniGosc;
    float sprawdzOtoczenie, nastepneSpotkanie;
    int spotkania;
    bool MoznaZagadywac()
    {
        if (!twarz || !twarz.pokaz || BraxChampionsStanowisko.Aktywne || AudioListener.pause ||
            BraxChampionsPrivateFace.RozmowaTrwa || Time.time < nastepneSpotkanie ||
            Time.time < sprawdzOtoczenie || Time.time + 30f < nastepnaKwestia) return false;
        sprawdzOtoczenie = Time.time + 1.2f;
        var gosc = BraxChampionsGry.Gracz;
        if (!gosc || gosc.Martwy) return false;
        var d = transform.InverseTransformPoint(gosc.transform.position);
        // No off-screen subtitles, no voices through a floor, priority for the player.
        return Mathf.Abs(d.y) < 1.15f && d.sqrMagnitude < 9f * 9f && d.sqrMagnitude > 2.6f * 2.6f;
    }
    BraxMieszkaniec Rozmowca()
    {
        BraxMieszkaniec najlepszy = null;
        float min = 2.55f * 2.55f;
        for (int i = 0; i < BraxLudzie.LiczbaOsob; i++)
        {
            if (!(BraxLudzie.Osoba(i) is BraxMieszkaniec gosc) || !gosc || !gosc.MozeSluchac) continue;
            if (gosc == ostatniGosc && Time.time < nastepneSpotkanie + 60f) continue;
            var d = transform.InverseTransformPoint(gosc.Pozycja);
            if (d.sqrMagnitude < .8f * .8f || d.sqrMagnitude >= min || !Widzi(gosc.Pozycja, gosc.transform)) continue;
            najlepszy = gosc;
            min = d.sqrMagnitude;
        }
        return najlepszy;
    }
    IEnumerator Zagadaj(BraxMieszkaniec gosc)
    {
        Vector3 doGoscia = transform.parent.InverseTransformPoint(gosc.Pozycja) - transform.localPosition;
        doGoscia.y = 0f;
        if (doGoscia.sqrMagnitude < .1f) yield break;
        ruch.CrossFade(Stoi, .15f);
        yield return Obroc(Quaternion.LookRotation(doGoscia));
        if (!gosc || !gosc.MozeSluchac || !Widzi(gosc.Pozycja, gosc.transform) ||
            BraxChampionsStanowisko.Aktywne || BraxChampionsPrivateFace.RozmowaTrwa) yield break;
        int temat = gosc.obsluga ? -1 : spotkania % 2;
        if (temat >= 0 && !twarz.Powiedz(temat, true)) yield break;
        ostatniGosc = gosc;
        nastepneSpotkanie = Time.time + Random.Range(42f, 68f);
        spotkania++;
        gosc.SpojrzNaRozmowce(transform.position, 6f);
        string odpowiedz;
        if (temat < 0)
        {
            // Staff exchanges use the existing speech bubbles, never the guest's audio.
            bool sala = spotkania % 2 == 0;
            BraxDymki.Pokaz(transform, sala ? "Jak dziś na sali?" : "Wszystko w porządku?", 2.3f, 2.42f);
            ruch.CrossFade(Mowi, .16f);
            yield return new WaitForSeconds(2.35f);
            ruch.CrossFade(Stoi, .16f);
            odpowiedz = sala ? "Mamy sporo gości, szefie." : "Tak, mamy wszystko pod kontrolą.";
        }
        else
        {
            yield return DokonczZdanie(false);
            odpowiedz = temat == 0 ? "Dobry wieczór. Miło tu wrócić." : "Z lodem, dziękuję.";
        }
        yield return new WaitForSeconds(.4f);
        if (gosc && Widzi(gosc.Pozycja, gosc.transform) && !BraxChampionsPrivateFace.RozmowaTrwa)
        {
            gosc.OdpowiedzRozmowcy(odpowiedz);
            yield return new WaitForSeconds(2.6f);
        }
    }

    IEnumerator Wieczor()
    {
        while (true)
        {
            yield return Postoj(false, Random.Range(4f, 8f), -1, false);
            for (int i = 1; i < Sala.Length; ++i)
            {
                yield return IdzDo(Sala[i], true);
                if (i == (runda % 2 == 0 ? 3 : 6))
                    yield return Postoj(false, Random.Range(5f, 11f), 1, runda % 2 == 0);
            }
            yield return Postoj(false, Random.Range(3f, 6f), -1, false);
            // A private round on alternate visits. If a guest is already in B2, visit sooner.
            if (dostep && (runda % 2 == 0 || GoscNaDole()))
                yield return OdwiedzLoze();
            for (int i = Sala.Length - 2; i >= 0; --i)
            {
                yield return IdzDo(Sala[i], true);
                if (i == 4) yield return Postoj(false, Random.Range(6f, 10f), 1, false);
            }
            runda++;
        }
    }

    bool GoscNaDole()
    {
        var gracz = BraxChampionsGry.Gracz;
        return gracz && transform.parent.InverseTransformPoint(gracz.transform.position).y < -5f;
    }
    IEnumerator OdwiedzLoze()
    {
        int k = 0;
        while (k < Salon.Length && dostep)
            yield return IdzDo(Salon[k++], false);
        ruch.CrossFade(Stoi, .12f);
        if (dostep && !dostep.PrzejscieWolne && dostep.PrywatnePrzejscie(this, false))
            yield return PoczekajNaRegal();
        if (dostep && dostep.PrzejscieWolne && k == Salon.Length)
        {
            foreach (var punkt in Schody) yield return IdzDo(punkt, false);
            yield return IdzDo(miejsce + DoBaru, false);
            ruch.CrossFade(Stoi, .12f);
            yield return Obroc(Quaternion.Euler(0f, 90f, 0f));
            yield return Postoj(false, Random.Range(5f, 9f), 1, true);
            yield return Loza();
            for (int i = Schody.Length - 1; i >= 0; --i) yield return IdzDo(Schody[i], false);
            ruch.CrossFade(Stoi, .15f);
            // Wait for a clear, fully open shelf on the inside landing.
            while (dostep && dostep.drzwi && !dostep.PrzejscieWolne)
            {
                if (dostep.PrywatnePrzejscie(this, true)) yield return PoczekajNaRegal();
                else if (!dostep.drzwi.Otwarta) yield return new WaitForSeconds(.5f);
                yield return new WaitForSeconds(.25f);
            }
        }
        while (k > 0) yield return IdzDo(Salon[--k], false);
        yield return IdzDo(Sala[Sala.Length - 1], false);
    }

    IEnumerator PoczekajNaRegal()
    {
        ruch.CrossFade(Stoi, .15f);
        while (dostep && dostep.drzwi && dostep.drzwi.Otwarta && !dostep.PrzejscieWolne) yield return null;
    }

    IEnumerator Loza()
    {
        Vector3 przejscie = miejsce + Vector3.right * OdSofy;
        Vector3 rog = przejscie + Vector3.forward * Odcinek;
        yield return Przejdz(Idzie, rog, 90f);
        yield return Przejdz(Obraca, rog, 180f, true);
        yield return Przejdz(Idzie, przejscie, 180f);
        yield return Przejdz(Obraca, przejscie, 90f);
        yield return Przejdz(Krok, miejsce, 90f, true);
        yield return Przejdz(Siada, miejsce, 90f);
        yield return Postoj(true, Random.Range(8f, 15f), 2, true);
        yield return Postoj(true, Random.Range(5f, 10f), 1, false);
        yield return Przejdz(Siada, miejsce, 90f, true);
        yield return Przejdz(Krok, przejscie, 90f);
        yield return Przejdz(Obraca, przejscie, 0f);
        yield return Przejdz(Idzie, rog, 0f);
        yield return Przejdz(Obraca, rog, -90f);
        yield return Przejdz(Idzie, miejsce + DoBaru, -90f);
    }

    IEnumerator IdzDo(Vector3 cel, bool witaj)
    {
        Vector3 start = transform.localPosition;
        Vector3 poziom = cel - start;
        bool schody = Mathf.Abs(poziom.y) > 1f;
        poziom.y = 0f;
        if (poziom.sqrMagnitude < .0001f) yield break;
        Quaternion kurs = Quaternion.LookRotation(poziom);
        ruch.CrossFade(Stoi, .1f);
        yield return Obroc(kurs);
        float droga = poziom.magnitude;
        float tempo = (schody ? .84f : 1.20f) / ruch[Idzie].length;
        bool idzie = false;
        float blokadaOd = -1f;
        for (float s = 0f; s < droga;)
        {
            float kolejny = Mathf.Min(droga, s + Mathf.Min(.05f, Time.deltaTime) * tempo);
            Vector3 punkt = Vector3.Lerp(start, cel, kolejny / droga);
            if (witaj && twarz && twarz.CzekaNaPowitanie && Time.time >= sprawdzGoscia)
            {
                sprawdzGoscia = Time.time + .25f;
                if (PodejdzDoRozmowy(false, out _))
                {
                    ruch.CrossFade(Stoi, .15f);
                    yield return Spotkanie(false, -1);
                    yield return Postoj(false, 3.5f, -1, false);
                    ruch.CrossFade(Stoi, .12f);
                    yield return Obroc(kurs);
                    idzie = false;
                    continue;
                }
            }
            if (witaj && MoznaZagadywac())
            {
                var osoba = Rozmowca();
                if (osoba)
                {
                    yield return Zagadaj(osoba);
                    ruch.CrossFade(Stoi, .12f);
                    yield return Obroc(kurs);
                    idzie = false;
                    continue;
                }
            }
            if (Zajete(punkt))
            {
                if (idzie) ruch.CrossFade(Stoi, .15f);
                idzie = false;
                if (blokadaOd < 0f) blokadaOd = Time.time;
                if (Time.time - blokadaOd > 2.4f)
                {
                    // Ask once per obstruction. Never step through the player or reset a landing.
                    if (!BraxChampionsPrivateFace.RozmowaTrwa)
                        BraxDymki.Pokaz(transform, "Przepraszam, mogę przejść?", 2.2f, 2.42f);
                    blokadaOd = float.PositiveInfinity;
                }
                yield return new WaitForSeconds(.15f);
                continue;
            }
            blokadaOd = -1f;
            if (!idzie)
            {
                ruch[Idzie].speed = schody ? .70f : 1f;
                ruch.CrossFade(Idzie, .12f);
                idzie = true;
            }
            s = kolejny;
            transform.localPosition = punkt;
            yield return null;
        }
        ruch[Idzie].speed = 1f;
    }

    bool Zajete(Vector3 punkt)
    {
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz) return false;
        Vector3 p = transform.parent.InverseTransformPoint(gracz.transform.position) - punkt;
        return p.y > -1.1f && p.y < 2.2f && p.x * p.x + p.z * p.z < .78f * .78f;
    }

    // Synchronise foot contacts and the holder with one clock, including a blocked aisle.
    // The imported left turn is negative yaw after glTFast mirrors the X axis.
    IEnumerator Przejdz(string klip, Vector3 cel, float kat, bool wstecz = false)
    {
        Vector3 start = transform.localPosition;
        Quaternion od = transform.localRotation, doCelu = Quaternion.Euler(0f, kat, 0f);
        var poza = ruch[klip];
        var neutralna = ruch[Stoi];
        bool marsz = klip == Idzie;
        float czas = 0f, dlugosc = poza.length * (marsz ? 2f : 1f);
        ruch.Stop();
        poza.enabled = true;
        poza.speed = 0f;
        poza.weight = 1f;
        if (marsz)
        {
            neutralna.enabled = true;
            neutralna.speed = 0f;
            neutralna.time = 0f;
        }
        bool czeka = false;
        while (czas < dlugosc)
        {
            float dalej = Mathf.Min(czas + Mathf.Min(Time.deltaTime, .05f), dlugosc);
            Vector3 punkt = Vector3.Lerp(start, cel, dalej / dlugosc);
            bool blokada = Zajete(punkt);
            if (blokada && !czeka) BraxChampionsGry.Pokaz("ZOSTAW MIEJSCE PRZY LOŻY", 2f);
            czeka = blokada;
            if (!blokada) czas = dalej;
            transform.localPosition = Vector3.Lerp(start, cel, czas / dlugosc);
            transform.localRotation = Quaternion.Slerp(od, doCelu, czas / dlugosc);
            poza.time = wstecz ? dlugosc - czas : czas;
            if (marsz)
            {
                poza.weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(czas, dlugosc - czas) / .15f);
                neutralna.weight = 1f - poza.weight;
            }
            ruch.Sample();
            if (czas < dlugosc) yield return null;
        }
        poza.enabled = false;
        poza.speed = 1f;
        neutralna.enabled = false;
        neutralna.speed = neutralna.weight = 1f;
    }
}
