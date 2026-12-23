using UnityEngine;

// Presentation of the camp's organised day. Progression belongs to BraxObozPlan;
// lighting never advances tasks, meals or matches by elapsed wall-clock time.
public sealed class BraxObozPoraDnia : MonoBehaviour
{
    public float Godzina { get; private set; } = 5f;
    public float MocLatarni { get; private set; } = 1f;
    public string Zegar=>Mathf.FloorToInt(Godzina).ToString("00")+":"+
        Mathf.FloorToInt((Godzina-Mathf.Floor(Godzina))*60f).ToString("00");
    static readonly int Zmierzch=Shader.PropertyToID("_ObozZmierzch"),Wnetrza=Shader.PropertyToID("_ObozWnetrza");
    Light slonce;
    BraxChampionsOgniskoMigotanie blaskOgniska;
    float mocOgniska;
    Quaternion obrot;
    float jasnosc,ambient,odbicia,cel=5f,szybkosc;
    Color mgla;
    Material niebo,oryginalneNiebo;
    float ekspozycja=1f;
    bool gotowe;
    BraxGymPlayer gracz;
    BraxObozProgress zapis;
    public void Przygotuj(BraxGymPlayer player)
    {
        if(gotowe)return;
        gracz=player;slonce=RenderSettings.sun;
        var oboz=GetComponentInParent<BraxObozSceneInfo>();
        if(oboz)
        {
            blaskOgniska=oboz.GetComponentInChildren<BraxChampionsOgniskoMigotanie>(true);
            foreach(var lampa in oboz.GetComponentsInChildren<BraxObozLocalLight>(true))
            {
                if(!lampa.player)lampa.player=player;
                if(lampa.zmierzch)lampa.zegar=this;
            }
        }
        if(blaskOgniska)mocOgniska=blaskOgniska.moc;
        if(slonce){obrot=slonce.transform.rotation;jasnosc=slonce.intensity;}
        ambient=RenderSettings.ambientIntensity;odbicia=RenderSettings.reflectionIntensity;mgla=RenderSettings.fogColor;
        oryginalneNiebo=RenderSettings.skybox;
        if(oryginalneNiebo)
        {
            niebo=new Material(oryginalneNiebo){name="Obóz · pory dnia (runtime)"};
            if(niebo.HasProperty("_Exposure"))ekspozycja=niebo.GetFloat("_Exposure");
            // Tylko obraz nieba: światło otoczenia zostaje policzone z pełnej panoramy.
            if(niebo.HasProperty("_Miekko"))niebo.SetFloat("_Miekko",1f);
            RenderSettings.skybox=niebo;
        }
        zapis=GetComponentInParent<BraxObozProgress>();gotowe=true;
    }
    public void Ustaw(float godzina,float przejscie=4f)
    {
        float nowy=Mathf.Clamp(godzina,0f,23.99f);
        if(przejscie>0f&&Mathf.Approximately(cel,nowy))return;
        cel=nowy;
        szybkosc=przejscie<=0f?0f:Mathf.Abs(cel-Godzina)/przejscie;
        if(przejscie<=0f){Godzina=cel;Pokaz();}
        if(zapis)zapis.SetTime(cel*60f);
    }
    void Update()
    {
        if(!gotowe||gracz&&gracz.Paused||BraxEkranStartowy.Czeka)return;
        Godzina=Mathf.MoveTowards(Godzina,cel,szybkosc*Time.deltaTime);Pokaz();
    }
    void Pokaz()
    {
        if(!gotowe)return;
        float dzien=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.5f,7f,Godzina))*
            (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(18f,20.5f,Godzina)));
        MocLatarni=1f-dzien;
        // Wypalone światło lamp nowego wyglądu: na dworze od zmierzchu, we wnętrzach gaśnie na czas snu (22:30–4:30).
        Shader.SetGlobalFloat(Zmierzch,MocLatarni);
        float sen=Mathf.Max(Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(22f,22.6f,Godzina)),1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.3f,4.8f,Godzina)));
        Shader.SetGlobalFloat(Wnetrza,Mathf.Lerp(1f,.12f,sen));
        // The flame is visible all day. Only its nearby point light fades
        // in at dusk and sleeps at full daylight, like the beach light.
        if(blaskOgniska)
        {
            blaskOgniska.moc=mocOgniska*(1f-dzien);
            bool wieczor=dzien<.999f;
            if(blaskOgniska.gameObject.activeSelf!=wieczor)blaskOgniska.gameObject.SetActive(wieczor);
        }
        // Świt zachowuje swój przebieg. Jasność w południe pozostaje bez zmian.
        float swit=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.5f,5f,Godzina))*
                   (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5f,7f,Godzina)));
        float niebosklon=Mathf.Lerp(.035f,1f,dzien)+.30f*swit;
        if(slonce)
        {
            slonce.intensity=jasnosc*(Mathf.Lerp(.035f,1f,dzien)+.26f*swit);
            var e=obrot.eulerAngles;
            slonce.transform.rotation=Quaternion.Euler(Mathf.Lerp(8f,38f,dzien),e.y+(Godzina-13f)*8f,e.z);
        }
        float wypelnienie=Mathf.Lerp(.16f,1f,dzien)+.47f*swit;
        // Delikatne światło zastane pozwala odczytać twarze pomiędzy latarniami.
        RenderSettings.ambientIntensity=ambient*Mathf.Max(wypelnienie,.36f);
        RenderSettings.reflectionIntensity=odbicia*Mathf.Lerp(.32f,1f,dzien);
        RenderSettings.fogColor=Color.Lerp(new Color(.025f,.035f,.07f),mgla,dzien);
        if(niebo&&niebo.HasProperty("_Exposure"))niebo.SetFloat("_Exposure",ekspozycja*niebosklon);
    }
    void OnDestroy()
    {
        if(!gotowe)return;
        if(slonce){slonce.intensity=jasnosc;slonce.transform.rotation=obrot;}
        RenderSettings.ambientIntensity=ambient;RenderSettings.reflectionIntensity=odbicia;RenderSettings.fogColor=mgla;
        if(RenderSettings.skybox==niebo)RenderSettings.skybox=oryginalneNiebo;
        if(niebo)Destroy(niebo);
    }
}
