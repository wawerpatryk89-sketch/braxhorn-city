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
// Every sound is 3D at its machine / table (heard to Zasieg), short loops only while their game runs.
// 7.12 (owner 23:39 "w kasynie nie ma dźwięków żadnych, nie ma dźwięków, w lotto nie ma dźwięków"): on the phone none of it
// was heard. What was wrong in the making, and is put right here:
//  - a casino was silent until one played: no sound of the hall at all. Now the hall has its sound (P.Sala: the far bells
//    and the chips of a casino floor, BraxChampionsKasynoGwar) and its machines call (D.Atrakcja);
//  - the sounds fell away as in the open air from 1.2 m, so from the walking camera (4-6 m behind Brax) they were a few
//    hundredths of full volume - on a phone's speaker nothing. Now they are full to Pelna (3 m) and the player's own
//    game is at his ear (BlendSwojej) while he sits at it;
//  - the lottery point made a sound only during the draw's show: now the coupon's crosses, its buttons, the till with its
//    printer, the check of a coupon, the show's opening and every ball's number sound (Ekran: at the ear, not in the room);
//  - every button of a game's panel clicks (D.Klik);
//  - the ear is the scene's AudioListener itself, not whatever camera carries the MainCamera tag.
public static class BraxChampionsKasynoDzwieki
{
    public enum D { Dzwignia, Przycisk, StopMech, StopEkran, Wygrana, WygranaDuza, Licz, Karta, Odkryj, Zetony, KulkaStuk, Kosci, Klapka, KulaLototo, Ryzyko, Przegrana, Bonus, Klik, Skresl, Kasa, Fanfara, Atrakcja, Blad, Terminal, Typ, DrukBet, Skan, Gong, Wieszak }
    public enum P { BebnyMech, BebnyEkran, Kulka, Mieszanie, Zdrapka, Sala, SalonBet, Trybuny, Kolektura }
    const int SR = 22050;
    public const float Zasieg = 24f, Pelna = 3f, PrzyUchu = 7f, BlendSwojej = .3f;
    static readonly Dictionary<D, AudioClip> klipy = new Dictionary<D, AudioClip>();
    static readonly Dictionary<P, AudioClip> petle = new Dictionary<P, AudioClip>();
    static System.Random r = new System.Random(5);
    static readonly string[] NazwyPetli = Array.ConvertAll((P[])Enum.GetValues(typeof(P)), q => "kasyno pętla " + q);

    static float N() => (float)(r.NextDouble() * 2.0 - 1.0);
    static float[] Norm(float[] x, float s) { float m = 1e-5f; foreach (var v in x) m = Mathf.Max(m, Mathf.Abs(v)); for (int i = 0; i < x.Length; i++) x[i] *= s / m; return x; }
    static AudioClip Klip(string n, float[] x)
    {
        var c = AudioClip.Create(n, x.Length, 1, SR, false);
        if (c && c.SetData(x, 0)) return c;
        if (c) UnityEngine.Object.Destroy(c);
        Debug.LogWarning("KASYNO_AUDIO_BRAK_PCM " + n);
        return null;
    }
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
                return Klip("karta odkrycie", Norm(x, .68f));
            case D.Zetony:
            {
                // two to four clay chips put on a stack: short bright clicks with their ring
                x = Bufor(.26f); float t = 0f; int n = 2 + r.Next(3);
                for (int k = 0; k < n; k++) { Trzask(x, t, .002f, .6f); Ping(x, t, 3600f + (float)r.NextDouble() * 1500f, 140f, .7f); Ping(x, t, 7300f, 220f, .25f); t += .03f + (float)r.NextDouble() * .045f; }
                return Klip("żetony", Norm(x, .69f));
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
                return Klip("lototo kula", Norm(x, .77f));
            }
            case D.Ryzyko:
                x = Bufor(.45f); Dzwon(x, 0f, 1318.5f, 1f, 7f); Dzwon(x, .12f, 1975.5f, 1f, 5f);
                return Klip("ryzyko wygrane", Norm(x, .6f));
            case D.Przegrana:
                x = Bufor(.6f);
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR, f = Mathf.Lerp(392f, 196f, t / .6f); x[i] = Mathf.Sin(2f * Mathf.PI * f * t) * (.7f + .3f * Mathf.Sin(t * 2f * Mathf.PI * 9f)) * Mathf.Exp(-t * 3f); }
                return Klip("ryzyko przegrane", Norm(x, .45f));
            case D.Klik:
                // a panel's button under the finger: a soft tick
                x = Bufor(.05f); Ping(x, 0f, 1900f, 140f, .6f); Ping(x, 0f, 950f, 100f, .3f); Trzask(x, 0f, .0015f, .25f);
                return Klip("przycisk panelu", Norm(x, .4f));
            case D.Skresl:
            {
                // the pen crossing a number on the coupon: two short strokes on paper
                x = Bufor(.17f); float lp = 0f, prev = 0f;
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)SR, w = N(); lp += .55f * (w - lp); float hp = lp - prev; prev = lp;
                    float e = (t < .06f ? Mathf.Sin(t / .06f * Mathf.PI) : 0f) + (t > .08f && t < .15f ? Mathf.Sin((t - .08f) / .07f * Mathf.PI) : 0f);
                    x[i] = hp * e;
                }
                return Klip("kupon skreślenie", Norm(x, .45f));
            }
            case D.Kasa:
            {
                // the till: the drawer's clunk, its bell, then the printer running the receipt out and the tear
                x = Bufor(1.55f); Ping(x, 0f, 110f, 14f, .8f); Trzask(x, 0f, .01f, .5f); Ping(x, 0f, 640f, 40f, .25f);
                Dzwon(x, .07f, 2093f, .9f, 5f); Dzwon(x, .07f, 2637f, .5f, 6f);
                for (float t = .5f; t < 1.3f; t += 1f / 210f)
                {
                    float linia = .55f + .45f * Mathf.Sign(Mathf.Sin((t - .5f) * 2f * Mathf.PI * 4.5f));        // the lines of the receipt
                    Trzask(x, t, .0018f, .22f * linia); Ping(x, t, 2350f, 420f, .16f * linia);
                }
                Trzask(x, 1.36f, .07f, .45f);
                return Klip("kasa i drukarka", Norm(x, .7f));
            }
            case D.Terminal:
                x = Bufor(.24f);
                Trzask(x, 0f, .009f, .35f); Ping(x, .014f, 988f, 26f, .55f); Ping(x, .093f, 1318f, 34f, .50f);
                return Klip("BET terminal", Norm(x, .54f));
            case D.Typ:
                x = Bufor(.1f);
                Ping(x, 0f, 1320f, 46f, .58f); Ping(x, 0f, 2640f, 88f, .14f); Trzask(x, 0f, .003f, .13f);
                return Klip("BET wybór kursu", Norm(x, .51f));
            case D.Skan:
                x = Bufor(.20f);
                Ping(x, 0f, 2380f, 35f, .72f); Ping(x, .088f, 2380f, 44f, .64f);
                return Klip("BET skaner", Norm(x, .5f));
            case D.DrukBet:
            {
                // Thermal printer feed, motor harmonics, cutter and the paper springing free.
                x = Bufor(1.16f);
                Trzask(x, 0f, .025f, .66f); Ping(x, 0f, 362f, 37f, .46f);
                for (int j = 0; j < 3; j++)
                {
                    float start = .07f + j * .293f;
                    for (int k = 0; k < 44; k++)
                    {
                        float a = Mathf.Min(1f, Mathf.Min((k + 1) / 5f, (44 - k) / 6f));
                        float t = start + .0054f * k;
                        Trzask(x, t, .004f, a * .25f);
                        Ping(x, t, 740f + j * 18f, 180f, .19f * a); Ping(x, t, 1667f, 240f, .08f * a);
                    }
                }
                Trzask(x, .947f, .023f, .68f); Ping(x, .95f, 445f, 55f, .5f);
                Trzask(x, 1.01f, .138f, .26f);
                return Klip("BET druk kuponu", Norm(x, .76f));
            }
            case D.Gong:
                x = Bufor(1.72f);
                Trzask(x, 0f, .012f, .42f); Ping(x, 0f, 536f, 3.6f, .51f);
                Ping(x, .002f, 823f, 3.1f, .65f); Ping(x, .003f, 831f, 4f, .41f);
                Ping(x, .001f, 1325f, 5.2f, .39f); Ping(x, .004f, 2422f, 8f, .2f);
                return Klip("BET gong z transmisji", Norm(x, .79f));
            case D.Wieszak:
                x = Bufor(.52f);
                Trzask(x, 0f, .38f, .15f); Trzask(x, .14f, .29f, .21f);
                Ping(x, .21f, 1790f, 31f, .21f); Ping(x, .287f, 2520f, 38f, .18f);
                return Klip("szatnia wieszak", Norm(x, .55f));
            case D.Fanfara:
            {
                // the draw's opening on the screens: four notes up (G4 C5 E5 G5) and the chord held, a brass-like tone
                x = Bufor(2.1f); float[] nuty = { 392f, 523.25f, 659.25f, 783.99f }; float[] akord = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)SR, v = 0f;
                    for (int k = 0; k < nuty.Length; k++)
                    {
                        float u = t - k * .16f; if (u < 0f || u > .2f) continue;
                        float ph = 2f * Mathf.PI * nuty[k] * u, e = Mathf.Min(1f, u * 60f) * Mathf.Min(1f, (.2f - u) * 30f);
                        v += e * (Mathf.Sin(ph) + .5f * Mathf.Sin(2f * ph) + .33f * Mathf.Sin(3f * ph) + .2f * Mathf.Sin(4f * ph));
                    }
                    float a = t - .66f;
                    if (a > 0f)
                    {
                        float e = Mathf.Min(1f, a * 40f) * Mathf.Exp(-a * 1.5f) * Mathf.Min(1f, (2.1f - t) * 12f);
                        foreach (var fr in akord) { float ph = 2f * Mathf.PI * fr * a; v += .5f * e * (Mathf.Sin(ph) + .5f * Mathf.Sin(2f * ph) + .33f * Mathf.Sin(3f * ph)); }
                    }
                    x[i] = v;
                }
                return Klip("lototo fanfara", Norm(x, .75f));
            }
            case D.Atrakcja:
            {
                // a machine calling for a player: a quick bell run up and down and its top note
                x = Bufor(1.15f); float[] f = { 1046.5f, 1318.5f, 1568f, 2093f, 1568f, 1318.5f, 2093f };
                for (int k = 0; k < f.Length; k++) Dzwon(x, k * .085f, f[k], k == f.Length - 1 ? 1f : .75f, k == f.Length - 1 ? 4f : 9f);
                return Klip("automat woła", Norm(x, .6f));
            }
            case D.Blad:
                // not allowed (too many numbers, no money): two low notes down
                x = Bufor(.26f);
                for (int i = 0; i < x.Length; i++) { float t = i / (float)SR, fr = t < .12f ? 440f : 330f, ph = 2f * Mathf.PI * fr * t; x[i] = (Mathf.Sin(ph) + .4f * Mathf.Sin(3f * ph)) * Mathf.Min(1f, t * 200f) * Mathf.Min(1f, (.26f - t) * 40f) * (t > .11f && t < .125f ? .2f : 1f); }
                return Klip("nie można", Norm(x, .4f));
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
            case P.SalonBet:
            case P.Trybuny:
            case P.Kolektura:
            {
                // One room bus per venue. Air, filtered diffuse voices, scattered paper or handclaps.
                bool live = p == P.Trybuny, punkt = p == P.Kolektura;
                x = Bufor(6.4f);
                float fast = 0f, slow = 0f, air = 0f;
                for (int i = 0; i < x.Length; i++)
                {
                    float n = N(), t = i / (float)SR;
                    fast += (live ? .37f : .19f) * (n - fast);
                    slow += .057f * (n - slow);
                    air += .022f * (N() - air);
                    float env = .65f + .16f * Mathf.Sin(t * 2.7f) + .11f * Mathf.Sin(t * 4.2f);
                    x[i] = air * .14f + (fast - slow) * env * (live ? .27f : .22f);
                    if (punkt) x[i] += .015f * Mathf.Sin(2f * Mathf.PI * 151f * t);
                }
                if (!punkt)
                    for (int j = 0; j < (live ? 68 : 36); j++)
                    {
                        float t = (float)r.NextDouble() * 5.99f;
                        float f = (live ? 260f : 139f) + 106f * (float)r.NextDouble();
                        for (int h = 1; h <= 5; h++) Ping(x, t, h * f, 13f + h, .072f / (1f + Mathf.Abs(h - 2)));
                    }
                for (int j = 0; j < (live ? 82 : 9); j++)
                {
                    float t = .17f + (float)r.NextDouble() * 5.84f;
                    Trzask(x, t, live ? .022f : .082f, live ? .55f : .19f);
                    if (live)
                    {
                        Ping(x, t, 794f + (float)r.NextDouble() * 230f, 123f, .24f);
                        Trzask(x, t + .048f, .037f, .23f);
                        if (j % 4 == 0) Trzask(x, t + .245f, .032f, .56f);
                    }
                }
                // Several clusters of spectators lift their voices over the applause.
                // Harmonics of each voice, each at its own pitch, with a common rise and fall.
                if (live)
                {
                    var glosy = new System.Random(193);
                    for (int j = 0; j < 48; j++)
                    {
                        int start = (int)((j % 3 * 1.83f + .04f + .58f * glosy.NextDouble()) * SR);
                        int dl = (int)(SR * (.54f + glosy.NextDouble() * .87f));
                        float f = 145f + (float)glosy.NextDouble() * 186f, faza = 0f;
                        for (int i = 0; i < dl; i++)
                        {
                            float a = i / (float)dl;
                            float u = Mathf.Sin(Mathf.PI * a);
                            faza += f * 2f * Mathf.PI / SR * (1f + .19f * u - a * .10f);
                            float ton = .36f * Mathf.Sin(faza) + .66f * Mathf.Sin(faza * 2f)
                                + .35f * Mathf.Sin(faza * 3f) + .15f * Mathf.Sin(faza * 5f);
                            x[start + i] += .11f * u * u * ton;
                        }
                    }
                }
                return Klip(live ? "BET widownia" : punkt ? "LOTOTO kolektura" : "BET sala", Norm(Petla(x, .4f), .62f));
            }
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
                    float obrot = .58f + .42f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f));
                    x[i] = lp * .55f * obrot + (lp2 - lp) * .045f;
                }
                // Brief contacts at the track joint and reflections from the wooden bowl.
                for (int j = 0; j < 6; j++)
                {
                    float t = .08f + j / 3f;
                    Trzask(x, t, .006f, .4f);
                    Ping(x, t, 896f, 115f, .5f); Ping(x, t, 2580f, 145f, .24f);
                    Ping(x, t + .016f, 493f, 82f, .24f);
                    for (int k = 1; k <= 7; k++)
                    {
                        float od = k * .039f;
                        Ping(x, t + od, 1580f + 43f * k, 218f, .12f);
                        Trzask(x, t + od, .003f, .13f);
                    }
                }
                return Klip("ruletka kulka toczy się", Norm(Petla(x, .1f), .41f));
            }
            case P.Mieszanie:
            {
                // the drum's blower and sixty balls knocking in the air stream
                x = Bufor(2.1f); float lp = 0f;
                for (int i = 0; i < x.Length; i++) { lp += .05f * (N() - lp); x[i] = lp * 1.6f; }
                for (int k = 0; k < 130; k++) { float t = (float)r.NextDouble() * 2.0f; Trzask(x, t, .002f, .3f); Ping(x, t, 1500f + (float)r.NextDouble() * 1700f, 140f, .3f + (float)r.NextDouble() * .3f); }
                return Klip("lototo mieszanie", Norm(Petla(x, .1f), .5f));
            }
            case P.Sala:
            {
                // a casino floor heard from inside it: the far machines' bells (a pentatonic scatter, long tails), chips
                // put down at the tables, a coin now and then, the room's air under it - eight seconds, turning round
                x = Bufor(8.4f); float lp = 0f; float[] skala = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f, 1174.7f, 1318.5f, 1568f, 1760f, 2093f };
                for (int i = 0; i < x.Length; i++) { lp += .012f * (N() - lp); x[i] = lp * 1.1f; }
                for (int k = 0; k < 46; k++)
                {
                    float t = (float)r.NextDouble() * 7.6f; float fr = skala[r.Next(skala.Length)]; float a = .10f + (float)r.NextDouble() * .16f;
                    Ping(x, t, fr, 7f, a); Ping(x, t, fr * 2.01f, 11f, a * .4f);
                    if (r.Next(3) == 0) { Ping(x, t + .09f, fr * 1.26f, 8f, a * .8f); Ping(x, t + .18f, fr * 1.5f, 8f, a * .8f); }      // a short run, as a machine paying
                }
                for (int k = 0; k < 26; k++) { float t = (float)r.NextDouble() * 8.2f; Trzask(x, t, .002f, .10f); Ping(x, t, 3400f + (float)r.NextDouble() * 1600f, 150f, .13f); Ping(x, t + .035f, 3900f, 160f, .09f); }
                for (int k = 0; k < 9; k++) { float t = (float)r.NextDouble() * 8.1f; Ping(x, t, 4200f + (float)r.NextDouble() * 1500f, 30f, .07f); }
                return Klip("kasyno sala", Norm(Petla(x, .4f), .62f));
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

    // the ear: the scene's AudioListener (looked for at most once a second while there is none)
    static AudioListener sluch; static float szukajOd = -9f;
    public static Transform Ucho
    {
        get
        {
            if (!sluch || !sluch.isActiveAndEnabled)
            {
                if (Time.unscaledTime >= szukajOd)
                {
                    szukajOd = Time.unscaledTime + 1f;
                    sluch = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
                    if (sluch && !sluch.isActiveAndEnabled)
                        foreach (var a in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                            if (a && a.isActiveAndEnabled) { sluch = a; break; }
                    // Never attach an ear to a TV camera, enable a muted component or create a second listener.
                    if (!sluch)
                    {
                        var g = BraxChampionsGry.Gracz;
                        var widok = g ? g.view : null;
                        if (widok && widok.isActiveAndEnabled && !widok.GetComponent<AudioListener>())
                        {
                            sluch = widok.gameObject.AddComponent<AudioListener>();
                            Debug.LogWarning("KASYNO_AUDIO_ODTWORZONO_SLUCHACZA " + widok.name);
                        }
                    }
                }
                if (!sluch || !sluch.isActiveAndEnabled) { var kam = Camera.main; return kam ? kam.transform : null; }
            }
            return sluch.transform;
        }
    }
    // In the city the traffic, surf and engines also compete for Android's real voices.
    const int Akcja = 24, Mechanizm = 36, Otoczenie = 52;
    static bool zglosil;
    static ulong zbadane;
    static void Sprawdz(AudioSource s, ulong bit)
    {
        if ((zbadane & bit) != 0) return;
        zbadane |= bit;
        var cfg = AudioSettings.GetConfiguration();
        Debug.Log("KASYNO_AUDIO start=" + s.clip.name + " gra=" + s.isPlaying + " wirtualny=" + s.isVirtual
            + " priorytet=" + s.priority + " efekty=" + BraxUstawienia.Efekty + " wyjscie=" + AudioListener.volume
            + " pauza=" + AudioListener.pause + " Hz=" + cfg.sampleRate + " glosy=" + cfg.numRealVoices
            + " sluchacz=" + (sluch && sluch.isActiveAndEnabled ? sluch.name : "BRAK"));
    }
    static void Zglos(D d, float odl)
    {
        // once a run, in the phone's log: the casino did play a sound, and what the phone's sound was set to then
        if (zglosil) return; zglosil = true;
        Debug.Log("KASYNO_DZWIEK pierwszy=" + d + " odleglosc=" + odl.ToString("0.0") + " glosnosc_sluchacza=" + AudioListener.volume.ToString("0.00") + " pauza=" + AudioListener.pause + " sluchacz=" + (sluch ? sluch.name : "BRAK"));
    }
    static void Zagraj(D d, Vector3 pos, float vol, float ton, float blend, float odl)
    {
        if (BraxUstawienia.Efekty <= 0f || AudioListener.pause || vol <= 0f) return;
        var c = Klip(d); if (!c) return;
        var g = new GameObject("kasyno dźwięk"); g.transform.position = pos;
        var s = g.AddComponent<AudioSource>(); Ustaw(s); s.spatialBlend = blend; s.clip = c; s.volume = vol; s.pitch = ton;
        s.priority = d == D.Atrakcja ? Otoczenie : Akcja;
        s.Play();
        Sprawdz(s, 1UL << (int)d);
        UnityEngine.Object.Destroy(g, c.length / Mathf.Max(.5f, ton) + .1f);
        Zglos(d, odl);
    }

    /// <summary>A sound at pos (3D), heard to Zasieg world units from the ear; the player's own game (he sits at it) at his ear.</summary>
    public static void Graj(D d, Vector3 pos, float vol = 1f, float ton = 1f)
    {
        var ucho = Ucho; if (!ucho) return;
        var gracz = BraxChampionsGry.Gracz;
        if (gracz)
        {
            float r2 = (gracz.transform.position - pos).sqrMagnitude;
            // Close mechanics are tied to the playing character, including at the glass and standing games.
            bool losowanie = d == D.KulaLototo || d == D.Ryzyko;
            float blisko = losowanie ? 16f : PrzyUchu;
            if (r2 < blisko * blisko)
            {
                float od = Mathf.Sqrt(r2);
                float poziom = 1f - .48f * Mathf.Clamp01((od - Pelna) / (blisko - Pelna));
                Zagraj(d, pos, vol * poziom, ton, d == D.Atrakcja ? .45f : .14f, od);
                return;
            }
            if (r2 > Zasieg * Zasieg) return;
        }
        float odl2 = (ucho.position - pos).sqrMagnitude; if (odl2 > Zasieg * Zasieg) return;
        Zagraj(d, pos, vol, ton, odl2 < PrzyUchu * PrzyUchu && BraxChampionsStanowisko.Aktywne ? BlendSwojej : 1f, Mathf.Sqrt(odl2));
    }
    /// <summary>A sound of the screen (a panel's button, the coupon, the till's receipt): at the ear, whatever the camera does.</summary>
    public static void Ekran(D d, float vol = 1f, float ton = 1f)
    {
        var ucho = Ucho; if (!ucho) return;
        Zagraj(d, ucho.position, vol, ton, 0f, 0f);
    }
    static void Ustaw(AudioSource s)
    {
        s.spatialBlend = 1f; s.minDistance = Pelna; s.maxDistance = Zasieg; s.rolloffMode = AudioRolloffMode.Custom;
        s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Krzywa());
        s.dopplerLevel = 0f; s.priority = Mechanizm; s.playOnAwake = false;
    }
    // full to Pelna, then the logarithmic fall of a real sound (Pelna / distance) that reaches silence at Zasieg: Unity's own
    // logarithmic one keeps its last level for ever, so the lottery drum would be heard faintly from the other end of the city
    static AnimationCurve krzywa;
    static float Glosnosc(float x) { float d = Mathf.Max(x * Zasieg, Pelna); return Mathf.Min(1f, Pelna / d) * (1f - x * x); }
    static AnimationCurve Krzywa()
    {
        if (krzywa != null) return krzywa;
        float k0 = Pelna / Zasieg;                                  // where the fall begins
        float[] xs = { 0f, k0, k0 * 1.4f, k0 * 2f, k0 * 3f, .5f, .65f, .8f, .9f, 1f };
        var k = new Keyframe[xs.Length];
        for (int i = 0; i < xs.Length; i++)
        {
            float a = Mathf.Max(0f, xs[i] - .005f), b = Mathf.Min(1f, xs[i] + .005f), nach = (Glosnosc(b) - Glosnosc(a)) / (b - a);
            k[i] = new Keyframe(xs[i], Glosnosc(xs[i]), nach, nach);
        }
        return krzywa = new AnimationCurve(k);
    }

    static readonly float[] ponow = new float[NazwyPetli.Length];
    static bool Podepnij(AudioSource s, P p)
    {
        if (!s) return false;
        if (s.clip) return true;
        int i = (int)p;
        if (Time.unscaledTime < ponow[i]) return false;
        s.clip = Klip(p);
        if (s.clip) return true;
        ponow[i] = Time.unscaledTime + 1f;
        return false;
    }

    /// <summary>A loop at host: on (started, or kept) / off (stopped); one source per host and kind.</summary>
    public static void Petla(Transform host, P p, bool wlacz, float vol = 1f, float ton = 1f)
    {
        if (!host) return;
        string nazwa = NazwyPetli[(int)p];                     // called every frame by the games: no new string each time
        var t = host.Find(nazwa);
        if (!wlacz || vol <= 0f || BraxUstawienia.Efekty <= 0f) { if (t) { var z = t.GetComponent<AudioSource>(); if (z && z.isPlaying) z.Stop(); } return; }
        AudioSource s;
        if (!t)
        {
            var g = new GameObject(nazwa); g.transform.SetParent(host, false);
            s = g.AddComponent<AudioSource>(); Ustaw(s); s.loop = true;
        }
        else s = t.GetComponent<AudioSource>();
        if (!Podepnij(s, p)) return;
        s.volume = vol; s.pitch = ton;
        // the player's own machine / table while he sits at it: at his ear
        var ucho = Ucho;
        s.spatialBlend = ucho && (ucho.position - host.position).sqrMagnitude < PrzyUchu * PrzyUchu ? BlendSwojej : 1f;
        var gracz = BraxChampionsGry.Gracz;
        if (p == P.Zdrapka) s.spatialBlend = 0f;
        else if (gracz)
        {
            float od = (gracz.transform.position - host.position).magnitude;
            float r = p == P.Mieszanie ? 16f : PrzyUchu;
            if (od < r)
            {
                s.spatialBlend = .16f;
                s.volume *= 1f - .52f * Mathf.Clamp01((od - Pelna) / (r - Pelna));
            }
            else s.spatialBlend = 1f;
        }
        if (!s.isPlaying && !AudioListener.pause) { s.Play(); Sprawdz(s, 1UL << (32 + (int)p)); }
    }

    /// <summary>The sound of a place round the listener (the casino's hall): a loop at the ear, vol 0 = stopped.</summary>
    public static void Tlo(Transform host, P p, float vol)
    {
        if (!host) return;
        string nazwa = NazwyPetli[(int)p];
        var t = host.Find(nazwa);
        if (vol <= 0f || BraxUstawienia.Efekty <= 0f) { if (t) { var z = t.GetComponent<AudioSource>(); if (z && z.isPlaying) z.Stop(); } return; }
        AudioSource s;
        if (!t)
        {
            var g = new GameObject(nazwa); g.transform.SetParent(host, false);
            s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.priority = Otoczenie; s.loop = true;
        }
        else s = t.GetComponent<AudioSource>();
        if (!Podepnij(s, p)) return;
        s.volume = vol;
        if (!s.isPlaying && !AudioListener.pause && Ucho) { s.Play(); Sprawdz(s, 1UL << (32 + (int)p)); }
    }
}
