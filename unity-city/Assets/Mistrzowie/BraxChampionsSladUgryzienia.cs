using UnityEngine;

// The same bones, clips, shell UVs and clothing are used throughout the encounter.
public sealed class BraxChampionsSladUgryzienia : MonoBehaviour
{
    public SkinnedMeshRenderer skora;
    public Mesh przekroj;
    public Material[] materialy;
    public Transform biodra, kregoslup;
    BraxGymPlayer gracz;
    Mesh oryginal;
    Material[] zwykle;
    Material dolPoUgryzieniu;
    MaterialPropertyBlock blok;
    static readonly int Dryf = Shader.PropertyToID("_BraxBiteDrift");
    bool rozdzielony;
    float czas;
    Vector3 kierunek;

    void Start()
    {
        gracz=GetComponentInParent<BraxGymPlayer>();
        blok=new MaterialPropertyBlock();
    }
    void LateUpdate()
    {
        if(!gracz)return;
        if(!gracz.UwolnionyPrzezRekina) { if(rozdzielony) Przywroc(); return; }
        if(!rozdzielony)
        {
            oryginal=skora.sharedMesh;
            zwykle=skora.sharedMaterials;
            // Inherit the final live character appearance, including the world’s matte standard.
            if(!dolPoUgryzieniu)dolPoUgryzieniu=new Material(materialy[1]);
            dolPoUgryzieniu.CopyPropertiesFromMaterial(zwykle[0]);
            dolPoUgryzieniu.EnableKeyword("BRAX_BITE_DRIFT");
            materialy[0]=zwykle[0];
            materialy[1]=dolPoUgryzieniu;
            Vector3 os=Vector3.ProjectOnPlane(biodra.position-kregoslup.position,Vector3.up);
            kierunek=os.sqrMagnitude>.0001f ? os.normalized : -gracz.transform.forward;
            skora.sharedMesh=przekroj; skora.sharedMaterials=materialy;
            rozdzielony=true; czas=0;
        }
        if(gracz.Wstrzymany || czas>=1f)return;
        czas=Mathf.Min(1f,czas+Time.deltaTime);
        var przesuniecie=kierunek*(.32f*Mathf.SmoothStep(0,1,czas));
        foreach(int i in Dol)
        {
            skora.GetPropertyBlock(blok,i); blok.SetVector(Dryf,przesuniecie); skora.SetPropertyBlock(blok,i);
        }
    }
    static readonly int[] Dol={1,3};
    void Przywroc()
    {
        foreach(int i in Dol)skora.SetPropertyBlock(null,i);
        skora.sharedMesh=oryginal; skora.sharedMaterials=zwykle;
        rozdzielony=false;
    }
    void OnDestroy(){if(dolPoUgryzieniu)Destroy(dolPoUgryzieniu);}
    void OnDisable(){if(rozdzielony && skora)Przywroc();}
}
