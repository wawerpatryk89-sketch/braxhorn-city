using System;
using Braxhorn.Riva;

static class Scenarios
{
    sealed class Garage : IRivaStore
    {
        string data;
        public string Load(string id)=>data;
        public bool Save(string id,string value){data=value;return true;}
    }
    static int assertions;
    static void Check(bool ok,string label)
    {
        if(!ok)throw new Exception(label);
        assertions++;
    }
    static void Main()
    {
        var items=RivaCatalog.Create();
        double now=10;
        var store=new Garage();
        var shop=new RivaTrial(items,()=>now,store,freeze:true);
        const string user="test";
        foreach(var item in items)
        {
            var id=item.Id;
            bool Apply(RivaAction action,string token=null,int minutes=0,int price=0)=>
                shop.TryApply(new RivaRequest(action,user,id,token,minutes,price,true),out _);
            foreach(int minutes in new[]{30,60,120})
            {
                Check(shop.Quote(id,minutes)==0,id+" opłata");
                Check(Apply(RivaAction.Reserve,null,minutes),id+" rezerwacja");
                string first=shop.Read(user,id).Token;
                Check(Apply(RivaAction.Cancel,first),id+" anulowanie");
                Check(Apply(RivaAction.Reserve,null,minutes),id+" ponowna rezerwacja");
                Check(!Apply(RivaAction.Collect,first),id+" stary token");
                string token=shop.Read(user,id).Token;
                Check(Apply(RivaAction.Collect,token),id+" wydanie");
                Check(!Apply(RivaAction.Cancel,token),id+" anulowanie po odbiorze");
                Check(shop.Read(user,id).Seconds==minutes*60,id+" zegar od wydania");
                now+=minutes*60+1;
                Check(shop.Read(user,id).Phase==RivaPhase.Riding,id+" bez znikania po terminie");
                Check(Apply(RivaAction.Return,token),id+" zwrot");
                Check(!Apply(RivaAction.Return,token),id+" ponowny zwrot");
            }
            Check(Apply(RivaAction.Reserve,null,30),id+" ponowna dostępność");
            now+=RivaTrial.HoldSeconds+1;
            Check(shop.Read(user,id).Phase==RivaPhase.Free,id+" wygasanie");
            Check(Apply(RivaAction.Buy,null,0,item.SalePrice),id+" garaż");
            Check(Apply(RivaAction.Retrieve),id+" odbiór własnego");
            Check(!Apply(RivaAction.Reserve,null,30),id+" blokada drugiego");
            Check(Apply(RivaAction.Park),id+" oddanie");
            Check(shop.Sale(user,id).Balance==RivaTrial.StartingCredit,id+" saldo");
        }
        var reload=new RivaTrial(items,()=>now,store,freeze:true);
        foreach(var item in items)Check(reload.Sale(user,item.Id).Owned,item.Id+" ponowne wczytanie");
        foreach(var kind in new[]{RivaKind.Scooter,RivaKind.Bicycle})
        foreach(int fps in new[]{30,60,120})
        foreach(float length in new[]{.92f,1.21f})
        {
            var m=new RivaMotion(kind,length);
            float distance=0;
            for(int i=0;i<fps*5;i++)distance+=m.Step(1,0,1f/fps);
            Check(distance>25&&distance<31,"rozpędzanie");
            Check(m.Speed==(kind==RivaKind.Bicycle?7.5f:6.9f),"ogranicznik");
            m.Step(1,1,1f/fps);
            Check(m.YawRate>0,"skręt");
            m.Brake();
            for(int i=0;i<fps*2;i++)m.Step(0,0,1f/fps);
            Check(m.Speed==0,"hamowanie");
            for(int i=0;i<fps;i++)m.Step(-1,1,1f/fps);
            Check(m.Speed<0&&m.YawRate<0,"wycofanie z przeszkody");
            m.Stop();
            Check(m.Speed==0&&m.YawRate==0&&m.Steer==0,"kolizja");
        }
        Console.WriteLine($"Riva: {assertions} checks passed for {items.Length} vehicles.");
    }
}
