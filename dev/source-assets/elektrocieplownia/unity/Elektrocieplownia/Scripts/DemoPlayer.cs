using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Elektrocieplownia
{
    /// <summary>Działa ze starym Input Managerem i z nowym Input System.</summary>
    public static class PlantInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static bool On(Key k) { return Keyboard.current != null && Keyboard.current[k].isPressed; }
        static bool Hit(Key k) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }
        public static Vector2 Move { get { return new Vector2((On(Key.D) ? 1 : 0) - (On(Key.A) ? 1 : 0), (On(Key.W) ? 1 : 0) - (On(Key.S) ? 1 : 0)); } }
        public static Vector2 Look { get { return Mouse.current != null ? Mouse.current.delta.ReadValue() * .08f : Vector2.zero; } }
        public static bool Run { get { return On(Key.LeftShift); } }
        public static bool Up { get { return On(Key.Space); } }
        public static bool Down { get { return On(Key.LeftCtrl); } }
        public static bool InteractDown { get { return Hit(Key.E); } }
        public static bool FlyDown { get { return Hit(Key.F); } }
        public static bool NightDown { get { return Hit(Key.N); } }
        public static bool WindLeftDown { get { return Hit(Key.Z); } }
        public static bool WindRightDown { get { return Hit(Key.X); } }
#else
        public static Vector2 Move { get { return new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0)); } }
        public static Vector2 Look { get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 1.6f; } }
        public static bool Run { get { return Input.GetKey(KeyCode.LeftShift); } }
        public static bool Up { get { return Input.GetKey(KeyCode.Space); } }
        public static bool Down { get { return Input.GetKey(KeyCode.LeftControl); } }
        public static bool InteractDown { get { return Input.GetKeyDown(KeyCode.E); } }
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
