using System;

namespace Braxhorn.RS
{
    // Metres in the source Blender plan, before the Onice and Sora reflection.
    public struct Slide
    {
        public readonly float x, y, z, width, delta;
        public readonly bool side;
        public Slide(float x, float y, float z, float width, float delta, bool side = false)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.width = width;
            this.delta = delta;
            this.side = side;
        }
        // Sweep the entire opening, including the handles. Coordinates use the actor's feet.
        public bool Occupied(float px, float py, float pz, float radius)
        {
            float u = side ? py-y : px-x;
            float v = side ? px-x : py-y;
            return Math.Abs(v) < radius+.12f && pz < z+1.25f && pz+1.85f > z-1.2f
                && u > Math.Min(0f,delta)-width*.5f-radius && u < Math.Max(0f,delta)+width*.5f+radius;
        }
    }

    public static class RSPlan
    {
        public static readonly Slide[] doors = {
            new Slide(1.401f,10.59f,1.198f,1.458f,-1.476f),
            new Slide(3.323f,3.644f,4.798f,1.257f,1.278f,true),
            new Slide(6.904f,5.638f,4.798f,1.276f,-1.295f),
            new Slide(-1.16f,5.638f,4.798f,1.352f,1.369f),
            new Slide(-2.815f,6.93f,4.798f,1.197f,-1.22f)
        };

        // In the renovated homes the new bedroom door slides along X, off the stair landing.
        public static Slide Door(int index, bool revised)
        {
            return index==1 && revised ? new Slide(5.216f,4.291f,4.798f,1.257f,-1.27f) : doors[index];
        }

        public static float Step(float amount, bool close, bool blocked, float dt)
        {
            float v = dt / .79f;
            return close && !blocked ? Math.Min(1f,amount+v) : Math.Max(0f,amount-v);
        }
        public static float Ease(float a) { return a*a*(3f-2f*a); }
        public static bool Wet(bool sora,float x,float y,float feet,bool onice=false)
        {
            if (sora)
                return feet >= 7.35f && feet < 8.26f && x > -8.576f && x < .845f && y > -3.341f && y < .775f;
            float a = Math.Max(0, Math.Abs(x+4.608f)-(onice ? 2.3665f : 2.248f));
            float b = Math.Max(0, Math.Abs(y-.57f)-(onice ? 1.8875f : 1.677f));
            return feet >= 7.34f && feet < 8.076f && a*a+b*b < .64f;
        }
    }
}
