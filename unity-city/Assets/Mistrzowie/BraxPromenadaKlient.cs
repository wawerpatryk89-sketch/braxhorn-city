using UnityEngine;
using Braxhorn.Arcade;
using Braxhorn.Lido;
using Braxhorn.Riva;
using Braxhorn.YachtClub;

// Postać powstaje w odrębnej scenie. Po jej zmianie nie zostawiaj paneli poprzedniej postaci.
[DefaultExecutionOrder(-50)]
public sealed class BraxPromenadaKlient : MonoBehaviour
{
    BraxGymPlayer user;
    BraxBoxer boxer;
    BraxLido lido;
    BraxRiva riva;
    BraxYachtOffice club;
    void Awake()
    {
        boxer=GetComponent<BraxBoxer>();
        lido=GetComponent<BraxLido>();
        riva=GetComponent<BraxRiva>();
        club=GetComponent<BraxYachtOffice>();
        if(club)
        {
            club.previewOnly=PortMistrzow.Test;
            if(!club.previewOnly)club.BindCity(new PortMistrzow(club));
        }
        if (lido) lido.userId="MM_local";
    }
    void OnEnable()
    {
        if (boxer) boxer.onHit.AddListener(Punch);
        if (lido) lido.ChangeRequested+=Wardrobe;
    }
    public static event System.Action<BraxGymPlayer,string> ZmianaStroju;
    void Wardrobe(string id,string room)
    {
        if(ZmianaStroju!=null) ZmianaStroju(user,room);
        else BraxChampionsGry.Pokaz("Brak podłączonej garderoby.");
    }
    void Punch()
    {
        if(user && !user.Wstrzymany && !user.Martwy) user.Command("punch");
    }
    void Update()
    {
        var p=BraxChampionsGry.Gracz;
        if(p && (p.Martwy || p.seat || p.championsCar || p.vessel || p.Swimming)) p=null;
        if(ReferenceEquals(user,p))return;
        Link(p);
    }
    void Link(BraxGymPlayer p)
    {
        user=p;
        var t=p?p.transform:null;
        if(boxer)boxer.player=t;
        if(lido)lido.player=t;
        if(riva)riva.SetPlayer(t);
        if(club)club.SetPlayer(t);
    }
    void OnDisable()
    {
        if(boxer)boxer.onHit.RemoveListener(Punch);
        if(lido)lido.ChangeRequested-=Wardrobe;
        Link(null);
    }
}
