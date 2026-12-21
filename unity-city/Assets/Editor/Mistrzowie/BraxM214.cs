using System;
using System.Linq;
using Braxhorn.P4;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// X400. Zatoka S02 pomiędzy dwoma kombi. Bez drugiego patrolu w trasie.
public static class BraxM214
{
    const string Model = "Assets/Braxhorn/P4/BRAXHORN_P4.bxp4";
    const string Nazwa = "POLICJA | P4 M 214 | S02";
    const float X = 323.84f, Z = 394f;
    static float K => BraxClaudeOsiedle.K;

    public static void Postaw(Transform rig)
    {
        var scene = rig.gameObject.scene;
        if (rig.Find(Nazwa)) { Sprawdz(scene); return; }
        var plac = scene.GetRootGameObjects().Single(o => o.name == BraxSluzbyMM.Policja);
        var grunt = plac.transform.Find("Nawierzchnia").GetComponent<MeshCollider>();
        Physics.SyncTransforms();
        if (!grunt.Raycast(new Ray(new Vector3(X,5f,Z)*K,Vector3.down),out var h,7*K) ||
            h.normal.y < .98f || Mathf.Abs(h.point.y - .16f*K) > .01f)
            throw new InvalidOperationException("P4 | brak nawierzchni S02");
        var wzor = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!wzor) throw new InvalidOperationException("P4 | brak importu modelu");
        var woz = UnityEngine.Object.Instantiate(wzor,rig,false);
        woz.name=Nazwa;
        woz.transform.position=h.point;
        woz.transform.rotation=Quaternion.identity;
        woz.transform.localScale=Vector3.one*K;
        woz.GetComponent<P4Patrol>().testPanel=false;
        Sprawdz(scene);
    }

    public static void Sprawdz(Scene scene)
    {
        var p = scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<P4Patrol>(true)).Single();
        if (p.name!=Nazwa || !p.enabled || p.testPanel || !p.gameObject.activeInHierarchy ||
            !p.wail || !p.yelp || !p.unlatch || !p.latch || p.wheels.Length!=4 || p.doors.Length!=4 ||
            p.wheels.Concat(p.doors).Any(t=>!t) || p.GetComponent<LODGroup>().lodCount!=3 ||
            p.GetComponents<BoxCollider>().Length<9 || Vector3.Distance(p.transform.position,new Vector3(X,.16f,Z)*K)>.02f)
            throw new InvalidOperationException("P4 | niepełny pojazd lub niewłaściwe miejsce");
        foreach (var v in BraxChampionsPojazdyMiasta.Pojazdy)
            if (Mathf.Abs(v.z-Z)<5.5f && Mathf.Abs(v.x-X)<1.25f+v.szer*.5f)
                throw new InvalidOperationException("P4 | zajęte miejsce obok "+v.nazwa);
    }
}
