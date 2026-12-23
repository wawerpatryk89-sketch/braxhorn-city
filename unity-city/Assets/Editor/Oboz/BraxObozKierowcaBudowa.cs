using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// OBÓZ — kierowca autokaru BX 10006 (właściciel 19.12.2026: „kierowcę trzeba dać”, wybrany nr 2 — szara koszula;
// „na koszuli kierowca Braxhorn napis”; „czapkę … z daszkiem”; „mimikę zrobić … i rozmowę”).
// Microsoft Rocketbox Male_Adult_14 w wersji z mimiką (176 kształtów twarzy), pobierany w CI przez
// unity-tools/oboz/camp_driver.py razem z nadrukiem BRAXHORN na koszuli. Czapka z daszkiem powstaje tutaj z
// prawdziwego kształtu jego głowy (wierzchołki twarzy w pozie spoczynkowej), więc siedzi na głowie, a nie wisi.
// Klipy jak u kucharki (BraxObozKuchnia): ten sam szkielet Bip01, Legacy, bez przesuwania w chodzie.
public static class BraxObozKierowcaBudowa
{
    const float K = BraxObozSceneInfo.WorldScale;
    const string Folder = "Assets/Source/Rocketbox/";
    const string Postac = Folder + "Avatars/Male_Adult_14/";
    const string Model = Postac + "Male_Adult_14_facial.fbx";
    const string Radio = "Assets/Claude/Audio/silownia_muzyka.ogg";
    const bool CzapkaZKodu = false;
    const string Byk = "Assets/Source/Claude/Osiedle/signs/byk_braxhorn.png";
    public const string Nazwa = "Kierowca autokaru BX 10006 — BRAXHORN";

    static Texture2D Mapa(string path, bool normal)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException("Kierowca · brak importera mapy: " + path);
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool changed = importer.textureShape != TextureImporterShape.Texture2D || importer.textureType != type || importer.sRGBTexture == normal;
        importer.textureShape = TextureImporterShape.Texture2D; importer.textureType = type; importer.sRGBTexture = !normal;
        if (changed) importer.SaveAndReimport();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!tex) throw new InvalidOperationException("Kierowca · mapa nie jest Texture2D: " + path);
        return tex;
    }
    static Material Ubranie(bool glowa)
    {
        string part = glowa ? "head" : "body";
        var mat = BraxObozMaterials.Plain("kierowca-" + part, Color.white, .27f);
        mat.mainTexture = Mapa(Postac + "Textures/m012_" + part + "_color.png", false);
        mat.SetTexture("_BumpMap", Mapa(Postac + "Textures/m012_" + part + "_normal.png", true)); mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        return mat;
    }
    static AnimationClip Ruch(string nazwa, out float speed, float scale)
    {
        var src = AssetDatabase.LoadAllAssetsAtPath(Folder + "Animations/" + nazwa + ".fbx")
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        var dst = new AnimationClip { name = nazwa, legacy = true, frameRate = src.frameRate, wrapMode = WrapMode.Loop };
        float travel = 0, len = Mathf.Max(.001f, src.length);
        foreach (var b in AnimationUtility.GetCurveBindings(src))
        {
            if (b.type != typeof(Transform) || b.propertyName.StartsWith("m_LocalScale")) continue;
            string path = b.path.Replace("Bip02", "Bip01");
            if (path.EndsWith("Nub") || path.Contains("Footsteps") || path.Contains("MotionExtraction")) continue;
            var c = AnimationUtility.GetEditorCurve(src, b);
            if (c == null || c.length == 0) continue;
            if (path == "Bip01" && (b.propertyName == "m_LocalPosition.x" || b.propertyName == "m_LocalPosition.z"))
            {
                float d = c.Evaluate(len) - c.Evaluate(0);
                var keys = c.keys;
                for (int i = 0; i < keys.Length; i++) { keys[i].value -= d * keys[i].time / len; keys[i].inTangent -= d / len; keys[i].outTangent -= d / len; }
                c.keys = keys; travel += d * d;
            }
            AnimationUtility.SetEditorCurve(dst, EditorCurveBinding.FloatCurve(path, typeof(Transform), b.propertyName), c);
        }
        speed = Mathf.Sqrt(travel) * scale / len;
        dst.EnsureQuaternionContinuity();
        string file = BraxObozCharacters.Generated + "/kierowca-" + nazwa + ".anim";
        var old = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
        if (!old) { AssetDatabase.CreateAsset(dst, file); return dst; }
        EditorUtility.CopySerialized(dst, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(dst); return old;
    }

    // Wierzchołki upieczonej skóry w świecie. Review 50587177413: TransformPoint na wyniku BakeMesh dawał głowę
    // K razy większą i K razy wyżej (skala korzenia liczona podwójnie) — czapka 24 cm szeroka wisiała ~0,7 m nad głową,
    // poza kadrem. Wybieramy przeliczenie, przy którym czubek głowy wypada tuż nad kością głowy.
    static List<Vector3> Swiat(SkinnedMeshRenderer smr, Mesh baked, Transform glowa)
    {
        var v = baked.vertices; var t = smr.transform;
        var zeSkala = v.Select(x => t.TransformPoint(x)).ToList();
        var bezSkali = v.Select(x => t.position + t.rotation * x).ToList();
        if (!glowa) return zeSkala;
        float cel = glowa.position.y + .12f * K;
        float a = Mathf.Abs(zeSkala.Max(p => p.y) - cel), b = Mathf.Abs(bezSkali.Max(p => p.y) - cel);
        var wynik = b < a ? bezSkali : zeSkala;
        Debug.Log("BRAXHORN_OBOZ_KIEROWCA pieczenie skóry: " + (b < a ? "bez skali" : "ze skalą") + ", czubek " +
            (wynik.Max(p => p.y) - glowa.position.y).ToString("0.000") + " nad kością głowy (świat)");
        return wynik;
    }

    [Serializable] class PlikObwiedni { public int hz; public BraxObozKierowca.Obwiednia[] kwestie; }

    public static void Dodaj(Transform root)
    {
        if (!File.Exists(Model))
        { BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak " + Model + " (camp_driver.py) — przyjazd bez kierowcy"); return; }
        var bus = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == BraxObozParkedBus.Name);
        if (!bus) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak autokaru w scenie"); return; }
        var nodes = bus.GetComponentsInChildren<Transform>(true);
        var dA = nodes.FirstOrDefault(t => t.name == "Door Front A"); var dB = nodes.FirstOrDefault(t => t.name == "Door Front B");
        if (!dA || !dB) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: autokar bez drzwi"); return; }
        var busRenderers = bus.GetComponentsInChildren<Renderer>(true);
        var bb = busRenderers[0].bounds; foreach (var r in busRenderers.Skip(1)) bb.Encapsulate(r.bounds);
        var prog = (dA.position + dB.position) * .5f;
        // Miejsce przy autokarze: chodnik za drzwiami, w stronę tyłu autokaru, z dala od szeregów przed trenerem.
        var miejsce = new Vector3(prog.x + 1.75f * K, bb.min.y, prog.z - 3.3f * K);
        if (Physics.Raycast(miejsce + Vector3.up * 2f * K, Vector3.down, out var hit, 4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) miejsce.y = hit.point.y;
        var patrzy = (Vector3.forward * .8f - Vector3.right * .6f).normalized;

        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var mi = AssetImporter.GetAtPath(Model) as ModelImporter;
        if (mi && !mi.importBlendShapes) { mi.importBlendShapes = true; mi.SaveAndReimport(); }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!src) throw new InvalidOperationException("Kierowca · brak modelu " + Model);
        var go = new GameObject(Nazwa); var t0 = go.transform;
        try
        {
            t0.SetParent(root, true); t0.position = miejsce; t0.rotation = Quaternion.LookRotation(patrzy); t0.localScale = Vector3.one * K;
            var pod = Object.Instantiate(src, t0, false);
            foreach (var anim in pod.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(anim);
            foreach (var anim in pod.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(anim);
            var smr = pod.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(s => s.sharedMesh ? s.sharedMesh.vertexCount : 0).FirstOrDefault();
            if (!smr) throw new InvalidOperationException("Kierowca · Male_Adult_14 bez skóry");
            smr.sharedMaterials = smr.sharedMaterials.Select(m => Ubranie(m && m.name.ToLowerInvariant().Contains("head"))).ToArray();
            smr.updateWhenOffscreen = false;
            var kosci = pod.GetComponentsInChildren<Transform>(true);
            Transform T(string key) => kosci.First(x => x.name == "Bip01 " + key);
            var f = T("L Toe0").position - T("L Foot").position + T("R Toe0").position - T("R Foot").position; f.y = 0;
            pod.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(f, t0.forward, Vector3.up), Vector3.up) * pod.transform.rotation;
            var baked = new Mesh(); bool czapka = false;
            try
            {
                smr.BakeMesh(baked);
                float dol = Swiat(smr, baked, T("Head")).Min(v => t0.InverseTransformPoint(v).y);
                pod.transform.localPosition -= Vector3.up * dol;
                baked.Clear(); smr.BakeMesh(baked);
                // Właściciel 20.12 02:07: „nie rób lipy z tą czapką”. Czapka składana z kształtów w kodzie wygląda sztucznie przy
                // realistycznej postaci Rocketbox — wyłączona, dopóki nie będzie prawdziwego modelu czapki z teksturą tkaniny.
                if (CzapkaZKodu) Czapka(smr, baked, T("Head"), t0);
                else czapka = CzapkaWlasciciela(smr, baked, T("Head"), t0);
            }
            finally { Object.DestroyImmediate(baked); }

            var k = go.AddComponent<BraxObozKierowca>();
            k.model = pod.transform; k.miednica = T("Pelvis"); k.glowa = T("Head"); k.twarz = smr;
            float scale = Mathf.Abs(pod.transform.localScale.x);
            k.postoj = Ruch("m_idle_neutral_01", out _, scale);
            k.krok = Ruch("m_walk_neutral_01", out k.metryNaSekunde, scale);
            if (k.metryNaSekunde < .35f || k.metryNaSekunde > 2.3f) k.metryNaSekunde = 1.25f;
            k.siad = Ruch("m_sit_chair_idle_neutral_02", out _, scale);
            k.telefon = Ruch("m_cell_phone_talk_01", out _, scale);
            k.miejsce = miejsce; k.kierunek = Mathf.Atan2(patrzy.x, patrzy.z) * Mathf.Rad2Deg;
            var mesh = smr.sharedMesh;
            int Ksztalt(string n) { for (int i = 0; i < mesh.blendShapeCount; i++) if (mesh.GetBlendShapeName(i).EndsWith(n, StringComparison.Ordinal)) return i; return -1; }
            k.mrugL = Ksztalt("AK_09_EyeBlinkLeft"); k.mrugP = Ksztalt("AK_10_EyeBlinkRight"); k.szczeka = Ksztalt("AK_25_JawOpen");
            k.usmiechL = Ksztalt("AK_44_MouthSmileLeft"); k.usmiechP = Ksztalt("AK_45_MouthSmileRight");
            k.wizemy = new[] { Ksztalt("AA_VI_10_aa"), Ksztalt("AA_VI_13_O"), Ksztalt("AA_VI_11_E"), Ksztalt("AA_VI_07_SS"), Ksztalt("AA_VI_01_PP"), Ksztalt("AA_VI_14_U") }
                .Where(i => i >= 0).ToArray();
            var obw = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Oboz/Glosy/KIEROWCA/obwiednie.json");
            var plik = obw ? JsonUtility.FromJson<PlikObwiedni>(obw.text) : null;
            k.obwiednie = BraxObozKierowca.Kwestie.Select(q => plik?.kwestie?.FirstOrDefault(x => x.tekst == q) ?? new BraxObozKierowca.Obwiednia { tekst = q, v = new float[0] }).ToArray();
            if (k.obwiednie.Any(x => x.v == null || x.v.Length == 0)) BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak obwiedni głosu dla części kwestii — usta z dźwięku");
            BraxClaudeOsiedle.StreamAudio(Radio);
            k.radio = AssetDatabase.LoadAssetAtPath<AudioClip>(Radio);
            if (!k.radio) BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak muzyki radia " + Radio);
            Debug.Log("BRAXHORN_OBOZ_KIEROWCA Male_Adult_14 nadruk=BRAXHORN czapka=" + (czapka ? "właściciela (GLB)" : "brak") + " kształty=" + mesh.blendShapeCount +
                " mrug=" + (k.mrugL >= 0 && k.mrugP >= 0) + " szczęka=" + (k.szczeka >= 0) + " wizemy=" + k.wizemy.Length +
                " chód=" + k.metryNaSekunde.ToString("0.00") + " m/s radio=" + (k.radio ? k.radio.name : "brak") + " miejsce=" + (miejsce / K));
        }
        catch { Object.DestroyImmediate(go); throw; }
    }

    // Czapka z daszkiem dopasowana do głowy (podgląd w Blenderze 20.12: pierwsza wersja — półelipsoida z obrysu
    // całej górnej części głowy — wychodziła o 3–4 cm za szeroka, wysoka jak kask i zasłaniała oczy).
    // Teraz korona jest „obciągnięta” na czaszce: dla każdego kąta wokół głowy i każdej wysokości bierzemy najdalszy
    // punkt głowy w tym kierunku + 7 mm tkaniny; opaska na środku czoła (8,6 cm pod czubkiem), z tyłu 1 cm niżej,
    // nad uszami. Przednie panele lekko usztywnione (jak w prawdziwej czapce), daszek 7 cm, opada 14° i wygina się
    // po bokach, guzik na czubku, z przodu wyszyty byk BRAXHORN.
    static void Czapka(SkinnedMeshRenderer smr, Mesh baked, Transform glowa, Transform postac)
    {
        // Cała głowa z całej siatki (podgląd 20.12: materiał „head” Rocketboxa obejmuje twarz i przód skalpu, tył głowy
        // jest w materiale ciała — korona liczona z samej „head” wchodziła w potylicę).
        var up = Vector3.up; var fwd = Vector3.ProjectOnPlane(postac.forward, up).normalized; var right = Vector3.Cross(up, fwd);
        float s = K;   // metry modelu → świat
        var wszystkie = Swiat(smr, baked, glowa);
        float top = wszystkie.Max(p => Vector3.Dot(p, up));
        var oko = glowa ? glowa.position : wszystkie.OrderByDescending(p => Vector3.Dot(p, up)).First();
        var pts = wszystkie.Where(p => Vector3.Dot(p, up) > top - .2f * s && Vector3.ProjectOnPlane(p - oko, up).magnitude < .17f * s).ToList();
        if (pts.Count < 50) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: za mało wierzchołków głowy — bez czapki"); return; }
        // Oś głowy: środek przekroju na wysokości opaski.
        var plaster = pts.Where(p => Mathf.Abs(Vector3.Dot(p, up) - (top - .09f * s)) < .012f * s).ToList();
        if (plaster.Count < 12) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: przekrój głowy pusty — bez czapki"); return; }
        float cR = (plaster.Min(p => Vector3.Dot(p, right)) + plaster.Max(p => Vector3.Dot(p, right))) * .5f;
        float cF = (plaster.Min(p => Vector3.Dot(p, fwd)) + plaster.Max(p => Vector3.Dot(p, fwd))) * .5f;
        Vector3 Os(float y) => right * cR + fwd * cF + up * y;
        const int pion = 10, obwod = 48;
        float Baza(float fi) => top - (.086f + .010f * Mathf.Max(0f, -Mathf.Cos(fi))) * s;
        float Wys(float fi, float j) => Mathf.Lerp(Baza(fi), top + .007f * s, Mathf.Pow(j / pion, .85f));
        // Promień głowy dla (kąt, wysokość): promień z zewnątrz do osi głowy trafia w zewnętrzną powierzchnię skóry
        // i włosów (siatka Rocketboxa jest rzadka — co 2–3 cm pierścień wierzchołków — więc same wierzchołki
        // zostawiały dziury, przez które korona wchodziła w potylicę).
        var r = new float[pion + 1, obwod];
        var pomiar = new GameObject("kierowca-czapka-pomiar") { hideFlags = HideFlags.HideAndDontSave };
        var siatka = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        try
        {
            siatka.SetVertices(wszystkie); siatka.SetTriangles(baked.triangles, 0); siatka.RecalculateBounds();
            var mc = pomiar.AddComponent<MeshCollider>(); mc.sharedMesh = siatka;
            for (int j = 0; j <= pion; j++)
                for (int i = 0; i < obwod; i++)
                {
                    float fi = 2f * Mathf.PI * i / obwod, y = Wys(fi, j);
                    var kier = right * Mathf.Sin(fi) + fwd * Mathf.Cos(fi);
                    var start = Os(y) + kier * .3f * s;
                    r[j, i] = mc.Raycast(new Ray(start, -kier), out var hit, .3f * s) ? Vector3.ProjectOnPlane(hit.point - Os(y), up).magnitude : 0f;
                }
        }
        finally { Object.DestroyImmediate(pomiar); Object.DestroyImmediate(siatka); }
        for (int j = 1; j <= pion; j++)
            for (int i = 0; i < obwod; i++)
            {
                if (r[j, i] <= 0f) r[j, i] = r[j - 1, i] * .82f;
                r[j, i] = Mathf.Min(r[j, i], r[j - 1, i]);   // korona zwęża się ku czubkowi
            }
        for (int i = 0; i < obwod; i++) r[pion, i] = 0f;
        for (int pass = 0; pass < 4; pass++)
        {
            var t = (float[,])r.Clone();
            for (int j = 0; j < pion; j++)
                for (int i = 0; i < obwod; i++)
                    r[j, i] = (t[j, (i + obwod - 1) % obwod] + 2f * t[j, i] + t[j, (i + 1) % obwod]) * .25f;
        }
        for (int pass = 0; pass < 2; pass++)
        {
            var t = (float[,])r.Clone();
            for (int j = 1; j < pion; j++)
                for (int i = 0; i < obwod; i++)
                    r[j, i] = (t[j - 1, i] + 2f * t[j, i] + t[j + 1, i]) * .25f;
        }
        // Korona w dowolnym punkcie (kąt fi, poziom jf 0…pion): interpolacja dwuliniowa, 1 cm tkaniny nad głową.
        Vector3 Korona(float fi, float jf, float naddatek = 0f)
        {
            float fx = Mathf.Repeat(fi / (2f * Mathf.PI) * obwod, obwod); int i0 = Mathf.FloorToInt(fx) % obwod, i1 = (i0 + 1) % obwod;
            jf = Mathf.Clamp(jf, 0f, pion); int j0 = Mathf.Min(Mathf.FloorToInt(jf), pion - 1), j1 = j0 + 1;
            float ai = fx - Mathf.Floor(fx), aj = jf - j0;
            float rr0 = Mathf.Lerp(r[j0, i0], r[j0, i1], ai), rr1 = Mathf.Lerp(r[j1, i0], r[j1, i1], ai);
            float u = jf / pion;
            float panel = .006f * s * Mathf.Max(0f, Mathf.Cos(fi)) * Mathf.Sin(Mathf.PI * u);   // usztywniony przód
            float rr = Mathf.Lerp(rr0, rr1, aj) + (.010f * s + panel + naddatek) * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
            float y0 = Wys(fi, j0), y1 = Wys(fi, j1);
            return Os(Mathf.Lerp(y0, y1, aj)) + (right * Mathf.Sin(fi) + fwd * Mathf.Cos(fi)) * rr;
        }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tKor = new List<int>(); var tDaszek = new List<int>(); var tLogo = new List<int>();
        for (int j = 0; j <= pion; j++)
            for (int i = 0; i <= obwod; i++)
            {
                float fi = 2f * Mathf.PI * (i % obwod) / obwod;
                v.Add(Korona(fi, j)); uv.Add(new Vector2(i / (float)obwod, j / (float)pion));
                if (j < pion && i < obwod) { int a = j * (obwod + 1) + i, b = a + obwod + 1; tKor.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            }
        // Daszek: od opaski, kąty ±62°, 7 cm do przodu, opada 14°, boki zaginają się w dół.
        int d0 = v.Count; const int luk = 16;
        for (int i = 0; i <= luk; i++)
        {
            float fi = Mathf.Deg2Rad * (-62f + 124f * i / luk);
            var wew = Korona(fi, 0f);
            var na = (right * Mathf.Sin(fi) * .45f + fwd * Mathf.Cos(fi)).normalized;
            float dl = .062f * s * Mathf.Pow(Mathf.Cos(fi), .5f) + .008f * s;
            var zew = wew + na * dl - up * (dl * Mathf.Tan(14f * Mathf.Deg2Rad) + .010f * s * Mathf.Sin(fi) * Mathf.Sin(fi));
            v.Add(wew); v.Add(zew); uv.Add(new Vector2(i / (float)luk, 0)); uv.Add(new Vector2(i / (float)luk, 1));
            if (i < luk) { int a = d0 + i * 2; tDaszek.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        }
        // Guzik na czubku.
        int g0 = v.Count; var czubek = Os(top + .009f * s);
        v.Add(czubek + up * .005f * s); uv.Add(new Vector2(.5f, .5f));
        for (int i = 0; i <= 10; i++) { float a = 2f * Mathf.PI * i / 10; v.Add(czubek + (right * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * .009f * s); uv.Add(new Vector2(.5f, .5f)); }
        for (int i = 0; i < 10; i++) tDaszek.AddRange(new[] { g0, g0 + 1 + i, g0 + 2 + i });
        // Byk BRAXHORN na przednim panelu (5,0 × 3,8 cm), siatka 7 × 5 dopasowana do krzywizny, 1,5 mm nad tkaniną.
        int l0 = v.Count; const int lx = 6, ly = 4;
        float rPrzod = Vector3.ProjectOnPlane(Korona(0f, 3.5f) - Os(Wys(0f, 3.5f)), up).magnitude;
        float katLogo = .025f * s / Mathf.Max(.03f * s, rPrzod), jLogo = 3.5f, dj = .019f * s / Mathf.Max(.001f * s, (Wys(0f, 5) - Wys(0f, 3)) * .5f);
        for (int y = 0; y <= ly; y++)
            for (int x = 0; x <= lx; x++)
            {
                float ux = x / (float)lx, uy = y / (float)ly;
                // Prawa strona postaci (fi > 0) jest po lewej stronie widza: u = 1 po stronie fi < 0, byk nie jest lustrzany.
                v.Add(Korona(Mathf.Lerp(-katLogo, katLogo, ux), jLogo + Mathf.Lerp(-dj, dj, uy), .0015f * s));
                uv.Add(new Vector2(1f - ux, uy));
                if (x < lx && y < ly)
                {
                    int a = l0 + y * (lx + 1) + x, b = a + lx + 1;
                    tLogo.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a, a + 1, b, a + 1, b + 1, b });
                }
            }
        float rOpaski = 0f; for (int i = 0; i < obwod; i++) rOpaski += r[0, i] + .010f * s; rOpaski /= obwod;
        float rx = rOpaski, rz = rOpaski, h = top + .007f * s - Baza(0f);
        var czapka = new GameObject("Czapka z daszkiem BRAXHORN");
        czapka.transform.SetParent(glowa, false); czapka.transform.localPosition = Vector3.zero; czapka.transform.localRotation = Quaternion.identity;
        var lok = v.Select(p => czapka.transform.InverseTransformPoint(p)).ToList();
        var m = new Mesh { name = "Czapka kierowcy dopasowana do głowy Male_Adult_14" };
        m.SetVertices(lok); m.SetUVs(0, uv); m.subMeshCount = 3;
        m.SetTriangles(tKor, 0); m.SetTriangles(tDaszek, 1); m.SetTriangles(tLogo, 2);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        string plik = BraxObozCharacters.Generated + "/kierowca-czapka.asset";
        var stara = AssetDatabase.LoadAssetAtPath<Mesh>(plik);
        if (stara) { EditorUtility.CopySerialized(m, stara); Object.DestroyImmediate(m); m = stara; } else AssetDatabase.CreateAsset(m, plik);
        czapka.AddComponent<MeshFilter>().sharedMesh = m;
        var tkanina = BraxObozMaterials.Plain("kierowca-czapka-tkanina", new Color(.075f, .08f, .088f), .12f);
        var daszek = BraxObozMaterials.Plain("kierowca-czapka-daszek", new Color(.30f, .62f, .10f), .22f);
        var logo = BraxObozMaterials.Plain("kierowca-czapka-byk", Color.white, .12f);
        var bykTex = HaftByka(new Color(.075f, .08f, .088f));
        if (bykTex) { logo.mainTexture = bykTex; EditorUtility.SetDirty(logo); } else BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak byka na czapkę " + Byk);
        var mr = czapka.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { tkanina, daszek, logo };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log("BRAXHORN_OBOZ_KIEROWCA czapka obciągnięta na głowie: obwód " + (2f * Mathf.PI * Mathf.Sqrt((rx * rx + rz * rz) * .5f) / K).ToString("0.00") +
            " m, korona " + (h / K).ToString("0.000") + " m, wierzchołków głowy " + pts.Count);
    }
    // Byk BRAXHORN „wyszyty” na tkaninie czapki: czarne tło grafiki zamienione na kolor tkaniny (bez prostokąta
    // wokół byka i bez przezroczystości), 256 px wystarcza na 5 cm haftu.
    static Texture2D HaftByka(Color tkanina)
    {
        if (!File.Exists(Byk)) return null;
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!src.LoadImage(File.ReadAllBytes(Byk))) return null;
            const int N = 256; var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var c = src.GetPixelBilinear((x + .5f) / N, (y + .5f) / N);
                    float m = Mathf.Clamp01(Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * 1.6f);
                    px[y * N + x] = Color.Lerp(tkanina, c, m);
                }
            var outTex = new Texture2D(N, N, TextureFormat.RGB24, true); outTex.SetPixels(px); outTex.Apply();
            string plik = BraxObozCharacters.Generated + "/kierowca-czapka-byk.png";
            File.WriteAllBytes(plik, outTex.EncodeToPNG()); Object.DestroyImmediate(outTex);
            AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(plik) is TextureImporter ti) { ti.maxTextureSize = 256; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(plik);
        }
        finally { Object.DestroyImmediate(src); }
    }
    // Czapka od właściciela (20.12.2026, Meshy GLB: czarna, złoty byk, złota lamówka daszka). Plik jest w prywatnych
    // zasobach właściciela (CI odszyfrowuje go z unity-tools/oboz/kierowca/czapka). Dopasowanie jak w podglądzie
    // z Blendera zatwierdzanym przez właściciela: skala z szerokości głowy na wysokości opaski + 1 cm tkaniny z każdej
    // strony, dół tyłu korony 11,2 cm pod czubkiem głowy, przód podniesiony o 3°, daszek w stronę, w którą patrzy
    // postać. Właściciel 20.12 03:44: „dlaczego tę czapkę tak poucinałeś z tyłu” — przy tej skali potylica
    // przebijała tył korony do 1,3 cm (poszarpana krawędź). Pomiar promieniami w Blenderze: czapka 8% większa
    // i 2 cm dalej do tyłu = zero przebić, tył korony cały i okrągły. Model i tekstury bez zmian; czapka jest
    // dzieckiem kości głowy.
    const string CzapkaGlb = "Assets/Source/Prywatne/Oboz/OwnerAssets/Kierowca/BRAXHORN_Black_Bull_Cap.glb";
    static bool CzapkaWlasciciela(SkinnedMeshRenderer smr, Mesh baked, Transform glowa, Transform postac)
    {
        var zrodlo = AssetDatabase.LoadAssetAtPath<GameObject>(CzapkaGlb);
        if (!zrodlo) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak czapki właściciela " + CzapkaGlb + " — kierowca bez czapki"); return false; }
        const float Zapas = .010f, Opaska = .112f, Przod = 3f, Wieksza = 1.08f, Cofnij = .020f;
        float s = K;
        var up = Vector3.up; var fwd = Vector3.ProjectOnPlane(postac.forward, up).normalized; var right = Vector3.Cross(up, fwd);
        var wszystkie = Swiat(smr, baked, glowa);
        float top = wszystkie.Max(p => Vector3.Dot(p, up));
        var pomiar = new GameObject("kierowca-czapka-pomiar") { hideFlags = HideFlags.HideAndDontSave };
        var siatka = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        GameObject cap = null;
        try
        {
            siatka.SetVertices(wszystkie); siatka.SetTriangles(baked.triangles, 0); siatka.RecalculateBounds();
            var mc = pomiar.AddComponent<MeshCollider>(); mc.sharedMesh = siatka;
            float Promien(Vector3 o, Vector3 k) => mc.Raycast(new Ray(o + k * .3f * s, -k), out var h, .3f * s) ? Vector3.Dot(h.point - o, k) : 0f;
            var hc = glowa ? glowa.position : wszystkie.OrderByDescending(p => p.y).First();
            var os = new Vector3(hc.x, top - Opaska * s, hc.z);
            float rp = 0, rl = 0, rf = 0, rb = 0;
            for (int it = 0; it < 3; it++)
            {
                rp = Promien(os, right); rl = Promien(os, -right); rf = Promien(os, fwd); rb = Promien(os, -fwd);
                os += right * (rp - rl) * .5f + fwd * (rf - rb) * .5f;
            }
            float szerGlowy = rp + rl;
            if (szerGlowy < .10f * s || szerGlowy > .25f * s) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: zły pomiar głowy " + szerGlowy / s + " m — bez czapki"); return false; }

            cap = PrefabUtility.InstantiatePrefab(zrodlo) as GameObject;
            if (!cap) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: nie można wstawić czapki GLB — bez czapki"); return false; }
            cap.name = "Czapka kierowcy BRAXHORN — oryginalny GLB właściciela";
            cap.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); cap.transform.localScale = Vector3.one;
            var lok = new List<Vector3>();
            foreach (var mf in cap.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh) foreach (var v in mf.sharedMesh.vertices) lok.Add(cap.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
            if (lok.Count < 100) { Object.DestroyImmediate(cap); BraxBuildQuality.Warn("OBÓZ KIEROWCA: czapka GLB bez siatki — bez czapki"); return false; }
            float yMin = lok.Min(v => v.y), yMax = lok.Max(v => v.y);
            var gora = lok.Where(v => v.y > yMin + .8f * (yMax - yMin)).ToList();
            float cx = gora.Average(v => v.x), cz = gora.Average(v => v.z);
            var odl = lok.Select(v => new Vector2(v.x - cx, v.z - cz).magnitude).ToList();
            float prog = odl.OrderBy(d => d).ElementAt(Mathf.Clamp(Mathf.FloorToInt(odl.Count * .97f), 0, odl.Count - 1));
            var dal = lok.Where((v, i) => odl[i] >= prog).ToList();
            var daszek = new Vector3(dal.Average(v => v.x) - cx, 0f, dal.Average(v => v.z) - cz).normalized;
            var bokCz = Vector3.Cross(Vector3.up, daszek);
            var tyl = lok.Where(v => Vector3.Dot(new Vector3(v.x - cx, 0, v.z - cz), daszek) < 0f).ToList();
            float szerKor = tyl.Max(v => Vector3.Dot(v, bokCz)) - tyl.Min(v => Vector3.Dot(v, bokCz));
            float dnoTylu = tyl.Min(v => v.y);
            float skala = (szerGlowy + 2f * Zapas * s) / Mathf.Max(1e-4f, szerKor) * Wieksza;
            var celPrzod = fwd * Mathf.Cos(Przod * Mathf.Deg2Rad) + up * Mathf.Sin(Przod * Mathf.Deg2Rad);
            var celGora = up * Mathf.Cos(Przod * Mathf.Deg2Rad) - fwd * Mathf.Sin(Przod * Mathf.Deg2Rad);
            var obrot = Quaternion.LookRotation(celPrzod, celGora) * Quaternion.Inverse(Quaternion.LookRotation(daszek, Vector3.up));
            var punkt = new Vector3(cx, dnoTylu, cz);
            cap.transform.localScale = Vector3.one * skala; cap.transform.rotation = obrot;
            cap.transform.position = os - obrot * (punkt * skala);
            float tylCzapki = lok.Min(v => Vector3.Dot(cap.transform.TransformPoint(v), fwd));
            float tylGlowy = Vector3.Dot(os - fwd * rb, fwd) - (Zapas + Cofnij) * s;
            cap.transform.position += fwd * (tylGlowy - tylCzapki);
            cap.transform.SetParent(glowa ? glowa : postac, true);
            if (PrefabUtility.IsPartOfPrefabInstance(cap)) PrefabUtility.UnpackPrefabInstance(cap, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var kontrola = cap.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            Debug.Log("BRAXHORN_OBOZ_KIEROWCA czapka w świecie: środek " + ((kontrola.center - (glowa ? glowa.position : postac.position)) / s).ToString("F3") +
                " m od kości głowy, rozmiar " + (kontrola.size / s).ToString("F3") + " m, czubek głowy " + ((top - (glowa ? glowa.position.y : 0f)) / s).ToString("0.000") + " m nad kością");
            foreach (var r in cap.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            // Review 50599436673: materiał glTF (metallic 1 + mapa metal/szorstkość) w Unity świecił jak metal — czarna
            // tkanina odbijała niebo w szarobiałe plamy („moro”). Ta sama tekstura koloru i normalnych z GLB właściciela,
            // ale matowa tkanina (bez metalu); złoty byk zostaje złotym haftem z tekstury koloru.
            foreach (var r in cap.GetComponentsInChildren<Renderer>(true))
            {
                var nowe = r.sharedMaterials.Select(m =>
                {
                    if (!m) return m;
                    Texture kolor = null, normalne = null;
                    foreach (var nazwa in m.GetTexturePropertyNames())
                    {
                        var tx = m.GetTexture(nazwa); if (!tx) continue;
                        var n = nazwa.ToLowerInvariant();
                        if (!kolor && (n.Contains("basecolor") || n == "_maintex")) kolor = tx;
                        else if (!normalne && (n.Contains("normal") || n == "_bumpmap")) normalne = tx;
                    }
                    var mat = BraxObozMaterials.Plain("kierowca-czapka-tkanina", Color.white, .16f);
                    // 23.12: obraz z GLB zostawał w APK bez kompresji i mipmap; ten sam obraz z osobnego pliku idzie jako ASTC.
                    var osobny = new[] { ".jpg", ".png" }.Select(x => Path.ChangeExtension(CzapkaGlb, null) + "_kolor" + x).FirstOrDefault(File.Exists);
                    if (osobny != null && AssetImporter.GetAtPath(osobny) is TextureImporter imp)
                    {
                        imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.mipmapEnabled = true; imp.isReadable = false; imp.alphaSource = TextureImporterAlphaSource.None;
                        imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed;
                        imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_4x4, compressionQuality = 50 });
                        imp.SaveAndReimport(); kolor = AssetDatabase.LoadAssetAtPath<Texture2D>(osobny) ?? kolor;
                    }
                    if (kolor) mat.mainTexture = kolor;
                    // Bez mapy normalnych z GLB: review 50639428000 — w słońcu każda wyspa UV świeciła pod innym kątem
                    // (inna baza stycznych niż w eksporcie Meshy), czapka wyglądała jak moro. Szwy są w teksturze koloru.
                    EditorUtility.SetDirty(mat);
                    Debug.Log("BRAXHORN_OBOZ_KIEROWCA czapka: tkanina matowa, kolor=" + (kolor ? kolor.name : "brak") + " normalne=pominięte (" + (normalne ? normalne.name : "brak") + ")");
                    return mat;
                }).ToArray();
                r.sharedMaterials = nowe;
            }
            float dl = (lok.Max(v => Vector3.Dot(v, daszek)) - lok.Min(v => Vector3.Dot(v, daszek))) * skala;
            Debug.Log("BRAXHORN_OBOZ_KIEROWCA czapka właściciela: szerokość głowy " + (szerGlowy / s).ToString("0.000") + " m, czapka " +
                (szerKor * skala / s).ToString("0.000") + " × " + (dl / s).ToString("0.000") + " m, korona " + ((yMax - yMin) * skala / s).ToString("0.000") +
                " m, przód +" + Przod + "°, daszek " + daszek);
            return true;
        }
        catch (Exception ex)
        {
            if (cap) Object.DestroyImmediate(cap);
            BraxBuildQuality.Warn("OBÓZ KIEROWCA: czapka właściciela nie założona — " + ex.Message);
            return false;
        }
        finally { Object.DestroyImmediate(pomiar); Object.DestroyImmediate(siatka); }
    }
}
