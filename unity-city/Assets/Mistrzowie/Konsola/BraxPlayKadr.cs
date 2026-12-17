using System;

// Promienie do narożników ramki w układzie optycznym kamery. Granice UI podajemy
// jako część ekranu, z początkiem u góry. Nie zakładamy symetrii widoku z fotela.
internal struct BraxPlayKadr
{
    float bok, gora, dol;

    public void Dodaj(float x, float y, float z)
    {
        if (z <= .001f) return;
        bok = Math.Max(bok, Math.Abs(x) / z);
        gora = Math.Max(gora, y / z);
        dol = Math.Max(dol, -y / z);
    }

    float Dopasuj(float aspekt, float margines, float nad, float pod)
    {
        float tx = bok / (aspekt * Math.Max(.05f, 1f - 2f * margines));
        float ty = Math.Max(gora / Math.Max(.05f, 1f - 2f * nad),
                            dol / Math.Max(.05f, 1f - 2f * pod));
        return Math.Max(tx, ty);
    }

    public float Tangens(float aspekt, float bokUI, float goraUI, float dolUI,
                          float sx, float sy, bool gra, bool komunikat)
    {
        float nad = goraUI + .04f * sy;
        float zBoku = bokUI + .06f * sx;
        if (!gra)
            return Dopasuj(aspekt, zBoku, nad, dolUI + (komunikat ? .31f : .245f) * sy);

        // TV mieści się między krzyżakiem i ABXY albo w całości ponad nimi.
        // 0,36 obejmuje promień krzyżaka, margines i odstęp od ramki.
        float pomiedzy = Dopasuj(aspekt, bokUI + .36f * sx, nad, dolUI + .235f * sy);
        float powyzej = Dopasuj(aspekt, zBoku, nad, dolUI + .36f * sy);
        return Math.Min(pomiedzy, powyzej);
    }

    // Obrys po obrocie, w jednostkach sceny. Najdalszy górny narożnik
    // zostaje pod TV nawet przy zmianie FOV. Nie skalujemy modelu.
    public static void Pad(float tan, float aspekt, float near, float skala,
                           float ex, float ey, float ez, out float z, out float y)
    {
        z = ez + Math.Max(near + .025f * skala, Math.Max(ey / (.30f * tan), ex / (.32f * tan * aspekt)));
        z = Math.Max(z, .34f * skala);
        y = -.63f * tan * (z + ez) - ey;
    }
}
