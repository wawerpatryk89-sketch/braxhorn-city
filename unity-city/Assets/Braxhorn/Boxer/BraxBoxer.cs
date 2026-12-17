using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Braxhorn.Arcade
{
    // Put one of these on each logical machine root, separate from the rotated GLB child.
    [DisallowMultipleComponent]
    public sealed class BraxBoxer : MonoBehaviour
    {
        public MachineId id;
        public Transform player;
        public bool showPanel=true;
        public bool bindAtStart=true;
        public bool createBodyCollider=true;
        public AudioSource speaker;
        public AudioClip startClip, hitClip, recordClip, reboundClip, baseClip;
        public Animator playerAnimator;
        public string punchTrigger="BoxerHit";
        public UnityEvent onStart = new UnityEvent();
        public UnityEvent onHit = new UnityEvent();
        public UnityEvent onRecord = new UnityEvent();
        public event Action<int,bool> Finished;

        public bool Ready { get; private set; }
        public Phase State => round?.State ?? Phase.Idle;
        public int Score => round?.Visible ?? 0;
        public int Record => round?.Record ?? 0;
        public float Meter => (float)(round?.Meter ?? 0);
        public float Remaining => (float)(round?.Remaining ?? 0);
        public Vector3 PlayerSpot => transform.TransformPoint(new Vector3(0,0,-1.35f));
        public Quaternion PlayerRotation => transform.rotation;
        public Vector3 Target => transform.TransformPoint(new Vector3(0,1.56f,-.39f));
        public bool Selected => IsNearest();
        public bool CanStart => Ready && round.CanStart && Selected;
        public bool CanHit => Ready && State==Phase.Armed && Selected;
        public void StartButton() => TryStart();
        public void HitButton() => TryHit();

        static readonly List<BraxBoxer> Live=new List<BraxBoxer>(3);
        readonly GameObject[,] segments=new GameObject[2,21];
        readonly int[] shown={-1,-1};
        Transform bag, visual;
        Vector3 homePosition;
        Quaternion homeRotation;
        static readonly Vector3 RearFoot=new Vector3(0,0,.617f);
        bool reboundPlayed,basePlayed;
        Quaternion vertical;
        float sign;
        float lastAngle = -1;
        BoxerRound round;
        string key;
        MachineId assigned;
        BoxCollider housing;
        bool resultSent;
        static double Now => Time.timeAsDouble;
        static readonly Vector3 Pivot=new Vector3(0,1.985f,-.39f);

        void Start() { if (!Ready && bindAtStart) Bind(); }
        void OnEnable()
        {
            if (!Ready) return;
            if (!Register()) { enabled=false; return; }
            round=new BoxerRound(PlayerPrefs.GetInt(key,0));
            DrawMachine();
        }
        bool Register()
        {
            Live.RemoveAll(item=>!item);
            foreach (var m in Live)
                if (m!=this && speaker && speaker==m.speaker)
                    return Fail("Każdy automat wymaga własnego źródła dźwięku.");
                else if (m!=this && m.assigned==assigned) return Fail("Dwa aktywne automaty z ID "+assigned+".");
            if (!Live.Contains(this)) Live.Add(this);
            return true;
        }
        bool Fail(string message) { Debug.LogError("BraxBoxer: "+message,this);return false; }

        // Call Bind after loading glTFast asynchronously. Safe to call again on a bound model.
        public bool Bind()
        {
            if (Ready) return true;
            if ((uint)id>2) return Fail("Wybierz ID A, B lub C.");
            var all=GetComponentsInChildren<Transform>(true);
            Transform Find(string wanted)
            {
                Transform found=null;
                foreach(var t in all)
                {
                    if(t.name!=wanted) continue;
                    if(found!=null) return null;
                    found=t;
                }
                return found;
            }
            bag=Find("Gruszka");
            if (!bag || (transform.InverseTransformPoint(bag.position)-Pivot).sqrMagnitude>.0025f)
                return Fail("Sprawdź Gruszka, obrót Y 180° importu, skalę i pivot (0, 1.985, -0.39).");
            // Animated assembly must be a single direct child, never the logical root.
            Transform Branch(Transform t)
            {
                while(t && t.parent!=transform) t=t.parent;
                return t;
            }
            visual=Branch(bag);
            if(!visual || visual==bag || visual!=Branch(Find("Podest")) || visual!=Branch(Find("Korpus")))
                return Fail("Umieść GLB ze wszystkimi częściami pod jednym dzieckiem wizualnym.");
            if(visual.GetComponentsInChildren<Collider>(true).Length!=0 ||
               visual.GetComponentsInChildren<Camera>(true).Length!=0)
                return Fail("Przenieś kamery i kolizje poza ruchomą gałąź GLB.");
            homePosition=visual.localPosition;
            homeRotation=visual.localRotation;
            for(int d=0;d<2;d++)
            for(int n=0;n<21;n++)
            {
                string node=(d==0 ? "Wynik_" : "Rekord_")+(n/7)+"_"+(n%7);
                var t=Find(node);
                if (!t || visual!=Branch(t)) return Fail("Sprawdź węzeł wspólnego modelu: "+node);
                segments[d,n]=t.gameObject;
            }
            // glTFast flips X, then the import child is turned by 180° around Y.
            // Use the measured hinge direction to keep the folded bag inside the cabinet.
            // The GLB may already be parked at 78 degrees. Sample the zero pose,
            // restore it before registration, then drive absolute angles.
            Quaternion incoming=bag.localRotation;
            vertical=Quaternion.identity;
            bag.localRotation=vertical;
            float alignment=Vector3.Dot(bag.right,transform.right);
            float up=Vector3.Dot(bag.up,transform.up);
            bag.localRotation=incoming;
            if (Mathf.Abs(alignment)<.98f || up<.98f)
                return Fail("Oś przegubu gruszki nie pokrywa się z osią X obudowy.");
            sign=alignment<0 ? 1f : -1f;
            assigned=id;
            key=BoxerRound.RecordKey(assigned);
            round=new BoxerRound(PlayerPrefs.GetInt(key,0));
            if(isActiveAndEnabled && !Register()) return false;
            if(createBodyCollider && !housing)
            {
                var shell=new GameObject("Boxer_Obudowa");
                shell.layer=gameObject.layer;
                shell.transform.SetParent(transform,false);
                housing=shell.AddComponent<BoxCollider>();
                housing.center=new Vector3(0,1.35f,0);
                housing.size=new Vector3(1.18f,2.70f,1.48f);
            }
            if (!speaker)
            {
                speaker=gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake=false;
                speaker.spatialBlend=1;
                speaker.minDistance=1.6f;
                speaker.maxDistance=12;
            }
            Ready=true;
            DrawMachine();
            return true;
        }

        float Distance()
        {
            var p=transform.InverseTransformPoint(player.position);
            if(Mathf.Abs(p.x)>.64f || Mathf.Abs(p.y)>.60f || p.z>-.81f || p.z< -2.03f)
                return float.PositiveInfinity;
            float z=p.z+1.35f;
            return p.x*p.x+z*z;
        }
        bool IsNearest()
        {
            if(!isActiveAndEnabled || !Ready || !player || Time.timeScale<=0) return false;
            float mine=Distance();
            if(float.IsInfinity(mine)) return false;
            foreach(var other in Live)
            {
                if(!other || other==this || player!=other.player || !other.Ready || !other.isActiveAndEnabled) continue;
                float d=other.Distance();
                if(d<mine || (d==mine && other.assigned<assigned)) return false;
            }
            return true;
        }
        void SetDisplay(int d,int value)
        {
            if(shown[d]==value) return;
            shown[d]=value;
            for(int col=0;col<3;col++)
            {
                int mask=BoxerRound.Mask(value,col);
                for(int j=0;j<7;j++)
                {
                    var segment=segments[d,col*7+j];
                    bool light=(mask&(1<<j))!=0;
                    if(segment && segment.activeSelf!=light) segment.SetActive(light);
                }
            }
        }
        void DrawMachine()
        {
            float angle=round.CabinetAngle;
            if(visual)
            {
                if(angle==0)
                {
                    visual.localPosition=homePosition;
                    visual.localRotation=homeRotation;
                }
                else
                {
                    Quaternion kick=Quaternion.AngleAxis(angle,Vector3.right);
                    visual.localPosition=RearFoot+kick*(homePosition-RearFoot);
                    visual.localRotation=kick*homeRotation;
                }
            }
            if(bag && lastAngle!=round.Angle)
            {
                lastAngle=round.Angle;
                bag.localRotation=vertical*Quaternion.AngleAxis(sign*lastAngle,Vector3.right);
            }
            SetDisplay(0,round.Visible);
            SetDisplay(1,round.Record);
        }
        void Play(AudioClip clip,float volume=1)
        {
            if(speaker && clip) speaker.PlayOneShot(clip,volume);
        }
        void Store(int score)
        {
            if(score<=BoxerRound.Sanitize(PlayerPrefs.GetInt(key,0))) return;
            PlayerPrefs.SetInt(key,score);
            PlayerPrefs.Save();
        }
        void Tick(double now)
        {
            round.Advance(now);
            DrawMachine();
            // A long frame may cross both contacts and the result threshold.
            // Evaluate all three, in chronological order, without replaying an event.
            if(!reboundPlayed && round.AtStop)
            {
                reboundPlayed=true;
                Play(reboundClip,round.ReboundVolume);
            }
            if(!basePlayed && round.AtFloor)
            {
                basePlayed=true;
                Play(baseClip,round.LandingVolume);
            }
            if(State!=Phase.Complete || resultSent) return;
            resultSent=true;
            int score=round.Points;bool record=round.NewRecord;
            if(record)
            {
                Store(score);
                Play(recordClip);
                onRecord?.Invoke();
            }
            Finished?.Invoke(score,record);
        }
        void Update()
        {
            if(Ready && !round.CanStart && Time.timeScale>0) Tick(Now);
        }
        public bool TryStart()
        {
            if(!Selected)return false;
            double now=Now;
            Tick(now);
            if(!Selected || !round.Begin(now)) return false;
            resultSent=reboundPlayed=basePlayed=false;
            DrawMachine();
            Play(startClip);
            onStart?.Invoke();
            return true;
        }
        public bool TryHit()
        {
            if(!Selected)return false;
            double now=Now;
            Tick(now);
            if(!Selected || !round.Hit(now)) return false;
            DrawMachine();
            Play(hitClip,round.ImpactVolume);
            if(playerAnimator && !string.IsNullOrEmpty(punchTrigger))
                playerAnimator.SetTrigger(punchTrigger);
            onHit?.Invoke();
            return true;
        }
        void SavePending()
        {
            if(Ready && round.Points>round.Record) Store(round.Points);
        }
        void OnApplicationPause(bool paused) { if(paused) SavePending(); }
        void OnApplicationQuit() => SavePending();
        public void StopRound()
        {
            if (!Ready) return;
            SavePending();
            if(speaker) speaker.Stop();
            RestorePose();
            round=new BoxerRound(PlayerPrefs.GetInt(key,0));
            resultSent=reboundPlayed=basePlayed=false;
            shown[0]=shown[1]=-1;
            lastAngle=-1;
            DrawMachine();
        }
        public void RestartRound()
        {
            if (!Selected) return;
            StopRound();
            TryStart();
        }
        void RestorePose()
        {
            if (visual)
            {
                visual.localPosition=homePosition;
                visual.localRotation=homeRotation;
            }
            if (bag) bag.localRotation=vertical*Quaternion.AngleAxis(sign*BoxerRound.Folded,Vector3.right);
        }
        void OnDisable()
        {
            Live.Remove(this);
            if(Ready)
            {
                if (speaker) speaker.Stop();
                RestorePose();
            }
            if(!Ready)return;
            SavePending();
            round=new BoxerRound(PlayerPrefs.GetInt(key,0));
            shown[0]=shown[1]=-1;
            lastAngle=-1;
        }

        static void Fill(Rect rect,Color c)
        {
            GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        GUIStyle status,action;
        void OnGUI()
        {
            if(!showPanel || !Selected)return;
            Rect safe=Screen.safeArea;
            float w=Mathf.Min(safe.width*.94f,1100),scale=Mathf.Min(w/550f,safe.height/330f);
            if(scale<=0)return;
            float x=safe.center.x-w*.5f, y=Screen.height-safe.yMin-120*scale;
            if(status==null)
            {
                status=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
                status.normal.textColor=Color.white;
                action=new GUIStyle(status);
                action.normal.textColor=new Color(.047f,.062f,.09f);
            }
            status.fontSize=Mathf.Max(11,Mathf.RoundToInt(scale*17));
            action.fontSize=Mathf.Max(12,Mathf.RoundToInt(scale*21));
            Color old=GUI.color;
            Fill(new Rect(x,y,w,110*scale),new Color(.033f,.057f,.09f,.96f));
            bool armed=State==Phase.Armed;
            string title="BOXER "+assigned+"     WYNIK "+Score.ToString("000")+"     REKORD "+Record.ToString("000");
            GUI.Label(new Rect(x,y+2*scale,w,27*scale),title,status);
            float left=x+12*scale, width=w-24*scale;
            Color amber=new Color(1,.71f,.24f);
            Fill(new Rect(left,y+33*scale,width,11*scale),new Color(.15f,.21f,.27f));
            Fill(new Rect(left+width*.95f,y+33*scale,width*.05f,11*scale),new Color(.15f,.7f,.48f));
            if(armed || State==Phase.Counting)
            {
                float mark=left+(width-7*scale)*Meter;
                Fill(new Rect(mark,y+29*scale,7*scale,19*scale),Color.white);
            }
            var button=new Rect(left,y+54*scale,width,46*scale);
            bool available=armed || round.CanStart;
            string text=armed ? "UDERZ   "+Remaining.ToString("0.0")+" s"
                 : State==Phase.Lowering ? "PRZYGOTUJ SIĘ"
                 : State==Phase.Counting ? "NALICZANIE"
                 : State==Phase.Missed ? "CZAS MINĄŁ"
                 : State==Phase.Complete && round.NewRecord ? "NOWY REKORD!   •   START"
                 : State==Phase.Complete && Score==0 ? "CZAS MINĄŁ   •   START" : "START";
            Fill(button,available ? amber : new Color(.57f,.68f,.74f));
            GUI.Label(button,text,action);
            GUI.color=old;
            // Timestamp the initial press, never the later release on a touchscreen.
            Event e=Event.current;
            if(available && e.type==EventType.MouseDown && e.button==0 && button.Contains(e.mousePosition))
            {
                e.Use();
                if(armed) TryHit(); else TryStart();
            }
        }
    }
}
