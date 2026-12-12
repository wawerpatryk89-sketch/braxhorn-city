using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Owner's plated BRAXHORN. glTFast imports the embedded textures and glass.
// Do not run the old MAN material substitution or resize a 12.029 m original.
public static class BraxObozParkedBus
{
    const float K = BraxObozSceneInfo.WorldScale;
    const string Source = "Assets/Source/Prywatne/Oboz/environment/vehicles/Braxhorn_Autobus_BX10006.glb";
    public const string Name = "BRAXHORN BX 10006 — zatoka obozu";
    public static bool Equipped(Transform root)
    {
        var nodes=root.GetComponentsInChildren<Transform>(true);
        return nodes.Count(t=>t.name.StartsWith("Seat ",StringComparison.Ordinal))==33 &&
            new[]{"Driver seat","Cab | console","Saloon | grab rails","Door Front A","BX 10006 A","BX 10006 B"}
                .All(n=>nodes.Any(t=>t.name.StartsWith(n,StringComparison.Ordinal)));
    }
    public static void Add(Transform parent)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if(!asset || !Equipped(asset.transform))throw new InvalidOperationException("Brak BRAXHORN BX 10006 z wyposażeniem");
        var root=new GameObject(Name).transform;
        root.SetParent(parent,false);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.transform.SetParent(root,false);
        var renderers=model.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0 || renderers.Any(r=>r.sharedMaterials.Any(m=>!m || !m.shader)))
            throw new InvalidOperationException("BX 10006 · sprawdź materiały i szyby");
        var door=model.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Door Front A");
        root.localScale=Vector3.one*K;
        if(door.position.x<BoundsOf(renderers).center.x)root.rotation=Quaternion.Euler(0,180,0);
        var bounds=BoundsOf(renderers);
        root.position+=new Vector3(21*K-bounds.center.x,.115f*K-bounds.min.y,-92*K-bounds.center.z);
        bounds=BoundsOf(renderers);
        if(bounds.size.x>4*K || Mathf.Abs(bounds.size.z-12.03f*K)>.16f*K || door.position.x<bounds.center.x+K)
            throw new InvalidOperationException("BX 10006 · skala lub strona chodnika");
        foreach(var c in model.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        var solid=root.gameObject.AddComponent<BoxCollider>();
        solid.center=root.InverseTransformPoint(bounds.center);
        solid.size=bounds.size/K; // 0 or 180 degrees only
        Debug.Log("BRAXHORN_CAMP_BUS BX10006 parked=true seats=33 length="+bounds.size.z+" width="+bounds.size.x);
    }
    static Bounds BoundsOf(Renderer[] rs)
    {
        var b=rs[0].bounds;
        for(int i=1;i<rs.Length;i++)b.Encapsulate(rs[i].bounds);
        return b;
    }
}
