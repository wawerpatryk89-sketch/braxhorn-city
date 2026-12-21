using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Plaza
{
    [DisallowMultipleComponent]
    public sealed class BraxSprzedawcaGlos : MonoBehaviour, IBraxGlos, IBraxVoiceClock
    {
        [Serializable] public sealed class Cue
        {
            public string phoneme;
            public float t,end,jaw,round,wide,energy;
        }
        [Serializable] public sealed class Timing
        {
            public string line,voice;
            public int rate;
            public float length;
            public Cue[] cues;
        }
        public AudioClip[] nagrania = new AudioClip[7];
        public TextAsset[] czasy = new TextAsset[7];
        public AudioSource glos;
        public Transform postac;
        public float minPrzerwa=14f, maxPrzerwa=26f, zasieg=11f;
        [Range(0f,1f)] public float glosnosc=.86f;
        public bool mrugaj=true;
        public bool Gotowy { get; private set; }
        public string Kwestia => current>=0 ? lines[current].line : "";
        public bool Obsluguje => serving;
        public bool WTrakcie => current>=0;
        const int Greeting=5, Serving=6;
        static readonly string[] Id={"Wolanie_01","Wolanie_02","Wolanie_03","Wolanie_04","Wolanie_05","Powitanie","Podanie"};
        static readonly string[] Morph={"jawOpen","mouthFunnel","mouthWide","mouthSmile","eyeBlinkLeft","eyeBlinkRight","browInnerUp","browDown"};
        readonly AudioClip[] clips=new AudioClip[7];
        readonly Timing[] lines=new Timing[7];
        sealed class MeshPart
        {
            public SkinnedMeshRenderer skin;
            public int[] ids=new int[8];
            public float[] scale=new float[8];
        }
        readonly List<MeshPart> face=new List<MeshPart>();
        readonly System.Random rng=new System.Random();
        [NonSerialized] public Transform sluchacz;
        bool walking,serving,queued,paused,blisko;
        float sila=1f;

        // Kamera w trzeciej osobie może być za zasięgiem mimo gracza przy ladzie.
        // Tłumienie liczymy raz od gracza. Przy braku gracza wraca dźwięk przestrzenny.
        void Odleglosc()
        {
            bool gracz=sluchacz;
            glos.spatialBlend=gracz ? 0f : 1f;
            float r=Mathf.Max(3f,zasieg);
            float d=gracz ? Vector3.Distance(sluchacz.position,transform.position) : r;
            sila=gracz ? 1f-Mathf.InverseLerp(3.5f,Mathf.Max(4f,r),d) : 1f;
            if(gracz && d<r*.8f && !blisko)
            {
                blisko=true;
                if(!serving && current<0) nextCall=Now+.6;
            }
            else if(!gracz || d>r) blisko=false;
            if(current>=0) glos.volume=Mathf.Clamp01(glosnosc)*sila*(current<Greeting ? 1f : .95f);
        }
        int current=-1,previous=-1;
        double nextCall,blinkAt;
        static double Now=>Time.timeAsDouble;
        double Delay(double lo,double hi)=>lo+rng.NextDouble()*(hi-lo);

        // The PCM read cursor, without the viseme lead. A pause holds the same sample.
        public bool TryGetPlayback(out string assetId,out double seconds)
        {
            assetId=null;seconds=0;
            if(!isActiveAndEnabled||!Gotowy||current<0||!glos||!glos.clip||
                glos.clip!=clips[current]||glos.clip.frequency<=0)return false;
            if(!glos.isPlaying&&!paused&&!AudioListener.pause)return false;
            assetId=Id[current];
            seconds=(double)glos.timeSamples/glos.clip.frequency;
            return true;
        }

        void OnEnable()
        {
            blinkAt=Now+Delay(.6,2.5);
            Odswiez();
        }
        public bool Odswiez()
        {
            // Inspector arrays may be in any order. Match JSON by asset name, never by index.
            Gotowy=false;
            if(!glos) glos=gameObject.AddComponent<AudioSource>();
            glos.playOnAwake=false;
            glos.loop=false;
            glos.priority=32;
            glos.spatialBlend=1;
            glos.dopplerLevel=0;
            glos.rolloffMode=AudioRolloffMode.Linear;
            glos.minDistance=1.6f;
            glos.maxDistance=Mathf.Clamp(zasieg,3f,18f);
            if(current>=0) Silence();
            OdswiezTwarz();
            for(int j=0;j<Id.Length;j++)
            {
                AudioClip clip=null; TextAsset json=null;
                if(nagrania!=null)foreach(var audio in nagrania)
                    if(audio && audio.name==Id[j])clip=audio;
                if(czasy!=null)foreach(var asset in czasy)
                    if(asset && asset.name==Id[j])json=asset;
                if(!clip || !json)return Fail(j);
                Timing track;
                try {track=JsonUtility.FromJson<Timing>(json.text);}
                catch(ArgumentException){return Fail(j);}
                if(!Valid(track,clip.length))return Fail(j);
                if(Application.isPlaying && clip.loadState==AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
                clips[j]=clip;
                lines[j]=track;
            }
            Gotowy=true;
            nextCall=Now+Delay(3,5.5);
            return true;
        }
        bool Fail(int index)
        {
            Debug.LogWarning("BRAXHORN. Sprawdź parę WAV i JSON dla "+Id[index]+".",this);
            return false;
        }
        static bool Unit(float x)=>x>=0 && x<=1;
        public static bool Valid(Timing track,float seconds)
        {
            if(track==null || track.cues==null || track.cues.Length==0 || !(track.length>0)
               || Math.Abs(track.length-seconds)>.075 || track.rate<=0)return false;
            float last=0;
            foreach(var c in track.cues)
            {
                if(c==null || !(c.t>=last-.00001f && c.end>c.t && c.end<=track.length+.0001f)
                   || !Unit(c.jaw) || !Unit(c.round) || !Unit(c.wide) || !Unit(c.energy))return false;
                last=c.end;
            }
            return true;
        }
        public int OdswiezTwarz()
        {
            ResetFace();
            face.Clear();
            var root=postac ? postac : transform;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=skin.sharedMesh;
                if(!mesh || mesh.blendShapeCount==0)continue;
                var part=new MeshPart{skin=skin};
                bool found=false;
                for(int i=0;i<Morph.Length;i++)
                {
                    int id=mesh.GetBlendShapeIndex(Morph[i]);
                    for(int j=0;id<0 && j<mesh.blendShapeCount;j++)
                        if(mesh.GetBlendShapeName(j).EndsWith("."+Morph[i],StringComparison.Ordinal)) id=j;
                    part.ids[i]=id;
                    if(id<0)continue;
                    int frames=mesh.GetBlendShapeFrameCount(id);
                    float limit=frames>0 ? mesh.GetBlendShapeFrameWeight(id,frames-1) : 0;
                    part.scale[i]=limit>0 ? limit : 100f;
                    found=true;
                }
                if(found)face.Add(part);
            }
            return face.Count;
        }
        void Set(int i,float w)
        {
            foreach(var part in face)if(part.skin && part.ids[i]>=0)
                part.skin.SetBlendShapeWeight(part.ids[i],Mathf.Clamp01(w)*part.scale[i]);
        }
        void ResetFace(){for(int i=0;i<8;i++) Set(i,0);}
        void Silence()
        {
            if(glos)glos.Stop();
            paused=queued=false;
            current=-1;
            ResetFace();
        }
        void Schedule()
        {
            double lo=Math.Max(3,minPrzerwa);
            nextCall=Now+Delay(lo,Math.Max(lo,maxPrzerwa));
        }
        void Play(int id)
        {
            if(!Gotowy || !isActiveAndEnabled || !glos)return;
            if(current>=0)Silence();
            current=id;
            glos.clip=clips[id];glos.pitch=1;
            Odleglosc();
            glos.Play();
        }
        public void Chodzi(bool aktywny)
        {
            if(walking==aktywny)return;
            walking=aktywny;
            // Krótki postój na zakręcie nie może urywać słowa.
            if(walking && !serving && current<0 && !blisko && nextCall<=0) nextCall=Now+Delay(3,5.5);
        }
        public void RozpocznijObsluge()
        {
            if(serving)return;
            serving=true;
            Play(Greeting);
        }
        public void PodajZamowienie()
        {
            if(!serving || queued)return;

            if(current==Greeting || current==Serving){queued=true;return;}
            Play(Serving);
        }
        public void ZakonczObsluge()
        {
            if(!serving)return;
            serving=false;
            Schedule();
        }
        public void StopVoice()
        {
            walking=serving=blisko=false;nextCall=0;
            Silence();
        }
        void OnDisable()=>StopVoice();
        void Update()
        {
            if(!Gotowy || !glos)return;
            Odleglosc();
            if(Time.timeScale<=0 || AudioListener.pause)
            {
                if(!paused && glos.isPlaying){glos.Pause();paused=true;}
                return;
            }
            if(paused){glos.UnPause();paused=false;}
            if(current>=0)
            {
                if(glos.isPlaying || AudioListener.pause || glos.clip.loadState==AudioDataLoadState.Loading)return;
                current=-1;
                if(queued){queued=false;Play(Serving);return;}
                Schedule();
            }
            if((sluchacz ? blisko : walking) && !serving && Now>=nextCall)
            {
                int choice=rng.Next(previous<0 ? Greeting : Greeting-1);
                if(previous>=0 && choice>=previous)choice++;
                previous=choice;
                Play(choice);
            }
        }
        public static Vector4 Probka(Timing timing,float t)
        {
            float sum=0;
            Vector4 pose=Vector4.zero;
            if(timing==null || timing.cues==null)return pose;
            foreach(var c in timing.cues)
            {
                if(c.t>t+.05f)break;
                float dt=Mathf.Max(0f,Mathf.Max(c.t-t,t-c.end));
                if(dt>=.05f)continue;
                float f=1-dt/.05f;
                f*=f;sum+=f;
                pose+=new Vector4(c.jaw,c.round,c.wide,c.energy)*f;
            }
            return pose*(1/Mathf.Max(1,sum));
        }
        void LateUpdate()
        {
            if(!Gotowy || paused || AudioListener.pause || !glos || face.Count==0)return;
            bool active=current>=0 && glos.isPlaying && glos.clip==clips[current];
            Vector4 p=active ? Probka(lines[current],(float)glos.timeSamples/glos.clip.frequency+.023f) : Vector4.zero;
            if(Now>blinkAt+.110)blinkAt=Now+Delay(2.6,5.6);
            float blink=mrugaj ? Mathf.Clamp01(1-(float)Math.Abs(Now-blinkAt)/.106f) : 0;
            Set(0,p.x*.75f);
            Set(1,p.y*.76f);
            Set(2,p.z*.54f);
            Set(3,active ? .11f : serving ? .13f : .045f);
            Set(4,blink);Set(5,blink);
            Set(6,active ? .10f+.16f*p.w : .045f);
            Set(7,active ? .04f*p.w : 0);
        }
    }
}
