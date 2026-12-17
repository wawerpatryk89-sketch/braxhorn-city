// BRAXHORN / Miasto Mistrzów / posesje nadmorskie. Coordinates are local Unity metres.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Coast
{
    [DisallowMultipleComponent]
    public sealed class BraxhornVilla : MonoBehaviour
    {
        public TextAsset configuration;
        public bool initializeOnStart = true;
        public bool buildColliders = true;
        [Min(0)] public float gateSeconds = 3.6f, garageSeconds = 3.2f, doorSeconds = 1.1f;
        public bool Ready { get; private set; }

        [Serializable] public class Definition { public Box[] boxes; public Move[] moves; }
        [Serializable] public class Box
        {
            public string node;
            public float x, y, z, sx, sy, sz, yaw;
        }
        [Serializable] public class Move
        {
            public string id, node;
            public float dx, dy, dz, yaw;
            public int rail;
            public float ceiling, radius, travel;
        }

        class Leaf
        {
            public Move spec;
            public Transform target;
            public Vector3 start;
            public Quaternion rotation;
            public Rigidbody body;
            public bool ownsBody;
        }
        class Group
        {
            public readonly List<Leaf> parts = new List<Leaf>();
            public float at, from, to, elapsed, duration;
        }
        readonly Dictionary<string, Group> groups = new Dictionary<string, Group>();
        readonly List<GameObject> shapes = new List<GameObject>();
        readonly WaitForFixedUpdate step = new WaitForFixedUpdate();
        bool running;
        public bool InMotion => running;
        public bool Closing(string id) => groups.TryGetValue(id, out var g) && g.duration > 0 && g.to < g.at;

        void Start() { if (initializeOnStart && !Ready && configuration) Initialize(); }

        static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }

        // Pure rail motion, also used by the supplied offline tests. A rail is a
        // vertical line followed by a quarter circle and a horizontal line.
        public static void RailPose(Move m, float y0, float t, out float y, out float dz, out float pitch)
        {
            float s = m.travel * t;
            float turn = m.ceiling - m.radius;
            float along = s - (turn - y0);
            if (along <= 0f) { y = y0 + s; dz = 0f; pitch = 0f; return; }
            float arc = (float)(Math.PI * .5 * m.radius);
            if (along >= arc)
            {
                y = m.ceiling;
                dz = m.rail * (m.radius + along - arc);
                pitch = m.rail * 90f;
                return;
            }
            double angle = along / m.radius;
            y = turn + m.radius * (float)Math.Sin(angle);
            dz = m.rail * m.radius * (1f - (float)Math.Cos(angle));
            pitch = m.rail * (float)(angle * 180.0 / Math.PI);
        }

        public bool Initialize() { return Initialize(configuration); }
        public bool Initialize(TextAsset data)
        {
            if (Ready) return data == configuration;
            if (!data) return Fail("Missing JSON");
            Definition d;
            try { d = JsonUtility.FromJson<Definition>(data.text); }
            catch (Exception ex) { return Fail(ex.Message); }
            if (d == null || d.moves == null || d.moves.Length == 0 ||
                (buildColliders && (d.boxes == null || d.boxes.Length == 0))) return Fail("Empty villa data");
            var nodes = new Dictionary<string, Transform>();
            foreach (Transform node in GetComponentsInChildren<Transform>(true))
            {
                if (node == transform) continue;
                nodes[node.name] = nodes.ContainsKey(node.name) ? null : node;
            }
            var parts = new Dictionary<string, Leaf>();
            var inv = Quaternion.Inverse(transform.rotation);
            foreach (Move m in d.moves)
            {
                Transform target;
                if (m == null || string.IsNullOrEmpty(m.id) || string.IsNullOrEmpty(m.node))
                    return Fail("Each move needs id and node");
                if (parts.ContainsKey(m.node) || !nodes.TryGetValue(m.node, out target) || !target)
                    return Fail("Missing or ambiguous moving node " + m.node);
                var p = new Leaf { spec = m, target = target, rotation = inv * target.rotation,
                    start = transform.InverseTransformPoint(target.position) };
                if (!Finite(m.dx) || !Finite(m.dy) || !Finite(m.dz) || !Finite(m.yaw))
                    return Fail("Invalid move " + m.node);
                if (m.rail != 0 && ((m.rail != 1 && m.rail != -1) || !(m.radius > 0) ||
                    !Finite(m.radius) || !Finite(m.ceiling) || !Finite(m.travel) || m.travel <= 0 ||
                    p.start.y > m.ceiling - m.radius + .0001f || m.dx != 0 || m.dy != 0 || m.dz != 0 || m.yaw != 0))
                    return Fail("Invalid garage track " + m.node);
                if (buildColliders)
                {
                    p.body = target.GetComponent<Rigidbody>();
                    if (p.body && !p.body.isKinematic) return Fail("Dynamic rigidbody on " + m.node);
                }
                parts.Add(m.node, p);
            }
            foreach (Leaf p in parts.Values)
                for (Transform a = p.target.parent; a && a != transform; a = a.parent)
                    if (parts.ContainsKey(a.name)) return Fail("Moving nodes cannot be nested " + p.spec.node);
            if (buildColliders) foreach (Box b in d.boxes)
            {
                if (b == null || !Finite(b.x) || !Finite(b.y) || !Finite(b.z) || !Finite(b.yaw) ||
                    !Finite(b.sx) || !Finite(b.sy) || !Finite(b.sz) || b.sx <= 0 || b.sy <= 0 || b.sz <= 0)
                    return Fail("Invalid collider dimensions");
                if (!string.IsNullOrEmpty(b.node) && !parts.ContainsKey(b.node))
                    return Fail("Collider references unknown moving node " + b.node);
            }
            foreach (Leaf p in parts.Values)
            {
                Group group;
                if (!groups.TryGetValue(p.spec.id, out group)) groups.Add(p.spec.id, group = new Group());
                group.parts.Add(p);
                if (!buildColliders || p.body) continue;
                p.body = p.target.gameObject.AddComponent<Rigidbody>();
                p.ownsBody = true;
                p.body.isKinematic = true;
                p.body.useGravity = false;
            }
            if (buildColliders) AddBoxes(d.boxes, parts);
            configuration = data;
            Ready = true;
            return true;
        }

        bool Fail(string message) { Debug.LogError("BraxhornVilla / " + message, this); return false; }

        void AddBoxes(Box[] boxes, Dictionary<string, Leaf> parts)
        {
            // One temporary collider owner per pivot and orientation. No render meshes are copied.
            var owners = new Dictionary<Transform, Dictionary<float, Transform>>();
            foreach (Box b in boxes)
            {
                Transform parent = string.IsNullOrEmpty(b.node) ? transform : parts[b.node].target;
                Dictionary<float, Transform> angles;
                if (!owners.TryGetValue(parent, out angles))
                    owners.Add(parent, angles = new Dictionary<float, Transform>());
                Transform owner;
                if (!angles.TryGetValue(b.yaw, out owner))
                {
                    var go = new GameObject("BHV_Boxes");
                    go.layer = parent.gameObject.layer;
                    owner = go.transform;
                    owner.SetParent(parent, false);
                    owner.localRotation = Quaternion.AngleAxis(b.yaw, Vector3.up);
                    shapes.Add(go);
                    angles.Add(b.yaw, owner);
                }
                var box = owner.gameObject.AddComponent<BoxCollider>();
                box.center = Quaternion.Inverse(owner.localRotation) * new Vector3(b.x, b.y, b.z);
                box.size = new Vector3(b.sx, b.sy, b.sz);
            }
        }

        public bool TryGetPosition(string id, out float t)
        {
            Group g;
            t = 0;
            if (!Ready || string.IsNullOrEmpty(id) || !groups.TryGetValue(id, out g)) return false;
            t = g.at;
            return true;
        }
        public bool Open(string id) { return EndPoint(id, 1); }
        public bool Close(string id) { return EndPoint(id, 0); }
        bool EndPoint(string id, float end)
        {
            float at;
            if (!TryGetPosition(id, out at)) return false;
            Group g = groups[id];
            if (g.duration > 0 && g.to == end) return true;
            float seconds = id == "Gate" ? gateSeconds : g.parts[0].spec.rail != 0 ? garageSeconds : doorSeconds;
            return MoveTo(id, end, Mathf.Abs(end - at) * seconds);
        }
        public bool SetPosition(string id, float t) { return MoveTo(id, t, 0); }
        public bool MoveTo(string id, float t, float seconds)
        {
            Group g;
            if (!Ready || string.IsNullOrEmpty(id) || !groups.TryGetValue(id, out g) ||
                !Finite(t) || !Finite(seconds) || seconds < 0) return false;
            g.from = g.at;
            g.to = Mathf.Clamp01(t);
            g.elapsed = 0;
            g.duration = seconds;
            if (seconds == 0 || g.at == g.to)
            {
                g.duration = 0;
                Apply(g, g.to, false);
            }
            else if (!running && isActiveAndEnabled) StartCoroutine(Animate());
            return true;
        }

        void Apply(Group group, float t, bool gradual)
        {
            group.at = t;
            foreach (Leaf p in group.parts)
            {
                Move m = p.spec;
                Vector3 pos = p.start;
                Quaternion q = p.rotation;
                if (t != 0 && m.rail != 0)
                {
                    float y, dz, pitch;
                    RailPose(m, pos.y, t, out y, out dz, out pitch);
                    pos.y = y;
                    pos.z += dz;
                    q = Quaternion.AngleAxis(pitch, Vector3.right) * q;
                }
                else if (t != 0)
                {
                    pos += new Vector3(m.dx, m.dy, m.dz) * t;
                    q = Quaternion.AngleAxis(m.yaw * t, Vector3.up) * q;
                }
                pos = transform.TransformPoint(pos);
                q = transform.rotation * q;
                if (!p.body) p.target.SetPositionAndRotation(pos, q);
                else if (gradual) { p.body.MovePosition(pos); p.body.MoveRotation(q); }
                else { p.body.position = pos; p.body.rotation = q; }
            }
        }

        IEnumerator Animate()
        {
            running = true;
            bool again;
            do
            {
                yield return step;
                again = false;
                foreach (Group g in groups.Values)
                {
                    if (g.duration <= 0) continue;
                    g.elapsed += Time.fixedDeltaTime;
                    if (g.elapsed >= g.duration) { g.duration = 0; Apply(g, g.to, true); }
                    else
                    {
                        float u = Mathf.SmoothStep(0, 1, g.elapsed / g.duration);
                        Apply(g, Mathf.Lerp(g.from, g.to, u), true);
                        again = true;
                    }
                }
            } while (again);
            running = false;
        }
        void OnDisable() { StopAllCoroutines(); running = false; }
        void OnEnable()
        {
            foreach (Group g in groups.Values) if (g.duration > 0) { StartCoroutine(Animate()); break; }
        }
        void OnDestroy()
        {
            foreach (var go in shapes) if (go) Destroy(go);
            foreach (Group g in groups.Values)
                foreach (Leaf p in g.parts) if (p.ownsBody && p.body) Destroy(p.body);
        }
    }
}
