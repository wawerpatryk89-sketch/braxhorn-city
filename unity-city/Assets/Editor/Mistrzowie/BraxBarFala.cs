using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class BraxBarFala
{
    const string Folder="Assets/Braxhorn/BarFala/";
    const string Nazwa="PROMENADA | FALA | Beach Bar 02";

    internal static void Zbuduj()
    {
        if (GameObject.Find(Nazwa)) throw new InvalidOperationException("Drugi bar FALA już istnieje");
        var root=new GameObject(Nazwa);
        try
        {
            root.transform.position=new Vector3(318.6f,.20711f,-133f);
            var main=BraxNabrzezeMM127.Model(Folder+"Fala.glb",root.transform);
            var low=BraxNabrzezeMM127.Model(Folder+"LOD1.glb",root.transform);
            var col=BraxNabrzezeMM127.Model(Folder+"COL.glb",root.transform);
            var near=main.GetComponentsInChildren<Renderer>(true);
            var far=low.GetComponentsInChildren<Renderer>(true);
            var shared=near.SelectMany(r=>r.sharedMaterials).Where(m=>m).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var f in far) f.sharedMaterials=f.sharedMaterials.Select(m=>m && shared.TryGetValue(m.name,out var src)?src:m).ToArray();
            foreach(var renderer in col.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(renderer);
            foreach(var mf in col.GetComponentsInChildren<MeshFilter>(true))
            {
                var solid=mf.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh=mf.sharedMesh;
                solid.convex=false;
                Object.DestroyImmediate(mf);
            }
            if(near.Length<26 || far.Length==0) throw new InvalidOperationException("Brak wersji LOD baru FALA");
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.20f,near),new LOD(.001f,far)});
            lod.RecalculateBounds();
            BraxZalogaMM127.Podlacz(root.transform,"Ada","Oskar");
            Kontrola(root);
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }
    }
    static void Kontrola(GameObject g)
    {
        var col=g.GetComponentsInChildren<MeshCollider>().Single();
        var b=col.bounds;
        if(!col.sharedMesh || col.convex || !g.GetComponent<LODGroup>() || g.GetComponent<LODGroup>().lodCount!=2 ||
           Mathf.Abs(b.min.x-302.89f)>.08f || Mathf.Abs(b.max.x-332.40f)>.08f ||
           Mathf.Abs(b.min.z+155.333f)>.08f || Mathf.Abs(b.max.z+112.61f)>.08f)
            throw new InvalidOperationException("FALA – sprawdź orientację, kolizję i dojścia na promenadę.");
    }
    internal static void Sprawdz(Scene scene) => Kontrola(scene.GetRootGameObjects().Single(g=>g.name==Nazwa));
}
