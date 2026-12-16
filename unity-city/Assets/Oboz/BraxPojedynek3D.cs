using System;
using System.Collections.Generic;
using Braxhorn.Arena;
using UnityEngine;
using V = System.Numerics.Vector3;
using static BraxWalka25D;

// World-space animation and contact simulation for two live rigs. A venue supplies
// constrained displacement in metres, effects and a practice flag. No HUD or AI here.
public sealed class BraxPojedynek3D
{
    static readonly string[] Targets={"Head","Neck","Spine2","Hips","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg","LeftFoot","RightFoot","LeftArm","RightArm"};
    static readonly int[] Ends={1,2,3,3,6,7,8,9};
    static readonly float[] Radii={.16f,.19f,.215f,.19f,.133f,.133f,.095f,.095f};
    static readonly Quaternion ToForward=Quaternion.FromToRotation(Vector3.right,Vector3.forward);
    readonly Action<int,float> move;
    readonly Action<int,Zone,bool> impact;
    readonly float scale;
    readonly bool practice, campRest;
    readonly Action<int> attackStarted;
    readonly Rig[] rigs=new Rig[2];
    public Fighter this[int side]=>rigs[side].Player;
    public float Gap=>Vector3.Distance(rigs[0].Root.position,rigs[1].Root.position)/scale;
    public bool InPair=>holder>=0;
    public bool Knockout=>this[0].Hp<=0f||this[1].Hp<=0f;
    int holder=-1, pairIndex;
    float gripTime;
    bool connected;
    Pair pair;
    BraxTorChwytu trajectory;
    float entryGap, pairOrigin, pairDirection;
    readonly float leftLimit,rightLimit;
    public bool FacingRight(int side)=>rigs[side].Root.localPosition.x<rigs[1-side].Root.localPosition.x;
    public bool TakingExitStep(int side)=>rigs[side].ExitStep;
    public bool CombatStarted(int side)=>rigs[side].CombatStarted;

    // Only skeleton measurements are shared with free movement. Checking
    // contact outside a bout never creates a fighter, a score or an AI.
    internal class ContactBones
    {
        protected readonly Transform[] nodes;
        public readonly Transform[] Points=new Transform[Bones.Length], Body=new Transform[Targets.Length];
        public ContactBones(Transform model)
        {
            nodes=model.GetComponentsInChildren<Transform>(true);
            foreach(var bone in nodes)
            {
                if(!bone.name.StartsWith("mixamorig",StringComparison.Ordinal))continue;
                string key=bone.name.Substring("mixamorig".Length);
                int i=Array.IndexOf(Bones,key); if(i>=0)Points[i]=bone;
                i=Array.IndexOf(Targets,key); if(i>=0)Body[i]=bone;
            }
        }
        public bool Touches(Move move,float seconds,ContactBones target,float unitsPerMetre)
        {
            if(move==null)return false;
            foreach(var swing in move.Swings)
            {
                if(!swing.Open(seconds))continue;
                int i=swing.Bone;
                if(!Points[i])continue;
                var end=Points[i].position;
                var start=(i==2||i==3)&&Points[i+4]?Points[i+4].position:end;
                if(BodyContact(Point(start),Point(end),target,Radius(i),unitsPerMetre,Arm(i))!=Zone.None)return true;
            }
            return false;
        }
    }

    sealed class Rig : ContactBones
    {
        public readonly Fighter Player;
        public readonly Transform Root, Model;
        public readonly Vector3[] Previous=new Vector3[Bones.Length], Ankles=new Vector3[2];
        public readonly FighterDefinition Data;
        public AnimationClip Clip;
        public string Id;
        public float Time, Blend, Floor, Step, Yield, ContactDepth;
        public int ContactLimb=-1;
        public bool Fly;
        public bool ReverseDown;
        public readonly BraxAnimacjeWalki.Reactions Reactions;
        public BraxAnimacjeWalki.Timing Timing;
        public float Elapsed;
        public float Remaining=>Mathf.Max(0f,Timing.Duration-Elapsed);
        public bool Gesture=>Id=="AUTO_JOY"||Id=="AUTO_TAUNT"||Id=="AUTO_ANGER";
        public bool ExitStep;
        public float StillSeconds;
        public bool CombatStarted=true;
        readonly bool campRest, initiallyReady;
        readonly Dictionary<string,BraxObozCyklKroku> calmGaits=new Dictionary<string,BraxObozCyklKroku>();
        float calmFloor;
        readonly Vector3[] positions, scales;
        readonly Quaternion[] rotations;
        public Rig(FighterDefinition data,Transform model,float hp,bool training,bool campRest,bool initiallyReady) : base(model)
        {
            Player=new Fighter(For(data.id),hp,training); Data=data; Root=model.parent; Model=model;
            this.campRest=campRest; this.initiallyReady=initiallyReady;
            positions=new Vector3[nodes.Length]; scales=new Vector3[nodes.Length]; rotations=new Quaternion[nodes.Length];
            Reactions=new BraxAnimacjeWalki.Reactions(data.headReactions,data.bodyReactions);
        }
        string Key(string id)
        {
            if(campRest&&!CombatStarted)
            {
                if(id=="IDLE")return BraxObozCyklKroku.Rest;
                if(id=="WALK_FORWARD"||id=="WALK_BACK"||id=="APPROACH")return BraxObozCyklKroku.Walk;
                if(id=="RUN")return BraxObozCyklKroku.Run;
            }
            if(Data.id=="NINA" && id=="BLOCK_LOW")return "BLOCK";
            return id;
        }
        public bool Has(string id)
        {
            var item=Data.FindAction(Key(id));
            return item!=null && item.clip && item.clip.length>0f;
        }
        public bool Prepare(Rig other)
        {
            if(Player.Style==null || !Player.Style.Complete(Has,other.Has))return false;
            if(Data.id=="BOKSER"&&(Data.headReactions==null||Data.bodyReactions==null||
                Data.headReactions.Length!=3||Data.bodyReactions.Length!=3))return false;
            if(BraxAnimacjeWalki.UsesTProfile(Data.id)&&(Data.headReactions==null||Data.bodyReactions==null||
                Data.headReactions.Length!=4||Data.bodyReactions.Length!=2))return false;
            if(Data.headReactions!=null)foreach(var id in Data.headReactions)if(!Has(id))return false;
            if(Data.bodyReactions!=null)foreach(var id in Data.bodyReactions)if(!Has(id))return false;
            foreach(var bone in Points)if(!bone)return false;
            foreach(var bone in Body)if(!bone)return false;
            // v271 stores the front axis in the Stage track. Preserve the stage,
            // model and local bone transforms, including their original yaw.
            Play("IDLE",State.Free,true);
            var mesh=new Mesh(); float low=float.PositiveInfinity;
            foreach(var skin in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!skin.sharedMesh)continue;
                skin.BakeMesh(mesh);
                var local=Root.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                foreach(var v in mesh.vertices)low=Mathf.Min(low,local.MultiplyPoint3x4(v).y);
            }
            UnityEngine.Object.Destroy(mesh);
            if(float.IsInfinity(low)||float.IsNaN(low))return false;
            Floor=.004f-low; Sample();
            if(campRest&&!initiallyReady)
            {
                // The ordinary Rokoko takes retain their full native loop. A
                // camp bout starts in the same stance as a briefing or queue.
                foreach(var key in new[]{BraxObozCyklKroku.Rest,BraxObozCyklKroku.Walk,BraxObozCyklKroku.Run})
                {
                    var action=Data.FindAction(key);
                    if(action==null||!action.clip||action.clip.length<.05f)return false;
                    var gait=BraxObozCyklKroku.Measure(action.clip,Model,Model.localScale,Body[10],Body[11],Body[3],Body[8],Body[9],Root.forward,key!=BraxObozCyklKroku.Rest);
                    if(gait==null)return false;
                    calmGaits.Add(key,gait);
                }
                CombatStarted=false;
                Play("IDLE",State.Free,true);
                mesh=new Mesh(); low=float.PositiveInfinity;
                foreach(var skin in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if(!skin.sharedMesh)continue;
                    skin.BakeMesh(mesh);
                    var local=Root.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                    foreach(var v in mesh.vertices)low=Mathf.Min(low,local.MultiplyPoint3x4(v).y);
                }
                UnityEngine.Object.Destroy(mesh);
                if(float.IsInfinity(low)||float.IsNaN(low))return false;
                calmFloor=.004f-low;
                Sample();
            }
            Remember(); return true;
        }
        public void ActivateCombat()
        {
            if(CombatStarted)return;
            CombatStarted=true;
            if(Player.Free)SetClip("IDLE");
        }
        public void Play(string id,State state,bool instant=false)
        {
            Player.Enter(state);
            if(state!=State.Down&&state!=State.Out)ReverseDown=false;
            SetClip(id,instant);
        }
        public void SetClip(string id,bool instant=false)
        {
            for(int i=0;i<nodes.Length;i++)
            {
                positions[i]=nodes[i].localPosition; rotations[i]=nodes[i].localRotation; scales[i]=nodes[i].localScale;
            }
            Id=id; string key=Key(id); Clip=Data.FindAction(key).clip;
            Timing=calmGaits.ContainsKey(key)?new BraxAnimacjeWalki.Timing(Clip.length):BraxAnimacjeWalki.For(Player.Style.Id,id,Clip.length);
            Time=Elapsed=Step=Yield=StillSeconds=0f; ContactLimb=-1; ExitStep=false;
            Blend=instant?1f:0f;
            Sample(); Remember();
        }
        public void Remember()
        {
            for(int n=0;n<Points.Length;n++)Previous[n]=Points[n].position;
            Ankles[0]=Body[8].position; Ankles[1]=Body[9].position;
        }
        public void Sample()
        {
            BraxObozCyklKroku gait=null;
            bool calm=!CombatStarted&&calmGaits.TryGetValue(Key(Id),out gait);
            float source=calm&&Id=="WALK_BACK"?Clip.length-Time:Time;
            Clip.SampleAnimation(Model.gameObject,source);
            Model.localRotation=calm?gait.Facing:ToForward*Model.localRotation;
            // Recenter the lateral approaches in a few authored v271 takes.
            // Only yaw changes. Sweeps, contact radii and damage remain physical.
            if(Player.Attack!=null)
            {
                float yaw=0f;
                if(Data.id=="KROV")yaw=Id=="HEAVY_PUNCH"?-18f:Id=="ELBOW"?-23f:0f;
                if(Data.id=="NINA"&&Id=="CRESCENT_KICK")yaw=11f;
                if(yaw!=0f)
                {
                    float blend=Mathf.Clamp(Mathf.Min(Time,Clip.length-Time)*5f,0f,1f);
                    Model.localRotation=Quaternion.Euler(0f,yaw*blend,0f)*Model.localRotation;
                }
            }
            Model.localPosition=calm?gait.Offset(source/Clip.length)+Vector3.up*calmFloor:ToForward*Model.localPosition+Vector3.up*Floor;
            if(ReverseDown&&(Player.Phase==State.Down||Player.Phase==State.Out))
                RotatePose();
            if(Blend<1f)
            {
                float w=Mathf.SmoothStep(0f,1f,Blend);
                for(int i=0;i<nodes.Length;i++)
                {
                    var bone=nodes[i];
                    bone.localPosition=Vector3.Lerp(positions[i],bone.localPosition,w);
                    bone.localRotation=Quaternion.Slerp(rotations[i],bone.localRotation,w);
                    bone.localScale=Vector3.Lerp(scales[i],bone.localScale,w);
                }
            }
        }
        static readonly Quaternion HalfTurn=Quaternion.Euler(0f,180f,0f);
        void RotatePose()
        {
            Model.localRotation=HalfTurn*Model.localRotation;
            Model.localPosition=HalfTurn*Model.localPosition;
        }
        public void ChangeSide(bool faceRight)
        {
            // Preserve the last sampled world pose at the orientation change.
            Root.localRotation=Quaternion.Euler(0f,faceRight?90f:-90f,0f);
            RotatePose();
        }
        public void Advance(float dt,float gap)
        {
            Elapsed+=dt;
            float blendSeconds=Player.Phase==State.Hit?.055f:
                BraxAnimacjeWalki.UsesTProfile(Data.id)&&Player.Phase==State.Rising?.22f:.095f;
            Blend=Mathf.Min(1f,Blend+dt/blendSeconds);
            if(Player.Free && !Gesture && !ExitStep)Elapsed%=Timing.Duration;
            else Elapsed=Mathf.Min(Elapsed,Timing.Duration);
            // Collision probes use source seconds. Input buffering and venue
            // movement use elapsed seconds, including the faster recovery.
            Time=Timing.Sample(Elapsed,Clip.length);
            Sample();
            if(!CombatStarted&&calmGaits.ContainsKey(Key(Id)))return;
            // Bound root travel, never rotate individual joints to aim a strike.
            var hip=Root.InverseTransformPoint(Body[3].position);
            var off=Vector3.zero;
            // A paired take can send the receiver to the side. Preserve the
            // depth already in its skeleton, including the matching down pose.
            if(Player.Phase!=State.Paired&&Player.Phase!=State.Down&&Player.Phase!=State.Out)
                off.x=(Mathf.Clamp(hip.x,-.15f,.15f)-hip.x)*Blend;
            off.z=Mathf.Clamp(hip.z,-.28f,Mathf.Clamp(gap-.54f,0f,.38f))-hip.z;
            Model.localPosition+=off;
            if(ContactLimb>=0)
            {
                float travel=Root.InverseTransformPoint(Points[ContactLimb].position).z-ContactDepth;
                // Withdraw the body as a unit when an extended limb reaches a surface.
                Yield=Mathf.Max(Mathf.MoveTowards(Yield,0f,dt*2.8f),Mathf.Clamp(travel,0f,.32f));
                Model.localPosition-=Vector3.forward*Yield;
                if(travel<=0f&&Yield<=.0001f)ContactLimb=-1;
            }
        }
        public void Touch(int bone)
        {
            ContactLimb=bone;
            ContactDepth=Root.InverseTransformPoint(Points[bone].position).z;
        }
        public bool Ended=>Elapsed>=Timing.Duration;
    }

    public BraxPojedynek3D(float unitsPerMetre,bool training,Action<int,float> displacement,Action<int,Zone,bool> onHit,
        float leftLimit=float.NegativeInfinity,float rightLimit=float.PositiveInfinity,bool campRest=false,Action<int> onAttackStarted=null)
    {
        this.leftLimit=leftLimit;this.rightLimit=rightLimit; this.campRest=campRest; attackStarted=onAttackStarted;
        scale=unitsPerMetre; practice=training; move=displacement; impact=onHit;
    }
    public bool Begin(FighterDefinition first,Transform modelA,FighterDefinition second,Transform modelB,float firstHp,
        bool firstCombatStarted=false,bool secondCombatStarted=false)
    {
        if(!first||!second||!modelA||!modelB||!modelA.parent||!modelB.parent)return false;
        rigs[0]=new Rig(first,modelA,firstHp,practice,campRest,firstCombatStarted);
        rigs[1]=new Rig(second,modelB,100f,practice,campRest,secondCombatStarted);
        return rigs[0].Prepare(rigs[1]) && rigs[1].Prepare(rigs[0]);
    }

    public void Walk(int side,float distance,bool run,bool guard,bool low)
    {
        var rig=rigs[side]; var f=rig.Player;
        if(!f.Free||InPair||Knockout)return;
        // A scheduled bout does not raise an automatic guard just by entering
        // the ring. The first accepted strike or physical hit changes stance.
        guard=guard&&rig.CombatStarted;
        f.Guard=guard; f.Low=guard&&low;
        string id="IDLE";
        if(guard)id=low?"BLOCK_LOW":"BLOCK";
        else if((rig.Gesture||rig.ExitStep)&&Mathf.Abs(distance)<=.000001f)return;
        else if(Mathf.Abs(distance)>.000001f)
        {
            var start=rig.Root.position;
            move(side,distance);
            if((rig.Root.position-start).sqrMagnitude>1e-10f)
            {
                bool far=Gap>(rig.Id=="APPROACH"?2.1f:2.4f);
                id=distance<0f?"WALK_BACK":run?"RUN":far?"APPROACH":"WALK_FORWARD";
            }
        }
        if(id!=rig.Id)rig.SetClip(id);
    }

    public bool Press(int side,Button button,bool forward=false,bool guard=false,bool grab=false)
    {
        var rig=rigs[side]; var f=rig.Player;
        if(Knockout)return false;
        if(InPair)
        {
            if(!connected&&side!=holder&&(button==Button.Dodge||button==Button.Grab))
            {
                Release(); move(side,-.14f);
                return true;
            }
            return false;
        }
        if(button==Button.Dodge||button==Button.Retreat)
        {
            if(!f.Free)return false;
            rig.Play(button==Button.Dodge?"LEAN":f.Style.Retreat,State.Evade);
            return true;
        }
        if(grab&&(button==Button.P1||button==Button.P2))
            return TryPair(side,button==Button.P1?0:1);
        var attack=f.Style.Choose(button,forward,guard,Gap);
        if(attack==null)return false;
        if(!f.Free)return f.Queue(attack,rig.Remaining);
        return Strike(side,attack);
    }

    bool Strike(int side,Move attack)
    {
        var r=rigs[side];
        if(!this[1-side].Targetable||!r.Player.Start(attack))return false;
        r.ActivateCombat();
        r.SetClip(attack.Clip);
        attackStarted?.Invoke(side);
        r.Step=Mathf.Clamp(Gap-attack.Distance,0f,.19f);
        return true;
    }

    void Release()
    {
        holder=-1; connected=false;
        foreach(var r in rigs)r.Play("IDLE",State.Free);
    }
    bool TryPair(int side,int index)
    {
        var opponent=this[1-side];
        if(!this[side].Free||!opponent.Targetable||opponent.Phase==State.Evade||opponent.Phase==State.Strike)return false;
        if(Gap>.94f)return false;
        if(index<0||index>=this[side].Style.Throws.Length)return false;
        pair=this[side].Style.Throws[index];
        // A throw needs both actual takes, its terminal receiver pose and the
        // entry hold. Missing pairs leave both fighters in their current state.
        if(!rigs[side].Has(pair.Actor)||!rigs[1-side].Has(pair.Other)||!rigs[1-side].Has(pair.Down)||
            !rigs[side].Has("CLINCH_HOLD")||!rigs[1-side].Has("CLINCH_HOLD"))return false;
        trajectory=BraxTorChwytu.For(pair.Actor);
        if(trajectory==null)return false;
        holder=side; pairIndex=index;
        rigs[side].ActivateCombat();
        attackStarted?.Invoke(side);
        connected=false; gripTime=0f;
        foreach(var r in rigs)r.Play("CLINCH_HOLD",State.Grip);
        return true;
    }
    void PairStep(float dt)
    {
        int other=1-holder;
        var a=rigs[holder]; var b=rigs[other];
        gripTime+=dt;
        if(!connected)
        {
            move(holder,Mathf.Clamp(Gap-.62f,0f,dt*1.8f));
            a.Advance(dt,Gap); b.Advance(dt,Gap);
            if(gripTime<.24f)return;
            // A wall, a missed reach or a break can prevent the two poses locking.
            bool touch=false;
            for(int k=0;k<2;k++)
                if(Contact(a.Points[k].position,a.Points[k].position,b,.125f,true)!=Zone.None ||
                   Contact(b.Points[k].position,b.Points[k].position,a,.125f,true)!=Zone.None)touch=true;
            if(!touch||Gap>.74f){Release();return;}
            connected=true;
            pairDirection=FacingRight(holder)?1f:-1f;
            pairOrigin=(a.Root.localPosition.x+b.Root.localPosition.x)*.5f;
            entryGap=Gap;
            a.Play(pair.Actor,State.Paired); b.Play(pair.Other,State.Paired);
            b.Timing=a.Timing;
            return;
        }
        // The two authored clips share a clock. Clamp the shorter terminal sample.
        a.Advance(dt,Gap); b.Advance(dt,Gap);
        FollowPair(a,b);
        if(!a.Ended||!b.Ended)return;
        if(FacingRight(holder)!=(pairDirection>0f))
        {
            a.ChangeSide(FacingRight(holder));
            b.ChangeSide(FacingRight(other));
            b.ReverseDown=true;
        }
        bool finisher=pairIndex==2;
        a.ActivateCombat(); b.ActivateCombat();
        b.Player.Damage(finisher?8f:12f,practice);
        if(!finisher)a.Player.Charge(15);
        impact(holder,Zone.Body,false);
        holder=-1; connected=false;
        // These two finishers end with the throw. The ground-combo set
        // exists in the library, but belongs to neither of these sequences.
        if(finisher&&b.Player.Hp>0f)
        {
            a.Play("WALK_BACK",State.Free);
            a.ExitStep=true;
            b.Play("GETUP",State.Rising);
        }
        else
        {
            a.Play("IDLE",State.Free);
            b.Play(pair.Down,b.Player.Hp>0f?State.Down:State.Out);
        }
    }

    void FollowPair(Rig a,Rig b)
    {
        float phase=a.Elapsed/a.Timing.Duration;
        trajectory.Position(phase,entryGap,Mathf.SmoothStep(0f,1f,a.Blend),out float first,out float second);
        float x=pairOrigin+first*pairDirection;
        float y=pairOrigin+second*pairDirection;
        // Constrain the entire take as one unit. Never clamp just one actor
        // against a rope: that separates the hands from the other body.
        float shift=Mathf.Max(0f,leftLimit-Mathf.Min(x,y))+Mathf.Min(0f,rightLimit-Mathf.Max(x,y));
        a.Root.localPosition=new Vector3(Mathf.Clamp(x+shift,leftLimit,rightLimit),0f,0f);
        b.Root.localPosition=new Vector3(Mathf.Clamp(y+shift,leftLimit,rightLimit),0f,0f);
    }

    static V Point(Vector3 p)=>new V(p.x,p.y,p.z);
    static bool Arm(int bone)=>bone==0||bone==1||bone==4||bone==5||bone==8;
    static float Radius(int bone)=>bone==8?.13f:bone==2||bone==3||bone>=6?.11f:.095f;
    static Zone BodyContact(V a,V b,ContactBones other,float radius,float scale,bool upperOnly)
    {
        float min=float.PositiveInfinity; Zone zone=Zone.None;
        // A rising fist or elbow may brush a thigh on its way up. Only a
        // subsequent torso/head contact can score that punch or be blocked.
        for(int n=0;n<(upperOnly?4:Ends.Length);n++)
        {
            if(!other.Body[n]||!other.Body[Ends[n]])continue;
            V c=Point(other.Body[n].position),d=Point(other.Body[Ends[n]].position);
            float depth=Distance(a,b,c,d)-(Radii[n]+radius)*scale;
            if(depth>0f||depth>=min)continue;
            min=depth; zone=n==0?Zone.Head:n>=4?Zone.Leg:Zone.Body;
        }
        // The shoulder line fills the space between the neck and each deltoid.
        for(int k=10;k<=11;k++)
        {
            if(!other.Body[k]||!other.Body[2])continue;
            float depth=Distance(a,b,Point(other.Body[k].position),Point(other.Body[2].position))-(radius+.135f)*scale;
            if(depth<=0f&&depth<min){zone=Zone.Body;min=depth;}
        }
        return zone;
    }
    Zone Contact(Vector3 from,Vector3 to,Rig other,float radius,bool upperOnly=false)
    {
        V a=Point(from),b=Point(to);
        var zone=BodyContact(a,b,other,radius,scale,upperOnly);
        if(other.Player.Guard)
        {
            // A real contact on the blocking forearm also stops a strike that
            // would have passed outside the head or trunk.
            for(int k=0;k<2;k++)
                if(Distance(a,b,Point(other.Points[k].position),Point(other.Points[k+4].position))<=(radius+.087f)*scale)
                    return Zone.Body;
        }
        return zone;
    }
    readonly struct ContactEvent
    {
        public readonly Zone Region;
        public readonly Move Attack;
        public readonly bool Blocked;
        public readonly int Limb,SwingIndex;
        public ContactEvent(Zone region,Move attack,bool blocked,int limb,int swingIndex)
        { Region=region; Attack=attack; Blocked=blocked; Limb=limb; SwingIndex=swingIndex; }
    }
    ContactEvent DetectContact(int side)
    {
        var a=rigs[side]; var b=rigs[1-side]; var f=a.Player;
        var attack=f.Attack;
        if(attack==null||!b.Player.Targetable)return default;
        ContactEvent result=default;
        for(int n=0;n<attack.Swings.Length;n++)
        {
            var swing=attack.Swings[n];
            if(!f.Available(n)||!swing.Open(a.Time)||a.Blend<1f)continue;
            int k=swing.Bone;
            var from=a.Previous[k]; var to=a.Points[k].position; var delta=to-from;
            if((k==6||k==7) && a.Root.InverseTransformPoint(to).y<.70f)continue;
            // Rasteira crosses the ankle sideways. On the second half of
            // this arc the foot can already be travelling back towards the hip.
            bool sweep=attack.Clip=="CRESCENT_KICK"&&k==3 &&
                a.Root.InverseTransformPoint(to).z>.42f && Mathf.Abs(delta.x*a.Root.forward.z-delta.z*a.Root.forward.x)>.0005f*scale;
            if(delta.sqrMagnitude<1e-10f||(!sweep&&Vector3.Dot(delta,a.Root.forward)<-.0015f*scale))continue;
            var zone=Contact(from,to,b,Radius(k),Arm(k));
            if(zone==Zone.None && (k==2||k==3) && a.Root.InverseTransformPoint(to).z>.32f)
            {
                // A roundhouse can cross the guard with the ankle or shin
                // even when the toe has already passed the far shoulder.
                var ankle=a.Body[6+k].position;
                zone=Contact(a.Ankles[k-2],ankle,b,.105f);
                if(zone==Zone.None)zone=Contact(ankle,a.Points[4+k].position,b,.092f);
            }
            if(zone==Zone.None)continue;
            bool blocked=b.Player.Blocks(zone);
            if(!f.Register(n,blocked))continue;
            a.Touch(k);
            result=new ContactEvent(zone,attack,blocked,k,n);
            break;
        }
        a.Remember();
        return result;
    }

    void ApplyContact(int side,ContactEvent hit)
    {
        if(hit.Region==Zone.None)return;
        var other=rigs[1-side]; var f=other.Player;
        rigs[side].ActivateCombat(); other.ActivateCombat();
        impact(side,hit.Region,hit.Blocked);
        if(hit.Blocked){f.Charge(4);return;}
        f.Damage(hit.Attack.Damage,practice);
        // Interrupts clear the old move and its pending input on this side only.
        if(f.Hp<=0f){other.Play("KO",State.Out);return;}
        // Falling makes the receiver untargetable. Launch only on contact with
        // the final swing, even when an earlier strike missed or was blocked.
        bool special=hit.Attack==this[side].Style.Special;
        bool knockdown=special ? hit.SwingIndex==hit.Attack.Swings.Length-1
                               : hit.Attack.Damage>=11f && f.Hp<35f && !practice;
        if(knockdown)
        {
            other.Fly=special;
            other.Play(other.Fly?"FLY":"FALL",State.Falling); return;
        }
        bool combo=hit.Attack==this[side].Style.Combo;
        string id=other.Reactions.Select(combo,hit.Region==Zone.Head,hit.Limb%2==0);
        other.Play(id,State.Hit);
    }

    void Finish(int side)
    {
        var r=rigs[side]; var f=r.Player;
        if(!r.Ended||InPair)return;
        if(f.Free)
        {
            if(r.Gesture||r.ExitStep)r.SetClip("IDLE");
            return;
        }
        switch(f.Phase)
        {
            case State.Out:
                // Pitbull's own recovery includes the landing transition.
                // Do not skip from its airborne fall to the final down pose.
                if(BraxAnimacjeWalki.UsesTProfile(r.Data.id)&&r.Id=="KO"){r.Play("LAND",State.Out);return;}
                if(BraxAnimacjeWalki.UsesTProfile(r.Data.id)&&r.Id=="LAND"){r.Play("KO_HOLD",State.Out);return;}
                if(r.Id=="KO")r.Play("KO_HOLD",State.Out);
                return;
            case State.Result:return;
            case State.Falling:
                r.Play(r.Fly?"FLY_LAND":"LAND",State.Landing);
                ShowGesture(1-side,"AUTO_JOY");
                return;
            case State.Rising:
                r.Play("IDLE",State.Free);
                ShowGesture(side,"AUTO_ANGER");
                return;
            case State.Landing:r.Play(r.Fly?"FLY_DOWN":"DOWN",State.Down);return;
            case State.Down:r.Play("GETUP",State.Rising);return;
        }
        bool finisher=f.CanFinish;
        var next=f.Queued;
        f.Enter(State.Free);
        if(finisher&&TryPair(side,2))return;
        if(next!=null&&Strike(side,next))return;
        r.SetClip("IDLE");
    }
    // Cosmetic actions are a variation of free stance. They never consume
    // an input, lock a fighter or interrupt an attack or defensive action.
    void ShowGesture(int side,string clip)
    {
        var r=rigs[side];
        if(r.CombatStarted&&r.Player.Free&&r.Id=="IDLE"&&Gap>1.6f&&this[1-side].Attack==null)
            r.SetClip(clip);
    }
    void SeparateTorso()
    {
        var a=rigs[0];var b=rigs[1];
        float gap=Gap;
        if(!a.Player.Targetable||!b.Player.Targetable)return;
        float deficit=0f;
        for(int n=2;n<=3;n++)
            deficit=Mathf.Max(deficit,.40f-Vector3.Dot(b.Body[n].position-a.Body[n].position,a.Root.forward)/scale);
        if(deficit<=.002f)return;
        move(0,-deficit*.5f);
        move(1,-Mathf.Max(0f,deficit-(Gap-gap)));
        if(Gap-gap<deficit)move(0,-(deficit-(Gap-gap)));
    }
    public void Step(float dt)
    {
        if(InPair){PairStep(dt);return;}
        for(int side=0;side<2;side++)
        {
            var r=rigs[side];var f=r.Player;
            if(f.Phase==State.Rising&&Gap<.60f)
            {
                float start=Gap, step=Mathf.Min(.60f-start,.65f*dt);
                move(side,-step);
                float remaining=step-(Gap-start);
                if(remaining>1e-5f)move(1-side,-remaining);
            }
            if(f.Attack!=null && r.Step>0f && r.Time<f.Attack.Swings[0].Peak)
            {
                float stride=Mathf.Min(r.Step,dt*1.5f);
                move(side,stride);r.Step-=stride;
            }
            if(f.Attack==f.Style.Combo)
            {
                // Step into close range for a knee or an elbow. Use the same
                // venue collision checks as a walking fighter, without snapping.
                foreach(var swing in f.Attack.Swings)
                    if(swing.Bone>=4 && r.Time>swing.Peak-.36f && r.Time<swing.Peak-.05f && Gap>.61f)
                        move(side,Mathf.Min(dt*.86f,Gap-.61f));
            }
            if(r.Gesture&&(Gap<=1.6f||this[1-side].Attack!=null))
                r.SetClip("IDLE");
            if(r.CombatStarted&&r.Id=="IDLE"&&f.Free&&Gap>2.4f&&this[1-side].Free)
            {
                r.StillSeconds+=dt;
                if(r.StillSeconds>=6f*r.Timing.Duration)ShowGesture(side,"AUTO_TAUNT");
            }
            else r.StillSeconds=0f;
            if(r.ExitStep)
            {
                // A single interruptible backward step. The host still resolves
                // the ropes, the cage wall, and any obstacles in world space.
                var before=r.Root.position;
                move(side,-Mathf.Min(dt,r.Remaining)*.7f/r.Timing.Duration);
                if((r.Root.position-before).sqrMagnitude<1e-10f)r.SetClip("IDLE");
            }
            if(f.Phase==State.Evade && r.Id==f.Style.Retreat)
            {
                float travelTime=r.Timing.Duration*.8f;
                float part=Mathf.Clamp(travelTime-r.Elapsed,0f,dt)/travelTime;
                if(part>0f)move(side,-1.05f*part);
            }
            if((r.Id=="KO"||r.Id=="FLY")&&r.Time<r.Clip.length*.65f)
                move(side,-.85f*dt*r.Clip.length/r.Timing.Duration);
            r.Advance(dt,Gap);
        }
        SeparateTorso();
        // Commit only after both sweeps, so a simultaneous counter survives.
        var first=DetectContact(0); var second=DetectContact(1);
        ApplyContact(0,first); ApplyContact(1,second);
        if(!Knockout){Finish(0);Finish(1);}
    }
    public float EndRound(int winningSide,bool last)
    {
        holder=-1;
        float wait=2f;
        for(int i=0;i<2;i++)
        {
            var r=rigs[i];
            if(r.Player.Hp>0f)
                r.Play(winningSide<0?"IDLE":i==winningSide?(last?"WIN_MATCH":"WIN_ROUND"):last?"LOSE_MATCH":"IDLE",State.Result);
            wait=Mathf.Max(wait,r.Remaining+.08f);
        }
        return wait;
    }
    public void ShowResult(float dt)
    {
        for(int i=0;i<2;i++){rigs[i].Advance(dt,Gap);Finish(i);}
    }
}
