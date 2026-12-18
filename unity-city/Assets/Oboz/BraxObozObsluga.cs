using UnityEngine;

// Distances below are in the dining room frame, whose parent already carries K.
[DefaultExecutionOrder(242)]
public sealed class BraxObozObsluga : MonoBehaviour
{
    public Transform sala, model, taca, grzbiet, glowa;
    public Transform miednica;
    public Transform[] uda,kolana,stopy,bark, lokiec, dlon, palec;
    public AnimationClip postoj, krok;
    public float metryNaSekunde;
    public BraxObozPosilek stol;
    const float K=BraxObozZawodnik.K;
    // Domyślnie dawna wydawka w sali. Gdy stoi aneks kuchni (właściciel 18.12), edytor ustawia punkt przy
    // kuchence, tacę na jej blacie i drogę przez drzwi aneksu: kucharka wychodzi z kuchni z tacą.
    public Vector3 kuchnia=new Vector3(-2.14f,.16f,3.09f);
    public Vector3 podajnik=new Vector3(-2.14f,1.064f,3.74f);
    public bool aneks;
    public Vector3 wAneksie, drzwiAneksu, zaDrzwiami;
    static readonly Vector3 U=Vector3.up, F=Vector3.forward, R=Vector3.right;
    Vector3[] droga=new Vector3[5];
    int Ostatni=>droga.Length-1;
    enum Etap { Wolna, Odbior, Droga, Podanie, Powrot, Odlozenie }
    Etap etap;
    int punkt;
    float czas,faza,ramiona;
    bool sprzata,naczyniaWRekach;
    Vector3 odbiorNaczyn;
    Quaternion obrotNaczyn;
    Vector3 bazaMiednicy;
    public float Przejecie=>Wydaje?S(1.70f,2.14f,czas)*(1-S(2.96f,3.33f,czas)):0;
    readonly Transform[] palce=new Transform[30];
    void Awake()
    {
        if(miednica)bazaMiednicy=miednica.localPosition;
        if(!model)return;
        var szkielet=model.GetComponentsInChildren<Transform>(true);
        for(int i=0;i<2;i++)for(int j=0;j<5;j++)for(int k=0;k<3;k++)
        {
            string n=(i==0?"Bip01 L Finger":"Bip01 R Finger")+j+(k==0?"":k.ToString());
            palce[i*15+j*3+k]=System.Array.Find(szkielet,x=>x.name==n);
        }
    }
    void ChwycBokTacy(int i,float znak,Vector3 brzeg,float sklon)
    {
        int start=i*15;
        var bok=transform.right*znak;
        var przod=transform.forward;
        var kier=przod-bok*.37f-U*.205f;
        var wskazujacy=palce[start+3];var maly=palce[start+12];
        if(!wskazujacy||!maly)
        {
            BraxObozPosilek.Celuj(dlon[i],palec[i],Vector3.Lerp(palec[i].position-dlon[i].position,kier*(.088f*K),ramiona));
            return;
        }
        var teraz=Quaternion.LookRotation(palec[i].position-dlon[i].position,wskazujacy.position-maly.position);
        var zmiana=Quaternion.LookRotation(kier,U+bok*.22f)*Quaternion.Inverse(teraz);
        dlon[i].rotation=Quaternion.Slerp(Quaternion.identity,zmiana,ramiona)*dlon[i].rotation;
        for(int j=0;j<5;j++)
        {
            var punkt=j==0?bok*.202f+U*.043f-przod*(.025f+.042f*sklon):
                bok*(.212f-.002f*j)+U*(.043f-.008f*j)+przod*(.051f-.012f*j-.046f*sklon);
            for(int k=0;k<2;k++)
            {
                int n=start+j*3+k;
                var a=palce[n];var b=palce[n+1];
                if(!a||!b)continue;
                var cel=brzeg+K*punkt-a.position;
                if(k==0)cel+=(bok*.018f+U*.009f)*K;
                if(cel.sqrMagnitude<1e-9f)continue;
                var delta=Quaternion.FromToRotation(b.position-a.position,cel);
                a.rotation=Quaternion.Slerp(Quaternion.identity,delta,ramiona)*a.rotation;
            }
        }
    }
    Vector3 strona,cel,przod;
    public bool Wolna=>etap==Etap.Wolna;
    public bool Podano=>!sprzata && (etap==Etap.Powrot || Wolna);
    public bool Wydaje=>!sprzata && etap==Etap.Podanie;
    public bool Sprzata=>sprzata && !Wolna;
    public bool Odebrano { get; private set; }
    internal bool Wraca=>etap==Etap.Powrot;
    internal bool WTrasie=>etap==Etap.Droga||Wraca;
    internal bool SkrotDrogi=>WTrasie&&stol.PosilekAutomatyczny&&stol.gracz.view&&
        (Wraca ? !sprzata||stol.SprzatnietoDnia<BraxLigaTabela.Limit-1 : sprzata||stol.PodanoDnia>0);
    internal bool PrzyStole=>etap==Etap.Podanie;
    internal bool PrzyWydawce=>etap==Etap.Odbior||etap==Etap.Odlozenie;
    internal Vector3 PunktKadru
    {
        get
        {
            var srodek=transform.position+U*(1.20f*K);
            // On the way to collect a tray it is still on a distant table.
            if(!taca || (sprzata && !naczyniaWRekach && !PrzyStole))return srodek;
            return Vector3.Lerp(srodek,taca.position,.5f);
        }
    }
    static bool ParaGotowa(Transform[] para)=>para!=null&&para.Length>=2&&para[0]&&para[1];
    public bool Gotowa
    {
        get
        {
            if(!isActiveAndEnabled||!sala||!model||!postoj||!krok||!miednica||!grzbiet||!glowa)return false;
            return ParaGotowa(uda)&&ParaGotowa(kolana)&&ParaGotowa(stopy)&&ParaGotowa(bark)&&
                ParaGotowa(lokiec)&&ParaGotowa(dlon)&&ParaGotowa(palec);
        }
    }
    public string Status=>Wolna?"W KUCHNI":
        sprzata?Wraca?"ODNOSZENIE NACZYŃ":etap==Etap.Odlozenie?"ODKŁADANIE W KUCHNI":"SPRZĄTANIE":
        Wraca?"POWRÓT DO KUCHNI":etap==Etap.Odbior?"W KUCHNI":etap==Etap.Droga?"W DRODZE":"PODAWANIE";
    void PrzygotujDroge(Transform miejsce,Transform punktPodania)
    {
        var p=sala.InverseTransformPoint(miejsce.position);
        przod=sala.InverseTransformDirection(miejsce.forward);
        strona=sala.InverseTransformDirection(miejsce.right);
        // Through the central passage, then through the gap behind this bench.
        // Stand off the diner's shoulder so the serving line clears their back.
        var podloga=new Vector3(p.x,.16f,p.z);
        float z=podloga.z-przod.z*.67f;
        int n=0;
        if(droga.Length!=(aneks?8:5))droga=new Vector3[aneks?8:5];
        droga[n++]=kuchnia;
        if(aneks)
        {
            // Od kuchenki do drzwi aneksu, przez drzwi, wzdłuż tylnej ściany sali przed wydawką.
            droga[n++]=wAneksie;droga[n++]=drzwiAneksu;droga[n++]=zaDrzwiami;
            droga[n++]=new Vector3(0,.16f,zaDrzwiami.z);
        }
        else droga[n++]=new Vector3(0,.16f,kuchnia.z);
        droga[n++]=new Vector3(0,.16f,z);
        droga[n++]=new Vector3(p.x+strona.x*.465f,.16f,z);
        droga[n++]=podloga+strona*.465f-przod*.35f;
        cel=p+przod*.58f+U*.30f;
        if(punktPodania)cel=sala.InverseTransformPoint(punktPodania.position);
    }
    public void Zamow(Transform miejsce,Transform zestaw,Transform punktPodania=null)
    {
        if(!Wolna||!Gotowa||!miejsce||!zestaw)return;
        PrzygotujDroge(miejsce,punktPodania);
        sprzata=false;naczyniaWRekach=false;Odebrano=false;
        taca=zestaw;
        taca.SetParent(sala,false);
        taca.localPosition=podajnik;
        taca.localRotation=Quaternion.identity;
        taca.gameObject.SetActive(true);
        punkt=1;czas=0;etap=Etap.Odbior;
    }
    public bool Sprzatnij(Transform miejsce,Transform zestaw,Transform punktPodania=null)
    {
        if(!Wolna||!Gotowa||!miejsce||!zestaw)return false;
        PrzygotujDroge(miejsce,punktPodania);
        sprzata=true;naczyniaWRekach=false;Odebrano=false;
        taca=zestaw;odbiorNaczyn=zestaw.position;obrotNaczyn=zestaw.rotation;
        // The used tray remains on its measured tabletop while the chef
        // walks out empty-handed. It moves only after both hands reach it.
        punkt=1;czas=0;ramiona=0;etap=Etap.Droga;return true;
    }
    public void Anuluj()
    {
        if(etap==Etap.Powrot||Wolna)
        {taca=null;sprzata=false;naczyniaWRekach=false;Odebrano=false;return;}
        if(etap==Etap.Odbior){etap=Etap.Wolna;ramiona=0;}
        else if(etap==Etap.Odlozenie){etap=Etap.Wolna;ramiona=0;}
        else {punkt=etap==Etap.Podanie?Ostatni-1:Mathf.Max(0,punkt-1);etap=Etap.Powrot;}
        taca=null;czas=0;sprzata=false;naczyniaWRekach=false;Odebrano=false;
    }
    static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    void Obroc(Vector3 kier,float dt)
    {
        if(kier.sqrMagnitude>.00001f)
            transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.LookRotation(kier),
                dt*(stol.PosilekDniaTrwa?300f:245f));
    }
    void LateUpdate()
    {
        if(!stol||!stol.gracz||stol.gracz.Paused||!model||!krok||!postoj)return;
        if(Wolna && (stol.gracz.transform.position-transform.position).sqrMagnitude>24*24*K*K)return;
        float dt=Time.deltaTime;
        czas+=dt;
        bool idzie=false;
        if(WTrasie)
        {
            // Show the opening walk and the final return in real time.
            // During an edit, advance only the walk along its original four
            // segments. Never skip a pickup, hand-off, bite or dish return.
            bool montaz=SkrotDrogi;
            for(int segment=0;segment<Ostatni&&WTrasie;segment++)
            {
                var v=droga[punkt]-transform.localPosition;
                if(!montaz)
                {
                    Obroc(v,dt);
                    if(v.sqrMagnitude>=.00001f&&Vector3.Dot(transform.localRotation*F,v.normalized)<=.91f)break;
                }
                float predkosc=stol.PosilekDniaTrwa?1.55f:1.21f;
                var po=Vector3.MoveTowards(transform.localPosition,droga[punkt],montaz?v.magnitude:predkosc*dt);
                float dystans=(po-transform.localPosition).magnitude;
                idzie=!montaz&&dystans>.0001f;
                faza+=dystans/Mathf.Max(.4f,metryNaSekunde);
                transform.localPosition=po;
                if((po-droga[punkt]).sqrMagnitude>=.00001f)break;
                if(etap==Etap.Powrot && punkt==0){etap=sprzata&&taca?Etap.Odlozenie:Etap.Wolna;czas=0;}
                else if(etap==Etap.Droga && punkt==Ostatni){etap=Etap.Podanie;czas=0;}
                else punkt+=etap==Etap.Powrot?-1:1;
                if(!montaz)break;
            }
            if(montaz)transform.localRotation=Quaternion.LookRotation(PrzyStole?przod:F);
        }
        if(PrzyStole)Obroc(przod,dt);
        if(Wolna||PrzyWydawce)Obroc(F,dt);
        var klip=idzie?krok:postoj;
        miednica.localPosition=bazaMiednicy;
        klip.SampleAnimation(model.gameObject,(idzie?faza:Time.time)%Mathf.Max(klip.length,.01f));
        float sklon=0f;
        var niesiona=transform.position+transform.forward*(.395f*K)+U*((1.055f+.009f*Mathf.Sin(10*faza))*K);
        var brzeg=niesiona;
        if(etap==Etap.Odbior)
        {
            ramiona=S(.06f,.5f,czas);
            sklon=.51f*ramiona*(1-S(.68f,1.19f,czas));
            brzeg=Vector3.Lerp(sala.TransformPoint(podajnik),niesiona,S(.59f,1.21f,czas));
            if(czas>=1.28f){etap=Etap.Droga;czas=0;}
        }
        else if(etap==Etap.Podanie && sprzata)
        {
            ramiona=S(.06f,.64f,czas);
            sklon=.68f*S(.04f,.65f,czas)*(1-S(.85f,1.8f,czas));
            brzeg=Vector3.Lerp(odbiorNaczyn,niesiona,S(.72f,1.94f,czas));
            if(czas>=.72f)naczyniaWRekach=true;
            if(czas>=2.2f){etap=Etap.Powrot;punkt=Ostatni-1;czas=0;}
        }
        else if(etap==Etap.Podanie)
        {
            // First rest the entire tray on the near plank. The seated guest
            // pulls it in only after both serving hands have let go.
            float podaj=S(.48f,1.31f,czas), odloz=S(1.14f,1.55f,czas);
            sklon=S(.21f,1.34f,czas)*(1-S(1.72f,2.37f,czas));
            ramiona=1-S(1.59f,2.16f,czas);
            var brzegStolu=cel+strona*.465f-przod*.048f;
            var nadStolem=brzegStolu-przod*.056f+U*.045f;
            brzeg=Vector3.Lerp(niesiona,sala.TransformPoint(nadStolem),podaj);
            brzeg=Vector3.Lerp(brzeg,sala.TransformPoint(brzegStolu),odloz);
            brzeg=Vector3.Lerp(brzeg,sala.TransformPoint(cel),S(2.15f,2.95f,czas));
            if(czas>=3.39f){taca=null;etap=Etap.Powrot;punkt=Ostatni-1;czas=0;}
        }
        else if(etap==Etap.Odlozenie)
        {
            // Return with the real empty plate, glass and fork, then place
            // the complete tray back on the kitchen counter before release.
            brzeg=Vector3.Lerp(niesiona,sala.TransformPoint(podajnik),S(.08f,.94f,czas));
            sklon=.51f*S(.08f,.64f,czas)*(1-S(.96f,1.36f,czas));
            ramiona=1-S(.97f,1.38f,czas);
            if(czas>=1.42f)
            {
                if(taca){taca.position=sala.TransformPoint(podajnik);taca.rotation=sala.rotation;}
                taca=null;naczyniaWRekach=false;Odebrano=true;etap=Etap.Wolna;
            }
        }
        else if(etap==Etap.Powrot && sprzata && naczyniaWRekach)ramiona=1f;
        else if(etap==Etap.Powrot||Wolna)ramiona=Mathf.MoveTowards(ramiona,0,dt*3);
        if(taca && (!sprzata||naczyniaWRekach))
        {
            taca.position=brzeg;
            taca.rotation=sprzata&&etap==Etap.Podanie?Quaternion.Slerp(obrotNaczyn,transform.rotation,S(.72f,1.94f,czas)):
                etap==Etap.Podanie?Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(sala.TransformDirection(przod)),S(.18f,.87f,czas)):transform.rotation;
        }
        if(ramiona<.001f)return;
        var os=transform.right;
        if(sklon>0)
        {
            Vector3 l=stopy[0].position,r=stopy[1].position;
            Quaternion ql=stopy[0].rotation,qr=stopy[1].rotation;
            miednica.position+=(transform.forward*.184f-U*.111f)*(sklon*K);
            miednica.rotation=Quaternion.AngleAxis(26f*sklon,os)*miednica.rotation;
            // Both thighs are children of Bip01 Spine on this rig. Resolve
            // the legs after bending the spine or the feet lift off the floor.
            grzbiet.rotation=Quaternion.AngleAxis(51f*sklon,os)*grzbiet.rotation;
            for(int i=0;i<2;i++)
            {
                BraxObozPosilek.Ustaw(uda[i],kolana[i],stopy[i],i==0?l:r,transform.forward);
                stopy[i].rotation=i==0?ql:qr;
            }
        }
        glowa.rotation=Quaternion.AngleAxis(12*ramiona-54*sklon,os)*glowa.rotation;
        for(int i=0;i<2;i++)
        {
            float bok=i==0?-1:1;
            var nad=brzeg+K*(os*(.282f*bok)-transform.forward*(.093f+.046f*sklon)+U*.065f);
            var punktDlon=Vector3.Lerp(dlon[i].position,nad,ramiona);
            BraxObozPosilek.Ustaw(bark[i],lokiec[i],dlon[i],punktDlon,os*bok*.82f-U);
            ChwycBokTacy(i,bok,brzeg,sklon);
        }
    }
}
