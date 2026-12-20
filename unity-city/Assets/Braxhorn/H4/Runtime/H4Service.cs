using System;
using UnityEngine;
namespace Braxhorn.H4
{
    [DisallowMultipleComponent, RequireComponent(typeof(H4Rig),typeof(Rigidbody))]
    public sealed class H4Service : MonoBehaviour
    {
        public enum Phase { Idle, Approach, Prepare, Loading, Transport, CheckDrop, Unloading, Depart }
        [Tooltip("Punkty osi holownika w kolejności jazdy. Ostatni punkt to postój przy aucie.")]
        public Transform[] approach;
        [Tooltip("Ostatni punkt to postój holownika przy miejscu rozładunku.")]
        public Transform[] transport;
        public Transform[] depart;
        public LayerMask road = ~0, obstacles = ~0;
        [Range(1,12)] public float metresPerSecond = 4;
        public Phase State { get; private set; }
        public string Waiting { get; private set; }
        public H4Cargo Cargo { get; private set; }
        public bool Busy => State!=Phase.Idle;
        public event Action<H4Cargo> Delivered;
        public event Action<H4Cargo> Cancelled;
        public float Speed=>Busy && Waiting==null?travelSpeed:0;
        H4Equipment equipment;
        H4Rig rig;
        Rigidbody body;
        Transform[] path;
        int waypoint;
        float fraction, timer, travelSpeed, resume, lastSteer;
        float K => transform.lossyScale.x;
        Vector3 start, tangent;
        Pickup pickup;
        bool secured;
        readonly RaycastHit[] hits=new RaycastHit[48];
        readonly Collider[] overlaps=new Collider[96];
        void Awake()
        {
            body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            equipment=GetComponent<H4Equipment>();rig=GetComponent<H4Rig>();
            if(!rig.Bind())enabled=false;
        }
        static bool Valid(Transform[] list)
        {
            if(list==null || list.Length==0)return false;
            for(int i=0;i<list.Length;i++)if(!list[i] || Vector3.Dot(list[i].up,Vector3.up)<.999f)return false;
            return true;
        }
        public bool Dispatch(H4Cargo target)
        {
            if(!isActiveAndEnabled || Busy || !target || !rig || !rig.Ready || !Valid(approach) || !Valid(transport))return false;
            Vector3 scale=transform.lossyScale;
            if(K<.01f || Mathf.Abs(K-scale.y)>.001f || Mathf.Abs(K-scale.z)>.001f)return false;
            if(depart!=null&&depart.Length>0&&!Valid(depart))return false;
            if(!target.Reserve(this))return false;
            Cargo=target;timer=0;secured=false;pickup=target.geometry;Waiting=null;resume=0;
            Begin(approach,Phase.Approach);
            return true;
        }
        void Begin(Transform[] route, Phase next)
        {
            path=route;waypoint=0;fraction=0;travelSpeed=0;
            start=body.position;tangent=body.rotation*Vector3.forward;State=next;
        }
        void Hold(string reason)
        {
            Waiting=reason;travelSpeed=0;resume=Time.fixedTime+.25f;
        }
        bool Ignore(Transform other,bool ownCargo)
        {
            return other.IsChildOf(transform) || (ownCargo && Cargo && other.IsChildOf(Cargo.transform));
        }
        bool Ground(Vector3 point,out float y)
        {
            y=point.y;int n=Physics.RaycastNonAlloc(point+Vector3.up*(.45f*K), Vector3.down,hits,1.05f*K,road,QueryTriggerInteraction.Ignore);
            if(n>=hits.Length)return false;
            float best=float.PositiveInfinity;
            for(int i=0;i<n;i++)
            {
                RaycastHit h=hits[i]; if(Ignore(h.collider.transform,true) || h.distance>=best || h.normal.y<.95f)continue;
                best=h.distance;y=h.point.y;
            }
            return !float.IsInfinity(best);
        }
        bool Clear(Vector3 centre,Vector3 size,Quaternion rotation,bool ignoreTarget)
        {
            int n=Physics.OverlapBoxNonAlloc(centre,size*K*.5f,overlaps,rotation,obstacles,QueryTriggerInteraction.Ignore);
            if(n>=overlaps.Length)return false;
            for(int i=0;i<n;i++)if(!Ignore(overlaps[i].transform,ignoreTarget))return false;
            return true;
        }
        bool WorkArea()
        {
            float x=pickup.side, z=pickup.along;
            float margin=1.745f+Mathf.Abs(pickup.yaw)*1.6f;
            float lo=Mathf.Min(-1.3f,x-margin),hi=Mathf.Max(1.3f,x+margin);
            // Full side sweep of the car, the lowered frame, the jib and outriggers.
            float half=Mathf.Max(Cargo.halfLength+.045f+Mathf.Abs(pickup.yaw)*1.08f,2.14f);
            if(!Clear(transform.TransformPoint((hi+lo)/2,2.47f,z),
                new Vector3(hi-lo,4.59f,2*half),transform.rotation,true))return false;
            if(!Clear(transform.TransformPoint(x*.5f,3.54f,.5f),new Vector3(Mathf.Abs(x)+1.08f,2.22f,3.82f),transform.rotation,true))return false;
            for(int i=0;i<4;i++)
            {
                float side=i%2==0?-1:1;
                Vector3 c=transform.TransformPoint(side*1.82f,0,i<2?1.84f:-3.995f);
                if(!Ground(c,out float floor) || Mathf.Abs(floor-transform.position.y)>.038f*K)return false;
                Vector3 p=transform.TransformPoint(side*1.47f,.48f,i<2?1.84f:-3.995f);
                if(!Clear(p,new Vector3(1.05f,.91f,.38f),transform.rotation,true))return false;
            }
            return true;
        }
        bool Street(float fx, float fz,out float surface)
        {
            Vector3 c=transform.TransformPoint(fx,0,fz);
            surface=0;
            if(!Ground(c,out float h))return false;
            surface=(h-transform.position.y)/K;
            Quaternion rot=transform.rotation*Quaternion.Euler(0,-pickup.yaw*Mathf.Rad2Deg,0);
            for(int i=0;i<4;i++)
            {
                float w=i<2?pickup.trackFront:pickup.trackRear;
                Vector3 off=new Vector3(i%2==0?-w:w,0,i<2?pickup.wheelbase:-pickup.wheelbase)*(.5f*K);
                if(!Ground(c+rot*off,out float foot) || Mathf.Abs(foot-h)>K*.025f)return false;
            }
            return Mathf.Abs(surface)<=.12f;
        }
        bool Configure()
        {
            Vector3 loc=transform.InverseTransformPoint(Cargo.Centre);
            pickup=Cargo.geometry;pickup.side=loc.x;pickup.along=loc.z;pickup.height=loc.y;
            pickup.yaw=-Vector3.SignedAngle(transform.forward,Cargo.transform.forward,Vector3.up)*Mathf.Deg2Rad;
            if(!pickup.Fits || Vector3.Dot(Cargo.transform.up,Vector3.up)<.9999f){Hold("Poza zasięgiem lub zły kąt");return false;}
            if(!Street(loc.x,loc.z,out float h)||Mathf.Abs(h-loc.y)>.033f){Hold("Nierówne podłoże");return false;}
            if(!WorkArea()){Hold("Brak miejsca na podpory lub żuraw");return false;}
            if(!Cargo.Secure(transform.rotation*Quaternion.Euler(0,-pickup.yaw*Mathf.Rad2Deg,0)))return false;
            secured=true;return true;
        }
        // Cubic Hermite route. Markers specify both position and direction of the road.
        void Drive(float dt)
        {
            if(!rig.motion.RoadSafe){Hold("Podpory rozłożone");return;}
            var node=path[waypoint];if(!node){Hold("Brak punktu trasy");return;}
            Vector3 dest=node.position;dest.y=start.y;
            float length=Vector3.Distance(dest,start);
            Vector3 a=tangent*length,b=node.forward*length; b.y=0;
            float remaining=(1-fraction)*length/K;
            float vmax=Mathf.Min(metresPerSecond,waypoint==path.Length-1?Mathf.Sqrt(8*remaining):metresPerSecond);
            travelSpeed=Mathf.MoveTowards(travelSpeed,Mathf.Max(.22f,vmax),dt*2.7f);
            float f=Mathf.Min(1,fraction+Mathf.Min(.145f,dt*travelSpeed)*K/Mathf.Max(length,.001f));
            Vector3 next=start+(dest-start)*(f*f*(3-2*f))+a*(f*(1-f)*(1-f))-b*(f*f*(1-f));
            Vector3 forward=(dest-start)*(6*f*(1-f))+a*(1-4*f+3*f*f)+b*(3*f*f-2*f);
            if(forward.sqrMagnitude<.00001f)forward=node.forward;
            Quaternion q=Quaternion.LookRotation(Vector3.ProjectOnPlane(forward,Vector3.up),Vector3.up);
            next.y=body.position.y;
            if(!Ground(next,out float height)||Mathf.Abs(height-next.y)>.115f*K){Hold("Brak przejazdu");return;}
            next.y=height;
            float angle=Vector3.SignedAngle(transform.forward,q*Vector3.forward,Vector3.up);
            if(Mathf.Abs(angle)>6f){Hold("Za ciasny zakręt");return;}
            float step=Vector3.Distance(next,body.position)/K;
            Vector3 look=next+q*Vector3.forward*(K*Mathf.Min(.65f,travelSpeed*.14f));
            if(!Clear(look+Vector3.up*(2.03f*K),new Vector3(3.08f,3.69f,9.1f),q,secured) ||
               !Clear(next+Vector3.up*(2.03f*K),new Vector3(3.08f,3.69f,9.1f),q,secured))
            {Hold("Przeszkoda na trasie");return;}
            fraction=f;
            float steer=Mathf.Clamp(Mathf.Atan2(angle*Mathf.Deg2Rad*4.62f,Mathf.Max(.01f,step))*Mathf.Rad2Deg,-32,32);
            lastSteer=Mathf.MoveTowards(lastSteer,steer,80*dt);
            body.position=next;body.rotation=q;
            transform.SetPositionAndRotation(next,q);
            rig.Roll(step,lastSteer);
            if(secured)Cargo.Place(transform,rig.motion.Cargo);
            if(f<1)return;
            start=next;tangent=q*Vector3.forward;fraction=0;
            if(++waypoint<path.Length)return;
            lastSteer=travelSpeed=0;rig.Roll(0,0);
            State=State==Phase.Approach?Phase.Prepare:State==Phase.Transport?Phase.CheckDrop:Phase.Idle;
        }
        void FixedUpdate()
        {
            if(!Busy || Time.fixedTime<resume)return;
            Waiting=null;
            if(State!=Phase.Depart && (!Cargo || !Cargo.isActiveAndEnabled || (!secured && !Cargo.StillParked)))
            { Cancel();return; }
            float dt=Time.fixedDeltaTime;
            if(equipment && !equipment.Authorize())
            {
                Waiting=equipment.DoorBlocked?"Przeszkoda przy drzwiach":"Domykanie drzwi / rozruch";
                return;
            }
            switch(State)
            {
                case Phase.Depart:case Phase.Approach:case Phase.Transport: Drive(dt);break;
                case Phase.Prepare:
                    if(Configure())State=Phase.Loading;
                    break;
                case Phase.CheckDrop:
                    if(!Street(pickup.side,pickup.along,out float y)||!WorkArea())
                    {Hold("Miejsce rozładunku zajęte");return;}
                    pickup.height=y;State=Phase.Unloading;break;
                case Phase.Loading:case Phase.Unloading:
                    if(!WorkArea()){Hold("Przeszkoda w strefie ruchu");return;}
                    bool load=State==Phase.Loading;
                    timer=Mathf.Clamp(timer+(load?dt:-dt),0,Motion.End);
                    rig.Apply(pickup,timer);
                    Cargo.Place(transform,rig.motion.Cargo);
                    if(load && timer>=Motion.End)Begin(transport,Phase.Transport);
                    else if(!load && timer<=0)
                    {
                        var car=Cargo;Cargo=null;secured=false;car.Release(false);
                        if(depart!=null&&depart.Length>0)Begin(depart,Phase.Depart);else State=Phase.Idle;
                        Delivered?.Invoke(car);
                    }
                    break;
            }
        }
        public void Cancel()
        {
            if(!Busy)return;
            var car=Cargo;Cargo=null;State=Phase.Idle;Waiting=null;secured=false;timer=resume=0;
            if(car)car.Release(true);
            if(rig && rig.Ready)rig.Apply(Pickup.Reference,0);
            if(car)Cancelled?.Invoke(car);
        }
        void OnDisable(){ Cancel(); }
    }
}
