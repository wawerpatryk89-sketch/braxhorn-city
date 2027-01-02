using System;

namespace Elektrocieplownia
{
    /// <summary>
    /// Jazda zestawem pod kontrolą gracza. Czysty C#, metry i radiany: tylna oś ciągnika jest punktem odniesienia,
    /// przednia skręca, naczepa ciągnie się za siodłem. Przy cofaniu naczepa łamie się tak jak w prawdziwym aucie.
    /// </summary>
    public sealed class TruckMotion
    {
        public const float Wheelbase = 3.75f, Kingpin = .55f, TrailerBase = 7.55f;
        public float maxForward = 25f, maxReverse = 3.2f, maxSteer = .63f, maxFold = 1.28f;

        public float X, Z, Yaw, TrailerYaw, Speed, Steer;
        /// <summary>Naczepa doszła do kabiny: dalej nie da się cofać ani skręcać w tę stronę.</summary>
        public bool Folded { get; private set; }
        public bool Braking { get; private set; }

        public struct Pose { public float x, z, yaw, trailerYaw; }

        /// <summary>Gaz, hamulec i kierownica. gas i turn: od -1 do 1, load: 0..1, lifted: wanna jest w górze.</summary>
        public void Controls(float dt, float gas, float turn, bool handbrake, bool engine, float load, bool lifted)
        {
            float top = lifted ? 1.6f : maxForward, back = lifted ? 1f : maxReverse, heavy = 1f - .38f * load; Braking = false;
            if (!engine && gas * Speed >= 0f) gas = 0f;
            if (handbrake) { Speed = To(Speed, 0f, 6f * dt); Braking = true; }
            else if (gas > .05f)
            {
                if (Speed < -.05f) { Speed = To(Speed, 0f, 4.5f * dt); Braking = true; }
                else { float want = top * gas; Speed = Speed > want ? To(Speed, want, 1.2f * dt) : To(Speed, want, 1.9f * heavy * (1f - .8f * Math.Min(1f, Speed / maxForward)) * dt); }
            }
            else if (gas < -.05f)
            {
                if (Speed > .05f) { Speed = To(Speed, 0f, 5f * dt); Braking = true; }
                else Speed = To(Speed, back * gas, (Speed < back * gas ? 3f : 1f * heavy) * dt);
            }
            else Speed = To(Speed, 0f, (Math.Abs(Speed) < 1f ? .8f : .45f) * dt);
            if (Speed > top + .01f && lifted) Speed = To(Speed, top, 4f * dt);

            // Im szybciej, tym mniejszy skręt: przyspieszenie boczne nie przekracza tego, co zestaw utrzyma bez wywrotki.
            float v = Math.Abs(Speed), limit = Math.Min(maxSteer, (float)Math.Atan(2.6f * Wheelbase / Math.Max(.1f, v * v))), aim = turn * limit;
            Steer = To(Steer, aim, (Math.Abs(aim) < Math.Abs(Steer) ? .95f : .62f) * dt);
        }

        /// <summary>Gdzie zestaw będzie za chwilę. Nic nie przesuwa: najpierw sprawdź kolizje, potem wywołaj Accept albo Stop.</summary>
        public Pose Next(float dt)
        {
            float yaw = Yaw + Speed / Wheelbase * (float)Math.Tan(Steer) * dt, mid = (Yaw + yaw) * .5f; var p = new Pose { x = X + (float)Math.Sin(mid) * Speed * dt, z = Z + (float)Math.Cos(mid) * Speed * dt, yaw = yaw };
            p.trailerYaw = Trailer(X, Z, Yaw, TrailerYaw, p.x, p.z, yaw); float fold = Wrap(yaw - p.trailerYaw), was = Wrap(Yaw - TrailerYaw); Folded = Math.Abs(fold) > maxFold && Math.Abs(fold) > Math.Abs(was);
            return p;
        }

        public void Accept(Pose p) { if (Folded) { Speed = 0f; return; } X = p.x; Z = p.z; Yaw = p.yaw; TrailerYaw = p.trailerYaw; }
        public void Stop() { Speed = 0f; }

        /// <summary>Kąt naczepy po przesunięciu ciągnika. Oś naczepy toczy się tylko wzdłuż siebie.</summary>
        public static float Trailer(float x0, float z0, float yaw0, float trailerYaw, float x1, float z1, float yaw1)
        {
            double ax = x0 + Math.Sin(yaw0) * Kingpin - Math.Sin(trailerYaw) * TrailerBase, az = z0 + Math.Cos(yaw0) * Kingpin - Math.Cos(trailerYaw) * TrailerBase;
            double dx = x1 + Math.Sin(yaw1) * Kingpin - ax, dz = z1 + Math.Cos(yaw1) * Kingpin - az; if (dx * dx + dz * dz < 1e-4) return trailerYaw;
            return trailerYaw + Wrap((float)Math.Atan2(dx, dz) - trailerYaw);
        }

        public static float Wrap(float a) { const float P = (float)Math.PI; while (a > P) a -= 2 * P; while (a < -P) a += 2 * P; return a; }
        static float To(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
    }
}
