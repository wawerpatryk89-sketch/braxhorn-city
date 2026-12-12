using UnityEngine;

// Both participants keep their own rig, bind lengths and grip animation.
// Positive advantage moves the red mark towards Brax, irrespective of side.
internal sealed class BraxObozPrzeciaganie
{
    const float K=BraxObozZawodnik.K;
    // Offsets include the distance from each skeleton to the padded palm.
    public const float ChwytBraxa=.052f;
    public const float LewyChwytBraxa=ChwytBraxa-.002f;
    const float ChwytNyxy=.028f, LewyChwytNyxy=ChwytNyxy-.007f;
    const float PolowaLiny=4.2f, Rozstaw=2.04f;
    readonly BraxObozNyxa nyxa;
    readonly AnimationClip klip;
    readonly Transform model, stopaL, stopaP;
    readonly BraxObozRuchStanowiska.Dlon lewa, prawa;
    readonly Transform lina;
    readonly Vector3 srodek, os, bok;
    Quaternion obrot;
    Vector3 startNyxy, startBraxa;
    readonly BraxObozProfilLiny profil=new BraxObozProfilLiny();
    readonly Material splot, tkanina;
    GameObject widok;
    Mesh siatka;
    bool widoczna;

    public BraxObozPrzeciaganie(BraxObozTrainingStation st,Vector3 gracz)
    {
        splot=st.splotLiny;tkanina=st.znakLiny;
        nyxa=st.partnerka;klip=st.ruchPartnerki;lina=st.linaDoPrzeciagania;
        srodek=lina.position+lina.right*(PolowaLiny*K);
        srodek.y=st.punktSprzetu.y;
        os=Vector3.Dot(gracz-srodek,lina.right)<=0f?lina.right:-lina.right;
        bok=Vector3.Cross(Vector3.up,os);
        model=nyxa.poza.transform;
        var bones=model.GetComponentsInChildren<Transform>(true);
        lewa=BraxObozRuchStanowiska.Dlon.Znajdz(bones,"mixamorigLeftHand");
        prawa=BraxObozRuchStanowiska.Dlon.Znajdz(bones,"mixamorigRightHand");
        stopaL=nyxa.Kosc("mixamorigLeftFoot");stopaP=nyxa.Kosc("mixamorigRightFoot");
    }

    public Vector3 Kierunek=>os;
    public bool Gotowa=>nyxa && nyxa.isActiveAndEnabled && nyxa.PrzyLinie && model && lina;
    public bool Zacznij()
    {
        if(!splot||!tkanina||!lewa.Gotowa||!prawa.Gotowa||!stopaL||!stopaP||!nyxa.ZajmijLine())return false;
        nyxa.transform.SetPositionAndRotation(srodek+os*Rozstaw*K,Quaternion.LookRotation(-os));
        obrot=Quaternion.identity;
        Probkuj(0f);
        // The shoulders turn into the load. Calibrate yaw from the two
        // contact points on the rope, independent of upper body rotation.
        var front=Vector3.ProjectOnPlane(lewa.Srodek(LewyChwytNyxy)-prawa.Srodek(ChwytNyxy),Vector3.up);
        obrot=Quaternion.AngleAxis(Vector3.SignedAngle(front,-os,Vector3.up),model.parent.InverseTransformDirection(Vector3.up));
        model.localRotation=obrot;
        var stopy=(stopaL.position+stopaP.position)*.5f;
        var chwyt=(lewa.Srodek(LewyChwytNyxy)+prawa.Srodek(ChwytNyxy))*.5f;
        startNyxy=nyxa.transform.position+os*Vector3.Dot(srodek+os*(Rozstaw*K)-stopy,os)
            +bok*Vector3.Dot(srodek-chwyt,bok);
        nyxa.transform.position=startNyxy;
        widoczna=lina.gameObject.activeSelf;
        widok=new GameObject("Przeciąganie · lina w dłoniach");
        widok.transform.SetPositionAndRotation(srodek,Quaternion.LookRotation(-bok,Vector3.up));
        widok.transform.localScale=Vector3.one*K;
        siatka=new Mesh{name="Lina 8,4 m"};
        siatka.MarkDynamic();
        siatka.vertices=profil.v;
        siatka.subMeshCount=2;
        siatka.SetTriangles(profil.splot,0);siatka.SetTriangles(profil.znak,1);
        widok.AddComponent<MeshFilter>().sharedMesh=siatka;
        widok.AddComponent<MeshRenderer>().sharedMaterials=new[]{splot,tkanina};
        widok.SetActive(false);
        return true;
    }

    void Probkuj(float faza)
    {
        klip.SampleAnimation(model.gameObject,Mathf.Repeat(faza+.5f,1f)*klip.length);
        model.localPosition=Vector3.zero;model.localRotation=obrot;
    }

    public void UstawBraxa(Transform gracz,Vector3 stopy,Vector3 chwyt)
    {
        startBraxa=gracz.position + os*Vector3.Dot(srodek-os*(Rozstaw*K)-stopy,os)
            +bok*Vector3.Dot(srodek-chwyt,bok)+Vector3.up*(srodek.y-gracz.position.y);
        gracz.position=startBraxa;
    }

    public void Krok(Transform gracz,Transform lewaStopa,Transform prawaStopa,Vector3 chwytL,Vector3 chwytP,float faza)
    {
        var przed=gracz.position;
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
        var d=gracz.position-przed;
        var tLiny=widok.transform;
        tLiny.position=srodek+delta;
        profil.Ustaw(tLiny.InverseTransformPoint(chwytP+d),tLiny.InverseTransformPoint(chwytL+d),
            tLiny.InverseTransformPoint(lewa.Srodek(LewyChwytNyxy)),tLiny.InverseTransformPoint(prawa.Srodek(ChwytNyxy)),
            faza,Time.deltaTime,PolowaLiny);
        siatka.vertices=profil.v;siatka.normals=profil.n;siatka.RecalculateBounds();
        if(!widok.activeSelf)
        {
            siatka.uv=profil.uv;
            lina.gameObject.SetActive(false);widok.SetActive(true);
        }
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
        kadr.Encapsulate(cel-os*(Rozstaw+1.32f)*K);
        kadr.Encapsulate(cel+os*(Rozstaw+1.32f)*K);
        return kadr;
    }

    public void Zwolnij()
    {
        if(widok){widok.SetActive(false);Object.Destroy(widok);}
        if(siatka)Object.Destroy(siatka);
        if(lina)lina.gameObject.SetActive(widoczna);
        if(nyxa)nyxa.OddajLine();
    }
}
