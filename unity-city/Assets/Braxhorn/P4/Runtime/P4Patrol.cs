using UnityEngine;
namespace Braxhorn.P4
{
    [DisallowMultipleComponent]
    public sealed class P4Patrol : MonoBehaviour
    {
        public AudioClip wail,yelp,unlatch,latch;
        public Renderer[] flashesLeft,flashesRight,amber,stops;
        public Transform[] doors,wheels;
        public bool testPanel;
        public bool DoorsClosed=>state.Closed;
        public int Tone=>state.siren;
        public bool Signals=>state.signals;
        readonly P4State state=new P4State();
        readonly MaterialPropertyBlock[] cache=new MaterialPropertyBlock[6];
        AudioSource speaker,lockNoise;
        Vector3 last;
        int previous=-1,playing;
        float heading;
        static readonly string[] labels={"LP","PP","LT","PT"};
        static readonly int emission=Shader.PropertyToID("_EmissionColor");
        AudioSource Source(string title,Vector3 position,float volume,bool loop)
        {
            var tr=new GameObject(title).transform;
            tr.SetParent(transform,false);
            tr.localPosition=position;
            var a=tr.gameObject.AddComponent<AudioSource>();a.playOnAwake=false;
            a.volume=volume;a.loop=loop;a.spatialBlend=1;a.dopplerLevel=.28f;
            a.minDistance=5;a.maxDistance=loop?110:21;
            a.rolloffMode=AudioRolloffMode.Logarithmic;
            return a;
        }
        void Awake()
        {
            speaker=Source("Syrena",new Vector3(0,.61f,2.38f),.41f,true);
            lockNoise=Source("Zamki",new Vector3(0,.74f,0),.64f,false);
            var bases=new[]{new Color(.005f,.228f,1),new Color(1,.217f,.007f),new Color(1,.003f,.006f)};
            for(int j=0;j<6;j++){
                cache[j]=new MaterialPropertyBlock();
                cache[j].SetColor(emission,bases[j/2]*(j%2==0?.062f:5.7f));
            }
        }
        public bool SetDoor(int index,bool open)
        {
            if(index<0||index>=4||!isActiveAndEnabled)return false;
            bool changed=open&&!state.request[index];
            if(!state.SetDoor(index,open))return false;
            if(changed&&lockNoise)lockNoise.PlayOneShot(unlatch);
            return true;
        }
        public void SetSignals(bool value){state.SetSignals(value);SyncSound();}
        public void SetSiren(int value){state.SetSiren(value);SyncSound();}
        public void SetBrake(bool value){state.brake=value;}
        public void SetHazards(bool value){state.hazards=value;}
        public void SetSteering(float degrees){state.SetSteering(degrees);heading=state.steer;}
        void SyncSound()
        {
            if(!speaker||!isActiveAndEnabled||playing==Tone)return;
            speaker.Stop();playing=Tone;
            if(playing==0)return;
            speaker.clip=playing==1?wail:yelp;
            speaker.Play();
        }
        void Show(Renderer[] rr,int i)
        {
            if(rr!=null)foreach(var r in rr)if(r)r.SetPropertyBlock(cache[i]);
        }
        void ApplyLights()
        {
            int lamps=state.Lights;
            if(lamps==previous)return;
            Show(flashesLeft,lamps&1);
            Show(flashesRight,(lamps>>1)&1);
            Show(amber,2+((lamps>>2)&1));
            Show(stops,4+((lamps>>3)&1));
            previous=lamps;
        }
        void OnEnable(){last=transform.position;previous=-1;SyncSound();}
        void OnDisable()
        {
            if(speaker)speaker.Stop();if(lockNoise)lockNoise.Stop();
            playing=0;state.SetSignals(false);state.brake=state.hazards=false;
            if(cache[0]!=null)ApplyLights();
        }
        void LateUpdate()
        {
            float dt=Time.deltaTime;
            Vector3 delta=transform.position-last;last=transform.position;
            float metres=Vector3.Dot(delta,transform.forward)/Mathf.Max(.001f,transform.lossyScale.x);
            if(Mathf.Abs(metres)>8)metres=0;
            if(state.Advance(dt,metres)!=0)lockNoise.PlayOneShot(latch);
            for(int i=0;i<4;i++)
            {
                doors[i].localRotation=Quaternion.Euler(0,state.Angle(i),0);
                wheels[i].localRotation=Quaternion.Euler(state.roll,i<2?state.steer:0,0);
            }
            ApplyLights();
        }
        void OnGUI()
        {
            if(!testPanel)return;
            float w=Mathf.Min(Screen.width-24,580);float x=12;float y=Screen.height-148;
            for(int i=0;i<4;i++)if(GUI.Button(new Rect(x+w*i/4,y,w/4-3,40),labels[i]))
                SetDoor(i,!state.request[i]);
            if(GUI.Button(new Rect(x,y+44,w/4-3,40),"Sygnały"))SetSignals(!Signals);
            if(GUI.Button(new Rect(x+w/4,y+44,w/4-3,40),"Syrena "+Tone))SetSiren((Tone+1)%3);
            if(GUI.Button(new Rect(x+w/2,y+44,w/4-3,40),"STOP"))SetBrake(!state.brake);
            if(GUI.Button(new Rect(x+3*w/4,y+44,w/4-3,40),"Awaryjne"))SetHazards(!state.hazards);
            SetSteering(GUI.HorizontalSlider(new Rect(x,y+99,w-86,31),heading,-23,23));
            if(GUI.Button(new Rect(x+w-80,y+90,80,40),"Reset")){
                SetSteering(0);SetSignals(false);SetHazards(false);SetBrake(false);
                for(int i=0;i<4;i++)SetDoor(i,false);
            }
        }
    }
}
