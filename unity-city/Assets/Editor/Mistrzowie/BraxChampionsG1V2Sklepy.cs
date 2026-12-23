using System;
using System.Collections.Generic;
using UnityEngine;

// GALERIA GŁÓWNA V2, SKLEPY (właściciel 23.12.2026 00:24: „popoprawiać sprzęty w środku, sprawdź każdy zakamarek”). Sklepy mają po 140–320 m², a sprzęt stał
// tylko przy ścianach i w jednym rzędzie. Tu wolne miejsce na środku dostaje meble tej branży z towarem, który sklep już sprzedaje. Każdy mebel staje tylko
// tam, gdzie zostaje przejście: szukanie po kolizjach wszystkiego, co sklep ma wstawione, bez drogi od drzwi i bez słupów.
public static partial class BraxChampionsD2
{
    static readonly List<(float x0,float x1,float y0,float y1,float z0,float z1)> v2Kol=new List<(float,float,float,float,float,float)>();
    static void V2Zajete(float x0,float x1,float y0,float y1,float z0,float z1){if(G1V2)v2Kol.Add((x0,x1,y0,y1,z0,z1));}
    public static int V2Mebli;

    sealed class V2Wolne
    {
        public float x0,x1,z0,z1;readonly List<Rect> z=new List<Rect>();
        public V2Wolne(G1Unit u,float x0,float x1,float z0,float z1,float y)
        {
            this.x0=x0;this.x1=x1;this.z0=z0;this.z1=z1;
            foreach(var k in v2Kol)if(k.x1>x0-.3f&&k.x0<x1+.3f&&k.z1>z0-.3f&&k.z0<z1+.3f&&k.y1>y+.08f&&k.y0<y+2.1f&&!(k.x0<=x0+.1f&&k.x1>=x1-.1f&&k.z0<=z0+.1f&&k.z1>=z1-.1f))z.Add(Rect.MinMaxRect(k.x0,k.z0,k.x1,k.z1));
            float cx=(x0+x1)*.5f,cz=(z0+z1)*.5f;                                   // droga od drzwi w głąb
            if(u.face=='S')Dodaj(cx,z0+1.5f,2.4f,3f);else if(u.face=='N')Dodaj(cx,z1-1.5f,2.4f,3f);else if(u.face=='E')Dodaj(x1-1.5f,cz,3f,2.4f);else Dodaj(x0+1.5f,cz,3f,2.4f);
        }
        public void Dodaj(float x,float zz,float sx,float sz)=>z.Add(Rect.MinMaxRect(x-sx*.5f,zz-sz*.5f,x+sx*.5f,zz+sz*.5f));
        public bool Znajdz(float sx,float sz,float luz,out Vector2 w,bool przyScianie=false)
        {
            w=Vector2.zero;float naj=-1f;float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;
            float br=przyScianie?.12f:.5f;
            for(float x=x0+sx*.5f+br;x<=x1-sx*.5f-br;x+=.2f)for(float zz=z0+sz*.5f+br;zz<=z1-sz*.5f-br;zz+=.2f)
            {
                float d=9f;foreach(var r in z){float dx=Mathf.Max(0f,Mathf.Max(r.xMin-(x+sx*.5f),(x-sx*.5f)-r.xMax)),dz=Mathf.Max(0f,Mathf.Max(r.yMin-(zz+sz*.5f),(zz-sz*.5f)-r.yMax));d=Mathf.Min(d,Mathf.Sqrt(dx*dx+dz*dz));if(d<luz)break;}
                if(d<luz)continue;float ds=Mathf.Min(Mathf.Min(x-x0,x1-x),Mathf.Min(zz-z0,z1-zz))-sx*.5f;if(przyScianie&&ds>.45f)continue;float o=przyScianie?1f+Mathf.Abs(x-mx)+Mathf.Abs(zz-mz):Mathf.Min(d,1.7f)-.035f*(Mathf.Abs(x-mx)+Mathf.Abs(zz-mz));if(o>naj){naj=o;w=new Vector2(x,zz);}
            }
            if(naj<0f)return false;Dodaj(w.x,w.y,sx,sz);V2Mebli++;return true;
        }
    }

    // ---- meble (środek na posadzce y)
    static void V2Podest(Vector3 c,float r,int pieter,Action<Vector3,Vector3,int> towar,bool ciemny=false)
    {
        float[] rr={r,r*.66f,r*.34f},hh={.45f,.80f,1.12f};int n=G1Bogata?40:24;
        m.Cylinder(gCinemaDark,c,r-.05f,.06f,n,Quaternion.identity,false);
        for(int k=0;k<pieter;k++)
        {
            float y0=k==0?.06f:hh[k-1],y1=hh[k],q=rr[k];
            m.Lathe(ciemny?vOwal:gOak,c,new[]{new Vector2(q-.02f,y0),new Vector2(q-.02f,y1-.045f)},n,Quaternion.identity,false,false);
            m.Lathe(gStoneTop,c,new[]{new Vector2(q-.02f,y1-.045f),new Vector2(q,y1-.04f),new Vector2(q,y1-.008f),new Vector2(q-.01f,y1)},n,Quaternion.identity,false,true);
            m.Lathe(led,c,new[]{new Vector2(q-.022f,y1-.062f),new Vector2(q-.012f,y1-.062f),new Vector2(q-.012f,y1-.047f)},n,Quaternion.identity,false,false);
            float sr=k==pieter-1?q*.45f:(q+rr[k+1])*.5f;int ile=k==pieter-1&&pieter>1?2:Mathf.Max(3,Mathf.FloorToInt(2f*Mathf.PI*sr/.46f));
            for(int i=0;i<ile;i++){float a=(i+k*.5f)*2f*Mathf.PI/ile;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));towar(c+d*sr+Vector3.up*y1,d,i+k*7);}
        }
        Col(c.x-r*.85f,c.x+r*.85f,c.y,c.y+hh[pieter-1],c.z-r*.85f,c.z+r*.85f,"podest z towarem");
    }
    static void V2Wieszak4(Vector3 c,int[] kinds,Func<int,int,Material> tk,int ziarno)
    {
        m.Cylinder(frame,c,.26f,.018f,24,Quaternion.identity,true);m.Tube(frame,c,c+Vector3.up*1.62f,.022f,10);
        for(int r=0;r<4;r++)
        {
            var d=Quaternion.Euler(0,r*90f,0)*Vector3.forward;float h=r%2==0?1.58f:1.42f;var a=c+Vector3.up*h;m.Tube(frame,a,a+d*.62f,.013f,8);m.Tube(frame,a+d*.62f,a+d*.64f+Vector3.up*.035f,.013f,6);
            int kind=kinds[(r+ziarno)%kinds.Length];
            for(int i=0;i<6;i++){var hk=a+d*(.14f+i*.085f)+Vector3.up*.013f;if(!ModelGarment(hk,d,kind,i+r*6+ziarno)){int k=kind==7?3:kind;BraxKatalog.Garment(Kat(),hk,d,k,tk(k,i/2+r+ziarno));}}
        }
        Col(c.x-.55f,c.x+.55f,c.y,c.y+1.65f,c.z-.55f,c.z+.55f,"stojak z ubraniami");
    }
    static void V2Salonik(Vector3 c,bool wx,Material dywan,float ysuf)
    {
        HRug(c+Vector3.up*.002f,wx?3.0f:2.2f,wx?2.2f:3.0f,dywan);var o=wx?Vector3.right:Vector3.forward;
        foreach(float s in new[]{-1f,1f}){var p=c+o*s*.98f;var o2=G1PH("ArenaLobby/modern_arm_chair_01/modern_arm_chair_01_2k.gltf",p,Mathf.Atan2(-o.x*s,-o.z*s)*Mathf.Rad2Deg,"fotel w sklepie",true);if(o2)Seat(p.x,p.y+.42f,p.z,-o*s,"fotel w sklepie");}
        HCoffeeRound(c,.36f,.40f,gStoneTop,frame);V2Obrecz(new Vector3(c.x,ysuf-1.45f,c.z),.85f,Quaternion.identity,ysuf-.03f,frame);
    }
    static void V2Lustro(Vector3 c,bool wx)   // stanowisko do makijażu: konsola, okrągłe lustro w świetle po obu stronach, dwa taborety
    {
        var o=wx?Vector3.right:Vector3.forward;var n=wx?Vector3.forward:Vector3.right;var rot=Quaternion.LookRotation(n,Vector3.up);
        m.RoundedBox(gStoneTop,c+Vector3.up*.86f,new Vector3(1.6f,.04f,.62f),.015f,rot,2);foreach(float s in new[]{-1f,1f})m.RoundedBox(gOak,c+o*s*.72f+Vector3.up*.42f,new Vector3(.05f,.84f,.52f),.012f,rot,1);m.RoundedBox(gOak,c+Vector3.up*.78f,new Vector3(1.40f,.12f,.44f),.012f,rot,1);
        foreach(float a in new[]{-.40f,.40f})
        {
            var q=c+o*a+Vector3.up*1.26f;m.Tube(frame,c+o*a+Vector3.up*.88f,q-Vector3.up*.27f,.012f,8);
            foreach(float s in new[]{-1f,1f}){var qr=Quaternion.LookRotation(o,n*s);m.Cylinder(led,q+n*s*.004f,.29f,.012f,G1Bogata?36:20,qr,true);m.Cylinder(glassDark,q+n*s*.017f,.255f,.004f,G1Bogata?36:20,qr,true);}
        }
        foreach(float s in new[]{-1f,1f}){var p=c+n*s*.78f;m.Cylinder(frame,p,.19f,.015f,20,Quaternion.identity,true);m.Tube(stainless,p,p+Vector3.up*.56f,.022f,10);m.Lathe(gVelvetBlack,p+Vector3.up*.56f,new[]{new Vector2(.17f,0f),new Vector2(.19f,.02f),new Vector2(.19f,.06f),new Vector2(.16f,.085f)},20,Quaternion.identity,true,true);Seat(p.x,p.y+.645f,p.z,-n*s,"taboret przy lustrze");}
        Col(c.x-(wx?.8f:.31f),c.x+(wx?.8f:.31f),c.y,c.y+1.5f,c.z-(wx?.31f:.8f),c.z+(wx?.31f:.8f),"stanowisko z lustrem");
    }
    static void V2StolKsiazek(Vector3 c,bool wx,Transform g)
    {
        var o=wx?Vector3.right:Vector3.forward;var n=wx?Vector3.forward:Vector3.right;var rot=Quaternion.LookRotation(n,Vector3.up);
        m.RoundedBox(walnut,c+Vector3.up*.785f,new Vector3(2.0f,.04f,1.1f),.012f,rot,2);foreach(float s in new[]{-1f,1f})m.RoundedBox(walnut,c+o*s*.93f+Vector3.up*.385f,new Vector3(.05f,.76f,1.0f),.012f,rot,1);m.RoundedBox(walnut,c+Vector3.up*.20f,new Vector3(1.8f,.035f,.9f),.01f,rot,1);
        LibCounter(g,"ksiegarnia",c-o*.9f+Vector3.up*.806f-n*.25f,o,n,1.8f);LibCounter(g,"ksiegarnia",c-o*.9f+Vector3.up*.806f+n*.25f,o,n,1.8f);
        Col(c.x-(wx?1f:.55f),c.x+(wx?1f:.55f),c.y,c.y+.8f,c.z-(wx?.55f:1f),c.z+(wx?.55f:1f),"stół z książkami");
    }

    static void V2Sklep(G1Unit u,float x0,float x1,float z0,float z1,float y)
    {
        float zz0=z0,zz1=z1;if(u.back>0f){if(u.face=='N')zz0=z1-u.back;else if(u.face=='S')zz1=z0+u.back;}
        if(u.back>0f){if(u.face=='N')V2Zajete(x0,x0+2.0f,y,y+2f,zz0,zz0+1.3f);else if(u.face=='S')V2Zajete(x1-2.0f,x1,y,y+2f,zz1-1.3f,zz1);}   // drzwi na zaplecze i do gabinetu zostają wolne
        for(float cx=-75f;cx<=75f;cx+=10f)for(float cz=-45f;cz<=45f;cz+=10f)if(cx>x0&&cx<x1&&cz>zz0&&cz<zz1)V2Zajete(cx-.4f,cx+.4f,y,y+3f,cz-.4f,cz+.4f);
        var w=new V2Wolne(u,x0,x1,zz0,zz1,y);float ys=ShopCeil(u.level),pow=(x1-x0)*(zz1-zz0);string t=u.trade;Vector2 q;int zi=u.name.Length*3+u.level;
        Vector3 C()=>new Vector3(q.x,y,q.y);bool wx=x1-x0>=zz1-zz0;
        var dyw=Inside(Tex("g1v2_rug_"+(zi%2),"poly_wool_herringbone",.6f,zi%2==0?new Color(.55f,.55f,.58f):new Color(.62f,.10f,.12f)),.9f);
        void Salonik(float luz=.8f){if(w.Znajdz(wx?3.0f:2.2f,wx?2.2f:3.0f,luz,out q))V2Salonik(C(),wx,dyw,ys);}
        if(t=="fashion"||t=="sport")
        {
            BraxKatalog.ClothesMaterials();bool sp=t=="sport";string nm=u.name;
            int[] kinds=sp?new[]{5,7,5,5}:nm.Contains("DENIM")?new[]{3,0,3,1}:nm.Contains("ELEGANCJA")?new[]{4,2,1,4}:nm.Contains("URBAN")?new[]{6,2,0,3}:new[]{2,4,0,6};
            Material Tk(int k,int i)=>sp&&k!=3?BraxKatalog.SportCols[i%4]:k==1?BraxKatalog.Shirts[i%4]:k==2?BraxKatalog.Coats[i%4]:k==3?BraxKatalog.Trousers[i%4]:k==4?BraxKatalog.Dresses[i%4]:BraxKatalog.Tees[i%6];
            if(!sp)Salonik();
            int ile=Mathf.Clamp(Mathf.RoundToInt(pow/(G1Bogata?42f:80f)),1,5);
            Goods(nm+" | V2 stojaki",()=>{for(int i=0;i<ile;i++)if(w.Znajdz(1.35f,1.35f,.8f,out q))V2Wieszak4(C(),kinds,Tk,zi+i*5);});
        }
        else if(t=="bags"||t=="shoes")
        {
            Goods(u.name+" | V2 podesty",()=>{int ile=t=="bags"?4:2;for(int i=0;i<ile;i++)if(w.Znajdz(2.0f,2.0f,.85f,out q)){int b=i*11;V2Podest(C(),.98f,3,(p,d,k)=>{if(t=="bags"){Material[] lth={BraxKatalog.Leather,BraxKatalog.Coats[1],BraxKatalog.Dresses[1],BraxKatalog.Coats[0]};if(!ShopModel(TorebkiPaczka,Torebki[(k+b)%Torebki.Length],p,d))BraxKatalog.Handbag(Kat(),p,d,lth[(k+b)%4],.27f);}else ShopModel(ButyPaczka,Buty[(k+b)%Buty.Length],p,Vector3.Cross(Vector3.up,d));});}});
            Salonik();
        }
        else if(t=="electronics"||t=="phones"||t=="games")
        {
            Goods(u.name+" | V2 wyspy",()=>{for(int i=0;i<(pow>200f?3:2);i++)if(w.Znajdz(2.0f,2.0f,.85f,out q)){int b=i;V2Podest(C(),.95f,t=="phones"?2:1,(p,d,k)=>{if(t=="phones"||(k+b)%3==1)Phone(p,d);else if(u.name.Contains("AUDIO")||(k+b)%3==0)Headphones(p,d);else if(u.name.Contains("FOTO"))Camera(p,d);else Laptop(p,d);},true);V2Obrecz(new Vector3(q.x,ys-1.2f,q.y),.8f,Quaternion.identity,ys-.03f,vOwalBok);}});
        }
        else if(t=="cosmetics"){for(int i=0;i<(pow>300f?4:2);i++)if(w.Znajdz(wx?1.7f:2.1f,wx?2.1f:1.7f,.8f,out q))V2Lustro(C(),wx);Salonik();}
        else if(t=="books"){var g=BraxSklepyTowar.Korzen(g1Goods,"G1 "+u.name+" V2");for(int i=0;i<(pow>300f?6:3);i++)if(w.Znajdz(wx?2.0f:1.1f,wx?1.1f:2.0f,1.0f,out q))V2StolKsiazek(C(),wx,g);BraxSklepyTowar.Zakoncz(g,"G1 "+u.name+" V2");}
        else if(t=="jewellery"||t=="optician"||t=="pharmacy"||t=="salon")Salonik(t=="optician"?.6f:.8f);
        // zieleń w rogach, gdzie zostało miejsce
        if(t!="moto")for(int i=0;i<2;i++)if(w.Znajdz(.7f,.7f,.12f,out q,true))
        {
            var c=C();m.Lathe(vOwal,c,new[]{new Vector2(.20f,0f),new Vector2(.27f,.10f),new Vector2(.29f,.46f),new Vector2(.265f,.50f),new Vector2(.25f,.46f)},24,Quaternion.identity,true,false);m.Cylinder(vZiemia,c+Vector3.up*.44f,.25f,.01f,18,Quaternion.identity,true);
            V2Roslina(c+Vector3.up*.44f,1,1.0f,zi*7+i);V2Roslina(c+Vector3.up*.44f,0,.45f,zi*9+i);Col(c.x-.28f,c.x+.28f,y,y+1.2f,c.z-.28f,c.z+.28f,"donica");
        }
    }

    // ---- duże sale: SPORT ARENA, market, hol kina, przedsionki toalet
    static void V2DuzeSale()
    {
        Vector2 q;
        // SPORT ARENA (piętro, x 47..85, z 10..55): owale nad alejami, stojaki czteroramienne, podesty z piłkami i butami
        float y=G1F1,yc=G1Ceil1;
        foreach(float z in new[]{20f,40f,50f})foreach(float x in new[]{60f,70f})V2Owal(x,yc,z,8.2f,3.6f,true);   // między słupami
        var w=new V2Wolne(new G1Unit{face='W'},50f,G1HW-1.5f,12.5f,53f,y);
        for(float cx=55f;cx<=75f;cx+=10f)for(float cz=15f;cz<=45f;cz+=10f)w.Dodaj(cx,cz,.8f,.8f);w.Dodaj(50.5f,34f,5f,8f);
        Goods("SPORT ARENA | V2 stojaki i podesty",()=>
        {
            BraxKatalog.ClothesMaterials();int[] kinds={5,7,5,5};
            for(int i=0;i<4;i++)if(w.Znajdz(2.2f,2.2f,1.0f,out q)){int b=i*5;V2Podest(new Vector3(q.x,y,q.y),1.05f,3,(p,d,k)=>{int j=(k+b)%3;if(k%2==0){if(!ShopModel(Sprzet,Pilki[j],p,d))BraxKatalog.Ball(Kat(),p,j);}else if(!ShopModel(ButyPaczka,SportButy[(k+b)%SportButy.Length],p,Vector3.Cross(Vector3.up,d)))BraxKatalog.Sneaker(Kat(),p,Vector3.Cross(Vector3.up,d),BraxKatalog.SportCols[(k+b)%4]);},true);}
            for(int i=0;i<(G1Bogata?9:4);i++)if(w.Znajdz(1.35f,1.35f,.95f,out q))V2Wieszak4(new Vector3(q.x,y,q.y),kinds,(k,c)=>BraxKatalog.SportCols[c%4],i*7);
        });
        // market: owale nad wejściem z pasażu i nad kasami
        foreach(var (x,z,wx) in new[]{(52.5f,34f,false),(66f,50f,true)})V2Owal(x,G1Ceil0,z,9f,3.6f,wx);
        // hol kina: dwie wyspy do siedzenia tam, gdzie nie ma kolejki ani stolików
        var kin=new V2Wolne(new G1Unit{face='N'},KX0+1f,G1CinemaX1-2f,KLobbyZ+3f,G1HD-7f,G1F0);kin.Dodaj(-66.5f,40f,4.6f,40f);kin.Dodaj(G1CinemaX1-2f,34f,6f,12f);
        for(int i=0;i<2;i++)if(kin.Znajdz(6.2f,2.4f,1.6f,out q))V2Wyspa(q.x,G1F0,q.y,5.4f,2.3f,true,501+i);
        // toalety: ściana z lameli dębowych między drzwiami, światło, zieleń
        foreach(int l in new[]{0,1})
        {
            float yy=LevelY(l);const float zs=-32f+.002f;
            B(gCinemaDark,-41.35f,-36.65f,yy+.02f,yy+2.96f,zs,zs+.015f);for(float x=-41.30f;x<-36.72f;x+=.10f)B(gOak,x,x+.045f,yy+.10f,yy+2.90f,zs+.015f,zs+.045f);
            B(ledWarm,-41.3f,-36.7f,yy+2.925f,yy+2.94f,zs+.015f,zs+.05f);B(ledWarm,-41.3f,-36.7f,yy+.05f,yy+.065f,zs+.015f,zs+.05f);
            foreach(float x in new[]{-42.35f,-34.65f}){var c=new Vector3(x,yy,-25.75f);m.Lathe(vOwal,c,new[]{new Vector2(.20f,0f),new Vector2(.27f,.10f),new Vector2(.29f,.46f),new Vector2(.265f,.50f),new Vector2(.25f,.46f)},24,Quaternion.identity,true,false);m.Cylinder(vZiemia,c+Vector3.up*.44f,.25f,.01f,18,Quaternion.identity,true);V2Roslina(c+Vector3.up*.44f,1,.95f,l*5+(int)x);V2Roslina(c+Vector3.up*.44f,0,.45f,l*7+(int)x);Col(x-.28f,x+.28f,yy,yy+1.2f,-26.03f,-25.47f,"donica");}
        }
    }
}
