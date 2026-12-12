using UnityEngine;

// Local metres, X from Brax to Nyxa, floor at y=0. Four pinned palms,
// an elastic hanging span, and two free tails with a fixed length budget.
internal sealed class BraxObozProfilLiny
{
    const int Ogon=30, Pol=36, Srodek=Ogon+1+Pol, N=2*Srodek+1, Boki=12, Pierscien=Boki+1;
    public readonly Vector3[] p=new Vector3[N];
    public readonly Vector3[] v=new Vector3[N*Pierscien], n=new Vector3[N*Pierscien];
    public readonly Vector2[] uv=new Vector2[N*Pierscien];
    public readonly int[] splot=new int[(N-3)*Boki*6], znak=new int[2*Boki*6];
    float czas, ruch, zwis, poprzedni;
    bool start, splotUstawiony;

    public BraxObozProfilLiny()
    {
        int a=0,b=0;
        for(int i=0;i<N-1;i++)
        for(int j=0;j<Boki;j++)
        {
            bool czerwony=i==Srodek-1||i==Srodek;
            var t=czerwony?znak:splot;
            int k=czerwony?b:a;
            int l=i*Pierscien+j,r=l+1;
            t[k]=l;t[k+1]=r;t[k+2]=l+Pierscien;
            t[k+3]=r;t[k+4]=r+Pierscien;t[k+5]=l+Pierscien;
            if(czerwony)b+=6;else a+=6;
        }
    }
    public void Ustaw(Vector3 tylA,Vector3 przodA,Vector3 przodB,Vector3 tylB,float faza,float dt,float polowa)
    {
        dt=Mathf.Min(.07f,dt);
        czas+=dt;
        float poziom=(przodA.y+przodB.y)*.5f;
        float cel=.022f+Mathf.Min(.042f,Mathf.Abs(przodA.y-przodB.y)*.46f);
        if(!start){zwis=cel;poprzedni=poziom;start=true;}
        zwis+=(cel-zwis)*(1f-Mathf.Exp(-14f*dt));
        ruch=Mathf.Clamp(ruch*Mathf.Exp(-7f*dt)+(poziom-poprzedni),-.07f,.07f);
        poprzedni=poziom;
        p[Ogon]=tylA;p[N-1-Ogon]=tylB;
        // The tape is centred on the scored displacement even through each pull.
        float dlugosc=przodB.x-przodA.x;
        for(int i=-Pol;i<=Pol;i++)
        {
            float x=i==0?0f:i<0?Mathf.Lerp(-.06f,przodA.x,(-i-1f)/(Pol-1)):
                Mathf.Lerp(.06f,przodB.x,(i-1f)/(Pol-1));
            float t=(x-przodA.x)/dlugosc;
            float envelope=4f*t*(1f-t);
            var q=Vector3.Lerp(przodA,przodB,t);
            q.y+=envelope*(ruch*Mathf.Cos(9f*t-11f*czas)-zwis);
            q.z+=envelope*ruch*.16f*Mathf.Sin(7f*t-2f*Mathf.PI*faza);
            p[Srodek+i]=q;
        }
        p[Ogon+1]=przodA;p[N-2-Ogon]=przodB;
        Koniec(-1,polowa,faza);
        Koniec(1,polowa,faza+.5f);
        Rura();
        splotUstawiony=true;
    }

    void Koniec(int strona,float zapas,float faza)
    {
        int i=Srodek;
        for(int j=0;j<=Pol;j++,i+=strona)zapas-=(p[i+strona]-p[i]).magnitude;
        float krok=zapas/Ogon;
        for(int j=1;j<=Ogon;j++,i+=strona)
        {
            var q=p[i];
            float s=j*krok;
            float h=Mathf.Max(0f,q.y-.020f);
            // Stay in the channel between the forearm and the torso.
            // Bend over the hip first, then let the free end fall and trail.
            float luz=Mathf.Clamp((s-.37f)/.20f,0f,1f);
            float k=Mathf.Clamp((s-.34f)/.18f,0f,1f);
            // A delayed change of slope travels down the loose part. The
            // floor redirects the unused length into a horizontal curve.
            float fala=Mathf.Sin(5.1f*s-2f*Mathf.PI*faza);
            float pion=.985f-luz*(.044f+.035f*fala);
            float spadek=Mathf.Min(h,krok*pion*Mathf.Sin(k*1.57f)*Mathf.Min(1f,h/.14f));
            float poziom=Mathf.Sqrt(Mathf.Max(0f,krok*krok-spadek*spadek));
            // Brax and Nyxa have different forearm clearance behind the rear grip.
            float skret=(strona<0 ? .104f : .025f)*Mathf.Clamp((s-.104f)/.05f,0f,1f)
                +luz*(.71f*Mathf.Sin(Mathf.Min(1f,s/1.59f)*Mathf.PI)+.36f*fala);
            p[i+strona]=q+new Vector3(strona*poziom*Mathf.Cos(skret),-spadek,strona*poziom*Mathf.Sin(skret));
        }
    }

    void Rura()
    {
        var bok=Vector3.forward;
        float droga=0f;
        for(int i=0;i<N;i++)
        {
            if(!splotUstawiony && i>0)droga+=(p[i]-p[i-1]).magnitude;
            var os=(p[Mathf.Min(i+1,N-1)]-p[Mathf.Max(i-1,0)]).normalized;
            bok=Vector3.ProjectOnPlane(bok,os).normalized;
            var gora=Vector3.Cross(os,bok);
            // Use rest distances for the weave. Keep the seam split and
            // the pattern fixed at all four grips and at the centre tape.
            for(int j=0;j<=Boki;j++)
            {
                int k=i*Pierscien+j;
                if(!splotUstawiony)uv[k]=new Vector2(droga/.12f,(float)j/Boki);
                float kat=2f*Mathf.PI*(j%Boki)/Boki;
                var promien=bok*Mathf.Cos(kat)+gora*Mathf.Sin(kat);
                float skret=kat*3f+uv[k].x*(.12f*29f);
                float r=Mathf.Abs(i-Srodek)<=1?.024f:.0187f+.001f*Mathf.Cos(skret);
                v[k]=p[i]+promien*r;
                n[k]=(promien+Vector3.Cross(os,promien)*(.19f*Mathf.Sin(skret))).normalized;
            }
        }
    }
}
