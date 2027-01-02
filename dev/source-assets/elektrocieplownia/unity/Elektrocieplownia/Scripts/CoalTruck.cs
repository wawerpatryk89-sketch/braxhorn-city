using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Elektrocieplownia
{
    public enum TruckLights { Auto, Wylaczone, Mijania, Drogowe }
    public enum TruckState { PozaTerenem, Dojazd, Postoj, Cofanie, Podnoszenie, Opuszczanie, Wyjazd, Reczne }

    /// <summary>
    /// Ciężarówka BRAXHORN z węglem. Wjeżdża bramą, mija zatokę, cofa pod hałdę, wysypuje ładunek i wyjeżdża. Potem wraca z następnym kursem.
    /// Zatrzymuje się i trąbi, gdy na drodze stoi gracz albo auto.
    /// Gracz prowadzi ją przez TruckDriver, własny kod przez Prowadz(), a obcy system jazdy przez sterowaneZZewnatrz.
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

        [Header("Przełączniki")]
        [Tooltip("Silnik stojącego auta. W kursach z węglem i podczas jazdy włącza się sam.")] public bool silnik;
        [Tooltip("Auto: mijania zapalają się same po zmroku.")] public TruckLights swiatla = TruckLights.Auto;
        [Tooltip("-1 lewy, 0 wyłączony, 1 prawy")][Range(-1, 1)] public int kierunkowskaz;
        public bool awaryjne, kogut, lampyRobocze, halogeny;
        [Tooltip("0 wyłączone, 1 wolno, 2 szybko")][Range(0, 2)] public int wycieraczki;

        [Header("Sterowanie przez inny system jazdy")]
        [Tooltip("Inny skrypt przesuwa ten obiekt. Ciężarówka sama dokłada koła, naczepę, kierownicę, drzwi i światła.")] public bool sterowaneZZewnatrz;
        [Tooltip("Uchwyty, którymi inny skrypt otwiera drzwi i kręci kierownicą. Nazwy jak w pozostałych autach miasta.")] public Transform zawiasL, zawiasP, uchwytKierownicy;
        [Tooltip("Ile stopni obraca się uchwyt przy pełnym skręcie i ile wtedy skręcają koła.")] public float uchwytPelny = 85f, skretPelny = 34f;

        [Header("Światła")]
        public Light[] headlights = new Light[0]; public Light[] workLights = new Light[0]; public Light[] beaconLights = new Light[0]; public float headlightIntensity = 60f;
        [Tooltip("head: listwa dzienna, lens: mijania, high: drogowe.")] public Material headMaterial, lensMaterial, highMaterial, fogMaterial, workMaterial, tailMaterial, stopMaterial, amberMaterial, blinkLMaterial, blinkRMaterial, beaconMaterial, reverseMaterial;

        [Header("Odbicia")]
        [Tooltip("Sonda odbić przed kabiną. Działa, gdy w Quality jest włączone Realtime Reflection Probes, inaczej auto odbija niebo sceny.")] public ReflectionProbe reflections; public float reflectionInterval = .5f;

        [Header("Węgiel i kurz")]
        public Material coalMaterial; public Transform pile; [Tooltip("Usyp, który zostaje po wysypaniu ładunku poza zakładem.")] public GameObject pilePrefab; public SteamPlume dust, exhaust;

        [Header("Dźwięk")]
        public AudioSource idle; public AudioSource drive, roll, beeper, hydraulics, pour, oneShot, relay, wiperSound, hornLoop; public AudioClip airBrake, horn, gateClang, doorOpen, doorClose, starter;

        [Header("Zdarzenia dla misji")]
        public UnityEvent onArrived = new UnityEvent(), onDumped = new UnityEvent(), onLeft = new UnityEvent();
        public event Action<TruckState> StateChanged;

        public TruckState State { get; private set; } = TruckState.PozaTerenem;
        public float Speed { get; private set; }
        public float Lift { get; private set; }
        /// <summary>Ile węgla zostało w naczepie (0..1).</summary>
        public float Load { get; private set; } = 1f;
        public bool Blocked { get; private set; }
        /// <summary>Kierunek ciągnika i naczepy na świecie, w stopniach.</summary>
        public float Kierunek { get { return yaw * Mathf.Rad2Deg; } }
        public float KierunekNaczepy { get { return trailerYaw * Mathf.Rad2Deg; } }
        public bool Pracuje { get { return State != TruckState.PozaTerenem && (silnik || State != TruckState.Reczne); } }
        /// <summary>Wciśnięty klakson. Ustawiaj co klatkę, dopóki gracz trzyma przycisk.</summary>
        public bool Klakson { get; set; }
        public bool Hamuje { get; set; }
        /// <summary>1 w nocy, 0 w dzień. Bez skryptu PlantNight liczone z wysokości słońca w scenie.</summary>
        public static float Noc { get { if (PlantNight.Instance) return PlantNight.Night; var sun = RenderSettings.sun; return sun ? 1f - Mathf.Clamp01((-sun.transform.forward.y + .05f) / .2f) * Mathf.Clamp01(sun.intensity / .3f) : 0f; } }

        sealed class Node { public Transform[] lods; public Vector3 pivot; public void Set(Vector3 p, Quaternion q) { for (int i = 0; i < lods.Length; i++) if (lods[i]) { lods[i].localPosition = p; lods[i].localRotation = q; } } }
        readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>(); readonly List<Node> trailerWheels = new List<Node>(), ram = new List<Node>();
        Node body, tub, gate, load, trailer, wheelFL, wheelFR, wheelRL, wheelRR, doorL, doorR, steering; readonly Node[] wiper = new Node[2]; float wheelbase = 3.75f, trailerBase = 7.55f;
        TruckPath toBay, bay, outward; float s, wait, rolled, steer, yaw, trailerYaw, pourLeft, hornWait, gateOpen; bool clanged; Vector3 at; int gear;
        Renderer[] renderers; Material head, lens, high, fog, work, tail, stop, amber, blinkL, blinkR, beacon, reverse; BoxCollider tractorBox, trailerBox; readonly Collider[] hits = new Collider[24];
        CoalSpill spill; Mesh spillMesh; GameObject spillHolder; Vector3[] sv, sn; Vector3 pileScale = Vector3.one;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        // Obrót wycieraczki po wygiętej szybie: 13 położeń od spoczynku do pionu, lewa i prawa, kwaterniony x,y,z,w.
        static readonly float[] WiperQ = { 0.0000f, 0.0000f, 0.0000f, 1.0000f, -0.0087f, -0.0089f, -0.0603f, 0.9981f, -0.0157f, -0.0181f, -0.1204f, 0.9924f, -0.0211f, -0.0275f, -0.1802f, 0.9830f, -0.0252f, -0.0371f, -0.2391f, 0.9699f, -0.0284f, -0.0469f, -0.2971f, 0.9533f, -0.0310f, -0.0566f, -0.3537f, 0.9331f, -0.0333f, -0.0661f, -0.4088f, 0.9096f, -0.0356f, -0.0753f, -0.4621f, 0.8829f, -0.0380f, -0.0841f, -0.5135f, 0.8531f, -0.0408f, -0.0921f, -0.5630f, 0.8203f, -0.0434f, -0.0997f, -0.6102f, 0.7848f, -0.0459f, -0.1070f, -0.6550f, 0.7466f, 0.0000f, 0.0000f, 0.0000f, 1.0000f, -0.0044f, -0.0089f, -0.0605f, 0.9981f, -0.0071f, -0.0179f, -0.1206f, 0.9925f, -0.0083f, -0.0272f, -0.1801f, 0.9832f, -0.0084f, -0.0367f, -0.2386f, 0.9704f, -0.0075f, -0.0463f, -0.2959f, 0.9541f, -0.0062f, -0.0559f, -0.3519f, 0.9344f, -0.0047f, -0.0653f, -0.4063f, 0.9114f, -0.0033f, -0.0744f, -0.4592f, 0.8852f, -0.0021f, -0.0830f, -0.5102f, 0.8560f, -0.0014f, -0.0910f, -0.5594f, 0.8239f, -0.0007f, -0.0986f, -0.6066f, 0.7889f, -0.0000f, -0.1059f, -0.6516f, 0.7511f };
        static readonly Vector3 Column = new Vector3(0f, .866f, -.5f);      // oś kierownicy, w stronę kierowcy
        const float DoorMax = 68f, SteeringRatio = 13f;
        readonly float[] door = new float[2], doorWant = new float[2], doorHandle = new float[2]; float wipe, beat, trailerPitch; Quaternion tilt = Quaternion.identity, handleRest = Quaternion.identity, hingeRestL = Quaternion.identity, hingeRestR = Quaternion.identity; bool wasBlink;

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

            doorL = Get("Drzwi_L"); doorR = Get("Drzwi_P"); steering = Get("Kierownica"); wiper[0] = Get("Wycieraczka_0"); wiper[1] = Get("Wycieraczka_1");
            if (zawiasL) hingeRestL = zawiasL.localRotation; if (zawiasP) hingeRestR = zawiasP.localRotation; if (uchwytKierownicy) handleRest = uchwytKierownicy.localRotation;

            renderers = GetComponentsInChildren<Renderer>(true);
            head = Own(headMaterial); lens = Own(lensMaterial); high = Own(highMaterial); fog = Own(fogMaterial); work = Own(workMaterial); tail = Own(tailMaterial); stop = Own(stopMaterial); amber = Own(amberMaterial); blinkL = Own(blinkLMaterial); blinkR = Own(blinkRMaterial); beacon = Own(beaconMaterial); reverse = Own(reverseMaterial);
            var rb = GetComponent<Rigidbody>(); if (!rb) rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            tractorBox = GetComponent<BoxCollider>(); if (!tractorBox) { tractorBox = gameObject.AddComponent<BoxCollider>(); tractorBox.center = new Vector3(0, 1.95f, 2.05f); tractorBox.size = new Vector3(2.5f, 3.2f, 6.2f); }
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
            foreach (var a in new[] { relay, wiperSound, hornLoop }) if (a) a.volume = 0f;
            foreach (var a in new[] { idle, drive, roll, beeper, hydraulics, pour, relay, wiperSound, hornLoop }) if (a) { a.loop = true; a.dopplerLevel = .3f; a.Play(); }
            if (dust) dust.SetOutput(0f);
            if (autoRun && plant) { Show(false); wait = firstDelay; } else if (!autoRun) { State = TruckState.Reczne; at = transform.position; yaw = trailerYaw = transform.eulerAngles.y * Mathf.Deg2Rad; Apply(); Show(true); }
        }

        void OnDestroy() { foreach (var m in new[] { head, lens, high, fog, work, tail, stop, amber, blinkL, blinkR, beacon, reverse }) if (m) Destroy(m); if (spillMesh) Destroy(spillMesh); if (spillHolder) Destroy(spillHolder); }
        void OnEnable() { Wszystkie.Add(this); }
        void OnDisable() { Wszystkie.Remove(this); if (spillHolder) spillHolder.SetActive(false); }
        /// <summary>Wszystkie włączone ciężarówki w scenie. Silos i waga w kopalni szukają ich tutaj.</summary>
        public static readonly List<CoalTruck> Wszystkie = new List<CoalTruck>();
        /// <summary>Czy przed autem (1) albo za nim (-1) stoi gracz lub inny ruchomy obiekt.</summary>
        public bool Przeszkoda(int kierunek) { return Obstacle(kierunek); }

        void Go(TruckState st) { State = st; StateChanged?.Invoke(st); }
        void Show(bool on) { foreach (var r in renderers) r.enabled = on; tractorBox.enabled = trailerBox.enabled = on; if (!on) { Dark(headlights); Dark(workLights); Dark(beaconLights); } }
        static void Dark(Light[] a) { foreach (var l in a) if (l) l.enabled = false; }

        /// <summary>Zaczyna nowy kurs od razu, np. na żądanie misji.</summary>
        public void StartRun() { if (!plant) return; s = Mathf.Clamp(startAt, 0f, toBay.Length - 60f); Speed = 0f; Load = 1f; Lift = 0f; gateOpen = 0f; clanged = false; Show(true); Go(TruckState.Dojazd); }

        /// <summary>Zabiera auto z kursów i oddaje je graczowi albo własnemu kodowi.</summary>
        public void Przejmij() { autoRun = false; if (State == TruckState.PozaTerenem) Show(true); Blocked = false; at = transform.position; Go(TruckState.Reczne); }

        /// <summary>
        /// Własne sterowanie poza zakładem: pozycja tylnej osi ciągnika, kierunek i skręt kół w stopniach. Naczepa sama ciągnie się za ciągnikiem.
        /// Wyłącz autoRun.
        /// </summary>
        public void Prowadz(Vector3 tylnaOs, float kierunek, float skret) { Prowadz(tylnaOs, kierunek, skret, Quaternion.identity, 0f); }

        /// <param name="pochylenie">pochylenie ciągnika od podłoża, liczone przed obrotem o kierunek</param>
        /// <param name="pochylenieNaczepy">stopnie, plus = tył naczepy niżej</param>
        public void Prowadz(Vector3 tylnaOs, float kierunek, float skret, Quaternion pochylenie, float pochylenieNaczepy)
        {
            State = TruckState.Reczne; float y = kierunek * Mathf.Deg2Rad, k = transform.lossyScale.y; Vector3 d = tylnaOs - at; float move = Vector3.Dot(d, new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y))) / k;
            Roll(move); steer = skret * Mathf.Deg2Rad; Drag(tylnaOs, y, k); at = tylnaOs; yaw = y; tilt = pochylenie; trailerPitch = pochylenieNaczepy; Apply();
        }

        void Roll(float move) { rolled += move; Speed = Time.deltaTime > 0f ? move / Time.deltaTime : 0f; if (Speed < -.05f) gear = -1; else if (Speed > .05f) gear = 1; }

        void Drag(Vector3 to, float y, float k)
        {
            trailerYaw = TruckMotion.Trailer(at.x / k, at.z / k, yaw, trailerYaw, to.x / k, to.z / k, y); float fold = TruckMotion.Wrap(trailerYaw - y); trailerYaw = y + Mathf.Clamp(fold, -1.31f, 1.31f);
        }

        /// <summary>Inny skrypt przesunął ten obiekt: reszta zestawu jedzie za nim.</summary>
        void Follow()
        {
            float y = transform.eulerAngles.y * Mathf.Deg2Rad, k = transform.lossyScale.y; Vector3 to = transform.position, f = new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)), d = to - at;
            if (d.sqrMagnitude > 25f * k * k) { at = to; yaw = trailerYaw = y; Speed = 0f; }      // przeniesione, nie przejechane
            float move = Vector3.Dot(d, f) / k, turn = TruckMotion.Wrap(y - yaw); State = TruckState.Reczne; Roll(d.sqrMagnitude > 25f * k * k ? 0f : move);
            if (uchwytKierownicy) steer = HandleAngle() / Mathf.Max(1f, uchwytPelny) * skretPelny * Mathf.Deg2Rad; else if (Mathf.Abs(move) > .004f) steer = Mathf.Lerp(steer, Mathf.Atan(wheelbase * turn / move), 1f - Mathf.Exp(-10f * Time.deltaTime));
            steer = Mathf.Clamp(steer, -.7f, .7f); Drag(to, y, k); at = to; yaw = y; tilt = Quaternion.Inverse(Quaternion.Euler(0, y * Mathf.Rad2Deg, 0)) * transform.rotation; trailerPitch = 0f; Apply();
        }

        /// <summary>O ile stopni w prawo obrócono uchwyt kierownicy. Jego +z biegnie wzdłuż kolumny, od kierowcy.</summary>
        float HandleAngle() { Quaternion r = Quaternion.Inverse(handleRest) * uchwytKierownicy.localRotation; return -Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(r.z, r.w) * Mathf.Rad2Deg); }

        /// <summary>Otwiera albo zamyka drzwi. strona: 0 lewe (kierowca), 1 prawe.</summary>
        public void Drzwi(int strona, bool otworz) { float w = otworz ? 1f : 0f; if (doorWant[strona] == w) return; doorWant[strona] = w; if (otworz) Shot(doorOpen, .7f); }
        public bool DrzwiOtwarte(int strona) { return doorWant[strona] > .5f; }
        /// <summary>0 zamknięte, 1 całkiem otwarte.</summary>
        public float OtwarcieDrzwi(int strona) { return door[strona]; }

        void Doors(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                float was = door[i]; door[i] = Mathf.MoveTowards(door[i], doorWant[i], dt * (doorWant[i] > door[i] ? 1.5f : 1.9f)); if (was > 0f && door[i] <= 0f) Shot(doorClose, .8f);
                Transform h = i == 0 ? zawiasL : zawiasP; if (!h) continue; Quaternion r = Quaternion.Inverse(i == 0 ? hingeRestL : hingeRestR) * h.localRotation; float a = Mathf.Abs(Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(r.y, r.w) * Mathf.Rad2Deg));
                if (a <= .5f && doorHandle[i] > .5f) Shot(doorClose, .8f); else if (a > .5f && doorHandle[i] <= .5f) Shot(doorOpen, .7f); doorHandle[i] = a;
            }
        }

        /// <summary>Podnosi (1) albo opuszcza (-1) wannę z normalną prędkością siłownika. Wywołuj co klatkę.</summary>
        public void PodnosWanne(float kierunek, float dt)
        {
            if (State != TruckState.Reczne || !silnik) return;
            if (kierunek > 0f) { gateOpen = Mathf.MoveTowards(gateOpen, 1f, dt * .6f); Lift = Mathf.MoveTowards(Lift, MaxLift, MaxLift / liftSeconds * dt); lifting = 1; }
            else if (kierunek < 0f) { Lift = Mathf.MoveTowards(Lift, 0f, MaxLift / (liftSeconds * .6f) * dt); if (Lift < 8f) { float g = gateOpen; gateOpen = Mathf.MoveTowards(gateOpen, 0f, dt * .8f); if (g > 0f && gateOpen <= 0f) Shot(gateClang, .9f); } lifting = -1; }
        }
        int lifting;
        /// <summary>Pełna naczepa węgla.</summary>
        public void Zaladuj() { Load = 1f; heap = null; }
        /// <summary>Dosypuje węgiel, na przykład pod silosem kopalni (1 = pełna naczepa). Zwraca, ile się zmieściło. Przy podniesionej wannie nic nie wpada.</summary>
        public float Dosyp(float ile) { if (Lift > 1f || ile <= 0f) return 0f; float was = Load; Load = Mathf.Min(1f, Load + ile); heap = null; return Load - was; }
        /// <summary>Przenosi zestaw w inne miejsce. Naczepa staje prosto za ciągnikiem.</summary>
        public void Przestaw(Vector3 tylnaOs, float kierunek) { State = TruckState.Reczne; at = tylnaOs; yaw = trailerYaw = kierunek * Mathf.Deg2Rad; steer = 0f; Speed = 0f; tilt = Quaternion.identity; trailerPitch = 0f; Apply(); }
        /// <summary>Pusta naczepa, bez wysypywania.</summary>
        public void Oproznij() { Load = 0f; heap = null; }
        /// <summary>Środek wanny na wysokości jej krawędzi, na świecie.</summary>
        public Vector3 SrodekWanny { get { return trailerBox ? trailerBox.transform.TransformPoint(0f, 3.1f, -4.3f) : transform.position; } }
        /// <summary>Rusza z kursem do wysypu w elektrowni z takim ładunkiem, jaki ma na naczepie.</summary>
        public void StartRunZLadunkiem() { float l = Load; StartRun(); Load = l; }
        /// <summary>Miejsce i kierunek, z którego zaczyna się dojazd do wysypu, oraz punkt, w którym kończy się wyjazd. Na świecie.</summary>
        public void PunktyZakladu(out Vector3 wjazd, out float wjazdKierunek, out Vector3 wyjazd, out float wyjazdKierunek)
        {
            TruckPath.Pose a = toBay.At(Mathf.Clamp(startAt, 0f, toBay.Length - 60f)), b = outward.At(outward.Length); float y = plant.eulerAngles.y;
            wjazd = plant.TransformPoint(new Vector3(a.x, .05f, a.z)); wjazdKierunek = a.yaw * Mathf.Rad2Deg + y; wyjazd = plant.TransformPoint(new Vector3(b.x, .05f, b.z)); wyjazdKierunek = b.yaw * Mathf.Rad2Deg + y;
        }

        /// <summary>Podnosi lub opuszcza wannę przy własnym sterowaniu (0..1).</summary>
        public void UstawWanne(float ile) { Lift = Mathf.Clamp01(ile) * MaxLift; gateOpen = Mathf.Clamp01(ile * 3f); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            switch (State)
            {
                case TruckState.PozaTerenem: if (!sterowaneZZewnatrz && autoRun && plant && (wait -= dt) <= 0f) StartRun(); break;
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
            if (State == TruckState.Reczne) Empty(dt);
            Doors(dt); Wipers(dt); Pile(dt); Coal(dt); Lights(dt); Sounds(dt); Reflect(); lifting = 0;
        }

        void LateUpdate() { if (sterowaneZZewnatrz) Follow(); else if (State == TruckState.Reczne) { at = transform.position; Apply(); } }

        void Wipers(float dt)
        {
            bool on = wycieraczki > 0 && Pracuje; if (!on && wipe <= 0f) return; float was = wipe; wipe += dt / (wycieraczki > 1 ? 1f : 1.5f); if (wipe >= 1f) wipe = on ? wipe - 1f : 0f; if (!on && wipe < was) wipe = 0f;
            float u = (.5f - .5f * Mathf.Cos(wipe * 2f * Mathf.PI)) * 12f; int a = Mathf.Min(11, (int)u);
            for (int k = 0; k < 2; k++) { int i = (k * 13 + a) * 4; var p = new Quaternion(WiperQ[i], WiperQ[i + 1], WiperQ[i + 2], WiperQ[i + 3]); var n = new Quaternion(WiperQ[i + 4], WiperQ[i + 5], WiperQ[i + 6], WiperQ[i + 7]); wiper[k].Set(wiper[k].pivot, Quaternion.Slerp(p, n, u - a)); }
        }

        Transform heap; Vector3 heapScale;
        /// <summary>Wysypywanie ręczne: węgiel leci, gdy wanna jest dość wysoko, i zostaje z niego usyp.</summary>
        void Empty(float dt)
        {
            if (Flow <= 0f) return; if (!heap && pilePrefab) { var g = Instantiate(pilePrefab, trailerBox.transform.TransformPoint(0, 0, -11.1f), Quaternion.Euler(0, trailerYaw * Mathf.Rad2Deg, 0)); g.name = "Usyp węgla"; heap = g.transform; heapScale = g.transform.localScale * transform.lossyScale.y; }
            Load = Mathf.MoveTowards(Load, 0f, dt / (liftSeconds * .72f) * Flow); if (heap) heap.localScale = heapScale * Mathf.Max(.05f, Mathf.Pow(1f - Load, .4f)); if (Load <= 0f) { heap = null; onDumped.Invoke(); }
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
            Quaternion head_ = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); if (!sterowaneZZewnatrz) transform.SetPositionAndRotation(at, head_ * tilt);
            Quaternion spin = Quaternion.Euler(rolled / .505f * Mathf.Rad2Deg % 360f, 0, 0), turn = Quaternion.Euler(0, steer * Mathf.Rad2Deg, 0);
            wheelFL.Set(wheelFL.pivot, turn * spin); wheelFR.Set(wheelFR.pivot, turn * spin); wheelRL.Set(wheelRL.pivot, spin); wheelRR.Set(wheelRR.pivot, spin);
            Quaternion q = Quaternion.Inverse(tilt) * Quaternion.Euler(trailerPitch, (trailerYaw - yaw) * Mathf.Rad2Deg, 0); Vector3 o = new Vector3(0, 0, Kingpin);
            trailer.Set(o, q); trailerBox.transform.localPosition = o; trailerBox.transform.localRotation = q;
            foreach (var w in trailerWheels) w.Set(o + q * w.pivot, q * spin);
            float dl = zawiasL && doorHandle[0] > .5f ? doorHandle[0] : Ease(door[0]) * DoorMax, dr = zawiasP && doorHandle[1] > .5f ? doorHandle[1] : Ease(door[1]) * DoorMax; doorL.Set(doorL.pivot, Quaternion.Euler(0, dl, 0)); doorR.Set(doorR.pivot, Quaternion.Euler(0, -dr, 0));
            steering.Set(steering.pivot, Quaternion.AngleAxis(sterowaneZZewnatrz && uchwytKierownicy ? HandleAngle() : steer * Mathf.Rad2Deg * SteeringRatio, Column));
            Quaternion tip = Quaternion.Euler(-Lift, 0, 0); Vector3 h = tub.pivot; tub.Set(o + q * h, q * tip);
            float left = Mathf.Clamp01(Load); load.Set(o + q * (h + tip * new Vector3(0, -(1f - left) * 1.9f, 0)), q * tip); for (int i = 0; i < 3; i++) if (load.lods[i]) load.lods[i].gameObject.SetActive(left > .02f);
            gate.Set(o + q * (h + tip * (gate.pivot - h)), q * Quaternion.Euler(-Lift + Lift * .9f * Mathf.Clamp01(gateOpen * 2f) + 7f * gateOpen, 0, 0));
            Vector3 a = ram[0].pivot, b = h + tip * (RamTop - h), ax = b - a; float len = ax.magnitude; Quaternion r = Quaternion.FromToRotation(Vector3.up, ax / Mathf.Max(.01f, len));
            for (int i = 0; i < 5; i++) ram[i].Set(o + q * (a + ax / len * ((len - 2.24f) * i / 4f)), q * r);
        }

        static float Ease(float t) { return t * t * (3f - 2f * t); }

        void Tip(float dt)
        {
            if ((wait -= dt) > 0f) return;
            gateOpen = Mathf.MoveTowards(gateOpen, 1f, dt * .6f); Lift = Mathf.MoveTowards(Lift, MaxLift, MaxLift / liftSeconds * dt);
            if (Lift > 15f) Load = Mathf.MoveTowards(Load, 0f, dt / (liftSeconds * .72f) * Mathf.InverseLerp(12f, 34f, Lift));
            if (Load <= 0f && Lift >= MaxLift - .1f) { pourLeft -= dt; if (pourLeft <= 0f) { onDumped.Invoke(); Go(TruckState.Opuszczanie); } } else pourLeft = 2f;
        }

        float Flow { get { return (State == TruckState.Podnoszenie || (State == TruckState.Reczne && gateOpen > .2f)) && Load > 0f && Lift > 15f ? Mathf.InverseLerp(12f, 30f, Lift) : 0f; } }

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

        static void Glow(Material m, float r, float g, float b, float v) { if (m) m.SetColor(Emission, new Color(r, g, b) * Mathf.Max(0f, v)); }
        static void Beam(Light l, bool on, float power, float range) { if (!l) return; l.enabled = on; if (!on) return; l.intensity = power; l.range = range; }

        void Lights(float dt)
        {
            bool here = State != TruckState.PozaTerenem, manual = State == TruckState.Reczne, run = Pracuje; float night = Noc;
            bool warn = here && !manual && (State == TruckState.Postoj || State == TruckState.Cofanie || State == TruckState.Podnoszenie || State == TruckState.Opuszczanie || Blocked), back = run && (State == TruckState.Cofanie || (manual && Speed < -.1f));
            bool brake = run && (manual ? Hamuje : Blocked || State == TruckState.Postoj || State == TruckState.Podnoszenie || Speed < .3f);
            float low = !run || swiatla == TruckLights.Wylaczone ? 0f : swiatla == TruckLights.Auto || !manual ? night : 1f; bool far = run && manual && swiatla == TruckLights.Drogowe; if (far) low = 1f;
            bool left = awaryjne || (manual ? run && kierunkowskaz < 0 : warn || Turning() < 0), right = awaryjne || (manual ? run && kierunkowskaz > 0 : warn || Turning() > 0), blink = here && (left || right);
            beat = blink ? (relay && relay.isPlaying && relay.clip ? relay.time / relay.clip.length : Mathf.Repeat(beat + dt * 1.35f, 1f)) : 0f; if (blink && !wasBlink && relay) relay.time = 0f; wasBlink = blink; float flash = beat < .5f ? 6f : 0f; if (relay) relay.volume = blink ? .5f : 0f;
            bool spin = here && (kogut || warn), dig = run && (lampyRobocze || (!manual && night > .3f && (State == TruckState.Podnoszenie || State == TruckState.Cofanie)));

            foreach (var l in headlights) Beam(l, low > .05f, headlightIntensity * low * (far ? 2.2f : 1f), far ? 110f : 48f);
            foreach (var l in workLights) Beam(l, dig, headlightIntensity * .8f, 30f);
            float turn = Time.time * 1.6f; for (int i = 0; i < beaconLights.Length; i++) { Beam(beaconLights[i], spin && night > .05f, headlightIntensity * .5f, 22f); if (beaconLights[i]) beaconLights[i].transform.rotation = Quaternion.Euler(6f, turn * 360f + i * 180f, 0f); }
            Glow(head, .92f, .96f, 1f, run ? 2.2f - .9f * night : 0f); Glow(lens, 1f, .95f, .86f, run ? .15f + 7f * low : 0f); Glow(high, 1f, .96f, .90f, far ? 11f : 0f); Glow(fog, 1f, .95f, .84f, run && halogeny ? 5f : 0f); Glow(work, 1f, .97f, .92f, dig ? 8f : 0f);
            Glow(tail, 1f, .03f, .02f, 1.1f * low); Glow(stop, 1f, .03f, .02f, .5f * low + (brake ? 5f : 0f)); Glow(amber, 1f, .42f, .04f, .9f * low); Glow(blinkL, 1f, .42f, .04f, left && here ? flash : 0f); Glow(blinkR, 1f, .42f, .04f, right && here ? flash : 0f);
            float p = Mathf.Repeat(turn * 2f, 1f); Glow(beacon, 1f, .42f, .04f, spin ? .4f + 9f * Mathf.Exp(-Mathf.Pow((p - .5f) / .13f, 2f)) : 0f); Glow(reverse, 1f, .97f, .9f, back ? 4f : 0f);
        }

        /// <summary>W kursach z węglem kierunkowskaz włącza się kilkanaście metrów przed zakrętem.</summary>
        int Turning()
        {
            TruckPath p = State == TruckState.Dojazd ? toBay : State == TruckState.Wyjazd ? outward : null; if (p == null) return 0;
            for (float a = 0f; a <= 18f; a += 3f) { float q = p.At(Mathf.Min(p.Length, s + a)).steer; if (Mathf.Abs(q) > .09f) return q > 0f ? 1 : -1; } return 0;
        }

        void Shot(AudioClip c, float v) { if (c && oneShot) oneShot.PlayOneShot(c, v); }
        float cranking; bool ran;
        void Sounds(float dt)
        {
            bool on = Pracuje; if (on && !ran && State == TruckState.Reczne) { Shot(starter, .8f); cranking = 1.1f; } ran = on; cranking -= dt; if (exhaust) exhaust.SetOutput(on && cranking <= 0f ? 1f : 0f); bool turns = on && cranking <= 0f;
            float v = Mathf.Abs(Speed), k = Mathf.Clamp01(v / 8f), a = 1f - Mathf.Exp(-5f * dt), pto = State == TruckState.Podnoszenie && wait <= 0f || lifting > 0 ? 1f : 0f; bool down = State == TruckState.Opuszczanie || lifting < 0;
            Mix(idle, turns ? Mathf.Lerp(.8f, .35f, k) : 0f, 1f + .35f * pto + .15f * k, a); Mix(drive, turns ? Mathf.Lerp(0f, .85f, Mathf.Clamp01(v / 1.5f)) : 0f, .62f + .55f * Mathf.Repeat(v / 3.1f, 1f) * Mathf.Clamp01(v / 1.5f) + .18f * k, a);
            Mix(roll, State != TruckState.PozaTerenem ? .7f * k : 0f, .8f + .4f * k, a); Mix(beeper, State == TruckState.Cofanie || (on && State == TruckState.Reczne && Speed < -.1f) ? .8f : 0f, 1f, 1f);
            Mix(hydraulics, pto > 0f && Lift < MaxLift - .1f ? .8f : down && Lift > 0f ? .35f : 0f, down ? .8f : 1f + .25f * Lift / MaxLift, a); Mix(pour, Flow, 1f, a);
            Mix(wiperSound, wipe > 0f ? .5f : 0f, wycieraczki > 1 ? 1.5f : 1f, a); Mix(hornLoop, Klakson ? .9f : 0f, 1f, 1f - Mathf.Exp(-40f * dt));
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
            float done = 1f - Load, k = Mathf.Pow(Mathf.Max(0f, done), .4f); if (State == TruckState.Reczne && !pilePrefab) k = 0f; spill.Step(dt, flow * 95f, 1.25f, 9.35f, 1.9f, 1.3f * k, 2.7f * k);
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
