using UnityEngine;

namespace Crimson
{
    /// <summary>C switches: chase, cockpit, free orbit, front wheel, engine.</summary>
    [DefaultExecutionOrder(50)]
    public class RoadsterCamera : MonoBehaviour
    {
        public RoadsterController car; public Transform driverEye;
        public float chaseDistance = 5.6f, chaseHeight = 1.75f, chaseFov = 52f, cockpitFov = 68f;
        public int mode; Vector2 look; float zoom = 1, idle; Vector3 vel; Camera cam; float yaw; Vector3 pos; bool snap = true;

        void Awake() { cam = GetComponent<Camera>(); }

        void LateUpdate()
        {
            if (!car) return; var t = car.transform; var i = car.input; float dt = Time.deltaTime;
            if (i)
            {
                if (i.NextCamera) { mode = (mode + 1) % 5; look = Vector2.zero; snap = true; }
                if (i.Look.sqrMagnitude > 0.0001f) { look += i.Look; idle = 0; } else idle += dt;
                zoom = Mathf.Clamp(zoom - i.Zoom * 0.08f, 0.5f, 2f);
            }
            look.y = Mathf.Clamp(look.y, -70, 70);
            if (mode != 2 && idle > 1.2f) look = Vector2.Lerp(look, Vector2.zero, 1 - Mathf.Exp(-3f * dt));
            float fov = chaseFov, near = 0.08f; Vector3 target; Quaternion rot;
            switch (mode)
            {
                case 1:
                    near = 0.03f; target = driverEye ? driverEye.position : t.TransformPoint(-0.37f, 1.1f, -1.9f); rot = t.rotation * Quaternion.Euler(7f - look.y, look.x + car.SteerInput * 7f, 0); fov = cockpitFov;
                    transform.SetPositionAndRotation(target, rot); break;
                case 2:
                    { var c = t.TransformPoint(0, 0.55f, -1.45f); rot = Quaternion.Euler(Mathf.Clamp(14f - look.y, -3, 85), look.x + 215f, 0); target = c - rot * Vector3.forward * 5.6f * zoom; if (target.y < 0.15f + t.position.y) target.y = 0.15f + t.position.y; transform.SetPositionAndRotation(target, Quaternion.LookRotation(c - target)); fov = 40; break; }
                case 3:
                    target = t.TransformPoint(-1.55f, 0.75f, -2.3f); transform.SetPositionAndRotation(target, Quaternion.LookRotation(t.TransformPoint(-0.75f, 0.42f, 0.4f) - target, t.up)); fov = 60; break;
                case 4:
                    target = t.TransformPoint(1.0f, 1.75f, 1.0f); transform.SetPositionAndRotation(target, Quaternion.LookRotation(t.TransformPoint(0, 0.5f, -0.25f) - target, Vector3.up)); fov = 52; break;
                default:
                    {
                        float want = t.eulerAngles.y; yaw = snap ? want : Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-Mathf.Lerp(2.2f, 6f, car.SpeedKmh / 90f) * dt));
                        var r = Quaternion.Euler(Mathf.Clamp(-look.y, -10, 60), yaw + look.x, 0); var c = t.TransformPoint(0, 0, -1.45f) + Vector3.up * 0.85f; float d = (chaseDistance + car.SpeedKmh * 0.006f) * zoom;
                        target = c - r * Vector3.forward * d + Vector3.up * (chaseHeight - 0.85f) * zoom;
                        if (Physics.Linecast(c, target, out var h, ~0, QueryTriggerInteraction.Ignore) && h.rigidbody != car.Body) target = h.point + h.normal * 0.2f;
                        pos = snap ? target : Vector3.SmoothDamp(pos, target, ref vel, 0.05f); transform.SetPositionAndRotation(pos, Quaternion.LookRotation(c + Vector3.up * 0.15f - pos)); fov = chaseFov + Mathf.Clamp(car.SpeedKmh * 0.06f, 0, 14); break;
                    }
            }
            if (cam) { cam.fieldOfView = snap ? fov : Mathf.Lerp(cam.fieldOfView, fov, 1 - Mathf.Exp(-6f * dt)); cam.nearClipPlane = near; }
            snap = false;
        }
    }
}
