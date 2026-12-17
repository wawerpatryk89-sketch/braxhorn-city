using System;
using System.Collections.Generic;
using UnityEngine;
using Braxhorn.YachtClub;

// Jeden lokalny profil tak jak w BraxPortfel. Czas leci w UTC, również poza grą.
// Płatność przy potwierdzeniu. Czarter/rejs od wejścia za ster lub od wypłynięcia.
// Zwrot pełnej kwoty tylko do chwili pierwszego użycia, bez odsprzedaży własności.
internal sealed class PortMistrzow : ICityOffice
{
    [Serializable] sealed class Rejestr
    {
        public List<Ticket> umowy=new List<Ticket>();
        public List<string> operacje=new List<string>();
        public int numer;
    }

    const string Key="braxhorn_mm_port_v1";
    // Brak zgody na pobieranie opłat. Ten sam przełącznik steruje wejściem i kasą.
    static bool? test;
    internal static bool Test
    {
        get
        {
            if(!test.HasValue)
            {
                var source=Resources.Load<TextAsset>("BHYacht/Katalog");
                var d=source==null?null:JsonUtility.FromJson<OfferSet>(source.text);
                test=d==null || !d.enablePayments || d.priceProfile!="MM_test_PLN";
            }
            return test.Value;
        }
    }
    static Rejestr dane;
    static bool trwa;
    static long Teraz => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    readonly Dictionary<string,Offer> oferty=new Dictionary<string,Offer>();
    readonly BraxYachtOffice biuro;
    readonly bool czynne;

    public PortMistrzow(BraxYachtOffice office)
    {
        biuro=office;
        var set=JsonUtility.FromJson<OfferSet>(Resources.Load<TextAsset>("BHYacht/Katalog").text);
        set.Validate();
        czynne=!Test && set.enablePayments && set.priceProfile=="MM_test_PLN";
        foreach(var r in set.offers)oferty.Add(r.id,r);
    }
    static Rejestr Stan
    {
        get
        {
            if(dane==null)
            {
                string raw=PlayerPrefs.GetString(Key,"");
                dane=raw.Length==0?new Rejestr():JsonUtility.FromJson<Rejestr>(raw);
                if(dane==null || dane.umowy==null || dane.operacje==null)
                    throw new InvalidOperationException("Nie można wczytać umów portu.");
            }
            return dane;
        }
    }
    static void Zapisz() => PlayerPrefs.SetString(Key,JsonUtility.ToJson(Stan));

    static Ticket Umowa(string kod)
    {
        foreach(var t in Stan.umowy)if(t.unit==kod && t.Occupies)return t;
        return null;
    }
    static bool PoTerminie(Ticket t) => t!=null && t.state==Stage.Active && t.Remaining(Teraz)==0;
    static bool PrzyKei(string kod)
    {
        if(string.IsNullOrEmpty(kod))return false;
        if(kod[0]=='W')return BraxRejsStatku.WPorcie(kod);
        foreach(var v in BraxVessel.All)
            if(v && v.kodYachtClub==kod && v.isActiveAndEnabled && !v.Occupied &&
                (v.transform.position-v.moor).sqrMagnitude<9f)return true;
        return false;
    }
    static void ZamknijWygasle()
    {
        if(trwa)return;
        bool dirty=false;
        foreach(var t in Stan.umowy)
            if(PoTerminie(t) && PrzyKei(t.unit)){t.state=Stage.Finished; dirty=true;}
        if(dirty){Zapisz();PlayerPrefs.Save();}
    }
    public IReadOnlyList<Ticket> MyTickets { get { ZamknijWygasle();return Stan.umowy; } }
    public string Dock(string kod) => string.IsNullOrEmpty(kod)?null:(kod[0]=='W'?"Nabrzeże ":"Pomost ")+kod;
    public void ShowDestination(string kod) => BraxChampionsGry.Pokaz(Dock(kod));
    public bool CanReserve(string kod)
    {
        var t=Umowa(kod);
        return (t==null || PoTerminie(t)) && PrzyKei(kod);
    }
    static bool Gra(BraxGymPlayer gracz) => gracz && gracz==BraxChampionsGry.Gracz && !gracz.Martwy && !gracz.Wstrzymany;
    public static bool SprawdzBilet(string kod,BraxGymPlayer gracz)
    {
        if(string.IsNullOrEmpty(kod) || Test)return true;
        if(!Gra(gracz))return false;
        var t=Umowa(kod);
        if(t!=null && !PoTerminie(t))return true;
        BraxChampionsGry.Pokaz("Kup bilet na rejs "+kod+" w Yacht Clubie.");
        return false;
    }
    public static bool Wejdz(string kod,BraxGymPlayer gracz,bool pozaPortem)
    {
        if(string.IsNullOrEmpty(kod) || Test)return true;
        if(trwa || !Gra(gracz))return false;
        var t=Umowa(kod);
        if(t==null || (PoTerminie(t) && !pozaPortem))
        {
            BraxChampionsGry.Pokaz("Yacht Club • najpierw opłać "+kod+".");
            return false;
        }
        if(t.state==Stage.Reserved)
        {
            t.state=Stage.Active;t.startUtc=Teraz;
            Zapisz();PlayerPrefs.Save();
        }
        if(PoTerminie(t))BraxChampionsGry.Pokaz("Czas minął. Wróć do pomostu "+kod+".");
        return true;
    }
    public bool Apply(Change op,string request,string ticket,string kod,string id,int n,int cena,
                      out Ticket wynik,out string powod)
    {
        wynik=null;powod="Sprawdź ofertę, stanowisko i cenę.";
        var g=BraxChampionsGry.Gracz;
        if(!czynne || trwa || !Gra(g) || !biuro || !biuro.AtCounter(g.transform) ||
            !Guid.TryParseExact(request,"N",out _) || Stan.operacje.Contains(request) ||
            !oferty.TryGetValue(id??"",out var r) || n<0 || n>=r.options.Length ||
            !Array.Exists(r.selections,s=>s.code==kod))return false;
        var cenaOferty=r.options[n];
        ZamknijWygasle();
        Ticket t=Umowa(kod);
        bool kup=op==Change.Reserve;
        if(kup)
        {
            if(t!=null || cena!=cenaOferty.price || !CanReserve(kod))return false;
            if(!BraxPortfel.Stac(cena)){powod="Brak środków na koncie.";return false;}
        }
        else if(op!=Change.Cancel || t==null || t.state!=Stage.Reserved || t.id!=ticket ||
                t.offerId!=id || t.price!=cena || t.rateIndex!=n)return false;
        trwa=true;
        string przed=JsonUtility.ToJson(Stan);
        try
        {
            if(kup)
            {
                t=new Ticket{id="YC-"+(++Stan.numer).ToString("D5"),unit=kod,dock=Dock(kod),offerId=id,
                    price=cena,rateIndex=n,minutes=cenaOferty.minutes,
                    state=cenaOferty.action=="zakup"?Stage.Owned:Stage.Reserved};
                Stan.umowy.Insert(0,t);
            }
            else t.state=Stage.Cancelled;
            Stan.operacje.Add(request);
            // BraxPortfel zapisuje PlayerPrefs raz, razem z oczekującą zmianą rejestru.
            Zapisz();
            string opis="Yacht Club • "+r.name+" • "+kod+" • "+cenaOferty.label;
            if(!kup)BraxPortfel.Wplac(cena,"Zwrot • "+opis);
            else if(!BraxPortfel.Zaplac(cena,opis))
            {
                dane=null;PlayerPrefs.SetString(Key,przed);PlayerPrefs.Save();
                powod=BraxPortfel.Brak;return false;
            }
            wynik=t;powod="";return true;
        }
        catch
        {
            dane=null;PlayerPrefs.SetString(Key,przed);throw;
        }
        finally{trwa=false;}
    }
}
