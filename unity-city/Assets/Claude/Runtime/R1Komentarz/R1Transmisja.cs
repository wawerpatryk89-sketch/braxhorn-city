using System;
using System.Collections.Generic;
using UnityEngine;
using Braxhorn.R1.Zuzel;

// Obserwator wyścigu. Gospodarz wywołuje NowyBieg po ustawieniu czwórki.
// Sterownik jazdy i decyzja sędziego pozostają poza tym komponentem.
[DisallowMultipleComponent]
public sealed class R1Transmisja : MonoBehaviour
{
    public BraxZuzelStart tor;
    public BraxVessel[] motory=new BraxVessel[4]; // nr 1, 5, 9, 16
    public Transform[] czubkiOpon=new Transform[4]; // opcjonalne znaczniki, bez obrotu szprych
    public Transform sluchacz;
    public bool obserwujMaszyneR1=true, automatyczneZapowiedzi=true;
    [Range(0f,1f)] public float glosnosc=.92f;
    public static R1Transmisja Biezaca {get;private set;}
    public static bool Aktywna {get{return Biezaca!=null;}}
    public R1Relacja Relacja {get;private set;}
    public event Action<string> Kwestia;
    public event Action<int> SygnalUpadku;
    public event Action CzerwoneSwiatlo;
    static readonly int[] Numery={1,5,9,16};
    static readonly double[] Poczatek={0,5.1,9.5,13.8};
    readonly double[] pozycje=new double[4];
    readonly Dictionary<string,AudioClip> nagrania=new Dictionary<string,AudioClip>();
    readonly float[] poprzednia=new float[4];
    readonly BraxSilnikZuzel[] silniki=new BraxSilnikZuzel[4];
    R1Tor pomiar;
    AudioSource glos;
    int nastepne;
    double wezwano,ostatniPomiar,wynikOd;
    bool pauza,zapowiedzTasmy,sygnalStartu;
    float skala;
    Vector3 a,b;
    double Czas {get{return Time.timeAsDouble;}}

    bool Sprzet(){
        if(!tor || tor.okrazen!=4 || tor.skala<=0 || motory==null || motory.Length!=4)return false;
        for(int i=0;i<4;i++)if(!motory[i] || !motory[i].zuzel || motory[i].zuzelNumer!=Numery[i])return false;
        return true;
    }
    public bool NowyBieg(){
        if(!isActiveAndEnabled || (Aktywna && Biezaca!=this) || !Sprzet())return false;
        if(Biezaca==this)Wylacz();
        if(nagrania.Count==0)
            foreach(var k in Resources.LoadAll<AudioClip>("R1Spiker/PL"))nagrania[k.name]=k;
        var profil=Resources.Load<TextAsset>("R1Spiker/R1ProfilTor");
        if(!profil || nagrania.Count<187){Debug.LogWarning("R1 | Brak pełnego banku głosu lub profilu toru.");return false;}
        skala=tor.skala;a=tor.osA.normalized;b=tor.osB.normalized;
        pomiar=new R1Tor(profil.bytes,-tor.startV/skala);
        if(Relacja==null)Relacja=new R1Relacja(pomiar.Dlugosc,4,k=>nagrania[k].length);
        else Relacja.Reset();
        if(!glos){
            glos=new GameObject("R1 | Relacja z biegu").AddComponent<AudioSource>();
            glos.transform.SetParent(transform,false);glos.playOnAwake=false;glos.loop=false;
            glos.spatialBlend=0;glos.priority=32;glos.dopplerLevel=0;
        }
        for(int i=0;i<4;i++){
            var m=motory[i];var s=m.silnikZuzel?m.silnikZuzel:m.GetComponent<BraxSilnikZuzel>();
            if(!s)s=m.gameObject.AddComponent<BraxSilnikZuzel>();
            silniki[i]=m.silnikZuzel=s;poprzednia[i]=s.glosnosc;
        }
        Biezaca=this;wezwano=Czas;nastepne=0;ostatniPomiar=wynikOd=-1;
        zapowiedzTasmy=sygnalStartu=pauza=false;
        if(automatyczneZapowiedzi)ZapowiedzPole(0);
        return true;
    }
    public bool WObsadzie(BraxVessel m){return Biezaca==this && Array.IndexOf(motory,m)>=0;}
    public bool PodTasma(BraxVessel m){return WObsadzie(m) && Relacja.Stan==R1Relacja.Etap.Dojazd;}
    float Sila(){
        var uszy=sluchacz ? sluchacz : BraxSport.Gracz ? BraxSport.Gracz.transform : null;
        if(!uszy || !tor)return 0;
        var d=uszy.position-tor.srodek;d.y=0;
        return glosnosc*(1f-Mathf.InverseLerp(100f*skala,170f*skala,d.magnitude));
    }
    void Mow(string k){
        if(k==null)return;
        glos.Stop();glos.clip=nagrania[k];glos.volume=Sila();glos.Play();
        if(Kwestia!=null)Kwestia(k);
    }
    public bool ZapowiedzPole(int pole){
        if(Biezaca!=this)return false;
        var k=Relacja.Pole(Czas,pole);if(k==null)return false;
        Mow(k);nastepne=Math.Max(nastepne,pole+1);return true;
    }
    public void WszyscyNaPolach(){
        if(Biezaca!=this || zapowiedzTasmy)return;
        string k=Relacja.Gotowi(Czas,false);if(k!=null){zapowiedzTasmy=true;Mow(k);}
    }
    public void Uwaga(){
        if(Biezaca!=this || sygnalStartu)return;
        string k=Relacja.Gotowi(Czas,true);if(k!=null){sygnalStartu=true;Mow(k);}
    }
    public void TasmaWGore(){
        if(Biezaca!=this || Relacja.Stan!=R1Relacja.Etap.Dojazd)return;
        pomiar.Reset();Mow(Relacja.Start(Czas));Zmierz(Czas);
    }
    public void Upadek(int pole){
        if(Biezaca!=this)return;
        string k=Relacja.Upadek(Czas,pole);if(k==null)return;
        Mow(k);if(SygnalUpadku!=null)SygnalUpadku(pole);
    }
    public void Banda(bool motocyklWLocie){
        if(Biezaca==this)Relacja.KontaktZBanda(Czas,motocyklWLocie);
    }
    public void Przerwij(bool tasma=false){
        if(Biezaca!=this || Relacja.Stan==R1Relacja.Etap.Przerwany ||
           Relacja.Stan==R1Relacja.Etap.Koniec || Relacja.Stan==R1Relacja.Etap.Wyniki)return;
        Mow(Relacja.Przerwij(Czas,tasma));if(CzerwoneSwiatlo!=null)CzerwoneSwiatlo();
    }
    Vector3 Punkt(int i){
        var m=motory[i];
        if(czubkiOpon!=null && czubkiOpon.Length>i && czubkiOpon[i])return czubkiOpon[i].position;
        var f=m.transform.forward;f.y=0;
        return m.transform.position+f.normalized*(m.rozstaw*.5f+m.rKola);
    }
    void Zmierz(double t){
        if(t<=ostatniPomiar)return;
        double limit=ostatniPomiar<0?5:Math.Min(45,2+52*(t-ostatniPomiar));ostatniPomiar=t;
        for(int i=0;i<4;i++){
            var d=Punkt(i)-tor.srodek;
            if(!pomiar.Probka(i,Vector3.Dot(d,b)/skala,-Vector3.Dot(d,a)/skala,limit,out pozycje[i])){
                Debug.LogWarning("R1 | Utrata pomiaru. Relacja wyłączona, bez podania wyniku.");Wylacz();return;
            }
        }
        Mow(Relacja.Krok(t,pozycje));
    }
    void LateUpdate(){
        if(Biezaca!=this)return;
        if(!Sprzet()){Wylacz();return;}
        if(Time.timeScale==0f){if(!pauza && glos.isPlaying){glos.Pause();pauza=true;}return;}
        if(pauza){glos.UnPause();pauza=false;}
        double t=Czas;glos.volume=Sila();
        var bieg=BraxZuzelBieg.Bieg;
        bool lokalny=obserwujMaszyneR1 && bieg && bieg.Motor && WObsadzie(bieg.Motor);
        if(lokalny && bieg.Stan==BraxZuzelBieg.Faza.Przerwany)Przerwij();
        if(Relacja.Stan==R1Relacja.Etap.Dojazd){
            if(automatyczneZapowiedzi && nastepne<4 && t-wezwano>=Poczatek[nastepne])ZapowiedzPole(nastepne);
            if(nastepne==4 && !zapowiedzTasmy){
                bool stoja=true;
                for(int i=0;i<4;i++){
                    float md=(tor.startV-Vector3.Dot(Punkt(i)-tor.srodek,a))/skala;
                    if(md<-.02f || md>.55f || Mathf.Abs(motory[i].Speed)>.55f*skala)stoja=false;
                }
                if(stoja)WszyscyNaPolach();
            }
            if(lokalny && bieg.Stan==BraxZuzelBieg.Faza.Zielone)Uwaga();
            if(lokalny && bieg.Stan==BraxZuzelBieg.Faza.Jazda && bieg.TasmaWGorze)TasmaWGore();
        }
        if(Relacja.Stan==R1Relacja.Etap.Wyscig || Relacja.Stan==R1Relacja.Etap.Wyniki){
            if(Relacja.Stan==R1Relacja.Etap.Wyniki){
                if(wynikOd<0)wynikOd=t;
                if(t-wynikOd>30){Wylacz();return;}
            }
            Zmierz(t);if(Biezaca!=this)return;
        }else Mow(Relacja.Reakcja(t));
        if(Relacja.Stan==R1Relacja.Etap.Koniec && t>Relacja.WolnyOd+.4){Wylacz();return;}
        for(int i=0;i<4;i++){
            var s=silniki[i];if(!s)continue;
            float cel=poprzednia[i]*(glos.isPlaying ? .48f : 1f);
            s.glosnosc=Mathf.MoveTowards(s.glosnosc,cel,Time.deltaTime*(glos.isPlaying ? 6f : 2f));
        }
    }
    public void Wylacz(){
        if(Biezaca!=this)return;
        if(glos)glos.Stop();
        for(int i=0;i<4;i++)if(silniki[i])silniki[i].glosnosc=poprzednia[i];
        Biezaca=null;
    }
    void OnDisable(){Wylacz();}
}
