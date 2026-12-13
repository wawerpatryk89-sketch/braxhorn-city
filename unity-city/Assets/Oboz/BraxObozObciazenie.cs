using System;

// Balance values for the camp, in game units. A snapshotted load is used
// throughout a set so passive energy recovery cannot change a lift mid-stroke.
public readonly struct BraxObozObciazenie
{
    static readonly int[] Gryf={20,30,40,60,80,100,120,125};
    // FBX plates 1..5 on one side, 6..10 mirrored on the other.
    // Outer to inner: 2.5, 5, 10, 15 and 20 kg. The bar itself is 20 kg.
    static readonly int[] Pary={0,2,4,16,20,26,30,31};
    static readonly int[] Hantle={6,12,20};
    static readonly int[] Kule={8,12,16,20,24,32};
    static readonly int[] Sanie={0,20,40,60,80};
    static readonly int[] Opor={1,2,3,4,5};

    static int[] Lista(string ruch)
    {
        switch(ruch)
        {
            case "WYCISKANIE":return Gryf;
            case "HANTLE":return Hantle;
            case "KETTLEBELL":return Kule;
            case "SANIE":return Sanie;
            case "ROWER":return Opor;
            default:return Array.Empty<int>();
        }
    }
    public static int Opcje(string ruch)=>Lista(ruch).Length;
    public readonly string Ruch;
    public readonly int Indeks,Wartosc;
    public readonly float Limit;
    public bool Aktywne=>Ruch!=null;
    public bool Rower=>Ruch=="ROWER";
    public bool Wolne=>Ruch=="HANTLE"||Ruch=="KETTLEBELL";
    public bool Sztanga=>Ruch=="WYCISKANIE";
    public bool NaSaniach=>Ruch=="SANIE";
    public float Wysilek=>Aktywne?Wartosc/Limit:0f;
    public string Opis=>Rower?"OPÓR "+Wartosc+"/5":NaSaniach?"+"+Wartosc+" kg":
                         Ruch=="HANTLE"?Wartosc+" kg / rękę":Wartosc+" kg";
    public string Podpis=>Rower?"Opór pedałów":NaSaniach?"Dodatkowy ciężar sań":
        Sztanga?"Ciężar razem z gryfem":Ruch=="HANTLE"?"Ciężar jednej hantli":"Ciężar odważnika";

    public BraxObozObciazenie(string ruch,int indeks,float sila,float kondycja,float energia)
    {
        this=default;
        var lista=Lista(ruch);
        if(indeks<0 || indeks>=lista.Length)return;
        Ruch=ruch;Indeks=indeks;Wartosc=lista[indeks];
        float s=Math.Min(100f,Math.Max(0f,sila));
        float k=Math.Min(100f,Math.Max(0f,kondycja));
        float stan=.70f+.003f*Math.Max(0f,Math.Min(100f,energia));
        switch(ruch)
        {
            case "WYCISKANIE":Limit=(35f+1.16f*s)*stan;break;
            case "HANTLE":Limit=(8f+.22f*s)*stan;break;
            case "KETTLEBELL":Limit=(12f+.29f*s)*stan;break;
            case "SANIE":Limit=(28f+.65f*s+.32f*k)*stan;break;
            default:Limit=(2.4f+.04f*k)*stan;break;
        }
    }

    public bool Talerz(int nr)=>Sztanga && nr>=1 && nr<=10 &&
        (Pary[Indeks] & (1<<((nr-1)%5)))!=0;

    // Heavy loads slow the work phase. The bike always remains rideable.
    public float MnoznikCzasu(bool powrot)
    {
        if(!Aktywne)return 1f;
        if(Rower)return .9f+Indeks*.085f;
        if(powrot && !NaSaniach)return 1f;
        return .94f+.36f*Math.Min(1.25f,Wysilek);
    }
    public float Okno=>Rower?.27f-.023f*Indeks:NaSaniach?.26f-.02f*Indeks:
        Aktywne?.42f-.13f*Math.Min(1f,Wysilek):.36f;
    public float Koszt=>Rower?11f+2f*Indeks:15f;
    public float Punkty=>!Aktywne?1f:Rower?.8f+.1f*Indeks:.72f+.48f*Math.Min(1f,Wysilek);
    public bool UdanaFaza(int faza,int cykl,int cykle,bool wTempie)
    {
        if(!Aktywne||Rower)return true;
        bool wysilek=Sztanga?faza==1:NaSaniach || faza%2==0;
        if(!wysilek)return true;
        float zmeczenie=.20f*cykl/Math.Max(1,cykle-1);
        return Wysilek<=1f-zmeczenie-(wTempie?0f:.15f);
    }

    // Sample the original pose only up to the sticking point. Hands, grip,
    // elbows, pedals and equipment all consume the same normalized progress.
    public const float CzasProby=1.75f;
    static float Ease(float x){x=Math.Max(0f,Math.Min(1f,x));return x*x*(3f-2f*x);}
    public float NieudanyRuch(float sekundy)
    {
        float zakres=NaSaniach?.12f:Math.Max(.17f,.46f-.3f*Math.Max(0f,Wysilek-1f));
        float wGore=Ease(sekundy/.58f);
        float wDol=Ease((sekundy-.90f)/.57f);
        return zakres*wGore*(1f-wDol);
    }
}
