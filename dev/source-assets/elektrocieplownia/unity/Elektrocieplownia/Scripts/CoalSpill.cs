using System;

namespace Elektrocieplownia
{
    /// <summary>Bryły węgla lecące z naczepy. Czysty C#, bez alokacji w trakcie gry.</summary>
    public sealed class CoalSpill
    {
        public struct Lump { public float x, y, z, vx, vy, vz, size, rot, spin, ax, ay, az, rest; public bool live; }
        public readonly Lump[] Lumps; public int Live { get; private set; }
        uint rng = 2463534242; float carry; int next;
        public CoalSpill(int count) { Lumps = new Lump[count]; }
        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }

        /// <summary>
        /// Układ lokalny wysypu: +Z za naczepę, +X w bok, Y od ziemi. lipY/lipZ: krawędź, z której spada węgiel; heapTop/heapRadius: rosnąca hałda.
        /// </summary>
        public void Step(float dt, float rate, float lipY, float lipZ, float width, float heapTop, float heapRadius)
        {
            carry += rate * dt;
            while (carry >= 1f)
            {
                carry -= 1f; next = (next + 1) % Lumps.Length; if (Lumps[next].live) continue;
                float a = R() * 2f - 1f, b = R() * 2f - 1f, c = R() * 2f - 1f, l = (float)Math.Sqrt(a * a + b * b + c * c) + 1e-3f, q = R();
                Lumps[next] = new Lump { live = true, x = (R() - .5f) * width, y = lipY + R() * .55f, z = lipZ + (R() - .5f) * .2f, vx = (R() - .5f) * .5f, vy = -1.2f - R(), vz = 1.3f + R() * 1.5f, size = .05f + .17f * q * q, rot = R() * 6.28f, spin = (R() - .5f) * 14f, ax = a / l, ay = b / l, az = c / l };
            }
            Live = 0;
            for (int i = 0; i < Lumps.Length; i++)
            {
                ref Lump p = ref Lumps[i]; if (!p.live) continue; Live++;
                if (p.rest > 0f) { p.rest -= dt; p.y -= dt * .12f; if (p.rest <= 0f) p.live = false; continue; }
                p.vy -= 9.81f * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; p.rot += p.spin * dt;
                float dz = p.z - lipZ - 1.3f, r = (float)Math.Sqrt(p.x * p.x + dz * dz), ground = Math.Max(0f, heapTop * (1f - r / Math.Max(.2f, heapRadius))) + p.size * .4f;
                if (p.y > ground) continue;
                p.y = ground;
                if (p.vy < -1.4f && p.size > .08f) { p.vy *= -.22f; float k = r > .05f ? 1.1f / r : 0f; p.vx = p.vx * .4f + p.x * k; p.vz = p.vz * .4f + dz * k; }
                else { p.rest = 1.2f + R(); p.vx = p.vy = p.vz = 0f; }
            }
        }
    }
}
