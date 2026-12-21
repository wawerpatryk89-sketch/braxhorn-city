using UnityEngine;

namespace Braxhorn.Ratownictwo
{
    // Jeden kanał VHF dla obsady. Akcja wodna ma pierwszeństwo przed próbą łączności.
    [DisallowMultipleComponent]
    public sealed class BraxRadioRatownikow : MonoBehaviour, IBraxInterakcja
    {
        public BraxAkcjaWodna akcja;
        public BraxPromenadaRatownicy wieza,baza,patrol,zespolA,zespolB;
        public AudioSource odsluch;
        public AudioClip alarm,przyjecie;
        public TextAsset ustaAlarm,ustaPrzyjecie;

        enum Meldunek { Cisza, Baza, Patrol, Zespol, Brzeg, Wieza, Potwierdzenie }
        Meldunek kolejny;
        BraxPromenadaRatownicy mowi,odbiera;
        float za,odstep;
        bool pauza,wZasiegu;

        static float Odleglosc(BraxPromenadaRatownicy osoba,Vector3 p)
        {
            if(!osoba || !osoba.isActiveAndEnabled || !osoba.actor)return float.PositiveInfinity;
            return Vector3.Distance(osoba.actor.position,p)/Mathf.Max(.001f,osoba.transform.lossyScale.x);
        }

        Meldunek Najblizszy(Vector3 p)
        {
            float a=Mathf.Min(Odleglosc(baza,p),Odleglosc(patrol,p));
            float b=Mathf.Min(Odleglosc(zespolA,p),Odleglosc(zespolB,p));
            if(Mathf.Min(a,b)>3.8f)return Meldunek.Cisza;
            return a<=b ? Meldunek.Baza : Meldunek.Zespol;
        }

        bool Wolne => akcja && akcja.isActiveAndEnabled && !akcja.TrwaAkcja &&
            !mowi && kolejny==Meldunek.Cisza && odstep<=0;
        public string Kontekst(Vector3 p) =>
            Wolne && Najblizszy(p)!=Meldunek.Cisza ? "RATOWNICY • ODSŁUCH RADIA" : "";
        public bool Wykonaj(Vector3 p)
        {
            if(!Wolne)return false;
            kolejny=Najblizszy(p);
            if(kolejny==Meldunek.Cisza)return false;
            wZasiegu=true;
            za=0;
            return true;
        }
        void OnEnable() => BraxInterakcje.Dodaj(this);
        void OnDisable()
        {
            BraxInterakcje.Usun(this);
            Przerwij();
            wZasiegu=false;
            pauza=false;
            odstep=0;
        }
        public void Przerwij()
        {
            if(mowi && mowi.speech && mowi.speech.glos)mowi.speech.glos.Stop();
            if(odsluch)odsluch.Stop();
            mowi=odbiera=null;
            kolejny=Meldunek.Cisza;
            za=0;
        }
        public void Wezwanie(float dlugosc)
        {
            Przerwij();
            kolejny=Meldunek.Wieza;
            za=dlugosc+.15f;
        }
        public void Wyjazd(float dlugosc)
        {
            // R03 odpowiada natychmiast, również przy ręcznym wezwaniu.
            Przerwij();
            kolejny=Meldunek.Potwierdzenie;
            za=dlugosc+.15f;
        }
        void Nadaj(BraxPromenadaRatownicy skad,BraxPromenadaRatownicy dokad,
                   Meldunek potem=Meldunek.Cisza,AudioClip klip=null,TextAsset usta=null)
        {
            if(!skad || !skad.isActiveAndEnabled || !skad.speech || !skad.speech.glos ||
               !dokad || !dokad.isActiveAndEnabled){Przerwij();return;}
            var glos=skad.speech;
            if(!klip){klip=glos.kwestia;usta=glos.znaczniki;}
            if(!klip || !usta){Przerwij();return;}
            mowi=skad;
            odbiera=dokad;
            kolejny=potem;
            glos.Odtworz(klip,usta);
            // Odbiornik słychać tylko przy rozmówcy i poza bezpośrednim zasięgiem mówcy.
            odsluch.Stop();
            odsluch.volume=0;
            odsluch.clip=klip;
            odsluch.Play();
        }
        void Update()
        {
            var gracz=BraxChampionsGry.Gracz;
            bool stop=Time.deltaTime<=0 || (gracz && gracz.Wstrzymany);
            if(stop!=pauza)
            {
                pauza=stop;
                if(mowi && mowi.speech && mowi.speech.glos)
                {
                    if(stop){mowi.speech.glos.Pause();odsluch.Pause();}
                    else {mowi.speech.glos.UnPause();odsluch.UnPause();}
                }
            }
            if(stop)return;
            if(!akcja || !akcja.isActiveAndEnabled){Przerwij();return;}
            odstep-=Time.deltaTime;
            if(mowi)
            {
                if(!mowi.isActiveAndEnabled || !mowi.speech || !mowi.speech.glos){Przerwij();return;}
                if(mowi.speech.glos.isPlaying)
                {
                    float volume=0;
                    if(gracz)
                    {
                        var p=gracz.transform.position;
                        volume=.8f*(1-Mathf.InverseLerp(2,10,Odleglosc(odbiera,p)))*
                               Mathf.InverseLerp(12,16,Odleglosc(mowi,p));
                    }
                    odsluch.volume=volume;
                    return;
                }
                odsluch.Stop();
                mowi=odbiera=null;
                za=.25f;
                if(kolejny==Meldunek.Cisza)odstep=8f;
            }
            if(kolejny==Meldunek.Cisza)
            {
                if(!gracz || gracz.Martwy || gracz.championsCar || gracz.vessel)return;
                var p=gracz.transform.position;
                if(Najblizszy(p)==Meldunek.Cisza)wZasiegu=false;
                else if(!wZasiegu)Wykonaj(p);
                return;
            }
            za-=Time.deltaTime;
            if(za>0)return;
            switch(kolejny)
            {
                case Meldunek.Baza: Nadaj(baza,patrol,Meldunek.Patrol);break;
                case Meldunek.Patrol: Nadaj(patrol,baza);break;
                case Meldunek.Zespol: Nadaj(zespolA,zespolB,Meldunek.Brzeg);break;
                case Meldunek.Brzeg: Nadaj(zespolB,zespolA);break;
                case Meldunek.Wieza: Nadaj(wieza,baza,Meldunek.Cisza,alarm,ustaAlarm);break;
                case Meldunek.Potwierdzenie: Nadaj(baza,wieza,Meldunek.Cisza,przyjecie,ustaPrzyjecie);break;
            }
        }
    }
}
