using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Elektrocieplownia
{
    /// <summary>Klawisze funkcji auta. Używa ich TruckDriver, a w grze także most do aut miasta.</summary>
    public static class TruckKeys
    {
        public const string Pomoc = "L światła   K halogeny   G lampy robocze   B kogut   Z/C kierunkowskazy   X awaryjne   H klakson   J wycieraczki   T/Y wanna w górę/w dół   I silnik";
        public const string PomocPad = "Krzyżak: góra światła, boki kierunkowskazy, dół awaryjne   B wycieraczki   LB klakson   Select + krzyżak: wanna góra/dół, lewo halogeny, prawo robocze   Select + B kogut, + A silnik";
        public static void Apply(CoalTruck c, float dt)
        {
            if (PlantInput.Pressed('L')) c.swiatla = c.swiatla == TruckLights.Auto ? TruckLights.Mijania : c.swiatla == TruckLights.Mijania ? TruckLights.Drogowe : c.swiatla == TruckLights.Drogowe ? TruckLights.Wylaczone : TruckLights.Auto;
            if (PlantInput.Pressed('K')) c.halogeny = !c.halogeny; if (PlantInput.Pressed('G')) c.lampyRobocze = !c.lampyRobocze; if (PlantInput.Pressed('B')) c.kogut = !c.kogut; if (PlantInput.Pressed('X')) c.awaryjne = !c.awaryjne;
            if (PlantInput.Pressed('Z')) c.kierunkowskaz = c.kierunkowskaz < 0 ? 0 : -1; if (PlantInput.Pressed('C')) c.kierunkowskaz = c.kierunkowskaz > 0 ? 0 : 1;
            if (PlantInput.Pressed('J')) c.wycieraczki = (c.wycieraczki + 1) % 3; if (PlantInput.Pressed('I')) c.silnik = !c.silnik;
            c.Klakson = PlantInput.Held('H'); if (PlantInput.Held('T')) c.PodnosWanne(1f, dt); else if (PlantInput.Held('Y')) c.PodnosWanne(-1f, dt);
        }
    }

    /// <summary>
    /// Gracz wsiada, prowadzi i wysiada. Podejdź do drzwi kierowcy i wciśnij E. WASD jazda, Spacja hamulec ręczny, V widok z kabiny albo z zewnątrz. Pad: opis w PlantInput.
    /// Działa z każdym graczem, który ma CharacterController. Kamera z zewnątrz tylko jedzie za autem, obraca ją wyłącznie gracz.
    /// </summary>
    [DefaultExecutionOrder(5)]
    [RequireComponent(typeof(CoalTruck))]
    public class TruckDriver : MonoBehaviour
    {
        public CoalTruck truck; public TruckCab cab;
        public Transform seat, eye, stepLeft, stepRight;
        [Tooltip("Gracz i jego kamera. Puste: skrypt sam znajdzie najbliższego gracza z CharacterController i główną kamerę.")] public CharacterController player; public Camera view;
        [Tooltip("Skrypty gracza, które na czas jazdy mają być wyłączone. DemoPlayer wyłącza się sam.")] public Behaviour[] pauseWhileDriving = new Behaviour[0];
        public float reach = 2.2f; public bool startInCab = true, showHud = true; public LayerMask ground = ~0, obstacles = ~0; public float cameraDistance = 15f;
        public UnityEvent onEnter = new UnityEvent(), onExit = new UnityEvent();

        public bool Jedzie { get { return driving; } }
        public TruckMotion Motion { get; } = new TruckMotion();

        bool driving, busy, inCab, help = true; float yaw, pitch, orbitYaw, orbitPitch, near, helpUntil, note; string message; float[] wheelY = new float[4]; float trailerY; Vector3 camLocal; Quaternion camRot; Transform camParent; Renderer[] bodyParts; DemoPlayer demo;
        readonly RaycastHit[] rays = new RaycastHit[16]; readonly Collider[] hits = new Collider[24]; GUIStyle big, small;

        void Awake() { if (!truck) truck = GetComponent<CoalTruck>(); if (!cab) cab = GetComponent<TruckCab>(); }
        float K { get { return transform.lossyScale.y; } }

        void Update()
        {
            if (busy) return;
            if (!driving) { near = Near() ? Time.time + .1f : near; if (near > Time.time && PlantInput.InteractDown) StartCoroutine(Enter()); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); TruckKeys.Apply(truck, dt); Look(); if (PlantInput.Pressed('V')) View(!inCab); if (PlantInput.Pressed('O')) help = !help;
            Vector2 m = PlantInput.Drive; Motion.Controls(dt, m.y, m.x, PlantInput.Brake, truck.silnik, truck.Load, truck.Lift > 2f); truck.Hamuje = Motion.Braking; Move(dt);
            if (Mathf.Abs(Motion.Steer) > .25f) turned = true; else if (turned && Mathf.Abs(Motion.Steer) < .05f) { turned = false; truck.kierunkowskaz = 0; }      // kierunkowskaz odbija po zakręcie
            if (PlantInput.InteractDown) { if (Mathf.Abs(Motion.Speed) > .4f) Say("Najpierw się zatrzymaj"); else StartCoroutine(Leave()); }
        }
        bool turned; float search;
        static CharacterController[] Everyone()
        {
#if UNITY_2023_1_OR_NEWER
            return FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
#else
            return FindObjectsOfType<CharacterController>();
#endif
        }

        bool Near()
        {
            if (truck.State != TruckState.Reczne || truck.sterowaneZZewnatrz || !stepLeft) return false;
            if (!player) { if (Time.time < search) return false; search = Time.time + .5f; float best = 12f * K; foreach (var c in Everyone()) { float d = Vector3.Distance(c.transform.position, stepLeft.position); if (c.enabled && d < best) { best = d; player = c; } } if (!player) return false; }
            Vector3 v = player.transform.position - stepLeft.position; v.y *= .5f; return player.enabled && v.magnitude < reach * K;
        }

        // ------------------------------------------------------------------ wsiadanie i wysiadanie
        /// <summary>Wsiada bez podchodzenia, np. na żądanie misji.</summary>
        public void Wsiadz(CharacterController gracz) { if (driving || busy) return; player = gracz; if (truck.State != TruckState.Reczne) truck.Przejmij(); StartCoroutine(Enter()); }

        IEnumerator Enter()
        {
            busy = true; if (!view) view = player.GetComponentInChildren<Camera>(); if (!view) view = Camera.main; demo = player.GetComponent<DemoPlayer>(); Pause(true); player.enabled = false;
            if (view) { camParent = view.transform.parent; camLocal = view.transform.localPosition; camRot = view.transform.localRotation; view.transform.SetParent(null, true); }
            bodyParts = player.GetComponentsInChildren<Renderer>(); truck.Drzwi(0, true); yield return new WaitForSeconds(.55f);
            Vector3 from = view ? view.transform.position : Vector3.zero; Quaternion turn = view ? view.transform.rotation : Quaternion.identity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { float q = t * t * (3f - 2f * t); if (view) { Vector3 p = Vector3.Lerp(from, eye.position, q); p += -transform.right * (Mathf.Sin(q * Mathf.PI) * .35f * K); view.transform.SetPositionAndRotation(p, Quaternion.Slerp(turn, transform.rotation, q)); } yield return null; }
            player.transform.SetParent(seat, true); player.transform.localPosition = Vector3.zero; player.transform.rotation = transform.rotation; foreach (var r in bodyParts) if (r) r.enabled = false;
            truck.Drzwi(0, false); yield return new WaitForSeconds(.45f); truck.silnik = true; Begin(); driving = true; busy = false; yaw = pitch = 0f; View(startInCab); helpUntil = Time.time + 14f; onEnter.Invoke();
        }

        void Begin()
        {
            float k = K; Vector3 p = transform.position; Motion.X = p.x / k; Motion.Z = p.z / k; Motion.Yaw = truck.Kierunek * Mathf.Deg2Rad; Motion.TrailerYaw = truck.KierunekNaczepy * Mathf.Deg2Rad; Motion.Speed = Motion.Steer = 0f;
            for (int i = 0; i < 4; i++) wheelY[i] = p.y; trailerY = p.y;
        }

        IEnumerator Leave()
        {
            Transform way = Free(stepLeft) ? stepLeft : Free(stepRight) ? stepRight : null; if (!way) { Say("Przy drzwiach nie ma miejsca"); yield break; }
            busy = true; driving = false; int side = way == stepLeft ? 0 : 1; if (cab) cab.WKabinie = false; truck.Hamuje = false; truck.Klakson = false; truck.Drzwi(side, true); yield return new WaitForSeconds(.5f);
            Vector3 spot = way.position; float y; if (Ground(spot, spot.y, out y)) spot.y = y; spot.y += .05f; Vector3 from = view ? view.transform.position : spot; Quaternion turn = view ? view.transform.rotation : Quaternion.identity; Quaternion face = Quaternion.Euler(0, truck.Kierunek, 0); Vector3 to = spot + Vector3.up * camLocal.y;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { float q = t * t * (3f - 2f * t); if (view) view.transform.SetPositionAndRotation(Vector3.Lerp(from, to, q), Quaternion.Slerp(turn, face, q)); yield return null; }
            player.transform.SetParent(null, true); player.transform.SetPositionAndRotation(spot, face); foreach (var r in bodyParts) if (r) r.enabled = true;
            if (view) { view.transform.SetParent(camParent, false); view.transform.localPosition = camLocal; view.transform.localRotation = camRot; }
            player.enabled = true; Pause(false); truck.silnik = false; truck.Drzwi(side, false); busy = false; onExit.Invoke();
        }

        void Pause(bool on) { if (demo) demo.enabled = !on; foreach (var b in pauseWhileDriving) if (b) b.enabled = !on; }

        bool Free(Transform t)
        {
            if (!t) return false; Vector3 p = t.position; float y, k = K; if (!Ground(p, transform.position.y, out y)) return false; p.y = y; int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .5f * k, p + Vector3.up * 1.5f * k, .3f * k, hits, obstacles, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (hits[i] && !Mine(hits[i].transform)) return false; return true;
        }

        // ------------------------------------------------------------------ jazda
        bool Mine(Transform t) { return t.IsChildOf(transform) || (player && t.IsChildOf(player.transform)); }

        bool Ground(Vector3 p, float level, out float y)
        {
            float k = K; y = level; int n = Physics.RaycastNonAlloc(new Vector3(p.x, level + 1.3f * k, p.z), Vector3.down, rays, 40f * k, ground, QueryTriggerInteraction.Ignore); bool ok = false; float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++) { var h = rays[i]; if (!h.collider || h.normal.y < .5f || Mine(h.collider.transform) || (h.rigidbody && !h.rigidbody.isKinematic)) continue; if (h.point.y > best) { best = h.point.y; ok = true; } }
            if (ok) y = best; return ok;
        }

        void Move(float dt)
        {
            float k = K; TruckMotion.Pose next = Motion.Next(dt); Vector3 at = new Vector3(next.x * k, transform.position.y, next.z * k); Quaternion head = Quaternion.Euler(0, next.yaw * Mathf.Rad2Deg, 0), back = Quaternion.Euler(0, next.trailerYaw * Mathf.Rad2Deg, 0);
            if (Mathf.Abs(Motion.Speed) > .001f && Blocked(at, head, back)) { if (Mathf.Abs(Motion.Speed) > 1.5f) Say("Przeszkoda"); Motion.Stop(); next = Motion.Next(dt); } else if (Motion.Folded) { Say("Naczepa oparła się o kabinę, podjedź do przodu"); Motion.Stop(); } else Motion.Accept(next);
            at = new Vector3(Motion.X * k, 0, Motion.Z * k); head = Quaternion.Euler(0, Motion.Yaw * Mathf.Rad2Deg, 0); back = Quaternion.Euler(0, Motion.TrailerYaw * Mathf.Rad2Deg, 0);

            // Koła stoją na podłożu: cztery punkty ciągnika i oś naczepy.
            for (int i = 0; i < 4; i++) { float y; Vector3 w = at + head * new Vector3((i & 1) == 0 ? -1.05f : 1.05f, 0, i < 2 ? 0f : TruckMotion.Wheelbase) * k; Ground(w, wheelY[i], out y); wheelY[i] = Mathf.Lerp(wheelY[i], y, 1f - Mathf.Exp(-28f * dt)); }
            float rear = (wheelY[0] + wheelY[1]) * .5f, front = (wheelY[2] + wheelY[3]) * .5f, roll = (wheelY[0] - wheelY[1] + wheelY[2] - wheelY[3]) * .5f; at.y = rear;
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan2(front - rear, TruckMotion.Wheelbase * k) * Mathf.Rad2Deg, 0, -Mathf.Atan2(roll, 2.1f * k) * Mathf.Rad2Deg);
            Vector3 pin = at + head * Vector3.forward * (TruckMotion.Kingpin * k), axle = pin - back * Vector3.forward * (TruckMotion.TrailerBase * k); float ty; Ground(axle, trailerY, out ty); trailerY = Mathf.Lerp(trailerY, ty, 1f - Mathf.Exp(-28f * dt));
            truck.Prowadz(at, Motion.Yaw * Mathf.Rad2Deg, Motion.Steer * Mathf.Rad2Deg, tilt, -Mathf.Atan2(pin.y - trailerY, TruckMotion.TrailerBase * k) * Mathf.Rad2Deg);
        }

        /// <summary>Czy nadwozie albo naczepa weszłyby w ścianę. Dół pudła jest nad krawężnikami.</summary>
        bool Blocked(Vector3 at, Quaternion head, Quaternion back)
        {
            float k = K; Vector3 pin = at + head * Vector3.forward * (TruckMotion.Kingpin * k);
            bool now = Hit(at + head * new Vector3(0, 2f, 2.05f) * k, new Vector3(1.20f, 1.3f, 3.02f) * k, head) || Hit(pin + back * new Vector3(0, 2f, -4.15f) * k, new Vector3(1.20f, 1.3f, 5.1f) * k, back); if (!now) return false;
            // Jeśli auto już teraz czegoś dotyka, pozwól odjechać w stronę, w której dotyka mniej.
            Vector3 o = transform.position; Quaternion h0 = Quaternion.Euler(0, truck.Kierunek, 0), b0 = Quaternion.Euler(0, truck.KierunekNaczepy, 0); Vector3 p0 = o + h0 * Vector3.forward * (TruckMotion.Kingpin * k);
            bool was = Hit(o + h0 * new Vector3(0, 2f, 2.05f) * k, new Vector3(1.20f, 1.3f, 3.02f) * k, h0) || Hit(p0 + b0 * new Vector3(0, 2f, -4.15f) * k, new Vector3(1.20f, 1.3f, 5.1f) * k, b0); return !was;
        }

        bool Hit(Vector3 c, Vector3 half, Quaternion q)
        {
            int n = Physics.OverlapBoxNonAlloc(c, half, hits, q, obstacles, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var h = hits[i]; if (!h || Mine(h.transform) || h.GetType().Name == "TerrainCollider" || (h.attachedRigidbody && !h.attachedRigidbody.isKinematic)) continue; return true; }
            return false;
        }

        // ------------------------------------------------------------------ kamera
        void View(bool inside) { inCab = inside; if (cab) cab.WKabinie = inside; if (!inside) { orbitYaw = truck.Kierunek; orbitPitch = 14f; } else yaw = pitch = 0f; }

        void Look()
        {
            Vector2 d = PlantInput.Look; if (inCab) { yaw = Mathf.Clamp(yaw + d.x, -150f, 150f); pitch = Mathf.Clamp(pitch - d.y, -60f, 55f); } else { orbitYaw += d.x; orbitPitch = Mathf.Clamp(orbitPitch - d.y, -4f, 70f); }
        }

        void LateUpdate()
        {
            if (!driving || busy || !view) return; if (inCab) { view.transform.SetPositionAndRotation(eye.position, transform.rotation * Quaternion.Euler(pitch, yaw, 0)); return; }
            float k = K; Vector3 c = transform.position + Quaternion.Euler(0, truck.Kierunek, 0) * new Vector3(0, 2.8f, -1f) * k; Quaternion q = Quaternion.Euler(orbitPitch, orbitYaw, 0); float far = cameraDistance * k;
            int n = Physics.SphereCastNonAlloc(c, .25f * k, q * Vector3.back, rays, far, obstacles, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (rays[i].collider && rays[i].distance > .01f && !Mine(rays[i].collider.transform)) far = Mathf.Min(far, Mathf.Max(3f * k, rays[i].distance));
            view.transform.SetPositionAndRotation(c + q * Vector3.back * far, q);
        }

        // ------------------------------------------------------------------ napisy
        void Say(string s) { message = s; note = Time.time + 2.5f; }

        void OnGUI()
        {
            if (!showHud || (!driving && near < Time.time && note < Time.time)) return; float k = Screen.height / 1080f; if (big == null) { big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight }; small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter }; } big.fontSize = Mathf.RoundToInt(44 * k); small.fontSize = Mathf.RoundToInt(22 * k); float w = Screen.width, h = Screen.height;
            if (!driving) { if (near >= Time.time && !busy) Text(new Rect(0, h - 170 * k, w, 40 * k), PlantInput.NaPadzie ? "[Y] wsiądź do ciężarówki" : "[E] wsiądź do ciężarówki", small); }
            else
            {
                if (!inCab) Text(new Rect(0, h - 110 * k, w - 50 * k, 70 * k), Mathf.RoundToInt(Mathf.Abs(Motion.Speed) * 3.6f) + " km/h", big);
                bool pad = PlantInput.NaPadzie; if (help && Time.time < helpUntil || !help && Time.time > helpUntil) { Text(new Rect(0, h - 86 * k, w, 34 * k), pad ? "Lewa gałka kierownica   RT gaz   LT hamulec i cofanie   RB ręczny   X widok   Y wysiądź" : "WASD jazda   Spacja ręczny   V widok   E wysiądź   O pomoc", small); Text(new Rect(0, h - 54 * k, w, 34 * k), pad ? TruckKeys.PomocPad : TruckKeys.Pomoc, small); }
            }
            if (note > Time.time) Text(new Rect(0, h - 210 * k, w, 40 * k), message, small);
        }

        static void Text(Rect r, string s, GUIStyle st) { var c = GUI.color; GUI.color = new Color(0, 0, 0, .75f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st); GUI.color = c; GUI.Label(r, s, st); }
    }
}
