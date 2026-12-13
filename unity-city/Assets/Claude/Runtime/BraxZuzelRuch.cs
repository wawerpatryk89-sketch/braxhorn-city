using UnityEngine;

// Animacja torowa R1. Osie Unity +Z do przodu, +X w prawo. Sygnały fizyki są
// odczytywane po ruchu motocykla. Nie zmieniają przyczepności, kursu ani czasu biegu.
// Fazy startu, wejścia i wyjścia z łuku wg PZM, Metodyka szkolenia, 5.3.2–5.3.6.
// Wartości są parametrami animacji Braxa, odległości w metrach przed skalą gry.
internal struct BraxZuzelRuch
{
    internal float start, prosta, wejscie, luk, szczyt, stopa, podparcie;
    internal float gaz, obciazenie, krok, cofanie, skrzyzowanie;
    internal float przesun, unies, pochylenie, lokcie, wzrok;

    static float Pas(float od, float do_, float x)
    {
        float t = Mathf.Clamp01((x - od) / (do_ - od));
        return t * t * (3f - 2f * t);
    }

    static float Filtr(float x, float cel, float k, float dt)
    {
        return x + (cel - x) * (1f - Mathf.Exp(-k * dt));
    }

    internal void Reset()
    {
        this = default;
        podparcie = 1f;
        pochylenie = 36f;
        unies = .055f;
        przesun = .015f;
    }

    internal void Krok(float dt, float v, float obrot, float przechyl, float slizg,
                       float manetka, float przyspieszenie, float wierzcholek, bool tasma)
    {
        if (dt <= 0f) return;
        dt = Mathf.Min(.12f, dt);
        // Pod taśmą obie nogi z przodu. Po starcie druga wraca na hak wcześniej.
        // Powrót bez zatrzaskiwania pozy nawet gdy zawodnik jeszcze stoi po starcie.
        float predkosc = Mathf.Max(0f, v);
        float wolno = 1f - Pas(.35f, 4.3f, predkosc);
        float gotowy = tasma ? 1f : 0f;
        start = Filtr(start, gotowy, gotowy > start ? 9f : 6f, dt);
        podparcie = Filtr(podparcie, wolno, 17f, dt);
        prosta = Filtr(prosta, Pas(2f, 20f, predkosc), 10f, dt);
        gaz = Filtr(gaz, Mathf.Clamp01(manetka), 10f, dt);
        obciazenie = Filtr(obciazenie, Mathf.Clamp(przyspieszenie / 10.5f, -1f, 1f), 8f, dt);
        cofanie = Filtr(cofanie, Pas(.05f, .55f, -v), 13f, dt);
        krok = Mathf.Repeat(krok + Mathf.Max(0f, -v) * dt / .90f, 1f);

        // Lewy łuk ma ujemny obrót i ślizg, dodatni przechył. Przednie koło
        // bywa wtedy skierowane w prawo. Nie wyprowadzamy pozy ze znaku kierownicy.
        float ruch = Pas(2.5f, 8.5f, predkosc);
        float zamiar = Pas(5f, 30f, -obrot) * ruch;
        float bok = Mathf.Max(Pas(3f, 17f, -slizg), Pas(9f, 39f, przechyl)) * ruch;
        wejscie = Filtr(wejscie, zamiar, 14f, dt);
        luk = Filtr(luk, bok, bok > luk ? 11f : 7f, dt);
        szczyt = Filtr(szczyt, Mathf.Clamp01(wierzcholek) * bok, 12f, dt);
        float celStopy = Mathf.Max(zamiar, bok);
        stopa = Filtr(stopa, celStopy, celStopy > stopa ? 16f : 8f, dt);
        // Zawodnik podnosi podeszwę przy powrocie na podnóżek.
        skrzyzowanie = 4f * stopa * (1f - stopa);

        float atak = Mathf.Max(wejscie, luk);
        float balans = Mathf.Max(start, atak);
        przesun = .015f - .055f * prosta + .185f * balans - .038f * szczyt + .022f * obciazenie;
        unies = .055f + .016f * prosta + .041f * atak - .018f * szczyt - .012f * start;
        pochylenie = 36f + 13f * prosta + 7f * gaz + 25f * start - 10f * luk + 4f * obciazenie;
        pochylenie = Mathf.Clamp(pochylenie, 32f, 66f);
        lokcie = Mathf.Max(start, .54f * atak);
        wzrok = -slizg - 13f * atak + 5f * szczyt;
    }
}
