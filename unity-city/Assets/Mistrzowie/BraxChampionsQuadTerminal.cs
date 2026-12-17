using UnityEngine;
using Wyniki = BraxChampionsWynikiKladow;

// Local to this paddock. No global changes to the seat or wallet systems.
public sealed class BraxChampionsQuadTerminal : MonoBehaviour, IBraxInterakcja
{
    public Vector3[] stanowiska = new Vector3[0];
    public BraxSeat[] krzesla = new BraxSeat[0];
    public Transform obiekt;
    public float skala = 1f;
    readonly BraxChampionsKlad[] flota = new BraxChampionsKlad[12];
    readonly Vector3[] start = new Vector3[12];
    static readonly string[] grupy = { "WYŚCIG", "OKRĄŻENIE", "SKOK" };
    static readonly string[] stacje = { "RECEPCJA", "WYNIKI", "WYNIKI", "WYPOŻYCZALNIA", "KATALOG" };
    static readonly Color tlo = new Color(.047f,.075f,.094f,.99f), karta = new Color(.101f,.148f,.176f);
    static readonly Color zloto = new Color(1f,.745f,.203f), tekst = new Color(.92f,.95f,.97f), mieta = new Color(.43f,.89f,.78f);
    int stanowisko = -1, wybor, grupa;
    bool ranking, zgoda;
    string info = "";
    BraxTouchControls ruch;
    AudioSource dol, gora;
    float odsluch = -10f;
    GUIStyle styl;
    void Start()
    {
        // BraxSeat.Nearest ignores elevation. Route only these seats through this
        // interaction, with a height gate and priority for the terminal at the desk.
        foreach (var s in krzesla) if (s) s.enabled = false;
        if (!obiekt) return;
        foreach (var q in obiekt.GetComponentsInChildren<BraxChampionsKlad>(true))
        {
            if (q.tylkoRywal || q.numerParku < 1 || q.numerParku > flota.Length) continue;
            int i=q.numerParku-1;
            flota[i]=q; start[i]=q.transform.position;
        }
    }
    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { Zamknij(); BraxInterakcje.Usun(this); }

    public static bool Blisko(Vector3 p, Vector3 cel, float k, float promien)
    {
        var d=p-cel;
        return Mathf.Abs(d.y)<1.45f*k && d.x*d.x+d.z*d.z<promien*promien*k*k;
    }
    int Pulpit(Vector3 p)
    {
        int best=-1; float dist=float.MaxValue;
        for(int i=0;i<stanowiska.Length;i++)
        {
            Vector3 at=stanowiska[i]; float d=(p-at).sqrMagnitude;
            if (d<dist && Blisko(p,at,skala,1.34f)) { best=i; dist=d; }
        }
        return best;
    }
    BraxSeat Mebel(Vector3 p)
    {
        BraxSeat best=null; float dist=float.MaxValue;
        if (stanowiska.Length==0 || (p-stanowiska[0]).sqrMagnitude>65f*65f*skala*skala) return null;
        foreach(var s in krzesla)
        {
            if(!s || s.Occupied || !s.gameObject.activeInHierarchy) continue;
            var at=s.transform.position; float d=(p-at).sqrMagnitude;
            if(d<dist && Blisko(p,at,skala,1.5f)) {best=s;dist=d;}
        }
        return best;
    }
    public string Kontekst(Vector3 p)
    {
        if (BraxChampionsKlad.Jedzie) return "";
        if (stanowisko>=0) return "ZAMKNIJ KOMPUTER";
        int i=Pulpit(p);
        if (i>=0) return "KOMPUTER · "+stacje[i];
        var s=Mebel(p); return s ? "USIĄDŹ · "+s.label : "";
    }
    public bool Wykonaj(Vector3 p)
    {
        if (stanowisko>=0) { Zamknij(); return true; }
        var g=BraxChampionsGry.Gracz;
        if (!g || g.seat || BraxChampionsKlad.Jedzie) return false;
        int i=Pulpit(p);
        if(i<0)
        {
            var s=Mebel(p); if(!s || !g.body) return false;
            s.Use(g); return true;
        }
        stanowisko=i; ranking=i==1 || i==2; zgoda=false; info="";
        g.MoveInput("0,0"); ruch=FindAnyObjectByType<BraxTouchControls>();
        if (ruch && ruch.enabled) ruch.enabled=false; else ruch=null;
        return true;
    }
    void Zamknij()
    {
        StopAudio(); zgoda=false; stanowisko=-1;
        if (ruch) ruch.enabled=true;
        ruch=null;
    }
    static string Miejsce(int i) => i<4 ? "Garaż  "+(i+1) : i<6 ? "Wejście  "+(i-3) : "Plac  "+(i-5);
    bool NaMiejscu(int i) => flota[i] && Blisko(start[i],flota[i].transform.position,skala,1.6f);
    bool Mozna(int i)
    {
        var q=flota[i];
        return q && q.isActiveAndEnabled && !q.tylkoRywal && !q.Zajety && !q.Wynajety && NaMiejscu(i);
    }
    string Status(int i)
    {
        var q=flota[i];
        if(!q || !q.isActiveAndEnabled || q.tylkoRywal) return "Niedostępny";
        if(q.Zajety) return "W trasie";
        if(q.Wynajety) return "Twój  ·  "+Mathf.CeilToInt(q.Pozostalo/60f)+" min";
        return NaMiejscu(i) ? "Dostępny" : "Poza stanowiskiem";
    }
    void StopAudio()
    {
        if(dol) dol.Stop(); if(gora) gora.Stop(); odsluch=-10f;
    }
    AudioSource Kanal(AudioClip klip, AudioSource z)
    {
        if (!z) z=gameObject.AddComponent<AudioSource>();
        z.playOnAwake=false; z.loop=true; z.clip=klip; z.spatialBlend=0f; z.volume=0f; z.Play();
        return z;
    }
    void Posluchaj(BraxChampionsKlad q)
    {
        StopAudio();
        if(!q.silnikWolne || !q.silnikJazda) { info="Brak nagrania tego egzemplarza"; return; }
        dol=Kanal(q.silnikWolne,dol); gora=Kanal(q.silnikJazda,gora); odsluch=Time.unscaledTime;
    }
    void Update()
    {
        if(stanowisko<0) return;
        var g=BraxChampionsGry.Gracz;
        if(!g || g.seat || BraxChampionsKlad.Jedzie || !Blisko(g.transform.position,stanowiska[stanowisko],skala,2f)
           || Input.GetKeyDown(KeyCode.Escape)) { Zamknij(); return; }
        float t=(Time.unscaledTime-odsluch)/4.25f;
        if(t>=1f) { if(odsluch>=0) StopAudio(); return; }
        float rpm=t<.25f ? .53f*Mathf.InverseLerp(.18f,.25f,t) : t<.66f ?
            Mathf.Lerp(.53f,1f,Mathf.InverseLerp(.25f,.66f,t)) : 1f-Mathf.InverseLerp(.66f,.90f,t);
        BraxChampionsKlad.GlosSilnika(dol,gora,rpm);
        float fade=Mathf.Clamp01(Mathf.Min(t*90f,(1f-t)*25f));
        if(dol) dol.volume*=fade; if(gora) gora.volume*=fade;
    }
    void Pole(Rect r, Color barwa)
    {
        var old=GUI.color; GUI.color=barwa; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=old;
    }
    void Napis(Rect r,string napis,int roz,Color barwa,bool center=false)
    {
        styl.fontSize=roz; styl.normal.textColor=barwa;
        styl.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.Label(r,napis,styl);
    }
    bool Klawisz(Rect r,string napis,bool mocny=false)
    {
        Pole(r,mocny?zloto:karta);
        Napis(r,napis,19,mocny?tlo:tekst,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void OnGUI()
    {
        if(stanowisko<0) return;
        if(styl==null) styl=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
        var mac=GUI.matrix; int warstwa=GUI.depth; GUI.depth=-1500;
        var safe=Screen.safeArea;
        float m=Mathf.Min(safe.width/1140f,safe.height/654f);
        if(m<=0f){GUI.depth=warstwa;return;}
        try
        {
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.center.x-560f*m,Screen.height-safe.center.y-317f*m,0f),Quaternion.identity,new Vector3(m,m,1f));
            Pole(new Rect(0,0,1120,634),tlo);
            Napis(new Rect(28,12,415,61),"QUAD PARK   /   "+stacje[stanowisko],21,tekst);
            if(Klawisz(new Rect(450,15,194,54),"WYNAJEM",!ranking)){ranking=false;zgoda=false;info="";}
            if(Klawisz(new Rect(654,15,194,54),"TOP 10",ranking)){ranking=true;zgoda=false;StopAudio();}
            if(Klawisz(new Rect(920,15,174,54),"ZAMKNIJ")){Zamknij();return;}
            if(ranking) WynikiToru(); else Katalog();
        }
        finally { GUI.matrix=mac; GUI.depth=warstwa; }
    }
    void WynikiToru()
    {
        for(int j=0;j<3;j++) if(Klawisz(new Rect(28+358*j,86,348,51),grupy[j],grupa==j)) grupa=j;
        var typ=(Wyniki.Rodzaj)grupa; var lista=Wyniki.Lista(typ);
        Napis(new Rect(42,140,980,38),"MIEJSCE             KIEROWCA                       QUAD                                     WYNIK                      DATA",16,mieta);
        if(lista.Count==0) Napis(new Rect(40,288,1040,48),"Brak zapisanych wyników w tej kategorii",24,tekst,true);
        for(int i=0;i<lista.Count && i<10;i++)
        {
            var w=lista[i]; float y=180+i*43;
            if(i%2==0) Pole(new Rect(28,y,1064,42),karta);
            Napis(new Rect(46,y,85,42),(i+1).ToString("D2"),20,i<3?zloto:tekst);
            Napis(new Rect(190,y,200,42),w.kto,20,tekst);
            Napis(new Rect(435,y,275,42),w.klad,20,tekst);
            Napis(new Rect(724,y,200,42),Wyniki.Wartosc(typ,w.w),20,mieta);
            Napis(new Rect(966,y,115,42),w.data,19,tekst);
        }
    }
    void Katalog()
    {
        for(int i=0;i<flota.Length;i++)
        {
            float x=26+310*(i/6),y=90+87*(i%6);
            var q=flota[i]; Rect a=new Rect(x,y,300,78);
            Pole(a,karta); if(i==wybor) Pole(new Rect(x,y,5,78),zloto);
            Napis(new Rect(x+14,y+6,280,32),q ? q.modelParku+"  ·  "+Wyniki.Kolor(q) : "—",18,i==wybor?zloto:tekst);
            Napis(new Rect(x+14,y+39,282,29),Miejsce(i)+"   /   "+Status(i),15,mieta);
            if(GUI.Button(a,GUIContent.none,GUIStyle.none)) { wybor=i;zgoda=false;info="";StopAudio(); }
        }
        var k=flota[wybor]; if (!k) {Napis(new Rect(675,129,400,60),"Model niedostępny",22,tekst);return;}
        Napis(new Rect(665,90,415,55),k.modelParku+"   "+Wyniki.Kolor(k),28,zloto);
        Napis(new Rect(665,152,415,43),(k.naprzod4x4?"4×4":"Napęd na tył")+"   /   "+Mathf.RoundToInt(k.vMaxKmh)+" km/h",22,tekst);
        var g=BraxChampionsGry.Gracz;
        float dist=g ? Vector3.Distance(g.transform.position,k.transform.position)/skala : 0f;
        Napis(new Rect(665,197,415,45),(NaMiejscu(wybor)?Miejsce(wybor):"Poza stanowiskiem")+"    ·    "+Mathf.RoundToInt(dist)+" m",21,mieta);
        if(Klawisz(new Rect(665,260,424,64),odsluch>=0?"ZATRZYMAJ":"POSŁUCHAJ SILNIKA"))
        { if(odsluch>=0)StopAudio();else Posluchaj(k); }
        string cena=BraxChampionsKlad.CenaWynajmu+" zł  /  "+Mathf.RoundToInt(BraxChampionsKlad.CzasWynajmu/60f)+" min";
        Napis(new Rect(665,341,422,49),cena,26,tekst);
        Napis(new Rect(665,399,425,48),string.IsNullOrEmpty(info)?Status(wybor):info,19,mieta);
        if(Mozna(wybor))
        {
            if(Klawisz(new Rect(665,465,424,68),zgoda?"POTWIERDZAM  ·  "+cena:"WYNAJMIJ",true))
            {
                if(!zgoda) zgoda=true;
                else
                {
                    zgoda=false;
                    if(Mozna(wybor) && k.Oplac()) info="Opłacono  ·  "+Miejsce(wybor);
                    else info="Sprawdź saldo i dostępność";
                }
            }
            if(zgoda && Klawisz(new Rect(665,544,424,60),"ANULUJ")) zgoda=false;
        }
        else if(k.Wynajety)
        {
            Napis(new Rect(665,462,426,48),"Podejdź do quada i wybierz WSIĄDŹ.",18,tekst);
            if(Klawisz(new Rect(665,536,424,63),"ZAMKNIJ I IDŹ DO QUADA",true))
            {Zamknij();BraxChampionsGry.Pokaz(k.modelParku+" · "+Wyniki.Kolor(k)+" · "+(NaMiejscu(wybor)?Miejsce(wybor):"Poza stanowiskiem"),5f);}
        }
    }
}
