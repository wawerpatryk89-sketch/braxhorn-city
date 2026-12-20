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
            var baked = new Mesh();
            try
            {
                smr.BakeMesh(baked);
                float dol = baked.vertices.Min(v => t0.InverseTransformPoint(smr.transform.TransformPoint(v)).y);
                pod.transform.localPosition -= Vector3.up * dol;
                baked.Clear(); smr.BakeMesh(baked);
                Czapka(smr, baked, T("Head"), t0);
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
            BraxClaudeOsiedle.StreamAudio(Radio);
            k.radio = AssetDatabase.LoadAssetAtPath<AudioClip>(Radio);
            if (!k.radio) BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak muzyki radia " + Radio);
            Debug.Log("BRAXHORN_OBOZ_KIEROWCA Male_Adult_14 nadruk=BRAXHORN czapka=tak kształty=" + mesh.blendShapeCount +
                " mrug=" + (k.mrugL >= 0 && k.mrugP >= 0) + " szczęka=" + (k.szczeka >= 0) + " wizemy=" + k.wizemy.Length +
                " chód=" + k.metryNaSekunde.ToString("0.00") + " m/s radio=" + (k.radio ? k.radio.name : "brak") + " miejsce=" + (miejsce / K));
        }
        catch { Object.DestroyImmediate(go); throw; }
    }

    // Czapka z daszkiem dopasowana do głowy: korona = półelipsoida nad wierzchołkami głowy (ze zapasem 1,2–1,6 cm),
    // daszek z przodu (7,5 cm, lekko opadający i wygięty), guzik na czubku, z przodu byk BRAXHORN.
    static void Czapka(SkinnedMeshRenderer smr, Mesh baked, Transform glowa, Transform postac)
    {
        var mesh = smr.sharedMesh;
        int sub = -1;
        for (int i = 0; i < smr.sharedMaterials.Length; i++) if (smr.sharedMaterials[i] && smr.sharedMaterials[i].name.Contains("head")) sub = i;
        if (sub < 0 || sub >= mesh.subMeshCount) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: bez materiału głowy — bez czapki"); return; }
        var idx = new HashSet<int>(mesh.GetIndices(sub));
        var w = baked.vertices;
        var up = Vector3.up; var fwd = Vector3.ProjectOnPlane(postac.forward, up).normalized; var right = Vector3.Cross(up, fwd);
        var pts = idx.Select(i => smr.transform.TransformPoint(w[i])).ToList();
        if (pts.Count < 50) { BraxBuildQuality.Warn("OBÓZ KIEROWCA: za mało wierzchołków głowy — bez czapki"); return; }
        float top = pts.Max(p => Vector3.Dot(p, up));
        float s = K;   // metry w świecie
        float baza = top - .105f * s;
        var gora = pts.Where(p => Vector3.Dot(p, up) >= baza - .01f * s).ToList();
        float minR = gora.Min(p => Vector3.Dot(p, right)), maxR = gora.Max(p => Vector3.Dot(p, right));
        float minF = gora.Min(p => Vector3.Dot(p, fwd)), maxF = gora.Max(p => Vector3.Dot(p, fwd));
        float rx = (maxR - minR) * .5f + .012f * s, rz = (maxF - minF) * .5f + .015f * s, h = (top - baza) + .016f * s;
        var srodek = right * ((minR + maxR) * .5f) + fwd * ((minF + maxF) * .5f) + up * (baza - .004f * s);
        // Lekko przechylona: przód korony 1 cm niżej (czapka zsunięta na czoło, jak się nosi).
        Vector3 Korona(float teta, float fi)
        {
            float c = Mathf.Cos(teta);
            var p = right * (rx * c * Mathf.Sin(fi)) + fwd * (rz * c * Mathf.Cos(fi)) + up * (h * Mathf.Sin(teta));
            float przod = Mathf.Max(0f, Mathf.Cos(fi)) * (1f - Mathf.Sin(teta));
            return srodek + p - up * (.010f * s * przod);
        }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tKor = new List<int>(); var tDaszek = new List<int>(); var tLogo = new List<int>();
        const int pion = 9, obwod = 40;
        for (int j = 0; j <= pion; j++)
            for (int i = 0; i <= obwod; i++)
            {
                float teta = Mathf.PI * .5f * j / pion, fi = 2f * Mathf.PI * i / obwod;
                v.Add(Korona(teta, fi)); uv.Add(new Vector2(i / (float)obwod, j / (float)pion));
                if (j < pion && i < obwod) { int a = j * (obwod + 1) + i, b = a + obwod + 1; tKor.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            }
        // Daszek: od dolnej krawędzi korony (fi −68°…+68°), 7,5 cm do przodu, opada 12° i zagina się po bokach.
        int d0 = v.Count; const int luk = 16;
        for (int i = 0; i <= luk; i++)
        {
            float fi = Mathf.Deg2Rad * (-68f + 136f * i / luk);
            var wew = Korona(0f, fi);
            var na = (right * Mathf.Sin(fi) * .55f + fwd * Mathf.Cos(fi)).normalized;
            float dl = .078f * s * Mathf.Pow(Mathf.Cos(fi), .6f) + .012f * s;
            var zew = wew + na * dl - up * (dl * Mathf.Tan(12f * Mathf.Deg2Rad) + .006f * s * Mathf.Abs(Mathf.Sin(fi)));
            v.Add(wew); v.Add(zew); uv.Add(new Vector2(i / (float)luk, 0)); uv.Add(new Vector2(i / (float)luk, 1));
            if (i < luk) { int a = d0 + i * 2; tDaszek.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        }
        // Guzik na czubku.
        int g0 = v.Count; var czubek = srodek + up * (h + .002f * s);
        v.Add(czubek + up * .006f * s); uv.Add(new Vector2(.5f, .5f));
        for (int i = 0; i <= 10; i++) { float a = 2f * Mathf.PI * i / 10; v.Add(czubek + (right * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * .009f * s); uv.Add(new Vector2(.5f, .5f)); }
        for (int i = 0; i < 10; i++) tDaszek.AddRange(new[] { g0, g0 + 1 + i, g0 + 2 + i });
        // Byk BRAXHORN na przodzie korony (5,6 × 4,2 cm), 2 mm nad tkaniną.
        int l0 = v.Count;
        var przodKor = Korona(Mathf.Deg2Rad * 30f, 0f); var nKor = (przodKor - (srodek + up * h * .3f)).normalized;
        var lr = Vector3.Cross(nKor, Vector3.ProjectOnPlane(up, nKor).normalized).normalized; var lu = Vector3.Cross(lr, nKor);
        var o = przodKor + nKor * .002f * s;
        float bw = .028f * s, bh = .021f * s;
        v.Add(o - lr * bw - lu * bh); v.Add(o + lr * bw - lu * bh); v.Add(o + lr * bw + lu * bh); v.Add(o - lr * bw + lu * bh);
        uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
        tLogo.AddRange(new[] { l0, l0 + 1, l0 + 2, l0, l0 + 2, l0 + 3, l0, l0 + 2, l0 + 1, l0, l0 + 3, l0 + 2 });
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
        var logo = BraxObozMaterials.Plain("kierowca-czapka-byk", Color.white, .2f);
        var bykTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Byk);
        if (bykTex) { logo.mainTexture = bykTex; EditorUtility.SetDirty(logo); } else BraxBuildQuality.Warn("OBÓZ KIEROWCA: brak byka na czapkę " + Byk);
        var mr = czapka.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { tkanina, daszek, logo };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log("BRAXHORN_OBOZ_KIEROWCA czapka: obwód " + (2f * Mathf.PI * Mathf.Sqrt((rx * rx + rz * rz) * .5f) / K).ToString("0.00") +
            " m, korona " + (h / K).ToString("0.000") + " m, wierzchołków głowy " + pts.Count);
    }
}
