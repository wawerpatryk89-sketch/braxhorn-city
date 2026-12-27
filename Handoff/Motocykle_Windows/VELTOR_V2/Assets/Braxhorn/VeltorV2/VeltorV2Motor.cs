using UnityEngine;

namespace Braxhorn.Veltor
{
    // Prefab axes are +Z forward, +Y up, +X rider's right. Positions are metres.
    [DisallowMultipleComponent]
    public sealed class VeltorV2Motor : MonoBehaviour
    {
        public Transform frontWheel, rearWheel, fork, outlet, outletLeft, needle;
        public ParticleSystem vapour, vapourLeft;
        public Renderer[] digits;
        static readonly int[] Masks = { 63,6,91,79,102,109,125,7,127,111 };
        int cachedSpeed = -1;
        public AudioClip startClip, releaseClip, showcaseClip;
        public AudioClip[] loops;
        public AudioSource effects;
        public AudioSource[] layers;
        public Light lowBeam, lowBeamRight, brakeLamp;
        [HideInInspector] public int projectorSlot = -1, irisSlot = -1;
        [HideInInspector] public Renderer frontHousing, tailHousing;
        [HideInInspector] public int frontSlot = -1, tailSlot = -1;
        MaterialPropertyBlock bulb, stop;
        bool frontReady, frontState;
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
        readonly float[] centres = { 1350, 3400, 6500, 10200 };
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
            vapourLeft.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            vapourLeft.Play();
        }

        public void StopShow()
        {
            if (ShowRunning) speedMetresPerSecond = steering = brake = 0;
            ignition = false;
            ShowRunning = false;
            running = false;
            effects.Stop();
            foreach (var a in layers) { a.Stop(); a.volume = 0; }
            vapour.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            vapourLeft.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Rpm = 0;
            pulse = 0;
            lastThrottle = 0;
        }

        static float Rise(float a, float b, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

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
                float demand = .18f*Blip(t,.62f,.86f,1.63f) + .50f*Blip(t,4.98f,5.44f,6.42f)
                    + .64f*Blip(t,6.96f,7.39f,8.35f) + (.95f*Rise(8.42f,12.36f,t)
                    - .21f*Blip(t,12.49f,12.73f,13.28f)) * (1-Rise(13.13f,14.68f,t));
                Rpm = Rise(.605f,.85f,t)*(1350 + 10450*demand + 45*Mathf.Sin(31*t));
                pulse = Mathf.Max(Blip(t,.61f,.811f,1.86f),Mathf.Max(.99f*Blip(t,4.97f,5.28f,6.18f),
                    Mathf.Max(Blip(t,6.93f,7.22f,8.08f),.47f*demand+.34f*Blip(t,14.03f,14.34f,14.75f))));
                cold = Mathf.Exp(-.12f*t);
                speedMetresPerSecond = (19*Rise(8.44f,9.76f,t) + 87*Rise(9.43f,12.61f,t) +
                    22*Rise(12.51f,13.47f,t)) * (1-Rise(13.22f,15.72f,t)) / 3.6f;
                steering = -.8984f*Mathf.Sin((t-2.57f)*3.05f)*Blip(t,2.45f,3.57f,4.87f)
                    + .2682f*Blip(t,15.34f,15.88f,16.5f);
                brake = Blip(t,13.19f,13.54f,15.71f);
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
                        vapourLeft.Play();
                    }
                    else StopShow();
                }
                if (running)
                {
                    startAge += dt;
                    cold = Mathf.Max(0,cold - dt/26f);
                    float target = externalRpm > 0 ? externalRpm : 1350 + 10450 * throttle;
                    target = Mathf.Clamp(target, 1100, 11800);
                    Rpm = Mathf.MoveTowards(Rpm, startAge < .48f ? 0 : target,
                        dt * (target > Rpm ? 20000 : 13000));
                    if (startAge < .96f && startAge > .49f) pulse = 1;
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
            bool live = (running && startAge>.19f) || (ShowRunning && ShowTime>.46f);
            SetLights(headlight && live, live);
            if (ShowRunning || running)
            {
                UpdateVapour(vapour);
                UpdateVapour(vapourLeft);
            }
        }

        // SetPropertyBlock copies its data per material slot. No duplicate materials at runtime.
        void SetOptic(int slot, bool on, Color tint, float power, Color whenOff)
        {
            if (!frontHousing || slot < 0) return;
            Color baseTint = on ? tint : whenOff;
            bulb.SetColor(Glow, on ? power*tint : Color.black);
            bulb.SetColor(Tint, baseTint);
            bulb.SetColor(Albedo, baseTint);
            frontHousing.SetPropertyBlock(bulb,slot);
        }

        void SetLights(bool front, bool back)
        {
            if (brakeLamp) brakeLamp.intensity = back ? .16f + 1.65f*brake : 0;
            if (!frontReady || frontState != front)
            {
                if (lowBeam) lowBeam.enabled = front;
                if (lowBeamRight) lowBeamRight.enabled = front;
                SetOptic(frontSlot, front, new Color(.925f,.976f,1f), 6.6f, new Color(.37f,.41f,.45f));
                SetOptic(projectorSlot, front, new Color(.855f,.957f,1f), 12f, new Color(.085f,.14f,.22f));
                SetOptic(irisSlot, front, new Color(.28f,.596f,.76f), 1.8f, new Color(.17f,.26f,.31f));
                frontState = front;
                frontReady = true;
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
            float rpm = Mathf.Max(1100, Rpm);
            int k = 0;
            while (k < centres.Length - 2 && rpm > centres[k+1]) k++;
            float t = Mathf.InverseLerp(centres[k], centres[k+1], rpm);
            float gain = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.39f,1.82f,startAge)) *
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
            float gas = Mathf.InverseLerp(1350,11800,Rpm);
            float air = 1/(1+.08f*Mathf.Abs(speedMetresPerSecond));
            float alpha = Mathf.Clamp01((.04f+.13f*cold+.095f*pulse)*air*vapourIntensity);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.48f+.7f*pulse, .82f+1.54f*gas+1.05f*pulse);
            main.startColor = new Color(.8f,.86f,.91f,alpha);
            emission.rateOverTime = Rpm < 500 ? 0 : (5+14*cold+40*pulse+14*gas)*air;
        }

        void LateUpdate()
        {
            Vector3 dialNormal = transform.TransformDirection(new Vector3(0,.438f,-.899f).normalized);
            float degrees = 266f * Mathf.Clamp01(Rpm/13000f);
            int kmh = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(speedMetresPerSecond)*3.6f), 0, 999);
            if (kmh != cachedSpeed)
            {
                for (int i=0; i<21; ++i)
                {
                    int digit=(kmh/(i<7 ? 100 : i<14 ? 10 : 1))%10;
                    digits[i].enabled=(Masks[digit] & (1<<(i%7)))!=0;
                }
                cachedSpeed=kmh;
            }
            needle.localRotation = Quaternion.AngleAxis(degrees,needle.parent.InverseTransformDirection(dialNormal)) * needleStart;
            float travel = Time.deltaTime * speedMetresPerSecond * Mathf.Rad2Deg;
            frontPhase = Mathf.Repeat(frontPhase + travel/.303f,360);
            rearPhase = Mathf.Repeat(rearPhase + travel/.322f,360);
            Vector3 axis = transform.TransformDirection(new Vector3(0,1,-.459f).normalized);
            fork.localRotation = Quaternion.AngleAxis(steering*25f,fork.parent.InverseTransformDirection(axis)) * forkStart;
            frontWheel.localRotation = frontStart * Quaternion.AngleAxis(frontPhase,frontAxle);
            rearWheel.localRotation = rearStart * Quaternion.AngleAxis(rearPhase,rearAxle);
        }

        void OnDisable()
        {
            if (effects != null && vapour != null && vapourLeft != null && layers != null) StopShow();
            if (bulb != null) SetLights(false,false);
        }
    }
}
