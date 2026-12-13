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
    }
    static void Main()
    {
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
        // The full persisted seven-day workflow now lives in CampScheduleSimulation,
        // including every selected athlete, meals, board, fire and placement bouts.
        Console.WriteLine($"LEAGUE_BOARD_CHECKS={checks} OK");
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
        for(int day=1;day<=5;day++)foreach(var pair in t.PozostaleSparingi(day))
            Test(t.ZapiszSparing(pair.zawodnikA,pair.zawodnikB,day,pair.numer,0,2,1),"board fixture actual bout accepted");
        var seen=new HashSet<string>();
        for(int page=0;page<5;page++)
        {
            v=BraxObozWidokTablicy.Czytaj(t,28,0,page);
            Test(v.strony==5&&v.strona==page&&v.kolumny==5,"all 50 sparring pairings paginated");
            for(int i=0;i<10;i++)if(v.pola[i,0]!="")
            {
                Test(seen.Add(v.pola[i,0]+"/"+v.pola[i,1]+"/"+v.pola[i,2]),"no bout duplicated between pages");
                if(v.pola[i,1]==t.Imie(t.zawodnik))Test(v.pola[i,3]=="2:1"&&v.pola[i,4]==t.Imie(t.zawodnik),"real round score and winner preserved");
            }
        }
        Test(seen.Count==50,"complete weekly sparring history");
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
