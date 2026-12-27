using UnityEngine;

namespace Braxhorn.Korven
{
    // Prefab axes are +Z forward, +Y up, +X rider's right. Positions are metres.
    [DisallowMultipleComponent]
    public sealed class KorvenC19Motor : MonoBehaviour
    {
        public Transform frontWheel, rearWheel, fork, outlet, outletHigh, needle;
        public ParticleSystem vapour, vapourHigh;
        public AudioClip startClip, releaseClip, showcaseClip;
        public AudioClip[] loops;
        public AudioSource effects;
        public AudioSource[] layers;
        public Light lowBeam, brakeLamp;
        [HideInInspector] public Renderer frontHousing, tailHousing;
        [HideInInspector] public int frontSlot = -1, tailSlot = -1;
        MaterialPropertyBlock bulb, stop;
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        static readonly int Albedo = Shader.PropertyToID("_Color");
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
        readonly float[] centres = { 850, 1600, 2700, 4400 };
        Quaternion needleStart, forkStart, frontStart, rearStart;
        Vector3 frontAxle, rearAxle;
        float frontPhase, rearPhase, cold, pulse, lastThrottle, startAge, lastSnap;
        bool running;

        void Awake()
        {
            bulb = new MaterialPropertyBlock();
            stop = new MaterialPropertyBlock();
            SetLights(false, false);
            needleStart = needle.localRotation;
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
            vapourHigh.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            speedMetresPerSecond = steering = brake = throttle = externalRpm = 0;
            ShowRunning = true;
            cold = 1;
            effects.clip = showcaseClip;
            effects.volume = .88f;
            effects.Play();
            vapour.Play();
            vapourHigh.Play();
        }

        public void StopShow()
        {
            if (ShowRunning) speedMetresPerSecond = steering = brake = 0;
            ShowRunning = false;
            running = false;
            effects.Stop();
            foreach (var a in layers) { a.Stop(); a.volume = 0; }
            vapour.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            vapourHigh.Stop(true, ParticleSystemStopBehavior.StopEmitting);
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
                float demand = .53f * Blip(t,6.27f,6.89f,8.0f)
                    + .98f * Blip(t,9.54f,10.96f,11.74f) + .83f * Blip(t,11.22f,12.14f,13.35f);
                Rpm = t < .32f ? 0 : 850 + 4500 * demand;
                pulse = Mathf.Max(Blip(t,.31f,.63f,1.24f), demand);
                cold = Mathf.Exp(-.12f * t);
                speedMetresPerSecond = (8.5f * Blip(t,8.13f,9.23f,11.89f)
                    + 49f * Blip(t,9.29f,11.46f,14.10f) + 18f * Blip(t,11.25f,12.61f,14.23f)) / 3.6f;
                steering = -.807f * Mathf.Sin((t-2.72f)*2.77f) * Blip(t,2.39f,3.31f,5.39f)
                    - .204f * Blip(t,14.23f,15.77f,17.33f);
                brake = Blip(t,12.36f,12.71f,14.66f);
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
                        vapourHigh.Play();
                    }
                    else StopShow();
                }
                if (running)
                {
                    startAge += dt;
                    cold = Mathf.Max(0,cold - dt/26f);
                    float target = externalRpm > 0 ? externalRpm : 850 + 4650 * throttle;
                    target = Mathf.Clamp(target, 700, 5500);
                    Rpm = Mathf.MoveTowards(Rpm, startAge < .27f ? 0 : target,
                        dt * (target > Rpm ? 8650 : 5350));
                    if (startAge < .68f && startAge > .29f) pulse = 1;
                    if (throttle - lastThrottle > .15f) pulse = .9f;
                    if (lastThrottle - throttle > .25f && Rpm > 2040 && Time.time-lastSnap > .5f)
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
            bool live = (running && startAge>.19f) || (ShowRunning && ShowTime>.19f);
            SetLights(headlight && live, live);
            if (ShowRunning || running)
            {
                UpdateVapour(vapour);
                UpdateVapour(vapourHigh);
            }
        }

        void SetLights(bool front, bool back)
        {
            if (lowBeam) lowBeam.enabled = front;
            if (brakeLamp) brakeLamp.intensity = back ? .16f + 1.65f*brake : 0;
            if (frontHousing && frontSlot >= 0)
            {
                Color c = front ? new Color(1,.82f,.55f) : new Color(.21f,.19f,.17f);
                bulb.SetColor(Glow, front ? 3.8f*c : Color.black);
                bulb.SetColor(Tint, c);
                bulb.SetColor(Albedo, c);
                frontHousing.SetPropertyBlock(bulb,frontSlot);
            }
            if (tailHousing && tailSlot >= 0)
            {
                Color c = new Color(back ? .77f : .21f,.007f,.004f);
                stop.SetColor(Glow, back ? new Color(1,.02f,.01f)*(.36f+brake*4.8f) : Color.black);
                stop.SetColor(Tint, c);
                stop.SetColor(Albedo, c);
                tailHousing.SetPropertyBlock(stop,tailSlot);
            }
        }

        void UpdateSound(float dt)
        {
            float rpm = Mathf.Max(700, Rpm);
            int k = 0;
            while (k < centres.Length - 2 && rpm > centres[k+1]) k++;
            float t = Mathf.InverseLerp(centres[k], centres[k+1], rpm);
            float gain = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.91f,1.46f,startAge)) *
                        Mathf.Lerp(.5f,.88f, Mathf.Clamp01(throttle+.17f));
            for (int i=0; i<layers.Length; i++)
            {
                float weight = i == k ? Mathf.Cos(t * Mathf.PI*.5f) :
                    i == k+1 ? Mathf.Sin(t * Mathf.PI*.5f) : 0;
                layers[i].pitch = Mathf.Clamp(rpm/centres[i],.5f,2.2f);
                layers[i].volume = Mathf.Lerp(layers[i].volume,weight*gain,1-Mathf.Exp(-35*dt));
            }
        }

        void UpdateVapour(ParticleSystem vapour)
        {
            var main = vapour.main;
            var emission = vapour.emission;
            float gas = Mathf.InverseLerp(850,5500,Rpm);
            float air = 1/(1+.08f*Mathf.Abs(speedMetresPerSecond));
            float alpha = Mathf.Clamp01((.04f+.13f*cold+.095f*pulse)*air*vapourIntensity);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.48f+.7f*pulse, .82f+1.54f*gas+1.05f*pulse);
            main.startColor = new Color(.8f,.86f,.91f,alpha);
            emission.rateOverTime = Rpm < 500 ? 0 : (6+18*cold+51*pulse+20*gas)*air;
        }

        void LateUpdate()
        {
            Vector3 dialNormal = transform.TransformDirection(new Vector3(0,.851f,-.526f).normalized);
            float degrees = 248f * Mathf.Clamp01(Mathf.Abs(speedMetresPerSecond)*3.6f/240f);
            needle.localRotation = Quaternion.AngleAxis(degrees,needle.parent.InverseTransformDirection(dialNormal)) * needleStart;
            float travel = Time.deltaTime * speedMetresPerSecond * Mathf.Rad2Deg;
            frontPhase = Mathf.Repeat(frontPhase + travel/.377f,360);
            rearPhase = Mathf.Repeat(rearPhase + travel/.355f,360);
            Vector3 axis = transform.TransformDirection(new Vector3(0,1,-.841f).normalized);
            fork.localRotation = Quaternion.AngleAxis(steering*25f,fork.parent.InverseTransformDirection(axis)) * forkStart;
            frontWheel.localRotation = frontStart * Quaternion.AngleAxis(frontPhase,frontAxle);
            rearWheel.localRotation = rearStart * Quaternion.AngleAxis(rearPhase,rearAxle);
        }

        void OnDisable()
        {
            if (effects != null && vapour != null && vapourHigh != null && layers != null) StopShow();
            if (bulb != null) SetLights(false,false);
        }
    }
}
