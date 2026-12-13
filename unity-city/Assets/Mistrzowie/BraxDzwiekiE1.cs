using UnityEngine;

// E1 plays only the current player's actions. The camera follows the ball, so distance from
// the player's body must not attenuate the pins. Ordinary 2D sources obey the listener's
// master volume and pause. Each owner keeps at most four transients and one rolling sound.
internal sealed class BraxDzwiekiE1
{
    internal enum D
    {
        Tor, Rynna, Sukno, Opad, KulaKregiel, Kregle, Upadek, Metal, Maszyna, Strike, Spare,
        Kij, Bile, Banda, Luza, Faul, Wygrana, Automat, Cymbergaj, VR, Chwytak
    }
    const int Hz = 22050, Glosy = 4;
    readonly AudioClip[] klipy = new AudioClip[(int)D.Chwytak + 1];
    readonly float[] od = new float[(int)D.Chwytak + 1];
    readonly AudioSource[] glosy = new AudioSource[Glosy];
    AudioSource toczenie;
    int nastepny;

    static AudioSource Zrodlo(MonoBehaviour gra)
    {
        var s = gra.gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.priority = 60;
        return s;
    }

    // Use the closing speed normal to the contact, not the speed along the rail.
    internal static float Sila(Collision c)
    {
        if (c == null || c.contactCount == 0) return 0f;
        float v = Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal));
        return v < .12f ? 0f : Mathf.Lerp(.23f, 1f, Mathf.Sqrt(Mathf.Clamp01(v / 6f)));
    }

    internal void Graj(MonoBehaviour gra, D d, float sila = 1f)
    {
        if (!(sila > 0f) || !gra.isActiveAndEnabled || AudioListener.pause || AudioListener.volume <= 0f) return;
        int i = (int)d;
        if (Time.time < od[i]) return;
        od[i] = Time.time + (d == D.Bile || d == D.Kregle ? .032f : d == D.Upadek ? .065f : .05f);
        // Choose an idle voice first. A break may involve many balls in the same simulation step.
        int j = nastepny;
        for (int n = 0; n < Glosy; n++)
        {
            int k = (nastepny + n) % Glosy;
            if (!glosy[k] || !glosy[k].isPlaying) { j = k; break; }
        }
        nastepny = (j + 1) % Glosy;
        var s = glosy[j];
        if (!s) glosy[j] = s = Zrodlo(gra);
        s.clip = Klip(d);
        s.pitch = .97f + .02f * j;
        s.volume = Mathf.Clamp01(sila) * .79f;
        if (s.clip) s.Play();
    }

    internal void Toczenie(MonoBehaviour gra, D d, float v)
    {
        if (!(v > .10f) || !gra.isActiveAndEnabled || AudioListener.pause || AudioListener.volume <= 0f)
        {
            UciszTor();
            return;
        }
        if (!toczenie) { toczenie = Zrodlo(gra); toczenie.loop = true; }
        var klip = Klip(d);
        if (!klip) { UciszTor(); return; }
        float szybkosc = Mathf.Clamp01(v / (d == D.Sukno ? 5f : 11f));
        toczenie.volume = (d == D.Sukno ? .22f : .46f) * Mathf.Sqrt(szybkosc);
        toczenie.pitch = .73f + .5f * szybkosc;
        if (toczenie.clip != klip) { toczenie.Stop(); toczenie.clip = klip; }
        if (!toczenie.isPlaying) toczenie.Play();
    }

    internal void UciszTor()
    {
        if (toczenie && toczenie.clip) { toczenie.Stop(); toczenie.clip = null; }
    }

    internal void Stop()
    {
        UciszTor();
        foreach (var s in glosy) if (s) { s.Stop(); s.clip = null; }
        System.Array.Clear(od, 0, od.Length);
    }

    internal void Zwolnij()
    {
        Stop();
        if (toczenie) Object.Destroy(toczenie);
        toczenie = null;
        for (int i = 0; i < glosy.Length; i++) { if (glosy[i]) Object.Destroy(glosy[i]); glosy[i] = null; }
        for (int i = 0; i < klipy.Length; i++) { if (klipy[i]) Object.Destroy(klipy[i]); klipy[i] = null; }
    }

    AudioClip Klip(D d)
    {
        int i = (int)d;
        if (klipy[i]) return klipy[i];
        var x = Probki(d);
        var c = AudioClip.Create("E1 " + d, x.Length, 1, Hz, false);
        if (!c) return null;
        if (!c.SetData(x, 0)) { Object.Destroy(c); return null; }
        return klipy[i] = c;
    }

    // Original mono sounds. Wood, resin and rubber have separate decays. Upper modes keep
    // the low impacts legible on small speakers. No calls to the gameplay random generator.
    internal static float[] Probki(D d)
    {
        bool petla = d == D.Tor || d == D.Rynna || d == D.Sukno;
        bool melodia = d == D.Strike || d == D.Spare || d == D.Wygrana;
        float[] x = new float[(int)(Hz * (petla ? .6f : melodia ? .85f : .32f))];
        var los = new System.Random(157 + (int)d);
        float Szum() => (float)(2 * los.NextDouble() - 1);
        void Ton(float start, float f, float zanik, float a)
        {
            int poczatek = (int)(Hz * start);
            float omega = 2 * Mathf.PI * f / Hz, k = Mathf.Exp(-zanik / Hz);
            for (int i = poczatek; i < x.Length && a > .0002f; ++i, a *= k)
                x[i] += a * Mathf.Sin((i - poczatek) * omega);
        }
        void Stuk(float t, float f, float zanik, float a)
        {
            Ton(t, f, zanik, a);
            Ton(t, f * 2.36f, zanik * 1.4f, a * .55f);
            Ton(t, f * 4.1f, zanik * 2f, a * .28f);
            int start = (int)(Hz * t);
            for (int i = 0; i < 120 && start + i < x.Length; i++)
                x[start + i] += a * .38f * Szum() * (1f - i / 120f);
        }
        if (petla)
        {
            // Filtered surface noise with a short crossfade across the loop seam.
            const int f = 768;
            float niski = 0, sredni = 0;
            float[] szum = new float[x.Length + f];
            for (int i = 0; i < szum.Length; i++)
            {
                sredni += (Szum() - sredni) * (d == D.Rynna ? .41f : d == D.Tor ? .19f : .31f);
                niski += (sredni - niski) * .035f;
                float puls = Mathf.Sin(2f * Mathf.PI * i * (d == D.Sukno ? 16f : 9f) / Hz);
                szum[i] = (sredni - niski * .78f) * (.72f + .28f * puls);
            }
            for (int i = 0; i < x.Length; i++)
                x[i] = i >= f ? szum[i] : Mathf.Lerp(szum[x.Length + i], szum[i], i / (float)f);
        }
        else switch (d)
        {
            case D.Opad: Stuk(0, 126, 21, 1); Ton(0, 485, 31, .42f); break;
            case D.KulaKregiel: Stuk(0, 281, 25, 1); Stuk(.004f, 741, 38, .65f); break;
            case D.Kregle: Stuk(0, 573, 30, 1); Ton(.002f, 1320, 35, .8f); break;
            case D.Upadek: Stuk(0, 202, 36, 1); Stuk(.039f, 374, 45, .44f); break;
            case D.Metal: Stuk(0, 391, 26, 1); Ton(.003f, 1700, 20, .44f); break;
            case D.Maszyna: Stuk(0, 166, 25, 1); Stuk(.082f, 292, 36, .68f); break;
            case D.Kij: Stuk(0, 662, 73, 1); Ton(0, 255, 34, .56f); break;
            case D.Bile: Stuk(0, 1677, 95, 1); Ton(0, 2821, 82, .84f); break;
            case D.Banda: Stuk(0, 244, 48, 1); Ton(0, 408, 55, .41f); break;
            case D.Luza: Stuk(0, 456, 48, .7f); Stuk(.061f, 166, 28, 1); Stuk(.116f, 215, 32, .4f); break;
            case D.Faul: Ton(0, 392, 17, .8f); Ton(.1f, 294, 20, .7f); break;
            case D.Spare: Ton(0, 659, 7, .9f); Ton(.115f, 988, 9, .9f); break;
            case D.Strike: case D.Wygrana:
                Ton(0, 523, 9, .86f); Ton(.075f, 659, 9, .86f); Ton(.15f, 784, 9, .86f);
                Ton(.225f, 1046, 7, 1); Ton(.226f, 1568, 10, .43f); break;
            case D.Automat: Ton(0, 880, 31, 1); Ton(.08f, 1320, 32, 1); Ton(.16f, 1760, 39, .8f); break;
            case D.Cymbergaj: Stuk(0, 926, 65, 1); Ton(0, 2230, 54, .43f); break;
            case D.VR: Ton(0, 330, 17, 1); Ton(.04f, 495, 14, .7f); Ton(.08f, 660, 20, .6f); break;
            case D.Chwytak: Stuk(0, 425, 45, 1); Ton(.035f, 200, 13, .28f); Stuk(.165f, 670, 53, .7f); break;
        }
        float max = .0001f;
        for (int i = 0; i < x.Length; i++)
        {
            if (!petla) x[i] *= Mathf.Clamp01(i / 8f) * Mathf.Clamp01((x.Length - 1 - i) / 160f);
            max = Mathf.Max(max, Mathf.Abs(x[i]));
        }
        for (int i = 0; i < x.Length; i++) x[i] *= .86f / max;
        return x;
    }
}
