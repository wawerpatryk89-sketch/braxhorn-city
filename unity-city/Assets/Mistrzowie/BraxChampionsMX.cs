using UnityEngine;

// 24 fps. Frames 0..61 helmet, 61..84 the rider gets up on the footrests.
[DefaultExecutionOrder(5350)]
public sealed class BraxChampionsMX : MonoBehaviour
{
    public BraxChampionsKlad maszyna;
    public Transform[] kosci;
    public Vector3[] pozycje;
    public Quaternion[] obroty;
    public int[] grupa;
    public int glowa, kask;
    public SkinnedMeshRenderer siatka;
    float klatka, wychylenie, kierunek;
    int faza;
    void Awake()
    {
        faza=maszyna.numerParku%4;
        Ustaw(0);
    }
    void LateUpdate()
    {
        if(!maszyna || !maszyna.tylkoRywal) return;
        float cel=maszyna.Rywal ? 61f : 0f;
        klatka=Mathf.MoveTowards(klatka,cel,Time.deltaTime*24f);
        if(!siatka.isVisible && klatka==cel && Time.frameCount%5!=faza)return;
        float stan=klatka>=61 ? maszyna.Wyprost : 0;
        Ustaw(klatka+23*stan);
    }
    void Ustaw(float t)
    {
        int i=Mathf.FloorToInt(t), n=kosci.Length, a=i*n, b=Mathf.Min(84,i+1)*n;
        float u=t-i;
        var q=maszyna;
        Vector3 Lok(Transform target)=>transform.InverseTransformPoint(target.position);
        Vector3 sad=Lok(q.siodlo)-new Vector3(0,.835f,-.145f);
        Vector3 lh=Lok(q.chwytL)-new Vector3(-.332f,1.064f,.279f)-sad;
        Vector3 rh=Lok(q.chwytP)-new Vector3(.332f,1.064f,.279f)-sad;
        Vector3 lf=Lok(q.podestL)-new Vector3(-.336f,.329f,.013f)-sad;
        Vector3 rf=Lok(q.podestP)-new Vector3(.336f,.329f,.013f)-sad;
        float chwyt=Mathf.SmoothStep(0,1,Mathf.InverseLerp(47,61,t));
        float zegar=Time.time+faza*2.1f;
        float c=Mathf.Clamp((lh.z-rh.z)*2,-1,1);
        wychylenie=Mathf.Lerp(wychylenie,chwyt*c,1-Mathf.Exp(-9*Time.deltaTime));
        kierunek=Mathf.Lerp(kierunek, t<1 ? Mathf.Sin(zegar*1.24f)*13f : chwyt*c*18f,1-Mathf.Exp(-6*Time.deltaTime));
        var oddech=new Vector3(wychylenie*.057f,.006f*Mathf.Sin(zegar*2.3f),0);
        for(int j=0;j<n;j++)
        {
            Vector3 p=Vector3.Lerp(pozycje[a+j],pozycje[b+j],u)+sad;
            Quaternion rot=Quaternion.Slerp(obroty[a+j],obroty[b+j],u);
            int l=grupa[j];
            switch(Mathf.Abs(l))
            {
                case 1:p+=(l<0?lh:rh)*chwyt;break;
                case 2:p+=((l<0?lh:rh)*chwyt+oddech)*.5f;break;
                case 3:p+=l<0?lf:rf;break;
                case 4:p+=(l<0?lf:rf)*.5f;break;
                case 5:break;
                default:p+=oddech;break;
            }
            if(j==glowa || j==kask && t>=46) rot=Quaternion.Euler(0,kierunek,-wychylenie*6)*rot;
            kosci[j].SetLocalPositionAndRotation(p,rot);
        }
    }
}
