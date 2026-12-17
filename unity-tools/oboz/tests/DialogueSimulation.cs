// Runs the actual BraxObozGlosy and BraxObozRozmowy outside Unity. The engine,
// audio devices, actors and score journal are fixtures. This checks scheduling
// and dialogue ownership, not rendering, audio quality or the league scorer.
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
    public static readonly string[] Id = { "BRAX", "NYXA", "VEXA", "KROV", "BULDOG", "NINA", "DANNY", "BOKSER", "PITBULL", "GORYL" };
    public static readonly string[] Imiona = { "BRAX", "NYXA", "VEXA", "KROV", "BULDOG", "NINA", "DANNY", "BOKSER", "PITBULL", "GORYL" };
    public int zawodnik;
    public int N => Id.Length;
    public enum Proba { Sprint, Petla, Bieznia, Rower, Drazek, Lina, Sparing, Walki }
    public static readonly string[] Nazwy = Enum.GetNames(typeof(Proba));
    public readonly string[] sklad = (string[])Id.Clone();
    public readonly int[] points = new int[Id.Length];
    // The fixture supplies resolved daily scores, with equal tie-breaks.
    // An absent entry differs from an athlete's completed zero-point bout.
    readonly Dictionary<(Proba, int), Dictionary<int, int>> results = new();
    public void Record(Proba eventType, int day, int athlete, int value)
    {
        if (!results.TryGetValue((eventType, day), out var scores))
            results[(eventType, day)] = scores = new Dictionary<int, int>();
        scores[athlete] = value;
    }
    public string Imie(int i) => sklad[i] == Id[i] ? Imiona[i] : sklad[i];
    public int Suma(int i) => points[i];
    public int Generalna(int i) => 1 + points.Count(score => score > points[i]);
    static bool Timed(Proba p) => p == Proba.Sprint || p == Proba.Petla || p == Proba.Lina;
    int[] First(Proba eventType, int day)
    {
        if (!results.TryGetValue((eventType, day), out var scores)) return Array.Empty<int>();
        int best = Timed(eventType) ? scores.Values.Min() : scores.Values.Max();
        return scores.Keys.Where(i => scores[i] == best).OrderBy(i => i).ToArray();
    }
    public int LiderJednoznaczny(Proba eventType, int day)
    {
        int[] ids = First(eventType, day);
        return ids.Length == 0 ? -1 : ids.Length == 1 ? ids[0] : -2;
    }
    public string Lider(Proba eventType, int day)
    {
        int[] ids = First(eventType, day);
        if (ids.Length == 0) return "BRAK UKOŃCZONEJ PRÓBY";
        int best = results[(eventType, day)][ids[0]];
        string value = Timed(eventType) || eventType == Proba.Bieznia ? (best / 100f).ToString("0.00") + " s" :
            eventType == Proba.Sparing || eventType == Proba.Walki ? best + " pkt" : best.ToString();
        return string.Join(" / ", ids.Select(Imie)) + (ids.Length > 1 ? " · EX AEQUO" : "") + "\n" + value;
    }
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
    // Supply synthetic clips only to the voiced run. Derive the expected bank
    // names independently so swapped profiles cannot pass by construction.
    static BraxObozGlosy.Postac TableBank(string bank, IEnumerable<string> lines)
    {
        var texts = lines.ToArray();
        return new BraxObozGlosy.Postac { kto = bank, teksty = texts,
            klipy = texts.Select((t, i) => new AudioClip { name = bank + "|" + t, length = .65f + (i % 5) * .3f }).ToArray() };
    }
    static IEnumerable<BraxObozGlosy.Postac> TableBanks()
    {
        var service = BraxObozRozmowy.ObslugaStolu;
        yield return TableBank("STOL_KUCHARKA", service.Select(d => d.kucharka));
        yield return TableBank("OGNISKO_TRENER", BraxObozRozmowy.MowaWieczorna.Concat(
            BraxObozRozmowy.Wyroznieni));
        var lines = BraxObozRozmowy.DialogiStolu.SelectMany(d => new[] {
            (speaker: d.kto, text: d.poczatek), (speaker: d.kto ^ 1, text: d.odpowiedz) })
            .Concat(service.Select(d => (speaker: 0, text: d.brax)))
            .Concat(BraxObozRozmowy.ReakcjeWieczorne.Select((text, i) => (speaker: i, text)));
        foreach (var group in lines.GroupBy(line => line.speaker))
        {
            string bank = "STOL_" + BraxLigaTabela.Id[group.Key];
            Test(BraxObozRozmowy.ProfilStolu(group.Key) == bank, "correct voice profile " + bank);
            yield return TableBank(bank, group.Select(line => line.text));
        }
    }
    static Context Create(bool recordings = true, bool tableAudio = false)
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
        if (tableAudio) c.voices.postacie = c.voices.postacie.Concat(TableBanks()).ToArray();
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
    static void ServiceChecks(Context c, bool voiced)
    {
        var cook = new GameObject("Cook").transform;
        var service = BraxObozRozmowy.ObslugaStolu;
        Test(service.Length == 6 && service.Distinct().Count() == 6, "unique meal service exchanges");
        for (int i = 0; i < service.Length; i++)
        {
            int before = AudioSource.starts.Count;
            var action = i < 3 ? BraxObozCharaktery.Sytuacja.Podanie : BraxObozCharaktery.Sytuacja.Sprzatanie;
            Test(c.conversation.Personel("KUCHARKA", cook, action, 0, poraStolu: i % 3), "meal service starts " + i);
            var lines = Lines(c);
            Test(lines.Count == 2 && !lines[0].coach && lines[0].speaker == -1 &&
                 lines[0].text == BraxObozCharaktery.Nazwa("KUCHARKA") + ": " + service[i].kucharka &&
                 lines[1].speaker == 0 && lines[1].text == "BRAX: " + service[i].brax, "cook then Brax " + i);
            Test(AudioSource.starts.Count == before + (voiced ? 2 : 0) &&
                 (!voiced || (AudioSource.starts[before] == "Cook:STOL_KUCHARKA|" + service[i].kucharka &&
                              AudioSource.starts[before + 1] == "BRAX:STOL_BRAX|" + service[i].brax)),
                 "service voices match actor and meal " + i);
        }
        // A second tray may arrive while the cook is still speaking.
        int start = AudioSource.starts.Count;
        Test(c.conversation.Personel("KUCHARKA", cook, BraxObozCharaktery.Sytuacja.Podanie, 0, poraStolu: 0),
             "breakfast service before first pair");
        Tick(c);
        Test(c.conversation.PrzyStole(1, 0, 0), "first pair queues behind service");
        var sequence = Lines(c);
        int first = BraxObozRozmowy.DialogiStolu[0].kto;
        Test(sequence.Select(line => line.speaker).SequenceEqual(new[] { -1, 0, first, first ^ 1 }) &&
             AudioSource.starts.Count == start + (voiced ? 4 : 0), "neither reply lost at handoff");
    }
    static void TableChecks(bool voiced)
    {
        var c = Create(tableAudio: voiced);
        var r = c.conversation;
        Test(!r.PrzyStole(1, 0, 0), "table cannot interrupt briefing");
        r.ZakonczRozmowePrzyStole();
        Test(r.OdprawaTrwa && !r.PrzyStoleTrwa, "leaving table preserves unrelated dialogue");
        Drain(c);
        int audio = AudioSource.starts.Count;
        Test(!r.PrzyStole(0, 0, 0) && !r.PrzyStole(8, 0, 0) &&
             !r.PrzyStole(1, -1, 0) && !r.PrzyStole(1, 3, 0) &&
             !r.PrzyStole(1, 0, -1) && !r.PrzyStole(1, 0, 3) && !r.Trwa, "invalid table slots rejected");

        var exchanges = new HashSet<(string, string)>();
        for (int day = 1; day <= 7; day++)
        {
            BraxObozPlan.Dzien = day;
            var daily = new HashSet<int>();
            for (int meal = 0; meal < 3; meal++)
            {
                var pairs = new HashSet<int>();
                for (int scene = 0; scene < 3; scene++)
                {
                    string slot = $"day {day} meal {meal} scene {scene} voiced={voiced}";
                    Test(r.PrzyStole(day, meal, scene) && r.PrzyStoleTrwa, "starts " + slot);
                    Test(!r.PrzyStole(day, meal, (scene + 1) % 3) && !r.Rozmowa(0, 1), "exclusive " + slot);
                    int first = -1, frames = 0;
                    string previous = "";
                    var lines = new List<string>();
                    while (r.Trwa && frames++ < 240)
                    {
                        Tick(c);
                        if (r.Napis == previous) continue;
                        previous = r.Napis;
                        if (previous.Length == 0) continue;
                        int speaker = r.MowiZawodnik;
                        Test(r.PrzyStoleTrwa && !r.MowiTrener && speaker >= 0 && speaker < 10 &&
                             r.Adresat == (speaker ^ 1), "addresses opposite seat " + slot);
                        if (first < 0) first = speaker;
                        else Test(speaker == (first ^ 1), "opposite seat replies " + slot);
                        string prefix = BraxLigaTabela.Imiona[speaker] + ": ";
                        Test(previous.StartsWith(prefix) && previous.TrimEnd().Length > prefix.Length, "named line " + slot);
                        lines.Add(previous.Substring(prefix.Length).Trim());
                        if (voiced)
                        {
                            string id = BraxLigaTabela.Id[speaker];
                            string expected = id + ":STOL_" + id + "|" + lines.Last();
                            Test(AudioSource.starts.Count == audio + 2 * exchanges.Count + lines.Count &&
                                 AudioSource.starts.Last() == expected &&
                                 AudioSource.sources.Any(s => s.isPlaying && s.transform.parent == c.league.actors[speaker]),
                                 "clip matches subtitle, profile and physical actor " + slot);
                        }
                    }
                    Test(!r.Trwa && !r.PrzyStoleTrwa && r.Napis == "" && r.Adresat == -1 &&
                         r.MowiZawodnik == -1 && lines.Count == 2, "two lines then clears " + slot);
                    var scheduled = BraxObozRozmowy.DialogiStolu[exchanges.Count];
                    Test(first == scheduled.kto && lines[0] == scheduled.poczatek && lines[1] == scheduled.odpowiedz,
                         "first speaker and both lines match the scheduled exchange " + slot);
                    Test(exchanges.Add((lines[0], lines[1])), "unique exchange without name tags " + slot);
                    Test(pairs.Add(first / 2), "distinct pair within meal " + slot);
                    daily.Add(first / 2);
                }
            }
            Test(daily.Count == 5, "all ten athletes speak on day " + day);
        }
        BraxObozPlan.Dzien = 1;
        Test(exchanges.Count == 63, "complete week of table exchanges");
        Test(AudioSource.starts.Count == audio + (voiced ? 126 : 0), "all 126 lines voiced or subtitle fallback");
        ServiceChecks(c, voiced);
        if (voiced) Test(r.BrakujaceNagrania == 0, "complete table bank has no missing recordings");
        else Test(r.BrakujaceNagrania > 0 && Debug.warnings.Count == r.BrakujaceNagrania,
                  "subtitle fallback reports missing table recordings");
        int beforePause = AudioSource.starts.Count;
        Test(r.PrzyStole(1, 0, 0), "table starts before pause");
        Tick(c);
        string paused = r.Napis;
        Test(BraxObozGlosy.MowiKtos == voiced, "expected audio before pause");
        c.player.Paused = true; Tick(c, 240);
        Test(paused.Length > 0 && r.Napis == paused && r.PrzyStoleTrwa &&
             AudioSource.sources.All(s => !s.isPlaying), "pause holds table line and silences speech");
        c.player.Paused = false; Tick(c);
        Test(BraxObozGlosy.MowiKtos == voiced && AudioSource.starts.Count == beforePause + (voiced ? 1 : 0),
             "resume does not restart the first clip");
        var resumed = Lines(c);
        Test(resumed.Count == 2 && resumed[0].text == paused && resumed[1].speaker == (resumed[0].speaker ^ 1) &&
             AudioSource.starts.Count == beforePause + (voiced ? 2 : 0),
             "resume completes exactly one answer");
        Test(r.PrzyStole(1, 0, 1), "next exchange after resume");
        Tick(c);
        Test(BraxObozGlosy.MowiKtos == voiced, "expected audio before cancellation");
        r.ZakonczRozmowePrzyStole();
        Test(!r.Trwa && !r.PrzyStoleTrwa && r.Napis == "" && r.Adresat == -1 &&
             AudioSource.sources.All(s => !s.isPlaying), "exit cancels current line, voice and reply");
        Tick(c, 240);
        Test(!r.Trwa && r.Napis == "" && AudioSource.starts.Count == beforePause + (voiced ? 3 : 0) &&
             AudioSource.maximumConcurrent == 1, "no delayed reply or overlapping voices");
        Call(c.voices, "OnDestroy");
    }
    enum Scores { Winner, Empty, Draw, CustomName }
    static void EveningChecks(Scores scores)
    {
        var table = BraxObozPlan.Liga = new BraxLigaTabela();
        var c = Create(tableAudio: true);
        Drain(c);
        var r = c.conversation;
        var speech = BraxObozRozmowy.MowaWieczorna;
        Test(BraxObozRozmowy.GlosOgniska == "OGNISKO_TRENER" &&
             BraxObozRozmowy.Wyroznieni.Length == table.N &&
             BraxObozRozmowy.ReakcjeWieczorne.Length == table.N, "coach and all ten reaction banks");
        for (int day = 1; day <= 7; ++day)
        {
            BraxObozPlan.Dzien = day;
            string label = scores + " day " + day;
            int runner = (3 * (day - 1)) % table.N, fighter = (runner + 1) % table.N;
            int overall = (runner + 2) % table.N;
            int time = 12400 - 37 * day, score = day < 6 ? day + 1 : 3 * (8 - day), points = 21 * day;
            var bout = day < 6 ? BraxLigaTabela.Proba.Sparing : BraxLigaTabela.Proba.Walki;
            bool tie = scores == Scores.Draw;
            // Keep earlier entries in the journal. A wrong day or the other
            // competition must never appear, even on an empty result sheet.
            table.Record(day < 6 ? BraxLigaTabela.Proba.Walki : BraxLigaTabela.Proba.Sparing, day, 9, 99);
            if (scores != Scores.Empty)
            {
                table.Record(BraxLigaTabela.Proba.Petla, day, runner, time);
                table.Record(BraxLigaTabela.Proba.Petla, day, fighter, tie ? time : time + 16);
                table.Record(bout, day, fighter, score);
                table.Record(bout, day, overall, tie ? score : 0);
                table.points[overall] = points;
                table.points[runner] = tie ? points : points - 2;
                if (scores == Scores.CustomName) table.sklad[runner] = "Gość " + day;
            }
            // Cancel a playing line, wait beyond its duration, then retry.
            r.PrzyOgnisku(); Tick(c);
            Test(r.PodsumowanieDniaTrwa && r.PodsumowanyDzien == 0 && BraxObozGlosy.MowiKtos &&
                 r.PrzydzialTeraz == "" && r.Napis == "" && r.KwestiaGestu == speech[day - 1], "voice-only opening with gesture cue " + label);
            int before = AudioSource.starts.Count;
            r.Przerwij(); Tick(c, 100);
            Test(!r.Trwa && !r.PodsumowanieDniaTrwa && r.PodsumowanyDzien == 0 &&
                 r.PrzydzialTeraz == "" && r.Napis == "" && !BraxObozGlosy.MowiKtos &&
                 AudioSource.starts.Count == before, "cancel gives no credit or delayed lines " + label);

            var expected = new List<(int speaker, int target, string clip)>();
            void Coach(string text, int target = -1, string bank = "OGNISKO_TRENER")
            {
                expected.Add((-1, target, "TRENER:" + bank + "|" + text));
            }
            void Award(int introduction, int winner)
            {
                if (tie) { Coach(speech[11]); return; }
                if (table.Imie(winner) != BraxLigaTabela.Imiona[winner])
                {
                    Coach((winner & 1) == 0 ? "WZOROWO. TAK SIĘ TRENUJE." : "WIDZĘ POSTĘP. JESTEM ZADOWOLONY.", winner, "TRENER");
                    return;
                }
                string name = BraxObozRozmowy.Wyroznieni[winner];
                Test(name.ToUpperInvariant() == table.Imie(winner) + ".", "correct spoken athlete " + label);
                Coach(speech[introduction], winner);
                Coach(name, winner);
            }
            Coach(speech[day - 1]);
            if (scores != Scores.Empty)
            {
                Award(7, runner);
                Award(day < 6 ? 8 : 9, fighter);
                Award(10, overall);
            }
            else Coach(speech[17]);
            Coach(speech[18]);
            int[] replies = day == 1 ? Enumerable.Range(0, 10).ToArray() :
                new[] { 2 * ((day - 1) % 5), 2 * ((day - 1) % 5) + 1 };
            foreach (int i in replies)
            {
                string id = BraxLigaTabela.Id[i], text = BraxObozRozmowy.ReakcjeWieczorne[i];
                expected.Add((i, -1, id + ":STOL_" + id + "|" + text));
            }
            if (day == 1 || day == 3)
                Coach("JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.", bank: "TRENER");
            else Coach(speech[day == 2 ? 12 : day + 8]);
            if (day == 1 || day == 3 || day == 5)
                Coach("ODPOCZYNEK TO TEŻ TRENING. DO DOMKU, SPAĆ", bank: "TRENER");
            else Coach(speech[19]);

            r.PrzyOgnisku();
            r.PrzyOgnisku(); // duplicate entry must not append another speech
            int index = 0, frames = 0;
            // A stray line from the open world must not join the film.
            r.Charakter(0, BraxObozCharaktery.Sytuacja.Zaczepka);
            Test(!r.Personel("TRENER", c.trainer, BraxObozCharaktery.Sytuacja.Pobudka), "ambient staff blocked");
            while (r.Trwa && frames++ < 2400)
            {
                if (!r.PodsumowanieDniaTrwa || r.PodsumowanyDzien != 0)
                    throw new Exception("premature completion " + label);
                Tick(c);
                if (r.Napis != "" || r.PrzydzialTeraz != "")
                    throw new Exception("campfire cannot expose subtitles, names or scores " + label);
                if (AudioSource.starts.Count == before) continue;
                Test(index < expected.Count, "no duplicate or invented line " + label);
                var line = expected[index++];
                Test(r.MowiTrener == (line.speaker < 0) && r.MowiZawodnik == line.speaker &&
                     r.Adresat == line.target && r.KwestiaGestu == line.clip.Split('|')[1],
                     "wrong gesture or camera target " + label + " line " + index);
                before++;
                Test(AudioSource.starts.Count == before && AudioSource.starts.Last() == line.clip,
                     "recording, actor and score match " + label + " line " + index);
                if (index == 1)
                {
                    c.player.Paused = true; Tick(c, 25);
                    Test(!BraxObozGlosy.MowiKtos && r.Trwa && r.Napis == "" && r.PrzydzialTeraz == "", "pause is silent");
                    c.player.Paused = false; Tick(c);
                    Test(BraxObozGlosy.MowiKtos && AudioSource.starts.Count == before, "resume without repeating line");
                }
            }
            Test(index == expected.Count && !r.Trwa && !r.PodsumowanieDniaTrwa && r.PodsumowanyDzien == day &&
                 r.Napis == "" && r.PrzydzialTeraz == "" && r.Adresat == -1 && r.MowiZawodnik == -1 &&
                 !r.MowiTrener && !BraxObozGlosy.MowiKtos, "credit only after the last complete line " + label);
            Test(AudioSource.maximumConcurrent == 1 && r.BrakujaceNagrania == 0, "no missing or overlapping voices " + label);
        }
        Call(c.voices, "OnDestroy");
        BraxObozPlan.Dzien = 1;
        BraxObozPlan.Liga = new BraxLigaTabela();
    }
    static void EveningExerciseChecks()
    {
        var table = BraxObozPlan.Liga = new BraxLigaTabela();
        var c = Create(tableAudio: true);
        Drain(c);
        var r = c.conversation;
        for (int day = 1; day <= 7; ++day)
        {
            BraxObozPlan.Dzien = day;
            int winner = day + 1, result = 730 + day;
            table.Record(BraxLigaTabela.Proba.Rower, day, 0, 700);
            table.Record(BraxLigaTabela.Proba.Rower, day, winner, result);
            // A second completed category must not generate a second mention.
            if (day == 1) table.Record(BraxLigaTabela.Proba.Lina, day, 9, 1532);
            var expected = new[] { BraxObozRozmowy.MowaWieczorna[16], BraxObozRozmowy.Wyroznieni[winner] };
            int mentions = 0, frames = 0, started = AudioSource.starts.Count;
            r.PrzyOgnisku();
            while (r.Trwa && frames++ < 2400)
            {
                Tick(c);
                if (r.PrzydzialTeraz != "" || r.Napis != "") throw new Exception("result card leaked into film");
                if (AudioSource.starts.Count == started) continue;
                started = AudioSource.starts.Count;
                if (!r.MowiTrener || r.Adresat < 0) continue;
                Test(day <= 5 && mentions < expected.Length, "at most one exercise before tournament " + day);
                Test(r.Adresat == winner &&
                     AudioSource.starts.Last() == "TRENER:OGNISKO_TRENER|" + expected[mentions],
                     "exercise and actual named recipient " + day);
                mentions++;
            }
            Test(mentions == (day <= 5 ? expected.Length : 0) && r.PodsumowanyDzien == day && !r.Trwa,
                 "training highlight only on days 1–5 " + day);
        }
        Call(c.voices, "OnDestroy");
        BraxObozPlan.Dzien = 1;
        BraxObozPlan.Liga = new BraxLigaTabela();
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

        int[][] Groups(int offset) => new[]{0,4,8}.Select(start=>Enumerable.Range(start,start==8?2:4)
            .Select(i=>(i+offset)%10).ToArray()).ToArray();
        for(int day=1;day<=7;day++)
        {
            c = Create(tableAudio:true);
            var groups=Groups(3*(day-1));
            c.conversation.OdprawBieg(groups); Drain(c);
            Test(AudioSource.starts.Count==17 && AudioSource.maximumConcurrent==1,"ten names and three exchanges");
            var commands=new[]{"Zacznijmy od biegu.","PRACA NÓG!","BIJ SERIAMI!"};
            int line=1;
            for(int g=0;g<3;g++)
            {
                foreach(int i in groups[g])
                    Test(AudioSource.starts[line++]=="TRENER:OGNISKO_TRENER|"+BraxObozRozmowy.Wyroznieni[i],"all participants addressed in order");
                Test(AudioSource.starts[line++]=="TRENER:TRENER|"+commands[g],"instruction matches activity");
                Test(AudioSource.starts[line++].StartsWith(BraxLigaTabela.Id[groups[g][0]]+":"),"actual group leader replies");
            }
            Call(c.voices,"OnDestroy");
            Test(c.conversation.OdprawaZakonczona,"natural end confirms assembly");
        }
        c = Create(tableAudio:true);
        var duplicate=Groups(0);duplicate[2][1]=0;
        c.conversation.OdprawBieg(duplicate);Drain(c);
        Test(!c.conversation.OdprawaZakonczona && AudioSource.starts.Count==0,"duplicate cannot leave one athlete unassigned");
        Call(c.voices,"OnDestroy");
        c = Create(tableAudio:true);
        c.conversation.OdprawBieg(Groups(0));
        c.league.actors[4].gameObject.activeInHierarchy=false;
        Drain(c);
        Test(!c.conversation.OdprawaZakonczona,"lost actor cannot finish briefing");
        Call(c.voices,"OnDestroy");
        c = Create(); c.conversation.Pobudka(c.trainer, c.league, c.player); Drain(c);
        Test(AudioSource.starts.Count == 0 && !c.conversation.Trwa,"no voices before assembly");
        c.conversation.PrzyOgnisku();
        int missingFrames = 0;
        while(c.conversation.Trwa && missingFrames++ < 600)
        {
            Tick(c);
            if(c.conversation.Napis != "" || c.conversation.PrzydzialTeraz != "")
                throw new Exception("missing voices must not produce text");
        }
        Test(c.conversation.PodsumowanyDzien == 0 && c.conversation.BrakujaceNagrania > 0 &&
             !c.conversation.Trwa && AudioSource.starts.Count == 0, "missing opening voice stops speech without promoting the day");
        Call(c.voices, "OnDestroy");
        foreach (Scores mode in Enum.GetValues<Scores>()) EveningChecks(mode);
        EveningExerciseChecks();

        c = Create(); Tick(c); c.player.Paused = true; Tick(c, 80);
        Test(AudioSource.starts.Count == 1 && c.conversation.Trwa, "pause freezes dialogue progression");
        Test(AudioSource.sources.All(s => !s.isPlaying), "pause silences current source");
        c.player.Paused = false; Tick(c); Test(AudioSource.starts.Count == 1, "resume does not restart clip"); Drain(c);

        c = Create(false); c.conversation.Przydzial(2, "TARCZE"); Drain(c);
        Test(!c.conversation.NagraniaDostepne && c.conversation.BrakujaceNagrania > 0, "missing recordings explicitly reported");
        Test(AudioSource.starts.Count == 0 && !c.conversation.OdprawaZakonczona, "missing recording never claimed as playback");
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
        TableChecks(false);
        TableChecks(true);
        Console.WriteLine("DIALOGUE_SIMULATION PASS checks=" + checks);
    }
}
