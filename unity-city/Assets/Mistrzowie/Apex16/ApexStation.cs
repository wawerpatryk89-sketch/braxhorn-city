using System;
using UnityEngine;
using Ui=BraxChampionsStanowisko.Ui;
using Sound=BraxChampionsKasynoDzwieki;
namespace Braxhorn.Arena {
[DisallowMultipleComponent]
public sealed class ApexStation : MonoBehaviour, IBraxStanowisko {
    public BraxSeat[] seats;
    public Vector3[] eyes;
    public Renderer board;
    public Renderer[] panels;
    static readonly string[] Titles={"Nocny Sprint","Quiz miejski","Bingo 75"};
    static readonly string[] Tips={"18 bramek   ·   Zmieniaj pas. Ominięcie dodaje 0,65 s.",
        "6 pytań   ·   Odpowiedz w 8 s. Szybsza odpowiedź daje więcej punktów.",
        "5 pól w linii, także ukośnie. Środek jest wolny. Numery zaznaczają się same."};
    static readonly string[] Lanes={"LEWO","ŚRODEK","PRAWO"};
    static readonly int[] Fees={0,10,20,50};
    static readonly Color Dark=new Color(.023f,.04f,.096f,.97f),Gold=new Color(1,.82f,.49f),White=new Color(.94f,.96f,1),Cyan=new Color(.37f,1,.87f),Red=new Color(1,.35f,.52f);
    readonly ApexRound g=new ApexRound();
    ApexDisplay display;
    int mode,feeIndex,active=-1,delivered=-1,frame=-1;
    float then,elapsed;
    bool paid,busy,close;
    static int Balance {get{return (int)Math.Min((long)int.MaxValue,(long)BraxChampionsKasyno.Kredyt);}}
    void Awake(){g.Seed(Guid.NewGuid().GetHashCode()&0x7fffffff);}
    void Start(){
        for(int j=0;j<seats.Length;j++)BraxChampionsStanowisko.Rejestruj(this,seats[j],j);
    }
    public string Tytul(int i){return "WAWER  /  APEX 16  ·  "+(i+1);}
    public void Kadr(int i,Camera kamera,out Vector3 oko,out Quaternion obrot){
        var pos=eyes[i];var toward=new Vector3(pos.x*.13f,2.94f,4.72f);
        oko=transform.TransformPoint(pos);
        obrot=Quaternion.LookRotation(transform.TransformPoint(toward)-oko,transform.up);
    }
    void Clear(){
        if(delivered<0)return;
        if(board)board.SetPropertyBlock(null);
        if(panels[delivered])panels[delivered].SetPropertyBlock(null);
        delivered=-1;
    }
    void Paint(){
        if(display==null)display=new ApexDisplay();
        if(delivered!=active){
            Clear();var prop=new MaterialPropertyBlock();
            prop.SetTexture("_MainTex",display.tex);prop.SetFloat("_Live",1f);
            board.SetPropertyBlock(prop);panels[active].SetPropertyBlock(prop);delivered=active;
        }
        display.Paint(g);
    }
    void StartRound(int i){
        int stake=Fees[feeIndex],cash=Balance;
        if(busy||frame==Time.frameCount||!g.Ready(mode,i,stake,cash))return;
        busy=true;frame=Time.frameCount;
        try{
            if(stake>0&&!BraxChampionsKasyno.Wydaj(stake))return;
            if(!g.Begin(mode,i,stake,cash)){if(stake>0)BraxChampionsKasyno.Wplac(stake);return;}
            paid=false;active=i;then=Time.unscaledTime;elapsed=0;Paint();
            Sound.Graj(Sound.D.Przycisk,panels[i].transform.position);
        }finally{busy=false;}
    }
    void Settle(){
        if(paid||g.phase!=2)return;
        paid=true;
        if(g.prize>0)BraxChampionsKasyno.Wplac(g.prize);
        Sound.Graj(g.rank==1?Sound.D.Wygrana:Sound.D.StopEkran,panels[active].transform.position);
    }
    void InputValue(int i,int v){
        if(busy||i!=active||frame==Time.frameCount||!g.Act(v))return;
        frame=Time.frameCount;Settle();Paint();
        if(g.phase==1)Sound.Graj(Sound.D.Przycisk,panels[active].transform.position,.62f);
    }
    void Update(){
        if(g.phase!=1)return;
        float now=Time.unscaledTime;elapsed+=Math.Min(.30f,Math.Max(0f,now-then));then=now;
        int before=g.tick,old=g.round;
        while(elapsed>=.05f&&g.phase==1){elapsed-=.05f;g.Step();}
        if(g.tick==before)return;
        Settle();
        if(g.phase==1&&g.round!=old)Sound.Graj(Sound.D.Klapka,panels[active].transform.position,.38f);
        if(g.game==0||g.phase==2||old!=g.round||g.game==1&&(g.tick/3!=before/3||g.reveal==25))Paint();
    }
    public void Wstal(int i){
        if(i!=active)return;
        Settle();Clear();active=-1;g.Exit();close=false;elapsed=0;
    }
    void OnDisable(){if(active>=0)Wstal(active);}
    void OnDestroy(){if(display!=null)Destroy(display.tex);}
    static Rect Box(Rect a,float x,float y,float w,float h){return new Rect(a.x+x*a.width,a.y+y*a.height,w*a.width,h*a.height);}
    static void Pane(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void Lobby(int i,Ui u,Rect area,Rect bottom){
        var menu=Box(area,.036f,.29f,.928f,.68f);Pane(menu,Dark);
        u.Tekst(Box(menu,.02f,.015f,.96f,.15f),"APEX 16    /    TY + 15 RYWALI KOMPUTEROWYCH",.029f,Gold);
        for(int j=0;j<3;j++)if(u.Przycisk(Box(menu,.02f+.323f*j,.19f,.309f,.238f),Titles[j],
            j==mode?Cyan:Dark,j==mode?Dark:White)){mode=j;frame=Time.frameCount;}
        u.Tekst(Box(menu,.012f,.46f,.976f,.16f),Tips[mode],.023f,White);
        u.Tekst(Box(menu,.02f,.66f,.96f,.13f),mode==2?"Pierwsza linia wygrywa pulę. Przy remisie następuje podział.":"Nagrody  ×8   ×5   ×3    ·    Przy remisie podział nagród.",.022f,Cyan);
        u.Tekst(Box(menu,.02f,.81f,.96f,.15f),"Wyjście w trakcie gry oznacza utratę wpisowego.",.022f,Gold);
        int f=Fees[feeIndex];
        u.Tekst(Box(bottom,0,0,1,.31f),f==0?"TRENING   ·   Bez wpisowego":"WPISOWE "+f+"    /    PULA "+(16*f),.026f,Gold);
        for(int j=0;j<4;j++){
            if(u.Przycisk(Box(bottom,.005f+.146f*j,.355f,.14f,.60f),j==0?"Trening":Fees[j].ToString(),
                 j==feeIndex?Cyan:Dark,j==feeIndex?Dark:White)){feeIndex=j;frame=Time.frameCount;}
        }
        if(u.Przycisk(Box(bottom,.604f,.355f,.387f,.6f),"START",Gold,Dark,g.Ready(mode,i,f,Balance),true))StartRound(i);
    }
    public void Panel(int i,Ui u){
        if(u.wymiana||i<0||i>=16)return;
        var b=u.dol;var area=new Rect(b.x,u.gora.yMax+u.m*.25f,b.width,b.y-u.gora.yMax-u.m*.45f);
        if(g.phase==0){Lobby(i,u,area,b);return;}
        if(active!=i){u.Tekst(b,"Trwa runda przy fotelu "+(active+1),.027f,Gold);return;}
        if(g.phase==2){
            var box=Box(area,.12f,.45f,.76f,.52f);Pane(box,Dark);
            u.Tekst(Box(box,0,.06f,1,.30f),Titles[mode]+"   /   Miejsce "+g.rank+" z 16",.04f,Gold);
            u.Tekst(Box(box,0,.385f,1,.26f),ApexDisplay.Val(g,i)+"   ·   "+(mode==0?"Pominięte bramki "+g.misses:mode==1?"Trafienia "+g.hits+"/6":"Karty z bingo "+g.bingoPlayers),.029f,White);
            u.Tekst(Box(box,0,.688f,1,.26f),g.fee==0?"TRENING":"Nagroda "+g.prize+"   ·   Bilans "+(g.prize-g.fee),.032f,Cyan);
            if(u.Przycisk(Box(b,.015f,.125f,.465f,.75f),"MENU",Dark,White)){Wstal(i);frame=Time.frameCount;return;}
            if(u.Przycisk(Box(b,.505f,.125f,.48f,.75f),"POWTÓRZ",Gold,Dark,g.Ready(mode,i,g.fee,Balance),true))StartRound(i);
            return;
        }
        if(u.Przycisk(Box(area,.798f,.021f,.195f,.117f),close?"SALA":"ZBLIŻ",Dark,White))close=!close;
        if(close){
            float w=Math.Min(area.width*.95f,area.height*1.45f);
            var a=new Rect(area.x+(area.width-w)/2,area.y+area.height*.155f,w,w*9/16);
            var old=GUI.color;GUI.color=White;GUI.DrawTexture(a,display.tex);GUI.color=old;
        }
        var top=Box(b,.005f,0,.99f,.33f);var keys=Box(b,.007f,.354f,.986f,.61f);
        if(mode==0){
            string feedback=g.timer<9&&g.last>=0?(g.last==0?"   +0,65 s":"   TRAFIENIE"):"";
            u.Tekst(top,"Bramka "+(g.round+1)+"/18    ·    "+Lanes[g.gates[g.round]]+feedback,.029f,Gold);
            if(u.Przycisk(Box(keys,0,0,.49f,1),"LEWO",Cyan,Dark,g.lane>0))InputValue(i,-1);
            else if(u.Przycisk(Box(keys,.51f,0,.49f,1),"PRAWO",Cyan,Dark,g.lane<2))InputValue(i,1);
        }else if(mode==1){
            u.Tekst(top,g.Prompt()+"    "+(g.reveal>0?"+"+g.bonus+" pkt":((160-g.timer+19)/20)+" s"),.024f,Gold);
            for(int j=0;j<3;j++){
                bool yes=g.reveal>0&&g.correct==j;
                if(u.Przycisk(Box(keys,.334f*j,0,.328f,1),g.Answer(j),yes?Cyan:g.picked==j?Red:Dark,yes?Dark:White,g.reveal==0))InputValue(i,j);
            }
        }else{
            u.Tekst(top,"Kula "+g.round+" / 75   ·   Najlepsza linia "+g.score[i]+"/5",.027f,Gold);
            if(u.Przycisk(keys,"NASTĘPNA KULA",Cyan,Dark))InputValue(i,0);
        }
    }
}
}
