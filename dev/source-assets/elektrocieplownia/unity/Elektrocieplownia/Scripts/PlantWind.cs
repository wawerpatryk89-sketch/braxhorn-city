using System;
using UnityEngine;

namespace Elektrocieplownia
{
    /// <summary>Jeden wiatr dla całej sceny. Para, misja i opcjonalny WindZone czytają go stąd.</summary>
    [DefaultExecutionOrder(-100)]
    public class PlantWind : MonoBehaviour
    {
        public static PlantWind Instance { get; private set; }

        [Header("Wiatr")]
        [Tooltip("Skąd wieje, w stopniach. 0 = od +Z, 90 = od +X.")]
        [Range(0, 360)] public float directionFrom = 250f;
        [Tooltip("Prędkość na wysokości 10 m [m/s]. Wyżej wieje mocniej.")]
        [Range(0, 25)] public float speed = 5f;
        [Range(0, 1)] public float gustiness = .25f;

        [Header("Samoczynna zmiana")]
        public bool autoChange = true;
        [Tooltip("Co ile sekund losowany jest nowy kierunek i siła.")]
        public float changeEvery = 75f;
        [Range(0, 180)] public float maxTurn = 90f;
        public Vector2 speedRange = new Vector2(2f, 10f);

        [Header("Opcjonalnie: wiatr dla drzew i trawy")]
        public WindZone windZone;

        /// <summary>Wywoływane, gdy zaczyna się zmiana: (nowy kierunek, nowa prędkość).</summary>
        public event Action<float, float> WindChanging;

        public Vector3 Velocity { get; private set; }
        float fromA, fromB, speedA, speedB, t = 1f, duration = 1f, timer;

        void OnEnable() { Instance = this; timer = changeEvery; Recompute(); }
        void OnDisable() { if (Instance == this) Instance = null; }

        /// <summary>Płynnie zmienia wiatr. Do wywołania z misji, Timeline albo UnityEvent.</summary>
        public void SetWind(float newDirectionFrom, float newSpeed, float seconds)
        {
            fromA = directionFrom; fromB = directionFrom + Mathf.DeltaAngle(directionFrom, newDirectionFrom);
            speedA = speed; speedB = Mathf.Max(0f, newSpeed); duration = Mathf.Max(.01f, seconds); t = 0f;
            WindChanging?.Invoke(Mathf.Repeat(newDirectionFrom, 360f), speedB);
        }

        public void TurnWind(float degrees) { SetWind(directionFrom + degrees, speed, 6f); }

        /// <summary>Prędkość wiatru na podanej wysokości nad ziemią.</summary>
        public Vector3 VelocityAt(float height) { return Velocity * Mathf.Pow(Mathf.Max(height, 1.5f) / 10f, .16f); }

        /// <summary>Czy punkt leży z wiatrem od źródła (np. czy para z zaworu idzie na gracza).</summary>
        public bool IsDownwind(Vector3 source, Vector3 point, float halfAngle = 35f)
        {
            Vector3 d = point - source; d.y = 0;
            return Velocity.sqrMagnitude > .04f && Vector3.Angle(Velocity, d) <= halfAngle;
        }

        void Update()
        {
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / duration);
                float s = t * t * (3f - 2f * t);
                directionFrom = Mathf.Repeat(Mathf.Lerp(fromA, fromB, s), 360f); speed = Mathf.Lerp(speedA, speedB, s);
            }
            else if (autoChange && (timer -= Time.deltaTime) <= 0f)
            {
                timer = changeEvery * UnityEngine.Random.Range(.7f, 1.3f);
                SetWind(directionFrom + UnityEngine.Random.Range(-maxTurn, maxTurn), UnityEngine.Random.Range(speedRange.x, speedRange.y), 14f);
            }
            Recompute();
        }

        void Recompute()
        {
            WindMath.Velocity(directionFrom, speed, gustiness, Time.time, out float x, out float z);
            Velocity = new Vector3(x, 0f, z);
            if (windZone == null) return;
            if (Velocity.sqrMagnitude > .01f) windZone.transform.rotation = Quaternion.LookRotation(Velocity);
            windZone.windMain = Velocity.magnitude * .12f; windZone.windTurbulence = gustiness;
        }

        void OnDrawGizmos()
        {
            WindMath.Velocity(directionFrom, Mathf.Max(speed, 1f), 0f, 0f, out float x, out float z);
            Vector3 v = new Vector3(x, 0, z), p = transform.position + Vector3.up * 20f, e = p + v * 6f;
            Gizmos.color = Color.cyan; Gizmos.DrawLine(p, e);
            Gizmos.DrawLine(e, e + Quaternion.Euler(0, 150, 0) * v.normalized * 8f); Gizmos.DrawLine(e, e + Quaternion.Euler(0, -150, 0) * v.normalized * 8f);
        }
    }
}
