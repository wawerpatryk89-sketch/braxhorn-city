using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// KOLEKCJA MEBLI w salonie mebli galerii (właściciel 23.12.2026: „ekskluzywne meble … iść do sklepu, kupić sobie nowe i podmienić w swoim
// mieszkaniu”). Modele z Blendera leżą w paczce braxhorn-windows-meble; gdy jej nie ma, salon stoi z dotychczasowymi meblami.
// Przy każdym meblu stoi mała tabliczka z nazwą i ceną; kupowanie robi BraxSalonMebli, katalog z cenami BraxMeble.
public static partial class BraxChampionsD2
{
    static readonly string[] V2MeblKat={"Assets/Windows/Modele/Meble/","Assets/Source/Mistrzowie/Meble/"};
    static readonly List<(string id,Transform t,Vector4 o)> v2Meble=new List<(string,Transform,Vector4)>();
    static float v2Pod;            // tabliczki na podeście stoją wyżej
    static GameObject V2MebelModel(string id){foreach(var k in V2MeblKat)if(System.IO.File.Exists(k+id+".glb")){var g=AssetDatabase.LoadAssetAtPath<GameObject>(k+id+".glb");if(g)return g;}return null;}
    static bool V2SaMeble=>G1V2&&V2MebelModel("SOFA_MONACO");
    // p = punkt modelu na podłodze (żyrandol: sufit, lustro: ściana), f = przód; tab = gdzie stoi tabliczka w układzie mebla (x,z), null = bez kupowania
    static bool V2Mebel(string id,Vector3 p,Vector3 f,Vector4 obrys,Vector2? tab)
    {
        if(!G1V2)return false;var src=V2MebelModel(id);var w=BraxMeble.Znajdz(id);if(!src||w==null)return false;f.y=0f;f.Normalize();var q=Quaternion.LookRotation(f,Vector3.up);
        var o=(GameObject)UnityEngine.Object.Instantiate(src);o.name="KOLEKCJA "+id;o.transform.SetParent(g1Goods,false);
        o.transform.position=Wld(p);o.transform.rotation=root.rotation*q;o.transform.localScale=src.transform.localScale*K;
        foreach(var c in o.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,o.GetComponentsInChildren<Renderer>(true))});lod.RecalculateBounds();
        for(int k=0;k+5<w.pudla.Length;k+=6)
        {
            var g=new GameObject("kolizja "+id);g.transform.SetParent(cols,false);g.transform.localPosition=(p+q*new Vector3(w.pudla[k],w.pudla[k+1],w.pudla[k+2]))*K;g.transform.localRotation=q;
            g.AddComponent<BoxCollider>().size=new Vector3(w.pudla[k+3],w.pudla[k+4],w.pudla[k+5])*K;
        }
        if(tab==null)return true;
        V2Tabliczka(id,p,f,tab.Value);v2Meble.Add((id,o.transform,obrys));return true;
    }
    static void V2Tabliczka(string id,Vector3 p,Vector3 f,Vector2 tab)
    {
        f.y=0f;f.Normalize();var q=Quaternion.LookRotation(f,Vector3.up);var w=BraxMeble.Znajdz(id);
        var st=new Vector3(p.x,G1F0+v2Pod,p.z)+q*new Vector3(tab.x,0f,tab.y);
        m.Cylinder(chrome,st,.11f,.010f,32,Quaternion.identity,true,true,.105f);m.Cylinder(chrome,st+Vector3.up*.01f,.009f,.93f,12,Quaternion.identity,false,false);
        var c0=st+Vector3.up*1.05f;m.RoundedBox(gCinemaDark,c0,new Vector3(.46f,.24f,.022f),.010f,q,3);m.RoundedBox(ledWarm,c0-Vector3.up*.124f,new Vector3(.40f,.006f,.012f),.002f,q,1);
        float yaw=BraxChampionsLetters3D.YawFacing(f);var n=f*.0125f;        BraxChampionsLetters3D.Text(m,gLetterFace,gLetterSide,w.nazwa,c0+Vector3.up*.052f+n,yaw,.038f,.004f,.12f,.41f);
        BraxChampionsLetters3D.Text(m,gLetterFace,gLetterSide,w.mat,c0+Vector3.up*.008f+n,yaw,.020f,.003f,.14f,.41f);
        BraxChampionsLetters3D.Text(m,gLetterFace,gLetterSide,BraxPortfel.Kwota(w.cena),c0-Vector3.up*.078f+n,yaw,.052f,.004f,.10f,.41f);
    }
    // ---- wystrój: ten sam styl co galeria (właściciel 23.12): czarny marmur z białą kratą, grafitowe ściany z lamelami i światłem, chmura w suficie
    static Material vSalonScianaM;
    static Material vSalonSciana(){if(!vSalonScianaM)vSalonScianaM=Inside(Tex("g1v2_salon_sciana_grafit",BraxChampionsFoundation.InteriorPaintSlug,2.0f,BraxChampionsFoundation.PaintTint(new Color(.30f,.305f,.325f))),.9f);return vSalonScianaM;}
    static Material vLamelaM;static Material vLamelaSalon(){if(!vLamelaM)vLamelaM=Inside(S("g1v2_salon_lamela_grafit",new Color(.19f,.195f,.215f),.42f,.10f),.9f);return vLamelaM;}
    static void V2SalonSufit(float x0,float x1,float z0,float z1,float y)
    {
        const float a=-24.4f,b=-5.8f;void S_(float c,float d)=>Q(gCinemaDark,new Vector3(x0,G1Ceil0,c),new Vector3(x1,G1Ceil0,c),new Vector3(x1,G1Ceil0,d),new Vector3(x0,G1Ceil0,d),Vector3.down);
        S_(z0,a);S_(b,z1);V2Chmura('g',x0,x1,a,b,G1Ceil0,1);
        var bl=Inlay(vBiel);V2KrataPole(bl,x0+1.2f,80.0f,-28.4f,-1.0f,y);
    }
    // czarna obła donica ze światłem u dołu, w niej szerokolistna roślina i niska kępa (te same co w pasażach)
    static void V2DonicaSalon(Vector3 c,int ziarno)
    {
        m.Lathe(gCinemaDark,c,new[]{new Vector2(.20f,.03f),new Vector2(.27f,.10f),new Vector2(.33f,.42f),new Vector2(.32f,.52f),new Vector2(.29f,.525f),new Vector2(.28f,.47f),new Vector2(0f,.47f)},G1Bogata?36:20,Quaternion.identity,false,false);
        m.Cylinder(ledWarm,c+Vector3.up*.012f,.205f,.018f,28,Quaternion.identity,false,false);m.Cylinder(vZiemia,c+Vector3.up*.44f,.285f,.035f,24,Quaternion.identity,false,true);
        V2Roslina(c+Vector3.up*.47f,1,1.05f,ziarno);V2Roslina(c+Vector3.up*.47f+new Vector3(.10f,0f,.08f),0,.55f,ziarno+7);Col(c.x-.3f,c.x+.3f,c.y,c.y+1.2f,c.z-.3f,c.z+.3f,"donica");
    }
    static List<(Vector2 p,Vector2 n)> V2Obly(float L,float W,float R,int seg)
    {
        var o=new List<(Vector2,Vector2)>();
        foreach(var (sx,sz,k) in new[]{(1f,-1f,0),(1f,1f,1),(-1f,1f,2),(-1f,-1f,3)})for(int i=0;i<=seg;i++){float a=-Mathf.PI*.5f+k*Mathf.PI*.5f+Mathf.PI*.5f*i/seg;var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));o.Add((new Vector2(sx*(L*.5f-R),sz*(W*.5f-R))+n*R,n));}
        return o;
    }
    const float V2PodW=.12f;
    // podest z obłymi rogami: czarny bok, światło pod krawędzią, na wierzchu jasna wełna
    static void V2Podium(float x,float z,float L,float W,float R,Material wierzch=null)
    {
        var c=new Vector3(x,G1F0,z);var o=V2Obly(L,W,R,G1Bogata?14:7);
        V2Profil(gCinemaDark,o,c,true,-.05f,0f,-.05f,.03f,0f,.045f,0f,V2PodW-.012f,-.012f,V2PodW);V2Profil(ledWarm,o,c,true,-.045f,.004f,-.045f,.030f);
        V2Plyta(gCinemaDark,o,c,true,-.012f,V2PodW,true);V2Plyta(wierzch?wierzch:hWoolGrey,V2Obly(L-.36f,W-.36f,Mathf.Max(.1f,R-.18f),G1Bogata?14:7),c,true,0f,V2PodW+.006f,true);
        Col(x-L*.5f+R,x+L*.5f-R,G1F0,G1F0+V2PodW,z-W*.5f,z+W*.5f,"podest");Col(x-L*.5f,x+L*.5f,G1F0,G1F0+V2PodW,z-W*.5f+R,z+W*.5f-R,"podest");
    }
    // ściana: czarne tło, grafitowe lamele, co kilka lameli pionowa linia światła; s = +1 gdy patrzy na północ
    static void V2Tlo(float x0,float x1,float zs,float s,float h=4.35f)
    {
        float y=G1F0;void P(Material mt,float a,float b,float c,float d,float g0,float g1)=>B(mt,a,b,c,d,Mathf.Min(zs+s*g0,zs+s*g1),Mathf.Max(zs+s*g0,zs+s*g1));
        P(gCinemaDark,x0,x1,y+.08f,y+h,0f,.012f);int n=Mathf.RoundToInt((x1-x0)/.13f);float k=(x1-x0)/n;
        for(int i=0;i<n;i++){float x=x0+(i+.5f)*k;if(i%14==7)P(ledWarm,x-.010f,x+.010f,y+.14f,y+h-.06f,.012f,.020f);else P(vLamelaSalon(),x-.036f,x+.036f,y+.10f,y+h-.02f,.012f,.050f);}
        P(ledWarm,x0,x1,y+h,y+h+.018f,0f,.030f);
    }
    // S1: salon z łukową sofą MONACO, dwa fotele ORBIT, stolik LUNA na dywanie WAVE, lampa ARCO, komoda LINEA
    static void V2SalonS1(float y)
    {
        var N=Vector3.forward;var S_=Vector3.back;V2Tlo(55.3f,84.5f,-34.93f,1f);V2Podium(60f,-31.75f,9.6f,5.7f,.9f);float p=y+V2PodW+.006f;v2Pod=V2PodW;
        V2Mebel("DYWAN_WAVE",new Vector3(59.4f,p,-32.2f),N,new Vector4(-1.6f,1.6f,-1.1f,1.1f),null);
        V2Mebel("SOFA_MONACO",new Vector3(59.4f,p,-33.75f),N,new Vector4(-1.63f,1.63f,-.75f,.51f),new Vector2(2.05f,.55f));
        V2Mebel("STOLIK_LUNA",new Vector3(59.4f,p+.02f,-32.10f),N,new Vector4(-.81f,.74f,-.52f,.57f),new Vector2(1.05f,.35f));
        V2Mebel("FOTEL_ORBIT",new Vector3(58.0f,p,-30.15f),new Vector3(.35f,0f,-1f),new Vector4(-.52f,.52f,-.56f,.38f),null);
        V2Mebel("FOTEL_ORBIT",new Vector3(60.8f,p,-30.15f),new Vector3(-.35f,0f,-1f),new Vector4(-.52f,.52f,-.56f,.38f),null);
        V2Mebel("LAMPA_ARCO",new Vector3(57.15f,p,-33.9f),S_,new Vector4(.45f,.95f,-.2f,.2f),new Vector2(.95f,-.85f));
        V2Mebel("KOMODA_LINEA",new Vector3(63.05f,p,-34.0f),N,new Vector4(-.96f,.96f,-.22f,.24f),new Vector2(1.12f,.62f));
        V2Tylko("DYWAN_WAVE",new Vector3(59.4f,p,-32.2f),N,new Vector4(-2.0f,-1.1f,.6f,1.3f),new Vector2(-1.85f,1.25f));v2Pod=0f;
        V2DonicaSalon(new Vector3(55.6f,y,-27.6f),20);V2DonicaSalon(new Vector3(65.1f,y,-34.1f),170);
    }
    // S2: jadalnia ze stołem ATLAS, nad nim żyrandol HALO na linkach z sufitu, na ścianie lustro ECLIPSE
    static void V2SalonS2(float y)
    {
        var N=Vector3.forward;float zyr=y+3.05f;V2Podium(70f,-30.9f,6.2f,4.6f,.9f);float p=y+V2PodW+.006f;v2Pod=V2PodW;
        V2Mebel("STOL_ATLAS",new Vector3(70f,p,-30.9f),N,new Vector4(-1.25f,1.25f,-1.08f,1.08f),new Vector2(1.95f,1.25f));
        V2Mebel("ZYRANDOL_HALO",new Vector3(70f,zyr,-30.9f),N,new Vector4(-2.35f,-1.85f,.90f,1.40f),new Vector2(-2.15f,1.25f));v2Pod=0f;
        for(int i=0;i<3;i++){float a=i*120f*Mathf.Deg2Rad;m.Tube(chrome,new Vector3(70f+Mathf.Cos(a)*.10f,G1Ceil0,-30.9f+Mathf.Sin(a)*.10f),new Vector3(70f+Mathf.Cos(a)*.10f,zyr-.02f,-30.9f+Mathf.Sin(a)*.10f),.004f,6);}
        HSideboard(new Vector3(70f,y,-34.88f+.47f),N,2.4f,BraxKatalog.Graphite,gStoneTop);HTableLamp(new Vector3(69.0f,y+.78f,-34.62f),.46f,gStoneTop);HVase(new Vector3(71.0f,y+.78f,-34.64f),.36f,gStoneTop);
        V2Mebel("LUSTRO_ECLIPSE",new Vector3(70f,y+1.78f,-34.878f),N,new Vector4(-.9f,.9f,0f,.75f),new Vector2(1.50f,.55f));
        V2DonicaSalon(new Vector3(74.4f,y,-34.1f),10);
    }
    static void V2SalonS3(float y)
    {
        V2Podium(79.6f,-32.35f,6.2f,4.9f,.9f);float p=y+V2PodW+.006f;v2Pod=V2PodW;
        V2Mebel("LOZKO_ROYAL",new Vector3(79.6f,p,-33.35f),Vector3.forward,new Vector4(-1.5f,1.5f,-1.17f,1.11f),new Vector2(1.75f,1.55f));
        // przy szybie wschodniej: granatowa sofa i białe łóżko, przodem do alejki
        V2Podium(79.4f,-25.1f,4.6f,5.0f,.9f);V2Mebel("SOFA_DUBAI_WELUR",new Vector3(80.7f,p,-25.1f),Vector3.left,new Vector4(-1.67f,1.72f,-.55f,1.37f),new Vector2(-1.95f,1.15f));
        V2Podium(79.4f,-18.0f,4.6f,5.0f,.9f);V2Mebel("LOZKO_ROYAL_SKORA",new Vector3(80.3f,p,-18.0f),Vector3.left,new Vector4(-1.5f,1.5f,-1.17f,1.11f),new Vector2(1.80f,1.65f));v2Pod=0f;
        V2DonicaSalon(new Vector3(83.9f,y,-29.0f),0);V2DonicaSalon(new Vector3(83.9f,y,-21.6f),140);
    }
    static void V2SalonN1(float y,Transform books)
    {
        var S_=Vector3.back;V2Tlo(55.2f,84.5f,4.93f,-1f);V2Podium(60f,2.45f,8.6f,4.7f,.9f);float p=y+V2PodW+.006f;v2Pod=V2PodW;
        V2Mebel("SOFA_DUBAI",new Vector3(60f,p,3.95f),S_,new Vector4(-1.67f,1.72f,-.55f,1.37f),new Vector2(-2.0f,.75f));v2Pod=0f;
        HCoffeeRect(new Vector3(60.75f,p,2.55f),S_,1.10f,.60f,.38f,gStoneTop,gCinemaDark);
        foreach(float x in new[]{57.6f,63.3f})HFloorLamp(new Vector3(x,p,4.1f));V2DonicaSalon(new Vector3(65.0f,y,4.1f),130);
    }
    static void V2SalonN2(float y,Transform books)
    {
        var S_=Vector3.back;HBookcase(new Vector3(70f,y,4.88f-.36f),S_,4.4f,2.6f,BraxKatalog.Graphite,books);V2Podium(70f,.95f,6.2f,4.4f,.9f);v2Pod=V2PodW;
        V2Mebel("STOL_ATLAS_CZARNY",new Vector3(70f,y+V2PodW+.006f,.95f),S_,new Vector4(-1.25f,1.25f,-1.08f,1.08f),new Vector2(1.95f,1.25f));v2Pod=0f;
        foreach(float x in new[]{69.2f,70f,70.8f})HPendant(new Vector3(x,y+2.15f,.95f),.16f,G1Ceil0-.065f);
    }
    static void V2SalonN3(float y)
    {
        V2Podium(79.8f,2.35f,6.2f,4.9f,.9f);v2Pod=V2PodW;
        V2Mebel("LOZKO_ROYAL_WELUR",new Vector3(79.8f,y+V2PodW+.006f,3.40f),Vector3.back,new Vector4(-1.5f,1.5f,-1.17f,1.11f),new Vector2(1.75f,1.55f));v2Pod=0f;
        V2DonicaSalon(new Vector3(84.0f,y,-1.6f),145);
    }
    static void V2SalonFotele(float y)
    {
        V2Podium(65f,-11.7f,18.6f,2.7f,.9f);float p=y+V2PodW+.006f;v2Pod=V2PodW;string[] id={"FOTEL_ORBIT","FOTEL_ORBIT_SKORA","FOTEL_ORBIT_BOUCLE","FOTEL_ORBIT_GRANAT"};
        for(int i=0;i<4;i++)V2Mebel(id[i],new Vector3(58.0f+i*4.66f,p,-11.6f),new Vector3(.12f*(i%2==0?1f:-1f),0f,-1f),new Vector4(-.52f,.52f,-.56f,.38f),new Vector2(.98f,.52f));v2Pod=0f;
        for(int i=0;i<3;i++)HCoffeeRound(new Vector3(60.33f+i*4.66f,p,-11.5f),.30f,.45f,gStoneTop,gCinemaDark);
    }
    // naprzeciw wejścia z galerii: bordowa sofa na okrągłym podeście pod świetlistą obręczą
    static void V2SalonBohater(float y)
    {
        V2Podium(52.6f,-19f,5.6f,5.6f,2.78f);v2Pod=V2PodW;V2Mebel("SOFA_MONACO_WELUR",new Vector3(53.5f,y+V2PodW+.006f,-19f),Vector3.left,new Vector4(-1.63f,1.63f,-.75f,.51f),new Vector2(-1.75f,.85f));v2Pod=0f;
        V2Obrecz(new Vector3(52.6f,y+3.55f,-19f),2.1f,Quaternion.identity,G1Ceil0-.03f,frame);
        HFloorLamp(new Vector3(48.6f,y,-1.2f));V2Podium(51.0f,-3.6f,5.4f,3.8f,.9f);V2DonicaSalon(new Vector3(53.0f,y+V2PodW,-3.2f),150);
        HCoffeeRound(new Vector3(51.0f,y+V2PodW,-3.6f),.80f,.75f,gStoneTop,gCinemaDark);HTableLamp(new Vector3(50.7f,y+V2PodW+.75f,-3.8f),.50f,gStoneTop);HTableLamp(new Vector3(51.4f,y+V2PodW+.75f,-3.3f),.36f,gCinemaDark);
        for(int i=0;i<7;i++){float a=i*51.4f*Mathf.Deg2Rad,r=i==0?0f:.55f;HPendant(new Vector3(51.0f+Mathf.Sin(a)*r,y+2.35f+(i%3)*.28f,-3.6f+Mathf.Cos(a)*r),.13f+(i%2)*.04f,G1Ceil0-.065f);}
    }
    // samo miejsce kupowania z tabliczką (model stoi już obok)
    static void V2Tylko(string id,Vector3 p,Vector3 f,Vector4 obrys,Vector2 tab)
    {
        var t=new GameObject("KOLEKCJA miejsce "+id).transform;t.SetParent(g1Goods,false);t.position=Wld(p);t.rotation=root.rotation*Quaternion.LookRotation(f,Vector3.up);
        V2Tabliczka(id,p,f,tab);v2Meble.Add((id,t,obrys));
    }
    static void V2SalonKoniec()
    {
        if(v2Meble.Count==0)return;
        var g=new GameObject("G1 SOBCZAK MEBLE | kupowanie kolekcji");g.transform.SetParent(g1Goods,false);g.transform.position=Wld(new Vector3(66f,G1F0,-14f));
        var s=g.AddComponent<BraxSalonMebli>();s.skala=K;s.ids=new string[v2Meble.Count];s.meble=new Transform[v2Meble.Count];s.obrysy=new Vector4[v2Meble.Count];
        for(int i=0;i<v2Meble.Count;i++){s.ids[i]=v2Meble[i].id;s.meble[i]=v2Meble[i].t;s.obrysy[i]=v2Meble[i].o;}
        Debug.Log("G1_V2 salon mebli: do kupienia "+v2Meble.Count);v2Meble.Clear();
    }
}
