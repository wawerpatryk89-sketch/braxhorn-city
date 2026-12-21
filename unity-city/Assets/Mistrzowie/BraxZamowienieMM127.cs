using UnityEngine;

// Po przygotowaniu czekamy na odbiór. Zmiana strefy przed odbiorem nie zabiera pieniędzy.
public sealed class BraxZamowienieMM127 : MonoBehaviour, IBraxInterakcja
{
    public BraxRozmowaMM127 osoba;
    public Transform klient, odbior;
    public bool lody;
    public AudioClip pierwszy, drugi, czekanie;
    public Renderer[] produktA, produktB;
    enum Etap { Wolne, Powitanie, Wybor, Obsluga }
    Etap etap;
    bool menu, wybranoB, odebrano;
    float gotowe;
    int Cena(bool b) => lody ? (b ? 19 : 14) : (b ? 12 : 9);
    string Nazwa(bool b) => lody ? (b ? "Gofr z truskawkami" : "Malina i pistacja") : (b ? "Cappuccino" : "Espresso");
    string Oferta(bool b) => Nazwa(b)+"   ·   "+Cena(b)+" zł";
    bool Blisko(Vector3 p) => Vector3.Distance(p,klient.position)<2.7f || Vector3.Distance(p,odbior.position)<2.5f;
    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        menu=false;
        etap=Etap.Wolne;
    }
    public string Kontekst(Vector3 p)
    {
        if (!Blisko(p) || menu || etap==Etap.Powitanie) return "";
        if (etap==Etap.Obsluga)
            return !odebrano && osoba.Sekundy>=gotowe ? "ODBIERZ · "+Oferta(wybranoB) : "";
        return "ZAMÓW · "+osoba.imie.ToUpperInvariant();
    }
    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        if (etap==Etap.Obsluga)
        {
            if (!BraxPortfel.Zaplac(Cena(wybranoB),osoba.imie+" · "+Nazwa(wybranoB)))
            {
                BraxChampionsGry.Pokaz(BraxPortfel.Brak);
                return true;
            }
            odebrano=true;
            Pokaz(wybranoB?produktB:produktA,false);
            BraxChampionsGry.Pokaz("Odebrano · "+Nazwa(wybranoB));
            return true;
        }
        if (etap==Etap.Wybor) { menu=true; return true; }
        etap=Etap.Powitanie;
        osoba.Odtworz(1f/60f,(lody?183:148)/60f,osoba.powitanie);
        return true;
    }
    static void Pokaz(Renderer[] rs,bool visible)
    {
        foreach (var r in rs) if (r) r.enabled=visible;
    }
    void Czekaj()
    {
        if (lody) osoba.Odtworz(184f/60f,102f/60f,czekanie);
        else osoba.ruch.SampleAnimation(osoba.model,148f/60f);
    }
    void Update()
    {
        if (etap==Etap.Wolne) return;
        var g=BraxChampionsGry.Gracz;
        bool blisko=g && Blisko(g.transform.position);
        if (!blisko) menu=false;
        if (etap==Etap.Obsluga)
        {
            if (osoba.Trwa || (!odebrano && blisko)) return;
            etap=Etap.Wybor;
            Czekaj();
        }
        else if (etap==Etap.Powitanie && !osoba.Trwa)
        {
            etap=Etap.Wybor;
            menu=blisko;
            Czekaj();
        }
        if (etap!=Etap.Wybor) return;
        if (!blisko && !osoba.Trwa) { etap=Etap.Wolne; return; }
        if (lody && !osoba.Trwa) Czekaj();
    }
    void Wybierz(bool b)
    {
        if (etap!=Etap.Wybor || !menu) return;
        if (!BraxPortfel.Stac(Cena(b))) { BraxChampionsGry.Pokaz("Brak środków"); return; }
        menu=false;
        wybranoB=b;
        etap=Etap.Obsluga;
        odebrano=false;
        Pokaz(produktA,!b);
        Pokaz(produktB,b);
        // Klatki źródłowe są numerowane od 1. Klipy WAV Leny są już przycięte.
        int od=lody ? (b?1021:286) : (b?2161:149);
        int doKlatki=lody ? (b?1440:1020) : (b?3360:2160);
        int odbierz=lody ? (b?1297:879) : (b?2771:1919);
        gotowe=(odbierz-od)/60f;
        osoba.Odtworz(od/60f,(doKlatki-od+1)/60f,b?drugi:pierwszy,!lody && !b?148f/60f:0);
    }
    void OnGUI()
    {
        if (!menu || etap!=Etap.Wybor) return;
        float h=Mathf.Min(Screen.width,Screen.height)*.105f;
        float w=Mathf.Min(Screen.safeArea.width*.88f,h*6.4f);
        float x=(Screen.width-w)*.5f, y=(Screen.height-4.65f*h)*.5f;
        var btn=new GUIStyle(GUI.skin.button){fontSize=Mathf.Max(12,Mathf.RoundToInt(h*.32f))};
        var title=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=btn.fontSize};
        GUI.Box(new Rect(x-h*.2f,y-h*.1f,w+h*.4f,4.65f*h),"");
        GUI.Label(new Rect(x,y,w,h),osoba.imie+"   ·   "+(lody?"LODY I GOFRY":"BRAXHORN CAFÉ"),title);
        if (GUI.Button(new Rect(x,y+h,w,h),Oferta(false),btn)) Wybierz(false);
        else if (GUI.Button(new Rect(x,y+2.12f*h,w,h),Oferta(true),btn)) Wybierz(true);
        else if (GUI.Button(new Rect(x,y+3.24f*h,w,h),"Anuluj",btn)) menu=false;
    }
}
