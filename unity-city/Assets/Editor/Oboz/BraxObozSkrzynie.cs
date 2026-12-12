using System.Collections.Generic;
using UnityEngine;

// Three padded plyometric boxes at the step station. The route and collision
// use the same dimensions as the finished mesh, in metres before camp scaling.
public sealed class BraxObozSkrzynie
{
    const float HalfWidth=.49f,HalfDepth=.405f;
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int>[] faces={new List<int>(),new List<int>(),new List<int>(),new List<int>()};

    void Quad(int material,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        int n=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
        uv.Add(new Vector2(0,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(1,1));uv.Add(new Vector2(0,1));
        var t=faces[material];t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
    }

    // Continuous rounded corners, bevelled edges and a separate landing pad.
    void Layer(int material,float lo,float hi,float inset,float bevel)
    {
        const int samples=24;
        int start=vertices.Count;
        for(int j=0;j<4;j++)
        {
            float y=j==0?lo:j==1?lo+bevel:j==2?hi-bevel:hi;
            float r=.049f-inset-((j==0||j==3)?bevel:0);
            for(int i=0;i<samples;i++)
            {
                int corner=i/6;
                float angle=(corner+(i%6)/5f)*Mathf.PI*.5f;
                float x=(corner==0||corner==3?1:-1)*(HalfWidth-.049f);
                float z=(corner<=1?1:-1)*(HalfDepth-.049f);
                vertices.Add(new Vector3(x+r*Mathf.Cos(angle),y,z+r*Mathf.Sin(angle)));
                uv.Add(new Vector2(i/(float)samples,y));
            }
        }
        var t=faces[material];
        for(int i=0;i<samples;i++)
        {
            int next=(i+1)%samples;
            for(int j=0;j<3;j++)
            {
                int a=start+j*samples+i,b=start+j*samples+next;
                t.Add(a);t.Add(a+samples);t.Add(b);
                t.Add(b);t.Add(a+samples);t.Add(b+samples);
            }
        }
        // Give the horizontal faces their own normals, independent of the
        // bevel and of the triangle fan's vertex order.
        int cap=vertices.Count;
        for(int j=0;j<=3;j+=3)
        for(int i=0;i<samples;i++)
        {
            var point=vertices[start+j*samples+i];
            vertices.Add(point);
            uv.Add(new Vector2(point.x+.5f,point.z+.5f));
        }
        for(int i=1;i<samples-1;i++)
        {
            t.Add(cap);t.Add(cap+i);t.Add(cap+i+1);
            int top=cap+samples;
            t.Add(top);t.Add(top+i+1);t.Add(top+i);
        }
    }

    void Face(int material,int sign,float centre,float height,float width,float size,float offset)
    {
        Vector3 p=new Vector3(centre*sign,height,-sign*(HalfDepth+offset));
        Vector3 x=Vector3.right*(width*.5f*sign),y=Vector3.up*(size*.5f);
        Quad(material,p-x-y,p-x+y,p+x+y,p+x-y);
    }

    void Digit(int sign,int number,float centre,float mid)
    {
        int mask=number==0?63:number==3?79:number==4?102:number==5?109:125;
        for(int i=0;i<7;i++)
        {
            if((mask&(1<<i))==0)continue;
            bool across=i==0||i==3||i==6;
            float x=across?0:(i<3?.026f:-.026f);
            float y=i==0?.056f:i==3?-.056f:i==6?0:(i==1||i==5?.028f:-.028f);
            Face(2,sign,centre+x,mid+y,across?.061f:.012f,across?.012f:.042f,.002f);
        }
    }

    void Handle(int sign,float y)
    {
        // Raised webbing with a real finger gap, sewn ends and steel fasteners.
        float[] along={-.156f,-.104f,-.078f,-.059f,.059f,.078f,.104f,.156f};
        float[] depth={.005f,.005f,.041f,.049f,.049f,.041f,.005f,.005f};
        Vector3 low=Vector3.up*.022f,thick=Vector3.right*(sign*.005f);
        for(int i=1;i<along.Length;i++)
        {
            var a=new Vector3(sign*(HalfWidth+depth[i-1]),y,sign*along[i-1]);
            var b=new Vector3(sign*(HalfWidth+depth[i]),y,sign*along[i]);
            Quad(0,a-low,a+low,b+low,b-low);
            Quad(0,b-low-thick,b+low-thick,a+low-thick,a-low-thick);
            Quad(0,a+low,a+low-thick,b+low-thick,b+low);
            Quad(0,b-low,b-low-thick,a-low-thick,a-low);
            if(i==1)Quad(0,a-low-thick,a+low-thick,a+low,a-low);
            if(i==along.Length-1)Quad(0,b-low,b+low,b+low-thick,b-low-thick);
        }
        foreach(float z in new[]{-.13f,.13f})
        {
            var p=new Vector3(sign*(HalfWidth+.0055f),y,z);
            Vector3 Edge(int i)
            {
                float a=i*Mathf.PI/5;
                return p+new Vector3(0,Mathf.Cos(a)*.009f,sign*Mathf.Sin(a)*.009f);
            }
            for(int i=1;i<9;i+=2)Quad(3,Edge(0),Edge(i),Edge(i+1),Edge(i+2));
        }
    }

    public Mesh Build(int cm)
    {
        float h=cm*.01f;
        Layer(0,0,.023f,.006f,.004f);
        Layer(1,.022f,h-.038f,0,.012f);
        Layer(0,h-.039f,h,-.002f,.008f);
        foreach(int side in new[]{-1,1})
        {
            Handle(side,h*.52f);
            Face(0,side,0,h*.48f,.237f,.170f,.001f);
            Digit(side,cm/10,-.043f,h*.48f);
            Digit(side,cm%10,.043f,h*.48f);
            for(int i=0;i<cm/15;i++)Face(2,side,-.396f+i*.028f,h*.48f,.012f,.064f,.001f);
            // Contrasting foot placement stripes on the non-slip surface.
            float x=side*.337f;
            Quad(2,new Vector3(x-.009f,h+.0004f,-.246f),new Vector3(x-.009f,h+.0004f,.246f),
                new Vector3(x+.009f,h+.0004f,.246f),new Vector3(x+.009f,h+.0004f,-.246f));
        }
        var mesh=new Mesh{name="BRAXHORN · skoki "+cm};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=faces.Length;
        for(int i=0;i<faces.Length;i++)mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        return mesh;
    }

    public static void Place(Transform parent,Material rubber,Material cover,Material markings,Material steel)
    {
        const float K=BraxObozZawodnik.K;
        var root=new GameObject("Skoki · 30 / 45 / 60 cm").transform;
        root.SetParent(parent,false);
        root.localPosition=new Vector3(0,.0805f,2.40f)*K;
        var st=root.gameObject.AddComponent<BraxObozTrainingStation>();
        st.label="SKOKI NA SKRZYNIE — 30 / 45 / 60 cm";
        st.footprint=new Vector2(9f,3f)*K;
        st.trasaSkrzyn=new Vector3[6];
        st.stanowiska=new Vector3[3];
        for(int i=0;i<3;i++)
        {
            int cm=30+i*15;
            float h=cm*.01f;
            var box=new GameObject("BRAXHORN · "+cm+" cm");
            box.transform.SetParent(root,false);
            Vector3 at=Vector3.right*((i-1)*3.2f);
            box.transform.localPosition=at*K;
            box.transform.localScale=Vector3.one*K;
            box.AddComponent<MeshFilter>().sharedMesh=BraxObozStableMesh.Save(new BraxObozSkrzynie().Build(cm));
            box.AddComponent<MeshRenderer>().sharedMaterials=new[]{rubber,cover,markings,steel};
            var collider=box.AddComponent<BoxCollider>();
            collider.size=new Vector3(HalfWidth*2,h,HalfDepth*2);
            collider.center=Vector3.up*(h*.5f);
            st.trasaSkrzyn[2*i]=at+Vector3.up*h;
            st.trasaSkrzyn[2*i+1]=at+Vector3.forward*1.12f;
            st.stanowiska[i]=box.transform.position;
        }
    }
}
