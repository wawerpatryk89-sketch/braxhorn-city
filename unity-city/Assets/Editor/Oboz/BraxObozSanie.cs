using System.Collections.Generic;
using UnityEngine;

// Full-size push sled. Origin at ground directly beneath the two grips.
// Circular lathe sections and bent, chamfered steel runners share one mesh.
public sealed class BraxObozSanie
{
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int>[] indices={new List<int>(),new List<int>(),new List<int>(),new List<int>()};

    void Ring(int part,int first,int count)
    {
        int stride=count+1;
        for(int i=first;i<first+count;i++)
        {
            var t=indices[part];
            if((vertices[i]-vertices[i+1]).sqrMagnitude>1e-12f)
            {t.Add(i);t.Add(i+1);t.Add(i+stride);}
            if((vertices[i+stride]-vertices[i+1+stride]).sqrMagnitude>1e-12f)
            {t.Add(i+1);t.Add(i+1+stride);t.Add(i+stride);}
        }
    }
    // Alternating radius and distance along axis. Closed return profiles
    // preserve the central holes in all bumper plates.
    void Turn(int part,Vector3 origin,Vector3 axis,int sides,params float[] profile)
    {
        var x=Vector3.Cross(axis,Mathf.Abs(axis.y)<.8f?Vector3.up:Vector3.forward).normalized;
        var y=Vector3.Cross(axis,x);
        float v=0;
        for(int j=0;j<profile.Length;j+=2)
        {
            int start=vertices.Count;
            if(j>0)v+=Mathf.Abs(profile[j]-profile[j-2])+Mathf.Abs(profile[j+1]-profile[j-1]);
            for(int i=0;i<=sides;i++)
            {
                float angle=2f*Mathf.PI*i/sides;
                var ray=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                vertices.Add(origin+axis*profile[j+1]+ray*profile[j]);
                uv.Add(new Vector2((float)i/sides,v*2));
            }
            if(j>0)Ring(part,start-sides-1,sides);
        }
    }
    void Shaft(int part,Vector3 a,Vector3 b,float radius,int sides=14)
    {
        float h=(b-a).magnitude,edge=Mathf.Min(.003f,radius*.15f,h*.22f);
        Turn(part,a,(b-a).normalized,sides,0,0,radius-edge,0,radius,edge,radius,h-edge,radius-edge,h,0,h);
    }
    void Rail(float x)
    {
        float[] z={-.22f,-.19f,-.147f,-.09f,.93f,.987f,1.03f,1.06f};
        float[] y={.101f,.066f,.040f,.033f,.033f,.040f,.066f,.101f};
        float[] edge={-.053f,-.033f,.053f,-.033f,.060f,-.026f,.060f,.026f,
                      .053f,.033f,-.053f,.033f,-.060f,.026f,-.060f,-.026f};
        for(int j=0;j<z.Length;j++)
        {
            int start=vertices.Count;
            for(int i=0;i<=8;i++)
            {
                int k=i%8*2;
                vertices.Add(new Vector3(x+edge[k],y[j]+edge[k+1],z[j]));
                uv.Add(new Vector2(i*.08f,z[j]));
            }
            if(j>0)Ring(0,start-9,8);
            if(j==0||j==z.Length-1)
            for(int i=1;i<7;i++)
            {
                indices[0].Add(start);
                indices[0].Add(start+i+(j==0?1:0));
                indices[0].Add(start+i+(j==0?0:1));
            }
        }
    }
    public Mesh Build()
    {
        foreach(float sign in new[]{-1f,1f})
        {
            float x=.24f*sign;
            Rail(x);
            Vector3 post=Vector3.right*x;
            Shaft(0,post+Vector3.up*.066f,post+Vector3.up*1.26f,.020f);
            Shaft(1,post+Vector3.up*.066f,post+Vector3.up*.185f,.035f);
            // Knurled end zones sit clear of the palms and have a separate
            // anodized collar at each end of the black rubber sleeve.
            Shaft(2,post+Vector3.up*.95f,post+Vector3.up*1.25f,.022f,20);
            foreach(float y in new[]{.961f,.973f,.985f,1.211f,1.223f,1.235f})
                Turn(2,post,Vector3.up,16,.0215f,y,.023f,y+.002f,.023f,y+.006f,.0215f,y+.008f);
            foreach(float y in new[]{.94f,1.25f})
                Shaft(3,post+Vector3.up*y,post+Vector3.up*(y+.010f),.0235f);
            Shaft(1,post+new Vector3(0,.08f,.235f),post+Vector3.up*.29f,.017f);
            foreach(float z in new[]{-.055f,.90f})
                Shaft(1,post+new Vector3(0,.066f,z),post+new Vector3(0,.075f,z),.013f,6);
        }
        foreach(float z in new[]{.13f,.43f,.73f})
            Shaft(0,new Vector3(-.27f,.1f,z),new Vector3(.27f,.1f,z),.034f);
        // Radiused plate deck, supported on both sides of the central beam.
        foreach(float sign in new[]{-1f,1f})
        {
            var mount=Vector3.right*(sign*.128f);
            Shaft(0,mount+Vector3.forward*.13f+Vector3.up*.108f,mount+Vector3.forward*.73f+Vector3.up*.108f,.026f);
        }
        Vector3 centre=Vector3.forward*.43f;
        Shaft(0,centre+Vector3.up*.134f,centre+Vector3.up*.163f,.195f,32);
        Shaft(1,centre+Vector3.up*.163f,centre+Vector3.up*.62f,.024f);
        Turn(0,centre,Vector3.up,20,.022f,.609f,.026f,.609f,.026f,.620f,.022f,.623f,0,.623f);
        for(int i=0;i<4;i++)
        {
            var p=centre+Vector3.up*(.163f+i*.056f);
            Turn(i==2?3:2,p,Vector3.up,36,.025f,0,.204f,0,.216f,.006f,.222f,.012f,.222f,.044f,
                .216f,.050f,.204f,.056f,.188f,.056f,.18f,.051f,.054f,.051f,.05f,.056f,.025f,.056f,.025f,0);
            Turn(1,p,Vector3.up,24,.0246f,0,.0246f,.056f,.029f,.0568f,.032f,.056f,.032f,.054f,.025f,.054f);
        }
        var mesh=new Mesh{name="BRAXHORN · sanie treningowe"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=indices.Length;
        for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        return mesh;
    }

    public static void Place(Transform parent,Material steel,Material chrome,Material rubber,Material accent)
    {
        var mesh=BraxObozStableMesh.Save(new BraxObozSanie().Build());
        foreach(float x in new[]{-2.5f,2.5f})
        {
            var sled=new GameObject(x<0?"Sanie · tor lewy":"Sanie · tor prawy");
            sled.transform.SetParent(parent,false);
            sled.transform.localPosition=new Vector3(x,.0805f,-8f)*BraxObozZawodnik.K;
            sled.transform.localScale=Vector3.one*BraxObozZawodnik.K;
            sled.AddComponent<MeshFilter>().sharedMesh=mesh;
            sled.AddComponent<MeshRenderer>().sharedMaterials=new[]{steel,chrome,rubber,accent};
            var lower=sled.AddComponent<BoxCollider>();
            lower.center=new Vector3(0,.19f,.42f);lower.size=new Vector3(.60f,.38f,1.28f);
            foreach(float sign in new[]{-1f,1f})
            {
                var post=sled.AddComponent<CapsuleCollider>();
                post.center=new Vector3(sign*.24f,.66f,0);post.radius=.034f;post.height=1.20f;
            }
        }
    }
}
