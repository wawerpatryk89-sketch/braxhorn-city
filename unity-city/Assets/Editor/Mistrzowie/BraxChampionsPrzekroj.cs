using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Build the alternate death mesh once, while the original rig is in bind space.
public static class BraxChampionsPrzekroj
{
    public static void Przygotuj(GameObject hero, Material surface, string directory)
    {
        var skin = hero.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
        var bones = skin.bones;
        int hip = Array.FindIndex(bones, t => t && t.name.EndsWith("Hips", StringComparison.Ordinal));
        int spine = Array.FindIndex(bones, t => t && t.name.EndsWith("Spine", StringComparison.Ordinal));
        if (hip < 0 || spine < 0) throw new InvalidOperationException("Brak kości pasa Braxa.");
        var arm = bones.Select(t => t && (t.name.Contains("Arm") || t.name.Contains("Hand")
            || t.name.Contains("Shoulder"))).ToArray();
        var mesh = Podziel(skin.sharedMesh, hip, spine, arm);
        var lower = new Material(surface) {name = "Brax dolna część"};
        lower.EnableKeyword("BRAX_BITE_DRIFT");
        var cap = new Material(surface.shader) {name = "Przekrój pasa", color = new Color(.23f,.055f,.064f,1f)};
        cap.SetFloat("_BumpScale", 0f);
        cap.EnableKeyword("BRAX_BITE_DRIFT");
        BraxZapisAssetu.Utworz(mesh, directory + "/BraxPoUgryzieniu.asset");
        BraxZapisAssetu.Utworz(lower, directory + "/BraxPoUgryzieniuDol.mat");
        BraxZapisAssetu.Utworz(cap, directory + "/BraxPrzekroj.mat");
        var effect = hero.AddComponent<BraxChampionsSladUgryzienia>();
        effect.skora = skin;
        effect.przekroj = mesh;
        effect.materialy = new[] {surface, lower, cap, cap};
        effect.biodra = bones[hip];
        effect.kregoslup = bones[spine];
    }

    public static Mesh Podziel(Mesh original, int hip, int spine, bool[] arm)
    {
        var pos = original.vertices.ToList();
        var norm = original.normals.ToList();
        var uv = original.uv.ToList();
        var weights = original.boneWeights.ToList();
        var bind = original.bindposes;
        var hips = bind[hip].inverse.MultiplyPoint3x4(Vector3.zero);
        var back = bind[spine].inverse.MultiplyPoint3x4(Vector3.zero);
        var center = Vector3.Lerp(hips, back, .30f);
        var axis = (back - hips).normalized;
        if (pos.Count != weights.Count || norm.Count != pos.Count || uv.Count != pos.Count || original.subMeshCount != 1)
            throw new InvalidOperationException("Nieoczekiwana geometria oryginalnego Braxa.");
        var faces = new[] {new List<int>(), new List<int>(), new List<int>(), new List<int>()};
        var edges = new Dictionary<(int, int),int>();
        var seam = new List<(int, int)>();
        var distances = new float[pos.Count];
        for (int i = 0; i < distances.Length; i++)
        {
            var w = weights[i];
            float d = Vector3.Dot(pos[i] - center, axis);
            // In Brax's bind pose his hands hang below his belt. They belong to the upper half.
            float influence = (arm[w.boneIndex0] ? w.weight0 : 0) + (arm[w.boneIndex1] ? w.weight1 : 0)
                + (arm[w.boneIndex2] ? w.weight2 : 0) + (arm[w.boneIndex3] ? w.weight3 : 0);
            distances[i] = influence > .5f ? Mathf.Max(.001f, d) : d;
        }
        int Edge(int a, int b)
        {
            var key = a < b ? (a,b) : (b,a);
            if (edges.TryGetValue(key, out int index)) return index;
            float t = distances[a] / (distances[a] - distances[b]);
            index = pos.Count;
            pos.Add(Vector3.Lerp(pos[a], pos[b], t));
            norm.Add(Vector3.Lerp(norm[a], norm[b], t).normalized);
            uv.Add(Vector2.Lerp(uv[a], uv[b], t));
            weights.Add(Blend(weights[a], weights[b], t));
            edges.Add(key, index); return index;
        }
        var tris = original.triangles;
        var above = new List<int>(4);
        var below = new List<int>(4);
        for (int i=0; i < tris.Length; i+=3)
        {
            above.Clear(); below.Clear();
            int first = -1, second = -1;
            for (int j=0; j<3; j++)
            {
                int a = tris[i+j], b = tris[i+(j+1)%3];
                bool upper = distances[a] >= 0;
                (upper ? above : below).Add(a);
                if (upper == (distances[b] >= 0)) continue;
                int cross = Edge(a,b);
                above.Add(cross); below.Add(cross);
                if (first < 0) first = cross;
                else second = cross;
            }
            Fan(above, faces[0]); Fan(below, faces[1]);
            if (second >= 0) seam.Add((first, second));
        }
        if (seam.Count < 3) throw new InvalidOperationException("Brak obwodu pasa w siatce Braxa.");
        // Give each end its own flat normal and triangle winding. Seam weights are
        // identical to the shell, including across the original material's UV seams.
        int CapVertex(Vector3 p, BoneWeight w, Vector3 n)
        {
            int id = pos.Count; pos.Add(p); norm.Add(n); uv.Add(Vector2.zero); weights.Add(w); return id;
        }
        var centerWeight = new BoneWeight {boneIndex0=hip,weight0=.7f,boneIndex1=spine,weight1=.3f};
        foreach (int side in new[]{0,1})
        {
            Vector3 n = side == 0 ? -axis : axis;
            int tip = CapVertex(center, centerWeight, n);
            var ring = new Dictionary<int,int>();
            int Ring(int i)
            {
                if (!ring.TryGetValue(i,out int v))
                    ring[i] = v = CapVertex(pos[i], weights[i], n);
                return v;
            }
            foreach (var edge in seam)
            {
                int a=edge.Item1, b=edge.Item2;
                var tri=faces[side+2];
                if (Vector3.Dot(Vector3.Cross(pos[a]-center,pos[b]-center),n)<0) (a,b)=(b,a);
                tri.Add(tip); tri.Add(Ring(a)); tri.Add(Ring(b));
            }
        }
        var result = new Mesh {name="Brax po ugryzieniu", indexFormat=pos.Count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
        result.SetVertices(pos); result.SetNormals(norm); result.SetUVs(0,uv);
        result.bindposes=bind; result.boneWeights=weights.ToArray(); result.subMeshCount=4;
        for (int i=0; i<4; i++) result.SetTriangles(faces[i],i);
        result.RecalculateTangents(); result.RecalculateBounds();
        return result;
    }

    static void Fan(List<int> polygon, List<int> triangles)
    {
        for (int i=2;i<polygon.Count;i++)
        { triangles.Add(polygon[0]); triangles.Add(polygon[i-1]); triangles.Add(polygon[i]); }
    }

    static BoneWeight Blend(BoneWeight a, BoneWeight b, float t)
    {
        var weights = new Dictionary<int,float>();
        void Add(int id,float w){if(w>0)weights[id]=(weights.TryGetValue(id,out float prior)?prior:0)+w;}
        void Merge(BoneWeight w,float s)
        {
            Add(w.boneIndex0,w.weight0*s); Add(w.boneIndex1,w.weight1*s);
            Add(w.boneIndex2,w.weight2*s); Add(w.boneIndex3,w.weight3*s);
        }
        Merge(a,1-t); Merge(b,t);
        var top=weights.OrderByDescending(kv=>kv.Value).Take(4).ToList();
        float sum=top.Sum(kv=>kv.Value);
        while(top.Count<4)top.Add(new KeyValuePair<int,float>(0,0));
        return new BoneWeight { boneIndex0=top[0].Key, weight0=top[0].Value/sum,
            boneIndex1=top[1].Key, weight1=top[1].Value/sum, boneIndex2=top[2].Key,
            weight2=top[2].Value/sum, boneIndex3=top[3].Key, weight3=top[3].Value/sum };
    }
}
