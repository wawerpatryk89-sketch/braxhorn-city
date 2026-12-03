using System;

namespace Braxhorn.Arena.Domain
{
    // Camp-only extension, deliberately separate from the verbatim Arena source.
    public sealed partial class ArenaMatch
    {
        public double CorrectCampBoundary(int side,double x)
        {
            var f=Fighter(side);
            if(!Finite(x))return f.X;
            double old=f.X;
            f.X=Clamp(x,0,Width);
            // Only existing knockback hitting the elastic boundary rebounds;
            // never add damage or invent a recoil action.
            if(f.PushMs>0 && Math.Abs(f.X-old)>.001 && Math.Sign(f.PushSpeed)==Math.Sign(old-f.X))
            {f.PushSpeed*=-.23;f.PushMs=Math.Min(f.PushMs,150);}
            return f.X;
        }
    }
}
