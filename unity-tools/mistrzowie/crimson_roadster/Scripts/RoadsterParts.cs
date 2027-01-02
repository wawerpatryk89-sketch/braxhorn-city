using System;
using UnityEngine;

namespace Crimson
{
    /// <summary>Everything that moves: steering wheel, pedals, gear lever, needles, clock, pulleys, fan, engine rock, doors and hood.</summary>
    public class RoadsterParts : MonoBehaviour
    {
        /// <summary>A part that turns around an axis given in car space (x right, y up, z forward).</summary>
        [Serializable]
        public class Part
        {
            public Transform t;
            public Vector3 axis = Vector3.right;
            [NonSerialized] Quaternion rest; [NonSerialized] Vector3 local, restPos; [NonSerialized] bool ready;
            public void Init(Transform car)
            {
                if (!t || ready) return;
                rest = t.localRotation; restPos = t.localPosition; local = Quaternion.Inverse(t.parent.rotation) * (car.rotation * axis.normalized); ready = true;
            }
            public void Rotate(float deg) { if (ready) t.localRotation = Quaternion.AngleAxis(deg, local) * rest; }
            public void Rotate(Quaternion carSpace, Transform car)
            {
                if (!ready) return; var toLocal = Quaternion.Inverse(t.parent.rotation) * car.rotation;
                t.localRotation = toLocal * carSpace * Quaternion.Inverse(toLocal) * rest;
            }
        }

        public RoadsterController car;
        public RoadsterAudio sound;
        public AudioClip doorOpen, doorClose, hoodMove;

        [Header("Cockpit")]
        public Part steeringWheel; public float steeringWheelRange = 430f;
        public Part needleSpeed, needleRpm, needleFuel;
        public float needleSweep = 270f, speedoMax = 260f, tachoMax = 8000f;
        public Part pedalThrottle, pedalBrake, pedalClutch; public float pedalTravel = 17f;
        public Part shifter; public float shifterSide = 9f, shifterFore = 11f;
        public Part clockHour, clockMinute, clockSecond;

        [Header("Engine bay")]
        public Part engine; public Part fan; public Part[] pulleys; [Tooltip("Speed relative to the crankshaft.")] public float[] pulleyRatio;
        public float engineRock = 0.55f;

        [Header("Doors and hood")]
        public Part doorLeft, doorRight, hood; public float doorAngle = 62f, hoodAngle = 52f, doorSpeed = 1.7f;

        public bool DoorLeftOpen { get; private set; }
        public bool DoorRightOpen { get; private set; }
        public bool HoodOpen { get; private set; }

        float doorL, doorR, hoodT, sw, speed, rpm, rock, rockV; float[] spin; float fanSpin; Vector2 lever; float lastLoad;

        void Awake()
        {
            if (!car) car = GetComponentInParent<RoadsterController>();
            if (!sound) sound = GetComponentInChildren<RoadsterAudio>();
            var root = car ? car.transform : transform;
            foreach (var p in new[] { steeringWheel, needleSpeed, needleRpm, needleFuel, pedalThrottle, pedalBrake, pedalClutch, shifter, clockHour, clockMinute, clockSecond, engine, fan, doorLeft, doorRight, hood }) p?.Init(root);
            foreach (var p in pulleys) p?.Init(root);
            spin = new float[pulleys.Length];
        }

        public void ToggleHood() { HoodOpen = !HoodOpen; if (sound) sound.PlayOneShot(hoodMove, 0.6f); }
        public void ToggleDoor(bool left) { bool open = left ? (DoorLeftOpen = !DoorLeftOpen) : (DoorRightOpen = !DoorRightOpen); if (sound && open) sound.PlayOneShot(doorOpen, 0.7f); }

        static float Ease(float t) => t * t * (3 - 2 * t);

        void Update()
        {
            if (!car) return;
            float dt = Time.deltaTime; var inp = car.input;
            if (inp)
            {
                if (inp.ToggleHood && car.SpeedKmh < 15f) ToggleHood();
                if (inp.ToggleDoorLeft && car.SpeedKmh < 15f) ToggleDoor(true);
                if (inp.ToggleDoorRight && car.SpeedKmh < 15f) ToggleDoor(false);
            }
            if (car.SpeedKmh > 25f) { if (HoodOpen) ToggleHood(); DoorLeftOpen = DoorRightOpen = false; }

            bool wasL = doorL > 0, wasR = doorR > 0;
            doorL = Mathf.MoveTowards(doorL, DoorLeftOpen ? 1 : 0, doorSpeed * dt); doorR = Mathf.MoveTowards(doorR, DoorRightOpen ? 1 : 0, doorSpeed * dt); hoodT = Mathf.MoveTowards(hoodT, HoodOpen ? 1 : 0, 0.8f * dt);
            if (sound && ((wasL && doorL <= 0) || (wasR && doorR <= 0))) sound.PlayOneShot(doorClose, 0.9f);
            // hinges are at the front edge, the rear of each panel swings out or up
            doorLeft.Rotate(doorAngle * Ease(doorL)); doorRight.Rotate(-doorAngle * Ease(doorR)); hood.Rotate(hoodAngle * Ease(hoodT));

            sw = Mathf.Lerp(sw, car.SteerInput, 1 - Mathf.Exp(-14f * dt)); steeringWheel.Rotate(-sw * steeringWheelRange * 0.5f);
            speed = Mathf.Lerp(speed, Mathf.Abs(car.ForwardSpeed) * 3.6f, 1 - Mathf.Exp(-10f * dt)); rpm = Mathf.Lerp(rpm, car.Rpm, 1 - Mathf.Exp(-16f * dt));
            needleSpeed.Rotate(Mathf.Clamp01(speed / speedoMax) * needleSweep); needleRpm.Rotate(Mathf.Clamp01(rpm / tachoMax) * needleSweep); needleFuel.Rotate((car.EngineOn || car.Starting ? car.Fuel : 0) * needleSweep);
            pedalThrottle.Rotate(car.ThrottlePedal * pedalTravel); pedalBrake.Rotate(car.BrakePedal * pedalTravel); pedalClutch.Rotate((car.Shifting || (!car.EngineOn) ? 1 : 0) * pedalTravel * 1.2f);

            // H pattern: 1-3-5-R forward, 2-4-6 back
            int g = car.Gear; Vector2 want = Vector2.zero;
            if (!car.Shifting && g != 0) { int i = g < 0 ? 6 : g - 1; want = new Vector2(-1f + (i / 2) * 0.667f, i % 2 == 0 ? 1 : -1); }
            lever = Vector2.MoveTowards(lever, want, 14f * dt);
            shifter.Rotate(Quaternion.Euler(lever.y * shifterFore, 0, -lever.x * shifterSide), car.transform);

            var now = DateTime.Now; float sec = now.Second + now.Millisecond * 0.001f, min = now.Minute + sec / 60f, hour = now.Hour % 12 + min / 60f;
            clockSecond.Rotate(Mathf.Floor(sec) * 6f); clockMinute.Rotate(min * 6f); clockHour.Rotate(hour * 30f);

            // pulleys: above a few hundred rpm the real speed would only flicker, so it is capped
            float deg = Mathf.Min(car.Rpm, 2600f) * 6f * dt;
            for (int i = 0; i < pulleys.Length; i++) { spin[i] = Mathf.Repeat(spin[i] + deg * (i < pulleyRatio.Length ? pulleyRatio[i] : 1), 360f); pulleys[i].Rotate(spin[i]); }
            fanSpin = Mathf.Repeat(fanSpin + deg * 1.25f, 360f); fan.Rotate(fanSpin);

            // the torque twists the engine in its mounts
            float kick = (car.EngineLoad - lastLoad) * 30f; lastLoad = car.EngineLoad; rockV += (kick - rock * 260f - rockV * 16f) * dt; rock += rockV * dt * 8f; rock = Mathf.Clamp(rock, -2f, 2f);
            float idle = car.Rpm > 60f ? Mathf.Sin(Time.time * car.Rpm / 60f * 2f * Mathf.PI * 0.5f) * 0.12f * Mathf.Clamp01(1500f / Mathf.Max(car.Rpm, 1f)) : 0;
            engine.Rotate((rock + car.EngineLoad * 0.8f) * engineRock + idle);
        }
    }
}
