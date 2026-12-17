using System;
using System.Collections.Generic;

namespace Braxhorn.Lido
{
    public enum Place { Locker, Changing, Shower }
    public enum Phase { Free, Open, Locked, Leaving }
    public enum Operation { Take, Lock, Unlock, Release, Deposit, Collect, WaterOn, WaterOff, Change, Leave }
    public enum Zone { Away, Outside, Inside }
    public readonly struct Status
    {
        public readonly Phase Phase;
        public readonly bool Mine, Bag;
        public readonly int Seconds;
        public readonly long Version;
        public Status(Phase phase,bool mine,bool bag,int seconds,long version)
        { Phase=phase;Mine=mine;Bag=bag;Seconds=seconds;Version=version; }
        public bool Open => Phase==Phase.Open || Phase==Phase.Leaving;
    }
    public interface ILidoService
    {
        Status Read(string user,string id,double now);
        bool Try(string user,string id,long version,Zone zone,Operation op,double now,out string message);
        void Depart(string user,double now);
    }

    // One demo bag per account. The host replaces the whole atomic service for live items.
    public sealed class LidoTrial : ILidoService
    {
        sealed class Slot
        {
            public Place Kind;
            public Phase Phase;
            public string Owner;
            public bool Bag;
            public long Version;
            public double Until;
            public void Reset(){Phase=Phase.Free;Owner=null;Until=0;Bag=false;}
        }
        readonly Dictionary<string,Slot> slots=new Dictionary<string,Slot>(StringComparer.Ordinal);
        readonly object gate=new object();
        public const int WaterSeconds=30;
        double last;
        public LidoTrial()
        {
            for(int i=1;i<=40;i++)
            {
                string s=i.ToString("00",System.Globalization.CultureInfo.InvariantCulture);
                slots.Add("Szafka_"+s,new Slot{Kind=Place.Locker});
                if(i>8)continue;
                slots.Add("Przebieralnia_"+s,new Slot{Kind=Place.Changing});
                slots.Add("Prysznic_"+s,new Slot{Kind=Place.Shower});
            }
        }
        static bool Valid(double now)=>now>=0 && !double.IsInfinity(now);
        void Tick(Slot s,double now)
        {
            if(Valid(now))last=Math.Max(last,now);
            if(s.Until>0 && s.Until<=last){s.Until=0;s.Version++;}
        }
        public Status Read(string user,string id,double now)
        {
            lock(gate)
            {
                var s=slots[id];Tick(s,now);
                bool mine=s.Owner!=null && s.Owner==user;
                return new Status(s.Phase,mine,mine&&s.Bag,(int)Math.Ceiling(Math.Max(0,s.Until-last)),s.Version);
            }
        }
        public bool Try(string user,string id,long version,Zone zone,Operation op,double now,out string message)
        {
            lock(gate)
            {
                message="Nieprawidłowe dane.";
                if(!Valid(now)||string.IsNullOrWhiteSpace(user)||id==null||!slots.TryGetValue(id,out var s))return false;
                Tick(s,now);
                message="Stan się zmienił. Spróbuj ponownie.";
                if(s.Version!=version)return false;
                bool locker=s.Kind==Place.Locker;
                if(op==Operation.Take)
                {
                    message="Podejdź do wolnych drzwi.";
                    if(s.Phase!=Phase.Free||zone!=Zone.Outside)return false;
                    foreach(var other in slots.Values)
                        if(other.Owner==user && (other.Kind==Place.Locker)==locker)
                        {message=locker?"Masz już szafkę.":"Masz już kabinę.";return false;}
                    s.Owner=user;s.Phase=Phase.Open;
                }
                else
                {
                    message="Brak dostępu.";
                    if(s.Owner!=user)return false;
                    bool outside=zone==Zone.Outside, inside=zone==Zone.Inside;
                    bool correct=locker?outside:inside;
                    switch(op)
                    {
                        case Operation.Deposit when locker&&outside&&s.Phase==Phase.Open&&!s.Bag: s.Bag=true;break;
                        case Operation.Collect when locker&&outside&&s.Phase==Phase.Open&&s.Bag: s.Bag=false;break;
                        case Operation.Lock when correct&&s.Phase==Phase.Open: s.Phase=Phase.Locked;break;
                        case Operation.Unlock when correct&&s.Phase==Phase.Locked:
                            s.Until=0;s.Phase=locker?Phase.Open:Phase.Leaving;break;
                        case Operation.Release when outside && (s.Phase==Phase.Open || s.Phase==Phase.Leaving):
                            if(s.Bag){message="Najpierw odbierz torbę.";return false;}
                            s.Reset();break;
                        case Operation.WaterOn when inside&&s.Kind==Place.Shower&&s.Phase==Phase.Locked&&s.Until==0:
                            s.Until=last+WaterSeconds;break;
                        case Operation.WaterOff when inside&&s.Kind==Place.Shower&&s.Until>0: s.Until=0;break;
                        case Operation.Change when inside&&s.Kind==Place.Changing&&s.Phase==Phase.Locked: break;
                        case Operation.Leave when zone==Zone.Away:
                            if(locker)s.Phase=Phase.Locked;
                            else s.Reset();
                            break;
                        default: return false;
                    }
                }
                s.Version++;message="";return true;
            }
        }
        public void Depart(string user,double now)
        {
            if(string.IsNullOrWhiteSpace(user))return;
            lock(gate)
            {
                foreach(var s in slots.Values)
                {
                    if(s.Owner!=user)continue;
                    Tick(s,now);
                    if(s.Kind==Place.Locker)s.Phase=Phase.Locked;
                    else s.Reset();
                    s.Version++;
                }
            }
        }
    }
}
