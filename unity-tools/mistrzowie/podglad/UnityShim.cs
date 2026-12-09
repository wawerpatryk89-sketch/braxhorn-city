// A minimal UnityEngine for running the region's generator code outside Unity (unity-tools/mistrzowie/podglad): the maths
// (vectors, quaternions, Mathf) as Unity defines them, the scene objects only as far as the generators record what they place.
using System;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? new Vector2(x / m, y / m) : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator *(float d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public override string ToString() => $"({x:F2}, {y:F2})";
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => new Vector3(0, 0, 0); public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0); public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z); public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode();
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z));
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { var m = n.normalized; return v - m * Dot(v, m); }
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public string ToString(string f) => "(" + x.ToString(f) + ", " + y.ToString(f) + ", " + z.ToString(f) + ")";
        public override string ToString() => ToString("F2");
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        static Quaternion Axis(Vector3 a, float deg) { float r = deg * Mathf.Deg2Rad * .5f, s = MathF.Sin(r); var n = a.normalized; return new Quaternion(n.x * s, n.y * s, n.z * s, MathF.Cos(r)); }
        public static Quaternion AngleAxis(float deg, Vector3 a) => Axis(a, deg);
        // Unity: z, then x, then y (applied to a vector in that order) = Y * X * Z
        public static Quaternion Euler(float x, float y, float z) => Axis(Vector3.up, y) * Axis(Vector3.right, x) * Axis(Vector3.forward, z);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            var z = f.normalized; var x = Vector3.Cross(up, z).normalized; if (x.sqrMagnitude < 1e-8f) x = Vector3.right; var y = Vector3.Cross(z, x);
            float m00 = x.x, m01 = y.x, m02 = z.x, m10 = x.y, m11 = y.y, m12 = z.y, m20 = x.z, m21 = y.z, m22 = z.z, tr = m00 + m11 + m22;
            if (tr > 0) { float s = MathF.Sqrt(tr + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, .25f * s); }
            if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, .25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, .25f * s, (m10 - m01) / s); }
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b);
            if (d < -.99999f) { var ax = Vector3.Cross(Vector3.right, a); if (ax.sqrMagnitude < 1e-6f) ax = Vector3.Cross(Vector3.up, a); return Axis(ax, 180f); }
            var c = Vector3.Cross(a, b); var q = new Quaternion(c.x, c.y, c.z, 1 + d); float m = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }
    }
    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity, Epsilon = float.Epsilon;
        public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Tan(float a) => MathF.Tan(a);
        public static float Asin(float a) => MathF.Asin(a); public static float Acos(float a) => MathF.Acos(a); public static float Atan(float a) => MathF.Atan(a);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Abs(float a) => MathF.Abs(a);
        public static int Abs(int a) => Math.Abs(a); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Exp(float a) => MathF.Exp(a); public static float Log(float a) => MathF.Log(a);
        public static float Min(float a, float b) => MathF.Min(a, b); public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(params float[] a) => a.Min(); public static float Max(params float[] a) => a.Max();
        public static float Sign(float a) => a >= 0 ? 1f : -1f; public static float Floor(float a) => MathF.Floor(a); public static float Ceil(float a) => MathF.Ceiling(a);
        public static float Round(float a) => MathF.Round(a, MidpointRounding.ToEven);
        public static int FloorToInt(float a) => (int)MathF.Floor(a); public static int CeilToInt(float a) => (int)MathF.Ceiling(a); public static int RoundToInt(float a) => (int)MathF.Round(a, MidpointRounding.ToEven);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2f * t * t * t + 3f * t * t; return b * t + a * (1f - t); }
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0f, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - MathF.Abs(t - l); }
        public static float MoveTowards(float c, float t, float d) => MathF.Abs(t - c) <= d ? t : c + MathF.Sign(t - c) * d;
        public static bool Approximately(float a, float b) => MathF.Abs(b - a) < MathF.Max(1e-6f * MathF.Max(MathF.Abs(a), MathF.Abs(b)), 1e-12f);
        public static float GammaToLinearSpace(float v) => MathF.Pow(v, 2.2f); public static float LinearToGammaSpace(float v) => MathF.Pow(v, 1 / 2.2f);
        public static float PerlinNoise(float x, float y) => .5f + .25f * MathF.Sin(x * 1.7f + y * .9f) + .25f * MathF.Sin(x * .63f - y * 1.31f);
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color magenta => new Color(1, 0, 1);
        public static Color operator *(Color c, float d) => new Color(c.r * d, c.g * d, c.b * d, c.a * d);
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public override string ToString() => $"RGBA({r:F3}, {g:F3}, {b:F3}, {a:F3})";
    }
    public struct Bounds
    {
        public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; }
        public Vector3 extents => size * .5f; public Vector3 min => center - extents; public Vector3 max => center + extents;
        public void Encapsulate(Vector3 p) { var a = Vector3.Min(min, p); var b = Vector3.Max(max, p); center = (a + b) * .5f; size = b - a; }
        public void Encapsulate(Bounds o) { Encapsulate(o.min); Encapsulate(o.max); }
    }
    public struct RectInt { public int x, y, width, height; public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } }
    public class Object
    {
        public string name = "";
        public static implicit operator bool(Object o) => o != null;
        public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T o, Transform p, bool w) where T : Object => o;
        public static Object Instantiate(Object o, Transform p, bool w) => o;
    }
    public class Material : Object
    {
        public string slug; public float tile = 1f; public Color color = Color.white, emission = new Color(0, 0, 0); public bool transparent;
        public float roughness = .7f, metallic;
        public Material() { } public Material(Material m) { name = m.name; slug = m.slug; tile = m.tile; color = m.color; emission = m.emission; transparent = m.transparent; }
        public Material(Shader s) { slug = "@shader:" + s.name; transparent = true; }   // 9.12 a game shader of its own (the beach fire's flames)
        public void SetColor(string n, Color c) { if (n == "_Color") color = c; } public void SetFloat(string n, float v) { } public void SetVector(string n, Vector4 v) { }
    }
    public class Shader : Object { public static Shader Find(string n) => new Shader { name = n }; }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class Renderer : Component { public Bounds bounds; }
    public class Collider : Component { }
    public class BoxCollider : Collider { public Vector3 center, size = Vector3.one; }
    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }
    public enum LightRenderMode { Auto, ForcePixel, ForceVertex }
    public class Light : Behaviour { public LightType type; public Color color = Color.white; public float intensity = 1, range = 10; public LightShadows shadows; public LightRenderMode renderMode; }
    public struct LOD { public float screenRelativeTransitionHeight; public Renderer[] renderers; public LOD(float h, Renderer[] r) { screenRelativeTransitionHeight = h; renderers = r; } }
    public class LODGroup : Component { public void SetLODs(LOD[] l) { } }
    public class Transform : Component
    {
        public Transform parent; public readonly List<Transform> children = new List<Transform>();
        public Vector3 position, localScale = Vector3.one; public Quaternion rotation = Quaternion.identity;
        public Vector3 localPosition { get => position; set => position = value; } public Quaternion localRotation { get => rotation; set => rotation = value; }
        public void SetParent(Transform p, bool w = true) { parent = p; p?.children.Add(this); }
    }
    public class GameObject : Object
    {
        public Transform transform; readonly List<Component> comps = new List<Component>();
        public static readonly List<GameObject> Wszystkie = new List<GameObject>();
        public GameObject(string n = "") { name = n; transform = new Transform { name = n }; transform.gameObject = this; Wszystkie.Add(this); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this, name = name }; comps.Add(c); return c; }
        public T GetComponent<T>() where T : Component => comps.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool i = false) where T : Component => comps.OfType<T>().ToArray();
    }
    public static class Debug
    {
        public static void Log(object o) => Console.Error.WriteLine("LOG " + o);
        public static void LogWarning(object o) => Console.Error.WriteLine("WARN " + o);
        public static void LogError(object o) => Console.Error.WriteLine("ERROR " + o);
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string s) => System.Text.Json.JsonSerializer.Deserialize<T>(s, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
    }
}
