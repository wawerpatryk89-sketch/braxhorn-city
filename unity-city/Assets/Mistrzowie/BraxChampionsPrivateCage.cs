using UnityEngine;

// Coupled to the original curved door, in nominal cage coordinates (+Z is the entrance).
public sealed class BraxChampionsPrivateCage : MonoBehaviour, IBraxInterakcja
{
    public Transform zawias;
    public Quaternion zamknieta;
    const float Kat = 92f, Czas = 1.4f;
    float otwarcie, cel;
    bool wejscie, zablokowana;

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable() => BraxInterakcje.Usun(this);
    float Strona => Mathf.Sign(transform.InverseTransformPoint(zawias.position).x);

    void Ustaw(float postep)
    {
        otwarcie = Mathf.Clamp01(postep);
        zawias.localRotation = zamknieta * Quaternion.AngleAxis(
            Strona * Kat * Mathf.SmoothStep(0f, 1f, otwarcie), Vector3.up);
    }

    public void Przygotuj(bool pokaz)
    {
        wejscie = pokaz;
        zablokowana = false;
        cel = pokaz ? 1f : 0f;
        if (zawias) Ustaw(cel);
    }

    // The actor takes hold of the inside pull handle at 4.50 s and releases it at 5.90 s.
    // Sample both against the same clock, including any pause caused by the visitor.
    public bool Krok(float czas, Vector3 gracz)
    {
        Vector3 p = transform.InverseTransformPoint(gracz);
        if (p.y > -1.8f && p.y < 2.7f && Mathf.Abs(p.x) < .67f &&
            p.z > -.85f && p.z < (czas < 2.5f ? 2.24f : 1.58f))
        {
            if (!zablokowana) BraxChampionsGry.Pokaz("ZOSTAW MIEJSCE PRZED KLATKĄ", 2f);
            zablokowana = true;
            return false;
        }
        zablokowana = false;
        Ustaw(1f - (czas - 4.5f) / Czas);
        return true;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!zawias || wejscie || BraxChampionsStanowisko.Aktywne) return "";
        Vector3 p = transform.InverseTransformPoint(gracz);
        if (p.y < -.45f || p.y > 2.3f) return "";
        var odKlamki = new Vector2(p.x + Strona * .29f, p.z - .76f);
        if (odKlamki.sqrMagnitude > 1.12f * 1.12f || p.z < -.1f) return "";
        return cel > .5f ? "KLATKA · ZAMKNIJ" : "KLATKA · OTWÓRZ";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (Kontekst(gracz).Length == 0) return false;
        cel = 1f - cel;
        return true;
    }

    bool NaTorze(Vector3 gracz, float krok)
    {
        Vector3 p = transform.InverseTransformPoint(gracz);
        if (p.y < -1.8f || p.y > 2.7f) return false;
        Vector3 os = transform.InverseTransformPoint(zawias.position);
        Vector3 q = Quaternion.AngleAxis(-Strona * Kat * Mathf.SmoothStep(0f, 1f, krok), Vector3.up) * (p - os);
        float x = -Strona * q.x, u = Mathf.Clamp01(x / .67246f);
        // The panel bows by 78 mm at the centre, between the two end posts.
        return new Vector2(x - .67246f * u, q.z - .312f * u * (1f - u)).sqrMagnitude < .34f * .34f;
    }

    void Update()
    {
        if (wejscie || !zawias || cel == otwarcie) return;
        float krok = Mathf.MoveTowards(otwarcie, cel, Mathf.Min(.045f, Time.deltaTime / Czas));
        var gracz = BraxChampionsGry.Gracz;
        if (gracz && NaTorze(gracz.transform.position, krok))
        {
            if (!zablokowana) BraxChampionsGry.Pokaz("ODSUŃ SIĘ OD DRZWI KLATKI", 2f);
            zablokowana = true;
            return;
        }
        zablokowana = false;
        Ustaw(krok);
    }
}
