using UnityEngine;

// Przewodnikiem po obozie może być kamera filmu, odległa od gracza.
[DefaultExecutionOrder(1100)]
public sealed class BraxObozLocalLight : MonoBehaviour
{
    public Light source;
    public BraxGymPlayer player;
    public float range=22*1.294f;
    public Renderer klosz;
    public bool zmierzch;
    public float mocNominalna;
    [System.NonSerialized] public BraxObozPoraDnia zegar;
    [System.NonSerialized] public bool sterowanieFilmu;
    float emisja=-1f;
    static readonly int Kolor=Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock blok;

    void LateUpdate()
    {
        if(!source||!player)return;
        float moc=zmierzch&&zegar?zegar.MocLatarni:1f;
        // Widoczny dyfuzor nie gaśnie na granicy zasięgu światła lokalnego.
        if(klosz&&!Mathf.Approximately(emisja,moc))
        {
            if(blok==null)blok=new MaterialPropertyBlock();
            klosz.GetPropertyBlock(blok,2);
            blok.SetColor(Kolor,new Color(1f,.78f,.51f)*(1.45f*moc));
            klosz.SetPropertyBlock(blok,2);
            emisja=moc;
        }
        // Nie nadpisuj w tej samej klatce światła pobudki ani wygaszenia przed snem.
        if(sterowanieFilmu)return;
        if(moc<=0f){if(source.enabled)source.enabled=false;return;}
        var p=transform.position;
        float d2=(player.transform.position-p).sqrMagnitude;
        if(player.view&&player.view.isActiveAndEnabled)
            d2=Mathf.Min(d2,(player.view.transform.position-p).sqrMagnitude);
        bool blisko=d2<range*range;
        // Tylko nowe oprawy sterują natężeniem. Pobudka i ognisko mają własną reżyserię.
        if(blisko&&mocNominalna>0f)
        {
            float t=Mathf.InverseLerp(range,range-5f*BraxObozSceneInfo.WorldScale,Mathf.Sqrt(d2));
            float cel=mocNominalna*moc*Mathf.SmoothStep(0f,1f,t);
            if(!Mathf.Approximately(cel,source.intensity))source.intensity=cel;
        }
        if(source.enabled!=blisko)source.enabled=blisko;
    }
}
