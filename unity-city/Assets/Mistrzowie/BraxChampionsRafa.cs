using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW 5.12 — the reef under the city's sea and its fish (owner: "w morzu rafy koralowe itd, jak zanurkuję, by coś
// się tam działo, ryby powinny pływać też", "tak, daj rafę koralową z licencją", "niektórym rybom trzeba dodać ruch, płaszczkę
// też mam bez ruchu"). Built by BraxChampionsRafaBuild from the owner's licensed models (Assets/Source/Mistrzowie/Rafa,
// rafa.json): the corals, sponges, plants and rocks stand on the bed in reef patches; the fish swim here.
//  - nothing of it is drawn above the water (the sea's surface is opaque): the corals' renderers are on only while the
//    camera is under the sea (BraxChampionsPodWoda.PodMorzem) and within zasieg of a patch, the fish are drawn only then;
//  - every school circles its patch on its own slow way (round, a little up and down), its fish keep their places in it
//    and weave a little; a ray glides low over the bed on a wide loop. The bodies bend in the shader (Braxhorn/ChampionsRyba:
//    the tail's wave, the ray's wings) - no skeleton, no new animation;
//  - drawn with GPU instancing, a call per species, school and material, no shadows; the same schools every run (seeded).
public sealed class BraxChampionsRafa : MonoBehaviour
{
    [System.Serializable]
    public sealed class Gatunek
    {
        public string nazwa;
        public GameObject animowany;
        public Mesh siatka;                    // head +z, centred, real size (world units)
        public Material[] materialy = new Material[0];
        public bool plaszczka;
        public int ileWLawicy = 12;
        public float promienLawicy = 2f;        // world units: how far a fish keeps from its school's middle
        public float predkosc = 1f;             // world units / s along the school's way
        public float orbitaMin = 6f, orbitaMax = 11f, wysMin = 1f, wysMax = 3f;   // world units round / over the patch's bed
        public float lawicNaPlame = .7f;        // the share of the patches with a school of it
    }
    public Gatunek[] gatunki = new Gatunek[0];
    public Vector3[] plamy = new Vector3[0];    // the reef patches' middles (world, on the bed)
    public float powierzchnia;                  // the sea's level (world y): no fish over 0.6 units under it
    public Renderer[] koralowce = new Renderer[0];
    public float zasieg = 150f;

    sealed class Lawica
    {
        public Gatunek g; public Vector3 srodek; public float orbita, w, faza, wys;
        public Vector3[] miejsce; public float[] skala, falowanie; public Matrix4x4[] m;
    }
    readonly List<Lawica> lawice = new List<Lawica>();
    bool widac = true; Transform kam;
    public int ostatnioRyb;

    void Start()
    {
        var los = new System.Random(4242);
        float R() => (float)los.NextDouble();
        for (int i = 0; i < plamy.Length; i++)
            foreach (var g in gatunki)
            {
                if (!g.siatka || g.materialy == null || g.materialy.Length == 0) continue;
                if (R() > g.lawicNaPlame) continue;
                int n = g.plaszczka ? 1 : Mathf.Max(1, g.ileWLawicy);
                var l = new Lawica
                {
                    g = g, srodek = plamy[i], orbita = Mathf.Lerp(g.orbitaMin, g.orbitaMax, R()), faza = R() * 6.2832f,
                    wys = Mathf.Lerp(g.wysMin, g.wysMax, R()), miejsce = new Vector3[n], skala = new float[n], falowanie = new float[n], m = new Matrix4x4[n]
                };
                l.w = g.predkosc / Mathf.Max(.5f, l.orbita) * (R() < .5f ? -1f : 1f);
                for (int k = 0; k < n; k++)
                {
                    var s = new Vector3(R() * 2f - 1f, (R() * 2f - 1f) * .5f, R() * 2f - 1f);
                    l.miejsce[k] = (s.sqrMagnitude > 1f ? s.normalized : s) * g.promienLawicy;
                    l.skala[k] = .85f + .3f * R(); l.falowanie[k] = R() * 6.2832f;
                }
                lawice.Add(l);
            }
        Pokaz(false);
        Debug.Log("MISTRZOWIE_RAFA patches=" + plamy.Length + " corals=" + koralowce.Length + " species=" + gatunki.Length + " schools=" + lawice.Count);
    }

    void Pokaz(bool tak)
    {
        if (widac == tak) return;
        widac = tak;
        foreach (var r in koralowce) if (r) r.enabled = tak;
    }

    void LateUpdate()
    {
        if (!kam) { var c = Camera.main; if (!c) return; kam = c.transform; }
        var p = kam.position; bool blisko = false;
        foreach (var s in plamy) if ((s - p).sqrMagnitude < zasieg * zasieg) { blisko = true; break; }
        Pokaz(BraxChampionsPodWoda.PodMorzem && blisko);
        ostatnioRyb = 0;
        // A single original animated school/rig of each type follows the nearest visible patch.
        if (plamy.Length > 0)
        {
            var centre = plamy[0];
            foreach (var patch in plamy)
                if ((patch - p).sqrMagnitude < (centre - p).sqrMagnitude) centre = patch;
            for (int i = 0; i < gatunki.Length; i++)
            {
                var model = gatunki[i].animowany;
                if (!model) continue;
                if (model.activeSelf != widac) model.SetActive(widac);
                if (!widac) continue;
                float radius = 2.2f + i * .7f;
                float angle = Time.time * gatunki[i].predkosc / radius + i * 2.4f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(angle) * radius, 1.3f + .27f * i, Mathf.Sin(angle) * radius);
                pos.y = Mathf.Min(pos.y, powierzchnia - .8f);
                model.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle))));
                ostatnioRyb++;
            }
        }
        if (!widac) return;
        float t = Time.time, gora = powierzchnia - .6f;
        foreach (var l in lawice)
        {
            if ((l.srodek - p).sqrMagnitude > zasieg * zasieg) continue;
            // the school's way round its patch: a slow ellipse, up and down a little; the ray low over the bed
            float a = t * l.w + l.faza, r = l.orbita;
            var c = l.srodek + new Vector3(Mathf.Cos(a) * r, l.wys + Mathf.Sin(a * .7f + l.faza) * (l.g.plaszczka ? .1f : .35f), Mathf.Sin(a) * r * .75f);
            if (c.y > gora) c.y = gora;
            var kier = new Vector3(-Mathf.Sin(a) * r, Mathf.Cos(a * .7f + l.faza) * .7f * (l.g.plaszczka ? .1f : .35f), Mathf.Cos(a) * r * .75f) * Mathf.Sign(l.w);
            var rot = Quaternion.LookRotation(kier.sqrMagnitude > 1e-6f ? kier.normalized : Vector3.forward, Vector3.up);
            int n = l.miejsce.Length;
            for (int k = 0; k < n; k++)
            {
                // each fish keeps its place in the school and weaves a little round it
                float f = t * .9f + l.falowanie[k];
                var w = new Vector3(Mathf.Sin(f) * .25f, Mathf.Sin(f * 1.3f) * .12f, Mathf.Cos(f * .8f) * .25f) * l.g.promienLawicy * .4f;
                var pos = c + rot * (l.miejsce[k] + w);
                if (pos.y > gora) pos.y = gora;
                var q = rot * Quaternion.Euler(0f, Mathf.Sin(f * 1.7f) * 9f, 0f);
                l.m[k] = Matrix4x4.TRS(pos, q, Vector3.one * l.skala[k]);
            }
            var g = l.g;
            for (int s = 0; s < g.siatka.subMeshCount && s < g.materialy.Length; s++)
                if (g.materialy[s]) Graphics.DrawMeshInstanced(g.siatka, s, g.materialy[s], l.m, n, null, ShadowCastingMode.Off, false, gameObject.layer, null, LightProbeUsage.Off);
            ostatnioRyb += n;
        }
    }
}
