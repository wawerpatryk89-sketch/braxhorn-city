using System;
using System.Collections.Generic;

namespace Braxhorn.YachtClub
{
    [Serializable] public sealed class OfferSet
    {
        public string version;
        public string priceProfile;
        public bool enablePayments;
        public Offer[] offers;
        public void Validate()
        {
            var ids = new HashSet<string>();
            var units = new HashSet<string>();
            if (offers == null || offers.Length == 0) throw new ArgumentException("Brak ofert.");
            foreach(var r in offers)
            {
                if (r == null || string.IsNullOrWhiteSpace(r.name) || string.IsNullOrWhiteSpace(r.id)
                    || !ids.Add(r.id) || Array.IndexOf(Offer.Groups, r.category)<0
                    || r.options==null || r.options.Length==0 || r.selections==null || r.selections.Length==0)
                    throw new ArgumentException("Niepełna lub powtórzona karta.");
                foreach(var s in r.selections)
                    if(s==null || string.IsNullOrWhiteSpace(s.code) || !units.Add(s.code))
                        throw new ArgumentException("Powtórzona jednostka lub brak kodu.");
                foreach(var v in r.options)
                {
                    if(v==null || v.price<=0) throw new ArgumentException("Cena wymaga poprawy.");
                    bool good = r.category=="Rejsy" ? v.action=="rejs" && v.minutes==48*60 :
                      r.category=="Jachty" ? (v.action=="czarter" && v.minutes>0) || (v.action=="zakup" && v.minutes==0) :
                      v.action=="wynajem" && v.minutes>0;
                    if(!good) throw new ArgumentException("Niewłaściwa usługa "+r.id);
                }
            }
        }
    }

    [Serializable] public sealed class Offer
    {
        public static readonly string[] Groups = {"Jachty","Motorówki","Skutery","Rejsy"};
        public string id, name, category, description, photo;
        public string[] facts;
        public Rate[] options;
        public Choice[] selections;
    }
    [Serializable] public sealed class Rate { public string action, label; public int minutes, price; }
    [Serializable] public sealed class Choice { public string code, name; }
    public enum Stage { Reserved, Active, Owned, Finished, Cancelled }
    public enum Change { Reserve, Collect, Return, Cancel }

    // This is a client view. The city adapter must validate the player, location, fleet and
    // quoted rate and perform one idempotent, authoritative operation per requestId.
    public interface ICityOffice
    {
        string Dock(string unit);
        bool CanReserve(string unit);
        IReadOnlyList<Ticket> MyTickets { get; }
        bool Apply(Change operation, string requestId, string ticketId, string unit,
                   string offerId, int rateIndex, int quotedPrice, out Ticket updated, out string reason);
        void ShowDestination(string unit);
    }

    [Serializable] public sealed class Ticket
    {
        public string id, unit, dock, offerId;
        public int rateIndex, price, minutes;
        public long startUtc;
        public Stage state;
        public bool Occupies { get { return state==Stage.Reserved || state==Stage.Active || state==Stage.Owned; } }
        public long Remaining(long utc)
        {
            if (minutes==0 || state!=Stage.Active) return 0;
            return Math.Max(0, (long)minutes*60 - Math.Max(0,utc-startUtc));
        }
    }

    public sealed class ClubBook
    {
        public readonly OfferSet Set;
        readonly ICityOffice city;
        readonly Dictionary<string,Offer> index=new Dictionary<string,Offer>();
        readonly List<Ticket> local=new List<Ticket>();
        readonly HashSet<string> handled = new HashSet<string>();
        int serial;
        public readonly bool Demo;
        public IReadOnlyList<Ticket> Tickets { get { return Demo ? local : city==null ? null : city.MyTickets; } }
        public bool Enabled { get { return Demo || (city!=null && Set.priceProfile=="MM_test_PLN" && Set.enablePayments); } }
        public ClubBook(OfferSet data,bool demo,ICityOffice link=null)
        {
            if(demo && link!=null) throw new ArgumentException("Test nie używa połączenia z miastem.");
            Set=data ?? throw new ArgumentNullException(nameof(data));
            data.Validate();
            foreach(var r in Set.offers) index.Add(r.id,r);
            Demo=demo;city=link;
        }
        public Offer Find(string id) { Offer r; return id!=null && index.TryGetValue(id,out r)?r:null; }
        public string Dock(string unit)
        {
            if(!Demo) return city==null ? null : city.Dock(unit);
            return (unit.StartsWith("W",StringComparison.Ordinal)||unit.StartsWith("Y",StringComparison.Ordinal)
                ?"Keja testowa ":"Pomost ")+unit;
        }
        public bool Available(string unit)
        {
            if(string.IsNullOrEmpty(unit)||string.IsNullOrWhiteSpace(Dock(unit)))return false;
            if(!Demo)return city!=null && city.CanReserve(unit);
            foreach(var t in local)if(t.unit==unit && t.Occupies)return false;
            return true;
        }
        public void Navigate(Ticket ticket) { if(!Demo && city!=null)city.ShowDestination(ticket.unit); }
        public bool Reserve(string request,string offer,int rate,string unit,int quote,out Ticket ticket,out string reason)
        {
            ticket=null;reason="Sprawdź ofertę i cenę.";
            Offer r=Find(offer);
            if(string.IsNullOrWhiteSpace(request) || handled.Contains(request) || r==null
                || rate<0 || rate>=r.options.Length || r.options[rate].price!=quote) return false;
            bool match=false;
            foreach(var s in r.selections)if(s.code==unit)match=true;
            if(!match)return false;
            if(!Enabled){reason="Ceny i połączenie z miastem wymagają zatwierdzenia.";return false;}
            string target=Dock(unit);
            if(string.IsNullOrWhiteSpace(target)){reason="Nie przydzielono miejsca odbioru.";return false;}
            if(!Available(unit)){reason="Jednostka zajęta. Wybierz inną.";return false;}
            if(Demo)
            {
                ticket=new Ticket{id="YC-"+(++serial).ToString("D4"),unit=unit,offerId=r.id,dock=target,
                    price=quote,rateIndex=rate,minutes=r.options[rate].minutes,state=Stage.Reserved};
                local.Insert(0,ticket);
            }
            else if(!city.Apply(Change.Reserve,request,null,unit,offer,rate,quote,out ticket,out reason)||ticket==null)
                return false;
            handled.Add(request);reason="";return true;
        }
        public bool Move(string request,Change action,Ticket chosen,string unitAtDock,long utc,
                         out Ticket result,out string reason)
        {
            result=null;reason="Nieaktualne zlecenie.";
            if(string.IsNullOrWhiteSpace(request) || handled.Contains(request)||chosen==null||Tickets==null)return false;
            Ticket t=null;
            foreach(var rec in Tickets)if(rec.id==chosen.id){t=rec;break;}
            if(t==null || t.unit!=chosen.unit || t.offerId!=chosen.offerId || t.state!=chosen.state)return false;
            var r=Find(t.offerId);
            if(r==null||t.rateIndex<0||t.rateIndex>=r.options.Length)return false;
            if(action!=Change.Cancel && t.unit!=unitAtDock){reason="To inna jednostka. Sprawdź kod odbioru.";return false;}
            Stage next;
            switch(action)
            {
                case Change.Cancel: if(t.state!=Stage.Reserved)return false; next=Stage.Cancelled;break;
                case Change.Collect:
                    if(t.state!=Stage.Reserved||utc<=0)return false;
                    next=r.options[t.rateIndex].action=="zakup"?Stage.Owned:Stage.Active;break;
                case Change.Return: if(t.state!=Stage.Active)return false; next=Stage.Finished;break;
                default:return false;
            }
            if(Demo){t.state=next;if(action==Change.Collect)t.startUtc=utc;result=t;}
            else if(city==null || !city.Apply(action,request,t.id,t.unit,t.offerId,t.rateIndex,t.price,out result,out reason)||result==null)
                return false;
            reason="";handled.Add(request);return true;
        }
    }
}
