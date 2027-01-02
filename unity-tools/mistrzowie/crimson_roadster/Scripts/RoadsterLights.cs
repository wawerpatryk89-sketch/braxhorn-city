using UnityEngine;

namespace Crimson
{
    /// <summary>Head, tail, brake, reverse and turn lights. The glow is the emission of the matching material slot.</summary>
    public class RoadsterLights : MonoBehaviour
    {
        public RoadsterController car;
        public Renderer[] renderers;
        public Light[] headLights, tailLights;
        public AudioClip tick; public RoadsterAudio sound;
        [Tooltip("Glow strength. Raise it when you use bloom.")] public float intensity = 1f;
        public Color headColor = new Color(1f, 0.86f, 0.66f), tailColor = new Color(1f, 0.035f, 0.02f), turnColor = new Color(1f, 0.38f, 0.02f), reverseColor = Color.white;

        public int Mode { get; private set; } = 1;      // 0 off, 1 daytime / low beam, 2 high beam
        public int Turn { get; private set; }           // -1 left, 1 right, 2 hazard
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), EmissionHdrp = Shader.PropertyToID("_EmissiveColor");
        MaterialPropertyBlock block; float blink; bool lit;

        void Awake() { block = new MaterialPropertyBlock(); if (!car) car = GetComponentInParent<RoadsterController>(); if (!sound) sound = GetComponentInChildren<RoadsterAudio>(); }

        void Update()
        {
            if (!car) return; var i = car.input;
            if (i)
            {
                if (i.ToggleLights) Mode = (Mode + 1) % 3;
                if (i.TurnLeft) { Turn = Turn == -1 ? 0 : -1; blink = 0; } if (i.TurnRight) { Turn = Turn == 1 ? 0 : 1; blink = 0; } if (i.Hazard) { Turn = Turn == 2 ? 0 : 2; blink = 0; }
            }
            blink += Time.deltaTime; bool now = Turn != 0 && blink % 0.72f < 0.38f; if (now != lit) { lit = now; if (sound) sound.PlayOneShot(tick, lit ? 0.35f : 0.22f); }
            bool brake = car.BrakePedal > 0.05f; float tail = Mode > 0 ? 1.4f : 0;
            bool left = lit && (Turn == -1 || Turn == 2), right = lit && (Turn == 1 || Turn == 2);
            foreach (var r in renderers)
            {
                if (!r) continue; var ms = r.sharedMaterials;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (!ms[k]) continue; Color c;
                    switch (ms[k].name)
                    {
                        case "LightHead": c = headColor * (Mode == 0 ? 0 : Mode == 1 ? 3.2f : 7f); break;
                        case "LightTail": c = tailColor * (brake ? 5f : tail); break;
                        case "LightBrake": c = tailColor * (brake ? 7f : tail * 0.8f); break;
                        case "LightReverse_L": case "LightReverse_R": c = reverseColor * (car.Gear < 0 ? 3.5f : 0); break;
                        case "LightTurn_L": c = turnColor * (left ? 5f : 0); break;
                        case "LightTurn_R": c = turnColor * (right ? 5f : 0); break;
                        default: continue;
                    }
                    c *= intensity; r.GetPropertyBlock(block, k); block.SetColor(Emission, c); block.SetColor(EmissionHdrp, c * 900f); r.SetPropertyBlock(block, k);
                }
            }
            foreach (var l in headLights) if (l) { l.enabled = Mode > 0; l.range = Mode == 2 ? 140 : 75; l.spotAngle = Mode == 2 ? 52 : 68; }
            foreach (var l in tailLights) if (l) l.enabled = brake || Mode > 0;
        }
    }
}
