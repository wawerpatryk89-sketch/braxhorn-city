using UnityEngine;

namespace Crimson
{
    /// <summary>
    /// Exhaust fumes from both tail pipes. Light vapour at idle, more and darker smoke with throttle, a dark puff when the
    /// engine fires up or the driver stabs the throttle, and a flame with every overrun pop. At speed the wind tears it apart.
    /// </summary>
    public class RoadsterExhaust : MonoBehaviour
    {
        public RoadsterController car;
        public RoadsterAudio sound;
        public Transform[] pipes;
        public Material smoke, flame;

        [Header("Look")]
        [Range(0, 3)] public float amount = 1f;
        public Color vapour = new Color(0.86f, 0.87f, 0.89f, 0.16f);
        public Color loaded = new Color(0.42f, 0.41f, 0.41f, 0.26f);
        public Color puff = new Color(0.20f, 0.19f, 0.19f, 0.42f);
        [Tooltip("Seconds after the start with thicker white vapour.")] public float coldTime = 25f;
        public bool flames = true;

        ParticleSystem[] fumes, fire; Light[] flash; float[] carry; float load, runTime, lastGas, flashTime;

        void Awake()
        {
            if (!car) car = GetComponentInParent<RoadsterController>(); if (!sound) sound = GetComponentInChildren<RoadsterAudio>();
            int n = pipes == null ? 0 : pipes.Length; fumes = new ParticleSystem[n]; fire = new ParticleSystem[n]; flash = new Light[n]; carry = new float[n];
            for (int i = 0; i < n; i++)
            {
                fumes[i] = Fumes(pipes[i]); fire[i] = Fire(pipes[i]);
                var g = new GameObject("Exhaust flash"); g.transform.SetParent(pipes[i], false); g.transform.position += -car.transform.forward * 0.15f;
                flash[i] = g.AddComponent<Light>(); flash[i].type = LightType.Point; flash[i].color = new Color(1f, 0.55f, 0.18f); flash[i].range = 2.2f; flash[i].intensity = 0; flash[i].enabled = false;
            }
        }

        void OnEnable() { if (car) car.EngineStarted += OnStart; if (sound) sound.Popped += OnPop; }
        void OnDisable() { if (car) car.EngineStarted -= OnStart; if (sound) sound.Popped -= OnPop; }

        ParticleSystem New(string n, Transform at, Material m, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(at, false); g.transform.rotation = Quaternion.LookRotation(-car.transform.forward, car.transform.up);
            var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.playOnAwake = false; main.loop = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0; main.scalingMode = ParticleSystemScalingMode.Local;
            var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;            // everything is emitted by script
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingFudge = -5;
            return p;
        }

        ParticleSystem Fumes(Transform at)
        {
            var p = New("Exhaust fumes", at, smoke, 400); var main = p.main; main.gravityModifier = -0.018f;
            var sheet = p.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 2; sheet.numTilesY = 2; sheet.animation = ParticleSystemAnimationType.WholeSheet; sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f); sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.16f, 0, 2.4f), new Keyframe(0.35f, 0.62f), new Keyframe(1, 1f)));
            var col = p.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.07f), new GradientAlphaKey(0.55f, 0.35f), new GradientAlphaKey(0, 1) }); col.color = g;
            var drag = p.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 0.35f; drag.dampen = 0.09f;
            var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var noise = p.noise; noise.enabled = true; noise.strength = 0.16f; noise.frequency = 0.7f; noise.scrollSpeed = 0.35f; noise.quality = ParticleSystemNoiseQuality.Medium;
            p.Play(); return p;
        }

        ParticleSystem Fire(Transform at)
        {
            var p = New("Exhaust flame", at, flame, 40);
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(0.3f, 1f), new Keyframe(1, 0.25f)));
            var col = p.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.75f, 0.85f, 1f), 0), new GradientColorKey(new Color(1f, 0.75f, 0.4f), 0.25f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0, 1) }); col.color = g;
            p.Play(); return p;
        }

        void Emit(int i, int count, Color c, float speed, float size, float life)
        {
            if (!fumes[i] || count <= 0) return; Vector3 back = -car.transform.forward, right = car.transform.right, up = car.transform.up, v = car.Body ? car.Body.GetPointVelocity(pipes[i].position) : Vector3.zero;
            for (int k = 0; k < count; k++)
            {
                var e = new ParticleSystem.EmitParams
                {
                    position = pipes[i].position + right * Random.Range(-0.045f, 0.045f) + up * Random.Range(-0.02f, 0.02f) + v * (Time.deltaTime * Random.value),
                    velocity = v * 0.55f + back * (speed * Random.Range(0.75f, 1.25f)) + right * Random.Range(-0.18f, 0.18f) + up * Random.Range(-0.05f, 0.16f),
                    startSize = size * Random.Range(0.75f, 1.25f), startLifetime = life * Random.Range(0.75f, 1.2f), startColor = c, rotation = Random.Range(0f, 360f)
                };
                fumes[i].Emit(e, 1);
            }
        }

        void OnStart() { runTime = -1f; }

        void OnPop()
        {
            if (!flames || fire.Length == 0) return; int i = Random.Range(0, fire.Length); Vector3 back = -car.transform.forward, v = car.Body ? car.Body.GetPointVelocity(pipes[i].position) : Vector3.zero;
            for (int k = 0; k < 6; k++)
                fire[i].Emit(new ParticleSystem.EmitParams { position = pipes[i].position + back * (0.03f + k * 0.035f), velocity = v + back * Random.Range(1.5f, 4f), startSize = Random.Range(0.13f, 0.26f) * (1 - k * 0.09f), startLifetime = Random.Range(0.06f, 0.11f), startColor = Color.white, rotation = Random.Range(0f, 360f) }, 1);
            Emit(i, 4, puff, 3f, 0.55f, 0.9f); flash[i].enabled = true; flash[i].intensity = 3.5f; flashTime = 0.07f;
        }

        void Update()
        {
            if (!car || fumes.Length == 0) return; float dt = Time.deltaTime; if (dt <= 0) return;
            if (flashTime > 0 && (flashTime -= dt) <= 0) foreach (var l in flash) { l.intensity = 0; l.enabled = false; }
            bool fired = runTime < 0 && car.EngineOn; if (fired) { runTime = 0; for (int i = 0; i < pipes.Length; i++) Emit(i, 14, puff, 2.6f, 0.9f, 1.8f); }
            if (!car.EngineOn) { lastGas = 0; return; }
            runTime += dt; load = Mathf.Lerp(load, car.EngineLoad, 1 - Mathf.Exp(-9f * dt)); float rpm01 = Mathf.Clamp01(car.Rpm / 7000f), speed01 = Mathf.Clamp01(car.SpeedKmh / 110f), cold = Mathf.Clamp01(1 - runTime / Mathf.Max(1f, coldTime));
            if (car.EngineLoad - lastGas > 0.45f && car.Rpm > 900f) for (int i = 0; i < pipes.Length; i++) Emit(i, Mathf.RoundToInt(5 * amount), puff, 2.5f + 4f * rpm01, 0.75f, 1.2f);
            lastGas = Mathf.Lerp(lastGas, car.EngineLoad, 1 - Mathf.Exp(-5f * dt));

            float rate = (12f + 10f * cold + 55f * load * Mathf.Lerp(0.4f, 1f, rpm01)) * amount * Mathf.Lerp(1f, 1.5f, speed01);
            Color c = Color.Lerp(vapour, loaded, load * 0.85f); c.a *= Mathf.Lerp(1f + 1.2f * cold, 0.45f, speed01);
            float exit = Mathf.Lerp(0.9f, 7f, rpm01 * (0.35f + 0.65f * load)), size = Mathf.Lerp(0.62f, 1.05f, load) * (1 + 0.35f * cold), life = Mathf.Lerp(1.9f, 0.75f, speed01);
            for (int i = 0; i < pipes.Length; i++) { carry[i] += rate * dt; int k = Mathf.Min(12, (int)carry[i]); carry[i] -= k; Emit(i, k, c, exit, size, life); }
        }
    }
}
