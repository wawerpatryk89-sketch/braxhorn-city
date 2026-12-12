using UnityEngine;

// Both participants keep their own rig, bind lengths and grip animation.
// Positive advantage moves the red mark towards Brax, irrespective of side.
internal sealed class BraxObozPrzeciaganie
{
    const float K=BraxObozZawodnik.K;
    // Offsets include the distance from each skeleton to the padded palm.
    public const float ChwytBraxa=.062f;
    const float ChwytNyxy=.032f;
    const float PolowaLiny=4.2f, Rozstaw=2.57f;
    readonly BraxObozNyxa nyxa;
    readonly AnimationClip klip;
    readonly Transform model, barkL, barkP, stopaL, stopaP;
    readonly BraxObozRuchStanowiska.Dlon lewa, prawa;
    readonly Transform lina;
    readonly Vector3 srodek, os, bok;
    Quaternion obrot;
    Vector3 startNyxy, startBraxa;
    float chwytStart;

    public BraxObozPrzeciaganie(BraxObozTrainingStation st,Vector3 gracz)
    {
        nyxa=st.partnerka;klip=st.ruchPartnerki;lina=st.linaDoPrzeciagania;
        srodek=lina.position+lina.right*(PolowaLiny*K);
        srodek.y=st.punktSprzetu.y;
        os=Vector3.Dot(gracz-srodek,lina.right)<=0f?lina.right:-lina.right;
        bok=Vector3.Cross(Vector3.up,os);
        model=nyxa.poza.transform;
        var bones=model.GetComponentsInChildren<Transform>(true);
        lewa=BraxObozRuchStanowiska.Dlon.Znajdz(bones,"mixamorigLeftHand");
        prawa=BraxObozRuchStanowiska.Dlon.Znajdz(bones,"mixamorigRightHand");
        barkL=nyxa.Kosc("mixamorigLeftArm");barkP=nyxa.Kosc("mixamorigRightArm");
        stopaL=nyxa.Kosc("mixamorigLeftFoot");stopaP=nyxa.Kosc("mixamorigRightFoot");
    }

    public Vector3 Kierunek=>os;
    public bool Gotowa=>nyxa && nyxa.isActiveAndEnabled && nyxa.PrzyLinie && model && lina;
    public bool Zacznij()
    {
        if(!lewa.Gotowa||!prawa.Gotowa||!barkL||!barkP||!stopaL||!stopaP||!nyxa.ZajmijLine())return false;
        nyxa.transform.SetPositionAndRotation(srodek+os*Rozstaw*K,Quaternion.LookRotation(-os));
        obrot=Quaternion.identity;
        Probkuj(0f);
        var front=Vector3.Cross(barkP.position-barkL.position,Vector3.up);
        obrot=Quaternion.AngleAxis(Vector3.SignedAngle(front,-os,Vector3.up),Vector3.up);
        model.localRotation=obrot;
        var stopy=(stopaL.position+stopaP.position)*.5f;
        var chwyt=(lewa.Srodek(ChwytNyxy)+prawa.Srodek(ChwytNyxy))*.5f;
        startNyxy=nyxa.transform.position+os*Vector3.Dot(srodek+os*(Rozstaw*K)-stopy,os)
            +bok*Vector3.Dot(srodek-chwyt,bok);
        nyxa.transform.position=startNyxy;
        return true;
    }

    void Probkuj(float faza)
    {
        klip.SampleAnimation(model.gameObject,Mathf.Repeat(faza+.5f,1f)*klip.length);
        model.localPosition=Vector3.zero;model.localRotation=obrot;
    }

    public void UstawBraxa(Transform gracz,Vector3 stopy,Vector3 chwyt)
    {
        chwytStart=Vector3.Dot(chwyt-gracz.position,os);
        startBraxa=gracz.position + os*Vector3.Dot(srodek-os*(Rozstaw*K)-stopy,os)
            +bok*Vector3.Dot(srodek-chwyt,bok)+Vector3.up*(srodek.y-gracz.position.y);
        gracz.position=startBraxa;
    }

    public void Krok(Transform gracz,Transform lewaStopa,Transform prawaStopa,Vector3 chwyt,float faza)
    {
        // Both grips travel along the same world axis with a half-cycle
        // offset. Measure before moving the capsule to avoid double travel.
        float ruchRak=Vector3.Dot(chwyt-gracz.position,os)-chwytStart;
        Probkuj(faza);
        float metry=BraxMinigra.PrzewagaLiny;
        var delta=-os*(metry*K);
        gracz.position=startBraxa+delta;
        nyxa.transform.position=startNyxy+delta;
        // Keep the sole of the loaded foot planted through the weight transfer.
        float krok=BraxMinigra.KrokLiny;
        if(krok!=0f)
        {
            float t=BraxMinigra.PostepLiny;
            Przestap(lewaStopa,prawaStopa,t,krok,-os,os);
            Przestap(stopaP,stopaL,t,krok,-os,-os);
        }
        var chwytNyxy=(lewa.Srodek(ChwytNyxy)+prawa.Srodek(ChwytNyxy))*.5f;
        // Near the finish, leave the last centimetres to the scored step.
        float luz=Mathf.Max(0f,(1.5f-Mathf.Abs(metry))*K);
        Vector3 znak=srodek+delta+os*Mathf.Clamp(ruchRak,-.92f*luz,.92f*luz);
        znak.y=(chwyt.y+chwytNyxy.y)*.5f;
        // Original mesh is 8.4 m long with a painted centre at local X=4.2 m.
        // Never stretch the rope or the mark.
        lina.position=znak-lina.right*(PolowaLiny*K);
    }

    static void Przestap(Transform pierwsza,Transform druga,float t,float krok,Vector3 kierunek,Vector3 przod)
    {
        if(krok<0f){var tmp=pierwsza;pierwsza=druga;druga=tmp;}
        void Stopa(Transform stopa,float u)
        {
            var kolano=stopa.parent;
            var rot=stopa.rotation;
            var cel=stopa.position+kierunek*((Mathf.SmoothStep(0f,1f,u)-t)*krok*K)
                +Vector3.up*(.035f*K*Mathf.Sin(Mathf.PI*u));
            BraxObozTarcze.IK(kolano.parent,kolano,stopa,cel,kolano.position+przod*.45f*K);
            stopa.rotation=rot;
        }
        Stopa(pierwsza,Mathf.Clamp01(t*2f));
        Stopa(druga,Mathf.Clamp01(t*2f-1f));
    }

    public Bounds Kadr()
    {
        var cel=srodek-os*BraxMinigra.PrzewagaLiny*K+Vector3.up*.87f*K;
        var kadr=new Bounds(cel,new Vector3(1.32f,2.06f,1.32f)*K);
        kadr.Encapsulate(cel-os*(PolowaLiny+.05f)*K);
        kadr.Encapsulate(cel+os*(PolowaLiny+.05f)*K);
        return kadr;
    }

    public void Zwolnij(){if(nyxa)nyxa.OddajLine();}
}
