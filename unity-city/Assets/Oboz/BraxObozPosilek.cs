using System;
using UnityEngine;

// Only the canteen adds this component. Other seats keep their existing pose.
// The pose is solved after the actor's rest clip and the shared seated pose.
[DefaultExecutionOrder(245)]
public sealed class BraxObozPosilek : MonoBehaviour
{
    const float K=BraxObozZawodnik.K;
    const float CzasKesa=2.55f;
    public BraxGymPlayer gracz;
    public BraxSeat[] miejsca;
    public Transform[] lyzki;
    static BraxObozPosilek aktywny;
    int numer=-1;
    float czas,siadanie;
    bool jem;
    Vector3 odlozona;
    Quaternion kierunek;
    Transform biodra,kregoslup,glowa,bark,lokiec;
    Transform[] uda,kolana,stopy,palce,ramiona,przedramiona,nadgarstki,srodkowe;
    BraxObozRuchStanowiska.Dlon dlon;
    readonly BraxObozKadr kamera=new BraxObozKadr();

    bool ZnajdzKosci()
    {
        if(!gracz.visual)return false;
        var kosci=gracz.visual.GetComponentsInChildren<Transform>(true);
        Transform Kosc(string n)=>Array.Find(kosci,t=>t.name=="mixamorig"+n);
        Transform[] Para(string n)=>new[]{Kosc("Left"+n),Kosc("Right"+n)};
        biodra=Kosc("Hips");kregoslup=Kosc("Spine");glowa=Kosc("Head");
        bark=Kosc("RightArm");lokiec=Kosc("RightForeArm");
        uda=Para("UpLeg");kolana=Para("Leg");stopy=Para("Foot");palce=Para("ToeBase");
        ramiona=Para("Arm");przedramiona=Para("ForeArm");
        nadgarstki=Para("Hand");srodkowe=Para("HandMiddle1");
        dlon=BraxObozRuchStanowiska.Dlon.Znajdz(kosci,"mixamorigRightHand");
        for(int i=0;i<2;i++)if(!uda[i]||!kolana[i]||!stopy[i]||!palce[i]||
            !ramiona[i]||!przedramiona[i]||!nadgarstki[i]||!srodkowe[i])return false;
        return biodra && kregoslup && glowa && bark && lokiec && dlon.Gotowa;
    }
    void OnDisable()=>Wyczysc();
    void Wyczysc()
    {
        if(numer>=0 && lyzki[numer])
        {
            lyzki[numer].localPosition=odlozona;
            lyzki[numer].localRotation=kierunek;
        }
        if(aktywny==this)aktywny=null;
        if(numer>=0 && gracz && gracz.ready && gracz.view && !gracz.seat)gracz.PrzywrocPoBiezni();
        numer=-1;jem=false;czas=siadanie=0f;kamera.Reset();
    }
    static void Celuj(Transform a,Transform b,Vector3 cel)
    {
        var kier=b.position-a.position;
        if(kier.sqrMagnitude>1e-8f && cel.sqrMagnitude>1e-8f)
            a.rotation=Quaternion.FromToRotation(kier,cel)*a.rotation;
    }
    // Two-bone IK with a fixed pole. Both lengths come from the actual rig.
    static void Ustaw(Transform a,Transform b,Transform c,Vector3 koniec,Vector3 biegun)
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
    void LateUpdate()
    {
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
            if(k<0 || !lyzki[k] || !ZnajdzKosci())return;
            numer=k;aktywny=this;
            odlozona=lyzki[k].localPosition;kierunek=lyzki[k].localRotation;
        }
        Transform lawka=miejsca[numer].transform;
        Vector3 przod=lawka.forward,bok=lawka.right,gora=Vector3.up;
        siadanie=Mathf.Min(1f,siadanie+Time.deltaTime/.38f);
        float siad=Mathf.SmoothStep(0,1,siadanie);
        // A bench is 45 cm above the floor. Anchor the pelvis above the
        // cushion contact plane, not inside the plank. Keep both soles level.
        biodra.position=lawka.position+K*(gora*Mathf.Lerp(.58f,.300f,siad)+przod*Mathf.Lerp(.29f,.005f,siad));
        for(int i=0;i<2;i++)
        {
            float znak=i==0?-1f:1f;
            var kostka=lawka.position+K*(przod*.354f+bok*(znak*.172f)-gora*.332f);
            Ustaw(uda[i],kolana[i],stopy[i],kostka,przod-bok*znak*.161f);
            Celuj(stopy[i],palce[i],przod-gora*.455f+bok*(znak*.09f));
        }
        if(jem)
        {
            czas+=Time.deltaTime;
            if(czas>=3*CzasKesa){jem=false;czas=0;}
        }
        float t=czas%CzasKesa;
        float chwyt=Przejscie(czas,0,.48f)*(1-Przejscie(czas,3*CzasKesa-.29f,3*CzasKesa));
        float doMiski=Przejscie(czas,.48f,.79f)*(1-Przejscie(czas,3*CzasKesa-.57f,3*CzasKesa-.29f));
        float unies=Przejscie(t,.86f,1.58f)*(1-Przejscie(t,1.8f,2.22f));
        float lyk=Przejscie(t,1.42f,1.72f)*(1-Przejscie(t,1.87f,2.17f));
        Celuj(kregoslup,glowa,gora+przod*(.095f+.18f*chwyt+.065f*lyk));
        for(int i=0;i<2;i++)
        {
            float znak=i==0?-1f:1f;
            Vector3 przyUdzie=lawka.position+K*(bok*znak*.286f+gora*.33f+przod*.19f);
            Ustaw(ramiona[i],przedramiona[i],nadgarstki[i],przyUdzie,bok*znak*.63f-gora);
            Celuj(nadgarstki[i],srodkowe[i],-bok*znak*.93f+przod*.32f-gora*.35f);
        }
        if(jem)
        {
            glowa.rotation=Quaternion.AngleAxis(8f*chwyt+7f*lyk,bok)*glowa.rotation;
            Transform lyzka=lyzki[numer];
            var start=lawka.TransformPoint(odlozona);
            var ust=glowa.position+K*(przod*.213f-gora*.148f);
            var zupa=lawka.position+K*(przod*.58f+gora*.357f);
            var obrot=Quaternion.Slerp(lawka.rotation*kierunek,lawka.rotation*Quaternion.Euler(32,-47,0),doMiski);
            obrot=Quaternion.Slerp(obrot,lawka.rotation*Quaternion.Euler(-4,-139,0),unies);
            var cel=Vector3.Lerp(zupa,ust,unies)-obrot*Vector3.forward*(.179f*K);
            float nadRantem=.08f*4*doMiski*(1-doMiski)+.105f*4*unies*(1-unies);
            var uchwyt=Vector3.Lerp(start,cel,doMiski)+gora*K*nadRantem;
            // The thick padded palm reaches the handle from above. Blend
            // the handle into the grip instead of snapping it off the table.
            uchwyt+=gora*(K*.111f*chwyt*(1-doMiski));
            var nad=dlon.nadgarstek;
            Quaternion orientacja=Quaternion.FromToRotation(dlon.srodkowy.position-nad.position,
                przod*(1f-unies*.6f)-bok*(.18f+.8f*unies)+gora*(.48f*unies-.06f))*nad.rotation;
            var odstep=(orientacja*Quaternion.Inverse(nad.rotation))*(dlon.Srodek(.005f)-nad.position);
            var docelowy=Vector3.Lerp(nad.position,uchwyt-odstep,chwyt)+gora*(K*.6f*chwyt*(1-chwyt));
            var obrotDloni=Quaternion.Slerp(nad.rotation,orientacja,chwyt);
            Ustaw(bark,lokiec,nad,docelowy,bok*.66f-gora);
            nad.rotation=obrotDloni;
            lyzka.SetPositionAndRotation(Vector3.Lerp(start,dlon.Srodek(.005f),Przejscie(chwyt,.75f,1)),obrot);
        }
        else {lyzki[numer].localPosition=odlozona;lyzki[numer].localRotation=kierunek;}
        if(gracz.view)
        {
            var obrys=new Bounds(lawka.position+(gora*.37f+przod*.18f)*K,new Vector3(1.04f,1.8f,1.04f)*K);
            kamera.Show(gracz,obrys,-bok+przod*.54f+gora*.42f,lawka,.72f,1.65f*K);
        }
    }
    static Rect Pole()
    {
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.height,r.width);
        return new Rect(r.center.x-h*.17f,r.yMax-h*.18f,h*.34f,h*.105f);
    }
    public static bool Zajmuje(Vector2 p)=>aktywny && BraxDotyk.W(p,Pole());
    void OnGUI()
    {
        if(numer<0||!gracz||gracz.Paused||gracz.seat!=miejsca[numer]||siadanie<1)return;
        Rect r=Pole();
        BraxGui.Pigulka(r,jem?BraxGui.Ciemny:BraxGui.AkcentCiemny);
        BraxGui.Napis(r,jem?"POSIŁEK  "+(1+(int)(czas/CzasKesa))+" / 3":"ZJEDZ",
            BraxGui.Styl(Mathf.RoundToInt(r.height*.29f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        if(!jem && BraxDotyk.Klik(r)){czas=0f;jem=true;}
    }
}
