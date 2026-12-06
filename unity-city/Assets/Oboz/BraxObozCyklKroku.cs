using System.Collections.Generic;
using UnityEngine;

// A sampled clip can move its hips inside the visual even with Animator root motion off.
// Remove the net horizontal journey over one loop. Keep the vertical motion and lateral sway.
public sealed class BraxObozCyklKroku
{
    const int Samples = 48;
    public Quaternion Facing { get; private set; }
    public Vector3 Travel { get; private set; }
    public float Floor { get; private set; }
    public float StrideSpeed { get; private set; }
    public const float SecondsAtRest = 3.2f;
    float restStart, restEnd;
    public float RestTime(float seconds)
    {
        float blend = .5f - .5f * Mathf.Cos(seconds * (2f * Mathf.PI / SecondsAtRest));
        return Mathf.Lerp(restStart, restEnd, blend);
    }

    Transform chest, neck;
    public void Breathe(Transform actor, float seconds)
    {
        if (!actor || !chest) return;
        // The camp's standing rhythm also works when the source has no quiet
        // interval between footfalls. Clip sampling restores these bones every frame.
        float phase = seconds * (2f * Mathf.PI / SecondsAtRest);
        float pitch = 1.15f * Mathf.Sin(phase);
        float roll = .55f * Mathf.Sin(phase + .45f);
        chest.rotation = Quaternion.AngleAxis(roll, actor.forward) *
                         Quaternion.AngleAxis(pitch, actor.right) * chest.rotation;
        if (neck) neck.rotation = Quaternion.AngleAxis(-.55f * pitch, actor.right) * neck.rotation;
    }

    public Vector3 Offset(float phase) => -Travel * Mathf.Clamp01(phase);

    public static BraxObozCyklKroku Measure(AnimationClip clip, Transform rig, Vector3 scale,
        Transform leftArm, Transform rightArm, Transform hips, Transform leftFoot, Transform rightFoot,
        Vector3 worldForward, bool alignToStride)
    {
        if (!clip || clip.length < .05f || !rig || !rig.parent ||
            !leftArm || !rightArm || !hips || !leftFoot || !rightFoot) return null;
        var parent = rig.parent;
        Vector3 target = Vector3.ProjectOnPlane(parent.InverseTransformDirection(worldForward), Vector3.up).normalized;
        var left = new Vector3[Samples+1];
        var right = new Vector3[Samples+1];
        var pelvis = new Vector3[Samples+1];
        Vector3 sum = Vector3.zero, start = Vector3.zero, end = Vector3.zero;
        float lowL = float.PositiveInfinity, lowR = float.PositiveInfinity;
        for (int i = 0; i <= Samples; i++)
        {
            clip.SampleAnimation(rig.gameObject, clip.length * i / Samples);
            rig.localPosition = Vector3.zero;
            rig.localRotation = Quaternion.identity;
            rig.localScale = scale;
            Vector3 side = parent.InverseTransformDirection(rightArm.position - leftArm.position);
            side.y = 0f;
            if (i < Samples && side.sqrMagnitude > .0025f) sum += Vector3.Cross(side.normalized, Vector3.up);
            pelvis[i] = parent.InverseTransformPoint(hips.position);
            if (i == 0) start = pelvis[i];
            if (i == Samples) end = pelvis[i];
            left[i] = parent.InverseTransformPoint(leftFoot.position);
            right[i] = parent.InverseTransformPoint(rightFoot.position);
            lowL = Mathf.Min(lowL, left[i].y);
            lowR = Mathf.Min(lowR, right[i].y);
        }
        if (sum.magnitude < Samples * .5f || target.sqrMagnitude < .9f) return null;
        Vector3 travel = Vector3.ProjectOnPlane(end - start, Vector3.up);
        Vector3 heading = sum.normalized;
        if (alignToStride)
        {
            Vector3 leftAxis = SupportAxis(left, lowL, travel, clip.length);
            Vector3 rightAxis = SupportAxis(right, lowR, travel, clip.length);
            // Require agreement between both feet and the anatomical front. A guard,
            // a pivot or a single crossing step must not turn a forward clip sideways.
            if (leftAxis != Vector3.zero && rightAxis != Vector3.zero &&
                Vector3.Angle(leftAxis, rightAxis) < 30f &&
                Vector3.Angle(leftAxis, heading) < 35f && Vector3.Angle(rightAxis, heading) < 35f)
                heading = (leftAxis + rightAxis).normalized;
        }
        var gait = new BraxObozCyklKroku {
            Facing = Quaternion.AngleAxis(Vector3.SignedAngle(heading, target, Vector3.up), Vector3.up),
            Floor = Mathf.Min(lowL, lowR)
        };
        gait.Travel = gait.Facing * travel;
        if (!alignToStride)
        {
            // Free standing keeps both feet down. Reuse a quiet interval of the original
            // body performance instead of looping its pre-fight lunges at the meeting.
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "mixamorigSpine2") gait.chest = bone;
                if (bone.name == "mixamorigNeck") gait.neck = bone;
            }
            float best = float.NegativeInfinity;
            for (int first = 0; first < Samples; first++)
            {
                float lift = Mathf.Max(left[first].y - lowL, right[first].y - lowR);
                int last = first;
                while (last < Samples &&
                       Vector3.Distance(left[last+1], left[first]) <= .012f &&
                       Vector3.Distance(right[last+1], right[first]) <= .012f &&
                       Vector3.Distance(pelvis[last+1], pelvis[first]) <= .025f)
                    last++;
                float score = Mathf.Min(.85f, (last-first)*clip.length/Samples) - 6f*lift;
                if (score <= best) continue;
                best = score;
                gait.restStart = clip.length * first / Samples;
                gait.restEnd = Mathf.Min(clip.length * last / Samples, gait.restStart + .85f);
                gait.Floor = Mathf.Min(left[first].y, right[first].y);
            }
        }
        var speeds = new List<float>();
        int Collect(Vector3[] foot, float low)
        {
            int before = speeds.Count;
            for (int i = 0; i < Samples; i++)
            {
                if (Mathf.Max(foot[i].y, foot[i+1].y) > low + .05f) continue;
                Vector3 step = gait.Facing * (foot[i+1] - foot[i]) - gait.Travel / Samples;
                float backward = -Vector3.Dot(step, target) * Samples / clip.length;
                if (backward > .1f && backward < 12f) speeds.Add(backward);
            }
            return speeds.Count - before;
        }
        int countL = Collect(left, lowL), countR = Collect(right, lowR);
        if (countL >= 2 && countR >= 2)
        {
            speeds.Sort();
            gait.StrideSpeed = speeds[speeds.Count / 2];
        }
        return gait;
    }

    static Vector3 SupportAxis(Vector3[] foot, float floor, Vector3 travel, float duration)
    {
        var xs = new List<float>();
        var zs = new List<float>();
        for (int i = 0; i < Samples; i++)
        {
            if (Mathf.Max(foot[i].y, foot[i+1].y) > floor + .05f) continue;
            Vector3 velocity = (foot[i] - foot[i+1] + travel / Samples) * (Samples / duration);
            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed < .3f || speed > 12f) continue;
            xs.Add(velocity.x);
            zs.Add(velocity.z);
        }
        if (xs.Count < 2) return Vector3.zero;
        xs.Sort();
        zs.Sort();
        int a = (xs.Count-1)/2, b = xs.Count/2;
        Vector3 median = new Vector3((xs[a]+xs[b])*.5f, 0f, (zs[a]+zs[b])*.5f);
        return median.sqrMagnitude > .01f ? median.normalized : Vector3.zero;
    }
}
