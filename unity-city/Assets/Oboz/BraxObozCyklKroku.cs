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
    public Vector3 Offset(float phase) => -Travel * Mathf.Clamp01(phase);

    public static BraxObozCyklKroku Measure(AnimationClip clip, Transform rig, Vector3 scale,
        Transform leftArm, Transform rightArm, Transform hips, Transform leftFoot, Transform rightFoot,
        Vector3 worldForward)
    {
        if (!clip || clip.length < .05f || !rig || !rig.parent ||
            !leftArm || !rightArm || !hips || !leftFoot || !rightFoot) return null;
        var parent = rig.parent;
        Vector3 target = Vector3.ProjectOnPlane(parent.InverseTransformDirection(worldForward), Vector3.up).normalized;
        var left = new Vector3[Samples+1];
        var right = new Vector3[Samples+1];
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
            if (i == 0) start = parent.InverseTransformPoint(hips.position);
            if (i == Samples) end = parent.InverseTransformPoint(hips.position);
            left[i] = parent.InverseTransformPoint(leftFoot.position);
            right[i] = parent.InverseTransformPoint(rightFoot.position);
            lowL = Mathf.Min(lowL, left[i].y);
            lowR = Mathf.Min(lowR, right[i].y);
        }
        if (sum.magnitude < Samples * .5f || target.sqrMagnitude < .9f) return null;
        var gait = new BraxObozCyklKroku {
            Facing = Quaternion.AngleAxis(Vector3.SignedAngle(sum, target, Vector3.up), Vector3.up),
            Floor = Mathf.Min(lowL, lowR)
        };
        gait.Travel = gait.Facing * Vector3.ProjectOnPlane(end - start, Vector3.up);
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
}
