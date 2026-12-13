// Console regression. Compile outside Assets with BraxLigaTabela, BraxObozPlan and
// BraxObozTorBiegu. Only Unity APIs and external stats are substituted.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using P=BraxLigaTabela.Proba;
using Plan=BraxObozPlan;
using Z=BraxObozPlan.Zadanie;
namespace UnityEngine
{
    static class Mathf
    {
        public static float Clamp01(float n)=>Math.Clamp(n,0,1);
        public static int FloorToInt(float n)=>(int)Math.Floor(n);
        public static float Round(float n)=>MathF.Round(n);
        public static int RoundToInt(float n)=>(int)Round(n);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
    }
    static class Debug {public static void LogWarning(string text)=>throw new Exception(text);}
    static class JsonUtility
    {
        static JsonSerializerOptions options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        public static T FromJson<T>(string json)=>JsonSerializer.Deserialize<T>(json,options);
        public static string ToJson(object o)=>JsonSerializer.Serialize(o,options);
    }
    static class PlayerPrefs
    {
        public static readonly Dictionary<string,string> records=new Dictionary<string,string>();
        public static string record {get=>GetString(Plan.Klucz,"");set=>SetString(Plan.Klucz,value);}
        public static string GetString(string key,string fallback)=>records.TryGetValue(key,out var value)?value:fallback;
        public static void SetString(string key,string raw)=>records[key]=raw;
        public static void Save(){}
    }
}
static class BraxSport {public static void Pokaz(string t,float s){}}
static class BraxStatystyki
{
    public enum Stat {Kondycja,Technika,Odpornosc,Sila}
    public static void Dodaj(Stat s,float a){}
    public static float Wartosc(Stat s)=>50;
}
static class LigaSimulation
{
    static int checks;
    static void Test(bool ok,string name) {checks++;if(!ok)throw new Exception(name);}
    static void Reload()=>typeof(Plan).GetField("d",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
    static BraxObozTorBiegu sprint=new BraxObozTorBiegu(true,68,100,-24,1.5,128);
    static BraxObozTorBiegu loop=new BraxObozTorBiegu(false,81.2,94.2,-22,1.2,128);
    static void Race(BraxObozTorBiegu tor)
    {
        var t=Plan.Liga;
        int[] ids=tor.Sprint?new[]{t.zawodnik,t.partner}:
            new[]{t.zawodnik,t.partner,(t.partner+1)%t.N,(t.partner+2)%t.N};
        // Fill four distinct lanes even for an arbitrary selected player/partner.
        if(!tor.Sprint)ids=new[]{t.zawodnik,t.partner}.Concat(Enumerable.Range(0,t.N).Where(i=>i!=t.zawodnik&&i!=t.partner).Take(2)).ToArray();
        var run=new BraxObozProbaBiegowa(tor,3,ids);
        int side=0;double next=0;
        while(!run.Koniec&&!run.Limit)
        {
            if(!tor.Sprint&&run.Czas>=next){run.Impuls(side);side=1-side;next+=.25;}
            run.Aktualizuj(.025,run.Czas<0?0:1);
        }
        Test(run.Koniec,"finish");
        var p=tor.Sprint?P.Sprint:P.Petla;
        var before=Enumerable.Range(0,t.N).Select(i=>t.Surowy(i,p)).ToArray();
        Plan.Wyscig(run);
        foreach(var starter in run.Starterzy)
            Test(t.Surowy(starter.Uczestnik,p)==Math.Round(starter.Meta*100),"actual starter time");
        foreach(int absent in Enumerable.Range(0,t.N).Except(ids))
            Test(t.Surowy(absent,p)==before[absent],"absent runner has no invented finish");
    }
    static void CompleteTraining()
    {
        int day=Plan.Dzien;
        Test(!Plan.Sparing(0,day,0),"sparring before tasks rejected");
        Plan.Sen();Test(Plan.Dzien==day,"unfinished day cannot be skipped by rest");
        Plan.Bieg(400);
        for(int j=0;j<30;j++)Plan.Worek(true,true);
        for(int j=0;j<15;j++)Plan.Nyxa(true,true);
        Plan.Stanowisko(1,P.Hantle);Plan.Stanowisko(1,P.Hantle);
        Test(!Plan.Zrobione(Z.Sila),"same station twice");
        Plan.Stanowisko(1,P.Drazek);
        Test(!Plan.MoznaSparowac,"daily specific competitions also required");
        if(day==1)Race(sprint);
        if(day==3)Race(loop);
        for(int j=2;j<(int)P.Sparing;j++)
            if(Plan.ProbaDnia((P)j))Plan.Zmierz((P)j,10,1600);
        Test(Plan.ZadaniaDniaWykonane&&Plan.MoznaSparowac,"full training unlocks sparring");
        Test(Plan.ZajeciaWymagane==Plan.ZajeciaWykonane,"all scheduled activities recorded");
    }
    static void Week(int player,int mode)
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        var t=Plan.Liga;t.partner=(player+1)%t.N;t.zawodnik=player;
        Test(t.Poprawna&&Plan.MoznaWybrac,"initial");
        Test(!t.Runda(5,t.Nastepny,2,0),"early tournament");
        int expectedPoints=0,expectedSpars=0;
        for(int day=1;day<=5;day++)
        {
            int required=day==3||day==4?2:1;
            Test(Plan.Dzien==day&&Plan.DzisMozliwe==6&&Plan.WymaganeSparingi==required,"daily plan");
            CompleteTraining();
            for(int r=0;r<required;r++)
            {
                int outcome=mode==0?0:mode==1?1:-1;
                Test(Plan.Sparing(outcome,day,r,mode==0?2:mode==1?0:1,mode==0?0:mode==1?2:1),"daily sparring accepted");
                expectedPoints+=outcome==0?3:outcome<0?1:0;expectedSpars++;
                Test(!Plan.Sparing(0,day,r),"same completed bout cannot score again");
                Reload();t=Plan.Liga;
                Test(Plan.SparingiDzis==r+1&&t.Surowy(player,P.Sparing)==expectedPoints,"sparring save and points");
                for(int i=0;i<t.N;i++)Test(t.SparingiDzis(i,day)==r+1,"every participant has daily sparring");
                if(r+1<required){Plan.Sen();Test(Plan.Dzien==day,"second sparring required");}
            }
            Test(!Plan.Sparing(0,day,required),"extra sparring is friendly");
            Test(Plan.DzisZrobione==Plan.DzisMozliwe&&!Plan.MoznaWybrac,"full plan");
            Test(t.historia.Count(w=>w.proba==P.Sparing)==expectedSpars*t.N/2,"every pairing recorded once");
            Test(t.historia.Count(w=>w.proba==P.Worki&&w.zawodnik==player&&w.dzien==day)==1,"bag completion logged for this day");
            Test(t.historia.Count(w=>w.proba==P.Technika&&w.zawodnik==player&&w.dzien==day)==1,"technique completion logged for this day");
            Plan.Sen();Reload();t=Plan.Liga;
            Test(t.zawodnik==player&&t.poprzedniDzien==day,"day reload");
            int old=t.zadania[player],logs=t.historia.Count;t.KoniecDnia(day,1,1);
            Test(old==t.zadania[player]&&logs==t.historia.Count,"day end idempotent");
        }
        Test(t.Surowy(player,P.Plan)==100,"weekly completion");
        Test(Plan.Dzien==6&&Plan.WerdyktyCzekaja&&!Plan.DzisWalki,"verdicts before tournament");
        Plan.Sen();Test(Plan.Dzien==6,"cannot sleep past verdicts");
        string verdict=Plan.Werdykt(P.Sparing);
        Test(Plan.ZatwierdzWerdykty()&&!Plan.ZatwierdzWerdykty(),"verdict acknowledgement once");
        Reload();t=Plan.Liga;
        Test(!Plan.WerdyktyCzekaja&&Plan.DzisWalki&&Plan.Werdykt(P.Sparing)==verdict,"verdict persisted");
        for(int j=0;j<t.N-1;j++)
        {
            int day=j<t.N/2?6:7;
            Test(Plan.DzisWalki&&Plan.Dzien==day,"round calendar");
            Plan.Sen();Test(Plan.Dzien==day,"sleep lock");
            int opponent=t.Nastepny;
            Test(!t.Runda(day,player,2,1)&&!t.Runda(day,opponent,2,2),"invalid game");
            Plan.Turniej(opponent,mode==0?2:mode==1?0:1,mode==0?0:mode==1?2:1);
            Plan.Turniej(opponent,2,0);Reload();t=Plan.Liga;
            Test(t.rozegrane==j+1&&t.mecze.Count(x=>x!=0)==(j+1)*t.N,"one round");
            Test(t.historia.Count(w=>w.proba==P.Walki)==(j+1)*t.N/2,"actual and simulated pairings logged");
            if(j+1==t.N/2){Test(!Plan.DzisWalki&&!Plan.TurniejRozegrany,"intermission");Plan.Sen();}
        }
        Test(t.bilans.Sum()==0&&t.wygrane.Sum()==t.przegrane.Sum(),"match balance");
        for(int i=0;i<t.N;i++)
        {
            Test(t.wygrane[i]+t.remisy[i]+t.przegrane[i]==t.N-1,"everyone played tournament");
            for(int j=0;j<t.N;j++)Test(t.mecze[i*10+j]+t.mecze[j*10+i]==(i==j?0:4),"mirror");
        }
        Test(Plan.TurniejRozegrany&&Plan.WynikTurnieju==t.Miejsce(player,P.Walki),"tournament rank");
        Test(Plan.Werdykt(P.Sparing)==verdict,"pre-tournament verdict not changed by bouts");
        if(mode==0)Test(Plan.Zlote==1&&Plan.PunktyUmiejetnosci==3&&t.Punkty(player,P.Walki)==t.N*5,"gold");
        int score=t.Suma(player),history=t.historia.Count;Plan.Sen();Reload();
        Test(Plan.Oboz==2&&Plan.Dzien==1&&Plan.Poprzednia.Suma(player)==score&&Plan.Poprzednia.historia.Count==history&&Plan.Liga.Suma(0)==0,"archive with full journal");
    }
    static void Migration()
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        var old=new BraxLigaTabela{zawodnik=2,partner=7,edycja=3};
        old.Wynik(2,P.Drazek,12,2,2300);old.Wynik(7,P.Drazek,18,2,3100);
        UnityEngine.PlayerPrefs.record=JsonSerializer.Serialize(new Dictionary<string,object>{{"wersja",1},{"oboz",3},{"dzien",3},{"liga",old}},new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true});
        string raw=UnityEngine.PlayerPrefs.record;Reload();
        var current=Plan.Liga;
        Test(current.sklad[7]=="BOKSER"&&current.Surowy(7,P.Drazek)==0,"boxer does not inherit Boss scores");
        Test(current.Surowy(2,P.Drazek)==12&&current.zawodnik==2,"other athlete records preserved");
        Test(UnityEngine.PlayerPrefs.GetString("braxhorn_oboz_plan_przed_skladem_20261213","")==raw,"original save backed up");
        Reload();Test(Plan.Liga.Surowy(2,P.Drazek)==12&&Plan.Liga.sklad[7]=="BOKSER","migration stable after reload");
        var archive=new BraxLigaTabela();archive.UaktualnijSklad(true,true);
        Test(archive.Imie(7)=="BOSS","historical identity is not relabelled");
        TournamentMigration();
    }
    static void TournamentMigration()
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        var old=new BraxLigaTabela{zawodnik=2,partner=1,edycja=3};old.UaktualnijSklad(true,true);
        old.Wynik(2,P.Drazek,12,2,2300);old.Wynik(7,P.Drazek,18,2,3100);
        Test(old.Sparing(2,0,0,2,1)&&old.Runda(6,old.Nastepny,2,1),"migration fixture has completed training and an actual old tournament round");
        Test(old.historia.Count(w=>w.proba==P.Walki)==4,"eight-athlete round contains all four old pairings");
        var options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        string history=JsonSerializer.Serialize(old.historia,options);
        string training=JsonSerializer.Serialize(old.historia.Where(w=>w.proba!=P.Walki&&w.zawodnik!=7&&w.partner!=7),options);
        var archive=JsonSerializer.Deserialize<BraxLigaTabela>(JsonSerializer.Serialize(old,options),options);archive.edycja=2;
        UnityEngine.PlayerPrefs.record=JsonSerializer.Serialize(new Dictionary<string,object>{
            {"wersja",1},{"oboz",3},{"dzien",6},{"liga",old},{"poprzednia",archive}},options);
        string raw=UnityEngine.PlayerPrefs.record;Reload();var current=Plan.Liga;
        Test(current.N==10&&current.rozegrane==0&&Plan.Dzien==6,"new active roster restarts tournament fixtures");
        Test(current.mecze.All(x=>x==0)&&current.wygrane.All(x=>x==0)&&current.remisy.All(x=>x==0)&&
            current.przegrane.All(x=>x==0)&&current.bilans.All(x=>x==0)&&Enumerable.Range(0,current.N).All(i=>current.Surowy(i,P.Walki)==0),"reset standings contain no old tournament result");
        Test(current.historia.All(w=>w.proba!=P.Walki),"active journal drops every invalidated tournament bout, not just changed identities");
        var board=BraxObozWidokTablicy.Czytaj(current,29,0);
        Test(Enumerable.Range(0,10).All(i=>board.pola[i,0]=="")&&!current.WynikDnia(2,P.Walki,6,out _,out _),"old bouts cannot survive in pair view or daily results");
        Test(JsonSerializer.Serialize(current.historia,options)==training&&current.Surowy(2,P.Drazek)==12&&current.SparingiDzis(2,2)==1,
            "unaffected training attempts and sparrings survive active tournament reset");
        Test(Plan.Poprzednia.N==8&&Plan.Poprzednia.Imie(7)=="BOSS"&&Plan.Poprzednia.rozegrane==1&&
            JsonSerializer.Serialize(Plan.Poprzednia.historia,options)==history,"archived roster and complete bout journal remain unchanged");
        Test(UnityEngine.PlayerPrefs.GetString("braxhorn_oboz_plan_przed_skladem_20261213","")==raw,"raw pre-migration backup remains byte-for-byte intact");
        Reload();current=Plan.Liga;
        Test(current.historia.All(w=>w.proba!=P.Walki)&&JsonSerializer.Serialize(current.historia,options)==training&&
            JsonSerializer.Serialize(Plan.Poprzednia.historia,options)==history,"reload cannot resurrect reset bouts or erase archived bouts");
        var unchanged=new BraxLigaTabela();unchanged.Runda(6,unchanged.Nastepny,2,1);
        string retained=JsonSerializer.Serialize(unchanged.historia,options);
        Test(!unchanged.UaktualnijSklad(false)&&unchanged.rozegrane==1&&JsonSerializer.Serialize(unchanged.historia,options)==retained,
            "unchanged active roster retains its in-progress tournament journal");
    }
    static void Main()
    {
        Plan.ZarejestrujTor(sprint);Plan.ZarejestrujTor(loop);
        var t=new BraxLigaTabela();
        Test(t.N%2==0&&t.N<=10&&t.N==BraxLigaTabela.Id.Distinct().Count(),"roster");
        Test(Enum.GetValues(typeof(P)).Length==BraxLigaTabela.Nazwy.Length&&BraxLigaTabela.Termin.Length==BraxLigaTabela.Nazwy.Length,"disciplines");
        t.Wynik(0,P.Drazek,12,1,2300);t.Wynik(1,P.Drazek,12,2,2200);
        Test(t.Miejsce(0,P.Drazek)==2,"pull-up tie");
        t.Wynik(0,P.Drazek,12,3,2200);Test(t.Miejsce(0,P.Drazek)==1&&t.Miejsce(1,P.Drazek)==1,"joint first");
        t.Wynik(0,P.Sprint,1642,1);t.Wynik(0,P.Sprint,1742,2);t.Wynik(1,P.Sprint,1643,1);
        Test(t.Miejsce(0,P.Sprint)==1&&t.Punkty(2,P.Sprint)==0,"best time");
        t.Wynik(0,P.LinaPara,100,2);t.Wynik(1,P.LinaPara,0,2);t.Uzupelnij(P.LinaPara,2);
        Test(t.Surowy(1,P.LinaPara)==0&&t.Miejsce(1,P.LinaPara)==t.N,"zero is a result");
        Test(!BraxLigaTabela.Id.Contains("BOSS")&&BraxLigaTabela.Id.Contains("BOKSER"),"new human roster");
        t.Wynik(2,P.Sprint,1600,2);t.Wynik(2,P.Sprint,1700,3);
        Test(t.WynikDnia(2,P.Sprint,3,out var daily,out _)&&daily==1700&&t.Surowy(2,P.Sprint)==1600,"daily and weekly records are independent");
        t.Wynik(3,P.Sprint,1600,2);Test(t.Lider(P.Sprint).Contains("EX AEQUO"),"ties are not silently discarded");
        Board();TournamentLeaders();Migration();
        for(int i=0;i<t.N;i++)for(int m=0;m<3;m++)Week(i,m);
        Console.WriteLine($"WEEKS={t.N*3} PAIRS={t.N*(t.N-1)/2} CHECKS={checks} OK");
    }
    static void Board()
    {
        var t=new BraxLigaTabela{edycja=8};
        var v=BraxObozWidokTablicy.Czytaj(t,(int)P.Bieznia,1);
        Test(v.pola.GetLength(0)==10&&v.kolumny==4,"board has exactly ten slots");
        for(int i=0;i<10;i++)Test(v.pola[i,1]==t.Imie(i)&&v.pola[i,0]==""&&v.pola[i,2]==""&&v.pola[i,3]=="","empty results, real names");
        int history=t.historia.Count;
        for(int category=0;category<30;category++)for(int day=0;day<8;day++)BraxObozWidokTablicy.Czytaj(t,category,day,999);
        Test(t.historia.Count==history&&t.Suma(0)==0,"reading a board cannot create results");
        t.Wynik(2,P.Sprint,1500,1);t.Wynik(2,P.Sprint,1700,2);t.Wynik(1,P.Sprint,1500,2);
        v=BraxObozWidokTablicy.Czytaj(t,0,2);
        int row=Array.IndexOf(v.uczestnicy,2);
        Test(v.pola[row,0]=="1"&&v.pola[row,2].StartsWith("17.00")&&v.pola[row,3].StartsWith("15.00"),"daily score and weekly record displayed separately");
        Test(v.pola[Array.IndexOf(v.uczestnicy,1),0]=="1","joint leaders retain equal places");
        for(int day=1;day<=5;day++)for(int round=0;round<BraxLigaTabela.CelSparingow(day);round++)
            Test(t.Sparing(day,0,round,2,1),"board fixture actual bout accepted");
        var seen=new HashSet<string>();
        for(int page=0;page<4;page++)
        {
            v=BraxObozWidokTablicy.Czytaj(t,28,0,page);
            Test(v.strony==4&&v.strona==page&&v.kolumny==5,"all 35 sparring pairings paginated");
            for(int i=0;i<10;i++)if(v.pola[i,0]!="")
            {
                Test(seen.Add(v.pola[i,0]+"/"+v.pola[i,1]+"/"+v.pola[i,2]),"no bout duplicated between pages");
                if(v.pola[i,1]==t.Imie(t.zawodnik))Test(v.pola[i,3]=="2:1"&&v.pola[i,4]==t.Imie(t.zawodnik),"real round score and winner preserved");
            }
        }
        Test(seen.Count==35,"complete weekly sparring history");
        v=BraxObozWidokTablicy.Czytaj(t,28,3);
        Test(v.strony==1&&Enumerable.Range(0,10).All(i=>v.pola[i,0].StartsWith("3 / ")),"two daily rounds exactly ten pairings");
        var old=new BraxLigaTabela();old.UaktualnijSklad(true,true);
        v=BraxObozWidokTablicy.Czytaj(old,0,1);
        Test(v.pola[7,1]=="BOSS"&&v.pola[8,1]==""&&v.pola[9,1]=="","old eight-athlete archive preserves identities and blank slots");
    }
    static void TournamentLeaders()
    {
        var t=new BraxLigaTabela();int offset=(int)P.Walki*BraxLigaTabela.Limit;
        t.wyniki[offset]=t.wyniki[offset+1]=9;
        t.wygrane[0]=3;t.przegrane[0]=3;t.wygrane[1]=2;t.remisy[1]=3;t.przegrane[1]=1;
        t.bilans[0]=-1;t.bilans[1]=0;
        Test(t.Miejsce(1,P.Walki)==1&&t.Lider(P.Walki).StartsWith("NYXA\n"),"weekly leader uses round balance before wins");
        t.bilans[0]=0;
        Test(t.Miejsce(0,P.Walki)==1&&t.Lider(P.Walki).StartsWith("BRAX\n"),"weekly leader uses wins after equal round balance");
        t.wygrane[0]=2;t.remisy[0]=3;t.przegrane[0]=1;
        Test(t.Lider(P.Walki).StartsWith("BRAX / NYXA · EX AEQUO"),"true weekly tie retains both leaders");
        void Bout(int day,int a,int b,int ra,int rb)
        {
            t.historia.Add(new BraxLigaTabela.Wpis{proba=P.Walki,dzien=day,zawodnik=a,partner=b,
                rundyA=ra,rundyB=rb,wynik=ra==rb?-1:ra>rb?0:1});
        }
        Bout(6,0,2,2,1);Bout(6,3,1,0,2);
        Bout(7,0,3,2,0);Bout(7,2,1,1,2);
        Test(t.Lider(P.Walki,6).StartsWith("NYXA\n"),"daily leader reads partner-side rounds from selected day");
        Test(t.Lider(P.Walki,7).StartsWith("BRAX\n"),"other day has its own round balance");
        Test(t.Lider(P.Walki,5)=="BRAK UKOŃCZONEJ PRÓBY","weekly results do not invent a daily tournament result");
        t.historia[1].rundyA=1;
        Test(t.Lider(P.Walki,6).Contains("BRAX / NYXA · EX AEQUO"),"equal daily points and rounds retain actual tie");
        t.historia.Clear();
        // Five bouts each: equal six points and round balance, but 2 vs 1 wins.
        Bout(6,0,2,2,0);Bout(6,0,3,2,0);Bout(6,0,4,1,2);Bout(6,5,0,2,1);Bout(6,6,0,2,0);
        Bout(6,1,7,2,0);Bout(6,1,2,1,1);Bout(6,3,1,1,1);Bout(6,1,8,1,1);Bout(6,9,1,2,0);
        Test(t.WynikDnia(0,P.Walki,6,out var a,out _)&&a==6&&t.WynikDnia(1,P.Walki,6,out var b,out _)&&b==6,"daily wins fixture has genuinely equal points");
        Test(t.Lider(P.Walki,6).StartsWith("BRAX\n"),"daily leader uses wins from this day's journal only");
        Test(t.Lider(P.Walki).Contains("EX AEQUO"),"daily tie-break does not mutate weekly classification");
    }
}
