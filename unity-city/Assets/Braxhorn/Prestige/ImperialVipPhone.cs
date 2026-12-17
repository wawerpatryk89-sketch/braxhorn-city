using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;

namespace Braxhorn.Imperial
{
    // Local handset sound effects. No telephony, recording or network access.
    [DisallowMultipleComponent]
    public sealed class ImperialVipPhone : MonoBehaviour
    {
        static readonly string[] Buttons = {
            "Key0","Key1","Key2","Key3","Key4","Key5","Key6","Key7","Key8","Key9",
            "Star","Hash","DriverCall","EndCall","Handset"
        };
        static readonly string[] Effects = { "Lift", "Ring", "Connect", "Hangup" };
        enum Phase { Idle, Ready, Requested, Ringing, Signalled }
        Phase phase;
        public bool OffHook => phase != Phase.Idle;
        public bool Signalled => phase == Phase.Signalled;
        public UnityEvent onChauffeurRequested = new UnityEvent();
        public UnityEvent<bool> onLineActive = new UnityEvent<bool>();
        public Camera guestCamera;
        public bool directTaps;
        [Min(.1f)] public float reach = 2.8f;
        public LayerMask obstructionMask = ~0;
        public AudioMixerGroup output;
        readonly MeshFilter[] keys = new MeshFilter[Buttons.Length];
        readonly AudioClip[] clips = new AudioClip[16];
        AudioSource speaker;
        readonly System.Collections.Generic.Queue<int> tones = new System.Collections.Generic.Queue<int>(12);
        bool Available => isActiveAndEnabled && speaker && speaker.isActiveAndEnabled && !AudioListener.pause;

        void Awake()
        {
            Transform panel = null;
            foreach (var item in GetComponentsInChildren<Transform>(true))
                if (item.name == "VIP_Phone") { panel = item; break; }
            if (!panel)
            {
                Debug.LogError("Imperial VIP – brak VIP_Phone.", this);
                enabled = false;
                return;
            }
            foreach (var part in panel.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < keys.Length; i++)
                    if (part.name == "VIP_" + Buttons[i])
                        keys[i] = part.GetComponentInChildren<MeshFilter>(true);

            for (int i = 0; i < clips.Length; i++)
            {
                string path = "ImperialPhone/VIP_" + (i < 12 ? Buttons[i] : Effects[i-12]);
                clips[i] = Resources.Load<AudioClip>(path);
                if (!clips[i]) Debug.LogWarning("Imperial VIP – brak " + path, this);
            }
            speaker = panel.gameObject.AddComponent<AudioSource>();
            speaker.outputAudioMixerGroup = output;
            speaker.playOnAwake = false;
            speaker.loop = false;
            speaker.spatialBlend = 1f;
            speaker.dopplerLevel = 0f;
            speaker.rolloffMode = AudioRolloffMode.Linear;
            speaker.minDistance = 1.6f;
            speaker.maxDistance = 5f;
        }

        void Sound(int index)
        {
            speaker.Stop();
            speaker.clip = clips[index];
            if (speaker.clip) speaker.Play();
        }

        public void Lift()
        {
            if (!Available || OffHook) return;
            phase = Phase.Ready;
            Sound(12);
            onLineActive.Invoke(true);
        }

        public void ToggleHandset()
        {
            if (OffHook) HangUp(); else Lift();
        }

        public void PressKey(int number)
        {
            if (!Available || number < 0 || number > 11) return;
            Lift();
            if (phase != Phase.Ready) return;
            if (tones.Count < 12) tones.Enqueue(number);
        }

        public void CallDriver()
        {
            if (!Available) return;
            Lift();
            if (phase == Phase.Ready) phase = Phase.Requested;
        }

        public void HangUp()
        {
            if (!OffHook) return;
            ResetLine(true);
        }

        void ResetLine(bool audible)
        {
            bool wasActive = OffHook;
            phase = Phase.Idle;
            tones.Clear();
            if (speaker) speaker.Stop();
            if (audible && Available) Sound(15);
            if (wasActive) onLineActive.Invoke(false);
        }

        void Update()
        {
            if (!Available) return;
            if (directTaps && TryPress(out Vector2 point))
                HandleTap(point, guestCamera ? guestCamera : Camera.main);
            if (!Available || !OffHook || speaker.isPlaying) return;
            if (tones.Count > 0) Sound(tones.Dequeue());
            else if (phase == Phase.Requested)
            {
                phase = Phase.Ringing;
                Sound(13);
            }
            else if (phase == Phase.Ringing)
            {
                phase = Phase.Signalled;
                Sound(14);
                onChauffeurRequested.Invoke();
            }
        }

        // Mesh-local bounds keep the handset out of the physics collision system.
        public bool HandleTap(Vector2 position, Camera view)
        {
            if (!Available || !view || !view.pixelRect.Contains(position)) return false;
            Ray ray = view.ScreenPointToRay(position);
            int best = -1;
            float nearest = reach;
            for (int i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                if (!key || !key.sharedMesh || !key.gameObject.activeInHierarchy) continue;
                Transform t = key.transform;
                Vector3 dir = t.InverseTransformVector(ray.direction);
                float scale = dir.magnitude;
                if (scale < .000001f) continue;
                var local = new Ray(t.InverseTransformPoint(ray.origin), dir / scale);
                if (!key.sharedMesh.bounds.IntersectRay(local, out float depth)) continue;
                float distance = depth / scale;
                if (distance < 0 || distance > nearest) continue;
                nearest = distance;
                best = i;
            }
            if (best < 0) return false;
            if (Physics.Raycast(ray, out RaycastHit hit, nearest, obstructionMask, QueryTriggerInteraction.Ignore)
                && hit.distance < nearest - .002f && hit.transform != keys[best].transform) return false;
            if (best < 12) PressKey(best);
            else if (best == 12) CallDriver();
            else if (best == 13) HangUp();
            else ToggleHandset();
            return true;
        }

        static bool TryPress(out Vector2 point)
        {
            #if ENABLE_INPUT_SYSTEM && !IMPERIAL_VIP_MANUAL_INPUT
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                point = pointer.position.ReadValue();
                return true;
            }
            #elif ENABLE_LEGACY_INPUT_MANAGER && !IMPERIAL_VIP_MANUAL_INPUT
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                point = touch.position;
                return touch.phase == TouchPhase.Began;
            }
            if (Input.GetMouseButtonDown(0))
            {
                point = Input.mousePosition;
                return true;
            }
            #endif
            point = default;
            return false;
        }

        void OnDisable() => ResetLine(false);
        void OnDestroy() { if (speaker) Destroy(speaker); }
    }
}
