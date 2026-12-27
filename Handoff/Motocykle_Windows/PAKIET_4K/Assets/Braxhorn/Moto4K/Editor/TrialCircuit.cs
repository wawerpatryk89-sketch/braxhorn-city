using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.Moto4K.EditorTools
{
    internal static class TrialCircuit
    {
        const float Radius=85f, Half=300f, Straight=Half*2, Arc=Mathf.PI*Radius, Lap=2*(Straight+Arc);
        const float Edge=11.75f;
        static Vector3 At(float distance,float offset,float height)
        {
            float s=Mathf.Repeat(distance,Lap);
            if(s<Straight)return new Vector3(offset,height,s-Half);
            s-=Straight;
            if(s<Arc){float a=s/Radius;return new Vector3(Radius-(Radius-offset)*Mathf.Cos(a),height,Half+(Radius-offset)*Mathf.Sin(a));}
            s-=Arc;
            if(s<Straight)return new Vector3(Radius*2-offset,height,Half-s);
            float b=(s-Straight)/Radius;
            return new Vector3(Radius+(Radius-offset)*Mathf.Cos(b),height,-Half-(Radius-offset)*Mathf.Sin(b));
        }

        internal static Collider Create(string folder,Shader lit)
        {
            var root=new GameObject("Tor 1734 m");
            var safety=root.AddComponent<BoxCollider>();
            safety.center=new Vector3(Radius,-.25f,0);safety.size=new Vector3(450,.5f,950);
            Material Tint(string id,Color color,float gloss)
            {
                var t=new Material(lit){name=id};t.SetColor("_BaseColor",color);t.SetFloat("_Smoothness",gloss);
                t.SetFloat("_Cull",(float)CullMode.Off);
                AssetDatabase.CreateAsset(t,folder+"/"+id+".mat");return t;
            }
            var mats=new[]{
                Tint("Asfalt",new Color(.228f,.25f,.277f),.30f),
                Tint("Linie",new Color(.907f,.911f,.873f),.29f),
                Tint("Tarka",new Color(.91f,.24f,.105f),.37f),
                Tint("Band",new Color(.096f,.133f,.171f),.39f),
                Tint("Aluminium",new Color(.51f,.57f,.605f),.63f),
                Tint("Pobocze",new Color(.21f,.313f,.24f),.15f),
                Tint("Pasy",new Color(.19f,.203f,.229f),.33f)};
            var verts=new List<Vector3>();var triangles=new List<int>[mats.Length];
            for(int i=0;i<mats.Length;i++)triangles[i]=new List<int>();
            void Quad(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
                triangles[mat].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            void Strip(int mat,float left,float right,float z1,float z2,float a,float b)
            {
                Quad(mat,At(a,left,z1),At(b,left,z1),At(b,right,z2),At(a,right,z2));
            }
            Quad(5,new Vector3(-120,-.038f,-470),new Vector3(-120,-.038f,470),
                   new Vector3(290,-.038f,470),new Vector3(290,-.038f,-470));
            const int N=768;
            for(int i=0;i<N;i++)
            {
                float a=Lap*i/N,b=Lap*(i+1)/N;
                Strip(0,-Edge,Edge,0,0,a,b);
                if(i%6<2)Strip(1,-.088f,.088f,.008f,.008f,a,b);
                for(int side=-1;side<=1;side+=2)
                {
                    float l=side*Edge;
                    Strip(1,side*9.18f,side*9.37f,.012f,.012f,a,b);
                    Strip(i%2==0?1:2,side*9.48f,side*10.36f,.009f,.021f,a,b);
                    Strip(6,side*10.36f,l,.003f,.003f,a,b);
                    Strip(3,l,l,-.02f,.84f,a,b);
                    Strip(4,l,l-side*.03f,.82f,.89f,a,b);
                    Strip(4,l-side*.04f,l+side*.26f,.89f,.89f,a,b);
                    Strip(i%12<3?1:2,l-side*.025f,l-side*.025f,.46f,.58f,a,b);
                    if(i%8==0)
                    {
                        var start=At(a,l+side*.16f,.45f);var end=At(a+Lap*8/N,l+side*.16f,.45f);
                        var wall=new GameObject("Bariera");wall.transform.SetParent(root.transform,false);
                        wall.transform.SetPositionAndRotation((start+end)*.5f,Quaternion.LookRotation(end-start));
                        wall.AddComponent<BoxCollider>().size=new Vector3(.37f,.97f,(end-start).magnitude+.11f);
                    }
                    if(i%10==0)
                    {
                        float p=l+side*.18f;
                        Strip(3,p,p,.87f,4.7f,a,a+.178f);
                        Strip(4,p,p-side*2.6f,4.67f,4.67f,a,a+.22f);
                        Strip(4,p,p-side*2.6f,4.95f,4.95f,a,a+.22f);
                        Quad(3,At(a,p,4.64f),At(a,p,4.95f),At(a,p-side*2.6f,4.95f),At(a,p-side*2.6f,4.64f));
                    }
                }
            }
            for(int row=0;row<3;row++)for(int i=-18;i<18;i++)
                Strip((row+i)%2==0?1:3,i*.5f,(i+1)*.5f,.02f,.02f,65+row*.5f,65.5f+row*.5f);
            var mesh=new Mesh{name="TrialCircuit",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(verts);mesh.subMeshCount=mats.Length;
            for(int j=0;j<mats.Length;j++)mesh.SetTriangles(triangles[j],j,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,folder+"/Circuit.asset");
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials=mats;
            return safety;
        }
    }
}
