using UnityEngine;

// The camp station owns the exercise pose until the player finishes or leaves.
[DefaultExecutionOrder(180)]
public sealed class BraxObozRuchStanowiska : MonoBehaviour
{
    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    BraxObozTrainingStation stacja;
    Transform biodra, lewa, prawa, stopaL, stopaP, barkL, barkP;
    Vector3 powrot, polozeniePozy, poczatekCiezaru;
    Quaternion orientacja, obrotPowrotu;
    Vector3[] pozycjeCiezarow;
    Quaternion[] obrotyCiezarow;
    Vector3 osSprzetu;
    Transform przedramieL,przedramieP;
    Transform plecy,szyja,udoL,udoP,kolanoL,kolanoP;
    Dlon chwytL,chwytP;
    Transform drugaHantla, glowa;
    float czasJazdy;
    Vector3 osDrugiejHantli;

    public struct Dlon
    {
        public Transform nadgarstek, srodkowy, wskazujacy, maly, kciuk;
        public bool Gotowa => nadgarstek && srodkowy && wskazujacy && maly && kciuk;
        public Vector3 Os => (wskazujacy.position-maly.position).normalized;

        public static Dlon Znajdz(Transform[] kosci,string nazwa)
        {
            Dlon d=default;
            foreach(var k in kosci)
            {
                if(k.name==nazwa)d.nadgarstek=k;
                else if(k.name==nazwa+"Middle1")d.srodkowy=k;
                else if(k.name==nazwa+"Index1")d.wskazujacy=k;
                else if(k.name==nazwa+"Pinky1")d.maly=k;
                else if(k.name==nazwa+"Thumb1")d.kciuk=k;
            }
            return d;
        }

        public Vector3 Srodek(float promien)
        {
            Vector3 os=Os;
            Vector3 wzdluz=Vector3.ProjectOnPlane(srodkowy.position-nadgarstek.position,os).normalized;
            Vector3 wnetrze=Vector3.Cross(os,wzdluz);
            if(Vector3.Dot(wnetrze,kciuk.position-nadgarstek.position)<0f)wnetrze=-wnetrze;
            return srodkowy.position+wnetrze*((promien+.018f)*K)-wzdluz*(.005f*K);
        }
    }
    bool tor, poprzedniKontroler, wLocie, ruszylSkok;
    float czasLotu, dlugoscLotu;
    Transform ladunek;
    Vector3 pozycjaLadunku, skalaLadunku, kierunekLadunku;
    BraxObozPrzeciaganie para;
    Quaternion obrotLadunku;
    const float DystansPrzenoszenia=1.8f*K;
    Vector3 pozycjaOpony, osOpony;
    Quaternion obrotOpony;
    Mesh rowerOryginal,rowerRuch;
    Vector3[] startPedalow,wierzcholkiPedalow,startNormalnych,normalnePedalow;
    float fazaPoczatkowaPedalow;
    string ruch;
    Vector3 kotwica, offsetKamery;
    readonly BraxObozKadr kadr=new BraxObozKadr();
    Transform sanie;
    MeshFilter wybraneSanie;
    Mesh pelneSanie;
    Vector3[] ulozenieTalerzy;
    bool[] widocznoscTalerzy;
    Collider[] kolizjeGryfu;
    bool[] stanKolizjiGryfu;

    void ZalozTalerze()
    {
        // The plate pairs run from outside to inside in the source FBX.
        // Pack selected discs against the inner collar, leaving no gaps.
        var stos=stacja.ciezary;
        ulozenieTalerzy=(Vector3[])pozycjeCiezarow.Clone();
        widocznoscTalerzy=new bool[stos.Length];
        kolizjeGryfu=new Collider[stos.Length];stanKolizjiGryfu=new bool[stos.Length];
        for(int i=0;i<stos.Length;i++)
        {
            var c=kolizjeGryfu[i]=stos[i].GetComponent<Collider>();
            if(c){stanKolizjiGryfu[i]=c.enabled;c.enabled=false;}
        }
        for(int strona=0;strona<2;strona++)
        {
            float odsun=0f;
            for(int i=5+5*strona;i>5*strona;i--)
            {
                var r=stos[i].GetComponent<Renderer>();
                Bounds b=r.bounds;
                widocznoscTalerzy[i]=r.enabled;
                r.enabled=stacja.Wybor.Talerz(i);
                if(!r.enabled)odsun+=Mathf.Abs(Vector3.Dot(b.size,osSprzetu));
                else ulozenieTalerzy[i]-=osSprzetu*(odsun*Mathf.Sign(Vector3.Dot(b.center-poczatekCiezaru,osSprzetu)));
            }
        }
    }
    void OdlozTalerze()
    {
        if(ulozenieTalerzy==null)return;
        for(int i=0;i<kolizjeGryfu.Length;i++)
        {
            if(kolizjeGryfu[i])kolizjeGryfu[i].enabled=stanKolizjiGryfu[i];
            if(i>0 && stacja.ciezary[i])stacja.ciezary[i].GetComponent<Renderer>().enabled=widocznoscTalerzy[i];
        }
        ulozenieTalerzy=null;widocznoscTalerzy=null;kolizjeGryfu=null;stanKolizjiGryfu=null;
    }
    Vector3 startSan;
    Bounds obszar;
    Collider[] ruchomeKolizje;
    bool[] kolizjeWlaczone;
    void OdlaczKolizje(Transform model)
    {
        if(!model)return;
        ruchomeKolizje=model.GetComponentsInChildren<Collider>(true);
        kolizjeWlaczone=new bool[ruchomeKolizje.Length];
        for(int i=0;i<ruchomeKolizje.Length;i++)
        {
            kolizjeWlaczone[i]=ruchomeKolizje[i].enabled;
            ruchomeKolizje[i].enabled=false;
        }
    }
    Transform bazaKadru;
    Vector3 ChwytLiny=>(chwytL.Srodek(BraxObozPrzeciaganie.LewyChwytBraxa)+chwytP.Srodek(BraxObozPrzeciaganie.ChwytBraxa))*.5f;
    Vector3 ChwytSan=>(chwytL.Srodek(.046f)+chwytP.Srodek(.055f))*.5f;

    const float K = BraxObozZawodnik.K;

    bool ZnajdzSzkielet()
    {
        if (biodra && chwytL.Gotowa && chwytP.Gotowa && przedramieL && przedramieP && stopaL && stopaP && barkL && barkP) return true;
        foreach (var t in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            switch(t.name)
            {
                case "mixamorigHips": biodra=t; break;
                case "mixamorigSpine": plecy=t; break;
                case "mixamorigNeck": szyja=t; break;
                case "mixamorigLeftUpLeg": udoL=t; break;
                case "mixamorigRightUpLeg": udoP=t; break;
                case "mixamorigLeftLeg": kolanoL=t; break;
                case "mixamorigRightLeg": kolanoP=t; break;
                case "mixamorigHead": glowa=t; break;
                case "mixamorigLeftHand": lewa=chwytL.nadgarstek=t; break;
                case "mixamorigLeftForeArm": przedramieL=t; break;
                case "mixamorigLeftHandMiddle1": chwytL.srodkowy=t; break;
                case "mixamorigLeftHandIndex1": chwytL.wskazujacy=t; break;
                case "mixamorigLeftHandPinky1": chwytL.maly=t; break;
                case "mixamorigLeftHandThumb1": chwytL.kciuk=t; break;
                case "mixamorigRightHand": prawa=chwytP.nadgarstek=t; break;
                case "mixamorigRightForeArm": przedramieP=t; break;
                case "mixamorigRightHandMiddle1": chwytP.srodkowy=t; break;
                case "mixamorigRightHandIndex1": chwytP.wskazujacy=t; break;
                case "mixamorigRightHandPinky1": chwytP.maly=t; break;
                case "mixamorigRightHandThumb1": chwytP.kciuk=t; break;
                case "mixamorigLeftFoot": stopaL=t; break;
                case "mixamorigRightFoot": stopaP=t; break;
                case "mixamorigLeftArm": barkL=t; break;
                case "mixamorigRightArm": barkP=t; break;
            }
        }
        return biodra && chwytL.Gotowa && chwytP.Gotowa && przedramieL && przedramieP && stopaL && stopaP && barkL && barkP;
    }

    public bool Rozpocznij(BraxObozTrainingStation obiekt,string nazwa)
    {
        if (stacja || !gracz || !gracz.body || !brax || !brax.Gotowy || brax.Przejete || !ZnajdzSzkielet()) return false;
        if(nazwa=="WYCISKANIE" && (!plecy||!szyja||!udoL||!udoP||!kolanoL||!kolanoP))return false;
        skalaLadunku=Vector3.one;
        ladunek=null;sanie=null;kadr.Reset();
        int index=obiekt.Najblizsze(gracz.transform.position);
        if(nazwa=="SANIE")
        {
            if(index<0||obiekt.sanie==null||index>=obiekt.sanie.Length||!obiekt.sanie[index])return false;
            sanie=obiekt.sanie[index];startSan=sanie.position;
            wybraneSanie=sanie.GetComponent<MeshFilter>();
            if(!wybraneSanie || !obiekt.Wybor.NaSaniach)return false;
        }
        if(nazwa=="OPONA")
        {
            if(index<0||obiekt.opony==null||obiekt.obrysyOpon==null||index>=obiekt.obrysyOpon.Length||index>=obiekt.opony.Length||!obiekt.opony[index])return false;
            obiekt.opona=obiekt.opony[index];obiekt.obrysOpony=obiekt.obrysyOpon[index];
            if(obiekt.obrysOpony.extents.y<=0f || obiekt.obrysOpony.extents.z<=0f ||
                !udoL || !udoP || !kolanoL || !kolanoP)return false;
        }
        if(nazwa=="FALE"&&!obiekt.liny)return false;
        if(nazwa=="ROWER"&&!obiekt.Naped&&(!obiekt.rower||!obiekt.zrodloPedalow||obiekt.czesciPedalow==null||
            obiekt.czesciPedalow.Length!=obiekt.zrodloPedalow.vertexCount))return false;
        if((nazwa=="HANTLE"||nazwa=="WYCISKANIE"||nazwa=="KETTLEBELL")&&
            (obiekt.ciezary==null||obiekt.ciezary.Length==0||!obiekt.ciezary[0]))return false;
        if(nazwa=="BALE")
        {
            ladunek=obiekt.bal;
            if(obiekt.worek && (!ladunek || (obiekt.worek.position-gracz.transform.position).sqrMagnitude <
                (ladunek.position-gracz.transform.position).sqrMagnitude))ladunek=obiekt.worek;
            if(!ladunek)return false;
        }
        else if(nazwa=="PRZECIAGANIE")
        {
            ladunek=obiekt.linaDoPrzeciagania;
            if(!ladunek||!obiekt.partnerka||!obiekt.partnerka.poza||!obiekt.ruchPartnerki)return false;
            var duet=new BraxObozPrzeciaganie(obiekt,gracz.transform.position);
            if(!duet.Zacznij())return false;
            para=duet;
        }
        stacja=obiekt; ruch=nazwa; tor=ruch=="SKOK_TOR";
        wLocie=ruszylSkok=false;
        czasJazdy=0f;
        if(tor)return true;
        powrot=gracz.transform.position; obrotPowrotu=gracz.transform.rotation;
        poprzedniKontroler=gracz.body.enabled;
        brax.WrocDoSwobodnegoRuchu();
        brax.NaStanowisku=true; gracz.body.enabled=false;
        kotwica=index>=0?stacja.stanowiska[index]:stacja.maPunktSprzetu ? stacja.punktSprzetu : powrot;
        Vector3 przod=Vector3.ProjectOnPlane(stacja.kierunekSprzetu,Vector3.up);
        if(przod.sqrMagnitude<.001f)przod=gracz.transform.forward;
        if(ruch=="SANIE")
        {
            pelneSanie=wybraneSanie.sharedMesh;
            wybraneSanie.sharedMesh=stacja.wariantySan[stacja.Wybor.Indeks];
            przod=kierunekLadunku=sanie.forward;
            OdlaczKolizje(sanie);
        }
        if(stacja.opona)
        {
            var b=stacja.obrysOpony;
            osOpony=przod=przod.normalized;
            gracz.transform.rotation=Quaternion.LookRotation(przod);
            kotwica=b.center-przod*(b.extents.z+.55f*K);
            kotwica.y=b.min.y;
            OdlaczKolizje(stacja.opona);
        }
        if(ladunek)
        {
            pozycjaLadunku=ladunek.position;
            obrotLadunku=ladunek.rotation;
            skalaLadunku=ladunek.localScale;
            przod=para!=null ? para.Kierunek :
                stacja.transform.forward*Mathf.Sign(Vector3.Dot(ladunek.position-stacja.transform.position,stacja.transform.forward));
            OdlaczKolizje(ladunek);
            kierunekLadunku=przod;
            kotwica=ladunek.position-przod*((ruch=="BALE"?.57f:.43f)*K);
            kotwica.y=stacja.punktSprzetu.y;

        }
        Orientuj(przod);
        gracz.transform.position=kotwica;
        Probkuj(0f);
        Vector3 podpory;
        if(ruch=="WYCISKANIE") podpory=biodra.position-Vector3.up*(.21f*K);
        else if(ruch=="ROWER" || ruch=="BRZUSZKI") podpory=biodra.position-Vector3.up*(.08f*K);
        else if(ruch=="PORECZE") podpory=(chwytL.Srodek(.040f)+chwytP.Srodek(.040f))*.5f;
        else podpory=(stopaL.position+stopaP.position)*.5f;
        if(ruch!="ROWER" && ruch!="WYCISKANIE" && ruch!="BRZUSZKI" && ruch!="PORECZE")
            podpory.y=para!=null ? gracz.transform.position.y :
                BraxObozCwiczenie.PoziomPodeszwy(brax,Mathf.Min(stopaL.position.y,stopaP.position.y));
        gracz.transform.position+=kotwica-podpory;
        if(sanie)gracz.transform.position+=Vector3.ProjectOnPlane(startSan-ChwytSan,Vector3.up);
        if(para!=null)
            para.UstawBraxa(gracz.transform,(stopaL.position+stopaP.position)*.5f,ChwytLiny);
        polozeniePozy=gracz.transform.position;
        if(stacja.opona)
        {
            pozycjaOpony=stacja.opona.position;
            obrotOpony=stacja.opona.rotation;
        }
        var ciezary=stacja.ciezary;
        pozycjeCiezarow=new Vector3[ciezary==null ? 0 : ciezary.Length];
        obrotyCiezarow=new Quaternion[pozycjeCiezarow.Length];
        for(int i=0;i<pozycjeCiezarow.Length;i++)
        {
            pozycjeCiezarow[i]=ciezary[i].position;
            obrotyCiezarow[i]=ciezary[i].rotation;
        }
        if(pozycjeCiezarow.Length>0)
        {
            var renderer=ciezary[0].GetComponentInChildren<Renderer>();
            poczatekCiezaru=renderer ? renderer.bounds.center : ciezary[0].position;
            osSprzetu=renderer && renderer.bounds.size.x>renderer.bounds.size.z ? Vector3.right : Vector3.forward;
            if(ruch=="KETTLEBELL" && renderer)poczatekCiezaru.y=renderer.bounds.max.y-.0125f*K;
            Vector3 osDloni=ruch=="WYCISKANIE" ? chwytL.Srodek(.0192f)-chwytP.Srodek(.0192f) : chwytP.Os;
            if(Vector3.Dot(osDloni,osSprzetu)<0f)osSprzetu=-osSprzetu;
        }
        if(stacja.Wybor.Sztanga)ZalozTalerze();
        if(ruch=="HANTLE"||ruch=="KETTLEBELL")OdlaczKolizje(ciezary[0]);
        if(ruch=="HANTLE" && pozycjeCiezarow.Length>0)
        {
            var oryginal=ciezary[0];
            var filtr=oryginal.GetComponent<MeshFilter>();
            var wyglad=oryginal.GetComponent<MeshRenderer>();
            if(filtr && wyglad)
            {
                drugaHantla=new GameObject("Hantla lewej ręki").transform;
                drugaHantla.SetParent(oryginal.parent,false);
                drugaHantla.localScale=oryginal.localScale;
                drugaHantla.gameObject.AddComponent<MeshFilter>().sharedMesh=filtr.sharedMesh;
                drugaHantla.gameObject.AddComponent<MeshRenderer>().sharedMaterials=wyglad.sharedMaterials;
                osDrugiejHantli=Vector3.Dot(chwytL.Os,osSprzetu)>=0f ? osSprzetu : -osSprzetu;
                UstawCiezarWChwycie();
            }
        }
        if(ruch=="ROWER" && stacja.rower && stacja.zrodloPedalow)
        {
            rowerOryginal=stacja.rower.sharedMesh;
            rowerRuch=Instantiate(stacja.zrodloPedalow);rowerRuch.MarkDynamic();
            startPedalow=rowerRuch.vertices;wierzcholkiPedalow=(Vector3[])startPedalow.Clone();
            startNormalnych=rowerRuch.normals;normalnePedalow=(Vector3[])startNormalnych.Clone();
            fazaPoczatkowaPedalow=Vector3.Dot(Vector3.ProjectOnPlane(stacja.gornyPedal-stacja.korbaRoweru,Vector3.up),stopaL.position-stopaP.position)>=0f?0f:180f;
            stacja.rower.sharedMesh=rowerRuch;
        }
        bazaKadru=stacja.placZadan?ladunek:stacja.transform;
        if(stacja.GetComponentInParent<BraxObozEquipmentGeometry>())bazaKadru=stacja.transform.parent;
        PrzygotujKadr(przod.normalized);
        if(stacja.liny)stacja.liny.Grip(chwytL.Srodek(.023f),chwytP.Srodek(.023f),0f);
        return true;
    }

    void PrzygotujKadr(Vector3 przod)
    {
        var bok=Vector3.Cross(Vector3.up,przod);
        float high=2.18f;
        offsetKamery=bok*.62f+przod+Vector3.up*.18f;
        switch(ruch)
        {
            case "BALE":offsetKamery=bok*.44f-przod+Vector3.up*.32f;break;
            case "OPONA":offsetKamery=bok-przod*.33f+Vector3.up*.24f;break;
            case "SANIE":offsetKamery=bok-przod*.38f+Vector3.up*.26f;break;
            case "FALE":offsetKamery=bok+przod*.72f+Vector3.up*.45f;break;
            case "PRZECIAGANIE":offsetKamery=bok+przod*.15f+Vector3.up*.16f;break;
            case "PORECZE":offsetKamery=bok*.61f+przod+Vector3.up*.2f;high=2.42f;break;
            case "ROWER":offsetKamery=bok+przod*.33f+Vector3.up*.17f;high=1.93f;break;
            case "WYCISKANIE":offsetKamery=bok+przod*.54f+Vector3.up*.50f;high=1.66f;break;
            case "BRZUSZKI":offsetKamery=bok+przod*.25f+Vector3.up*.22f;high=1.72f;break;
            case "STOPIEN":offsetKamery=bok+przod*.46f+Vector3.up*.16f;high=2.48f;break;
            case "ROZGRZEWKA":high=2.51f;break;
            case "HANTLE":offsetKamery=przod+bok*.34f+Vector3.up*.12f;break;
            case "KETTLEBELL":offsetKamery=bok+przod*.55f+Vector3.up*.15f;break;
        }
        float floor=kotwica.y;
        if(ruch=="PORECZE")floor-=1.30f*K;
        if(ruch=="ROWER")floor=stacja.Naped?stacja.transform.position.y:floor-.808f*K;
        if(ruch=="WYCISKANIE")floor-=.481f*K;
        if(ruch=="BRZUSZKI")floor-=.45f*K;
        Vector3 start=new Vector3(kotwica.x,floor,kotwica.z);
        obszar=new Bounds(start+Vector3.up*(high*.5f*K),new Vector3(1.04f,high+.13f,1.04f)*K);
        void Include(Vector3 point,float radius=.22f)
        {
            point.y=floor+.28f*K;
            obszar.Encapsulate(new Bounds(point,Vector3.one*(radius*2f*K)));
        }
        if(sanie)Include(startSan+przod*1.08f*K);
        if(stacja.opona)
        {
            var b=stacja.obrysOpony;
            float r=b.extents.z,h=b.extents.y;
            float skok=2f*(r+h),obejscie=r+.55f*K;
            obszar.Encapsulate(b);
            obszar.Encapsulate(b.center+przod*skok+Vector3.up*(2f*Mathf.Sqrt(r*r+h*h)-h));
            Include(b.center+przod*(skok+obejscie),.42f);
            Include(b.center+bok*obejscie,.42f);
            Include(b.center+przod*skok-bok*obejscie,.42f);
        }
        if(ruch=="BALE")
        {
            float span=ladunek==stacja.bal?2f:.34f;
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 end=ladunek.position+bok*i*span*K;
                Include(end);Include(end-przod*DystansPrzenoszenia);
            }
            Include(start-przod*DystansPrzenoszenia,.4f);
        }
        if(ruch=="FALE")Include(stacja.liny.transform.position);

        if(ruch=="PORECZE"){Include(start+przod*1.5f*K);Include(start-przod*1.5f*K);}
        if(ruch=="ROWER"){Include(start+przod*1.30f*K);Include(start-przod*.47f*K);}
        if(ruch=="BRZUSZKI"||ruch=="WYCISKANIE")
        {
            Include(start-przod*1.14f*K);Include(start+przod*.82f*K);
            if(ruch=="WYCISKANIE")
                foreach(var weight in stacja.ciezary)Include(weight.GetComponent<Renderer>().bounds.center);
        }
    }

    void Orientuj(Vector3 przod)
    {
        var root=brax.poza.transform;
        root.localPosition=Vector3.zero; root.localRotation=Quaternion.identity; root.localScale=Vector3.one;
        stacja.ruchStanowiska.SampleAnimation(root.gameObject,0f);
        Vector3 front=para!=null
            ? chwytL.Srodek(BraxObozPrzeciaganie.LewyChwytBraxa)-chwytP.Srodek(BraxObozPrzeciaganie.ChwytBraxa)
            : Vector3.Cross(barkP.position-barkL.position,Vector3.up);
        float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(front,Vector3.up),przod,Vector3.up);
        orientacja=Quaternion.AngleAxis(angle,root.parent.InverseTransformDirection(Vector3.up));
    }

    void Probkuj(float faza)
    {
        var root=brax.poza.transform;
        // The clip is symmetric about its lowest sample. Leave space for
        // the 50 mm shaft and the athlete's shirt at the chest.
        if(ruch=="WYCISKANIE")faza=Mathf.Min(faza,1f-faza)*(11f/12f);
        stacja.ruchStanowiska.SampleAnimation(root.gameObject,stacja.ruchStanowiska.length*Mathf.Clamp01(faza));
        root.localPosition=Vector3.zero;
        root.localRotation=orientacja;
        root.localScale=Vector3.one;
        if(ruch=="WYCISKANIE")PozaNaLawce();
    }

    void PozaNaLawce()
    {
        // Apply after each fresh clip sample, in the bench basis. The
        // player pivot moves on entry, so both targets use the hip origin.
        Vector3 przod=stacja.kierunekSprzetu.normalized;
        Vector3 bok=Vector3.Cross(Vector3.up,przod);
        plecy.rotation=Quaternion.AngleAxis(-10f,bok)*plecy.rotation;
        szyja.rotation=Quaternion.AngleAxis(-25f,bok)*szyja.rotation;
        void Oprzyj(Transform udo,Transform kolano,Transform stopa,float znak)
        {
            var obrot=stopa.rotation;
            var cel=biodra.position+(bok*(znak*.44f)+przod*.30f-Vector3.up*.561f)*K;
            BraxObozPosilek.Ustaw(udo,kolano,stopa,cel,bok*(znak*.52f)+Vector3.up+przod*.66f);
            stopa.rotation=obrot;
        }
        Oprzyj(udoL,kolanoL,stopaL,-1f);
        Oprzyj(udoP,kolanoP,stopaP,1f);
    }

    public static bool SkokNaTrasie(BraxGymPlayer player,float predkosc)
    {
        var ruchTor=player.GetComponent<BraxObozRuchStanowiska>();
        if(!ruchTor || !ruchTor.stacja || !ruchTor.tor)return false;
        ruchTor.Orientuj(player.transform.forward);
        ruchTor.czasLotu=0f; ruchTor.dlugoscLotu=2f*predkosc/18f;
        ruchTor.wLocie=true; ruchTor.ruszylSkok=false;
        return true;
    }

    void LateUpdate()
    {
        if(!stacja || gracz.Paused)return;
        if(tor)
        {
            if(!wLocie)return;
            czasLotu+=Time.deltaTime;
            if(!gracz.body.isGrounded)ruszylSkok=true;
            if(gracz.body.isGrounded && (ruszylSkok || czasLotu>dlugoscLotu))
            {wLocie=false;brax.WrocDoSwobodnegoRuchu();return;}
            Probkuj(czasLotu/Mathf.Max(.01f,dlugoscLotu));
            return;
        }
        float faza=BraxMinigra.FazaRuchuSerii;
        bool wraca=(BraxMinigra.PelneCykleSerii&1)!=0;
        bool niesie=ruch=="BALE" && faza>1f/3f && faza<2f/3f;
        if(stacja.opona)PrzetoczOpone(faza);
        else Probkuj(niesie && !wraca ? 1f-faza : faza);
        if(ruch=="BALE")
        {
            float marsz=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(3f*faza-1f));
            float droga=wraca ? 1f-marsz : marsz;
            gracz.transform.position=polozeniePozy-kierunekLadunku*(DystansPrzenoszenia*droga);
            Vector3 rece=(lewa.position+prawa.position)*.5f;
            Vector3 spoczynek=pozycjaLadunku-kierunekLadunku*(DystansPrzenoszenia*droga);
            float naMacie=kotwica.y+(ladunek==stacja.bal ? .11f : .19f)*K;
            spoczynek.y=Mathf.Lerp(pozycjaLadunku.y,naMacie,droga);
            float podniesienie=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(4f*Mathf.Min(faza,1f-faza)));
            ladunek.position=Vector3.Lerp(spoczynek,rece+Vector3.up*.055f*K,podniesienie);
        }
        else if(ruch=="SANIE")
        {
            var delta=kierunekLadunku*(BraxMinigra.MetrySan*K);
            gracz.transform.position=polozeniePozy+delta;
            sanie.position=startSan+delta;
        }
        else if(ruch=="FALE")
        {
            stacja.liny.Grip(chwytL.Srodek(.023f),chwytP.Srodek(.023f),Time.deltaTime);
        }
        else if(ruch=="PRZECIAGANIE")
        {
            if(para==null||!para.Gotowa){BraxMinigra.Przerwij();return;}
            para.Krok(gracz.transform,stopaL,stopaP,chwytL.Srodek(BraxObozPrzeciaganie.LewyChwytBraxa),
                chwytP.Srodek(BraxObozPrzeciaganie.ChwytBraxa),faza);
        }
        if(ruch=="ROWER" && glowa)
        {
            czasJazdy+=Time.deltaTime;
            float okres=czasJazdy%7.5f;
            float spojrzenie=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((okres-2f)/.65f))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((okres-3.1f)/.8f)));
            float strona=((Mathf.FloorToInt(czasJazdy/7.5f)&1)==0 ? 1f : -1f);
            glowa.rotation=Quaternion.AngleAxis(7f*spojrzenie*strona,Vector3.up)*glowa.rotation;
        }
        if(stacja.Naped)stacja.UstawKorbe(faza,BraxMinigra.PelneCykleSerii);
        else if(rowerRuch)ObrocPedaly(faza);
        if(pozycjeCiezarow.Length>0)UstawCiezarWChwycie();
        if(!gracz.view)return;
        var frame=para!=null?para.Kadr():obszar;
        if(sanie)frame.center+=sanie.position-startSan;
        // Fixed envelope per apparatus. Hands and head can expand it, never
        // recenter on the hips every time the athlete crouches.
        frame.Encapsulate(lewa.position);frame.Encapsulate(prawa.position);
        if(glowa)frame.Encapsulate(glowa.position+Vector3.up*.25f*K);
        kadr.Show(gracz,frame,offsetKamery,bazaKadru);
    }

    // Do pionu punktem podparcia jest bliższa podłożu krawędź bieżnika.
    // Po przekroczeniu pionu ciężar przechodzi na drugą krawędź.
    static Vector2 TorOpony(float r,float h,float kat)
    {
        float sin=Mathf.Sin(kat),cos=Mathf.Cos(kat);
        float droga=r*(1f-cos)+h*(kat<=Mathf.PI*.5f ? sin : 2f-sin);
        return new Vector2(droga,r*Mathf.Abs(sin)+h*Mathf.Abs(cos));
    }

    void PrzetoczOpone(float faza)
    {
        Bounds b=stacja.obrysOpony;
        float r=b.extents.z,h=b.extents.y,skok=2f*(r+h),odstep=r+.55f*K;
        // Zawodnik obchodzi leżącą oponę. Cofnięcie nie zmienia strony.
        int przewroty=BraxMinigra.PelneCykleSerii-BraxMinigra.PowrotyOpony;
        // Po ostatnim przewrocie zostań po stronie pchającego.
        if(BraxMinigra.PelneCykleSerii>=stacja.LiczbaCykli){przewroty--;faza=1f;}
        bool odwrotnie=(przewroty&1)!=0;
        Vector3 przod=odwrotnie ? -osOpony : osOpony;
        Vector3 bok=Vector3.Cross(Vector3.up,przod);
        Vector3 baza=b.center+(odwrotnie?osOpony*skok:Vector3.zero)-Vector3.up*h;
        float kat=(odwrotnie?1f-faza:faza)*Mathf.PI;
        Vector2 torOpony=TorOpony(r,h,kat);
        Vector3 srodek=b.center+osOpony*torOpony.x+Vector3.up*(torOpony.y-h);
        var obrot=Quaternion.AngleAxis(kat*Mathf.Rad2Deg,Vector3.Cross(Vector3.up,osOpony));
        stacja.opona.SetPositionAndRotation(srodek+obrot*(pozycjaOpony-b.center),obrot*obrotOpony);

        float obejscie=BraxMinigra.ObejscieOpony;
        if(obejscie>=0f)
        {
            float a=obejscie*Mathf.PI;
            Vector3 promien=przod*Mathf.Cos(a)+bok*Mathf.Sin(a);
            Vector3 styczna=bok*Mathf.Cos(a)-przod*Mathf.Sin(a);
            float zwrot=Mathf.Clamp01(Mathf.Min(obejscie,1f-obejscie)*6f);
            gracz.transform.SetPositionAndRotation(baza+promien*odstep,Quaternion.LookRotation(Vector3.Slerp(-promien,styczna,zwrot)));
            brax.KrokBiegowy(Mathf.PI*odstep/(BraxMinigra.CzasObejsciaOpony*K),Time.deltaTime);
            return;
        }
        float przesuniecie=faza<=.5f ? 2f*r*(1f-Mathf.Cos(faza*Mathf.PI)) :
            2f*r+2f*h*(1f-Mathf.Sin(faza*Mathf.PI));
        Vector3 punkt=baza+przod*(przesuniecie-odstep);
        var korekta=odwrotnie?Quaternion.AngleAxis(180f,Vector3.up):Quaternion.identity;
        gracz.transform.SetPositionAndRotation(punkt+korekta*(polozeniePozy-kotwica),Quaternion.LookRotation(przod));
        Probkuj(faza);
        float u=przesuniecie/skok*3f;
        void Krok(Transform udo,Transform kolano,Transform stopa,float opoznienie)
        {
            float t=Mathf.Repeat(u+opoznienie,1f);
            float ruch=Mathf.Clamp01(t*2f);
            float wyskok=Mathf.Sin(Mathf.PI*ruch);
            float krok=(Mathf.SmoothStep(0f,1f,ruch)-t-.25f)*skok/3f;
            float waga=Mathf.Clamp01(Mathf.Min(u,3f-u)*4f);
            var rotacja=stopa.rotation;
            var cel=stopa.position+(przod*krok+Vector3.up*(.10f*K*wyskok*wyskok))*waga;
            BraxObozPosilek.Ustaw(udo,kolano,stopa,cel,przod);
            stopa.rotation=rotacja;
        }
        Krok(udoL,kolanoL,stopaL,0f);
        Krok(udoP,kolanoP,stopaP,.5f);
        // Prowadź dłonie ku bieżnikowi do chwili puszczenia opony.
        float chwyt=1f-Mathf.SmoothStep(0f,1f,(faza-.57f)/.14f);
        if(chwyt<=0f)return;
        void Podeprzyj(Transform ramie,Transform lokiec,Transform dlon,Dlon reka)
        {
            Vector3 palce=reka.Srodek(.015f);
            Vector3 lokalnie=Quaternion.Inverse(obrot)*(palce-srodek);
            Vector3 doObreczy=Vector3.ProjectOnPlane(lokalnie,Vector3.up).normalized;
            Vector3 brzeg=doObreczy*r+Vector3.up*Mathf.Clamp(lokalnie.y,-h,h);
            ProwadzDlon(ramie,lokiec,dlon,(srodek+obrot*brzeg-palce)*chwyt);
        }
        Podeprzyj(barkL,przedramieL,lewa,chwytL);
        Podeprzyj(barkP,przedramieP,prawa,chwytP);
    }

    void ObrocPedaly(float faza)
    {
        Transform mesh=stacja.rower.transform;
        var pivot=mesh.InverseTransformPoint(stacja.korbaRoweru);
        var os=mesh.InverseTransformDirection(Vector3.Cross(Vector3.up,stacja.kierunekSprzetu));
        var rot=Quaternion.AngleAxis(fazaPoczatkowaPedalow+faza*360f,os);
        var ramie=mesh.InverseTransformVector(Vector3.up*(.231f*K));
        var przesuniecie=rot*ramie-ramie;
        for(int i=0;i<startPedalow.Length;i++)
        {
            byte grupa=stacja.czesciPedalow[i];
            if(grupa==1){wierzcholkiPedalow[i]=pivot+rot*(startPedalow[i]-pivot);normalnePedalow[i]=rot*startNormalnych[i];}
            if(grupa==2 || grupa==3)wierzcholkiPedalow[i]=startPedalow[i]+(grupa==2 ? przesuniecie : -przesuniecie);
        }
        rowerRuch.vertices=wierzcholkiPedalow;rowerRuch.normals=normalnePedalow;
    }

    static void ProwadzDlon(Transform ramie,Transform lokiec,Transform dlon,Vector3 ruch)
    {
        var nadgarstek=dlon.rotation;
        var kierunek=lokiec.position-ramie.position;
        BraxObozPosilek.Ustaw(ramie,lokiec,dlon,dlon.position+ruch,kierunek);
        dlon.rotation=nadgarstek;
    }

    void UstawCiezarWChwycie()
    {
        Vector3 uchwyt, os;
        if(ruch=="WYCISKANIE")
        {
            var l=chwytL.Srodek(.0192f);
            var p=chwytP.Srodek(.0192f);
            float odloz=BraxMinigra.Odkladanie;
            if(odloz>0f)
            {
                Vector3 ruch=(poczatekCiezaru-(l+p)*.5f)*odloz;
                ProwadzDlon(barkL,przedramieL,lewa,ruch);
                ProwadzDlon(barkP,przedramieP,prawa,ruch);
                l=chwytL.Srodek(.0192f);p=chwytP.Srodek(.0192f);
            }
            uchwyt=(l+p)*.5f;
            os=(l-p).normalized;
        }
        else
        {
            uchwyt=chwytP.Srodek(ruch=="HANTLE" ? .021f : .013f);
            os=chwytP.Os;
        }
        Quaternion obrot=Quaternion.FromToRotation(osSprzetu,os);
        if(ruch=="KETTLEBELL")
        {
            var wahadlo=Vector3.Slerp(Vector3.down,(prawa.position-przedramieP.position).normalized,.72f);
            obrot=Quaternion.LookRotation(os,-wahadlo)*Quaternion.Inverse(Quaternion.LookRotation(osSprzetu,Vector3.up));
        }
        if(drugaHantla)
        {
            var lewyObrot=Quaternion.FromToRotation(osDrugiejHantli,chwytL.Os);
            drugaHantla.SetPositionAndRotation(chwytL.Srodek(.021f)+lewyObrot*(pozycjeCiezarow[0]-poczatekCiezaru),lewyObrot*obrotyCiezarow[0]);
        }
        var uklad=ulozenieTalerzy??pozycjeCiezarow;
        for(int i=0;i<pozycjeCiezarow.Length;i++)
            stacja.ciezary[i].SetPositionAndRotation(uchwyt+obrot*(uklad[i]-poczatekCiezaru),obrot*obrotyCiezarow[i]);
    }

    void OnDisable(){if(stacja){BraxMinigra.Przerwij();Zakoncz(stacja);}}

    public void Zakoncz(BraxObozTrainingStation obiekt)
    {
        if(!stacja || stacja!=obiekt)return;
        if(drugaHantla)
        {
            drugaHantla.gameObject.SetActive(false);
            Destroy(drugaHantla.gameObject);
            drugaHantla=null;
        }
        if(para!=null){para.Zwolnij();para=null;}
        if(!tor)
        {
            for(int i=0;pozycjeCiezarow!=null && i<pozycjeCiezarow.Length;i++)
                if(stacja.ciezary[i])stacja.ciezary[i].SetPositionAndRotation(pozycjeCiezarow[i],obrotyCiezarow[i]);
            if(stacja.opona)stacja.opona.SetPositionAndRotation(pozycjaOpony,obrotOpony);
            if(ladunek)
            {
                ladunek.SetPositionAndRotation(pozycjaLadunku,obrotLadunku);
                ladunek.localScale=skalaLadunku;
                ladunek=null;
            }
            OdlozTalerze();
            if(sanie)
            {
                sanie.position=startSan;sanie=null;
                if(wybraneSanie)wybraneSanie.sharedMesh=pelneSanie;
                wybraneSanie=null;pelneSanie=null;
            }
            if(stacja.liny)stacja.liny.Release();
            if(ruchomeKolizje!=null)
                for(int i=0;i<ruchomeKolizje.Length;i++)
                    if(ruchomeKolizje[i])ruchomeKolizje[i].enabled=kolizjeWlaczone[i];
            ruchomeKolizje=null;kolizjeWlaczone=null;kadr.Reset();
            if(brax)brax.NaStanowisku=false;
            if(gracz && gracz.body)
            {
                if(gracz.view)gracz.TravelTo(powrot,obrotPowrotu.eulerAngles.y+180f);
                else gracz.transform.SetPositionAndRotation(powrot,obrotPowrotu);
                gracz.body.enabled=poprzedniKontroler;
            }
            if(stacja.Naped)stacja.UstawKorbe(0f,0);
            if(rowerRuch)
            {
                if(stacja.rower)stacja.rower.sharedMesh=rowerOryginal;
                Destroy(rowerRuch);rowerRuch=null;
            }
            pozycjeCiezarow=null;
        }
        if(brax)brax.WrocDoSwobodnegoRuchu();
        stacja=null;
    }
}
