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
    public AnimationClip meldunek;
    float elapsed;

    // GLB patrolu maszeruje ku +Z. Obrót o 180° z importera jest właściwy
    // dla osób przy biurku i na wieży, ale nie dla kroku za LookRotation.
    public void UstawPatrol()
    {
        if(!actor || route==null || route.Length<2)return;
        actor.localRotation=Quaternion.identity;
        var d=route[next]-transform.position;
        d.y=0;
        if(d.sqrMagnitude>.0001f)transform.rotation=Quaternion.LookRotation(d);
    }

    void Start()
    {
        if(tower)tower.Montuj();
        else UstawPatrol();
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
        if(dt<=0 || (user && user.Wstrzymany))return;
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
        if(!actor || !clip || clip.length<=0)return;
        if(meldunek && speech && speech.glos && speech.glos.isPlaying && speech.glos.clip)
        {
            float t=Mathf.Clamp01(speech.glos.time/speech.glos.clip.length);
            meldunek.SampleAnimation(actor.gameObject,t*meldunek.length);
            return;
        }
        if(route!=null && route.Length>1)
        {
            Vector3 d=route[next]-transform.position;
            if(d.sqrMagnitude<.000001f)
            {
                next=(next+1)%route.Length;
                d=route[next]-transform.position;
            }
            d.y=0;
            if(d.sqrMagnitude<.000001f)return;
            var target=Quaternion.LookRotation(d);
            // Skręt w miejscu. Nie przesuwaj nóg, dopóki ciało obraca się.
            transform.rotation=Quaternion.RotateTowards(transform.rotation,target,190f*dt);
            if(Quaternion.Angle(target,transform.rotation)>.5f)return;
            float speed=1.38f*transform.lossyScale.x;
            Vector3 before=transform.position;
            transform.position=Vector3.MoveTowards(before,route[next],speed*dt);
            dt=Vector3.Distance(before,transform.position)/Mathf.Max(speed,.001f);
        }
        elapsed=Mathf.Repeat(elapsed+dt,clip.length);
        clip.SampleAnimation(actor.gameObject,elapsed);
    }
}
