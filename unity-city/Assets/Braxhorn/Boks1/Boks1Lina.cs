using UnityEngine;
using UnityEngine.Rendering;

// Geometria na podstawie BraxLina z miasta. Ten komponent dotyczy wyłącznie BOKS1.
// Obiekt dynamicznej siatki ma w świecie pozycję zero, obrót i skalę jednostkową.
[DisallowMultipleComponent, RequireComponent(typeof(MeshFilter))]
public sealed class Boks1Lina : MonoBehaviour
{
    public Vector3 a,b;
    public Vector3 naZewnatrz=Vector3.forward;
    public float[] wysokosci={1.4f,1.7f,2f,2.3f};
    public float promien=.025f, maksUgiecie=.20f;
    public int odcinki=24,boki=10;
    const int Poziomy=4;
    Vector3 os;
    float odwrotnosc, podest, skala;
    Vector3[] baza, teraz;
    Mesh siatka;
    bool wGrze,odksztalcona;
    BoksRopeDynamics solver;

    void Awake() { Zbuduj(); }
    void OnEnable() { BraxGymPlayer.OnCios+=Cios; }
    void OnDisable()
    {
        BraxGymPlayer.OnCios-=Cios;
        Wyprostuj();
    }
    void OnDestroy()
    {
        // Usuwaj tylko własny bufor gry. Siatka podglądu z assetu pozostaje w projekcie.
        if(wGrze && siatka) Destroy(siatka);
    }
    internal void Wyprostuj()
    {
        if(solver!=null)solver.Reset();
        if(odksztalcona && siatka) Wgraj(baza);
        odksztalcona=false;
    }
    static void Trojkat(int[] indeksy,ref int j,int u,int v,int w)
    {
        indeksy[j++]=u; indeksy[j++]=v; indeksy[j++]=w;
    }
    public void Zbuduj()
    {
        if(wGrze && siatka)Destroy(siatka);
        wGrze=Application.isPlaying;
        skala=maksUgiecie/.2f;
        podest=wysokosci[0]-.4f*skala;
        os=b-a;
        float dl=os.magnitude;
        odwrotnosc=1f/Mathf.Max(.0001f,dl);
        os=os*odwrotnosc;
        var bok=Vector3.Cross(Vector3.up,os).normalized;
        solver=new BoksRopeDynamics(wysokosci,maksUgiecie,promien,podest);
        int liczba=Poziomy*(odcinki+1)*(boki+1)+4*Poziomy*2;
        baza=new Vector3[liczba]; teraz=new Vector3[liczba];
        var normalne=new Vector3[liczba];
        var uv=new Vector2[liczba];
        var tr=new int[6*(Poziomy*odcinki*boki+4*(Poziomy-1))];
        int k=0,j=0;
        for(int i=0;i<Poziomy;i++)
        {
            for(int s=0;s<=odcinki;s++)
            {
                float t=(float)s/odcinki;
                Vector3 c=a+(b-a)*t+Vector3.up*wysokosci[i];
                for(int q=0;q<=boki;q++)
                {
                    float kat=q*Mathf.PI*2f/boki;
                    Vector3 kier=bok*Mathf.Cos(kat)+Vector3.up*Mathf.Sin(kat);
                    baza[k]=c+kier*promien; normalne[k]=kier;
                    uv[k]=new Vector2(dl*t/.30f,(float)q/boki);
                    if(s<odcinki && q<boki)
                    {
                        int p=k+boki+1;
                        Trojkat(tr,ref j,k,k+1,p);
                        Trojkat(tr,ref j,k+1,p+1,p);
                    }
                    k++;
                }
            }
        }
        // Dwie taśmy, po dwie strony. Każda taśma ma niezależne węzły na czterech linach.
        for(int z=1;z<=2;z++)
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 c=a+(b-a)*(z/3f)+bok*((promien+.004f*skala)*side);
            for(int i=0;i<Poziomy;i++)
            {
                float y=wysokosci[i]+(i==0?-.03f:i==Poziomy-1?.03f:0f)*skala;
                if(i<Poziomy-1)
                {
                    int l=k+(side>0?2:1),r=k+(side>0?1:2);
                    Trojkat(tr,ref j,k,l,r); Trojkat(tr,ref j,r,l,k+3);
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float w=sign*.015f*skala;
                    baza[k]=c+os*w+Vector3.up*y; normalne[k]=bok*side;
                    uv[k++]=new Vector2(w,y);
                }
            }
        }
        siatka=new Mesh{name="BOKS1 liny ringu"};
        siatka.MarkDynamic();
        siatka.vertices=baza; siatka.normals=normalne; siatka.uv=uv;
        siatka.triangles=tr;
        siatka.RecalculateBounds();
        var granice=siatka.bounds;
        granice.Expand(2f*(maksUgiecie+.10f*skala));
        siatka.bounds=granice;
        GetComponent<MeshFilter>().sharedMesh=siatka;
        odksztalcona=false;
    }
    bool Wzgledem(Vector3 p,out float t,out float q)
    {
        Vector3 d=p-a;
        t=Vector3.Dot(d,os)*odwrotnosc;
        q=-Vector3.Dot(d,naZewnatrz);
        return t>=-.05f && t<=1.05f;
    }
    void Cios(Vector3 kto,Vector3 kierunek,bool kop)
    {
        float t,q;
        if(!isActiveAndEnabled || solver==null || Mathf.Abs(kto.y-podest)>.35f*skala ||
           !Wzgledem(kto,out t,out q) || q<0 || q>1.3f) return;
        kierunek.y=0;
        if(Vector3.Dot(kierunek.normalized,naZewnatrz)<.4f) return;
        solver.Strike(Mathf.Clamp(t,.08f,.92f),kop);
    }
    internal struct Body
    {
        public Vector3 center;
        public float radius,bottom,top;
    }
    void Kontakt(int slot,Body body)
    {
        float t,q;
        if(body.radius<=0 || !Wzgledem(body.center,out t,out q) ||
            q<-(maksUgiecie+body.radius) || q>body.radius+2.5f) return;
        solver.Contact(slot,t,q,body.radius,body.bottom,body.top);
    }
    void Wgraj(Vector3[] v)
    {
        siatka.SetVertices(v,0,v.Length,MeshUpdateFlags.DontRecalculateBounds);
    }
    internal void Krok(Body gracz, Body sparing,float dt)
    {
        if(solver==null || !isActiveAndEnabled || !siatka) return;
        Kontakt(0,gracz); Kontakt(1,sparing);
        if(!solver.Step(dt)) return;
        // Jeden odczyt na przekrój. Żadnych nowych tablic w trakcie treningu.
        int k=0;
        for(int i=0;i<Poziomy;i++)
        for(int s=0;s<=odcinki;s++)
        {
            Vector3 shift=naZewnatrz*solver.Offset((float)s/odcinki,i);
            for(int q=0;q<=boki;q++) {teraz[k]=baza[k]+shift;k++;}
        }
        for(int z=1;z<=2;z++)
        for(int side=0;side<2;side++)
        for(int i=0;i<Poziomy;i++)
        {
            Vector3 shift=naZewnatrz*solver.Offset(z/3f,i);
            teraz[k]=baza[k]+shift;k++;
            teraz[k]=baza[k]+shift;k++;
        }
        Wgraj(teraz);odksztalcona=true;
    }
}
