using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run manually in Edit mode on a freshly generated Mistrzowie_Explore.
// No scene changes or global physics flags are required.
public static class BraxChampionsCameraCheck
{
    static Vector3 Site(float x, float y, float z)
    {
        return new Vector3(495f+x,y,465f+z)*BraxClaudeOsiedle.K;
    }

    static void Probe(string name,Vector3 p,Vector3 dir,float range,bool expected)
    {
        var hit=Physics.Raycast(p,dir,out RaycastHit h,range*BraxClaudeOsiedle.K,
                                ~(1<<8),QueryTriggerInteraction.Ignore);
        if (hit!=expected)
            throw new InvalidOperationException(name + (hit ? " | przeszkoda " + h.collider.name : " | brak kolizji"));
        Debug.Log("MM_CAMERA_OK " + name + (hit ? " | " + h.collider.name : " | wolne"));
    }

    [MenuItem("BRAXHORN/Miasto Mistrzow/Sprawdz kamere Wawer")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            SceneManager.GetActiveScene().path!=BraxChampionsExplorer.ScenePath)
            throw new InvalidOperationException("Otwórz scenę Mistrzowie_Explore w trybie edycji.");
        Physics.SyncTransforms();
        Probe("sufit VIP",Site(-27f,2.15f,18f),Vector3.up,2.13f,true);
        Probe("sufit biura",Site(30f,2.15f,23f),Vector3.up,2.13f,true);
        Probe("strop B1",Site(30f,-2.3f,23f),Vector3.up,1.7f,true);
        Probe("strop B2",Site(-30f,-7.4f,22f),Vector3.up,2.1f,true);
        Probe("ściana VIP",Site(-26f,2f,17.5f),Vector3.right,1.12f,true);
        Probe("ściana biura",Site(31.9f,2.7f,22f),Vector3.right,1.18f,true);
        Probe("ściana schodów",Site(-31.1f,.45f,33f),Vector3.right,.82f,true);
        Probe("skręt w garażu",Site(42f,-2.5f,23f),Vector3.left,6f,false);
        Probe("przejście za barem",Site(-31.1f,1.4f,27.6f),Vector3.forward,2.7f,false);

        var shell=new List<Vector3>();
        var faces=new List<int>();
        var vertices=new List<Vector3>{Vector3.zero,Vector3.right,Vector3.right+Vector3.forward,Vector3.forward};
        var indices=new List<int>{0,1,2,0,2,3,0,2,1,0,3,2};
        int count=BraxChampionsCameraShell.Select(vertices,indices,shell,faces,true,false,Matrix4x4.identity);
        if (count!=2 || faces.Count!=12 || shell.Count!=12)
            throw new InvalidOperationException("Niepoprawny wybór dolnych powierzchni sufitu.");
        var view=new GameObject("MM_CAMERA_TEST") { hideFlags=HideFlags.HideAndDontSave };
        try
        {
            var cam=view.AddComponent<Camera>();
            cam.enabled=false;
            cam.fieldOfView=55;
            var guard=new BraxChampionsCameraGuard();
            foreach (float ratio in new[]{16f/9f,20f/9f,21f/9f,2.45f})
            {
                cam.aspect=ratio;
                guard.Begin(cam,null,null);
                var start=Site(-27f,2.15f,18f);
                var stop=guard.Clip(start,start+Vector3.up*5f);
                var corner=BraxChampionsCameraGuard.Corner(cam.fieldOfView,ratio,BraxClaudeKamera.MinBlisko);
                if (stop.y<=start.y || stop.y+corner>Site(-27f,4.2f,18f).y)
                    throw new InvalidOperationException("Kadr przy suficie VIP " + ratio);
                var centre=Site(-31.1f,1.4f,27.6f);
                var exit=centre+Vector3.forward*2.7f*BraxClaudeOsiedle.K;
                if ((guard.Clip(centre,exit)-exit).sqrMagnitude>.0001f)
                    throw new InvalidOperationException("Kadr blokuje przejście za barem " + ratio);
                var wall=Site(-25.47f,2f,17.5f);
                float reach=guard.Limit(wall,Vector3.right,3.6f);
                if (reach+corner>.27f*BraxClaudeOsiedle.K)
                    throw new InvalidOperationException("Kadr przy ścianie VIP " + ratio);
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(view); }
        Debug.Log("MM_CAMERA_WAWER_PASS");
    }
}
