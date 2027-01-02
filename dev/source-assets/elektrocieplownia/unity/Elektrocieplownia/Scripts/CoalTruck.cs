using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Elektrocieplownia
{
    public enum TruckState { PozaTerenem, Dojazd, Postoj, Cofanie, Podnoszenie, Opuszczanie, Wyjazd, Reczne }

    /// <summary>
    /// Ciężarówka BRAXHORN z węglem. Wjeżdża bramą, mija zatokę, cofa pod hałdę, wysypuje ładunek i wyjeżdża. Potem wraca z następnym kursem.
    /// Zatrzymuje się i trąbi, gdy na drodze stoi gracz albo auto. Poza elektrociepłownią można ją prowadzić z własnego kodu przez Prowadz().
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class CoalTruck : MonoBehaviour
    {
        // Trasa przedniej osi w układzie zakładu: x na wschód, z na północ.
        static readonly float[] Dojazd = { -62f, -430f, -62f, 50f, -136f, 50f };
        static readonly float[] Zatoka = { -90f, 62.35f, -90f, 50f, -136f, 50f };
        static readonly float[] Wyjazd = { -90f, 62.35f, -90f, 50f, -62f, 50f, -62f, -430f };
        const float Kingpin = .55f, MaxLift = 46f;
        static readonly Vector3 RamTop = new Vector3(0f, 3.26f, 1.17f);

        [Header("Kursy")]
        [Tooltip("Obiekt Elektrocieplownia. Trasa jest liczona w jego układzie.")] public Transform plant;
        public bool autoRun = true;
        public float firstDelay = 8f, pauseBetweenRuns = 45f;
        public float cruiseSpeed = 8.5f, reverseSpeed = 1.7f;
        [Tooltip("Skąd auto rusza na trasie dojazdu [m od początku]. Na mapie miasta ustaw około 250, żeby pojawiało się przy bramie.")] public float startAt = 0f;
        [Tooltip("Ile sekund trwa podnoszenie wanny.")] public float liftSeconds = 18f;

        [Header("Bezpieczeństwo")]
        public bool stopForPlayer = true; public LayerMask obstacleMask = ~0; public float lookAhead = 9f;

        [Header("Światła")]
        public Light[] headlights = new Light[0]; public float headlightIntensity = 60f;
        [Tooltip("head: listwa dzienna, lens: soczewki reflektorów.")] public Material headMaterial, lensMaterial, tailMaterial, amberMaterial, reverseMaterial;

        [Header("Odbicia")]
        [Tooltip("Sonda odbić przed kabiną. Działa, gdy w Quality jest włączone Realtime Reflection Probes, inaczej auto odbija niebo sceny.")] public ReflectionProbe reflections; public float reflectionInterval = .5f;

        [Header("Węgiel i kurz")]
        public Material coalMaterial; public Transform pile; public SteamPlume dust, exhaust;

        [Header("Dźwięk")]
        public AudioSource idle; public AudioSource drive, roll, beeper, hydraulics, pour, oneShot; public AudioClip airBrake, horn, gateClang;

        [Header("Zdarzenia dla misji")]
        public UnityEvent onArrived = new UnityEvent(), onDumped = new UnityEvent(), onLeft = new UnityEvent();
        public event Action<TruckState> StateChanged;

        public TruckState State { get; private set; } = TruckState.PozaTerenem;
        public float Speed { get; private set; }
        public float Lift { get; private set; }
        /// <summary>Ile węgla zostało w naczepie (0..1).</summary>
        public float Load { get; private set; } = 1f;
        public bool Blocked { get; private set; }

        sealed class Node { public Transform[] lods; public Vector3 pivot; public void Set(Vector3 p, Quaternion q) { for (int i = 0; i < lods.Length; i++) if (lods[i]) { lods[i].localPosition = p; lods[i].localRotation = q; } } }
        readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>(); readonly List<Node> trailerWheels = new List<Node>(), ram = new List<Node>();
        Node body, tub, gate, load, trailer, wheelFL, wheelFR, wheelRL, wheelRR; float wheelbase = 3.75f, trailerBase = 7.55f;
        TruckPath toBay, bay, outward; float s, wait, rolled, steer, yaw, trailerYaw, pourLeft, hornWait, gateOpen; bool clanged; Vector3 at; int gear;
        Renderer[] renderers; Material head, lens, tail, amber, reverse; BoxCollider tractorBox, trailerBox; readonly Collider[] hits = new Collider[24];
        CoalSpill spill; Mesh spillMesh; GameObject spillHolder; Vector3[] sv, sn; Vector3 pileScale = Vector3.one;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            foreach (Transform t in transform)
            {
                int k = t.name.LastIndexOf("_LOD", StringComparison.Ordinal); if (!t.name.StartsWith("TIR_") || k < 0) continue;
                string n = t.name.Substring(4, k - 4); int lod = t.name[t.name.Length - 1] - '0'; Node q; if (!nodes.TryGetValue(n, out q)) nodes[n] = q = new Node { lods = new Transform[3], pivot = t.localPosition };
                if (lod >= 0 && lod < 3) q.lods[lod] = t;
            }
            body = Get("Ciagnik"); trailer = Get("Naczepa"); tub = Get("Wanna"); gate = Get("Klapa"); load = Get("Ladunek"); wheelFL = Get("Kolo_PL"); wheelFR = Get("Kolo_PP"); wheelRL = Get("Kolo_TL"); wheelRR = Get("Kolo_TP");
            for (int i = 0; i < 3; i++) { trailerWheels.Add(Get("NKolo_" + i + "L")); trailerWheels.Add(Get("NKolo_" + i + "P")); }
            for (int i = 0; i < 5; i++) ram.Add(Get("Silownik_" + i));
            if (wheelFL.pivot.z > 1f) wheelbase = wheelFL.pivot.z; if (trailerWheels[2].pivot.z < -1f) trailerBase = -trailerWheels[2].pivot.z;

            renderers = GetComponentsInChildren<Renderer>(true);
            head = Own(headMaterial); lens = Own(lensMaterial); tail = Own(tailMaterial); amber = Own(amberMaterial); reverse = Own(reverseMaterial);
            var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            tractorBox = gameObject.AddComponent<BoxCollider>(); tractorBox.center = new Vector3(0, 1.95f, 2.05f); tractorBox.size = new Vector3(2.5f, 3.2f, 6.2f);
            var tb = new GameObject("Kolizja naczepy"); tb.transform.SetParent(transform, false); trailerBox = tb.AddComponent<BoxCollider>(); trailerBox.center = new Vector3(0, 1.95f, -4.1f); trailerBox.size = new Vector3(2.5f, 3.2f, 10.4f);

            toBay = TruckPath.Build(Dojazd, 14f, wheelbase, Kingpin, trailerBase, cruiseSpeed, .8f, 1.1f); bay = TruckPath.Build(Zatoka, 10.7f, wheelbase, Kingpin, trailerBase, reverseSpeed, .5f, .6f); outward = TruckPath.Build(Wyjazd, 10.7f, wheelbase, Kingpin, trailerBase, cruiseSpeed, .8f, 1.1f);
            if (pile) { pileScale = pile.localScale; pile.gameObject.SetActive(false); }
            BuildSpill();
        }

        Node Get(string n) { Node q; if (!nodes.TryGetValue(n, out q)) { Debug.LogWarning("CoalTruck: brak części " + n); q = new Node { lods = new Transform[3] }; } return q; }
        Material Own(Material m)
        {
            if (!m) return null; var c = new Material(m);
            foreach (var r in renderers) { var a = r.sharedMaterials; bool hit = false; for (int i = 0; i < a.Length; i++) if (a[i] == m) { a[i] = c; hit = true; } if (hit) r.sharedMaterials = a; }
            return c;
        }

        void Start()
        {
            if (drive) drive.volume = 0f; if (roll) roll.volume = 0f; if (beeper) beeper.volume = 0f; if (hydraulics) hydraulics.volume = 0f; if (pour) pour.volume = 0f;
            foreach (var a in new[] { idle, drive, roll, beeper, hydraulics, pour }) if (a) { a.loop = true; a.dopplerLevel = .3f; a.Play(); }
            if (dust) dust.SetOutput(0f);
            if (autoRun && plant) { Show(false); wait = firstDelay; } else if (!autoRun) { State = TruckState.Reczne; at = transform.position; yaw = trailerYaw = transform.eulerAngles.y * Mathf.Deg2Rad; Apply(); }
        }

        void OnDestroy() { if (head) Destroy(head); if (lens) Destroy(lens); if (tail) Destroy(tail); if (amber) Destroy(amber); if (reverse) Destroy(reverse); if (spillMesh) Destroy(spillMesh); if (spillHolder) Destroy(spillHolder); }
        void OnDisable() { if (spillHolder) spillHolder.SetActive(false); }

        void Go(TruckState st) { State = st; StateChanged?.Invoke(st); }
        void Show(bool on) { foreach (var r in renderers) r.enabled = on; tractorBox.enabled = trailerBox.enabled = on; if (exhaust) exhaust.SetOutput(on ? 1f : 0f); foreach (var l in headlights) if (l) l.enabled = on; }

        /// <summary>Zaczyna nowy kurs od razu, np. na żądanie misji.</summary>
        public void StartRun() { if (!plant) return; s = Mathf.Clamp(startAt, 0f, toBay.Length - 60f); Speed = 0f; Load = 1f; Lift = 0f; gateOpen = 0f; clanged = false; Show(true); Go(TruckState.Dojazd); }

        /// <summary>
        /// Własne sterowanie poza zakładem: pozycja tylnej osi ciągnika, kierunek i skręt kół w stopniach. Naczepa sama ciągnie się za ciągnikiem.
        /// Wyłącz autoRun.
        /// </summary>
        public void Prowadz(Vector3 tylnaOs, float kierunek, float skret)
        {
            State = TruckState.Reczne; float y = kierunek * Mathf.Deg2Rad, k = transform.lossyScale.y; Vector3 f = new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)), d = tylnaOs - at;
            float move = Vector3.Dot(d, f); rolled += move / k; Speed = Time.deltaTime > 0 ? move / k / Time.deltaTime : 0f; gear = Speed < -.05f ? -1 : 1;
            Vector3 old = at + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * Kingpin * k, axle = old - new Vector3(Mathf.Sin(trailerYaw), 0, Mathf.Cos(trailerYaw)) * trailerBase * k;
            at = tylnaOs; yaw = y; steer = skret * Mathf.Deg2Rad; Vector3 pin = at + f * Kingpin * k, t = pin - axle; if (t.sqrMagnitude > .01f) trailerYaw = Mathf.Atan2(t.x, t.z);
            float fold = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, trailerYaw * Mathf.Rad2Deg); trailerYaw = (yaw * Mathf.Rad2Deg + Mathf.Clamp(fold, -75f, 75f)) * Mathf.Deg2Rad; Apply();
        }

        /// <summary>Podnosi lub opuszcza wannę przy własnym sterowaniu (0..1).</summary>
        public void UstawWanne(float ile) { Lift = Mathf.Clamp01(ile) * MaxLift; gateOpen = Mathf.Clamp01(ile * 3f); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            switch (State)
            {
                case TruckState.PozaTerenem: if (autoRun && plant && (wait -= dt) <= 0f) StartRun(); break;
                case TruckState.Dojazd: if (Drive(toBay, 1, dt)) { Shot(airBrake, .8f); wait = 2.2f; Go(TruckState.Postoj); } break;
                case TruckState.Postoj: if ((wait -= dt) <= 0f) { s = bay.Length; Speed = 0f; joinFrom = s; joinTrailer = Mathf.DeltaAngle(bay.At(s).trailerYaw * Mathf.Rad2Deg, pose.trailerYaw * Mathf.Rad2Deg) * Mathf.Deg2Rad; Go(TruckState.Cofanie); } break;
                case TruckState.Cofanie: if (Drive(bay, -1, dt)) { Shot(airBrake, .8f); wait = 1.5f; onArrived.Invoke(); Go(TruckState.Podnoszenie); } break;
                case TruckState.Podnoszenie: Tip(dt); break;
                case TruckState.Opuszczanie:
                    Lift = Mathf.MoveTowards(Lift, 0f, MaxLift / (liftSeconds * .6f) * dt); if (Lift < 8f) gateOpen = Mathf.MoveTowards(gateOpen, 0f, dt * .8f);
                    if (Lift <= 0f && gateOpen <= 0f) { if (!clanged) { clanged = true; Shot(gateClang, .9f); wait = 1.5f; } else if ((wait -= dt) <= 0f) { s = 0f; Speed = 0f; Go(TruckState.Wyjazd); } }
                    break;
                case TruckState.Wyjazd: if (Drive(outward, 1, dt)) { Show(false); wait = pauseBetweenRuns; onLeft.Invoke(); Go(TruckState.PozaTerenem); } break;
            }
            if (State != TruckState.PozaTerenem && State != TruckState.Reczne && plant) { Place(); Apply(); }
            Pile(dt); Coal(dt); Lights(dt); Sounds(dt); Reflect();
        }

        float nextReflection; int reflectionJob = -1;
        void Reflect()
        {
            if (!reflections) return; bool on = State != TruckState.PozaTerenem && QualitySettings.realtimeReflectionProbes; if (reflections.enabled != on) { reflections.enabled = on; reflectionJob = -1; nextReflection = 0f; }
            if (!on || Time.time < nextReflection || (reflectionJob >= 0 && !reflections.IsFinishedRendering(reflectionJob))) return;
            reflectionJob = reflections.RenderProbe(); nextReflection = Time.time + Mathf.Max(.1f, reflectionInterval);
        }

        bool Drive(TruckPath path, int dir, float dt)
        {
            gear = dir; float want;
            if (dir > 0) want = path.At(s).speed; else { float rest = s; want = Mathf.Min(reverseSpeed, Mathf.Sqrt(2f * .5f * Mathf.Max(0f, rest))); }
            bool was = Blocked; Blocked = stopForPlayer && Obstacle(dir); if (Blocked) want = 0f;
            if (Blocked && !was && Time.time > hornWait) { Shot(horn, .9f); hornWait = Time.time + 6f; }
            Speed = Mathf.MoveTowards(Speed, want, (want < Speed ? (Blocked ? 5f : 1.6f) : .8f) * dt); if (!Blocked && Speed < .12f) Speed = Mathf.Max(Speed, .12f);
            float step = Mathf.Min(Speed * dt, dir > 0 ? path.Length - s : s); s += step * dir; rolled += step * dir;
            TruckPath.Pose p = path.At(s); if (dir < 0) p.trailerYaw += joinTrailer * Mathf.SmoothStep(1f, 0f, (joinFrom - s) / 8f);      // resztka złamania z dojazdu znika na pierwszych metrach
            steer = Mathf.Lerp(steer, p.steer, 1f - Mathf.Exp(-8f * dt)); pose = p;
            return dir > 0 ? s >= path.Length - .03f : s <= .03f;
        }
        TruckPath.Pose pose; float joinTrailer, joinFrom;

        void Place()
        {
            at = plant.TransformPoint(new Vector3(pose.x, .05f, pose.z)); float py = plant.eulerAngles.y * Mathf.Deg2Rad; yaw = pose.yaw + py; trailerYaw = pose.trailerYaw + py;
        }

        /// <summary>Układa wszystkie części: ciągnik to ten obiekt, naczepa i wanna są liczone względem niego.</summary>
        void Apply()
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0));
            Quaternion spin = Quaternion.Euler(rolled / .505f * Mathf.Rad2Deg % 360f, 0, 0), turn = Quaternion.Euler(0, steer * Mathf.Rad2Deg, 0);
            wheelFL.Set(wheelFL.pivot, turn * spin); wheelFR.Set(wheelFR.pivot, turn * spin); wheelRL.Set(wheelRL.pivot, spin); wheelRR.Set(wheelRR.pivot, spin);
            Quaternion q = Quaternion.Euler(0, (trailerYaw - yaw) * Mathf.Rad2Deg, 0); Vector3 o = new Vector3(0, 0, Kingpin);
            trailer.Set(o, q); trailerBox.transform.localPosition = o; trailerBox.transform.localRotation = q;
            foreach (var w in trailerWheels) w.Set(o + q * w.pivot, q * spin);
            Quaternion tip = Quaternion.Euler(-Lift, 0, 0); Vector3 h = tub.pivot; tub.Set(o + q * h, q * tip);
            float left = Mathf.Clamp01(Load); load.Set(o + q * (h + tip * new Vector3(0, -(1f - left) * 1.9f, 0)), q * tip); for (int i = 0; i < 3; i++) if (load.lods[i]) load.lods[i].gameObject.SetActive(left > .02f);
            gate.Set(o + q * (h + tip * (gate.pivot - h)), q * Quaternion.Euler(-Lift + Lift * .9f * Mathf.Clamp01(gateOpen * 2f) + 7f * gateOpen, 0, 0));
            Vector3 a = ram[0].pivot, b = h + tip * (RamTop - h), ax = b - a; float len = ax.magnitude; Quaternion r = Quaternion.FromToRotation(Vector3.up, ax / Mathf.Max(.01f, len));
            for (int i = 0; i < 5; i++) ram[i].Set(o + q * (a + ax / len * ((len - 2.24f) * i / 4f)), q * r);
        }

        void Tip(float dt)
        {
            if ((wait -= dt) > 0f) return;
            gateOpen = Mathf.MoveTowards(gateOpen, 1f, dt * .6f); Lift = Mathf.MoveTowards(Lift, MaxLift, MaxLift / liftSeconds * dt);
            if (Lift > 15f) Load = Mathf.MoveTowards(Load, 0f, dt / (liftSeconds * .72f) * Mathf.InverseLerp(12f, 34f, Lift));
            if (Load <= 0f && Lift >= MaxLift - .1f) { pourLeft -= dt; if (pourLeft <= 0f) { onDumped.Invoke(); Go(TruckState.Opuszczanie); } } else pourLeft = 2f;
        }

        float Flow { get { return State == TruckState.Podnoszenie && Load > 0f && Lift > 15f ? Mathf.InverseLerp(12f, 30f, Lift) : 0f; } }

        void Pile(float dt)
        {
            if (!pile) return; bool dumping = State == TruckState.Podnoszenie || State == TruckState.Opuszczanie;
            if (dumping && Load < 1f) { float k = Mathf.Pow(1f - Load, .4f); pile.gameObject.SetActive(true); pile.localScale = Vector3.Scale(pileScale, new Vector3(k, k, k)); }
            else if (State == TruckState.Dojazd && pile.gameObject.activeSelf) { pile.localScale = Vector3.MoveTowards(pile.localScale, new Vector3(pileScale.x, .02f, pileScale.z), dt * .03f); if (pile.localScale.y <= .03f) pile.gameObject.SetActive(false); }   // spychacz zbiera ją między kursami
        }

        bool Obstacle(int dir)
        {
            float k = transform.lossyScale.y, reach = Mathf.Clamp(Speed * 1.6f + 2.5f, 2.5f, lookAhead); Vector3 c, half = new Vector3(1.35f, 1f, reach * .5f) * k; Quaternion q;
            if (dir > 0) { q = transform.rotation * Quaternion.Euler(0, steer * Mathf.Rad2Deg * .6f, 0); c = transform.TransformPoint(0, 1.3f, 5.25f) + q * Vector3.forward * (reach * .5f * k); }
            else { q = trailerBox.transform.rotation; c = trailerBox.transform.TransformPoint(0, 1.3f, -9.5f) - q * Vector3.forward * (reach * .5f * k); }
            int n = Physics.OverlapBoxNonAlloc(c, half, hits, q, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var h = hits[i]; if (!h || h.transform.IsChildOf(transform)) continue; if (h is CharacterController || h.attachedRigidbody) return true; }
            return false;
        }

        void Lights(float dt)
        {
            bool on = State != TruckState.PozaTerenem; float night = PlantNight.Instance ? PlantNight.Night : 0f; bool warn = on && (State == TruckState.Postoj || State == TruckState.Cofanie || State == TruckState.Podnoszenie || State == TruckState.Opuszczanie || Blocked), back = State == TruckState.Cofanie || (State == TruckState.Reczne && Speed < -.1f);
            bool brake = on && (Blocked || State == TruckState.Postoj || State == TruckState.Podnoszenie || Speed < .3f); float blink = Mathf.Repeat(Time.time * 1.35f, 1f) < .5f ? 1f : 0f;
            foreach (var l in headlights) if (l) { l.enabled = on && night > .05f; l.intensity = headlightIntensity * night; }
            if (head) head.SetColor(Emission, new Color(.92f, .96f, 1f) * (on ? 2.2f - .9f * night : 0f)); if (lens) lens.SetColor(Emission, new Color(1f, .95f, .86f) * (on ? .15f + 7f * night : 0f)); if (tail) tail.SetColor(Emission, new Color(1f, .03f, .02f) * (on ? .8f * night + (brake ? 3f : 0f) : 0f));
            if (amber) amber.SetColor(Emission, new Color(1f, .42f, .04f) * (warn ? 5f * blink : .25f * night)); if (reverse) reverse.SetColor(Emission, new Color(1f, .97f, .9f) * (back ? 4f : 0f));
        }

        void Shot(AudioClip c, float v) { if (c && oneShot) oneShot.PlayOneShot(c, v); }
        void Sounds(float dt)
        {
            bool on = State != TruckState.PozaTerenem; float v = Mathf.Abs(Speed), k = Mathf.Clamp01(v / 8f), a = 1f - Mathf.Exp(-5f * dt), pto = State == TruckState.Podnoszenie && wait <= 0f ? 1f : 0f;
            Mix(idle, on ? Mathf.Lerp(.8f, .35f, k) : 0f, 1f + .35f * pto + .15f * k, a); Mix(drive, on ? Mathf.Lerp(0f, .85f, Mathf.Clamp01(v / 1.5f)) : 0f, .62f + .55f * Mathf.Repeat(v / 3.1f, 1f) * Mathf.Clamp01(v / 1.5f) + .18f * k, a);
            Mix(roll, on ? .7f * k : 0f, .8f + .4f * k, a); Mix(beeper, State == TruckState.Cofanie || (State == TruckState.Reczne && Speed < -.1f) ? .8f : 0f, 1f, 1f);
            Mix(hydraulics, pto > 0f && Lift < MaxLift - .1f ? .8f : State == TruckState.Opuszczanie && Lift > 0f ? .35f : 0f, State == TruckState.Opuszczanie ? .8f : 1f + .25f * Lift / MaxLift, a); Mix(pour, Flow, 1f, a);
        }
        static void Mix(AudioSource s, float v, float p, float a) { if (!s) return; s.volume = Mathf.Lerp(s.volume, v, a); s.pitch = Mathf.Lerp(s.pitch, p, a); }

        // ------------------------------------------------------------------ spadające bryły
        void BuildSpill()
        {
            if (!coalMaterial) return; spill = new CoalSpill(170); int n = spill.Lumps.Length; sv = new Vector3[n * 24]; sn = new Vector3[n * 24]; var uv = new Vector2[n * 24]; var tan = new Vector4[n * 24]; var idx = new int[n * 24];
            for (int i = 0; i < n * 24; i++) { idx[i] = i; tan[i] = new Vector4(1, 0, 0, -1); uv[i] = new Vector2((i % 3 == 1 ? .05f : 0f) + (i / 24 % 16) * .06f, (i % 3 == 2 ? .05f : 0f) + (i / 24 / 16) * .07f); }
            spillMesh = new Mesh { name = "Węgiel" }; spillMesh.MarkDynamic(); spillMesh.vertices = sv; spillMesh.normals = sn; spillMesh.tangents = tan; spillMesh.uv = uv; spillMesh.triangles = idx;
            spillHolder = new GameObject("Spadający węgiel") { hideFlags = HideFlags.DontSave }; spillHolder.AddComponent<MeshFilter>().sharedMesh = spillMesh; spillHolder.AddComponent<MeshRenderer>().sharedMaterial = coalMaterial; spillHolder.SetActive(false);
        }

        static readonly Vector3[] Oct = { Vector3.right, Vector3.up, Vector3.forward, Vector3.left, Vector3.down, Vector3.back };
        static readonly int[] Faces = { 0, 1, 2, 1, 3, 2, 3, 4, 2, 4, 0, 2, 1, 0, 5, 3, 1, 5, 4, 3, 5, 0, 4, 5 };
        void Coal(float dt)
        {
            float flow = Flow; if (dust) { dust.SetOutput(flow); dust.transform.position = trailerBox.transform.TransformPoint(0, .9f, -10.1f); }
            if (spill == null || (flow <= 0f && spill.Live == 0)) { if (spillHolder && spillHolder.activeSelf) spillHolder.SetActive(false); return; }
            float done = 1f - Load, k = Mathf.Pow(Mathf.Max(0f, done), .4f); spill.Step(dt, flow * 95f, 1.25f, 9.35f, 1.9f, 1.3f * k, 2.7f * k);
            Transform f = trailerBox.transform; spillHolder.SetActive(true); spillHolder.transform.SetPositionAndRotation(f.position, f.rotation * Quaternion.Euler(0, 180, 0)); spillHolder.transform.localScale = transform.lossyScale;
            for (int i = 0; i < spill.Lumps.Length; i++)
            {
                var p = spill.Lumps[i]; var c = new Vector3(p.x, p.y, p.z); Quaternion r = Quaternion.AngleAxis(p.rot * Mathf.Rad2Deg, new Vector3(p.ax, p.ay, p.az)); float z = p.live ? p.size * .6f : 0f;
                for (int q = 0; q < 24; q += 3)
                {
                    Vector3 a = r * (Oct[Faces[q]] * (z * 1.15f)), b = r * (Oct[Faces[q + 1]] * (z * .8f)), d = r * (Oct[Faces[q + 2]] * z), m = z > 0f ? Vector3.Cross(b - a, d - a).normalized : Vector3.up; int o = i * 24 + q;
                    sv[o] = c + a; sv[o + 1] = c + b; sv[o + 2] = c + d; sn[o] = sn[o + 1] = sn[o + 2] = m;
                }
            }
            spillMesh.vertices = sv; spillMesh.normals = sn; spillMesh.bounds = new Bounds(new Vector3(0, 2, 10), new Vector3(12, 8, 12));
        }
    }
}
