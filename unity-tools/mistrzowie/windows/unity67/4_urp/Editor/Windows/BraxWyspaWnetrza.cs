#if UNITY_EDITOR && BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// WNĘTRZA PRZYSTANI (właściciel 28.12.2026, 19:18: „ślepy jesteś, nie widzisz tych wszystkich buraków”, „Tragedia”): zamiast kolorowych klocków na półkach prawdziwy towar, meble, plakaty, rośliny, światło i ludzie. Układ jest w pliku Dane/wnetrza.txt,
// modele w Modele/wnetrza/*.glb (Poly Haven, CC0, i własne). Krok „zwyspa wnetrza”.
public static class BraxWyspaWnetrza
{
    const string R = "Assets/WyspaZwierzat/", KA = R + "Modele/wnetrza"; const float K = 1.2944444f; static Vector3 Poz => BraxWyspaZw.Poz; static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static float F(string s) => float.Parse(s, Inv);
    /// <summary>właściciel 28.12.2026, 20:25: „ani animacji nie miały nic, tragedia”. Człowiek wraca dopiero, gdy się rusza i właściciel go zaakceptuje.</summary>
    public static bool LudzieWlaczeni = false;
    public static string Zrob(Scene s)
    {
        string pl = R + "Dane/wnetrza.txt"; if (!File.Exists(pl) || !AssetDatabase.IsValidFolder(KA)) return "nie ma pliku wnętrz"; var li = File.ReadAllLines(pl).Select(x => x.Trim().Split(';')).Where(x => x.Length > 3).ToArray(); var glb = Directory.GetFiles(KA, "*.glb").Select(x => x.Replace('\\', '/')).OrderBy(x => x).ToArray(); string ob = BraxWyspaWyglad.ObrazyZ(glb.Append(R + "Modele/budowle/1_przystan.glb").Append(R + "Modele/budowle/2_plaza.glb"));
        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | wnętrza przystani").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | wnętrza przystani").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); kor.position = Poz;
        string prz = R + "Modele/budowle/1_przystan.glb"; foreach (var m in new[] { "tynk", "podloga", "deska", "drewno" }) { BraxWyspaWyglad.Budowlany(prz, m); BraxWyspaWyglad.Budowlany(R + "Modele/budowle/2_plaza.glb", m); }
        var wz = new Dictionary<string, (Transform t, string g)>(); foreach (var g in glb) { var z = AssetDatabase.LoadAssetAtPath<GameObject>(g); if (z) foreach (var t in z.GetComponentsInChildren<Transform>(true)) if (t.GetComponentInChildren<MeshFilter>(true) && !wz.ContainsKey(t.name)) wz[t.name] = (t, g); }
        int rz = 0, sw = 0, wyc = 0, lu = 0; var brak = new HashSet<string>(); var bl = new List<string>(); var grupy = new Dictionary<string, Transform>(); Transform Gr(string n) { if (!grupy.TryGetValue(n, out var t)) { t = new GameObject(n).transform; t.SetParent(kor, false); grupy[n] = t; } return t; }
        // stare klocki, wiszące w siatce budynku, znikają (kopia siatki, plik autora zostaje nietknięty)
        var mod = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | modele"); foreach (var gr in li.Where(x => x[0] == "U").GroupBy(x => x[1])) { try { wyc += Wytnij(mod, gr.Key, gr.ToArray()); } catch (Exception e) { bl.Add(gr.Key + ": " + e.Message); } }
        foreach (var f in li.Where(x => x[0] == "R"))
        {
            if (!wz.TryGetValue(f[1], out var w)) { brak.Add(f[1]); continue; } var p = new Vector3(F(f[2]), F(f[3]), F(f[4])) * K; float yaw = F(f[5]), poch = F(f[6]), sk = F(f[7]), zas = F(f[9]) * K; var o = Object.Instantiate(w.t.gameObject, Gr(f[1].StartsWith("drogowskaz") ? "drogowskazy" : p.x < -150f ? "plaża" : p.x < 20f ? p.x < -30f ? "bar" : "powitalny" : p.x < 60f ? "kasa" : p.x < 110f ? "toalety" : "jeepy"), false); o.name = f[1]; o.transform.localPosition = p; o.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(poch, 0f, 0f); o.transform.localScale = Vector3.one * K * sk;
            var rs = o.GetComponentsInChildren<MeshRenderer>(true); float naj = 0f; Bounds b = default; bool jest = false; foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i]) ms[i] = BraxWyspaWyglad.Budowlany(w.g, ms[i].name) ?? ms[i]; r.sharedMaterials = ms; var sb = r.GetComponent<MeshFilter>().sharedMesh.bounds; naj = Mathf.Max(naj, sb.size.magnitude * sk * K); for (int i = 0; i < 8; i++) { var q = o.transform.InverseTransformPoint(r.transform.TransformPoint(sb.center + Vector3.Scale(sb.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))); if (!jest) { b = new Bounds(q, Vector3.zero); jest = true; } else b.Encapsulate(q); } r.shadowCastingMode = naj > .42f * K ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true; }
            if (f[8] == "S") { var c = o.AddComponent<CapsuleCollider>(); c.radius = .1f; c.height = 2.2f; c.center = Vector3.up * 1.1f; } else if (f[8] == "1") { var c = o.AddComponent<BoxCollider>(); c.center = b.center; c.size = new Vector3(b.size.x * .94f, b.size.y, b.size.z * .94f); }
            var lg = o.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.5f, rs) }); lg.RecalculateBounds(); float h = lg.size * o.transform.lossyScale.x / (2f * zas * Mathf.Tan(30f * Mathf.Deg2Rad)) * Mathf.Max(.5f, QualitySettings.lodBias); lg.SetLODs(new[] { new LOD(Mathf.Clamp(h, .0015f, .6f), rs) }); rz++;
        }
        foreach (var f in li.Where(x => x[0] == "L")) { var o = new GameObject("lampa"); o.transform.SetParent(Gr("lampy"), false); o.transform.localPosition = new Vector3(F(f[1]), F(f[2]), F(f[3])) * K; var l = o.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .83f, .62f); l.intensity = F(f[4]) * 1.15f;      /* 5,5 wypalało ściany i podłogi na biało (właściciel 28.12.2026, 19:18) */ l.range = F(f[5]) * K; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.Auto; sw++; }
        // ludzie: ubiera ich ten sam montaż co w mieście, z gotowych materiałów miasta (nic w mieście się nie zmienia)
        try
        {
            var tz = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BraxWindowsZycie")).FirstOrDefault(t => t != null); var fl = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public; var mC = tz?.GetMethod("Cialo", fl); var sl = tz?.GetField("materialy", fl)?.GetValue(null) as Dictionary<string, Material>; string kat = tz?.GetField("Kat", fl)?.GetRawConstantValue() as string; if (mC == null || sl == null || kat == null) throw new Exception("nie ma montażu mieszkańców");
            foreach (var m in Directory.GetFiles(kat, "*.mat")) { var a = AssetDatabase.LoadAssetAtPath<Material>(m.Replace('\\', '/')); if (a) sl[Path.GetFileNameWithoutExtension(m)] = a; } var ruchy = Gr("ludzie");
            foreach (var f in li.Where(x => LudzieWlaczeni && x[0] == "O"))
            {
                string id = f[1]; GameObject g = null; try
                {
                    if (!sl.Keys.Any(q => q == id || q.StartsWith(id + "_"))) throw new Exception("brak gotowego materiału"); g = new GameObject("Obsługa | " + f[3] + " " + id); g.transform.SetParent(ruchy, false); g.transform.localPosition = new Vector3(F(f[4]), F(f[5]), F(f[6])) * K; var c = (BraxCialo)mC.Invoke(null, new object[] { g.transform, id, F(f[2]) }); g.transform.localRotation = Quaternion.Euler(0f, F(f[7]), 0f);
                    var ob_ = g.AddComponent<BraxObslugaMM>(); ob_.cialo = c; ob_.typ = f[3]; ob_.K = K; ob_.ruchy = f[8].Split(','); ob_.powitanie = f.Length > 9 ? f[9] : ""; if (f.Length > 10 && f[10] != "") ob_.chod = f[10]; var pu = new List<Vector3> { g.transform.position }; var ka = new List<float> { F(f[7]) }; for (int i = 11; i + 2 < f.Length; i += 3) { pu.Add(Poz + new Vector3(F(f[i]) * K, 0f, F(f[i + 1]) * K) + Vector3.up * F(f[5]) * K); ka.Add(F(f[i + 2])); } ob_.punkty = pu.ToArray(); ob_.katy = ka.ToArray();
                    if (f[3] == "spacer") { ob_.teren = true; ob_.zasieg = 80f; g.layer = 2; } if (f[3] == "lezy") { c.Graj(ob_.ruchy[0], 0f, 1f, true); c.Krok(.01f); g.transform.rotation = Quaternion.Euler(0f, Mathf.DeltaAngle(c.KierunekLezenia(), F(f[7])), 0f) * g.transform.rotation; c.Krok(.01f); var sie = Poz + new Vector3(F(f[4]), F(f[5]), F(f[6])) * K; var bi = c.Biodra; g.transform.position += new Vector3(sie.x - bi.x, sie.y + .10f * K - bi.y, sie.z - bi.z) + Quaternion.Euler(0f, F(f[7]), 0f) * Vector3.forward * .28f * K; ob_.punkty = new[] { g.transform.position }; ob_.katy = new[] { g.transform.eulerAngles.y }; } if (f[3] == "siedzi") { /* biodra dokładnie na siedzisku: poza policzona już tutaj */ c.Graj(ob_.ruchy[0], 0f, 1f, true); c.Krok(.01f); var sie = Poz + new Vector3(F(f[4]), F(f[5]), F(f[6])) * K; var bi = c.Biodra; g.transform.position += new Vector3(sie.x - bi.x, sie.y + .105f * K - bi.y, sie.z - bi.z); ob_.punkty = new[] { g.transform.position }; } if (f[3] == "lezy") { lu++; continue; } var cc = g.AddComponent<CapsuleCollider>(); cc.radius = .26f * K; cc.height = F(f[2]) * K; cc.center = Vector3.up * cc.height * .5f; foreach (var sm in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sm.shadowCastingMode = ShadowCastingMode.On; lu++;
                }
                catch (Exception e) { if (g) Object.DestroyImmediate(g); bl.Add(id + ": " + (e.InnerException ?? e).Message); }
            }
        }
        catch (Exception e) { bl.Add("ludzie: " + (e.InnerException ?? e).Message); }
        return ob + " | rzeczy " + rz + ", świateł " + sw + ", ludzi " + lu + ", wyciętych trójkątów " + wyc + (brak.Count > 0 ? " | brak modeli: " + string.Join(",", brak) : "") + (bl.Count > 0 ? " | błędy: " + string.Join("; ", bl) : "");
    }
    static int Wytnij(GameObject mod, string budynek, string[][] pudla)
    {
        if (!mod) return 0; int n = 0; foreach (var mf in mod.GetComponentsInChildren<MeshFilter>(true))
        {
            var t = mf.transform; bool to = false; for (var q = t; q && q != mod.transform; q = q.parent) if (q.name == budynek) { to = true; break; } if (!to) continue; var zr = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf); var m0 = zr ? zr.sharedMesh : mf.sharedMesh; var r0 = zr ? zr.GetComponent<MeshRenderer>() : mf.GetComponent<MeshRenderer>(); if (!m0 || !r0) continue; var ms = r0.sharedMaterials; var v = m0.vertices; var ko = Object.Instantiate(m0); ko.name = budynek + "_bez_klockow_" + t.GetSiblingIndex(); int by = n;
            for (int k = 0; k < m0.subMeshCount && k < ms.Length; k++)
            {
                if (!ms[k]) continue; var pu = pudla.Where(p => p[2].Split(',').Contains(ms[k].name)).Select(p => p.Skip(3).Select(F).ToArray()).ToArray(); if (pu.Length == 0) continue; var tj = m0.GetTriangles(k); var zo = new List<int>(tj.Length);
                for (int i = 0; i < tj.Length; i += 3) { var c = (t.TransformPoint((v[tj[i]] + v[tj[i + 1]] + v[tj[i + 2]]) / 3f) - Poz) / K; if (pu.Any(b => c.x > b[0] && c.y > b[1] && c.z > b[2] && c.x < b[3] && c.y < b[4] && c.z < b[5])) n++; else { zo.Add(tj[i]); zo.Add(tj[i + 1]); zo.Add(tj[i + 2]); } } ko.SetTriangles(zo, k);
            }
            if (n == by) { Object.DestroyImmediate(ko); continue; } string sc = R + "Przejscia/" + ko.name + ".asset"; var st = AssetDatabase.LoadAssetAtPath<Mesh>(sc); if (st) { EditorUtility.CopySerialized(ko, st); Object.DestroyImmediate(ko); ko = st; EditorUtility.SetDirty(st); } else AssetDatabase.CreateAsset(ko, sc); mf.sharedMesh = ko; EditorUtility.SetDirty(mf);
        }
        return n;
    }
}
#endif
