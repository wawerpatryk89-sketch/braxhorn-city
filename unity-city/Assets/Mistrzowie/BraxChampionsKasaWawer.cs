using UnityEngine;
using U = BraxChampionsStanowisko.Ui;
using Dz = BraxChampionsKasynoDzwieki;

// Ograniczone do kasyna T11. Te same dwa salda co w telefonie, przy stołach i automatach.
[DisallowMultipleComponent]
public sealed class BraxChampionsKasaWawer : MonoBehaviour, BraxChampionsKasynoObsluga.OknoWawer,
    IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxStanowiskoBezPanelu
{
    public Transform[] okna, tace;
    public GameObject[] stosy;
    public Texture2D awersy;
    public int[] nominaly;
    BraxChampionsKasynoObsluga kasa;
    int indeks, kwota;
    bool wyplata, drugiKrok, gotowe;
    float czas;
    string komunikat;
    void OnEnable()
    {
        kasa = GetComponent<BraxChampionsKasynoObsluga>();
        if (kasa) kasa.stanowisko = this;
    }
    void OnDisable()
    {
        if (kasa && object.ReferenceEquals(kasa.stanowisko,this)) kasa.stanowisko = null;
        if (BraxChampionsStanowisko.Gra(this,indeks)) BraxChampionsStanowisko.Wstan();
        Sprzataj();
    }
    public bool Otworz(Transform punkt)
    {
        if (BraxChampionsStanowisko.Aktywne || okna == null || !punkt) return false;
        indeks = System.Array.IndexOf(okna,punkt);
        if (indeks < 0 || nominaly == null || nominaly.Length != 5) return false;
        wyplata = false; Resetuj();
        BraxChampionsStanowisko.Wejdz(this,indeks);
        return true;
    }
    void Sprzataj()
    {
        if (stosy != null) foreach (var s in stosy) if (s) s.SetActive(false);
        if (tace != null) foreach (var t in tace) if (t) t.localPosition = Vector3.zero;
    }
    void Resetuj()
    {
        kwota = 0; drugiKrok = gotowe = false; komunikat = "WYBIERZ NOMINAŁY"; Sprzataj();
    }
    public void Wstal(int i) { Resetuj(); }
    public string Tytul(int i) => "WAWER    /    KASA  0" + (i+1) + "     ·     1 ŻETON = 1 ZŁ";
    public bool BezPanelu(int i) => true;
    public void Kadr(int i, Camera kamera, out Vector3 pozycja, out Quaternion obrot)
    {
        var okno = okna[i];
        pozycja = okno.TransformPoint(new Vector3(0f,1.64f,.22f));
        obrot = Quaternion.LookRotation(okno.TransformPoint(new Vector3(0f,1.34f,-.70f))-pozycja,transform.up);
    }
    static int Liczba(int ile,int[] wartosci,int n)
    {
        for (int i=wartosci.Length-1;i>n;i--) ile %= wartosci[i];
        return ile / wartosci[n];
    }
    void Taca()
    {
        // Five visible columns. The exact number and any unit remainder are on the receipt.
        for (int n=0;n<5;n++)
        {
            int count = Mathf.Min(10,Liczba(kwota,nominaly,n));
            for (int j=0;j<10;j++)
            {
                var g=stosy[indeks*50+n*10+j];
                if (g.activeSelf != (j<count)) g.SetActive(j<count);
            }
        }
    }
    void Update()
    {
        if (!gotowe) return;
        float t=Mathf.Clamp01((Time.unscaledTime-czas)/.68f);
        var tray=tace[indeks];
        tray.localPosition = Vector3.forward * (.235f * Mathf.SmoothStep(0f,1f,t) * (wyplata ? -1f : 1f));
    }
    bool Mozna()
    {
        if (kwota<=0) return false;
        if (wyplata) return BraxChampionsKasyno.Kredyt>=kwota && BraxPortfel.Stan <= long.MaxValue-kwota;
        return BraxPortfel.Stac(kwota) && BraxChampionsKasyno.Kredyt <= int.MaxValue-kwota;
    }
    void Akceptuj()
    {
        if (gotowe || !BraxChampionsStanowisko.Gra(this,indeks)) return;
        if (!Mozna()) { komunikat="SPRAWDŹ SALDO LUB LIMIT"; drugiKrok=false; Dz.Ekran(Dz.D.Blad,.5f); return; }
        if (!drugiKrok) { drugiKrok=true; komunikat="POTWIERDŹ WYMIANĘ"; return; }
        if (wyplata) {
            if (!BraxChampionsKasyno.Wydaj(kwota)) { drugiKrok=false; return; }
            BraxPortfel.Wplac(kwota,"Kasa Wawer · zwrot żetonów");
        } else {
            if (!BraxPortfel.Zaplac(kwota,"Kasa Wawer · żetony")) { drugiKrok=false; return; }
            BraxChampionsKasyno.Wplac(kwota);
        }
        gotowe=true; drugiKrok=false; czas=Time.unscaledTime;
        komunikat=wyplata ? "WYPŁACONO DO PORTFELA" : "ŻETONY NA KONCIE GRACZA";
        Taca(); Dz.Graj(Dz.D.Zetony,okna[indeks].position,.75f);
    }
    public void Panel(int i, U ui)
    {
        float w=Mathf.Min(ui.ekran.width-ui.m*2f,1.82f*ui.s), h=ui.s*.396f;
        Rect r=new Rect(ui.ekran.center.x-w*.5f,ui.ekran.yMax-h-ui.m*.45f,w,h);
        BraxGui.Zaokraglony(r,ui.m,new Color(.07f,.027f,.045f,.975f));
        BraxGui.ObrysZaokraglony(r,ui.m,U.ZlotoCiemne);
        Rect R(float x,float y,float a,float b) => new Rect(r.x+x*w,r.y+y*h,a*w,b*h);
        ui.Pole(R(.012f,.04f,.23f,.225f),"PORTFEL",BraxPortfel.Kwota(BraxPortfel.Stan),U.Krem);
        ui.Pole(R(.253f,.04f,.22f,.225f),"ŻETONY",BraxChampionsAutomaty.Kwota(BraxChampionsKasyno.Kredyt),U.Zloto);
        ui.Pole(R(.485f,.04f,.50f,.225f),komunikat,BraxPortfel.Kwota(kwota),gotowe ? U.Zielen : U.Krem);
        if (gotowe)
        {
            string sklad="";
            for (int n=4;n>=0;n--) {
                int ile=Liczba(kwota,nominaly,n);
                if(ile>0) sklad+=(sklad.Length>0?"   ·   ":"")+ile+" × "+nominaly[n];
            }
            if(kwota%5>0) sklad+="   +   "+(kwota%5)+" jedn.";
            ui.Tekst(R(.025f,.31f,.95f,.265f),sklad,.038f,U.Krem);
            if (ui.Przycisk(R(.02f,.655f,.46f,.28f),"NOWA WYMIANA",U.Szary,U.Krem,Time.unscaledTime>czas+.72f)) Resetuj();
            else if(ui.Przycisk(R(.50f,.655f,.48f,.28f),"GOTOWE",U.Zloto,U.Szklo)) BraxChampionsStanowisko.Wstan();
            return;
        }
        for(int n=0;n<5;n++)
        {
            var key=R(.013f+n*.158f,.30f,.151f,.29f);
            if (ui.Przycisk(key,"       +"+nominaly[n],U.Szklo,U.Krem,kwota<=int.MaxValue-nominaly[n],false,U.ZlotoCiemne))
            { kwota+=nominaly[n]; drugiKrok=false; komunikat="WYBRANO"; Taca(); return; }
            float a=Mathf.Min(key.height*.79f,key.width*.32f);
            if(awersy) GUI.DrawTextureWithTexCoords(new Rect(key.x+a*.18f,key.center.y-a*.5f,a,a),awersy,new Rect((8+n*408)/2048f,104/512f,400/2048f,400/512f));
        }
        if(ui.Przycisk(R(.808f,.30f,.177f,.29f),wyplata?"CAŁOŚĆ":"+10 000",U.Szary,U.Krem,wyplata||kwota<=int.MaxValue-10000))
        { kwota=wyplata?BraxChampionsKasyno.Kredyt:kwota+10000; drugiKrok=false; komunikat="WYBRANO"; Taca(); return; }
        if(ui.Przycisk(R(.013f,.64f,.205f,.30f),"KUP",!wyplata?U.Zloto:U.Szklo,!wyplata?U.Szklo:U.Krem))
        { if(wyplata){wyplata=false;Resetuj();}return; }
        if(ui.Przycisk(R(.225f,.64f,.205f,.30f),"WYPŁAĆ",wyplata?U.Zloto:U.Szklo,wyplata?U.Szklo:U.Krem))
        { if(!wyplata){wyplata=true;Resetuj();}return; }
        if(ui.Przycisk(R(.439f,.64f,.18f,.30f),"WYCZYŚĆ",U.Szary,U.Krem)) {Resetuj();return;}
        if(ui.Przycisk(R(.63f,.64f,.355f,.30f),drugiKrok?"POTWIERDŹ":wyplata?"ZWROT ŻETONÓW":"KUP ŻETONY",U.Zielen,U.Krem,kwota>0)) Akceptuj();
    }
}
