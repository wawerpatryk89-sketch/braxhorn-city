// Runs the actual BraxObozGlosy and BraxObozRozmowy outside Unity. Only engine
// objects/audio devices and the League's actor lookup are substituted. This is
// a scheduler/lifecycle check, not proof of Unity audio or lip-sync quality.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static implicit operator bool(Object value) => value != null;
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponentInChildren<T>(bool inactive) where T : Component => gameObject.GetComponentInChildren<T>(inactive);
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class MonoBehaviour : Component { public bool enabled = true; }
    public class GameObject : Object
    {
        public Transform transform;
        public bool activeInHierarchy = true;
        readonly List<Component> components = new List<Component>();
        public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; }
        public T AddComponent<T>() where T : Component, new()
        { var c = new T { gameObject = this }; components.Add(c); return c; }
        public T GetComponent<T>() where T : Component => components.OfType<T>().FirstOrDefault();
        public T GetComponentInChildren<T>(bool inactive) where T : Component => GetComponent<T>() ??
            transform.children.Select(t => t.gameObject.GetComponentInChildren<T>(inactive)).FirstOrDefault(t => t != null);
    }
    public partial class Transform : Component
    {
        public Vector3 position, localPosition;
        public Transform parent;
        public readonly List<Transform> children = new List<Transform>();
        public void SetParent(Transform p, bool preserve) { parent = p; p.children.Add(this); }
        public Transform Find(string name) => children.FirstOrDefault(t => t.gameObject.name == name);
    }
    public partial struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new Vector3(0, 1, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
    }
    public enum AudioRolloffMode { Linear }
    public sealed class AudioClip : Object { public float length; }
    public sealed class AudioSource : Component
    {
        public static readonly List<AudioSource> sources = new List<AudioSource>();
        public static readonly List<string> starts = new List<string>();
        public static int maximumConcurrent;
        public AudioClip clip;
        public bool playOnAwake, isPlaying;
        public float spatialBlend, minDistance, maxDistance, volume;
        public AudioRolloffMode rolloffMode;
        float remaining;
        bool paused;
        public void Play()
        {
            remaining = clip.length; isPlaying = true; paused = false;
            if (!sources.Contains(this)) sources.Add(this);
            starts.Add(transform.parent.gameObject.name + ":" + clip.name);
            maximumConcurrent = Math.Max(maximumConcurrent, sources.Count(s => s.isPlaying));
        }
        public void Stop() { isPlaying = paused = false; remaining = 0; }
        public void Pause() { paused = isPlaying; isPlaying = false; }
        public void UnPause() { isPlaying = paused && remaining > 0; paused = false; }
        public static void Advance(float dt)
        {
            foreach (var s in sources)
                if (s.isPlaying) { s.remaining -= dt; if (s.remaining <= 0) s.isPlaying = false; }
        }
        public static void Clear() { sources.Clear(); starts.Clear(); maximumConcurrent = 0; }
    }
    public static class Time { public static float deltaTime, time, timeSinceLevelLoad; }
    public static partial class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float a, float lo, float hi) => Math.Clamp(a, lo, hi);
    }
    public static partial class Debug
    {
        public static readonly List<string> warnings = new List<string>();
        public static void Log(string message) { }
        public static void LogWarning(string message, Object context) => warnings.Add(message);
    }
}
public sealed partial class BraxGymPlayer : MonoBehaviour { public bool ready = true, Paused; }
public sealed partial class BraxObozTwarzRuch : MonoBehaviour { public AudioSource glos; public void Mow(float seconds) { } }
public sealed partial class BraxObozLiga : MonoBehaviour
{
    public Transform[] actors;
    public Transform Aktor(int index) => actors[index];
}
public sealed class BraxObozZawodnik : MonoBehaviour { public const float K = 1.294f; public bool Gotowy = true; }
public static class BraxEkranStartowy { public static bool Czeka; }
public sealed partial class BraxObozWalka : MonoBehaviour { public static bool Trwa; }
public static partial class BraxObozPlan
{
    public static int Dzien = 1;
    public static BraxLigaTabela Liga = new BraxLigaTabela();
}
public sealed partial class BraxLigaTabela
{
    public static readonly string[] Id = { "BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOKSER", "PITBULL", "DEMON" };
    public static readonly string[] Imiona = { "BRAX", "NYXA", "VEXA", "KROV", "MIŚ", "NINA", "DANNY", "BOKSER", "PITBULL", "AZRAK" };
    public int zawodnik;
    public int N => Id.Length;
}
static partial class DialogueSimulation
{
    sealed class Context
    {
        public BraxObozRozmowy conversation;
        public BraxObozLiga league;
        public BraxGymPlayer player;
        public Transform trainer;
        public BraxObozGlosy voices;
    }
    static string root;
    static int checks;
    static void Test(bool ok, string label) { checks++; if (!ok) throw new Exception(label); }
    static void Call(object obj, string method) => obj.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj, null);
    static Context Create(bool recordings = true)
    {
        AudioSource.Clear(); Debug.warnings.Clear(); BraxObozWalka.Trwa = false;
        var c = new Context {
            conversation = new GameObject("Rozmowy").AddComponent<BraxObozRozmowy>(),
            player = new GameObject("Gracz").AddComponent<BraxGymPlayer>(),
            league = new GameObject("Liga").AddComponent<BraxObozLiga>(),
            trainer = new GameObject("TRENER").transform,
            voices = new GameObject("Glosy").AddComponent<BraxObozGlosy>() };
        c.league.actors = BraxLigaTabela.Id.Select(id => new GameObject(id).transform).ToArray();
        if (recordings)
        {
            c.voices.postacie = new[] { "TRENER", "BRAX", "NYXA" }.Select(bank => {
                using var j = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "unity-city/Assets/Oboz/Glosy", bank, "spis.json")));
                var text = j.RootElement.GetProperty("pozycje").EnumerateArray().Select(p => p.GetProperty("tekst").GetString()).ToArray();
                return new BraxObozGlosy.Postac { kto = bank, teksty = text,
                    klipy = text.Select((t, i) => new AudioClip { name = bank + "|" + t, length = .3f + (i % 3) * .1f }).ToArray() };
            }).ToArray();
        }
        Call(c.voices, "Awake");
        c.conversation.RozpocznijZbiorke(c.trainer, c.league, c.player);
        return c;
    }
    static void Tick(Context c, int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        { Time.deltaTime = .05f; AudioSource.Advance(Time.deltaTime); Call(c.conversation, "Update"); }
    }
    static void Drain(Context c)
    {
        int i = 0; while (c.conversation.Trwa && i++ < 2400) Tick(c);
        Test(!c.conversation.Trwa, "queue completes within bound"); Tick(c);
    }
    static void Main(string[] args)
    {
        root = args[0];
        var c = Create();
        Test(c.conversation.NagraniaDostepne && c.conversation.BrakujaceNagrania == 0, "real catalogue coverage");
        for (int i = 0; i < BraxLigaTabela.Id.Length; i++) c.conversation.Przydzial(i, "BIEŻNIA");
        Test(AudioSource.starts.Count == 0 && c.conversation.Trwa, "all assignments queue before first playback");
        Drain(c);
        Test(AudioSource.starts.Count == 1+2*BraxLigaTabela.Id.Length, "intro and each of ten instruction/reply pairs");
        for (int i = 0; i < BraxLigaTabela.Id.Length; i++)
        {
            Test(AudioSource.starts[2 * i + 1].StartsWith("TRENER:TRENER|"), "trainer precedes athlete " + i);
            Test(AudioSource.starts[2 * i + 2].StartsWith(BraxLigaTabela.Id[i] + ":"), "reply uses requested visible actor " + i);
        }
        Test(AudioSource.maximumConcurrent == 1, "no overlapping speech");
        Test(c.conversation.Napis == "" && !c.conversation.OdprawaTrwa, "briefing clears after final reply");

        c = Create(); c.conversation.Pobudka(c.trainer, c.league, c.player); Drain(c);
        Test(AudioSource.starts.Count == 2, "wake-up plays two real recordings");
        Test(AudioSource.starts[0].Contains("ZBIÓRKA!"), "coach wake-up is voiced");
        int beforeFire = AudioSource.starts.Count;
        c.conversation.PrzyOgnisku();
        var fireSpeakers = new HashSet<int>(); int fireFrames = 0;
        while(c.conversation.Trwa && fireFrames++ < 2400)
        { Tick(c); if(c.conversation.MowiZawodnik >= 0)fireSpeakers.Add(c.conversation.MowiZawodnik); }
        Test(!c.conversation.Trwa && fireSpeakers.Count == 10, "all ten distinct personalities speak at campfire");
        Test(AudioSource.starts.Count - beforeFire == 3, "campfire voices only the three existing coach recordings");
        Test(AudioSource.maximumConcurrent == 1, "campfire has no overlapping voice");

        c = Create(); Tick(c); c.player.Paused = true; Tick(c, 80);
        Test(AudioSource.starts.Count == 1 && c.conversation.Trwa, "pause freezes dialogue progression");
        Test(AudioSource.sources.All(s => !s.isPlaying), "pause silences current source");
        c.player.Paused = false; Tick(c); Test(AudioSource.starts.Count == 1, "resume does not restart clip"); Drain(c);

        c = Create(false); c.conversation.Przydzial(2, "TARCZE"); Drain(c);
        Test(!c.conversation.NagraniaDostepne && c.conversation.BrakujaceNagrania > 0, "missing recordings explicitly reported");
        Test(AudioSource.starts.Count == 0, "missing recording never claimed as playback");
        Test(Debug.warnings.Count == c.conversation.BrakujaceNagrania, "one warning per absent recording");

        c = Create(); Drain(c);
        Test(c.conversation.Rozmowa(0, 1), "nearby free pair begins exchange");
        Test(!c.conversation.Rozmowa(2, 3), "second pair cannot interrupt exchange");
        Tick(c); c.league.actors[1].position = new Vector3(20, 0, 0); Tick(c);
        Test(!c.conversation.Trwa, "separated speakers cancel conversation");
        c.league.actors[1].position = new Vector3();
        Test(!c.conversation.Rozmowa(0, 1), "conversation cooldown survives cancellation");

        c = Create(); c.conversation.Przydzial(3, "WORKI"); Tick(c);
        c.conversation.Przerwij(); Test(!c.conversation.Trwa && AudioSource.sources.All(s => !s.isPlaying), "cancel stops voice and pending replies");
        c.conversation.RozpocznijZbiorke(c.trainer, c.league, c.player); c.conversation.Przydzial(3, "WORKI");
        c.league.actors[3].gameObject.activeInHierarchy = false; Drain(c);
        Test(AudioSource.starts.All(s => !s.StartsWith("KROV:")), "hidden actor does not speak from stale position");

        c = Create(); Call(c.voices, "OnDestroy");
        Test(!BraxObozGlosy.MaNagranie("BRAX", "ZROZUMIAŁEM!"), "scene destruction clears static voice bank");
        CharacterChecks();
        Console.WriteLine("DIALOGUE_SIMULATION PASS checks=" + checks);
    }
}
