using System.Collections.Generic;
using UnityEngine;

// THE CASINO HALL'S SOUND (owner 7.12.2026 23:39: "w kasynie nie ma dźwięków żadnych, nie ma dźwięków"). Until now a casino
// made a sound only when the player himself played a game: walking in, he heard nothing at all. A casino floor is never
// silent, so while the player is among the games - on their floor, within Zasieg of the nearest machine or table - he hears
//  - the hall (BraxChampionsKasynoDzwieki.P.Sala: far bells, chips, a coin; at the ear, rising as he walks in), and
//  - the machines calling: every few seconds one of the machines near him plays its call (D.Atrakcja, from where it stands).
// The games' places are the seats the games registered themselves (BraxChampionsStanowisko): nothing is placed by hand, so
// every casino of the region - also one built later - has its sound. Made by the game itself, like every casino sound
// (no recordings). Lives on the same object as the player's place at a game.
public sealed class BraxChampionsKasynoGwar : MonoBehaviour
{
    public const float Zasieg = 20f, Pelny = 8f, Glosnosc = .34f, PrzyGrze = .55f, Narasta = .35f, CoOd = 2.4f, CoDo = 6.5f, Wola = .30f;
    static readonly float[] Tony = { .75f, .84f, .89f, 1f, 1.12f, 1.19f, 1.33f };      // each machine's call in its own key
    readonly List<Vector3> automaty = new List<Vector3>(), stoly = new List<Vector3>();
    float skan, cel, poziom, nastepna = -1f;
    readonly System.Random los = new System.Random();

    void Update()
    {
        float now = Time.unscaledTime;
        if (now >= skan)
        {
            skan = now + .5f; automaty.Clear(); stoly.Clear(); cel = 0f;
            var g = BraxChampionsGry.Gracz;
            if (g && !g.Martwy)
            {
                var p = g.transform.position;
                BraxChampionsStanowisko.MiejscaGier(p, Zasieg, automaty, stoly);
                float naj = float.PositiveInfinity;
                foreach (var m in automaty) naj = Mathf.Min(naj, Poziomo(m, p));
                foreach (var m in stoly) naj = Mathf.Min(naj, Poziomo(m, p));
                if (!float.IsPositiveInfinity(naj)) cel = Mathf.Clamp01(Mathf.InverseLerp(Zasieg, Pelny, naj)) * Glosnosc;
            }
        }
        // quieter under the player's own game: its sounds are the ones he listens to
        float chce = BraxChampionsStanowisko.Aktywne ? cel * PrzyGrze : cel;
        poziom = Mathf.MoveTowards(poziom, chce, Time.unscaledDeltaTime * Narasta);
        BraxChampionsKasynoDzwieki.Tlo(transform, BraxChampionsKasynoDzwieki.P.Sala, poziom > .004f ? poziom : 0f);
        if (automaty.Count == 0 || cel <= 0f) { nastepna = -1f; return; }
        if (nastepna < 0f) nastepna = now + CoOd * (float)los.NextDouble();
        if (now < nastepna) return;
        nastepna = now + Mathf.Lerp(CoOd, CoDo, (float)los.NextDouble());
        var skad = automaty[los.Next(automaty.Count)] + Vector3.up * 1.2f;
        BraxChampionsKasynoDzwieki.Graj(BraxChampionsKasynoDzwieki.D.Atrakcja, skad, Wola * (BraxChampionsStanowisko.Aktywne ? PrzyGrze : 1f), Tony[los.Next(Tony.Length)]);
    }
    static float Poziomo(Vector3 a, Vector3 b) { a.y = b.y; return Vector3.Distance(a, b); }
    void OnDisable() { poziom = 0f; BraxChampionsKasynoDzwieki.Tlo(transform, BraxChampionsKasynoDzwieki.P.Sala, 0f); }
}
