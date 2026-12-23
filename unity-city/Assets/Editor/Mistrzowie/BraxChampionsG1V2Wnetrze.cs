using System;
using System.Collections.Generic;
using UnityEngine;

// GALERIA GŁÓWNA V2, WNĘTRZE (właściciel 23.12.2026 00:21–00:26, pod następną aktualizację). Pasaże były puste: rząd ławek i gliniane doniczki,
// wszędzie ten sam sufit i takie same czarne witryny. Tutaj: wyspy z siedziskiem i zielenią, nad nimi podwieszone owale ze światłem, świetliste obręcze
// w atrium, zieleń na krawędzi galerii, słupy-drzewa w strefie restauracyjnej, własny portal każdego sklepu, wykończone zaplecze i magazyn.
// Nic tu nie sprzedaje ani nie udaje działającego stoiska. Kolory: czarny, biały, czerwony, drewno, zieleń.
public static partial class BraxChampionsD2
{
    static Material vLisc1,vLisc2,vLisc3,vZiemia,vLodyga,vOwal,vOwalBok,vKarton,vTasma,vPaleta,vSlup;
    static void V2MaterialyWnetrza()
    {
        vLisc1=Inside(S("g1v2_leaf_deep",new Color(.13f,.27f,.10f),.52f,0f),.95f);vLisc2=Inside(S("g1v2_leaf_mid",new Color(.22f,.40f,.14f),.50f,0f),.95f);vLisc3=Inside(S("g1v2_leaf_light",new Color(.36f,.52f,.20f),.55f,0f),.95f);
        vLodyga=Inside(S("g1v2_stem",new Color(.24f,.19f,.12f),.75f,0f),.9f);vZiemia=Inside(Tex("g1v2_bark","brown_mud_leaves_01",1.3f,new Color(.55f,.50f,.45f)),.9f);
        vOwal=Inside(S("g1v2_raft_black_satin",new Color(.05f,.05f,.055f),.28f,.25f),.9f);vOwalBok=Inside(S("g1v2_raft_red_lacquer",new Color(.72f,.035f,.05f),.22f,.10f,new Color(.12f,.0f,.005f)),.95f);
        vKarton=Inside(S("g1v2_carton",new Color(.60f,.45f,.30f),.88f,0f),.9f);vTasma=Inside(S("g1v2_carton_tape",new Color(.72f,.60f,.42f),.35f,0f),.9f);vPaleta=Inside(S("g1v2_pallet_wood",new Color(.66f,.53f,.37f),.85f,0f),.9f);
        vSlup=Inside(S("g1v2_column_white_satin",new Color(.90f,.90f,.89f),.34f,.05f),.9f);
        if(!vBialy)V2Materialy();
    }

    // ---- obrys toru (prostokąt z półkolami), profile dookoła niego
    static List<(Vector2 p,Vector2 n)> V2Tor(float L,float W,int seg)
    {
        var o=new List<(Vector2,Vector2)>();float r=W*.5f,h=Mathf.Max(0f,L*.5f-r);
        for(int s=0;s<2;s++)for(int i=0;i<=seg;i++){float a=(s==0?-Mathf.PI*.5f:Mathf.PI*.5f)+Mathf.PI*i/seg;var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));o.Add((new Vector2(s==0?h:-h,0)+n*r,n));}
        return o;
    }
    static Vector3 V2Pkt(Vector3 c,bool wzdluzX,Vector2 q,float y)=>wzdluzX?new Vector3(c.x+q.x,c.y+y,c.z+q.y):new Vector3(c.x-q.y,c.y+y,c.z+q.x);
    static void V2Profil(Material mat,List<(Vector2 p,Vector2 n)> o,Vector3 c,bool wx,params float[] oy)
    {
        for(int k=0;k+3<oy.Length;k+=2)
        {
            float oa=oy[k],ya=oy[k+1],ob=oy[k+2],yb=oy[k+3];var pn=new Vector2(yb-ya,-(ob-oa)).normalized;
            var v=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();float s=0f;
            for(int i=0;i<=o.Count;i++)
            {
                var (p,n)=o[i%o.Count];if(i>0)s+=(p-o[i-1].p).magnitude;
                var n3=V2Pkt(Vector3.zero,wx,n*pn.x,pn.y);
                v.Add(V2Pkt(c,wx,p+n*oa,ya));v.Add(V2Pkt(c,wx,p+n*ob,yb));nn.Add(n3);nn.Add(n3);uv.Add(new Vector2(s,ya+oa));uv.Add(new Vector2(s,yb+ob+(Mathf.Abs(yb-ya)<.001f&&oa==ob?.01f:0f)));
            }
            for(int i=0;i<o.Count;i++){int q=i*2;if(Vector3.Dot(Vector3.Cross(v[q+1]-v[q],v[q+3]-v[q]),nn[q]+nn[q+2])>0f)t.AddRange(new[]{q,q+1,q+3,q,q+3,q+2});else t.AddRange(new[]{q,q+3,q+1,q,q+2,q+3});}
            m.Siatka(mat,v,nn,uv,t);
        }
    }
    static void V2Plyta(Material mat,List<(Vector2 p,Vector2 n)> o,Vector3 c,bool wx,float off,float y,bool gora)
    {
        var sr=V2Pkt(c,wx,Vector2.zero,y);var n=gora?Vector3.up:Vector3.down;
        for(int i=0;i<o.Count;i++){var a=o[i];var b=o[(i+1)%o.Count];T(mat,sr,V2Pkt(c,wx,a.p+a.n*off,y),V2Pkt(c,wx,b.p+b.n*off,y),n);}
    }

    // ---- zieleń: liście jako łukowate paski z dwóch stron; rodzaj 0 = trawiasta kępa, 1 = szerokolistna wysoka, 2 = pnącze w dół
    static void V2Lisc(Material mat,Vector3 p,Vector3 dir,float dl,float szer,float opad,int seg)
    {
        var bok=Vector3.Cross(Vector3.up,new Vector3(dir.x,0,dir.z)).normalized;if(bok.sqrMagnitude<.1f)bok=Vector3.right;
        var a=p;var v=dir.normalized;Vector3 pl=a,pr=a;
        for(int i=1;i<=seg;i++)
        {
            float t=(float)i/seg,w=szer*Mathf.Sin(Mathf.PI*Mathf.Clamp01(.12f+t*.88f));v=(v+Vector3.down*opad/seg).normalized;a+=v*dl/seg;
            var l=a-bok*w*.5f;var r=a+bok*w*.5f;
            if(i==1){m.Triangle(mat,p,l,r);m.Triangle(mat,p,r,l);}
            else if(i==seg){m.Triangle(mat,pl,a,pr);m.Triangle(mat,pl,pr,a);}
            else{m.Quad(mat,pl,l,r,pr);m.Quad(mat,pr,r,l,pl);}
            pl=l;pr=r;
        }
    }
    static void V2Roslina(Vector3 p,int rodzaj,float skala,int ziarno)
    {
        var r=new System.Random(ziarno*7919+17);float R(float a,float b)=>a+(float)r.NextDouble()*(b-a);var mt=new[]{vLisc1,vLisc2,vLisc3};float g=G1Bogata?1f:.6f;
        if(rodzaj==0)
        {
            int n=Mathf.RoundToInt(22*g);for(int i=0;i<n;i++){float a=R(0,6.283f),s=R(.25f,.75f);V2Lisc(mt[r.Next(3)],p+new Vector3(R(-.05f,.05f),0,R(-.05f,.05f))*skala,new Vector3(Mathf.Cos(a)*s,1f,Mathf.Sin(a)*s),R(.55f,.95f)*skala,R(.045f,.07f)*skala,R(.9f,1.7f),G1Bogata?4:3);}
        }
        else if(rodzaj==1)
        {
            int n=Mathf.RoundToInt(13*g);for(int i=0;i<n;i++)
            {
                float a=i*2.4f+R(-.3f,.3f),h=R(.55f,1.45f)*skala,s=R(.18f,.42f);var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var k=p+d*h*s+Vector3.up*h;
                m.Tube(vLodyga,p,k,.010f*skala,4);V2Lisc(mt[r.Next(3)],k,(d+Vector3.up*.55f),R(.42f,.66f)*skala,R(.20f,.30f)*skala,R(.8f,1.5f),4);
            }
        }
        else
        {
            int n=G1Bogata?5:3;for(int i=0;i<n;i++)
            {
                float x=R(-.09f,.09f),z=R(-.22f,.22f),dl=R(.55f,1.55f)*skala;int k=Mathf.RoundToInt(dl/(G1Bogata?.085f:.14f));
                for(int j=0;j<k;j++){float a=R(0,6.283f);V2Lisc(mt[r.Next(3)],p+new Vector3(x+Mathf.Sin(j*.9f+i)*.02f,.03f-j*dl/k,z+Mathf.Cos(j*.8f)*.015f),new Vector3(Mathf.Cos(a),.15f,Mathf.Sin(a)),R(.13f,.20f),R(.085f,.12f),1.1f,3);}
            }
        }
    }

    // ---- wyspa: siedzisko dookoła, w środku donica z zielenią; na posadzce ciemny pas
    static void V2Wyspa(float x,float y,float z,float L,float W,bool wx,int ziarno,bool zewn=false)
    {
        var o=V2Tor(L,W,G1Bogata?12:7);var c=new Vector3(x,y,z);
        V2Profil(gCinemaDark,o,c,wx,-.22f,.0f,-.22f,.38f);V2Profil(led,o,c,wx,-.212f,.325f,-.212f,.355f);
        V2Profil(zewn?benchWood:gOak,o,c,wx,-.56f,.385f,-.03f,.385f,0f,.405f,0f,.435f,-.03f,.455f,-.56f,.455f);
        V2Profil(vOwal,o,c,wx,-.56f,.455f,-.52f,.80f,-.54f,.82f,-.63f,.82f,-.65f,.80f,-.65f,.70f);
        V2Plyta(vZiemia,o,c,wx,-.65f,.73f,true);
        if(!zewn)V2Profil(Inlay(gMallBand),o,c,wx,.95f,.012f,.45f,.012f);
        float hl=L*.5f-.75f,hw=W*.5f-.75f;var r=new System.Random(ziarno);int n=Mathf.Max(4,Mathf.RoundToInt(hl*2f/(G1Bogata?.30f:.46f)));
        for(int i=0;i<n;i++)
        {
            float t=n>1?(float)i/(n-1):.5f,u=Mathf.Lerp(-hl,hl,t),w=((float)r.NextDouble()*2f-1f)*Mathf.Max(0f,hw);
            V2Roslina(V2Pkt(c,wx,new Vector2(u,w),.72f),i%3==1?1:0,i%3==1?(float)(.85+.35*r.NextDouble()):(float)(.7+.3*r.NextDouble()),ziarno*31+i);
        }
        float dx=wx?L:W,dz=wx?W:L;
        Col(x-dx*.5f+.56f,x+dx*.5f-.56f,y,y+1.1f,z-dz*.5f+.56f,z+dz*.5f-.56f,"donica wyspy");Col(x-dx*.5f+.1f,x+dx*.5f-.1f,y,y+.45f,z-dz*.5f+.1f,z+dz*.5f-.1f,"siedzisko wyspy");
        int ms=Mathf.FloorToInt((L-W)/.85f);
        for(int k=0;k<ms;k++)foreach(float s in new[]{-1f,1f}){var q=V2Pkt(c,wx,new Vector2((k-(ms-1)*.5f)*.85f,s*(W*.5f-.27f)),0f);var f=V2Pkt(Vector3.zero,wx,new Vector2(0,s),0f);Seat(q.x,y+.455f,q.z,f,"wyspa pasażu "+(k+1));}
    }
    // ---- owal pod sufitem: czarny spód, czerwony bok, dwie linie światła, cztery linki
    static void V2Owal(float x,float yc,float z,float L,float W,bool wx,float opust=.42f)
    {
        var o=V2Tor(L,W,G1Bogata?14:8);var c=new Vector3(x,yc-opust,z);
        V2Profil(vOwalBok,o,c,wx,-.012f,0f,0f,.012f,0f,.17f,-.02f,.18f);V2Plyta(vOwal,o,c,wx,-.012f,0f,false);V2Plyta(vOwal,o,c,wx,-.02f,.18f,true);
        V2Profil(led,o,c,wx,-.24f,-.006f,-.16f,-.006f);V2Profil(led,o,c,wx,-.98f,-.006f,-.94f,-.006f);
        foreach(float a in new[]{-1f,1f})foreach(float b in new[]{-1f,1f}){var q=V2Pkt(c,wx,new Vector2(a*(L*.5f-W*.5f),b*W*.3f),.18f);m.Tube(frame,q,new Vector3(q.x,yc-.02f,q.z),.006f,4);}
        int n=Mathf.Max(2,Mathf.RoundToInt((L-W)/1.4f)+1);for(int i=0;i<n;i++){var q=V2Pkt(c,wx,new Vector2((i-(n-1)*.5f)*1.4f,0f),0f);m.Cylinder(ledWarm,q+Vector3.down*.004f,.055f,.004f,14,Quaternion.Euler(180,0,0),true,false);}
    }
    // ---- świetlista obręcz: czarny profil, światło od spodu i od środka, trzy linki do góry
    static void V2Obrecz(Vector3 c,float R,Quaternion q,float yLinki,Material bok)
    {
        int n=G1Bogata?64:36;float w=.20f,h=.13f;
        void Pas(Material mat,float ra,float ya,float rb,float yb,Vector2 pn)
        {
            var v=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<=n;i++){float a=i*2f*Mathf.PI/n;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));v.Add(c+q*(d*ra+Vector3.up*ya));v.Add(c+q*(d*rb+Vector3.up*yb));var nr=q*(d*pn.x+Vector3.up*pn.y);nn.Add(nr);nn.Add(nr);uv.Add(new Vector2(a*R,ya));uv.Add(new Vector2(a*R,yb+rb-ra));}
            for(int i=0;i<n;i++){int k=i*2;if(Vector3.Dot(Vector3.Cross(v[k+1]-v[k],v[k+3]-v[k]),nn[k])>0f)t.AddRange(new[]{k,k+1,k+3,k,k+3,k+2});else t.AddRange(new[]{k,k+3,k+1,k,k+2,k+3});}
            m.Siatka(mat,v,nn,uv,t);
        }
        Pas(bok,R,0f,R,h,Vector2.right);Pas(bok,R,h,R-w,h,Vector2.up);Pas(led,R-.02f,0f,R-w+.02f,0f,new Vector2(0f,-1f));Pas(led,R-w,h-.02f,R-w,.02f,new Vector2(-1f,0f));Pas(bok,R,0f,R-.02f,0f,new Vector2(0f,-1f));
        for(int i=0;i<3;i++){float a=i*2.094f+.5f;var p=c+q*new Vector3(Mathf.Cos(a)*(R-w*.5f),h,Mathf.Sin(a)*(R-w*.5f));m.Tube(frame,p,new Vector3(p.x,yLinki,p.z),.007f,4);}
    }

    // ---- słup-drzewo: trzon, od połowy żebra z dębu rozchylone pod sufitem jak korona
    static void V2SlupDrzewo(float x,float z,float y0,float y1)
    {
        int n=G1Bogata?22:12,seg=G1Bogata?7:4;float ys=y0+(y1-y0)*.46f,Rg=2.35f;
        m.Cylinder(gBlackFascia,new Vector3(x,y0,z),.33f,y1-y0,24,Quaternion.identity,false);
        m.Lathe(gOak,new Vector3(x,y0,z),new[]{new Vector2(.36f,.0f),new Vector2(.36f,1.10f),new Vector2(.35f,1.12f),new Vector2(.33f,1.12f)},24,Quaternion.identity,false,false);
        m.Cylinder(led,new Vector3(x,y0+1.125f,z),.345f,.03f,24,Quaternion.identity,true);
        for(int i=0;i<n;i++)
        {
            float a=i*2f*Mathf.PI/n;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var b=new Vector3(-d.z,0,d.x)*.026f;
            Vector3 P(float t,float gl){float k=t*t;return new Vector3(x,Mathf.Lerp(ys,y1-.03f,Mathf.Sin(t*Mathf.PI*.5f)),z)+d*(Mathf.Lerp(.335f,Rg,k)+gl*Mathf.Cos(t*1.3f))+Vector3.down*gl*t*.9f;}
            for(int j=0;j<seg;j++)
            {
                float t0=(float)j/seg,t1=(float)(j+1)/seg;Vector3 a0=P(t0,0),a1=P(t1,0),c0=P(t0,.13f),c1=P(t1,.13f);
                Q(gOak,c0-b,c0+b,c1+b,c1-b,d-Vector3.up);Q(gOak,a0-b,c0-b,c1-b,a1-b,-b);Q(gOak,a0+b,c0+b,c1+b,a1+b,b);
            }
        }
        V2Obrecz(new Vector3(x,y1-1.35f,z),1.25f,Quaternion.identity,y1-.05f,frame);
    }

    // ---- pasaże, atrium, hol
    static void V2Pasaze()
    {
        float zn=(G1NorthMallZ0+G1NorthMallZ1)*.5f,zs=(G1SouthMallZ0+G1SouthMallZ1)*.5f;int nr=1;
        foreach(int l in new[]{0,1})
        {
            float y=LevelY(l),yc=MallCeil(l);
            foreach(float z in new[]{zn,zs})foreach(float g in new[]{-1f,1f})
            {
                foreach(float x in new[]{39f,26.5f}){V2Wyspa(g*x,y,z,6.6f,2.5f,true,nr++);V2Owal(g*x,yc,z,8.6f,3.9f,true);}
                Bin(g*33f,y,z);if(l==0)V2Owal(g*15f,yc,z,6.5f,3.4f,true);
                Flush("G1 V2 | pasaż "+(l==0?"P0 ":"P1 ")+(z>0f?"północ ":"południe ")+(g<0f?"zachód":"wschód"));   // osobno, żeby gra mogła je pominąć, gdy ich nie widać
            }
        }
        // atrium: trzy obręcze jedna nad drugą, lekko pochylone, zawieszone pod szklanym sklepieniem
        float ys=G1Roof+G1VaultRise*.55f;
        V2Obrecz(new Vector3(0f,13.0f,8f),4.2f,Quaternion.Euler(9f,20f,0f),ys,vOwalBok);V2Obrecz(new Vector3(.4f,14.4f,7.6f),3.1f,Quaternion.Euler(-11f,60f,4f),ys+.8f,frame);V2Obrecz(new Vector3(-.3f,15.5f,8.3f),2.0f,Quaternion.Euler(8f,120f,-6f),ys+1.4f,frame);
        V2Obrecz(new Vector3(0f,13.6f,-5.5f),2.6f,Quaternion.Euler(-8f,0f,5f),ys,frame);V2Obrecz(new Vector3(0f,13.6f,21.5f),2.6f,Quaternion.Euler(8f,0f,-5f),ys,frame);
        V2Obrecz(new Vector3(0f,14.2f,50.2f),4.6f,Quaternion.Euler(7f,0f,4f),G1HallTop-.1f,vOwalBok);V2Obrecz(new Vector3(.5f,15.7f,50.4f),3.3f,Quaternion.Euler(-8f,30f,-3f),G1HallTop-.1f,frame);V2Obrecz(new Vector3(-.4f,16.9f,50.1f),2.1f,Quaternion.Euler(6f,80f,5f),G1HallTop-.1f,frame);
        // środek atrium: w posadzce ciemne kręgi pod obręczami, po bokach dwie wyspy z zielenią; oś przejścia zostaje wolna
        {
            var ko=V2Tor(6.4f,6.4f,G1Bogata?40:22);var ks=new Vector3(0f,G1F0,8f);
            V2Profil(Inlay(gMallBand),ko,ks,true,.40f,.012f,0f,.012f);V2Profil(Inlay(gMallBand),ko,ks,true,-.75f,.012f,-.95f,.012f);V2Profil(Inlay(gMallBand),ko,ks,true,-1.9f,.012f,-2.5f,.012f);
            foreach(float sx in new[]{-1f,1f})V2Wyspa(sx*7.7f,G1F0,8f,7.6f,2.7f,false,nr++);
        }
        // zieleń na krawędzi galerii od strony pustki: czarna rynna pod balustradą, pnącza (bez wind i schodów)
        foreach(float sx in new[]{-1f,1f})foreach(var (a,b) in new[]{(-12.2f,G1LiftZ-2.3f),(G1LiftZ+2.3f,27.2f)})
        {
            float x0=sx*(G1VoidX-.07f),x1=sx*(G1VoidX-.36f);
            B(vOwal,Mathf.Min(x0,x1),Mathf.Max(x0,x1),G1F1-.30f,G1F1-.04f,a,b);B(vZiemia,Mathf.Min(x0,x1)+.02f,Mathf.Max(x0,x1)-.02f,G1F1-.04f,G1F1-.03f,a+.02f,b-.02f);
            float kr=G1Bogata?.42f:.95f;int i=0;for(float z=a+.25f;z<b-.2f;z+=kr,i++){V2Roslina(new Vector3(sx*(G1VoidX-.30f),G1F1-.03f,z),2,1f,i*13+(sx>0?5:900));if(i%2==0)V2Roslina(new Vector3(sx*(G1VoidX-.22f),G1F1-.04f,z),0,.42f,i*17+(sx>0?55:700));}
        }
        // hol główny: dwie wyspy po bokach osi, z dala od drzwi i schodów
        foreach(float sx in new[]{-1f,1f})V2Wyspa(sx*14.2f,G1F0,52.2f,5.2f,2.2f,true,nr++);
    }
    // plac przed wejściem: dwie długie donice z ławką wzdłuż drogi do drzwi
    static void V2Plac(){V2MaterialyWnetrza();foreach(float sx in new[]{-1f,1f})V2Wyspa(sx*18.2f,WalkY,83f,12f,2.6f,false,sx>0?401:402,true);}

    // ---- strefa restauracyjna
    static bool V2BezStolika(float x,float z)=>G1V2&&Mathf.Abs(x)<8f&&z>-46f&&z<-26f;
    static void V2Restauracje()
    {
        float y=G1F0,top=G1Roof-.95f;
        foreach(float sx in new[]{-1f,1f})
        {
            V2Wyspa(sx*5.4f,y,-35.2f,13.5f,2.5f,false,sx>0?301:302);
            foreach(float dz in new[]{-40.5f,-36.2f,-31.8f,-28.0f})
            {
                float x=sx*2.9f;CafeTable(x,y,dz);foreach(float a in new[]{90f,-90f,0f}){var d=new Vector3(Mathf.Sin(a*Mathf.Deg2Rad),0,Mathf.Cos(a*Mathf.Deg2Rad));G1Chair(new Vector3(x,y,dz)+d*.78f,-d);}
            }
        }
        // klosze nad stolikami: czarne kopuły na długich przewodach
        foreach(float bx in new[]{-15f,15f})foreach(float bz in new[]{-50f,-40f,-30f})foreach(float dx in new[]{-2.5f,2.5f})foreach(float dz in new[]{-2.5f,2.5f})V2Klosz(new Vector3(bx+dx,y+2.55f,bz+dz),top,((bx+dx+bz)%2f)<0f);
    }
    static void V2Klosz(Vector3 p,float yg,bool czer)
    {
        m.Lathe(czer?vOwalBok:vOwal,p,new[]{new Vector2(.27f,.0f),new Vector2(.255f,.09f),new Vector2(.18f,.20f),new Vector2(.05f,.26f),new Vector2(.03f,.30f)},G1Bogata?24:14,Quaternion.identity,false,true);
        m.Cylinder(ledWarm,p+Vector3.up*.012f,.235f,.006f,20,Quaternion.Euler(180,0,0),true,false);m.Tube(frame,p+Vector3.up*.29f,new Vector3(p.x,yg,p.z),.006f,4);
    }

    // ---- portal sklepu według branży: słupki od posadzki do sufitu i lico nad witryną
    static (Material slup,Material lico) V2Portal(string t)
    {
        switch(t)
        {
            case "fashion":return (gWood,gCinemaDark);case "bags":return (gWood,gWood);case "shoes":return (vBialy,gCinemaDark);case "cosmetics":return (vBialy,vOwal);
            case "electronics":return (vOwal,vOwal);case "phones":case "toys":return (vOwalBok,vOwalBok);case "books":return (ShopWall("books"),ShopWall("books"));
            case "jewellery":return (gVelvetBlack,gVelvetBlack);case "pharmacy":return (vBialy,gCinemaDark);case "optician":return (vBialy,vOwal);
            case "home":return (gOak,gCinemaDark);case "flowers":return (gOak,ShopWall("books"));case "sport":return (vOwalBok,vOwal);case "moto":return (vOwal,vOwalBok);
            case "cafe":return (gOak,ShopWall("cafe"));case "salon":return (vBialy,gCinemaDark);default:return (gWood,vOwal);
        }
    }
    static void V2Ramka(G1Unit u,Action<Material,float,float,float,float,float,float> fb,float f0,float f1,float y,float ym)
    {
        var (sl,li)=V2Portal(u.trade);
        foreach(float s in new[]{-1f,1f}){float a=s<0?f0+.012f:f1-.312f;fb(sl,a,a+.30f,y+.004f,ym-.004f,-.13f,.035f);fb(led,s<0?a+.30f:a-.012f,s<0?a+.312f:a,y+.12f,y+3.98f,-.10f,-.075f);fb(gStone,a-.004f,a+.304f,y+.002f,y+.10f,-.137f,.035f);}
        fb(li,f0+.312f,f1-.312f,ym-.10f,ym-.004f,-.13f,.0f);                    // daszek nad napisem
        fb(ledWarm,f0+.45f,f1-.45f,ym-.112f,ym-.10f,-.09f,-.06f);              // światło na napis
    }
    // ---- słup w sklepie: smuklejszy, jasny kamień w sklepach z drewnem, czarny ze światłem w elektronice i sporcie
    static void V2Slup(float x,float z,float y0,float y1,string branza)
    {
        bool ciemny=branza=="electronics"||branza=="phones"||branza=="games"||branza=="sport"||branza=="jewellery";const float r=.31f;var c=new Vector3(x,y0,z);float h=y1-y0;
        var kor=ciemny?vOwal:vSlup;
        m.Cylinder(kor,c,r,h,G1Bogata?36:22,Quaternion.identity,false);
        m.Lathe(ciemny?gCinemaDark:gOak,c,new[]{new Vector2(r+.03f,.0f),new Vector2(r+.03f,.16f),new Vector2(r+.02f,.17f),new Vector2(r,.17f)},28,Quaternion.identity,false,false);
        foreach(float q in new[]{h-1.05f,2.55f})if(q<h-.2f)m.Cylinder(led,c+Vector3.up*q,r+.006f,.035f,28,Quaternion.identity,true,true);
    }

    // ---- zaplecze: korytarz z odbojnicami, pasem i trasami pod sufitem; magazyn z towarem na paletach
    static void V2Paleta(float x,float y,float z,int ziarno,float hmax=1.15f)
    {
        for(int i=0;i<5;i++)B(vPaleta,x-.6f,x+.6f,y+.122f,y+.144f,z-.40f+i*.17f,z-.28f+i*.17f);foreach(float dx in new[]{-.55f,0f,.55f})B(vPaleta,x+dx-.05f,x+dx+.05f,y,y+.122f,z-.40f,z+.40f);
        var r=new System.Random(ziarno*131+7);float yy=y+.146f;
        for(int w=0;w<3;w++)
        {
            float h=.26f+.12f*(float)r.NextDouble();if(yy+h>y+hmax)break;int nx=r.Next(2,4);
            for(int i=0;i<nx;i++)for(int j=0;j<2;j++)
            {
                if(w==2&&r.Next(3)==0)continue;float a=x-.57f+i*1.14f/nx+.008f,b=x-.57f+(i+1)*1.14f/nx-.008f,c=z-.39f+j*.39f+.006f,d=z+j*.39f-.006f;
                B(vKarton,a,b,yy,yy+h,c,d);B(vTasma,(a+b)*.5f-.025f,(a+b)*.5f+.025f,yy+h*.62f,yy+h+.006f,c-.006f,d+.006f);
            }
            yy+=h+.002f;
        }
    }
    static void V2Zaplecze()
    {
        float y=G1F0,z0=-54.7f,z1=G1ServiceZ1,x0=G1FoodX+.2f,x1=G1EastX0-.1f;
        foreach(float s in new[]{-1f,1f})
        {
            float zw=s<0?z0+.085f:z1-.005f;void Lis(Material mat,float ya,float yb,float g){B(mat,x0,x1,y+ya,y+yb,s<0?zw:zw-g,s<0?zw+g:zw);}
            Lis(rubber,.16f,.32f,.05f);Lis(rubber,.86f,1.02f,.05f);Lis(gRed,1.32f,1.44f,.006f);
        }
        // koryto kablowe i dwie rury pod sufitem
        float yc=y+2.62f;B(gHvac,x0,x1,yc,yc+.05f,z0+.18f,z0+.44f);foreach(float dz in new[]{.60f,.76f})m.Tube(dz<.7f?gRed:gHvac,new Vector3(x0,yc+.08f,z0+dz),new Vector3(x1,yc+.08f,z0+dz),.05f,10);
        for(float x=x0+1f;x<x1;x+=3f)B(frame,x-.02f,x+.02f,yc+.05f,y+3f,z0+.16f,z0+.86f);
        // magazyn: palety na trzech poziomach regałów i na posadzce
        int k=0;for(int r=0;r<2;r++){float zr=-53.9f+r*3.4f+.55f;for(int l=0;l<3;l++)for(float x=52.3f;x<69.5f;x+=1.35f)if((k++*7)%5!=0)V2Paleta(x,y+.25f+l*1.4f,zr,k,l==2?1.0f:1.12f);}
        foreach(var (x,z) in new[]{(73f,-52.5f),(73f,-51.4f),(75f,-52.5f),(82.5f,-41.2f),(81f,-41.2f)}){V2Paleta(x,y,z,k++);Col(x-.6f,x+.6f,y,y+1.2f,z-.4f,z+.4f,"paleta");}
    }

    // ---- kino: światło i miejsca do siedzenia w pustym holu
    static void V2Kino()
    {
        float y=G1F0,yc=G1Roof-.95f;
        V2Obrecz(new Vector3(-66f,7.6f,40f),3.4f,Quaternion.Euler(6f,0f,3f),yc,vOwalBok);V2Obrecz(new Vector3(-65.4f,8.7f,40.4f),2.3f,Quaternion.Euler(-7f,40f,0f),yc,frame);V2Obrecz(new Vector3(-77f,8.0f,41f),2.0f,Quaternion.Euler(5f,0f,-5f),yc,frame);V2Obrecz(new Vector3(-55.5f,8.0f,41f),2.0f,Quaternion.Euler(-5f,0f,5f),yc,frame);
    }
}
