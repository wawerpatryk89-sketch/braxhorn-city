using System;

namespace Elektrocieplownia
{
    /// <summary>
    /// Tor jazdy ciągnika z naczepą. Czysty C#: przednia oś jedzie po łamanej z zaokrąglonymi rogami, tylna oś i naczepa
    /// ciągną się za nią tak jak w prawdziwym zestawie. Cofanie to ten sam tor odtworzony od końca,
    /// więc naczepa łamie się naturalnie i nigdy się nie składa.
    /// </summary>
    public sealed class TruckPath
    {
        public struct Pose { public float x, z, yaw, trailerYaw, steer, speed; }     // x, z: tylna oś ciągnika; kąty w radianach

        public const float Step = .1f;
        public Pose[] Poses;
        public float Length { get { return (Poses.Length - 1) * Step; } }

        /// <param name="p">punkty łamanej x0,z0,x1,z1,...</param>
        /// <param name="radius">promień zaokrąglenia rogów dla przedniej osi [m]</param>
        public static TruckPath Build(float[] p, float radius, float wheelbase, float kingpin, float trailerBase, float cruise, float accel, float brake)
        {
            int n = p.Length / 2; var px = new System.Collections.Generic.List<float>(); var pz = new System.Collections.Generic.List<float>();
            void Add(float x, float z) { px.Add(x); pz.Add(z); }
            Add(p[0], p[1]);
            for (int i = 1; i < n - 1; i++)
            {
                float ax = p[2 * i - 2] - p[2 * i], az = p[2 * i - 1] - p[2 * i + 1], bx = p[2 * i + 2] - p[2 * i], bz = p[2 * i + 3] - p[2 * i + 1];
                float la = Len(ax, az), lb = Len(bx, bz); ax /= la; az /= la; bx /= lb; bz /= lb;
                double half = Math.Acos(Math.Max(-1, Math.Min(1, ax * bx + az * bz))) * .5; float cut = (float)(radius / Math.Tan(half));
                cut = Math.Min(cut, Math.Min(la * (i == 1 ? .98f : .5f), lb * (i == n - 2 ? .98f : .5f))); float r = (float)(cut * Math.Tan(half));
                float sx = p[2 * i] + ax * cut, sz = p[2 * i + 1] + az * cut, mx = ax + bx, mz = az + bz, ml = Len(mx, mz); if (ml < 1e-4f) { Add(p[2 * i], p[2 * i + 1]); continue; }
                float d = (float)(r / Math.Sin(half)), cx = p[2 * i] + mx / ml * d, cz = p[2 * i + 1] + mz / ml * d;
                double a0 = Math.Atan2(sz - cz, sx - cx), a1 = Math.Atan2(p[2 * i + 1] + bz * cut - cz, p[2 * i] + bx * cut - cx), da = a1 - a0; while (da > Math.PI) da -= 2 * Math.PI; while (da < -Math.PI) da += 2 * Math.PI;
                int k = Math.Max(2, (int)(Math.Abs(da) * r / .15)); for (int j = 0; j <= k; j++) Add(cx + r * (float)Math.Cos(a0 + da * j / k), cz + r * (float)Math.Sin(a0 + da * j / k));
            }
            Add(p[2 * n - 2], p[2 * n - 1]);

            var fx = new System.Collections.Generic.List<float>(); var fz = new System.Collections.Generic.List<float>(); float left = 0;      // równe próbki co Step
            fx.Add(px[0]); fz.Add(pz[0]);
            for (int i = 1; i < px.Count; i++)
            {
                float dx = px[i] - px[i - 1], dz = pz[i] - pz[i - 1], l = Len(dx, dz); if (l < 1e-6f) continue; float t = Step - left;
                while (t <= l) { fx.Add(px[i - 1] + dx * t / l); fz.Add(pz[i - 1] + dz * t / l); t += Step; }
                left = l - (t - Step);
            }
            int m = fx.Count; var o = new Pose[m]; double yaw = Math.Atan2(fx[1] - fx[0], fz[1] - fz[0]), ty = yaw;
            double rx = fx[0] - wheelbase * Math.Sin(yaw), rz = fz[0] - wheelbase * Math.Cos(yaw), tx = rx + (kingpin - trailerBase) * Math.Sin(yaw), tz = rz + (kingpin - trailerBase) * Math.Cos(yaw); float smooth = 0;
            for (int i = 0; i < m; i++)
            {
                yaw = Near(Math.Atan2(fx[i] - rx, fz[i] - rz), yaw); rx = fx[i] - wheelbase * Math.Sin(yaw); rz = fz[i] - wheelbase * Math.Cos(yaw);
                double kx = rx + kingpin * Math.Sin(yaw), kz = rz + kingpin * Math.Cos(yaw); ty = Near(Math.Atan2(kx - tx, kz - tz), ty); tx = kx - trailerBase * Math.Sin(ty); tz = kz - trailerBase * Math.Cos(ty);
                int q = Math.Min(m - 1, i + 1), w = Math.Max(0, q - 1); double head = Near(Math.Atan2(fx[q] - fx[w], fz[q] - fz[w]), yaw); float steer = (float)(head - yaw);
                smooth += (steer - smooth) * .06f; float curve = (float)Math.Abs(Math.Sin(steer)) / wheelbase;
                o[i] = new Pose { x = (float)rx, z = (float)rz, yaw = (float)yaw, trailerYaw = (float)ty, steer = smooth, speed = Math.Min(cruise, (float)Math.Sqrt(.9f / Math.Max(curve, 1e-4f))) };
            }
            o[m - 1].speed = 0; for (int i = m - 2; i >= 0; i--) o[i].speed = Math.Min(o[i].speed, (float)Math.Sqrt(o[i + 1].speed * o[i + 1].speed + 2 * brake * Step));
            return new TruckPath { Poses = o };
        }

        /// <summary>Poza w odległości s od początku toru.</summary>
        public Pose At(float s)
        {
            float u = Math.Max(0, Math.Min(Poses.Length - 1.001f, s / Step)); int i = (int)u; float t = u - i; Pose a = Poses[i], b = Poses[i + 1];
            return new Pose { x = a.x + (b.x - a.x) * t, z = a.z + (b.z - a.z) * t, yaw = a.yaw + (b.yaw - a.yaw) * t, trailerYaw = a.trailerYaw + (b.trailerYaw - a.trailerYaw) * t, steer = a.steer + (b.steer - a.steer) * t, speed = a.speed + (b.speed - a.speed) * t };
        }

        static float Len(float x, float z) { return (float)Math.Sqrt(x * x + z * z); }
        static double Near(double a, double r) { while (a - r > Math.PI) a -= 2 * Math.PI; while (a - r < -Math.PI) a += 2 * Math.PI; return a; }
    }
}
