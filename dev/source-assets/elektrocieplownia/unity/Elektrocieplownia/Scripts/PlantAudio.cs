using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elektrocieplownia
{
    public enum PlantSoundKind { Stale, Zasilanie, Para, Wiatr }

    /// <summary>
    /// Dźwięk zakładu. Wiatr głośnieje z prędkością, syk idzie za upustem pary,
    /// a maszyny cichną i zwalniają po odcięciu zasilania.
    /// </summary>
    public class PlantAudio : MonoBehaviour
    {
        [Serializable] public class Sound
        {
            public AudioSource source; public PlantSoundKind kind; [Range(0, 1)] public float volume = .6f; public float minDistance = 5f, maxDistance = 100f, pitch = 1f;
            public SteamPlume plume;
            [Tooltip("Źródło stoi w hali: na zewnątrz słychać je przez ściany.")] public bool indoor;
        }

        [Range(0, 1)] public float masterVolume = 1f;
        public List<Sound> sounds = new List<Sound>();

        [Header("Hala (do tłumienia dźwięku przez ściany)")]
        public Transform hall; public Vector3 hallSize = new Vector3(116, 22, 34);
        [Range(0, 1)] public float throughWalls = .25f;

        [Header("Zdarzenia")]
        public AudioSource events, siren;
        public AudioClip valve, powerOff, powerOn, objectiveDone;
        [Tooltip("Jak długo wyje syrena po odcięciu zasilania. 0 = bez syreny.")] public float sirenSeconds = 18f;

        float power = 1f, inside, sirenLeft; bool wasPowered = true; AudioListener ear; PowerPlantMission mission;

        void Start()
        {
            foreach (var s in sounds)
            {
                if (!s.source || !s.source.clip) continue;
                var a = s.source; a.loop = true; a.dopplerLevel = 0f; a.volume = 0f;
                if (s.kind != PlantSoundKind.Wiatr) Falloff(a, s.minDistance, s.maxDistance);
                a.Play(); a.time = UnityEngine.Random.value * a.clip.length * .95f;      // dwa takie same źródła nie grają w fazie
            }
            if (siren) { Falloff(siren, 60f, 1200f); siren.loop = true; siren.volume = 0f; }
            wasPowered = !PlantNight.Instance || PlantNight.Instance.powered; power = wasPowered ? 1f : 0f;
        }

        void OnEnable() { mission = GetComponent<PowerPlantMission>(); if (mission) mission.ObjectiveCompleted += OnObjective; }
        void OnDisable() { if (mission) mission.ObjectiveCompleted -= OnObjective; }

        /// <summary>Spadek jak w naturze (min/odległość), ale do zera na końcu zasięgu.</summary>
        static void Falloff(AudioSource a, float min, float max)
        {
            var c = new AnimationCurve();
            for (int i = 0; i <= 16; i++) { float u = i / 16f; u *= u; c.AddKey(u, Mathf.Min(1f, min / Mathf.Max(min, u * max)) * (1f - u * u)); }
            a.minDistance = min; a.maxDistance = max; a.rolloffMode = AudioRolloffMode.Custom; a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, c);
        }

        void OnObjective(MissionObjective o)
        {
            bool turned = o.effect == ObjectiveEffect.UpustPary || o.effect == ObjectiveEffect.ZakrecPare;
            if (turned && valve && o.point) AudioSource.PlayClipAtPoint(valve, o.point.position, masterVolume);
            if (objectiveDone && events) events.PlayOneShot(objectiveDone, .5f * masterVolume);
        }

        void Update()
        {
            float dt = Time.deltaTime; bool on = !PlantNight.Instance || PlantNight.Instance.powered;
            if (on != wasPowered)
            {
                wasPowered = on; var clip = on ? powerOn : powerOff; if (clip && events) events.PlayOneShot(clip, .9f * masterVolume);
                if (!on) sirenLeft = sirenSeconds; else sirenLeft = 0f;
            }
            power = Mathf.MoveTowards(power, on ? 1f : 0f, dt * .35f);
            if (!ear || !ear.isActiveAndEnabled) { var c = Camera.main; ear = c ? c.GetComponent<AudioListener>() : null; }
            bool isIn = false;
            if (ear && hall) { Vector3 p = hall.InverseTransformPoint(ear.transform.position); isIn = Mathf.Abs(p.x) < hallSize.x * .5f && Mathf.Abs(p.z) < hallSize.z * .5f && p.y > -1f && p.y < hallSize.y; }
            inside = Mathf.MoveTowards(inside, isIn ? 1f : 0f, dt * 1.5f);

            float wind = PlantWind.Instance ? PlantWind.Instance.Velocity.magnitude : 0f;
            foreach (var s in sounds)
            {
                if (!s.source) continue;
                float v = s.volume, pitch = s.pitch;
                if (s.kind == PlantSoundKind.Zasilanie) { v *= power; pitch *= Mathf.Lerp(.45f, 1f, power); }
                else if (s.kind == PlantSoundKind.Para) { float o = s.plume ? s.plume.output : 1f; v *= Mathf.Clamp01(o * .55f); pitch *= Mathf.Lerp(.9f, 1.15f, o / 3f); }
                else if (s.kind == PlantSoundKind.Wiatr) { float k = Mathf.Clamp01(wind / 16f); v *= Mathf.Lerp(.06f, 1f, k); pitch *= Mathf.Lerp(.82f, 1.25f, k); }
                v *= s.indoor ? Mathf.Lerp(throughWalls, 1f, inside) : Mathf.Lerp(1f, throughWalls, inside);
                float a = 1f - Mathf.Exp(-4f * dt); s.source.volume = Mathf.Lerp(s.source.volume, v * masterVolume, a); s.source.pitch = Mathf.Lerp(s.source.pitch, pitch, a);
            }
            if (siren)
            {
                sirenLeft -= dt; float t = sirenLeft > 0f ? .75f * masterVolume * Mathf.Lerp(1f, throughWalls, inside) : 0f;
                siren.volume = Mathf.MoveTowards(siren.volume, t, dt * .5f);
                if (sirenLeft > 0f && !siren.isPlaying) siren.Play(); else if (sirenLeft <= 0f && siren.volume <= 0f && siren.isPlaying) siren.Stop();
            }
        }
    }
}
