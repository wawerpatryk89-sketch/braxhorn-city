using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Braxhorn.Imperial;

// Klatki z oryginalnego GLB w lokalnych osiach glTFast. Wariant odległy nie odtwarza niezależnej pętli.
public sealed class BraxPrestigePokaz : MonoBehaviour, IBraxInterakcja
{
    public const int CenaGodziny=25000;
    public const long Wywolawcza=100000000;
    public TextAsset animacja;
    public AudioSource dzwiek,mechanizm;
    public AudioClip start,petla,otworz,zamknij,przegrodaDol,przegrodaGora;
    public Transform model;
    public BoxCollider oslona;
    public Transform[] miejsca,piasty;
    public float[] promienie;
    public GameObject kierowca;
    public LODGroup szczegoly;
    public ImperialVipAudio muzyka;
    public ImperialVipPhone telefon;
    public bool imperial;
    public float skala;
    public Vector3 punkt,recepcja;
    BraxGymPlayer rezerwacja,oferta;
    float odOferty;
    public string film;
    enum Tryb { Postoj, Pokaz, Otwieranie, Salon, Wyjazd, Jazda, Powrot, Zamykanie }
    Tryb stan;
    float czas;
    BraxSeat siedzenie;
    BraxGymPlayer pasazer;
    bool zajete;
    float droga,predkosc,przeszkoda;
    Vector3 pozycjaGoscia;
    Quaternion obrotGoscia;
    readonly Collider[] ruch=new Collider[32];
    class Tor
    {
        public Transform wezel;
        public float dlugosc;
        public int typ;
        public Vector3[] v;
        public Quaternion[] q;
        public void Ustaw(float sek)
        {
            int n=typ==1?q.Length:v.Length;
            float f=Mathf.Clamp01(sek/dlugosc)*(n-1);
            int a=(int)f,b=Math.Min(a+1,n-1);
            if(typ==1)wezel.localRotation=Quaternion.Slerp(q[a],q[b],f-a);
            else if(typ==2)wezel.localScale=Vector3.Lerp(v[a],v[b],f-a);
            else wezel.localPosition=Vector3.Lerp(v[a],v[b],f-a);
        }
    }
    Tor[] tory;
    public void Wczytaj()
    {
        using var r=new BinaryReader(new MemoryStream(animacja.bytes));
        var nodes=model.GetComponentsInChildren<Transform>(true);
        int ile=r.ReadInt32();
        if(ile!=(imperial?9:3))throw new InvalidDataException(name);
        tory=new Tor[ile];
        for(int i=0;i<ile;i++)
        {
            string id=r.ReadString();
            var t=tory[i]=new Tor{wezel=nodes.Single(o=>o.name==id),typ=r.ReadByte()};
            int n=r.ReadInt32(); t.dlugosc=r.ReadSingle();
            if(n<2 || n>3000 || t.dlugosc<=0 || t.typ>2)throw new InvalidDataException(id);
            if(t.typ==1)t.q=new Quaternion[n];else t.v=new Vector3[n];
            for(int k=0;k<n;k++)
            {
                var v=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                if(t.typ==1)t.q[k]=new Quaternion(v.x,v.y,v.z,r.ReadSingle());else t.v[k]=v;
            }
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(name);
    }
    void Awake()
    {
        Wczytaj();
        if(telefon)telefon.onChauffeurRequested.AddListener(Wezwij);
    }
    void Wezwij()
    {
        if(!zajete)return;
        BraxChampionsGry.Pokaz(stan==Tryb.Jazda?
            "Szofer • Powrót przed salon za "+Mathf.CeilToInt(BraxImperialTrasa.Dlugosc-droga)+" m.":
            "Szofer • Jestem do dyspozycji.");
    }
    void OnEnable()=>BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        oferta=rezerwacja=null;
        if(siedzenie && siedzenie.Occupied)siedzenie.Leave();
        Resetuj();
    }
    bool PrzyLadzie(Vector3 p) => imperial && recepcja!=Vector3.zero &&
        (p-recepcja).sqrMagnitude<=skala*skala*1.21f;
    bool PrzyDrzwiach(Vector3 p,CharacterController c)
    {
        if((p-punkt).sqrMagnitude>skala*skala*3.24f)return false;
        var v=transform.InverseTransformPoint(p)/skala;
        // Od osi do otwartych drzwi 1,452 m. Między podstawami słupków zostaje 2,59 m.
        float r=c.radius/skala+.05f;
        return v.x>=1.452f+r && Mathf.Abs(v.z+.60f)+r<=1.295f;
    }
    bool WaznaOferta(BraxGymPlayer g) => oferta==g && Time.unscaledTime-odOferty<=12f;
    public string Kontekst(Vector3 p)
    {
        var g=BraxChampionsGry.Gracz;
        if(stan!=Tryb.Postoj || !g || g.Wstrzymany || g.Martwy || !g.body || !g.body.enabled ||
           g.seat || g.championsCar || g.vessel || g.Swimming || skala<=0)return "";
        if(!imperial)return (p-punkt).sqrMagnitude<=skala*skala*3.24f?"S9 • LICYTACJA 01/01 • POSŁUCHAJ V12":"";
        if(PrzyLadzie(p))
        {
            if(!BraxPortfel.Zamrozone)return "IMPERIAL • OFERTA";
            if(rezerwacja==g)return "IMPERIAL • ANULUJ REZERWACJĘ";
            return WaznaOferta(g)?"POTWIERDŹ TEST VIP • BEZ OPŁAT":"IMPERIAL • WYNAJEM Z SZOFEREM";
        }
        if(!PrzyDrzwiach(p,g.body))return "";
        return rezerwacja==g?"IMPERIAL • ODBIERZ REZERWACJĘ VIP":"IMPERIAL • OBEJRZYJ WNĘTRZE";
    }
    bool Recepcja(BraxGymPlayer g)
    {
        // Rezerwacja tylko na czas jednej próby. Brak pobrania pieniędzy i zapisu w profilu.
        if(rezerwacja==g)
        {
            rezerwacja=null;
            BraxChampionsGry.Pokaz("Anulowano rezerwację Imperial.");
        }
        else if(!BraxPortfel.Zamrozone)
        {
            oferta=null;
            BraxChampionsGry.Pokaz("Imperial • czterech gości z szoferem • 25 000 zł/h. Przejazdy niedostępne.",6f);
        }
        else if(!WaznaOferta(g))
        {
            oferta=g;odOferty=Time.unscaledTime;
            BraxChampionsGry.Pokaz("Imperial • 4 gości z szoferem • 25 000 zł/h za auto. Przejazd próbny przed salonem bez opłat. Potwierdź przyciskiem AKCJA.",10f);
        }
        else if(Time.unscaledTime-odOferty>=.35f)
        {
            oferta=null;rezerwacja=g;
            BraxChampionsGry.Pokaz("Zarezerwowano test VIP. Szofer czeka przed salonem, po lewej od wyjścia. Wejdź między słupkami.",8f);
        }
        return true;
    }
    public bool Wykonaj(Vector3 p)
    {
        if(Kontekst(p)=="")return false;
        if(PrzyLadzie(p))return Recepcja(BraxChampionsGry.Gracz);
        oferta=null;
        czas=0;
        szczegoly.ForceLOD(0);
        dzwiek.loop=false;dzwiek.clip=start;dzwiek.Play();
        if(imperial)
        {
            pasazer=BraxChampionsGry.Gracz;
            stan=Tryb.Otwieranie;
            mechanizm.PlayOneShot(otworz);
            BraxChampionsGry.Pokaz(rezerwacja==pasazer?"Imperial • Przejazd próbny z szoferem. Zostań przy drzwiach.":
                "Imperial • Test wnętrza bez opłaty. Zostań przy drzwiach.",5f);
        }
        else
        {
            stan=Tryb.Pokaz;
            BraxChampionsGry.Pokaz("S9 Edition One • Patryk #Monika • 01/01 • licytacja od 100 000 000 zł",7f);
            GetComponent<BraxAukcjaS9>()?.Otworz();
        }
        return true;
    }
    void Resetuj()
    {
        if(tory!=null)foreach(var t in tory)t.Ustaw(0);
        if(szczegoly)szczegoly.ForceLOD(-1);
        if(dzwiek){dzwiek.Stop();dzwiek.pitch=1f;}
        if(imperial && stan!=Tryb.Postoj)
        {
            if(oslona)oslona.enabled=true;
            UstawNaTrasie(0f,false);
        }
        if(mechanizm)mechanizm.Stop();
        if(muzyka){muzyka.SetDirectTaps(false);muzyka.Pause();}
        if(telefon)telefon.directTaps=false;
        if(siedzenie)siedzenie.enabled=false;
        stan=Tryb.Postoj;pasazer=null;zajete=false;
    }
    void Zamknij()
    {
        zajete=false;
        if(siedzenie)siedzenie.enabled=false;
        telefon.directTaps=false;muzyka.SetDirectTaps(false);muzyka.Pause();
        stan=Tryb.Zamykanie;
        czas=148f/24f;
        mechanizm.PlayOneShot(zamknij);
    }
    // Sprawdzenie pełnego obrysu przed każdym krokiem. Dolny margines zostawia miejsce
    // na załamanie niwelety rampy, górny obejmuje dach. Bez alokacji w czasie jazdy.
    bool UstawNaTrasie(float s,bool sprawdz)
    {
        BraxImperialTrasa.Pozycja(s,out float x,out float y,out float z,out float yaw,out float pitch);
        var pozycja=new Vector3(x,y,z)*skala;
        var obrot=Quaternion.Euler(pitch,yaw,0);
        if(sprawdz)
        {
            int n=Physics.OverlapBoxNonAlloc(pozycja+obrot*Vector3.up*(.91f*skala),
                new Vector3(1.25f,.75f,4.24f)*skala,ruch,obrot,~0,QueryTriggerInteraction.Ignore);
            if(n>=ruch.Length)return false;
            for(int i=0;i<n;i++)
            {
                var t=ruch[i].transform;
                if(!t.IsChildOf(transform) && !t.IsChildOf(pasazer.transform))return false;
            }
        }
        transform.SetPositionAndRotation(pozycja,obrot);
        float skret=BraxImperialTrasa.Skret(s);
        var os=Quaternion.Inverse(model.rotation)*obrot;
        for(int i=0;i<piasty.Length;i++)
            piasty[i].localRotation=os*Quaternion.Euler(s*Mathf.Rad2Deg/promienie[i],i<2?skret:0,0);
        if(pasazer && siedzenie && pasazer.seat==siedzenie)
            pasazer.transform.SetPositionAndRotation(transform.TransformPoint(pozycjaGoscia),obrot*obrotGoscia);
        return true;
    }
    void Jedz()
    {
        float dt=Mathf.Min(.05f,Time.deltaTime);
        const float a=BraxImperialTrasa.Przyspieszenie,koniec=BraxImperialTrasa.Dlugosc;
        float cel=Mathf.Min(BraxImperialTrasa.Predkosc,Mathf.Sqrt(2f*a*(koniec-droga)));
        predkosc=Mathf.MoveTowards(predkosc,cel,a*dt);
        float nastepny=Mathf.Min(koniec,droga+predkosc*dt);
        if(!UstawNaTrasie(nastepny,true))
        {
            if(przeszkoda==0)BraxChampionsGry.Pokaz("Szofer • Czekamy na wolny przejazd.");
            predkosc=0;dzwiek.pitch=1;
            przeszkoda+=dt;
            if(przeszkoda<8f)return;
            // Awaryjne zakończenie testu, gdy np. gracz pozostawił własny samochód na trasie.
            BraxChampionsGry.Pokaz("Przejazd zablokowany • powrót na stanowisko VIP.",5f);
            UstawNaTrasie(0f,false);
        }
        else
        {
            przeszkoda=0;
            droga=nastepny;
            dzwiek.pitch=1f+.22f*predkosc/BraxImperialTrasa.Predkosc;
            if(droga<koniec)return;
        }
        dzwiek.pitch=1;
        oslona.enabled=true;
        stan=Tryb.Powrot;czas=0;
        mechanizm.PlayOneShot(otworz);
    }
    void Update()
    {
        if(stan==Tryb.Postoj)return;
        if(imperial && pasazer && pasazer.Wstrzymany)return;
        if(stan==Tryb.Wyjazd || stan==Tryb.Jazda || stan==Tryb.Powrot)
        {
            if(!pasazer || !siedzenie || pasazer.seat!=siedzenie || pasazer.Martwy)
            {
                if(siedzenie && siedzenie.Occupied)siedzenie.Leave();
                Resetuj();return;
            }
            if(stan==Tryb.Jazda){Jedz();return;}
        }
        if(stan==Tryb.Salon)
        {
            if(!siedzenie || !siedzenie.Occupied)Zamknij();
            return;
        }
        float przed=czas;
        czas+=Time.deltaTime;
        if(stan==Tryb.Pokaz)
        {
            foreach(var t in tory)t.Ustaw(t.wezel.name=="Hood"?Mathf.Min(czas,18f-czas,2.5f):czas);
            if(czas>=18f)Resetuj();
            return;
        }
        if(!dzwiek.isPlaying && !dzwiek.loop){dzwiek.clip=petla;dzwiek.loop=true;dzwiek.Play();}
        if(przed<4f && czas>=4f)mechanizm.PlayOneShot(przegrodaDol);
        if(przed<166f/24 && czas>=166f/24)mechanizm.PlayOneShot(przegrodaGora);
        if(stan==Tryb.Otwieranie || stan==Tryb.Powrot)czas=Mathf.Min(czas,140f/24);
        foreach(var t in tory)t.Ustaw(czas);
        if(stan==Tryb.Wyjazd && czas>=10f)
        {
            stan=Tryb.Jazda;
            oslona.enabled=false;
            return;
        }
        if(stan==Tryb.Powrot && czas>=140f/24)
        {
            siedzenie.Leave();
            pasazer.SnapKamera();
            Zamknij();
            BraxChampionsGry.Pokaz("Imperial • Koniec przejazdu. Dziękujemy za wizytę.");
            return;
        }
        if(stan==Tryb.Zamykanie && czas>=10f){Resetuj();return;}
        if(stan!=Tryb.Otwieranie || czas<140f/24)return;
        if(!pasazer || pasazer.Martwy || pasazer.Wstrzymany || pasazer.Swimming || pasazer.seat ||
           pasazer.vessel || pasazer.championsCar || !pasazer.body || !pasazer.body.enabled ||
           !PrzyDrzwiach(pasazer.transform.position,pasazer.body)){Zamknij();return;}
        var fotel=miejsca.OrderBy(t=>(t.position-pasazer.transform.position).sqrMagnitude).First();
        siedzenie=fotel.GetComponent<BraxSeat>();
        siedzenie.enabled=true;
        siedzenie.Use(pasazer);
        if(pasazer.seat!=siedzenie){Zamknij();return;}
        bool przejazd=rezerwacja==pasazer && BraxPortfel.Zamrozone;
        rezerwacja=null;
        zajete=true;
        siedzenie.oczy=new Vector3(0,.65f,.12f)*skala;
        telefon.guestCamera=muzyka.guestCamera=pasazer.view;
        telefon.directTaps=true;muzyka.SetDirectTaps(true);
        if(przejazd)
        {
            droga=predkosc=przeszkoda=0;
            pozycjaGoscia=transform.InverseTransformPoint(pasazer.transform.position);
            obrotGoscia=Quaternion.Inverse(transform.rotation)*pasazer.transform.rotation;
            siedzenie.pojazd=transform;
            stan=Tryb.Wyjazd;czas=148f/24f;
            mechanizm.PlayOneShot(zamknij);
            BraxChampionsGry.Pokaz("Szofer • Ruszamy. AKCJA zmienia widok. Wysiądziesz po powrocie.",7f);
            return;
        }
        stan=Tryb.Salon;
        BraxChampionsGry.Pokaz("Salon VIP • rusz joystickiem, aby wysiąść.",4f);
    }
}
