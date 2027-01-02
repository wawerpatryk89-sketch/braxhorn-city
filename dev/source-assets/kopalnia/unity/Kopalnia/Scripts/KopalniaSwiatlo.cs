using UnityEngine;
using UnityEngine.Rendering;
using Elektrocieplownia;

namespace Kopalnia
{
    /// <summary>
    /// Światło kopalni. Pod ziemią gaśnie słońce i niebo, zostają lampy i czołówka gracza. Świecą tylko lampy najbliżej kamery, na placu dopiero po zmroku.
    /// Zmiany słońca i nieba trwają jedną klatkę: na początku następnej wraca to, co ustawił system dnia i nocy gry.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public class KopalniaSwiatlo : MonoBehaviour
    {
        public Light[] lampyPodZiemia = new Light[0], lampyNaPlacu = new Light[0]; public Renderer[] podziemie = new Renderer[0]; public float mocPodZiemia = 1.3f, mocNaPlacu = 1.6f, zasieg = 9f, zasiegNaPlacu = 24f;
        [Tooltip("Ile lamp pod ziemią świeci naraz i ile z nich rzuca cień.")] public int ileLamp = 10, ileCieni = 2; public float odleglosc = 46f;
        public Material szkloLamp, szkloNaPlacu, okna; [ColorUsage(false, true)] public Color blask = new Color(7f, 5.2f, 3.2f), blaskOkien = new Color(1.6f, 1.1f, .6f);
        [Tooltip("Gdy nie ma prądu, co trzecia lampa świeci słabo na czerwono i pokazuje drogę do wyjścia. 0 = zupełna ciemność.")][Range(0, 1)] public float awaryjne = .16f; public Color kolorAwaryjny = new Color(1f, .16f, .07f);
        [Header("Ciemność pod ziemią")] public Transform szyb; public Transform upadowa; public float glebokoscPelna = 6f; public bool gasSlonce = true, czolowka = true; public float mocCzolowki = 2.2f; [Range(0, 1)] public float resztkaNieba = .03f; public Color mgla = new Color(.010f, .010f, .012f);
        [Header("Dźwięk")] public AudioSource krople; public AudioSource las; public float glosnoscKropli = .6f, glosnoscLasu = .5f;

        /// <summary>0 na powierzchni, 1 pod ziemią: gdzie jest kamera.</summary>
        public float Glebokosc { get; private set; }
        float prad = 1f, szukaj; Camera kam; Light czolo; int[] kolej; float[] dal; Color[] barwy; Material mg, mp, mo; static readonly int Emisja = Shader.PropertyToID("_EmissionColor");
        bool zmienione; Light slonce; float sI, aI, rI, fD, fS, fE; bool fog; FogMode fM; Color a0, a1, a2, fC; SphericalHarmonicsL2 sh; AmbientMode tryb; float K { get { return transform.lossyScale.y; } }

        void Start()
        {
            mg = Wlasny(szkloLamp); mp = Wlasny(szkloNaPlacu); mo = Wlasny(okna); kolej = new int[lampyPodZiemia.Length]; dal = new float[lampyPodZiemia.Length]; barwy = new Color[kolej.Length]; for (int i = 0; i < kolej.Length; i++) { kolej[i] = i; if (lampyPodZiemia[i]) barwy[i] = lampyPodZiemia[i].color; }
            foreach (var l in lampyPodZiemia) if (l) { l.range = zasieg * K; l.enabled = false; } foreach (var l in lampyNaPlacu) if (l) l.range = zasiegNaPlacu * K;
            // Skała nie dostaje światła nieba. Sonda odbić z prefabu (czarna) robi to samo z odbiciami.
            var ciemno = new SphericalHarmonicsL2(); ciemno.AddAmbientLight(new Color(.012f, .011f, .010f)); var b = new MaterialPropertyBlock(); var jedna = new[] { ciemno };
            foreach (var r in podziemie) if (r) { r.lightProbeUsage = LightProbeUsage.CustomProvided; r.GetPropertyBlock(b); b.CopySHCoefficientArraysFrom(jedna); r.SetPropertyBlock(b); }
            foreach (var a in new[] { krople, las }) if (a) { a.loop = true; a.volume = 0f; a.Play(); }
        }
        Material Wlasny(Material m) { if (!m) return null; var c = new Material(m); foreach (var r in GetComponentsInChildren<Renderer>(true)) { var a = r.sharedMaterials; bool hit = false; for (int i = 0; i < a.Length; i++) if (a[i] == m) { a[i] = c; hit = true; } if (hit) r.sharedMaterials = a; } return c; }
        void OnDestroy() { foreach (var m in new[] { mg, mp, mo }) if (m) Destroy(m); if (czolo) Destroy(czolo.gameObject); }
        void OnDisable() { Oddaj(); if (czolo) czolo.enabled = false; }

        // Update innego obiektu z najniższym numerem kolejności oddaje ustawienia, zanim zacznie się klatka gry.
        void Awake() { var p = gameObject.GetComponent<KopalniaSwiatloPoczatek>(); if (!p) p = gameObject.AddComponent<KopalniaSwiatloPoczatek>(); p.swiatlo = this; }
        internal void Oddaj()
        {
            if (!zmienione) return; zmienione = false; if (slonce) slonce.intensity = sI; RenderSettings.reflectionIntensity = rI; RenderSettings.fog = fog; RenderSettings.fogMode = fM; RenderSettings.fogDensity = fD; RenderSettings.fogStartDistance = fS; RenderSettings.fogEndDistance = fE; RenderSettings.fogColor = fC;
            if (tryb == AmbientMode.Skybox || tryb == AmbientMode.Custom) { RenderSettings.ambientIntensity = aI; RenderSettings.ambientProbe = sh; } else { RenderSettings.ambientSkyColor = a0; RenderSettings.ambientEquatorColor = a1; RenderSettings.ambientGroundColor = a2; }
        }

        float Liczglebokosc(Vector3 p)
        {
            Vector3 q = transform.InverseTransformPoint(p); if (q.y > 1f || q.x < 46f || q.x > 124f || q.z < -24f || q.z > 74f) return 0f; float g = Mathf.Clamp01((-q.y - .2f) / glebokoscPelna); if (upadowa && Mathf.Abs(q.z - upadowa.localPosition.z) < 4f && q.x > 52f) g = Mathf.Max(g, Mathf.Clamp01((q.x - 54f) / 16f)); return g;
        }

        void LateUpdate()
        {
            if (!kam || !kam.isActiveAndEnabled) { if (Time.time < szukaj) return; szukaj = Time.time + .25f; kam = Camera.main; if (!kam) return; }
            float dt = Time.deltaTime; var kop = KopalniaWegla.Instance; prad = Mathf.MoveTowards(prad, !kop || kop.prad ? 1f : 0f, dt * 2.5f); float noc = CoalTruck.Noc; Vector3 oko = kam.transform.position; Glebokosc = Liczglebokosc(oko);
            Lampy(oko); float plac = prad * Mathf.Clamp01(noc * 1.6f); foreach (var l in lampyNaPlacu) if (l) { bool on = plac > .01f && (l.transform.position - oko).sqrMagnitude < 160f * 160f * K * K; l.enabled = on; l.intensity = mocNaPlacu * plac; }
            if (mg) mg.SetColor(Emisja, blask * Mathf.Max(.002f, prad)); if (mp) mp.SetColor(Emisja, blask * Mathf.Max(.002f, plac)); if (mo) mo.SetColor(Emisja, blaskOkien * Mathf.Max(.002f, prad * Mathf.Lerp(.06f, 1f, noc)));
            if (krople) krople.volume = glosnoscKropli * Glebokosc; if (las) las.volume = glosnoscLasu * (1f - Glebokosc) * Mathf.Clamp01(1.4f - Vector3.Distance(transform.InverseTransformPoint(oko), new Vector3(10, 0, 0)) / 160f);
            Ciemnosc(); Czolowka(dt); if (!PlantNight.Instance) { var sun = RenderSettings.sun; PlantNight.OswietlPare(sun, sun ? -sun.transform.forward : Vector3.up); }
        }

        void Lampy(Vector3 oko)
        {
            for (int i = 0; i < kolej.Length; i++) dal[i] = lampyPodZiemia[kolej[i]] ? (lampyPodZiemia[kolej[i]].transform.position - oko).sqrMagnitude : float.MaxValue;
            for (int i = 1; i < kolej.Length; i++) { float d = dal[i]; int o = kolej[i], j = i - 1; while (j >= 0 && dal[j] > d) { dal[j + 1] = dal[j]; kolej[j + 1] = kolej[j]; j--; } dal[j + 1] = d; kolej[j + 1] = o; }
            float m = odleglosc * odleglosc * K * K; int cien = 0;
            for (int i = 0; i < kolej.Length; i++)
            {
                var l = lampyPodZiemia[kolej[i]]; if (!l) continue; float a = kolej[i] % 3 == 0 ? awaryjne * (1f - prad) : 0f; bool on = i < (prad > .5f ? ileLamp : ileLamp * 2) && dal[i] < m && prad + a > .01f; l.enabled = on; if (!on) continue; if (barwy != null) l.color = Color.Lerp(kolorAwaryjny, barwy[kolej[i]], prad); float krawedz = Mathf.Clamp01((m - dal[i]) / (m * .3f)); if (i == ileLamp - 1 || i == ileLamp - 2) krawedz *= .5f; l.intensity = mocPodZiemia * (prad + a) * krawedz;
                bool c = cien < ileCieni && Glebokosc > .2f; if (c) cien++; var s = c ? LightShadows.Soft : LightShadows.None; if (l.shadows != s) { l.shadows = s; l.shadowStrength = .9f; l.shadowBias = .04f; l.shadowNormalBias = .3f; }
            }
        }

        void Ciemnosc()
        {
            Oddaj(); float g = Glebokosc; if (g <= .001f) return; float z = Mathf.Lerp(1f, resztkaNieba, g * (2f - g)); zmienione = true;
            slonce = RenderSettings.sun; if (slonce) { sI = slonce.intensity; if (gasSlonce) slonce.intensity = sI * Mathf.Clamp01(1f - g * 1.15f); }
            rI = RenderSettings.reflectionIntensity; RenderSettings.reflectionIntensity = rI * z; tryb = RenderSettings.ambientMode;
            if (tryb == AmbientMode.Skybox || tryb == AmbientMode.Custom) { aI = RenderSettings.ambientIntensity; sh = RenderSettings.ambientProbe; RenderSettings.ambientProbe = sh * z; }
            else { a0 = RenderSettings.ambientSkyColor; a1 = RenderSettings.ambientEquatorColor; a2 = RenderSettings.ambientGroundColor; RenderSettings.ambientSkyColor = a0 * z; RenderSettings.ambientEquatorColor = a1 * z; RenderSettings.ambientGroundColor = a2 * z; }
            fog = RenderSettings.fog; fM = RenderSettings.fogMode; fD = RenderSettings.fogDensity; fS = RenderSettings.fogStartDistance; fE = RenderSettings.fogEndDistance; fC = RenderSettings.fogColor; if (fog) RenderSettings.fogColor = Color.Lerp(fC, mgla, g);
        }

        void Czolowka(float dt)
        {
            if (!czolowka) { if (czolo) czolo.enabled = false; return; }
            if (!czolo) { var go = new GameObject("Czołówka górnika"); czolo = go.AddComponent<Light>(); czolo.type = LightType.Spot; czolo.spotAngle = 62f; czolo.innerSpotAngle = 22f; czolo.color = new Color(1f, .95f, .86f); czolo.shadows = LightShadows.None; }
            czolo.enabled = Glebokosc > .05f; if (!czolo.enabled) return; czolo.range = 26f * K; czolo.intensity = mocCzolowki * Glebokosc; czolo.transform.position = kam.transform.position + kam.transform.up * (.14f * K); czolo.transform.rotation = Quaternion.Slerp(czolo.transform.rotation, kam.transform.rotation, 1f - Mathf.Exp(-14f * dt));
        }
    }

    /// <summary>Pomocnik: na samym początku klatki oddaje słońce i niebo, które na koniec poprzedniej przygasiło KopalniaSwiatlo.</summary>
    [DefaultExecutionOrder(-32000)]
    [AddComponentMenu("")]
    public class KopalniaSwiatloPoczatek : MonoBehaviour { internal KopalniaSwiatlo swiatlo; void Update() { if (swiatlo) swiatlo.Oddaj(); } }
}
