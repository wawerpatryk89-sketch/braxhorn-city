using System;
// BRAXHORN Wawer. One local player. All credits are integer game chips.
// Synchronous rules, no Unity dependency. Animations only read the result.
namespace Braxhorn.Wawer
{
public sealed partial class WawerRound
{
    public int kind, bank, stake, stakeTotal, paid, choice, number, phase, serial, seed, lastPaid, lastDebit;
    public string note = "";
    public int[] deck = new int[52];
    public int cursor;
    public int[] hole = new int[12];
    public int[] board = new int[5];
    public int[] bets = new int[6];
    public int[] street = new int[6];
    public int[] scores = new int[6];
    public int[] flags = new int[6];
    public int[] pending = new int[6];
    public int[] awards = new int[6];
    public int[] lastAction = new int[6];
    public int[] actedAt = new int[6];
    public int button = 5;
    public int shown, pot, cap, blind, toCall, minRaise, actor, showdown;
    public string[] categories = new string[]{"Wysoka karta","Para","Dwie pary","Trójka","Strit","Kolor","Full","Kareta","Poker","Poker królewski"};
    public int[] rankCount = new int[15];
    public int[] suits = new int[4];
    public int[] seven = new int[7];
    public int[] draw = new int[48];
    public int[] sizes = new int[3];
    public int[] wager = new int[2];
    public int bjPlayer, split, splitAces;
    public int[] reels = new int[15];
    public int[] wins = new int[25];
    public int jackpot = 125000;
    public int phoenix = 250000;
    public int activeLines, jackpotHit, linesWon;
    public int dieA, dieB, point, rolls;
    public int[] order = new int[6];
    public string[] horses = new string[]{"Rubin","Szafir","Fantom","Bursztyn","Orion","Iskra"};
    public int[] odds = new int[]{320,475,800,280,650,400};
    public int[] multipliers = new int[]{2,4,6,10,16,50};
    public int[] wheel = new int[]{0,32,15,19,4,21,2,25,17,34,6,27,13,36,11,30,8,23,10,5,24,16,33,1,20,14,31,9,22,18,29,7,28,12,35,3,26};
    public string[] labels = new string[]{"2","3","4","5","6","7","8","9","10","J","Q","K","A"};
    public string[] suitsText = new string[]{"♠","♥","♦","♣"};
    public string[] symbols = new string[]{"W","7","♦","A","K","Q","J","B"};
    public string[] paths = new string[]{"11111","00000","22222","01210","21012","00122","22100","10001","12221","01110","21112","10101","12121","01010","21212","11011","11211","02220","20002","02020","20202","02120","20102","10201","12021"};
    public int Min(int a,int b) { return a<b?a:b; }
    public int Max(int a,int b) { return a>b?a:b; }
    public int Div(int a,int b) { return a/b; }
    public int Next(int limit)
    {
        seed=(int)(((long)Max(1,seed)*48271L)%2147483647L);
        return (int)(((long)(seed-1)*limit)/2147483646L);
    }
    public void Init(int type,int credit,int entropy)
    {
        kind=type; bank=credit; seed=Max(1,entropy%2147483647);
        phase=0; note=""; serial=0; stake=20; stakeTotal=0; paid=0; choice=0;
        number=-1; button=5; point=0; shown=0; pot=0;
    }
    public bool Open() { return phase!=0 && phase!=4; }
    public void Shuffle()
    {
        cursor=0;
        for(int i=0;i<52;i++)deck[i]=i;
        for(int i=51;i>0;i--){
            int j=Next(i+1);int tmp=deck[i];deck[i]=deck[j];deck[j]=tmp;
        }
    }
    public int Card() { return deck[cursor++]; }
    public int Rank(int c) { return 2+c%13; }
    public string Face(int c) { return labels[c%13]+suitsText[Div(c,13)]; }
    public void Debit(int amount) { bank-=amount; stakeTotal+=amount;lastDebit+=amount; }
    public void Finish(int amount,string message)
    {
        if(!Open())return;
        note=message;phase=4;paid=amount;lastPaid=amount;bank+=amount;
    }
    // Hand ranking: category followed by five base-15 tie-break digits.
    public int Five(int a,int b,int c,int d,int e)
    {
        for(int i=0;i<15;i++)rankCount[i]=0;
        rankCount[Rank(a)]++;rankCount[Rank(b)]++;rankCount[Rank(c)]++;rankCount[Rank(d)]++;rankCount[Rank(e)]++;
        int suit=Div(a,13);
        bool flush=Div(b,13)==suit && Div(c,13)==suit && Div(d,13)==suit && Div(e,13)==suit;
        int streak=0; int straight=0;int group=0;int pairs=0;int kick=0;int mult=50625;
        if(rankCount[14]!=0)streak=1;
        for(int i=2;i<=14;i++){
            if(rankCount[i]>0)streak++;else streak=0;
            if(streak>=5)straight=i;
        }
        for(int size=4;size>0;size--){
            for(int i=14;i>=2;i--){
                if(rankCount[i]!=size)continue;
                if(size==2)pairs++;
                group=Max(group,size);kick+=mult*i;mult=Div(mult,15);
            }
        }
        int cat=0;
        if(straight!=0 && flush)cat=straight==14?9:8;
        else if(group==4)cat=7;
        else if(group==3 && pairs>0)cat=6;
        else if(flush)cat=5;
        else if(straight!=0)cat=4;
        else if(group==3)cat=3;
        else cat=pairs;
        return cat*759375+(straight!=0?straight*50625:kick);
    }
    public int Score(int p)
    {
        seven[0]=hole[p*2];seven[1]=hole[p*2+1];
        for(int j=0;j<shown;j++)seven[j+2]=board[j];
        int best=0;
        for(int a=0;a<shown-2;a++)
        for(int b=a+1;b<shown-1;b++)
        for(int c=b+1;c<shown;c++)
        for(int d=c+1;d<shown+1;d++)
        for(int e=d+1;e<shown+2;e++)best=Max(best,Five(seven[a],seven[b],seven[c],seven[d],seven[e]));
        return best;
    }
    public int Amount() { return Min(cap-bets[0],toCall-street[0]); }
    public int Base() { return bets[0]-street[0]; }
    public int MaxTo() { return cap-Base(); }
    public int MinTo() { return Min(toCall+minRaise,MaxTo()); }
    public bool CanRaise(int p)
    {
        return flags[p]==0 && bets[p]+toCall-street[p]<cap && (actedAt[p]<0 || toCall-actedAt[p]>=minRaise);
    }
    public void Put(int p,int add)
    {
        bets[p]+=add;street[p]+=add;pot+=add;
        if(p==0)Debit(add);
        if(bets[p]==cap)flags[p]=2;
    }
    public void FreshStreet()
    {
        toCall=0;minRaise=blind;
        for(int i=0;i<6;i++){
            street[i]=0;actedAt[i]=-1;pending[i]=flags[i]==0?1:0;
            if(flags[i]==0)lastAction[i]=0;
        }
    }
    public void Holdem()
    {
        phase=2;Shuffle();button=(button+1)%6;shown=0;pot=0;showdown=0;
        blind=stake;cap=Min(bank,30*blind);
        for(int i=0;i<6;i++){
            bets[i]=0;flags[i]=0;scores[i]=0;awards[i]=0;lastAction[i]=0;
            hole[i*2]=Card();hole[i*2+1]=Card();
        }
        FreshStreet();
        Put((button+1)%6,Div(blind,2));Put((button+2)%6,blind);
        lastAction[(button+1)%6]=5;lastAction[(button+2)%6]=6;
        toCall=blind;actor=(button+3)%6;
        Advance();
    }
    // 0 fold, 1 check/call, 2 raise to the displayed street total.
    public void Move(int p,int op,int target)
    {
        pending[p]=0;
        if(op==0){flags[p]=1;lastAction[p]=1;}
        else {
            int last=toCall;
            if(op==2 && CanRaise(p)){
                int limit=cap-bets[p]+street[p];
                toCall=Min(limit,Max(target,last+minRaise));
                if(toCall-last>=minRaise)minRaise=toCall-last;
                for(int j=0;j<6;j++)if(j!=p && flags[j]==0 && street[j]<toCall)pending[j]=1;
            }
            int add=Min(cap-bets[p],toCall-street[p]);
            Put(p,add);actedAt[p]=toCall;
            lastAction[p]=toCall>last?4:add==0?2:3;
        }
        actor=(p+1)%6;
    }
    public void Rival(int p)
    {
        int a=Rank(hole[2*p]);int b=Rank(hole[2*p+1]);
        int strength=Max(a,b)+Min(a,b);
        if(a==b)strength+=13;
        if(Div(hole[2*p],13)==Div(hole[2*p+1],13))strength+=3;
        if(shown>0)strength=Div(strength,2)+10*Div(Score(p),759375);
        int call=toCall-street[p];int r=Next(100);
        int pressure=Min(48,Div(call*16,blind));
        if(call>0 && r<Min(88,Max(4,45+pressure-strength*2)))Move(p,0,0);
        else if(CanRaise(p) && r>Max(73,100-Div(strength,2)) && Next(3)!=0)Move(p,2,toCall+Max(minRaise,Div(pot,3)));
        else Move(p,1,0);
    }
    public void Award()
    {
        int best=-1;int winners=0;int first=-1;
        for(int j=0;j<6;j++){
            if(flags[j]==1)continue;
            int val=showdown==1?Score(j):0;scores[j]=val;
            if(val>best){best=val;winners=1;first=j;}
            else if(val==best)winners++;
        }
        int extra=pot%winners;
        for(int j=1;j<=6;j++){
            int p=(button+j)%6;
            if(flags[p]!=1 && scores[p]==best){
                awards[p]=Div(pot,winners)+(extra>0?1:0);if(extra>0)extra--;
            }
        }
        number=first;
        string msg=winners>1?"Podział puli":first==0?"Wygrywasz":"Wygrywa rywal";
        if(showdown==1)msg+=" · "+categories[Div(best,759375)];else msg+=" · pozostali spasowali";
        if(flags[0]==1)msg="Pas · "+msg;
        Finish(awards[0],msg);
    }
    public void Advance()
    {
        while(phase==2){
            int active=0;int able=0;
            for(int i=0;i<6;i++){if(flags[i]!=1)active++;if(flags[i]==0)able++;}
            if(active==1){Award();return;}
            int next=-1;
            for(int j=0;j<6;j++){
                int p=(actor+j)%6;
                if(flags[p]==0 && pending[p]==1 && (able>1 || street[p]<toCall)){next=p;break;}
            }
            if(next==-1){
                if(shown==5){showdown=1;Award();return;}
                Card();int count=shown==0?3:1;
                for(int j=0;j<count;j++)board[shown++]=Card();
                FreshStreet();actor=(button+1)%6;
            }else if(next==0){
                actor=0;note=Amount()>0?"Do sprawdzenia "+Amount():"Twój ruch";return;
            }else Rival(next);
        }
    }
    public void Deal(int p){draw[p*16+sizes[p]++]=Card();}
    public int Total(int p)
    {
        int aces=0;int value=0;
        for(int j=0;j<sizes[p];j++){int n=Rank(draw[p*16+j]);if(n==14)aces++;value+=n==14?11:Min(10,n);}
        while(value>21 && aces>0){value-=10;aces--;}
        return value;
    }
    public bool SplitOK(){return phase==1 && split==0 && sizes[0]==2 && Min(Rank(draw[0]),10)==Min(Rank(draw[1]),10) && (Rank(draw[0])==14)==(Rank(draw[1])==14) && bank>=stake;}
    public bool DoubleOK(){return phase==1 && sizes[bjPlayer]==2 && bank>=wager[bjPlayer] && splitAces==0;}
    public void Start21()
    {
        phase=1;Shuffle();bjPlayer=0;split=0;splitAces=0;
        sizes[0]=0;sizes[1]=0;sizes[2]=0;wager[0]=stake;wager[1]=0;
        Deal(0);Deal(2);Deal(0);Deal(2);note="Dobierz albo stój";
        if(Total(2)==21)Finish(Total(0)==21?stake:0,"Blackjack krupiera");
        else if(Total(0)==21)Finish(Div(5*stake,2),"Blackjack · 3 do 2");
    }
    public void Stand()
    {
        if(split==1 && bjPlayer==0 && Total(1)<21 && splitAces==0){bjPlayer=1;note="Druga ręka";return;}
        if(Total(0)<=21 || (split==1 && Total(1)<=21))while(Total(2)<17)Deal(2);
        int dealer=Total(2);int value=0;
        for(int i=0;i<=split;i++){
            int s=Total(i);if(s>21)continue;
            if(dealer>21 || s>dealer)value+=wager[i]*2;else if(s==dealer)value+=wager[i];
        }
        Finish(value,value>stakeTotal?"Wygrana":value==stakeTotal?"Zwrot":value>0?"Częściowy zwrot":"Wygrywa krupier");
    }
    public void SplitHand()
    {
        split=1;splitAces=Rank(draw[0])==14?1:0;
        Debit(stake);wager[1]=stake;
        draw[16]=draw[1];sizes[0]=1;sizes[1]=1;Deal(0);Deal(1);
        note="Pierwsza ręka";if(splitAces==1 || Total(0)==21)Stand();
    }
    public int SlotValue(int n) {return n==1?6:n==2?5:n==3?4:3;}
    public int Row(int line,int column){return paths[line][column]-'0';}
    public void Slots()
    {
        activeLines=kind==1?20:25;jackpotHit=0;linesWon=0;
        if(kind==1)jackpot+=Max(1,Div(stake,20));else phoenix+=Max(1,Div(stake,20));
        int extra=0;
        for(int j=0;j<15;j++){
            int x=Next(100);reels[j]=x<4?0:x<8?7:x<15?1:x<25?2:x<40?3:x<58?4:x<78?5:6;
            if(reels[j]==7)extra++;
        }
        int pay=0;
        for(int i=0;i<activeLines;i++){
            int refSymbol=0;int streak=0;int wild=0;
            for(int j=0;j<5;j++){
                int s=reels[Row(i,j)*5+j];if(s==7)break;
                if(s==0)wild++;
                if(refSymbol==0 && s!=0)refSymbol=s;
                if(s!=0 && s!=refSymbol)break;
                streak++;
            }
            wins[i]=0;
            if(streak>=3){
                wins[i]=(streak==3?1:streak==4?3:12)*SlotValue(refSymbol);pay+=wins[i];linesWon++;
                if(wild==5)jackpotHit=1;
            }
        }
        int prize=Div(stake*pay*5+activeLines,activeLines*2);
        if(extra>=3)prize+=stake*(extra==3?2:extra==4?5:20);
        if(jackpotHit==1){
            if(kind==1){prize+=jackpot;jackpot=125000;}else {prize+=phoenix;phoenix=250000;}
        }
        Finish(prize,jackpotHit==1?"GRAND JACKPOT":"Linie z wygraną · "+linesWon+(extra>=3?" + bonus":""));
    }
    public bool Red(int n)
    {
        if(n<1 || n>36)return false;
        return (n<=10 || (n>=19 && n<=28))?n%2==1:n%2==0;
    }
    public int Roulette(int n,int bet)
    {
        if(bet>=6)return n==bet-6?36:0;
        if(n==0)return 0;
        bool hit=bet==0?Red(n):bet==1?!Red(n):bet==2?n%2==0:bet==3?n%2==1:bet==4?n<=18:n>=19;
        return hit?2:0;
    }
    public void Race()
    {
        int total=0;
        for(int i=0;i<6;i++){order[i]=i;total+=Div(100000,odds[i]);}
        for(int j=0;j<6;j++){
            int mark=Next(total);int w=j;
            for(int i=j;i<6;i++){
                int weight=Div(100000,odds[order[i]]);mark-=weight;
                if(mark<0){w=i;total-=weight;break;}
            }
            int temp=order[j];order[j]=order[w];order[w]=temp;
        }
        number=order[0];Finish(choice==number?Div(stake*odds[number],100):0,"Wygrywa "+horses[number]);
    }
    public void Dice(int a,int b)
    {
        rolls++;dieA=a;dieB=b;number=a+b;
        bool win=false;
        if(point==0){
            if(choice==1 && number==12){Finish(stake,"12 · zwrot");return;}
            if(number==7 || number==11)win=true;
            else if(number!=2 && number!=3 && number!=12){point=number;note="Punkt "+point+" · rzuć ponownie";return;}
        }else{
            if(number!=point && number!=7){note="Punkt "+point+" · rzuć ponownie";return;}
            win=number==point;
        }
        if(choice==1)win=!win;
        Finish(win?stake*2:0,win?"Trafienie":"Przegrana");
    }
    public int Sector(int n)
    {
        int t=(23*n+11)%54;
        return t<24?0:t<37?1:t<45?2:t<50?3:t<53?4:5;
    }
    public bool Begin(int sum,int pick)
    {
        if(Open() || kind<1 || kind>8 || sum<2 || sum>1000 || bank<sum || sum%2!=0)return false;
        if(kind==7 && bank<2*sum)return false;
        int maxChoice=kind==3?42:kind==5 || kind==8?5:kind==6?1:0;
        if(pick<0 || pick>maxChoice)return false;
        stake=sum;choice=pick;serial++;stakeTotal=0;paid=0;number=-1;phase=1;note="";
        if(kind==7){Holdem();return true;}
        Debit(stake);
        if(kind<=2)Slots();
        else if(kind==3){number=Next(37);Finish(stake*Roulette(number,choice),"Wypadło "+number+(number==0?" · zero":Red(number)?" · czerwone":" · czarne"));}
        else if(kind==4)Start21();
        else if(kind==5)Race();
        else if(kind==6){phase=3;point=0;rolls=0;Dice(Next(6)+1,Next(6)+1);}
        else if(kind==8){number=Next(54);int s=Sector(number);Finish(s==choice?stake*multipliers[s]:0,"Sektor ×"+multipliers[s]);}
        return true;
    }
    // Single entry point. A rejected command has no financial effect.
    public bool Act(string cmd,int value,int pick)
    {
        lastDebit=0;lastPaid=0;
        if(cmd=="start")return Begin(value,pick);
        if(!Open())return false;
        if(cmd=="exit"){
            if(phase==2){Move(0,0,0);Advance();}
            while(phase==1)Stand();
            while(phase==3)Dice(Next(6)+1,Next(6)+1);
            return true;
        }
        if(phase==2){
            if(cmd=="fold")Move(0,0,0);
            else if(cmd=="call")Move(0,1,0);
            else if(cmd=="raise" && CanRaise(0) && value>=MinTo() && value<=MaxTo())Move(0,2,value);
            else return false;
            Advance();return true;
        }
        if(phase==3 && cmd=="roll"){Dice(Next(6)+1,Next(6)+1);return true;}
        if(phase!=1)return false;
        if(cmd=="stand")Stand();
        else if(cmd=="hit"){Deal(bjPlayer);if(Total(bjPlayer)>=21)Stand();}
        else if(cmd=="double" && DoubleOK()){Debit(wager[bjPlayer]);wager[bjPlayer]*=2;Deal(bjPlayer);Stand();}
        else if(cmd=="split" && SplitOK())SplitHand();
        else return false;
        return true;
    }
}
}
