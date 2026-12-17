using UnityEngine;
using System;
using System.Collections.Generic;

// Jeden dynamiczny Mesh, jeden wspólny materiał, zmiana indeksów tylko co sekundę.
// Płaszczyzna tablicy XY. Obserwator stoi po stronie dodatniego Z.
[DisallowMultipleComponent]
public sealed class BoksRoundTimer : MonoBehaviour
{
    public Material lightMaterial;
    [Range(1,5999)] public int fight=180;
    [Range(0,5999)] public int rest=60;
    [Min(0)] public int rounds=0; // 0 = do ręcznego zatrzymania
    public int Round {get; private set;}
    public bool Resting {get; private set;}
    public bool Running {get; private set;}
    public bool Finished {get; private set;}
    public int Seconds {get{return Mathf.CeilToInt(left);}}
    public event Action<int,bool> PhaseChanged;
    public event Action Completed;
    float left;
    Mesh display;
    int previous=-1;
    readonly List<int> triangles=new List<int>(180);
    static readonly int[] bits={63,6,91,79,102,109,125,7,127,111};
    public bool Configure(int trainSeconds,int breakSeconds,int count)
    {
        if(trainSeconds<1 || trainSeconds>5999 || breakSeconds<0 || breakSeconds>5999 || count<0)return false;
        fight=trainSeconds;rest=breakSeconds;rounds=count;ResetClock();return true;
    }
    void Start()
    {
        if(!lightMaterial){Debug.LogError("BOKS1. Brak M_light",this);enabled=false;return;}
        var go=new GameObject("BOKS1 MM-SS");go.layer=gameObject.layer;
        go.transform.SetParent(transform,false);
        display=new Mesh {name="BOKS1 LED"};
        display.MarkDynamic();
        var verts=new Vector3[120];
        for(int d=0;d<4;d++)
        {
            float x=(1.5f-d)*.715f+(d<2?.095f:-.095f);
            int j=7*d;
            Segment(verts,j,x,.402f,.39f,.074f);
            Segment(verts,j+1,x-.24f,.20f,.074f,.32f);
            Segment(verts,j+2,x-.24f,-.20f,.074f,.32f);
            Segment(verts,j+3,x,-.402f,.39f,.074f);
            Segment(verts,j+4,x+.24f,-.20f,.074f,.32f);
            Segment(verts,j+5,x+.24f,.20f,.074f,.32f);
            Segment(verts,j+6,x,0,.39f,.074f);
        }
        Segment(verts,28,0,.138f,.088f,.088f);
        Segment(verts,29,0,-.138f,.088f,.088f);
        display.vertices=verts;
        var uv=new Vector2[verts.Length];
        var normals=new Vector3[verts.Length];
        for(int i=0;i<uv.Length;i++){uv[i]=new Vector2(.5f,.5f);normals[i]=Vector3.forward;}
        display.uv=uv;display.normals=normals;
        display.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh=display;
        go.AddComponent<MeshRenderer>().sharedMaterial=lightMaterial;
        if(Round==0)ResetClock();else Draw();
    }
    static void Segment(Vector3[] v,int index,float x,float y,float w,float h)
    {
        int j=index*4;w*=.5f;h*=.5f;
        v[j]=new Vector3(x-w,y-h,.009f);v[j+1]=new Vector3(x+w,y-h,.009f);
        v[j+2]=new Vector3(x+w,y+h,.009f);v[j+3]=new Vector3(x-w,y+h,.009f);
    }
    void OnDestroy(){if(display)Destroy(display);}
    void OnDisable(){Pause();}
    void Light(int i)
    {
        int j=4*i;
        triangles.Add(j);triangles.Add(j+1);triangles.Add(j+2);
        triangles.Add(j);triangles.Add(j+2);triangles.Add(j+3);
    }
    void Draw()
    {
        int s=Seconds;
        if(!display || previous==s)return;
        previous=s;triangles.Clear();
        for(int d=0;d<4;d++)
        {
            int digit=d==0?s/600:d==1?s/60%10:d==2?s%60/10:s%10;
            for(int i=0;i<7;i++) if((bits[digit]&(1<<i))!=0)Light(d*7+i);
        }
        Light(28);Light(29);
        display.SetTriangles(triangles,0,false);
    }
    public void StartClock(){if(Finished||Round==0)ResetClock();Running=true;}
    public void Pause(){Running=false;}
    public void Toggle(){if(Running)Pause();else StartClock();}
    public void ResetClock()
    {
        fight=Mathf.Clamp(fight,1,5999);rest=Mathf.Clamp(rest,0,5999);
        Running=Resting=Finished=false;Round=1;left=fight;Draw();
    }
    void Update(){if(Running)Advance(Time.deltaTime);}
    internal void Advance(float dt)
    {
        if(!Running)return;
        left-=dt;
        while(left<=0 && Running)
        {
            if(!Resting && rounds>0 && Round>=rounds)
            {
                left=0;Running=false;Finished=true;
                if(Completed!=null)Completed();break;
            }
            if(!Resting && rest>0){Resting=true;left+=Mathf.Clamp(rest,1,5999);}
            else{Resting=false;Round++;left+=Mathf.Clamp(fight,1,5999);}
            if(PhaseChanged!=null)PhaseChanged(Round,Resting);
        }
        Draw();
    }
}
