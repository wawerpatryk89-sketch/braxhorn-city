using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Braxhorn.Fauna
{
    // The route belongs to a stationary parent. Only the actor root moves.
    [DisallowMultipleComponent]
    public sealed class FaunaRoute : MonoBehaviour
    {
        public enum Travel { Move = 1, Climb, Jump }

        [Serializable]
        public struct Stop
        {
            [Tooltip("Kontakt łap z powierzchnią. Zielona oś wskazuje od powierzchni na zewnątrz.")]
            public Transform point;
            [Tooltip("Ruch z tego punktu do następnego, także w drodze powrotnej.")]
            public Travel next;
            [Min(0f)] public float pause;
        }

        [SerializeField] Animator model;
        [SerializeField] AnimationClip idle, locomotion, climb, jump;
        [SerializeField] Stop[] route = Array.Empty<Stop>();
        [SerializeField, Min(0.05f)] float speed = 0.95f;
        [SerializeField, Min(0.05f)] float climbSpeed = 0.62f;
        [SerializeField, Min(0.05f)] float jumpSpeed = 2.05f;
        [SerializeField, Min(1f)] float turnRate = 700f;

        [SerializeField] Transform observer;
        [SerializeField] float metres = 1;
        public bool Ready => observer && model && idle && locomotion && climb && jump && route?.Length == 9 && IsUsable();
        public void InWorld(Transform camera, float scale)
        {
            observer = camera;
            metres = scale;
        }
        const int Idle = 0;
        const int SlotCount = 4;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] players = new AnimationClipPlayable[SlotCount];
        readonly double[] time = new double[SlotCount];
        int from, step, activeSlot;
        float elapsed, duration, wait;
        Travel travel;
        bool travelling;

        // Called by the editor setup, before activation in Play Mode.
        public void Configure(Animator animator, AnimationClip rest, AnimationClip move,
                              AnimationClip vertical, AnimationClip leap, Stop[] path)
        {
            model = animator;
            idle = rest;
            locomotion = move;
            climb = vertical;
            jump = leap;
            route = path;
            speed = leap ? 0.95f : 0.9f;
            turnRate = leap ? 700f : 235f;
        }

        bool IsUsable()
        {
            if (!model || !idle || idle.legacy || !model.transform.IsChildOf(transform)) return false;
            if (route == null || route.Length == 0) return true;
            for (int i = 0; i < route.Length; i++)
            {
                Transform point = route[i].point;
                if (!point || point.IsChildOf(transform)) return false;
                if (i == route.Length - 1) break;
                var next = route[i + 1].point;
                if (!next || (next.position - point.position).sqrMagnitude < 0.0001f) return false;
                switch (route[i].next)
                {
                    case Travel.Move: if (!locomotion || locomotion.legacy) return false; break;
                    case Travel.Climb: if (!climb || climb.legacy) return false; break;
                    case Travel.Jump: if (!jump || jump.legacy) return false; break;
                    default: return false;
                }
            }
            return true;
        }

        void OnEnable()
        {
            if (!IsUsable())
            {
                Debug.LogError("BRAXHORN • Sprawdź model, klipy oraz punkty trasy poza obiektem zwierzęcia.", this);
                enabled = false;
                return;
            }

            model.applyRootMotion = false;
            graph = PlayableGraph.Create(name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, SlotCount);
            AnimationPlayableOutput.Create(graph, "Pose", model).SetSourcePlayable(mixer);
            Bind(Idle, idle);
            Bind((int)Travel.Move, locomotion);
            Bind((int)Travel.Climb, climb);
            Bind((int)Travel.Jump, jump);
            mixer.SetInputWeight(Idle, 1f);
            graph.Play();

            from = 0;
            step = 1;
            elapsed = wait = 0f;
            activeSlot = Idle;
            if (route != null && route.Length > 0)
            {
                transform.position = route[0].point.position;
                wait = Mathf.Max(0f, route[0].pause);
            }
            travelling = route != null && route.Length > 1;
            if (travelling)
            {
                PrepareSegment();
                transform.rotation = Facing();
            }
            graph.Evaluate(0f);
        }

        void Bind(int slot, AnimationClip clip)
        {
            time[slot] = 0;
            if (!clip) return;
            players[slot] = AnimationClipPlayable.Create(graph, clip);
            players[slot].SetSpeed(0);
            graph.Connect(players[slot], 0, mixer, slot);
        }

        void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        void PrepareSegment()
        {
            if (from == route.Length - 1) step = -1;
            if (from == 0) step = 1;
            travel = route[step > 0 ? from : from - 1].next;
            float distance = Vector3.Distance(route[from].point.position, route[from + step].point.position);
            distance /= metres;
            float rate = travel == Travel.Climb ? climbSpeed : speed;
            // The 12-frame jump has 2 frames of anticipation and 2 of landing.
            duration = travel == Travel.Jump
                ? 1.5f * Mathf.Max(0.22f, distance / Mathf.Max(0.05f, jumpSpeed))
                : distance / Mathf.Max(0.05f, rate);
            duration = Mathf.Max(0.025f, duration);
            elapsed = 0f;
        }

        Quaternion Facing()
        {
            var start = route[from].point;
            var direction = (route[from + step].point.position - start.position).normalized;
            if (direction.sqrMagnitude < 0.5f) return transform.rotation;
            Vector3 normal = travel == Travel.Climb ? route[step > 0 ? from : from - 1].point.up : Vector3.up;
            if (Mathf.Abs(Vector3.Dot(normal, direction)) > 0.999f)
                normal = Mathf.Abs(direction.z) < 0.9f ? Vector3.forward : Vector3.right;
            return Quaternion.LookRotation(direction, normal);
        }

        public static Vector3 Leap(Vector3 a, Vector3 b, float phase, float clipSeconds, float scale = 1f)
        {
            float u = Mathf.Clamp01((phase - 1f / 6f) * 1.5f);
            float flight = clipSeconds * (2f / 3f);
            return Vector3.Lerp(a, b, u) + Vector3.up * (scale * 4.905f * flight * flight * u * (1f - u));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !graph.IsValid()) return;
            if (!model) { enabled = false; return; }

            if (observer)
            {
                bool visible = model.gameObject.activeSelf;
                float reach = metres * (visible ? 78f : 69f);
                bool near = (observer.position - transform.position).sqrMagnitude < reach * reach;
                if (!near) { if (visible) model.gameObject.SetActive(false); return; }
                if (!visible) model.gameObject.SetActive(true);
            }
            Pose(travelling ? Advance(dt) : Idle, dt);
        }

        // Spend the whole frame budget, including any time left after a waypoint.
        int Advance(float remaining)
        {
            int slot = Idle;
            for (int n = 0; n < 32 && remaining > 0f; ++n)
            {
                var start = route[from].point;
                var end = route[from + step].point;
                if (!start || !end)
                {
                    travelling = false;
                    Debug.LogWarning("BRAXHORN • Usunięto punkt. Zwierzę pozostaje w miejscu.", this);
                    return Idle;
                }
                float turnSeconds = 182f / Mathf.Max(1f, turnRate);
                if (wait > 0f)
                {
                    float pause = Mathf.Min(remaining, wait);
                    float window = Mathf.Min(wait, Mathf.Max(0.4f, turnSeconds));
                    wait -= pause;
                    remaining -= pause;
                    transform.position = start.position;
                    if (window > wait)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Facing(), turnRate * (window - wait));
                    if (remaining <= 0f) return Idle;
                }

                float dt = Mathf.Min(remaining, duration - elapsed);
                remaining -= dt;
                elapsed += dt;
                float t = elapsed / duration;
                slot = (int)travel;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Facing(), turnRate * dt);
                transform.position = travel == Travel.Jump
                    ? Leap(start.position, end.position, t, duration, metres)
                    : Vector3.Lerp(start.position, end.position, t);
                if (travel == Travel.Jump) time[slot] = jump.length * t;
                if (elapsed < duration) break;

                from += step;
                wait = Mathf.Max(0f, route[from].pause);
                bool terminal = from == 0 || from == route.Length - 1;
                if (terminal) wait = Mathf.Max(wait, turnSeconds);
                if (!route[from + (terminal ? -step : step)].point)
                {
                    travelling = false;
                    return Idle;
                }
                PrepareSegment();
            }
            return slot;
        }

        void Pose(int selected, float dt)
        {
            if (selected != activeSlot && selected != (int)Travel.Jump) time[selected] = 0;
            activeSlot = selected;
            float blend = Mathf.Clamp01(dt / 0.065f);
            float otherWeights = 0f;
            for (int i = 0; i < SlotCount; ++i)
            {
                if (!players[i].IsValid()) continue;
                if (i != selected)
                {
                    float w = Mathf.MoveTowards(mixer.GetInputWeight(i), 0f, blend);
                    mixer.SetInputWeight(i, w);
                    otherWeights += w;
                    if (w == 0f) continue;
                }
                if (i != (int)Travel.Jump)
                {
                    double loop = players[i].GetAnimationClip().length;
                    if (loop > 0) time[i] = (time[i] + dt) % loop;
                }
                players[i].SetTime(time[i]);
            }
            mixer.SetInputWeight(selected, 1f - otherWeights);
            graph.Evaluate(0f);
        }

        void OnDrawGizmosSelected()
        {
            if (route == null) return;
            for (int i = 0; i < route.Length; ++i)
            {
                var a = route[i].point;
                if (!a) continue;
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(a.position, 0.018f);
                if (i == route.Length - 1 || !route[i + 1].point) continue;
                var b = route[i + 1].point;
                if (route[i].next == Travel.Climb) Gizmos.DrawRay(a.position, a.up * 0.14f);
                Gizmos.color = route[i].next == Travel.Jump ? Color.yellow : Color.cyan;
                if (route[i].next != Travel.Jump) { Gizmos.DrawLine(a.position, b.position); continue; }
                float seconds = 1.5f * Mathf.Max(0.22f, Vector3.Distance(a.position, b.position) / Mathf.Max(0.05f, jumpSpeed));
                Vector3 previous = a.position;
                for (int k = 1; k <= 24; ++k)
                {
                    Vector3 p = Leap(a.position, b.position, k / 24f, seconds);
                    Gizmos.DrawLine(previous, p);
                    previous = p;
                }
            }
        }
    }
}
