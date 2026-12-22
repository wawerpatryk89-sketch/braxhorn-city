using System;
using System.Collections.Generic;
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
            if (!prefab) { zle.Add(path); continue; }
            var all = prefab.GetComponentsInChildren<Transform>(true);
            Debug.Log("PROBKA KORZEN '" + prefab.name + "' obiektów=" + all.Length + " dzieci=" +
                string.Join(", ", prefab.transform.Cast<Transform>().Take(6).Select(t => t.name)) +
                " klipy=" + string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Select(c => c.name + ":" + c.length)) +
                " mimika=" + prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r => r.sharedMesh && r.sharedMesh.blendShapeCount >= 14));
        }
        var station = AssetDatabase.LoadAssetAtPath<GameObject>(S + "Stacja.glb");
        if (station)
        {
            var names = new HashSet<string>(station.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (string n in new[] { "BRAXHORN_Z330", "Wjazd", "Wyjazd", "Sensor_sklep" })
                Debug.Log("PROBKA STACJA " + n + "=" + names.Contains(n));
            var wjazd = station.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Wjazd");
            if (wjazd) Debug.Log("PROBKA STACJA korzeń p=" + station.transform.localPosition + " r=" + station.transform.localEulerAngles +
                " s=" + station.transform.localScale + " Wjazd=" + station.transform.InverseTransformPoint(wjazd.position).ToString("F3"));
        }
        Debug.Log("PROBKA KONIEC niewczytane=" + (zle.Count == 0 ? "brak" : string.Join(", ", zle)));
        EditorApplication.Exit(0);
    }
}
