using UnityEngine;
using Braxhorn.Raxen;
using Braxhorn.Veltor;
using Braxhorn.Arvex;
using Braxhorn.Korven;
using Braxhorn.Varel;

namespace Braxhorn.Moto4K
{
    // The controller owns only the isolated trial, not player input in the city.
    [DisallowMultipleComponent,RequireComponent(typeof(Rigidbody))]
    public sealed class RideTrial : MonoBehaviour
    {
        [SerializeField] GameObject[] bikes;
        [SerializeField] Camera view;
        [SerializeField] SphereCollider front, rear;
        [SerializeField] BoxCollider frame;
        [SerializeField] Collider road;
        Rigidbody body;
        Vector3 origin;
        Quaternion facing;
        int index=-1, cameraId;
        bool ignition, occupied, instant, ready, testing;
        float elapsed, speed, powered, hudTick;
        RideInput input;
        DriveModel model;
        Transform visual;
        delegate void Drive(bool on, float rpm, float gas, float speedMs, float turn, float brake);
        Drive drive;
        ArvexT3Motor dash;
        AudioSource[] sources;
        ParticleSystem[] pipes;
        Light[] bulbs;
        float peak, startZ;
        int mask, passed;
        bool sound, lights, turning, stopped, shifted;
        string report="", status="";
        GUIStyle title, hint;
        static readonly string[] Labels={"RAXEN N9 950","VELTOR V2 1100","ARVEX T3 900","BRAXHORN C18","KORVEN C19","BRAXHORN X1000R","VAREL R4"};
        static readonly int[] Expected={2,2,3,2,2,1,1};

        public void Configure(GameObject[] models, Camera cameraRig, SphereCollider f, SphereCollider r, BoxCollider hull, Collider surface)
        {
            bikes=models;view=cameraRig;front=f;rear=r;frame=hull;road=surface;
        }

        void Awake()
        {
            body=GetComponent<Rigidbody>();
            if(!view || !road || !front || !rear || !frame || bikes==null || bikes.Length!=7)
            { Debug.LogError("Moto 4K • niepełna scena testowa.",this);enabled=false;return; }
            foreach(var b in bikes) if(!b){ Debug.LogError("Moto 4K • brak motocykla.",this);enabled=false;return; }
            origin=body.position;facing=body.rotation;ready=true;
        }

        void OnEnable(){if(ready) Select(0);}
        void OnDisable()
        {
            if(visual) visual.gameObject.SetActive(false);
            if(body && !body.isKinematic){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
            testing=false;drive=null;ignition=false;
        }

        void Select(int bike)
        {
            if(visual) visual.gameObject.SetActive(false);
            index=bike;model.Setup(bike);
            var go=bikes[index];visual=go.transform;visual.localRotation=Quaternion.identity;
            dash=null;drive=null;
            switch(index)
            {
                case 0: drive=go.GetComponent<RaxenN9Motor>().SetRide;break;
                case 1: drive=go.GetComponent<VeltorV2Motor>().SetRide;break;
                case 2: dash=go.GetComponent<ArvexT3Motor>();drive=dash.SetRide;break;
                case 3: case 5: drive=go.GetComponent<HeritageMotor>().SetRide;break;
                case 4: drive=go.GetComponent<KorvenC19Motor>().SetRide;break;
                case 6: drive=go.GetComponent<VarelR4Motor>().SetRide;break;
            }
            front.radius=model.frontRadius;
            front.center=new Vector3(0,model.frontRadius,model.frontZ);
            rear.radius=model.rearRadius;
            rear.center=new Vector3(0,model.rearRadius,model.rearZ);
            frame.size=new Vector3(.58f,1.15f,model.wheelbase+.12f);
            body.mass=model.mass;body.centerOfMass=new Vector3(0,.57f,0);
            body.position=origin;body.rotation=facing;
            body.linearVelocity=body.angularVelocity=Vector3.zero;body.WakeUp();
            go.SetActive(true);
            sources=go.GetComponentsInChildren<AudioSource>(true);
            pipes=go.GetComponentsInChildren<ParticleSystem>(true);
            bulbs=go.GetComponentsInChildren<Light>(true);
            // Stop particles left in world space after changing a motorcycle or teleporting.
            foreach(var ps in pipes) ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            input=new RideInput{selection=-1};
            ignition=instant=true;speed=elapsed=peak=powered=hudTick=0;
            startZ=origin.z;mask=0;turning=sound=lights=stopped=shifted=false;
            drive(true,model.idle,0,0,0,0);
        }

        void Update()
        {
            var keys=RideInput.Read(index);
            if(keys.camera){cameraId=(cameraId+1)%4;instant=true;}
            if(keys.test)
            {
                testing=!testing;passed=0;report=testing?"PRÓBA 1 / 7":"";
                Select(testing?0:index);return;
            }
            if(testing)
            {
                if(keys.reset||keys.selection>=0){testing=false;report="";Select(keys.selection>=0?keys.selection:index);}
                return;
            }
            if(keys.selection>=0||keys.reset)
            {report="";Select(keys.selection>=0?keys.selection:index);return;}
            if(keys.ignition && speed<.35f){ignition=!ignition;powered=0;}
            input=keys;
        }

        void FixedUpdate()
        {
            if(drive==null)return;
            float dt=Time.fixedDeltaTime;
            if(testing)
            {
                elapsed+=dt;
                input.gas=elapsed>1.8f && elapsed<6.9f ? 1 : 0;
                input.brake=elapsed>=6.9f ? 1 : 0;
                input.steer=elapsed>2.65f && elapsed<3.3f ? .14f :
                    elapsed>=3.3f && elapsed<4.6f ? -.123f : 0;
            }
            if(ignition)powered+=dt;
            var f=body.rotation*Vector3.forward;var r=body.rotation*Vector3.right;
            var velocity=body.linearVelocity;
            float forward=Vector3.Dot(f,velocity);
            speed=Mathf.Max(0,forward);
            occupied=road.Raycast(new Ray(body.position+Vector3.up*.21f,Vector3.down),out _, .31f);
            model.Step(dt,ignition,occupied,forward,Vector3.Dot(r,velocity),powered>=1.2f?input.gas:0,input.steer,input.brake);
            body.AddForce(f*model.longitudinal+r*model.lateral,ForceMode.Acceleration);
            body.angularVelocity=Vector3.up*model.yaw;
            drive(ignition,model.revs,model.gas,speed,model.fork,input.brake);
            if(dash)dash.SetGear(ignition && speed>.35f?model.gear:0);
            if(testing)Observe();
        }

        // In the editor press F9. Test a complete launch, turn and stop for each bike.
        void Observe()
        {
            peak=Mathf.Max(peak,speed);
            turning|=Mathf.Abs(model.roll)>2 && Mathf.Abs(body.angularVelocity.y)>.01f;
            shifted|=model.gear>=2;
            foreach(var s in sources) if(s.isPlaying && s.loop && s.volume>.01f) sound=true;
            foreach(var b in bulbs) if(b.enabled && b.type==LightType.Spot && b.intensity>0) lights=true;
            for(int j=0;j<pipes.Length;j++) if(pipes[j].particleCount>0) mask|=1<<j;
            if(elapsed>7 && peak>14 && speed<.35f) stopped=true;
            if(elapsed<12.5f)return;
            bool ok=stopped && turning && shifted && lights && sound && body.position.z>startZ+39
                && pipes.Length==Expected[index] && mask==(1<<Expected[index])-1;
            string evidence=Labels[index]+"  "+(ok?"OK":"BŁĄD")+"  km/h "+(peak*3.6f).ToString("0.0")
                +"  droga "+(body.position.z-startZ).ToString("0.0")+" m  hamowanie "+stopped+"  skręt "+turning
                +"  bieg "+shifted+"  lampy "+lights+"  pętla audio "+sound+"  spaliny "+mask+"/"+((1<<Expected[index])-1);
            if(ok){passed++;Debug.Log(evidence);}else Debug.LogError(evidence);
            if(index<6){report="PRÓBA "+(index+2)+" / 7";Select(index+1);}
            else
            {
                testing=false;report="TEST  "+passed+" / 7   •   Console";Debug.Log(report);Select(0);
            }
        }

        void LateUpdate()
        {
            if(!visual || !view)return;
            visual.localRotation=Quaternion.AngleAxis(model.roll,Vector3.forward);
            Vector3 chase=cameraId==0?new Vector3(.72f,1.68f,-4.5f):
                cameraId==1?new Vector3(3.75f,1.04f,-.65f):
                cameraId==2?new Vector3(1.52f,1.10f,3.85f):new Vector3(1.47f,.62f,-2.78f);
            Vector3 look=cameraId==0?new Vector3(0,.84f,2.25f):
                cameraId==3?new Vector3(.08f,.62f,-.45f):new Vector3(0,.81f,0);
            var t=view.transform;var target=transform.TransformPoint(look);
            var desired=transform.TransformPoint(chase);
            float weight=instant?1:1-Mathf.Exp(-Time.deltaTime*14);
            t.position=Vector3.Lerp(t.position,desired,weight);
            t.rotation=Quaternion.LookRotation(target-t.position,Vector3.up);instant=false;
            view.fieldOfView=cameraId==0?44f+Mathf.Clamp01(speed/54)*12:cameraId==1?31f:34f;
            hudTick-=Time.unscaledDeltaTime;
            if(hudTick<=0){
                hudTick=.075f;
                status=(index+1)+"   /   "+Labels[index]+"      "+Mathf.RoundToInt(3.6f*speed)+" km/h      "+
                    (ignition?(speed<.35f?"N":"B"+model.gear):"OFF")+"      "+Mathf.RoundToInt(model.revs)+" obr/min";
            }
        }

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(title==null)
            {
                title=new GUIStyle(GUI.skin.label){fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
                hint=new GUIStyle(GUI.skin.label){fontSize=15,alignment=TextAnchor.MiddleLeft};
                title.normal.textColor=Color.white;hint.normal.textColor=new Color(.85f,.9f,1);
            }
            Matrix4x4 previous=GUI.matrix;
            float s=Mathf.Min(Screen.width/1190f,Screen.height/675f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            float y=Screen.height/s-95;
            var color=GUI.color;
            GUI.color=new Color(.02f,.036f,.065f,.88f);GUI.DrawTexture(new Rect(24,y,842,72),Texture2D.whiteTexture);
            GUI.color=new Color(1,.36f,.09f);GUI.DrawTexture(new Rect(24,y,5,72),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(44,y+4,806,32),status,title);
            GUI.Label(new Rect(44,y+37,810,26),"1–7   model      W   gaz      S   hamulec      A/D   skręt      E   zapłon      C   kamera      R   reset      F9   test",hint);
            if(report.Length>0) GUI.Label(new Rect(883,y+18,295,35),report,title);
            GUI.color=color;GUI.matrix=previous;
        }
    }
}
