// Additional behavioral checks on the actual character catalogue, dialogue
// queue and guard interaction. Engine/ray visibility is a controlled boundary.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using S=BraxObozCharaktery.Sytuacja;

namespace UnityEngine
{
    public partial struct Vector3
    {public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
    public static partial class Mathf {public static float Abs(float x)=>Math.Abs(x);}
    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public static bool blocked;
        public static bool Linecast(Vector3 a,Vector3 b,int mask,QueryTriggerInteraction trigger)=>blocked;
    }
}
public sealed partial class BraxGymPlayer {public bool ProwadzonyPrzezLige;}
public sealed partial class BraxLigaTabela {public int partner=1;}
public sealed partial class BraxObozLiga {public BraxObozRozmowy Rozmowy {get;internal set;}}
public sealed class BraxObozTrener : MonoBehaviour {public BraxObozRozmowy rozmowy;}
public interface IBraxInterakcja {string Kontekst(Vector3 p);bool Wykonaj(Vector3 p);}
public static class BraxInterakcje
{
    public static readonly HashSet<IBraxInterakcja> registered=new HashSet<IBraxInterakcja>();
    public static void Dodaj(IBraxInterakcja x)=>registered.Add(x);
    public static void Usun(IBraxInterakcja x)=>registered.Remove(x);
}
public static class BraxMinigra {public static bool Trwa;}
public static class BraxObozInstrukcja {public static bool Trwa;}
public static class BraxObozTablica {public static bool Otwarta;}
public static class BraxObozPuchar {public static bool Otwarty;}

static partial class DialogueSimulation
{
    static List<(int speaker,bool coach,string text)> Lines(Context c)
    {
        var result=new List<(int,bool,string)>();string previous="";int frames=0;
        while(c.conversation.Trwa&&frames++<6000)
        {
            Tick(c);
            var line=c.conversation.Napis;
            if(line.Length>0&&line!=previous)
                result.Add((c.conversation.MowiZawodnik,c.conversation.MowiTrener,line));
            previous=line;
        }
        Test(!c.conversation.Trwa,"bounded production queue drains");Tick(c);return result;
    }
    static void CharacterChecks()
    {
        var ids=BraxLigaTabela.Id.Concat(new[]{"TRENER","KUCHARKA","ochrona_56f0f236","ochrona_1c96d333"}).ToArray();
        var stable=ids.Select(BraxObozCharaktery.Dla).ToArray();
        Test(stable.Length==14&&stable.Select(p=>p.Id).Distinct().Count()==14,"ten identities and four existing staff, no alias");
        Test(!BraxObozCharaktery.Sprobuj("BOSS",out _)&&!BraxObozCharaktery.Sprobuj("LEKARZ",out _)&&
            !BraxObozCharaktery.Sprobuj(null,out _),"absent characters never receive an invented profile");
        bool rejected=false;try{BraxObozCharaktery.Dla("unknown");}catch(ArgumentException){rejected=true;}
        Test(rejected,"strict lookup exposes unknown identity");
        foreach(S situation in Enum.GetValues(typeof(S)))
        {
            var distinct=new HashSet<string>();
            foreach(var p in stable)
            {
                string text=p.Powiedz(situation,"NYXA");
                Test(!string.IsNullOrWhiteSpace(text)&&!text.Contains("{rywal}"),p.Id+" has resolved text for "+situation);
                distinct.Add(text);
            }
            Test(distinct.Count==14,"all fourteen texts differ in "+situation);
        }
        var ai=new HashSet<string>();
        for(int i=0;i<10;i++)
        {
            var p=stable[i];
            Test(p.TempoPodejscia>0&&p.ProgUniku>0&&p.ProgGardy>p.ProgUniku&&p.ProgGardy<1&&
                p.SzansaRzutu>0&&p.SzansaRzutu<1&&p.SzansaMocnegoCiosu>0&&p.SzansaMocnegoCiosu<1,"valid AI thresholds "+p.Id);
            Test(Math.Abs(p.OpoznienieAtaku(false)-p.OpoznienieAtaku(true)-.12f)<.00001f,"tournament context changes attack cadence "+p.Id);
            ai.Add(p.TempoPodejscia.ToString("R")+"/"+p.ProgGardy.ToString("R")+"/"+p.OpoznienieAtaku(true).ToString("R"));
            for(int player=0;player<10;player++)for(int partner=0;partner<10;partner++)if(partner!=player)
            {
                BraxObozPlan.Liga.zawodnik=player;BraxObozPlan.Liga.partner=partner;
                Test(ReferenceEquals(stable[i],BraxObozCharaktery.Dla(i)),"profile independent of player/partner role "+i);
            }
        }
        Test(ai.Count==10,"all ten production AI parameter combinations differ");
        var pit=BraxObozCharaktery.Dla("PITBULL");var boxer=BraxObozCharaktery.Dla("BOKSER");
        Test(pit.TempoPodejscia>boxer.TempoPodejscia&&pit.OpoznienieAtaku(true)<boxer.OpoznienieAtaku(true)&&
            pit.PreferujeUnik&&!boxer.PreferujeUnik&&pit.LubiCombo&&!boxer.LubiCombo,"provocateur and controlled professional make different tactical choices");

        var c=Create();Drain(c);Test(c.league.Rozmowy==c.conversation,"explicit league binding");
        c.conversation.Pobudka(c.trainer,c.league,c.player);
        var wake=Lines(c);
        Test(wake.Count(x=>x.speaker>=0)==10,"wake-up actually invokes every athlete profile");
        Test(wake.Any(x=>x.coach&&x.text.Contains("Piąta. Wstawać.")),"coach's own wake-up text follows existing voices");
        int voices=AudioSource.starts.Count;c.conversation.Pobudka(c.trainer,c.league,c.player);Tick(c,3);
        c.conversation.RozpocznijZbiorke(c.trainer,c.league,c.player);
        var brief=Lines(c);
        Test(brief.Count(x=>x.speaker>=0)==0,"assembly cancels unfinished wake-up replies without blocking movement");
        for(int player=0;player<10;player++)
        {
            BraxObozPlan.Liga.zawodnik=player;BraxObozPlan.Liga.partner=(player+1)%10;
            foreach(int day in new[]{1,6,7})
            {
                BraxObozPlan.Dzien=day;c.conversation.Przydzial(player,day<6?"PIĘĆ ZADAŃ":"TURNIEJ");
                var lines=Lines(c);var situation=day<6?S.Przydzial:S.PrzydzialTurnieju;
                Test(lines.Any(x=>x.speaker==player&&x.text.EndsWith(stable[player].Powiedz(situation,""))),"selected player keeps contextual briefing "+player+" day "+day);
            }
        }
        BraxObozPlan.Dzien=1;int oldVoices=AudioSource.starts.Count;
        for(int a=0;a<10;a++)
        {
            int b=(a+1)%10;BraxObozPlan.Liga.zawodnik=a;BraxObozPlan.Liga.partner=b;
            Test(c.conversation.PrzedWalka(a,b),"actual pre-bout pair accepted");
            var before=Lines(c);Test(before.Count==2&&before[0].speaker==a&&before[1].speaker==b,"pre-bout line belongs to each real identity");
            foreach(int winner in new[]{-1,0,1})
            {
                Test(c.conversation.WynikWalki(a,b,winner),"actual result accepted");var result=Lines(c);
                S sa=winner<0?S.Remis:winner==0?S.Wygrana:S.Porazka;
                S sb=winner<0?S.Remis:winner==1?S.Wygrana:S.Porazka;
                Test(result.Count==2&&result[0].speaker==a&&result[0].text.EndsWith(stable[a].Powiedz(sa,BraxLigaTabela.Imiona[b]))&&
                    result[1].speaker==b&&result[1].text.EndsWith(stable[b].Powiedz(sb,BraxLigaTabela.Imiona[a])),"winner/loser/draw context is correct for selected player "+a);
            }
        }
        Test(AudioSource.starts.Count==oldVoices,"new pre-bout and result texts never claim audio");
        Test(!c.conversation.WynikWalki(0,1,2)&&!c.conversation.WynikWalki(0,0,0),"invalid result/pair rejected");
        c.league.actors[0].position=new Vector3(100,0,0);c.league.actors[1].position=new Vector3(102,0,0);
        Test(c.conversation.Rozmowa(2,3),"nearby conversation before a distant fight result");
        Test(!c.conversation.WynikWalki(0,1,0),"distant fights do not flood dialogue");
        Test(c.conversation.Trwa,"distant fight preserves nearby conversation");Lines(c);
        c=Create();Drain(c);
        Test(c.conversation.Rozmowa(0,1),"ambient conversation starts");
        Test(c.conversation.PrzedWalka(0,1),"battle replaces ambient banter");BraxObozWalka.Trwa=true;
        Test(Lines(c).Count==2,"battle text does not inherit ambient fight cancellation");BraxObozWalka.Trwa=false;

        foreach(string staff in ids.Skip(10))
        {
            var actor=staff=="TRENER"?c.trainer:new GameObject(staff).transform;
            foreach(var situation in new[]{S.Powitanie,S.Podanie,S.Sprzatanie})
            {
                int player=7;BraxObozPlan.Liga.zawodnik=player;int count=AudioSource.starts.Count;
                Test(c.conversation.Personel(staff,actor,situation,player),"present staff accepts actual event");
                var text=Lines(c);Test(text.Count==2&&text[0].text.StartsWith(BraxObozCharaktery.Nazwa(staff)+": ")&&
                    text[1].speaker==player,"staff speaks as own identity and selected athlete replies");
                Test(text[0].coach==(staff=="TRENER"),"chef and guards are not presented as the coach");
                Test(AudioSource.starts.Count==count,"staff's new text produces no invented voice");
            }
            actor.gameObject.activeInHierarchy=false;
            Test(!c.conversation.Personel(staff,actor,S.Powitanie),"absent/inactive staff cannot speak");actor.gameObject.activeInHierarchy=true;
        }
        Test(!c.conversation.Personel("LEKARZ",new GameObject().transform,S.Powitanie),"no invented doctor");
        Test(c.league.actors.All(x=>x.position.sqrMagnitude==0f)&&!c.player.ProwadzonyPrzezLige,"dialogue never moves fighters or takes manual player control");

        c=Create();Drain(c);Test(c.conversation.Rozmowa(0,1),"ambient banter before a meal event");
        Test(c.conversation.Personel("KUCHARKA",new GameObject("cook").transform,S.Podanie,7),"meal event replaces ambient banter");
        c.league.actors[0].position=new Vector3(40,0,0);
        Test(Lines(c).Count==2,"cook reply no longer depends on the earlier ambient pair staying together");
        c.league.actors[0].position=new Vector3();

        var guard=new GameObject("actual guard").AddComponent<BraxObozOchroniarzRozmowa>();
        guard.id="ochrona_56f0f236";guard.gracz=c.player;
        guard.trener=new GameObject().AddComponent<BraxObozTrener>();guard.trener.rozmowy=c.conversation;
        Call(guard,"OnEnable");Test(BraxInterakcje.registered.Contains(guard),"guard registers existing action interaction");
        Physics.blocked=true;Test(guard.Kontekst(new Vector3())=="","guard conversation obeys wall visibility boundary");Physics.blocked=false;
        c.player.ProwadzonyPrzezLige=true;Test(!guard.Wykonaj(new Vector3()),"group ownership prevents optional guard interruption");c.player.ProwadzonyPrzezLige=false;
        c.player.Paused=true;Test(!guard.Wykonaj(new Vector3()),"paused player cannot start conversation");c.player.Paused=false;
        Test(guard.Wykonaj(new Vector3()),"actual guard action triggers unique greeting");var greeting=Lines(c);
        Test(greeting[0].text.Contains("Brama pod nadzorem")&&greeting[1].speaker==BraxObozPlan.Liga.zawodnik,"guard greeting and current player identity reach HUD");
        Test(!guard.Wykonaj(new Vector3()),"guard cooldown prevents repeated action spam");
        c.player.Paused=true;Time.deltaTime=100f;Call(guard,"Update");c.player.Paused=false;
        Test(!guard.Wykonaj(new Vector3()),"pause does not consume guard conversation cooldown");
        Call(guard,"Update");Test(guard.Wykonaj(new Vector3()),"conversation becomes available after active time");Lines(c);
        Call(guard,"OnDisable");Test(!BraxInterakcje.registered.Contains(guard),"guard unregisters on disable");
        var other=new GameObject().AddComponent<BraxObozRozmowy>();other.Przygotuj(c.trainer,c.league,c.player);
        Call(c.conversation,"OnDisable");Test(c.league.Rozmowy==other,"old dialogue cleanup preserves newer binding");
        Call(other,"OnDisable");Test(c.league.Rozmowy==null,"current dialogue cleanup releases binding");
        Call(c.voices,"OnDestroy");Time.deltaTime=.05f;BraxObozPlan.Dzien=1;BraxObozPlan.Liga.zawodnik=0;BraxObozPlan.Liga.partner=1;
    }
}
