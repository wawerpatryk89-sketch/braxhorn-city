using UnityEngine;

namespace Braxhorn.Ratownictwo
{
    // Oś +Z prowadzi na plażę. Wszystkie odległości w lokalnych jednostkach oryginalnych GLB.
    [DisallowMultipleComponent]
    public sealed class BraxAkcjaWodna : MonoBehaviour, IBraxInterakcja
    {
        public BraxParaWoda para;
        public BraxRadioRatownikow radio;
        public bool TrwaAkcja => etap!=Etap.Patrol && etap!=Etap.Odpoczynek;
        public BraxPromenadaRatownicy patrol;
        public Transform wieza;
        public Vector3 brzeg;
        public AnimationClip bieg,wejscie,plywanie,doplyniecie,wyjscie,wyciaganie,kleknij,ocena,powstan;
        public AnimationClip wezwanie,oczekiwanie,lezenie;
        public BraxMowa pomocy,glos;
        public AudioClip alarm;
        public TextAsset znaczniki;

        enum Etap { Patrol,Alarm,Bieg,Wejscie,Plywanie,Doplyniecie,Para,Wyjscie,Brzeg,Kleknij,Ocena,Wstan,Powrot,Odpoczynek }
        Etap etap;
        float czas,odAlarmu;
        Transform reka;
        Transform R => para.ratownik;
        Transform P => para.plazowicz;
        Transform Pas => para.pas;
        static readonly Quaternion Korekta=Quaternion.Euler(0,180,0);
        // Położenie bioder R03 w pierwszej klatce Woda_Przejecie względem Woda_Doplyniecie.
        static readonly Vector3 Doplynal=new Vector3(1.55f,0f,2.78f);
        Vector3 start,pozycjaPatrolu;
        Quaternion obrotPatrolu;
        bool przejeto;
        Renderer[] sprzet;
        SkinnedMeshRenderer[] skora;
        bool[] aktualizacja;
        Transform[] wezly;
        Vector3[] pozycje;
        Quaternion[] obroty;
        float Dystans => 2f*para.liczbaCykli*para.predkoscPowrotu;
        Vector3 Wejscie => new Vector3(Doplynal.x,-.04f,Dystans+3.5f);
        Vector3 Zanurzenie => new Vector3(Doplynal.x,0f,Dystans+.6f);
        Vector3 Podejscie => Doplynal+Vector3.forward*(1.4f*doplyniecie.length);
        Vector3 Ocena => brzeg+new Vector3(.78f,.015f,.36f);
        Vector3 KoniecHolu => Vector3.forward*Dystans;

        void Start()
        {
            if(!patrol || !para || !R || !P || !Pas || !wieza || !glos || !pomocy || !pomocy.kwestia || !alarm || !znaczniki || !patrol.clip ||
               !para.przejecie || !para.holGrzbiet || !para.przyjeciePasa || !para.naPlecach ||
               !bieg || !wejscie || !plywanie || !doplyniecie || !wyjscie || !wyciaganie ||
               !kleknij || !ocena || !powstan || !wezwanie || !oczekiwanie || !lezenie)
            {
                enabled=false;
                return;
            }
            foreach(var node in R.GetComponentsInChildren<Transform>(true))
                if(node.name.EndsWith("LeftHand",System.StringComparison.Ordinal))reka=node;
            sprzet=System.Array.FindAll(R.GetComponentsInChildren<Renderer>(true),
                r=>r.enabled && (r.name.Contains("_VHF") || r.name.Contains("_Czapka")));
            skora=R.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            aktualizacja=new bool[skora.Length];
            foreach(var s in P.GetComponentsInChildren<SkinnedMeshRenderer>(true))s.updateWhenOffscreen=true;
        }

        void OnEnable() => BraxInterakcje.Dodaj(this);
        void OnDisable()
        {
            BraxInterakcje.Usun(this);
            if(radio)radio.Przerwij();
            if(pomocy && pomocy.glos)pomocy.glos.Stop();
            OddajPatrol();
            Schowaj();
        }
        void Schowaj()
        {
            if(para && P)P.gameObject.SetActive(false);
            if(para && Pas)Pas.gameObject.SetActive(false);
            etap=Etap.Patrol;
        }

        bool WZasiegu(Vector3 punkt)
        {
            var p=transform.InverseTransformPoint(punkt);
            return (p-brzeg).sqrMagnitude<15f*15f || p.sqrMagnitude<7f*7f ||
                   (p-transform.InverseTransformPoint(wieza.position)).sqrMagnitude<6f*6f;
        }
        public string Kontekst(Vector3 gracz)
        {
            if(etap!=Etap.Alarm || !WZasiegu(gracz))return "";
            var g=BraxChampionsGry.Gracz;
            return g && !g.Martwy && !g.Wstrzymany && !g.vessel && !g.championsCar && !g.seat
                ? "WEZWIJ RATOWNIKA" : "";
        }
        public bool Wykonaj(Vector3 gracz)
        {
            if(Kontekst(gracz)=="")return false;
            Rusz();
            return true;
        }
        void Rusz()
        {
            przejeto=true;
            patrol.enabled=false;
            pozycjaPatrolu=R.localPosition;
            obrotPatrolu=R.localRotation;
            R.SetParent(transform,true);
            start=R.localPosition;
            if(wezly==null)
            {
                wezly=transform.GetComponentsInChildren<Transform>(true);
                pozycje=new Vector3[wezly.Length];
                obroty=new Quaternion[wezly.Length];
            }
            for(int i=0;i<skora.Length;i++)
            {
                aktualizacja[i]=skora[i].updateWhenOffscreen;
                skora[i].updateWhenOffscreen=true;
            }
            if(pomocy.glos)pomocy.glos.Stop();
            if(radio)radio.Wyjazd(alarm.length);
            glos.Odtworz(alarm,znaczniki);
            Pas.gameObject.SetActive(true);
            etap=Etap.Bieg;
            czas=0f;
            DoWody(0f);
        }
        void OddajPatrol()
        {
            if(!przejeto)return;
            przejeto=false;
            foreach(var r in sprzet)if(r)r.enabled=true;
            for(int i=0;i<skora.Length;i++)if(skora[i])skora[i].updateWhenOffscreen=aktualizacja[i];
            if(glos && glos.glos)glos.glos.Stop();
            if(!patrol || !para || !R)return;
            R.SetParent(patrol.transform,false);
            R.localPosition=pozycjaPatrolu;
            R.localRotation=obrotPatrolu;
            if(etap==Etap.Powrot)
                patrol.transform.rotation=transform.rotation*Kierunek(start-Ocena);
            patrol.enabled=true;
        }

        void Update()
        {
            var g=BraxChampionsGry.Gracz;
            if(Time.deltaTime<=0 || (g && g.Wstrzymany))return;
            if(etap==Etap.Patrol)
            {
                if(!g || g.Martwy || g.vessel || g.championsCar || g.seat || !patrol.isActiveAndEnabled ||
                   !WZasiegu(g.transform.position))return;
                P.gameObject.SetActive(true);
                pomocy.Mow();
                if(radio)radio.Wezwanie(pomocy.kwestia.length);
                etap=Etap.Alarm;
                czas=odAlarmu=0;
            }
            if(etap==Etap.Odpoczynek)
            {
                if(!g || (transform.InverseTransformPoint(g.transform.position)-brzeg).sqrMagnitude>55f*55f)Schowaj();
                return;
            }
            czas+=Time.deltaTime;
            odAlarmu+=Time.deltaTime;
            if(etap<Etap.Para)
            {
                P.localPosition=Vector3.forward*.23f;
                P.localRotation=Korekta;
                if(odAlarmu<wezwanie.length)wezwanie.SampleAnimation(P.gameObject,odAlarmu);
                else Petla(oczekiwanie,P,odAlarmu-wezwanie.length);
            }
            if(etap==Etap.Alarm)
            {
                // R03 sam reaguje, jeśli gracz nie nacisnął AKCJI.
                if(czas>=7f)Rusz();
                return;
            }
            // Zachowaj nadmiar czasu klatki. Nawet spadek FPS nie urwie końca pary.
            while(czas>=CzasEtapu())
            {
                if(etap==Etap.Para)
                {
                    // Zapamiętaj ostatnią pozę obu szkieletów, także gdy klatka minęła granicę klipu.
                    para.Probkuj(CzasEtapu());
                    for(int i=0;i<wezly.Length;i++)
                    {
                        pozycje[i]=wezly[i].localPosition;
                        obroty[i]=wezly[i].localRotation;
                    }
                }
                czas-=CzasEtapu();
                if(etap==Etap.Powrot)
                {
                    OddajPatrol();
                    etap=Etap.Odpoczynek;
                    return;
                }
                etap++;
                if(etap==Etap.Wejscie || etap==Etap.Brzeg)
                    foreach(var r in sprzet)r.enabled=etap==Etap.Brzeg;
                if(etap==Etap.Para)glos.Mow();
                if(etap==Etap.Kleknij && g && WZasiegu(g.transform.position))
                    BraxChampionsGry.Pokaz("RATOWNICTWO • Plażowicz na brzegu");
            }
            float t=czas/CzasEtapu();
            if(etap<Etap.Para)DoWody(t);
            else if(etap==Etap.Para)para.Probkuj(czas);
            else NaBrzeg(t);
        }

        float CzasEtapu()
        {
            switch(etap)
            {
                case Etap.Bieg:return Vector3.Distance(start,Wejscie)/3.7f;
                case Etap.Wejscie:return wejscie.length;
                case Etap.Plywanie:return Vector3.Distance(Zanurzenie,Podejscie)/1.65f;
                case Etap.Doplyniecie:return doplyniecie.length;
                case Etap.Para:return 3f+2f*para.liczbaCykli;
                case Etap.Wyjscie:return wyjscie.length;
                case Etap.Brzeg:return 7f*wyciaganie.length;
                case Etap.Kleknij:return kleknij.length;
                case Etap.Ocena:return ocena.length;
                case Etap.Wstan:return powstan.length;
                default:return Vector3.Distance(Ocena,start)/1.38f;
            }
        }
        static void Petla(AnimationClip klip,Transform model,float t) =>
            klip.SampleAnimation(model.gameObject,Mathf.Repeat(t,klip.length));
        static Quaternion Kierunek(Vector3 v)
        {
            v.y=0;
            return v.sqrMagnitude>.000001f ? Quaternion.LookRotation(v) : Quaternion.identity;
        }
        void DoWody(float t)
        {
            if(etap==Etap.Bieg)
            {
                Petla(bieg,R,czas);
                R.localPosition=Vector3.Lerp(start,Wejscie,t);
                R.localRotation=Quaternion.Slerp(Kierunek(Wejscie-start),Korekta,Mathf.InverseLerp(.8f,1,t));
                Pas.localPosition=reka ? transform.InverseTransformPoint(reka.position) : R.localPosition+new Vector3(.4f,1,0);
                Pas.localRotation=R.localRotation*Quaternion.Euler(0,90,0);
                return;
            }
            if(etap==Etap.Wejscie)
            {
                wejscie.SampleAnimation(R.gameObject,czas);
                R.localPosition=Vector3.Lerp(Wejscie,Zanurzenie,t);
            }
            else if(etap==Etap.Plywanie)
            {
                Petla(plywanie,R,czas);
                R.localPosition=Vector3.Lerp(Zanurzenie,Podejscie,t);
            }
            else
            {
                doplyniecie.SampleAnimation(R.gameObject,czas);
                R.localPosition=Vector3.Lerp(Podejscie,Doplynal,t);
            }
            R.localRotation=Korekta;
            float oddanie=etap==Etap.Doplyniecie?Mathf.SmoothStep(0,1,t):0;
            float zanurzenie=etap==Etap.Wejscie?t:1;
            var tor=Vector3.Lerp(new Vector3(.4f,1,0),new Vector3(.64f,-.05f,.24f),zanurzenie);
            Pas.localPosition=R.localPosition+Vector3.Lerp(tor,BraxTor.P[0]-Doplynal,oddanie);
            Pas.localRotation=Quaternion.Slerp(Korekta*Quaternion.Euler(0,90,0),BraxTor.R[0]*Korekta,oddanie);
        }

        void NaBrzeg(float t)
        {
            bool wyjscieZWody=etap==Etap.Wyjscie;
            float przesuniecie=wyjscieZWody?0:etap==Etap.Brzeg?t:1;
            float podniesienie=wyjscieZWody?Mathf.SmoothStep(0,1,t):1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.87f,1f,przesuniecie));
            var podloze=Vector3.Lerp(KoniecHolu,brzeg,przesuniecie);
            // Obrót wokół stóp, aby podczas wyciągania głowa znalazła się na wysokości dłoni R03.
            var nachylenie=Quaternion.Euler(-38f*podniesienie,0,0);
            var stopy=new Vector3(0,.1f,-.86f);
            Petla(lezenie,P,czas);
            P.localPosition=podloze+stopy-nachylenie*stopy;
            P.localRotation=nachylenie*Korekta;
            if(wyjscieZWody)
            {
                // Pozycja początkowa holu jest też jego ostatnią klatką po pełnych cyklach.
                wyjscie.SampleAnimation(R.gameObject,czas);
                R.localPosition=podloze+Vector3.Lerp(new Vector3(.49f,.15f,.36f),new Vector3(0,0,1.08f),t);
                R.localRotation=Korekta;
            }
            else if(etap==Etap.Brzeg)
            {
                Petla(wyciaganie,R,czas);
                R.localPosition=podloze+Vector3.forward*1.08f;
                R.localRotation=Korekta;
            }
            else if(etap==Etap.Powrot)
            {
                Petla(patrol.clip,R,czas);
                R.localPosition=Vector3.Lerp(Ocena,start,t);
                // Trzymaj azymut przez cały marsz. Po dojściu patrol obraca się w miejscu.
                R.localRotation=Kierunek(start-Ocena);
            }
            else
            {
                var klip=etap==Etap.Kleknij?kleknij:etap==Etap.Ocena?ocena:powstan;
                klip.SampleAnimation(R.gameObject,czas);
                float bok=etap==Etap.Kleknij?Mathf.SmoothStep(0,1,t):1;
                R.localPosition=Vector3.Lerp(brzeg+Vector3.forward*1.08f,Ocena,bok);
                R.localRotation=Quaternion.Slerp(Korekta,Kierunek(Vector3.left),bok);
                if(etap==Etap.Wstan)
                    R.localRotation=Quaternion.Slerp(R.localRotation,Kierunek(start-Ocena),Mathf.SmoothStep(0,1,t));
            }
            float odlozenie=wyjscieZWody?Mathf.SmoothStep(0,1,t):1;
            // Po wyjściu z wody pas zostaje przy linii brzegowej.
            Pas.localPosition=KoniecHolu+Vector3.Lerp(BraxTor.P[72],new Vector3(-1.04f,.08f,0),odlozenie);
            Pas.localRotation=Quaternion.Slerp(BraxTor.R[72]*Korekta,Korekta,odlozenie);
            if(wyjscieZWody && czas<.55f)
            {
                float f=Mathf.SmoothStep(0,1,czas/.55f);
                for(int i=0;i<wezly.Length;i++)
                {
                    var node=wezly[i];
                    if(node==transform)continue;
                    node.localPosition=Vector3.Lerp(pozycje[i],node.localPosition,f);
                    node.localRotation=Quaternion.Slerp(obroty[i],node.localRotation,f);
                }
            }
        }
    }
}
