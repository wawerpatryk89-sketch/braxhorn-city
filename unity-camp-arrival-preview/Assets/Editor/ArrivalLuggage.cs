using System;
using System.Collections.Generic;
using UnityEngine;

// New film prop, not a replacement for any approved game asset.
// Units are metres; the cast applies the same K=1.294 scale as the actors.
public static class ArrivalLuggage
{
    public static GameObject Create(int index)
    {
        var bag = new GameObject("Film duffel — " + (index + 1));
        var canvas = Mat("Canvas", new Color(.055f, .063f, .071f), .04f, .16f);
        var webbing = Mat("Woven straps", new Color(.021f, .024f, .027f), 0, .08f);
        var edge = Mat("Deep red piping", new Color(.25f, .023f, .035f), .05f, .27f);
        var metal = Mat("Zipper metal", new Color(.25f, .27f, .29f), .85f, .6f);
        const int rings = 24, sides = 64;
        var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
        for (int j = 0; j <= rings; j++)
        {
            float v = -Mathf.PI * .5f + Mathf.PI * j / rings;
            for (int i = 0; i <= sides; i++)
            {
                float u = 2 * Mathf.PI * i / sides;
                float round = Mathf.Pow(Mathf.Max(0, Mathf.Cos(v)), .42f);
                float fold = 1 + .012f * Mathf.Sin(u * 9 + v * 6) * Mathf.Cos(v);
                vertices.Add(new Vector3(.29f * round * SignedPower(Mathf.Cos(u), .60f),
                    .145f * SignedPower(Mathf.Sin(v), .54f),
                    .135f * round * SignedPower(Mathf.Sin(u), .65f)) * fold);
                uv.Add(new Vector2(i / (float)sides * 2, j / (float)rings));
                if (j == rings || i == sides) continue;
                int a = j * (sides + 1) + i, b = a + sides + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }
        MeshPart(bag.transform, "Rounded stitched body", vertices, triangles, uv, canvas);
        for (int side = -1; side <= 1; side += 2)
        {
            float z = side * .09f;
            var handle = new List<Vector3>();
            // Quadratic arch with a central grip exactly at y=.40.
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f;
                float x = Mathf.Lerp(-.13f, .13f, t);
                float y = .14f + .26f * Mathf.Sin(t * Mathf.PI);
                handle.Add(new Vector3(x, y, z * Mathf.Abs(Mathf.Cos(t * Mathf.PI))));
            }
            Tube(bag.transform, "Carry handle", handle, .010f, webbing);
            foreach (float x in new[] { -.13f, .13f })
                Tube(bag.transform, "Side reinforcement", new[] {new Vector3(x,-.12f,side*.128f),new Vector3(x,.12f,side*.128f),new Vector3(x,.14f,z)}, .008f, webbing);
            var seam = new List<Vector3>();
            for (int i = 0; i <= 40; i++)
            {
                float angle = 2 * Mathf.PI * i / 40;
                seam.Add(new Vector3(side * .271f, .127f * Mathf.Sin(angle), .102f * Mathf.Cos(angle)));
            }
            Tube(bag.transform, "End panel piping", seam, .0027f, edge);
        }
        Tube(bag.transform, "Top zipper", new[] { new Vector3(-.245f,.148f,0),new Vector3(.245f,.148f,0) }, .004f, metal);
        Tube(bag.transform, "Zipper pull", new[] {new Vector3(.19f,.151f,0),new Vector3(.205f,.168f,.008f),new Vector3(.226f,.166f,.009f),new Vector3(.22f,.149f,0)}, .0027f, metal);
        return bag;
    }

    static float SignedPower(float v, float p) { return Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), p); }
    static Material Mat(string name, Color color, float metallic, float smooth)
    {
        var mat = new Material(Shader.Find("Standard")) { name = "Film luggage / " + name, color = color };
        mat.SetFloat("_Metallic", metallic); mat.SetFloat("_Glossiness", smooth);
        return mat;
    }

    static void Tube(Transform parent, string name, IList<Vector3> points, float radius, Material material)
    {
        const int sides = 8;
        var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var faces = new List<int>();
        for (int i = 0; i < points.Count; i++)
        {
            var tangent = (points[Mathf.Min(i+1, points.Count-1)] - points[Mathf.Max(0,i-1)]).normalized;
            var normal = Vector3.Cross(tangent, Mathf.Abs(tangent.y) > .95f ? Vector3.right : Vector3.up).normalized;
            var binormal = Vector3.Cross(tangent, normal).normalized;
            for (int j = 0; j <= sides; j++)
            {
                float a = j * 2 * Mathf.PI / sides;
                vertices.Add(points[i] + radius * (Mathf.Cos(a)*normal + Mathf.Sin(a)*binormal));
                uv.Add(new Vector2(j/(float)sides, i/(float)(points.Count-1)));
                if (i == points.Count-1 || j == sides) continue;
                int p = i*(sides+1)+j, q=p+sides+1;
                faces.AddRange(new[] {p,p+1,q,p+1,q+1,q});
            }
        }
        MeshPart(parent,name,vertices,faces,uv,material);
    }

    static void MeshPart(Transform parent,string name,List<Vector3> points,List<int> indices,List<Vector2> uv,Material material)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent,false);
        var mesh = new Mesh { name=name }; mesh.SetVertices(points); mesh.SetTriangles(indices,0); mesh.SetUVs(0,uv);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
}
