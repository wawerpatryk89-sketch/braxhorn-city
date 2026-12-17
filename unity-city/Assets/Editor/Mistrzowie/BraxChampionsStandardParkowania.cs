using System;

// Jednostka jest dowolna, ale wszystkie argumenty jednego pomiaru muszą używać tej samej.
// Dla linii podaj jej oś i pełną grubość. Dla krawężnika podaj lico od strony auta i grubość 0.
// Szerokość auta obejmuje obrys po obu stronach. Długość i tor skrętu sprawdza się oddzielnie.
public static class BraxChampionsStandardParkowania
{
    public const float Mnoznik = 1.5f;
    public const float SzerokoscFlotyUnity = 3.29f; // najszersza ze sprawdzonych obwiedni, bus SPKP
    public static float Minimum(float auto)
    {
        if (!(auto > 0f) || auto > float.MaxValue / Mnoznik) throw new ArgumentOutOfRangeException(nameof(auto));
        return auto * Mnoznik;
    }

    public static float Swiatlo(float a, float liniaA, float b, float liniaB)
    {
        if (!(b > a) || !(liniaA >= 0) || !(liniaB >= 0) || float.IsInfinity(b - a)
            || float.IsInfinity(liniaA) || float.IsInfinity(liniaB))
            throw new ArgumentException("Błędne granice stanowiska");
        return b - a - (liniaA * .5f + liniaB * .5f);
    }

    public static bool Pasuje(float a, float liniaA, float b, float liniaB, float auto)
        => Swiatlo(a, liniaA, b, liniaB) + .00001f >= Minimum(auto);

    // a i b oznaczają osie skrajnych linii lub lica krawężników, po odjęciu przejść i wyjazdów.
    // Zwraca maksymalną liczbę stanowisk w jednym ciągłym odcinku. Nie rozszerza obrysu parkingu.
    public static int Pojemnosc(float a, float liniaA, float b, float liniaB, float rozdzielacz, float auto)
    {
        if (!(rozdzielacz >= 0) || float.IsInfinity(rozdzielacz)) throw new ArgumentOutOfRangeException(nameof(rozdzielacz));
        float dostepne = Swiatlo(a, liniaA, b, liniaB);
        double ile = Math.Floor(((double)dostepne + rozdzielacz + .00001) / ((double)Minimum(auto) + rozdzielacz));
        if (ile > int.MaxValue) throw new OverflowException("Liczba miejsc wykracza poza zakres int");
        return ile < 1 ? 0 : (int)ile;
    }
}
