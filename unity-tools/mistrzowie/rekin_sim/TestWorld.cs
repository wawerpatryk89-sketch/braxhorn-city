// Test doubles for the scene graph, controls, legacy animation calls and collision API.
// Production shark and blood components run unmodified. The fixture samples swept
// capsules against a configurable seabed and an obstruction, without Unity physics.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UnityEngine
{
    public enum QueryTriggerInteraction { Ignore }
    public struct RaycastHit {public Collider collider; public Vector3 point, normal;}
    public class CharacterController:Collider {public float height=2.25f,radius=.35f;public Vector3 center=new(0,1.125f,0);public bool enabled=true; public Bounds bounds=>new(transform.position+center,new(radius*2,height,radius*2));}
    public class Camera:Behaviour {public static Camera main;}
    public class AnimationState {public float length=1f,time,speed=1,normalizedTime;public WrapMode wrapMode;}
    public enum WrapMode {Loop,Once,ClampForever}
    public enum PlayMode {StopAll}
    public class Animation:Behaviour,System.Collections.IEnumerable
    {
        public Dictionary<string,AnimationState> states=new();
        public List<string> played=new();public System.Collections.IEnumerator GetEnumerator()=>states.Values.GetEnumerator();
        public AnimationState this[string key]=> states.TryGetValue(key,out var a)?a:null;
        public bool IsPlaying(string name)=>played.Count>0 && played[^1]==name;
        public bool Play(string name){played.Add(name);return this[name]!=null;}
        public void CrossFade(string name,float time,PlayMode mode=PlayMode.StopAll){Play(name);}
        public void Stop(string name){}
        public void Stop(){} public void Sample(){}
    }
    public static class Time {public static float timeScale=1f;public static float time,deltaTime=1/30f,unscaledTime;}
    public static class Physics
    {
        public static Func<float,float,float> Floor=(x,z)=>-17;
        public static string FloorName=BraxChampionsRafa.DnoDalekie;
        public static Vector3? Block;
        public static float Radius=.65f;
        static Collider floor, obstruction;
        static Collider Col(ref Collider c,string name){if(c==null)c=new GameObject(name).AddComponent<Collider>(); c.name=name;return c;}
        public static int casts, sweeps;
        public static bool Raycast(Vector3 from,Vector3 dir,out RaycastHit hit,float max,int mask,QueryTriggerInteraction q)
        {
            ++casts;
            float y=Floor(from.x,from.z);
            if (Block is Vector3 b && Math.Abs(from.x-b.x)<=Radius && Math.Abs(from.z-b.z)<=Radius && from.y>=b.y+Radius && b.y+Radius>y){
                hit=new(){collider=Col(ref obstruction,"kadłub"),point=new(from.x,b.y+Radius,from.z),normal=Vector3.up};return true;
            }
            if(dir.y!= -1)throw new Exception("Unexpected angled floor ray");
            hit=new(){collider=Col(ref floor, from.z>=-500*SharkFixture.K && from.x>=0 && from.x<=1200*SharkFixture.K ? BraxChampionsRafa.DnoMiasta : FloorName),point=new(from.x,y,from.z),normal=Vector3.up}; return from.y >= y && from.y-y<=max;
        }
        public static bool CheckSphere(Vector3 c,float r,int mask,QueryTriggerInteraction q)
        {
            ++sweeps;return c.y-r<=Floor(c.x,c.z) || Block is Vector3 b && Vector3.Distance(c,b)<=r+Radius;
        }
        public static bool CheckCapsule(Vector3 a,Vector3 b,float r,int mask,QueryTriggerInteraction q)
        {
            ++sweeps;
            if(Math.Min(a.y,b.y)-r<=Floor(a.x,a.z)) return true;
            if(Block is not Vector3 other)return false;
            Vector3 d=b-a;float t=d.sqrMagnitude==0?0:Math.Clamp(Vector3.Dot(other-a,d)/d.sqrMagnitude,0,1);
            return Vector3.Distance(a+d*t,other)<=r+Radius;
        }
        public static bool CapsuleCast(Vector3 a,Vector3 b,float r,Vector3 dir,float length,int mask,QueryTriggerInteraction q) {
            int samples=Math.Max(1,(int)Math.Ceiling(length/.04f));
            for(int j=0;j<=samples;j++){Vector3 off=dir*(length*j/samples);if(CheckCapsule(a+off,b+off,r,mask,q))return true;}
            return false;
        }
        public static bool SphereCast(Vector3 a,float r,Vector3 dir,out RaycastHit hit,float length,int mask,QueryTriggerInteraction q) {
            hit=default;return CheckCapsule(a,a+dir*length,r,mask,q);
        }
    }
}
public static class BraxChampionsRafa
{
    public const string DnoDalekie="dalekie morze: dno i pływanie (2.12)", DnoMiasta="dno (piasek pod wodą)";
    public static bool JestDnem(string n)=>n==DnoDalekie||n==DnoMiasta;
}
public class BraxCityWorld:UnityEngine.Object {public bool loading;public string area="mistrzowie";}
public class BraxVessel:UnityEngine.Component {}
public class BraxSeat:UnityEngine.Component {public void Leave(){}}
public class BraxChampionsCar:UnityEngine.Component {public void Steer(UnityEngine.Vector2 m){} public void EmergencyExit(){}}
public class BraxChampionsWater:UnityEngine.Component {public bool Busy;public void Cancel(){Busy=false;}}
public class BraxKameraStandard {public const float Pieszo=3.2f;}
public class BraxChampionsGry
{
 public static readonly List<string> Messages=new();
 public static void Pokaz(string t,float czas){Messages.Add(t);}
}
namespace UnityEngine {
 [AttributeUsage(AttributeTargets.Class)] public class DisallowMultipleComponent:Attribute{}
 [AttributeUsage(AttributeTargets.Class)] public class DefaultExecutionOrder:Attribute {public DefaultExecutionOrder(int step){}}
 public struct Rect {public float xMin,xMax,yMin,yMax; public Rect(float x,float y,float w,float h){xMin=x;xMax=x+w;yMin=y;yMax=y+h;}}
}

namespace UnityEngine {
 public struct Color32 { public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;} }
 public class Mesh:Object { public Vector3[] vertices;public Vector2[] uv;public Color32[] colors32;public int[] triangles;public Bounds bounds;public void MarkDynamic(){} }
 public struct TestMatrix
 {
     readonly Transform transform;
     public TestMatrix(Transform transform){this.transform=transform;}
     public Vector3 MultiplyPoint3x4(Vector3 p)=>transform.TransformPoint(p);
 }
 public partial class Transform {public TestMatrix localToWorldMatrix=>new(this); public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(includeInactive);}
 public class SkinnedMeshRenderer:Renderer
 {
     public Mesh sharedMesh;
     public void BakeMesh(Mesh mesh,bool useScale){mesh.vertices=sharedMesh.vertices;}
 }
 public class MeshFilter:Component {public Mesh sharedMesh;}
 public class MeshRenderer:Renderer {public bool enabled,receiveShadows;public Material sharedMaterial;public Rendering.ShadowCastingMode shadowCastingMode;}
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off } }

namespace UnityEngine
{
    public partial struct Vector2
    {
        public static Vector2 right => new(1,0); public static Vector2 up => new(0,1);
    }
    public partial struct Vector3
    {
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float dist) {
            Vector3 delta=b-a; return delta.magnitude<=dist?b:a+delta.normalized*dist;
        }
        public static float Angle(Vector3 a, Vector3 b) => MathF.Acos(Math.Clamp(Dot(a.normalized,b.normalized),-1,1))*180/MathF.PI;
        public static Vector3 RotateTowards(Vector3 current, Vector3 target, float radians, float deltaMagnitude) {
            float angle=Angle(current,target)*MathF.PI/180;
            if(angle<=radians)return target.normalized*current.magnitude;
            Vector3 axis=Cross(current,target).normalized; if(axis.sqrMagnitude < .00001f)axis=up;
            return Quaternion.AngleAxis(radians*180/MathF.PI,axis)*current;
        }
        public void Normalize(){this=normalized;}
    }
    public partial struct Quaternion
    {
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t){
            var q=System.Numerics.Quaternion.Slerp(new(a.x,a.y,a.z,a.w),new(b.x,b.y,b.z,b.w), Math.Clamp(t,0,1));
            return new(q.X,q.Y,q.Z,q.W);
        }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float degrees){
            float dot=Math.Clamp(Math.Abs(a.x*b.x+a.y*b.y+a.z*b.z+a.w*b.w),0,1);
            float angle=2*MathF.Acos(dot)*180/MathF.PI;
            return angle>0?Slerp(a,b,Math.Min(1,degrees/angle)):b;
        }
    }
    public partial class Object
    {
        public static T FindAnyObjectByType<T>() where T:Component=>GameObject.Wszystkie.Select(g=>g.GetComponent<T>()).FirstOrDefault(x=>x!=null);
        public static void Destroy(Object o){}
    }
    public partial class Component
    {
        public T GetComponent<T>() where T:Component => gameObject.GetComponent<T>();
    }
    public partial class Behaviour
    {
        public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy;
    }
    public partial class Transform
    {
        public Vector3 forward => rotation*Vector3.forward;
        public Vector3 right => rotation*Vector3.right;
        public Vector3 up => rotation*Vector3.up;
        public readonly List<Vector3> writes=new(); public void SetPositionAndRotation(Vector3 p, Quaternion q) {writes.Add(p);position=p;rotation=q;}
        public Vector3 TransformPoint(Vector3 p)=>position + rotation * Vector3.Scale(p,localScale);
    }
    public partial class GameObject
    {
        public bool activeSelf=true; public bool activeInHierarchy=>activeSelf;
        public void SetActive(bool active){activeSelf=active;}
    }
}
