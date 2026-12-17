using UnityEngine;

// Unity 6. Attach to WawerSalon, above the glTFast model root (local Y = 180°).
// Dimensions in metres in this component's frame. Only the two hinge nodes rotate.
[DisallowMultipleComponent]
public sealed class WawerSalon : MonoBehaviour
{
    [Tooltip("Opcjonalny korzeń gracza. W przeciwnym razie używany jest tag Player.")]
    public Transform player;

    const float EntranceZ = -12.85f;
    const float HalfWidth = 1.15f;
    const float OpenAt = 4.3f;
    const float HoldUntil = 5.1f;
    const float HoldSeconds = 1.15f;
    const float TravelSeconds = 0.68f;

    sealed class Wing
    {
        public Transform pivot;
        public Quaternion closed;
        public BoxCollider panel;
        public float sign, height;
        public bool suspended;
    }

    readonly Wing left = new Wing { sign = 1f };
    readonly Wing right = new Wing { sign = -1f };
    Transform taggedPlayer;
    float nextSearch, nextModelCheck, progress, hold;
    bool warned;

    // The controller can explicitly assign a new character after a respawn.
    public void SetPlayer(Transform actor)
    {
        player = actor;
        taggedPlayer = null;
        nextSearch = 0f;
    }

    Transform Actor()
    {
        if (player && player.gameObject.activeInHierarchy) return player;
        var gracz = BraxChampionsGry.Gracz;
        if (gracz && gracz.isActiveAndEnabled) return gracz.transform;
        if (taggedPlayer && taggedPlayer.gameObject.activeInHierarchy) return taggedPlayer;
        if (Time.unscaledTime < nextSearch) return null;
        nextSearch = Time.unscaledTime + 4f;
        var found = GameObject.FindWithTag("Player");
        taggedPlayer = found ? found.transform : null;
        return taggedPlayer;
    }

    bool Attach(Wing w, Transform pivot)
    {
        if (!pivot || !pivot.parent) return false;
        if (w.pivot == pivot && w.panel) return true;

        // Delay until glTFast has created the meshes below this hinge.
        var pieces = pivot.GetComponentsInChildren<MeshRenderer>(true);
        if (pieces.Length == 0) return false;
        var origin = transform.InverseTransformPoint(pivot.position);
        float low = float.PositiveInfinity, high = float.NegativeInfinity;
        foreach (var piece in pieces)
        {
            var b = piece.localBounds;
            var m = transform.worldToLocalMatrix * piece.transform.localToWorldMatrix;
            var c = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            float h = Mathf.Abs(m.m10)*e.x + Mathf.Abs(m.m11)*e.y + Mathf.Abs(m.m12)*e.z;
            low = Mathf.Min(low,c.y-h);
            high = Mathf.Max(high,c.y+h);
        }
        if (!(high-low > .2f)) return false;
        if (Mathf.Abs(origin.x+w.sign*HalfWidth) > .06f || Mathf.Abs(origin.z-EntranceZ) > .06f)
        {
            if (!warned) Debug.LogError("WawerSalon: sprawdź położenie zawiasów i obrót modelu Y=180°.",this);
            warned = true;
            return false;
        }

        w.pivot = pivot;
        w.closed = pivot.localRotation;
        w.height = high;
        // The authored panel extends from the hinge towards the centre in salon space.
        // Convert all axes, including reflected/scaled intermediate import transforms.
        var toDoor = pivot.worldToLocalMatrix * transform.localToWorldMatrix;
        Vector3 middle = new Vector3(origin.x+w.sign*HalfWidth*.5f,(low+high)*.5f,origin.z);
        var ex = toDoor.MultiplyVector(Vector3.right*(HalfWidth-.018f));
        var ey = toDoor.MultiplyVector(Vector3.up*(high-low-.018f));
        var ez = toDoor.MultiplyVector(Vector3.forward*.082f);
        if (!pivot.TryGetComponent<BoxCollider>(out w.panel))
            w.panel = pivot.gameObject.AddComponent<BoxCollider>();
        w.panel.isTrigger = false;
        w.panel.center = toDoor.MultiplyPoint3x4(middle);
        w.panel.size = Abs(ex)+Abs(ey)+Abs(ez);
        w.panel.enabled = true;
        w.suspended = false;
        return true;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));

    // Optional callback after GLTFast.InstantiateMainSceneAsync has completed.
    public bool ResolveDoors()
    {
        Transform l=null, r=null;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name=="Door_L") l=t;
            else if (t.name=="Door_R") r=t;
            if (l && r) break;
        }
        bool okL=Attach(left,l), okR=Attach(right,r);
        if (okL) Pose(left,okR?progress:1f);
        if (okR) Pose(right,okL?progress:1f);
        return okL && okR;
    }

    void Pose(Wing wing,float amount)
    {
        if (amount<=0f) { wing.pivot.localRotation=wing.closed; return; }
        var parent=wing.pivot.parent;
        var toParent=parent.worldToLocalMatrix*transform.localToWorldMatrix;
        Vector3 before=toParent.MultiplyVector(Vector3.right);
        Vector3 after=toParent.MultiplyVector(Quaternion.AngleAxis(wing.sign*90f*amount,Vector3.up)*Vector3.right);
        wing.pivot.localRotation=Quaternion.FromToRotation(before,after)*wing.closed;
    }

    static void Protect(Wing w,Vector3 relative,bool sameFloor,bool emergency)
    {
        // If the player spawns in the door path, do not push them with a moving leaf.
        // Restore the solid as soon as the open panel's capsule clearance is free.
        bool atPanel = sameFloor && Mathf.Abs(relative.x+w.sign*HalfWidth)<.54f &&
                       relative.z> -HalfWidth-.54f && relative.z<.54f;
        bool suspend = atPanel && (emergency || w.suspended);
        if (w.suspended!=suspend)
        {
            w.panel.enabled=!suspend;
            w.suspended=suspend;
        }
    }

    void Update()
    {
        if (!left.pivot || !right.pivot || !left.panel || !right.panel)
        {
            if (Time.unscaledTime < nextModelCheck) return;
            nextModelCheck=Time.unscaledTime+1.5f;
            if (!ResolveDoors()) return;
        }
        Transform who=Actor();
        Vector3 p=who?transform.InverseTransformPoint(who.position):Vector3.zero;
        p.z-=EntranceZ;
        bool sameFloor=who && p.y> -1.1f && p.y<Mathf.Max(left.height,right.height)+.25f;
        float d2=p.x*p.x+p.z*p.z;
        float radius=progress>0f ? HoldUntil : OpenAt;
        bool near=sameFloor && d2<radius*radius;
        bool emergency=!who || (sameFloor && Mathf.Abs(p.x)<1.76f && p.z> -1.82f && p.z<.68f && progress<1f);
        if (!who || near) hold=HoldSeconds;
        else hold=Mathf.Max(0f,hold-Time.deltaTime);
        float next=emergency ? 1f : Mathf.MoveTowards(progress,near || hold>0f ? 1f:0f,Time.deltaTime/TravelSeconds);
        Protect(left,p,sameFloor,emergency);
        Protect(right,p,sameFloor,emergency);
        if (next==progress) return;
        progress=next;
        float eased=progress*progress*(3f-2f*progress);
        Pose(left,eased);
        Pose(right,eased);
    }

    void OnDisable()
    {
        if (left.pivot && left.panel) { Pose(left,1f); left.panel.enabled=true; left.suspended=false; }
        if (right.pivot && right.panel) { Pose(right,1f); right.panel.enabled=true; right.suspended=false; }
        progress=1f;
    }
}
