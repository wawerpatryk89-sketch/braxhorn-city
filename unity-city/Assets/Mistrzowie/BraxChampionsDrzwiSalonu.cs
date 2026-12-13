using System;
using UnityEngine;

public sealed class BraxChampionsDrzwiSalonu : MonoBehaviour, IBraxInterakcja
{
    [Serializable]
    public struct Skrzydlo
    {
        public Transform zawias;
        public Quaternion zamkniete;
        public bool lewe;
        public bool kierowcy;
    }

    [Serializable]
    public class Kanal
    {
        public Transform cel;
        public bool pozycja, drzwi, pokrywa;
        public Vector4[] klatki;
        public void Ustaw(float t)
        {
            if (!cel || klatki == null || klatki.Length == 0) return;
            float f = Mathf.Clamp01(t) * (klatki.Length - 1);
            int a = Mathf.FloorToInt(f);
            var v = Vector4.Lerp(klatki[a], klatki[Mathf.Min(a + 1, klatki.Length - 1)], f - a);
            if (pozycja) cel.localPosition = new Vector3(v.x, v.y, v.z);
            else cel.localRotation = new Quaternion(v.x, v.y, v.z, v.w).normalized;
        }
    }
    public Kanal[] kanaly = Array.Empty<Kanal>();
    public Transform pokrywa, silnik;
    public bool tylnySilnik, pokazSilnik;
    float otwarcie;
    public void UstawKierowcy(float t)
    {
        var zawias = ZawiasKierowcy;
        foreach (var k in kanaly) if (k.cel == zawias) k.Ustaw(t);
    }

    public Skrzydlo[] skrzydla = Array.Empty<Skrzydlo>();
    public bool interakcjaNaEkspozycji;
    public Vector3 przyKlamce;
    public float skala = 1f;
    float kat;
    public bool Dostepne => skrzydla.Length > 0;
    public bool Otwarte { get; private set; }
    public Transform ZawiasKierowcy
    {
        get
        {
            foreach (var s in skrzydla)
                if (s.kierowcy && s.zawias) return s.zawias;
            return null;
        }
    }

    public void Ustaw(bool otworz) { Otwarte = otworz && Dostepne; }

    public void ZamknijNatychmiast()
    {
        Otwarte = pokazSilnik = false; otwarcie = 0f;
        kat = 0f;
        Obroc();
    }

    void OnEnable()
    {
        if (interakcjaNaEkspozycji) BraxInterakcje.Dodaj(this);
    }

    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        ZamknijNatychmiast();
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!interakcjaNaEkspozycji || !Dostepne) return "";
        Vector3 d = transform.InverseTransformPoint(gracz) - przyKlamce;
        if (Mathf.Abs(d.y) > 1.8f * skala) return "";
        d.y = 0f;
        if (d.sqrMagnitude > .52f * .52f * skala * skala) return "";
        return Otwarte ? "ZAMKNIJ DRZWI" : "OTWÓRZ DRZWI";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (string.IsNullOrEmpty(Kontekst(gracz))) return false;
        Ustaw(!Otwarte);
        return true;
    }

    void Update()
    {
        float cel = Otwarte ? 65f : 0f;
        float celMaski = pokazSilnik ? 1f : 0f;
        if (kat == cel && otwarcie == celMaski) return;
        otwarcie = Mathf.MoveTowards(otwarcie, celMaski, 1.3f * Time.unscaledDeltaTime);
        kat = Mathf.MoveTowards(kat, cel, 135f * Time.unscaledDeltaTime);
        Obroc();
    }

    void Obroc()
    {
        if (kanaly.Length > 0)
        {
            foreach (var k in kanaly) k.Ustaw(k.pokrywa ? otwarcie : k.drzwi ? kat / 65f : Mathf.Max(otwarcie, kat / 65f));
            return;
        }
        foreach (var s in skrzydla)
            if (s.zawias) s.zawias.localRotation = s.zamkniete * Quaternion.AngleAxis(s.lewe ? kat : -kat, Vector3.up);
    }
}
