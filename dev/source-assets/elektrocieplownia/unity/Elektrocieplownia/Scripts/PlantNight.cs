using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elektrocieplownia
{
    /// <summary>
    /// Pora dnia i zasilanie. Po zmroku zapala światła przeszkodowe, latarnie i okna.
    /// Masz własny system dnia i nocy? Wyłącz "controlSun": skrypt tylko odczyta wysokość Twojego słońca.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlantNight : MonoBehaviour
    {
        public static PlantNight Instance { get; private set; }
        public static float Night { get; private set; }
        public static Vector3 SunDirection { get; private set; } = Vector3.up;
        /// <summary>Ciepła łuna z placu, która od spodu podświetla parę.</summary>
        public static float YardGlow { get; private set; }

        [Header("Słońce")]
        public Light sun;
        public bool controlSun = true;
        [Range(0, 24)] public float hour = 20.5f;
        [Tooltip("Ile minut gry mija w ciągu sekundy. 0 = czas stoi.")]
        public float minutesPerSecond = 0f;
        public float sunIntensity = 1.25f, moonIntensity = .09f;

        [Header("Oświetlenie zakładu")]
        public bool powered = true;
        public Light[] yardLights = new Light[0];
        public Light[] indoorLights = new Light[0];
        public float yardIntensity = 2.2f, indoorIntensity = 1.6f;
        [Tooltip("Materiały, które świecą: okna, klosze, lampy przeszkodowe, ekrany.")]
        public Material windowMaterial, lampMaterial, beaconMaterial, screenMaterial;
        [ColorUsage(false, true)] public Color windowGlow = new Color(1.5f, 1.5f, 1.5f), lampGlow = new Color(5f, 3.9f, 2.6f), beaconGlow = new Color(4f, .1f, .05f), screenGlow = new Color(.5f, 1.4f, 1.1f);

        Material win, lamp, beacon, screen, sky; float power = 1f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), SunDir = Shader.PropertyToID("_ECSunDir"), SunCol = Shader.PropertyToID("_ECSunColor"),
            SkyUp = Shader.PropertyToID("_ECSkyUp"), SkySide = Shader.PropertyToID("_ECSkySide"), FogCol = Shader.PropertyToID("_ECFogColor"), FogPar = Shader.PropertyToID("_ECFogParams");

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; if (win) { Destroy(win); Destroy(lamp); Destroy(beacon); Destroy(screen); } if (sky) Destroy(sky); }

        void Start()
        {
            if (!sun) sun = RenderSettings.sun;
            win = Instance_(windowMaterial); lamp = Instance_(lampMaterial); beacon = Instance_(beaconMaterial); screen = Instance_(screenMaterial);
            var map = new Dictionary<Material, Material>(); Add(map, windowMaterial, win); Add(map, lampMaterial, lamp); Add(map, beaconMaterial, beacon); Add(map, screenMaterial, screen);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials; bool hit = false;
                for (int i = 0; i < m.Length; i++) if (m[i] && map.TryGetValue(m[i], out var x)) { m[i] = x; hit = true; }
                if (hit) r.sharedMaterials = m;
            }
            if (controlSun && RenderSettings.skybox) { sky = new Material(RenderSettings.skybox); RenderSettings.skybox = sky; }
            power = powered ? 1f : 0f; Apply();
        }

        static Material Instance_(Material m) { return m ? new Material(m) : null; }
        static void Add(Dictionary<Material, Material> d, Material a, Material b) { if (a && b) d[a] = b; }

        public void SetPower(bool on) { powered = on; foreach (var o in ObstacleLights.All) o.SetPower(on); }
        public void SetHour(float h) { hour = Mathf.Repeat(h, 24f); }

        /// <summary>
        /// Czas z gry, jak w wieży zegarowej i tablicy walk. Od pierwszego wywołania o nocy decyduje godzina (19:00-6:00),
        /// a nie wysokość słońca w scenie. Można wołać co klatkę.
        /// </summary>
        public void UstawCzasGry(float godzina) { hour = Mathf.Repeat(godzina, 24f); gameClock = true; }
        bool gameClock;

        void Update()
        {
            if (minutesPerSecond != 0f) hour = Mathf.Repeat(hour + Time.deltaTime * minutesPerSecond / 60f, 24f);
            power = Mathf.MoveTowards(power, powered ? 1f : 0f, Time.deltaTime * 3f);
            Apply();
        }

        public void Apply()
        {
            float elev;
            if (controlSun)
            {
                float a = (hour - 6f) / 12f * Mathf.PI; elev = Mathf.Sin(a) * 38f;           // zimowe, niskie słońce
                float az = (hour / 24f) * 360f; bool day = elev > -4f;
                if (sun)
                {
                    float e = day ? Mathf.Max(elev, 1f) : 34f; sun.transform.rotation = Quaternion.Euler(e, day ? az + 180f : az + 20f, 0f);
                    float k = Mathf.Clamp01((elev + 4f) / 12f); sun.intensity = day ? sunIntensity * k : moonIntensity;
                    sun.color = day ? Color.Lerp(new Color(1f, .5f, .25f), new Color(1f, .93f, .84f), Mathf.Clamp01(elev / 22f)) : new Color(.62f, .74f, 1f);
                }
                float d = Mathf.Clamp01((elev + 7f) / 16f), dusk = Mathf.Clamp01(1f - Mathf.Abs(elev + 1f) / 9f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(.10f, .12f, .18f), new Color(.40f, .50f, .63f), d);
                RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.20f, .19f, .23f), new Color(.42f, .43f, .44f), d) + new Color(.16f, .07f, .03f) * dusk;
                RenderSettings.ambientGroundColor = Color.Lerp(new Color(.07f, .065f, .06f), new Color(.15f, .14f, .12f), d);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .00055f;
                RenderSettings.fogColor = Color.Lerp(new Color(.19f, .185f, .22f), new Color(.60f, .66f, .71f), d) + new Color(.20f, .09f, .04f) * dusk;
                if (sky) { sky.SetFloat("_Exposure", Mathf.Lerp(.10f, 1.15f, d)); sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(.75f, 1.05f, d) + .5f * dusk); sky.SetFloat("_SunSize", day ? .035f : .02f); }
            }
            else elev = sun && sun.isActiveAndEnabled && sun.intensity > .15f ? Mathf.Asin(Mathf.Clamp(-sun.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg : -20f;

            Night = Mathf.Clamp01((6f - elev) / 7f);
            if (gameClock && !controlSun) Night = hour >= 12f ? Mathf.Clamp01((hour - 18.75f) / .5f) : Mathf.Clamp01((6.25f - hour) / .5f);
            SunDirection = sun ? -sun.transform.forward : Vector3.up;
            float on = power * Mathf.Clamp01(Night * 1.5f); YardGlow = on * .12f;
            for (int i = 0; i < yardLights.Length; i++) if (yardLights[i]) { yardLights[i].intensity = yardIntensity * on; yardLights[i].enabled = on > .01f; }
            for (int i = 0; i < indoorLights.Length; i++) if (indoorLights[i]) { indoorLights[i].intensity = indoorIntensity * power; indoorLights[i].enabled = power > .01f; }
            if (win) win.SetColor(Emission, windowGlow * (power * Mathf.Lerp(.12f, 1f, Night)));
            if (lamp) lamp.SetColor(Emission, lampGlow * on);
            if (beacon) beacon.SetColor(Emission, beaconGlow * (Night * power));
            if (screen) screen.SetColor(Emission, screenGlow * power);
            OswietlPare(sun, SunDirection);
        }

        /// <summary>Podaje shaderowi pary i kurzu kolor słońca, nieba i mgły. Woła to zakład, a w kopalni bez elektrowni skrypt KopalniaSwiatlo.</summary>
        public static void OswietlPare(Light sun, Vector3 kierunek)
        {
            bool lin = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Vector4 C(Color c) { c = lin ? c.linear : c; return new Vector4(c.r, c.g, c.b, 1f); }
            Color up, side;
            if (RenderSettings.ambientMode == AmbientMode.Skybox) { dirs[0] = Vector3.up; dirs[1] = Vector3.forward; RenderSettings.ambientProbe.Evaluate(dirs, sh); Shader.SetGlobalVector(SkyUp, sh[0]); Shader.SetGlobalVector(SkySide, sh[1]); }
            else
            {
                up = RenderSettings.ambientMode == AmbientMode.Trilight ? RenderSettings.ambientSkyColor : RenderSettings.ambientLight;
                side = RenderSettings.ambientMode == AmbientMode.Trilight ? RenderSettings.ambientEquatorColor : RenderSettings.ambientLight;
                Shader.SetGlobalVector(SkyUp, C(up)); Shader.SetGlobalVector(SkySide, C(side));
            }
            Shader.SetGlobalVector(SunDir, kierunek);
            Shader.SetGlobalVector(SunCol, sun && sun.isActiveAndEnabled ? C(sun.color) * sun.intensity : Vector4.zero);
            Shader.SetGlobalVector(FogCol, C(RenderSettings.fogColor));
            float mode = !RenderSettings.fog ? 0 : RenderSettings.fogMode == FogMode.Linear ? 1 : RenderSettings.fogMode == FogMode.Exponential ? 2 : 3;
            Shader.SetGlobalVector(FogPar, new Vector4(mode, RenderSettings.fogDensity, RenderSettings.fogStartDistance, RenderSettings.fogEndDistance));
        }
        static readonly Vector3[] dirs = new Vector3[2]; static readonly Color[] sh = new Color[2];
    }
}
