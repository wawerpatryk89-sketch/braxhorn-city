#if BRAX_WINDOWS
// No character animation or independent playback. The existing controller supplies all samples.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.FitnessV5
{
    public sealed class H4Driver
    {
        public readonly H4Fitness.Spec Spec;
        public readonly Transform Root;
        public Transform User {get;private set;}
        public float SampleValue {get;private set;}
        public Vector3 Approach {get{return Root.TransformPoint(Spec.approach);}}
        public Vector3 Mount {get{return Root.TransformPoint(Spec.mount);}}
        public Quaternion Facing {get{return Root.rotation*Quaternion.Euler(0,Spec.yaw,0);}}
        public float TrackMetres {get{return Spec.kind=="Track" && User ? Mathf.Clamp(Spec.mount.z-Root.InverseTransformPoint(User.position).z,0,15):0;}}
        internal readonly List<Collider> Blockers=new List<Collider>();
        readonly List<KeyValuePair<Collider,Collider>> ignored=new List<KeyValuePair<Collider,Collider>>();
        sealed class Piece
        {
            public Transform node;
            public Vector3 p,scale;
            public Quaternion q;
            public Piece(Transform t){node=t;p=t.localPosition;q=t.localRotation;scale=t.localScale;}
            public void Reset(){if(node){node.localPosition=p;node.localRotation=q;node.localScale=scale;}}
        }
        readonly Dictionary<string,Piece> parts=new Dictionary<string,Piece>();
        readonly Dictionary<string,Transform> hands=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> gripRot=new Dictionary<string,Quaternion>();
        Renderer belt;
        MeshFilter strip;
        Mesh originalStrip,dynamicStrip;
        readonly Vector2[] uv=new Vector2[4];
        readonly static string[] sides={"L","R"};
        readonly static string[] steps={"Step0","Step1","Step2","Step3","Step4"};
        public Transform Part(string key){return parts[key].node;}
        public Vector3 Point(string key)
        {
            foreach(var pt in Spec.points)if(pt.id==key)
                return (String.IsNullOrEmpty(pt.parent)?Root:Part(pt.parent)).TransformPoint(pt.p);
            throw new ArgumentException(Spec.id+": missing point "+key);
        }
        static Transform Find(Transform t,string path)
        {
            foreach(string token in path.Split('/')){
                Transform next=t.Find(token);
                if(!next)foreach(Transform c in t)if(c.name.Split('.')[0]==token){next=c;break;}
                if(!next)throw new ArgumentException(t.name+": missing "+token);
                t=next;
            }
            return t;
        }
        internal H4Driver(H4Fitness.Spec s,Transform t)
        {
            Spec=s;Root=t;
            foreach(var name in s.parts)parts.Add(name,new Piece(Find(t,name)));
            if(s.kind=="Run"){
                belt=Part("Belt").GetComponentInChildren<Renderer>(true);
                if(!belt)throw new InvalidOperationException(s.id+": belt has no renderer.");
            }
        }
        internal void Begin(Transform user,Collider[] body)
        {
            User=user;SampleValue=0;
            // Suppress the coarse navigation hull only for the current athlete.
            foreach(var a in body)foreach(var b in Blockers)
                if(a && b && a!=b && a.enabled && b.enabled && a.gameObject.activeInHierarchy && !Physics.GetIgnoreCollision(a,b)){
                    Physics.IgnoreCollision(a,b,true);
                    ignored.Add(new KeyValuePair<Collider,Collider>(a,b));
                }
            if(Spec.kind=="Bench" || Spec.kind=="InclinePress")Drive(0);
        }
        public bool Grab(string key,Transform socket,Quaternion offset)
        {
            if(!User || !socket || !parts.ContainsKey(key) || hands.ContainsKey(key) || hands.ContainsValue(socket))return false;
            if(!(Spec.kind=="Kettle" || Spec.kind=="Dumb" || Spec.kind=="Plate" || (Spec.kind=="Mat" && key=="Roll")))return false;
            hands.Add(key,socket);gripRot.Add(key,offset);Follow();return true;
        }
        public bool Grab(string key,Transform socket){return Grab(key,socket,Quaternion.identity);}
        public void Release(string key)
        {
            if(hands.Remove(key)){gripRot.Remove(key);parts[key].Reset();}
        }
        internal void Follow()
        {
            foreach(var kv in hands){
                var item=Part(kv.Key);
                if(!item)continue;
                if(kv.Value)item.SetPositionAndRotation(kv.Value.position,kv.Value.rotation*gripRot[kv.Key]);
                else parts[kv.Key].Reset();
            }
        }
        void Move(string s,Vector3 delta){var p=parts[s];p.node.localPosition=p.p+delta;}
        void Rotate(string s,float deg){var p=parts[s];p.node.localRotation=Quaternion.AngleAxis(deg,Vector3.right)*p.q;}
        void Scale(string s,float x,float y,float z){var p=parts[s];p.node.localScale=Vector3.Scale(p.scale,new Vector3(x,y,z));}
        void Belt(float metres)
        {
            // Four vertex UVs work with glTFast, Standard and URP Lit, even if texture scale
            // properties are stripped by the shader or the original GLB mesh is not readable.
            if(!strip)strip=belt.GetComponent<MeshFilter>();
            if(!strip)throw new InvalidOperationException(Spec.id+": missing MeshFilter at Belt");
            if(!dynamicStrip){
                originalStrip=strip.sharedMesh;
                dynamicStrip=new Mesh{name=Spec.id+"_active_belt"};
                dynamicStrip.vertices=new[]{new Vector3(.34f,0,.93f),new Vector3(-.34f,0,.93f),new Vector3(-.34f,0,-.93f),new Vector3(.34f,0,-.93f)};
                dynamicStrip.triangles=new[]{0,2,1,0,3,2};
                dynamicStrip.RecalculateNormals();dynamicStrip.RecalculateBounds();
                dynamicStrip.MarkDynamic();
                strip.sharedMesh=dynamicStrip;
            }
            float v=-Mathf.Repeat(metres/1.86f,1);
            uv[0]=new Vector2(0,v);uv[1]=new Vector2(1,v);uv[2]=new Vector2(1,1+v);uv[3]=new Vector2(0,1+v);
            dynamicStrip.uv=uv;
        }
        Renderer lcd;
        int lcdIndex=-1;
        bool displaying;
        readonly static string[] lcdNames={"_MainTex","_BaseMap","_BaseColorTexture","baseColorTexture","emissiveTexture","_EmissionMap"};
        MaterialPropertyBlock lcdOriginal,lcdLive;
        bool FindDisplay()
        {
            if(lcd && lcdIndex>=0)return true;
            var host=parts.ContainsKey("Screen") ? Part("Screen") : Root;
            if(!host || !(Spec.kind=="Run" || Spec.kind=="Bike" || Spec.kind=="Row" || Spec.kind=="Stair" || Spec.kind=="Cross"))return false;
            foreach(var r in host.GetComponentsInChildren<Renderer>(true)){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    if(!mats[i])continue;
                    var id=mats[i].name.Split(' ','.','(')[0];
                    if(!String.Equals(id,"screen",StringComparison.OrdinalIgnoreCase) && !String.Equals(id,"CampScreen",StringComparison.OrdinalIgnoreCase))continue;
                    lcd=r;lcdIndex=i;
                    return true;
                }
            }
            return false;
        }
        void RestoreDisplay()
        {
            if(displaying && lcd)lcd.SetPropertyBlock(lcdOriginal.isEmpty ? null : lcdOriginal,lcdIndex);
            displaying=false;
        }
        // Scope the override to the LCD submesh, including the three machines with an integrated console.
        public bool SetDisplay(Texture image)
        {
            if(!User || !FindDisplay())return false;
            if(!image){RestoreDisplay();return true;}
            if(lcdLive==null){lcdLive=new MaterialPropertyBlock();lcdOriginal=new MaterialPropertyBlock();}
            if(!displaying)lcd.GetPropertyBlock(lcdOriginal,lcdIndex);
            lcd.GetPropertyBlock(lcdLive,lcdIndex);
            foreach(string name in lcdNames)lcdLive.SetTexture(name,image);
            lcd.SetPropertyBlock(lcdLive,lcdIndex);
            displaying=true;
            return true;
        }
        public bool SetCable(bool right,Vector3 handTargetWorld)
        {
            if(!User || Spec.kind!="Cable")return false;
            string a=right?"R":"L";
            var delta=Root.InverseTransformPoint(handTargetWorld)-parts["Line"+a].p;
            if(delta.sqrMagnitude<.001f || float.IsNaN(delta.sqrMagnitude) || float.IsInfinity(delta.sqrMagnitude))return false;
            Pulley(a,delta.normalized,Mathf.Clamp(delta.magnitude-.362f,0,1.94f));return true;
        }
        void Pulley(string a,Vector3 dir,float travel)
        {
            var q=Quaternion.FromToRotation(Vector3.left,dir);
            var origin=parts["Line"+a].p;
            var handle=Part("Handle"+a);
            Part("Line"+a).localRotation=q;
            Scale("Line"+a,1+travel/.18f,1,1);
            handle.localPosition=origin+dir*(.18f+travel);
            handle.localRotation=q;
            Move("Stack"+a,Vector3.up*(travel*.4f));
            Scale("Lift"+a,1,1-travel*.4f/1.218f,1);
        }
        void Elliptical(float cycle)
        {
            Rotate("Flywheel",cycle*360);
            for(int j=0;j<2;j++){
                string a=sides[j];float theta=cycle*(2*Mathf.PI)+j*Mathf.PI;
                var d=new Vector3(0,.103f*Mathf.Sin(theta),.193f*Mathf.Cos(theta));
                Move("Foot"+a,d);
                float armAngle=-d.z*67f;
                Rotate("Arm"+a,armAngle);
                var baseLink=new Vector3(0,-.062f,.697f);
                var pivot=new Vector3(0,-.748f,-.071f);
                var delta=Quaternion.AngleAxis(armAngle,Vector3.right)*pivot-pivot;
                var end=baseLink+delta-d;
                Move("Link"+a,d);
                Part("Link"+a).localRotation=Quaternion.FromToRotation(baseLink,end);
                float ratio=end.magnitude/baseLink.magnitude;
                Scale("Link"+a,1,ratio,ratio);
                var rail=Vector3.forward*.588f+d;
                Part("Rail"+a).localRotation=Quaternion.FromToRotation(Vector3.forward,rail);
                Scale("Rail"+a,1,1,rail.magnitude/.588f);
            }
        }
        // Repetition: 0..1. Bike and Cross: cumulative revolutions. Run: metres. Stair: steps.
        // A fixed apparatus takes the same input for scoring while the player uses its contact points.
        internal void Drive(float amount)
        {
            SampleValue=amount;
            float t=Mathf.Clamp01(amount);string k=Spec.kind;
            switch(k)
            {
                case "Bench":Move("Bar",new Vector3(0,.105f-.415f*t,.259f));break;
                case "InclinePress":Move("Bar",new Vector3(0,.105f-.542f*t,.347f));break;
                case "Squat":Move("Bar",Vector3.down*(.59f*t));break;
                case "Leg":Move("Sled",new Vector3(0,.33f,-.33f)*t);break;
                case "Press":
                    Move("Grip",Vector3.down*(.42f*t));Move("Stack",Vector3.up*(.42f*t));
                    Scale("CableA",1,1-.42f*t/1.216f,1);Scale("CableB",1,1+.42f*t/.354f,1);break;
                case "Cable":
                    for(int j=0;j<2;j++){
                        var target=new Vector3(-1.28f-.41f*t,1.3f,j==0?.67f-.45f*t:-.67f+.45f*t);
                        SetCable(j==1,Root.TransformPoint(target));
                    }break;
                case "Run":Belt(amount);break;
                case "Bike":Rotate("Crank",360*amount);Rotate("Crank/PedalL",-360*amount);Rotate("Crank/PedalR",-360*amount);Rotate("Flywheel",1080*amount);break;
                case "Row":
                    Move("Seat",Vector3.back*(.69f*t));Move("Grip",Vector3.back*(.91f*t));
                    Scale("Chain",1,1,1+.91f*t/.443f);Rotate("Wheel",540*t);break;
                case "Cross":Elliptical(amount);break;
                case "Stair":
                    for(int i=0;i<5;i++){
                        float h=Mathf.Repeat(i-amount+.45f,5f)-.45f-i;
                        Move(steps[i],new Vector3(0,.176f*h,.239f*h));
                    }break;
                case "Reformer":
                    Move("Carriage",Vector3.back*(.39f*t));Scale("Springs",1,1,1+.39f*t/.483f);
                    Scale("RopeL",1,1,1-.39f*t/.876f);Scale("RopeR",1,1,1-.39f*t/.876f);break;
                case "Chest":case "Shoulder":case "Extend":
                    Rotate("Lever",t*(k=="Extend"?-55:k=="Shoulder"?-41:-24));
                    Move("Stack",Vector3.up*(.35f*t));Scale("Cord",1,1-.35f*t/.825f,1);break;
                case "HipLift":Rotate("Lever",-22*t);break;
                case "Hip":
                    Part("ArmL").localRotation=Quaternion.AngleAxis(22*t,Vector3.up);
                    Part("ArmR").localRotation=Quaternion.AngleAxis(-22*t,Vector3.up);break;
            }
        }
        internal void Stop()
        {
            foreach(var kv in ignored)if(kv.Key && kv.Value)Physics.IgnoreCollision(kv.Key,kv.Value,false);
            ignored.Clear();hands.Clear();gripRot.Clear();
            foreach(var p in parts.Values)p.Reset();
            if(dynamicStrip){
                if(strip)strip.sharedMesh=originalStrip;
                UnityEngine.Object.Destroy(dynamicStrip);dynamicStrip=null;originalStrip=null;
            }
            RestoreDisplay();
            User=null;SampleValue=0;
        }
    }
}

#endif
