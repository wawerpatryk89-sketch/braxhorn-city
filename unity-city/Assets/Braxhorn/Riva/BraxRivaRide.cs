using UnityEngine;

namespace Braxhorn.Riva
{
    [DefaultExecutionOrder(5100)]
    public sealed class BraxRivaRide : MonoBehaviour
    {
        // Contact points in metres, measured on the ten original Flota GLBs.
        // XYZ for the right grip, then deck height or saddle height and offset.
        static readonly Vector3[] grips={
            new Vector3(.332f,1.061f,.28f),new Vector3(.202f,.891f,.468f),new Vector3(.307f,.914f,.284f),
            new Vector3(.278f,1.101f,.243f),new Vector3(.32f,1.116f,.373f),new Vector3(.19f,1.09f,.218f),
            new Vector3(.255f,1.185f,.25f),new Vector3(.3f,1.274f,.31f),new Vector3(.26f,1.208f,.275f),
            new Vector3(.32f,1.331f,.298f)};
        static readonly float[] heights={1.056f,1.034f,.646f,.986f,1.028f,.177f,.246f,.306f,.17f,.255f};
        static readonly float[] saddleZ={-.358f,-.312f,-.261f,-.26f,-.344f};
        const int Solid=~(1<<8);
        BraxGymPlayer rider;
        BraxPose pose;
        RivaMotion motion;
        BoxCollider parked;
        Transform front,rear,steering,crank,leftPedal,rightPedal,barL,barR,footL,footR,saddle;
        float scale,frontZ,rearZ,radiusF,radiusR,yaw,lean;
        Vector3 escape;
        public bool Riding=>rider;

        Transform Point(string label,Vector3 position,Transform parent=null)
        {
            var t=new GameObject(label).transform;
            t.SetParent(transform,false);
            t.localPosition=position;
            if(parent)t.SetParent(parent,true);
            return t;
        }

        // Build in unscaled coordinates. glTF imports can have a different forward axis.
        public bool Prepare(BraxRiva shop,int index,RivaKind kind)
        {
            var model=Instantiate(shop.models[index],transform,false);
            model.SetActive(true);
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            var nodes=model.GetComponentsInChildren<Transform>(true);
            Transform Find(string key)
            {
                foreach(var n in nodes)if(n.name==key)return n;
                return null;
            }
            Transform Tire(string side)
            {
                var t=Find(side+"_Tire")??Find((side=="Front"?"09_":"10_")+side+"_Wheel__Tire");
                return t;
            }
            var tireF=Tire("Front"); var tireR=Tire("Rear");
            if(!tireF||!tireR)return false;
            Bounds WheelBounds(Transform tire)
            {
                var parts=tire.GetComponentsInChildren<Renderer>(true);
                if(parts.Length==0)return default;
                var bounds=parts[0].bounds;
                for(int i=1;i<parts.Length;i++)bounds.Encapsulate(parts[i].bounds);
                return bounds;
            }
            if(WheelBounds(tireF).center.z<WheelBounds(tireR).center.z)model.transform.Rotate(0,180,0,Space.World);
            var rf=WheelBounds(tireF);var rr=WheelBounds(tireR);
            var lift=-Vector3.up*Mathf.Min(rf.min.y,rr.min.y);
            model.transform.position+=lift;
            var f=rf.center+lift;var r=rr.center+lift;
            frontZ=f.z;rearZ=r.z;radiusF=rf.extents.y;radiusR=rr.extents.y;
            if(frontZ<=rearZ || radiusF<.05f || radiusR<.05f)return false;
            steering=Find("Steering_Pivot");
            if(!steering)
            {
                steering=Point("Kierownica",f);
                foreach(var key in new[]{"06_Steering","Fork","Steering_Dual_LED_Controls","Controls"})
                {
                    var part=Find(key);
                    if(part)part.SetParent(steering,true);
                }
            }
            var stand=Find("14_Kickstand");
            if(stand)stand.gameObject.SetActive(false);
            front=Point("Przód",f,steering);
            rear=Point("Tył",r);
            (Find("Front_Wheel_Pivot")??Find("09_Front_Wheel")??tireF).SetParent(front,true);
            (Find("Rear_Wheel_Pivot")??Find("10_Rear_Wheel")??tireR).SetParent(rear,true);
            var g=grips[index];
            barL=Point("L",new Vector3(-g.x,g.y,g.z),steering);
            barR=Point("P",g,steering);
            float h=heights[index];
            if(kind==RivaKind.Bicycle)
            {
                saddle=Point("Siodełko",new Vector3(0,h,saddleZ[index]));
                crank=Find("Crankset_Pivot");
                leftPedal=Find("Left_Pedal_Pivot");rightPedal=Find("Right_Pedal_Pivot");
                if(leftPedal && rightPedal && leftPedal.position.x>rightPedal.position.x)
                {var tmp=leftPedal;leftPedal=rightPedal;rightPedal=tmp;}
                if(!leftPedal||!rightPedal)
                {
                    crank=Point("Korba",new Vector3(0,.32f,-.1f));
                    leftPedal=Point("L",new Vector3(-.14f,.32f,.06f),crank);
                    rightPedal=Point("P",new Vector3(.14f,.32f,-.26f),crank);
                }
                footL=Point("L",new Vector3(-.142f,leftPedal.position.y+.008f,leftPedal.position.z),leftPedal);
                footR=Point("P",new Vector3(.142f,rightPedal.position.y+.008f,rightPedal.position.z),rightPedal);
            }
            else
            {
                footL=Point("L",new Vector3(-.045f,h,.085f));
                footR=Point("P",new Vector3(.045f,h,-.17f));
            }
            motion=new RivaMotion(kind,f.z-r.z);
            parked=gameObject.AddComponent<BoxCollider>();parked.enabled=false;
            parked.size=new Vector3(g.x*2+.14f,g.y,f.z-r.z+radiusF+radiusR);
            parked.center=new Vector3(0,g.y*.5f,(f.z+r.z)*.5f);
            scale=shop.transform.lossyScale.y;
            transform.localScale=Vector3.one*scale;
            yaw=Quaternion.LookRotation(shop.HandoverDirection).eulerAngles.y;
            return Place(shop.HandoverWorld,yaw);
        }

        bool Ground(Vector3 at,out Vector3 point)
        {
            bool hit=Physics.Raycast(at+Vector3.up*(.42f*scale),Vector3.down,out var ray,
                .9f*scale,Solid,QueryTriggerInteraction.Ignore);
            point=ray.point;
            return hit && ray.normal.y>.85f;
        }

        // Probe both tyres, then verify the entire body at each <=12 cm substep.
        bool Place(Vector3 at,float heading)
        {
            var forward=Quaternion.Euler(0,heading,0)*Vector3.forward;
            if(!Ground(at+forward*(frontZ*scale),out var f)||
               !Ground(at+forward*(rearZ*scale),out var r))return false;
            if(Mathf.Abs(f.y-r.y)>.38f*scale)return false;
            var rot=Quaternion.LookRotation(f-r);
            at.y=Mathf.Lerp(r.y,f.y,-rearZ/(frontZ-rearZ))+.01f*scale;
            var half=new Vector3(Mathf.Max(.36f,parked.size.x*.5f),.86f,parked.size.z*.5f);
            if(Physics.CheckBox(at+rot*Vector3.up*(1.08f*scale),half*scale,rot,Solid,QueryTriggerInteraction.Ignore))return false;
            transform.SetPositionAndRotation(at,rot);
            yaw=heading;
            return true;
        }

        public bool Mount(BraxGymPlayer p)
        {
            parked.enabled=false;
            var up=Vector3.up*scale;
            if(Physics.Linecast(p.transform.position+up,transform.position+up,Solid,QueryTriggerInteraction.Ignore)
                ||!Place(transform.position,yaw))
            {
                parked.enabled=true;
                return false;
            }
            escape=p.transform.position;
            p.body.enabled=false;
            rider=p;
            p.transform.SetPositionAndRotation(transform.position,transform.rotation);
            p.StartRiva(this);
            pose=BraxPose.Get(p);
            pose.Set(BraxPose.Mode.Klad,transform);pose.SetGrips(barL,barR);
            pose.StopyNaPodestach(footL,footR);pose.SiodloKlada(saddle);
            return true;
        }

        public void Drive(Vector2 stick,float dt)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.016f));
            float tick=dt/steps;
            for(int i=0;i<steps;i++)
            {
                float distance=motion.Step(stick.y,stick.x,tick);
                if(distance==0)continue;
                float heading=yaw+motion.YawRate*tick*Mathf.Rad2Deg;
                var dir=Quaternion.Euler(0,(yaw+heading)*.5f,0)*Vector3.forward;
                if(!Place(transform.position+dir*(distance*scale),heading)){motion.Stop();break;}
                front.Rotate(Vector3.right,distance/radiusF*Mathf.Rad2Deg,Space.Self);
                rear.Rotate(Vector3.right,distance/radiusR*Mathf.Rad2Deg,Space.Self);
                if(crank && distance>0 && stick.y>.1f)
                {
                    float angle=distance*75f;
                    crank.Rotate(Vector3.right,angle,Space.Self);
                    leftPedal.Rotate(Vector3.right,-angle,Space.Self);
                    rightPedal.Rotate(Vector3.right,-angle,Space.Self);
                }
            }
            steering.localRotation=Quaternion.Euler(0,motion.Steer*Mathf.Rad2Deg,0);
            lean=Mathf.MoveTowards(lean,-Mathf.Atan(motion.Speed*motion.YawRate/9.81f)*Mathf.Rad2Deg*.45f,60*dt);
            rider.transform.SetPositionAndRotation(transform.position,transform.rotation);
        }
        void LateUpdate(){if(pose && rider && !rider.Wstrzymany)pose.StojNaKladzie(lean,1);}
        public void Brake()=>motion.Brake();

        bool ExitPoint(out Vector3 point)
        {
            var right=Quaternion.Euler(0,yaw,0)*Vector3.right;
            float radius=rider.body.radius;
            foreach(float side in new[]{1f,-1f})
            {
                var offset=right*(side*(parked.size.x*.5f*scale+radius+.15f));
                if(!Ground(transform.position+offset,out var floor))continue;
                var bottom=floor+Vector3.up*(radius+.08f);
                var top=bottom+Vector3.up*Mathf.Max(0,rider.body.height-2*radius);
                if(Physics.CheckCapsule(bottom,top,radius,Solid,QueryTriggerInteraction.Ignore))continue;
                if(Physics.SphereCast(transform.position+Vector3.up*scale,radius,offset.normalized,
                    out _,offset.magnitude,Solid,QueryTriggerInteraction.Ignore))continue;
                point=floor+Vector3.up*.05f;
                return true;
            }
            point=escape;
            return false;
        }
        public void Dismount()
        {
            if(!rider)return;
            if(Mathf.Abs(motion.Speed)>.4f){Brake();BraxChampionsGry.Pokaz("Zatrzymaj się przed zejściem.");return;}
            if(!ExitPoint(out var position)){BraxChampionsGry.Pokaz("Przestaw pojazd. Brak miejsca obok.");return;}
            Release(position);
        }
        public void Abort(){if(rider){ExitPoint(out var p);Release(p);}}
        void Release(Vector3 position)
        {
            motion.Stop();lean=0;
            if(pose && pose.anchor==transform)pose.Set(BraxPose.Mode.None,null);
            pose=null;
            var p=rider;rider=null;p.rivaRide=null;
            p.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            p.body.enabled=true;parked.enabled=true;
            p.SnapKamera();
        }
        void OnDisable(){Abort();}
    }
}
