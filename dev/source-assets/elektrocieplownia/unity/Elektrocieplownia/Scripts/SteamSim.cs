using System;

namespace Elektrocieplownia
{
    /// <summary>
    /// Fizyka pióropusza pary. Czysty C#, bez UnityEngine: każdy kłąb ma własną pozycję i prędkość,
    /// unosi się, hamuje i stopniowo przejmuje prędkość wiatru (profil potęgowy z wysokością).
    /// Dzięki temu po zmianie wiatru pióropusz wygina się, a nie obraca sztywno.
    /// </summary>
    public sealed class SteamSim
    {
        public struct Puff
        {
            public float x, y, z, vx, vy, vz;
            public float ox, oy, oz;          // położenie w przekroju pióropusza (kula jednostkowa)
            public float age, life, size, alpha, rot, rotSpeed, seed;
            public int sprite;
        }

        public Puff[] Puffs;
        public int Count;

        public float NozzleRadius = 4f, ExitSpeed = 12f, Buoyancy = 4f, Rate = 10f, Lifetime = 26f;
        public float StartSize = 9f, Growth = 6f, Opacity = .55f, Entrainment = .5f, Turbulence = 1.2f, Spread = .22f;
        public float EmissionScale = 1f;

        float time, carry;
        uint rng;

        public SteamSim(int capacity, uint seed) { Puffs = new Puff[Math.Max(16, capacity)]; rng = seed == 0 ? 1u : seed; }

        float Rnd() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }
        static float S(float v) => (float)Math.Sin(v);
        static float Smooth(float a, float b, float v) { float t = (v - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

        public void Prewarm(float seconds, float px, float py, float pz, float windX, float windZ)
        {
            const float dt = 1f / 15f;
            for (float t = 0; t < seconds; t += dt) Step(dt, px, py, pz, windX, windZ);
        }

        /// <param name="windX">prędkość wiatru na 10 m nad ziemią, oś X [m/s]</param>
        /// <param name="windZ">prędkość wiatru na 10 m nad ziemią, oś Z [m/s]</param>
        public void Step(float dt, float px, float py, float pz, float windX, float windZ)
        {
            time += dt;
            float speed = (float)Math.Sqrt(windX * windX + windZ * windZ);
            float ageRate = 1f + .03f * Math.Max(0f, speed - 4f);        // silny wiatr szybciej rozrzedza parę
            float kh = 1f - (float)Math.Exp(-Entrainment * dt), kv = 1f - (float)Math.Exp(-Entrainment * 1.3f * dt);

            for (int i = 0; i < Count; i++)
            {
                ref Puff p = ref Puffs[i];
                p.age += dt * ageRate;
                if (p.age >= p.life) { Puffs[i] = Puffs[--Count]; i--; continue; }
                float u = p.age / p.life;
                float profile = (float)Math.Pow(Math.Max(p.y, 1.5f) / 10f, .16f);
                p.vx += (windX * profile - p.vx) * kh;
                p.vz += (windZ * profile - p.vz) * kh;
                p.vy += (Buoyancy * (float)Math.Exp(-u * 2.2f) - p.vy) * kv;

                float q = p.seed * 6.2832f, k = 3.2f / Math.Max(StartSize, .5f), tw = Turbulence * (.35f + u) ;
                float tx = S(p.y * .31f * k + time * .61f + q) + .6f * S(p.z * .23f * k - time * .37f + 2.1f * q);
                float ty = .6f * S(p.x * .27f * k + time * .47f + 1.3f * q);
                float tz = S(p.y * .29f * k - time * .53f + 1.7f * q) + .6f * S(p.x * .21f * k + time * .41f + q);

                float grow = StartSize * Growth * Spread / p.life;
                p.x += (p.vx + tx * tw + p.ox * grow) * dt;
                p.y += (p.vy + ty * tw + p.oy * grow) * dt;
                p.z += (p.vz + tz * tw + p.oz * grow) * dt;
                p.rot += p.rotSpeed * dt;
                p.size = StartSize * (.8f + .4f * p.seed) * (1f + Growth * (float)Math.Pow(u, .8f));
                p.alpha = Opacity * Smooth(0f, .9f, p.age / Math.Min(1.2f, p.life * .08f)) * (1f - Smooth(.22f, 1f, u));
            }

            carry += Rate * EmissionScale * dt;
            while (carry >= 1f)
            {
                carry -= 1f;
                if (Count >= Puffs.Length) break;
                float a = Rnd() * 6.2832f, r = (float)Math.Sqrt(Rnd()), c = (float)Math.Cos(a), s = S(a), back = carry / Math.Max(.01f, Rate) ;
                float oy = Rnd() * 2f - 1f, h = (float)Math.Sqrt(Math.Max(0f, 1f - oy * oy)) * r;
                Puffs[Count++] = new Puff
                {
                    x = px + c * r * NozzleRadius * .72f, y = py + back * ExitSpeed, z = pz + s * r * NozzleRadius * .72f,
                    vy = ExitSpeed * (.85f + .3f * Rnd()), ox = c * h, oy = oy, oz = s * h,
                    life = Lifetime * (.75f + .5f * Rnd()), rot = Rnd() * 6.2832f, rotSpeed = (Rnd() - .5f) * .22f,
                    seed = Rnd(), sprite = (int)(Rnd() * 15.99f), size = StartSize
                };
            }
        }

        /// <summary>Jak bardzo para zasłania odcinek A-B: 0 = widać, 1 = nic nie widać.</summary>
        public float Occlusion(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, len2 = Math.Max(1e-4f, dx * dx + dy * dy + dz * dz), through = 1f;
            for (int i = 0; i < Count; i++)
            {
                ref Puff p = ref Puffs[i];
                float t = ((p.x - ax) * dx + (p.y - ay) * dy + (p.z - az) * dz) / len2;
                t = t < 0 ? 0 : t > 1 ? 1 : t;
                float ex = ax + dx * t - p.x, ey = ay + dy * t - p.y, ez = az + dz * t - p.z, r = p.size * .42f;
                float d2 = (ex * ex + ey * ey + ez * ez) / (r * r);
                if (d2 < 1f) through *= 1f - Math.Min(.95f, p.alpha * (1f - d2) * 1.25f);
            }
            return 1f - through;
        }
    }

    /// <summary>Wiatr: kierunek meteorologiczny (skąd wieje, 0 = +Z, 90 = +X) zamieniany na wektor prędkości.</summary>
    public static class WindMath
    {
        public static void Velocity(float fromDegrees, float speed, float gust, float time, out float x, out float z)
        {
            float g = 1f + gust * (.55f * (float)Math.Sin(time * .31) + .3f * (float)Math.Sin(time * .83 + 1.7) + .15f * (float)Math.Sin(time * 1.9 + .4));
            double a = (fromDegrees + gust * 14f * Math.Sin(time * .13 + .8)) * Math.PI / 180.0;
            float v = Math.Max(0f, speed * g);
            x = -(float)Math.Sin(a) * v; z = -(float)Math.Cos(a) * v;
        }
    }
}
