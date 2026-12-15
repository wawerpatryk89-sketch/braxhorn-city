using System;
using UnityEngine;

// One physical 16:9 board. The photo and headings are artwork; every result is
// read from the same persisted record as the day, sparrings and tournament.
public sealed class BraxObozTablica : MonoBehaviour, IBraxInterakcja
{
    public BraxGymPlayer gracz;
    public BraxObozLiga liga;
    public Renderer ekran;
    public TextMesh[] pola=new TextMesh[50];
    public TextMesh termin,stopka,liderDnia,liderTygodnia;
    public float promien=6f,coIle=10f;
    public static bool Otwarta {get;private set;}
    public Vector3 SrodekEkranu=>transform.TransformPoint(Punkt(1920,1080));
    public Vector2 RozmiarEkranu=>new Vector2(4.8f*Mathf.Abs(transform.lossyScale.x),2.7f*Mathf.Abs(transform.lossyScale.y));
    public int PlanszaDnia {get;private set;}=-1;
    public bool PokazDnia=>PlanszaDnia>=0;
    public int LiczbaPlanszDnia=>PokazDnia?programDnia.Length+1:0;
    int[] programDnia;
    BraxLigaTabela ligaPokazu;
    int kategoria,dzien=1,strona;
    bool wglad,archiwum,werdykty,brudna=true;
    float nastepna;
    Texture2D plansza,tloGeneralnej;
    Material ekranRuntime;
    string zasob="";
    Vector2 scroll;
    BraxObozWidokTablicy.Widok widok;
    static readonly float[] Kolumny={1120,1300,2230,2950,3696};
    static readonly float[] KolumnyPar={1120,1390,2080,2770,3120,3696};
    static readonly Color Zloto=new Color(.84f,.72f,.46f),Biel=new Color(.94f,.95f,.95f);
    BraxLigaTabela T=>archiwum&&BraxObozPlan.Poprzednia!=null?BraxObozPlan.Poprzednia:BraxObozPlan.Liga;

    void OnEnable(){BraxInterakcje.Dodaj(this);BraxObozPlan.Zmiana+=Zmiana;Font.textureRebuilt+=FontOdnowiony;brudna=true;}
    void Start()
    {
        dzien=BraxObozPlan.Dzien;nastepna=Time.unscaledTime+coIle;
        if(ekran&&ekran.sharedMaterial){ekranRuntime=new Material(ekran.sharedMaterial);ekran.sharedMaterial=ekranRuntime;}
        if(!BraxObozWidokTablicy.MaDane(T,kategoria,dzien))NastepnaZapisana();
        Odswiez();
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);BraxObozPlan.Zmiana-=Zmiana;Font.textureRebuilt-=FontOdnowiony;
        if(wglad){wglad=false;Otwarta=false;}
        PlanszaDnia=-1;programDnia=null;ligaPokazu=null;
        if(plansza&&plansza.streamingMipmaps)plansza.ClearRequestedMipmapLevel();
    }
    void OnDestroy()
    {
        if(ekranRuntime){ekranRuntime.mainTexture=null;Destroy(ekranRuntime);}
        if(plansza&&plansza!=tloGeneralnej)Resources.UnloadAsset(plansza);
        if(tloGeneralnej)Destroy(tloGeneralnej);
    }
    void Zmiana(){brudna=true;}
    void FontOdnowiony(Font font)
    {
        if(!termin||termin.font!=font)return;
        var renderer=termin.GetComponent<MeshRenderer>();
        if(renderer&&renderer.sharedMaterial)renderer.sharedMaterial.mainTexture=font.material.mainTexture;
    }
    void NastepnaZapisana()
    {
        int poprzednia=kategoria;kategoria=-1;strona=0;
        for(int i=1;i<=BraxObozWidokTablicy.Kategorie;i++)
        {
            int k=(poprzednia+i)%BraxObozWidokTablicy.Kategorie;
            if(BraxObozWidokTablicy.MaDane(BraxObozPlan.Liga,k,BraxObozPlan.Dzien)){kategoria=k;break;}
        }
    }
    void Update()
    {
        if(PokazDnia)
        {
            if(ligaPokazu!=BraxObozPlan.Liga||dzien!=BraxObozPlan.Dzien)ZakonczPokazDnia();
            else if(brudna&&gracz&&!gracz.Paused)Odswiez();
            return;
        }
        if(wglad&&(BraxObozPlan.TablicaCzeka||BraxObozPlan.WerdyktyCzekaja))Zamknij();
        // Back/Escape belongs to the normal pause menu. The board remains open
        // behind it and resumes with the same category after returning.
        if(!wglad&&(Time.unscaledTime>=nastepna||dzien!=BraxObozPlan.Dzien||archiwum))
        {
            if(!archiwum&&dzien==BraxObozPlan.Dzien&&widok!=null&&strona+1<widok.strony)strona++;
            else NastepnaZapisana();
            dzien=BraxObozPlan.Dzien;archiwum=false;brudna=true;nastepna=Time.unscaledTime+coIle;
        }
        if(brudna)Odswiez();
    }
    public string Kontekst(Vector3 p)
    {
        if(PokazDnia||!gracz||!gracz.ready||gracz.Paused||wglad||Otwarta||BraxEkranStartowy.Czeka||BraxObozInstrukcja.Trwa||BraxMinigra.Trwa||BraxObozWalka.Trwa||
            BraxObozCwiczenie.Trwa||BraxObozWahadlo.Trwa||BraxObozWyscig.Trwa||BraxObozBieznia.Trwa||liga&&liga.ZbiorkaTrwa)return "";
        var q=transform.InverseTransformPoint(p);
        if(q.z>.3f)return ""; // Read from the screen side, never through its back.
        var d=p-transform.position;d.y=0f;
        if(d.sqrMagnitude>promien*promien)return "";
        return BraxObozPlan.TablicaCzeka||BraxObozPlan.WerdyktyCzekaja?"":"TABLICA · WYNIKI I SPARINGI";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        wglad=true;Otwarta=true;archiwum=false;dzien=BraxObozPlan.Dzien;
        if(kategoria<0)kategoria=(int)BraxLigaTabela.Proba.Petla;
        werdykty=false;scroll=Vector2.zero;
        if(Odswiez())return true;
        wglad=Otwarta=false;return false;
    }
    public void Zamknij()
    {
        wglad=false;Otwarta=false;werdykty=false;brudna=true;nastepna=Time.unscaledTime+coIle;
        if(plansza&&plansza.streamingMipmaps)plansza.ClearRequestedMipmapLevel();
        BraxObozPlan.ZapiszTeraz();
    }
    // The coach alone commits the day after the presentation. The physical
    // board never owns the modal input lock and cannot award points.
    public bool RozpocznijPokazDnia()
    {
        if(!isActiveAndEnabled||!gracz||!gracz.ready||gracz.Paused||BraxEkranStartowy.Czeka||
            !ekran||!ekranRuntime||!termin||!liderDnia||!liderTygodnia||!stopka||
            pola==null||pola.Length<50||Array.Exists(pola,t=>!t))return false;
        if(PokazDnia)return ligaPokazu==BraxObozPlan.Liga&&dzien==BraxObozPlan.Dzien;
        bool werdykt=BraxObozPlan.WerdyktyCzekaja;
        if(!werdykt&&!BraxObozPlan.TablicaCzeka)return false;
        if(wglad)Zamknij();
        if(Otwarta||BraxObozPlan.Liga.N!=BraxObozWidokTablicy.Wiersze)return false;
        ligaPokazu=BraxObozPlan.Liga;dzien=BraxObozPlan.Dzien;
        programDnia=werdykt?Array.Empty<int>():BraxObozWidokTablicy.KategorieDnia(ligaPokazu,dzien);
        archiwum=werdykty=false;strona=0;kategoria=-1;PlanszaDnia=0;
        if(Odswiez())return true;
        ZakonczPokazDnia();return false;
    }
    public bool PokazPlanszeDnia(int indeks)
    {
        if(!PokazDnia||indeks<0||indeks>=LiczbaPlanszDnia||!gracz||gracz.Paused||
            ligaPokazu!=BraxObozPlan.Liga||dzien!=BraxObozPlan.Dzien)return false;
        if(PlanszaDnia==indeks&&!brudna)return true;
        int stara=kategoria;
        kategoria=indeks==0?-1:programDnia[indeks-1];strona=0;
        if(!Odswiez()){kategoria=stara;return false;}
        PlanszaDnia=indeks;return true;
    }
    public void ZakonczPokazDnia()
    {
        if(!PokazDnia)return;
        PlanszaDnia=-1;programDnia=null;ligaPokazu=null;
        nastepna=Time.unscaledTime+coIle;
        if(plansza&&plansza.streamingMipmaps)plansza.ClearRequestedMipmapLevel();
    }
    void Zmien(int krok)
    {kategoria=(kategoria+krok+BraxObozWidokTablicy.Kategorie)%BraxObozWidokTablicy.Kategorie;strona=0;brudna=true;}

    public static Vector3 Punkt(float x,float y)=>new Vector3((x/3840f-.5f)*4.8f,2.25f+(.5f-y/2160f)*2.7f,-.187f);
    static void Wpisz(TextMesh t,string value,float width,float size=.009f)
    {
        if(!t)return;t.text=value??"";t.characterSize=size;
        if(!t.font||string.IsNullOrEmpty(t.text))return;
        t.font.RequestCharactersInTexture(t.text,t.fontSize,t.fontStyle);
        float advance=0,max=0;
        foreach(char c in t.text)
        {
            if(c=='\n'){max=Mathf.Max(max,advance);advance=0;continue;}
            if(t.font.GetCharacterInfo(c,out var g,t.fontSize,t.fontStyle))advance+=g.advance;
        }
        max=Mathf.Max(max,advance)*size/10f;
        if(max>width)t.characterSize*=width/max;
    }
    // The authored category images include permanent headings. The general
    // standings use their own 16:9 backdrop and the same live TextMesh cells.
    static Texture2D TloKlasyfikacji()
    {
        const int w=2048,h=1152;
        var pix=new Color32[w*h];
        void Pas(int x,int y,int szer,int wys,Color32 kolor)
        {
            for(int r=y;r<y+wys;r++)Array.Fill(pix,kolor,(h-1-r)*w+x,szer);
        }
        var zloto=new Color32(220,183,111,255);
        Pas(0,0,w,h,new Color32(10,20,32,255));
        Pas(0,0,548,h,new Color32(20,39,56,255));
        Pas(0,0,548,12,zloto);
        Pas(44,214,460,2,new Color32(74,96,115,255));
        Pas(44,822,460,2,new Color32(74,96,115,255));
        Pas(596,146,1404,3,zloto);
        for(int r=0;r<10;r++)
        {
            int y=222+r*84;
            Pas(596,y,1404,80,r%2==0?new Color32(28,45,62,255):new Color32(19,33,49,255));
            Pas(596,y,7,80,r==0?zloto:r==1?new Color32(179,196,211,255):
                r==2?new Color32(182,124,89,255):new Color32(59,84,103,255));
        }
        var t=new Texture2D(w,h,TextureFormat.RGBA32,true){name="Obóz · klasyfikacja tygodnia"};
        t.SetPixels32(pix);t.Apply(true,true);return t;
    }
    void Klasyfikacja()
    {
        // Coordinates here refer to the 2048 × 1152 backdrop. Reuse the ten
        // spare fifth-column meshes for titles rather than creating new objects.
        void Pole(TextMesh t,float x,float y,float szer,string tekst,float skala,Color kolor)
        {
            t.gameObject.SetActive(true);t.transform.localPosition=Punkt(x*1.875f,y*1.875f);
            t.color=kolor;Wpisz(t,tekst,szer*4.8f/2048f,skala);
        }
        var jasne=new Color(.70f,.80f,.88f);
        float[] x={716,1050,1466,1826},szer={188,426,352,312};
        string[] naglowki={"MIEJSCE","ZAWODNIK","BIEG DNIA","PUNKTY"};
        Pole(termin,1298,82,1370,widok.tytul,.014f,Biel);
        for(int c=0;c<4;c++)Pole(pola[5*c+4],x[c],186,szer[c],naglowki[c],.0063f,jasne);
        int graczWiersz=Array.IndexOf(widok.uczestnicy,T.zawodnik);
        for(int r=0;r<10;r++)for(int c=0;c<4;c++)
            Pole(pola[5*r+c],x[c],262+r*84,szer[c],widok.pola[r,c],.0088f,graczWiersz==r?Zloto:Biel);
        Pole(pola[24],274,94,468,"BRAXHORN",.0135f,Zloto);
        Pole(pola[29],274,163,462,"OBÓZ "+T.edycja+"   /   DZIEŃ "+dzien+" Z 7",.0062f,Biel);
        Pole(pola[34],274,313,460,"TWOJE MIEJSCE",.0077f,jasne);
        Pole(pola[39],274,478,444,graczWiersz<0?"—":widok.pola[graczWiersz,0],.039f,Zloto);
        Pole(pola[44],274,637,462,graczWiersz<0?"":widok.pola[graczWiersz,1],.0138f,Biel);
        Pole(pola[49],274,741,452,graczWiersz<0?"":widok.pola[graczWiersz,3],.011f,Zloto);
        Pole(liderDnia,274,902,454,"TWÓJ BIEG DNIA",.007f,jasne);
        Pole(liderTygodnia,274,1005,458,graczWiersz<0?"—":widok.pola[graczWiersz,2],.012f,Biel);
        string opis=PokazDnia&&dzien<=5?"Stan przed zamknięciem planu dnia":"Punkty ligi z zapisanych wyników";
        Pole(stopka,1298,1107,1390,opis+(widok.symulacja?"   ·   * Uwzględnia symulacje rywali":""),.0058f,jasne);
    }
    bool Odswiez()
    {
        brudna=false;if(archiwum&&BraxObozPlan.Poprzednia==null)archiwum=false;
        bool dzienny=PokazDnia||!wglad&&!archiwum&&dzien>0;
        var nowy=kategoria<0?BraxObozWidokTablicy.Generalna(T,dzien):
            BraxObozWidokTablicy.Czytaj(T,kategoria,dzien,strona,dzienny);
        if(zasob!=nowy.zasob||!plansza)
        {
            // Assign the new image only after loading succeeds. Never flash a
            // blank screen or reuse the previous category with different data.
            var kolejna=kategoria<0?TloKlasyfikacji():Resources.Load<Texture2D>("Oboz/TablicaPlansze/"+nowy.zasob);
            if(!kolejna){Debug.LogError("OBOZ_TABLICA brak gotowej planszy "+nowy.zasob,this);return false;}
            var old=plansza;
            plansza=kolejna;zasob=nowy.zasob;
            if(ekranRuntime)ekranRuntime.mainTexture=plansza;
            if(old&&old!=plansza)
            {
                if(old.streamingMipmaps)old.ClearRequestedMipmapLevel();
                if(old==tloGeneralnej){Destroy(tloGeneralnej);tloGeneralnej=null;}
                else Resources.UnloadAsset(old);
            }
            if(kategoria<0)tloGeneralnej=plansza;
        }
        widok=nowy;strona=widok.strona;
        if(plansza.streamingMipmaps)
        {if(wglad||PokazDnia)plansza.requestedMipmapLevel=0;else plansza.ClearRequestedMipmapLevel();}
        if(kategoria<0){Klasyfikacja();return true;}
        if(termin){termin.transform.localPosition=Punkt(2408,338);termin.color=Biel;}
        if(liderDnia){liderDnia.transform.localPosition=Punkt(2408,1898);liderDnia.color=Zloto;}
        if(liderTygodnia){liderTygodnia.transform.localPosition=Punkt(2408,1954);liderTygodnia.color=Biel;}
        if(stopka){stopka.transform.localPosition=Punkt(2408,2080);stopka.color=Biel;}
        var cols=widok.kolumny==5?KolumnyPar:Kolumny;
        for(int r=0;r<10;r++)for(int c=0;c<5;c++)
        {
            int i=r*5+c;if(pola==null||i>=pola.Length||!pola[i])continue;
            var t=pola[i];t.gameObject.SetActive(c<widok.kolumny);
            if(c>=widok.kolumny)continue;
            t.transform.localPosition=Punkt((cols[c]+cols[c+1])*.5f,596+132*r);
            t.color=widok.uczestnicy[r]==T.zawodnik?Zloto:Biel;
            Wpisz(t,widok.pola[r,c],(cols[c+1]-cols[c]-60)/3840f*4.8f);
        }
        Wpisz(termin,"OBÓZ "+T.edycja+"   ·   "+(dzien==0?"CAŁY TYDZIEŃ":"DZIEŃ "+dzien+" / 7")+
            (dzienny&&widok.kolumny==4?"   ·   MIEJSCA DNIA":"")+(archiwum?"   ·   ARCHIWUM":"")+(widok.strony>1?"   ·   STRONA "+(strona+1)+" / "+widok.strony:""),3.1f,.0065f);
        Wpisz(liderDnia,"NAJLEPSZY DNIA: "+(dzien==0?"WYBIERZ DZIEŃ 1–7":widok.liderDnia.Replace("\n","   ·   ")),3.1f,.0047f);
        Wpisz(liderTygodnia,"NAJLEPSZY TYGODNIA: "+widok.liderTygodnia.Replace("\n","   ·   "),3.1f,.0047f);
        Wpisz(stopka,widok.symulacja?"* Wynik symulacji rywali. Pozostałe wyniki po zakończonych próbach.":"",3.2f,.004f);
        return true;
    }

    static void Napis(Rect r,string value,int size,bool bold=false,TextAnchor anchor=TextAnchor.MiddleCenter)
    {BraxGui.Napis(r,value,BraxGui.Styl(size,bold,anchor,true),Biel);}
    static bool Guzik(Rect r,string text,int size,bool active=false)
    {
        if(Event.current.type==EventType.Repaint)
        {BraxGui.Zaokraglony(r,8,active?BraxGui.AkcentCiemny:BraxGui.SzkloMocne);Napis(r,text,size,active);}
        return BraxDotyk.Klik(r);
    }
    void OnGUI()
    {
        if(PokazDnia||!wglad||widok==null||!gracz||!gracz.ready||gracz.Paused||BraxEkranStartowy.Czeka)return;
        GUI.depth=-75;var safe=BraxGui.BezpiecznyProstokat();float s=Mathf.Min(safe.width,safe.height);
        int f=Mathf.Max(13,Mathf.RoundToInt(s*.025f));
        var panel=new Rect(safe.x+s*.015f,safe.y+s*.015f,safe.width-s*.03f,safe.height-s*.03f);
        if(Event.current.type==EventType.Repaint)
        {GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.blackTexture);BraxGui.Zaokraglony(panel,12,BraxGui.Panel);}
        float h=s*.068f,pad=s*.015f;
        Napis(new Rect(panel.x+pad,panel.y+pad,panel.width-s*.40f,h),"BRAXHORN CAMP · TABLICA WYNIKÓW",f+2,true,TextAnchor.MiddleLeft);
        if(Guzik(new Rect(panel.xMax-s*.25f,panel.y+pad,s*.23f,h),"ZAMKNIJ",f)){Zamknij();return;}
        float y=panel.y+pad+h+pad;
        if(werdykty){Werdykty(panel,y,h,pad,f);return;}
        float w=panel.width-2*pad;
        if(Guzik(new Rect(panel.x+pad,y,h,h),"‹",f+4))Zmien(-1);
        Napis(new Rect(panel.x+pad+h,y,w-2*h,h),widok.tytul,f,true);
        if(Guzik(new Rect(panel.xMax-pad-h,y,h,h),"›",f+4))Zmien(1);
        y+=h+pad;
        float bw=(w-9*pad)/10f;
        for(int i=1;i<=7;i++)if(Guzik(new Rect(panel.x+pad+(i-1)*(bw+pad),y,bw,h),"D"+i,f,dzien==i))
        {dzien=i;strona=0;brudna=true;}
        if(Guzik(new Rect(panel.x+pad+7*(bw+pad),y,bw*1.5f,h),"TYDZIEŃ",f,dzien==0))
        {dzien=0;strona=0;brudna=true;}
        if(BraxObozPlan.Poprzednia!=null&&Guzik(new Rect(panel.xMax-pad-bw*1.5f,y,bw*1.5f,h),archiwum?"BIEŻĄCY":"ARCHIWUM",f,archiwum))
        {archiwum=!archiwum;strona=0;brudna=true;}
        y+=h+pad;
        float footer=2*h+3*pad;
        var area=new Rect(panel.x+pad,y,w,panel.yMax-y-footer);
        if(area.width/Mathf.Max(1,area.height)>1.45f)Plansza(area,f);else TabelaTelefon(area,f);
        y=panel.yMax-footer+pad;
        string info=(dzien==0?"CAŁY TYDZIEŃ":"DZIEŃ "+dzien)+"   ·   OBÓZ "+T.edycja+
            (widok.symulacja?"   ·   * SYMULACJA RYWALI":"");
        Napis(new Rect(panel.x+pad,y,w,h),info,f-1);
        y+=h+pad;
        if(widok.strony>1)
        {
            if(Guzik(new Rect(panel.x+pad,y,2*h,h),"‹ PARY",f)){strona=(strona-1+widok.strony)%widok.strony;brudna=true;}
            Napis(new Rect(panel.x+pad+2*h,y,w-4*h,h),(strona+1)+" / "+widok.strony,f);
            if(Guzik(new Rect(panel.xMax-pad-2*h,y,2*h,h),"PARY ›",f)){strona=(strona+1)%widok.strony;brudna=true;}
        }
        else if(!archiwum&&BraxObozPlan.Dzien>=6&&Guzik(new Rect(panel.x+pad,y,w,h),"WERDYKTY PIĘCIU DNI TRENINGU",f))
        {werdykty=true;scroll=Vector2.zero;}
    }
    void Plansza(Rect area,int f)
    {
        float w=Mathf.Min(area.width,area.height*16f/9f),h=w*9f/16f;
        var r=new Rect(area.center.x-w*.5f,area.center.y-h*.5f,w,h);
        if(Event.current.type!=EventType.Repaint)return;
        if(plansza)GUI.DrawTexture(r,plansza,ScaleMode.StretchToFill,false);
        var cols=widok.kolumny==5?KolumnyPar:Kolumny;
        for(int i=0;i<10;i++)for(int c=0;c<widok.kolumny;c++)
            Napis(new Rect(r.x+w*cols[c]/3840f,r.y+h*(530+i*132)/2160f,w*(cols[c+1]-cols[c])/3840f,h*132/2160f),
                widok.pola[i,c],Mathf.Max(11,Mathf.RoundToInt(w*47/3840f)),widok.uczestnicy[i]==T.zawodnik);
        Napis(new Rect(r.x+w*1120/3840f,r.y+h*306/2160f,w*2576/3840f,h*60/2160f),termin?termin.text:"",Mathf.Max(10,f-3));
        Napis(new Rect(r.x+w*1120/3840f,r.y+h*1872/2160f,w*2576/3840f,h*50/2160f),liderDnia?liderDnia.text:"",Mathf.Max(10,f-3));
        Napis(new Rect(r.x+w*1120/3840f,r.y+h*1928/2160f,w*2576/3840f,h*50/2160f),liderTygodnia?liderTygodnia.text:"",Mathf.Max(10,f-3));
    }
    void TabelaTelefon(Rect area,int f)
    {
        bool pary=widok.kolumny==5;
        float[] cols=pary?new[]{0f,.10f,.33f,.56f,.71f,1f}:new[]{0f,.08f,.42f,.69f,1f};
        string[] labels=pary?new[]{"D/R","A","B","RUNDY","WYGRYWA"}:new[]{"M.","ZAWODNIK","DZIEŃ","TYDZIEŃ"};
        float h=area.height/13;
        for(int c=0;c<widok.kolumny;c++)Napis(new Rect(area.x+cols[c]*area.width,area.y,(cols[c+1]-cols[c])*area.width,h),labels[c],f-2,true);
        for(int i=0;i<10;i++)
        {
            var row=new Rect(area.x,area.y+(i+1)*h,area.width,h);
            if(Event.current.type==EventType.Repaint)BraxGui.Zaokraglony(row,2,i%2==0?BraxGui.SzkloMocne:BraxGui.Panel);
            for(int c=0;c<widok.kolumny;c++)Napis(new Rect(row.x+cols[c]*row.width,row.y,(cols[c+1]-cols[c])*row.width,h),widok.pola[i,c],f-2,widok.uczestnicy[i]==T.zawodnik);
        }
        Napis(new Rect(area.x,area.y+11*h,area.width,h),liderDnia?liderDnia.text:"",f-2);
        Napis(new Rect(area.x,area.y+12*h,area.width,h),liderTygodnia?liderTygodnia.text:"",f-2);
    }
    void Werdykty(Rect panel,float y,float h,float pad,int f)
    {
        Napis(new Rect(panel.x+pad,y,panel.width-2*pad,h),"NAJLEPSI W KAŻDEJ KATEGORII · DNI 1–5",f,true);y+=h+pad;
        float row=h*1.65f;
        var area=new Rect(panel.x+pad,y,panel.width-2*pad,panel.yMax-y-h-3*pad);
        scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,area.width-22,27*row));
        for(int i=0;i<27;i++)
        {
            var r=new Rect(0,i*row,area.width-22,row-pad);
            if(Event.current.type==EventType.Repaint)BraxGui.Zaokraglony(r,6,BraxGui.SzkloMocne);
            Napis(new Rect(pad,r.y,r.width*.40f,row-pad),BraxLigaTabela.Nazwy[i],f,true,TextAnchor.MiddleLeft);
            Napis(new Rect(r.width*.42f,r.y,r.width*.56f,row-pad),BraxObozPlan.Werdykt((BraxLigaTabela.Proba)i),f,false);
        }
        GUI.EndScrollView();
        y=panel.yMax-h-pad;
        if(Guzik(new Rect(panel.x+pad,y,panel.width-2*pad,h),"WRÓĆ DO TABLICY",f)){werdykty=false;brudna=true;}
    }
}
