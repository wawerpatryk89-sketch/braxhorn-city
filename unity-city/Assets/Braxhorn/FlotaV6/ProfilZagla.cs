using System;

namespace Braxhorn.Marina
{
    // Punkty mocowania zmierzone w GLB. Układ w płaszczyźnie żagla (wysokość, dziób).
    public static class ProfilZagla
    {
        public static float Strzalka(bool kat, bool fok, float y, float z)
        {
            double ay,az,by,bz,cy,cz;
            if (fok)
            {
                ay=kat?24.06:21.63; az=kat?1.42:.87;
                by=kat?6.87978:3.72455; bz=kat?1.75:1.2;
                cy=kat?4.23:2.10; cz=kat?8.30:8.20;
            }
            else
            {
                ay=kat?6.48759:3.56879; az=kat?-5.60:-5.50;
                by=kat?6.46:3.54; bz=kat?1.15:.60;
                cy=kat?24.47:22.04; cz=kat?1.185:.635;
            }
            double den=(bz-cz)*(ay-cy)+(cy-by)*(az-cz);
            double u=((bz-cz)*(y-cy)+(cy-by)*(z-cz))/den;
            double v=((cz-az)*(y-cy)+(ay-cy)*(z-cz))/den;
            double w=1-u-v;
            if (Math.Min(u, Math.Min(v,w))<.00003) return 0f;
            return (float)((fok?.44:.64)*27*u*v*w);
        }

        public static float Cisnienie(float bok, float wzdluz)
        {
            double predkosc=Math.Sqrt(bok*bok+wzdluz*wzdluz);
            return (float)Math.Tanh(bok*predkosc/29.0);
        }

        // Model ma w glTFast wstępne wybrzuszenie na lewą burtę. Zwracamy różnicę od tej pozycji.
        public static float Ruch(float profil, float cisnienie, float fala, float sila)
        {
            return profil*(1f+cisnienie+.095f*sila*fala);
        }
    }
}
