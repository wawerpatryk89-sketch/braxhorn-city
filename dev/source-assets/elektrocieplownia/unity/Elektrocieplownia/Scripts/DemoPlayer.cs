using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elektrocieplownia
{
    /// <summary>Działa ze starym Input Managerem i z nowym Input System.</summary>
    public static class PlantInput
    {
        // ------------------------------------------------------------------ pad (Xbox / PlayStation)
        //  lewa gałka ruch i kierownica, prawa gałka rozglądanie, RT gaz, LT hamulec i cofanie, RB hamulec ręczny, Y wsiądź / wysiądź, X widok, LB klakson
        //  krzyżak: góra światła, lewo / prawo kierunkowskazy, dół awaryjne, B wycieraczki
        //  z przytrzymanym Select: krzyżak góra / dół wanna, lewo halogeny, prawo lampy robocze, B kogut, A silnik
#if ENABLE_INPUT_SYSTEM
        static Gamepad P { get { return Gamepad.current; } }
        static Vector2 PadMove { get { return P != null ? Dead(P.leftStick.ReadValue()) : Vector2.zero; } }
        static Vector2 PadLook { get { return P != null ? Dead(P.rightStick.ReadValue()) * 130f * Time.unscaledDeltaTime : Vector2.zero; } }
        static float PadPedals { get { return P != null ? P.rightTrigger.ReadValue() - P.leftTrigger.ReadValue() : 0f; } }
        static bool PadHeld(Pad b) { if (!PadWlaczony) return false; var c = Ctl(b); return c != null && c.isPressed; }
        static bool PadHit(Pad b) { if (!PadWlaczony) return false; var c = Ctl(b); return c != null && c.wasPressedThisFrame; }
        static UnityEngine.InputSystem.Controls.ButtonControl Ctl(Pad b)
        {
            var p = P; if (p == null) return null;
            switch (b) { case Pad.A: return p.buttonSouth; case Pad.B: return p.buttonEast; case Pad.X: return p.buttonWest; case Pad.Y: return p.buttonNorth; case Pad.LB: return p.leftShoulder; case Pad.RB: return p.rightShoulder; case Pad.Select: return p.selectButton; case Pad.Gora: return p.dpad.up; case Pad.Dol: return p.dpad.down; case Pad.Lewo: return p.dpad.left; default: return p.dpad.right; }
        }
#else
        // Stary Input bez własnych osi: lewa gałka i przyciski. Spusty i krzyżak wymagają nowego Input System.
        static Vector2 PadMove { get { return Dead(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"))); } }
        static Vector2 PadLook { get { return Vector2.zero; } }
        static float PadPedals { get { return 0f; } }
        static KeyCode Code(Pad b) { switch (b) { case Pad.A: return KeyCode.JoystickButton0; case Pad.B: return KeyCode.JoystickButton1; case Pad.X: return KeyCode.JoystickButton2; case Pad.Y: return KeyCode.JoystickButton3; case Pad.LB: return KeyCode.JoystickButton4; case Pad.RB: return KeyCode.JoystickButton5; case Pad.Select: return KeyCode.JoystickButton6; default: return KeyCode.None; } }
        static bool PadHeld(Pad b) { return PadWlaczony && Input.GetKey(Code(b)); }
        static bool PadHit(Pad b) { return PadWlaczony && Input.GetKeyDown(Code(b)); }
#endif
        /// <summary>Czy gracz ostatnio używał pada. Od tego zależy, które podpowiedzi widać na ekranie.</summary>
        public static bool NaPadzie { get { bool pad = PadMove != Vector2.zero || PadLook != Vector2.zero || Mathf.Abs(PadPedals) > .05f || PadHeld(Pad.Y) || PadHeld(Pad.X) || PadHeld(Pad.Select), keys = Keys != Vector2.zero || Mouse2.sqrMagnitude > .01f || KeyHeld('E'); if (pad != keys) onPad = pad; return onPad; } }
        static bool onPad;
        /// <summary>Wyłącz, gdy gra sama obsługuje pada i te przyciski robią w niej coś innego.</summary>
        public static bool PadWlaczony = true;
        enum Pad { A, B, X, Y, LB, RB, Select, Gora, Dol, Lewo, Prawo }
        static Vector2 Dead(Vector2 v) { float m = v.magnitude; return m < .15f ? Vector2.zero : v / m * Mathf.Min(1f, (m - .15f) / .85f); }
        static bool Chord(Pad b, bool select) { return PadHit(b) && PadHeld(Pad.Select) == select; }
        static bool PadPressed(char c)
        {
            switch (c)
            {
                case 'L': return Chord(Pad.Gora, false); case 'Z': return Chord(Pad.Lewo, false); case 'C': return Chord(Pad.Prawo, false); case 'X': return Chord(Pad.Dol, false); case 'J': return Chord(Pad.B, false); case 'V': return Chord(Pad.X, false);
                case 'K': return Chord(Pad.Lewo, true); case 'G': return Chord(Pad.Prawo, true); case 'B': return Chord(Pad.B, true); case 'I': return Chord(Pad.A, true);
            }
            return false;
        }
        static bool PadKept(char c) { switch (c) { case 'H': return PadHeld(Pad.LB); case 'T': return PadHeld(Pad.Select) && PadHeld(Pad.Gora); case 'Y': return PadHeld(Pad.Select) && PadHeld(Pad.Dol); } return false; }
        /// <summary>Jazda: x kierownica, y gaz (+) albo hamulec i cofanie (-). Klawiatura i pad razem.</summary>
        public static Vector2 Drive { get { Vector2 k = Keys, p = PadMove; float y = PadPedals; return new Vector2(Mathf.Clamp(k.x + p.x, -1f, 1f), Mathf.Clamp(k.y + (Mathf.Abs(y) > .03f ? y : p.y), -1f, 1f)); } }
        /// <summary>Litera od A do Z: trzymana albo wciśnięta w tej klatce. Pad ma te same funkcje, opis wyżej.</summary>
        public static bool Held(char c) { return KeyHeld(c) || PadKept(c); }
        public static bool Pressed(char c) { return KeyPressed(c) || PadPressed(c); }
        public static Vector2 Move { get { return Vector2.ClampMagnitude(Keys + PadMove, Keys == Vector2.zero ? 1f : 1.4143f); } }
        public static Vector2 Look { get { return Mouse2 + PadLook; } }
        public static bool InteractDown { get { return KeyPressed('E') || PadHit(Pad.Y); } }
        /// <summary>Spacja, a na padzie RB: w aucie hamulec ręczny.</summary>
        public static bool Brake { get { return Up || PadHeld(Pad.RB); } }

        // ------------------------------------------------------------------ klawiatura i mysz
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static bool On(Key k) { return Keyboard.current != null && Keyboard.current[k].isPressed; }
        static bool Hit(Key k) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }
        static bool KeyHeld(char c) { return On(Key.A + (c - 'A')); }
        static bool KeyPressed(char c) { return Hit(Key.A + (c - 'A')); }
        static Vector2 Keys { get { return new Vector2((On(Key.D) ? 1 : 0) - (On(Key.A) ? 1 : 0), (On(Key.W) ? 1 : 0) - (On(Key.S) ? 1 : 0)); } }
        static Vector2 Mouse2 { get { return Mouse.current != null ? Mouse.current.delta.ReadValue() * .08f : Vector2.zero; } }
        public static bool Run { get { return On(Key.LeftShift); } }
        public static bool Up { get { return On(Key.Space); } }
        public static bool Down { get { return On(Key.LeftCtrl); } }
        public static bool FlyDown { get { return Hit(Key.F); } }
        public static bool NightDown { get { return Hit(Key.N); } }
        public static bool WindLeftDown { get { return Hit(Key.Z); } }
        public static bool WindRightDown { get { return Hit(Key.X); } }
#else
        static bool KeyHeld(char c) { return Input.GetKey(KeyCode.A + (c - 'A')); }
        static bool KeyPressed(char c) { return Input.GetKeyDown(KeyCode.A + (c - 'A')); }
        static Vector2 Keys { get { return new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0)); } }
        static Vector2 Mouse2 { get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 1.6f; } }
        public static bool Run { get { return Input.GetKey(KeyCode.LeftShift); } }
        public static bool Up { get { return Input.GetKey(KeyCode.Space); } }
        public static bool Down { get { return Input.GetKey(KeyCode.LeftControl); } }
        public static bool FlyDown { get { return Input.GetKeyDown(KeyCode.F); } }
        public static bool NightDown { get { return Input.GetKeyDown(KeyCode.N); } }
        public static bool WindLeftDown { get { return Input.GetKeyDown(KeyCode.Z); } }
        public static bool WindRightDown { get { return Input.GetKeyDown(KeyCode.X); } }
#endif
    }

    /// <summary>
    /// Gracz testowy do sceny demo. WASD + mysz, Shift bieg, Spacja skok, E użyj,
    /// F lot, N dzień/noc, Z/X obrót wiatru. We własnej grze podmień na swojego gracza.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DemoPlayer : MonoBehaviour
    {
        public Transform head;
        public float walk = 4.5f, run = 9f, fly = 45f, jump = 5f;
        public AudioClip[] steps = new AudioClip[0];
        CharacterController body; float pitch, vy, stride; bool flying; AudioSource feet; int lastStep;

        void Start() { body = GetComponent<CharacterController>(); feet = gameObject.AddComponent<AudioSource>(); feet.spatialBlend = 0f; feet.playOnAwake = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        void Steps(float speed)
        {
            if (steps == null || steps.Length == 0 || !body.isGrounded || speed < .5f) { stride = 0f; return; }
            stride += speed * Time.deltaTime; if (stride < (speed > walk + 1f ? 2.6f : 1.7f)) return;
            stride = 0f; lastStep = (lastStep + Random.Range(1, Mathf.Max(2, steps.Length))) % steps.Length;
            feet.pitch = Random.Range(.92f, 1.08f); feet.PlayOneShot(steps[lastStep], speed > walk + 1f ? .55f : .35f);
        }

        void Update()
        {
            Vector2 look = PlantInput.Look, mv = Vector2.ClampMagnitude(PlantInput.Move, 1f);
            transform.Rotate(0f, look.x, 0f); pitch = Mathf.Clamp(pitch - look.y, -88f, 88f); head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            if (PlantInput.FlyDown) { flying = !flying; body.enabled = !flying; vy = 0f; }
            if (flying)
            {
                Vector3 d = head.forward * mv.y + head.right * mv.x + Vector3.up * ((PlantInput.Up ? 1 : 0) - (PlantInput.Down ? 1 : 0));
                transform.position += d * (fly * (PlantInput.Run ? 3f : 1f) * Time.deltaTime);
            }
            else
            {
                if (body.isGrounded) vy = PlantInput.Up ? jump : -2f; else vy -= 15f * Time.deltaTime;
                Vector3 v = (transform.forward * mv.y + transform.right * mv.x) * (PlantInput.Run ? run : walk); v.y = vy; body.Move(v * Time.deltaTime);
                Steps(new Vector2(body.velocity.x, body.velocity.z).magnitude);
            }
            if (PlantInput.NightDown && PlantNight.Instance) PlantNight.Instance.SetHour(PlantNight.Night > .5f ? 11f : 21f);
            if (PlantWind.Instance) { if (PlantInput.WindLeftDown) PlantWind.Instance.TurnWind(-45f); if (PlantInput.WindRightDown) PlantWind.Instance.TurnWind(45f); }
        }
    }
}
