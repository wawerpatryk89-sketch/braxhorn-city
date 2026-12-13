using UnityEngine;

// Added only to an existing authored guard. It owns an optional conversation,
// never movement, animation, the player's decisions or a replacement model.
public sealed class BraxObozOchroniarzRozmowa : MonoBehaviour,IBraxInterakcja
{
    public string id;
    public BraxGymPlayer gracz;
    public BraxObozTrener trener;
    const float K=BraxObozZawodnik.K;
    float przerwa;
    bool Poprawny=>id=="ochrona_56f0f236"||id=="ochrona_1c96d333";

    void OnEnable()=>BraxInterakcje.Dodaj(this);
    void OnDisable()=>BraxInterakcje.Usun(this);
    void Update()
    {if(gracz&&!gracz.Paused)przerwa=Mathf.Max(0f,przerwa-Time.deltaTime);}

    public string Kontekst(Vector3 p)
    {
        if(!enabled||!Poprawny||!gracz||!gracz.ready||gracz.Paused||gracz.ProwadzonyPrzezLige||
            !trener||!trener.rozmowy||trener.rozmowy.Trwa||przerwa>0f||BraxEkranStartowy.Czeka||
            BraxObozWalka.Trwa||BraxMinigra.Trwa||BraxObozInstrukcja.Trwa||BraxObozTablica.Otwarta||BraxObozPuchar.Otwarty)return "";
        var delta=p-transform.position;
        if(Mathf.Abs(delta.y)>1.5f*K||delta.sqrMagnitude>2.6f*2.6f*K*K)return "";
        // The camp's original actors are on layer 8. World walls and gate
        // geometry still obstruct a conversation; no speaking through them.
        if(Physics.Linecast(p+Vector3.up*K,transform.position+Vector3.up*K,~(1<<8),QueryTriggerInteraction.Ignore))return "";
        return "POROZMAWIAJ · "+BraxObozCharaktery.Nazwa(id);
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        if(!trener.rozmowy.Personel(id,transform,BraxObozCharaktery.Sytuacja.Powitanie,BraxObozPlan.Liga.zawodnik))return false;
        przerwa=BraxObozCharaktery.Dla(id).OdstepRozmowy;
        return true;
    }
}
