#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// SPRAWDZANIE BEZ WŁĄCZANIA GRY (26.12.2026): „proba brax” robi arkusz ruchów Braxa z filmu na podłodze i mierzy, czy stoi; „proba sedzia” fotografuje zapowiadającego w prawdziwej klatce z wyłączanymi po kolei efektami.
public static class BraxProba
{
    const float K = 1.2944444f;
    static void Arkusz(List<Texture2D> kad, int kol, string n) { int W = kad[0].width, H = kad[0].height, wi = (kad.Count + kol - 1) / kol; var ar = new Texture2D(W * kol, H * wi, TextureFormat.RGB24, false); for (int i = 0; i < kad.Count; i++) ar.SetPixels32(i % kol * W, (wi - 1 - i / kol) * H, W, H, kad[i].GetPixels32()); ar.Apply(); File.WriteAllBytes(Path.Combine(BraxWindowsPraca.Katalog, n + ".jpg"), ar.EncodeToJPG(88)); foreach (var t in kad) Object.DestroyImmediate(t); Object.DestroyImmediate(ar); }
    static Texture2D Zdjecie(Camera ka, RenderTexture rt, int razy) { for (int i = 0; i < razy; i++) ka.Render(); var pr = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = pr; return t; }

    public static string Brax()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var g = Object.FindObjectsByType<BraxGymPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => q.GetComponent<BraxCialo>()); if (!g) return "nie ma Braxa w otwartej scenie";
        var ps = EditorSceneManager.NewPreviewScene(); var wy = new List<string>(); try
        {
            var kop = Object.Instantiate(g.gameObject); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kop, ps); kop.SetActive(true); kop.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); foreach (var q in kop.GetComponentsInChildren<Camera>(true)) q.enabled = false; foreach (var q in kop.GetComponentsInChildren<Light>(true)) q.enabled = false; var c = kop.GetComponent<BraxCialo>(); var gr = kop.GetComponent<BraxGymPlayer>(); foreach (var q in kop.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { q.forceMatrixRecalculationPerRender = true; q.updateWhenOffscreen = true; }
            GameObject Ob(string n) { var o = new GameObject(n); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(o, ps); return o; } void Lampa(Vector3 e, float i) { var s = Ob("światło").AddComponent<Light>(); s.type = LightType.Directional; s.intensity = i; s.shadows = LightShadows.Soft; s.transform.rotation = Quaternion.Euler(e); } Lampa(new Vector3(42f, 205f, 0f), 1.5f); Lampa(new Vector3(20f, 40f, 0f), .6f);
            var pod = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pod, ps); pod.transform.position = Vector3.down * .05f; pod.transform.localScale = new Vector3(6f, .1f, 6f);
            var ka = Ob("kamera").AddComponent<Camera>(); ka.scene = ps; ka.clearFlags = CameraClearFlags.SolidColor; ka.backgroundColor = new Color(.42f, .45f, .5f); ka.nearClipPlane = .05f; ka.farClipPlane = 60f; ka.fieldOfView = 30f; ka.enabled = false; var rt = new RenderTexture(420, 520, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; ka.targetTexture = rt; var kad = new List<Texture2D>();
            AnimationClip idle = null; if (gr.clips) { var st = gr.clips.GetClip("Idle"); idle = st; }
            foreach (var r in new[] { "GRA", "StoiTwardo", "ChodTwardy", "Trucht", "BiegT", "Klaszcze", "Wiwat", "Rozgrzewka", "Klaszcze2", "Macha", "Wygrana", "Garda2", "Garda" })
            {
                if (idle) idle.SampleAnimation(gr.clips.gameObject, .3f); if (r != "GRA") { if (BraxRuchy.R("brax", r) == null) { wy.Add("brak " + r); continue; } c.Graj(r, 0f, 1f, true); c.Krok(.001f); c.Krok(Mathf.Max(.2f, c.Dlugosc) * .37f); for (int i = 0; i < 12; i++) { if (idle) idle.SampleAnimation(gr.clips.gameObject, .3f); c.Krok(1f / 60f); } }
                else wy.Add("kość nad biodrami obrócona względem zapamiętanej o " + Quaternion.Angle(c.posrednie[0], Quaternion.Inverse(c.transform.rotation) * c.kosc[0].parent.rotation).ToString("F0") + " st., biodra zapamiętane " + c.biodraY.ToString("F2"));
                float bi = c.kosc[0].position.y, gl = c.kosc[5].position.y, st0 = Mathf.Min(c.kosc[13].position.y, c.kosc[21].position.y); wy.Add(r + " biodra " + bi.ToString("F2") + " głowa " + gl.ToString("F2") + " palce " + st0.ToString("F2")); foreach (float kat in new[] { 180f, 110f }) { var cel = Vector3.up * 1.15f; ka.transform.position = cel + Quaternion.Euler(3f, kat, 0f) * Vector3.back * 5.2f; ka.transform.LookAt(cel); kad.Add(Zdjecie(ka, rt, 1)); }
            }
            Arkusz(kad, 8, "proba_brax"); ka.targetTexture = null; Object.DestroyImmediate(rt);
        }
        finally { EditorSceneManager.ClosePreviewScene(ps); }
        return string.Join(" | ", wy);
    }

    /// <summary>Dwie naprawy: sędziowie mieli strój tylko na części siatki (reszta świeciła gołym, szarym materiałem z pliku), a dane szkieletu Braxa zmierzono na leżąco, więc w walce i w filmie leżał w podłodze.</summary>
    public static string Napraw()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var wy = new List<string>(); foreach (var id in new[] { "A1", "A2" })
        {
            string kat = "Assets/PlayableGenerated/Mistrzowie/Sedziowie/", p = kat + "Sedzia_" + id + ".prefab"; var st = AssetDatabase.LoadAssetAtPath<Material>(kat + "Stroj_" + id + ".mat"); if (!st || !File.Exists(p)) { wy.Add("brak sędziego " + id); continue; }
            var k = PrefabUtility.LoadPrefabContents(p); try { int n = 0; foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (r.name != "Referee_" + id) continue; var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] != st) { wy.Add(id + " część " + i + " miała " + (m[i] ? m[i].name + (m[i].HasProperty("_BaseMap") && m[i].GetTexture("_BaseMap") ? " z obrazem" : " bez obrazu") : "nic")); m[i] = st; n++; } r.sharedMaterials = m; } if (n > 0) PrefabUtility.SaveAsPrefabAsset(k, p); } finally { PrefabUtility.UnloadPrefabContents(k); }
        }
        var g = Object.FindObjectsByType<BraxGymPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(q => q.GetComponent<BraxCialo>()); if (!g || !g.visual) { wy.Add("nie ma Braxa w otwartej scenie"); return string.Join(" | ", wy); }
        var c = g.GetComponent<BraxCialo>(); float stare = c.biodraY; var ko = (Transform[])c.kosc.Clone(); BraxRuchy.Laduj(); var nazwy = BraxRuchy.Kosci; Transform B(string n) { int i = Array.IndexOf(nazwy, n); return i >= 0 && i < ko.Length ? ko[i] : null; }
        var poz = g.visual.GetComponentsInChildren<Transform>(true).Select(t => (t, p: t.localPosition, r: t.localRotation, s: t.localScale)).ToArray(); string bl; try
        {
            // z pozy T tylko obroty, długości kości zostają takie, jakie ma w grze; potem stawiam ją pionowo, przodem do przodu postaci
            BraxWindowsZycie.PozaSkinowania(g.visual.gameObject); foreach (var (t, p, r, s) in poz) { t.localPosition = p; t.localScale = s; } var up = (B("Neck").position - B("Hips").position).normalized; var pr = (B("RightUpLeg").position - B("LeftUpLeg").position).normalized; var q0 = Quaternion.LookRotation(Vector3.Cross(pr, up), up); wy.Add("poza T była obrócona o " + Quaternion.Angle(q0, g.transform.rotation).ToString("F0") + " st."); g.visual.rotation = g.transform.rotation * Quaternion.Inverse(q0) * g.visual.rotation;
            float dol = BraxNowaPostac.Zmierz(g.visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(q => q.enabled).ToArray()).dol; bl = c.Ustaw(B, g.transform.InverseTransformPoint(new Vector3(g.transform.position.x, dol, g.transform.position.z)).y);
        }
        finally { foreach (var (t, p, r, s) in poz) { t.localPosition = p; t.localRotation = r; t.localScale = s; } }
        if (bl != null) wy.Add("Brax: " + bl); else { PrefabUtility.RecordPrefabInstancePropertyModifications(c); EditorUtility.SetDirty(c); EditorSceneManager.MarkSceneDirty(g.gameObject.scene); wy.Add("Brax: biodra " + stare.ToString("F2") + " → " + c.biodraY.ToString("F2") + ", stopa " + c.stopaY.ToString("F2") + ", palce " + c.palceY.ToString("F2")); }
        AssetDatabase.SaveAssets(); return string.Join(" | ", wy);
    }

    static UnityEngine.SceneManagement.Scene Otworz(string n) { string p = AssetDatabase.FindAssets(n + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(x => Path.GetFileNameWithoutExtension(x) == n); return EditorSceneManager.OpenScene(p, OpenSceneMode.Additive); }
    public static string Sedzia()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var s1 = Otworz("Mistrzowie_A1_Arena_Wnetrze"); var s2 = Otworz("Mistrzowie_A1_Arena"); var rig = new GameObject("próba"); var wy = new List<string>(); float odb = RenderSettings.reflectionIntensity; var daleko = new List<Light>(); try
        {
            var se = Object.FindObjectsByType<BraxSedziaGali>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(q => q.arena == 1); var d = se.transform.TransformDirection(Vector3.back); d.y = 0f; d.Normalize(); var sr = se.transform.position; var o = (GameObject)Object.Instantiate(se.prefab.gameObject, rig.transform); o.transform.SetPositionAndRotation(sr - d * 2.9f * K, Quaternion.LookRotation(d)); o.transform.localScale = Vector3.one * Mathf.Abs(se.transform.lossyScale.x);
            string fbx = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(o.GetComponentInChildren<SkinnedMeshRenderer>()) is Object z && z ? z : o.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh); var kl = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(q => q.name == "Second"); if (kl) kl.SampleAnimation(o, kl.length * .4f);
            foreach (var q in o.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { q.forceMatrixRecalculationPerRender = true; q.updateWhenOffscreen = true; wy.Add(q.name + " warstwy " + q.renderingLayerMask + " materiały " + string.Join("+", q.sharedMaterials.Where(m => m).Select(m => m.name + "/" + m.shader.name + " metal " + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-") + " gładkość " + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-")))); }
            var lampy = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(l => l.enabled && l.type != LightType.Directional && (l.transform.position - o.transform.position).magnitude < l.range + 2f).OrderBy(l => (l.transform.position - o.transform.position).magnitude).ToArray(); wy.Add("lamp w zasięgu " + lampy.Length + ": " + string.Join("; ", lampy.Take(14).Select(l => l.name + " " + l.type + " moc " + l.intensity.ToString("F1") + " zasięg " + l.range.ToString("F0") + " odl " + (l.transform.position - o.transform.position).magnitude.ToString("F0") + " cień " + l.shadows)));
            var kam = new GameObject("kamera").AddComponent<Camera>(); kam.transform.SetParent(rig.transform); kam.enabled = false; kam.fieldOfView = 33f; kam.nearClipPlane = .05f; kam.farClipPlane = 400f; var ud = kam.gameObject.AddComponent<UniversalAdditionalCameraData>(); ud.renderPostProcessing = true; var gl = o.transform.position; kam.transform.position = gl + Quaternion.AngleAxis(12f, Vector3.up) * d * 2.6f * K + Vector3.up * 1.4f * K; kam.transform.LookAt(gl + Vector3.up * 1.45f * K); var rt = new RenderTexture(800, 450, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); kam.targetTexture = rt; var kad = new List<Texture2D>();
            Light Film(Vector3 p, float r, float kat, bool cien) { var l = new GameObject("film").AddComponent<Light>(); l.transform.SetParent(rig.transform); l.type = LightType.Spot; l.transform.position = p; l.range = r; l.spotAngle = kat; l.innerSpotAngle = kat * .55f; l.shadows = cien ? LightShadows.Soft : LightShadows.None; l.transform.LookAt(gl + Vector3.up * 1.2f * K); l.intensity = 0f; return l; }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.range > 500f && l.type != LightType.Directional) { daleko.Add(l); l.enabled = false; } kad.Add(Zdjecie(kam, rt, 10));
            // stare i nowe moce świateł filmu
            var bok = Vector3.Cross(Vector3.up, d); var gora = Film(sr + bok * 4.6f * K + Vector3.up * 9.6f * K + d * 6f * K, 34f * K, 30f, false); gora.intensity = .135f * 260f; kad.Add(Zdjecie(kam, rt, 10)); gora.intensity = .135f * BraxWejscieMM.Moc(.75f, 13f * K, gora.range); kad.Add(Zdjecie(kam, rt, 10));
            var klucz = Film(gl + d * 4f * K + bok * 2.4f * K + Vector3.up * 3.4f * K, 14f * K, 40f, true); klucz.color = new Color(1f, .95f, .88f); klucz.intensity = BraxWejscieMM.Moc(1.1f, (klucz.transform.position - gl).magnitude, klucz.range); kad.Add(Zdjecie(kam, rt, 10)); Arkusz(kad, 2, "proba_sedzia"); kam.targetTexture = null; Object.DestroyImmediate(rt);
        }
        finally { RenderSettings.reflectionIntensity = odb; foreach (var l in daleko) if (l) l.enabled = true; Object.DestroyImmediate(rig); EditorSceneManager.CloseScene(s2, true); EditorSceneManager.CloseScene(s1, true); }
        return string.Join(" | ", wy);
    }
}
#endif
