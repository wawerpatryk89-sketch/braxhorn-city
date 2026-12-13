// Runs the production daily-meal scheduler and shared card. Unity drawing,
// authored poses, animation completion, chef travel and persistence are
// controlled boundaries. This checks ordering/identity/input, not Unity
// animation, appearance, collisions or the imported private menu assets.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static implicit operator bool(Object value) => value != null;
        public static T Instantiate<T>(T source, Transform parent, bool keep) where T : Object =>
            (T)(Object)new GameObject(source.name + " copy").transform;
    }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; }
    public class MonoBehaviour : Component { public bool enabled = true; public bool isActiveAndEnabled => enabled && gameObject.activeSelf; }
    public class GameObject : Object
    {
        public bool activeSelf = true;
        public readonly Transform transform;
        public GameObject(string value) { name = value; transform = new Transform { name = value, gameObject = this }; }
        public void SetActive(bool value) => activeSelf = value;
        public T AddComponent<T>() where T : Component, new() => new T { gameObject = this, name = name };
    }
    public class Transform : Component
    { public Vector3 position, forward = Vector3.forward, right = Vector3.right; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float a, Vector3 b) => b * a;
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public Vector2 center => new Vector2(x + width * .5f, y + height * .5f);
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;
        public bool Contains(Vector2 p) => p.x >= x && p.x <= xMax && p.y >= y && p.y <= yMax;
    }
    public struct Bounds { public Bounds(Vector3 p, Vector3 size) { } }
    public struct Color { public Color(float r, float g, float b, float a = 1) { } }
    public enum TextAnchor { MiddleLeft, MiddleCenter }
    public enum ScaleMode { ScaleToFit }
    public enum EventType { Repaint, ScrollWheel, MouseDown, MouseDrag, MouseUp, Used }
    public class Event
    {
        public static Event current = new Event(); public EventType type = EventType.Repaint;
        public Vector2 mousePosition, delta; public int button;
        public void Use() => type = EventType.Used;
    }
    public class Texture2D : Object { }
    public static class GUI
    {
        public static readonly List<Texture2D> textures = new List<Texture2D>();
        public static void BeginGroup(Rect r) { }
        public static void EndGroup() { }
        public static void DrawTexture(Rect r, Texture2D t, ScaleMode mode, bool alpha) => textures.Add(t);
    }
    public static class Time { public static float deltaTime = .25f, unscaledDeltaTime = .25f; }
    public static class Mathf
    {
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Exp(float x) => MathF.Exp(x);
        public static float Clamp(float x, float lo, float hi) => Math.Clamp(x, lo, hi);
        public static int Clamp(int x, int lo, int hi) => Math.Clamp(x, lo, hi);
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static int FloorToInt(float x) => (int)MathF.Floor(x);
        public static float MoveTowards(float x, float target, float delta) => x + Math.Clamp(target - x, -delta, delta);
        public static float SmoothStep(float lo, float hi, float t) { t = Math.Clamp(t, 0, 1); return lo + (hi - lo) * t * t * (3 - 2 * t); }
    }
    public static class Debug { public static void LogWarning(string message) { } }
}
public static class BraxGui
{
    public static Color Szary;
    public static string last;
    public static readonly List<string> text = new List<string>();
    public static Rect BezpiecznyProstokat() => new Rect(0, 0, 1280, 720);
    public static object Styl(int size, bool bold, TextAnchor anchor, bool wrap) => null;
    public static void Napis(Rect r, string value, object style, Color color, bool flag = false) { last = value; text.Add(value); }
    public static void Zaokraglony(Rect r, float radius, Color c) { }
    public static void Pigulka(Rect r, Color c) { }
}
public static class BraxDotyk
{
    public static string click;
    public static bool W(Vector2 p, Rect r) => r.Contains(p);
    public static bool Klik(Rect r) { if (click == null || click != BraxGui.last) return false; click = null; return true; }
}
public static class BraxSport { public static void Pokaz(string text, float duration) { } }
public class BraxSeat : MonoBehaviour { public bool lie; }
public class BraxGymPlayer : MonoBehaviour
{ public bool ready = true, Paused, ProwadzonyPrzezLige = true; public BraxSeat seat; public UnityEngine.Object view; }
public class BraxObozNyxa : MonoBehaviour { }
public class BraxObozKadr { public void Reset() { } public void Show(BraxGymPlayer p, Bounds b, Vector3 direction, Transform owner, float scale, float distance) { } }
public class BraxObozRuchLigi
{
    public bool Gotowy = true, MaNocleg = true;
    public void PrzywrocSpoczynek() { }
    public bool PozaOdpoczynku(BraxSeat seat, float amount, float dt) => seat;
}
public class BraxObozMiejscePosilku : MonoBehaviour
{ public int numer; public BraxSeat miejsce; public Transform wyjscie, podanie, zastawa; }
public class BraxObozRozmowy
{ public void Personel(string id, Transform actor, BraxObozCharaktery.Sytuacja context, int receiver) { } public static implicit operator bool(BraxObozRozmowy x) => x != null; }
public static class BraxObozCharaktery { public enum Sytuacja { Podanie, Sprzatanie } }
public class BraxObozLiga : MonoBehaviour
{
    public bool ScenaDnia = true, GrupaNaMiejscu = true;
    public readonly BraxObozRuchLigi[] motion = Enumerable.Range(0, 10).Select(_ => new BraxObozRuchLigi()).ToArray();
    public readonly Transform[] models = BraxLigaTabela.Id.Select(id => new GameObject(id).transform).ToArray();
    public BraxObozRozmowy Rozmowy;
    public BraxObozRuchLigi RuchSceny(int i) => motion[i];
    public Transform ModelZawodnika(int i) => models[i];
}
// Save is a boundary: only the production meal controller calls ZjedzPosilek.
public static class BraxObozPlan
{
    public enum Posilek { Sniadanie, Obiad, Kolacja }
    public static BraxLigaTabela Liga = new BraxLigaTabela();
    public static int Oboz = 3, Dzien = 2, writes;
    public static Posilek allowed;
    public static bool[,] saved = new bool[10, 3];
    public static bool MoznaJesc(Posilek p) => p == allowed;
    public static bool PosilekZjedzony(int i, Posilek p) => saved[i, (int)p];
    public static bool ZjedzPosilek(int i, Posilek p)
    { if (!MoznaJesc(p) || saved[i, (int)p]) return false; saved[i, (int)p] = true; writes++; return true; }
    public static bool WszyscyPoPosilku(Posilek p) => Enumerable.Range(0, 10).All(i => saved[i, (int)p]);
}
public class BraxObozObsluga : MonoBehaviour
{
    public BraxObozPosilek stol;
    public bool Gotowa = true, Wolna = true, Podano, Odebrano, Sprzata;
    public bool Wydaje => !Wolna && !Sprzata;
    public float Przejecie => 0;
    public string Status => "SERWIS";
    public readonly List<Transform> deliveries = new List<Transform>(), removals = new List<Transform>();
    int ticks;
    public void Zamow(Transform seat, Transform tray, Transform point)
    { if (!Wolna || !Gotowa) return; deliveries.Add(seat); Wolna = Podano = Odebrano = Sprzata = false; ticks = 2; }
    public bool Sprzatnij(Transform seat, Transform tray, Transform point)
    { if (!Wolna || !Gotowa || !tray) return false; removals.Add(seat); Wolna = Podano = Odebrano = false; Sprzata = true; ticks = 2; return true; }
    public void Advance()
    { if (Wolna || stol.gracz.Paused) return; if (--ticks > 0) return; Wolna = true; Odebrano = Sprzata; Podano = !Sprzata; Sprzata = false; }
    public void Anuluj() { Wolna = true; Sprzata = Podano = Odebrano = false; }
}
// Physical guest/pose boundary. A completed animation is reported on the next
// two pose ticks. No completion or selection gate from production is copied.
public sealed partial class BraxObozPosilek : MonoBehaviour
{
    const float K = 1.294f;
    public BraxGymPlayer gracz;
    public BraxSeat[] miejsca;
    public Transform[] sztucce;
    static BraxObozPosilek aktywny;
    int numer = -1;
    public BraxObozObsluga obsluga;
    public BraxObozNyxa nyxa;
    public Transform szablon, pustyTalerz, pustaSzklanka;
    public sealed class Produkt { public string nazwa, opis; public Transform model, kes; public Texture2D miniatura; public float wysokosc; }
    public Produkt[] dania, napoje;
    readonly BraxObozKadr kamera = new BraxObozKadr();
    Gosc brax, drugi, wDrodze;
    readonly int[] danie = { 0, 1 }, napoj = { 0, 1 };
    int osoba;
    bool menu, razem;
    float kadrPodania, kadrKesa;
    sealed class Gosc
    {
        internal Transform lawka, zestaw;
        internal bool podano, zjedzone, wypite, pije;
        bool jem;
        int ticks;
        internal int eats, drinks;
        internal Produkt food, drink;
        internal float przejecie;
        internal float Gotowy => 1;
        internal int Kes => 1;
        internal bool Zajety => jem || pije;
        internal bool Usiadz(Transform visual, Transform seat, Transform fork, string id, bool shared) { lawka = seat; return visual && seat && fork; }
        internal void Przygotuj(Transform tray, Produkt f, Produkt d, BraxObozPosilek owner) { zestaw = tray; food = f; drink = d; }
        internal void Jedz() { eats++; jem = true; ticks = 2; }
        internal void Pij() { drinks++; pije = true; ticks = 2; }
        internal void Pozuj() { if (!Zajety || --ticks > 0) return; if (jem) zjedzone = true; if (pije) wypite = true; jem = pije = false; }
        internal void PrzygotujSprzatanie() { }
        internal void Zwolnij() { zestaw = null; }
    }
    void Wyczysc() => ZakonczPosilekDnia();
    void Przyjmij() => throw new Exception("daily card entered the free-meal ordering path");
    // Controlled widget input and animation observations, never progress writes.
    internal void WidgetSelection(int food, int drink) { danie[0] = food; napoj[0] = drink; }
    internal int Eats(int i) => goscieDnia[i].eats;
    internal int Drinks(int i) => goscieDnia[i].drinks;
    internal Produkt Food(int i) => goscieDnia[i].food;
    internal Produkt Drink(int i) => goscieDnia[i].drink;
}

static class MealChoiceSimulation
{
    static int checks;
    sealed class Case { public BraxObozPosilek meal; public BraxObozLiga league; public BraxObozMiejscePosilku[] seats; public Transform setting; public int who; public BraxObozPlan.Posilek type; }
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static void Call(object obj, string name) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, null);
    static T Component<T>(string name) where T : UnityEngine.Component, new() => new GameObject(name).AddComponent<T>();
    static BraxObozPosilek.Produkt Product(string name) => new BraxObozPosilek.Produkt { nazwa = name, opis = name + " opis", model = new GameObject(name).transform,
        kes = new GameObject(name + " bite").transform, miniatura = new Texture2D { name = name + " photo" }, wysokosc = .15f };
    static Case Create(int who, BraxObozPlan.Posilek type, bool savedPlayer = false)
    {
        BraxObozPlan.Liga = new BraxLigaTabela { zawodnik = who, partner = (who + 1) % 10 };
        BraxObozPlan.Oboz = 3; BraxObozPlan.Dzien = 2; BraxObozPlan.allowed = type; BraxObozPlan.writes = 0;
        BraxObozPlan.saved = new bool[10, 3]; BraxObozPlan.saved[who, (int)type] = savedPlayer;
        var c = new Case { who = who, type = type, meal = Component<BraxObozPosilek>("meal"), league = Component<BraxObozLiga>("league"),
            setting = new GameObject("shared authored settings").transform, seats = new BraxObozMiejscePosilku[10] };
        c.meal.gracz = Component<BraxGymPlayer>("player"); c.meal.obsluga = Component<BraxObozObsluga>("chef"); c.meal.obsluga.stol = c.meal;
        c.meal.szablon = new GameObject("tray").transform; c.meal.pustyTalerz = new GameObject("plate").transform; c.meal.pustaSzklanka = new GameObject("glass").transform;
        c.meal.dania = Enumerable.Range(0, 5).Select(i => Product("food" + i)).ToArray(); c.meal.napoje = Enumerable.Range(0, 4).Select(i => Product("drink" + i)).ToArray();
        c.meal.miejsca = new BraxSeat[10]; c.meal.sztucce = new Transform[10];
        for (int i = 0; i < 10; i++)
        {
            var m = Component<BraxObozMiejscePosilku>("marker" + i); c.seats[i] = m; m.numer = i;
            m.miejsce = c.meal.miejsca[i] = Component<BraxSeat>("seat" + i);
            c.meal.sztucce[i] = new GameObject("fork" + i).transform;
            m.wyjscie = new GameObject("exit" + i).transform; m.podanie = new GameObject("serve" + i).transform; m.zastawa = c.setting;
        }
        Check(c.meal.RozpocznijPosilekDnia(c.league, type, c.seats), "start real daily meal adapter"); return c;
    }
    static void Tick(Case c, int frames = 1)
    { for (int i = 0; i < frames; i++) { c.meal.obsluga.Advance(); Call(c.meal, "KrokPosilkuDnia"); } }
    static void Draw(Case c, string click = null)
    { BraxGui.text.Clear(); GUI.textures.Clear(); BraxDotyk.click = click; Call(c.meal, "OnGUI"); }
    static int Served(Case c, int who) => c.meal.obsluga.deliveries.Count(s => s == c.seats[who].miejsce.transform);
    static void AllPlayersAndMeals()
    {
        for (int who = 0; who < 10; who++) foreach (BraxObozPlan.Posilek type in Enum.GetValues<BraxObozPlan.Posilek>())
        {
            var c = Create(who, type);
            Check(!c.meal.KartaWyboruOtwarta && !c.meal.PotwierdzZamowienie(), "no usable card before sitting");
            Tick(c, 4); Check(c.meal.KartaWyboruOtwarta, "daily card becomes usable after sitting");
            Draw(c);
            Check(BraxGui.text.Contains(BraxLigaTabela.Imiona[who]), "card names the selected athlete");
            Check(!BraxGui.text.Contains("+ NYXA") && !BraxGui.text.Contains("ZAMÓW DLA DWOJGA"), "daily card cannot order for an unrelated partner");
            Check(GUI.textures.Count > 0 && GUI.textures.All(t => c.meal.dania.Any(p => p.miniatura == t)), "shared card draws existing dish photos");
            Draw(c, "NAPOJE   ·   4"); Draw(c);
            Check(GUI.textures.Count > 0 && GUI.textures.All(t => c.meal.napoje.Any(p => p.miniatura == t)), "shared card draws existing drink photos");
            Tick(c, 100);
            Check(Served(c, who) == 0 && c.meal.obsluga.deliveries.Count == 9, "all nine NPCs may be served while player chooses");
            Check(c.meal.obsluga.removals.Count == 9 && BraxObozPlan.writes == 9 && !c.meal.PosilekDniaSkonczony, "NPC service and cleanup do not invent the player's meal");
            Check(c.meal.Eats(who) == 0 && c.meal.Drinks(who) == 0, "player never automatically eats or drinks");
            int food = (who + 1) % 5, drink = (who + 2) % 4;
            c.meal.WidgetSelection(food, drink); Draw(c, "ZAMÓW DO STOŁU");
            Check(!c.meal.KartaWyboruOtwarta && !c.meal.PotwierdzZamowienie(), "UI confirmation closes card and rejects duplicate click");
            Check(Served(c, who) == 0, "confirmation itself does not directly deliver a tray");
            c.meal.WidgetSelection((food + 1) % 5, (drink + 1) % 4); Tick(c);
            Check(Served(c, who) == 1, "normal service queue delivers player once");
            Check(c.meal.Food(who) == c.meal.dania[food] && c.meal.Drink(who) == c.meal.napoje[drink], "delivery uses the frozen chosen products for this player");
            Check(!c.meal.SprobujZjesc() && !c.meal.SprobujWypic(), "cannot consume before physical delivery boundary");
            Tick(c, 12);
            Check(c.meal.Eats(who) == 0 && BraxObozPlan.writes == 9, "being served still waits for manual consumption");
            Draw(c, "ZJEDZ"); Check(c.meal.Eats(who) == 1 && !c.meal.SprobujWypic(), "shared eat button starts only eating");
            Tick(c, 3); Check(BraxObozPlan.writes == 9, "food alone does not credit a full meal");
            Draw(c, "WYPIJ"); Check(c.meal.Drinks(who) == 1, "shared drink button starts drinking");
            Tick(c, 20);
            Check(c.meal.PosilekDniaSkonczony && BraxObozPlan.writes == 10 && c.meal.obsluga.removals.Count == 10, "all ten finish only after service, both consumptions and cleanup");
            Tick(c, 5); Check(Served(c, who) == 1 && BraxObozPlan.writes == 10, "later ticks cannot duplicate delivery or credit");
            c.meal.ZakonczPosilekDnia();
            Check(c.setting.gameObject.activeSelf && !c.meal.gracz.seat && !c.meal.KartaWyboruOtwarta && c.meal.gracz.ProwadzonyPrzezLige,
                "meal closes cleanly and leaves scene movement ownership to the director");
        }
    }
    static void GatesAndResume()
    {
        var c = Create(6, BraxObozPlan.Posilek.Obiad); Tick(c, 4);
        void Reject(Action change, Action restore, string message)
        { change(); Check(!c.meal.KartaWyboruOtwarta && !c.meal.PotwierdzZamowienie(), message); restore(); Check(c.meal.KartaWyboruOtwarta, message + " resumes"); }
        Reject(() => c.meal.gracz.Paused = true, () => c.meal.gracz.Paused = false, "pause blocks ordering");
        Reject(() => c.meal.gracz.ready = false, () => c.meal.gracz.ready = true, "unready player blocks ordering");
        Reject(() => c.meal.enabled = false, () => c.meal.enabled = true, "disabled card blocks ordering");
        Reject(() => c.meal.gracz.seat = null, () => c.meal.gracz.seat = c.seats[6].miejsce, "lost seat blocks ordering");
        Reject(() => c.meal.gracz.seat = c.seats[0].miejsce, () => c.meal.gracz.seat = c.seats[6].miejsce, "another player's seat blocks ordering");
        Reject(() => c.league.ScenaDnia = false, () => c.league.ScenaDnia = true, "released scene blocks ordering");
        Reject(() => BraxObozPlan.Oboz++, () => BraxObozPlan.Oboz--, "changed camp blocks ordering");
        Reject(() => BraxObozPlan.Dzien++, () => BraxObozPlan.Dzien--, "changed day blocks ordering");
        Reject(() => BraxObozPlan.Liga.zawodnik = 0, () => BraxObozPlan.Liga.zawodnik = 6, "changed player blocks ordering");
        Reject(() => BraxObozPlan.allowed = BraxObozPlan.Posilek.Kolacja, () => BraxObozPlan.allowed = BraxObozPlan.Posilek.Obiad, "wrong scheduled meal blocks ordering");
        var dishes = c.meal.dania; var drinks = c.meal.napoje;
        Reject(() => c.meal.dania = null, () => c.meal.dania = dishes, "null dish catalog blocks ordering");
        Reject(() => c.meal.napoje = Array.Empty<BraxObozPosilek.Produkt>(), () => c.meal.napoje = drinks, "empty drink catalog blocks ordering");
        var model = dishes[0].model;
        Reject(() => dishes[0].model = null, () => dishes[0].model = model, "missing actual product blocks ordering");
        c.meal.WidgetSelection(99, 0); Check(!c.meal.PotwierdzZamowienie(), "invalid choice cannot be silently replaced");
        c.meal.WidgetSelection(1, 2);
        Draw(c, "×"); Check(!c.meal.KartaWyboruOtwarta && !c.meal.PotwierdzZamowienie(), "closed card cannot be confirmed invisibly");
        Draw(c, "KARTA POSIŁKÓW"); Check(c.meal.KartaWyboruOtwarta, "same card can be reopened");
        Check(!c.meal.obsluga.Wolna && c.meal.PotwierdzZamowienie(), "chef may accept queued player choice while serving NPC");
        c.meal.gracz.Paused = true; int before = c.meal.obsluga.deliveries.Count; Tick(c, 12);
        Check(c.meal.obsluga.deliveries.Count == before && BraxObozPlan.writes == 0, "pause cannot advance service or meal credit");
        c.meal.gracz.Paused = false; c.meal.ZakonczPosilekDnia();
        Check(!c.meal.PotwierdzZamowienie() && !BraxObozPlan.PosilekZjedzony(6, c.type), "interruption never credits the incomplete meal");
        Check(c.meal.RozpocznijPosilekDnia(c.league, c.type, c.seats), "incomplete meal can start again after interruption");
        Tick(c, 4); Check(c.meal.KartaWyboruOtwarta, "incomplete order returns to explicit choice after restart");
        c.meal.ZakonczPosilekDnia();

        var saved = Create(8, BraxObozPlan.Posilek.Kolacja, true); Tick(saved, 120);
        Check(!saved.meal.KartaWyboruOtwarta && !saved.meal.PotwierdzZamowienie(), "saved completed player's meal does not reopen a new order");
        Check(Served(saved, 8) == 0 && saved.meal.obsluga.deliveries.Count == 9 && BraxObozPlan.writes == 9,
            "saved completion survives; only nine unfinished meals are served and credited");
        Check(saved.meal.PosilekDniaSkonczony, "resumed group can finish without repeating saved player's meal");
        saved.meal.ZakonczPosilekDnia();
    }
    static void Main()
    { AllPlayersAndMeals(); GatesAndResume(); Console.WriteLine("MEAL_CHOICE_SIMULATION PASS checks=" + checks); }
}
