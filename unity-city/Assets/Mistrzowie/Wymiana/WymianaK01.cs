using System;
using UnityEngine;
using Ui=BraxChampionsStanowisko.Ui;
using D=BraxChampionsKasynoDzwieki.D;
namespace Braxhorn.Wawer {
 [DisallowMultipleComponent]
 public sealed class WymianaK01 : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu {
    public Transform drawer,chips,receipt,notes;
    public Renderer lcd;
    public Vector3 approach,eye,target;
    enum Step { Home, Amount, Review, Paid }
    Step step;
    bool buy;
    int qty;
    string msg="";
    float start;
    int last=-1;
    readonly WymianaSalda tx=new WymianaSalda();
    static readonly Color glass=new Color(.01f,.078f,.08f,.98f),deep=new Color(.02f,.18f,.18f),
        mint=new Color(.38f,1f,.83f),gold=new Color(.99f,.78f,.42f),cream=new Color(.99f,.98f,.91f);
    WymianaLCD screen;
    readonly static string[] pad={"1","2","3","1 000","4","5","6","10 000","7","8","9","100 000","C","0","COFNIJ","1 000 000"};
    static string F(long n){return WymianaSalda.Format(n);}
    void OnEnable(){BraxInterakcje.Dodaj(this);ResetUI();}
    void OnDisable(){
        BraxInterakcje.Usun(this);
        if(BraxChampionsStanowisko.Gra(this,0))BraxChampionsStanowisko.Wstan();
        ResetUI();
    }
    void OnDestroy(){if(screen!=null)Destroy(screen.tex);}
    void Sfx(D d){BraxChampionsKasynoDzwieki.Graj(d,transform.position,.75f,1f);}
    public string Kontekst(Vector3 gracz){
        if(BraxChampionsStanowisko.Aktywne)return "";
        var p=transform.InverseTransformPoint(gracz)-approach;
        return Mathf.Abs(p.x)<.63f&&Mathf.Abs(p.y)<1.22f&&Mathf.Abs(p.z)<.58f?"WYMIEŃ ŻETONY":"";
    }
    public bool Wykonaj(Vector3 gracz){
        if(Kontekst(gracz)=="")return false;
        ResetUI();BraxChampionsStanowisko.Wejdz(this,0);
        if(!BraxChampionsStanowisko.Gra(this,0))return false;
        Sfx(D.Terminal);return true;
    }
    public string Tytul(int i){return "WAWER  /  KASA";}
    public void Kadr(int i,Camera camera,out Vector3 oko,out Quaternion obrot){
        oko=transform.TransformPoint(eye);obrot=Quaternion.LookRotation(transform.TransformPoint(target)-oko,transform.up);
    }
    public void Wstal(int i){ResetUI();}
    static void Slide(Transform t,float distance,bool active){
        if(!t)return;
        t.localPosition=new Vector3(0,0,distance);
        if(t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
    }
    void Dispense(float t){
        bool paid=step==Step.Paid;
        float d=Mathf.SmoothStep(.087f,-.081f,Mathf.Clamp01(t/.65f));
        Slide(drawer,paid?d:.087f,true);
        Slide(chips,paid?d:.087f,paid&&buy);
        Slide(notes,Mathf.SmoothStep(.095f,0,Mathf.Clamp01(t/.67f)),paid&&!buy);
        Slide(receipt,Mathf.SmoothStep(.15f,0,Mathf.Clamp01((t-.33f)/.58f)),paid);
    }
    bool animating,printed;
    void Update(){
        if(!animating)return;
        float t=Time.unscaledTime-start;Dispense(t);
        if(t>.33f&&!printed){printed=true;Sfx(D.DrukBet);}
        if(t>=.92f)animating=false;
    }
    void ResetUI(){
        animating=false;tx.Cancel();step=Step.Home;qty=0;msg="";Dispense(0);
        if(lcd)lcd.SetPropertyBlock(null);
    }
    void Paint(){
        if(!lcd)return;
        if(screen==null)screen=new WymianaLCD();
        bool preview=step==Step.Review;
        screen.Show(step==Step.Paid?"WYMIENIONO":preview?"SALDA PO WYMIANIE":buy?"KUP ŻETONY":"WYPŁAĆ GOTÓWKĘ",
          F(qty)+" ZŁ",preview?tx.AfterCash:BraxPortfel.Stan,preview?tx.AfterChips:BraxChampionsKasyno.Kredyt);
        var block=new MaterialPropertyBlock();block.SetTexture("_MainTex",screen.tex);lcd.SetPropertyBlock(block);
    }
    static Rect Cell(Rect r,int i,int j,int cols,int rows,float pad=3){
        float w=r.width/cols,h=r.height/rows;
        return new Rect(r.x+w*i+pad,r.y+h*j+pad,w-2*pad,h-2*pad);
    }
    static void Box(Rect r){
        var old=GUI.color;GUI.color=glass;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
    }
    bool Tap(Ui u,Rect r,string text,bool main=false,bool active=true){
        if(!u.Przycisk(r,text,main?gold:deep,main?glass:cream,active,main)||Time.frameCount==last)return false;
        last=Time.frameCount;return true;
    }
    Vector3 OnLCD(float x,float y){return transform.TransformPoint(new Vector3(x,1.45566f+y*.98769f,-.31479f+y*.15643f));}
    bool Touch(Ui u,float x){
        if(Time.frameCount==last||!u.Dotyk(OnLCD(x,-.106f),OnLCD(x+.294f,-.106f),OnLCD(x+.294f,-.187f),OnLCD(x,-.187f)))return false;
        last=Time.frameCount;return true;
    }
    void Enter(bool b){buy=b;step=Step.Amount;qty=0;msg="";Paint();Sfx(D.Klik);}
    void Key(string k){
        msg="";
        if(k=="C")qty=0;
        else if(k=="COFNIJ")qty/=10;
        else if(k.Length==1){
            long n=(long)qty*10+(k[0]-'0');
            if(n<=int.MaxValue)qty=(int)n;
            else {msg="Przekroczony limit kwoty";Sfx(D.Blad);}
        }
        else qty=int.Parse(k.Replace(" ",""));
        Paint();
    }
    public void Panel(int i,Ui u){
        var foot=u.dol;
        var area=new Rect(u.gora.x,u.gora.yMax+u.m,u.gora.width,foot.y-u.gora.yMax-2*u.m);
        float p=Math.Min(foot.height*.032f,4);
        if(step==Step.Home){
            u.Tekst(Cell(foot,0,0,2,2),"Portfel   "+F(BraxPortfel.Stan)+" zł",.029f,cream);
            u.Tekst(Cell(foot,1,0,2,2),"Żetony   "+F(BraxChampionsKasyno.Kredyt),.029f,mint);
            if(Tap(u,Cell(foot,0,1,2,2,p),"Kup żetony",true)||Touch(u,-.307f)){Enter(true);return;}
            if(Tap(u,Cell(foot,1,1,2,2,p),"Wypłać gotówkę")||Touch(u,.012f))Enter(false);
            return;
        }
        if(step==Step.Paid){
            u.Tekst(Cell(foot,0,0,1,2),"Wymieniono  "+F(qty)+(buy?" zł na żetony":" żetonów na zł"),.032f,mint);
            if(Tap(u,Cell(foot,0,1,2,2,p),"Kolejna wymiana",false,!animating)){ResetUI();return;}
            if(Tap(u,Cell(foot,1,1,2,2,p),"Zakończ",true,!animating))BraxChampionsStanowisko.Wstan();
            return;
        }
        Box(area);
        if(step==Step.Review){
            u.Tekst(Cell(area,0,0,1,5),buy?"Zakup żetonów":"Wypłata gotówki",.037f,mint);
            u.Tekst(Cell(area,0,1,1,5),F(qty)+" zł  =  "+F(qty)+" żet.",.044f,gold);
            u.Tekst(Cell(area,0,2,2,5),"PRZED",.025f,cream);
            u.Tekst(Cell(area,1,2,2,5),"PO WYMIANIE",.025f,mint);
            float fs=tx.AfterCash>=10000000000L||tx.Cash>=10000000000L?.023f:.031f;
            u.Tekst(Cell(area,0,3,2,5),F(tx.Cash)+" zł",fs,cream);
            u.Tekst(Cell(area,1,3,2,5),F(tx.AfterCash)+" zł",fs,mint);
            u.Tekst(Cell(area,0,4,2,5),F(tx.Chips)+" żet.",.031f,cream);
            u.Tekst(Cell(area,1,4,2,5),F(tx.AfterChips)+" żet.",.031f,mint);
            if(Tap(u,Cell(foot,0,0,2,1,p),"Anuluj")){ResetUI();return;}
            if(Tap(u,Cell(foot,1,0,2,1,p),"Potwierdź",true)){
                if(tx.Confirm()){
                    step=Step.Paid;start=Time.unscaledTime;printed=false;animating=true;
                    Dispense(0);Sfx(buy?D.Zetony:D.Kasa);
                }else{msg=tx.Error;step=Step.Amount;Sfx(D.Blad);}
                Paint();
            }
            return;
        }
        int max=WymianaSalda.Max(buy);
        u.Tekst(Cell(area,0,0,1,6),(buy?"Zakup   ":"Wypłata   ")+F(qty)+" zł",.044f,gold);
        u.Tekst(Cell(area,0,1,1,6),msg==""?"1 żeton = 1 zł     /     maks. "+F(max)+" zł":msg,.029f,msg==""?mint:gold);
        for(int n=0;n<16;n++)if(Tap(u,Cell(area,n%4,2+n/4,4,6,p),pad[n])){Key(pad[n]);return;}
        if(Tap(u,Cell(foot,0,0,3,1,p),"Wróć")){ResetUI();return;}
        bool limited=buy?(long)max<BraxPortfel.Stan:max<BraxChampionsKasyno.Kredyt;
        if(Tap(u,Cell(foot,1,0,3,1,p),limited?"Maksimum":"Całość",false,max>0)){qty=max;msg="";Paint();return;}
        if(Tap(u,Cell(foot,2,0,3,1,p),"Sprawdź",true,qty>0&&msg!="Przekroczony limit kwoty")){
            if(tx.Review(buy,qty))step=Step.Review;
            else {msg=tx.Error;Sfx(D.Blad);}
            Paint();
        }
    }
 }
}
