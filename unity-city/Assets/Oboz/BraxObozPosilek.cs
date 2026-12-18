using System;
using UnityEngine;

// Only the canteen adds this component. Other seats keep their existing pose.
// The pose is solved after the actor's rest clip and the shared seated pose.
[DefaultExecutionOrder(245)]
public sealed partial class BraxObozPosilek : MonoBehaviour
{
    const float K=BraxObozZawodnik.K;
    const float CzasKesa=2.55f;
    // Właściciel 18.12: „posiłek powinien trwać dłużej, a nie 2 kęsy”. Osiem kęsów (~20 s), porcja ubywa
    // równomiernie przez te same kształty dania, widelec nabiera z trzech miejsc miski na zmianę.
    const int LiczbaKesow=8;
    public BraxGymPlayer gracz;
    public BraxSeat[] miejsca;
    public Transform[] sztucce;
    static BraxObozPosilek aktywny;
    int numer=-1;
    public BraxObozObsluga obsluga;
    public BraxObozNyxa nyxa;
    public Transform szablon,pustyTalerz,pustaSzklanka;
    [Serializable] public sealed class Produkt
    {
        public string nazwa,opis;
        public Transform model,kes;
        public Texture2D miniatura;
        public float wysokosc;
    }
    public Produkt[] dania,napoje;
    readonly BraxObozKadr kamera=new BraxObozKadr();
    Gosc brax,drugi,wDrodze;
    readonly int[] danie={0,1},napoj={0,1};
    int osoba;
    bool menu,razem;
    float kadrPodania,kadrKesa;
    sealed class Gosc
    {
        float czas,siadanie;
        internal float przejecie;
        Transform kawalek;
        bool jem;
        bool pozycjaLigi;
        internal bool sprzatany;
        Transform rodzicSztuccow;
        Vector3 odlozona;
        Quaternion kierunek;
        Transform biodra,kregoslup,glowa,bark,lokiec;
        readonly WarstwaPosilku pozaPrzyStole=new WarstwaPosilku();
        float oddech;
        Transform[] uda,kolana,stopy,palce,ramiona,przedramiona,nadgarstki,srodkowe;
        BraxObozRuchStanowiska.Dlon dlon,lewa;
        bool kot;
        Vector3 warga;


        internal Transform lawka,widelec,zestaw,kubek,miska,czysty,szklo;
        SkinnedMeshRenderer porcja;
        int ksztalty;
        internal BraxObozTwarzRuch twarz;
        internal bool podano,pije,zjedzone,wypite;
        internal bool Zajety=>jem||pije;
        internal float Gotowy=>siadanie;
        internal int Kes=>1+(int)(czas/CzasKesa);
        internal void Jedz(){ if(podano&&!Zajety&&!zjedzone){jem=true;czas=0;} }
        internal void Pij(){ if(podano&&!Zajety&&!wypite){pije=true;czas=0;} }
        Vector3 szklanka;
        float wysokosc,poziom;
        internal bool Usiadz(Transform visual, Transform miejsce, Transform sztucce,string id=null,bool wspolnaPoza=false)
        {
            if(!visual||!miejsce||!sztucce)return false;
            lawka=miejsce;widelec=sztucce;rodzicSztuccow=widelec.parent;pozycjaLigi=wspolnaPoza;
            odlozona=widelec.localPosition;kierunek=widelec.localRotation;
            twarz=visual.GetComponentInChildren<BraxObozTwarzRuch>(true);
            var kosci=visual.GetComponentsInChildren<Transform>(true);
            Transform Kosc(string n)=>Array.Find(kosci,t=>t.name=="mixamorig"+n);
            Transform[] Para(string n)=>new[]{Kosc("Left"+n),Kosc("Right"+n)};
            biodra=Kosc("Hips");kregoslup=Kosc("Spine");glowa=Kosc("Head");
            bark=Kosc("RightArm");lokiec=Kosc("RightForeArm");
            uda=Para("UpLeg");kolana=Para("Leg");stopy=Para("Foot");palce=Para("ToeBase");
            ramiona=Para("Arm");przedramiona=Para("ForeArm");
            nadgarstki=Para("Hand");srodkowe=Para("HandMiddle1");
            // Lip seam at the centre of each v271 muzzle, transformed from
            // the face exporter into the local Head frame (Unity mirrors Z).
            kot=id!=null?id=="NYXA":twarz && twarz.kto=="NYXA" || visual.GetComponentInParent<BraxObozNyxa>();
            warga=kot?new Vector3(9.705987f,-.629152f,2.229672f):new Vector3(9.371142f,-.064632f,4.473421f);
            lewa=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigLeftHand");
            dlon=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigRightHand");
            for(int i=0;i<2;i++)if(!uda[i]||!kolana[i]||!stopy[i]||!palce[i]||
                !ramiona[i]||!przedramiona[i]||!nadgarstki[i]||!srodkowe[i])return false;
            if(!biodra||!kregoslup||!glowa||!bark||!lokiec||!dlon.Gotowa||!lewa.Gotowa)return false;
            if(id!=null && id!="BRAX" && id!="NYXA")
            {
                // Prefer an authored mouth marker. Other native rigs do not
                // share Brax's local head axes or the cat's muzzle offsets.
                var marker=Array.Find(kosci,t=>t.name=="OBÓZ · Usta" || t.name=="Mouth" || t.name=="Usta");
                var neck=Kosc("Neck");var top=Kosc("HeadTop_End")??Kosc("Head_End");
                float height=top?(top.position-glowa.position).magnitude:neck?(glowa.position-neck.position).magnitude*2f:0f;
                if(!marker && height<.02f*K)return false;
                // Bone-derived contact for rigs without a facial marker;
                // its visual fit remains part of the ten-character review.
                var mouth=marker?marker.position:glowa.position+Vector3.up*(height*.28f)+lawka.forward*(height*.45f);
                warga=glowa.InverseTransformPoint(mouth);
            }
            pozaPrzyStole.Przygotuj(kosci);
            return true;
        }

        internal void Zwolnij()
        {
            pozaPrzyStole.Cofnij();
            if(twarz)twarz.Kęs(-1);
            if(kawalek)UnityEngine.Object.Destroy(kawalek.gameObject);
            if(widelec){widelec.SetParent(rodzicSztuccow,false);widelec.gameObject.SetActive(false);widelec.localPosition=odlozona;widelec.localRotation=kierunek;}
            if(zestaw)UnityEngine.Object.Destroy(zestaw.gameObject);
            zestaw=null;kawalek=null;
        }
        internal void PrzygotujSprzatanie()
        {
            if(!zestaw||!podano||!zjedzone||!wypite)return;
            sprzatany=true;
            if(widelec)
            {
                widelec.SetParent(zestaw,false);
                widelec.localPosition=new Vector3(.146f,.019f,-.060f);
                widelec.localRotation=Quaternion.identity;
            }
        }
        internal void Przygotuj(Transform taca,Produkt danie,Produkt napoj,BraxObozPosilek stol)
        {
            zestaw=taca;
            widelec.gameObject.SetActive(true);
            kawalek=UnityEngine.Object.Instantiate(danie.kes,widelec,false);
            kawalek.localPosition=Vector3.forward*.171f;
            kawalek.gameObject.SetActive(false);
            miska=UnityEngine.Object.Instantiate(danie.model,taca,false);
            miska.localPosition=Vector3.up*.009f;
            porcja=miska.GetComponentInChildren<SkinnedMeshRenderer>(true);
            ksztalty=porcja && porcja.sharedMesh?Mathf.Min(3,porcja.sharedMesh.blendShapeCount):0;
            czysty=UnityEngine.Object.Instantiate(stol.pustyTalerz,taca,false);
            czysty.localPosition=miska.localPosition;czysty.gameObject.SetActive(false);
            miska.gameObject.SetActive(true);
            poziom=danie.wysokosc+.009f;
            kubek=UnityEngine.Object.Instantiate(napoj.model,taca,false);
            szklanka=new Vector3(-.157f,.009f,-.005f);
            kubek.localPosition=szklanka;wysokosc=napoj.wysokosc;
            szklo=UnityEngine.Object.Instantiate(stol.pustaSzklanka,taca,false);
            szklo.localPosition=szklanka;
            szklo.localScale=new Vector3(1.08f,wysokosc/.133f,1.08f);
            szklo.gameObject.SetActive(false);
            kubek.gameObject.SetActive(true);
        }
        float kontakt, potakiwanie, mowaStolu, uwagaStolu;
        internal void Rozmowa(bool mowi,bool slucha)
        {
            // Blend towards the opposite seat, never pull the mouth off
            // the calibrated fork or cup path. The listener nods once.
            if(mowi||slucha)
            {
                if(slucha&&uwagaStolu==0f)potakiwanie=0f;
                if(slucha)potakiwanie+=Time.deltaTime;
            }
            float krok=Time.deltaTime*4f;
            mowaStolu=Mathf.MoveTowards(mowaStolu,mowi?1f:0f,krok);
            uwagaStolu=Mathf.MoveTowards(uwagaStolu,slucha?1f:0f,krok);
            kontakt=Mathf.MoveTowards(kontakt,mowi||slucha?1f:0f,krok);
        }
        internal void Pozuj()
        {
            Vector3 przod=lawka.forward,bok=lawka.right,gora=Vector3.up;
            pozaPrzyStole.Cofnij();
            oddech+=Time.deltaTime;
            siadanie=Mathf.Min(1f,siadanie+Time.deltaTime/.38f);
            float siad=Mathf.SmoothStep(0,1,siadanie);
            // A bench is 45 cm above the floor. Anchor the pelvis above the
            // cushion contact plane, not inside the plank. Keep both soles level.
            if(!pozycjaLigi)
            {
                biodra.position=lawka.position+K*(gora*Mathf.Lerp(.58f,kot?.165f:.300f,siad)+przod*Mathf.Lerp(.29f,kot?-.035f:.005f,siad));
                if(kot)biodra.rotation=Quaternion.AngleAxis(28f*siad,bok)*biodra.rotation;
                for(int i=0;i<2;i++)
                {
                    float znak=i==0?-1f:1f;
                    var kostka=lawka.position+K*(przod*(kot?.37f:.354f)+bok*(znak*.172f)-gora*(kot?.306f:.332f));
                    Ustaw(uda[i],kolana[i],stopy[i],kostka,przod-bok*znak*.161f);
                    Celuj(stopy[i],palce[i],przod-gora*.455f+bok*(znak*.09f));
                }
            }
            if(jem)
            {
                czas+=Time.deltaTime;
                if(czas>=LiczbaKesow*CzasKesa){jem=false;czas=0;zjedzone=true;miska.gameObject.SetActive(false);czysty.gameObject.SetActive(true);}
            }
            if(pije)
            {
                czas+=Time.deltaTime;
                if(czas>=3.42f){pije=false;czas=0;wypite=true;kubek.gameObject.SetActive(false);szklo.gameObject.SetActive(true);}
            }
            float t=jem?czas%CzasKesa:0;
            float otworz=Przejscie(t,1.26f,1.54f)*(1-Przejscie(t,1.8f,1.99f));
            float zucie=Przejscie(t,1.93f,2.03f)*(1-Przejscie(t,2.29f,2.4f));
            float polknij=Przejscie(t,2.3f,2.4f)*(1-Przejscie(t,2.4f,2.54f));
            float picie=pije?Przejscie(czas,.65f,1.51f)*(1-Przejscie(czas,2.11f,2.93f)):0;
            if(pije)polknij=Przejscie(czas,1.83f,1.98f)*(1-Przejscie(czas,2.06f,2.36f));
            if(kawalek)
            {
                float widoczny=Przejscie(t,.86f,.98f)*(1-Przejscie(t,1.57f,1.8f));
                kawalek.gameObject.SetActive(jem && widoczny>.001f);
                kawalek.localScale=Vector3.one*widoczny;
            }
            if(twarz)twarz.Kęs(.48f*otworz+zucie*(.106f+.071f*Mathf.Cos(31*t))+.098f*picie);
            if(jem && ksztalty>0)
            {
                float stopien=((int)(czas/CzasKesa)+Przejscie(t,.89f,1.28f))*ksztalty/(float)LiczbaKesow;
                for(int i=0;i<ksztalty;i++)
                    porcja.SetBlendShapeWeight(i,100f*Mathf.Clamp01(1-Mathf.Abs(stopien-i-1)));
            }
            float chwyt=jem?Przejscie(czas,0,.48f)*(1-Przejscie(czas,LiczbaKesow*CzasKesa-.29f,LiczbaKesow*CzasKesa)):0;
            float doMiski=Przejscie(czas,.48f,.79f)*(1-Przejscie(czas,LiczbaKesow*CzasKesa-.57f,LiczbaKesow*CzasKesa-.29f));
            float unies=Przejscie(t,.86f,1.58f)*(1-Przejscie(t,1.8f,2.22f));
            float lyk=Przejscie(t,1.42f,1.72f)*(1-Przejscie(t,1.87f,2.17f));
            // Keep the seat and both feet fixed. Lead the fork with the chest,
            // then meet it halfway, releasing the shoulders during chewing.
            float nabieranie=Przejscie(t,.02f,.78f)*(1-Przejscie(t,1.05f,1.90f));
            float sklon=Przejscie(t,1.09f,1.44f)*(1-Przejscie(t,1.73f,2.12f));
            float wydech=Przejscie(t,1.93f,2.13f)*(1-Przejscie(t,2.23f,2.55f));
            float podnies=pije?Przejscie(czas,0,.61f)*(1-Przejscie(czas,2.97f,3.42f)):0;
            float doPrzodu=.108f+.011f*Mathf.Sin(2.05f*oddech+(kot?.9f:0))+
                chwyt*(.105f+(kot?.18f:.225f)*nabieranie+.092f*sklon)+
                .135f*podnies*(1-picie)+.12f*przejecie;
            float naBok=chwyt*(.035f*nabieranie-.020f*sklon)+.058f*przejecie;
            Celuj(kregoslup,glowa,gora+przod*doPrzodu+bok*naBok);
            pozaPrzyStole.Tulow(bok,chwyt*(-4*nabieranie+2*sklon)-5*przejecie,
                chwyt*(1.7f+2.6f*nabieranie-2.4f*wydech)+2.5f*przejecie);
            for(int i=0;i<2;i++)
            {
                float znak=i==0?-1f:1f;
                Vector3 przyUdzie=lawka.position+K*(bok*znak*.286f+gora*.33f+przod*.19f);
                Ustaw(ramiona[i],przedramiona[i],nadgarstki[i],przyUdzie,bok*znak*.63f-gora);
                Celuj(nadgarstki[i],srodkowe[i],-bok*znak*.93f+przod*.32f-gora*.35f);
            }
            Vector3 pysk=glowa.TransformVector(warga);
            var spojrzenie=przod-gora*(.35f+.34f*chwyt*(1+nabieranie)-.17f*lyk
                -.13f*polknij-.30f*picie+.31f*przejecie);
            if(kontakt>0f&&!jem&&!pije&&przejecie<=0f)
            {
                float ruch=Mathf.Sin(Mathf.Clamp01((potakiwanie-.45f)/.52f)*Mathf.PI);
                var cel=przod+gora*(.014f-.088f*ruch*uwagaStolu+.023f*Mathf.Sin(oddech*7f)*mowaStolu)
                    +bok*(.032f*Mathf.Sin(oddech*3.3f)*mowaStolu);
                spojrzenie=Vector3.Lerp(spojrzenie,cel,kontakt);
            }
            glowa.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(pysk,spojrzenie),siad)*glowa.rotation;
            if(jem)
            {

                var start=lawka.TransformPoint(odlozona);
                var ust=glowa.TransformPoint(warga)-gora*(.004f*K);
                int kes=(int)(czas/CzasKesa);
                float zjedzono=kes*3f/LiczbaKesow;
                var jedzenie=lawka.position+K*(przod*.58f+gora*(.30f+poziom*(1-.10f*zjedzono))+bok*((kes%3-1)*.045f));
                var obrot=Quaternion.Slerp(lawka.rotation*kierunek,lawka.rotation*Quaternion.Euler(32,-47,0),doMiski);
                obrot=Quaternion.Slerp(obrot,lawka.rotation*Quaternion.Euler(-4,-139,0),unies);
                var cel=Vector3.Lerp(jedzenie,ust,unies)-obrot*Vector3.forward*(.179f*K);
                float nadRantem=.08f*4*doMiski*(1-doMiski)+.105f*4*unies*(1-unies);
                var uchwyt=Vector3.Lerp(start,cel,doMiski)+gora*K*nadRantem;
                // The thick padded palm reaches the handle from above. Blend
                // the handle into the grip instead of snapping it off the table.
                uchwyt+=gora*(K*.064f*chwyt*(1-doMiski));
                var nad=dlon.nadgarstek;
                Quaternion orientacja=WarstwaPosilku.Widelec(dlon,obrot,unies,doMiski);
                var odstep=(orientacja*Quaternion.Inverse(nad.rotation))*(dlon.Srodek(.005f)-nad.position);
                var docelowy=Vector3.Lerp(nad.position,uchwyt-odstep,chwyt)+gora*(K*.6f*chwyt*(1-chwyt));
                var obrotDloni=Quaternion.Slerp(nad.rotation,orientacja,chwyt);
                Ustaw(bark,lokiec,nad,docelowy,bok*.66f-gora);
                nad.rotation=obrotDloni;
                widelec.SetPositionAndRotation(Vector3.Lerp(start,dlon.Srodek(.005f),Przejscie(chwyt,.75f,1)),obrot);
                pozaPrzyStole.Palce(dlon,widelec.position,obrot,Przejscie(chwyt,.55f,1),false,kot);
            }
            else if(zestaw && !podano)
            {
                widelec.SetPositionAndRotation(zestaw.TransformPoint(new Vector3(.146f,.019f,-.060f)),zestaw.rotation);
                if(przejecie>0)
                {
                    var nad=dlon.nadgarstek;
                    var orient=WarstwaPosilku.Taca(dlon,lawka.rotation);
                    var brzeg=zestaw.TransformPoint(new Vector3(-.018f,kot?.041f:.050f,-.153f));
                    var cel=brzeg-(orient*Quaternion.Inverse(nad.rotation))*(dlon.Srodek(.005f)-nad.position);
                    var poza=Quaternion.Slerp(nad.rotation,orient,przejecie);
                    Ustaw(bark,lokiec,nad,Vector3.Lerp(nad.position,cel,przejecie)+gora*(K*.46f*przejecie*(1-przejecie)),bok*.66f-gora);
                    nad.rotation=poza;
                    pozaPrzyStole.Brzeg(przod,gora,przejecie,kot);
                }
            }
            else if(!sprzatany){widelec.localPosition=odlozona;widelec.localRotation=kierunek;}
            if(kubek)
            {
                if(pije)
                {
                    var rot=lawka.rotation*Quaternion.Euler(-47*picie,0,0);
                    var start=zestaw.TransformPoint(szklanka);
                    var usta=glowa.TransformPoint(warga)-gora*(.004f*K);
                    var szczyt=usta-rot*(Vector3.up*wysokosc-Vector3.forward*.033f)*K;
                    var dno=Vector3.Lerp(start,szczyt,picie)+K*(gora*.19f-bok*.07f)*(4*picie*(1-picie));
                    var srodekSzkla=dno+rot*Vector3.up*(Mathf.Max(wysokosc*.51f,kot?.070f:.086f)*K);
                    var chwytSzkla=srodekSzkla-rot*Vector3.right*(.036f*K);
                    var r=nadgarstki[0];
                    var orient=WarstwaPosilku.Szklanka(lewa,rot,picie);
                    var nad=chwytSzkla-(orient*Quaternion.Inverse(r.rotation))*(lewa.Srodek(.008f)-r.position);
                    var poza=Quaternion.Slerp(r.rotation,orient,podnies);
                    Ustaw(ramiona[0],przedramiona[0],r,Vector3.Lerp(r.position,nad,podnies)+gora*(K*.42f*podnies*(1-podnies)),-bok*.74f-gora);
                    r.rotation=poza;
                    kubek.SetPositionAndRotation(dno,rot);
                    pozaPrzyStole.Palce(lewa,srodekSzkla,rot,Przejscie(podnies,.58f,1),true,kot);
                }
                else {kubek.localPosition=szklanka;kubek.localRotation=Quaternion.identity;}
            }
        }
    }

    // A hard cut resets the camera solver. It must never sweep from one
    // table through other guests, furniture or the serving counter.
    int ujecie=-1;
    void WyzerujKadrPosilku()
    {
        ujecie=-1;kadrKesa=kadrPodania=0f;kamera.Reset();
    }
    void UjeciePosilku(int id,Vector3 srodek,Vector3 rozmiar,Vector3 kierunek,Transform obiekt)
    {
        if(ujecie!=id){kamera.Reset();ujecie=id;}
        kamera.Show(gracz,new Bounds(srodek,rozmiar*K),kierunek,obiekt,.82f,1.05f*K);
    }
    void KadrPosilkuDnia()
    {
        if(!gracz.view||brax==null||!brax.lawka)return;
        Vector3 gora=Vector3.up;
        // A seated pair is the opening shot. Keep the central aisle in
        // the foreground, looking across the table rather than down a back.
        if(siadanieDnia<1f)
        {
            var start=brax.lawka;
            UjeciePosilku(0,start.position+K*(gora*.52f+start.forward*.93f),
                new Vector3(1.45f,1.32f,2.6f),-start.right+gora*.32f,start);
            return;
        }
        // Hold one side of the table across the reply. A reverse cut
        // on each line would swap both faces left-to-right.
        var rozmowy=ligaPosilku.Rozmowy;
        if(rozmowy&&rozmowy.PrzyStoleTrwa&&rozmowy.MowiZawodnik>=0&&rozmowy.Adresat>=0)
        {
            int pierwszy=rozmowy.MowiZawodnik&~1;
            var a=goscieDnia[pierwszy].lawka;var b=goscieDnia[pierwszy+1].lawka;
            UjeciePosilku(40+pierwszy,(a.position+b.position)*.5f+gora*(.66f*K),
                new Vector3(1.32f,1.24f,2.64f),-a.right+a.forward*.12f+gora*.18f,a);
            return;
        }
        int adresat=dostawaDnia>=0?dostawaDnia:sprzatanieDnia;
        if(adresat>=0&&obsluga.PrzyStole)
        {
            var miejsce=goscieDnia[adresat].lawka;
            var cel=miejsce.position+K*(gora*.61f+miejsce.right*.22f+miejsce.forward*.12f);
            UjeciePosilku(10+adresat+(sprzatanieDnia>=0?10:0),cel,new Vector3(1.58f,1.55f,1.62f),
                -miejsce.right+miejsce.forward*.48f+gora*.26f,miejsce);
            return;
        }
        if(PodanoDnia==goscieDnia.Length&&ZjedzonoDnia<goscieDnia.Length)
        {
            // Show the selected athlete's first bite and sip. Cut away
            // to a pair at the other table in the middle of the meal.
            bool para=wspolnyStol>=3.8f&&wspolnyStol<7.5f;
            var g=brax;
            if(para||!brax.zestaw)
            {
                float daleko=-1f;
                for(int i=0;i<goscieDnia.Length;i++)
                {
                    if(zapisanoDnia[i])continue;
                    float d=(goscieDnia[i].lawka.position-brax.lawka.position).sqrMagnitude;
                    if(d>daleko){daleko=d;g=goscieDnia[i];}
                }
            }
            var t=g.lawka;
            var fokus=t.position+K*(gora*.55f+t.forward*(para?.93f:.31f));
            var rozmiar=para?new Vector3(1.32f,1.29f,2.58f):new Vector3(1.09f,1.06f,1.04f);
            UjeciePosilku(para?2:3,fokus,rozmiar,-t.right+t.forward*(para?.09f:.76f)+gora*.24f,t);
            return;
        }
        // Do not insert a single frame of the corridor between cutaways.
        if(obsluga.SkrotDrogi)return;
        if(obsluga.PrzyWydawce||obsluga.WTrasie)
        {
            var os=obsluga.sala;
            var bok=os.right*(obsluga.Sprzata?-1f:1f);
            UjeciePosilku(obsluga.PrzyWydawce?4:5,obsluga.PunktKadru,
                new Vector3(1.2f,1.56f,1.22f),bok-os.forward*.58f+gora*.24f,obsluga.transform);
        }
    }

    void OnDisable()=>Wyczysc();
    void Wyczysc()
    {
        if(PosilekDniaTrwa || goscieDnia!=null){ZakonczPosilekDnia();return;}
        WyzerujKarte();
        if(obsluga && wDrodze!=null)obsluga.Anuluj();
        wDrodze=null;
        if(drugi!=null && nyxa)nyxa.WstanOdStolu();
        drugi?.Zwolnij();brax?.Zwolnij();
        drugi=null;brax=null;menu=false;razem=false;
        if(aktywny==this)aktywny=null;
        if(numer>=0 && gracz && gracz.ready && gracz.view && !gracz.seat)gracz.PrzywrocPoBiezni();
        numer=-1;kadrKesa=kadrPodania=0;kamera.Reset();
    }
    internal static void Celuj(Transform a,Transform b,Vector3 cel)
    {
        var kier=b.position-a.position;
        if(kier.sqrMagnitude>1e-8f && cel.sqrMagnitude>1e-8f)
            a.rotation=Quaternion.FromToRotation(kier,cel)*a.rotation;
    }
    // Two-bone IK with a fixed pole. Both lengths come from the actual rig.
    internal static void Ustaw(Transform a,Transform b,Transform c,Vector3 koniec,Vector3 biegun)
    {
        Vector3 v=koniec-a.position;
        float x=(b.position-a.position).magnitude,y=(c.position-b.position).magnitude;
        if(x<.001f||y<.001f||v.sqrMagnitude<1e-8f)return;
        float d=Mathf.Clamp(v.magnitude,Mathf.Abs(x-y)+.0005f,x+y-.0005f);
        var os=v.normalized;
        var bok=Vector3.ProjectOnPlane(biegun,os).normalized;
        float r=(x*x-y*y+d*d)/(2f*d);
        Celuj(a,b,os*r+bok*Mathf.Sqrt(Mathf.Max(0,x*x-r*r)));
        Celuj(b,c,a.position+os*d-b.position);
    }
    static float Przejscie(float t,float a,float b)=>Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

    int Naprzeciw()
    {
        var punkt=brax.lawka.TransformPoint(new Vector3(0,0,1.86f));
        for(int j=0;j<miejsca.Length;j++)
            if((miejsca[j].transform.position-punkt).sqrMagnitude<.0025f)return j;
        return -1;
    }
    void Zamow(Gosc g)
    {
        var taca=Instantiate(szablon,transform,false);
        int kto=g==brax?0:1;
        g.Przygotuj(taca,dania[danie[kto]],napoje[napoj[kto]],this);
        wDrodze=g;obsluga.Zamow(g.lawka,taca);
    }
    void Przyjmij()
    {
        if(!obsluga||!obsluga.Wolna||brax.zestaw)return;
        if(!ZrodlaPosilku(out var problem)){BladPosilku(problem);return;}
        if(razem)
        {
            int i=Naprzeciw();
            var g=new Gosc();
            if(i<0||!nyxa||!g.Usiadz(nyxa.ramka,miejsca[i].transform,sztucce[i])||!nyxa.UsiadzDoStolu(g.lawka))
            {
                razem=false;osoba=0;Przewin();BraxSport.Pokaz(BraxObozPlan.Rywal+" · TERAZ NIEDOSTĘPNY",1.7f);return;
            }
            drugi=g;
        }
        menu=false;Zamow(brax);
    }
    void LateUpdate()
    {
        if(PosilekDniaTrwa){KrokPosilkuDnia();return;}
        if(!gracz || !gracz.seat || !gracz.ready)
        {
            if(numer>=0)Wyczysc();
            return;
        }
        if(gracz.Paused)return;
        if(numer<0 || miejsca[numer]!=gracz.seat)
        {
            Wyczysc();
            int k=Array.IndexOf(miejsca,gracz.seat);
            if(k<0 || !sztucce[k])return;
            var g=new Gosc();
            if(!g.Usiadz(gracz.visual,miejsca[k].transform,sztucce[k]))return;
            brax=g;numer=k;aktywny=this;menu=true;
        }
        if(wDrodze!=null)wDrodze.przejecie=obsluga.Przejecie;
        if(wDrodze!=null && obsluga.Podano)
        {
            wDrodze.podano=true;wDrodze=null;
        }
        if(drugi!=null)
        {
            if(!nyxa||!nyxa.PrzyStole){Wyczysc();return;}
            nyxa.PrzyStoleKrok(Time.deltaTime);
            if(!drugi.zestaw && obsluga.Wolna)Zamow(drugi);
            if(drugi.podano && !drugi.Zajety){if(!drugi.zjedzone)drugi.Jedz();else drugi.Pij();}
            drugi.Pozuj();
        }
        brax.Pozuj();

        if(gracz.view)
        {
            var lawka=brax.lawka;
            // Widen for service. Move to a closer three-quarter view as the player eats.
            float dt=Time.deltaTime;
            bool serwis=obsluga && obsluga.Wydaje;
            kadrPodania=Mathf.MoveTowards(kadrPodania,serwis?1:0,dt*1.9f);
            kadrKesa=Mathf.MoveTowards(kadrKesa,brax.Zajety&&!serwis?1:0,dt*1.16f);
            float podaj=Mathf.SmoothStep(0,1,kadrPodania),blisko=Mathf.SmoothStep(0,1,kadrKesa);
            float srodek=Mathf.Lerp(drugi!=null?.93f:.18f,.25f,blisko);
            float glebokosc=Mathf.Lerp(drugi!=null?2.65f:1.04f,1.04f,blisko)+.84f*podaj;
            var spojrzenie=lawka.position+K*(Vector3.up*(.37f+.24f*blisko)+lawka.forward*srodek);
            var obrys=new Bounds(spojrzenie,new Vector3(1.04f+.57f*podaj,1.8f-.78f*blisko,glebokosc)*K);
            var kierunek=-lawka.right+lawka.forward*((drugi!=null?.08f:.54f)+blisko*.50f)+Vector3.up*(.42f-.14f*blisko);
            kamera.Show(gracz,obrys,kierunek,lawka,.72f,(1.65f-blisko*.45f)*K);
        }
    }
}
