// Compile with the real BraxObozInstrukcja.cs. Engine and external camp state
// are controlled substitutes; these assertions do not claim Unity UI playback.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    public class Object { public static implicit operator bool(Object x)=>x!=null; }
    public class Component : Object { public GameObject gameObject; }
    public class MonoBehaviour : Component
    {public bool enabled=true;public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy;}
    public sealed class GameObject : Object
    {
        public bool activeInHierarchy=true;
        readonly List<Component> components=new List<Component>();
        public T AddComponent<T>() where T:Component,new(){var x=new T{gameObject=this};components.Add(x);return x;}
        public T GetComponent<T>() where T:Component=>components.OfType<T>().LastOrDefault();
    }
    public sealed class DefaultExecutionOrder : Attribute {public DefaultExecutionOrder(int order){}}
    public struct Vector2
    {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 zero=>new Vector2();}
    public struct Rect
    {
        public float x,y,width,height;
        public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;}
        public float xMax=>x+width;public float yMax=>y+height;
        public Vector2 center=>new Vector2(x+width*.5f,y+height*.5f);
    }
    public struct Color
    {public Color(float r,float g,float b,float a=1f){}}
    public sealed class RectOffset {public RectOffset(int a,int b,int c,int d){}}
    public enum FontStyle{Normal,Bold}
    public enum TextAnchor{MiddleCenter}
    public sealed class GUIStyleState {public Color textColor;}
    public sealed class GUIStyle
    {
        public int fontSize;public FontStyle fontStyle;public bool wordWrap,richText;
        public RectOffset padding;public TextAnchor alignment;
        public GUIStyleState normal=new GUIStyleState();
        public GUIStyle(){}public GUIStyle(GUIStyle other){}
        public static GUIStyle none=new GUIStyle();
        public float CalcHeight(GUIContent text,float width)=>Math.Max(1,(int)Math.Ceiling(text.text.Length*Math.Max(1,fontSize)*.53f/Math.Max(1,width)))*fontSize*1.25f;
    }
    public sealed class GUISkin {public GUIStyle label=new GUIStyle();}
    public sealed class GUIContent
    {public string text;public GUIContent(string text){this.text=text;}public static GUIContent none=new GUIContent("");}
    public sealed class Texture2D {public static Texture2D whiteTexture=new Texture2D();}
    public static class GUI
    {
        public static Color color;public static bool enabled=true;public static int depth;
        public static GUISkin skin=new GUISkin();
        public static readonly List<Rect> buttons=new List<Rect>();
        public static void DrawTexture(Rect r,Texture2D t){}
        public static int labels,click=-1;
        public static void Label(Rect r,string text,GUIStyle style){labels++;}
        public static bool Button(Rect r,GUIContent text,GUIStyle style){buttons.Add(r);return buttons.Count-1==click;}
        public static Vector2 BeginScrollView(Rect r,Vector2 p,Rect area)=>p;
        public static void EndScrollView(){}
    }
    public static class Screen {public static float width=1280,height=720;}
    public static class Time {public static int frameCount;}
    public static class Input
    {public static int touchCount;public static bool mouse,anyKey;public static bool GetMouseButton(int button)=>mouse;}
    public static class Mathf
    {
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Clamp(float a,float lo,float hi)=>Math.Clamp(a,lo,hi);
        public static int Clamp(int a,int lo,int hi)=>Math.Clamp(a,lo,hi);
        public static int RoundToInt(float a)=>(int)MathF.Round(a);
    }
}
public sealed class BraxGymPlayer : MonoBehaviour
{public bool ready=true,Paused,briefing;public bool BlokadaObozu=>briefing||BraxObozInstrukcja.Blokuje(this);}
public static class BraxObozPlan
{
    public static int Dzien=1,Oboz=1;
    public static BraxLigaTabela Liga=new BraxLigaTabela();
    public enum Zadanie { Worki, Technika }
    public static string Postep(Zadanie z)=>z==Zadanie.Worki?"17/30 · kopnięcia 4/6 · combo 1/3":"trafienia 12/15 · obrony 3/5";
}
public sealed class BraxLigaTabela {public int zawodnik;public int N=10,formatTurnieju=2; public bool KazdyZKazdym=>formatTurnieju==3;}
public static class BraxStatystyki {public static int CelDrazka=8;}
public static class BraxSport {public static int messages;public static void Pokaz(string text,float duration){messages++;}}
public static class BraxIkony
{public static readonly Texture2D Kolo=new Texture2D(),Info=new Texture2D(),Wroc=new Texture2D(),Skok=new Texture2D();}
public static class BraxGui
{public static Rect safe=new Rect(0,0,1280,720);public static Rect BezpiecznyProstokat()=>safe;}
public sealed class BraxObozTrainingStation : MonoBehaviour
{
    public string label;public bool tarcze;public bool Punktowana=true;
    public struct Seria{public string ruch;}
    // The source test separately checks the real station's program-to-card map.
    public static Seria Program(string label)=>new Seria{ruch=label};
}
public readonly struct BraxObozObciazenie
{public readonly bool Aktywne;public readonly string Opis;public BraxObozObciazenie(string text){Aktywne=true;Opis=text;}}

static class InstructionSimulation
{
    sealed class Station : MonoBehaviour{}
    static int checks;
    static void Test(bool ok,string label){checks++;if(!ok)throw new Exception(label);}
    static void Call(object x,string method)=>x.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(x,null);
    static void Tick(BraxObozInstrukcja card,int n=1){for(int i=0;i<n;i++){Time.frameCount++;Call(card,"Update");}}
    static void Main()
    {
        var player=new GameObject().AddComponent<BraxGymPlayer>();
        var source=new GameObject().AddComponent<Station>();
        int starts=0;
        Func<bool> attempt=null;
        attempt=()=>
        {
            if(BraxObozInstrukcja.Przed(source,player,BraxObozInstrukcja.Typ.Sprint,attempt))return true;
            starts++;return true;
        };
        Test(attempt()&&starts==0&&BraxObozInstrukcja.Trwa,"start intercepted before gameplay");
        var card=player.gameObject.GetComponent<BraxObozInstrukcja>();
        Tick(card,100);Test(starts==0&&player.BlokadaObozu,"reading never runs start or releases controls");
        Test(BraxObozInstrukcja.Blokuje(player)&&!BraxObozInstrukcja.Blokuje(new GameObject().AddComponent<BraxGymPlayer>()),"only card owner is blocked");
        attempt();Test(BraxObozInstrukcja.Aktualna.Rodzaj==BraxObozInstrukcja.Typ.Sprint,"duplicate input keeps one card");
        card.Zaczynam();card.Zaczynam();
        Input.touchCount=1;Tick(card,5);Test(starts==0,"confirmation waits for released finger");
        Input.touchCount=0;Input.anyKey=true;Tick(card,5);Test(starts==0,"confirmation waits for neutral keyboard");
        Input.anyKey=false;player.Paused=true;Tick(card,5);Test(starts==0,"pause cannot launch pending gameplay");
        player.Paused=false;Tick(card);
        Test(starts==1&&!BraxObozInstrukcja.Trwa,"one callback starts after closing card");
        Tick(card,5);Test(starts==1,"callback is never replayed");
        attempt();Test(BraxObozInstrukcja.Trwa&&starts==1,"next session shows its card again");
        card.PominInstrukcje();Tick(card,3);Test(starts==2&&!BraxObozInstrukcja.Trwa,"skip starts same activity once");
        attempt();card.Wroc();Tick(card,3);Test(starts==2&&!BraxObozInstrukcja.Trwa,"back cancels without start");
        attempt();card.Zaczynam();source.enabled=false;Tick(card,3);
        Test(starts==2&&!BraxObozInstrukcja.Trwa,"disabled station invalidates pending start");source.enabled=true;
        attempt();card.Zaczynam();BraxObozPlan.Dzien++;Tick(card,3);
        Test(starts==2&&!BraxObozInstrukcja.Trwa,"day change invalidates pending start");
        attempt();card.Zaczynam();BraxObozPlan.Liga.zawodnik++;Tick(card,3);
        Test(starts==2&&!BraxObozInstrukcja.Trwa,"athlete switch invalidates pending start");
        player.briefing=true;attempt();Test(!BraxObozInstrukcja.Trwa&&starts==2,"assembly rejects station opening");player.briefing=false;
        attempt();card.Zaczynam();BraxObozInstrukcja.Przerwij(player);Tick(card,3);
        Test(starts==2&&!BraxObozInstrukcja.Trwa,"explicit interruption cancels callback");
        bool freshContext=false;
        Func<bool> guarded=null;
        guarded=()=>{if(!freshContext)return false;if(BraxObozInstrukcja.Przed(source,player,BraxObozInstrukcja.Typ.Tarcze,guarded))return true;starts++;return true;};
        freshContext=true;guarded();freshContext=false;card.Zaczynam();Tick(card,3);
        Test(starts==2&&BraxSport.messages==1,"callback rechecks changed context and reports unavailable station");
        bool throws=false;
        BraxObozInstrukcja.Przed(source,player,BraxObozInstrukcja.Typ.Lina,()=>throw new InvalidOperationException("controlled"));
        card.Zaczynam();try{Tick(card,3);}catch(TargetInvocationException){throws=true;}
        attempt();Test(throws&&BraxObozInstrukcja.Trwa&&starts==2,"exception clears one-use authorization");card.Wroc();

        var all=Enum.GetValues<BraxObozInstrukcja.Typ>().Select(BraxObozInstrukcja.Dla).ToArray();
        Test(all.Length==28&&all.Select(p=>p.Tytul).Distinct().Count()==28,"every activity has its own named profile");
        Test(all.All(p=>new[]{p.Cel,p.Sterowanie,p.Zasady,p.Proba,p.Wynik}.All(t=>!string.IsNullOrWhiteSpace(t))),"all profiles explain goal controls rules duration result");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Lina).Wynik.Contains("1–10")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej).Wynik.Contains("50–5"),"classification text follows actual roster size");
        BraxObozPlan.Liga.N=8;
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Lina).Wynik.Contains("1–8")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej).Wynik.Contains("40–5"),"historical roster size is never described as a new ten-person camp");
        BraxObozPlan.Liga.N=10;
        Test(!BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Bieznia).Sterowanie.ToUpperInvariant().Contains("JOYST")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Bieznia).Sterowanie.Contains("LEWY / PRAWY"),"treadmill uses alternating hands only");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Gruszka).Wynik.Contains("nie zapisuje"),"spring bag does not promise nonexistent record");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Tarcze).Proba.Contains("12")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Tarcze).Proba.Contains("3 s"),"pads disclose actual windows");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Techniki).Wynik.Contains("Nie zapisuje zwycięstwa")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Sparing).Wynik.Contains("3 pkt"),"technique practice distinguished from scored sparring");
        var treadmill=BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Bieznia);
        Test(treadmill.Proba.Contains("10 s od pierwszego kroku")&&treadmill.Wynik.Contains("czas w zielonym zakresie"),"minimum total duration is separate from scored pace");
        var bags=BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Worki);
        var technique=BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Techniki);
        Test(bags.Proba.Contains(BraxObozPlan.Postep(BraxObozPlan.Zadanie.Worki))&&technique.Proba.Contains(BraxObozPlan.Postep(BraxObozPlan.Zadanie.Technika)),"two optional training cards show their own live counters");
        Test(new[]{bags,technique}.All(p=>!(p.Cel+p.Sterowanie+p.Zasady+p.Proba+p.Wynik).Contains("planie dnia")),"optional cards never point to a nonexistent daily task");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Opona).Zasady.Contains("drugą stronę"),"tire card announces the walk around");
        Test(BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej).Proba.Contains("dogrywkę"),"playoff draws require overtime");
        BraxObozPlan.Liga.formatTurnieju=1;
        Test(!BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej).Proba.Contains("dogryw")&&BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej).Proba.Contains("remis"),"historical round robin permits a draw");
        BraxObozPlan.Liga.formatTurnieju=3;
        var league=BraxObozInstrukcja.Dla(BraxObozInstrukcja.Typ.Turniej);
        Test(league.Cel.Contains("bez rewanżów")&&league.Wynik.Contains("numer rozstawienia")&&league.Proba.Contains("remis"),"new tournament explains schedule and tie breakers");
        BraxObozPlan.Liga.formatTurnieju=2;
        var station=new GameObject().AddComponent<BraxObozTrainingStation>();station.label="HANTLE";
        Test(BraxObozInstrukcja.DlaStanowiska(station,new BraxObozObciazenie("12 kg / rękę")).Cel.Contains("12 kg / rękę"),"card shows selected load");
        station.Punktowana=false;
        var trial=BraxObozInstrukcja.DlaStanowiska(station,new BraxObozObciazenie("12 kg / rękę"));
        Test(trial.Cel.Contains("12 kg / rękę")&&trial.Wynik.Contains("Bez zapisu")&&!trial.Wynik.Contains("liga"),"practice card shows selected load without promising points");
        station.Punktowana=true;
        Test(BraxObozInstrukcja.Przed(source,player,BraxObozInstrukcja.Typ.Bieznia,()=>true,false)&&
             BraxObozInstrukcja.Aktualna.Wynik.Contains("Bez zapisu")&&BraxObozInstrukcja.Aktualna.Proba.Contains("10 s"),
             "free treadmill practice warns before starting without losing the timing rule");
        card.Wroc();
        bool unknown=false;station.label="NOWE";
        try{BraxObozInstrukcja.DlaStanowiska(station,default);}catch(InvalidOperationException){unknown=true;}
        Test(unknown,"unknown station cannot silently receive unrelated global instructions");
        foreach(var size in new[]{(360,640),(640,360),(390,844),(844,390),(768,1024),(1366,768),(2160,1080)})
        {
            Screen.width=size.Item1;Screen.height=size.Item2;
            BraxGui.safe=new Rect(8,12,size.Item1-16,size.Item2-24);
            var r=BraxObozInstrukcja.Karta(BraxGui.safe);
            Test(r.x>=BraxGui.safe.x&&r.y>=BraxGui.safe.y&&r.xMax<=BraxGui.safe.xMax&&r.yMax<=BraxGui.safe.yMax,"paper remains inside safe area "+size);
            BraxObozInstrukcja.Przed(source,player,BraxObozInstrukcja.Typ.Worki,()=>true);
            GUI.buttons.Clear();GUI.labels=0;GUI.click=1;Call(card,"OnGUI");
            Test(GUI.labels==0&&GUI.buttons.Count==3&&GUI.buttons.All(b=>b.height>=40&&b.x>=r.x&&b.xMax<=r.xMax&&b.y>=r.y&&b.yMax<=r.yMax),"icons only until info tap "+size);
            GUI.buttons.Clear();GUI.click=-1;Call(card,"OnGUI");
            Test(GUI.labels>3,"information only on request "+size);
            Test(GUI.buttons.Count==3&&GUI.buttons.All(b=>b.x>=r.x&&b.y>=r.y&&b.xMax<=r.xMax&&b.yMax<=r.yMax&&b.height>=40f),"three readable action buttons inside card "+size);
            card.Wroc();
        }
        attempt();Call(card,"OnDisable");Test(!BraxObozInstrukcja.Trwa,"disabled modal clears static ownership");
        Console.WriteLine("INSTRUCTION_SIMULATION PASS checks="+checks);
    }
}
