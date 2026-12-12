using System.Collections.Generic;
using UnityEngine;

// Each wave starts at a sampled palm. A ring buffer delays the measured
// handle displacement along the rope, including pauses between strokes.
public sealed class BraxObozLinyFalowe : MonoBehaviour
{
    const float K=BraxObozZawodnik.K;
    const int Count=48, Sides=9, Samples=64;
    const float Period=1f/60f, Travel=.65f;
    public Material splot,okucie,uchwyt;
    readonly Vector3[] p=new Vector3[Count+1];
    readonly Vector3[] v=new Vector3[2*(Count+1)*(Sides+1)];
    readonly Vector3[] n=new Vector3[2*(Count+1)*(Sides+1)];
    readonly float[,] history=new float[2,Samples];
    Mesh mesh,ring;
    int current;
    float pending;
    bool held;
    public Vector3 Stan=>transform.position-transform.forward*6.3f*K;
    void Start()
    {
        if(mesh)return;
        mesh=new Mesh{name="Dwie liny treningowe"};mesh.MarkDynamic();
        var uv=new Vector2[v.Length];
        var faces=new[]{new List<int>(),new List<int>(),new List<int>()};
        for(int side=0;side<2;side++)
        for(int j=0;j<=Count;j++)
        for(int a=0;a<=Sides;a++)
        {
            int i=(side*(Count+1)+j)*(Sides+1)+a;
            uv[i]=new Vector2((float)a/Sides,j*.4f);
            if(j==Count||a==Sides)continue;
            int b=i+Sides+1;
            var f=faces[j<2?2:j>=Count-2?1:0];
            f.Add(i);f.Add(i+1);f.Add(b);
            f.Add(i+1);f.Add(b+1);f.Add(b);
        }
        mesh.vertices=v;mesh.uv=uv;mesh.subMeshCount=3;
        for(int g=0;g<3;g++)mesh.SetTriangles(faces[g],g);
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{splot,okucie,uchwyt};
        // An arched steel eye extends into the floor at both ends.
        ring=new Mesh{name="Kotwa lin"};
        for(int j=0;j<=Count;j++)
        {
            float angle=j*Mathf.PI/Count;
            p[j]=(Vector3.right*(.15f*Mathf.Cos(angle))+Vector3.up*(.18f*Mathf.Sin(angle)))*K;
        }
        Tube(0,true);
        ring.vertices=v;ring.normals=n;ring.uv=uv;
        var tris=new List<int>();
        foreach(var group in faces)foreach(int index in group)if(index<(Count+1)*(Sides+1))tris.Add(index);
        ring.SetTriangles(tris,0);
        ring.RecalculateTangents();
        var eye=new GameObject("Stalowe ucho");
        eye.transform.SetParent(transform,false);
        eye.AddComponent<MeshFilter>().sharedMesh=ring;
        eye.AddComponent<MeshRenderer>().sharedMaterial=okucie;
        Release();
    }
    void Tube(int side,bool steel)
    {
        Vector3 x=steel?Vector3.forward:Vector3.right;
        for(int j=0;j<=Count;j++)
        {
            var tangent=(p[Mathf.Min(j+1,Count)]-p[Mathf.Max(j-1,0)]).normalized;
            x=Vector3.ProjectOnPlane(x,tangent).normalized;
            var y=Vector3.Cross(tangent,x);
            float r=(steel?.026f:j<=2?.023f:j>=Count-2?.025f:.021f)*K;
            for(int a=0;a<=Sides;a++)
            {
                int i=(side*(Count+1)+j)*(Sides+1)+a;
                float rad=a*2*Mathf.PI/Sides+(steel?0:j*.39f);
                n[i]=x*Mathf.Cos(rad)+y*Mathf.Sin(rad);
                v[i]=p[j]+n[i]*r;
            }
        }
    }
    public void Release()
    {
        if(!mesh)return;
        held=false;current=0;pending=0;
        System.Array.Clear(history,0,history.Length);
        UpdateLines(Stan-transform.right*.26f*K+Vector3.up*.024f*K,Stan+transform.right*.26f*K+Vector3.up*.024f*K,0f);
    }
    public void Grip(Vector3 left,Vector3 right,float dt)
    {
        if(!mesh)Start();
        held=true;
        UpdateLines(left,right,dt);
    }
    void UpdateLines(Vector3 left,Vector3 right,float dt)
    {
        pending+=Mathf.Min(.12f,dt);
        while(pending>=Period)
        {
            pending-=Period;current=(current+1)%Samples;
            history[0,current]=held?(left.y-transform.position.y)/K-.78f:0f;
            history[1,current]=held?(right.y-transform.position.y)/K-.78f:0f;
        }
        for(int side=0;side<2;side++)
        {
            var hand=transform.InverseTransformPoint(side==0?left:right);
            float sign=side==0?-1f:1f;
            var end=new Vector3(sign*.092f,.14f,0)*K;
            for(int j=0;j<=Count;j++)
            {
                float u=(float)j/Count;
                float age=Mathf.Max(0f,u*Travel-pending)/Period;
                int delay=Mathf.FloorToInt(age),slot=(current-delay+Samples)%Samples;
                float sample=Mathf.Lerp(history[side,slot],history[side,(slot+Samples-1)%Samples],age-delay);
                float drop=Mathf.Exp(-u*6f), tail=Mathf.Pow(u,14);
                p[j]=Vector3.Lerp(hand,end,u)+Vector3.right*(sign*.13f*Mathf.Sin(u*Mathf.PI)*K);
                p[j].y=Mathf.Max(.024f*K,Mathf.Lerp(.024f*K,hand.y,drop)+
                    (.14f-.024f)*K*tail+(.32f+sample*.9f)*K*(held?1f:0f)*(1-drop)*(1-u));
            }
            p[0]=hand;p[Count]=end;
            Tube(side,false);
        }
        mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(ring)Destroy(ring);}
}
