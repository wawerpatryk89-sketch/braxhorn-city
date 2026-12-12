using System.Collections.Generic;
using UnityEngine;

public abstract class BraxObozProfilSprzetu
{
    protected readonly List<Vector3> vertices=new List<Vector3>();
    protected readonly List<Vector2> uv=new List<Vector2>();
    protected readonly List<int>[] indices={new List<int>(),new List<int>(),new List<int>(),new List<int>()};

    protected void Ring(int part,int first,int count)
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
    protected void Turn(int part,Vector3 origin,Vector3 axis,int sides,params float[] profile)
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
    protected void Shaft(int part,Vector3 a,Vector3 b,float radius,int sides=14)
    {
        float h=(b-a).magnitude,edge=Mathf.Min(.003f,radius*.15f,h*.22f);
        Turn(part,a,(b-a).normalized,sides,0,0,radius-edge,0,radius,edge,radius,h-edge,radius-edge,h,0,h);
    }
}
