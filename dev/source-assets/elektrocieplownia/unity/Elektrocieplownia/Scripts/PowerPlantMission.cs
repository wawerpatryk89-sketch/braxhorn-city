using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Elektrocieplownia
{
    public enum ObjectiveType { Dotrzyj, Uzyj, Utrzymaj }
    public enum ObjectiveEffect { Brak, OdetnijZasilanie, PrzywrocZasilanie, UpustPary, ZakrecPare, ObrocWiatr }

    [Serializable]
    public class MissionObjective
    {
        public string title = "Cel";
        public ObjectiveType type = ObjectiveType.Dotrzyj;
        public Transform point;
        public float radius = 3f;
        [Tooltip("Tylko dla typu Utrzymaj.")] public float holdSeconds = 10f;
        [Tooltip("Co dzieje się w zakładzie po zaliczeniu celu.")] public ObjectiveEffect effect;
        public SteamPlume steam;
        public UnityEvent onStarted = new UnityEvent(), onCompleted = new UnityEvent();
    }

    /// <summary>Prosta kolejka celów. Listę edytujesz w Inspectorze, a własną logikę podpinasz pod UnityEvent.</summary>
    public class PowerPlantMission : MonoBehaviour
    {
        public string missionName = "Zasłona pary";
        public Transform player;
        public List<MissionObjective> objectives = new List<MissionObjective>();
        [Tooltip("0 = bez limitu czasu.")] public float timeLimit = 0f;
        public bool startOnPlay = true, showHud = true;
        public UnityEvent onMissionCompleted = new UnityEvent(), onMissionFailed = new UnityEvent();

        /// <summary>Wywoływane po zaliczeniu każdego celu.</summary>
        public event Action<MissionObjective> ObjectiveCompleted;

        public int Index { get; private set; } = -1;
        public bool Running { get; private set; }
        public float HoldProgress { get; private set; }
        public MissionObjective Current { get { return Running && Index >= 0 && Index < objectives.Count ? objectives[Index] : null; } }
        float timeLeft; string banner = ""; float bannerUntil; GUIStyle big, small;

        void Start() { if (startOnPlay) Begin(); }

        public void Begin()
        {
            if (!player) { var g = GameObject.FindWithTag("Player"); player = g ? g.transform : Camera.main ? Camera.main.transform : null; }
            Index = -1; Running = true; timeLeft = timeLimit; Next();
        }

        void Next()
        {
            HoldProgress = 0f; Index++;
            if (Index >= objectives.Count) { Running = false; Say("Misja wykonana"); onMissionCompleted.Invoke(); return; }
            objectives[Index].onStarted.Invoke();
        }

        public void Fail() { if (!Running) return; Running = false; Say("Misja nieudana"); onMissionFailed.Invoke(); }

        public bool InRange { get { var o = Current; return o != null && o.point && player && (player.position - o.point.position).sqrMagnitude <= o.radius * o.radius; } }

        /// <summary>Wywołaj z własnego systemu interakcji. Zwraca true, jeśli cel został zaliczony.</summary>
        public bool Interact() { if (Current == null || Current.type != ObjectiveType.Uzyj || !InRange) return false; Complete(); return true; }

        void Update()
        {
            var o = Current; if (o == null) return;
            if (timeLimit > 0f && (timeLeft -= Time.deltaTime) <= 0f) { Fail(); return; }
            if (o.type == ObjectiveType.Dotrzyj && InRange) Complete();
            else if (o.type == ObjectiveType.Uzyj && PlantInput.InteractDown) Interact();
            else if (o.type == ObjectiveType.Utrzymaj)
            {
                HoldProgress = Mathf.Clamp01(HoldProgress + (InRange ? 1f : -.5f) * Time.deltaTime / Mathf.Max(.1f, o.holdSeconds));
                if (HoldProgress >= 1f) Complete();
            }
        }

        void Complete()
        {
            var o = objectives[Index]; Apply(o); Say("Zaliczone: " + o.title); o.onCompleted.Invoke(); ObjectiveCompleted?.Invoke(o); Next();
        }

        void Apply(MissionObjective o)
        {
            switch (o.effect)
            {
                case ObjectiveEffect.OdetnijZasilanie: if (PlantNight.Instance) PlantNight.Instance.SetPower(false); break;
                case ObjectiveEffect.PrzywrocZasilanie: if (PlantNight.Instance) PlantNight.Instance.SetPower(true); break;
                case ObjectiveEffect.UpustPary: if (o.steam) o.steam.SetOutput(2.5f); break;
                case ObjectiveEffect.ZakrecPare: if (o.steam) o.steam.SetOutput(0f); break;
                case ObjectiveEffect.ObrocWiatr: if (PlantWind.Instance) PlantWind.Instance.TurnWind(90f); break;
            }
        }

        void Say(string s) { banner = s; bannerUntil = Time.time + 4f; }

        static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        void OnGUI()
        {
            if (!showHud) return;
            float k = Screen.height / 1080f;
            if (big == null) { big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold }; small = new GUIStyle(GUI.skin.label); }
            big.fontSize = Mathf.RoundToInt(30 * k); small.fontSize = Mathf.RoundToInt(22 * k);
            var o = Current; float x = 40 * k, y = 36 * k, w = 1000 * k;
            Text(new Rect(x, y, w, 44 * k), missionName, big);
            if (o != null)
            {
                string d = o.point && player ? "  (" + Mathf.RoundToInt(Vector3.Distance(player.position, o.point.position)) + " m)" : "";
                string a = o.type == ObjectiveType.Uzyj && InRange ? "   [E] użyj" : o.type == ObjectiveType.Utrzymaj && HoldProgress > 0f ? "   " + Mathf.RoundToInt(HoldProgress * 100) + "%" : "";
                Text(new Rect(x, y + 42 * k, w, 34 * k), (Index + 1) + "/" + objectives.Count + "  " + o.title + d + a, small);
            }
            if (PlantWind.Instance) Text(new Rect(x, y + 76 * k, w, 34 * k), "Wiatr: z " + Compass[Mathf.RoundToInt(PlantWind.Instance.directionFrom / 45f) % 8] + ", " + PlantWind.Instance.speed.ToString("0") + " m/s", small);
            if (player) { float c = SteamPlume.CoverAt(player.position + Vector3.up); if (c > .05f) Text(new Rect(x, y + 108 * k, w, 34 * k), "Osłona pary: " + Mathf.RoundToInt(c * 100) + "%", small); }
            if (timeLimit > 0f && Running) Text(new Rect(x, y + 140 * k, w, 34 * k), "Czas: " + Mathf.CeilToInt(timeLeft) + " s", small);
            if (Time.time < bannerUntil) Text(new Rect(x, Screen.height - 110 * k, w, 44 * k), banner, big);
        }

        static void Text(Rect r, string s, GUIStyle st) { var c = GUI.color; GUI.color = new Color(0, 0, 0, .75f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st); GUI.color = c; GUI.Label(r, s, st); }

        void OnDrawGizmos()
        {
            for (int i = 0; i < objectives.Count; i++) if (objectives[i].point) { Gizmos.color = i == Index ? Color.yellow : new Color(.2f, 1f, .6f, .8f); Gizmos.DrawWireSphere(objectives[i].point.position, objectives[i].radius); }
        }
    }
}
