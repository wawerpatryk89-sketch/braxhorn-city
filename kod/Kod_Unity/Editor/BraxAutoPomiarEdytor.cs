#if UNITY_EDITOR && BRAX_WINDOWS
// Menu BRAXHORN, Auta, "Zmierz auta w scenie": mierzy każde auto gracza w otwartej scenie i zapisuje wynik do Resources/ZycieMM/Auta.
// Potrzebne dlatego, że w gotowej grze siatki modeli zwykle nie dają się odczytać. Uruchomić po każdej zmianie auta i przed budowaniem gry.
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public static class BraxAutoPomiarEdytor
{
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Zycie/Resources/ZycieMM/Auta";
    [InitializeOnLoadMethod] static void Podstaw() => BraxAutoWsiadanie.czytajWEdytorze = Czytaj;
    static Vector3[] Czytaj(Mesh m, List<int[]> t)
    {
        using (var d = MeshUtility.AcquireReadOnlyMeshData(m))
        {
            var s = d[0]; var v = new NativeArray<Vector3>(s.vertexCount, Allocator.Temp); s.GetVertices(v); var o = v.ToArray(); v.Dispose(); for (int i = 0; i < s.subMeshCount; i++) { var sm = s.GetSubMesh(i); if (sm.topology != MeshTopology.Triangles) { t.Add(new int[0]); continue; } var x = new NativeArray<int>(sm.indexCount, Allocator.Temp); s.GetIndices(x, i); t.Add(x.ToArray()); x.Dispose(); } return o;
        }
    }
    [MenuItem("BRAXHORN/Auta/Zmierz auta w scenie")] public static void Zmierz()
    {
        Directory.CreateDirectory(Folder); int ok = 0; var raport = new System.Text.StringBuilder(); var byly = new HashSet<string>(); foreach (var a in Object.FindObjectsByType<BraxChampionsCar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool mial = a.GetComponent<BraxAutoWsiadanie>(); var w = BraxAutoWsiadanie.Dla(a); if (!w) { raport.AppendLine(a.name + ": drzwi nie są na zawiasie z boku, zostaje dotychczasowe wsiadanie"); continue; }
            try { if (!byly.Add(w.Klucz)) continue; var m = w.ZmierzTeraz(); if (m == null) { raport.AppendLine(a.name + ": nie zmierzone"); continue; } File.WriteAllBytes(Folder + "/" + w.Klucz + ".bytes", m.Zapisz()); ok++; raport.AppendLine(a.name + ": " + m.opis + " | klamka " + m.klamka.y.ToString("F2") + " m, próg " + m.prog.ToString("F2") + ", fotel " + m.fotel.y.ToString("F2") + ", dach " + m.dachY.ToString("F2")); }
            catch (System.Exception e) { raport.AppendLine(a.name + ": " + e.GetBaseException().Message); } finally { if (!mial) Object.DestroyImmediate(w); }
        }
        AssetDatabase.Refresh(); Debug.Log("BRAX_AUTO zmierzone auta: " + ok + "\n" + raport);
    }
}
#endif
