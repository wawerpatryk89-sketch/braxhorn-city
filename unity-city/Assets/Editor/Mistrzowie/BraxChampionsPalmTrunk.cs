using System;
using System.Collections.Generic;
using UnityEngine;

// Nasadzenia Miasta Mistrzów. Własny prefab z trzema poziomami szczegółowości.
// Podstawa pnia ma wypadać na środku rabaty niezależnie od punktu obrotu modelu.
public static class BraxChampionsPalmTrunk
{
    static readonly Dictionary<string, GameObject> sources = new Dictionary<string, GameObject>();
    public static GameObject DatePalm => Source("Phoenix");
    public static GameObject FanPalm => Source("Washingtonia");
    public static GameObject Areca => Source("Areca");

    static GameObject Source(string species)
    {
        if (sources.TryGetValue(species, out var existing) && existing) return existing;
#if UNITY_EDITOR
        if (sources.ContainsKey(species) && ReferenceEquals(existing, null)) return null;
        try { return sources[species] = Braxhorn.Flora32.Flora32Builder.CityPalm(species); }
        catch (Exception error)
        {
            BraxBuildQuality.Warn("Miasto Mistrzów | Flora32 " + species + " | " + error);
            return sources[species] = null;
        }
#else
        // Offline layout tests have no Unity AssetDatabase and only measure the anchor.
        return sources[species] = new GameObject(species);
#endif
    }

    public static GameObject Postaw(Transform parent, GameObject source, string name,
        Vector3 spot, float yaw, bool shadows = true)
    {
        if (!source) return null;
#if UNITY_EDITOR
        // Imported FBX materials already have the Flora32 shader. A glTF conversion
        // would discard its two-sided leaves and make the crowns disappear.
        var o = UnityEngine.Object.Instantiate(source, parent, false);
        o.name = name;
        o.transform.position = spot;
        o.transform.rotation = Quaternion.Euler(0f, 180f + yaw, 0f);
        o.transform.localScale = source.transform.localScale * BraxClaudeOsiedle.K;
        if (!shadows)
            foreach (var r in o.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return o;
#else
        return BraxChampionsModel.Postaw(parent, source, name, spot, yaw, 1f, false, shadows);
#endif
    }

    static readonly Dictionary<Mesh, Vector3> footCache = new Dictionary<Mesh, Vector3>();
    public static float MaxShift { get; private set; }   // nominal metres
    public static int Moved { get; private set; }
    public static int Unreadable { get; private set; }
    public static void Reset() { sources.Clear(); footCache.Clear(); MaxShift = 0f; Moved = 0; Unreadable = 0; }

    public static void OnSpot(GameObject o, Vector3 spot)
    {
        if (!o) return;
        var filters = LodZero(o);
        if (filters.Length == 0 || !filters[0].sharedMesh) return;
        var key = filters[0].sharedMesh;
        if (!footCache.TryGetValue(key, out var foot))
        {
            var pts = new List<Vector3>(); float minY = float.MaxValue;
            try
            {
                foreach (var mf in filters)
                {
                    var mesh = mf.sharedMesh; if (!mesh) continue;
                    foreach (var v in mesh.vertices)
                    {
                        var p = o.transform.InverseTransformPoint(mf.transform.TransformPoint(v));   // root-local = model metres
                        pts.Add(p); if (p.y < minY) minY = p.y;
                    }
                }
            }
            catch (Exception e)
            {
                Unreadable++;
                BraxBuildQuality.Warn("Miasto Mistrzów: palma " + o.name + " - siatka nieczytelna, pień nie wyrównany: " + e.Message);
                return;
            }
            if (pts.Count == 0) return;
            Vector3 s = Vector3.zero; int n = 0;
            foreach (var p in pts) if (p.y < minY + .6f) { s += p; n++; }      // root-local = model metres
            foot = s / Mathf.Max(1, n); foot.y = 0f;
            footCache[key] = foot;
        }
        var w = o.transform.TransformPoint(foot);
        var d = new Vector3(spot.x - w.x, 0f, spot.z - w.z);
        if (d.sqrMagnitude < 1e-8f) return;
        o.transform.position += d;
        Moved++;
        MaxShift = Mathf.Max(MaxShift, d.magnitude / BraxClaudeOsiedle.K);
    }

    static MeshFilter[] LodZero(GameObject o)
    {
        foreach (var t in o.GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith("_LOD0")) return t.GetComponentsInChildren<MeshFilter>(true);
        return o.GetComponentsInChildren<MeshFilter>(true);
    }
}
