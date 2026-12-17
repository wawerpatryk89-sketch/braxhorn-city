// Behavior checks for the actual persisted plan and tournament classes.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using P = BraxLigaTabela.Proba;
using Plan = BraxObozPlan;
using Meal = BraxObozPlan.Posilek;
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
    static class Debug
    {
        public static List<string> expected;
        public static void LogWarning(string text)
        {
            if(expected==null)throw new Exception(text);
            expected.Add(text);
        }
    }
    static class JsonUtility
    {
        static JsonSerializerOptions options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        public static T FromJson<T>(string json)
        {
            try{return JsonSerializer.Deserialize<T>(json,options);}
            catch(JsonException ex){throw new ArgumentException("Invalid JSON",ex);}
        }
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
static class CampScheduleSimulation
{
    static int checks;
    static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception(why); }
    static void Reload() => typeof(Plan).GetField("d", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
    static void New(int player = 0)
    {
        UnityEngine.PlayerPrefs.records.Clear(); Reload();
        var tabela = Plan.Liga; tabela.zawodnik = player; tabela.partner = (player + 1) % 10;
    }
    static void Calendar()
    {
        var allowed = new HashSet<P> { P.Kettle, P.Porecze, P.Brzuszki, P.Rower, P.Fale, P.Stopien, P.Rozgrzewka };
        for (int who = 0; who < 10; who++)
        {
            var opponents = new List<int>();
            for (int day = 1; day <= 5; day++)
            {
                var tasks = BraxObozHarmonogram.Zadania(who, day);
                Check(tasks.Length == 5 && tasks.Distinct().Count() == 5 && tasks[0] == P.Petla, "five distinct tasks with a daily lap");
                Check(tasks.Skip(1).All(allowed.Contains), "every rotating task has a physical NPC controller");
                if (day > 1) Check(!tasks.Skip(1).OrderBy(x => x).SequenceEqual(BraxObozHarmonogram.Zadania(who, day - 1).Skip(1).OrderBy(x => x)), "daily task rotation");
                int a = BraxObozHarmonogram.PartnerSparingu(who, day, 0), b = BraxObozHarmonogram.PartnerSparingu(who, day, 1);
                Check(a != who && b != who && a != b, "two different daily opponents");
                Check(BraxObozHarmonogram.PartnerSparingu(a, day, 0) == who && BraxObozHarmonogram.PartnerSparingu(b, day, 1) == who, "symmetric pairing");
                opponents.Add(a); opponents.Add(b);
            }
            Check(opponents.Count == 10 && opponents.Distinct().Count() == 9 && opponents.GroupBy(x => x).Count(g => g.Count() == 2) == 1, "nine opponents and exactly one rematch");
        }
        var previousLanes = new Dictionary<int, int>();
        for (int day = 1; day <= 7; day++)
        {
            var all = new List<BraxObozHarmonogram.StartBiegu>();
            for (int heat = 0; heat < 3; heat++)
            {
                var run = BraxObozHarmonogram.SeriaBiegu(day, heat); all.AddRange(run);
                Check(run.Length == (heat == 2 ? 2 : 4), "4 + 4 + 2 starters, no phantom lane occupant");
                Check(run.Select(x => x.pas).Distinct().Count() == run.Length && run.All(x => x.pas >= 0 && x.pas < 4), "distinct valid lanes");
            }
            Check(all.Select(x => x.uczestnik).OrderBy(x => x).SequenceEqual(Enumerable.Range(0, 10)), "every athlete runs exactly once daily");
            for(int who=0;who<10;who++)
            {
                var roles=Enumerable.Range(0,3).Select(h=>BraxObozHarmonogram.Rola(day,h,who)).ToArray();
                Check(roles.Distinct().Count()==3&&!roles.Contains(BraxObozHarmonogram.RolaSerii.Brak),"three actual roles, no idle athlete");
                for(int h=0;h<3;h++)
                {
                    bool runs=BraxObozHarmonogram.SeriaBiegu(day,h).Any(x=>x.uczestnik==who);
                    Check(runs==(roles[h]==BraxObozHarmonogram.RolaSerii.Tor),"exact roster on track");
                    bool upNext=BraxObozHarmonogram.SeriaBiegu(day,(h+1)%3).Any(x=>x.uczestnik==who);
                    Check(upNext==(roles[h]==BraxObozHarmonogram.RolaSerii.Nogi),"second group warms up before running");
                }
            }
            foreach (var run in all)
            {
                if (previousLanes.TryGetValue(run.uczestnik, out int lane)) Check(lane != run.pas, "athlete changes lanes each day");
                previousLanes[run.uczestnik] = run.pas;
            }
        }
    }
    static void Eat(Meal meal)
    {
        for (int who = 0; who < 10; who++)
        {
            Check(Plan.ZjedzPosilek(who, meal), "actual completed meal accepted");
            Check(!Plan.ZjedzPosilek(who, meal), "meal is idempotent");
            if (who < 9) Check(!Plan.WszyscyPoPosilku(meal), "missing athlete blocks group meal checkpoint");
        }
        Reload(); Check(Plan.WszyscyPoPosilku(meal), "meal survives reload");
    }
    static void Morning()
    {
        Check(!Plan.PoranekZakonczony && !Plan.ZapiszProbe(0, P.Petla, 10000), "sleep checkpoint blocks tasks");
        Check(!Plan.ZjedzPosilek(0, Meal.Sniadanie), "no breakfast before lap");
        Check(Plan.ZakonczPoranek() && !Plan.ZakonczPoranek(), "assembly completed exactly once");
        Reload(); Check(Plan.PoranekZakonczony, "assembly persisted");
        for (int who = 0; who < 10; who++)
        {
            Check(Plan.ZapiszProbe(who, P.Petla, 10000 + who), "measured daily lap accepted");
            if (who < 9) Check(!Plan.MoznaJesc(Meal.Sniadanie), "all ten laps required");
        }
        int first = Plan.Liga.historia.Count;
        Check(!Plan.ZapiszProbe(Plan.Liga.zawodnik, P.Petla, 9000, 0, true), "never fabricate player lap");
        Check(Plan.Liga.historia.Count == first, "rejected measurement leaves history intact");
        int player = Plan.Liga.zawodnik;
        if (!Plan.DzienTurniejowy) Check(!Plan.MoznaWykonacProbe(player, Plan.Zadania(player)[1]), "breakfast before first tasks");
        Check(Plan.ZadanieDoPrzypomnienia(player)==-1,"coach waits for breakfast");
        Eat(Meal.Sniadanie);
        if(Plan.DzienTurniejowy)Check(Plan.ZadanieDoPrzypomnienia(player)==-1,"no station reminders during tournament");
    }
    static void InterruptedHeats()
    {
        New(); Plan.ZakonczPoranek();
        for(int heat=0;heat<3;heat++)
        foreach(var runner in Plan.SeriaBiegu(heat))
        {
            Reload();
            Check(Plan.PierwszaNiepelnaSeria()==heat,"resume only missing heat");
            Check(Plan.ZapiszProbe(runner.uczestnik,P.Petla,10000),"finish restored heat");
        }
        Reload();
        Check(Plan.PierwszaNiepelnaSeria()==-1 && Plan.MoznaJesc(Meal.Sniadanie),"no extra heat after ten finishes");
    }
    static void TaskBlock(int first, int last)
    {
        for (int who = 0; who < 10; who++) for (int index = first; index <= last; index++)
        {
            var p = Plan.Zadania(who)[index];
            Check(Plan.ZadanieDoPrzypomnienia(who)==index,"coach follows this athlete's first unfinished station");
            Check(Plan.ZajeciaWymagane==5 && Plan.Liga.IndeksZadania(who,Plan.Dzien,p)==index,"journal and current schedule agree");
            if (who != Plan.Liga.zawodnik)
                Check(p == BraxObozHarmonogram.Zadanie(who, Plan.Dzien, index), "NPC only gets a supported controller");
            if (index < 4) Check(!Plan.MoznaWykonacProbe(who,Plan.Zadania(who)[index+1]), "no skipping the current task");
            if (p == P.Drazek || p == P.Skakanka || p == P.Bieznia)
            {
                Check(p == P.Drazek ? Plan.ZapiszProbeCzesciowa(p, 1, 230) :
                    Plan.ZapiszProbe(who,p,p == P.Bieznia ? 999 : 11), "partial result recorded");
                Reload();
                Check(Plan.ZadaniaWykonane(who)==index && !Plan.Liga.UkonczylProbe(who,p,Plan.Dzien) &&
                    Plan.Liga.MiejscaDnia(p,Plan.Dzien)[who]==0 && Plan.Liga.historia.Last().nieukonczona,
                    "partial attempt persists without advancement or daily rank");
            }
            Check(Plan.ZapiszProbe(who, p, p==P.Bieznia ? 1000 : p==P.Skakanka ? 12 : p==P.Drazek ? 8 : 100,
                p==P.Drazek ? 1800 : 0) && Plan.ZadaniaWykonane(who)==index+1, "completed physical task accepted");
        }
    }
    static void Training()
    {
        TaskBlock(1, 2);
        Check(!Plan.MoznaSparowac, "first two tasks do not unlock sparring");
        Check(!Plan.MoznaWykonacProbe(Plan.Liga.zawodnik, Plan.Zadania(Plan.Liga.zawodnik)[3]), "lunch before second tasks");
        Check(Plan.ZadanieDoPrzypomnienia(Plan.Liga.zawodnik)==-1,"coach waits for lunch");
        Eat(Meal.Obiad); TaskBlock(3, 4);
        Check(Plan.ZadanieDoPrzypomnienia(Plan.Liga.zawodnik)==-1,"coach stops after fifth task");
        Check(Plan.WszyscyZadaniaWykonane && Plan.MoznaSparowac, "all ten complete five tasks before any sparring");
        var pairs = Plan.Liga.PozostaleSparingi(Plan.Dzien);
        Check(pairs.Count == 10, "ten daily bouts");
        int previous = Plan.Liga.historia.Count(w => w.proba == P.Sparing);
        var first = pairs.First(p => p.zawodnikA == Plan.Liga.zawodnik || p.zawodnikB == Plan.Liga.zawodnik);
        Check(Plan.ZapiszSparing(first.zawodnikA, first.zawodnikB, Plan.Dzien, first.numer, 0, 2, 0), "first actual sparring");
        Check(Plan.Liga.historia.Count(w => w.proba == P.Sparing) == previous + 1, "player result does not invent any NPC bouts");
        foreach (var p in Plan.Liga.PozostaleSparingi(Plan.Dzien))
        {
            Check(Plan.ZapiszSparing(p.zawodnikA, p.zawodnikB, Plan.Dzien, p.numer, 0, 2, 0), "scheduled bout accepted");
            Check(!Plan.ZapiszSparing(p.zawodnikA, p.zawodnikB, Plan.Dzien, p.numer, 0, 2, 0), "bout cannot score twice");
        }
        Check(Enumerable.Range(0, 10).All(i => Plan.Liga.SparingiDzis(i, Plan.Dzien) == 2), "every athlete completed both sparrings");
    }
    static void TournamentBlock(int block, int mode)
    {
        int stage = Plan.Dzien == 6 ? block + 1 : block + 3;
        foreach (var m in Plan.Liga.PozostaleWalki(Plan.Dzien).Where(m => m.etap == stage).ToArray())
        {
            bool a = mode == 0 ? m.zawodnikA < m.zawodnikB : m.zawodnikA > m.zawodnikB;
            if (!Plan.Liga.KazdyZKazdym && Plan.Dzien == 7) Check(!Plan.ZapiszWalke(m.id, 1, 1), "playoff draws need a real deciding round");
            Check(Plan.ZapiszWalke(m.id, a ? 2 : 0, a ? 0 : 2), "one real tournament match accepted");
            Check(!Plan.ZapiszWalke(m.id, a ? 2 : 0, a ? 0 : 2), "tournament result idempotent");
        }
        Check(Plan.Liga.BlokTurniejuZakonczony(Plan.Dzien, block), "entire tournament block complete");
    }
    static void Evening()
    {
        int day = Plan.Dzien;
        Check(Plan.DzienUkonczony && Plan.TablicaCzeka, "all activities complete; board pending");
        Plan.Sen(); Check(Plan.Dzien == day, "cannot skip board");
        Check(!Plan.ZakonczOgnisko(), "cannot skip board and dinner");
        Check(Plan.ZatwierdzDzien() && !Plan.ZatwierdzDzien(), "day board accepted once");
        Reload(); Check(Plan.TablicaPrzyjeta, "board acknowledgement persisted");
        Plan.Sen(); Check(Plan.Dzien == day && !Plan.OgniskoCzeka, "cannot skip dinner");
        Eat(Meal.Kolacja);
        Plan.Sen(); Check(Plan.Dzien == day && Plan.OgniskoCzeka, "cannot skip actual trainer speech");
        Check(Plan.ZakonczOgnisko() && !Plan.ZakonczOgnisko(), "speech completion once");
        Reload(); Check(Plan.OgniskoZakonczone, "evening speech persisted");
        Plan.Sen(); Reload();
        Check(Plan.Dzien == (day == 7 ? 1 : day + 1) && !Plan.PoranekZakonczony && !Plan.OgniskoZakonczone && !Plan.TablicaPrzyjeta, "sleep starts new 05:00 checkpoint");
        Check(!Plan.WszyscyPoPosilku(Meal.Sniadanie), "next day has its own meals");
    }
    static void Week(int player, int mode)
    {
        New(player);
        var weekly = new HashSet<P>();
        for (int day = 1; day <= 7; day++)
        {
            Check(Plan.Dzien == day, "calendar order"); Morning();
            var tasks = Plan.Zadania(player);
            Check(tasks[0]==P.Petla && tasks.Distinct().Count()==(day<6?5:1), "selected athlete has a distinct set");
            weekly.UnionWith(tasks);
            if (day < 6) Training();
            else
            {
                Check(!Plan.WerdyktyCzekaja, "day five board already accepted the training verdicts");
                TournamentBlock(0, mode);
                var pending = Plan.Liga.PozostaleWalki(day).First(m => m.etap == (day == 6 ? 2 : 4));
                Check(!Plan.ZapiszWalke(pending.id, 2, 0), "lunch gate applies to tournament too");
                Eat(Meal.Obiad); TournamentBlock(1, mode);
                Check(Plan.Liga.KazdyZKazdym && Plan.Liga.rozegrane==(day==6?5:9),"five bouts then four");
                if (day == 6)
                {
                    Check(!Plan.TurniejRozegrany && Plan.Liga.PozostaleWalki(7).Count==20,"no premature medal");
                    for(int i=0;i<10;i++)Check(Plan.Liga.historia.Count(w=>w.dzien==6&&w.proba==P.Walki&&(w.zawodnik==i||w.partner==i))==5,"each athlete fights five times");
                }
                else
                {
                    var bouts=Plan.Liga.historia.Where(w=>w.proba==P.Walki).ToList();
                    Check(bouts.Count==45 && bouts.Select(w=>(Math.Min(w.zawodnik,w.partner),Math.Max(w.zawodnik,w.partner))).Distinct().Count()==45,"exactly one meeting per unordered pair");
                    Check(Plan.TurniejRozegrany && Plan.Liga.TurniejZakonczony && bouts.All(w=>!w.symulacja),"all real callbacks");
                    for(int i=0;i<10;i++)Check(Plan.Liga.miejscaTurnieju[i]==(mode==0?i+1:10-i),"actual standings");
                    Check(Plan.WynikTurnieju==Plan.Liga.Miejsce(player,P.Walki),"correct player medal");
                }
            }
            Evening();
        }
        Check(Plan.Oboz == 2 && Plan.Liga.KazdyZKazdym && Plan.Liga.zawodnik == player && Plan.Poprzednia.TurniejZakonczony, "archive and selected athlete survive the next camp");
        Check(Plan.Poprzednia.historia.Count(w => w.proba == P.Sparing) == 50, "fifty sparrings over the camp");
        Check(new[]{P.Tarcze,P.Bieznia,P.Skakanka,P.Lina,P.Drazek,P.Uniki,P.Wyciskanie,P.Rower,P.Porecze}.All(weekly.Contains),
            "required equipment for every selectable athlete");
        Check(Plan.Liga.stacjeGraczaOdDnia==1, "new camp retains the full schedule");
    }
    static void ResumeGroups(int player,int mode)
    {
        New(player);
        var old=Plan.Liga;
        old.formatTurnieju=2;
        old.PrzygotujTurniej();
        var fields=new Dictionary<string,object>{{"wersja",3},{"dzien",6},{"liga",old},{"werdyktyPrzyjete",true}};
        UnityEngine.PlayerPrefs.record=JsonSerializer.Serialize(fields,new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true});
        Reload();
        for(int day=6;day<=7;day++)
        {
            Morning();
            Check(Plan.Liga.formatTurnieju==2,"historical draw stays intact");
            TournamentBlock(0,mode);Eat(Meal.Obiad);TournamentBlock(1,mode);
            {
                if (day == 6)
                {
                    Check(Plan.Liga.GrupyZakonczone && !Plan.TurniejRozegrany, "group stage is not whole tournament");
                    for (int who = 0; who < 10; who++) Check(Plan.Liga.historia.Count(w => w.proba == P.Walki && w.dzien == 6 && (w.zawodnik == who || w.partner == who)) == 4, "four group bouts per athlete");
                }
                else
                {
                    Check(Plan.TurniejRozegrany && Plan.Liga.TurniejZakonczony, "all placement bouts finished");
                    Check(Plan.Liga.miejscaTurnieju.OrderBy(x => x).SequenceEqual(Enumerable.Range(1, 10)), "unique complete places one through ten");
                    Check(Plan.Liga.historia.Count(w => w.proba == P.Walki) == 27, "twenty group and seven final-day bouts");
                    Check(Plan.Liga.historia.Where(w => w.proba == P.Walki || w.proba == P.Sparing).All(w => !w.symulacja), "real callbacks remain labelled real");
                    Check(Plan.WynikTurnieju == Plan.Liga.Miejsce(player, P.Walki), "medal rank matches actual playoff place");
                }
            }
            Evening();
        }
        Check(Plan.Oboz == 2 && Plan.Liga.zawodnik == player && Plan.Poprzednia.TurniejZakonczony, "archive and selected athlete survive the next camp");
        Check(Plan.Liga.KazdyZKazdym,"new season switches after group archive");
    }
    static void DrawnLeague()
    {
        New(); var league=Plan.Liga;
        Check(!league.ZapiszWalke(25,2,0),"day seven cannot open ahead of day six");
        foreach(int day in new[]{6,7})
        foreach(var m in league.PozostaleWalki(day))
            Check(league.ZapiszWalke(m.id,1,1),"legal draw");
        Check(league.TurniejZakonczony && league.miejscaTurnieju.SequenceEqual(Enumerable.Range(1,10)),"all drawn seed order");
        Check(league.remisy.All(r=>r==9) && Enumerable.Range(0,10).All(i=>league.Surowy(i,P.Walki)==9),"draws score one point each");
    }
    static void Migration()
    {
        New(); var previous = new BraxLigaTabela { edycja = 4, zawodnik = 3, partner = 2 };
        previous.Wynik(3, P.Kettle, 140, 2);
        previous.wyniki[(int)P.Worki * 10 + 3] = 25; previous.dni[(int)P.Worki * 10 + 3] = 1 << 2;
        var fields = new Dictionary<string, object> { { "wersja", 2 }, { "oboz", 4 }, { "dzien", 3 }, { "liga", previous }, { "zlote", 2 }, { "worek", 17 } };
        string raw = JsonSerializer.Serialize(fields, new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true });
        UnityEngine.PlayerPrefs.record = raw; Reload();
        Check(Plan.Liga.zawodnik == 3 && Plan.Liga.Surowy(3, P.Kettle) == 140 && Plan.Zlote == 2 && Plan.Dzien == 3, "old measured results, identity, medals and day retained");
        Check(UnityEngine.PlayerPrefs.GetString("braxhorn_oboz_plan_przed_rytmem_0500_20261213", "") == raw, "original save preserved before migration");
        Check(!Plan.PoranekZakonczony && !Plan.TablicaPrzyjeta && !Plan.OgniskoZakonczone, "migration does not fabricate unseen daily checkpoints");
        Check(!Plan.Liga.UkonczylProbe(3, P.Worki, 3) && Plan.Liga.Surowy(3, P.Worki) == 25, "partial old hit counter retains score without fabricating a completed task");
        Plan.ZakonczPoranek(); Reload(); Check(Plan.PoranekZakonczony && Plan.Liga.Surowy(3, P.Kettle) == 140, "resume does not wipe earlier work");
        Check(Plan.Zadania(3).SequenceEqual(BraxObozHarmonogram.Zadania(3,3)), "old day keeps assignments");
        for (int i=0;i<10;i++) Check(Plan.ZapiszProbe(i,P.Petla,10500+i),"legacy lap");
        Eat(Meal.Sniadanie); Training(); Evening();
        Check(Plan.Liga.stacjeGraczaOdDnia==4 && Plan.Zadania(3).Contains(P.Wyciskanie) &&
            Plan.Liga.ZadaniaDnia(3,3).SequenceEqual(BraxObozHarmonogram.Zadania(3,3)), "switch at dawn without rewriting past days");
        New(); previous = new BraxLigaTabela { formatTurnieju = 1 };
        foreach (var m in previous.PozostaleWalki(6).Take(5).ToArray())
            Check(previous.ZapiszWalke(m.id, 2, 0, m.zawodnikA != previous.zawodnik && m.zawodnikB != previous.zawodnik), "legacy tournament fixture");
        previous.terminarzTurnieju.Clear();
        fields = new Dictionary<string, object> { { "wersja", 2 }, { "dzien", 6 }, { "liga", previous } };
        UnityEngine.PlayerPrefs.record = JsonSerializer.Serialize(fields, new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true }); Reload();
        Check(Plan.Liga.formatTurnieju == 1 && Plan.Liga.rozegrane == 1 && Plan.Liga.historia.Count(w => w.proba == P.Walki) == 5, "already started old tournament is not rewritten or deleted");
    }
    static void DrawnGroupsAndPartialAttempts()
    {
        var league = new BraxLigaTabela();
        foreach (var m in league.PozostaleWalki(6).ToArray()) Check(league.ZapiszWalke(m.id, 1, 1), "group draw accepted without fake tiebreak score");
        Check(league.KolejnoscGrupy(0).SequenceEqual(new[] { 0, 2, 4, 6, 8 }) && league.KolejnoscGrupy(1).SequenceEqual(new[] { 1, 3, 5, 7, 9 }), "fully drawn groups use disclosed seed tie-break");
        foreach (var m in league.PozostaleWalki(7).Where(m => m.etap == 3).ToArray()) Check(league.ZapiszWalke(m.id, 0, 2), "actual playoff upset");
        foreach (var m in league.PozostaleWalki(7).Where(m => m.etap == 4).ToArray()) Check(league.ZapiszWalke(m.id, 0, 2), "actual placement upset");
        Check(league.TurniejZakonczony && league.miejscaTurnieju.OrderBy(x => x).SequenceEqual(Enumerable.Range(1, 10)), "drawn groups still produce complete unique final places");
        New(3); Morning();
        Plan.Worek(false, false);
        Check(Plan.Liga.Surowy(3, P.Worki) == 1 && Plan.Liga.Miejsce(3, P.Worki) == 0 &&
              Plan.Liga.Punkty(3, P.Worki) == 0 && Plan.Liga.LiderJednoznaczny(P.Worki, 0) == -1,
              "one bag hit keeps progress but cannot win the week");
        for (int i = 1; i < 29; i++) Plan.Worek(true, true);
        for (int i = 0; i < 14; i++) Plan.Nyxa(true, i < 5);
        Check(Plan.Liga.Surowy(3, P.Technika) > 0 && !Plan.Liga.MaWynik(3, P.Technika) &&
              Plan.Liga.Punkty(3, P.Technika) == 0, "one attack short cannot win technique");
        Check(!Plan.Liga.UkonczylProbe(3, P.Worki, 1), "partial bag counters cannot complete daily task");
        Plan.ZapiszTeraz(); Reload();
        Check(!Plan.Liga.UkonczylProbe(3, P.Worki, 1), "partial bag remains partial across reload");
        Plan.Worek(true, true);
        Check(Plan.Liga.UkonczylProbe(3, P.Worki, 1), "last required hit completes bag task");
        Check(!Plan.Liga.MaWynik(3, P.Technika) && Plan.Liga.Punkty(3, P.Worki) == 10,
              "reload preserves earned points and incomplete technique");
        Plan.Nyxa(true, false);
        foreach (var p in new[] { P.Worki, P.Technika })
        {
            Check(Plan.Liga.UkonczylProbe(3, p, 1) && Plan.Liga.MiejscaDnia(p, 1)[3] == 1 &&
                  Plan.Liga.Miejsce(3, p) == 1 && Plan.Liga.Punkty(3, p) == 10, "only a finished attempt ranks");
            Plan.Liga.Wynik(3, p, 1, 2);
            Check(Plan.Liga.Punkty(3, p) == 10 && Plan.Liga.MiejscaDnia(p, 2)[3] == 0,
                  "partial next day preserves completed record without new daily rank");
        }
        Check(Plan.Liga.historia.Count(w => w.proba == P.Worki && w.zawodnik == 3 && w.dzien == 1) == 1, "one completion journal entry");
    }
    static void Recovery()
    {
        New(4);Check(Plan.ZakonczPoranek(),"first checkpoint");
        Check(Plan.ZapiszProbe(1,P.Petla,9200),"second checkpoint");
        Check(Plan.ZapiszProbe(2,P.Petla,9300),"third checkpoint");
        Plan.ZapiszTeraz();Plan.ZapiszTeraz();
        UnityEngine.Debug.expected=new List<string>();
        UnityEngine.PlayerPrefs.record="{broken";Reload();
        Check(Plan.Liga.zawodnik==4 && Plan.PoranekZakonczony && Plan.Liga.UkonczylProbe(1,P.Petla,1) &&
              !Plan.Liga.UkonczylProbe(2,P.Petla,1),"restore last intact checkpoint after truncated JSON");
        Check(UnityEngine.Debug.expected.Count==2,"parse failure and recovery disclosed");
        UnityEngine.Debug.expected.Clear();Reload();
        Check(Plan.PoranekZakonczony&&UnityEngine.Debug.expected.Count==0,"repaired save survives restart");
        string future="{\"wersja\":4,\"dzien\":5}";
        UnityEngine.PlayerPrefs.record=future;Reload();_ = Plan.Liga;Plan.ZapiszTeraz();
        Check(UnityEngine.PlayerPrefs.record==future&&UnityEngine.Debug.expected.Count==1,"do not overwrite newer formats with an old checkpoint");
        New();UnityEngine.PlayerPrefs.record="{";Reload();_ = Plan.Liga;Plan.ZapiszTeraz();
        Check(UnityEngine.PlayerPrefs.record=="{","never replace unreadable only copy on pause");
        UnityEngine.Debug.expected=null;
    }
    static void Main()
    {
        Calendar(); InterruptedHeats(); Recovery(); Migration(); DrawnGroupsAndPartialAttempts();
        for (int player = 0; player < 10; player++) { Week(player, player % 2); ResumeGroups(player,player%2); }
        DrawnLeague();
        Console.WriteLine("CampScheduleSimulation: " + checks + " behavior checks passed");
    }
}
