using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Tylko odbudowa wzgórza Wawerów. Dane i siatki są wspólne dla wszystkich kopii.
public static class BraxWawerFloraBuild
{
    const string Zrodlo = "Assets/Source/Mistrzowie/WawerFlora/";
    const string Cel = "Assets/PlayableGenerated/Mistrzowie/Meshes/WawerFlora";
    const string Grupa = "Wawer / Flora 06";
    static readonly string[] Nazwy = { "Quercus", "Picea", "Betula", "Sakura" };

    static float Liczba(string s)
    {
        float x = float.Parse(s, CultureInfo.InvariantCulture);
        if (float.IsNaN(x) || float.IsInfinity(x)) throw new InvalidDataException(s);
        return x;
    }

    static Mesh[,] Siatki()
    {
        BraxChampionsMeshBatch.Folder(Cel);
        var wynik = new Mesh[4, 3];
        using (var r = new BinaryReader(File.OpenRead(Zrodlo + "WawerFlora.bytes")))
        {
            if (r.ReadUInt32() != 0x36305746 || r.ReadInt32() != 12) throw new InvalidDataException("Nagłówek Flora");
            for (int a = 0; a < 4; a++)
            for (int l = 0; l < 3; l++)
            {
                if (r.ReadInt32() != a || r.ReadInt32() != l) throw new InvalidDataException("Indeks siatki");
                int n = r.ReadInt32();
                if (n < 3 || n > 65534) throw new InvalidDataException("Liczba wierzchołków");
                var v = new Vector3[n]; var normal = new Vector3[n]; var uv = new Vector2[n];
                for (int k = 0; k < n; k++)
                {
                    v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    normal[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                string nazwa = "Wawer_" + Nazwy[a] + "_" + l;
                string sciezka = Cel + "/" + nazwa + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(sciezka);
                bool nowa = !mesh;
                if (nowa) mesh = new Mesh(); else mesh.Clear();
                mesh.name = nazwa; mesh.vertices = v; mesh.normals = normal; mesh.uv = uv;
                mesh.subMeshCount = 2;
                for (int sub = 0; sub < 2; sub++)
                {
                    int liczba = r.ReadInt32();
                    if (liczba < 3 || liczba > 90000 || liczba % 3 != 0) throw new InvalidDataException("Indeksy siatki");
                    var indices = new int[liczba];
                    for (int j = 0; j < liczba; j++)
                    {
                        indices[j] = r.ReadUInt16();
                        if (indices[j] >= n) throw new InvalidDataException("Indeks poza siatką");
                    }
                    mesh.SetTriangles(indices, sub, false);
                }
                mesh.RecalculateBounds();
                if (nowa) AssetDatabase.CreateAsset(mesh, sciezka);
                else EditorUtility.SetDirty(mesh);
                wynik[a, l] = mesh;
            }
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Nadmiarowe dane Flora");
        }
        return wynik;
    }

    public static void Ustaw(Transform hill)
    {
        foreach (Transform t in hill) if (t.name == Grupa) return;
        var stare = hill.GetComponentsInChildren<LODGroup>(true);
        var usun = new HashSet<GameObject>();
        var mesh = Siatki();
        var materialy = new Material[4][];
        var lisc = BraxWawerFloraMaterialy.Daj(11);
        var igly = BraxWawerFloraMaterialy.Daj(12);
        for (int k = 0; k < 4; k++)
            materialy[k] = new[] { BraxWawerFloraMaterialy.Daj(30 + k), k == 1 ? igly : lisc };
        var nowy = new GameObject(Grupa);
        nowy.SetActive(false);
        nowy.transform.SetParent(hill, false);
        int ile = 0, arena = 0;
        try
        {
            var progi = new[] { .30f, .125f, .012f };
            foreach (string linia in File.ReadLines(Zrodlo + "Drzewa.csv"))
            {
                if (string.IsNullOrWhiteSpace(linia) || linia.StartsWith("species,")) continue;
                var d = linia.Split(',');
                int gat = Array.IndexOf(Nazwy, d[0]);
                if (d.Length != 9 || gat < 0 || (d[1] != "0" && d[1] != "1")) throw new InvalidDataException(linia);
                var p = new Vector3(Liczba(d[2]), Liczba(d[3]), Liczba(d[4]));
                var skala = new Vector3(Liczba(d[6]), Liczba(d[7]), Liczba(d[8]));
                if (skala.x <= 0 || skala.y <= 0 || skala.z <= 0 || Mathf.Abs(p.x) >= 65 || p.z < 0 || p.z >= 155)
                    throw new InvalidDataException(linia);
                bool dodaj = d[1] == "1";
                if (!dodaj)
                {
                    GameObject trafiony = null;
                    foreach (var g in stare)
                    {
                        if (g.name != "Drzewo (Verdant, LOD)" && g.name != "Świerk" && g.name != "Tuja") continue;
                        var q = hill.InverseTransformPoint(g.transform.position);
                        if (Mathf.Abs(p.x - q.x) > .06f || Mathf.Abs(p.z - q.z) > .06f) continue;
                        if (trafiony) throw new InvalidDataException("Dwa drzewa w jednym miejscu " + linia);
                        trafiony = g.gameObject; p.y = q.y;
                    }
                    if (!trafiony || !usun.Add(trafiony)) throw new InvalidDataException("Sprawdź bazę nasadzeń " + linia);
                }
                else arena++;
                var drzewo = new GameObject("Wawer " + Nazwy[gat] + " " + (++ile));
                drzewo.transform.SetParent(nowy.transform, false);
                drzewo.transform.localPosition = p;
                var korona = new GameObject(Nazwy[gat]);
                korona.transform.SetParent(drzewo.transform, false);
                korona.transform.localRotation = Quaternion.Euler(0f, Liczba(d[5]), 0f);
                korona.transform.localScale = skala;
                var levels = new LOD[3];
                for (int j = 0; j < 3; j++)
                {
                    var o = new GameObject("LOD" + j);
                    o.transform.SetParent(korona.transform, false);
                    o.AddComponent<MeshFilter>().sharedMesh = mesh[gat, j];
                    var view = o.AddComponent<MeshRenderer>();
                    view.sharedMaterials = materialy[gat];
                    view.receiveShadows = true;
                    view.shadowCastingMode = j == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    levels[j] = new LOD(progi[j], new Renderer[] { view });
                }
                var grupa = drzewo.AddComponent<LODGroup>();
                grupa.SetLODs(levels);
                grupa.RecalculateBounds();
                // Istniejące kolizje pozostają w osobnej grupie wzgórza. Tylko nowe pnie przy arenie.
                if (dodaj)
                {
                    var cap = drzewo.AddComponent<CapsuleCollider>();
                    cap.radius = .26f; cap.center = new Vector3(0f, 1.4f, 0f); cap.height = 2.8f;
                }
            }
            if (usun.Count != 44 || arena != 11) throw new InvalidDataException("Niepełny zestaw nasadzeń Wawer");
            nowy.SetActive(true);
            foreach (var stary in usun) stary.SetActive(false);
            Debug.Log("WAWER_FLORA_06 podmiany=" + usun.Count + " arena=" + arena + " razem=" + ile);
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(nowy);
            throw;
        }
    }
}
