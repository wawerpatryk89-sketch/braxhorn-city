using UnityEngine;

// Fit the requested complete envelope inside the actual usable screen area.
// Geometry, scale and field of view stay unchanged. A confined room can make
// the request impossible; PelnyKadr reports the resulting frame honestly.
public sealed class BraxObozKadr
{
    const float K=BraxObozZawodnik.K;
    const int CollisionMask=~(1<<8); // Layer 29 still contains physical surfaces.
    readonly RaycastHit[] hits=new RaycastHit[64];
    readonly Collider[] overlaps=new Collider[32];
    static readonly float[] alternatives={0,20,-20,40,-40,65,-65,90,-90,120,-120,150,-150,180};
    Vector3 direction,centre;
    float distance;
    bool ready,warned;
    // Właściciel 19.12 (nagrania z APK #94): „trzęsie się obraz”. Środek kadru brał każde podbicie kroku, a kierunek
    // każde drgnięcie obrotu idącej postaci. Pion środka i żądany kierunek są wygładzane (0,35 s i 0,5 s).
    Vector3 gladkiKierunek; float gladkiPion; bool maGladkie;
    public bool PelnyKadr {get;private set;}
    public bool BrakMiejsca {get;private set;}
    public float WymaganyDystans {get;private set;}
    public float DostepnyDystans {get;private set;}
    public void Reset(){ready=false;warned=false;PelnyKadr=false;BrakMiejsca=false;maGladkie=false;}

    static Vector3 Corner(Bounds b,int i)=>b.center+new Vector3((i&1)==0?-b.extents.x:b.extents.x,
        (i&2)==0?-b.extents.y:b.extents.y,(i&4)==0?-b.extents.z:b.extents.z);
    static float Tangent(float vertical)=>Mathf.Max(.0001f,Mathf.Tan(Mathf.Clamp(vertical,.1f,179f)*Mathf.Deg2Rad*.5f));
    static void Basis(Vector3 dir,out Vector3 right,out Vector3 up)
    {
        var q=Quaternion.LookRotation(-dir,Vector3.up);right=q*Vector3.right;up=q*Vector3.up;
    }
    static Vector3 Ray(Vector3 dir,float tan,float aspect,Rect window)
    {
        Basis(dir,out var right,out var up);
        return dir-right*((2f*window.center.x-1f)*tan*aspect)-up*((2f*window.center.y-1f)*tan);
    }
    public static float Fit(Bounds bounds,Vector3 dir,float vertical,float aspect,float near,float fill)
        =>Fit(bounds,bounds.center,dir,vertical,aspect,near,new Rect(.07f,(1f-fill)*.5f,.86f,fill));
    public static float Fit(Bounds bounds,Vector3 focus,Vector3 dir,float vertical,float aspect,float near,Rect window)
    {
        dir=dir.normalized;Basis(dir,out var right,out var up);
        float need=0f,tan=Tangent(vertical);
        for(int i=0;i<8;i++)
        {
            var v=Corner(bounds,i)-focus;
            need=Mathf.Max(need,BraxObozKadrGeometria.FitCorner(Vector3.Dot(v,right),Vector3.Dot(v,up),
                Vector3.Dot(v,dir),tan,aspect,near,window.xMin,window.yMin,window.xMax,window.yMax));
        }
        return need;
    }
    public static Rect ViewportForGui(Rect gui,Rect pixels,float screenHeight,float fill)
    {
        var w=BraxObozKadrGeometria.WindowFromGui(gui.x,gui.y,gui.width,gui.height,
            pixels.x,pixels.y,pixels.width,pixels.height,screenHeight,fill);
        return Rect.MinMaxRect(w.Left,w.Bottom,w.Right,w.Top);
    }
    static Rect UsableGui(BraxGymPlayer player)
    {
        var r=BraxGui.BezpiecznyProstokat();float side=Mathf.Min(r.width,r.height);
        float top=.20f,bottom=.22f;
        if(player.seat){top=.12f;bottom=.19f;}
        else if(BraxObozWyscig.Trwa){top=.25f;bottom=.31f;}
        else if(BraxObozBieznia.Trwa){top=.36f;bottom=r.width<1.5f*side?.54f:.42f;}
        else if(BraxMinigra.Trwa){top=.25f;bottom=.31f;}
        return new Rect(r.xMin+.02f*side,r.yMin+top*side,r.width-.04f*side,
            Mathf.Max(.05f*side,r.height-(top+bottom)*side));
    }
    static bool Own(Collider c,Transform player)=>!c||c.transform==player||c.transform.IsChildOf(player);
    float Clearance(Vector3 origin,Vector3 dir,float range,float radius,Transform player)
    {
        if(range<=0f)return 0f;
        int n=Physics.SphereCastNonAlloc(origin,radius,dir,hits,range,CollisionMask,QueryTriggerInteraction.Ignore);
        float free=range;
        // NonAlloc results are unordered. A full buffer cannot be assumed to
        // contain the nearest physical hit, so retry that exceptional case.
        var list=n==hits.Length?Physics.SphereCastAll(origin,radius,dir,range,CollisionMask,QueryTriggerInteraction.Ignore):hits;
        if(list!=hits)n=list.Length;
        for(int i=0;i<n;i++)if(!Own(list[i].collider,player))
            free=Mathf.Min(free,BraxObozKadrGeometria.BeforeCollision(range,list[i].distance,.035f*K));
        return free;
    }
    bool ClearPosition(Vector3 point,float radius,Transform player)
    {
        int n=Physics.OverlapSphereNonAlloc(point,radius,overlaps,CollisionMask,QueryTriggerInteraction.Ignore);
        var list=n==overlaps.Length?Physics.OverlapSphere(point,radius,CollisionMask,QueryTriggerInteraction.Ignore):overlaps;
        if(list!=overlaps)n=list.Length;
        for(int i=0;i<n;i++)if(!Own(list[i],player))return false;
        return true;
    }
    float FreeDistance(Vector3 focus,Vector3 ray,float wanted,float radius,Transform player)
    {
        float length=ray.magnitude;
        float free=Clearance(focus,ray/length,wanted*length,radius,player)/length;
        // SphereCast does not detect a starting overlap. Explicitly verify
        // the chosen lens/near-plane volume and never force a near minimum.
        if(!ClearPosition(focus+ray*free,radius,player))return 0f;
        return free;
    }
    static bool Sight(Vector3 eye,Bounds bounds)
    {
        // A free lens position can still be behind a wall after a constrained move.
        var chest=bounds.center;
        var high=chest+Vector3.up*Mathf.Min(.58f*K,bounds.extents.y*.65f);
        return !Physics.Linecast(eye,chest,CollisionMask,QueryTriggerInteraction.Ignore) ||
               !Physics.Linecast(eye,high,CollisionMask,QueryTriggerInteraction.Ignore);
    }
    static Vector3 Turn(Vector3 from,Vector3 to,float dt)
    {
        float yaw=Mathf.Atan2(from.x,from.z)*Mathf.Rad2Deg,goal=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
        yaw=BraxObozKadrGeometria.StepAngle(yaw,goal,80f*dt)*Mathf.Deg2Rad;
        float pitch=Mathf.MoveTowards(Mathf.Asin(Mathf.Clamp(from.y,-1f,1f))*Mathf.Rad2Deg,
            Mathf.Asin(Mathf.Clamp(to.y,-1f,1f))*Mathf.Rad2Deg,45f*dt)*Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch));
    }
    static bool Fits(Camera camera,Bounds bounds,Rect window)
    {
        var q=Quaternion.Inverse(camera.transform.rotation);float tan=Tangent(camera.fieldOfView);
        for(int i=0;i<8;i++)
        {
            var v=q*(Corner(bounds,i)-camera.transform.position);
            if(!BraxObozKadrGeometria.FitsCorner(v.x,v.y,v.z,tan,camera.aspect,camera.nearClipPlane,
                window.xMin,window.yMin,window.xMax,window.yMax))return false;
        }
        return true;
    }

    public void Show(BraxGymPlayer player,Bounds bounds,Vector3 preferred,Transform apparatus,
        float fill=.62f,float minimum=0f,bool followHeading=false,Rect? usableGui=null)
    {
        if(!player||!player.view||preferred.sqrMagnitude<1e-6f)return;
        Camera cam=player.view;
        if(!ready)player.UstawWidocznoscGracza(false);
        float dt=Mathf.Min(Time.deltaTime,.1f),tan=Tangent(cam.fieldOfView);
        float radius=BraxObozKadrGeometria.NearPlaneRadius(cam.nearClipPlane,tan,cam.aspect,.115f*K);
        var window=ViewportForGui(usableGui??UsableGui(player),cam.pixelRect,Screen.height,fill);
        if(window.width<=0f||window.height<=0f){PelnyKadr=false;BrakMiejsca=true;return;}
        Vector3 focus=bounds.center;
        if(!ready||!maGladkie){gladkiPion=focus.y;gladkiKierunek=preferred.normalized;maGladkie=true;}
        else
        {
            gladkiPion=Mathf.Lerp(gladkiPion,focus.y,1f-Mathf.Exp(-dt/.35f));
            gladkiKierunek=Vector3.Slerp(gladkiKierunek,preferred.normalized,1f-Mathf.Exp(-dt/.5f));
        }
        focus.y=gladkiPion;preferred=gladkiKierunek;
        centre=ready?focus+Vector3.ClampMagnitude(Vector3.Lerp(centre,focus,1f-Mathf.Exp(-10f*dt))-focus,.13f*K):focus;
        Vector3 desired=preferred.normalized,selected=desired;
        Vector3 reference=ready?direction:desired;
        float best=float.NegativeInfinity;
        bool anyFull=false,kept=false;
        for(int elevation=0;elevation<3&&!kept;elevation++)
        for(int i=ready?-1:0;i<alternatives.Length&&!kept;i++)
        {
            if(elevation>0&&i<0)continue;
            Vector3 candidate=i<0?(followHeading?Turn(direction,desired,dt):direction):
                (Quaternion.AngleAxis(alternatives[i],Vector3.up)*desired+Vector3.up*(elevation*.32f)).normalized;
            if(Mathf.Abs(candidate.y)>.94f)continue;
            Vector3 ray=Ray(candidate,tan,cam.aspect,window);
            float need=Mathf.Max(minimum/ray.magnitude,Fit(bounds,centre,candidate,cam.fieldOfView,cam.aspect,
                cam.nearClipPlane+.08f*K,window)+.10f*K);
            float free=FreeDistance(centre,ray,need,radius,player.transform);
            bool full=free>=need-.0001f && Sight(centre+ray*need,bounds);anyFull|=full;
            float continuity=Vector3.Angle(reference,candidate)/180f;
            float preference=Vector3.Angle(desired,candidate)/180f;
            float score=full?10f-continuity-(followHeading?.45f:.08f)*preference:
                free/Mathf.Max(.01f,need)-continuity*.10f;
            if(score<=best)continue;
            best=score;selected=candidate;
            // Keep a collision-free current side. The ordinary frame uses
            // one candidate; alternatives are searched only when needed.
            if(full&&i<0)kept=true;
        }
        BrakMiejsca=!anyFull;
        if(BrakMiejsca&&!warned)
        {warned=true;Debug.LogWarning("OBÓZ · kamera: żadna sprawdzona pozycja nie mieści całego obrysu bez kolizji",apparatus);}
        Vector3 next=ready?Turn(direction,selected,dt):selected;
        Vector3 nextRay=Ray(next,tan,cam.aspect,window);
        float wanted=Mathf.Max(minimum/nextRay.magnitude,Fit(bounds,centre,next,cam.fieldOfView,cam.aspect,
            cam.nearClipPlane+.08f*K,window)+.10f*K);
        float available=FreeDistance(centre,nextRay,Mathf.Max(wanted,ready?distance:0f),radius,player.transform);
        WymaganyDystans=wanted*nextRay.magnitude;DostepnyDystans=available*nextRay.magnitude;
        float nextDistance=ready?BraxObozKadrGeometria.SmoothDistance(distance,wanted,available,dt):available;
        Vector3 position=centre+nextRay*nextDistance;
        if(ready)
        {
            // A changed HUD window may shift the optical centre sideways.
            // Bound that translation as well as the orbit's angular speed.
            position=Vector3.MoveTowards(cam.transform.position,position,12f*K*dt);
            var travel=position-cam.transform.position;
            if(travel.sqrMagnitude>.000001f)
            {
                float allowed=Clearance(cam.transform.position,travel.normalized,travel.magnitude,radius,player.transform);
                position=cam.transform.position+travel.normalized*allowed;
            }
        }
        if(anyFull&&(!ClearPosition(position,radius,player.transform)||!Sight(position,bounds)||
            (position-centre).sqrMagnitude<radius*radius))
        {
            // An editorial cut to the checked alternative avoids interpolating through the wall.
            next=selected;
            nextRay=Ray(next,tan,cam.aspect,window);
            float cut=Mathf.Max(minimum/nextRay.magnitude,Fit(bounds,centre,next,cam.fieldOfView,cam.aspect,
                cam.nearClipPlane+.08f*K,window)+.10f*K);
            position=centre+nextRay*cut;
            WymaganyDystans=DostepnyDystans=cut*nextRay.magnitude;
        }
        if(ClearPosition(position,radius,player.transform))
        {
            cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(-next,Vector3.up));
            direction=next;distance=Mathf.Max(0f,Vector3.Dot(position-centre,next));ready=true;
        }
        PelnyKadr=Fits(cam,bounds,window)&&ClearPosition(cam.transform.position,radius,player.transform)&&Sight(cam.transform.position,bounds);
    }
}
