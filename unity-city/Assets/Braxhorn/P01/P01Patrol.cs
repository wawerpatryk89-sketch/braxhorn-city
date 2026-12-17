using UnityEngine;

namespace Braxhorn.P01
{
    // Animation and audio only. The game's existing water controller owns the hull.
    [DisallowMultipleComponent]
    [AddComponentMenu("BRAXHORN/P-01 Patrol")]
    public sealed class P01Patrol : MonoBehaviour
    {
        [Header("Sygnały")]
        public bool beacons = true;
        public bool navigation = true;
        public bool siren = false;
        [Header("Napęd i ster")]
        [Tooltip("Prędkość animacji śrub w obrotach na minutę. Wpisz zero, aby zatrzymać.")]
        [Range(-300f, 300f)] public float portRPM = 90f;
        [Range(-300f, 300f)] public float starboardRPM = 90f;
        [Range(-1f, 1f)] public float helm;
        public bool motorAudio = true;
        [Header("Węzły modelu")]
        public Transform portProp, starboardProp, wheel, cameraAnchor;
        public Renderer portLED, starboardLED, portNav, starboardNav;
        public AudioSource sirenSound, motors;
        public Light portLight, starboardLight;
        [Tooltip("Opcjonalna poświata w otoczeniu. Może zwiększyć obciążenie telefonu.")]
        public bool areaLight = false;
        Quaternion restWheel;
        float cycle;

        void Awake()
        {
            if (wheel) restWheel = wheel.localRotation;
        }

        static void Toggle(Renderer target, bool value)
        {
            if (target && target.enabled != value) target.enabled = value;
        }
        static void Toggle(Light target, bool value)
        {
            if (target && target.enabled != value) target.enabled = value;
        }
        static void Sound(AudioSource channel, bool active)
        {
            if (!channel || !channel.clip || !channel.isActiveAndEnabled) return;
            if (active && !channel.isPlaying) channel.Play();
            if (!active && channel.isPlaying) channel.Stop();
        }
        void ApplySignals()
        {
            bool left = beacons && cycle < 0.375f;
            bool right = beacons && cycle >= 0.5f && cycle < 0.875f;
            Toggle(portLED, left);
            Toggle(starboardLED, right);
            Toggle(portLight, areaLight && left);
            Toggle(starboardLight, areaLight && right);
            Toggle(portNav, navigation);
            Toggle(starboardNav, navigation);
            Sound(sirenSound, siren);
            float rpm = (Mathf.Abs(portRPM) + Mathf.Abs(starboardRPM)) * 0.5f;
            if (motors) motors.pitch = Mathf.Clamp(0.68f + rpm / 281.25f, 0.68f, 1.75f);
            Sound(motors, motorAudio && rpm > 0.1f);
        }
        void OnEnable()
        {
            cycle = 0f;
            ApplySignals();
        }
        void OnDisable()
        {
            Toggle(portLED, false);
            Toggle(starboardLED, false);
            Toggle(portNav, false);
            Toggle(starboardNav, false);
            Toggle(portLight, false);
            Toggle(starboardLight, false);
            Sound(sirenSound, false);
            Sound(motors, false);
        }
        void Update()
        {
            float dt = Time.deltaTime;
            cycle = Mathf.Repeat(cycle + dt, 1f);
            ApplySignals();
            Vector3 axis = transform.forward;
            if (portProp) portProp.Rotate(axis, -6f * portRPM * dt, Space.World);
            if (starboardProp) starboardProp.Rotate(axis, 6f * starboardRPM * dt, Space.World);
            if (wheel)
            {
                Vector3 steeringAxis = transform.TransformDirection(new Vector3(0f, 0.333f, -0.943f)).normalized;
                Quaternion baseRotation = wheel.parent ? wheel.parent.rotation * restWheel : restWheel;
                wheel.rotation = Quaternion.AngleAxis(-135f * Mathf.Clamp(helm, -1f, 1f), steeringAxis) * baseRotation;
            }
        }
        // These public methods can be bound to Unity UI buttons, toggles and sliders.
        public void SetBeacons(bool enabledValue) { beacons = enabledValue; }
        public void ToggleBeacons() { beacons = !beacons; }
        public void SetNavigation(bool enabledValue) { navigation = enabledValue; }
        public void SetSiren(bool enabledValue) { siren = enabledValue; }
        public void ToggleSiren() { siren = !siren; }
        public void SetHelm(float value) { helm = Mathf.Clamp(value, -1f, 1f); }
        public void SetPortRPM(float value) { portRPM = Mathf.Clamp(value, -300f, 300f); }
        public void SetStarboardRPM(float value) { starboardRPM = Mathf.Clamp(value, -300f, 300f); }
        public void SetRPM(float value) { SetPortRPM(value); SetStarboardRPM(value); }
        public void StopMotors() { SetRPM(0f); }
    }
}
