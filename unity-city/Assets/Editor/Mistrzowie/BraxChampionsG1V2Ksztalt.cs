using System;
using System.Collections.Generic;
using UnityEngine;

// GALERIA GŁÓWNA V2, KSZTAŁT (właściciel 23.12.2026 02:07–02:08: „słaba ta galeria … w porównaniu do reszty budynków, które mamy premium”,
// „na zewnątrz też słaba, trzeba jej nadać fajne kształty”). Zamiast pudła z ostrymi rogami:
//  · górna część wszystkich czterech narożników wybrzusza się w obłe bastiony, lamele i czerwony pas biegną po nich bez przerwy,
//  · korona dachu faluje: przy narożnikach rośnie o 2,8 m, ku wejściu opada, na jej krawędzi biała linia,
//  · wstęga na rogach idzie szerokim łukiem, a nad wejściem wysuwa się na 9 m jak daszek, od spodu dąb i światło.
// Parter, drzwi, okna, działka i kolizje przy ziemi bez zmian: wszystko nowe wisi ponad 11 m nad chodnikiem.
public static partial class BraxChampionsD2
{
    const float V2C=7f,V2Rb=10.4f,V2Rn=12.7f,V2Kor=2.8f;   // środek łuku od ścian, promień bastionu, promień nosa wstęgi, wysokość korony
    static float V2Pol(int side)=>(side<2?G1HW:G1HD)-V2C;          // do tego miejsca ściana jest prosta, dalej łuk
    static float V2SMax(float a,float b,float k)=>.5f*(a+b+Mathf.Sqrt((a-b)*(a-b)+k*k));
    static float V2Luk(float e,float R)=>e<=0f?R-V2C:e>=R?-V2C:Mathf.Sqrt(R*R-e*e)-V2C;
    // koło przechodzące styczną w dół, żeby bastion wyrastał ze ściany łagodnie, a nie z załamania
    static float V2Zas(float e,float R){float g=R*.80f;if(e<=g)return V2Luk(e,R);return V2Luk(g,R)-(e-g)*(g/Mathf.Sqrt(R*R-g*g));}
    /// <summary>Wybrzuszenie ściany w odległości e od początku łuku (0 na prostej, 3,4 m na bastionie).</summary>
    static float V2Wyb(float e)=>e>V2Rb+6f?0f:Mathf.Max(0f,V2SMax(0f,V2Zas(e,V2Rb),2.4f)-.12f)*V2S((V2Rb+7f-e)/7f);
    static float V2NosO(float e)=>e>V2Rn+6f?0f:V2SMax(0f,V2Zas(e,V2Rn)-V2Rd,2.4f)*V2S((V2Rn+7f-e)/7f);
    static float V2Lp=>V2Rb*Mathf.PI*.25f;                          // połowa łuku narożnika mierzona po bastionie
    static float V2Kon(int side)=>V2Pol(side)+V2Lp;
    /// <summary>Punkt na skórze górnej elewacji: u wzdłuż ściany (poza ±V2Pol idzie dalej po łuku), d na zewnątrz od skóry.</summary>
    static Vector3 V2Sk(int side,float u,float y,float d)
    {
        float h=V2Pol(side),e=h-Mathf.Abs(u);
        if(e>=0f)return FP(side,u,y,V2Wyb(e)+d);
        float a=-e/V2Rb,g=Mathf.Sign(u);var c=FP(side,g*h,y,-V2C);var w=(FP(side,1f,0f,0f)-FP(side,0f,0f,0f))*g;
        return c+(FOut(side)*Mathf.Cos(a)+w*Mathf.Sin(a))*(V2C+V2Wyb(0f)+d);
    }
    static Vector3 V2SkN(int side,float u)
    {
        var a=V2Sk(side,u-.05f,0f,0f);var b=V2Sk(side,u+.05f,0f,0f);var n=Vector3.Cross(Vector3.up,b-a).normalized;return Vector3.Dot(n,V2Sk(side,u,0f,1f)-V2Sk(side,u,0f,0f))<0f?-n:n;
    }
    /// <summary>Górna krawędź lameli: 24 m, przy narożnikach rośnie łagodną falą.</summary>
    static float V2Gora(int side,float u)
    {
        float e=V2Pol(side)-Mathf.Abs(u),dl=side<2?38f:32f;return G1Top-.02f+V2Kor*V2S(1f-Mathf.Max(0f,e)/dl);
    }
    static List<float> V2Kroki(int side,float a,float b,float gesto)
    {
        var L=new List<float>();float h=V2Pol(side),u=a;L.Add(a);
        while(u<b-.01f){float e=h-Mathf.Abs(u);float k=e<V2Rb+8f?gesto:3f;if(e>V2Rb+7f&&h-Mathf.Abs(u+k)<V2Rb+7f&&u>0f)k=Mathf.Max(gesto,e-(V2Rb+7f));u=Mathf.Min(b,u+k);L.Add(u);}
        return L;
    }

    // tło za lamelami na wybrzuszeniach, tył i czapka korony, biała krawędź dachu
    static void V2Skora()
    {
        float krok=G1Bogata?.8f:1.6f;float yd=V2Ry+.9f,yt=G1Top-.10f;
        for(int side=0;side<4;side++)foreach(float g in new[]{-1f,1f})
        {
            float h=V2Pol(side),dl=side<2?38f:32f,u0=h-dl-.5f,u1=V2Kon(side);
            // front: tuż przy portalu korona nie wystaje i zostaje sama wstęga
            var us=V2Kroki(side,u0,u1,krok);
            for(int i=0;i+1<us.Count;i++)
            {
                float a=g*us[i],b=g*us[i+1],ea=h-us[i],eb=h-us[i+1];bool wyb=Mathf.Max(V2Wyb(ea),V2Wyb(eb))>.10f;
                float ga=V2Gora(side,a),gb=V2Gora(side,b),dol=wyb?yd:yt;var n=V2SkN(side,(a+b)*.5f);
                Q(gCinemaDark,V2Sk(side,a,dol,.035f),V2Sk(side,b,dol,.035f),V2Sk(side,b,gb,.035f),V2Sk(side,a,ga,.035f),n);
                if(Mathf.Max(ga,gb)>G1Top+.05f)Q(gCinemaDark,V2Sk(side,a,yt,-.16f),V2Sk(side,b,yt,-.16f),V2Sk(side,b,gb,-.16f),V2Sk(side,a,ga,-.16f),-n);
                if(wyb)   // zakrycie szczeliny między starą ścianą a bastionem, widoczne z góry
                {
                    Vector3 W(float u,float e)=>e>=0f?FP(side,u,G1Top+.01f,-.35f):FP(side,g*h,G1Top+.01f,-V2C);
                    Q(gCinemaDark,W(a,ea),W(b,eb),V2Sk(side,b,G1Top+.01f,-.15f),V2Sk(side,a,G1Top+.01f,-.15f),Vector3.up);
                }
            }
        }
        // biała krawędź korony, na froncie od miejsca, w którym opada za wstęgę
        for(int side=0;side<4;side++)
        {
            float k=V2Kon(side);
            if(side==0){V2Krawedz(0,-k,-33f,krok);V2Krawedz(0,33f,k,krok);}else V2Krawedz(side,-k,k,krok);
        }
    }
    static void V2Krawedz(int side,float a,float b,float krok)
    {
        var us=V2Kroki(side,a,b,krok);
        var pr=new[]{(new Vector2(-.18f,0f),new Vector2(1.12f,0f),vWsteg),(new Vector2(1.12f,0f),new Vector2(1.20f,.07f),vWsteg),(new Vector2(1.20f,.07f),new Vector2(1.20f,.22f),vWsteg),(new Vector2(1.20f,.22f),new Vector2(1.10f,.29f),vWsteg),(new Vector2(1.10f,.29f),new Vector2(-.18f,.29f),vWsteg),(new Vector2(-.18f,.29f),new Vector2(-.18f,0f),gCinemaDark)};
        for(int i=0;i+1<us.Count;i++)
        {
            float ua=us[i],ub=us[i+1],ga=V2Gora(side,ua),gb=V2Gora(side,ub);
            var sr=(V2Sk(side,ua,ga+.145f,.5f)+V2Sk(side,ub,gb+.145f,.5f))*.5f;
            foreach(var (p,q,mat) in pr)
            {
                Vector3 A=V2Sk(side,ua,ga+p.y,p.x),B_=V2Sk(side,ub,gb+p.y,p.x),C=V2Sk(side,ub,gb+q.y,q.x),D=V2Sk(side,ua,ga+q.y,q.x);
                var n=Vector3.Cross(B_-A,D-A);if(Vector3.Dot(n,(A+B_+C+D)*.25f-sr)<0f)n=-n;Q(mat,A,B_,C,D,n.normalized);
            }
        }
        foreach(float uk in new[]{a,b})if(Mathf.Abs(uk)<V2Pol(side)){float gk=V2Gora(side,uk);var n=(V2Sk(side,uk+(uk==a?-1f:1f),0f,0f)-V2Sk(side,uk,0f,0f)).normalized;Q(vWsteg,V2Sk(side,uk,gk,-.18f),V2Sk(side,uk,gk,1.15f),V2Sk(side,uk,gk+.29f,1.15f),V2Sk(side,uk,gk+.29f,-.18f),n);}
    }

    // podniebienie daszku nad wejściem: dębowe listwy wzdłuż frontu, dwie linie światła i oczka
    static void V2Podniebienie()
    {
        float U=20.3f;int n=0;
        for(float o=G1HallFront+.35f;o<7.55f;o+=G1Bogata?.24f:.48f,n++)
        {
            float U1=Mathf.Min(U,21.2f);
            // skrajne listwy krótsze, bo nos daszku zawija się łukiem ku ścianie
            while(U1>4f&&V2WstO(U1)+V2Rd-1.25f<o)U1-=.4f;
            if(U1<=4f)break;
            float w=G1Bogata?.13f:.26f,y=V2WstY(0,0f)+.02f+(o+9f)/(V2WstO(0f)+V2Rd+8f)*.0f;
            B(n%6==3?led:gOak,-U1,U1,y-(n%6==3?.10f:.16f),y-.02f,G1HD+o-w*.5f,G1HD+o+w*.5f);
        }
    }
}
