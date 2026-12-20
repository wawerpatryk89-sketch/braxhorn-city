using UnityEngine;
using System;

public sealed partial class BraxMmaAcademy
{
    // Wierzchy gumowych stopni w modelu Z70 i poziom maty w świetle drzwi.
    static float Tread(int i)
    {
        if(i<0)return .008f;
        if(i<4)return .006f+.122f*(i+1);
        return i==4?.61f:.621f;
    }
    static float Ease(float v)
    {
        v=Mathf.Clamp01(v);return v*v*(3-2*v);
    }
    static float StairsWeight(Vector3 pos)
    {
        return Ease((pos.z-7.95f)/.54f)*Ease((12.13f-pos.z)/.552f)*Ease((.79f-Mathf.Abs(pos.x))/.32f);
    }
    // Pełny cykl A55 na dwa stopnie. Ustawienie w osi schodów niezależne od liczby klatek.
    static float StairPhase(float z,bool down)
    {
        float x=(z-9.398f)*(down?-1:1)/.68f;
        return x-(float)Math.Floor(x);
    }
    static Vector3 Ankle(BraxMmaActor a,bool left,bool down,float ankleY)
    {
        var pos=a.node.localPosition;
        float t=(pos.z-9.398f)/.34f;
        int parity=left?1:0;
        int n=2*(int)Math.Floor((t-parity)/2)+parity;
        float k=Mathf.Clamp01((t-n-.48f)/1.04f);
        float slide=Ease((k-.155f)/.725f);
        float low=Tread(n),high=Tread(n+2);
        // Palce mijają krawędź wyższego stopnia przed położeniem pięty.
        float lift=Ease(Mathf.Min(k,1-k)*3.6f);
        float y=low+(high-low)*Ease(k*1.55f)+lift*.095f;
        float sign=down?-1:1;
        var foot=new Vector3(pos.x-sign*(left?.116f:-.116f),y+ankleY+.003f,9.398f+.34f*(n+2*slide)-sign*.078f);
        return Quaternion.Inverse(a.node.localRotation)*(foot-pos);
    }
    static float Lower(Transform[] b,int thigh,int knee,int foot,Vector3 target)
    {
        var h=b[thigh].localPosition;var k=b[knee].localPosition;
        float length=(h-k).magnitude+(k-b[foot].localPosition).magnitude-.011f;
        return Mathf.Max(0,h.y-target.y-Mathf.Sqrt(Mathf.Max(.01f,length*length-D(h,target))));
    }
    // Dwa odcinki o długościach z właściwego szkieletu. Obrót kości zachowuje skręt z FBX.
    static void Support(BraxMmaActor a,int thigh,int knee,int foot,int toe,Vector3 target,float weight)
    {
        var bones=a.bones;
        var h=bones[thigh].localPosition;var k=bones[knee].localPosition;var f=bones[foot].localPosition;
        var first=k-h;var second=f-k;
        var reach=Vector3.Lerp(f,target,weight)-h;
        var axis=reach.normalized;float d=Mathf.Min(first.magnitude+second.magnitude-.0001f,reach.magnitude);
        float along=(first.sqrMagnitude-second.sqrMagnitude+d*d)/(2*Mathf.Max(.01f,d));
        float height=Mathf.Sqrt(Mathf.Max(0,first.sqrMagnitude-along*along));
        var pole=new Vector3(thigh==9?.13f:-.13f,0,-1);
        Vector3 bend=(pole-axis*Vector3.Dot(pole,axis)).normalized;
        var raw=first-axis*Vector3.Dot(first,axis);
        if(raw.sqrMagnitude>.000001f)
            bend=Vector3.Lerp(raw.normalized,bend,weight*.84f).normalized;
        Vector3 nextK=h+axis*along+bend*height;
        Vector3 nextF=h+axis*d;
        bones[thigh].localRotation=Quaternion.FromToRotation(first,nextK-h)*bones[thigh].localRotation;
        bones[knee].localRotation=Quaternion.FromToRotation(second,nextF-nextK)*bones[knee].localRotation;
        bones[knee].localPosition=nextK;bones[foot].localPosition=nextF;
        var basePose=a.clips[1];
        var sole=Quaternion.Inverse(basePose.rot[foot])*(basePose.pos[toe]-basePose.pos[foot]);
        var rot=Quaternion.Slerp(bones[foot].localRotation,Quaternion.identity,weight);
        bones[foot].localRotation=rot;
        bones[toe].localPosition=nextF+rot*sole;
        bones[toe].localRotation=Quaternion.Slerp(bones[toe].localRotation,Quaternion.identity,weight);
    }
    static void Plant(BraxMmaActor a,bool down,float w)
    {
        if(w<.0001f)return;
        var b=a.bones;
        float ankle=a.clips[1].pos[12].y;
        Vector3 l=Ankle(a,true,down,ankle),r=Ankle(a,false,down,ankle);
        float lower=Mathf.Max(Lower(b,9,6,3,l),Lower(b,18,15,12,r));
        var shift=Vector3.up*(Mathf.Max(.066f,lower)*w);
        for(int j=0;j<b.Length;j++)b[j].localPosition-=shift;
        Support(a,9,6,3,8,l,w);Support(a,18,15,12,17,r,w);
        if(w<1&&Mathf.Abs(a.node.localPosition.x)<.3f)
        {
            float ground=a.node.localPosition.z<9?.008f:.621f;
            float gap=ground+.004f-a.node.localPosition.y-
                Mathf.Min(Sole(b[3],ankle),Sole(b[12],ankle));
            var offset=Vector3.up*(Mathf.Clamp(gap,-.08f,.08f)*Ease(w*7)*Ease((1-w)*7));
            for(int j=0;j<b.Length;j++)b[j].localPosition+=offset;
        }
    }
    static float Sole(Transform foot,float ankle)
    {
        Vector3 toe=foot.localRotation*new Vector3(0,-ankle,-.183f);
        Vector3 heel=foot.localRotation*new Vector3(0,-ankle,.046f);
        return foot.localPosition.y+Mathf.Min(toe.y,heel.y);
    }
}
