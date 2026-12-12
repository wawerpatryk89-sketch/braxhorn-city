using UnityEngine;

// Fit a complete exercise in the usable part of the screen. Angles are
// relative to the apparatus. Never zoom into the athlete to avoid a handle.
public sealed class BraxObozKadr
{
    const float K=BraxObozZawodnik.K;
    readonly RaycastHit[] hits=new RaycastHit[48];
    static readonly float[] alternatives={0,180,45,-45,90,-90,135,-135};
    Vector3 direction,centre;
    float distance;
    bool ready;
    public void Reset(){ready=false;}

    public static float Fit(Bounds bounds,Vector3 dir,float vertical,float aspect,float near,float fill)
    {
        Quaternion camera=Quaternion.LookRotation(-dir,Vector3.up);
        Vector3 right=camera*Vector3.right,up=camera*Vector3.up;
        float tan=Mathf.Max(.1f,Mathf.Tan(vertical*Mathf.Deg2Rad*.5f));
        float d=0f;
        Vector3 ext=bounds.extents;
        for(int i=0;i<8;i++)
        {
            Vector3 v=new Vector3((i&1)==0?-ext.x:ext.x,(i&2)==0?-ext.y:ext.y,(i&4)==0?-ext.z:ext.z);
            float verticalNeed=Mathf.Abs(Vector3.Dot(v,up))/(tan*fill);
            float horizontalNeed=Mathf.Abs(Vector3.Dot(v,right))/(tan*Mathf.Max(.1f,aspect)*.86f);
            d=Mathf.Max(d,Vector3.Dot(v,dir)+Mathf.Max(near,Mathf.Max(verticalNeed,horizontalNeed)));
        }
        return d;
    }

    float Clearance(Vector3 target,Vector3 dir,float range,Transform player,Transform apparatus)
    {
        int n=Physics.SphereCastNonAlloc(target,.115f*K,dir,hits,range,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        float free=range;
        for(int i=0;i<n;i++)
        {
            var h=hits[i];var t=h.transform;
            if(!t||t.IsChildOf(player))continue;
            // Ignore only the target's own nearby surfaces. A column or a
            // second machine further down the ray must still block the shot.
            if(apparatus && t.IsChildOf(apparatus) && h.distance<1.15f*K)continue;
            free=Mathf.Min(free,Mathf.Max(0f,h.distance-.10f*K));
        }
        return free;
    }

    public void Show(BraxGymPlayer player,Bounds bounds,Vector3 preferred,Transform apparatus,float fill=.62f,float minimum=0f,bool followHeading=false)
    {
        Camera cam=player.view;
        if(!cam||preferred.sqrMagnitude<1e-6f)return;
        // A close wall in free walk may have left the rig in ShadowsOnly.
        if(!ready)player.UstawWidocznoscGracza(false);
        float step=Mathf.Min(Time.deltaTime,.1f);
        Vector3 focus=bounds.center;
        if(ready)
        {
            // Keep steady framing through reps, with limited lag during travel.
            Vector3 smooth=Vector3.Lerp(centre,focus,1f-Mathf.Exp(-10f*step));
            centre=focus+Vector3.ClampMagnitude(smooth-focus,.13f*K);
        }
        else centre=focus;
        Vector3 desired=preferred.normalized;
        // Static stations retain their chosen side. A running camera must
        // follow the tangent, including the transition out of the start.
        Vector3 previous=ready && followHeading ?
            Vector3.Slerp(direction,desired,1f-Mathf.Exp(-9f*step)) : direction;
        float near=cam.nearClipPlane+.16f*K;
        float chosenDistance=0f,best=-1f;
        Vector3 selected=desired;
        for(int i=ready?-1:0;i<alternatives.Length;i++)
        {
            Vector3 ray=i<0?previous:Quaternion.AngleAxis(alternatives[i],Vector3.up)*desired;
            float need=Mathf.Max(minimum,Fit(bounds,ray,cam.fieldOfView,cam.aspect,near,fill)+.16f*K);
            float free=Clearance(centre,ray,need,player.transform,apparatus);
            float ratio=free/need;
            if(ratio>best){best=ratio;selected=ray;chosenDistance=free;}
            if(ratio>=.999f)break;
        }
        if(best<.85f)
        {
            // Confined rooms with equipment at shoulder height. Look over it.
            for(int i=0;i<4;i++)
            {
                var ray=(Quaternion.AngleAxis(i*90f,Vector3.up)*desired+Vector3.up*.85f).normalized;
                float need=Mathf.Max(minimum,Fit(bounds,ray,cam.fieldOfView,cam.aspect,near,fill)+.16f*K);
                float free=Clearance(centre,ray,need,player.transform,apparatus);
                float ratio=free/need;
                if(ratio>best){best=ratio;selected=ray;chosenDistance=free;}
                if(ratio>=.999f)break;
            }
        }
        bool same=ready&&Vector3.Dot(direction,selected)>.9999f;
        direction=selected;
        float outward=same?Mathf.Max(chosenDistance,Mathf.Lerp(distance,chosenDistance,1f-Mathf.Exp(-5f*step))):chosenDistance;
        if(outward>chosenDistance+.005f)
            outward=Mathf.Min(outward,Clearance(centre,direction,outward,player.transform,apparatus));
        distance=Mathf.Max(near,outward);
        cam.transform.SetPositionAndRotation(centre+direction*distance,Quaternion.LookRotation(-direction,Vector3.up));
        ready=true;
    }
}
