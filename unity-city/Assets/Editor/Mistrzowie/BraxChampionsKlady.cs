using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>THE OWNER'S QUADS (24.11.2026 11:31-11:45: "tu są kłady", "żeby się kręciły, kierownica, żeby się kręciła tak samo",
/// "minimum 4 kłady ... każdy inny kolor"). The encrypted owner pack braxhorn-sklep-klady-01 (unity-tools/mistrzowie/klady/
/// przygotuj_klady.py; staged by install_sklep_modele.py to Assets/Source/Prywatne/Miasto/pojazdy_klady_01) holds each
/// quad cut into a body, four wheels and the handlebar - each part about its own pivot, in real metres, with two far LODs -
/// and the colour maps of six paints. A quad here: the parts under their pivots (a hub per wheel, the front ones the
/// steering knuckles; the bars on their steering axis), the city's PBR material with the paint's colour map, a LODGroup per
/// part, a rigid body, the body's box collider and BraxChampionsKlad (the ride). Without the pack (no KLUCZ) nothing is placed
/// and the build goes on.</summary>
public static class BraxChampionsKlady
{
    public const string Paczka = "pojazdy_klady_01";
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Klady";
    static float K => BraxClaudeOsiedle.K;

    [Serializable] sealed class Lod { public string plik; public int trojkaty; }
    [Serializable] sealed class Czesc { public string nazwa, plik; public float[] pivot; public int trojkaty; public float promien, szerokosc; public float[] os; public Lod[] lody; }
    [Serializable] sealed class Wariant { public string kolor, tekstura; public float farba_udzial; }
    [Serializable] sealed class Model
    {
        public string model, wzor, normal, mr; public float skala, dlugosc, szerokosc, wysokosc, rozstaw_osi, rozstaw_kol;
        public int trojkaty; public float[] siodlo; public Czesc[] czesci; public Wariant[] warianty;
    }
    [Serializable] sealed class Katalog { public string zrodlo, osie; public Model[] modele; }

    /// <summary>The six quads of the rental booth: the utility Rancher in three paints, the sport Raptor in three.</summary>
    public static readonly (string model, string kolor, string napis)[] Flota =
    {
        ("rancher", "czerwony", "KŁAD · CZERWONY"), ("rancher", "niebieski", "KŁAD · NIEBIESKI"), ("rancher", "bialy", "KŁAD · BIAŁY"),
        ("raptor", "limonkowy", "KŁAD · LIMONKOWY"), ("raptor", "pomaranczowy", "KŁAD · POMARAŃCZOWY"), ("raptor", "fioletowy", "KŁAD · FIOLETOWY"),
    };
    // the machines (real): the Rancher 263 kg, ~70 km/h, a calm launch, 4x4; the Raptor 700R 190 kg, ~110 km/h, a hard one.
    // + 90 kg of the rider (hondanews.com 2024 FourTrax Rancher; Yamaha Raptor 700R)
    static (float masa, float vMax, float przysp, bool napedAll, float skok) Osiagi(string model) =>
        model == "raptor" ? (280f, 105f, 5.2f, false, .26f) : (355f, 75f, 3.4f, true, .21f);

    public static bool Jest => BraxMiastoAssety.Jest(Paczka);
    public static int Postawione;
    static Katalog kat;
    static Katalog Kat()
    {
        if (kat != null) return kat;
        string p = BraxMiastoAssety.Baza + Paczka + "/katalog.json";
        if (!File.Exists(p)) return null;
        kat = JsonUtility.FromJson<Katalog>(File.ReadAllText(p));
        return kat;
    }

    static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();
    static Texture2D Tekstura(string nazwa, string ext)
    {
        string p = BraxMiastoAssety.Baza + Paczka + "/_tekstury/" + nazwa + ext;
        if (!File.Exists(p)) return null;
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    // the city's PBR (CityStaticPBR, the sun of every material): the paint's colour map, Tripo's normal map (RGB, glTF's +Y) and
    // its metallic-roughness map as ARM (R = 1: no AO map; G roughness; B metal); both sides (Tripo's thin parts)
    static Material Material(Model m, Wariant w)
    {
        string id = m.model + "_" + w.kolor;
        if (materialy.TryGetValue(id, out var mat) && mat) return mat;
        var kolor = Tekstura(w.tekstura, ".jpg"); var nrm = Tekstura(m.normal, ".jpg"); var arm = Tekstura(m.mr, ".png");
        if (!kolor || !nrm || !arm) throw new InvalidOperationException("quad maps missing: " + id);
        mat = new Material(Shader.Find(BraxCityMaterials.ShaderName)) { name = "Mistrzowie kład " + id, enableInstancing = true };
        mat.SetTexture("_MainTex", kolor); mat.SetTexture("_BumpMap", nrm); mat.SetTexture("_ARM", arm);
        mat.SetFloat("_NormalEncoding", 0f); mat.SetFloat("_Roughness", 1f); mat.SetFloat("_Metallic", 1f); mat.SetFloat("_UseARMForAO", 0f);
        mat.SetFloat("_VertexTint", 0f); mat.SetFloat("_Cull", 0f); mat.SetColor("_Color", Color.white);
        mat.SetVector("_SunDirection", BraxCityMaterials.SunDirection);
        Directory.CreateDirectory(Out + "/Materials");
        string path = Out + "/Materials/klad_" + id + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        materialy[id] = mat; return mat;
    }

    // a part's mesh from the pack's .glb (glTFast), with tangents (the normal map needs them; a copy if the import has none)
    static readonly Dictionary<string, Mesh> siatki = new Dictionary<string, Mesh>();
    static Mesh Siatka(string plik)
    {
        if (siatki.TryGetValue(plik, out var s) && s) return s;
        var g = BraxMiastoAssety.Model(Paczka, plik);
        var mf = g ? g.GetComponentInChildren<MeshFilter>(true) : null;
        if (!mf || !mf.sharedMesh) throw new InvalidOperationException("quad part missing: " + plik);
        s = mf.sharedMesh;
        if (s.tangents == null || s.tangents.Length != s.vertexCount)
        {
            Directory.CreateDirectory(Folder);
            var kopia = UnityEngine.Object.Instantiate(s); kopia.name = plik; kopia.RecalculateTangents();
            string path = Folder + "/" + plik + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(kopia, path); s = kopia;
        }
        siatki[plik] = s; return s;
    }

    static Vector3 V(float[] a) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

    // a part (its LOD0 and the two far ones) under the pivot t; the meshes are in real metres, x K here
    static int Czesci(Transform t, Czesc c, Material mat, string nazwa)
    {
        var lody = new List<LOD>(); int tri = 0;
        var pliki = new List<string> { c.plik }; if (c.lody != null) pliki.AddRange(c.lody.Select(l => l.plik));
        float[] progi = { .20f, .07f, .012f };                         // the share of the screen's height each LOD holds to
        for (int i = 0; i < pliki.Count; i++)
        {
            var o = new GameObject(nazwa + (i == 0 ? "" : " LOD" + i)); o.transform.SetParent(t, false); o.transform.localScale = Vector3.one * K;
            var mesh = Siatka(pliki[i]); o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = i == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true;
            lody.Add(new LOD(progi[Mathf.Min(i, progi.Length - 1)], new Renderer[] { r }));
            if (i == 0) tri += mesh.triangles.Length / 3;
        }
        if (lody.Count > 1) { var lg = t.gameObject.AddComponent<LODGroup>(); lg.SetLODs(lody.ToArray()); lg.RecalculateBounds(); }
        return tri;
    }

    // The two ATV meshes have different bars and footboards. Measure LOD0, in the
    // author's metres, once per model. Only four small child transforms go into the scene.
    static readonly Dictionary<string, Vector3[]> kontakty = new Dictionary<string, Vector3[]>();

    static Vector3 Chwyt(Mesh kierownica, int bok)
    {
        var v = kierownica.vertices;
        float skraj = v.Max(p => bok * p.x);
        var koniec = v.Where(p => bok * p.x > skraj - .095f && bok * p.x < skraj - .025f).ToArray();
        if (koniec.Length == 0) throw new InvalidOperationException("Brak wierzchołków uchwytu " + kierownica.name);
        // The centre of the rubber sleeve's cross-section, independently on each side.
        var b = new Bounds(koniec[0], Vector3.zero);
        foreach (var p in koniec) b.Encapsulate(p);
        return b.center;
    }

    static Vector3 Podest(Mesh korpus, Model model, int bok)
    {
        var v = korpus.vertices; var t = korpus.triangles;
        var fotel = V(model.siodlo);
        float szer = model.szerokosc, baza = model.rozstaw_osi;
        float xCel = bok * szer * .30f, zCel = fotel.z + baza * .12f;
        // Find the exposed upper face directly under a boot between the wheel arches.
        // The broad search also covers the sport ATV's open tubular footrest.
        const int nx = 19, nz = 23;
        var h = new float[nx, nz]; var nachylenie = new float[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) h[i,j] = float.NegativeInfinity;
        for (int k = 0; k < t.Length; k += 3)
        {
            var a = v[t[k]]; var b = v[t[k+1]]; var c = v[t[k+2]];
            var n = Vector3.Cross(b - a, c - a);
            if (Mathf.Abs(n.y) < 1e-9f) continue;
            float normalY = Mathf.Abs(n.normalized.y);
            float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
            for (int i = 0; i < nx; i++)
            {
                float x = xCel + (i - nx / 2) * .014f;
                if (x < x0 || x > x1) continue;
                for (int j = 0; j < nz; j++)
                {
                    float z = zCel + (j - nz / 2) * .018f;
                    if (z < z0 || z > z1) continue;
                    float u = ((c.z-a.z)*(x-a.x) - (c.x-a.x)*(z-a.z)) / -n.y;
                    float w = ((b.x-a.x)*(z-a.z) - (b.z-a.z)*(x-a.x)) / -n.y;
                    if (u < 0f || w < 0f || u+w > 1f) continue;
                    float y = a.y + u*(b.y-a.y) + w*(c.y-a.y);
                    if (y <= h[i,j]) continue;
                    h[i,j] = y; nachylenie[i,j] = normalY;
                }
            }
        }
        float ocena = float.PositiveInfinity; Vector3 wynik = default;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            float y = h[i,j], pion = nachylenie[i,j];
            if (y < .15f || y > fotel.y - .18f || pion < .6f) continue;
            float dx = (i - nx / 2) * .014f, dz = (j - nz / 2) * .018f;
            float koszt = dx*dx + dz*dz + .014f*(1f-pion);
            if (koszt < ocena) { ocena = koszt; wynik = new Vector3(xCel + dx, y, zCel + dz); }
        }
        if (float.IsInfinity(ocena)) throw new InvalidOperationException("Nie znaleziono powierzchni podestu " + model.model + " bok " + bok);
        return wynik;
    }

    static Transform Punkt(Transform rodzic, string nazwa, Vector3 metry)
    {
        var t = new GameObject(nazwa).transform; t.SetParent(rodzic, false); t.localPosition = metry * K; return t;
    }

    static void Stanowisko(BraxChampionsKlad klad, Model m)
    {
        if (!kontakty.TryGetValue(m.model, out var p))
        {
            var bar = Siatka(m.czesci.First(c => c.nazwa == "kierownica").plik);
            var body = Siatka(m.czesci.First(c => c.nazwa == "korpus").plik);
            p = new[] { Chwyt(bar, -1), Chwyt(bar, 1), Podest(body, m, -1), Podest(body, m, 1) };
            kontakty[m.model] = p;
        }
        klad.chwytL = Punkt(klad.kierownica, "Chwyt lewy", p[0]);
        klad.chwytP = Punkt(klad.kierownica, "Chwyt prawy", p[1]);
        klad.podestL = Punkt(klad.transform, "Podest lewy", p[2]);
        klad.podestP = Punkt(klad.transform, "Podest prawy", p[3]);
    }

    [Serializable] sealed class Pomiar
    {
        public string model;
        public int pozy;
        public Vector3 chwytL, chwytP, podestL, podestP;
        public float bladButowM, bladDloniM, biodraNadSiodlemM = float.MaxValue;
        // 7.12 the same seated (the wheels on the ground): the boots and the hands, the hips' bone over the saddle (least, most)
        public float bladButowSiadM, bladDloniSiadM, biodraSiadMinM = float.MaxValue, biodraSiadMaxM = float.MinValue;
    }
    [Serializable] sealed class RaportPozy { public List<Pomiar> modele = new List<Pomiar>(); }

    // Exercise the same solver as the ride on the owner's actual decrypted meshes and
    // rig. The temporary rig is discarded before saving the scene.
    public static void SprawdzPozycje(BraxGymPlayer gracz, BraxChampionsKlad[] flota)
    {
        if (!gracz || !gracz.visual) return;
        var raport = new RaportPozy();
        var test = new GameObject("Pomiar pozy na quadzie") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var g = test.AddComponent<BraxGymPlayer>();
            g.visual = UnityEngine.Object.Instantiate(gracz.visual, test.transform, false);
            var animator = g.visual.GetComponentInChildren<Animation>(true);
            var idle = animator.GetClip("Idle");
            var kosci = g.visual.GetComponentsInChildren<Transform>(true);
            var poz = kosci.Select(t => t.localPosition).ToArray();
            var obr = kosci.Select(t => t.localRotation).ToArray();
            void Odtworz(float czas)
            {
                for (int i = 0; i < kosci.Length; i++) { kosci[i].localPosition = poz[i]; kosci[i].localRotation = obr[i]; }
                idle.SampleAnimation(animator.gameObject, czas);
            }
            Transform Kosc(string nazwa) => kosci.First(t => t.name.EndsWith(nazwa, StringComparison.Ordinal));
            var stopy = new[] { Kosc("LeftFoot"), Kosc("RightFoot") };
            var rece = new[] { Kosc("LeftHand"), Kosc("RightHand") };
            var palce = new[] { Kosc("LeftHandMiddle1"), Kosc("RightHandMiddle1") };
            var biodra = Kosc("Hips");
            var poza = BraxPose.Get(g);
            foreach (var klad in flota.Where(k => k && !k.tylkoRywal).GroupBy(k => k.naprzod4x4).Select(w => w.First()))
            {
                var korzen = klad.transform; var podesty = new[] { klad.podestL, klad.podestP };
                var chwyty = new[] { klad.chwytL, klad.chwytP };
                var p = new Pomiar { model = klad.naprzod4x4 ? "rancher" : "raptor" };
                Vector3 Lokalnie(Transform t) => korzen.InverseTransformPoint(t.position) / klad.K;
                p.podestL = Lokalnie(podesty[0]); p.podestP = Lokalnie(podesty[1]);
                p.chwytL = Lokalnie(chwyty[0]); p.chwytP = Lokalnie(chwyty[1]);
                test.transform.SetPositionAndRotation((podesty[0].position + podesty[1].position)*.5f, korzen.rotation);
                Odtworz(0f);
                poza.Set(BraxPose.Mode.Klad, korzen); poza.SetGrips(chwyty[0], chwyty[1]);
                poza.StopyNaPodestach(podesty[0], podesty[1]);
                var kostki = stopy.Select(k => Mathf.Max(0f, Vector3.Dot(k.position - test.transform.position, korzen.up))).ToArray();
                var bar = klad.kierownica; var start = bar.localRotation;
                try
                {
                    foreach (float skret in new[] { -klad.maxSkret, 0f, klad.maxSkret })
                    {
                        bar.localRotation = Quaternion.AngleAxis(skret*.9f, klad.osKierownicy) * start;
                        foreach (float faza in new[] { 0f, .25f, .50f, .75f })
                        {
                            // 7.12 seated on the saddle (the ride on the ground) ...
                            Odtworz(idle.length * faza);
                            poza.SiodloKlada(klad.siodlo);
                            poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 0f);
                            for (int bok = 0; bok < 2; bok++)
                            {
                                var podeszwaS = stopy[bok].position - korzen.up*kostki[bok];
                                var dlonS = Vector3.Lerp(rece[bok].position, palce[bok].position, .8f);
                                p.bladButowSiadM = Mathf.Max(p.bladButowSiadM, Vector3.Distance(podeszwaS, podesty[bok].position) / klad.K);
                                p.bladDloniSiadM = Mathf.Max(p.bladDloniSiadM, Vector3.Distance(dlonS, chwyty[bok].position) / klad.K);
                            }
                            float nadSiodlem = Vector3.Dot(biodra.position - klad.siodlo.position, korzen.up) / klad.K;
                            p.biodraSiadMinM = Mathf.Min(p.biodraSiadMinM, nadSiodlem); p.biodraSiadMaxM = Mathf.Max(p.biodraSiadMaxM, nadSiodlem);
                            // ... and up on the footboards (a jump): the saddle known, the wheels off the ground
                            Odtworz(idle.length * faza);
                            poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 1f);
                            for (int bok = 0; bok < 2; bok++)
                            {
                                var podeszwa = stopy[bok].position - korzen.up*kostki[bok];
                                var dlon = Vector3.Lerp(rece[bok].position, palce[bok].position, .8f);
                                p.bladButowM = Mathf.Max(p.bladButowM, Vector3.Distance(podeszwa, podesty[bok].position) / klad.K);
                                p.bladDloniM = Mathf.Max(p.bladDloniM, Vector3.Distance(dlon, chwyty[bok].position) / klad.K);
                            }
                            p.biodraNadSiodlemM = Mathf.Min(p.biodraNadSiodlemM,
                                Vector3.Dot(biodra.position - klad.siodlo.position, korzen.up) / klad.K);
                            p.pozy++;
                        }
                    }
                }
                finally { bar.localRotation = start; }
                raport.modele.Add(p);
                if (p.bladButowM > .025f || p.bladDloniM > .035f || p.biodraNadSiodlemM < .15f)
                    BraxBuildQuality.Warn("POZYCJA_QUADA " + JsonUtility.ToJson(p));
                // seated: the boots on the footboards, the hands on the grips, the hips' bone 5-22 cm over the seat's top
                if (p.bladButowSiadM > .03f || p.bladDloniSiadM > .04f || p.biodraSiadMinM < .05f || p.biodraSiadMaxM > .22f)
                    BraxBuildQuality.Warn("DO POPRAWKI POZYCJA_QUADA_SIAD " + JsonUtility.ToJson(p));
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(test); }
        var folder = Path.GetFullPath("../mistrzowie-evidence"); Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "quad-rider-contacts.json"), JsonUtility.ToJson(raport, true));
    }

    /// <summary>One quad at p (its wheels on the ground), facing yaw; null without the pack.</summary>
    public static GameObject Postaw(Transform parent, string model, string kolor, string napis, Vector3 p, float yaw,
                                    BraxChampionsTorCzas tor = null, AudioClip wolne = null, AudioClip jazda = null)
    {
        if (!Jest) { BraxMiastoAssety.Log("kład " + model + " " + kolor + ": brak paczki " + Paczka + " (KLUCZ w CI) - miejsce zostaje puste"); return null; }
        var k = Kat(); var m = k?.modele?.FirstOrDefault(x => x.model == model); var w = m?.warianty?.FirstOrDefault(x => x.kolor == kolor);
        if (m == null || w == null) throw new InvalidOperationException("quad not in the pack's catalogue: " + model + " " + kolor);
        var mat = Material(m, w);
        var root = new GameObject("KŁAD | " + napis + " | " + m.wzor);
        root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        var klad = root.AddComponent<BraxChampionsKlad>();
        klad.nazwa = napis; klad.K = K; klad.tor = tor; klad.KonfigurujDzwiek(wolne, jazda);
        int tri = 0;
        string[] kola = { "kolo_przod_lewe", "kolo_przod_prawe", "kolo_tyl_lewe", "kolo_tyl_prawe" };
        foreach (var c in m.czesci)
        {
            int ki = Array.IndexOf(kola, c.nazwa);
            if (ki >= 0)
            {
                // the hub (rides the suspension; the front ones steer) and the wheel spinning in it
                var piasta = new GameObject("piasta " + c.nazwa).transform; piasta.SetParent(root.transform, false);
                piasta.localPosition = V(c.pivot) * K;
                var kolo = new GameObject("koło " + c.nazwa).transform; kolo.SetParent(piasta, false);
                tri += Czesci(kolo, c, mat, c.plik);
                klad.piasty[ki] = piasta; klad.kola[ki] = kolo; klad.spoczynek[ki] = piasta.localPosition;
                if (ki == 0) klad.promien = c.promien;
            }
            else if (c.nazwa == "kierownica")
            {
                var os = new GameObject("kierownica (oś skrętu)").transform; os.SetParent(root.transform, false);
                os.localPosition = V(c.pivot) * K;
                tri += Czesci(os, c, mat, c.plik);
                klad.kierownica = os; klad.kierownicaSpoczynek = Quaternion.identity;
                klad.osKierownicy = V(c.os).sqrMagnitude > .5f ? V(c.os).normalized : Vector3.up;
            }
            else
            {
                var korpus = new GameObject("korpus").transform; korpus.SetParent(root.transform, false);
                tri += Czesci(korpus, c, mat, c.plik);
            }
        }
        var siodlo = new GameObject("siodło").transform; siodlo.SetParent(root.transform, false); siodlo.localPosition = V(m.siodlo) * K;
        klad.siodlo = siodlo;
        Stanowisko(klad, m);
        // the body's box: between the wheels, from the footrests to the seat (the wheels are the rays)
        var kol = new GameObject("kolizja korpusu"); kol.transform.SetParent(root.transform, false);
        var box = kol.AddComponent<BoxCollider>();
        float yb = klad.promien * .75f, yt = m.siodlo[1] + .05f;
        box.center = new Vector3(0f, (yb + yt) * .5f, 0f) * K;
        box.size = new Vector3(m.szerokosc * .62f, yt - yb, m.dlugosc * .92f) * K;
        klad.korpus = box;
        var o = Osiagi(model);
        klad.masa = o.masa; klad.vMaxKmh = o.vMax; klad.przyspieszenie = o.przysp; klad.naprzod4x4 = o.napedAll; klad.skok = o.skok;
        var rb = root.AddComponent<Rigidbody>(); rb.mass = o.masa; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
        Postawione++;
        Debug.Log("MISTRZOWIE_KLAD " + napis + " " + m.wzor + " tri=" + tri + " wheelbase=" + m.rozstaw_osi.ToString("F2") + "m R=" + klad.promien.ToString("F3") + "m at " + p);
        return root;
    }

    /// <summary>A rival of the race (owner 24.11 12:57: "wyścig z rywalami"): one of the owner's quads in its paint with
    /// the AI's hands (BraxChampionsKladRywal), parked at p; never the player's.</summary>
    public static BraxChampionsKladRywal PostawRywala(Transform parent, string model, string kolor, string imie, int numer, Vector3 p, float yaw,
                                                     Color stroj, Color akcent, float umiejetnosc, float pas, AudioClip wolne = null, AudioClip jazda = null)
    {
        var root = Postaw(parent, model, kolor, "RYWAL · " + imie + " #" + numer, p, yaw, null, wolne, jazda);
        if (!root) return null;
        root.GetComponent<BraxChampionsKlad>().tylkoRywal = true;
        // (owner 30.11 08:13: the code-made riders gone - "to wypierdolić"; the rivals' quads stand and race without figures
        // until the owner's own rider model is in)
        var r = root.AddComponent<BraxChampionsKladRywal>();
        r.imie = imie; r.numer = numer; r.umiejetnosc = umiejetnosc; r.pas = pas;
        var f = Flota.FirstOrDefault(x => x.kolor == kolor);                // the paint's name as the fleet's labels say it
        r.kolor = f.napis != null ? f.napis.Substring(f.napis.LastIndexOf('·') + 1).Trim() : kolor.ToUpperInvariant();
        r.parking = p; r.parkingObrot = Quaternion.Euler(0f, yaw, 0f);
        var m = Kat()?.modele?.FirstOrDefault(x => x.model == model);
        if (m != null && m.rozstaw_osi > .5f) r.rozstawOsi = m.rozstaw_osi;
        return r;
    }
}
