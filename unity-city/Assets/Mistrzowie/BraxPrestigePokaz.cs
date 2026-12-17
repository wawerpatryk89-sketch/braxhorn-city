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
    public Transform[] miejsca;
    public GameObject kierowca;
    public LODGroup szczegoly;
    public ImperialVipAudio muzyka;
    public ImperialVipPhone telefon;
    public bool imperial;
    public float skala;
    public Vector3 punkt;
    public string film;
    enum Tryb { Postoj, Pokaz, Otwieranie, Salon, Zamykanie }
    Tryb stan;
    float czas;
    BraxSeat siedzenie;
    BraxGymPlayer pasazer;
    bool zajete;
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
    void Wezwij(){if(zajete)BraxChampionsGry.Pokaz("Szofer • Jestem do dyspozycji.");}
    void OnEnable()=>BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if(siedzenie && siedzenie.Occupied)siedzenie.Leave();
        Resetuj();
    }
    public string Kontekst(Vector3 p)
    {
        var g=BraxChampionsGry.Gracz;
        if(stan!=Tryb.Postoj || !g || g.Wstrzymany || g.Martwy || !g.body || !g.body.enabled ||
           g.seat || g.championsCar || g.vessel || g.Swimming || (p-punkt).sqrMagnitude>skala*skala*3.24f)return "";
        return imperial?"IMPERIAL • WYNAJEM Z SZOFEREM • TEST BEZ OPŁAT":"S9 • LICYTACJA 01/01 • POSŁUCHAJ V12";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(Kontekst(p)=="")return false;
        czas=0;
        szczegoly.ForceLOD(0);
        dzwiek.loop=false;dzwiek.clip=start;dzwiek.Play();
        if(imperial)
        {
            pasazer=BraxChampionsGry.Gracz;
            stan=Tryb.Otwieranie;
            mechanizm.PlayOneShot(otworz);
            BraxChampionsGry.Pokaz("Imperial • 25 000 zł/h z szoferem. Test wnętrza bez opłaty. Zostań przy drzwiach.",5f);
        }
        else
        {
            stan=Tryb.Pokaz;
            BraxChampionsGry.Pokaz("S9 Edition One • Patryk #Monika • 01/01 • licytacja od 100 000 000 zł",7f);
        }
        return true;
    }
    void Resetuj()
    {
        if(tory!=null)foreach(var t in tory)t.Ustaw(0);
        if(szczegoly)szczegoly.ForceLOD(-1);
        if(dzwiek)dzwiek.Stop();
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
    void Update()
    {
        if(stan==Tryb.Postoj)return;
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
        if(stan==Tryb.Otwieranie)czas=Mathf.Min(czas,140f/24);
        foreach(var t in tory)t.Ustaw(czas);
        if(stan==Tryb.Zamykanie && czas>=10f){Resetuj();return;}
        if(stan!=Tryb.Otwieranie || czas<140f/24)return;
        if(!pasazer || pasazer.Martwy || pasazer.Wstrzymany || pasazer.Swimming || pasazer.seat ||
           pasazer.vessel || pasazer.championsCar || !pasazer.body || !pasazer.body.enabled ||
           (punkt-pasazer.transform.position).sqrMagnitude>3.24f*skala*skala){Zamknij();return;}
        var fotel=miejsca.OrderBy(t=>(t.position-pasazer.transform.position).sqrMagnitude).First();
        siedzenie=fotel.GetComponent<BraxSeat>();
        siedzenie.enabled=true;
        siedzenie.Use(pasazer);
        zajete=true;
        telefon.guestCamera=muzyka.guestCamera=pasazer.view;
        telefon.directTaps=true;muzyka.SetDirectTaps(true);
        stan=Tryb.Salon;
        BraxChampionsGry.Pokaz("Salon VIP • rusz joystickiem, aby wysiąść.",4f);
    }
}
