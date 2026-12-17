// Console regression. Compile outside Assets with BraxLigaTabela, BraxObozPlan and
// BraxObozTorBiegu. Only Unity APIs and the message display are substituted.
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
        public static int Clamp(int n,int min,int max)=>Math.Clamp(n,min,max);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
    }
    static class Time {public static float unscaledTime;}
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
    static void Replacements()
    {
        string[] expected={"BRAX","NYXA","VEXA","KROV","BULDOG","NINA","DANNY","BOKSER","PITBULL","GORYL"};
        Test(BraxLigaTabela.Id.SequenceEqual(expected)&&BraxLigaTabela.Imiona.SequenceEqual(expected),"approved lineup");
        foreach(int day in new[]{1,2,3,6})
        {
            UnityEngine.PlayerPrefs.records.Clear();Reload();
            var previous=new BraxLigaTabela{zawodnik=4,partner=9,edycja=2};
            previous.sklad[4]="BEAR";previous.sklad[9]="DEMON";
            if(day!=1)
            {
                for(int i=0;i<10;i++)
                    foreach(var p in BraxObozHarmonogram.Zadania(i,day))
                        previous.Wynik(i,p,p==P.Petla?11000+i:100,day);
                previous.Wynik(4,P.Drazek,15,1,1500);
            }
            if(day==6)
            {
                previous.PrzygotujTurniej();
                Test(previous.ZapiszWalke(1,2,1)&&previous.ZapiszWalke(8,0,2),"both substitutes have tournament scores");
            }
            else
                foreach(var p in previous.PozostaleSparingi(day).Take((day-1)*5))
                    Test(previous.ZapiszSparing(p.zawodnikA,p.zawodnikB,day,p.numer,0,2,0),"prior sparring recorded");
            var oldSave=new Dictionary<string,object>{
                {"wersja",3},{"oboz",2},{"dzien",day},{"liga",previous},{"poprzednia",previous},
                {"poranekZakonczony",true},{"posilki",Enumerable.Repeat(day==1?0:3,10).ToArray()},
                {"werdyktyTreningu",Enumerable.Repeat("OLD",(int)P.Walki).ToArray()},
                {"werdyktyPrzyjete",day==6},{"zlote",2},{"dzienPrzyjety",day==3}
            };
            string raw=UnityEngine.JsonUtility.ToJson(oldSave);
            UnityEngine.PlayerPrefs.record=raw;
            var active=Plan.Liga;
            Test(Plan.Dzien==day&&Plan.PoranekZakonczony&&Plan.TablicaPrzyjeta==(day==3),"day checkpoint preserved");
            Test(active.sklad.SequenceEqual(expected)&&active.zawodnik==4&&active.partner==9,"substitute slot assignment");
            Test(Plan.Poprzednia.sklad.SequenceEqual(previous.sklad),"archives retain original identities");
            Test(Plan.ZmianaSkladu.Contains("BULDOG")&&Plan.ZmianaSkladu.Contains("GORYL"),"substitutions recorded");
            Test(UnityEngine.PlayerPrefs.GetString(Plan.KopiaPrzedZastepstwami,"")==raw,"unaltered #86 record backed up");
            Test(active.wyniki.SequenceEqual(previous.wyniki)&&active.dni.SequenceEqual(previous.dni)&&
                active.czasy.SequenceEqual(previous.czasy)&&active.sparingi.SequenceEqual(previous.sparingi)&&
                active.sparingiDrugie.SequenceEqual(previous.sparingiDrugie),"both sides of all rounds retained");
            Test(active.historia.Count==previous.historia.Count&&active.rozegrane==previous.rozegrane&&
                active.mecze.SequenceEqual(previous.mecze),"journal, tournament and pair matrix retained");
            if(day==1)Test(!Plan.WszyscyPoBiegu&&Plan.ZapiszProbe(4,P.Petla,10000),"resume after briefing");
            if(day==2)
            {
                foreach(var p in active.PozostaleSparingi(day))
                    Test(Plan.ZapiszSparing(p.zawodnikA,p.zawodnikB,day,p.numer,0,2,0),"round two playable");
                Test(Plan.DzienUkonczony,"all second bouts complete");
            }
            if(day==3)Test(Plan.DzienUkonczony&&Plan.MoznaJesc(Plan.Posilek.Kolacja),"resume after board");
            if(day==6)Test(active.terminarzTurnieju.Count==20&&active.terminarzTurnieju[1].rozegrany&&
                active.terminarzTurnieju[8].rozegrany&&Plan.Werdykt(P.Drazek).StartsWith("BULDOG\n"),"bracket intact and verdict rebuilt");
            string saved=UnityEngine.PlayerPrefs.record;Reload();
            Test(Plan.Liga.sklad.SequenceEqual(expected)&&UnityEngine.PlayerPrefs.record==saved&&
                UnityEngine.PlayerPrefs.GetString(Plan.KopiaPrzedZastepstwami,"")==raw,"reload is idempotent");
        }
    }
    static void InterruptedSet()
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        Test(!Plan.ZapiszProbeCzesciowa(P.Kettle,32),"cannot log repetitions before assembly");
        Test(Plan.ZakonczPoranek()&&Plan.Liga.zawodnik==0,"day one begins with Brax");
        for(int i=0;i<10;i++)Test(Plan.ZapiszProbe(i,P.Petla,10000+i),"morning lap");
        Test(!Plan.ZapiszProbeCzesciowa(P.Kettle,32),"breakfast still required");
        for(int i=0;i<10;i++)Test(Plan.ZjedzPosilek(i,Plan.Posilek.Sniadanie),"breakfast");
        Test(!Plan.ZapiszProbeCzesciowa(P.Petla,13)&&!Plan.ZapiszProbeCzesciowa(P.Kettle,0)
            &&!Plan.ZapiszProbeCzesciowa(P.Rower,5),"no false lap, empty attempt or early afternoon practice");
        for(int i=0;i<10;i++)for(int j=1;j<=2;j++)
            if(i!=0)Test(Plan.ZapiszProbe(i,BraxObozHarmonogram.Zadanie(i,1,j),100),"other morning tasks");
        foreach(var p in new[]{P.Wyciskanie,P.Hantle,P.Kettle,P.Sanie})
        {
            Test(Plan.ZapiszProbeCzesciowa(p,96),"complete cycles recorded");
            Reload();
            Test(!Plan.Liga.UkonczylProbe(0,p,1)&&Plan.Liga.Surowy(0,p)==96&&
                 Plan.Liga.WynikDnia(0,p,1,out var daily,out _)&&daily==96,"record survives without credit");
        }
        Test(Plan.ZajeciaWykonane==1&&!Plan.MoznaJesc(Plan.Posilek.Obiad),"interrupted kettlebell blocks group lunch");
        Test(!Plan.ZapiszProbe(0,P.Porecze,50),"no skipping preceding station");
        Test(Plan.Liga.Punkty(0,P.Kettle)==0 && Plan.Liga.Opis(0,P.Kettle)=="—","incomplete set cannot score weekly points");
        Test(Plan.Liga.MiejscaDnia(P.Kettle,1)[0]==0,"partial set is not eligible at the campfire");
        Test(Plan.ZapiszProbe(0,P.Kettle,80)&&!Plan.MoznaJesc(Plan.Posilek.Obiad),"lighter complete set still requires second station");
        Test(Plan.ZapiszProbe(0,P.Porecze,50)&&Plan.MoznaJesc(Plan.Posilek.Obiad),"both stations required before lunch");
        Test(Plan.ZapiszProbeCzesciowa(P.Kettle,120),"improve record after completion");
        Reload();
        Test(Plan.Liga.UkonczylProbe(0,P.Kettle,1)&&Plan.Liga.Surowy(0,P.Kettle)==120&&Plan.ZajeciaWykonane==3,
            "later interruption never undoes completion or grants double credit");
        for(int i=0;i<10;i++)Test(Plan.ZjedzPosilek(i,Plan.Posilek.Obiad),"lunch");
        Test(Plan.Liga.WynikDnia(0,P.Kettle,1,out var complete,out _,true)&&complete==80,"rank only the finished set after reload");
        Test(Plan.Liga.Opis(0,P.Kettle)=="80" && Plan.Liga.Surowy(0,P.Kettle)==120,"weekly standing separates finished and interrupted records");
        var ranks=new BraxLigaTabela();
        ranks.Wynik(0,P.Drazek,8,1,1850);
        ranks.Wynik(1,P.Drazek,8,1,1900);
        ranks.Wynik(1,P.Drazek,12,2,1200,ukonczono:false);
        Test(ranks.Miejsce(1,P.Drazek)==2 && ranks.LiderJednoznaczny(P.Drazek,0)==0,"unfinished pull-ups cannot win by reps or time");
        Test(ranks.Opis(1,P.Drazek)=="8 ×   "+19f.ToString("0.00")+" s","repetitions and elapsed time from the same completed entry");
        ranks.Wynik(1,P.Drazek,8,2,1800);
        Test(ranks.LiderJednoznaczny(P.Drazek,0)==1,"new completed attempt updates time tie-break");
        Test(!Plan.ZapiszProbeCzesciowa(P.Rower,5)&&!Plan.ZapiszProbe(0,P.Rower,8),"cannot bypass third station");
        Test(Plan.ZapiszProbe(0,P.Brzuszki,15),"third station unlocks fourth");
        Test(Plan.ZapiszProbeCzesciowa(P.Rower,5)&&!Plan.Liga.UkonczylProbe(0,P.Rower,1),"bike partial result");
    }
    static void PracticeWindow()
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        typeof(BraxStatystyki).GetField("d",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        var optional=new[]{P.Bieznia,P.Drazek,P.Lina,P.Skakanka,P.Uniki,P.Sprint,P.Worki};
        var early=optional.Select(p=>new Plan.ProbaTreningowa(p)).ToArray();
        Test(!default(Plan.ProbaTreningowa).Punktowana&&early.All(p=>!p.Punktowana),"unstarted trials and pre-assembly practice cannot score");
        Test(Plan.ZakonczPoranek()&&new Plan.ProbaTreningowa(P.Petla).Punktowana,"morning lap remains available");
        for(int i=0;i<10;i++)Test(Plan.ZapiszProbe(i,P.Petla,10000+i),"valid lap");
        var before=optional.Select(p=>new Plan.ProbaTreningowa(p)).ToArray();
        float energy=BraxStatystyki.Energia,strength=BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila);
        Test(!BraxStatystyki.Worek(false)&&BraxStatystyki.Energia==energy&&
             BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila)==strength,"practice bag does not consume energy or pay rewards");
        for(int i=0;i<10;i++)Test(Plan.ZjedzPosilek(i,Plan.Posilek.Sniadanie),"breakfast");
        Test(Plan.ZapiszProbe(0,P.Skakanka,11)&&Plan.ZapiszProbe(0,P.Bieznia,999)&&
             !Plan.Liga.MaWynik(0,P.Skakanka)&&!Plan.Liga.MaWynik(0,P.Bieznia),"optional short practice has no standing");
        Test(early.Concat(before).All(p=>!p.Punktowana),"an activity started too early never becomes payable");
        var now=optional.Select(p=>new Plan.ProbaTreningowa(p)).ToArray();
        Test(now.All(p=>p.Punktowana)&&!new Plan.ProbaTreningowa(P.Rower).Punktowana,"optional practice opens, afternoon task still locked");
        Test(BraxStatystyki.Worek(false)&&Math.Abs(BraxStatystyki.Energia-(energy-.6f))<.0001f&&
             BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila)>strength,"one paid bag hit");
        BraxStatystyki.ZuzyjEnergie(100);
        Test(!BraxStatystyki.Worek(true)&&BraxStatystyki.Energia==0,"empty energy cannot qualify bag contact");
        Plan.Liga.zawodnik=2;
        Test(now.All(p=>!p.Punktowana),"changing player invalidates pending credit");
        Plan.Liga.zawodnik=0;
        var save=typeof(Plan).GetField("d",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        save.GetType().GetField("dzienPrzyjety").SetValue(save,true);
        Test(now.All(p=>!p.Punktowana),"end of scoring window invalidates pending credit");
        save.GetType().GetField("dzienPrzyjety").SetValue(save,false);
        save.GetType().GetField("dzien").SetValue(save,2);
        Test(now.All(p=>!p.Punktowana),"a new day never inherits pending credit");
        save.GetType().GetField("dzien").SetValue(save,1);
        save.GetType().GetField("oboz").SetValue(save,2);
        Test(now.All(p=>!p.Punktowana),"a new camp never inherits pending credit");
        save.GetType().GetField("dzien").SetValue(save,6);
        Test(optional.All(p=>!new Plan.ProbaTreningowa(p).Punktowana),"tournament practice is not scoreable");
    }
    static void SprintPair()
    {
        UnityEngine.PlayerPrefs.records.Clear();Reload();
        Plan.Liga.zawodnik=9;Plan.Liga.partner=4;
        var track=new BraxObozTorBiegu(true,0,100,0,1.2,1);
        var sprint=new BraxObozProbaBiegowa(track,3,new[]{9,4});
        sprint.Rywal.Meta=16.47;
        Plan.Wyscig(sprint);
        Test(!sprint.Rywal.WynikZapisany&&!Plan.Liga.MaWynik(4,P.Sprint),"breakfast gate before sprint");
        Plan.ZakonczPoranek();
        for(int i=0;i<10;i++)Plan.ZapiszProbe(i,P.Petla,10000+i);
        for(int i=0;i<10;i++)Plan.ZjedzPosilek(i,Plan.Posilek.Sniadanie);
        int initial=Plan.Liga.historia.Count;
        Test(!Plan.ZapiszProbe(4,P.Sprint,1000),"unpaired NPC cannot post optional sprint");
        foreach(var other in new[]{
            new BraxObozProbaBiegowa(track,3,new[]{9,5}),
            new BraxObozProbaBiegowa(track,3,new[]{9,4},null,-1),
            new BraxObozProbaBiegowa(track,3,new[]{9,4,2})})
        {
            foreach(var b in other.Starterzy)b.Meta=10.9;
            Plan.Wyscig(other);
            Test(Plan.Liga.historia.Count==initial,"reject wrong opponent, AI-only or extra starters");
        }
        Plan.Wyscig(sprint);Plan.Wyscig(sprint);Reload();
        Test(sprint.Rywal.WynikZapisany&&Plan.Liga.Surowy(4,P.Sprint)==1647&&
            !sprint.Gracz.WynikZapisany&&!Plan.Liga.MaWynik(9,P.Sprint)&&Plan.Liga.historia.Count==initial+1,
            "only actual finisher scores once after reload");
        sprint.Gracz.Meta=17.24;
        Plan.Wyscig(sprint);Plan.Wyscig(sprint);Reload();
        Test(Plan.Liga.Surowy(9,P.Sprint)==1724&&Plan.Liga.historia.Count==initial+2&&
             Plan.Liga.historia.Skip(initial).All(w=>!w.symulacja)&&Plan.ZajeciaWykonane==1,
             "both times retained without creating extra tasks");
        var slower=new BraxObozProbaBiegowa(track,3,new[]{9,4});
        slower.Rywal.Meta=18.04;
        Plan.Wyscig(slower);Plan.Wyscig(slower);
        Test(slower.Rywal.WynikZapisany&&Plan.Liga.Surowy(4,P.Sprint)==1647&&Plan.Liga.historia.Count==initial+3,
            "slower partner attempt logged once without overwriting record");
    }
    static void Stats()
    {
        UnityEngine.PlayerPrefs.records.Clear();
        void ReloadStats()=>typeof(BraxStatystyki).GetField("d",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        UnityEngine.Time.unscaledTime=0;
        UnityEngine.PlayerPrefs.SetString(BraxStatystyki.Klucz,UnityEngine.JsonUtility.ToJson(new Dictionary<string,object>{
            {"wersja",1},{"stat",new float[]{99.875f,10,10,10}},{"energia",42f},{"zapisanoTicks",long.MaxValue}
        }));
        ReloadStats();
        const BraxStatystyki.Stat strength=BraxStatystyki.Stat.Sila;
        Test(BraxStatystyki.Energia==42&&BraxStatystyki.Wartosc(strength)==99.875f,
             "invalid wall clock cannot invalidate an otherwise readable save");
        Test(BraxStatystyki.Dodaj(strength,5f)==.125f&&BraxStatystyki.Wartosc(strength)==100,
             "reported increase limited to remaining space");
        Test(BraxStatystyki.Dodaj(strength,5f)==0,"no reward claimed at cap");
        Test(BraxStatystyki.Dodaj(strength,-5f)==0&&BraxStatystyki.Wartosc(strength)==100,
             "negative award cannot reduce progress");
        const BraxStatystyki.Stat technique=BraxStatystyki.Stat.Technika;
        float before=BraxStatystyki.Wartosc(technique),gain=BraxStatystyki.Dodaj(technique,3f);
        Test(gain>0&&gain<3f&&gain==BraxStatystyki.Wartosc(technique)-before,"uncapped gain matches display");
        BraxStatystyki.ZuzyjEnergie(12);
        UnityEngine.Time.unscaledTime=60;
        Test(BraxStatystyki.Energia==36,"one minute recovers six points");
        BraxStatystyki.Sen();ReloadStats();
        Test(BraxStatystyki.Energia==100&&BraxStatystyki.Wartosc(strength)==100,
             "sleep restores energy without losing the attribute cap on reload");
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
        Board();TournamentLeaders();Migration();Replacements();InterruptedSet();SprintPair();PracticeWindow();Stats();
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
        void Bout(int day,int sideA,int sideB,int ra,int rb)
        {
            t.historia.Add(new BraxLigaTabela.Wpis{proba=P.Walki,dzien=day,zawodnik=sideA,partner=sideB,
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
