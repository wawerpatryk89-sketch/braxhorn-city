using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class BraxBarFala
{
    const string Folder="Assets/Braxhorn/BarFala/";
    const string Nazwa="PROMENADA | FALA | Beach Bar 02";

    // The imported single-node LOD and COL carry the FBX axis conversion on
    // their root. Apply the promenade heading to a separate parent, just once.
    static Transform Model(string file, Transform parent)
    {
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Folder+file);
        if(!prefab) throw new InvalidOperationException("FALA – brak modelu "+file);
        return Object.Instantiate(prefab,parent,false).transform;
    }

    internal static void Zbuduj()
    {
        // In the staged APK, hand the first machine's finished steps to the
        // encrypted checkpoint writer before touching the bar. Never repeat on resume.
        if(BraxChampionsPostep.Aktywny && !BraxChampionsPostep.Wznowienie &&
           System.IO.File.Exists("mistrzowie-limit-miasta.txt") &&
           BraxChampionsPostep.Zrobiony("plakaty BRAXHORN NUTRITION"))
        {
            BraxChampionsPostep.Zapisz(null,"przed FALA");
            throw new BraxChampionsPostep.Przerwij("zapis przed FALA, dalej na kolejnej maszynie");
        }
        if (GameObject.Find(Nazwa)) throw new InvalidOperationException("Drugi bar FALA już istnieje");
        var root=new GameObject(Nazwa);
        try
        {
            root.transform.position=new Vector3(318.6f,.20711f,-133f);
            var pivot=new GameObject("FALA | geometria").transform;
            pivot.SetParent(root.transform,false);
            pivot.localRotation=Quaternion.Euler(0,180,0);
            var main=Model("Fala.glb",pivot);
            var low=Model("LOD1.glb",pivot);
            var col=Model("COL.glb",pivot);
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
        var colliders=g.GetComponentsInChildren<MeshCollider>(true);
        var lod=g.GetComponent<LODGroup>();
        if(colliders.Length!=1 || !lod || lod.lodCount!=2)
            throw new InvalidOperationException($"FALA – kolizje={colliders.Length}, LOD={(lod ? lod.lodCount : 0)}");
        var col=colliders[0];
        if(!col.sharedMesh || !col.enabled || !col.gameObject.activeInHierarchy || col.convex || col.isTrigger)
            throw new InvalidOperationException("FALA – wymagana aktywna kolizja COL bez convex/trigger");

        // PhysX can pad the broad-phase box. Compare the authored dimensions
        // to the transformed mesh and independently check the live collider.
        Physics.SyncTransforms();
        var local=col.sharedMesh.bounds;
        var b=new Bounds(col.transform.TransformPoint(local.center),Vector3.zero);
        for(int i=0;i<8;i++)
            b.Encapsulate(col.transform.TransformPoint(new Vector3(
                (i&1)==0 ? local.min.x : local.max.x,
                (i&2)==0 ? local.min.y : local.max.y,
                (i&4)==0 ? local.min.z : local.max.z)));
        var live=col.bounds;
        var expectedMin=new Vector3(302.89f,.11711f,-155.333f);
        var expectedMax=new Vector3(332.40f,6.80711f,-112.61f);
        string detail=$"FALA COL mesh={b.ToString("F4")} PhysX={live.ToString("F4")} obrót={col.transform.eulerAngles}";
        for(int axis=0;axis<3;axis++)
            if(!(Mathf.Abs(b.min[axis]-expectedMin[axis])<=.08f && Mathf.Abs(b.max[axis]-expectedMax[axis])<=.08f &&
                 live.min[axis]<=b.min[axis]+.08f && live.max[axis]>=b.max[axis]-.08f))
                throw new InvalidOperationException("FALA – błędna orientacja lub kolizja osi "+axis+" · "+detail);
        Debug.Log(detail);
    }
    internal static void Sprawdz(Scene scene) => Kontrola(scene.GetRootGameObjects().Single(g=>g.name==Nazwa));
}
