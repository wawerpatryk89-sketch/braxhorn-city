using System;
using System.Collections.Generic;
using UnityEngine;

// GALERIA GŁÓWNA V2 (właściciel 23.12.2026 00:21–00:26: „weź do Blendera tę galerię handlową i popraw na lepszą, z zewnątrz i w środku”, „sprawdź każdy
// zakamarek”, pod następną aktualizację). ELEWACJA: zamiast białej kratki z pilastrów i pojedynczych czerwonych żeber
//  · biała wstęga dookoła budynku, która przy głównym wejściu wznosi się i zamyka nad nim jak portal, pod nią linia światła,
//  · na ciemnych ścianach żaluzje z pionowych lameli o zmiennej głębokości (fala), z czerwonym pasem idącym za wstęgą,
//  · wejście między pochylonymi czarnymi ostrzami z czerwoną krawędzią.
// Kolory właściciela: czarny, biały, czerwony. Obrys działki, drzwi, okna i kolizje parteru bez zmian.
public static partial class BraxChampionsD2
{
    public static bool G1V2=true;
    /// <summary>Windows: gęstsze lamele i zieleń. Android: ta sama architektura, mniej trójkątów.</summary>
    public static bool G1Bogata=>System.IO.Directory.Exists("Assets/Windows")||Environment.GetEnvironmentVariable("G1_BOGATA")=="1";
    static float V2S(float t){t=Mathf.Clamp01(t);return t*t*(3f-2f*t);}
    static Material vBialy,vCzarny,vCzerwony,vWsteg,vLamela;
    static void V2Materialy()
    {
        vBialy=S("g1v2_white_composite",new Color(.95f,.95f,.95f),.42f,.08f,new Color(.05f,.05f,.05f));
        vWsteg=S("g1v2_ribbon_white",new Color(.96f,.96f,.96f),.30f,.10f,new Color(.07f,.07f,.07f));
        vCzarny=S("g1v2_black_anodised_blade",new Color(.10f,.105f,.115f),.34f,.70f);
        vLamela=S("g1v2_blade_graphite",new Color(.205f,.21f,.225f),.36f,.62f);
        vCzerwony=S("g1v2_red_blade",new Color(.80f,.045f,.06f),.38f,.30f,new Color(.16f,.0f,.01f));
    }

    // ---- wstęga: wysokość spodu nad planem i odsunięcie od ściany północnej (u wzdłuż frontu)
    const float V2Ry=11.8f,V2RyG=24.0f,V2Rh=1.12f,V2Rd=2.5f;
    static float V2Wznios(float u)=>V2S((46f-Mathf.Abs(u))/24f);
    static float V2WstY(int side,float u)=>side==0?Mathf.Lerp(V2Ry,V2RyG,V2Wznios(u)):V2Ry;
    static float V2WstO(float u)=>6.9f*V2S((44f-Mathf.Abs(u))/25f);

    struct V2Klatka{public Vector3 p,n;public float y,o,s;}
    static List<V2Klatka> V2Sciezka()
    {
        var L=new List<V2Klatka>();float s=0f;Vector3 ost=Vector3.zero;bool jest=false;
        void Dod(Vector3 p,Vector3 n,float y,float o){var q=p+n*(o+1.2f)+Vector3.up*y;if(jest)s+=(q-ost).magnitude;ost=q;jest=true;L.Add(new V2Klatka{p=p,n=n,y=y,o=o,s=s});}
        // boki po kolei: zachód (z południa na północ), front, wschód, tył; na rogach nos wstęgi idzie po okręgu wokół bastionu
        foreach(var (side,g) in new[]{(2,1f),(0,1f),(3,-1f),(1,-1f)})
        {
            float h=V2Pol(side),u=-h;var us=new List<float>();
            while(u<h-.01f){us.Add(u);float au=Mathf.Abs(u),k=side==0&&au<48f||h-au<V2Rn+7f?1f:4f;u+=k;}
            us.Add(h);
            foreach(float x in us)Dod(FP(side,g*x,0f,0f),FOut(side),V2WstY(side,g*x),(side==0?V2WstO(x):0f)+V2NosO(h-Mathf.Abs(x)));
            var c=FP(side,g*h,0f,-V2C);var n0=FOut(side);var n1=side==2?Vector3.forward:side==0?Vector3.right:side==3?Vector3.back:Vector3.left;
            int na=G1Bogata?12:7;for(int i=1;i<na;i++){var n=Vector3.Slerp(n0,n1,(float)i/na).normalized;Dod(c+n*V2C,n,V2Ry,V2NosO(0f));}
        }
        Dod(FP(2,-V2Pol(2),0f,0f),Vector3.left,V2Ry,V2NosO(0f));
        return L;
    }
    static void V2Wstega()
    {
        var L=V2Sciezka();
        // przekrój (o na zewnątrz, h w górę), od ściany pod spodem przez nos do ściany na górze; grupy: spód czarny, światło, spód biały + nos + wierzch
        float d=V2Rd,h=V2Rh;
        var pr=new List<(Vector2 a,Vector2 b,Material m,bool gl)>{
            (new Vector2(-9f,.02f),new Vector2(d-1.05f,.22f),vCzarny,false),
            (new Vector2(d-1.05f,.22f),new Vector2(d-.90f,.25f),led,false),
            (new Vector2(d-.90f,.25f),new Vector2(d-.22f,.38f),vWsteg,false)};
        const int N=5;for(int i=0;i<N;i++){float a0=-Mathf.PI*.42f+Mathf.PI*.84f*i/N,a1=-Mathf.PI*.42f+Mathf.PI*.84f*(i+1)/N;float r=(h-.12f-.38f)*.5f,yc=.38f+r;pr.Add((new Vector2(d-.22f+.26f*Mathf.Cos(a0)-.26f*Mathf.Cos(Mathf.PI*.42f),yc+r*Mathf.Sin(a0)/Mathf.Sin(Mathf.PI*.42f)),new Vector2(d-.22f+.26f*Mathf.Cos(a1)-.26f*Mathf.Cos(Mathf.PI*.42f),yc+r*Mathf.Sin(a1)/Mathf.Sin(Mathf.PI*.42f)),vWsteg,true));}
        pr.Add((new Vector2(d-.22f,h-.12f),new Vector2(-9f,h),vWsteg,false));
        Vector3 P(V2Klatka k,Vector2 q){float o=q.x<-5f?.02f:k.o+q.x;return k.p+k.n*o+Vector3.up*(k.y+q.y);}
        foreach(var (a,b,mat,gl) in pr)
        {
            var v=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<L.Count;i++)
            {
                int i0=Mathf.Max(0,i-1),i1=Mathf.Min(L.Count-1,i+1);
                foreach(var q in new[]{a,b})
                {
                    var wz=P(L[i1],q)-P(L[i0],q);if(wz.sqrMagnitude<1e-6f)wz=Vector3.Cross(Vector3.up,L[i].n);
                    Vector3 pop;                                                                    // w poprzek pasa
                    if(gl){float m=.05f;var c0=new Vector2(d-.62f,(h+.26f)*.5f);var od=(q-c0);pop=(L[i].n*od.x*.9f+Vector3.up*od.y).normalized;var n0=(pop-wz.normalized*Vector3.Dot(pop,wz.normalized)).normalized;v.Add(P(L[i],q));nn.Add(n0);uv.Add(new Vector2(L[i].s,q.y));continue;}
                    pop=P(L[i],b)-P(L[i],a);var n=Vector3.Cross(pop,wz).normalized;if(Vector3.Dot(n,Vector3.up)*(a.y>h*.6f?1f:-1f)<0f)n=-n;
                    v.Add(P(L[i],q));nn.Add(n);uv.Add(new Vector2(L[i].s,q.x));
                }
            }
            for(int i=0;i+1<L.Count;i++)
            {
                int k=i*2;var n=nn[k]+nn[k+3];
                if(Vector3.Dot(Vector3.Cross(v[k+1]-v[k],v[k+3]-v[k]),n)>0f)t.AddRange(new[]{k,k+1,k+3,k,k+3,k+2});else t.AddRange(new[]{k,k+3,k+1,k,k+2,k+3});
            }
            m.Siatka(mat,v,nn,uv,t);
        }
    }

    // ---- lamele: pionowe ostrza co p metrów, głębokość faluje wzdłuż ściany i z wysokością; pas czerwony idzie nad wstęgą
    static float V2Okno(int side,float u,float y)   // 1 na polach napisów (płytko i ciemno), 0 poza nimi
    {
        float R(float u0,float u1,float y0,float y1,float w)=>V2S(Mathf.Min(Mathf.Min((u-u0)/w+1f,(u1-u)/w+1f),Mathf.Min((y-y0)/w+1f,(y1-y)/w+1f)));
        if(side==0)return Mathf.Max(R(-67f,-54.5f,15.0f,21.4f,2.0f),Mathf.Max(R(62f,78f,7.2f,11.6f,2f),R(57.5f,67.5f,13.6f,22.6f,2.5f)));
        if(side==2)return R(-36f,22f,15.2f,19.4f,2.5f);
        return 0f;
    }
    static float V2Gleb(int side,float u,float y)
    {
        float f=.5f+.5f*Mathf.Sin(u*.16f+y*.24f+side*1.7f)*Mathf.Cos(u*.055f-y*.10f+side);
        f=.16f+.78f*f*f;f=Mathf.Lerp(f,.42f+.20f*Mathf.Sin(y*.42f),V2S((Mathf.Abs(u)-V2Pol(side)+3f)/(V2Lp+3f)));   // na środku łuku obie ściany mają tę samą głębokość
        return Mathf.Lerp(f,.12f,V2Okno(side,u,y));
    }
    static void V2Lamele(int side,float u0,float u1,Func<float,float> dol,Func<float,float> szczyt,float p,bool skora=true)
    {
        int n=Mathf.RoundToInt((u1-u0)/p);float sz=.11f;
        for(int i=0;i<n;i++)
        {
            float u=u0+(i+.5f)*(u1-u0)/n,y0=dol(u),gora=szczyt(u);if(gora-y0<.5f)continue;
            Vector3 F(float uu,float y,float d)=>skora?V2Sk(side,uu,y,d):FP(side,uu,y,d);var na=skora?V2SkN(side,u):FOut(side);
            float ws=V2WstY(side,u)+V2Rh;bool nad=side!=0||Mathf.Abs(u)>21f;
            // granice: czerwony pas 0,55–2,1 m nad wstęgą (rośnie ku wejściu)
            float grub=side==0?1.0f+1.3f*V2Wznios(u):.9f,r0=ws+.45f,r1=r0+grub;
            var ys=new List<float>();int seg=Mathf.Max(2,Mathf.RoundToInt((gora-y0)/(G1Bogata?1.3f:2.6f)));for(int k=0;k<=seg;k++)ys.Add(Mathf.Lerp(y0,gora,(float)k/seg));
            if(nad){foreach(float g in new[]{r0,r1})if(g>y0+.05f&&g<gora-.05f)ys.Add(g);ys.Sort();}
            for(int k=0;k+1<ys.Count;k++)
            {
                float a=ys[k],b=ys[k+1];if(b-a<.01f)continue;float ym=(a+b)*.5f;bool cz=nad&&ym>r0&&ym<r1&&V2Okno(side,u,ym)<.4f;var mat=cz?vCzerwony:vLamela;
                float da=.05f+V2Gleb(side,u,a)+(cz?.05f:0f),db=.05f+V2Gleb(side,u,b)+(cz?.05f:0f);
                Vector3 A=F(u-sz*.5f,a,da),B_=F(u+sz*.5f,a,da),C=F(u+sz*.5f,b,db),D=F(u-sz*.5f,b,db);
                Q(mat,A,B_,C,D,na);
                Vector3 a0=F(u-sz*.5f,a,.05f),b0=F(u+sz*.5f,a,.05f),c0=F(u+sz*.5f,b,.05f),d0=F(u-sz*.5f,b,.05f);
                var wzdl=(F(u+.05f,0,0)-F(u-.05f,0,0)).normalized;
                Q(mat,a0,A,D,d0,-wzdl);Q(mat,b0,B_,C,c0,wzdl);
                if(k==0)Q(mat,a0,b0,B_,A,Vector3.down);
            }
        }
    }
    static void V2Skos(Material mat,Vector3[] d,Vector3[] g)   // graniastosłup: 4 punkty dołu i 4 góry w tej samej kolejności
    {
        var sr=Vector3.zero;foreach(var q in d)sr+=q;foreach(var q in g)sr+=q;sr/=8f;
        void S4(Vector3 a,Vector3 b,Vector3 c,Vector3 e){Q(mat,a,b,c,e,(a+b+c+e)*.25f-sr);}
        for(int i=0;i<4;i++){int j=(i+1)%4;S4(d[i],d[j],g[j],g[i]);}S4(d[0],d[1],d[2],d[3]);S4(g[0],g[1],g[2],g[3]);
    }
    static void V2Elewacja()
    {
        V2Materialy();
        float p=G1Bogata?.50f:1.0f,top=G1Top-.02f;
        // front: bloki narożne od 5,3 m, nad sklepami od gzymsu; pod wznoszącą się wstęgą też
        float G0(float u)=>V2Gora(0,u);float G1_(float u)=>V2Gora(1,u);float G2(float u)=>V2Gora(2,u);float G3(float u)=>V2Gora(3,u);
        V2Lamele(0,-84.6f,-55.3f,u=>5.35f,u=>12.30f,p,false);V2Lamele(0,55.3f,84.6f,u=>5.35f,u=>12.30f,p,false);   // pod wstęgą ściana zostaje płaska
        V2Lamele(0,-V2Kon(0),-20.6f,u=>12.55f,G0,p);V2Lamele(0,20.6f,V2Kon(0),u=>12.55f,G0,p);
        V2Lamele(2,-V2Kon(2),V2Kon(2),u=>12.55f,G2,p*1.2f);V2Lamele(3,-V2Kon(3),V2Kon(3),u=>12.55f,G3,p*1.2f);V2Lamele(1,-V2Kon(1),V2Kon(1),u=>12.55f,G1_,p*1.4f);
        V2Skora();V2Podniebienie();
        // w starej elewacji szczeliny między polami okładziny zasłaniały pilastry i gzyms: domknięte czarnym tłem
        foreach(var (a,b) in new[]{(-55.5f,-54.5f),(-20.5f,-20f),(20f,20.5f),(54.5f,55.5f)})FB(gCinemaDark,0,a,b,0f,G1Top,-.27f,.03f);
        foreach(var (sd,a,b) in new[]{(0,-54.5f,-20.5f),(0,20.5f,54.5f),(1,-30f,30f)})FB(gCinemaDark,sd,a,b,G1Top-.81f,G1Top,-.27f,.03f);
        V2FalaSwiatla(top);
        // czerwony pas także na tle za lamelami: widać go z daleka, gdy gra rysuje uproszczoną bryłę bez cienkich ostrzy
        void Pas(int sd,float a,float b)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt((b-a)/1.5f));
            for(int i=0;i<n;i++)
            {
                float u0=Mathf.Lerp(a,b,(float)i/n),u1=Mathf.Lerp(a,b,(i+1f)/n);
                float D0(float u)=>V2WstY(sd,u)+V2Rh+.45f;float Gr(float u)=>Mathf.Min(top-.05f,D0(u)+(sd==0?1.0f+1.3f*V2Wznios(u):.9f));
                if(V2Okno(sd,(u0+u1)*.5f,D0((u0+u1)*.5f)+.5f)>.4f||D0(u0)>top-.3f||D0(u1)>top-.3f)continue;
                Q(vCzerwony,V2Sk(sd,u0,D0(u0),.075f),V2Sk(sd,u1,D0(u1),.075f),V2Sk(sd,u1,Gr(u1),.075f),V2Sk(sd,u0,Gr(u0),.075f),V2SkN(sd,(u0+u1)*.5f));
            }
        }
        Pas(0,-V2Kon(0),-21f);Pas(0,21f,V2Kon(0));Pas(1,-V2Kon(1),V2Kon(1));Pas(2,-V2Kon(2),V2Kon(2));Pas(3,-V2Kon(3),V2Kon(3));
        V2Wstega();
        // pochylone ostrza wejścia: czarne, z czerwonym licem od strony drzwi i linią światła na krawędzi
        foreach(float g in new[]{-1f,1f})
        {
            Vector3 P(float u,float y,float o)=>new Vector3(g*u,y,G1HD+o);
            float yt=V2WstY(0,24f)+.6f;
            var d=new[]{P(21.0f,-.05f,.06f),P(22.5f,-.05f,.06f),P(22.5f,-.05f,4.6f),P(21.0f,-.05f,4.1f)};var q=new[]{P(22.6f,yt,.06f),P(24.3f,yt,.06f),P(24.3f,yt,7.9f),P(22.6f,yt,7.5f)};
            V2Skos(vCzarny,d,q);
            Vector3 W(Vector3 a,float du,float dz)=>a+new Vector3(g*du,0,dz);
            V2Skos(vCzerwony,new[]{W(d[0],-.09f,.25f),W(d[0],-.002f,.25f),W(d[3],-.002f,-.20f),W(d[3],-.09f,-.20f)},new[]{W(q[0],-.09f,.25f),W(q[0],-.002f,.25f),W(q[3],-.002f,-.20f),W(q[3],-.09f,-.20f)});
            V2Skos(led,new[]{W(d[3],-.02f,-.13f),W(d[3],-.02f,-.05f),W(d[3],-.10f,-.05f),W(d[3],-.10f,-.13f)},new[]{W(q[3],-.02f,-.13f),W(q[3],-.02f,-.05f),W(q[3],-.10f,-.05f),W(q[3],-.10f,-.13f)});
            Col(Mathf.Min(g*21f,g*22.8f),Mathf.Max(g*21f,g*22.8f),0f,6f,G1HD+.05f,G1HD+5.1f,"ostrze wejścia");
        }
        // linie światła w posadzce od placu do drzwi
        foreach(float x in new[]{-13f,13f})Flat(Inlay(led),x-.05f,x+.05f,G1HD+5.2f,G1SiteZ1-1f,WalkY+.012f);
    }
}
