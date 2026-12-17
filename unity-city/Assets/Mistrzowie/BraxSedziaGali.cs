using System;
using UnityEngine;
using Gala = BraxChampionsGala;
using Plan = BraxPlanSedziego;

// Punkt odniesienia jest środkiem maty w lokalnych metrach areny. Widoczność i dźwięk są lokalne.
[DisallowMultipleComponent]
public sealed class BraxSedziaGali : MonoBehaviour, IBraxInterakcja
{
    public BraxSedzia prefab;
    public int arena;
    public float promien;

    BraxSedzia sedzia;
    Gala.Karta powtorka;
    Gala.Walka walka;
    double odPowtorki, odGestu, sprawdz, odswiez;
    string podpis;

    void OnEnable() { BraxInterakcje.Dodaj(this); }

    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        Zakoncz();
    }

    void Zakoncz()
    {
        powtorka = null;
        walka = null;
        if (!sedzia) return;
        sedzia.Koniec -= Spoczynek;
        sedzia.gameObject.SetActive(false);
        Destroy(sedzia.gameObject);
        sedzia = null;
    }

    void Spoczynek(string gest)
    {
        if (sedzia) sedzia.Odtworz("Watch");
    }

    bool NaZywo(DateTime teraz, out Gala.Karta karta, out double t)
    {
        karta = Gala.Biezaca(teraz, out _);
        t = (teraz - karta.start).TotalSeconds;
        return Plan.Prowadzi(arena, karta) && t >= -Plan.Zapowiedz && t < karta.Koniec + Plan.PoWalce;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!prefab || arena < 1 || arena > Gala.Dni.Length) return "";
        Vector3 p = transform.InverseTransformPoint(gracz);
        float r = promien + 2.5f;
        if (Mathf.Abs(p.y) > 2.5f || p.x * p.x + p.z * p.z > r * r ||
            NaZywo(DateTime.Now, out _, out _)) return "";
        return powtorka == null ? "POWTÓRKA SĘDZIEGO" : "ZAKOŃCZ POWTÓRKĘ";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (Kontekst(gracz).Length == 0) return false;
        if (powtorka != null) { Zakoncz(); return true; }
        powtorka = Plan.Ostatnia(arena, DateTime.Now);
        if (powtorka == null) return false;
        odPowtorki = Time.unscaledTimeAsDouble;
        sprawdz = 0;
        return true;
    }

    void Update()
    {
        double zegar = Time.unscaledTimeAsDouble;
        if (zegar < sprawdz) return;
        sprawdz = zegar + .25;
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz || !prefab) { Zakoncz(); return; }
        Vector3 p = transform.InverseTransformPoint(gracz.transform.position);
        if (Mathf.Abs(p.y) > 15f || p.sqrMagnitude > 42f * 42f) { Zakoncz(); return; }

        if (NaZywo(DateTime.Now, out var karta, out double t))
        {
            if (powtorka != null) Zakoncz();
        }
        else if (powtorka != null)
        {
            karta = powtorka;
            t = karta.walki[Gala.Walk - 1].start - Plan.Zapowiedz + zegar - odPowtorki;
        }
        else { Zakoncz(); return; }

        sprawdz = 0;
        var w = Plan.NaMacie(karta, t);
        if (w == null)
        {
            if (t >= karta.Koniec + Plan.PoWalce) Zakoncz();
            return;
        }
        if (!sedzia)
        {
            sedzia = Instantiate(prefab, transform, false);
            sedzia.transform.localPosition = Vector3.back * (.57f * promien);
            sedzia.Koniec += Spoczynek;
            var glos = sedzia.GetComponent<AudioSource>();
            glos.spatialBlend = 1f;
            glos.rolloffMode = AudioRolloffMode.Linear;
            float skala = Mathf.Abs(transform.lossyScale.x);
            glos.maxDistance = 42f * skala;
            glos.minDistance = 4f * skala;
        }

        string gest = Plan.Gest(arena, w, t, out double od);
        if (walka != w || odGestu != od)
        {
            walka = w;
            odGestu = od;
            sedzia.Odtworz(gest, t - od);
            string opis = w.a.Krotko + " · " + w.b.Krotko;
            if (gest == "First") opis = "CZERWONY · " + w.a.Krotko;
            if (gest == "Second") opis = "NIEBIESKI · " + w.b.Krotko;
            if (gest == "Red" || gest == "Blue" || gest == "Winner")
                opis = (w.wynik.zwyciezca == 0 ? "CZERWONY · " + w.a.Krotko : "NIEBIESKI · " + w.b.Krotko)
                    + " · " + Gala.Metody[w.wynik.metoda];
            podpis = (powtorka == null ? "A" + arena : "POWTÓRKA") + "  |  " + opis;
            odswiez = 0;
        }
        if (zegar >= odswiez)
        {
            BraxChampionsGry.Ustaw(podpis);
            odswiez = zegar + .25;
        }
    }
}
