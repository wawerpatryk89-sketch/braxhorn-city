using System;
using UnityEngine;

namespace Crimson
{
    /// <summary>
    /// Drivetrain and chassis: V8 torque curve, flywheel, clutch, 6-speed gearbox (automatic or manual), limited slip
    /// differential, steering, brakes with ABS, traction control, anti-roll bars, drag and downforce.
    /// The physics runs on Unity WheelColliders, all values are SI unless the name says otherwise.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(-20)]
    public class RoadsterController : MonoBehaviour
    {
        [Serializable]
        public class Wheel
        {
            public WheelCollider collider;
            [Tooltip("Steers and moves with the suspension.")] public Transform hub;
            [Tooltip("Child of the hub, spins.")] public Transform wheel;
            public bool front;
            public bool left;
            [NonSerialized] public Quaternion hubRest, wheelRest;
            [NonSerialized] public Vector3 hubRestPos;
            [NonSerialized] public float spin;
            [NonSerialized] public float slipForward, slipSide, compression;
            [NonSerialized] public bool grounded;
        }

        [Header("Setup (filled by the builder)")]
        public Wheel[] wheels = new Wheel[4];           // FL, FR, RL, RR
        public Transform centerOfMass;
        public RoadsterInput input;

        [Header("Engine")]
        public float idleRpm = 850f;
        public float redlineRpm = 7000f;
        public float limiterRpm = 7150f;
        [Tooltip("Torque in Nm over rpm. The default peaks at 560 Nm / about 480 hp.")]
        public AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(0, 180), new Keyframe(1000, 360), new Keyframe(2500, 480), new Keyframe(4500, 560),
            new Keyframe(6000, 530), new Keyframe(7000, 455), new Keyframe(7600, 250));
        [Tooltip("Friction + pumping torque at the redline with closed throttle.")] public float engineBrakeTorque = 110f;
        [Tooltip("Rotating mass of crank and flywheel, kg m^2.")] public float engineInertia = 0.22f;

        [Header("Transmission")]
        public bool automatic = true;
        public float[] gearRatios = { 2.97f, 2.07f, 1.43f, 1.10f, 0.86f, 0.68f };
        public float reverseRatio = 2.90f;
        public float finalDrive = 3.42f;
        public float shiftTime = 0.22f;
        public float upshiftRpm = 6700f;
        public float downshiftRpm = 2700f;
        [Range(0, 1)] public float efficiency = 0.88f;
        [Tooltip("Torque the clutch can carry, Nm.")] public float clutchCapacity = 850f;
        [Tooltip("0 = open differential, 1 = locked.")] [Range(0, 1)] public float limitedSlip = 0.45f;

        [Header("Steering")]
        public float maxSteerAngle = 34f;
        [Tooltip("Steering lock that is left at high speed.")] public float highSpeedSteerAngle = 7f;
        public float highSpeedKmh = 200f;

        [Header("Brakes")]
        public float brakeTorque = 3600f;
        [Range(0.4f, 0.8f)] public float frontBias = 0.62f;
        public float handbrakeTorque = 4200f;
        public bool abs = true;
        public bool tractionControl = true;
        [Range(0.05f, 1f)] public float slipLimit = 0.28f;

        [Header("Chassis")]
        public float frontAntiRoll = 16000f;
        public float rearAntiRoll = 12000f;
        public float dragArea = 0.62f;                   // Cd * A
        public float downforce = 1.1f;                   // N per (m/s)^2

        public bool EngineOn { get; private set; }
        public bool Starting { get; private set; }
        public float Rpm { get; private set; }
        /// <summary>-1 reverse, 0 neutral, 1..n forward.</summary>
        public int Gear { get; private set; }
        public bool Shifting => shiftTimer > 0;
        public float SpeedKmh { get; private set; }
        public float ForwardSpeed { get; private set; }
        /// <summary>What the engine gets (after limiter, traction control and gear shifts).</summary>
        public float EngineLoad { get; private set; }
        public float ThrottlePedal { get; private set; }
        public float BrakePedal { get; private set; }
        public float ClutchPedal { get; private set; }
        public float SteerInput { get; private set; }
        public float Fuel { get; private set; } = 0.82f;
        public float SkidAmount { get; private set; }
        public bool AnyGrounded { get; private set; }
        public Rigidbody Body { get; private set; }

        public event Action EngineStarted, EngineStopped, GearChanged;
        public event Action<float> LimiterHit;

        float shiftTimer, startTimer, limiterCut, tcCut = 1f, autoHold;
        bool clutchLocked;
        int nextGear;
        const float RadToRpm = 9.5492966f;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            if (!input) input = GetComponent<RoadsterInput>();
            if (centerOfMass) Body.centerOfMass = transform.InverseTransformPoint(centerOfMass.position);
            foreach (var w in wheels)
            {
                if (w.collider) w.collider.ConfigureVehicleSubsteps(5f, 14, 8);
                if (w.hub) { w.hubRest = w.hub.localRotation; w.hubRestPos = w.hub.localPosition; }
                if (w.wheel) w.wheelRest = w.wheel.localRotation;
            }
            Gear = 0;
        }

        void Start() { StartEngine(); }

        // ------------------------------------------------------------------ engine on / off
        public void StartEngine()
        {
            if (EngineOn || Starting || Fuel <= 0) return;
            Starting = true; startTimer = 1.05f; EngineStarted?.Invoke();
        }

        public void StopEngine()
        {
            if (!EngineOn && !Starting) return;
            EngineOn = Starting = false; EngineStopped?.Invoke();
        }

        public void ShiftTo(int gear)
        {
            gear = Mathf.Clamp(gear, -1, gearRatios.Length);
            if (gear == Gear || Shifting) return;
            nextGear = gear; shiftTimer = shiftTime; GearChanged?.Invoke();
        }

        public void ResetUpright()
        {
            var p = transform.position + Vector3.up * 0.8f;
            var f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            var r = Quaternion.LookRotation(f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized, Vector3.up);
            transform.SetPositionAndRotation(p, r);
            SetVelocity(Vector3.zero); Body.angularVelocity = Vector3.zero;
        }

        float RatioOf(int g) => g == 0 ? 0 : g < 0 ? -reverseRatio * finalDrive : gearRatios[g - 1] * finalDrive;

        void Update()
        {
            if (!input) return;
            if (input.ToggleEngine) { if (EngineOn || Starting) StopEngine(); else StartEngine(); }
            if (input.ToggleGearbox) automatic = !automatic;
            if (input.ResetCar) ResetUpright();
            if (!automatic || Gear <= 0)
            {
                if (input.ShiftUp) ShiftTo(Gear + 1);
                if (input.ShiftDown) ShiftTo(Gear - 1);
            }
            UpdateVisuals(Time.deltaTime);
        }

        // ------------------------------------------------------------------ physics
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 v = GetVelocity();
            ForwardSpeed = Vector3.Dot(v, transform.forward); SpeedKmh = v.magnitude * 3.6f;
            float gas = input ? input.Throttle : 0, brake = input ? input.Brake : 0; bool hand = input && input.Handbrake;
            SteerInput = input ? input.Steer : 0;

            if (automatic) AutomaticGearbox(ref gas, ref brake, dt);
            ThrottlePedal = gas; BrakePedal = brake;
            if (Shifting) { shiftTimer -= dt; if (shiftTimer <= shiftTime * 0.5f) Gear = nextGear; }

            Steer(); ReadWheels(); Engine(gas, dt); Brakes(brake, hand); AntiRoll(0, 1, frontAntiRoll); AntiRoll(2, 3, rearAntiRoll);

            float s2 = v.sqrMagnitude;
            if (s2 > 0.01f) Body.AddForce(-v.normalized * (0.5f * 1.2f * dragArea * s2));
            if (AnyGrounded) Body.AddForce(-transform.up * (downforce * ForwardSpeed * ForwardSpeed));
        }

        void AutomaticGearbox(ref float gas, ref float brake, float dt)
        {
            // at a standstill S selects reverse and W selects first gear
            float speed = ForwardSpeed;
            if (Gear >= 0 && speed < 0.6f && brake > 0.3f && gas < 0.05f) { autoHold += dt; if (autoHold > 0.25f) { ShiftTo(-1); autoHold = 0; } }
            else if (Gear <= 0 && speed > -0.6f && gas > 0.05f && Gear != 1) { if (Gear < 0) { autoHold += dt; if (autoHold > 0.15f) { ShiftTo(1); autoHold = 0; } } else ShiftTo(1); }
            else autoHold = 0;
            if (Gear < 0) { float t = gas; gas = brake; brake = t; }
            if (Shifting || Gear < 1) return;
            float kick = Mathf.Lerp(0.36f, 1f, gas);
            if (Rpm > upshiftRpm * kick && Gear < gearRatios.Length && gas > 0.02f && MaxRearSlip() < 0.5f) ShiftTo(Gear + 1);
            else if (Gear > 1)
            {
                float after = Rpm * gearRatios[Gear - 2] / gearRatios[Gear - 1];
                float low = Mathf.Lerp(1500f, downshiftRpm * 1.45f, gas);
                if (Rpm < low && after < upshiftRpm * 0.9f) ShiftTo(Gear - 1);
            }
        }

        void Engine(float gas, float dt)
        {
            Starting = Starting && !EngineOn;
            if (Starting)
            {
                startTimer -= dt; Rpm = Mathf.MoveTowards(Rpm, 230f, 1800f * dt);
                if (startTimer <= 0) { EngineOn = true; Starting = false; Rpm = 1400f; }
            }
            if (EngineOn && Fuel <= 0) StopEngine();

            float ratio = Shifting ? 0 : RatioOf(Gear);
            float wheelRpm = (wheels[2].collider.rpm + wheels[3].collider.rpm) * 0.5f;
            float shaftRpm = wheelRpm * ratio;                       // gearbox input speed

            limiterCut = Mathf.Max(0, limiterCut - dt);
            if (Rpm > limiterRpm) { limiterCut = 0.055f; LimiterHit?.Invoke(Rpm); }
            float demand = gas;
            if (Shifting) demand *= 0.05f;
            TractionControl(dt); demand *= tcCut;
            if (limiterCut > 0) demand = 0;
            // idle governor
            if (EngineOn) demand = Mathf.Max(demand, Mathf.Clamp01((idleRpm + 62f - Rpm) / 260f) * 0.45f);
            EngineLoad = EngineOn ? demand : 0;

            float rpm01 = Mathf.Clamp01(Rpm / redlineRpm);
            float friction = engineBrakeTorque * (0.25f + 0.75f * rpm01) * (Rpm > 20 ? 1 : 0);
            float combustion = EngineOn ? torqueCurve.Evaluate(Rpm) * demand : 0;
            float engineTorque = combustion - friction * (1 - demand * 0.6f);

            // the clutch opens near idle and during shifts
            float engage = ratio == 0 ? 0 : Mathf.Clamp01(Mathf.InverseLerp(idleRpm * 0.95f, 1900f, Mathf.Max(Rpm, shaftRpm)));
            if (!EngineOn && ratio != 0) engage = Starting ? 0 : 0.35f;
            if (input && input.Handbrake && Gear > 0) engage *= 0.1f;
            ClutchPedal = 1 - (ratio == 0 ? (Gear == 0 && !Shifting ? 1 : 0) : engage);

            // inertia behind the clutch, reduced to the gearbox input: wheels, plus the whole car while the tyres grip
            float r = wheels[2].collider.radius, grip = AnyGrounded ? 1 - Mathf.InverseLerp(0.15f, 0.45f, MaxRearSlip()) : 0;
            float outInertia = ratio == 0 ? 1 : (wheels[2].collider.mass * r * r + Body.mass * r * r * grip) / (ratio * ratio);
            float slipRpm = Rpm - shaftRpm, clutchTorque = 0;
            if (ratio == 0 || engage < 0.9f) clutchLocked = false;
            else if (Mathf.Abs(slipRpm) < 650f) clutchLocked = true;

            if (Starting) { }
            else if (clutchLocked)
            {
                clutchTorque = engineTorque * outInertia / (outInertia + engineInertia);
                Rpm = Mathf.Lerp(Rpm, Mathf.Max(0, shaftRpm), 1 - Mathf.Exp(-25f * dt));
            }
            else
            {
                if (ratio != 0)
                {
                    float reduced = outInertia * engineInertia / (outInertia + engineInertia);
                    float stiff = Mathf.Min(14f, 0.7f * reduced / dt), cap = clutchCapacity * engage;
                    clutchTorque = Mathf.Clamp(slipRpm / RadToRpm * stiff, -cap, cap);
                }
                Rpm = Mathf.Clamp(Rpm + (engineTorque - clutchTorque) / engineInertia * dt * RadToRpm, 0, limiterRpm + 250f);
            }

            float axle = clutchTorque * ratio * (clutchTorque * ratio * wheelRpm >= 0 ? efficiency : 1f);
            float diff = (wheels[2].collider.rpm - wheels[3].collider.rpm) / RadToRpm;
            float lockT = Mathf.Clamp(diff * 90f * limitedSlip, -900f * limitedSlip, 900f * limitedSlip);
            wheels[2].collider.motorTorque = axle * 0.5f - lockT;
            wheels[3].collider.motorTorque = axle * 0.5f + lockT;

            // 60 l tank, about 30 % efficiency
            if (EngineOn) Fuel = Mathf.Max(0, Fuel - (combustion + 12f) * Rpm / RadToRpm * dt / 5.8e8f);
        }

        float MaxRearSlip() => Mathf.Max(Mathf.Abs(wheels[2].slipForward), Mathf.Abs(wheels[3].slipForward));

        void TractionControl(float dt)
        {
            float target = 1;
            if (tractionControl && Mathf.Abs(ForwardSpeed) < 70f)
            {
                float s = MaxRearSlip();
                if (s > slipLimit) target = Mathf.Clamp01(1 - (s - slipLimit) * 2.2f);
            }
            tcCut = Mathf.MoveTowards(tcCut, target, dt * (target < tcCut ? 14f : 4f));
        }

        void Brakes(float brake, bool hand)
        {
            for (int i = 0; i < 4; i++)
            {
                var w = wheels[i]; float t = brakeTorque * brake * (w.front ? frontBias : 1 - frontBias) ;
                if (abs && Mathf.Abs(ForwardSpeed) > 3f && w.grounded && -w.slipForward * Mathf.Sign(ForwardSpeed) > slipLimit) t *= 0.25f;
                if (hand && !w.front) { t = Mathf.Max(t, handbrakeTorque); }
                // keep the parked car still
                if (!hand && brake < 0.01f && ThrottlePedal < 0.01f && SpeedKmh < 1.2f) t = Mathf.Max(t, 260f);
                w.collider.brakeTorque = t;
            }
        }

        void Steer()
        {
            float max = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, Mathf.Pow(Mathf.Clamp01(SpeedKmh / highSpeedKmh), 0.6f));
            float a = SteerInput * max;
            // Ackermann: the inner wheel turns further
            float wb = Mathf.Abs(transform.InverseTransformPoint(wheels[0].collider.transform.position).z - transform.InverseTransformPoint(wheels[2].collider.transform.position).z);
            float track = Mathf.Abs(transform.InverseTransformPoint(wheels[0].collider.transform.position).x - transform.InverseTransformPoint(wheels[1].collider.transform.position).x);
            float l = a, r = a;
            if (Mathf.Abs(a) > 0.01f)
            {
                float radius = wb / Mathf.Tan(Mathf.Abs(a) * Mathf.Deg2Rad);
                float inner = Mathf.Atan(wb / (radius - track * 0.5f)) * Mathf.Rad2Deg, outer = Mathf.Atan(wb / (radius + track * 0.5f)) * Mathf.Rad2Deg;
                l = a < 0 ? -inner : outer; r = a < 0 ? -outer : inner;
            }
            wheels[0].collider.steerAngle = l; wheels[1].collider.steerAngle = r;
        }

        void ReadWheels()
        {
            SkidAmount = 0; AnyGrounded = false;
            foreach (var w in wheels)
            {
                w.grounded = w.collider.GetGroundHit(out var h); float travel = 1;
                if (w.grounded)
                {
                    AnyGrounded = true; w.slipForward = h.forwardSlip; w.slipSide = h.sidewaysSlip;
                    travel = (-w.collider.transform.InverseTransformPoint(h.point).y - w.collider.radius) / w.collider.suspensionDistance;
                    float f = Mathf.InverseLerp(0.30f, 0.9f, Mathf.Abs(h.forwardSlip)), s = Mathf.InverseLerp(0.22f, 0.7f, Mathf.Abs(h.sidewaysSlip));
                    if (SpeedKmh > 4f || Mathf.Abs(w.collider.rpm) > 60f) SkidAmount = Mathf.Max(SkidAmount, Mathf.Max(f, s));
                }
                else w.slipForward = w.slipSide = 0;
                w.compression = 1 - Mathf.Clamp01(travel);
            }
        }

        void AntiRoll(int l, int r, float stiffness)
        {
            float f = (wheels[l].compression - wheels[r].compression) * stiffness * wheels[l].collider.suspensionDistance;
            if (wheels[l].grounded) Body.AddForceAtPosition(wheels[l].collider.transform.up * f, wheels[l].collider.transform.position);
            if (wheels[r].grounded) Body.AddForceAtPosition(wheels[r].collider.transform.up * -f, wheels[r].collider.transform.position);
        }

        void UpdateVisuals(float dt)
        {
            foreach (var w in wheels)
            {
                if (!w.collider || !w.hub) continue;
                w.collider.GetWorldPose(out var pos, out _);
                var parent = w.hub.parent;
                w.hub.position = pos;
                // rotations are built around the car axes so they do not depend on how the FBX axes were imported
                Vector3 up = parent.InverseTransformDirection(transform.up), right = parent.InverseTransformDirection(transform.right);
                w.hub.localRotation = Quaternion.AngleAxis(w.collider.steerAngle, up) * w.hubRest;
                w.spin = Mathf.Repeat(w.spin + w.collider.rpm * 6f * dt, 360f);
                if (w.wheel)
                {
                    Vector3 axle = w.hub.InverseTransformDirection(Quaternion.AngleAxis(w.collider.steerAngle, transform.up) * transform.right);
                    w.wheel.localRotation = Quaternion.AngleAxis(w.spin, axle) * w.wheelRest;
                }
            }
        }

        Vector3 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return Body.linearVelocity;
#else
            return Body.velocity;
#endif
        }

        void SetVelocity(Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            Body.linearVelocity = v;
#else
            Body.velocity = v;
#endif
        }
    }
}
