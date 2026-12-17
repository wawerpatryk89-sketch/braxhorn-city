// Runs the production league scheduler and meal UI. Unity drawing, animation,
// chef travel, dialogue playback, free-play orders and persistence are controlled boundaries.
// No visual, asset, physics or real-time performance claims.
using System;
using System.Collections.Generic;
using System.Linq;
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
public static class BraxIkony
{
    public static readonly Texture2D Dlon=new Texture2D(), Menu=new Texture2D(), Pierscien=new Texture2D();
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
    public static int buttons;
    public static Texture2D tap;
    public static bool W(Vector2 p, Rect r) => r.Contains(p);
    public static bool Klik(Rect r)
    {
        buttons++;
        if(tap!=null && GUI.textures.LastOrDefault()==tap){tap=null;return true;}
        if(click==null||click!=BraxGui.last)return false;
        click=null;return true;
    }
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
{
    public static implicit operator bool(BraxObozRozmowy x) => x != null;
    public readonly List<(int day, int meal, int scene)> scenes = new();
    public readonly List<(string id, Transform actor, BraxObozCharaktery.Sytuacja context, int receiver)> staff = new();
    public bool PrzyStoleTrwa { get; private set; }
    public int MowiZawodnik { get; private set; } = -1;
    public int Adresat { get; private set; } = -1;
    public bool holdLine;
    int turns;
    public void Personel(string id, Transform actor, BraxObozCharaktery.Sytuacja context, int receiver, int meal = -1) =>
        staff.Add((id, actor, context, receiver));
    public bool PrzyStole(int dzien, int pora, int scena)
    {
        if (dzien < 1 || dzien > 7 || pora < 0 || pora > 2 || scena < 0 || scena > 2 || PrzyStoleTrwa)
            throw new Exception("invalid or overlapping table conversation");
        scenes.Add((dzien, pora, scena));
        // One statement and a reply. The actual script and timing are external.
        MowiZawodnik = 2 + 2 * scena; Adresat = MowiZawodnik + 1;
        PrzyStoleTrwa = true; turns = 2;
        return true;
    }
    public void Advance()
    {
        if (!PrzyStoleTrwa || holdLine) return;
        if (--turns == 0) ZakonczRozmowePrzyStole();
        else (MowiZawodnik, Adresat) = (Adresat, MowiZawodnik);
    }
    public void ZakonczRozmowePrzyStole()
    {
        PrzyStoleTrwa = false;
        MowiZawodnik = Adresat = -1;
    }
}
public static class BraxObozCharaktery { public enum Sytuacja { Podanie, Sprzatanie } }
public class BraxObozLiga : MonoBehaviour
{
    public bool ScenaDnia = true, GrupaNaMiejscu = true;
    public readonly BraxObozRuchLigi[] motion = Enumerable.Range(0, 10).Select(_ => new BraxObozRuchLigi()).ToArray();
    public readonly Transform[] models = BraxLigaTabela.Id.Select(id => new GameObject(id).transform).ToArray();
    public BraxObozRozmowy Rozmowy = new();
    public BraxObozRuchLigi RuchSceny(int i) => motion[i];
    public Transform ModelZawodnika(int i) => models[i];
}
// Save is a boundary: only the production meal controller calls ZjedzPosilek.
public static class BraxObozPlan
{
    public enum Posilek { Sniadanie, Obiad, Kolacja }
    public static BraxLigaTabela Liga = new BraxLigaTabela();
    public static int Oboz = 3, Dzien = 2, writes, attempts;
    public static Posilek allowed;
    public static bool[,] saved = new bool[10, 3];
    public static bool MoznaJesc(Posilek p) => p == allowed;
    public static bool PosilekZjedzony(int i, Posilek p) => saved[i, (int)p];
    public static bool ZjedzPosilek(int i, Posilek p)
    { attempts++; if (!MoznaJesc(p) || saved[i, (int)p]) return false; saved[i, (int)p] = true; writes++; return true; }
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
    public readonly List<Transform> handed = new List<Transform>(), returned = new List<Transform>();
    int ticks;
    public void Zamow(Transform seat, Transform tray, Transform point)
    { if (!Wolna || !Gotowa || !tray) return; deliveries.Add(seat); Wolna = Podano = Odebrano = Sprzata = false; ticks = 3; }
    public bool Sprzatnij(Transform seat, Transform tray, Transform point)
    { if (!Wolna || !Gotowa || !tray) return false; removals.Add(seat); Wolna = Podano = Odebrano = false; Sprzata = true; ticks = 2; return true; }
    public void Advance()
    {
        if (Wolna || stol.gracz.Paused) return;
        // Handoff precedes return to the kitchen. Cleanup ends at the counter.
        if (--ticks == 1 && !Sprzata) { Podano = true; handed.Add(deliveries.Last()); }
        if (ticks > 0) return;
        if (Sprzata) returned.Add(removals.Last());
        Wolna = true; Odebrano = Sprzata; Sprzata = false;
    }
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
    Gosc brax, drugi, wDrodze;
    readonly int[] danie = { 0, 1 }, napoj = { 0, 1 };
    int osoba;
    bool menu, razem;
    void KadrPosilkuDnia() { }
    void WyzerujKadrPosilku() { }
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
        internal (bool speaks, bool listens) role, posed;
        internal void Rozmowa(bool mowi, bool slucha) => role = (mowi, slucha);
        internal void Pozuj()
        {
            posed = role;
            if (Zajety && (posed.speaks || posed.listens)) throw new Exception("dialogue during food or drink");
            if (!Zajety || --ticks > 0) return;
            if (jem) zjedzone = true;
            if (pije) wypite = true;
            jem = pije = false;
        }
        internal void PrzygotujSprzatanie() { }
        internal void Zwolnij() { zestaw = null; }
    }
    void Wyczysc() => ZakonczPosilekDnia();
    internal int FreeOrders;
    internal bool FreeOrderPending => menu || wDrodze != null;
    internal void OpenFreeCard()
    {
        gracz.ProwadzonyPrzezLige = false;
        numer = 0; gracz.seat = miejsca[numer]; brax = new Gosc();
        aktywny = this; menu = true;
    }
    void Przyjmij()
    {
        if (PosilekDniaTrwa) throw new Exception("league entered free-play ordering");
        FreeOrders++; menu = false;
        brax.Przygotuj(szablon, dania[danie[0]], napoje[napoj[0]], this);
        brax.podano = true;
    }
    internal void PoseFreeGuest() => brax.Pozuj();
    internal int FreeEats => brax.eats;
    internal int FreeDrinks => brax.drinks;
    internal void Step() => KrokPosilkuDnia();
    internal void DrawCard() => OnGUI();
    internal int Eats(int i) => goscieDnia[i].eats;
    internal int Drinks(int i) => goscieDnia[i].drinks;
    internal (bool speaks, bool listens) Pose(int i) => goscieDnia[i].posed;
    internal bool Ate(int i) => goscieDnia[i].zjedzone;
    internal bool Drank(int i) => goscieDnia[i].wypite;
    internal Produkt Food(int i) => goscieDnia[i].food;
    internal Produkt Drink(int i) => goscieDnia[i].drink;
}

static class MealChoiceSimulation
{
    static int checks;
    sealed class Case { public BraxObozPosilek meal; public BraxObozLiga league; public BraxObozMiejscePosilku[] seats; public Transform setting; public int who; public BraxObozPlan.Posilek type; }
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static T Component<T>(string name) where T : UnityEngine.Component, new() => new GameObject(name).AddComponent<T>();
    static BraxObozPosilek.Produkt Product(string name) => new BraxObozPosilek.Produkt { nazwa = name, opis = name + " opis", model = new GameObject(name).transform,
        kes = new GameObject(name + " bite").transform, miniatura = new Texture2D { name = name + " photo" }, wysokosc = .15f };
    static Case Create(int who, BraxObozPlan.Posilek type, bool savedPlayer = false, int day = 2)
    {
        BraxObozPlan.Liga = new BraxLigaTabela { zawodnik = who, partner = (who + 1) % 10 };
        BraxObozPlan.Oboz = 3; BraxObozPlan.Dzien = day; BraxObozPlan.allowed = type; BraxObozPlan.writes = BraxObozPlan.attempts = 0;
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
        // Keep athlete index and seat number different, including the player.
        c.seats = c.seats.Skip(3).Concat(c.seats.Take(3)).ToArray();
        Check(c.meal.RozpocznijPosilekDnia(c.league, type, c.seats), "start real daily meal adapter"); return c;
    }
    static void Tick(Case c, int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        {
            if (!c.meal.gracz.Paused) c.league.Rozmowy?.Advance();
            c.meal.obsluga.Advance();
            c.meal.Step();
        }
    }
    static void Draw(Case c, string click = null)
    { BraxGui.text.Clear(); GUI.textures.Clear(); BraxDotyk.buttons = 0; BraxDotyk.click = click; c.meal.DrawCard(); }
    static void CheckDailyUI(Case c)
    {
        Draw(c);
        Check(!c.meal.FreeOrderPending && BraxDotyk.buttons == 0 && GUI.textures.Count == 0 && BraxGui.text.Count == 0,
            "no league menu, order, eat or drink buttons");
        Check(!BraxObozPosilek.Zajmuje(new Vector2(640, 635)) && !BraxObozPosilek.Zajmuje(new Vector2(640, 360)),
            "league leaves both card and action-bar touches free");
    }
    static void CheckDialogue(Case c, int saved)
    {
        var chef = c.meal.obsluga; var talk = c.league.Rozmowy;
        int received = saved + chef.handed.Count, cleared = saved + chef.returned.Count;
        int expected = (received >= 2 ? 1 : 0) + (received >= 6 ? 1 : 0) + (cleared >= 4 ? 1 : 0);
        Check(talk.scenes.Count == expected, "table conversations start once on handoffs 2 and 6 and return 4");
        int staff = saved > 0 ? 0 : (received > 0 ? 1 : 0) + (cleared > 0 ? 1 : 0);
        Check(talk.staff.Count == staff, "only real 0-to-1 transitions trigger the chef");
        if (received == 10 && c.meal.ZjedzonoDnia < 10)
            Check(!talk.PrzyStoleTrwa, "the group eats and drinks without conversation");
        for (int i = 0; i < 10; i++)
            Check(c.meal.Pose(i) == (talk.MowiZawodnik == i, talk.Adresat == i),
                "guest pose follows speaker, listener and silence before animation");
    }
    static void RunToCompletion(Case c)
    {
        var meal = c.meal; var chef = meal.obsluga;
        int saved = BraxObozPlan.PosilekZjedzony(c.who, c.type) ? 1 : 0;
        Check(meal.PosilekAutomatyczny && meal.gracz.seat == c.seats[c.who].miejsce && !c.setting.gameObject.activeSelf,
            "automatic service uses the selected athlete's assigned seat and hides authored settings");
        Check(meal.PodanoDnia == saved && meal.ZjedzonoDnia == saved && meal.SprzatnietoDnia == saved, "initial progress follows save");
        CheckDailyUI(c);
        CheckDialogue(c, saved);
        int finalHandoff = -1;
        var firstBites = Enumerable.Repeat(-1, 10).ToArray();
        for (int frame = 0; frame < 120 && !meal.PosilekDniaSkonczony; frame++)
        {
            Tick(c);
            Check(meal.BladPosilkuDnia.Length == 0, meal.BladPosilkuDnia);
            CheckDailyUI(c);
            CheckDialogue(c, saved);
            if (frame < 3) Check(chef.deliveries.Count == 0, "wait for seating before service");
            Check(meal.PodanoDnia == saved + chef.handed.Count, "count handoffs, not queued trays");
            Check(meal.ZjedzonoDnia == saved + BraxObozPlan.writes, "count completed food and drink");
            Check(meal.SprzatnietoDnia == saved + chef.returned.Count, "count only completed kitchen returns");
            if (finalHandoff < 0 && chef.handed.Count == 10 - saved) finalHandoff = frame;
            Check(chef.removals.Count == 0 || BraxObozPlan.WszyscyPoPosilku(c.type),
                "cleanup waits for all ten meal credits");
            Check(meal.PosilekDniaSkonczony == (chef.Wolna && chef.returned.Count == 10 - saved &&
                BraxObozPlan.WszyscyPoPosilku(c.type)), "the final tray must reach the kitchen before completion");
            for (int i = 0; i < 10; i++)
            {
                var seat = c.seats[i].miejsce.transform;
                bool handed = chef.handed.Contains(seat);
                if (meal.Eats(i) > 0 && firstBites[i] < 0) firstBites[i] = frame;
                Check(meal.Eats(i) == 0 || (handed && finalHandoff >= 0), "everyone waits for the final handoff");
                Check(meal.Drinks(i) == 0 || (handed && meal.Ate(i)), "drinking follows eating");
                Check(BraxObozPlan.PosilekZjedzony(i, c.type) == (meal.Ate(i) && meal.Drank(i)),
                    "credit follows completion of both animations for each athlete");
                Check(!chef.removals.Contains(seat) || BraxObozPlan.PosilekZjedzony(i, c.type), "no early cleanup");
            }
        }
        Check(meal.PosilekDniaSkonczony, $"automatic meal stalled: day {BraxObozPlan.Dzien}, {c.type}, player {c.who}");
        if (saved == 0)
        {
            float spread = (firstBites.Max() - firstBites.Min()) * Time.deltaTime;
            Check(firstBites.Min() == finalHandoff && firstBites.Distinct().Count() >= 5 &&
                MathF.Abs(spread - 1.26f) <= Time.deltaTime, "stagger first bites across the 1.26-second window");
        }
        Tick(c, 8); CheckDailyUI(c); CheckDialogue(c, saved);
        var talk = c.league.Rozmowy;
        for (int scene = 0; scene < 3; scene++)
            Check(talk.scenes[scene] == (BraxObozPlan.Dzien, (int)c.type, scene), "correct day, meal and conversation order");
        if (saved == 0)
        {
            Check(talk.staff[0] == ("KUCHARKA", chef.transform, BraxObozCharaktery.Sytuacja.Podanie, 0),
                "chef addresses the first served athlete");
            Check(talk.staff[1] == ("KUCHARKA", chef.transform, BraxObozCharaktery.Sytuacja.Sprzatanie, 0),
                "chef addresses the first cleared athlete");
        }
        Check(BraxObozPlan.attempts == 10 - saved && BraxObozPlan.writes == 10 - saved, "no repeat credits or duplicate attempts");
        for (int i = 0; i < 10; i++)
        {
            int expected = i == c.who ? 1 - saved : 1;
            var seat = c.seats[i].miejsce.transform;
            Check(chef.deliveries.Count(s => s == seat) == expected && chef.removals.Count(s => s == seat) == expected,
                "one delivery and cleanup per unfinished athlete");
            Check(meal.Eats(i) == expected && meal.Drinks(i) == expected, "automatic food and drink exactly once");
            if (expected != 0)
            {
                int menuIndex = i + (BraxObozPlan.Dzien - 1) * 3 + (int)c.type;
                Check(meal.Food(i) == meal.dania[menuIndex % meal.dania.Length] &&
                    meal.Drink(i) == meal.napoje[menuIndex % meal.napoje.Length], "rotate the same catalog for every athlete");
            }
        }
        meal.ZakonczPosilekDnia();
        Check(!meal.PosilekAutomatyczny && c.setting.gameObject.activeSelf && !meal.gracz.seat && meal.gracz.ProwadzonyPrzezLige,
            "restore settings and return scene ownership to director");
        Check(meal.PosilekDniaSkonczony && meal.PodanoDnia == 10 && meal.ZjedzonoDnia == 10 && meal.SprzatnietoDnia == 10,
            "final progress remains observable after release");
    }
    static void DialogueTransitions()
    {
        var c = Create(3, BraxObozPlan.Posilek.Sniadanie);
        var talk = c.league.Rozmowy;
        for (int step = 0; step < 60 && !talk.PrzyStoleTrwa; step++) Tick(c);
        Check(talk.PrzyStoleTrwa && c.meal.PodanoDnia == 2 && c.meal.Pose(2).speaks && c.meal.Pose(3).listens,
            "opening line sets both roles");
        c.meal.gracz.Paused = true;
        Tick(c, 12);
        Check(talk.scenes.Count == 1 && talk.MowiZawodnik == 2 && talk.Adresat == 3 &&
            c.meal.Pose(2).speaks && c.meal.Pose(3).listens && c.meal.PodanoDnia == 2,
            "pause preserves the line, poses and service");
        c.meal.gracz.Paused = false;
        Tick(c);
        Check(c.meal.Pose(3).speaks && c.meal.Pose(2).listens, "roles swap on reply");
        Tick(c);
        Check(!talk.PrzyStoleTrwa && c.meal.Pose(2) == (false, false) && c.meal.Pose(3) == (false, false),
            "both poses clear after the reply");
        for (int step = 0; step < 60 && !talk.PrzyStoleTrwa; step++) Tick(c);
        Check(talk.PrzyStoleTrwa && c.meal.PodanoDnia == 6, "interrupt the second conversation");
        c.meal.ZakonczPosilekDnia();
        Check(!talk.PrzyStoleTrwa && BraxObozPlan.attempts == 0, "release dialogue without false meal credit");

        // Keep the second line alive until the scheduler itself stops playback.
        var longLine = Create(4, BraxObozPlan.Posilek.Obiad);
        var playback = longLine.league.Rozmowy;
        for (int step = 0; step < 60 && longLine.meal.PodanoDnia < 6; step++) Tick(longLine);
        playback.holdLine = true;
        for (int step = 0; step < 60 && longLine.meal.PodanoDnia < 9; step++) Tick(longLine);
        Check(playback.PrzyStoleTrwa && longLine.meal.Pose(4).speaks, "long line continues while service is underway");
        for (int step = 0; step < 60 && longLine.meal.PodanoDnia < 10; step++) Tick(longLine);
        Check(!playback.PrzyStoleTrwa && longLine.meal.Eats(0) == 1 && longLine.meal.Pose(4) == (false, false),
            "final handoff stops unfinished dialogue before the first bite");
        longLine.meal.ZakonczPosilekDnia();

        // Restoring counters at an exact threshold must not replay a line.
        foreach (int saved in new[] { 2, 4, 6 })
        {
            var resumed = Create(9, BraxObozPlan.Posilek.Kolacja);
            resumed.meal.ZakonczPosilekDnia();
            for (int i = 0; i < saved; i++) BraxObozPlan.saved[i, (int)resumed.type] = true;
            Check(resumed.meal.RozpocznijPosilekDnia(resumed.league, resumed.type, resumed.seats),
                "restart a partially saved meal");
            var audio = resumed.league.Rozmowy;
            Tick(resumed, 3);
            Check(audio.scenes.Count == 0 && audio.staff.Count == 0, "no conversation triggered by restored progress");
            Tick(resumed, 120);
            int[] expected = saved == 2 ? new[] { 1, 2 } : saved == 4 ? new[] { 1 } : Array.Empty<int>();
            Check(resumed.meal.PosilekDniaSkonczony && audio.staff.Count == 0 &&
                audio.scenes.Select(s => s.scene).SequenceEqual(expected), "only remaining service transitions trigger dialogue");
            resumed.meal.ZakonczPosilekDnia();
        }
    }
    static void GatesAndResume()
    {
        var c = Create(0, BraxObozPlan.Posilek.Obiad);
        for (int step = 0; step < 60 && c.meal.PodanoDnia == 0; step++) Tick(c);
        Check(c.meal.PodanoDnia == 1 && c.meal.obsluga.handed.Contains(c.seats[c.who].miejsce.transform) &&
            !c.meal.SprobujZjesc() && !c.meal.SprobujWypic(), "manual input cannot bypass the wait for the group");
        for (int step = 0; step < 60 && c.meal.Eats(c.who) == 0; step++) Tick(c);
        Check(c.meal.Eats(c.who) == 1 && !c.meal.Ate(c.who), "interrupt during the player's first bite");
        c.meal.gracz.Paused = true;
        int before = c.meal.obsluga.deliveries.Count;
        Tick(c, 12);
        Check(c.meal.obsluga.deliveries.Count == before && !c.meal.Ate(c.who) && BraxObozPlan.writes == 0,
            "pause cannot advance service, consumption or credit");
        c.meal.gracz.Paused = false;
        Tick(c);
        Check(c.meal.Ate(c.who) && c.meal.Drinks(c.who) == 0 && !c.meal.SprobujWypic() && BraxObozPlan.writes == 0,
            "cannot manually drink or receive credit after food alone");
        c.meal.ZakonczPosilekDnia();
        Check(!c.meal.PosilekAutomatyczny && !c.meal.PosilekDniaSkonczony && !BraxObozPlan.PosilekZjedzony(c.who, c.type),
            "interruption does not credit an incomplete meal");
        Check(c.meal.RozpocznijPosilekDnia(c.league, c.type, c.seats), "interrupted meal can restart");
        Tick(c, 120);
        Check(c.meal.PosilekDniaSkonczony && BraxObozPlan.writes == 10 && BraxObozPlan.attempts == 10,
            "restart finishes automatically with exactly ten credits");
        c.meal.ZakonczPosilekDnia();
        BraxObozPlan.allowed = BraxObozPlan.Posilek.Kolacja;
        Check(!c.meal.RozpocznijPosilekDnia(c.league, c.type, c.seats), "reject out-of-schedule meal");
        RunToCompletion(Create(8, BraxObozPlan.Posilek.Kolacja, savedPlayer: true, day: 1));

        void Reject(Action<Case> change, string why)
        {
            var bad = Create(6, BraxObozPlan.Posilek.Obiad);
            change(bad); Tick(bad, 120);
            Check(bad.meal.BladPosilkuDnia.Length > 0 && !bad.meal.PosilekDniaSkonczony &&
                bad.meal.obsluga.deliveries.Count == 0 && BraxObozPlan.attempts == 0, why);
            bad.meal.ZakonczPosilekDnia();
        }
        Reject(x => x.meal.gracz.ready = false, "unready player");
        Reject(x => x.meal.gracz.seat = null, "lost seat");
        Reject(x => x.meal.gracz.seat = x.seats[0].miejsce, "other athlete's seat");
        Reject(x => BraxObozPlan.allowed = BraxObozPlan.Posilek.Kolacja, "changed meal");
        Reject(x => x.league.ScenaDnia = false, "released scene");
        Reject(x => BraxObozPlan.Oboz++, "changed camp");
        Reject(x => BraxObozPlan.Dzien++, "changed day");
        Reject(x => BraxObozPlan.Liga.zawodnik = 0, "changed player");
        Reject(x => x.meal.dania = null, "missing dishes");
        Reject(x => x.meal.napoje = Array.Empty<BraxObozPosilek.Produkt>(), "missing drinks");
        Reject(x => x.meal.dania[0].model = null, "missing actual product");
    }
    static void FreePlayCard()
    {
        var c = Create(0, BraxObozPlan.Posilek.Sniadanie);
        c.meal.ZakonczPosilekDnia();
        c.meal.OpenFreeCard(); Draw(c);
        Check(!c.meal.PosilekAutomatyczny && BraxObozPosilek.Zajmuje(new Vector2(640, 360)), "free-play card owns input");
        Check(GUI.textures.Count > 0 && GUI.textures.All(t => c.meal.dania.Any(p => p.miniatura == t)), "free-play dish photos");
        Draw(c, "NAPOJE   ·   4"); Draw(c);
        Check(GUI.textures.Count > 0 && GUI.textures.All(t => c.meal.napoje.Any(p => p.miniatura == t)), "free-play drink photos");
        Draw(c, "ZAMÓW DO STOŁU");
        Check(c.meal.FreeOrders == 1 && c.meal.FreeEats == 0 && c.meal.FreeDrinks == 0, "free-play order stays manual");
        Draw(c);
        Check(BraxGui.text.Count==0&&GUI.textures.Count==2&&c.meal.dania.Any(d=>d.miniatura==GUI.textures[0])
            &&c.meal.napoje.Any(d=>d.miniatura==GUI.textures[1]),"no labels, just ordered dish and drink");
        BraxDotyk.tap=GUI.textures[0];Draw(c);
        Check(c.meal.FreeEats == 1 && !c.meal.SprobujWypic(), "free-play eat button starts only eating");
        c.meal.PoseFreeGuest(); c.meal.PoseFreeGuest();
        Draw(c);
        Check(BraxGui.text.Count==0&&GUI.textures.Count==1&&c.meal.napoje.Any(d=>d.miniatura==GUI.textures[0]),"only drink photo after meal");
        BraxDotyk.tap=GUI.textures[0];Draw(c);
        Check(c.meal.FreeDrinks == 1 && BraxObozPlan.attempts == 0, "free-play drink button gives no league credit");
    }
    static void Main()
    {
        int cases = 0;
        for (int day = 1; day <= 7; day++)
            for (int who = 0; who < 10; who++)
                foreach (BraxObozPlan.Posilek type in Enum.GetValues<BraxObozPlan.Posilek>())
                {
                    RunToCompletion(Create(who, type, day: day));
                    cases++;
                }
        DialogueTransitions();
        GatesAndResume();
        FreePlayCard();
        Console.WriteLine($"MEAL_CHOICE_SIMULATION PASS automatic={cases} resume=ok free_card=ok checks={checks}");
    }
}
