using System;
using UnityEngine;
using Ui=BraxChampionsStanowisko.Ui;
using D=BraxChampionsKasynoDzwieki.D;
namespace Braxhorn.Wawer {
 [DisallowMultipleComponent]
 public sealed class BarWawerB01 : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu {
    public TextAsset ruch;
    public Renderer[] leon,bruno;
    public AudioSource lewy,prawy,szklo;
    public GameObject[] zamowienia;
    public int[] ceny={45,50,45,35};
    public static readonly string[] Nazwy={"Sunset","Szmaragd","Rubin","Cytrus"};
    static readonly float[] x={-3.06f,-2.06f,-1.05f,0,1.05f,2.06f,3.06f};
    static readonly Color zielony=new Color(.018f,.17f,.16f),grafit=new Color(.014f,.049f,.05f),
        zloty=new Color(1,.79f,.47f),bialy=new Color(1,.97f,.91f);
    public const int Klatki=1440, Fps=24, L=63, R=61, Stride=6+12*(L+R);
    readonly Vector4[] matL=new Vector4[192],matR=new Vector4[192];
    MaterialPropertyBlock blokL,blokR;
    float[] ruchy;
    int ostatni=-1,wybor=-1,klatka=-1,miejsce=3;
    bool tylkoZero,przyBarze,mowi,brak,gotowe;
    double start;
    public int Wydano { get; private set; }
    void OnEnable(){
        if(ruchy==null){
            if(!ruch||!BitConverter.IsLittleEndian)throw new InvalidOperationException("B01 / brak ruchu LE");
            byte[] src=ruch.bytes;
            if(src.Length!=4*Klatki*Stride)throw new InvalidOperationException("B01 / długość klipu");
            ruchy=new float[Klatki*Stride];Buffer.BlockCopy(src,0,ruchy,0,src.Length);
            blokL=new MaterialPropertyBlock();blokR=new MaterialPropertyBlock();
        }
        klatka=-1;StartCzas(false);KadrRuchu(0);BraxInterakcje.Dodaj(this);
    }
    void OnDisable(){
        BraxInterakcje.Usun(this);
        if(BraxChampionsStanowisko.Gra(this,0))BraxChampionsStanowisko.Wstan();
        Reset();Cisza();
    }
    void Cisza(){lewy.Stop();prawy.Stop();szklo.Stop();mowi=false;klatka=-1;}
    void StartCzas(bool rozmowa){
        Cisza();start=AudioSettings.dspTime+.12;mowi=rozmowa;
        if(rozmowa){lewy.PlayScheduled(start);prawy.PlayScheduled(start);}
        szklo.loop=true;szklo.PlayScheduled(start);
    }
    void Aktor(int offset,int ile,Renderer[] renderery,Vector4[] mac,MaterialPropertyBlock blok){
        int i=offset;
        var twarz=new Vector4(0,mowi?ruchy[i]:0,mowi?ruchy[i+1]:0,ruchy[i+2]);
        i+=3;
        for(int j=0;j<ile*3;j++,i+=4)mac[j]=new Vector4(ruchy[i],ruchy[i+1],ruchy[i+2],ruchy[i+3]);
        blok.SetVector("_Speak",twarz);blok.SetVectorArray("_Bones",mac);
        foreach(var r in renderery)r.SetPropertyBlock(blok);
    }
    void KadrRuchu(int f){
        if(klatka==f)return;
        klatka=f;int k=f*Stride;
        Aktor(k,L,leon,matL,blokL);Aktor(k+3+L*12,R,bruno,matR,blokR);
    }
    void Update(){
        double elapsed=Math.Max(0,AudioSettings.dspTime-start);
        if(mowi&&elapsed>=60){mowi=false;klatka=-1;}
        if(!przyBarze){
            bool widac=false;
            for(int i=0;i<leon.Length;i++)if(leon[i].isVisible||bruno[i].isVisible){widac=true;break;}
            if(!widac)return;
        }
        KadrRuchu((int)((elapsed%60.0)*Fps));
    }
    void Reset(){
        przyBarze=false;tylkoZero=false;wybor=-1;brak=false;gotowe=false;
        if(zamowienia!=null)foreach(var v in zamowienia)if(v)v.SetActive(false);
    }
    void Efekt(D d){BraxChampionsKasynoDzwieki.Graj(d,transform.TransformPoint(new Vector3(x[miejsce],1.14f,-.32f)),.68f,1);}
    public string Kontekst(Vector3 gracz){
        if(BraxChampionsStanowisko.Aktywne)return "";
        var q=transform.InverseTransformPoint(gracz);
        return Mathf.Abs(q.x)<=3.74f&&q.y>=-.5f&&q.y<1.25f&&q.z<=-.61f&&q.z>=-2.35f?"POROZMAWIAJ Z BARMANEM":"";
    }
    public bool Wykonaj(Vector3 gracz){
        if(Kontekst(gracz)=="")return false;
        Reset();var q=transform.InverseTransformPoint(gracz);
        miejsce=3;for(int j=0;j<x.Length;j++)if(Mathf.Abs(q.x-x[j])<Mathf.Abs(q.x-x[miejsce]))miejsce=j;
        BraxChampionsStanowisko.Wejdz(this,0);
        if(!BraxChampionsStanowisko.Gra(this,0))return false;
        przyBarze=true;StartCzas(true);return true;
    }
    public string Tytul(int i){return "WAWER   /   COCKTAIL BAR";}
    public void Kadr(int i,Camera k,out Vector3 oko,out Quaternion obrot){
        float xx=x[miejsce];oko=transform.TransformPoint(new Vector3(xx,1.56f,-1.38f));
        var cel=transform.TransformPoint(new Vector3(gotowe?xx:xx*.59f,gotowe?1.28f:1.47f,gotowe?-.12f:.58f));
        obrot=Quaternion.LookRotation(cel-oko,transform.up);
    }
    public void Wstal(int i){Reset();lewy.Stop();prawy.Stop();mowi=false;klatka=-1;}
    static Rect Czesc(Rect r,float x0,float y0,float w,float h){
        return new Rect(r.x+x0*r.width+1,r.y+y0*r.height+1,r.width*w-2,r.height*h-2);
    }
    bool Tap(Ui u,Rect r,string label,bool main=false){
        if(ostatni==Time.frameCount||!u.Przycisk(r,label,main?zloty:zielony,main?grafit:bialy,true,main))return false;
        ostatni=Time.frameCount;return true;
    }
    void Podaj(){
        if(gotowe||wybor<0||wybor>=4||ceny[wybor]<=0||!zamowienia[wybor])return;
        string nazwa=Nazwy[wybor]+(tylkoZero?" 0%":"");
        if(!BraxPortfel.Zaplac(ceny[wybor],"Bar Wawer / "+nazwa)){
            brak=true;Efekt(D.Blad);return;
        }
        gotowe=true;Wydano++;brak=false;
        var kubek=zamowienia[wybor];kubek.transform.localPosition=new Vector3(x[miejsce],1.100f,-.316f);
        kubek.SetActive(true);Efekt(D.Kasa);
    }
    public void Panel(int i,Ui u){
        if(!przyBarze)return;
        var r=u.dol;
        if(mowi){
            string txt=BarNapisy.Przy((float)(AudioSettings.dspTime-start));
            if(txt!=""){
                Rect t=new Rect(r.x,r.y-.53f*r.height,r.width,.5f*r.height);
                var c=GUI.color;GUI.color=grafit;GUI.DrawTexture(t,Texture2D.whiteTexture);GUI.color=c;
                u.Tekst(t,txt,txt.Length>76?.018f:.021f,bialy);
            }
        }
        string napoj=wybor<0?"":Nazwy[wybor]+(tylkoZero?" 0%":"")+"  ·  "+ceny[wybor]+" zł";
        string tekst=brak?"Brak środków":gotowe?"Podano "+napoj:wybor>=0?napoj:"Wybierz koktajl";
        u.Tekst(Czesc(r,0,0,.68f,.40f),tekst+"    /    "+BraxPortfel.Stan+" zł",.023f,zloty);
        if(Tap(u,Czesc(r,.68f,0,.32f,.40f),mowi?"Wycisz rozmowę":"Rozmowa 60 s")){
            if(mowi){lewy.Stop();prawy.Stop();mowi=false;klatka=-1;}else StartCzas(true);
            return;
        }
        if(gotowe){
            if(Tap(u,Czesc(r,0,.41f,1,.59f),"Odbierz",true)){
                zamowienia[wybor].SetActive(false);wybor=-1;gotowe=false;tylkoZero=false;Efekt(D.Klik);
            }return;
        }
        if(wybor<0){
            for(int j=0;j<4;j++)if(Tap(u,Czesc(r,j*.25f,.41f,.25f,.59f),Nazwy[j]+" "+ceny[j])){
                wybor=j;Efekt(D.Klik);return;
            }
        }else{
            if(Tap(u,Czesc(r,0,.41f,.24f,.59f),"Wróć")){wybor=-1;tylkoZero=false;brak=false;Efekt(D.Klik);return;}
            if(Tap(u,Czesc(r,.24f,.41f,.35f,.59f),tylkoZero?"Wersja 0%":"Klasyczny")){tylkoZero=!tylkoZero;Efekt(D.Klik);return;}
            if(Tap(u,Czesc(r,.59f,.41f,.41f,.59f),"Zamów "+ceny[wybor]+" zł",true))Podaj();
        }
    }
 }
}
