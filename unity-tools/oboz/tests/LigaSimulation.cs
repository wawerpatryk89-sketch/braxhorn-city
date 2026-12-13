// Console regression. Compile outside Assets with BraxLigaTabela, BraxObozPlan and
// BraxObozTorBiegu. Only Unity APIs and external stats are substituted.
using System;
using System.Linq;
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
        public static string record="";
        public static string GetString(string key,string fallback)=>record;
        public static void SetString(string key,string raw)=>record=raw;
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
        var run=new BraxObozProbaBiegowa(tor,3);
        while(!run.Koniec&&!run.Limit)run.Aktualizuj(.1,run.Czas<0?0:1);
        Test(run.Koniec,"finish");
        Plan.Wyscig(run);
        var t=Plan.Liga;var p=tor.Sprint?P.Sprint:P.Petla;
        Test(t.Surowy(t.zawodnik,p)==Math.Round(run.Gracz.Meta*100),"runner");
        Test(t.Surowy(t.partner,p)==Math.Round(run.Rywal.Meta*100),"opponent");
    }
    static void Week(int player,int mode)
    {
        UnityEngine.PlayerPrefs.record="";Reload();
        var t=Plan.Liga;t.partner=(player+1)%t.N;t.zawodnik=player;
        Test(t.Poprawna&&Plan.MoznaWybrac,"initial");
        Test(!t.Runda(5,t.Nastepny,2,0),"early");
        for(int day=1;day<=5;day++)
        {
            Test(Plan.Dzien==day&&Plan.DzisMozliwe==(day%2==0?5:4),"plan");
            if(mode==0)
            {
                Plan.Bieg(400);
                for(int j=0;j<30;j++)Plan.Worek(true,true);
                for(int j=0;j<15;j++)Plan.Nyxa(true,true);
                Plan.Stanowisko(1,P.Hantle);Plan.Stanowisko(1,P.Hantle);
                Test(!Plan.Zrobione(Z.Sila),"same station twice");
                Plan.Stanowisko(1,P.Drazek);
                if(day==1)Race(sprint);
                if(day==3)Race(loop);
                if(day%2==0)
                {
                    t.Sparing(day,0);t.Sparing(day,1);Plan.Sparing();
                    Test(t.Surowy(player,P.Sparing)==day/2*3,"sparring replay");
                }
                for(int j=2;j<(int)P.Sparing;j++)
                    if(BraxLigaTabela.Termin[j]==day)Plan.Zmierz((P)j,10,1600);
                Test(Plan.DzisZrobione==Plan.DzisMozliwe&&!Plan.MoznaWybrac,"full plan");
            }
            Plan.Sen();Reload();t=Plan.Liga;
            Test(t.zawodnik==player&&t.poprzedniDzien==day,"reload");
            int old=t.zadania[player];t.KoniecDnia(day,1,1);Test(old==t.zadania[player],"day replay");
        }
        Test(t.Surowy(player,P.Plan)==(mode==0?100:0),"weekly completion");
        Test(t.Surowy(t.partner,P.Sprint)>0&&t.Surowy(t.partner,P.Petla)>0,"simulated races");
        if(mode==0)foreach(P p in Enum.GetValues(typeof(P)))if(p!=P.Walki)Test(t.Punkty(player,p)>0,"missing "+p);
        if(mode!=0)Test(t.Suma(player)==0,"no phantom training");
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
            if(j+1==t.N/2){Test(!Plan.DzisWalki&&!Plan.TurniejRozegrany,"intermission");Plan.Sen();}
        }
        Test(t.bilans.Sum()==0&&t.wygrane.Sum()==t.przegrane.Sum(),"match balance");
        for(int i=0;i<t.N;i++)
        {
            Test(t.wygrane[i]+t.remisy[i]+t.przegrane[i]==t.N-1,"everyone played");
            for(int j=0;j<t.N;j++)
                Test(t.mecze[i*10+j]+t.mecze[j*10+i]==(i==j?0:4),"mirror");
        }
        Test(Plan.TurniejRozegrany&&Plan.WynikTurnieju==t.Miejsce(player,P.Walki),"tournament rank");
        if(mode==0)Test(Plan.Zlote==1&&Plan.PunktyUmiejetnosci==3&&t.Punkty(player,P.Walki)==t.N*5,"gold");
        int score=t.Suma(player);Plan.Sen();Reload();
        Test(Plan.Oboz==2&&Plan.Dzien==1&&Plan.Poprzednia.Suma(player)==score&&Plan.Liga.Suma(0)==0,"archive");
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
        for(int i=0;i<t.N;i++)for(int m=0;m<3;m++)Week(i,m);
        Console.WriteLine($"WEEKS={t.N*3} PAIRS={t.N*(t.N-1)/2} CHECKS={checks} OK");
    }
}
