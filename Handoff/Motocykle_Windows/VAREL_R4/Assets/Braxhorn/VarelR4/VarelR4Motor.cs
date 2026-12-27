using UnityEngine;

namespace Braxhorn.Varel
{
    // Prefab axes are +Z forward, +Y up, +X rider's right. Positions are metres.
    [DisallowMultipleComponent]
    public sealed class VarelR4Motor : MonoBehaviour
    {
        public Transform frontWheel, rearWheel, fork, outlet;
        public ParticleSystem vapour;
        public AudioClip startClip, releaseClip, showcaseClip;
        public AudioClip[] loops;
        public AudioSource effects;
        public AudioSource[] layers;
        public Light lowBeam, brakeLamp;
        [Header("Input from the driving controller")]
        public bool ignition;
        [Range(0, 1)] public float throttle;
        [Range(-1, 1)] public float steering;
        [Range(0, 1)] public float brake;
        public float speedMetresPerSecond;
        [Tooltip("Set a positive value to override the free-rev simulation.")]
        public float externalRpm;
        public bool headlight = true;
        [Range(0, 2)] public float vapourIntensity = 1;
        public float Rpm { get; private set; }
        public bool ShowRunning { get; private set; }
        public float ShowTime => ShowRunning && effects != null ? effects.time : 0f;
        readonly float[] centres = { 1450, 2700, 4800, 9600 };
        Quaternion forkStart, frontStart, rearStart;
        Vector3 frontAxle, rearAxle;
        float frontPhase, rearPhase, cold, pulse, lastThrottle, startAge, lastSnap;
        bool running;

        void Awake()
        {
            forkStart = fork.localRotation;
            frontStart = frontWheel.localRotation;
            rearStart = rearWheel.localRotation;
            frontAxle = frontWheel.InverseTransformDirection(transform.right);
            rearAxle = rearWheel.InverseTransformDirection(transform.right);
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].clip = loops[i];
                layers[i].loop = true;
                layers[i].volume = 0;
            }
            vapour.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void SetRide(bool on, float rpm, float gas, float speedMs, float steer, float braking)
        {
            if (ShowRunning) StopShow();
            ignition = on;
            externalRpm = Mathf.Max(0, rpm);
            throttle = Mathf.Clamp01(gas);
            speedMetresPerSecond = speedMs;
            steering = Mathf.Clamp(steer, -1, 1);
            brake = Mathf.Clamp01(braking);
        }

        public void PlayShow()
        {
            StopShow();
            ignition = false;
            speedMetresPerSecond = 0;
            ShowRunning = true;
            cold = 1;
            effects.clip = showcaseClip;
            effects.volume = .88f;
            effects.Play();
            vapour.Play();
        }

        public void StopShow()
        {
            ShowRunning = false;
            running = false;
            effects.Stop();
            foreach (var a in layers) { a.Stop(); a.volume = 0; }
            vapour.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Rpm = 0;
            pulse = 0;
            lastThrottle = 0;
        }

        static float Blip(float t, float a, float b, float c)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a,b,t)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b,c,t)));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (ShowRunning)
            {
                float t = effects.time;
                float demand = .46f * Blip(t,4.78f,5.02f,5.68f)
                    + .18f * Blip(t,7.67f,8.05f,8.44f) + .96f * Blip(t,8.18f,9f,9.86f);
                Rpm = t < .43f ? 0 : 1450 + 10800 * demand;
                pulse = Mathf.Max(Blip(t,.42f,.74f,1.3f), demand);
                cold = Mathf.Exp(-.12f * t);
                if (!effects.isPlaying && !AudioListener.pause) StopShow();
            }
            else
            {
                if (running != ignition)
                {
                    if (ignition)
                    {
                        running = true;
                        cold = 1;
                        startAge = 0;
                        effects.volume = .82f;
                        effects.PlayOneShot(startClip);
                        foreach (var a in layers) { a.volume = 0; a.Play(); }
                        vapour.Play();
                    }
                    else StopShow();
                }
                if (running)
                {
                    startAge += dt;
                    cold = Mathf.Max(0,cold - dt/26f);
                    float target = externalRpm > 0 ? externalRpm : 1450 + 11900 * throttle;
                    target = Mathf.Clamp(target, 1100, 13600);
                    Rpm = Mathf.MoveTowards(Rpm, startAge < .27f ? 0 : target,
                        dt * (target > Rpm ? 20000 : 12200));
                    if (startAge < .68f && startAge > .29f) pulse = 1;
                    if (throttle - lastThrottle > .15f) pulse = .9f;
                    if (lastThrottle - throttle > .25f && Rpm > 4100 && Time.time-lastSnap > .5f)
                    {
                        lastSnap = Time.time;
                        effects.PlayOneShot(releaseClip,.64f);
                        pulse = .75f;
                    }
                    pulse = Mathf.MoveTowards(pulse, 0, dt * 2.45f);
                    lastThrottle = throttle;
                    UpdateSound(dt);
                }
            }
            if (lowBeam != null) lowBeam.enabled = headlight && (running || ShowRunning);
            if (brakeLamp != null) brakeLamp.intensity = running || ShowRunning ? .16f + 1.65f*brake : 0;
            if (ShowRunning || running) UpdateVapour();
        }

        void UpdateSound(float dt)
        {
            float rpm = Mathf.Max(1100, Rpm);
            int k = 0;
            while (k < centres.Length - 2 && rpm > centres[k+1]) k++;
            float t = Mathf.InverseLerp(centres[k], centres[k+1], rpm);
            float gain = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,1.14f,startAge)) *
                        Mathf.Lerp(.5f,.88f, Mathf.Clamp01(throttle+.17f));
            for (int i=0; i<layers.Length; i++)
            {
                float weight = i == k ? Mathf.Cos(t * Mathf.PI*.5f) :
                    i == k+1 ? Mathf.Sin(t * Mathf.PI*.5f) : 0;
                layers[i].pitch = Mathf.Clamp(rpm/centres[i],.5f,2.2f);
                layers[i].volume = Mathf.Lerp(layers[i].volume,weight*gain,1-Mathf.Exp(-35*dt));
            }
        }

        void UpdateVapour()
        {
            var main = vapour.main;
            var emission = vapour.emission;
            float gas = Mathf.InverseLerp(1450,13600,Rpm);
            float air = 1/(1+.08f*Mathf.Abs(speedMetresPerSecond));
            float alpha = Mathf.Clamp01((.04f+.13f*cold+.095f*pulse)*air*vapourIntensity);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.48f+.7f*pulse, .82f+1.54f*gas+1.05f*pulse);
            main.startColor = new Color(.8f,.86f,.91f,alpha);
            emission.rateOverTime = Rpm < 500 ? 0 : (6+18*cold+51*pulse+20*gas)*air;
        }

        void LateUpdate()
        {
            float travel = Time.deltaTime * speedMetresPerSecond * Mathf.Rad2Deg;
            frontPhase = Mathf.Repeat(frontPhase + travel/.303f,360);
            rearPhase = Mathf.Repeat(rearPhase + travel/.322f,360);
            Vector3 axis = transform.TransformDirection(new Vector3(0,1,-.459f).normalized);
            fork.localRotation = Quaternion.AngleAxis(steering*24f,fork.parent.InverseTransformDirection(axis)) * forkStart;
            frontWheel.localRotation = frontStart * Quaternion.AngleAxis(frontPhase,frontAxle);
            rearWheel.localRotation = rearStart * Quaternion.AngleAxis(rearPhase,rearAxle);
        }

        void OnDisable()
        {
            if (effects != null && vapour != null && layers != null) StopShow();
        }
    }
}
