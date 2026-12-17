using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using Braxhorn.YachtClub;

// Próbujemy prawdziwe klasy umowy i portfela, symulując Unity bez uruchamiania sceny.
namespace UnityEngine
{
    public class Obj {public static implicit operator bool(Obj q)=>q!=null;}
    public class Transform {public Vector3 position=new Vector3();}
    public class Vector3
    {
        public float sqrMagnitude=0;
        public static Vector3 operator -(Vector3 a,Vector3 b)=>a;
    }
    public class TextAsset
    {
        public static bool paidScenario=false;
        public string text=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Katalog.json"));
        public TextAsset(){if(paidScenario)text=text.Replace("\"enablePayments\": false","\"enablePayments\": true");}
    }
    public static class Resources {public static T Load<T>(string _) where T:new()=>new T();}
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        public static T FromJson<T>(string s)=>JsonSerializer.Deserialize<T>(s,options);
        public static string ToJson(object a)=>JsonSerializer.Serialize(a,options);
    }
    public static class PlayerPrefs
    {
        static Dictionary<string,string> data=new Dictionary<string,string>();
        public static string GetString(string k,string d)=>data.TryGetValue(k,out var v)?v:d;
        public static void SetString(string k,string v)=>data[k]=v;
        public static void Save(){}
    }
    public static class Time {public static float unscaledTime=0;}
    public static class Debug {public static void Log(string msg){} public static void LogException(Exception e)=>throw e;}
}
public class BraxGymPlayer:UnityEngine.Obj
{
    public bool Wstrzymany=false,Martwy=false;
    public UnityEngine.Transform transform=new UnityEngine.Transform();
}
public class BraxYachtOffice:UnityEngine.Obj
{
    public bool near=true;
    public bool AtCounter(UnityEngine.Transform t)=>near;
}
public static class BraxChampionsGry
{
    public static BraxGymPlayer Gracz=new BraxGymPlayer();
    public static void Pokaz(string s){}
}
public class BraxVessel:UnityEngine.Obj
{
    public string kodYachtClub;
    public UnityEngine.Transform transform=new UnityEngine.Transform();
    public UnityEngine.Vector3 moor=new UnityEngine.Vector3();
    public bool isActiveAndEnabled=true,Occupied=false;
    public static List<BraxVessel> All=new List<BraxVessel>();
}
public static class BraxRejsStatku
{
    public static bool dock=true;
    public static bool WPorcie(string c)=>dock && (c=="W01" || c=="W02");
}
class Sprawdz
{
    static int count;
    static void Check(bool x,string what){if(!x)throw new Exception(what);count++;}
    static string Id()=>Guid.NewGuid().ToString("N");
    static void Main()
    {
        var katalog=UnityEngine.JsonUtility.FromJson<OfferSet>(new UnityEngine.TextAsset().text);
        var counter=new BraxYachtOffice();
        Check(PortMistrzow.Test && !katalog.enablePayments,"opłaty zamrożone");
        var mock=new ClubBook(katalog,true);
        var blocked=new PortMistrzow(counter);
        var cash=BraxPortfel.Stan;
        foreach(var r in katalog.offers)foreach(var s in r.selections)
        {
            Check(PortMistrzow.Wejdz(s.code,BraxChampionsGry.Gracz,false),"wolne wejście "+s.code);
            Check(!blocked.Apply(Change.Reserve,Id(),null,s.code,r.id,0,r.options[0].price,out _,out _),"blokada obciążeń");
            Check(mock.Reserve(Id(),r.id,0,s.code,r.options[0].price,out _,out _),"symulacja");
        }
        Check(PortMistrzow.SprawdzBilet("W01",BraxChampionsGry.Gracz) && PortMistrzow.SprawdzBilet("W02",BraxChampionsGry.Gracz),"bez biletów");
        Check(cash==BraxPortfel.Stan && blocked.MyTickets.Count==0,"brak zapisów");
        // Poniżej wyłącznie symulacja przyszłej konfiguracji w pamięci tego procesu.
        UnityEngine.TextAsset.paidScenario=true;
        typeof(PortMistrzow).GetField("test",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        katalog=UnityEngine.JsonUtility.FromJson<OfferSet>(new UnityEngine.TextAsset().text);
        var port=new PortMistrzow(counter);
        var first=new ClubBook(katalog,false,port);
        var g=BraxChampionsGry.Gracz;
        var balance=BraxPortfel.Stan;
        int units=0,opcje=0;
        foreach(var a in katalog.offers)
        {
            foreach(var s in a.selections)
            {
                if(a.category!="Rejsy")BraxVessel.All.Add(new BraxVessel{kodYachtClub=s.code});
                Check(first.Available(s.code),s.code);
                units++;
            }
            foreach(var v in a.options)
            {
                string act=v.action;int min=v.minutes;
                v.action="zakup";v.minutes=0;
                bool accepted=true;
                try{katalog.Validate();}catch(ArgumentException){accepted=false;}
                Check(accepted==(a.category=="Jachty"),"kupno "+a.id);
                v.action=act;v.minutes=min;
                opcje++;
            }
        }
        Check(units==33 && opcje==85,"Liczba jednostek / taryf");
        Check(!PortMistrzow.SprawdzBilet("W01",g),"bez biletu");
        Check(!PortMistrzow.Wejdz("S01",g,false),"bez umowy");
        counter.near=false;
        Check(!first.Reserve(Id(),"W01",0,"W01",12900,out _,out _),"zdalny zakup");
        counter.near=true;
        BraxRejsStatku.dock=false;
        Check(!first.Reserve(Id(),"W01",0,"W01",12900,out _,out _),"statek na morzu");
        BraxRejsStatku.dock=true;
        Check(!first.Reserve(Id(),"W01",0,"W02",12900,out _,out _),"obcy statek");
        Check(!first.Reserve(Id(),"W01",0,"W01",1490,out _,out _),"stara cena");
        Check(balance==BraxPortfel.Stan,"saldo przed");
        var req=Id();
        Check(first.Reserve(req,"W01",0,"W01",12900,out var paid,out _),"Divina");
        Check(!first.Reserve(req,"W01",0,"W01",12900,out _,out _),"podwójne pobranie");
        Check(!PortMistrzow.SprawdzBilet("W02",g),"bilet na inny");
        Check(balance-12900==BraxPortfel.Stan,"płatność");
        Check(first.Move(Id(),Change.Cancel,paid,null,0,out _,out _),"zwrot");
        Check(!first.Move(Id(),Change.Cancel,paid,null,0,out _,out _),"drugi zwrot");
        Check(balance==BraxPortfel.Stan,"saldo zwrot");
        Check(!new ClubBook(katalog,false,port).Reserve(req,"W01",0,"W01",12900,out _,out _),"ponowienie");
        Check(first.Reserve(Id(),"W02",0,"W02",18900,out var b,out _),"Aurelia");
        Check(PortMistrzow.SprawdzBilet("W02",g) && !PortMistrzow.SprawdzBilet("W01",g),"właściwa keja");
        Check(b.startUtc==0 && PortMistrzow.Wejdz("W02",g,false),"start");
        Check(b.Remaining(b.startUtc)==172800 && b.Remaining(b.startUtc+172799)==1 && b.Remaining(b.startUtc+172800)==0,"48 h");
        Check(!first.Move(Id(),Change.Cancel,b,null,0,out _,out _),"po starcie");
        b.startUtc-=172801;
        Check(!PortMistrzow.SprawdzBilet("W02",g) && first.Available("W02"),"koniec");
        Check(first.Reserve(Id(),"Y01",3,"J01",6800000,out var own,out _) && own.state==Stage.Owned,"własność");
        Check(!first.Move(Id(),Change.Cancel,own,null,0,out _,out _),"własność niezwracalna");
        Check(!first.Available("J01") && PortMistrzow.Wejdz("J01",g,false),"ster");
        foreach(var a in katalog.offers)if(a.category!="Rejsy")
        {
            var s=a.selections[0];
            if(s.code=="J01")continue;
            Check(first.Reserve(Id(),a.id,0,s.code,a.options[0].price,out var t,out _),s.code);
            Check(PortMistrzow.Wejdz(s.code,g,false) && t.state==Stage.Active,"wydanie");
            t.startUtc-=3601;
            Check(PortMistrzow.Wejdz(s.code,g,true) && !PortMistrzow.Wejdz(s.code,g,false),"bezpieczny powrót");
        }
        typeof(PortMistrzow).GetField("dane",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        Check(PortMistrzow.Wejdz("J01",g,false) && !first.Available("J01"),"ponowne wczytanie");
        BraxPortfel.Zaplac(BraxPortfel.Stan-1,"test");
        Check(!first.Reserve(Id(),"W01",0,"W01",12900,out _,out _) && BraxPortfel.Stan==1 && first.Available("W01"),"brak środków");
        Console.WriteLine("PORT MM: "+count+" asercji, "+units+" jednostki, "+opcje+" taryf");
    }
}
