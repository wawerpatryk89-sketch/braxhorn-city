// Atrapy API do testu przepływu zdarzeń przez komponent. Tylko poza Unity.
using System;using System.IO;using System.Linq;using System.Globalization;using System.Collections.Generic;
namespace UnityEngine {
 public class HeaderAttribute:Attribute{public HeaderAttribute(string a){}}
 public class Material:Object{public void EnableKeyword(string s){}public void SetColor(int key,Color c){}}
 public class Shader{public static int PropertyToID(string s){return 0;}}
 public struct Color{public Color(float r,float g,float b){maxColorComponent=Math.Max(r,Math.Max(g,b));} public float maxColorComponent;public static Color black=new Color(0,0,0); public static Color operator *(Color a,float b){return a;}}
 public enum FindObjectsInactive{Exclude}
 public enum FindObjectsSortMode{None}
 public class DisallowMultipleComponent:Attribute{}
 public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
 public class Object{public static implicit operator bool(Object o){return o!=null;}public string name;}
 public class Transform:Object{public Vector3 localPosition,position,forward;public void SetParent(Transform p,bool w){}}
 public class GameObject:Object{public GameObject(string s){name=s;}public T AddComponent<T>() where T:new(){return new T();}}
 public class MonoBehaviour:Object{public static BraxVessel[] lista;public static T[] FindObjectsByType<T>(FindObjectsInactive x,FindObjectsSortMode y){return lista.Cast<T>().ToArray();}public Transform transform=new Transform();public bool isActiveAndEnabled=true;public GameObject gameObject=new GameObject("");public T GetComponent<T>()where T:class{return null;}}
 public struct Vector3{ public static Vector3 right=new Vector3(1,0,0),forward=new Vector3(0,0,1),up=new Vector3(0,1,0);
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
 public static class Time{public static double timeAsDouble;public static float time,unscaledTime,timeScale=1f,deltaTime=1f/30;}
 public static class Mathf{ public static float Repeat(float x,float y){return x%y;}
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
public class BraxVessel:UnityEngine.MonoBehaviour{public bool zuzel=true;public int zuzelNumer;public float rozstaw,rKola,Speed;public BraxSilnikZuzel silnikZuzel;}
public class BraxSport{public static UnityEngine.MonoBehaviour Gracz=new UnityEngine.MonoBehaviour();}
public class BraxSilnikZuzel:UnityEngine.MonoBehaviour{public float glosnosc=.9f;}
public class BraxZuzelBieg:UnityEngine.MonoBehaviour{public static BraxZuzelBieg Bieg;public BraxVessel Motor;public bool TasmaWGorze;public enum Faza{Brak,Dojazd,PodTasma,Przerwany,Zielone,Jazda}public Faza Stan; public bool Zielone,Czerwone,Zolte;public int Wykluczony=-1;public static void Podlacz(BraxZuzelStart s){}}
namespace TestTrigger{
using UnityEngine;
class Test {
 static void Main() {
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  var tor=new BraxZuzelStart{startV=-2f};
  var mot=new[]{1,5,9,16}.Select((n,i)=>new BraxVessel{zuzelNumer=n,transform=new Transform{position=new Vector3(-38-3*i,0,-2.5f),forward=Vector3.forward}}).ToArray();
  var b=BraxZuzelBieg.Bieg=new BraxZuzelBieg{Motor=mot[0],Stan=BraxZuzelBieg.Faza.Dojazd};
  var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
  var tick=typeof(BraxZuzelStart).GetMethod("Update",flags);
  Action<bool,string> check=(expected,txt)=>{Time.timeAsDouble=++Time.time;tick.Invoke(tor,null);if(R1Transmisja.Aktywna!=expected)throw new Exception(txt);Console.WriteLine("OK "+txt);};
  MonoBehaviour.lista=mot.Take(1).ToArray();check(false,"solo");
  MonoBehaviour.lista=mot.Take(3).ToArray();check(false,"brakuje czwartego");
  MonoBehaviour.lista=mot;mot[3].transform.position=new Vector3(47,0,-2.5f);check(false,"poza torem");
  mot[3].transform.position=new Vector3(-47,0,-2.5f);mot[3].transform.forward=Vector3.right;check(false,"zly kierunek");
  mot[3].transform.forward=Vector3.forward; MonoBehaviour.lista=mot.Concat(mot.Take(1)).ToArray();check(false,"duplikat numeru");
  MonoBehaviour.lista=mot;check(true,"czterech na starcie");var host=R1Transmisja.Biezaca;check(true,"ciaglosc");
  if(host!=R1Transmisja.Biezaca)throw new Exception("host"); b.Stan=BraxZuzelBieg.Faza.Brak;check(false,"zejscie ze startu");
  b.Stan=BraxZuzelBieg.Faza.PodTasma;check(true,"ponowne podejscie");
  typeof(BraxZuzelStart).GetMethod("OnDisable",flags).Invoke(tor,null);
  if(R1Transmisja.Aktywna)throw new Exception("wylaczenie");Console.WriteLine("OK wylaczenie toru");
 }
}
}