using System;
using System.Collections.Generic;
using UnityEngine;

namespace Osiedle
{
    /// <summary>Proste dźwięki tworzone w kodzie. Możesz je podmienić na własne nagrania.</summary>
    public static class Dzwieki
    {
        const int F = 22050;
        static readonly Dictionary<string, AudioClip> pamiec = new Dictionary<string, AudioClip>();

        public static AudioClip Daj(string nazwa)
        {
            AudioClip c;
            if (pamiec.TryGetValue(nazwa, out c) && c != null) return c;
            switch (nazwa)
            {
                case "klik": c = Zrob(nazwa, 0.06f, (t, r) => (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90f) * 0.6f + Mathf.Sin(t * 9000f) * Mathf.Exp(-t * 140f) * 0.4f); break;
                case "drzwi": c = Zrob(nazwa, 0.35f, (t, r) => ((float)(r.NextDouble() * 2 - 1) * 0.35f + Mathf.Sin(t * 420f) * 0.5f) * Mathf.Exp(-t * 16f)); break;
                case "szuflada": c = Zrob(nazwa, 0.45f, (t, r) => (float)(r.NextDouble() * 2 - 1) * 0.16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f))); break;
                case "woda": c = Zrob(nazwa, 2f, Szum(0.35f, 0.30f)); break;
                case "prysznic": c = Zrob(nazwa, 2f, Szum(0.65f, 0.28f)); break;
                case "babelki": c = Zrob(nazwa, 2f, Szum(0.10f, 0.9f)); break;
                case "ogien": c = Zrob(nazwa, 2f, (t, r) => (r.NextDouble() < 0.0012 ? (float)(r.NextDouble() * 2 - 1) * 0.9f : (float)(r.NextDouble() * 2 - 1) * 0.03f)); break;
                case "silnik": c = Zrob(nazwa, 1f, (t, r) => Mathf.Sin(t * 2f * Mathf.PI * 50f) * 0.10f + Mathf.Sin(t * 2f * Mathf.PI * 100f) * 0.07f + (float)(r.NextDouble() * 2 - 1) * 0.03f); break;
                case "splukiwanie": c = Zrob(nazwa, 3.2f, (t, r) => (float)(r.NextDouble() * 2 - 1) * 0.30f * Mathf.Clamp01(t * 8f) * Mathf.Exp(-t * 1.1f)); break;
                default: c = Zrob(nazwa, 0.12f, (t, r) => Mathf.Sin(t * 700f) * Mathf.Exp(-t * 35f) * 0.7f); break; // stuk
            }
            pamiec[nazwa] = c;
            return c;
        }

        static Func<float, System.Random, float> Szum(float gladkosc, float glosnosc)
        {
            float y = 0f;
            return (t, r) => { y += ((float)(r.NextDouble() * 2 - 1) - y) * gladkosc; return y * glosnosc; };
        }

        static AudioClip Zrob(string nazwa, float czas, Func<float, System.Random, float> f)
        {
            int n = Mathf.CeilToInt(czas * F);
            var d = new float[n];
            var r = new System.Random(nazwa.GetHashCode());
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)F, r), -1f, 1f);
            var c = AudioClip.Create("Osiedle_" + nazwa, n, 1, F, false);
            c.SetData(d, 0);
            return c;
        }

        public static void Graj(string nazwa, Vector3 gdzie, float glosnosc = 0.6f)
        {
            AudioSource.PlayClipAtPoint(Daj(nazwa), gdzie, glosnosc);
        }

        public static AudioSource Petla(GameObject go, string nazwa, float glosnosc)
        {
            var z = go.AddComponent<AudioSource>();
            z.clip = Daj(nazwa); z.loop = true; z.playOnAwake = false; z.volume = glosnosc;
            z.spatialBlend = 1f; z.minDistance = 0.7f; z.maxDistance = 14f; z.rolloffMode = AudioRolloffMode.Linear;
            return z;
        }
    }
}
