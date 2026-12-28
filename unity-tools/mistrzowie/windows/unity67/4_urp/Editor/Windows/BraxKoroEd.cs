#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// KORO I AURELIA NA WYSPIE (28.12.2026): modele i ruchy właściciela z paczki koro-v4, ustawione w jaskini kolegi. Import i ustawienie szkieletu według KoroSetup.cs z paczki.
public static class BraxKoroEd
{
    const string B = "Assets/WyspaZwierzat/Koro/", J = "Assets/WyspaZwierzat/Dane/jaskinia_koro.json"; const float K = 1.2944444f; static Vector3 Poz => BraxWyspaZw.Poz; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    [Serializable] sealed class P { public float x, y, z, obrot_y, wysokosc_m; public Vector3 W => Poz + new Vector3(x, y, z) * K; }
    [Serializable] sealed class JK { public P start, legowisko, tron, wejscie, bicie_w_piers_na_placu; } [Serializable] sealed class JF { public P miejsce; } [Serializable] sealed class JT { public P srodek; public P[] granica; } [Serializable] sealed class JS { public P swietlik, sonda; public float swietlik_promien_m; }
    [Serializable] sealed class Plik { public JK koro; public JF kwiat_aurelia; public JT teren; public P[] wspinaczka; public JS swiatlo; }
    static readonly string[] Ruchy = { "Idle", "Alert", "Walk", "Display", "Roar", "Charge", "Smash", "Climb", "Watch", "Descend", "RendThrow" };
    static void Model(string f, bool ruch)
    {
        var i = (ModelImporter)AssetImporter.GetAtPath(f); if (i == null) throw new Exception("brak " + f); var t = ruch ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None; if (i.animationType == t && i.importAnimation == ruch && i.animationCompression == ModelImporterAnimationCompression.Off) return;
        i.importAnimation = ruch; i.animationType = t; i.animationCompression = ModelImporterAnimationCompression.Off; i.meshCompression = ModelImporterMeshCompression.Off; i.importNormals = ModelImporterNormals.Import; i.importCameras = false; i.importLights = false; i.globalScale = 1f; i.SaveAndReimport();
    }
    static string Ubierz(GameObject g)
    {
        var sh = Shader.Find("Braxhorn/Koro"); if (!sh) throw new Exception("nie ma shadera Braxhorn/Koro"); var zdj = AssetDatabase.LoadAssetAtPath<Texture2D>(B + "Koro_Albedo.png"); var op = new List<string>(); foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            string id = r.name.Split('_').Last(); var sk = r as SkinnedMeshRenderer; if (sk) { sk.quality = SkinQuality.Bone4; var b = sk.localBounds; b.Expand(5.5f); sk.localBounds = b; } var m = new Material(sh) { name = r.name }; m.SetFloat("_Smoothness", id == "Gloss" ? .75f : id == "Wet" ? .64f : id == "Horn" ? .48f : id == "Coat" ? .18f : id == "Iris" ? .52f : .31f); if (id == "Coat" || id == "Hide") { m.SetTexture("_MainTex", zdj); m.SetFloat("_Photo", 1f); }
            m.SetFloat("_Emission", id == "Fire" ? 2.7f : id == "Iris" ? .20f : id == "Light" ? 1.45f : id == "Gold" ? .15f : 0f); m.SetFloat("_Breeze", sk ? 0f : 1f); m.SetFloat("_Futro", id == "Coat" ? 1f : 0f); m.SetFloat("_Przeswit", sk ? 0f : .8f); string p = B + "mat_" + r.name.Replace(' ', '_') + ".mat"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); r.sharedMaterials = Enumerable.Repeat(m, Mathf.Max(1, r.sharedMaterials.Length)).ToArray(); op.Add(r.name);
        }
        return string.Join(" ", op);
    }
    public static string Wstaw(Scene s)
    {
        if (!File.Exists(B + "Koro.fbx")) return "nie ma " + B + "Koro.fbx (wgraj koro)"; var d = JsonUtility.FromJson<Plik>(File.ReadAllText(J)); d.kwiat_aurelia.miejsce = new P { x = 475.6f, y = 15.4f, z = -94.3f, obrot_y = 131f };      /* kwiat rośnie w środku jaskini, w słońcu pod świetlikiem, za legowiskiem (właściciel 28.12.2026, 23:52); wysokość dokłada BraxAurelia z prawdziwej skały */ Model(B + "Koro.fbx", true); Model(B + "Aurelia.fbx", false); if (AssetImporter.GetAtPath(B + "Koro_Albedo.png") is TextureImporter ti && (ti.wrapMode != TextureWrapMode.Clamp || ti.anisoLevel != 8)) { ti.npotScale = TextureImporterNPOTScale.None; ti.maxTextureSize = 2048; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 8; ti.SaveAndReimport(); }
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | Koro").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | Koro").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s);
        var ruchy = AssetDatabase.LoadAllAssetsAtPath(B + "Koro.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).GroupBy(c => c.name.Split('|').Last()).ToDictionary(c => c.Key, c => c.First(), StringComparer.OrdinalIgnoreCase); var brak = Ruchy.Where(r => !ruchy.ContainsKey(r)).ToList(); if (brak.Count > 0) return "brak ruchów " + string.Join(" ", brak) + ", są: " + string.Join(" ", ruchy.Keys);
        var root = new GameObject("Koro"); root.transform.SetParent(kor, false); var an = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(B + "Koro.fbx")); an.name = "Silverback"; an.transform.SetParent(root.transform, false); foreach (var a in an.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); foreach (var a in an.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a); string czesci = Ubierz(an);
        var mo = an.AddComponent<Animation>(); mo.playAutomatically = false; mo.cullingType = AnimationCullingType.AlwaysAnimate; foreach (var r in Ruchy) { string p = B + "ruch_" + r + ".anim"; AssetDatabase.DeleteAsset(p); var c = Object.Instantiate(ruchy[r]); c.name = r; c.legacy = true; AssetDatabase.CreateAsset(c, p); mo.AddClip(c, r); } mo.clip = mo.GetClip("Idle"); mo.clip.SampleAnimation(an, 0f);
        // zwrot szkieletu: linia barków w spokoju, tak jak w KoroSetup
        var w = an.GetComponentsInChildren<Transform>(true); Transform T(string n) => w.First(t => t.name == n); var diff = T("Upper.L").position - T("Upper.R").position; var fw = Vector3.Cross(Vector3.up, diff); if (Vector3.Dot(fw, T("Head").position - T("Pelvis").position) < 0f) fw = -fw; fw += Vector3.ProjectOnPlane(diff, Vector3.up) * ((6f * Mathf.Cos(.7992f) + 5f * Mathf.Sin(.7992f)) / 369f); var fa = new GameObject("Facing").transform; fa.SetParent(root.transform, false); an.transform.SetParent(fa, false); fa.rotation = Quaternion.FromToRotation(fw.normalized, Vector3.forward);
        var au = T("Head").gameObject.AddComponent<AudioSource>(); au.playOnAwake = false; au.loop = false; au.dopplerLevel = 0f; au.spatialBlend = 1f; au.minDistance = 7f; au.maxDistance = 190f; au.rolloffMode = AudioRolloffMode.Logarithmic; AudioClip D(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(B + "Dzwieki/" + n + ".wav");
        var ks = root.AddComponent<BraxKoro>(); ks.ruch = mo; ks.glos = au; ks.oddech = D("Breath"); ks.pomruk = D("Growl"); ks.beben = D("Drum"); ks.ryk = D("Roar"); ks.zryw = D("Bark"); ks.kora = D("Tree"); ks.piesc = D("Fist"); ks.krok = D("Step"); ks.K = K; ks.legowisko = d.koro.legowisko.W; ks.start = d.koro.start.W; ks.wejscie = d.koro.wejscie.W; ks.plac = d.koro.bicie_w_piers_na_placu.W; ks.srodekPlacu = d.teren.srodek.W; ks.kwiat = d.kwiat_aurelia.miejsce.W; ks.komora = d.swiatlo.sonda.W; ks.granica = d.teren.granica.Select(q => new Vector2(q.W.x, q.W.z)).ToArray(); ks.pnie = d.wspinaczka.Select(q => q.W).ToArray(); ks.pnieKat = d.wspinaczka.Select(q => q.obrot_y).ToArray();
        var cz = new GameObject("bryła"); cz.transform.SetParent(root.transform, false); var rb = cz.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; var ca = cz.AddComponent<CapsuleCollider>(); ca.center = Vector3.up * 1.56f; ca.radius = .9f; ca.height = 3.12f; root.transform.localScale = Vector3.one * K; root.transform.SetPositionAndRotation(d.koro.start.W, Quaternion.Euler(0f, d.koro.start.obrot_y, 0f));
        var kw = new GameObject("Aurelia"); kw.transform.SetParent(kor, false); var bl = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(B + "Aurelia.fbx")); bl.name = "Kwiat"; bl.transform.SetParent(kw.transform, false); czesci += " | " + Ubierz(bl); kw.transform.localScale = Vector3.one * K; kw.transform.SetPositionAndRotation(d.kwiat_aurelia.miejsce.W, Quaternion.Euler(0f, d.kwiat_aurelia.miejsce.obrot_y, 0f)); var lo = new GameObject("pyłek"); lo.transform.SetParent(kw.transform, false); lo.transform.localPosition = new Vector3(0f, .74f, .075f); var li = lo.AddComponent<Light>(); li.type = LightType.Point; li.range = 4.5f; li.color = new Color(.38f, 1f, .78f); li.intensity = .4f; li.shadows = LightShadows.None; kw.AddComponent<BraxAurelia>().pylek = li;
        // wnętrze jaskini: własne odbicia, żeby kamień nie odbijał nieba
        var so = new GameObject("sonda jaskini").AddComponent<ReflectionProbe>(); so.transform.SetParent(kor, false); so.transform.position = d.swiatlo.sonda.W; so.size = new Vector3(26f, 18f, 30f) * K; so.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; so.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake; so.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces; so.resolution = 128; so.importance = 5; so.blendDistance = 3f; so.farClipPlane = 120f;
        var ob = new Bounds(root.transform.position, Vector3.zero); foreach (var r in root.GetComponentsInChildren<Renderer>()) { if (r is SkinnedMeshRenderer q) { var me = new Mesh(); q.BakeMesh(me, true); var b = me.bounds; for (int i = 0; i < 8; i++) ob.Encapsulate(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))); Object.DestroyImmediate(me); } }
        AssetDatabase.SaveAssets(); return "Koro " + root.transform.position.ToString("F1") + ", wysokość " + (ob.size.y / K).ToString("F2") + " m, dół " + (ob.min.y - root.transform.position.y).ToString("F2") + ", ruchów " + mo.GetClipCount() + ", dźwięków " + new[] { ks.oddech, ks.pomruk, ks.beben, ks.ryk, ks.zryw, ks.kora, ks.piesc, ks.krok }.Count(c => c) + ", części " + czesci + ", Aurelia " + kw.transform.position.ToString("F1");
    }
}
#endif
