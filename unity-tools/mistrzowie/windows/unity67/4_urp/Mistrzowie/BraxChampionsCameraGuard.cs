using UnityEngine;

// Exploration camera. The arm starts at the player-side pivot. All distances
// are Unity units. No blanket ceiling height or changes to global physics settings.
public sealed class BraxChampionsCameraGuard
{
    public const int Layer = 29;
    const int Mask = ~(1 << 8);
    const float Skin = .025f;
    const int MaxContacts = 1024;
    RaycastHit[] hits = new RaycastHit[24];
    Collider[] contacts = new Collider[12];
    Transform actor, vehicle;
    float radius;

    public static float Corner(float fov, float aspect, float clip)
    {
        float t = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
        return clip * Mathf.Sqrt(1f + t*t*(1f + aspect*aspect));
    }

    public void Begin(Camera view, Transform owner, Transform ownVehicle, float minimum = .26f)
    {
        actor = owner;
        vehicle = ownVehicle;
        // The existing near-plane helper switches to .15 beside a surface.
        // Keep the entire near rectangle inside the swept ball on ultrawide phones.
        radius = Mathf.Max(minimum, Corner(view.fieldOfView,view.aspect,BraxClaudeKamera.MinBlisko) + Skin);
    }

    bool Blocks(Collider c)
    {
        if (!c) return false;
#if BRAX_WINDOWS
        if (BraxPnieMM.Cienki(c)) return false;      // cienki pień nie spycha kamery w plecy bohatera: robi się przezroczysty (właściciel 28.12.2026, 18:22)
#endif
        var t = c.transform;
        return !(actor && t.IsChildOf(actor)) && !(vehicle && t.IsChildOf(vehicle));
    }

    int Touching(Vector3 p, float r)
    {
        for (;;)
        {
            int count = Physics.OverlapSphereNonAlloc(p,r,contacts,Mask,QueryTriggerInteraction.Ignore);
            if (count < contacts.Length) return count;
            if (count >= MaxContacts) return -1;
            System.Array.Resize(ref contacts, contacts.Length*2);
        }
    }

    bool Free(Vector3 p)
    {
        int count = Touching(p,radius);
        if (count < 0) return false;
        for (int i=0; i<count; ++i) if (Blocks(contacts[i])) return false;
        return true;
    }

    // SphereCast can miss a surface that already overlaps the origin. Move the
    // pivot to the near side of that surface first. A corner may need two axes.
    bool Correct(ref Vector3 p)
    {
        for (int pass=0; pass<4; ++pass)
        {
            int count=Touching(p,radius);
            if (count<0) return false;
            bool blocked=false, moved=false;
            for (int i=0; i<count; ++i)
            {
                var c=contacts[i];
                if (!Blocks(c)) continue;
                blocked=true;
                if (!(c is BoxCollider || c is SphereCollider || c is CapsuleCollider ||
                      (c is MeshCollider mc && mc.convex))) continue;
                var away=p-c.ClosestPoint(p);
                float gap=away.magnitude;
                if (gap<.0001f || gap>radius) continue;
                p+=away*((radius+Skin-gap)/gap);
                moved=true;
            }
            if (!blocked) return true;
            if (!moved) return false;
        }
        return Free(p);
    }

    // The first element of a NonAlloc hit buffer is not necessarily the nearest.
    // Retry if full. In a pathological stack, fail closed instead of using a partial set.
    float Sweep(Vector3 p,Vector3 dir,float limit,float r)
    {
        if (limit<.0001f) return 0f;
        int count;
        for (;;)
        {
            count = r>0f
                ? Physics.SphereCastNonAlloc(p,r,dir,hits,limit,Mask,QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(p,dir,hits,limit,Mask,QueryTriggerInteraction.Ignore);
            if (count<hits.Length) break;
            if (count>=MaxContacts) return 0f;
            System.Array.Resize(ref hits,hits.Length*2);
        }
        for (int i=0; i<count; ++i)
            if (Blocks(hits[i].collider))
                limit=Mathf.Min(limit,Mathf.Max(0f,hits[i].distance-Skin-(r>0f ? 0f : radius)));
        return limit;
    }

    // Start at the current body, not last frame's smoothed target. On stairs,
    // in a door and after teleport the old target can be in another room.
    public Vector3 Pivot(Vector3 current, Vector3 eased, Vector3 core)
    {
        var p=current;
        if (!Correct(ref p))
        {
            p=core;
            if (!Correct(ref p))
            {
                // The capsule normally contains the whole pivot ball. Search along
                // its axis if a ceiling, a seat or a concave mesh crosses the eye.
                p=core;
                for (int k=1; k<=6; ++k)
                {
                    var trial=core+Vector3.up*((k%2==0?-1:1)*((k+1)/2)*.16f);
                    if (Free(trial)) { p=trial; break; }
                }
            }
        }
        Vector3 delta=eased-p;
        float len=delta.magnitude;
        if (len<.001f || len>3f) return p;
        return Clip(p,eased);
    }

    public float Limit(Vector3 p, Vector3 dir, float desired)
    {
        if (desired<=.0001f || dir.sqrMagnitude<.5f) return 0f;
        float safe=Sweep(p,dir,desired,radius);
        // Also check the centre segment, including thin surfaces near the pivot.
        safe=Sweep(p,dir,safe,0f);
        if (safe<=0f || Free(p+dir*safe)) return safe;
        float lo=0f,hi=safe;
        for (int k=0;k<9;k++)
        {
            float mid=(lo+hi)*.5f;
            if (Free(p+dir*mid)) lo=mid; else hi=mid;
        }
        return Mathf.Max(0f,lo-Skin);
    }

    public Vector3 Clip(Vector3 pivot,Vector3 destination)
    {
        var d=destination-pivot;
        float len=d.magnitude;
        if (len<.0001f) return pivot;
        var dir=d/len;
        return pivot + dir*Limit(pivot,dir,len);
    }
}
