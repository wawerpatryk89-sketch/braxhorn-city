using UnityEngine;
using System;

public sealed partial class BraxMmaAcademy
{
    // Współrzędne lokalne sali. Długości cykli w metrach po przeliczeniu na każdą sylwetkę.
    static readonly float[,] Stride={
        {1.80446f,3.56006f,0.67583f,0.41693f,0.25541f},
        {1.73559f,3.42418f,0.65004f,0.40101f,0.24566f},
        {1.63373f,3.22323f,0.61189f,0.37748f,0.23125f},
        {1.77808f,3.50801f,0.66595f,0.41083f,0.25168f},
        {1.68317f,3.32077f,0.63040f,0.38890f,0.23824f},
        {1.72206f,3.39749f,0.64497f,0.39789f,0.24375f},
        {1.86615f,3.68177f,0.69893f,0.43118f,0.26414f},
    };
    static Vector3 Point(float x,float z,float y=.014f){return new Vector3(x,y,z);}
    static readonly Vector3[][] Paths={
        new[]{Point(9.34f,10.68f,0.014f),Point(8.49f,10.44f,0.014f),Point(8.49f,8.058f,0.014f),Point(6.218f,8.058f,0.014f),Point(6.218f,7.12f,0.014f)}, // Dawid
        new[]{Point(15.64f,10.69f,0.014f),Point(14.58f,10.44f,0.014f),Point(14.58f,8.058f,0.014f),Point(6.218f,8.058f,0.014f),Point(6.218f,7.12f,0.014f)}, // Alan
        new[]{Point(-13.783f,18.35f,0.097f),Point(-12.69f,16.19f,0.097f),Point(-12.69f,15.09f,.097f),Point(-12.69f,14.68f,.014f),Point(-12.69f,12.752f,0.014f),Point(-7.533f,12.752f,0.014f),Point(-7.533f,7.12f,0.014f)}, // Kamil
        new[]{Point(-11.6f,17.35f,0.097f),Point(-12.69f,16.19f,0.097f),Point(-12.69f,15.09f,.097f),Point(-12.69f,14.68f,.014f),Point(-12.69f,12.752f,0.014f),Point(-7.533f,12.752f,0.014f),Point(-7.533f,7.12f,0.014f)}, // Marcel
        new[]{Point(10.12f,19.93f,0.08f),Point(9.26f,17.611f,0.08f),Point(7.93f,17.611f,.08f),Point(7.65f,17.611f),Point(6.218f,17.611f,0.014f),Point(6.218f,7.12f,0.014f)}, // Tymon
        new[]{Point(15.73f,14.77f,0.08f),Point(13.415f,17.611f,0.08f),Point(7.93f,17.611f,.08f),Point(7.65f,17.611f),Point(6.218f,17.611f,0.014f),Point(6.218f,7.12f,0.014f)}, // Leonard
        new[]{Point(-15.273f,12.666f,0.012f),Point(-12.69f,12.752f,0.014f),Point(-7.533f,12.752f,0.014f),Point(-7.533f,7.12f,0.014f)}, // Bruno

    };
    static readonly Vector3[] Entry={Point(0,7.12f),Point(0,9.09f),Point(0,9.39f,.134f),
        Point(0,9.71f,.256f),Point(0,10.03f,.378f),Point(0,10.35f,.5f),Point(0,10.69f,.617f),
        Point(0,11.24f,.628f),Point(0,13.12f,.628f)};
    int traveler=-1,leg;
    bool returning;
    float routeSpeed,travelCycle,settle,exitSide;
    Vector3 destination,detour;
    bool passAround;
    int EndIndex{get{return Paths[traveler].Length+Entry.Length;}}
    Vector3 Waypoint(int index)
    {
        var path=Paths[traveler];
        if(index<path.Length)return path[index];
        index-=path.Length;
        if(index>=Entry.Length)return destination;
        var result=Entry[index];
        if(returning&&exitSide!=0&&index<=2)
            result.x=exitSide*(index==2?.31f:index==1?.596f:1.23f);
        return result;
    }
    bool Passing(float x,float z)
    {
        return traveler>=0&&Roster&&Within(people[traveler+3].node.localPosition,x,z,2.64f);
    }
    bool Reserved(int who){return who>=3&&(traveler==who-3||(match.Active&&match.Id==who-3));}
    void PassPlayer(Vector3 a,Vector3 b)
    {
        Vector3 ab=b-a;ab.y=0;Vector3 ap=localUser-a;ap.y=0;
        float u=Vector3.Dot(ab,ap)/Mathf.Max(.001f,ab.sqrMagnitude);
        var near=a+ab*Mathf.Clamp01(u);
        passAround=u>0&&u<1&&D(near,localUser)<.92f;
        if(!passAround)return;
        Vector3 right=new Vector3(ab.z,0,-ab.x).normalized;
        if(Vector3.Dot(right,ap)>0)right=right*(-1);
        detour=InRing(near+right*1.38f);
        if(D(detour,localUser)<1.08f)detour=InRing(near-right*1.38f);
    }
    Vector3 previousPlayer;
    float pausedPath;
    void SelectTarget(Vector3 p)
    {
        Vector3 facing=transform.InverseTransformDirection(player.transform.forward);facing.y=0;
        facing=facing.sqrMagnitude>.001f?facing.normalized:new Vector3(0,0,1);
        destination=InRing(p+facing*1.72f);
        if(D(destination,p)<1.69f)destination=InRing(p-facing*1.72f);
        if(D(destination,p)<1.44f)
        {
            Vector3 inside=Point(0,15.6f,.628f)-p;inside.y=0;
            destination=InRing(p+inside.normalized*1.72f);
        }
        previousPlayer=p;
    }
    void Enter(int id)
    {
        traveler=id;leg=1;returning=false;settle=routeSpeed=travelCycle=pausedPath=0;
        var a=people[id+3];a.body.enabled=true;
        passAround=false;exitSide=0;SelectTarget(localUser);
        Tell(a.title.ToUpperInvariant()+"   •   IDZIE DO OKTAGONU");
    }
    void GoBack(int id)
    {
        if(traveler<0){traveler=id;leg=EndIndex;travelCycle=routeSpeed=0;}
        leg=Math.Min(EndIndex-1,Math.Max(0,leg-1));returning=true;settle=pausedPath=0;
        passAround=false;exitSide=0;previousPlayer=localUser;
        if(leg==EndIndex-1)PassPlayer(people[id+3].node.localPosition,Entry[Entry.Length-1]);
    }
    void MoveAthlete(int i,BraxMmaActor a,Vector3 delta,float distance,float speed,float dt,ref float phase)
    {
        delta.y=0;
        if(delta.sqrMagnitude>.00001f)
            a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,Quaternion.LookRotation(delta*(-1)),dt*345);
        float r=Mathf.Clamp01((speed-1.39f)/1.58f);
        r=r*r*(3-2*r);
        float stride=(1-r)*Stride[i-3,0]+r*Stride[i-3,1];
        phase=(phase+distance/stride)%1;
        var center=a.node.localPosition;
        float w=StairsWeight(center);
        if(w>.0001f)
        {
            float error=StairPhase(center.z,returning)-phase;
            error-=(float)Math.Floor(error+.5f);
            phase=(phase+1+Mathf.Clamp(error,-dt*1.28f,dt*1.28f)*w)%1;
        }
        a.Gait(phase,r,dt);
        Plant(a,returning,w);
    }
    void Travel(Vector3 p,float dt)
    {
        int id=traveler;
        var a=people[id+3];
        if(!returning&&(!Cage(p,0,15.6f,4.49f)||p.y<.25f||p.y>3)){FinishMatch(true);return;}
        var before=a.node.localPosition;
        if(returning&&exitSide==0&&leg>=Paths[id].Length&&leg<=Paths[id].Length+3&&
           Mathf.Abs(p.x)<1.02f&&p.z>=7.44f&&p.z<8.544f)
        {
            exitSide=Mathf.Abs(p.x)>.085f?(p.x<0?1:-1):(Paths[id][Paths[id].Length-1].x>0?1:-1);
        }
        bool inside=leg==(returning?EndIndex-1:EndIndex);
        if(!returning&&leg>=EndIndex&&(D(destination,p)<1.39f||D(destination,p)>7.84f))
        {
            SelectTarget(p);leg=EndIndex;settle=0;inside=true;
            PassPlayer(before,destination);
        }
        if(inside&&D(p,previousPlayer)>.0256f)
        {
            previousPlayer=p;PassPlayer(before,Waypoint(leg));
        }
        if(leg<0||leg>EndIndex)
        {
            settle+=dt;
            Vector3 aimAt=p-before;aimAt.y=0;
            var angle=returning||aimAt.sqrMagnitude<.001f?Quaternion.Euler(0,a.heading,0):Quaternion.LookRotation(aimAt*(-1));
            a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,angle,dt*302);
            if(settle<.34f)a.Sample(25,settle/.34f);
            else a.Sample(returning?19:24,Mathf.Clamp01((settle-.34f)/.48f));
            if(settle<(returning?.65f:.82f)||Quaternion.Angle(a.node.localRotation,angle)>3)return;
            traveler=-1;routeSpeed=0;
            if(returning){returning=false;a.last=-100;return;}
            foe=before;aim=startAim=aimAt.normalized;
            Sound(1);Tell("SPARING   •   "+a.title);return;
        }
        bool skirt=passAround&&inside;
        var goal=skirt?detour:Waypoint(leg);
        if(exitSide!=0&&leg==Paths[id].Length&&before.z>8.676f)
        {
            goal=Point(1.23f*exitSide,8.67f);
        }
        var direction=goal-before;float distance=direction.magnitude;
        if(inside&&D(before,p)<1.21f)
        {
            // Po ostatniej wymianie rywal może stać bardzo blisko gracza.
            // Wyjście zaczyna wtedy po stycznej, bez przecinania sylwetki.
            var away=before-p;away.y=0;float radius=away.magnitude;
            if(radius>.01f&&distance>.08f)
            {
                away=away.normalized;
                var tangent=new Vector3(away.z,0,-away.x);
                if(Vector3.Dot(tangent,direction)<0)tangent=tangent*(-1);
                float need=Mathf.Clamp((.97f-radius)*4,-.47f,1.35f);
                if(Vector3.Dot(away,direction.normalized)<need)
                {
                    direction=(tangent+away*need).normalized*distance;
                    goal=before+direction;
                }
            }
        }
        int prior=leg+(returning?1:-1);
        bool corridor=leg<Paths[id].Length+1&&leg>=0&&prior>=0&&D(Waypoint(prior),goal)>10.24f;
        float maxSpeed=corridor?Mathf.Min(3.43f,Mathf.Sqrt(.68f+9.86f*distance)):1.34f;
        bool stairs=Mathf.Abs(before.x)<.65f&&before.z>8.57f&&before.z<11.51f;
        if(stairs)maxSpeed=.872f;
        if(!skirt&&leg==(returning?0:EndIndex))maxSpeed=Mathf.Min(maxSpeed,Mathf.Sqrt(.04f+5*distance));
        // Wcześniejszy skręt tułowia przy narożniku. Zawodnik nie rusza biegiem tyłem.
        var head=direction.normalized;
        int after=leg+(returning?-1:1);
        if(!stairs&&distance<.48f&&(skirt||after>=0&&after<=EndIndex))
        {
            var outgoing=(Waypoint(skirt?leg:after)-goal).normalized;
            if(Vector3.Dot(head,outgoing)>-.67f)head=Vector3.Lerp(head,outgoing,.48f*(1-distance/.48f));
        }
        var face=head;face.y=0;
        float turn=face.sqrMagnitude>.001f?Quaternion.Angle(a.node.localRotation,Quaternion.LookRotation(face*(-1))):0;
        float alignment=Mathf.Clamp01((83-turn)/62);
        routeSpeed=Mathf.MoveTowards(routeSpeed,maxSpeed*alignment,dt*(routeSpeed>maxSpeed?5.8f:4.36f));
        // Chód i bieg siedmiu zawodników są nagrane w stronę lokalnego -Z.
        // Przy nagłym odwrocie wyzeruj bezwładność, zanim MoveAthlete obróci postać.
        var flat=direction;flat.y=0;
        if(flat.sqrMagnitude>.000001f && Vector3.Dot(a.node.localRotation*Vector3.back,flat.normalized)<.1f)
            routeSpeed=0;
        float amount=dt*routeSpeed;
        var next=Vector3.MoveTowards(before,goal,amount);
        if(D(next,p)<.64f&&D(next,p)<D(before,p)&&Mathf.Abs(next.y-p.y)<1.6f)
        {
            // Zwężenia przy furtce nie pozwalają wyminąć gracza bokiem.
            routeSpeed=0;pausedPath+=dt;
            if(inside&&!skirt)PassPlayer(before,Waypoint(leg));
            a.Sample(1,(life/3.63f)%1);
            if(!returning&&pausedPath>3.5f)FinishMatch(true);
            return;
        }
        pausedPath=0;a.node.localPosition=next;
        float traveled=Mathf.Sqrt(D(next,before));
        MoveAthlete(id+3,a,head,traveled,routeSpeed,dt,ref travelCycle);
        if((next-goal).sqrMagnitude<.000004f)
        {
            if(inside&&D(next,skirt?detour:Waypoint(leg))>.000004f)return;
            if(exitSide!=0&&leg==Paths[id].Length&&goal.z>8.6f)return;
            if(skirt)passAround=false;else leg+=returning?-1:1;
            if(!returning&&leg==EndIndex){SelectTarget(p);PassPlayer(next,destination);}
        }
    }
}
