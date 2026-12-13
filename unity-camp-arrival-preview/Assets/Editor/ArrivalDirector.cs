using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Braxhorn.Arrival
{
    // A deterministic, editor-only film director. No gameplay entry point, build,
    // scene mutation outside this preview, or dependency on wall-clock timing.
    public sealed class ArrivalDirector
    {
        public const float Duration = 60f;
        public const float K = 1.294f;
        const string BusSource = "Assets/Source/Prywatne/Oboz/environment/vehicles/Braxhorn_Autobus_BX10006.glb";
        readonly Camera camera;
        readonly ArrivalEnvironment environment;
        readonly Renderer[] busRenderers;
        readonly Transform doorA, doorB;
        readonly Quaternion doorAClosed, doorBClosed;
        readonly Transform[] wheels;
        readonly Quaternion[] wheelRest;
        readonly bool[] frontWheel;
        readonly Vector3 thresholdInBus;

        public Transform BusRoot { get; }
        public Transform DriverSeat { get; }
        public string ShotName { get; private set; }
        public Vector3 DoorThreshold => BusRoot.TransformPoint(thresholdInBus);
        public Vector3 DoorGround
        {
            get
            {
                var at = DoorThreshold + BusRoot.right * (.8f * K);
                at.y = .115f * K;
                return at;
            }
        }
        public Vector3 TrainerPoint => P(26f, .115f, -81f);
        public Bounds BusBounds => BoundsOf(busRenderers);

        public ArrivalDirector(Transform sceneRoot, Camera filmCamera, ArrivalEnvironment filmEnvironment)
        {
            camera = filmCamera ? filmCamera : throw new ArgumentNullException(nameof(filmCamera));
            environment = filmEnvironment ?? throw new ArgumentNullException(nameof(filmEnvironment));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(BusSource);
            if (!source) throw new InvalidOperationException("Missing original BX10006: " + BusSource);
            BusRoot = new GameObject("BRAXHORN BX10006 — film movement root").transform;
            BusRoot.SetParent(sceneRoot, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(BusRoot, false);
            model.name = "Original BX10006 geometry and materials";
            busRenderers = model.GetComponentsInChildren<Renderer>(true);
            if (busRenderers.Length == 0 || busRenderers.Any(r => r.sharedMaterials.Any(m => !m || !m.shader)))
                throw new InvalidOperationException("BX10006 missing renderer/material/shader");
            var nodes = model.GetComponentsInChildren<Transform>(true);
            doorA = nodes.Single(t => t.name == "Door Front A");
            doorB = nodes.Single(t => t.name == "Door Front B");
            DriverSeat = nodes.Single(t => t.name == "Driver seat | Driver");
            if (nodes.Count(t => t.name.StartsWith("Seat ", StringComparison.Ordinal)) != 33)
                throw new InvalidOperationException("BX10006 must retain its original 33 seats");
            // Same side/orientation as BraxObozParkedBus. glTF handedness and the
            // authored parent rotation are evaluated by Unity, never guessed.
            if (doorA.position.x < BoundsOf(busRenderers).center.x)
                model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var bounds = BoundsOf(busRenderers);
            model.transform.localPosition += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            BusRoot.localScale = Vector3.one * K;
            bounds = BoundsOf(busRenderers);
            if (Mathf.Abs(bounds.size.z / K - 12.03f) > .16f || doorA.position.x < 0)
                throw new InvalidOperationException("Unexpected BX10006 dimensions or door side");
            if ((doorA.position.z + doorB.position.z) * .5f < 0)
                throw new InvalidOperationException("BX10006 front must face +Z after import");
            thresholdInBus = BusRoot.InverseTransformPoint((doorA.position + doorB.position) * .5f);
            doorAClosed = doorA.localRotation;
            doorBClosed = doorB.localRotation;
            wheels = new[] { "Wheel FL", "Wheel FR", "Wheel RL", "Wheel RR" }
                .Select(name => nodes.Single(t => t.name == name)).ToArray();
            wheelRest = wheels.Select(t => t.localRotation).ToArray();
            frontWheel = new[] { true, true, false, false };
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            // No new geometry or material overrides are introduced on this bus.
            camera.nearClipPlane = .08f;
            camera.farClipPlane = 550f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            Debug.Log("ARRIVAL_BUS original=true seats=33 doors=2 wheels=4 nativeLength=" + bounds.size.z / K);
            Sample(0f);
        }

        public void Sample(float seconds)
        {
            float t = Mathf.Clamp(seconds, 0, Duration);
            float travelled, curvature;
            Vector3 metres;
            float yaw;
            if (t < 7f)
            {
                // Continuous approach and a gentle brake; starts already moving.
                float u = Mathf.Clamp01(t / 7f);
                float q = 1f - Mathf.Pow(1f - u, 2f);
                metres = new Vector3(0, .115f, Mathf.Lerp(-164f, -134f, q));
                travelled = 30f * q;
                curvature = 0;
                yaw = 0;
            }
            else if (t < 12f)
            {
                metres = new Vector3(0, .115f, -134f);
                travelled = 30f;
                curvature = 0;
                yaw = 0;
            }
            else
            {
                float u = Smooth((t - 12f) / 12f);
                float distance = RouteLength * u;
                Route(distance, out metres, out yaw, out curvature);
                travelled = 30f + distance;
            }
            BusRoot.localPosition = metres * K;
            BusRoot.localRotation = Quaternion.Euler(0, yaw, 0);
            // At the native half-metre tyre radius, wheel rotation follows the
            // actual travelled distance, including stops and curved sections.
            float roll = travelled / .50147f * Mathf.Rad2Deg;
            float steer = Mathf.Atan(6.27f * curvature) * Mathf.Rad2Deg;
            for (int i = 0; i < wheels.Length; i++)
                wheels[i].localRotation = wheelRest[i] * Quaternion.Euler(0, frontWheel[i] ? steer : 0, 0) * Quaternion.AngleAxis(roll, Vector3.right);
            float opening = Smooth((t - 24.2f) / 1.6f);
            // Original articulated leaves rotate inward around original hinges.
            doorA.localRotation = doorAClosed * Quaternion.Euler(0, -88f * opening, 0);
            doorB.localRotation = doorBClosed * Quaternion.Euler(0, 88f * opening, 0);
            environment.Sample(t);
            SampleCamera(t);
        }

        public const float RouteLength = 21f + 9f * Mathf.PI * .5f + 2f + 10f * Mathf.PI * .5f + 2f;

        static void Route(float distance, out Vector3 at, out float yaw, out float curvature)
        {
            float d = Mathf.Clamp(distance, 0, RouteLength);
            at = new Vector3(0, .115f, -134f);
            yaw = 0;
            curvature = 0;
            if (d <= 21f) { at.z += d; return; }
            d -= 21f;
            float arc1 = 9f * Mathf.PI * .5f;
            if (d <= arc1)
            {
                float a = d / 9f;
                at = new Vector3(9f - 9f * Mathf.Cos(a), .115f, -113f + 9f * Mathf.Sin(a));
                yaw = a * Mathf.Rad2Deg; curvature = 1f / 9f; return;
            }
            d -= arc1;
            if (d <= 2f) { at = new Vector3(9f + d, .115f, -104f); yaw = 90; return; }
            d -= 2f;
            float arc2 = 10f * Mathf.PI * .5f;
            if (d <= arc2)
            {
                float a = d / 10f;
                at = new Vector3(11f + 10f * Mathf.Sin(a), .115f, -94f - 10f * Mathf.Cos(a));
                yaw = 90 - a * Mathf.Rad2Deg; curvature = -1f / 10f; return;
            }
            d -= arc2;
            at = new Vector3(21f, .115f, -94f + Mathf.Min(d, 2f));
        }

        void SampleCamera(float t)
        {
            Vector3 from, target;
            float fov;
            var bus = BusRoot.position / K;
            if (t < 4f)
            {
                ShotName = "01 — One bus on the approach";
                float u = Smooth(t / 4f);
                from = bus + Vector3.Lerp(new Vector3(9, 3.3f, 11), new Vector3(8, 3.2f, 10), u);
                target = bus + new Vector3(0, 1.8f, 1.5f);
                fov = 46;
            }
            else if (t < 8f)
            {
                ShotName = "02 — Braking before the camp gate";
                float u = Smooth((t - 4f) / 4f);
                from = Vector3.Lerp(new Vector3(-9, 3.2f, -126), new Vector3(-8, 3, -125), u);
                target = bus + new Vector3(0, 1.8f, 1.8f);
                fov = 43;
            }
            else if (t < 12f)
            {
                ShotName = "03 — Original gate and sign opening";
                float u = Smooth((t - 8f) / 4f);
                from = Vector3.Lerp(new Vector3(10, 3.8f, -136), new Vector3(9, 3.6f, -135), u);
                target = new Vector3(0, 2.8f, -125);
                fov = 47;
            }
            else if (t < 17f)
            {
                ShotName = "04 — Through the gate";
                from = new Vector3(7f, 2.5f, -114);
                target = bus + new Vector3(0, 1.5f, 1);
                fov = 50;
            }
            else if (t < 24.2f)
            {
                ShotName = "05 — Arrival at the original bay";
                float u = Smooth((t - 17f) / 7.2f);
                from = Vector3.Lerp(new Vector3(35, 8, -114), new Vector3(35, 7, -105), u);
                target = bus + new Vector3(-1, 1.3f, 0);
                fov = 46;
            }
            else if (t < 27f)
            {
                ShotName = "06 — Pneumatic front doors";
                var door = DoorThreshold / K;
                from = door + new Vector3(5.3f, 1.5f, 2.1f);
                target = door + new Vector3(-.25f, .9f, 0);
                fov = 48;
            }
            else if (t < 36f)
            {
                ShotName = "07 — First fighters and luggage";
                float u = Smooth((t - 27f) / 9f);
                from = Vector3.Lerp(new Vector3(30, 2.3f, -82), new Vector3(31, 2.5f, -81), u);
                target = new Vector3(23.8f, 1.25f, -86);
                fov = 49;
            }
            else if (t < 45f)
            {
                ShotName = "08 — The team joins the trainer";
                float u = Smooth((t - 36f) / 9f);
                from = Vector3.Lerp(new Vector3(29, 2.2f, -75), new Vector3(30, 2.2f, -75), u);
                target = new Vector3(24.5f, 1.3f, -84.5f);
                fov = 48;
            }
            else if (t < 52f)
            {
                ShotName = "09 — All eight arrive";
                float u = Smooth((t - 45f) / 7f);
                from = Vector3.Lerp(new Vector3(32, 3.1f, -77), new Vector3(33, 3.5f, -76), u);
                target = new Vector3(24.5f, 1.35f, -84);
                fov = 49;
            }
            else
            {
                ShotName = "10 — Welcome to BRAXHORN camp";
                float u = Smooth((t - 52f) / 8f);
                from = Vector3.Lerp(new Vector3(34, 5.4f, -73), new Vector3(37, 9.5f, -69), u);
                target = Vector3.Lerp(new Vector3(25, 1.4f, -83), new Vector3(23, 1.9f, -88), u);
                fov = Mathf.Lerp(49, 51, u);
            }
            camera.transform.position = from * K;
            camera.transform.rotation = Quaternion.LookRotation(target * K - camera.transform.position, Vector3.up);
            camera.fieldOfView = fov;
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z) * K;
        public static Bounds BoundsOf(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0) throw new InvalidOperationException("No renderers to measure");
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
