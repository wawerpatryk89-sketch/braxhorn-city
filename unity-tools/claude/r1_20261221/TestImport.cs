// Test odczytu przez rzeczywisty BraxR1Remont. Atrapy poniżej nie symulują fizyki ani renderowania.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static implicit operator bool(Object obj) { return obj != null; }
        public static void DestroyImmediate(GameObject o) { o.transform.SetParent(null, false); }
    }
    public struct Color
    {
        public Color(float r, float g, float b, float a = 1) { }
        public static Color operator *(Color c, float f) { return c; }
    }
    public struct Vector2 { public Vector2(float a, float b) { } }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float a, float b, float c) { x=a;y=b;z=c; }
        public static Vector3 operator *(Vector3 v,float s) { return new Vector3(v.x*s,v.y*s,v.z*s); }
        public static Vector3 operator /(Vector3 v,float s) { return v*(1f/s); }
        public static Vector3 Scale(Vector3 v, Vector3 s) { return new Vector3(v.x*s.x,v.y*s.y,v.z*s.z); }
    }
    public struct Quaternion { public Quaternion(float a,float b,float c,float d) { } }
    public struct Bounds { public Vector3 center, size; }
    public static class Mathf
    {
        public static float Max(float a,float b) { return Math.Max(a,b); }
        public static float Abs(float a) { return Math.Abs(a); }
        public static float Clamp(float a,float lo,float hi) { return Math.Max(lo,Math.Min(hi,a)); }
    }
    public class Texture2D : Object { }
    public class Material : Object
    {
        public void EnableKeyword(string key) { }
        public void SetColor(string key,Color c) { }
        public void SetFloat(string key,float v) { }
    }
    public class Mesh : Object
    {
        public Vector3[] vertices,normals;
        public Vector2[] uv,uv2;
        public int subMeshCount;
        public Bounds bounds;
        public void SetTriangles(int[] ix,int n,bool recalc)
        {
            if (n>=subMeshCount || ix.Any(i=>i<0||i>=vertices.Length)) throw new Exception("Indeksy");
        }
        public void RecalculateBounds()
        {
            bounds.size=new Vector3(vertices.Max(v=>v.x)-vertices.Min(v=>v.x),
                                    vertices.Max(v=>v.y)-vertices.Min(v=>v.y),
                                    vertices.Max(v=>v.z)-vertices.Min(v=>v.z));
        }
        public void RecalculateTangents() { }
    }
    public class Component : Object { public Transform transform; }
    public class GameObject : Object
    {
        public Transform transform;
        public List<Component> components = new List<Component>();
        public GameObject(string n) { name=n; transform=new Transform { name=n, gameObject=this }; }
        public T AddComponent<T>() where T:Component,new()
        {
            var v=new T { transform=transform };components.Add(v);return v;
        }
    }
    public class Transform : Object
    {
        public GameObject gameObject;
        public Transform parent;
        public Vector3 localPosition,localScale;
        public Quaternion localRotation;
        public List<Transform> children=new List<Transform>();
        public int childCount { get { return children.Count; } }
        public void SetParent(Transform t,bool world)
        {
            if(parent)parent.children.Remove(this);
            parent=t;if(parent)parent.children.Add(this);
        }
        public Vector3 InverseTransformPoint(Vector3 v) { return v; }
        public Vector3 TransformPoint(Vector3 v) { return v; }
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Component { public Material[] sharedMaterials; }
    public class MeshCollider : Component { public Mesh sharedMesh; }
    public class BoxCollider : Component { public Vector3 center,size; }
    public enum LightType { Point }
    public enum LightShadows { None }
    public enum LightRenderMode { ForceVertex }
    public class Light : Component
    {
        public Color color; public float intensity,range;
        public LightType type; public LightShadows shadows; public LightRenderMode renderMode;
    }
    public static class Debug
    {
        public static void Log(string s) { Console.WriteLine(s); }
        public static void LogWarning(string s) { Console.WriteLine("Test braku danych: "+s); }
    }
}
namespace UnityEditor
{
    public static class AssetDatabase
    {
        public static bool active;
        public static T LoadAssetAtPath<T>(string p) where T:class,new() { return File.Exists(p)?new T():null; }
        public static bool Contains(Mesh m) { return !active && m!=null; }
        public static void StartAssetEditing() { if(active)throw new Exception();active=true; }
        public static void StopAssetEditing() { active=false; }
    }
    public static class EditorUtility { public static void SetDirty(Material m) { } }
}
class BraxRegion { internal const string Out="Generated"; }
class BraxBydgoszcz { internal static void Folder(string n) { } }
class BraxClaudeOsiedle { internal const float K=2.33f/1.80f; }
class BraxR1DrzwiLokalu : Component { public float kat,metr; public Vector3 srodek; }
class BraxZapisAssetu { public static void Utworz(Mesh m, string p) { } }
class BraxCityMaterials
{
    public static Material Textured(string s,Texture2D t,Texture2D n,Texture2D a) { return new Material(); }
    public static Material Surface(string s,Color c,float r,float m) { return new Material(); }
}
class TestImport
{
    static void Check(bool cond,string opis) { if(!cond)throw new Exception(opis); }
    static int Main()
    {
        var root=new GameObject("Świat").transform;
        var grupy=new Dictionary<string, Transform>();
        var maty=new Dictionary<string, Material>();
        foreach(var n in "pierzeja_ogrodki pierzeja_pn_sr5 pierzeja_pn_sr7 dluga72 dluga76 bar_34b o56 o11 w32a w34a k242 pierzeja_z1 o97 stadion_tasma".Split(' '))
        {
            var g=new GameObject(n).transform;
            g.SetParent(root,false);grupy.Add(n,g);
        }
        var ids="rynek osiedle pawilon piwnice brzegi zaulek jurasza pasaz start".Split(' ');
        int[] counts={509,164,172,26,2,91,617,1646,124};
        for(int i=0;i<ids.Length;i++)
            Check(BraxR1Remont.Dodaj(ids[i],root,"Gen",grupy,maty)==counts[i],ids[i]);
        bool brakKas = false;
        try { BraxR1Remont.SprawdzKomplet(); } catch (InvalidDataException) { brakKas = true; }
        Check(brakKas, "nie wolno zaakceptować 9/10");
        Check(BraxR1Remont.Kasy(root),"kasy");
        BraxR1Remont.SprawdzKomplet();
        Check(grupy.Values.All(t=>t.parent==null),"pozostała stara geometria");
        var tape=root.children.Single(t=>t.name=="stadion_tasma");
        Check(tape.childCount==1 && tape.children[0].gameObject.components.All(c=>!(c is MeshCollider)),"taśma");
        var all=root.children.SelectMany(t=>t.children).SelectMany(t=>t.gameObject.components).ToList();
        Check(all.OfType<Light>().Count()==63,"lampy");
        Check(all.OfType<BraxR1DrzwiLokalu>().Count()==19,"drzwi");
        Check(!UnityEditor.AssetDatabase.active,"niezakończony zapis");
        // Katalog roboczy testu jest oddzielny. Symulacja przerwania w połowie pliku.
        string p="Assets/Source/Prywatne/Miasto/r1_studio/start.bytes";
        byte[] buf=File.ReadAllBytes(p);
        var drugi=new GameObject("Test").transform;
        var stara=new GameObject("stadion_tasma").transform;
        stara.SetParent(drugi,false); grupy["stadion_tasma"]=stara;
        string saved=Directory.GetCurrentDirectory();
        string test=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(test,Path.GetDirectoryName(p)));
        try
        {
            Directory.SetCurrentDirectory(test);
            Check(BraxR1Remont.Dodaj("start",drugi,"Test",grupy,maty)==0 && drugi.childCount==1,"brak");
            using(var f=new FileStream(p,FileMode.CreateNew)) f.Write(buf,0,buf.Length/2);
            bool blad=false;
            try { BraxR1Remont.Dodaj("start",drugi,"Test",grupy,maty); }
            catch(IOException) { blad=true; }
            catch(InvalidDataException) { blad=true; }
            Check(blad && drugi.childCount==1 && stara.parent==drugi && !UnityEditor.AssetDatabase.active,"awaryjny powrót");
        }
        finally
        {
            Directory.SetCurrentDirectory(saved);
            Directory.Delete(test,true);
        }
        Console.WriteLine("OK 4283 obiekty, 14 podmian, 63 oprawy, 19 drzwi, niezależna taśma, brak i przerwane dane");
        return 0;
    }
}
