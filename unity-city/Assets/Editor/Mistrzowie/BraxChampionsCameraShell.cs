using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Build once for Mistrzowie_Explore, after lighting and floor checks. Capture only
// actual architectural faces. Never close a cut-out with a renderer bounding box.
public static class BraxChampionsCameraShell
{
    const string Folder="Assets/PlayableGenerated/Mistrzowie/CameraShell";
    const string Label="MM | kamera | stropy i ściany";
    static readonly string[] CeilingTags={"ceiling","sufit","strop","soffit","roof","dach_","acoustic_felt","interior_paint_graphite","cinema_dark"};
    static readonly string[] WallTags={"wall","ścian","scian","panel_lining","panelling","facade","fasada","window_glass","glazing","glass_wall","szyba","witraż","partition","przegroda","t11 curved black glass","black glass wall","t11_black_glass","winda_szyb","architectural_glass","clear_glass","front_smoke_glass","glass_dark","glass_clear","exterior_glass","glazed"};
    static readonly string[] IgnoreTags={"signage","billboard","poster","foliage","potted_plant","plant_pot"};

    static bool Any(string title, string[] tags)
    {
        foreach (string tag in tags) if (title.IndexOf(tag,StringComparison.OrdinalIgnoreCase)>=0) return true;
        return false;
    }

    // A negative normal faces the room under a ceiling. Duplicate each surface
    // 12 mm into its backing, with reverse winding. Camera casts then work from
    // both rooms without toggling Physics.queriesHitBackfaces for the game.
    public static int Select(List<Vector3> vertices,List<int> indices,List<Vector3> shell,List<int> tris,
                             bool ceiling,bool wall,Matrix4x4 toWorld)
    {
        int count=0;
        for (int i=0;i+2<indices.Count;i+=3)
        {
            var a=vertices[indices[i]]; var b=vertices[indices[i+1]]; var c=vertices[indices[i+2]];
            var u=toWorld.MultiplyVector(b-a); var v=toWorld.MultiplyVector(c-a);
            Vector3 n=Vector3.Cross(u,v);
            float twiceArea=n.magnitude;
            if (twiceArea<.12f) continue;
            n/=twiceArea;
            if (n.y<-.67f && ceiling)
            {
                // Narrow slat gaps, stair holes and skylights are preserved.
            }
            else if (Mathf.Abs(n.y)<.15f && wall)
            {
                float height=Mathf.Max(Mathf.Abs(u.y),Mathf.Max(Mathf.Abs(v.y),Mathf.Abs(v.y-u.y)));
                if (height<.45f || twiceArea<.24f) continue;
            }
            else continue;
            int k=shell.Count;
            var back=toWorld.inverse.MultiplyVector(-n*.012f);
            shell.Add(a); shell.Add(b); shell.Add(c);
            shell.Add(a+back); shell.Add(c+back); shell.Add(b+back);
            for (int j=0;j<6;j++) tris.Add(k+j);
            ++count;
        }
        return count;
    }

    public static void Generate(Scene scene)
    {
        var groups=new Dictionary<Transform, List<MeshFilter>>();
        int sources=0,skipped=0,faces=0,groupsDone=0;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=filter.sharedMesh;
            if (!mesh || filter.gameObject.layer==8 || filter.gameObject.layer==BraxChampionsCameraGuard.Layer || filter.GetComponent<Collider>()) continue;
            var r=filter.GetComponent<MeshRenderer>();
            if (!r || !r.enabled || !r.sharedMaterial) continue;
            var size=r.bounds.size;
            if (Mathf.Max(size.x,Mathf.Max(size.y,size.z))<.7f) continue;
            var name=r.name+" "+r.sharedMaterial.name;
            if (Any(name,IgnoreTags)) continue;
            if (!Any(name,CeilingTags) && !Any(name,WallTags))
            {
                if (mesh.subMeshCount<=1) continue;
                bool needed=false;
                foreach (var material in r.sharedMaterials)
                    if (material && (Any(material.name,CeilingTags) || Any(material.name,WallTags))) { needed=true; break; }
                if (!needed) continue;
            }
            if (filter.GetComponentInParent<Rigidbody>(true) || filter.GetComponentInParent<LODGroup>(true)
                || filter.GetComponentInParent<BraxCityDoor>(true) || filter.GetComponentInParent<BraxDrzwiPrzesuwne>(true)
                || filter.GetComponentInParent<BraxDrzwiAutomatyczne>(true) || filter.GetComponentInParent<BraxVessel>(true)
                || filter.GetComponentInParent<Animator>(true) || filter.GetComponentInParent<Animation>(true)) continue;
            if (!mesh.isReadable) { ++skipped; continue; }
            var parent=filter.transform.parent;
            if (!parent) parent=filter.transform;
            if (!groups.TryGetValue(parent,out var list)) groups[parent]=list=new List<MeshFilter>();
            list.Add(filter);
        }

        var vertex=new List<Vector3>(); var index=new List<int>();
        var shell=new List<Vector3>(); var tris=new List<int>();
        var reuse=new Dictionary<string,Mesh>();
        BraxChampionsMeshBatch.Folder(Folder);
        foreach (var kv in groups)
        {
            var parent=kv.Key;
            if (!parent || parent.Find(Label)) continue;
            shell.Clear(); tris.Clear();
            foreach (var f in kv.Value)
            {
                Mesh source=f.sharedMesh;
                var mats=f.GetComponent<MeshRenderer>().sharedMaterials;
                var mtx=f.transform.localToWorldMatrix;
                var local=parent.worldToLocalMatrix*mtx;
                source.GetVertices(vertex);
                int first=shell.Count;
                for(int j=0;j<source.subMeshCount && j<mats.Length;j++)
                {
                    if (!mats[j] || source.GetTopology(j)!=MeshTopology.Triangles) continue;
                    string title=mats[j].name+(mats.Length==1?" "+f.name:"");
                    bool ceil=Any(title,CeilingTags), wall=Any(title,WallTags);
                    if ((!ceil && !wall) || Any(title,IgnoreTags)) continue;
                    source.GetTriangles(index,j);
                    faces+=Select(vertex,index,shell,tris,ceil,wall,mtx);
                }
                if (first==shell.Count) continue;
                for(int j=first;j<shell.Count;j++) shell[j]=local.MultiplyPoint3x4(shell[j]);
                ++sources;
            }
            if (tris.Count==0) continue;
            // Share identical floor geometry, including instances of the same hotel room.
            var hash=new Hash128();
            hash.Append(shell);
            string key=hash.ToString();
            if (!reuse.TryGetValue(key,out Mesh guard))
            {
                string path=Folder+"/"+key+".asset";
                guard=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!guard)
                {
                    guard=new Mesh { name=Label,indexFormat=shell.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16 };
                    guard.SetVertices(shell); guard.SetTriangles(tris,0); guard.RecalculateBounds();
                    AssetDatabase.CreateAsset(guard,path);
                }
                reuse[key]=guard;
            }
            var o=new GameObject(Label){layer=BraxChampionsCameraGuard.Layer};
            o.transform.SetParent(parent,false);
            var obstacle=o.AddComponent<MeshCollider>();
            obstacle.excludeLayers=~0; // no simulation contacts, explicit camera scene queries only
            obstacle.sharedMesh=guard;
            ++groupsDone;
        }
        if (skipped>0) BraxBuildQuality.Warn("DO POPRAWKI MM_CAMERA unreadable="+skipped);
        Debug.Log("MM_CAMERA sources="+sources+" faces="+faces+" groups="+groupsDone+" meshes="+reuse.Count);
    }
}
