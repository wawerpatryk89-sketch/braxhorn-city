using System;
using System.Collections.Generic;

namespace Braxhorn.Plaza
{
    // Optional capability, so existing IBraxGlos adapters remain source-compatible.
    public interface IBraxVoiceClock
    {
        bool TryGetPlayback(out string assetId,out double seconds);
    }

    // Implemented by BraxSprzedawcaGlos. Silent operation is supported.
    public interface IBraxGlos
    {
        void Chodzi(bool aktywny);
        void RozpocznijObsluge();
        void PodajZamowienie();
        void ZakonczObsluge();
        void StopVoice();
    }

    public enum PlazaAction { Rent, Service, Order, Photo }
    public readonly struct PlazaItem
    {
        public readonly string Id,Label;
        public readonly int Grosze;
        public PlazaItem(string id,string label,int grosze){Id=id;Label=label;Grosze=grosze;}
    }

    public static class PlazaMenu
    {
        public static readonly IReadOnlyList<PlazaItem> Items=Array.AsReadOnly(new[]{
            new PlazaItem("ice_berry","Lody malinowe",900),
            new PlazaItem("ice_cream","Lody śmietankowe",900),
            new PlazaItem("ice_mint","Lody miętowe",900),
            new PlazaItem("ice_cocoa","Lody czekoladowe",900),
            new PlazaItem("ice_mango","Lody mango",900),
            new PlazaItem("ice_bilberry","Lody jagodowe",900),
            new PlazaItem("drink_lime","Lemoniada limonkowa",1200),
            new PlazaItem("drink_fruit","Sok owocowy",1200),
            new PlazaItem("drink_water","Woda mineralna",600),
            new PlazaItem("fruit_basket","Porcja świeżych owoców",1500)
        });
    }

    // Request numbers are operation IDs. Reply on the Unity main thread with Resolve.
    public sealed class PlazaRequest
    {
        public readonly string Id=Guid.NewGuid().ToString("N");
        public readonly string User,Instance,Anchor;
        public readonly PlazaItem Item;
        public readonly PlazaAction Action;
        public PlazaRequest(PlazaAction action,string user,string instance,string anchor,PlazaItem item=default)
        {Action=action;User=user;Instance=instance;Anchor=anchor;Item=item;}
    }

    // Callers see a lease token only after winning a claim.
    public interface IPlazaService
    {
        bool Available(string instance,string anchor);
        bool TryTake(string instance,string anchor,string user,out string token);
        bool Holds(string instance,string anchor,string user,string token);
        bool Release(string instance,string anchor,string user,string token);
    }

    // In-memory service. Each account can use one physical place, independently of the other occupants.
    public sealed class PlazaTrial : IPlazaService
    {
        sealed class Lease
        {
            public string User,Token;
        }
        readonly object gate=new object();
        readonly Dictionary<(string,string),Lease> places=new Dictionary<(string,string),Lease>();
        readonly HashSet<string> users=new HashSet<string>();
        static bool Valid(string key)=>!string.IsNullOrWhiteSpace(key);
        public bool Available(string instance,string anchor)
        {
            lock(gate)return Valid(instance)&&Valid(anchor)&&!places.ContainsKey((instance,anchor));
        }
        public bool TryTake(string instance,string anchor,string user,out string token)
        {
            lock(gate)
            {
                token=null;
                if(!Valid(user)||!Available(instance,anchor)||!users.Add(user))return false;
                token=Guid.NewGuid().ToString("N");
                places[(instance,anchor)]=new Lease{User=user,Token=token};
                return true;
            }
        }
        public bool Holds(string instance,string anchor,string user,string token)
        {
            lock(gate)return places.TryGetValue((instance,anchor),out var lease)&&lease.User==user&&lease.Token==token;
        }
        public bool Release(string instance,string anchor,string user,string token)
        {
            lock(gate)
            {
                if(!Holds(instance,anchor,user,token))return false;
                places.Remove((instance,anchor));users.Remove(user);return true;
            }
        }
    }

    public static class PlazaMotion
    {
        // Blender +Y shaft, travel along -X. Cross product with a downward radius gives +X rim velocity.
        public static float Wheel(float angle,float metres,float radius)
        {
            if(!(radius>0)||!(metres>=0)||float.IsInfinity(metres))return angle;
            return (angle+metres/radius*(180f/(float)Math.PI))%360f;
        }
        public static float Value(string kind,float amount,float seconds,double elapsed,float tilt)
        {
            if(kind=="tilt"||kind=="canopy")return -amount*Math.Max(0,Math.Min(1,tilt));
            if(!(seconds>0))return 0;
            double turn=(elapsed/seconds)%1.0;
            if(kind=="spin")return (float)((amount<0?360:-360)*turn);
            float wave=(float)Math.Sin(turn*Math.PI*2.0);
            if(kind=="pulse")return amount*wave;
            if(kind=="swing")return -amount*wave;
            return 0;
        }
    }
}
