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
    static float V2WstO(float u)=>2.75f*V2S((40f-Mathf.Abs(u))/18f);

    struct V2Klatka{public Vector3 p,n;public float y,o,s;}
    static List<V2Klatka> V2Sciezka()
    {
        var L=new List<V2Klatka>();float s=0f;Vector3 ost=Vector3.zero;bool jest=false;
        void Dod(Vector3 p,Vector3 n,float y,float o){var q=p+n*(o+1.2f)+Vector3.up*y;if(jest)s+=(q-ost).magnitude;ost=q;jest=true;L.Add(new V2Klatka{p=p,n=n,y=y,o=o,s=s});}
        void Naroze(Vector3 c,Vector3 a,Vector3 b){for(int i=1;i<8;i++)Dod(c,Vector3.Slerp(a,b,i/8f).normalized,V2Ry,0f);}
        // zachód (od południa), front, wschód, tył
        for(int i=0;i<=8;i++)Dod(new Vector3(-G1HW,0,Mathf.Lerp(-G1HD,G1HD,i/8f)),Vector3.left,V2Ry,0f);
        Naroze(new Vector3(-G1HW,0,G1HD),Vector3.left,Vector3.forward);
        for(float u=-G1HW;u<=G1HW+.01f;u+=Mathf.Abs(u)<47f?1f:u<-47f&&u+9.5f<-46f?9.5f:u>=47f?9.5f:1f)Dod(new Vector3(u,0,G1HD),Vector3.forward,V2WstY(0,u),V2WstO(u));
        if(L[L.Count-1].p.x<G1HW-.01f)Dod(new Vector3(G1HW,0,G1HD),Vector3.forward,V2Ry,0f);
        Naroze(new Vector3(G1HW,0,G1HD),Vector3.forward,Vector3.right);
        for(int i=0;i<=8;i++)Dod(new Vector3(G1HW,0,Mathf.Lerp(G1HD,-G1HD,i/8f)),Vector3.right,V2Ry,0f);
        Naroze(new Vector3(G1HW,0,-G1HD),Vector3.right,Vector3.back);
        for(int i=0;i<=8;i++)Dod(new Vector3(Mathf.Lerp(G1HW,-G1HW,i/8f),0,-G1HD),Vector3.back,V2Ry,0f);
        Naroze(new Vector3(-G1HW,0,-G1HD),Vector3.back,Vector3.left);
        Dod(new Vector3(-G1HW,0,-G1HD),Vector3.left,V2Ry,0f);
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
        if(side==0)return Mathf.Max(R(-80f,-60f,14.2f,20.8f,2.5f),Mathf.Max(R(62f,78f,7.2f,11.6f,2f),R(65f,75f,13.6f,22.6f,2.5f)));
        if(side==2)return R(-49f,9f,15.2f,19.4f,2.5f);
        return 0f;
    }
    static float V2Gleb(int side,float u,float y)
    {
        float f=.5f+.5f*Mathf.Sin(u*.16f+y*.24f+side*1.7f)*Mathf.Cos(u*.055f-y*.10f+side);
        return Mathf.Lerp(.16f+.78f*f*f,.12f,V2Okno(side,u,y));
    }
    static void V2Lamele(int side,float u0,float u1,Func<float,float> dol,float gora,float p)
    {
        int n=Mathf.RoundToInt((u1-u0)/p);float sz=.11f;
        for(int i=0;i<n;i++)
        {
            float u=u0+(i+.5f)*(u1-u0)/n,y0=dol(u);if(gora-y0<.5f)continue;
            float ws=V2WstY(side,u)+V2Rh;bool nad=side!=0||Mathf.Abs(u)>21f;
            // granice: czerwony pas 0,55–2,1 m nad wstęgą (rośnie ku wejściu)
            float grub=side==0?1.0f+1.3f*V2Wznios(u):.9f,r0=ws+.45f,r1=r0+grub;
            var ys=new List<float>();int seg=Mathf.Max(2,Mathf.RoundToInt((gora-y0)/(G1Bogata?1.3f:2.6f)));for(int k=0;k<=seg;k++)ys.Add(Mathf.Lerp(y0,gora,(float)k/seg));
            if(nad){foreach(float g in new[]{r0,r1})if(g>y0+.05f&&g<gora-.05f)ys.Add(g);ys.Sort();}
            for(int k=0;k+1<ys.Count;k++)
            {
                float a=ys[k],b=ys[k+1];if(b-a<.01f)continue;float ym=(a+b)*.5f;bool cz=nad&&ym>r0&&ym<r1&&V2Okno(side,u,ym)<.4f;var mat=cz?vCzerwony:vLamela;
                float da=.05f+V2Gleb(side,u,a)+(cz?.05f:0f),db=.05f+V2Gleb(side,u,b)+(cz?.05f:0f);
                Vector3 A=FP(side,u-sz*.5f,a,da),B_=FP(side,u+sz*.5f,a,da),C=FP(side,u+sz*.5f,b,db),D=FP(side,u-sz*.5f,b,db);
                Q(mat,A,B_,C,D,FOut(side));
                Vector3 a0=FP(side,u-sz*.5f,a,.05f),b0=FP(side,u+sz*.5f,a,.05f),c0=FP(side,u+sz*.5f,b,.05f),d0=FP(side,u-sz*.5f,b,.05f);
                var wzdl=(FP(side,u+1f,0,0)-FP(side,u,0,0)).normalized;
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
        V2Lamele(0,-84.6f,-55.3f,u=>5.35f,top,p);V2Lamele(0,55.3f,84.6f,u=>5.35f,top,p);
        V2Lamele(0,-55.1f,-20.6f,u=>12.55f,top,p);V2Lamele(0,20.6f,55.1f,u=>12.55f,top,p);
        V2Lamele(2,-54.6f,25.8f,u=>12.55f,top,p*1.2f);V2Lamele(2,26.2f,54.6f,u=>12.55f,top,p*1.2f);
        V2Lamele(3,-54.6f,54.6f,u=>12.55f,top,p*1.2f);V2Lamele(1,-84.6f,84.6f,u=>12.55f,top,p*1.4f);
        // w starej elewacji szczeliny między polami okładziny zasłaniały pilastry i gzyms: domknięte czarnym tłem
        foreach(var (a,b) in new[]{(-55.5f,-54.5f),(-20.5f,-20f),(20f,20.5f),(54.5f,55.5f)})FB(gCinemaDark,0,a,b,0f,G1Top,-.27f,.03f);
        foreach(var (sd,a,b) in new[]{(0,-54.5f,-20.5f),(0,20.5f,54.5f),(1,-30f,30f)})FB(gCinemaDark,sd,a,b,G1Top-.81f,G1Top,-.27f,.03f);
        // świetlne kreski między lamelami frontu, nierówne jak kod kreskowy
        var r=new System.Random(1123);
        foreach(float g in new[]{-1f,1f})for(int i=0;i<9;i++)
        {
            float u=g*(27f+i*6.1f+(float)r.NextDouble()*2.4f),y0=V2WstY(0,u)+V2Rh+3.2f+(float)r.NextDouble()*2.5f,y1=Mathf.Min(top-.6f,y0+2f+(float)r.NextDouble()*4.5f);u=Mathf.Round(u/p)*p;
            if(y1-y0<1f||V2Okno(0,u,(y0+y1)*.5f)>.05f)continue;FB(led,0,u-.03f,u+.03f,y0,y1,.05f,.09f);
        }
        // czerwony pas także na tle za lamelami: widać go z daleka, gdy gra rysuje uproszczoną bryłę bez cienkich ostrzy
        void Pas(int sd,float a,float b)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt((b-a)/(sd==0?1.5f:9f)));
            for(int i=0;i<n;i++)
            {
                float u0=Mathf.Lerp(a,b,(float)i/n),u1=Mathf.Lerp(a,b,(i+1f)/n);
                float D0(float u)=>V2WstY(sd,u)+V2Rh+.45f;float G0(float u)=>Mathf.Min(top-.05f,D0(u)+(sd==0?1.0f+1.3f*V2Wznios(u):.9f));
                if(V2Okno(sd,(u0+u1)*.5f,D0((u0+u1)*.5f)+.5f)>.4f||D0(u0)>top-.3f||D0(u1)>top-.3f)continue;
                Q(vCzerwony,FP(sd,u0,D0(u0),.075f),FP(sd,u1,D0(u1),.075f),FP(sd,u1,G0(u1),.075f),FP(sd,u0,G0(u0),.075f),FOut(sd));
            }
        }
        Pas(0,-84.6f,-21f);Pas(0,21f,84.6f);Pas(1,-84.6f,84.6f);Pas(2,-54.6f,54.6f);Pas(3,-54.6f,54.6f);
        V2Wstega();
        // pochylone ostrza wejścia: czarne, z czerwonym licem od strony drzwi i linią światła na krawędzi
        foreach(float g in new[]{-1f,1f})
        {
            Vector3 P(float u,float y,float o)=>new Vector3(g*u,y,G1HD+o);
            float yt=V2WstY(0,24f)+.6f;
            var d=new[]{P(21.0f,-.05f,.06f),P(22.5f,-.05f,.06f),P(22.5f,-.05f,4.6f),P(21.0f,-.05f,4.1f)};var q=new[]{P(22.6f,yt,.06f),P(24.3f,yt,.06f),P(24.3f,yt,4.9f),P(22.6f,yt,4.6f)};
            V2Skos(vCzarny,d,q);
            Vector3 W(Vector3 a,float du,float dz)=>a+new Vector3(g*du,0,dz);
            V2Skos(vCzerwony,new[]{W(d[0],-.09f,.25f),W(d[0],-.002f,.25f),W(d[3],-.002f,-.20f),W(d[3],-.09f,-.20f)},new[]{W(q[0],-.09f,.25f),W(q[0],-.002f,.25f),W(q[3],-.002f,-.20f),W(q[3],-.09f,-.20f)});
            V2Skos(led,new[]{W(d[3],-.02f,-.13f),W(d[3],-.02f,-.05f),W(d[3],-.10f,-.05f),W(d[3],-.10f,-.13f)},new[]{W(q[3],-.02f,-.13f),W(q[3],-.02f,-.05f),W(q[3],-.10f,-.05f),W(q[3],-.10f,-.13f)});
            Col(Mathf.Min(g*21f,g*22.8f),Mathf.Max(g*21f,g*22.8f),0f,6f,G1HD+.05f,G1HD+4.6f,"ostrze wejścia");
        }
        // linie światła w posadzce od placu do drzwi
        foreach(float x in new[]{-13f,13f})Flat(Inlay(led),x-.05f,x+.05f,G1HD+5.2f,G1SiteZ1-1f,WalkY+.012f);
    }
}
