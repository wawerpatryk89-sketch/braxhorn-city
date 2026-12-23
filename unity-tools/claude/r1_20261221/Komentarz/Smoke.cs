// Atrapy API do testu przepływu zdarzeń przez komponent. Tylko poza Unity.
using System;using System.IO;using System.Linq;using System.Globalization;using System.Collections.Generic;
namespace UnityEngine {
 public class DisallowMultipleComponent:Attribute{}
 public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
 public class Object{public static implicit operator bool(Object o){return o!=null;}public string name;}
 public class Transform:Object{public Vector3 position,forward;public void SetParent(Transform p,bool w){}}
 public class GameObject:Object{public GameObject(string s){name=s;}public T AddComponent<T>() where T:new(){return new T();}}
 public class MonoBehaviour:Object{public Transform transform=new Transform();public bool isActiveAndEnabled=true;public GameObject gameObject=new GameObject("");public T GetComponent<T>()where T:class{return null;}}
 public struct Vector3{
  public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static Vector3 operator*(Vector3 a,float m){return new Vector3(a.x*m,a.y*m,a.z*m);}
  public static float Dot(Vector3 a,Vector3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
  public float magnitude{get{return (float)Math.Sqrt(Dot(this,this));}}
  public Vector3 normalized{get{return magnitude>0?this*(1f/magnitude):this;}}
 }
 public static class Debug{public static void LogWarning(string s){Console.WriteLine(s);}}
 public class AudioClip:Object{public float length;}
 public class TextAsset:Object{public byte[] bytes;}
 public class AudioSource:MonoBehaviour{public bool playOnAwake,loop,isPlaying;public int priority;public float spatialBlend,dopplerLevel,volume;public AudioClip clip;
 public void Stop(){isPlaying=false;}public void Play(){isPlaying=true;}public void Pause(){Stop();}public void UnPause(){Play();}}
 public static class Time{public static double timeAsDouble;public static float timeScale=1f,deltaTime=1f/30;}
 public static class Mathf{
 public static float InverseLerp(float a,float b,float x){return Math.Max(0,Math.Min(1,(x-a)/(b-a)));}
 public static float Abs(float x){return Math.Abs(x);}
 public static float MoveTowards(float x,float y,float step){return x+Math.Sign(y-x)*Math.Min(step,Abs(y-x));}}
 public static class Resources {
 public static T Load<T>(string k)where T:class{return new TextAsset{bytes=File.ReadAllBytes("R1ProfilTor.bytes")} as T;}
 public static T[] LoadAll<T>(string s)where T:class{
 var dur=File.ReadLines("dur.tsv").Select(v=>v.Split('\t')).ToDictionary(a=>a[0],a=>float.Parse(a[1]));
 return File.ReadLines("wypowiedzi.tsv").Select(v=>v.Split('\t')[0]).Select(k=>new AudioClip{name=k,length=dur[k]} as T).ToArray();}
 }
}
public class BraxZuzelStart:UnityEngine.MonoBehaviour{public int okrazen=4;public float skala=1,startV=-2;public UnityEngine.Vector3 srodek,osA=new UnityEngine.Vector3(0,0,1),osB=new UnityEngine.Vector3(1,0,0);}
public class BraxVessel:UnityEngine.MonoBehaviour{public bool zuzel=true;public int zuzelNumer;public float rozstaw,rKola,Speed;public BraxSilnikZuzel silnikZuzel;}
public class BraxSport{public static UnityEngine.MonoBehaviour Gracz=new UnityEngine.MonoBehaviour();}
public class BraxSilnikZuzel:UnityEngine.MonoBehaviour{public float glosnosc=.9f;}
public class BraxZuzelBieg:UnityEngine.MonoBehaviour{public static BraxZuzelBieg Bieg;public BraxVessel Motor;public bool TasmaWGorze;public enum Faza{Przerwany,Zielone,Jazda}public Faza Stan;}
class Check{
 static void Main(){
 CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
 var r=new R1Transmisja{tor=new BraxZuzelStart()};
 if(r.NowyBieg())throw new Exception("brak obsady");
 var keys=new List<string>();r.Kwestia+=k=>keys.Add(k);
 int[] num={1,5,9,16};
 for(int i=0;i<4;i++){r.motory[i]=new BraxVessel{zuzelNumer=num[i]};r.czubkiOpon[i]=new UnityEngine.Transform();}
 if(!r.NowyBieg())throw new Exception("brak startu");
 var tick=typeof(R1Transmisja).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 var q=File.ReadLines("tip.tsv").Select(v=>Array.ConvertAll(v.Split('\t'),float.Parse)).ToArray();
 for(int f=0;f<2880;f++){
   UnityEngine.Time.timeAsDouble=f/30.0;
   var p=q[Math.Max(0,f-570)];
   for(int i=0;i<4;i++)r.czubkiOpon[i].position=new UnityEngine.Vector3(p[i*2],0,-p[i*2+1]);
   if(f==621)r.Uwaga();
   if(f==649)r.TasmaWGore();
   tick.Invoke(r,null);
 }
 var expected=File.ReadAllLines("race.tsv").Select(x=>x.Split('\t')[1]).ToArray();
 Console.WriteLine(string.Join(" ",keys));
 if(!keys.SequenceEqual(expected))throw new Exception("inna kolejność zdarzeń niż w filmie");
 if(R1Transmisja.Aktywna || r.motory.Any(m=>Math.Abs(m.silnikZuzel.glosnosc-.9f)>.0001))throw new Exception("brak resetu");
 Console.WriteLine("OK | 38 kwestii. Test przepływu C# na atrapach Unity.");
 }
}
