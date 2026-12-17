using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BraxChampionsWilleX1130
{
    const string Root = "Assets/PlayableGenerated/Mistrzowie";
    const string MeshPath = Root + "/Meshes/WilleX1130";
    const string RampGroup = "X1130 | Zjazdy V01-V06";
    static readonly float[] Axis = { 116f, 241f, 428.5f, 602f, 750f, 900.0f };
    static readonly float[] Gate = { 128f, 229f, 441.5f, 589f, 763f, 886.0f };

    // Obiekt nadrzędny bez transformacji. Lokalny początek modelu wyznacza
    // środek linii ogrodzenia od ulicy. glTFast z odwróceniem osi X.
    // Użyj tylko przy montażu pojedynczych modeli, nie całego rzędu.
    public static void UstawPojedynczy(Transform root, int numer)
    {
        if (!root || root.parent) throw new ArgumentException("Wymagany osobny, główny obiekt posesji.");
        if (numer < 1 || numer > Axis.Length) throw new ArgumentOutOfRangeException(nameof(numer));
        float k = BraxClaudeOsiedle.K;
        root.SetPositionAndRotation(new Vector3(1154f, .16f, Axis[numer-1]) * k,
                                    Quaternion.Euler(0f, -90f, 0f));
        root.localScale = Vector3.one * k;
    }

    // Wywołać z generatora po przygotowaniu materiałów podłoża.
    // Geometria wlotu biegnie wyłącznie od X1140 do X1147. GLB zaczyna się przy X1147.
    public static Transform Zjazdy()
    {
        if (GameObject.Find(RampGroup))
            throw new InvalidOperationException("Zjazdy X1130 są już w aktywnej scenie.");
        var asphalt = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/asphalt.mat");
        var sidewalk = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/paving.mat");
        var kerb = BraxChampionsPromenadeFurniture.Kerb;
        if (!asphalt || !sidewalk || !kerb)
            throw new InvalidOperationException("Wymagane materiały miasta: asfalt, chodnik i krawężnik.");
        Directory.CreateDirectory(MeshPath);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var group = new GameObject(RampGroup).transform;
        try
        {
            foreach (float z in Gate)
            {
                var spec = new BraxChampionsDriveMouth.Spec {
                    id = "Wille X1130 z " + z, alongX = false, edge = 1140f, dir = 1f,
                    u0 = z - 3.5f, u1 = z + 3.5f, R = 3f, depth = 7f,
                    ciagly = true, topEnd = .16f, unit = BraxClaudeOsiedle.K, assetDir = MeshPath
                };
                BraxChampionsDriveMouth.Build(group, spec, asphalt, sidewalk, kerb);
            }
            return group;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(group.gameObject);
            throw;
        }
    }
    public const string Prefix = "MIASTO MISTRZÓW | WILLA X1130 ";
    const string Folder = "Assets/Braxhorn/WilleNabrzeze/";

    public static void Wstaw(int numer)
    {
        string id = "V" + numer.ToString("00");
        if (GameObject.Find(Prefix + id)) throw new InvalidOperationException("Powtórna posesja " + id);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + id + ".glb");
        if (!prefab) throw new InvalidOperationException("Nie zaimportowano " + id);
        var dom = UnityEngine.Object.Instantiate(prefab);
        try
        {
            dom.name = id;
            UstawPojedynczy(dom.transform, numer);
            foreach (var t in dom.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            foreach (var c in dom.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(c);
            BraxX1130Montaz.Podlacz(dom.transform, numer);
            dom.AddComponent<BraxX1130Akcja>();
            var water = Array.Find(dom.GetComponentsInChildren<MeshFilter>(true), x => x.name=="PoolWater");
            if (water && water.sharedMesh)
            {
                var bb = water.sharedMesh.bounds;
                var tafla = new GameObject(id+" | Poziom wody").transform;
                tafla.SetParent(water.transform,false);
                tafla.localPosition = bb.center;
                var trigger = new GameObject(id+" | Basen").AddComponent<BoxCollider>();
                trigger.transform.SetParent(tafla,false);
                trigger.transform.localPosition = Vector3.down*.52f;
                trigger.size = new Vector3(bb.size.x-.14f,1.50f,bb.size.z-.14f);
                trigger.isTrigger = true;
                var zone = trigger.gameObject.AddComponent<BraxChampionsPoolSwimVolume>();
                zone.waterSurface = tafla;
                zone.basinId = "X1130_" + id;
            }
            else BraxBuildQuality.Warn("DO POPRAWKI " + id + " brak PoolWater");
            Braxhorn.Flora32.Flora32Builder.Posadz(dom.transform, numer);
            dom.name = Prefix + id;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(dom);
            throw;
        }
    }

    public static void Sprawdz(GameObject[] roots, Action<bool,string> check)
    {
        check(Array.FindAll(roots, g => g.name == RampGroup).Length == 1, "X1130 zjazdy");
        check(!Array.Exists(roots, g => g.name.StartsWith("MIASTO MISTRZÓW | DOM MORZE ") ||
            g.name.StartsWith("MIASTO MISTRZÓW | OSIEDLE NAD MORZEM") ||
            g.name.StartsWith("MIASTO MISTRZÓW | WJAZD NA OSIEDLE NAD MORZEM")), "Pozostałości Z212,5");
        float k = BraxClaudeOsiedle.K;
        for (int i = 0; i < Axis.Length; i++)
        {
            var id = "V" + (i+1).ToString("00");
            var found = Array.FindAll(roots, g => g.name == Prefix + id);
            check(found.Length == 1, "X1130 liczba " + id);
            if (found.Length != 1) continue;
            var go = found[0];
            var t = go.transform;
            var zielen = t.Find("Flora32 | " + (i+1).ToString("00"));
            check(zielen && zielen.GetComponentsInChildren<LODGroup>(true).Length==13, "Zieleń X1130 " + id);
            check(Vector3.Distance(t.position, new Vector3(1154f,.16f,Axis[i])*k)<.002f &&
                Vector3.Distance(t.lossyScale, Vector3.one*k)<.0001f &&
                Quaternion.Angle(t.rotation,Quaternion.Euler(0,-90,0))<.02f, "X1130 położenie " + id);
            var v = go.GetComponent<Braxhorn.Coast.BraxhornVilla>();
            var h = go.GetComponent<Braxhorn.Coast.BraxhornHome>();
            check(v && h && v.configuration && h.configuration && v.buildColliders && h.villa==v &&
                h.actionReceiver && go.GetComponent<BraxX1130Akcja>(), "X1130 przypisania " + id);
            check(go.GetComponentInChildren<BraxChampionsPoolSwimVolume>(true), "X1130 basen " + id);
            check(go.GetComponentsInChildren<BraxTelewizor>(true).Length==1 &&
                go.GetComponentsInChildren<BraxClaudeGrajek>(true).Length==1, "X1130 AV " + id);
        }
    }
}
