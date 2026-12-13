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
    int kategoria,dzien=1,strona;
    bool wglad,archiwum,werdykty,brudna=true;
    float nastepna;
    Texture2D plansza;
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
        Odswiez();
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);BraxObozPlan.Zmiana-=Zmiana;Font.textureRebuilt-=FontOdnowiony;
        if(wglad){wglad=false;Otwarta=false;}
        if(plansza&&plansza.streamingMipmaps)plansza.ClearRequestedMipmapLevel();
    }
    void OnDestroy()
    {
        if(ekranRuntime){ekranRuntime.mainTexture=null;Destroy(ekranRuntime);}
        if(plansza)Resources.UnloadAsset(plansza);
    }
    void Zmiana(){brudna=true;}
    void FontOdnowiony(Font font)
    {
        if(!termin||termin.font!=font)return;
        var renderer=termin.GetComponent<MeshRenderer>();
        if(renderer&&renderer.sharedMaterial)renderer.sharedMaterial.mainTexture=font.material.mainTexture;
    }
    void Update()
    {
        // Back/Escape belongs to the normal pause menu. The board remains open
        // behind it and resumes with the same category after returning.
        if(!wglad&&Time.unscaledTime>=nastepna)
        {
            if(widok!=null&&widok.strony>1&&strona+1<widok.strony)strona++;
            else{kategoria=(kategoria+1)%BraxObozWidokTablicy.Kategorie;strona=0;}
            dzien=BraxObozPlan.Dzien;archiwum=false;brudna=true;nastepna=Time.unscaledTime+coIle;
        }
        if(brudna)Odswiez();
    }
    public string Kontekst(Vector3 p)
    {
        if(!gracz||!gracz.ready||gracz.Paused||wglad||Otwarta||BraxEkranStartowy.Czeka||BraxObozInstrukcja.Trwa||BraxMinigra.Trwa||BraxObozWalka.Trwa||
            BraxObozCwiczenie.Trwa||BraxObozWahadlo.Trwa||BraxObozWyscig.Trwa||BraxObozBieznia.Trwa||liga&&liga.ZbiorkaTrwa)return "";
        var q=transform.InverseTransformPoint(p);
        if(q.z>.3f)return ""; // Read from the screen side, never through its back.
        var d=p-transform.position;d.y=0f;
        if(d.sqrMagnitude>promien*promien)return "";
        return BraxObozPlan.WerdyktyCzekaja?"TABLICA · WERDYKTY PRZED TURNIEJEM":"TABLICA · WYNIKI I SPARINGI";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        wglad=true;Otwarta=true;archiwum=false;dzien=BraxObozPlan.Dzien;
        werdykty=BraxObozPlan.WerdyktyCzekaja;scroll=Vector2.zero;brudna=true;
        return true;
    }
    public void Zamknij()
    {
        wglad=false;Otwarta=false;werdykty=false;nastepna=Time.unscaledTime+coIle;
        if(plansza&&plansza.streamingMipmaps)plansza.ClearRequestedMipmapLevel();
        BraxObozPlan.ZapiszTeraz();
    }
    // Both the screen button and editor review use the same gated action.
    // Reading another day or an archive cannot accept today's results.
    public bool PotwierdzDzien()
    {
        if(!wglad||widok==null||!gracz||!gracz.ready||gracz.Paused||BraxEkranStartowy.Czeka||
            werdykty||archiwum||dzien!=BraxObozPlan.Dzien||!BraxObozPlan.TablicaCzeka)return false;
        if(!BraxObozPlan.ZatwierdzDzien())return false;
        brudna=true;Zamknij();return true;
    }
    public bool PotwierdzWerdykty()
    {
        if(!wglad||widok==null||!gracz||!gracz.ready||gracz.Paused||BraxEkranStartowy.Czeka||
            !werdykty||archiwum||!BraxObozPlan.WerdyktyCzekaja)return false;
        if(!BraxObozPlan.ZatwierdzWerdykty())return false;
        werdykty=false;kategoria=27;brudna=true;return true;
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
    void Odswiez()
    {
        brudna=false;if(archiwum&&BraxObozPlan.Poprzednia==null)archiwum=false;
        widok=BraxObozWidokTablicy.Czytaj(T,kategoria,dzien,strona);strona=widok.strona;
        if(zasob!=widok.zasob)
        {
            var old=plansza;
            plansza=Resources.Load<Texture2D>("Oboz/TablicaPlansze/"+widok.zasob);zasob=widok.zasob;
            if(ekranRuntime)ekranRuntime.mainTexture=plansza;
            if(old&&old!=plansza)Resources.UnloadAsset(old);
            if(!plansza)Debug.LogError("OBOZ_TABLICA brak gotowej planszy "+zasob,this);
        }
        // The same texture serves a world renderer and direct-screen UI. While
        // inspecting it, request the full mip explicitly; return control to the
        // world renderer/camera after closing. Only this one page is resident.
        if(plansza&&plansza.streamingMipmaps)
        {if(wglad)plansza.requestedMipmapLevel=0;else plansza.ClearRequestedMipmapLevel();}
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
            (archiwum?"   ·   ARCHIWUM":"")+(widok.strony>1?"   ·   STRONA "+(strona+1)+" / "+widok.strony:""),3.1f,.0065f);
        Wpisz(liderDnia,"NAJLEPSZY DNIA: "+(dzien==0?"WYBIERZ DZIEŃ 1–7":widok.liderDnia.Replace("\n","   ·   ")),3.1f,.0047f);
        Wpisz(liderTygodnia,"NAJLEPSZY TYGODNIA: "+widok.liderTygodnia.Replace("\n","   ·   "),3.1f,.0047f);
        Wpisz(stopka,widok.symulacja?"* Wynik symulacji rywali. Pozostałe wyniki po zakończonych próbach.":"",3.2f,.004f);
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
        if(!wglad||widok==null||!gracz||!gracz.ready||gracz.Paused||BraxEkranStartowy.Czeka)return;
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
        bool przyjmij=!archiwum&&dzien==BraxObozPlan.Dzien&&BraxObozPlan.TablicaCzeka;
        float footer=(przyjmij?3:2)*h+(przyjmij?4:3)*pad;
        var area=new Rect(panel.x+pad,y,w,panel.yMax-y-footer);
        if(area.width/Mathf.Max(1,area.height)>1.45f)Plansza(area,f);else TabelaTelefon(area,f);
        y=panel.yMax-footer+pad;
        string info=(dzien==0?"CAŁY TYDZIEŃ":"DZIEŃ "+dzien)+"   ·   OBÓZ "+T.edycja+
            (widok.symulacja?"   ·   * SYMULACJA RYWALI":"");
        Napis(new Rect(panel.x+pad,y,w,h),info,f-1);
        y+=h+pad;
        if(przyjmij)
        {
            if(Guzik(new Rect(panel.x+pad,y,w,h),"POTWIERDŹ WYNIKI DNIA · DALEJ NA KOLACJĘ",f,true))
            {PotwierdzDzien();return;}
            y+=h+pad;
        }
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
        if(BraxObozPlan.WerdyktyCzekaja)
        {
            if(Guzik(new Rect(panel.x+pad,y,panel.width-2*pad,h),"WYNIKI PRZYJĘTE · ROZPOCZNIJ TURNIEJ",f,true))
            PotwierdzWerdykty();
        }
        else if(Guzik(new Rect(panel.x+pad,y,panel.width-2*pad,h),"WRÓĆ DO TABLICY",f)){werdykty=false;brudna=true;}
    }
}
