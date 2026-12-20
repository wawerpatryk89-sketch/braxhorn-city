using System;
using UnityEngine;
namespace Braxhorn.H4
{
    // One instance per car, on the same transform as its Rigidbody. No reparenting:
    // disabling or destroying a recovery truck must never delete the user's car.
    [DisallowMultipleComponent]
    public sealed class H4Cargo : MonoBehaviour
    {
        public Pickup geometry = Pickup.Reference;
        public Vector3 axleMidGround; // local offset from the vehicle pivot
        public float halfLength = 2.40f;
        public float halfWidth = 1.06f;
        public float roof = 1.57f;
        public bool occupied;
        public Behaviour drive;
        public Func<bool> Eligible;
        public bool Reserved => owner!=null;
        H4Service owner;
        Rigidbody rb;
        bool kinematic, gravity, collision, active, frozen;
        RigidbodyInterpolation interpolation;
        Vector3 home, offset;
        Quaternion homeQ, relative;
        public Vector3 Centre => transform.TransformPoint(axleMidGround);
        public bool Available => isActiveAndEnabled && !occupied && !Reserved && (!drive||drive.isActiveAndEnabled)
              && (Eligible==null||Eligible()) && geometry.Fits && halfLength>0 && halfLength<=2.61f
              && halfWidth>0 && halfWidth<=1.066f && roof>0 && roof<=1.745f;
        public bool StillParked => !occupied && isActiveAndEnabled && (Eligible==null||Eligible())
              && (transform.position-home).sqrMagnitude<.0004f && Quaternion.Angle(transform.rotation,homeQ)<.25f;
        internal bool Reserve(H4Service client)
        {
            if(!Available || !client)return false;
            rb=GetComponent<Rigidbody>();
            if(rb && !rb.isKinematic && !rb.IsSleeping())return false;
            owner=client;
            var engine=GetComponent<H4Equipment>();
            if(engine)engine.StopMotor();
            home=transform.position;homeQ=transform.rotation;return true;
        }
        internal bool Secure(Quaternion reference)
        {
            if(frozen || !StillParked || !owner)return false;
            relative=Quaternion.Inverse(reference)*transform.rotation;
            offset=Quaternion.Inverse(reference)*(transform.position-Centre);
            active=drive&&drive.enabled;
            if(drive)drive.enabled=false;
            if(rb)
            {
                kinematic=rb.isKinematic;gravity=rb.useGravity;collision=rb.detectCollisions;
                interpolation=rb.interpolation;rb.interpolation=RigidbodyInterpolation.None;
                rb.isKinematic=true;rb.useGravity=false;
            }
            frozen=true;return true;
        }
        internal void Place(Transform truck, Joint q)
        {
            if(!frozen)return;
            Quaternion frame=truck.rotation*H4Rig.Turn(q);
            Vector3 p=truck.TransformPoint(H4Rig.Point(q))+frame*offset;
            Quaternion rot=frame*relative;
            if(rb){rb.position=p;rb.rotation=rot;}
            transform.SetPositionAndRotation(p,rot);
        }
        internal void Release(bool rollback)
        {
            if(frozen)
            {
                if(rollback)
                {
                    if(rb){rb.position=home;rb.rotation=homeQ;}
                    transform.SetPositionAndRotation(home,homeQ);
                }
                if(rb){rb.isKinematic=kinematic;rb.useGravity=gravity;rb.detectCollisions=collision;rb.interpolation=interpolation;}
                if(drive)drive.enabled=active;
            }
            frozen=false;owner=null;
        }
        void OnDisable(){ if(owner)owner.Cancel(); }
    }
}
