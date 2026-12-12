using UnityEngine;

// Distances below are in the dining room frame, whose parent already carries K.
[DefaultExecutionOrder(242)]
public sealed class BraxObozObsluga : MonoBehaviour
{
    public Transform sala, model, taca, grzbiet, glowa;
    public Transform[] bark, lokiec, dlon, palec;
    public AnimationClip postoj, krok;
    public float metryNaSekunde;
    public BraxObozPosilek stol;
    const float K=BraxObozZawodnik.K;
    static readonly Vector3 kuchnia=new Vector3(-2.14f,.16f,3.09f);
    static readonly Vector3 podajnik=new Vector3(-2.14f,1.064f,3.74f);
    static readonly Vector3 U=Vector3.up, F=Vector3.forward, R=Vector3.right;
    readonly Vector3[] droga=new Vector3[5];
    enum Etap { Wolna, Odbior, Droga, Podanie, Powrot }
    Etap etap;
    int punkt;
    float czas,faza,ramiona;
    Vector3 strona,cel,przod;
    public bool Wolna=>etap==Etap.Wolna;
    public bool Podano=>etap==Etap.Powrot || Wolna;
    public bool Wydaje=>etap==Etap.Podanie;
    public string Status=>etap==Etap.Odbior?"W KUCHNI":etap==Etap.Droga?"W DRODZE":"PODAWANIE";
    public void Zamow(Transform miejsce, Transform zestaw)
    {
        if(!Wolna)return;
        var p=sala.InverseTransformPoint(miejsce.position);
        przod=sala.InverseTransformDirection(miejsce.forward);
        strona=sala.InverseTransformDirection(miejsce.right);
        // Through the central passage, then through the gap behind this bench.
        // Stand off the diner's shoulder so the serving line clears their back.
        var podloga=new Vector3(p.x,.16f,p.z);
        float z=podloga.z-przod.z*.67f;
        droga[0]=kuchnia;
        droga[1]=new Vector3(0,.16f,kuchnia.z);
        droga[2]=new Vector3(0,.16f,z);
        droga[3]=new Vector3(p.x+strona.x*.465f,.16f,z);
        droga[4]=podloga+strona*.465f-przod*.418f;
        cel=p+przod*.58f+U*.30f;
        taca=zestaw;
        taca.SetParent(sala,false);
        taca.localPosition=podajnik;
        taca.localRotation=Quaternion.identity;
        taca.gameObject.SetActive(true);
        punkt=1;czas=0;etap=Etap.Odbior;
    }
    public void Anuluj()
    {
        if(etap==Etap.Powrot||Wolna)return;
        if(etap==Etap.Odbior){etap=Etap.Wolna;ramiona=0;}
        else {punkt=etap==Etap.Podanie?3:Mathf.Max(0,punkt-1);etap=Etap.Powrot;}
        taca=null;czas=0;
    }
    static float S(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    void Obroc(Vector3 kier,float dt)
    {
        if(kier.sqrMagnitude>.00001f)
            transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.LookRotation(kier),dt*245f);
    }
    void LateUpdate()
    {
        if(!stol||!stol.gracz||stol.gracz.Paused||!model||!krok||!postoj)return;
        if(Wolna && (stol.gracz.transform.position-transform.position).sqrMagnitude>24*24*K*K)return;
        float dt=Time.deltaTime;
        czas+=dt;
        bool idzie=false;
        if(etap==Etap.Droga||etap==Etap.Powrot)
        {
            var v=droga[punkt]-transform.localPosition;
            Obroc(v,dt);
            bool zgodny=v.sqrMagnitude<.00001f || Vector3.Dot(transform.localRotation*F,v.normalized)>.91f;
            if(zgodny)
            {
                var po=Vector3.MoveTowards(transform.localPosition,droga[punkt],1.21f*dt);
                float dystans=(po-transform.localPosition).magnitude;
                idzie=dystans>.0001f;
                faza+=dystans/Mathf.Max(.4f,metryNaSekunde);
                transform.localPosition=po;
                if((po-droga[punkt]).sqrMagnitude<.00001f)
                {
                    if(etap==Etap.Powrot && punkt==0){etap=Etap.Wolna;czas=0;}
                    else if(etap==Etap.Droga && punkt==4){etap=Etap.Podanie;czas=0;}
                    else punkt+=etap==Etap.Powrot?-1:1;
                }
            }
        }
        if(etap==Etap.Podanie)Obroc(przod-strona*.26f,dt);
        if(etap==Etap.Wolna||etap==Etap.Odbior)Obroc(F,dt);
        var klip=idzie?krok:postoj;
        klip.SampleAnimation(model.gameObject,(idzie?faza:Time.time)%Mathf.Max(klip.length,.01f));
        float sklon=0f;
        var niesiona=transform.position+transform.forward*(.395f*K)+U*((1.055f+.009f*Mathf.Sin(10*faza))*K);
        var brzeg=niesiona;
        if(etap==Etap.Odbior)
        {
            ramiona=S(.06f,.5f,czas);
            sklon=.28f*ramiona*(1-S(.68f,1.19f,czas));
            brzeg=Vector3.Lerp(sala.TransformPoint(podajnik),niesiona,S(.59f,1.21f,czas));
            if(czas>=1.28f){etap=Etap.Droga;czas=0;}
        }
        else if(etap==Etap.Podanie)
        {
            float podaj=S(.48f,1.31f,czas), odloz=S(1.14f,1.55f,czas);
            sklon=S(.38f,1.34f,czas)*(1-S(1.72f,2.37f,czas));
            ramiona=1-S(1.59f,2.16f,czas);
            var nadStolem=cel+strona*.35f-przod*.031f+U*.052f;
            brzeg=Vector3.Lerp(niesiona,sala.TransformPoint(nadStolem),podaj);
            brzeg=Vector3.Lerp(brzeg,sala.TransformPoint(cel),odloz);
            if(czas>=2.4f){taca=null;etap=Etap.Powrot;punkt=3;czas=0;}
        }
        else if(etap==Etap.Powrot||Wolna)ramiona=Mathf.MoveTowards(ramiona,0,dt*3);
        if(taca)
        {
            taca.position=brzeg;
            taca.rotation=etap==Etap.Podanie?Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(sala.TransformDirection(przod)),S(.18f,.87f,czas)):transform.rotation;
        }
        if(ramiona<.001f)return;
        var os=transform.right;
        grzbiet.rotation=Quaternion.AngleAxis(53f*sklon,os)*grzbiet.rotation;
        glowa.rotation=Quaternion.AngleAxis(12*ramiona-28*sklon,os)*glowa.rotation;
        for(int i=0;i<2;i++)
        {
            float bok=i==0?-1:1;
            var nad=brzeg+K*(os*(.167f*bok)-transform.forward*(.075f+.062f*sklon)+U*.025f);
            var punktDlon=Vector3.Lerp(dlon[i].position,nad,ramiona);
            var kier=Vector3.Lerp(palec[i].position-dlon[i].position,
                (transform.forward-os*bok*.4f-U*.25f)*(.088f*K),ramiona);
            BraxObozPosilek.Ustaw(bark[i],lokiec[i],dlon[i],punktDlon,os*bok*.82f-U);
            BraxObozPosilek.Celuj(dlon[i],palec[i],kier);
        }
    }
}
