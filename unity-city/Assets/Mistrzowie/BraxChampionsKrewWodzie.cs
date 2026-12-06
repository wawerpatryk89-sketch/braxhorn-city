using UnityEngine;
using UnityEngine.Rendering;

// One reusable batch of nine soft wisps, released from the point of contact.
public sealed class BraxChampionsKrewWodzie : MonoBehaviour
{
    public Material material;
    Mesh mesh;
    MeshRenderer widok;
    const int Ile = 9;
    readonly Vector3[] v = new Vector3[Ile*4];
    readonly Color32[] kolory = new Color32[Ile*4];
    float czas = 3f, skala;
    Vector3 slad;
    public void Pokaz(Vector3 punkt, Vector3 kierunek, float k)
    {
        if (!material) return;
        if (!mesh)
        {
            mesh = new Mesh { name = "Krew rozpraszająca się w wodzie" }; mesh.MarkDynamic();
            var uv = new Vector2[v.Length]; var t = new int[Ile*6];
            for (int i = 0; i < Ile; i++)
            {
                int j = i*4, z = i*6;
                uv[j]=Vector2.zero; uv[j+1]=Vector2.right; uv[j+2]=Vector2.one; uv[j+3]=Vector2.up;
                t[z]=j;t[z+1]=j+2;t[z+2]=j+1;t[z+3]=j;t[z+4]=j+3;t[z+5]=j+2;
            }
            mesh.vertices=v; mesh.uv=uv; mesh.triangles=t;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            widok=gameObject.AddComponent<MeshRenderer>(); widok.sharedMaterial=material;
            widok.shadowCastingMode=ShadowCastingMode.Off; widok.receiveShadows=false;
        }
        transform.SetPositionAndRotation(punkt, Quaternion.identity);
        skala=k; slad=kierunek.normalized; czas=0f; widok.enabled=true; Rysuj();
    }
    void LateUpdate()
    {
        if (!widok || !widok.enabled) return;
        czas+=Time.deltaTime;
        if (czas>=2.7f){widok.enabled=false;return;}
        Rysuj();
    }
    void Rysuj()
    {
        var cam=Camera.main;
        if (!cam) return;
        float u=czas/2.7f;
        for (int i=0;i<Ile;i++)
        {
            float a=i*2.39996f;
            var rozrzut=new Vector3(Mathf.Cos(a),.42f+Mathf.Sin(a*.7f)*.32f,Mathf.Sin(a));
            var s=skala*(rozrzut*(.022f*i+u*.38f) + Vector3.up*(u*u*.34f) - slad*(u*.31f));
            float r=skala*(.115f+.014f*(i%4)+u*(.30f+.016f*i));
            var h=cam.transform.right*r; var g=cam.transform.up*r*(.75f+.05f*(i%5));
            int j=i*4;v[j]=s-h-g;v[j+1]=s+h-g;v[j+2]=s+h+g;v[j+3]=s-h+g;
            var kolor=new Color32((byte)(118+5*(i%5)),12,24,(byte)(143*(1f-u)*(1f-u)));
            for(int q=0;q<4;q++)kolory[j+q]=kolor;
        }
        mesh.vertices=v;mesh.colors32=kolory; mesh.bounds=new Bounds(Vector3.zero,Vector3.one*3.7f*skala);
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
}
