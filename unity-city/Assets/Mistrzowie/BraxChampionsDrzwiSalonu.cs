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
        Otwarte = false;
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
        if (kat == cel) return;
        kat = Mathf.MoveTowards(kat, cel, 135f * Time.unscaledDeltaTime);
        Obroc();
    }

    void Obroc()
    {
        foreach (var s in skrzydla)
            if (s.zawias) s.zawias.localRotation = s.zamkniete * Quaternion.AngleAxis(s.lewe ? kat : -kat, Vector3.up);
    }
}
