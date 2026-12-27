using UnityEngine;

namespace Braxhorn.Arvex
{
    // Prefab axes are +Z forward, +Y up, +X rider's right. Positions are metres.
    [DisallowMultipleComponent]
    public sealed class ArvexT3Motor : MonoBehaviour
    {
        public Transform frontWheel, rearWheel, fork, outlet, outletMid, outletHigh, needle;
        public ParticleSystem vapour, vapourMid, vapourHigh;
        public Renderer[] digits, gearMarks, shiftLeds;
        [Tooltip("Bieg od 0 do 6, wartość -1 włącza estymację na podstawie prędkości.")]
        [Range(-1,6)] public int externalGear = -1;
        int cachedGear = -1, cachedLeds = -1;

        public void SetGear(int gear) => externalGear = Mathf.Clamp(gear,-1,6);
        int cachedSpeed = -1;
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
        readonly float[] centres = { 1450, 3800, 7600, 11900 };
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
            vapourMid.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            vapourMid.Play();
            vapourHigh.Play();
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
            vapourMid.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            vapourHigh.Stop(true, ParticleSystemStopBehavior.StopEmitting);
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
                float demand = .32f*Blip(t,.85f,1.56f,2.52f) + .34f*Rise(4.7f,7.92f,t)
                    + .65f*Rise(7.87f,14.24f,t) - .17f*Blip(t,14.2f,14.58f,15.17f)
                    - .91f*Rise(14.44f,17.04f,t);
                Rpm = Rise(.85f,1.09f,t)*(1450 + 11600*demand + 52*Mathf.Sin(31*t));
                pulse = Mathf.Max(Blip(t,.755f,1.04f,1.89f), Mathf.Max(
                    .76f*Blip(t,1.33f,1.62f,2.35f), .69f*Blip(t,4.62f,5.51f,7.61f)
                    + .26f*demand + .37f*Blip(t,14.22f,14.67f,15.73f)));
                cold = Mathf.Exp(-.12f*t);
                speedMetresPerSecond = (11*Rise(5.36f,7.65f,t) + 86*Rise(7.64f,12.25f,t)
                    + 32*Rise(12.1f,14.43f,t)) * (1-Rise(14.13f,16.79f,t)) / 3.6f;
                steering = -.8984f*Mathf.Sin((t-2.83f)*3.05f)*Blip(t,2.55f,3.73f,5.14f)
                    + .259f*Blip(t,15.73f,16.77f,17.32f);
                brake = Blip(t,14.15f,14.56f,16.35f);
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
                        vapourMid.Play();
                        vapourHigh.Play();
                    }
                    else StopShow();
                }
                if (running)
                {
                    startAge += dt;
                    cold = Mathf.Max(0,cold - dt/26f);
                    float target = externalRpm > 0 ? externalRpm : 1450 + 13050 * throttle;
                    target = Mathf.Clamp(target, 1100, 14500);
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
                UpdateVapour(vapourMid);
                UpdateVapour(vapourHigh);
            }
        }

        void SetLights(bool front, bool back)
        {
            if (lowBeam) lowBeam.enabled = front;
            if (brakeLamp) brakeLamp.intensity = back ? .16f + 1.65f*brake : 0;
            if (frontHousing && frontSlot >= 0)
            {
                Color c = front ? new Color(.74f,.91f,1f) : new Color(.17f,.19f,.21f);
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
            float rpm = Mathf.Max(1100, Rpm);
            int k = 0;
            while (k < centres.Length - 2 && rpm > centres[k+1]) k++;
            float t = Mathf.InverseLerp(centres[k], centres[k+1], rpm);
            float gain = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.54f,1.95f,startAge)) *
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
            float gas = Mathf.InverseLerp(1450,14500,Rpm);
            float air = 1/(1+.08f*Mathf.Abs(speedMetresPerSecond));
            float alpha = Mathf.Clamp01((.04f+.13f*cold+.095f*pulse)*air*vapourIntensity);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.48f+.7f*pulse, .82f+1.54f*gas+1.05f*pulse);
            main.startColor = new Color(.8f,.86f,.91f,alpha);
            emission.rateOverTime = Rpm < 500 ? 0 : (5+14*cold+40*pulse+14*gas)*air;
        }

        void LateUpdate()
        {
            Vector3 dialNormal = transform.TransformDirection(new Vector3(0,.438f,-.899f).normalized);
            float degrees = 262f * Mathf.Clamp01(Rpm/15000f);
            int kmh = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(speedMetresPerSecond)*3.6f), 0, 999);
            if (kmh != cachedSpeed)
            {
                for (int i=0; i<digits.Length; ++i)
                {
                    int place = i/10;
                    int divisor = place == 0 ? 100 : place == 1 ? 10 : 1;
                    digits[i].enabled=(place == 2 || kmh >= divisor) && (kmh/divisor)%10 == i%10;
                }
                cachedSpeed=kmh;
            }
            int gear = !ShowRunning && externalGear >= 0 ? externalGear :
                kmh == 0 ? 0 : kmh < 38 ? 1 : kmh < 74 ? 2 : kmh < 111 ? 3 :
                kmh < 154 ? 4 : kmh < 204 ? 5 : 6;
            if (gear != cachedGear)
            {
                for (int i=0;i<gearMarks.Length;i++) gearMarks[i].enabled = i == gear;
                cachedGear=gear;
            }
            int lit = Mathf.Clamp(1+Mathf.FloorToInt((Rpm-3500f)/830f),0,shiftLeds.Length);
            if (cachedLeds != lit)
            {
                for (int i=0;i<shiftLeds.Length;i++) shiftLeds[i].enabled=i < lit;
                cachedLeds=lit;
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
            if (effects != null && vapour != null && vapourMid != null && vapourHigh != null && layers != null) StopShow();
            if (bulb != null) SetLights(false,false);
        }
    }
}
