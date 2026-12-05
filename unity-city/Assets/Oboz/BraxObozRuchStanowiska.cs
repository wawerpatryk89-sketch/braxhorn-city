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
    bool tor, poprzedniKontroler, wLocie, ruszylSkok;
    float czasLotu, dlugoscLotu;
    Transform ladunek;
    Vector3 pozycjaLadunku, skalaLadunku, koniecLiny, kierunekLadunku;
    Quaternion obrotLadunku;
    const float DystansPrzenoszenia=1.8f*K;
    Vector3 pozycjaOpony;
    Quaternion obrotOpony;
    string ruch;
    Vector3 kotwica, offsetKamery;
    const float K = BraxObozZawodnik.K;

    bool ZnajdzSzkielet()
    {
        if (biodra && lewa && prawa && stopaL && stopaP && barkL && barkP) return true;
        foreach (var t in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            switch(t.name)
            {
                case "mixamorigHips": biodra=t; break;
                case "mixamorigLeftHand": lewa=t; break;
                case "mixamorigRightHand": prawa=t; break;
                case "mixamorigLeftFoot": stopaL=t; break;
                case "mixamorigRightFoot": stopaP=t; break;
                case "mixamorigLeftArm": barkL=t; break;
                case "mixamorigRightArm": barkP=t; break;
            }
        }
        return biodra && lewa && prawa && stopaL && stopaP && barkL && barkP;
    }

    public bool Rozpocznij(BraxObozTrainingStation obiekt,string nazwa)
    {
        if (stacja || !gracz || !gracz.body || !brax || !brax.Gotowy || brax.Przejete || !ZnajdzSzkielet()) return false;
        skalaLadunku=Vector3.one;
        ladunek=null;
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
            if(!ladunek)return false;
        }
        stacja=obiekt; ruch=nazwa; tor=ruch=="SKOK_TOR";
        wLocie=ruszylSkok=false;
        if(tor)return true;
        powrot=gracz.transform.position; obrotPowrotu=gracz.transform.rotation;
        poprzedniKontroler=gracz.body.enabled;
        brax.WrocDoSwobodnegoRuchu();
        brax.NaStanowisku=true; gracz.body.enabled=false;
        kotwica=stacja.maPunktSprzetu ? stacja.punktSprzetu : powrot;
        Vector3 przod=Vector3.ProjectOnPlane(stacja.kierunekSprzetu,Vector3.up);
        if(przod.sqrMagnitude<.001f)przod=gracz.transform.forward;
        if(ruch=="SANIE")
        {
            kierunekLadunku=przod.normalized;
            kotwica-=kierunekLadunku*(8f*K);
        }
        if(ladunek)
        {
            pozycjaLadunku=ladunek.position;
            obrotLadunku=ladunek.rotation;
            skalaLadunku=ladunek.localScale;
            przod=ruch=="PRZECIAGANIE" ? ladunek.right :
                Vector3.ProjectOnPlane(ladunek.position-stacja.transform.position,Vector3.up).normalized;
            kierunekLadunku=przod;
            kotwica=ladunek.position-przod*(.43f*K);
            kotwica.y=stacja.punktSprzetu.y;
            koniecLiny=ladunek.position+ladunek.right*(8.4f*K);
        }
        Orientuj(przod);
        gracz.transform.position=kotwica;
        Probkuj(0f);
        Vector3 podpory;
        if(ruch=="ROWER" || ruch=="WYCISKANIE" || ruch=="BRZUSZKI") podpory=biodra.position-Vector3.up*(.08f*K);
        else if(ruch=="PORECZE") podpory=(lewa.position+prawa.position)*.5f;
        else podpory=(stopaL.position+stopaP.position)*.5f;
        if(ruch!="ROWER" && ruch!="WYCISKANIE" && ruch!="BRZUSZKI" && ruch!="PORECZE")
            podpory.y=Mathf.Min(stopaL.position.y,stopaP.position.y)-.065f*K;
        gracz.transform.position+=kotwica-podpory;
        polozeniePozy=gracz.transform.position;
        if(stacja.opona)
        {
            pozycjaOpony=stacja.opona.position;
            obrotOpony=stacja.opona.rotation;
        }
        var ciezary=stacja.ciezary;
        pozycjeCiezarow=new Vector3[ciezary==null ? 0 : ciezary.Length];
        for(int i=0;i<pozycjeCiezarow.Length;i++)pozycjeCiezarow[i]=ciezary[i].position;
        if(pozycjeCiezarow.Length>0)
        {
            var renderer=ciezary[0].GetComponentInChildren<Renderer>();
            poczatekCiezaru=renderer ? renderer.bounds.center : ciezary[0].position;
            if(ruch=="KETTLEBELL" && renderer)poczatekCiezaru.y=renderer.bounds.max.y-.025f*K;
        }
        offsetKamery=(Vector3.Cross(Vector3.up,przod.normalized)*2.65f + przod.normalized*2.7f + Vector3.up*1.6f)*K;
        return true;
    }

    void Orientuj(Vector3 przod)
    {
        var root=brax.poza.transform;
        root.localPosition=Vector3.zero; root.localRotation=Quaternion.identity; root.localScale=Vector3.one;
        stacja.ruchStanowiska.SampleAnimation(root.gameObject,0f);
        Vector3 front=Vector3.Cross(barkP.position-barkL.position,Vector3.up);
        float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(front,Vector3.up),przod,Vector3.up);
        orientacja=Quaternion.AngleAxis(angle,root.parent.InverseTransformDirection(Vector3.up));
    }

    void Probkuj(float faza)
    {
        var root=brax.poza.transform;
        stacja.ruchStanowiska.SampleAnimation(root.gameObject,stacja.ruchStanowiska.length*Mathf.Clamp01(faza));
        root.localPosition=Vector3.zero;
        root.localRotation=orientacja;
        root.localScale=Vector3.one;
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
        Probkuj(niesie && !wraca ? 1f-faza : faza);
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
            float krok=BraxMinigra.PelneCykleSerii+faza;
            gracz.transform.position=polozeniePozy+kierunekLadunku*(16f*K*krok/stacja.LiczbaCykli);
        }
        else if(ruch=="PRZECIAGANIE")
        {
            // The opposite end stays planted. Both original mesh sections,
            // including the red centre mark, share this grip transform.
            Vector3 chwyt=(lewa.position+prawa.position)*.5f-kierunekLadunku*(.14f*K);
            Vector3 doKonca=koniecLiny-chwyt;
            Vector3 skala=skalaLadunku;
            skala.x*=doKonca.magnitude/(8.4f*K);
            ladunek.SetPositionAndRotation(chwyt,Quaternion.FromToRotation(kierunekLadunku,doKonca.normalized)*obrotLadunku);
            ladunek.localScale=skala;
        }
        if(stacja.opona)
        {
            var b=stacja.obrysOpony;
            float kat=180f*(BraxMinigra.PelneCykleSerii+faza);
            float rad=kat*Mathf.Deg2Rad;
            float wysokosc=b.extents.z*Mathf.Abs(Mathf.Sin(rad))+b.extents.y*Mathf.Abs(Mathf.Cos(rad));
            var obrot=Quaternion.AngleAxis(kat,Vector3.Cross(Vector3.up,stacja.kierunekSprzetu));
            Vector3 srodek=b.center+Vector3.up*(wysokosc-b.extents.y);
            stacja.opona.SetPositionAndRotation(srodek+obrot*(pozycjaOpony-b.center),obrot*obrotOpony);
        }
        Vector3 uchwyt=ruch=="HANTLE" ? prawa.position : (lewa.position+prawa.position)*.5f;
        for(int i=0;i<pozycjeCiezarow.Length;i++)
            stacja.ciezary[i].position=pozycjeCiezarow[i]+uchwyt-poczatekCiezaru;
        if(!gracz.view)return;
        Vector3 target=gracz.transform.position+Vector3.up*.90f*K;
        Vector3 arm=offsetKamery;
        if(Physics.SphereCast(target,.12f,arm.normalized,out var wall,arm.magnitude,~(1<<8),QueryTriggerInteraction.Ignore))
            arm=arm.normalized*Mathf.Max(.6f,wall.distance-.10f);
        Transform cameraTransform=gracz.view.transform;
        cameraTransform.position=Vector3.Lerp(cameraTransform.position,target+arm,1f-Mathf.Exp(-9f*Time.deltaTime));
        cameraTransform.LookAt(target);
    }

    void OnDisable(){if(stacja){BraxMinigra.Przerwij();Zakoncz(stacja);}}

    public void Zakoncz(BraxObozTrainingStation obiekt)
    {
        if(!stacja || stacja!=obiekt)return;
        if(!tor)
        {
            for(int i=0;pozycjeCiezarow!=null && i<pozycjeCiezarow.Length;i++)
                if(stacja.ciezary[i])stacja.ciezary[i].position=pozycjeCiezarow[i];
            if(stacja.opona)stacja.opona.SetPositionAndRotation(pozycjaOpony,obrotOpony);
            if(ladunek)
            {
                ladunek.SetPositionAndRotation(pozycjaLadunku,obrotLadunku);
                ladunek.localScale=skalaLadunku;
                ladunek=null;
            }
            if(brax)brax.NaStanowisku=false;
            if(gracz && gracz.body && gracz.view)
            {
                gracz.TravelTo(powrot,obrotPowrotu.eulerAngles.y+180f);
                gracz.body.enabled=poprzedniKontroler;
            }
            pozycjeCiezarow=null;
        }
        if(brax)brax.WrocDoSwobodnegoRuchu();
        stacja=null;
    }
}
