#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// RESTAURACJA MARINA V3 z załogą (właściciel 22.12.2026: „do Windowsa potrzebuje tą restaurację”). Zielony plac przy promenadzie między biurem WAWER
// a Yacht Clubem: środek X 862, Z −104, taras i widok na morze ku malejącemu Z, drugie wejście od ulicy. Model kolegi przerobiony do gry przez
// tools/restauracja (światło lamp wypalone w wierzchołkach, materiały wypalone z Blendera, włosy jako paski, twarze i głosy zostały).
public static class BraxWindowsRestauracja
{
    public const string Folder = "Assets/Windows/Modele/Restauracja/", Scena = "Mistrzowie_Restauracja_Marina", Nazwa = "MIASTO MISTRZÓW | RESTAURACJA MARINA";
    const float X = 862f, Z = -104f;
    static float K => BraxClaudeOsiedle.K;

    [Serializable] class Mat { public string nazwa; public float szorst, metal, r, g, b, swiecenie; public bool liscie, dwustronny, tkanina, szklo, wlosy, skora; }
    [Serializable] class Glos { public string plik; public float od; public string kto; }
    [Serializable] class Os { public string kto, imie, plik, korzen; public float[] miejsce, kostka, droga; public float obrot; public int klatki; public Mat[] materialy; }
    [Serializable] class Spis { public float lampy; public Mat[] materialy; public Os[] osoby; public Glos[] glosy; }
    [Serializable] class Pudlo { public float[] a, b; }
    [Serializable] class Kol { public Pudlo[] pudla; public float[] wierz; public int[] troj; }

    static T Plik<T>(string f) where T : UnityEngine.Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(Folder + f);
        return a ? a : throw new FileNotFoundException("Restauracja: brak " + Folder + f);
    }
    static Shader Cieniowanie(string n) { var s = Resources.Load<Shader>("RestauracjaV3/" + n); return s && !ShaderUtil.ShaderHasError(s) ? s : throw new InvalidOperationException("Restauracja: błąd materiału " + n); }

    public static void Wstaw(Scene main)
    {
        if (!Directory.Exists(Folder)) { Debug.LogWarning("BRAX_WINDOWS RESTAURACJA POMINIĘTA: nie ma paczki"); return; }
        if (main.GetRootGameObjects().Any(g => g.name == Nazwa)) throw new InvalidOperationException("Restauracja już stoi");
        Tekstury();
        var spis = JsonUtility.FromJson<Spis>(Plik<TextAsset>("Restauracja_Opis.json").text);
        // sam obrys budynku z tarasem i stopniami; palmy miasta obok działki zostają
        var teren = new[] { Rect.MinMaxRect((X - 26.6f) * K, (Z - 14.7f) * K, (X + 26.6f) * K, (Z + 11.4f) * K) };
        float ziemia = Ziemia(main);
        BraxWindowsDzialka.Zwolnij(main, teren, "Restauracja"); BraxWindowsDzialka.Trawa(main, teren);

        var root = new GameObject(Nazwa).transform; SceneManager.MoveGameObjectToScene(root.gameObject, main);
        root.position = new Vector3(X * K, ziemia, Z * K); root.localScale = Vector3.one * K;
        // plik glTF ma X w drugą stronę niż Unity: obrót o 180° ustawia plan tak jak w Blenderze (X w prawo, taras ku −Z)
        var bryla = (GameObject)PrefabUtility.InstantiatePrefab(Plik<GameObject>("Restauracja.glb"), main); bryla.name = "Budynek i wyposażenie"; bryla.transform.SetParent(root, false); bryla.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var mat = Materialy(spis); int siatek = 0; var drobne = new Dictionary<string, List<Renderer>>();
        foreach (var r in bryla.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = r.name; siatek++; r.sharedMaterials = r.sharedMaterials.Select(m => mat.TryGetValue(m ? m.name : "", out var x) ? x : throw new InvalidDataException("Restauracja: nieznany materiał " + (m ? m.name : "brak") + " w " + n)).ToArray();
            bool dr = n.StartsWith("Drobne", StringComparison.Ordinal), szklo = n.EndsWith("_szyba", StringComparison.Ordinal) || n.EndsWith("_krysztal", StringComparison.Ordinal) || n.EndsWith("_plomien", StringComparison.Ordinal);
            r.shadowCastingMode = dr || szklo ? ShadowCastingMode.Off : ShadowCastingMode.On; r.receiveShadows = !szklo; r.lightProbeUsage = LightProbeUsage.BlendProbes; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            if (!szklo) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic);
            if (dr) { string s = n.Substring(0, 9); if (!drobne.TryGetValue(s, out var l)) drobne[s] = l = new List<Renderer>(); l.Add(r); }
        }
        // zastawa, butelki i dania: z daleka znikają strefami (na ekranie mają wtedy po kilka pikseli)
        foreach (var d in drobne)
        {
            var g = new GameObject(d.Key + " | zasięg").transform; g.SetParent(root, false); g.position = d.Value[0].bounds.center; var lod = g.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.36f, d.Value.ToArray()) }); lod.RecalculateBounds();
        }
        Kolizje(root);
        Drzwi(root, bryla.transform);
        Swiatla(root);
        int ludzi = Zaloga(main, root, spis);
        Sprawdz(root, bryla.transform, siatek, ludzi);
        BraxChampionsPodzial.DodajBudynek(main, root, Scena, 170f, 300f, 60000);
        Debug.Log("BRAX_WINDOWS restauracja wstawiona: siatek " + siatek + ", osób " + ludzi + ", ziemia y=" + ziemia.ToString("F2"));
    }

    // poziom placu: mediana trafień promieni w teren na obrysie (bez drzew i ławek)
    static float Ziemia(Scene main)
    {
        Physics.SyncTransforms(); var h = new List<float>();
        for (float x = -26f; x <= 26.1f; x += 6.5f) for (float z = -14f; z <= 11.1f; z += 5f)
        {
            var t = Physics.RaycastAll(new Vector3((X + x) * K, 40f, (Z + z) * K), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).Where(q => q.normal.y > .9f && q.point.y > -1.5f && q.point.y < 1.6f).Select(q => q.point.y).ToArray();
            if (t.Length > 0) h.Add(t.Max());
        }
        if (h.Count == 0) { Debug.LogWarning("BRAX_WINDOWS restauracja: brak kolizji placu, stawiam na y=0,2"); return .2f; }
        h.Sort(); float m = h[h.Count / 2]; Debug.Log("BRAX_WINDOWS plac restauracji: y od " + h[0].ToString("F2") + " do " + h[h.Count - 1].ToString("F2") + ", mediana " + m.ToString("F2") + " z " + h.Count); return m;
    }

    static void Tekstury()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var f in Directory.GetFiles(Folder + "tex").Where(f => f.EndsWith(".jpg", StringComparison.Ordinal) || f.EndsWith(".png", StringComparison.Ordinal)))
            {
                string p = f.Replace('\\', '/'), n = Path.GetFileNameWithoutExtension(p); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue;
                bool nor = n.EndsWith("_n", StringComparison.Ordinal), dane = nor || n.EndsWith("_m", StringComparison.Ordinal), pal = n.StartsWith("paleta", StringComparison.Ordinal), alfa = p.EndsWith(".png", StringComparison.Ordinal) && !pal;
                t.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D; t.sRGBTexture = !dane; t.isReadable = false; t.npotScale = TextureImporterNPOTScale.ToNearest;
                t.mipmapEnabled = !pal; t.streamingMipmaps = !pal; t.anisoLevel = pal ? 1 : 12; t.filterMode = pal ? FilterMode.Bilinear : FilterMode.Trilinear; t.wrapMode = pal || alfa ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                t.alphaIsTransparency = alfa; if (alfa) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; }
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = pal ? TextureImporterFormat.RGBA32 : nor ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7, compressionQuality = 60 });
                EditorUtility.SetDirty(t); t.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    static Texture2D Tex(string n) { foreach (var e in new[] { ".jpg", ".png" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "tex/" + n + e); if (t) return t; } return null; }
    static string Kat() { string k = Folder + "Materialy"; Directory.CreateDirectory(k); return k + "/"; }

    static Dictionary<string, Material> Materialy(Spis s)
    {
        var d = new Dictionary<string, Material>(); Shader sm = Cieniowanie("Material"), sz = Cieniowanie("Szklo"), pl = Cieniowanie("Plomien"), okno = Shader.Find("Braxhorn/FitnessV5/Glass"); string kat = Kat();
        AssetDatabase.Refresh();
        foreach (var o in s.materialy)
        {
            Material m;
            if (o.nazwa == "szyba") { m = new Material(okno); m.SetColor("_Body", new Color(.62f, .72f, .74f, .07f)); m.SetFloat("_F0", .06f); m.SetFloat("_Reflection", .9f); }
            else if (o.nazwa == "krysztal") { m = new Material(sz); m.SetFloat("_Lampy", s.lampy); }
            else if (o.nazwa == "plomien") m = new Material(pl);
            else
            {
                m = new Material(sm); var k = Tex(o.nazwa + "_k"); var r = Tex(o.nazwa + "_m"); var n = Tex(o.nazwa + "_n"); var e = Tex(o.nazwa + "_e");
                if (k) m.SetTexture("_MainTex", k); else m.SetColor("_Color", new Color(o.r, o.g, o.b).gamma);
                if (r) { m.SetTexture("_MR", r); m.SetFloat("_Szorst", 1f); m.SetFloat("_Metal", 1f); } else { m.SetFloat("_Szorst", o.szorst); m.SetFloat("_Metal", o.metal); }
                if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_WYPUKLE"); }
                if (e) { m.SetTexture("_Swiatlo", e); m.SetFloat("_Swiecenie", o.swiecenie); }
                if (o.liscie) { m.EnableKeyword("_LISCIE"); m.SetFloat("_A2C", 1f); }
                if (o.dwustronny) m.SetFloat("_Cull", 0f);
                if (o.tkanina) { m.EnableKeyword("_TKANINA"); m.SetColor("_Meszek", new Color(o.r, o.g, o.b).gamma); }
                m.SetFloat("_Lampy", s.lampy);
            }
            m.name = o.nazwa; AssetDatabase.CreateAsset(m, kat + o.nazwa + ".mat"); d[o.nazwa] = m;
        }
        return d;
    }

    static void Kolizje(Transform root)
    {
        var k = JsonUtility.FromJson<Kol>(Plik<TextAsset>("Restauracja_Kolizje.json").text); var g = new GameObject("Kolizje").transform; g.SetParent(root, false);
        foreach (var p in k.pudla)
        {
            var c = g.gameObject.AddComponent<BoxCollider>(); Vector3 a = new Vector3(p.a[0], p.a[1], p.a[2]), b = new Vector3(p.b[0], p.b[1], p.b[2]); c.center = (a + b) * .5f; c.size = b - a;
        }
        var v = new Vector3[k.wierz.Length / 3]; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(k.wierz[i * 3], k.wierz[i * 3 + 1], k.wierz[i * 3 + 2]);
        var m = new Mesh { name = "Restauracja podłogi i schody", vertices = v, triangles = k.troj }; m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, Kat() + "Podlogi.asset");
        var po = new GameObject("Podłogi i schody").transform; po.SetParent(root, false); po.gameObject.AddComponent<MeshCollider>().sharedMesh = m;
        // strona liczona polem: siatka ma też spody i boki stopni, więc liczba trójkątów nic nie mówi (podłogi 2628 m² w górę, spody 11 m²)
        float gora = 0f, dol = 0f; for (int i = 0; i < k.troj.Length; i += 3) { float y = Vector3.Cross(v[k.troj[i + 1]] - v[k.troj[i]], v[k.troj[i + 2]] - v[k.troj[i]]).y * .5f; if (y > 0f) gora += y; else dol -= y; }
        if (gora < dol * 4f) throw new InvalidDataException("Restauracja: podłogi odwrócone (w górę " + gora.ToString("F0") + " m², w dół " + dol.ToString("F0") + " m²)");
        if (k.pudla.Length < 300) throw new InvalidDataException("Restauracja: za mało kolizji");
    }

    static void Drzwi(Transform root, Transform bryla)
    {
        var d = root.gameObject.AddComponent<BraxRestauracjaDrzwi>();
        Transform Skrzydlo(string pocz, out BoxCollider bc)
        {
            var c = bryla.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith(pocz, StringComparison.Ordinal)).ToArray(); if (c.Length == 0) throw new InvalidDataException("Restauracja: brak skrzydła " + pocz);
            var b = c[0].bounds; foreach (var r in c) b.Encapsulate(r.bounds); var t = new GameObject(pocz + " | skrzydło").transform; t.SetParent(root, false); t.position = b.center;
            var poza = PrefabUtility.GetOutermostPrefabInstanceRoot(c[0].gameObject); if (poza) PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in c) { r.transform.SetParent(t, true); r.shadowCastingMode = ShadowCastingMode.Off; }
            bc = t.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(b.size.x, b.size.y, Mathf.Max(b.size.z, .08f)) / K; return t;
        }
        d.lewe = Skrzydlo("DrzwiL", out d.brylaL); d.prawe = Skrzydlo("DrzwiP", out d.brylaP); d.otwarcieLewe = new Vector3(-1.02f, 0f, 0f); d.otwarciePrawe = new Vector3(1.02f, 0f, 0f);
        if (d.lewe.localPosition.x > d.prawe.localPosition.x || d.lewe.localPosition.z < 9f) throw new InvalidDataException("Restauracja: drzwi po złej stronie " + d.lewe.localPosition.ToString("F1"));
    }

    // lampy tylko dla gracza i innych ruchomych: wyposażenie ma światło wypalone, więc drugi raz go nie dostaje
    static void Swiatla(Transform root)
    {
        var g = new GameObject("Światła dla postaci").transform; g.SetParent(root, false); var ogien = new List<Light>();
        Light L(float x, float y, float z, float r, float i, Color c)
        {
            var o = new GameObject("lampa"); o.transform.SetParent(g, false); o.transform.localPosition = new Vector3(x, y, z);
            var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = r * K; l.intensity = i; l.color = c; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; return l;
        }
        var cieply = new Color(1f, .76f, .52f);
        foreach (var x in new[] { -15f, -6.5f, 3f, 11.5f }) L(x, 3.9f, -1.2f, 8.5f, 1.15f, cieply);
        L(-14f, 3.4f, 6f, 6.5f, 1.05f, new Color(1f, .87f, .72f)); L(11.2f, 2.9f, 6f, 6f, 1.1f, new Color(1f, .66f, .34f)); L(3f, 3.6f, 7.2f, 6f, 1f, cieply); L(-5f, 6.6f, 6.4f, 6.5f, .9f, cieply); L(11f, 6.6f, 6.4f, 6.5f, .9f, cieply);
        foreach (var x in new[] { -18.6f, -5f, 11f, 21f }) ogien.Add(L(x, 2.1f, -12.9f, 6f, 1.3f, new Color(1f, .46f, .16f)));
        root.GetComponent<BraxRestauracjaDrzwi>().ogien = ogien.ToArray();
        foreach (var (p, s, w) in new[] { (new Vector3(3f, 2.4f, -.4f), new Vector3(13f, 9.6f, 8f), 3), (new Vector3(-11.5f, 2.4f, -.2f), new Vector3(17f, 9.6f, 8f), 3), (new Vector3(13f, 2.4f, 0f), new Vector3(13f, 9.6f, 8f), 3), (new Vector3(-14.4f, 2.5f, 6.6f), new Vector3(10.4f, 5f, 6.6f), 4), (new Vector3(11.4f, 2.5f, 6.2f), new Vector3(9.4f, 5f, 7f), 4), (new Vector3(0f, 2.6f, -9f), new Vector3(52f, 14f, 11f), 2) })
        {
            var o = new GameObject("odbicia"); o.transform.SetParent(g, false); o.transform.localPosition = p;
            var r = o.AddComponent<ReflectionProbe>(); r.mode = ReflectionProbeMode.Realtime; r.refreshMode = ReflectionProbeRefreshMode.OnAwake; r.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            r.resolution = 256; r.boxProjection = true; r.size = s * K; r.blendDistance = .8f; r.farClipPlane = 220f; r.hdr = true; r.importance = w; r.shadowDistance = 30f;
        }
    }

    static int Zaloga(Scene main, Transform root, Spis spis)
    {
        string kat = Kat(); Shader so = Cieniowanie("Osoba"), sz = Cieniowanie("Szklo"); var gotowe = new Dictionary<string, BraxRestauracjaZaloga.Osoba>(); var miejsca = new Dictionary<string, Vector3>();
        var ludzie = new GameObject("Załoga i goście").transform; ludzie.SetParent(root, false);
        foreach (var o in spis.osoby)
        {
            string plik = Folder + o.plik; var t = ((GameObject)PrefabUtility.InstantiatePrefab(Plik<GameObject>(o.plik), main)).transform; t.name = o.kto; t.SetParent(ludzie, false);
            t.localPosition = new Vector3(o.miejsce[0], o.miejsce[2], o.miejsce[1]); t.localRotation = Quaternion.Euler(0f, -o.obrot * Mathf.Rad2Deg + 180f, 0f); miejsca[o.kto] = t.localPosition;
            foreach (var a in t.GetComponentsInChildren<Animation>(true)) { a.playAutomatically = false; a.enabled = false; } foreach (var a in t.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            var klip = AssetDatabase.LoadAllAssetsAtPath(plik).OfType<AnimationClip>().Where(c => c.length > .5f && !c.name.StartsWith("__preview__", StringComparison.Ordinal)).OrderByDescending(c => c.length).FirstOrDefault();
            if (!klip || Mathf.Abs(klip.length - (o.klatki - 1) / 30f) > .2f) throw new InvalidDataException("Restauracja: ruch osoby " + o.kto + " ma " + (klip ? klip.length.ToString("F2") : "brak") + " s");
            var mat = new Dictionary<string, Material>();
            foreach (var x in o.materialy)
            {
                Material m;
                if (x.szklo) { m = new Material(sz); m.SetFloat("_Lampy", .5f); }
                else
                {
                    m = new Material(so); var k = x.wlosy ? Tex("wlosy_k") : Tex(x.nazwa + "_k"); var n = Tex(x.nazwa + "_n");
                    if (k) m.SetTexture("_MainTex", k); if (!k || x.wlosy) m.SetColor("_Color", new Color(x.r, x.g, x.b).gamma);
                    // standard właściciela dla każdej postaci („6 bez odblasku”): połysk 0, metal 0, faktura 1,3; mapa połysku i metalu nie jest czytana
                    m.SetFloat("_Szorst", 1f); m.SetFloat("_Metal", 0f);
                    if (n) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", BraxPostacGlobalna.SilaNormalnych); m.EnableKeyword("_WYPUKLE"); }
                    if (x.skora) m.SetFloat("_Skora", .8f);
                    if (x.wlosy) m.EnableKeyword("_WLOSY"); else if (x.liscie) m.EnableKeyword("_LISCIE");
                    if (x.wlosy || x.liscie) { m.SetFloat("_Cull", 0f); m.SetFloat("_A2C", 1f); m.SetFloat("_Cutoff", x.wlosy ? .35f : .5f); }
                    for (int i = 0; i < 6; i++) m.SetVector("_L" + i, new Vector4(o.kostka[i * 4], o.kostka[i * 4 + 1], o.kostka[i * 4 + 2], o.kostka[i * 4 + 3]));
                    m.SetFloat("_Lampy", spis.lampy / 60f);
                }
                m.name = o.kto + " " + x.nazwa; AssetDatabase.CreateAsset(m, kat + "Zaloga_" + Path.GetFileNameWithoutExtension(o.plik) + "_" + x.nazwa + ".mat"); mat[x.nazwa] = m;
            }
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => mat.TryGetValue(m ? m.name.Replace("G|", "") : "", out var y) ? y : throw new InvalidDataException("Restauracja: " + o.kto + " ma nieznany materiał " + (m ? m.name : "brak"))).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; var b = s.localBounds; b.Expand(b.size.magnitude * .3f); s.localBounds = b; }
            }
            klip.SampleAnimation(t.gameObject, .5f);
            gotowe[o.kto] = new BraxRestauracjaZaloga.Osoba { imie = o.imie, model = t, ruch = klip, korzen = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == o.korzen) };
        }
        BraxRestauracjaZaloga Scenka(string nazwa, string podpis, params string[] kto)
        {
            var g = new GameObject("Scenka | " + nazwa); g.transform.SetParent(ludzie, false); var sr = Vector3.zero; foreach (var k in kto) sr += miejsca[k]; g.transform.localPosition = sr / kto.Length;
            var z = g.AddComponent<BraxRestauracjaZaloga>(); z.nazwa = nazwa; z.podpis = podpis; z.osoby = kto.Select(k => gotowe[k]).ToArray(); foreach (var k in z.osoby) k.model.SetParent(g.transform, true);
            z.kwestie = spis.glosy.Where(q => kto.Contains(q.kto)).OrderBy(q => q.od).Select(q => new BraxRestauracjaZaloga.Kwestia { nagranie = Plik<AudioClip>("glosy/" + q.plik), od = q.od, osoba = Array.IndexOf(kto, q.kto) }).ToArray();
            var a = new GameObject("Głos").AddComponent<AudioSource>(); a.transform.SetParent(g.transform, false); a.transform.localPosition = Vector3.up * 1.6f; a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 2.2f * K; a.maxDistance = 15f * K; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; a.priority = 40; z.glos = a;
            return z;
        }
        Scenka("Hostessa", "HOSTESSA", "hostessa").przerwa = 90f;
        var st = Scenka("Stolik", "KELNER", "kelner", "gościni", "gość"); st.powitanieZ = 4.5f; st.przerwa = 60f;
        Scenka("Bar", "BARMAN", "barman").przerwa = 75f; Scenka("Kuchnia", "SZEF KUCHNI", "szef kuchni").przerwa = 75f; Scenka("Deska", "", "kucharka");
        var kel = Scenka("Kelnerka", "", "kelnerka"); var ok = spis.osoby.First(q => q.kto == "kelnerka");
        // korytarz między lożami a stolikami, bez wchodzenia na kelnera (x −10,4, z −0,93)
        Vector3 P(float x, float z) => kel.transform.InverseTransformPoint(root.TransformPoint(new Vector3(x, .45f, z)));
        kel.obchod = new[] { P(-17.2f, -.12f), P(-5.4f, -.12f), P(-5.15f, .05f), P(-5.4f, .22f), P(-17.2f, .22f), P(-17.45f, .05f) };
        kel.krokKlipu = new Vector3(ok.droga[2] - ok.droga[0], 0f, ok.droga[3] - ok.droga[1]) / ((ok.klatki - 1) / 30f);
        if (kel.krokKlipu.magnitude < .8f || kel.krokKlipu.magnitude > 1.8f || !kel.osoby[0].korzen) throw new InvalidDataException("Restauracja: chód kelnerki " + kel.krokKlipu.ToString("F2"));
        return gotowe.Count;
    }

    static void Sprawdz(Transform root, Transform bryla, int siatek, int ludzi)
    {
        var ob = bryla.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }); var s = ob.size / K; var c = ob.center / K;
        if (Mathf.Abs(s.x - 52.8f) > 1.5f || Mathf.Abs(s.z - 27.9f) > 1.5f || Mathf.Abs(c.x - X) > .6f || Mathf.Abs(c.z - (Z - .6f)) > .8f) throw new InvalidDataException("Restauracja: zły wymiar albo miejsce " + s.ToString("F1") + " środek " + c.ToString("F1"));
        if (ludzi != 8 || siatek < 200) throw new InvalidDataException("Restauracja niekompletna: osób " + ludzi + ", siatek " + siatek);
        var z = root.GetComponentsInChildren<BraxRestauracjaZaloga>(true); if (z.Length != 6 || z.Sum(q => q.kwestie.Length) != 8) throw new InvalidDataException("Restauracja: scenek " + z.Length + ", nagrań " + z.Sum(q => q.kwestie.Length));
        // stopy na posadzce: miednica stojących 0,85–1,1 m nad podłogą
        foreach (var o in z.SelectMany(q => q.osoby)) { float y = root.InverseTransformPoint(o.korzen.position).y - .45f; if (y < .4f || y > 1.15f) throw new InvalidDataException("Restauracja: " + o.imie + " na złej wysokości " + y.ToString("F2")); }
        Debug.Log("BRAX_WINDOWS restauracja kompletna: wymiar " + s.ToString("F1") + ", 8 osób, 8 nagrań");
    }
}
#endif
