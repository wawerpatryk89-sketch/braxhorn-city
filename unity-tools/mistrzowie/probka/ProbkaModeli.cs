using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Mały projekt sprawdzający: te same pakiety i ta sama wersja Unity co gra, tylko modele aquaparku, stacji i FALI.
public static class ProbkaModeli
{
    public static void Sprawdz()
    {
        const string S = "Assets/Braxhorn/StacjaV5/";
        var zle = new List<string>();
        foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/Braxhorn/") && p.EndsWith(".glb")).OrderBy(p => p))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Debug.Log("PROBKA " + path + " wczytany=" + (bool)prefab);
            var report = new SerializedObject(AssetImporter.GetAtPath(path)).FindProperty("reportItems");
            for (int i = 0; report != null && i < Mathf.Min(report.arraySize, 25); i++)
            {
                var item = report.GetArrayElementAtIndex(i);
                var text = new List<string>();
                var end = item.GetEndProperty();
                var p = item.Copy();
                while (p.NextVisible(true) && !SerializedProperty.EqualContents(p, end))
                {
                    if (p.propertyType == SerializedPropertyType.String) text.Add(p.stringValue);
                    else if (p.propertyType == SerializedPropertyType.Enum) text.Add(p.name + "=" + p.intValue +
                        (p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length ? "/" + p.enumNames[p.enumValueIndex] : ""));
                }
                Debug.Log("PROBKA RAPORT " + i + "/" + report.arraySize + " " + string.Join(" | ", text));
            }
            for (int i = 0; report != null && i < report.arraySize; i++)
                if (report.GetArrayElementAtIndex(i).FindPropertyRelative("type")?.intValue == (int)LogType.Error) { zle.Add(path + " błąd w raporcie"); break; }
            if (!prefab) { zle.Add(path); continue; }
            var mats = prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
            var tex = mats.SelectMany(m => m.GetTexturePropertyNames().Select(n => m.GetTexture(n))).Where(t => t).Distinct().ToArray();
            Debug.Log("PROBKA TEKSTURY materiałów=" + mats.Length + " z obrazem koloru=" + mats.Count(m => m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture")) +
                " obrazy=" + string.Join(", ", tex.Select(t => t.name + " " + t.width + "x" + t.height)));
            foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh && r.sharedMesh.blendShapeCount >= 14))
            {
                var uv = r.sharedMesh.uv;
                Debug.Log("PROBKA POSTAĆ " + r.name + " mimika=" + r.sharedMesh.blendShapeCount + " uv=" + uv.Length + " x " + uv.Min(v => v.x).ToString("F2") + ".." +
                    uv.Max(v => v.x).ToString("F2") + " y " + uv.Min(v => v.y).ToString("F2") + ".." + uv.Max(v => v.y).ToString("F2") + " " + string.Join(", ", r.sharedMaterials.Select(m => m ? m.name : "brak")));
            }
            var all = prefab.GetComponentsInChildren<Transform>(true);
            Debug.Log("PROBKA KORZEN '" + prefab.name + "' obiektów=" + all.Length + " dzieci=" +
                string.Join(", ", prefab.transform.Cast<Transform>().Take(6).Select(t => t.name)) +
                " klipy=" + string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Select(c => c.name + ":" + c.length)) +
                " mimika=" + prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.sharedMesh && r.sharedMesh.blendShapeCount >= 14));
        }
        void Test(string id, Action a) { try { a(); Debug.Log("PROBKA TEST " + id + " OK"); } catch (Exception ex) { zle.Add(id); Debug.Log("PROBKA TEST " + id + " ZLE " + ex.Message); } }
        void Need(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }
        Transform Stand(string path, Transform parent)
        {
            var t = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent, false).transform;
            t.localPosition = Vector3.zero; t.localRotation = Quaternion.Euler(0, 180, 0); t.localScale = Vector3.one;
            return t;
        }
        Test("tekstury FALI", () =>
        {
            var tex = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Braxhorn/BarFala/Fala.glb").GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials).Where(m => m).SelectMany(m => m.GetTexturePropertyNames().Select(n => m.GetTexture(n))).Where(t => t).Distinct().ToArray();
            Need(tex.Length == 7 && tex.All(t => t.width >= 256 && AssetDatabase.GetAssetPath(t).StartsWith("Assets/Braxhorn/RS_Play/maps/")), string.Join(", ", tex.Select(t => t.name + t.width)));
        });
        Test("stacja", () =>
        {
            var start = new Vector3(330.97222f, .12211f, 449.17221f);
            var site = new GameObject("Z330").transform; site.position = start;
            var all = Stand(S + "Stacja.glb", site).GetComponentsInChildren<Transform>(true);
            Transform F(string n) { var t = all.FirstOrDefault(x => x.name == n); Need(t, "brak " + n); return t; }
            var root = F("BRAXHORN_Z330");
            var q = root.InverseTransformPoint(F("Wjazd").position); var u = root.InverseTransformPoint(F("Sensor_sklep").position);
            Need(Mathf.Abs(Mathf.Abs(q.x) - 39.25f) <= .02f && Mathf.Abs(Mathf.Abs(u.z) - 23.69f) <= .02f, "skala " + q.ToString("F3") + u.ToString("F3"));
            Need(Vector3.Distance(F("Wjazd").position, start + Vector3.right * 39.25f) <= .03f && Vector3.Distance(F("Wyjazd").position, start + Vector3.right * 5.25f) <= .03f, "zjazdy");
            Stand(S + "Sklep.glb", site); Stand(S + "Tankowanie.glb", site);
            Need(site.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.sharedMesh && r.sharedMesh.blendShapeCount >= 14) >= 3, "obsada");
        });
        Test("aquapark", () =>
        {
            const string A = "Assets/Braxhorn/AquaparkV10/";
            var site = new GameObject("Aquapark").transform;
            var model = Stand(A + "Aquapark.glb", site);
            var rs = model.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            Debug.Log("PROBKA AQUAPARK obrys " + b.min + " " + b.max + " renderery=" + rs.Length);
            Need(b.min.x <= 552 && b.max.x >= 818 && b.min.z <= 113 && b.max.z >= 405 && b.max.y >= 30, "położenie");
            Need(AssetDatabase.LoadAllAssetsAtPath(A + "Aquapark.glb").OfType<AnimationClip>().Count(c => c.length > 0 && !c.name.StartsWith("__preview__")) == 1, "klip");
            var all = model.GetComponentsInChildren<Transform>(true);
            int pools, slides = 0, rings = 0;
            using (var f = new BinaryReader(File.OpenRead(A + "water.bytes")))
            {
                pools = f.ReadInt32();
                for (int i = 0; i < pools; i++) { f.ReadString(); int n = f.ReadInt32(); for (int k = 0; k < 2 + 4 * n; k++) f.ReadSingle(); }
                int routes = f.ReadInt32();
                for (int i = 0; i < routes; i++)
                {
                    string name = f.ReadString(); int n = f.ReadInt32();
                    for (int k = 0; k < 3 * n; k++) f.ReadSingle();
                    if (name != "Rzeka") { f.ReadSingle(); slides++; continue; }
                    for (int k = 0; k < 3 * n; k++) f.ReadSingle();
                    rings = f.ReadInt32();
                    for (int k = 0; k < rings; k++) { string ring = f.ReadString(); Need(all.Count(t => t.name == ring) == 1, "koło " + ring + " x" + all.Count(t => t.name == ring)); }
                }
                Need(f.BaseStream.Position == f.BaseStream.Length, "nadmiar danych wody");
            }
            Debug.Log("PROBKA AQUAPARK niecki=" + pools + " zjazdy=" + slides + " koła=" + rings);
            Need(pools == 9 && slides == 10 && rings == 24, "liczba niecek, zjazdów lub kół");
        });
        Debug.Log("PROBKA KONIEC złe=" + (zle.Count == 0 ? "brak" : string.Join(", ", zle)));
        EditorApplication.Exit(zle.Count == 0 ? 0 : 1);
    }
}
