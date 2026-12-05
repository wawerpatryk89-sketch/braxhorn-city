using System;
using System.Collections.Generic;
using UnityEngine;

// MIASTO MISTRZÓW 5.12 — THE CASINO'S SOUNDS (owner: "automaty i Lotto mógłbyś zrobić jeszcze prawdziwą rozgrywkę i
// kasyno"). Until now every game of the casinos was silent: the reels, the cards, the ball, the dice, the wheel, the draw.
// A real casino is its sounds, so each game has them now - made by the game itself, once, when first needed (no recordings,
// no licences), the way BraxDzwiekiSwiata makes the world's:
//  - the slot machines: the lever's ratchet and its clunk, the SPIN button, the drums' motor and stepping (a loop), the
//    video reels' ticking (a loop), a reel's stop (a drum's thunk, a screen's blip), the wins - a bell arpeggio, a big win's
//    fanfare with the coins, the meter counting up (a tick a step), RYZYKO won / lost, the bonus' chime;
//  - the tables: a card dealt (the swish and the snap), a card turned, the chips put down, the roulette ball running on the
//    track (a loop) and its clicks on the deflectors and the frets, the three dice in the dome, the money wheel's clapper;
//  - the lottery: the drum's air and the balls in it (a loop), a ball out into the chute; a scratch card's scratching (a loop).
// Every sound is 3D at its machine / table (heard to ~18 m), short loops only while their game runs.
public static class BraxChampionsKasynoDzwieki
{
    public enum D { Dzwignia, Przycisk, StopMech, StopEkran, Wygrana, WygranaDuza, Licz, Karta, Odkryj, Zetony, KulkaStuk, Kosci, Klapka, KulaLototo, Ryzyko, Przegrana, Bonus }
    public enum P { BebnyMech, BebnyEkran, Kulka, Mieszanie, Zdrapka }
    const int SR = 22050;
    public const float Zasieg = 18f;
    static readonly Dictionary<D, AudioClip> klipy = new Dictionary<D, AudioClip>();
    static readonly Dictionary<P, AudioClip> petle = new Dictionary<P, AudioClip>();
    static System.Random r = new System.Random(5);
    static readonly string[] NazwyPetli = Array.ConvertAll((P[])Enum.GetValues(typeof(P)), q => "kasyno pętla " + q);

    static float N() => (float)(r.NextDouble() * 2.0 - 1.0);
    static float[] Norm(float[] x, float s) { float m = 1e-5f; foreach (var v in x) m = Mathf.Max(m, Mathf.Abs(v)); for (int i = 0; i < x.Length; i++) x[i] *= s / m; return x; }
    static AudioClip Klip(string n, float[] x) { var c = AudioClip.Create(n, x.Length, 1, SR, false); c.SetData(x, 0); return c; }
    static float[] Bufor(float s) => new float[Mathf.Max(1, (int)(SR * s))];
    // a damped sine at t0 (frequency f, decay k per second, amplitude a)
    static void Ping(float[] x, float t0, float f, float k, float a)
    {
        int i0 = (int)(t0 * SR); if (i0 < 0 || i0 >= x.Length) return;
        int n = Mathf.Min(x.Length - i0, (int)(SR * 6f / Mathf.Max(1f, k)));
        for (int i = 0; i < n; i++) { float t = i / (float)SR; x[i0 + i] += a * Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-k * t); }
    }
    // a click: a short burst of noise (d seconds) at t0
    static void Trzask(float[] x, float t0, float d, float a)
    {
        int i0 = (int)(t0 * SR), n = (int)(d * SR);
        for (int i = 0; i < n && i0 + i < x.Length; i++) if (i0 + i >= 0) x[i0 + i] += a * N() * Mathf.Exp(-5f * i / (float)Mathf.Max(1, n));
    }
    // a bell (a struck tone with its partials)
    static void Dzwon(float[] x, float t0, float f, float a, float k = 4f)
    {
        Ping(x, t0, f, k, a); Ping(x, t0, f * 2.01f, k * 1.6f, a * .45f); Ping(x, t0, f * 3.02f, k * 2.4f, a * .2f); Ping(x, t0, f * 4.2f, k * 3.5f, a * .1f);
    }
    // the end of a loop faded into its start (no click where it turns round)
    static float[] Petla(float[] x, float zakladka)
    {
        int f = (int)(zakladka * SR), n = x.Length - f; if (n <= f) return x;
        var y = new float[n]; Array.Copy(x, y, n);
        for (int i = 0; i < f; i++) { float u = i / (float)f; y[i] = x[i] * u + x[n + i] * (1f - u); }
        return y;
    }

    static AudioClip Zrob(D d)
    {
        float[] x;
        switch (d)
        {
            case D.Dzwignia:
                // the ratchet as the arm goes down (nine teeth, slowing), the clunk at the bottom, the spring's ring as it returns
                x = Bufor(.75f);
                for (int k = 0; k < 9; k++) { float t = .01f + k * (.026f + k * .002f); Trzask(x, t, .004f, .6f); Ping(x, t, 2300f + 120f * k, 90f, .35f); }
                Ping(x, .31f, 72f, 9f, 1f); Trzask(x, .31f, .012f, .5f); Ping(x, .31f, 420f, 25f, .2f);
                for (int i = (int)(.36f * SR); i < x.Length; i++) { float t = i / (float)SR - .36f; x[i] += .18f * Mathf.Sin(2f * Mathf.PI * (170f + 25f * Mathf.Sin(t * 40f)) * t) * Mathf.Exp(-t * 7f); }
                return Klip("automat dźwignia", Norm(x, .8f));
            case D.Przycisk:
                x = Bufor(.09f); Trzask(x, 0f, .002f, .7f); Ping(x, 0f, 1500f, 120f, .5f); Ping(x, .004f, 310f, 60f, .6f);
                return Klip("automat przycisk", Norm(x, .6f));
            case D.StopMech:
                x = Bufor(.28f); Ping(x, 0f, 105f, 18f, 1f); Trzask(x, 0f, .006f, .6f); Ping(x, 0f, 880f, 45f, .25f); Ping(x, .02f, 1960f, 80f, .12f);
                return Klip("automat bęben stop", Norm(x, .75f));
            case D.StopEkran:
                x = Bufor(.12f);
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR, f = Mathf.Lerp(520f, 330f, t / .12f), ph = 2f * Mathf.PI * f * t; x[i] = (Mathf.Sin(ph) + Mathf.Sin(3f * ph) / 3f + Mathf.Sin(5f * ph) / 5f) * Mathf.Exp(-t * 32f); }
                return Klip("automat ekran stop", Norm(x, .5f));
            case D.Wygrana:
            {
                // a bell arpeggio up (C6 E6 G6 C7) and the top note again
                x = Bufor(1.1f); float[] f = { 1046.5f, 1318.5f, 1568f, 2093f, 2093f };
                for (int k = 0; k < f.Length; k++) Dzwon(x, k * .1f, f[k], k == 4 ? .8f : 1f, k == 4 ? 3f : 5f);
                return Klip("automat wygrana", Norm(x, .7f));
            }
            case D.WygranaDuza:
            {
                // the fanfare: two octaves up in eight steps, the major chord held with a tremolo, the coins pouring
                x = Bufor(2.8f); float[] skala = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1568f, 2093f, 2637f };
                for (int k = 0; k < skala.Length; k++) Dzwon(x, k * .065f, skala[k], .9f, 6f);
                float t0 = .55f; float[] akord = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = (int)(t0 * SR); i < x.Length; i++)
                {
                    float t = i / (float)SR - t0, e = Mathf.Min(1f, t * 20f) * Mathf.Exp(-t * .9f) * (.75f + .25f * Mathf.Sin(t * 2f * Mathf.PI * 7f)); float v = 0f;
                    foreach (var f in akord) { float ph = 2f * Mathf.PI * f * t; v += Mathf.Sin(ph) + .3f * Mathf.Sin(2f * ph); }
                    x[i] += .22f * v * e;
                }
                for (int k = 0; k < 70; k++) { float t = .4f + (float)r.NextDouble() * 2.1f; Dzwon(x, t, 2600f + (float)r.NextDouble() * 2600f, .25f, 22f); }
                return Klip("automat duża wygrana", Norm(x, .85f));
            }
            case D.Licz:
                x = Bufor(.045f); Ping(x, 0f, 2640f, 110f, 1f); Ping(x, 0f, 5280f, 160f, .3f);
                return Klip("automat licznik", Norm(x, .35f));
            case D.Karta:
            {
                // the card leaving the shoe: a swish rising and falling (filtered noise), the snap on the felt
                x = Bufor(.16f); float lp = 0f, prev = 0f;
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)SR, w = N(); lp += .35f * (w - lp); float hp = lp - prev; prev = lp;
                    float e = t < .03f ? t / .03f : Mathf.Exp(-(t - .03f) * 28f);
                    x[i] = hp * e * 2.2f;
                }
                Trzask(x, .115f, .004f, .5f); Ping(x, .115f, 900f, 90f, .2f);
                return Klip("karta rozdanie", Norm(x, .55f));
            }
            case D.Odkryj:
                x = Bufor(.07f); Trzask(x, 0f, .02f, .5f); Trzask(x, .045f, .003f, .7f); Ping(x, .045f, 1200f, 120f, .25f);
                return Klip("karta odkrycie", Norm(x, .45f));
            case D.Zetony:
            {
                // two to four clay chips put on a stack: short bright clicks with their ring
                x = Bufor(.26f); float t = 0f; int n = 2 + r.Next(3);
                for (int k = 0; k < n; k++) { Trzask(x, t, .002f, .6f); Ping(x, t, 3600f + (float)r.NextDouble() * 1500f, 140f, .7f); Ping(x, t, 7300f, 220f, .25f); t += .03f + (float)r.NextDouble() * .045f; }
                return Klip("żetony", Norm(x, .55f));
            }
            case D.KulkaStuk:
                x = Bufor(.05f); Trzask(x, 0f, .002f, .8f); Ping(x, 0f, 3100f, 150f, .6f); Ping(x, 0f, 6200f, 230f, .3f);
                return Klip("ruletka kulka stuk", Norm(x, .5f));
            case D.Kosci:
            {
                // three dice jumping in the dome: clicks thinning out, the last two as they settle
                x = Bufor(.8f); float t = 0f;
                for (int k = 0; k < 16; k++) { Trzask(x, t, .002f, .5f); Ping(x, t, 1800f + (float)r.NextDouble() * 1400f, 130f, .55f); t += .015f + k * .006f + (float)r.NextDouble() * .02f; if (t > .72f) break; }
                return Klip("kości", Norm(x, .55f));
            }
            case D.Klapka:
                x = Bufor(.05f); Trzask(x, 0f, .008f, .5f); Ping(x, 0f, 620f, 90f, .6f); Ping(x, 0f, 1700f, 160f, .2f);
                return Klip("koło klapka", Norm(x, .45f));
            case D.KulaLototo:
            {
                // a ball out of the drum into the chute: the knock, then its roll down
                x = Bufor(.7f); Trzask(x, 0f, .003f, .6f); Ping(x, 0f, 1250f, 70f, .7f);
                float lp = 0f;
                for (int i = (int)(.05f * SR); i < x.Length; i++) { float t = i / (float)SR - .05f; lp += .1f * (N() - lp); x[i] += lp * .9f * (.6f + .4f * Mathf.Sin(t * 2f * Mathf.PI * 11f)) * Mathf.Exp(-t * 4f); }
                return Klip("lototo kula", Norm(x, .55f));
            }
            case D.Ryzyko:
                x = Bufor(.45f); Dzwon(x, 0f, 1318.5f, 1f, 7f); Dzwon(x, .12f, 1975.5f, 1f, 5f);
                return Klip("ryzyko wygrane", Norm(x, .6f));
            case D.Przegrana:
                x = Bufor(.6f);
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR, f = Mathf.Lerp(392f, 196f, t / .6f); x[i] = Mathf.Sin(2f * Mathf.PI * f * t) * (.7f + .3f * Mathf.Sin(t * 2f * Mathf.PI * 9f)) * Mathf.Exp(-t * 3f); }
                return Klip("ryzyko przegrane", Norm(x, .45f));
            case D.Bonus:
            {
                x = Bufor(1.8f); float[] f = { 1568f, 2093f, 2637f, 3136f };
                for (int k = 0; k < 12; k++) Dzwon(x, k * .11f, f[k % 4] * (k >= 8 ? 1.5f : 1f), .8f, 6f);
                return Klip("darmowe spiny", Norm(x, .75f));
            }
        }
        return null;
    }

    static AudioClip ZrobPetle(P p)
    {
        float[] x;
        switch (p)
        {
            case P.BebnyMech:
            {
                // the reels' motor and the stepping of the drums (each stop passing the window: a tick)
                x = Bufor(1.25f); float lp = 0f;
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; lp += .02f * (N() - lp); x[i] = .35f * Mathf.Sin(2f * Mathf.PI * 100f * t) + .18f * Mathf.Sin(2f * Mathf.PI * 200f * t) + lp * 2f; }
                for (float t = 0f; t < 1.2f; t += 1f / 18f) { Trzask(x, t, .003f, .5f); Ping(x, t, 1500f, 160f, .3f); }
                return Klip("automat bębny", Norm(Petla(x, .05f), .45f));
            }
            case P.BebnyEkran:
            {
                x = Bufor(.7f);
                for (float t = 0f; t < .69f; t += 1f / 16f) Ping(x, t, 1180f, 90f, .5f);
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR; x[i] += .06f * Mathf.Sin(2f * Mathf.PI * 262f * t) * (.5f + .5f * Mathf.Sin(2f * Mathf.PI * 4f * t)); }
                return Klip("automat ekran bębny", Norm(Petla(x, .05f), .35f));
            }
            case P.Kulka:
            {
                // the ball on the bowl's track: a rumble beating with its turns, a hiss on top
                x = Bufor(2.1f); float lp = 0f, lp2 = 0f;
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)SR, w = N(); lp += .08f * (w - lp); lp2 += .6f * (w - lp2);
                    x[i] = lp * 2.2f * (.55f + .45f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f))) + (lp2 - lp) * .25f;
                }
                return Klip("ruletka kulka toczy się", Norm(Petla(x, .1f), .5f));
            }
            case P.Mieszanie:
            {
                // the drum's blower and sixty balls knocking in the air stream
                x = Bufor(2.1f); float lp = 0f;
                for (int i = 0; i < x.Length; i++) { lp += .05f * (N() - lp); x[i] = lp * 1.6f; }
                for (int k = 0; k < 130; k++) { float t = (float)r.NextDouble() * 2.0f; Trzask(x, t, .002f, .3f); Ping(x, t, 1500f + (float)r.NextDouble() * 1700f, 140f, .3f + (float)r.NextDouble() * .3f); }
                return Klip("lototo mieszanie", Norm(Petla(x, .1f), .5f));
            }
            case P.Zdrapka:
            {
                x = Bufor(.55f); float lp = 0f, prev = 0f;
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)SR, w = N(); lp += .5f * (w - lp); float hp = lp - prev; prev = lp;
                    x[i] = hp * (.5f + .5f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f * 14f + Mathf.Sin(t * 37f))));
                }
                return Klip("zdrapka", Norm(Petla(x, .05f), .45f));
            }
        }
        return null;
    }

    static AudioClip Klip(D d) { if (!klipy.TryGetValue(d, out var c) || !c) { c = Zrob(d); klipy[d] = c; } return c; }
    static AudioClip Klip(P p) { if (!petle.TryGetValue(p, out var c) || !c) { c = ZrobPetle(p); petle[p] = c; } return c; }

    /// <summary>A sound at pos (3D), heard to Zasieg world units from the camera.</summary>
    public static void Graj(D d, Vector3 pos, float vol = 1f, float ton = 1f)
    {
        var kam = Camera.main; if (!kam || (kam.transform.position - pos).sqrMagnitude > Zasieg * Zasieg) return;
        var c = Klip(d); if (!c) return;
        var g = new GameObject("kasyno dźwięk"); g.transform.position = pos;
        var s = g.AddComponent<AudioSource>(); Ustaw(s); s.clip = c; s.volume = vol; s.pitch = ton; s.Play();
        UnityEngine.Object.Destroy(g, c.length / Mathf.Max(.5f, ton) + .1f);
    }
    static void Ustaw(AudioSource s)
    {
        s.spatialBlend = 1f; s.minDistance = 1.2f; s.maxDistance = Zasieg; s.rolloffMode = AudioRolloffMode.Custom;
        s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Krzywa());
        s.dopplerLevel = 0f; s.priority = 140; s.playOnAwake = false;
    }
    // the logarithmic fall of a real sound (1.2 m / distance) that reaches silence at Zasieg: Unity's own logarithmic one keeps
    // its last level for ever, so the lottery drum would be heard faintly from the other end of the city
    static AnimationCurve krzywa;
    static float Glosnosc(float x) { float d = Mathf.Max(x * Zasieg, 1.2f); return Mathf.Min(1f, 1.2f / d) * (1f - x * x); }
    static AnimationCurve Krzywa()
    {
        if (krzywa != null) return krzywa;
        float[] xs = { 0f, .0667f, .1f, .15f, .2f, .3f, .4f, .5f, .65f, .8f, .9f, 1f };
        var k = new Keyframe[xs.Length];
        for (int i = 0; i < xs.Length; i++)
        {
            float a = Mathf.Max(0f, xs[i] - .005f), b = Mathf.Min(1f, xs[i] + .005f), nach = (Glosnosc(b) - Glosnosc(a)) / (b - a);
            k[i] = new Keyframe(xs[i], Glosnosc(xs[i]), nach, nach);
        }
        return krzywa = new AnimationCurve(k);
    }

    /// <summary>A loop at host: on (started, or kept) / off (stopped); one source per host and kind.</summary>
    public static void Petla(Transform host, P p, bool wlacz, float vol = 1f, float ton = 1f)
    {
        if (!host) return;
        string nazwa = NazwyPetli[(int)p];                     // called every frame by the games: no new string each time
        var t = host.Find(nazwa);
        if (!wlacz) { if (t) { var z = t.GetComponent<AudioSource>(); if (z && z.isPlaying) z.Stop(); } return; }
        AudioSource s;
        if (!t)
        {
            var g = new GameObject(nazwa); g.transform.SetParent(host, false);
            s = g.AddComponent<AudioSource>(); Ustaw(s); s.loop = true; s.clip = Klip(p);
        }
        else s = t.GetComponent<AudioSource>();
        if (!s) return;
        s.volume = vol; s.pitch = ton;
        if (!s.isPlaying) s.Play();
    }
}
