using System;
using System.Collections.Generic;
using System.IO;
using Braxhorn.Arena;
using Braxhorn.Wawer;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Positions were exported relative to the MM127 T11 hall in Blender. The parent supplies K exactly once.
public static class WawerHallV15
{
    const string Source = "Assets/Editor/Mistrzowie/Wawer/";
    const string RootName = "T11 | Wawer V15";
    [Serializable] sealed class Plan { public Placement[] items; public Barrier[] reserve; }
    [Serializable] sealed class Placement
    {
        public string code;
        public int kind, seats;
        public Vector3 at;
        public float yaw, scale;
        public Vector3[] access;
    }
    [Serializable] sealed class Barrier { public Vector3 center, size; }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Decor(Transform parent, Barrier[] reserve, string folder)
    {
        var holder = Child(parent, "Wawer | wystrój sali, oznakowanie, Réserve");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/Wawer/WawerMetal.shader");
        if (!shader || reserve.Length != 7) throw new InvalidDataException("T11 V15 / wystrój");
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, folder + "/Sala.mat");
        using (var r = new BinaryReader(File.OpenRead(Source + "Modele/Sala.bytes")))
        {
            int parts = r.ReadInt32();
            if (parts != 94) throw new InvalidDataException("T11 V15 / segmenty wystroju");
            for (int i = 0; i < parts; ++i)
            {
                var mesh = WawerImport.Geometry(r, r.ReadInt32(), r.ReadInt32(), "Sala_" + i);
                AssetDatabase.CreateAsset(mesh, folder + "/" + mesh.name + ".asset");
                var obj = Child(holder, mesh.name).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = obj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("T11 V15 / koniec siatki");
        }
        foreach (var shape in reserve)
        {
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.center = shape.center;
            box.size = shape.size;
        }
    }

    public static void Install(Transform hall)
    {
        if (hall.Find(RootName)) throw new InvalidOperationException("Wawer V15 jest już na sali");
        var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(Source + "HallV15.json"));
        if (plan == null || plan.items == null || plan.items.Length != 85)
            throw new InvalidDataException("T11 V15 / plan");
        var models = WawerImport.BuildAll();
        var apex = ApexImport.BuildOne();
        var terminal = WymianaImport.BuildOne();
        var bar = AssetDatabase.LoadAssetAtPath<GameObject>(BarImport.Build());
        var ids = new HashSet<string>();
        int[] counts = new int[12], required = {0,64,4,2,2,1,2,3,2,1,3,1};
        int seats = 0;
        var group = Child(hall, RootName);
        try
        {
            foreach (var p in plan.items)
            {
                int k = p.kind;
                if (k < 1 || k > 11 || !ids.Add(p.code) || p.scale <= 0)
                    throw new InvalidDataException("T11 V15 / kod " + p.code);
                var prefab = k == 11 ? bar : k == 10 ? terminal : k == 9 ? apex : models[k];
                var obj = Object.Instantiate(prefab, group, false);
                obj.name = p.code + " | " + prefab.name;
                obj.transform.localPosition = p.at;
                obj.transform.localRotation = Quaternion.Euler(0, p.yaw, 0);
                obj.transform.localScale = Vector3.one * p.scale;
                counts[k]++;
                if (k == 11)
                {
                    if (!obj.GetComponent<BarWawerB01>() || p.access.Length != 7)
                        throw new InvalidDataException("T11 V15 / B01");
                    continue;
                }
                if (k == 10)
                {
                    if (!obj.GetComponent<WymianaK01>()) throw new InvalidDataException("T11 V15 / K01");
                    continue;
                }
                var row = k == 9 ? obj.GetComponent<ApexStation>().seats : obj.GetComponent<WawerStation>().seats;
                if (row.Length != p.seats || p.access.Length != p.seats)
                    throw new InvalidDataException("T11 V15 / miejsca " + p.code);
                for (int j = 0; j < row.Length; j++)
                {
                    var marker = Child(group, p.code + " | podejście " + (j + 1));
                    marker.localPosition = p.access[j];
                    row[j].approach = marker;
                    var delta = hall.InverseTransformPoint(row[j].transform.position) - p.access[j];
                    delta.y = 0;
                    if (delta.sqrMagnitude > 1.20f * 1.20f) throw new InvalidDataException("T11 V15 / dojście " + p.code);
                    ++seats;
                }
            }
            for (int k = 1; k <= 11; ++k)
                if (counts[k] != required[k]) throw new InvalidDataException("T11 V15 / liczba modeli " + k);
            if (seats != 180) throw new InvalidDataException("T11 V15 / siedzenia " + seats);
            var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(models[1])).Replace('\\', '/');
            Decor(group, plan.reserve, folder);
            WawerTeamImport.Install(group, folder);
            AssetDatabase.SaveAssets();
            Debug.Log("T11_WAWER_V15 devices=81 seats=" + seats + " K01=3 B01=1");
        }
        catch
        {
            Object.DestroyImmediate(group.gameObject);
            throw;
        }
    }
}
