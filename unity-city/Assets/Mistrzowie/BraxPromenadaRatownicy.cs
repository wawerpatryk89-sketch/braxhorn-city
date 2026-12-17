using UnityEngine;
using Braxhorn.Ratownictwo;

public sealed class BraxPromenadaRatownicy : MonoBehaviour
{
    [System.Serializable] public class Leaf
    {
        public Transform node;
        public Vector3 closed,open;
    }
    public Leaf[] leaves;
    public Transform actor;
    public AnimationClip clip;
    public Vector3[] route;
    public BraxStanowisko tower;
    public BraxMowa speech;
    int next=1;
    float elapsed,nextVoice;
    bool nearby;
    void Start()
    {
        if(tower)tower.Montuj();
        if(actor)
        {
            foreach(var a in actor.GetComponentsInChildren<Animator>(true))a.enabled=false;
            foreach(var a in actor.GetComponentsInChildren<Animation>(true))a.enabled=false;
        }
    }
    void Update()
    {
        var user=BraxChampionsGry.Gracz;
        float dt=Time.deltaTime;
        if(leaves!=null && leaves.Length>0)
        {
            var p=user?transform.InverseTransformPoint(user.transform.position):Vector3.one*9999;
            for(int i=0;i<leaves.Length;i+=2)
            {
                var c=.5f*(leaves[i].closed+leaves[i+1].closed);
                bool near=Mathf.Abs(p.z-c.z)<2.15f && Mathf.Abs(p.x-c.x)<1.82f && Mathf.Abs(p.y-c.y)<2.45f;
                for(int j=i;j<i+2;j++)
                {
                    var d=leaves[j];
                    d.node.position=Vector3.MoveTowards(d.node.position,transform.TransformPoint(near?d.open:d.closed),2.1f*transform.lossyScale.x*dt);
                }
            }
        }
        if(!actor)return;
        if(clip && clip.length>0)
        {
            elapsed=Mathf.Repeat(elapsed+dt,clip.length);
            clip.SampleAnimation(actor.gameObject,elapsed);
        }
        if(route!=null && route.Length>1)
        {
            var v=route[next]-transform.position;
            if(v.sqrMagnitude<.0025f) next=(next+1)%route.Length;
            else
            {
                var f=v; f.y=0;
                if(f.sqrMagnitude>.0001f)
                {
                    var target=Quaternion.LookRotation(f);
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,target,190f*dt);
                    if(Quaternion.Angle(target,transform.rotation)<40f)
                        transform.position=Vector3.MoveTowards(transform.position,route[next],1.38f*transform.lossyScale.x*dt);
                }
            }
        }
        if(user && speech)
        {
            float range=tower?6.5f:3.2f;
            float distance=Vector3.Distance(user.transform.position,actor.position)/transform.lossyScale.x;
            if(!nearby && distance<range && Time.time>=nextVoice && Time.time>=nextLine)
            {
                speech.Mow(); nextVoice=Time.time+45;
                nextLine=Time.time+speech.kwestia.length+1.5f;
                nearby=true;
            }
            if(distance>range+1.5f)nearby=false;
        }
        else nearby=false;
    }
    static float nextLine;
}
