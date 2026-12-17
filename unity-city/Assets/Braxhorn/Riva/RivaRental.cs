using System;
using System.Collections.Generic;

namespace Braxhorn.Riva
{
    public enum RivaKind { Bicycle, Scooter }
    public enum RivaPhase { Free, Held, Riding, Offline }
    public enum RivaAction { Reserve, Cancel, Collect, Return, Buy, Retrieve, Park }

    public readonly struct RivaItem
    {
        public readonly string Id, Name;
        public readonly RivaKind Kind;
        // Integer amounts in grosze. The local balance is exclusively for simulated sales.
        public readonly int TestHourly, SalePrice;
        public RivaItem(string id, string name, RivaKind kind, int testHourly, int salePrice=0)
        {
            Id=id; Name=name; Kind=kind; TestHourly=testHourly; SalePrice=salePrice;
        }
    }

    public static class RivaCatalog
    {
        public static RivaItem[] Create()=>new RivaItem[]{
            new RivaItem("X1","MTB X1",RivaKind.Bicycle,2400,320000),
            new RivaItem("R7","Road R7",RivaKind.Bicycle,2800,490000),
            new RivaItem("BMX","BMX Street",RivaKind.Bicycle,1800,185000),
            new RivaItem("C2","City C2",RivaKind.Bicycle,2200,220000),
            new RivaItem("E5","Fat E5",RivaKind.Bicycle,3800,890000),
            new RivaItem("S1","Urban S1",RivaKind.Scooter,2000,180000),
            new RivaItem("PULSE","Pulse R",RivaKind.Scooter,2600,290000),
            new RivaItem("TITAN","Titan X",RivaKind.Scooter,3000,460000),
            new RivaItem("V4","Vela V4",RivaKind.Scooter,2400,240000),
            new RivaItem("D9","Dune D9",RivaKind.Scooter,3600,690000)
        };
    }

    public readonly struct RivaState
    {
        public readonly RivaPhase Phase;
        public readonly bool Mine;
        public readonly string Token;
        public readonly int Amount, Minutes;
        public readonly long Seconds;
        public RivaState(RivaPhase phase, bool mine=false, string token=null,
                         int amount=0, int minutes=0, long seconds=0)
        {
            Phase=phase; Mine=mine; Token=mine ? token : null;
            Amount=amount; Minutes=minutes; Seconds=seconds;
        }
    }

    public readonly struct RivaRequest
    {
        public readonly RivaAction Action;
        public readonly string User, Item, Token, RequestId;
        public readonly int Minutes, ExpectedAmount;
        public readonly bool Confirmed;
        public RivaRequest(RivaAction action, string user, string item, string token=null,
                           int minutes=0, int expectedAmount=0,bool confirmed=false)
        {
            Action=action; User=user; Item=item; Token=token;
            Minutes=minutes; ExpectedAmount=expectedAmount; Confirmed=confirmed;
            RequestId=Guid.NewGuid().ToString("N");
        }
    }

    public readonly struct RivaSale
    {
        public readonly int Price, Balance;
        public readonly bool Owned, Outside;
        public RivaSale(int price,int balance,bool owned,bool outside)
        {Price=price;Balance=balance;Owned=owned;Outside=outside;}
    }
    // A single versioned record commits the list of purchased models and balance together.
    public interface IRivaStore
    {
        string Load(string user);
        bool Save(string user,string value);
    }

    // Read and Quote are cheap cache lookups. TryApply must never block the Unity thread.
    // Production adapters own identity, proximity, wallet, save and vehicle lifecycle.
    public interface IRivaService
    {
        RivaState Read(string user, string item);
        RivaSale Sale(string user, string item);
        int Quote(string item, int minutes);
        bool TryApply(RivaRequest request, out string message);
    }

    // In-process ledger. Reads, expiration and state changes share a critical section.
    // For parallel simulations inject a thread-safe clock. Unity APIs run on the main thread only.
    public sealed class RivaTrial : IRivaService
    {
        sealed class Slot
        {
            public RivaItem Item;
            public string User, Token;
            public RivaPhase Phase;
            public int Amount, Minutes;
            public double Until;
            public void Clear()
            {
                User=Token=null; Phase=RivaPhase.Free; Amount=Minutes=0; Until=0;
            }
        }

        readonly object gate=new object();
        readonly Dictionary<string,Slot> slots=new Dictionary<string,Slot>(StringComparer.Ordinal);
        // A finite replay window protects against duplicate taps delivered after a return.
        readonly HashSet<string> applied=new HashSet<string>(StringComparer.Ordinal);
        readonly Queue<string> history=new Queue<string>();
        bool Remember(string id)
        {
            applied.Add(id); history.Enqueue(id);
            if(history.Count>256)applied.Remove(history.Dequeue());
            return true;
        }
        readonly Func<double> seconds;
        double last;
        public const int HoldSeconds=120;

        readonly bool freeze;
        public RivaTrial(IEnumerable<RivaItem> catalog, Func<double> clock,IRivaStore storage=null,bool freeze=false)
        {
            store=storage; this.freeze=freeze;
            seconds=clock ?? throw new ArgumentNullException(nameof(clock));
            if(catalog==null) throw new ArgumentNullException(nameof(catalog));
            foreach(var item in catalog)
            {
                if(string.IsNullOrWhiteSpace(item.Id)||item.TestHourly<=0||item.TestHourly>int.MaxValue/2)
                    throw new ArgumentException("Nieprawidłowy pojazd lub stawka.");
                slots.Add(item.Id,new Slot{Item=item});
            }
        }

        public const int StartingCredit=2500000;
        readonly IRivaStore store;
        sealed class Account
        {
            public int Balance=StartingCredit;
            public readonly HashSet<string> Owned=new HashSet<string>(StringComparer.Ordinal);
            public string Outside;
        }
        readonly Dictionary<string,Account> accounts=new Dictionary<string,Account>(StringComparer.Ordinal);
        Account GetAccount(string user)
        {
            if(string.IsNullOrWhiteSpace(user))return null;
            if(accounts.TryGetValue(user,out var cached))return cached;
            var a=new Account();
            string data=store?.Load(user);
            if(!string.IsNullOrEmpty(data))
            {
                string[] fields=data.Split('|');
                if(fields.Length<3||fields[0]!="1"||!int.TryParse(fields[1],out a.Balance)||
                    a.Balance<0||a.Balance>StartingCredit)return null;
                for(int i=2;i<fields.Length;i++)
                    if(!slots.ContainsKey(fields[i])||!a.Owned.Add(fields[i]))return null;
            }
            accounts.Add(user,a);return a;
        }

        public RivaSale Sale(string user,string item)
        {
            lock(gate)
            {
                var a=GetAccount(user);
                if(a==null||item==null||!slots.TryGetValue(item,out var slot))return default;
                return new RivaSale(slot.Item.SalePrice,a.Balance,a.Owned.Contains(item),a.Outside==item);
            }
        }

        bool Shop(RivaRequest req,RivaItem item,double now,out string msg)
        {
            var a=GetAccount(req.User);
            msg="Zapis garażu jest niedostępny.";
            if(a==null)return false;
            if(req.Action==RivaAction.Buy)
            {
                msg="Potwierdź aktualną cenę zakupu.";
                if(!req.Confirmed||item.SalePrice<=0||item.SalePrice!=req.ExpectedAmount)return false;
                msg="Ten model jest już Twój.";
                if(a.Owned.Contains(item.Id))return false;
                msg="Brakuje środków na zakup.";
                if(!freeze&&a.Balance<item.SalePrice)return false;
                int balance=freeze?a.Balance:a.Balance-item.SalePrice;
                var next=new List<string>(a.Owned){item.Id};
                string record="1|"+balance+"|"+string.Join("|",next);
                msg="Nie udało się zapisać zakupu.";
                if(store!=null&&!store.Save(req.User,record))return false;
                a.Balance=balance;a.Owned.Add(item.Id);
                msg="Zakup zapisany. Odbierz pojazd przed lokalem.";
            }
            else
            {
                msg="Brak pojazdu w garażu.";
                if(!a.Owned.Contains(item.Id))return false;
                if(req.Action==RivaAction.Retrieve)
                {
                    msg="Najpierw schowaj lub oddaj poprzedni pojazd.";
                    if(a.Outside!=null)return false;
                    foreach(var other in slots.Values)
                    {
                        Expire(other,now);
                        if(other.User==req.User)return false;
                    }
                    a.Outside=item.Id;msg="Wydano Twój pojazd.";
                }
                else
                {
                    msg="Ten pojazd nie został wydany.";
                    if(a.Outside!=item.Id)return false;
                    a.Outside=null;msg="Pojazd czeka w Twoim garażu.";
                }
            }
            return Remember(req.RequestId);
        }

        bool TimeNow(out double now)
        {
            now=seconds();
            if(double.IsInfinity(now)||double.IsNaN(now)||now<0||now>1e14) return false;
            last=now=Math.Max(last,now);
            return true;
        }

        static void Expire(Slot s,double now)
        {
            if(s.Phase==RivaPhase.Held && now>=s.Until) s.Clear();
        }

        // The catalog dictionary and its rates are immutable after construction.
        public int Quote(string item,int minutes)
        {
            if(item==null||!slots.TryGetValue(item,out var s)||(minutes!=30&&minutes!=60&&minutes!=120))
                return -1;
            return freeze?0:(int)(((long)s.Item.TestHourly*minutes+59)/60);
        }

        public RivaState Read(string user,string item)
        {
            lock(gate)return Snapshot(user,item);
        }
        RivaState Snapshot(string user,string item)
        {
            if(item==null||!slots.TryGetValue(item,out var s)||!TimeNow(out double now))
                return new RivaState(RivaPhase.Offline);
            Expire(s,now);
            if(s.Phase==RivaPhase.Free||s.User!=user) return new RivaState(s.Phase);
            double left=Math.Round(s.Until-now,6);
            return new RivaState(s.Phase,true,s.Token,s.Amount,s.Minutes,
                (long)(left<0?Math.Floor(left):Math.Ceiling(left)));
        }

        public bool TryApply(RivaRequest request,out string message)
        {
            lock(gate)return Apply(request,out message);
        }
        bool Apply(RivaRequest request,out string message)
        {
            message="Brak danych rezerwacji.";
            if(string.IsNullOrWhiteSpace(request.User)||string.IsNullOrEmpty(request.RequestId)
                ||request.Item==null||!slots.TryGetValue(request.Item,out var s)||!TimeNow(out double now))
                return false;
            message="Polecenie już wykonane.";
            if(applied.Contains(request.RequestId))return false;
            Expire(s,now);
            if(request.Action==RivaAction.Buy||request.Action==RivaAction.Retrieve||request.Action==RivaAction.Park)
                return Shop(request,s.Item,now,out message);
            if(request.Action==RivaAction.Reserve)
            {
                message="Najpierw schowaj swój pojazd.";
                if(accounts.TryGetValue(request.User,out var buyer)&&buyer.Outside!=null)return false;
                int amount=Quote(request.Item,request.Minutes);
                message="Sprawdź czas i aktualną cenę.";
                if(amount<0||amount!=request.ExpectedAmount) return false;
                message="Pojazd jest zajęty.";
                if(s.Phase!=RivaPhase.Free) return false;
                foreach(var other in slots.Values)
                {
                    Expire(other,now);
                    if(other.User==request.User)
                    {
                        message="Masz już aktywną rezerwację.";
                        return false;
                    }
                }
                s.User=request.User; s.Token=Guid.NewGuid().ToString("N");
                s.Amount=amount; s.Minutes=request.Minutes;
                s.Phase=RivaPhase.Held; s.Until=now+HoldSeconds;
                message="Podejdź do punktu odbioru.";
                return Remember(request.RequestId);
            }

            message="Rezerwacja wygasła lub jest nieaktualna.";
            if(s.Phase==RivaPhase.Free||request.User!=s.User||
                string.IsNullOrEmpty(request.Token)||request.Token!=s.Token) return false;
            if(s.Phase==RivaPhase.Held && request.Action==RivaAction.Cancel)
            {
                s.Clear(); message="Rezerwacja anulowana."; return Remember(request.RequestId);
            }
            if(s.Phase==RivaPhase.Held && request.Action==RivaAction.Collect)
            {
                s.Phase=RivaPhase.Riding; s.Until=now+s.Minutes*60;
                message="Wydano pojazd. Czas wystartował."; return Remember(request.RequestId);
            }
            if(s.Phase==RivaPhase.Riding && request.Action==RivaAction.Return)
            {
                s.Clear(); message="Zakończono wypożyczenie."; return Remember(request.RequestId);
            }
            message="Ta operacja jest teraz niedostępna.";
            return false;
        }
    }
}
