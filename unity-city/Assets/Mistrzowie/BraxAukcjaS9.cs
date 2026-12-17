using System;
using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// Jedna lokalna próba na zapis. Bez połączeń z serwerem i operacji na portfelu.
public sealed class BraxAukcjaS9 : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxInterakcja
{
    const string Klucz = "braxhorn_s9_proba_v1";
    static BraxLicytacjaS9 zapis;
    static GameObject wydany;
    static long Teraz => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    static BraxLicytacjaS9 Czytaj()
    {
        if (!PlayerPrefs.HasKey(Klucz)) return new BraxLicytacjaS9();
        try
        {
            var a = JsonUtility.FromJson<BraxLicytacjaS9>(PlayerPrefs.GetString(Klucz));
            if (a != null && a.Poprawna) return a;
        }
        catch (ArgumentException) { }
        Debug.LogWarning("S9 | Uszkodzony zapis próby licytacji.");
        return new BraxLicytacjaS9();
    }
    static BraxLicytacjaS9 Stan => zapis ??= Czytaj();
    static void Zapisz()
    {
        PlayerPrefs.SetString(Klucz, JsonUtility.ToJson(Stan));
        PlayerPrefs.Save();
    }

    // Zegar obsługiwany także poza salonem. Rozpoczęta przed północą runda może się
    // dokończyć, ale spot schodzi z anteny o północy lub przy zamknięciu rundy.
    internal static BraxLicytacjaS9 NaAntenie()
    {
        if (!BraxPortfel.Zamrozone) return null;
        var a = Stan;
        long t = Teraz;
        if (a.Odlicz(t)) Zapisz();
        return a.Reklama(t) ? a : null;
    }

    BraxPrestigePokaz pokaz;
    float sprawdzOd, potwierdzDo;
    Action przywrocModel, usunOsprzet;
    BraxChampionsCar pojazd;
    void OnEnable() { if (pojazd) BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); potwierdzDo = 0; }
    public string Kontekst(Vector3 p)
    {
        if (!pojazd || pojazd.Driver || pojazd.Transitioning || !BraxPortfel.Zamrozone ||
            (p - pokaz.punkt).sqrMagnitude > 3.24f * pokaz.skala * pokaz.skala)
        {
            potwierdzDo = 0;
            return "";
        }
        var g = BraxChampionsGry.Gracz;
        if (!g || g.Martwy || g.Wstrzymany || g.seat || g.championsCar || g.vessel || g.Swimming) return "";
        return potwierdzDo > Time.unscaledTime ? "POTWIERDŹ ZWROT S9 · POWTÓRZ TEST" : "ZWRÓĆ S9 NA PODEST";
    }
    public bool Wykonaj(Vector3 p)
    {
        if (Kontekst(p) == "") return false;
        if (potwierdzDo <= Time.unscaledTime)
        {
            potwierdzDo = Time.unscaledTime + 8f;
            BraxChampionsGry.Pokaz("Ponownie wybierz AKCJA, aby zwrócić testowe S9 i wyzerować wynik tej licytacji.", 7f);
            return true;
        }
        if (potwierdzDo - Time.unscaledTime > 7.5f) return true;
        gameObject.SetActive(false);
        pojazd.enabled = false;
        Destroy(pojazd);
        Destroy(GetComponent<Rigidbody>());
        pojazd = null;
        przywrocModel();
        usunOsprzet();
        przywrocModel = usunOsprzet = null;
        wydany = null;
        zapis = new BraxLicytacjaS9();
        Zapisz();
        pokaz.enabled = true;
        gameObject.SetActive(true);
        BraxChampionsGry.Pokaz("Zwrócono testowe S9. Można powtórzyć licytację.", 4f);
        return true;
    }
    void Zapamietaj(Transform t)
    {
        var rodzic = t.parent;
        var p = t.localPosition;
        var q = t.localRotation;
        var s = t.localScale;
        przywrocModel += () =>
        {
            t.SetParent(rodzic, false);
            t.localPosition = p;
            t.localRotation = q;
            t.localScale = s;
        };
    }
    void Start()
    {
        pokaz = GetComponent<BraxPrestigePokaz>();
        if (!BraxPortfel.Zamrozone || !Stan.wydana) return;
        if (wydany && wydany != gameObject) { gameObject.SetActive(false); return; }
        // Po ponownym wczytaniu poczekaj na wolne miejsce. Nie dubluj auta na tarczy.
        pokaz.enabled = false;
        foreach (Transform dziecko in transform) dziecko.gameObject.SetActive(false);
        GetComponent<BoxCollider>().enabled = false;
    }
    void Update()
    {
        if (pojazd || Time.unscaledTime < sprawdzOd) return;
        sprawdzOd = Time.unscaledTime + 1f;
        if (BraxPortfel.Zamrozone && Stan.wydana && !wydany) Dostarcz();
    }

    public void Otworz()
    {
        if (!BraxPortfel.Zamrozone || Stan.wydana) return;
        NaAntenie();
        BraxChampionsStanowisko.Wejdz(this, 0);
    }
    public string Tytul(int i) => "S9 EDITION ONE · 01/01 · TEST BEZ OPŁAT";
    public void Wstal(int i) { }
    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        float k = pokaz.skala;
        BraxChampionsStanowisko.Kadruj(kamera, transform.position + Vector3.up * (.83f * k),
            new Vector3(0, .31f, 1), Vector3.up, 6.3f * k, 3.3f * k, out oko, out obrot);
    }

    public void Panel(int i, U ui)
    {
        if (!BraxPortfel.Zamrozone) { BraxChampionsStanowisko.Wstan(); return; }
        var a = Stan;
        long t = Teraz;
        if (a.Odlicz(t)) Zapisz();
        var r = ui.dol;
        float p = ui.m, h = r.height - 2 * p, w = (r.width - 4 * p) / 3;
        var cena = new Rect(r.x + p, r.y + p, w, h);
        var status = new Rect(cena.xMax + p, cena.y, w * .91f, h);
        var akcja = new Rect(status.xMax + p, cena.y, w * 1.09f, h);
        ui.Pole(cena, a.oferty == 0 ? "CENA WYWOŁAWCZA" : "OFERTA " + a.oferty + (a.Gracz ? " · TY" : " · NPC"),
            BraxPortfel.Kwota(a.Cena), U.Zloto);
        if (a.Wygrana)
        {
            ui.Pole(status, "WYGRYWASZ", "PARKING · 1", U.Krem);
            if (ui.Przycisk(akcja, "ODBIERZ S9", U.Czerwien, U.Krem))
            {
                if (Dostarcz()) BraxChampionsGry.Pokaz("Twoje S9 Edition One czeka na parkingu salonu, miejsce 1.", 6f);
                else BraxChampionsGry.Pokaz("Miejsce 1 jest niedostępne. Wygrana zapisana, spróbuj ponownie.", 5f);
            }
            return;
        }
        if (!a.Ogloszona)
        {
            ui.Pole(status, a.zamknieta ? "WYGRYWA NPC" : "RYWAL · NPC", "RUNDA 60 S", U.Krem);
            if (ui.Przycisk(akcja, a.zamknieta ? "POWTÓRZ TEST" : "OGŁOŚ DZISIAJ", U.Czerwien, U.Krem)
                && a.Oglos(t, new DateTimeOffset(DateTime.Today.AddDays(1)).ToUnixTimeSeconds())) Zapisz();
            return;
        }
        ui.Pole(status, a.oferty == 0 ? "TV I PROMENADA" : "DO KOŃCA", a.oferty == 0 ? "START · 60 S" : (a.koniec - t) + " S", U.Krem);
        long ile = a.Nastepna;
        if (ui.Przycisk(akcja, a.Gracz ? "PROWADZISZ" : "DAJ " + BraxPortfel.Kwota(ile), U.Czerwien, U.Krem, !a.Gracz)
            && a.Licytuj(t, ile)) Zapisz();
    }

    // Na parking jedzie oryginalny obiekt z obydwoma LOD-ami i podpisem właściciela.
    // Zatoka nr 1 to poprzedniczka pierwszej zatoki zwykłego katalogu (nr 2).
    bool Dostarcz()
    {
        if (!BraxPortfel.Zamrozone || !Stan.Wygrana || wydany) return false;
        var salon = GetComponentInParent<BraxChampionsSalonSprzedaz>();
        if (!salon || salon.odbior.Length < 2 || !salon.odbior[0] || !salon.odbior[1]) return false;
        var zatoka = salon.odbior[0];
        Vector3 miejsce = 2f * zatoka.position - salon.odbior[1].position;
        var box = GetComponent<BoxCollider>();
        float k = pokaz.skala;
        // Pomiń samą płytę parkingu i pasy namalowane tuż nad nią.
        if (Physics.CheckBox(miejsce + zatoka.rotation * box.center + Vector3.up * (.06f * k),
            box.size * .5f - Vector3.up * (.05f * k), zatoka.rotation, ~0, QueryTriggerInteraction.Ignore)) return false;

        if (BraxChampionsStanowisko.Gra(this, 0)) BraxChampionsStanowisko.Wstan();
        pokaz.enabled = false; // OnDisable domyka maskę i zatrzymuje pokaz V12
        gameObject.SetActive(false);
        Zapamietaj(transform);
        string nazwa = gameObject.name;
        przywrocModel += () => gameObject.name = nazwa;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(miejsce, zatoka.rotation);
        foreach (Transform dziecko in transform) dziecko.gameObject.SetActive(true);
        box.enabled = true;
        gameObject.name = "SALON KUPIONE | BRAXHORN S9 EDITION ONE · 01/01 | TEST";
        var rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var auto = pojazd = gameObject.AddComponent<BraxChampionsCar>();
        auto.bodyCollider = box;
        auto.worldScale = k;
        auto.maxSpeed *= k; auto.reverseMaxSpeed *= k;
        auto.acceleration = 8.5f * k; auto.braking = 11f * k; auto.coastDecel *= k; auto.interactionRadius *= k;
        Transform Punkt(string nazwa, Vector3 polozenie)
        {
            var punkt = new GameObject(nazwa).transform;
            punkt.SetParent(transform, false);
            punkt.localPosition = polozenie * k;
            usunOsprzet += () => Destroy(punkt.gameObject);
            return punkt;
        }
        auto.driverSeat = Punkt("Seat_L | kierowca", new Vector3(-.383f, .34f, -.263f));
        auto.doorApproach = Punkt("Wejście", new Vector3(-1.85f, .04f, -.35f));
        auto.engineAudioAnchor = Punkt("V12 | dźwięk", new Vector3(0, .36f, 1.555f));
        auto.engineIdleClip = salon.silnikBieg;
        auto.engineRevClip = salon.silnikNiskie;
        auto.engineHighClip = salon.silnikWysokie;
        auto.promienToczenia = .3735f;
        auto.wheelbase = 2.79f * k;
        auto.rollingWheels = new Transform[4];
        auto.steeringWheels = new Transform[2];
        // Piasty są już w GLB. Przód skręca razem z zaciskiem, obraca się tylko koło.
        foreach (var t in pokaz.model.GetComponentsInChildren<Transform>(true))
        {
            int n = t.name == "Wheel_FL" ? 0 : t.name == "Wheel_FR" ? 1 :
                    t.name == "Wheel_RL" ? 2 : t.name == "Wheel_RR" ? 3 : -1;
            if (n >= 0)
            {
                var piasta = Punkt("Piasta " + n, transform.InverseTransformPoint(t.position) / k);
                var obrot = piasta;
                if (n < 2)
                {
                    auto.steeringWheels[n] = piasta;
                    var zacisk = t.parent.Find(n == 0 ? "Brake_FL" : "Brake_FR");
                    if (zacisk) { Zapamietaj(zacisk); zacisk.SetParent(piasta, true); }
                    obrot = new GameObject("Obrót koła").transform;
                    obrot.SetParent(piasta, false);
                }
                Zapamietaj(t);
                t.SetParent(obrot, true);
                auto.rollingWheels[n] = obrot;
            }
            else if (t.name == "Steering")
            {
                var os = Punkt("Oś kierownicy", transform.InverseTransformPoint(t.position) / k);
                os.localRotation = Quaternion.LookRotation(new Vector3(0f, -.224f, 1f));
                Zapamietaj(t);
                t.SetParent(os, true);
                auto.kierownicaModelu = os;
            }
        }
        BraxChampionsObszary.Trzymane.Add(gameObject.scene.name);
        wydany = gameObject;
        Stan.wydana = true;
        Zapisz();
        gameObject.SetActive(true);
        return true;
    }
}
