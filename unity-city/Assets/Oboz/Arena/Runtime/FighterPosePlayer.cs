using UnityEngine;

namespace Braxhorn.Arena
{
    // Serialization-compatible marker of the original character rig.
    // No action controller, combat rules, pose graph or game mechanics.
    // Camp controllers sample the original AnimationClip assets themselves.
    public sealed class FighterPosePlayer : MonoBehaviour { }
}
