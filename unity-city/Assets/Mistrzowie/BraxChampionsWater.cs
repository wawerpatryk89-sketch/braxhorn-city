using System;
using UnityEngine;

// The six owner clips play on the original city Brax. All deck coordinates
// stay in the moving boat's frame, including during a paused climb.
public sealed class BraxChampionsWater : MonoBehaviour
{
    public static readonly string[] Clips = { "WaterSwim", "WaterTread", "WaterEdge", "WaterLadder", "WaterPull", "WaterDive" };
    // Two rungs per 0.767 s cycle. The supplied clip lifts Brax 0.687 world units.
    public const float RungPitch = .3433f;
    public static bool Loop(string name) => name == "WaterSwim" || name == "WaterTread" || name == "WaterLadder";

    BraxGymPlayer player;
    Transform leftHand, rightHand, leftFoot, rightFoot, leftToe, rightToe;
    BraxVessel boat;
    string phase;
    Vector3 start, edge, diveStart, landingOnBoat;
    Quaternion startFacing;
    float elapsed;
    bool ladder;
    public bool Busy => phase != null;

    void Awake() { player = GetComponent<BraxGymPlayer>(); }
    void Start()
    {
        Transform Bone(string name)
        {
            foreach (Transform t in player.visual.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name, StringComparison.Ordinal)) return t;
            throw new InvalidOperationException("Brax water clip: missing " + name);
        }
        leftHand = Bone("LeftHand"); rightHand = Bone("RightHand");
        leftFoot = Bone("LeftFoot"); rightFoot = Bone("RightFoot");
        leftToe = Bone("LeftToeBase"); rightToe = Bone("RightToeBase");
    }

    static bool ClearWater(Vector3 point, float sea)
    {
        bool zone = false;
        foreach (var z in BraxChampionsPodWoda.Strefy)
        {
            if (!z || z.basinId != "morze" || !z.waterSurface) continue;
            var b = z.Obszar;
            if (point.x >= b.min.x && point.x <= b.max.x && point.z >= b.min.z && point.z <= b.max.z)
            { zone = true; break; }
        }
        return zone && !Physics.SphereCast(new Vector3(point.x, sea + 2.8f, point.z), .35f,
            Vector3.down, out _, 4.2f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore);
    }

    bool Find(out BraxVessel selected, out Vector3 lip, out bool atLadder, out bool aboard)
    {
        selected = null; lip = Vector3.zero; atLadder = aboard = false;
        if (Busy || player.vessel || player.seat || player.championsCar || !player.body.enabled) return false;
        float best = float.PositiveInfinity;
        foreach (var v in BraxVessel.All)
        {
            if (!v || !v.waterBoard || v.Occupied || Mathf.Abs(v.Speed) > .5f) continue;
            var local = v.transform.InverseTransformPoint(transform.position);
            for (int side = 0; side < (v.waterLadder ? 2 : 1); side++)
            {
                var anchor = v.waterLip;
                if (side == 1) anchor.x = -anchor.x;
                var d = local - anchor;
                if (Mathf.Abs(d.x) > .95f || d.z < -2.35f || d.z > 1.55f) continue;
                bool deck = d.z >= -.25f && Mathf.Abs(d.y) < .42f && player.body.isGrounded;
                if (!deck && (!player.Swimming || d.y >= 0f || d.y < -3.2f || d.z > .15f)) continue;
                var splash = v.transform.TransformPoint(anchor + Vector3.back * 2.5f);
                if (deck && (!ClearWater(splash, v.waterY) ||
                    !ClearWater(v.transform.TransformPoint(anchor + Vector3.back * 5.7f), v.waterY))) continue;
                float score = d.x * d.x + d.z * d.z;
                if (score >= best) continue;
                best = score; selected = v; lip = anchor; atLadder = side == 0 && v.waterLadder; aboard = deck;
            }
        }
        return selected;
    }

    static bool DeckUnderFeet(BraxVessel vessel, Vector3 lip, out Vector3 local)
    {
        local = lip + Vector3.forward * .50f;
        Vector3 estimated = vessel.transform.TransformPoint(local);
        float closest = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(estimated + Vector3.up * .65f, Vector3.down, 1.3f,
            ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(vessel.transform) || hit.normal.y < .68f) continue;
            float delta = Mathf.Abs(hit.point.y - estimated.y);
            if (delta >= closest) continue;
            closest = delta;
            local = vessel.transform.InverseTransformPoint(hit.point);
        }
        return !float.IsPositiveInfinity(closest);
    }

    public string Prompt()
    {
        if (!Find(out _, out _, out bool atLadder, out bool deck)) return null;
        return deck ? "SKOCZ DO WODY" : atLadder ? "WEJDŹ PO DRABINCE" : "PODCIĄGNIJ SIĘ NA POKŁAD";
    }

    public bool TryAction(string key)
    {
        if (Busy) return true;
        if (key != "action" && key != "jump") return false;
        if (!Find(out var picked, out var lip, out bool atLadder, out bool deck) || (key == "jump" && !deck)) return false;
        if (!deck && !DeckUnderFeet(picked, lip, out landingOnBoat)) return false;
        boat = picked; edge = lip; ladder = atLadder;
        start = boat.transform.InverseTransformPoint(transform.position);
        startFacing = Quaternion.Inverse(boat.transform.rotation) * transform.rotation;
        diveStart = transform.position;
        // Vaults use the current boat frame. The controller resumes once the soles are on deck.
        if (!deck) player.body.enabled = false;
        Begin(deck ? "WaterDive" : "WaterEdge");
        return true;
    }

    void Begin(string name)
    {
        phase = name; elapsed = 0f;
        var state = player.clips[name];
        if (state == null) throw new InvalidOperationException("Original Brax missing " + name);
        player.clips.Play(name);
        state.wrapMode = WrapMode.ClampForever;
        state.time = 0; state.speed = 0;
    }

    float Sole() => Mathf.Min(Mathf.Min(leftFoot.position.y, rightFoot.position.y),
                               Mathf.Min(leftToe.position.y, rightToe.position.y));
    public void Cancel()
    {
        if (!Busy) return;
        if (phase != "StandOnDeck") player.clips.Stop(phase);
        if (!player.body.enabled) player.body.enabled = true;
        phase = null; boat = null;
    }
    void OnDisable() { if (player) Cancel(); }

    public void Step(float dt)
    {
        if (!boat || !boat.isActiveAndEnabled) { Cancel(); return; }
        if (phase == "StandOnDeck")
        {
            elapsed += dt;
            var landing = boat.transform.TransformPoint(landingOnBoat);
            var centre = (leftFoot.position + rightFoot.position) * .5f;
            transform.position += Vector3.ProjectOnPlane(landing - centre, Vector3.up)
                + Vector3.up * (landing.y - Sole() + player.body.skinWidth);
            if (elapsed >= .32f)
            {
                Cancel();
                player.FinishWaterAction(false);
            }
            return;
        }
        var state = player.clips[phase];
        elapsed = Mathf.Min(state.length, elapsed + dt);
        state.speed = 0; state.time = elapsed;
        player.clips.Sample();
        var ship = boat.transform;
        var f = Vector3.ProjectOnPlane(ship.forward, Vector3.up).normalized;
        float u = elapsed / state.length, smooth = Mathf.SmoothStep(0f, 1f, u);
        bool dive = phase == "WaterDive";
        var face = Quaternion.LookRotation(dive ? -f : f);
        transform.rotation = phase == "WaterEdge" || dive
            ? Quaternion.Slerp(ship.rotation * startFacing, face, Mathf.Clamp01(elapsed * 5f)) : face;
        var grip = ship.TransformPoint(edge);
        var hands = (leftHand.position + rightHand.position) * .5f - transform.position;
        if (dive)
        {
            var path = DiveTravel(u);
            var target = diveStart - f * path.x + Vector3.up * path.y;
            player.body.Move(target - transform.position);
        }
        else if (phase == "WaterEdge")
        {
            var catchPoint = grip - Vector3.up * (ladder ? 2f * RungPitch : 0f);
            transform.position = Vector3.Lerp(ship.TransformPoint(start), catchPoint - hands, smooth);
        }
        else if (phase == "WaterLadder")
        {
            // The FBX plants the left hand first, then the right at mid-cycle.
            // Transfer weight only when both hands are in contact.
            Vector3 left = grip - ship.right * .20f - (leftHand.position - transform.position);
            Vector3 right = grip + ship.right * .20f - (rightHand.position - transform.position);
            Vector3 first = left - Vector3.up * (2f * RungPitch);
            Vector3 middle = right - Vector3.up * RungPitch;
            var locked = Vector3.Lerp(first, middle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.46f, .56f, u)));
            locked = Vector3.Lerp(locked, left, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.90f, .98f, u)));
            transform.position = Vector3.Lerp(ship.TransformPoint(start), locked,
                Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 8f)));
        }
        else
        {
            var standing = ship.TransformPoint(landingOnBoat);
            var soleOffset = Sole() - transform.position.y;
            var footCentre = (leftFoot.position + rightFoot.position) * .5f - transform.position;
            var onDeck = standing - Vector3.ProjectOnPlane(footCentre, Vector3.up) - Vector3.up * soleOffset;
            var handRoot = grip - hands;
            var pulled = Vector3.Lerp(handRoot, onDeck, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .94f, u)));
            transform.position = Vector3.Lerp(ship.TransformPoint(start), pulled, Mathf.SmoothStep(0f, 1f, Mathf.Min(u * 7f, 1f)));
        }
        if (elapsed < state.length) return;
        start = ship.InverseTransformPoint(transform.position);
        if (phase == "WaterEdge") Begin(ladder ? "WaterLadder" : "WaterPull");
        else if (phase == "WaterLadder") Begin("WaterPull");
        else
        {
            if (!dive)
            {
                phase = "StandOnDeck"; elapsed = 0f;
                player.clips["Idle"].speed = 1f;
                player.clips.CrossFade("Idle", .26f, PlayMode.StopAll);
                return;
            }
            Cancel();
            player.FinishWaterAction(dive);
        }
    }

    // Forward/vertical hip travel from Run To Dive.FBX, expressed in world units on the 0.024 Brax rig.
    static readonly Vector2[] DivePath = { new Vector2(0.0000f, 0.0000f),
        new Vector2(0.3304f, -0.0656f),
        new Vector2(0.6125f, -0.1088f),
        new Vector2(0.9042f, -0.1217f),
        new Vector2(1.2566f, -0.1012f),
        new Vector2(1.5849f, -0.0665f),
        new Vector2(1.8530f, -0.0251f),
        new Vector2(2.1002f, 0.0616f),
        new Vector2(2.3568f, 0.1483f),
        new Vector2(2.6330f, 0.2064f),
        new Vector2(2.9253f, 0.2873f),
        new Vector2(3.2423f, 0.3546f),
        new Vector2(3.5683f, 0.3636f),
        new Vector2(3.9113f, 0.2941f),
        new Vector2(4.2751f, 0.1366f),
        new Vector2(4.6275f, -0.0963f),
        new Vector2(4.9494f, -0.3915f),
        new Vector2(5.2677f, -0.7428f),
        new Vector2(5.5605f, -1.1379f),
        new Vector2(5.8461f, -1.5780f),
        new Vector2(6.1261f, -2.0554f) };
    static Vector2 DiveTravel(float t)
    {
        float frame = Mathf.Clamp01(t) * (DivePath.Length - 1);
        int i = Mathf.Min((int)frame, DivePath.Length - 2);
        return Vector2.Lerp(DivePath[i], DivePath[i + 1], frame - i);
    }
}
