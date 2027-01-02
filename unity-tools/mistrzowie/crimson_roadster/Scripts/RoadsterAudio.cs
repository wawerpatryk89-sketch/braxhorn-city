using System;
using UnityEngine;

namespace Crimson
{
    /// <summary>
    /// Engine sound: every recorded speed exists once under load and once on the overrun. Two neighbouring speeds are
    /// cross-faded and pitched to the real rpm, load fades between both sets. Plus starter, pops, tyres, wind, road and horn.
    /// </summary>
    public class RoadsterAudio : MonoBehaviour
    {
        [Serializable] public class RpmClip { public float rpm; public AudioClip on, off; }

        public RoadsterController car;
        public RoadsterInput input;
        [Tooltip("Sorted from low to high rpm.")] public RpmClip[] engine;
        public AudioClip starter, stop, skid, wind, road, horn, shift;
        public AudioClip[] pops;
        public Transform[] exhausts;
        public Transform engineBay;
        [Range(0, 1)] public float masterVolume = 0.9f;
        [Range(0, 1)] public float popChance = 0.55f;

        /// <summary>Raised with every exhaust pop, drives the flames.</summary>
        public event Action Popped;

        AudioSource[] on, off; AudioSource starterSrc, skidSrc, windSrc, roadSrc, hornSrc, oneShot, popSrc;
        float load, rpm, fade, lastLoad, popTimer, smoothSkid; int popsLeft;

        AudioSource Make(string n, AudioClip c, Transform at, bool loop, float min, float max)
        {
            var g = new GameObject(n); g.transform.SetParent(at ? at : transform, false);
            var s = g.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 1; s.dopplerLevel = 0.6f; s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = min; s.maxDistance = max; s.volume = 0; s.priority = 32;
            if (loop && c) { s.timeSamples = 0; s.Play(); }
            return s;
        }

        void Awake()
        {
            if (!car) car = GetComponentInParent<RoadsterController>();
            if (!input && car) input = car.input ? car.input : car.GetComponent<RoadsterInput>();
            var ex = exhausts != null && exhausts.Length > 0 ? exhausts[0] : transform;
            on = new AudioSource[engine.Length]; off = new AudioSource[engine.Length];
            for (int i = 0; i < engine.Length; i++)
            {
                // the lower half of the range comes from the exhaust, both are heard together anyway
                on[i] = Make("Engine on " + engine[i].rpm, engine[i].on, ex, true, 4f, 250f);
                off[i] = Make("Engine off " + engine[i].rpm, engine[i].off, ex, true, 4f, 250f);
            }
            starterSrc = Make("Starter", starter, engineBay, false, 3f, 80f);
            skidSrc = Make("Skid", skid, transform, true, 4f, 150f);
            windSrc = Make("Wind", wind, transform, true, 3f, 60f);
            roadSrc = Make("Road", road, transform, true, 3f, 60f);
            hornSrc = Make("Horn", horn, engineBay, true, 6f, 300f);
            oneShot = Make("One shots", null, transform, false, 2f, 60f); oneShot.volume = 1;
            popSrc = Make("Exhaust pops", null, ex, false, 5f, 250f); popSrc.volume = 1;
        }

        void OnEnable()
        {
            if (!car) return;
            car.EngineStarted += OnStart; car.EngineStopped += OnStop; car.GearChanged += OnShift;
        }
        void OnDisable()
        {
            if (!car) return;
            car.EngineStarted -= OnStart; car.EngineStopped -= OnStop; car.GearChanged -= OnShift;
        }

        void OnStart() { if (starterSrc && starter) { starterSrc.volume = masterVolume; starterSrc.Play(); } }
        void OnStop() { if (starterSrc) starterSrc.Stop(); if (oneShot && stop && fade > 0.3f) popSrc.PlayOneShot(stop, masterVolume * 0.8f); }
        void OnShift() { if (oneShot && shift) oneShot.PlayOneShot(shift, 0.35f * masterVolume); if (car.ThrottlePedal > 0.7f && car.Rpm > 5000) QueuePops(1); }
        public void PlayOneShot(AudioClip c, float v) { if (oneShot && c) oneShot.PlayOneShot(c, v * masterVolume); }
        void QueuePops(int n) { if (UnityEngine.Random.value < popChance) { popsLeft = Mathf.Max(popsLeft, UnityEngine.Random.Range(1, n + 2)); popTimer = UnityEngine.Random.Range(0.05f, 0.18f); } }

        void Update()
        {
            if (!car || engine.Length == 0) return;
            float dt = Time.deltaTime;
            rpm = Mathf.Lerp(rpm, car.Rpm, 1 - Mathf.Exp(-30f * dt));
            load = Mathf.Lerp(load, car.EngineLoad, 1 - Mathf.Exp(-14f * dt));
            fade = Mathf.MoveTowards(fade, car.EngineOn ? 1 : 0, dt * (car.EngineOn ? 7f : 9f));
            if (car.EngineOn && starterSrc.isPlaying) { starterSrc.volume = Mathf.MoveTowards(starterSrc.volume, 0, dt * 4f); if (starterSrc.volume <= 0.001f) starterSrc.Stop(); }

            // lifting off at high revs
            if (lastLoad > 0.6f && car.EngineLoad < 0.12f && rpm > 4200) QueuePops(3);
            lastLoad = Mathf.Lerp(lastLoad, car.EngineLoad, 1 - Mathf.Exp(-9f * dt));
            if (popsLeft > 0 && (popTimer -= dt) <= 0 && pops != null && pops.Length > 0)
            {
                popSrc.pitch = UnityEngine.Random.Range(0.85f, 1.2f); popSrc.PlayOneShot(pops[UnityEngine.Random.Range(0, pops.Length)], UnityEngine.Random.Range(0.35f, 0.8f) * masterVolume * fade); Popped?.Invoke();
                popsLeft--; popTimer = UnityEngine.Random.Range(0.06f, 0.28f);
            }

            int hi = 0; while (hi < engine.Length - 1 && engine[hi].rpm < rpm) hi++;
            int lo = Mathf.Max(0, hi - 1);
            float t = hi == lo ? 1 : Mathf.InverseLerp(engine[lo].rpm, engine[hi].rpm, rpm);
            float gOn = Mathf.Sin(load * Mathf.PI * 0.5f), gOff = Mathf.Cos(load * Mathf.PI * 0.5f);
            for (int i = 0; i < engine.Length; i++)
            {
                float w = i == hi && i == lo ? 1 : i == hi ? Mathf.Sin(t * Mathf.PI * 0.5f) : i == lo ? Mathf.Cos(t * Mathf.PI * 0.5f) : 0;
                float p = Mathf.Clamp(rpm / engine[i].rpm, 0.35f, 2.2f), v = w * fade * masterVolume;
                on[i].pitch = off[i].pitch = p; on[i].volume = v * gOn; off[i].volume = v * gOff;
            }

            float kmh = car.SpeedKmh, ts = Time.timeScale;
            smoothSkid = Mathf.Lerp(smoothSkid, car.SkidAmount, 1 - Mathf.Exp(-12f * dt));
            skidSrc.volume = smoothSkid * 0.75f * masterVolume; skidSrc.pitch = Mathf.Lerp(0.85f, 1.12f, Mathf.Clamp01(kmh / 120f));
            windSrc.volume = Mathf.Pow(Mathf.Clamp01(kmh / 240f), 1.6f) * 0.8f * masterVolume; windSrc.pitch = Mathf.Lerp(0.75f, 1.35f, kmh / 260f);
            roadSrc.volume = (car.AnyGrounded ? 1 : 0) * Mathf.Clamp01(kmh / 130f) * 0.5f * masterVolume; roadSrc.pitch = Mathf.Lerp(0.6f, 1.5f, kmh / 200f);
            hornSrc.volume = Mathf.MoveTowards(hornSrc.volume, input && input.Horn ? masterVolume * 0.7f : 0, dt * 12f);
            if (ts == 0) foreach (var s in on) s.volume = 0;
        }
    }
}
