// Pure simulation. Time is measured in 1/20 s ticks. Wallet changes are handled by the caller.
// The browser client is generated from this class by port.py.
namespace Braxhorn.Arena {
public sealed class ApexRound {
    public int seed, phase, game, seat, fee, tick, timer, timeLimit, round, prize, rank, pool;
    public int lane, misses, last, picked, correct, reveal, hits, bonus, roll, bingoPlayers, tieFrom;
    public int[] score = new int[16];
    public int[] ranking = new int[16];
    public int[] awards = new int[16];
    public int[] gates = new int[18];
    public int[] questions = new int[18];
    public int[] choices = new int[3];
    public int[] deck = new int[75];
    public int[] card = new int[400];
    public int[] called = new int[76];
    public int[] line = new int[16];
    public string[] names = new string[]{"Mara","Luna","Borys","Kaja","Leon","Pola","Oskar","Nina","Maks","Róża","Iwo","Tola","Rafał","Ola","Kuba","Ada"};
    public string[] asks = new string[]{"W którym kasynie stoi APEX 16?","Jaki styl ma kasyno w Tower?","Co ściga się w Grand Derby?","Ile pól ma koło Nova 54?","Gdzie cumują jachty?","Gdzie kupisz własną willę?","Jak nazywa się miejski klub?","Gdzie stoją wieże ratowników?","Gdzie szukać aut z epoki PRL?","Co kursuje między stacjami metra?","Gdzie startują quady?","Gdzie kupisz nowy samochód?","Która gra ma koło z 37 polami?","Ile miejsc ma APEX 16?","Gdzie znajdziesz Beach Bar?","Gdzie rozgrywa się turniej boksu?","Jakie kości kryje Pulse 7?","Jaką grę oferuje River Six?"};
    public string[] options = new string[]{"Wawer","Tower","PULS","Klasyczny","Kosmiczny","Industrialny","Konie","Bolidy","Łodzie","54","37","21","W marinie","Na ranczu","Przy metrze","Wawer Nieruchomości","Yacht Club","Stajnia PRL","PULS","Orbit 37","Nova 54","Na plaży","Na dworcu","W salonie aut","Stajnia PRL","APEX 16","Beach Bar","Pociąg","Tramwaj","Autobus","Na torze","W marinie","W metrze","W salonie aut","W Yacht Clubie","W siłowni","Orbit 37","Nova 54","River Six","16","12","20","Przy plaży","W kasynie","Przy stajni","Na arenie","W marinie","W kinie","Dwie sześcienne","Trzy sześcienne","Jedną ośmiościenną","Poker","Ruletkę","Bingo"};
    public int Div(int a,int b) {return a/b;}
    public int Next(int limit)
    {
        seed=(int)(((long)seed*48271L)%2147483647L);
        return (int)(((long)(seed-1)*limit)/2147483646L);
    }
    public void Seed(int n) {seed=n>0 && n<2147483647?n:137;}
    public bool Ready(int mode,int chair,int entry,int balance)
    {
        return phase!=1 && mode>=0 && mode<3 && chair>=0 && chair<16 && (entry==0 || entry==10 || entry==20 || entry==50) && entry<=balance && balance>=0 && (entry==0 || balance<=2147483647-15*entry);
    }
    public bool Begin(int mode,int chair,int entry,int balance)
    {
        if(!Ready(mode,chair,entry,balance))return false;
        if(seed<=0 || seed>=2147483647)Seed(137);
        game=mode;seat=chair;fee=entry;pool=entry*16;phase=1;
        tick=timer=round=prize=rank=misses=reveal=hits=bonus=roll=bingoPlayers=0;
        lane=1;last=-1;picked=-1;tieFrom=Next(16);
        for(int i=0;i<16;i++){score[i]=0;ranking[i]=i;awards[i]=0;line[i]=-1;}
        if(game==0){
            timeLimit=24;
            for(int i=0;i<18;i++){
                gates[i]=Next(3);
                if(i>0 && gates[i]==gates[i-1])gates[i]=(gates[i]+1+Next(2))%3;
            }
            for(int i=0;i<16;i++)if(i!=seat)score[i]=5+Next(61);
        }
        if(game==1){
            timeLimit=160;
            for(int i=0;i<18;i++)questions[i]=i;
            for(int i=17;i>0;i--){
                int j=Next(i+1),tmp=questions[j];questions[j]=questions[i];questions[i]=tmp;
            }
            Ask();
        }
        if(game==2){
            timeLimit=14;called[0]=1;for(int q=0;q<16;q++)score[q]=1;
            for(int i=0;i<75;i++){deck[i]=i+1;called[i+1]=0;}
            for(int i=74;i>0;i--){int j=Next(i+1),tmp=deck[j];deck[j]=deck[i];deck[i]=tmp;}
            for(int i=0;i<16;i++){
                for(int c=0;c<5;c++){
                    for(int r=0;r<5;r++){
                        int val=0;
                        bool again=true;
                        while(again){
                            val=1+c*15+Next(15);again=false;
                            for(int b=0;b<r;b++)if(card[25*i+5*b+c]==val)again=true;
                        }
                        card[25*i+5*r+c]=val;
                    }
                }
                card[i*25+12]=0;
            }
        }
        return true;
    }
    public void Ask()
    {
        correct=Next(3);choices[correct]=0;int other=1+Next(2);
        choices[(correct+1)%3]=other;choices[(correct+2)%3]=3-other;
        picked=-1;timer=0;reveal=0;bonus=0;
    }
    public string Prompt() {return asks[questions[round]];}
    public string Answer(int n) {return options[questions[round]*3+choices[n]];}
    public string Player(int i) {return i==seat?"TY":names[i];}
    public void CheckAnswer()
    {
        if(picked==correct){hits++;bonus=100+Div(timeLimit-timer,2);score[seat]+=bonus;}
        for(int i=0;i<16;i++)if(i!=seat && Next(100)<48+(i*7)%36)score[i]+=100+Next(63);
        reveal=25;Sort();
    }
    public bool Act(int v)
    {
        if(phase!=1 || reveal>0)return false;
        if(game==0){
            if((v!=-1 && v!=1) || lane+v<0 || lane+v>2)return false;
            lane+=v;return true;
        }
        if(game==1){
            if(v<0 || v>2)return false;
            picked=v;CheckAnswer();return true;
        }
        if(v!=0)return false;
        DrawBall();return true;
    }
    public int Index(int row,int k)
    {
        if(row<5)return row*5+k;
        if(row<10)return k*5+(row-5);
        return row==10?k*6:4+k*4;
    }
    public void DrawBall()
    {
        if(phase!=1 || game!=2 || round>=75)return;
        timer=0;roll=deck[round];round++;called[roll]=1;
        for(int i=0;i<16;i++){
            int best=0;
            for(int row=0;row<12;row++){
                int sum=0;
                for(int k=0;k<5;k++)sum+=called[card[i*25+Index(row,k)]];
                if(sum>best){best=sum;line[i]=row;}
            }
            score[i]=best;
            if(best==5)bingoPlayers++;
        }
        Sort();if(bingoPlayers>0)Finish();
    }
    public void Step()
    {
        if(phase!=1)return;
        tick++;
        if(reveal>0){
            reveal--;
            if(reveal==0){
                if(round==5)Finish();
                else {round++;Ask();}
            }
            return;
        }
        timer++;
        if(timer<timeLimit)return;
        if(game==2){DrawBall();return;}
        if(game==1){CheckAnswer();return;}
        last=lane==gates[round]?1:0;
        if(last==0)misses++;
        for(int i=0;i<16;i++){
            score[i]+=120;
            if(i!=seat && Next(100)<12+(i*11)%25)score[i]+=65;
        }
        round++;timer=0;score[seat]=round*120+misses*65;
        Sort();if(round>=18)Finish();
    }
    public void Sort()
    {
        for(int i=0;i<16;i++){
            int p=i;
            while(p>0){
                int q=ranking[p-1];
                bool ahead=game==0?score[i]<score[q]:score[i]>score[q];
                if(!ahead && (score[i]!=score[q] || (i+16-tieFrom)%16>=(q+16-tieFrom)%16))break;
                ranking[p]=q;p--;
            }
            ranking[p]=i;
        }
        rank=1;
        for(int i=0;i<16;i++)if(game==0?score[i]<score[seat]:score[i]>score[seat])rank++;
    }
    public void Finish()
    {
        if(phase!=1)return;
        phase=2;Sort();
        int a=0;
        while(a<16){
            int b=a+1;
            while(b<16 && score[ranking[b]]==score[ranking[a]])b++;
            int share=0;
            if(game==2)share=a==0?pool:0;
            else for(int j=a;j<b;j++)share+=fee*(j==0?8:j==1?5:j==2?3:0);
            for(int j=a;j<b;j++)awards[ranking[j]]=Div(share,b-a)+(j-a<share%(b-a)?1:0);
            a=b;
        }
        prize=awards[seat];
    }
    public void Exit() {phase=0;prize=0;}
}
}
