// Compile with DialogueSimulation.cs and the real trainer/conversation sources.
// These tests exercise orchestration against controlled external plan/League APIs;
// they do not simulate Unity navigation, animation quality or physical contacts.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace UnityEngine
{
    public partial class Transform
    {
        public Quaternion rotation;
        public Vector3 forward => Vector3.forward;
        public Vector3 right => new Vector3(1, 0, 0);
        public Vector3 eulerAngles;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
    }
    public partial struct Vector3
    {
        public static Vector3 zero => new Vector3();
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a) => a * -1;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float step) => b;
    }
    public struct Quaternion
    {
        public static Quaternion LookRotation(Vector3 direction) => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => new Quaternion();
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float step) => b;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct RaycastHit { public Vector3 point; }
    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public static bool Raycast(Vector3 p, Vector3 dir, out RaycastHit hit, float length, int mask, QueryTriggerInteraction mode)
        { hit = new RaycastHit { point = new Vector3(p.x, 0, p.z) }; return true; }
        public static bool CheckCapsule(Vector3 a, Vector3 b, float radius, int mask, QueryTriggerInteraction mode) => false;
    }
    public partial class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static int Clamp(int a, int lo, int hi) => Math.Clamp(a, lo, hi);
        public static float Clamp01(float a) => Math.Clamp(a, 0, 1);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
    }
    public enum WrapMode { Once, Loop }
    public enum PlayMode { StopAll }
    public sealed class AnimationState { public WrapMode wrapMode; public float speed = 1, time, length = .6f; }
    public sealed class Animation : Component, IEnumerable<AnimationState>
    {
        readonly Dictionary<string, AnimationState> states = new Dictionary<string, AnimationState>();
        public string playing;
        public Animation() { foreach (var key in new[] { "Idle", "Talk", "Talk2", "Point", "Point2", "Shout", "Wave", "Wave2", "Walk" }) states[key] = new AnimationState(); }
        public AnimationState this[string key] => states.TryGetValue(key, out var state) ? state : null;
        public void CrossFade(string key, float seconds, PlayMode mode) { playing = key; }
        public IEnumerator<AnimationState> GetEnumerator() => states.Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
    public sealed class Camera : Component
    {
        public static Camera main;
        public Vector3 WorldToViewportPoint(Vector3 p) => new Vector3(.5f, .5f, 10);
    }
    public static partial class Debug
    {
        public static void LogWarning(string text) => warnings.Add(text);
        public static void LogError(string text, Object context) => throw new Exception(text);
    }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; } }
    public enum TextAnchor { MiddleCenter }
    public enum EventType { Repaint }
    public sealed class Event { public static Event current = new Event(); public EventType type; }
    public static class Screen { public static float width = 1000, height = 700; }
    public static class GUI { public static int depth; }
}
public static class BraxGui
{
    public static readonly object Panel = new object(), SzkloMocne = new object(), Akcent = new object(), Biel = new object();
    public static Rect BezpiecznyProstokat() => new Rect(0, 0, 1000, 700);
    public static object Styl(int size, bool bold, TextAnchor anchor, bool wrap) => new object();
    public static float Wysokosc(string text, object style, float width) => 30;
    public static void Zaokraglony(Rect r, float radius, object color) { }
    public static void Napis(Rect r, string text, object style, object color) { }
}
public sealed partial class BraxGymPlayer
{
    public Camera view;
    public void TravelTo(Vector3 p, float angle) { transform.position = p; }
}
public sealed partial class BraxObozTwarzRuch { public static BraxObozTwarzRuch Znajdz(string id) => null; }
public sealed partial class BraxObozLiga
{
    public int meetings, releases, distributions, stops;
    public bool ZbiorkaTrwa;
    public bool Zbiorka(Transform trainer) { meetings++; ZbiorkaTrwa = true; return true; }
    public void ZakonczZbiorke() { ZbiorkaTrwa = false; releases++; }
    public void RozdzielGrupe() { distributions++; }
    public void ZatrzymajZajecia() { stops++; }
    public string Przydzial(int i) => BraxObozPlan.DzienTurniejowy ? "TURNIEJ" : "BIEŻNIA, WORKI, TARCZE";
}
public sealed class BraxObozMiejsceWalki : MonoBehaviour { public float polowa = 4; public Vector2 obszar = new Vector2(4, 4); public string nazwa = "RING"; }
public sealed class BraxObozNyxa : MonoBehaviour
{
    public bool Gotowa = true;
    public BraxObozMiejsceWalki dom;
    public void Stoj() { }
    public bool Postaw(Vector3 p, Vector3 look) { transform.position = p; return true; }
    public bool Idz(Vector3 p, Vector3 look, bool shadow = false) => true;
}
public sealed class BraxWorek : MonoBehaviour { public static event Action<BraxWorek, bool> TrafionyPrzezGracza; }
public static class BraxMinigra
{
    public enum Rodzaj { Tarcze, Other }
    public static bool Trwa, SeriaTrwa, TrasaTrwa;
    public static event Action<Rodzaj, string> Rozpoczeta;
    public static event Action<int, int, bool> Cios;
    public static event Action<float> Zakonczona;
}
public sealed partial class BraxObozWalka
{
    public enum Rodzaj { Trening, Sparing, Turniej }
    public bool Aktywna;
    public BraxObozLiga liga;
    public Vector3 SrodekPary;
    public float DystansSedziego(Vector3 point) => 3;
    public static event Action<Rodzaj, int> Koniec;
    public static event Action<BraxObozMiejsceWalki, Rodzaj> Startuje;
}
public static class BraxObozPrzyciski { public static bool Wczytuje; public const float NyxaMaksCzekania = 40; }
public static class BraxStatystyki { public static bool MaEnergie() => true; }
public static class BraxObozWyscig { public static bool Trwa; }
public static class BraxObozBieznia { public static bool Trwa; }
public static class BraxObozCwiczenie { public static bool Trwa; }
public static class BraxObozWahadlo { public static bool Trwa; }
public static partial class BraxObozPlan
{
    public static int Oboz = 1, SparingiDzis;
    public static bool ZadaniaDniaWykonane, WerdyktyCzekaja;
    public static bool DzienTurniejowy => Dzien >= 6;
    public static bool DzisWalki => DzienTurniejowy&&!WerdyktyCzekaja;
    public static string NazwaDnia => "PLAN DNIA";
    public static string NastepnaWalka => "ARENA · NASTĘPNA WALKA";
    public static int WymaganeSparingi => DzienTurniejowy ? 0 : Dzien == 3 || Dzien == 4 ? 2 : 1;
    public static bool MoznaSparowac => ZadaniaDniaWykonane && SparingiDzis < WymaganeSparingi;
    public static string Podpis(string text) => text.Replace("BRAX", BraxLigaTabela.Imiona[Liga.zawodnik]).Replace("NYXA", BraxLigaTabela.Imiona[Liga.partner]);
}
public sealed partial class BraxLigaTabela { public int partner = 1; public int N => Id.Length; }

static class TrainerSimulation
{
    static int checks;
    static void Test(bool ok, string label) { checks++; if (!ok) throw new Exception(label); }
    static object Read(object obj, string key) => obj.GetType().GetField(key, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    static void Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj, args);
    static object CallResult(object obj,string method)=>obj.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
    static BraxObozTrener trainer;
    static BraxObozLiga league;
    static BraxGymPlayer player;
    static void Tick(int count = 1)
    {
        for (int i = 0; i < count; i++)
        {
            Time.deltaTime = .05f; Time.time += .05f; Time.timeSinceLevelLoad = Time.time;
            AudioSource.Advance(.05f);
            Call(trainer, "Update");
            Call(trainer.rozmowy, "Update");
        }
    }
    static void Main(string[] args)
    {
        AudioSource.Clear(); Debug.warnings.Clear();
        var voices = new GameObject("Voices").AddComponent<BraxObozGlosy>();
        voices.postacie = new[] { "TRENER", "BRAX", "NYXA" }.Select(bank => {
            using var j = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[0], "unity-city/Assets/Oboz/Glosy", bank, "spis.json")));
            var lines = j.RootElement.GetProperty("pozycje").EnumerateArray().Select(p => p.GetProperty("tekst").GetString()).ToArray();
            return new BraxObozGlosy.Postac { kto = bank, teksty = lines,
                klipy = lines.Select(t => new AudioClip { name = bank + "|" + t, length = .5f }).ToArray() };
        }).ToArray(); Call(voices, "Awake");
        player = new GameObject("BRAX").AddComponent<BraxGymPlayer>();
        player.gameObject.AddComponent<BraxObozZawodnik>();
        var nyxa = new GameObject("NYXA").AddComponent<BraxObozNyxa>();
        league = new GameObject("Liga").AddComponent<BraxObozLiga>();
        league.actors = BraxLigaTabela.Id.Select(id => new GameObject(id).transform).ToArray();
        var fight = new GameObject("Fight").AddComponent<BraxObozWalka>(); fight.liga = league;
        trainer = new GameObject("TRENER").AddComponent<BraxObozTrener>();
        trainer.gracz = player; trainer.walka = fight; trainer.nyxa = nyxa;
        trainer.klipy = trainer.gameObject.AddComponent<Animation>();
        Call(trainer, "Start"); Test(league.meetings == 0, "Start waits for participants");
        player.ready = false; Tick(); Test(league.meetings == 0, "not ready cannot start assembly");
        player.ready = true; Tick(); Test(league.meetings == 1 && trainer.rozmowy.Trwa, "ready starts one group assembly");
        Tick(120); Test(league.distributions == 0, "group does not disperse after fixed six-second timer");
        player.Paused = true; Tick(200);
        Test(league.distributions == 0 && trainer.klipy.All(a => a.speed == 0), "pause preserves briefing and stops gestures");
        player.Paused = false;
        for (int i = 0; i < 2000 && league.distributions == 0; i++) Tick();
        Test(league.distributions == 1 && league.releases == 1, "all replies finish before group distribution");
        Test(AudioSource.starts.Count == 1+2*BraxLigaTabela.Id.Length && AudioSource.maximumConcurrent == 1, "ten replies without overlap");
        int orders = trainer.Polecen;
        Tick(1600); Test(trainer.Polecen == orders && league.distributions == 1, "legacy three-task loop is disabled in League");
        Test((int)Read(trainer, "bledy") == 0, "no imaginary station penalty");
        Call(trainer, "MinigraStart", BraxMinigra.Rodzaj.Other, "ROWER");
        Test((int)Read(trainer, "bledy") == 0, "another daily station is accepted");

        BraxObozPlan.ZadaniaDniaWykonane = true; Tick(100);
        Test((bool)Read(trainer, "pochwaloneZadania"), "completed daily tasks receive praise");
        BraxObozPlan.SparingiDzis = 1; Tick(200);
        Test((bool)Read(trainer, "zamknietyDzien"), "required sparring leads to rest instruction");
        Test(AudioSource.starts.Any(s => s.Contains("ODPOCZYNEK TO TEŻ TRENING")), "rest instruction is audible");

        BraxObozPlan.Dzien = 2; BraxObozPlan.ZadaniaDniaWykonane = false; BraxObozPlan.SparingiDzis = 0;
        Tick(); Test(league.meetings == 2 && league.stops == 1, "new day cancels previous schedule and assembles again");
        var ring = new GameObject("Ring").AddComponent<BraxObozMiejsceWalki>();
        BraxObozPlan.Liga.zawodnik = 2; BraxObozPlan.Liga.partner = 3;
        Call(trainer, "WalkaStart", ring, BraxObozWalka.Rodzaj.Sparing);
        Test(!trainer.rozmowy.Trwa && !league.ZbiorkaTrwa, "fight interrupts unfinished dialogue safely");
        Call(trainer, "WalkaKoniec", BraxObozWalka.Rodzaj.Sparing, 1);
        Test(((string)Read(trainer, "werdyktLigi")).Contains("KROV"), "referee verdict uses actual fighter");
        Test(!(bool)Read(trainer, "sedzia"), "referee stops combat prompts after final verdict");
        // Exercise the delayed reply path without starting another briefing.
        for (int i = 0; i < 120; i++) { Time.time += .05f; AudioSource.Advance(.05f); Call(trainer, "Kwestie"); }
        var replies = AudioSource.starts.Where(s => s.StartsWith("KROV:") || s.StartsWith("VEXA:")).ToArray();
        Test(replies.Length >= 2 && replies[replies.Length - 2].StartsWith("KROV:BRAX|") && replies[replies.Length - 1].StartsWith("VEXA:NYXA|"), "actual opponent and player answer in chronological order");
        Test(AudioSource.maximumConcurrent == 1, "referee and post-fight replies do not overlap");
        BraxObozPlan.Dzien=6;BraxObozPlan.WerdyktyCzekaja=true;
        Tick();
        for(int i=0;i<2000&&trainer.rozmowy.Trwa;i++)Tick();
        Tick(100);
        Test(!(bool)Read(trainer,"zamknietyDzien"),"pending tournament verdicts do not trigger bedtime");
        Test(((string)CallResult(trainer,"Status")).Contains("TABLICĘ"),"coach directs player to physical board before tournament");
        BraxObozPlan.WerdyktyCzekaja=false;
        Test(((string)CallResult(trainer,"Status")).Contains("ARENA"),"board acknowledgement reveals next tournament match");
        Call(trainer, "OnDisable"); Test(AudioSource.sources.All(s => !s.isPlaying), "disable cancels voices");
        Console.WriteLine("TRAINER_SIMULATION PASS checks=" + checks);
    }
}
