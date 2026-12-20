using System;
using UnityEngine;
using Ui=BraxChampionsStanowisko.Ui;
using Sound=BraxChampionsKasynoDzwieki;
namespace Braxhorn.Wawer {
[DisallowMultipleComponent]
public sealed class WawerStation : MonoBehaviour, IBraxStanowisko {
    static int CreditsNow {get{return (int)Math.Min((long)Int32.MaxValue,(long)BraxChampionsKasyno.Kredyt);}}
    sealed class CityChips:IWawerChips {
        public int Balance {get{return CreditsNow;}}
        public bool Spend(int n){return BraxChampionsKasyno.Wydaj(n);}
        public void Credit(int n){BraxChampionsKasyno.Wplac(n);}
    }
    public int kind;
    public BraxSeat[] seats;
    public Vector3[] eyes;
    public Renderer[] panels;
    public Transform rotor,ball;
    public Transform[] dice,horses;
    public static readonly string[] Titles={"","Aurum 55","Phoenix 6","Orbit 37","Velvet 21","Grand Derby","Pulse 7","River Six","Nova 54"};
    static readonly string[] StartWords={"","SPIN","SPIN","ZAKRĘĆ","ROZDAJ","START","RZUĆ","ROZDAJ","ZAKRĘĆ"};
    static readonly string[] Areas={"Czerwone","Czarne","Parzyste","Nieparzyste","1 – 18","19 – 36"};
    static readonly int[] Stakes={10,20,50,100,200,500,1000};
    static readonly int[] Counts={0,0,0,43,0,6,2,0,6};
    static readonly int[] Fields={24,13,8,5,3,1};
    static readonly Color Dark=new Color(.025f,.048f,.085f,.94f),Gold=new Color(1,.8f,.4f),Ivory=new Color(1,.985f,.91f),Cyan=new Color(.34f,.96f,.84f);
    int pick,bet=1,target,lastTick=-1,curFrame=-1,watch=-1;
    float began,duration,angle,fromAngle,toAngle,fromBall,ballAngle;
    bool running;
    WawerSession session;
    WawerDisplay display;
    WawerRound G {get{return session.State;}}
    public static string Pick(WawerRound r,int v){
        switch(r.kind){
            case 3:return v<6?Areas[v]+" ×2":"Numer "+(v-6)+" ×36";
            case 5:return r.horses[v]+" ×"+(r.odds[v]/100f).ToString("0.00");
            case 6:return v==0?"Pass Line":"Don't Pass";
            case 8:return "×"+r.multipliers[v]+"  "+Fields[v]+"/54";
            default:return "";
        }
    }
    AudioSource race;
    void SetupRace(){
        if(kind!=5||race)return;
        var clip=Resources.Load<AudioClip>("Wawer/GrandDerby");
        if(!clip){Debug.LogError("Brak Resources/Wawer/GrandDerby.wav");return;}
        race=gameObject.AddComponent<AudioSource>();race.playOnAwake=false;
        race.loop=false;race.clip=clip;race.spatialBlend=.67f;
        race.minDistance=3.5f;race.maxDistance=16f;race.dopplerLevel=0;race.volume=.68f;
    }
    void StopRace(){if(race)race.Stop();}
    void Awake(){
        SetupRace();
        session=new WawerSession(kind,(Guid.NewGuid().GetHashCode()&0x7fffffff)|1,new CityChips());
    }
    void Start(){
        for(int i=0;i<seats.Length;i++)BraxChampionsStanowisko.Rejestruj(this,seats[i],i);
        // Zero degrees is a physical pocket aligned with the front edge.
        if(kind==3){ballAngle=0;ball.localPosition=new Vector3(0,.960f,-.302f);}
        if(kind==6){Dice(0,3,1);Dice(1,4,1);}
        if(kind>=3&&kind!=8)Paint(false,0);
    }
    void Paint(bool anim,int tick){
        if(display==null){
            display=new WawerDisplay();
            var prop=new MaterialPropertyBlock();prop.SetTexture("_MainTex",display.tex);
            foreach(var panel in panels)panel.SetPropertyBlock(prop);
        }
        display.Paint(G,pick,Stakes[bet],anim,tick);
    }
    void OnDestroy(){if(display!=null)Destroy(display.tex);}
    public string Tytul(int i){return "WAWER  /  "+Titles[kind]+"  ·  "+(i+1);}
    public void Kadr(int i,Camera kamera,out Vector3 oko,out Quaternion obrot){
        Vector3 p=eyes[i],focus;
        switch(kind){
            case 1:focus=new Vector3(0,1.47f,-.09f);break;
            case 2:focus=new Vector3(0,1.61f,0);break;
            case 3:p.y+=.35f;focus=new Vector3(0,.92f,0);break;
            case 4:focus=new Vector3(0,1.45f,.08f);break;
            case 5:p.y+=.36f;focus=new Vector3(p.x*.35f,1.16f,0);break;
            case 6:p.y+=.16f;focus=new Vector3(0,1.13f,0);break;
            case 7:p.y+=.30f;focus=new Vector3(0,.91f,0);break;
            default:p.y+=.13f;focus=new Vector3(0,2.21f,0);break;
        }
        oko=transform.TransformPoint(p);obrot=Quaternion.LookRotation(transform.TransformPoint(focus)-oko,transform.up);
    }
    public void Wstal(int i){
        StopRace();
        if(session==null)return;
        if(G.Open())session.Send("exit");
        if(running){Pose(1f);angle=toAngle;}
        running=false;watch=-1;if(display!=null)Paint(false,0);
    }
    void OnDisable(){StopRace();if(session!=null&&(G.Open()||running))Wstal(watch);}
    void Send(string cmd,int amount=0){
        if(running||curFrame==Time.frameCount||!session.Send(cmd,amount,pick))return;
        curFrame=Time.frameCount;running=true;began=Time.unscaledTime;lastTick=-1;
        duration=kind==5?8:kind==8?5:kind==3?4.5f:kind<=2?1.65f:kind==6?1.3f:.34f;
        if(kind==7&&G.phase==2)target=G.MinTo();
        fromAngle=angle;fromBall=ballAngle;
        if(kind==8)toAngle=angle+1440+Mathf.Repeat(360f*G.number/54-angle,360);
        if(kind==3)toAngle=angle-1080-Mathf.Repeat(angle+360f*Array.IndexOf(G.wheel,G.number)/37,360);
        Sound.Graj(kind==6?Sound.D.Kosci:kind==4||kind==7?Sound.D.Karta:Sound.D.Przycisk,transform.position);
        if(kind==5&&race){race.Stop();race.Play();}
        Paint(true,0);
    }
    void Update(){
        if(!running)return;
        float u=Mathf.Clamp01((Time.unscaledTime-began)/duration);
        Pose(u);int tick=(int)(u*duration*10);
        if(tick!=lastTick&&u<1){
            if(kind==5||kind<=2)Paint(true,tick);
            if((kind==8||kind==3)&&tick%2==0)Sound.Graj(Sound.D.Klapka,transform.position,.37f);
            lastTick=tick;
        }
        if(u<1)return;
        StopRace();running=false;angle=toAngle%360;ballAngle=0;Paint(false,0);
        var tone=!G.Open()&&G.paid>G.stakeTotal?Sound.D.Wygrana:Sound.D.StopEkran;
        Sound.Graj(tone,transform.position);
    }
    void Pose(float u){
        float t=1-Mathf.Pow(1-u,3);
        if(kind==8)rotor.localRotation=Quaternion.AngleAxis(Mathf.Lerp(fromAngle,toAngle,t),Vector3.forward);
        if(kind==3){
            rotor.localRotation=Quaternion.AngleAxis(Mathf.Lerp(fromAngle,toAngle,t),Vector3.up);
            float a=Mathf.Lerp(fromBall,1440f,t)*Mathf.Deg2Rad;
            float land=Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.48f)/.31f));
            float rad=Mathf.Lerp(.545f,.300f,land);
            ball.localPosition=new Vector3(-Mathf.Sin(a)*rad,Mathf.Lerp(1.028f,.960f,land)+Mathf.Sin(Mathf.PI*land)*.035f,-Mathf.Cos(a)*rad);
        }
        if(kind==5)for(int j=0;j<6;j++)Horse(j,u);
        if(kind==6){Dice(0,G.dieA,u);Dice(1,G.dieB,u);}
    }
    void Dice(int j,int value,float t){
        var up=value==1?Vector3.up:value==2?Vector3.forward:value==3?Vector3.right:value==4?Vector3.left:value==5?Vector3.back:Vector3.down;
        float h=Mathf.Abs(Mathf.Sin(t*Mathf.PI*3))*Mathf.Pow(1-t,1.12f);
        dice[j].localPosition=new Vector3(j==0?-.15f:.15f,1.18f+.25f*h,(j==0?1:-1)*(.066f+.061f*h));
        dice[j].localRotation=Quaternion.Euler((1-t)*720,15+j*29+(1-t)*540,(1-t)*360)*Quaternion.FromToRotation(up,Vector3.up);
    }
    void Horse(int j,float t){
        const float A=3.45f,R=1.36f,L=4*A+2*Mathf.PI*R;
        int rank=Array.IndexOf(G.order,j);
        float q=Mathf.Repeat(A+.496f+t*(L+.82f)-.31f*rank*t*t+.29f*Mathf.Sin(17*t+j*2)*Mathf.Sin(Mathf.PI*t),L);
        float a=0,x,z,r=.86f+.20f*j;
        if(q<2*A){x=q-A;z=-r;}
        else if(q<2*A+Mathf.PI*R){a=(q-2*A)/R;x=A+r*Mathf.Sin(a);z=-r*Mathf.Cos(a);}
        else if(q<4*A+Mathf.PI*R){a=Mathf.PI;x=3*A+Mathf.PI*R-q;z=r;}
        else{a=Mathf.PI+(q-4*A-Mathf.PI*R)/R;x=-A+r*Mathf.Sin(a);z=-r*Mathf.Cos(a);}
        horses[j].localPosition=new Vector3(x,.958f,z);horses[j].localRotation=Quaternion.AngleAxis(-a*Mathf.Rad2Deg,Vector3.up);
    }
    static Rect Box(Rect a,float x,float y,float w,float h){
        return new Rect(a.x+x*a.width,a.y+y*a.height,w*a.width,h*a.height);
    }
    static void Pane(Rect a,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(a,Texture2D.whiteTexture);GUI.color=old;}
    string Hand(int p,bool reveal){
        string text="";for(int h=0;h<G.sizes[p];h++)text+=h>0&&!reveal?" ?":" "+G.Face(G.draw[p*16+h]);
        return text+(reveal?" = "+G.Total(p):"");
    }
    void Cards(Ui u,Rect area){
        if(G.phase==0||running)return;
        if(kind==4){
            Rect r=Box(area,.06f,.12f,.88f,.45f);Pane(r,Dark);
            u.Tekst(Box(r,0,0,1,.31f),"Krupier "+Hand(2,G.phase==4),.033f,Gold);
            for(int p=0;p<=G.split;p++)
                u.Tekst(Box(r,0,.31f+p*.32f,1,.32f),(G.phase==1&&G.bjPlayer==p?"› ":"")+"Ty "+(G.split==1?(p+1).ToString():"")+Hand(p,true),.033f,Cyan);
        }
        if(kind==7){
            Rect r=Box(area,.02f,.04f,.96f,.62f);Pane(r,Dark);
            string table="";for(int c=0;c<G.shown;c++)table+=" "+G.Face(G.board[c]);
            for(int j=1;j<6;j++){
                string info=G.flags[j]==1?"PAS":G.showdown==1?G.Face(G.hole[j*2])+" "+G.Face(G.hole[j*2+1]):G.flags[j]==2?"ALL IN":"• •";
                Rect b=Box(r,(j-1)*.20f,.02f,.2f,.4f);
                u.Tekst(Box(b,0,0,1,.31f),"#"+(j+1)+(G.button==j?" D":""),.025f,Gold);
                u.Tekst(Box(b,0,.30f,1,.38f),info,.026f,Ivory);
                u.Tekst(Box(b,0,.66f,1,.32f),G.awards[j]>0?"+"+G.awards[j]:G.bets[j].ToString(),.025f,Cyan);
            }
            u.Tekst(Box(r,0,.42f,1,.23f),"Pula "+G.pot+"   "+table,.033f,Gold);
            string s="Ty"+(G.button==0?" D":"")+"   "+G.Face(G.hole[0])+"  "+G.Face(G.hole[1])+"    ·    wkład "+G.bets[0];
            u.Tekst(Box(r,0,.66f,1,.30f),s,.035f,Cyan);
        }
    }
    void PickBar(Ui u,Rect area,bool enable){
        if(Counts[kind]==0)return;
        var r=Box(area,.01f,.756f,.98f,.22f);
        if(kind==3){
            for(int i=0;i<7;i++){
                Rect b=Box(r,i/7f,0,.139f,.51f);
                string t=i==6?"Numer":Areas[i];
                if(u.Przycisk(b,t,(i==pick||i==6&&pick>=6)?Gold:Dark,(i==pick||i==6&&pick>=6)?Dark:Ivory,enable))pick=i;
            }
            if(pick>=6){
                if(u.Przycisk(Box(r,.26f,.52f,.12f,.48f),"−",Dark,Gold,enable))pick=6+(pick-6+36)%37;
                u.Tekst(Box(r,.38f,.52f,.24f,.48f),Pick(G,pick),.028f,Gold);
                if(u.Przycisk(Box(r,.62f,.52f,.12f,.48f),"+",Dark,Gold,enable))pick=6+(pick-5)%37;
            }
            return;
        }
        int count=Counts[kind];
        for(int j=0;j<count;j++){
            var r0=Box(r,(float)j/count,.20f,.987f/count,.76f);
            if(u.Przycisk(r0,Pick(G,j),pick==j?Gold:Dark,pick==j?Dark:Ivory,enable))pick=j;
        }
    }
    public void Panel(int i,Ui u){
        if(session==null||u.wymiana)return;
        if(watch!=i){watch=i;if(!running&&G.phase!=0)Paint(false,0);}
        var bottom=u.dol;
        var area=new Rect(bottom.x,u.gora.yMax+u.m*.25f,bottom.width,bottom.y-u.gora.yMax-u.m*.45f);
        var line=Box(bottom,0,.02f,1,.32f);
        var actions=Box(bottom,.01f,.38f,.98f,.57f);
        int oldPick=pick,oldBet=bet;
        Cards(u,area);
        string status=running?"Runda w toku…":G.phase==0?(kind==7?"Duża ciemna · pięciu rywali":kind==6?"Wybierz stronę i rzuć":kind==8?"Wybierz mnożnik · liczba pól z 54":"Wybierz stawkę"):G.note+(G.phase==4?"    ·    wypłata "+G.paid:"");
        if(kind==6&&G.phase!=0&&!running)status=G.dieA+" + "+G.dieB+" = "+G.number+"    ·    "+status;
        if(kind<=2&&!running)status+="    ·    Jackpot "+(kind==1?G.jackpot:G.phoenix);
        u.Tekst(line,status,status.Length>51?.023f:.029f,Gold);
        if(running)return;
        G.bank=CreditsNow;
        if(G.Open()){
            if(kind==6){
                if(u.Przycisk(actions,"RZUĆ PONOWNIE",Gold,Dark,true,true))Send("roll");
            }else if(kind==4){
                if(u.Przycisk(Box(actions,0,0,.24f,1),"DOBIERZ",Gold,Dark,true,true))Send("hit");
                else if(u.Przycisk(Box(actions,.25f,0,.24f,1),"STÓJ",Dark,Ivory))Send("stand");
                else if(u.Przycisk(Box(actions,.5f,0,.24f,1),"PODWÓJ",Dark,Cyan,G.DoubleOK()))Send("double");
                else if(u.Przycisk(Box(actions,.75f,0,.25f,1),"ROZDZIEL",Dark,Cyan,G.SplitOK()))Send("split");
            }else if(kind==7){
                bool can=G.CanRaise(0);
                if(can){
                    var r=Box(area,.08f,.79f,.84f,.18f);Pane(r,Dark);
                    target=Mathf.Clamp(target,G.MinTo(),G.MaxTo());
                    if(u.Przycisk(Box(r,0,0,.14f,1),"−",Dark,Gold,target>G.MinTo()))target=Math.Max(G.MinTo(),target-G.blind);
                    if(u.Przycisk(Box(r,.56f,0,.14f,1),"+",Dark,Gold,target<G.MaxTo()))target=Math.Min(G.MaxTo(),target+G.blind);
                    if(u.Przycisk(Box(r,.72f,0,.28f,1),"ALL IN",Dark,Cyan))target=G.MaxTo();
                    u.Tekst(Box(r,.14f,0,.42f,1),"Podbij do "+target,.031f,Gold);
                }
                if(u.Przycisk(Box(actions,0,0,.21f,1),"PAS",Dark,Ivory))Send("fold");
                else if(u.Przycisk(Box(actions,.225f,0,.405f,1),G.Amount()==0?"CZEKAJ":"SPRAWDŹ "+G.Amount(),Gold,Dark,true,true))Send("call");
                else if(u.Przycisk(Box(actions,.645f,0,.355f,1),"PODBIJ",Dark,Cyan,can))Send("raise",target);
            }
        }else{
            PickBar(u,area,true);
            bet=u.Stawka(Box(actions,0,0,.47f,1),Stakes,bet,true,kind==7?"DUŻA CIEMNA":"STAWKA");
            int amount=Stakes[bet];bool ok=G.bank>=amount*(kind==7?2:1);
            if(u.Przycisk(Box(actions,.50f,0,.50f,1),ok?StartWords[kind]:"BRAK ŻETONÓW",Gold,Dark,ok,true))Send("start",amount);
            if((oldPick!=pick||oldBet!=bet)&&!running)Paint(false,0);
        }
    }
}
}
