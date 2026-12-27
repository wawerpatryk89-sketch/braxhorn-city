using UnityEngine;

namespace Braxhorn.Moto4K
{
    // Visual effects only. Ride values come from the driving controller.
    [DisallowMultipleComponent]
    public sealed class HeritageMotor : MonoBehaviour
    {
        public Transform front, rear, fork;
        public float frontRadius, rearRadius, idle, limit;
        public bool cruiser, ignition;
        public Light[] beams;
        public Light tail;
        public ParticleSystem[] exhaust;
        public AudioSource effects;
        public AudioClip starter, release, showcase;
        public AudioSource[] bands;
        [Range(0,1)] public float throttle, brake;
        [Range(-1,1)] public float steering;
        [Range(0,2)] public float vapourIntensity=1;
        public float speedMetresPerSecond, externalRpm;
        public bool ShowRunning {get;private set;}
        public float Rpm {get;private set;}
        Quaternion home, homeF, homeR;
        Vector3 axleF, axleR;
        float age, prevGas, angleF, angleR, lastRelease;
        bool live;
        void Awake()
        {
            home=fork.localRotation;
            homeF=front.localRotation;
            homeR=rear.localRotation;
            axleF=front.InverseTransformDirection(transform.right);
            axleR=rear.InverseTransformDirection(transform.right);
        }
        public void SetRide(bool on,float rpm,float gas,float speedMs,float steer,float braking)
        {
            if(ShowRunning) StopShow();
            ignition=on;externalRpm=rpm;throttle=Mathf.Clamp01(gas);
            speedMetresPerSecond=speedMs;steering=Mathf.Clamp(steer,-1,1);
            brake=Mathf.Clamp01(braking);
        }
        [ContextMenu("PlayShow")]
        public void PlayShow()
        {
            if(!Application.isPlaying)return;
            StopShow();ShowRunning=true;effects.clip=showcase;effects.Play();
            foreach(var p in exhaust)p.Play();
        }
        [ContextMenu("StopShow")]
        public void StopShow()
        {
            ignition=live=ShowRunning=false;
            throttle=brake=steering=age=prevGas=speedMetresPerSecond=externalRpm=Rpm=0;
            effects.Stop();
            foreach(var a in bands){a.volume=0;a.Stop();}
            foreach(var p in exhaust)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var b in beams)b.enabled=false;
            tail.intensity=0;
        }
        static float S(float t,float a,float b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float B(float t,float a,float b,float c) => S(t,a,b)*S(t,c,b);
        void Update()
        {
            var dt=Time.deltaTime;
            if(ShowRunning)
            {
                if(!effects.isPlaying && !AudioListener.pause){StopShow();return;}
                float t=age=effects.time;
                if(cruiser)throttle=.42f*B(t,4.6f,5.12f,5.7f)+.4f*B(t,5.7f,6.41f,7.44f)+.46f*B(t,8.7f,9.34f,10.1f)+.93f*S(t,9.9f,13.45f)*S(t,15.1f,13.44f);
                else throttle=.48f*B(t,4.36f,4.95f,5.3f)+.49f*B(t,5.22f,5.9f,6.66f)+.99f*S(t,8.51f,13.46f)*S(t,15.31f,13.46f);
                speedMetresPerSecond=(cruiser?19f:31f)*S(t,8.8f,13.3f)*S(t,15.5f,13.3f);
                brake=B(t,13.32f,14.2f,15.84f);
                steering=.36f*Mathf.Sin(t*2.44f)*B(t,1.2f,2.64f,4.38f);
                Rpm=S(t,.36f,.77f)*Mathf.Lerp(idle,limit,throttle);
            }
            else
            {
                if(ignition!=live)
                {
                    if(ignition)
                    {
                        live=true;age=0;effects.PlayOneShot(starter);
                        foreach(var a in bands){a.volume=0;a.Play();}
                        foreach(var p in exhaust)p.Play();
                    }
                    else {float speed=speedMetresPerSecond;float turn=steering;StopShow();speedMetresPerSecond=speed;steering=turn;}
                }
                if(live)
                {
                    age+=dt;
                    float demand=externalRpm>0?Mathf.Clamp(externalRpm,idle,limit):Mathf.Lerp(idle,limit,throttle);
                    Rpm=Mathf.MoveTowards(Rpm,age<.36f?0:demand,dt*limit*1.75f);
                    if(prevGas-throttle>.24f && Rpm>limit*.45f && Time.time-lastRelease>.44f)
                    {effects.PlayOneShot(release,.55f);lastRelease=Time.time;}
                    float mix=3*Mathf.InverseLerp(idle,limit,Rpm);
                    for(int i=0;i<bands.Length;i++)
                    {
                        var a=bands[i];float w=Mathf.Clamp01(1-Mathf.Abs(mix-i));
                        a.pitch=Mathf.Clamp(Rpm/Mathf.Lerp(idle,limit,i/3f),.6f,1.85f);
                        a.volume=Mathf.Lerp(a.volume,Mathf.Sin(w*Mathf.PI*.5f)*S(age,1.4f,1.79f)*(.55f+.38f*throttle),1-Mathf.Exp(-27*dt));
                    }
                }
            }
            bool lit=(live||ShowRunning)&&age>.29f;
            foreach(var b in beams)b.enabled=lit;
            tail.intensity=lit?.13f+brake*1.6f:0f;
            float mixGas=Mathf.Clamp01(Mathf.Max(throttle,Mathf.InverseLerp(idle,limit,Rpm)));
            float density=1/(1+.065f*Mathf.Abs(speedMetresPerSecond));
            foreach(var p in exhaust)
            {
                var main=p.main;var emission=p.emission;
                main.startColor=new Color(.84f,.88f,.94f,Mathf.Clamp01(vapourIntensity*density*(.045f+.16f*Mathf.Exp(-age*.11f)+.12f*mixGas)));
                main.startSpeed=new ParticleSystem.MinMaxCurve(.46f+mixGas,.89f+1.6f*mixGas);
                emission.rateOverTime=Rpm>300?density*(16+mixGas*45+20*B(age,.4f,.7f,1.6f)):0;
            }
            prevGas=throttle;
            angleF=Mathf.Repeat(angleF+dt*speedMetresPerSecond*Mathf.Rad2Deg/frontRadius,360);
            angleR=Mathf.Repeat(angleR+dt*speedMetresPerSecond*Mathf.Rad2Deg/rearRadius,360);
            front.localRotation=homeF*Quaternion.AngleAxis(angleF,axleF);
            rear.localRotation=homeR*Quaternion.AngleAxis(angleR,axleR);
            var axis=new Vector3(0,1,cruiser?-.80f:-.46f).normalized;
            fork.localRotation=Quaternion.AngleAxis(steering*(cruiser?18f:13f),axis)*home;
        }
        void OnDisable(){if(effects && tail && exhaust!=null)StopShow();}
    }
}
