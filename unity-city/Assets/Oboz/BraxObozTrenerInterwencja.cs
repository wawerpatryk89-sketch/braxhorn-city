using UnityEngine;

public sealed partial class BraxObozTrener
{
    int upominany=-1;
    float upomnienieCzas,upomnieniePo,ciosTreneraOd=-1f;
    bool kontaktUpomnienia;
    Transform lewaPiescTrenera,prawaPiescTrenera;
    void ZaplanujUpomnienie(int i)
    {
        if(!TrybLigi||Time.time<upomnieniePo||upominany>=0||i<0||i>=BraxObozPlan.Liga.N)return;
        upominany=i;upomnienieCzas=0f;ciosTreneraOd=-1f;kontaktUpomnienia=false;
        upomnieniePo=Time.time+90f;
    }
    bool InterwencjaTrenera(float dt)
    {
        if(upominany<0)return false;
        upomnienieCzas+=dt;
        var cel=LigaDnia.Aktor(upominany);
        if(!cel||upomnienieCzas>16f||LigaDnia.ZawodyPrzejely(upominany)||BraxObozPlan.TablicaPrzyjeta)
        {upominany=-1;ciosTreneraOd=-1f;Graj("Idle",true);return false;}
        var doCelu=Vector3.ProjectOnPlane(cel.position-transform.position,Vector3.up);
        if(ciosTreneraOd<0f)
        {
            var dir=doCelu.sqrMagnitude>.0001f?doCelu.normalized:transform.forward;
            var podejscie=cel.position-dir*.82f*K;
            if(!IdzTrenerDo(podejscie,dt))return true;
            Obroc(cel.position,dt);
            if(Quaternion.Angle(transform.rotation,Quaternion.LookRotation(dir))>12f)return true;
            Powiedz("TRENER: "+Los("NIE TO! SKUP SIĘ!","CO TAK STOISZ? DO ROBOTY!"),3f,"Shout");
            // No invented substitute or timer-only hit when the actual clip is absent.
            if(klipy["PunchDemo"]==null){upominany=-1;return true;}
            if(!lewaPiescTrenera||!prawaPiescTrenera)
                foreach(var t in klipy.GetComponentsInChildren<Transform>(true))
                {if(t.name.EndsWith("LeftHand"))lewaPiescTrenera=t;if(t.name.EndsWith("RightHand"))prawaPiescTrenera=t;}
            ciosTreneraOd=Time.time;Graj("PunchDemo",false);return true;
        }
        Obroc(cel.position,dt);
        float czas=Time.time-ciosTreneraOd;
        var rig=LigaDnia.ModelZawodnika(upominany);Transform glowa=null;
        if(rig)foreach(var t in rig.GetComponentsInChildren<Transform>(true))if(t.name=="mixamorigHead"){glowa=t;break;}
        if(!kontaktUpomnienia&&glowa&&czas>=.25f&&czas<=1.05f)
        {
            Vector3 punkt=glowa.position-cel.forward*.025f*K;
            var hand=!lewaPiescTrenera?prawaPiescTrenera:!prawaPiescTrenera?lewaPiescTrenera:
                Vector3.SqrMagnitude(lewaPiescTrenera.position-punkt)<Vector3.SqrMagnitude(prawaPiescTrenera.position-punkt)?lewaPiescTrenera:prawaPiescTrenera;
            // A small correction follows the real striking hand. Never stretch
            // the arm, teleport the athlete or declare contact from elapsed time.
            if(hand&&Vector3.Distance(hand.position,punkt)<.20f*K&&hand.parent&&hand.parent.parent)
            {
                var elbow=hand.parent;var shoulder=elbow.parent;
                float reach=Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,hand.position);
                if(Vector3.Distance(shoulder.position,punkt)<reach*.995f)
                    BraxObozPosilek.Ustaw(shoulder,elbow,hand,punkt,elbow.position-shoulder.position);
                if(Vector3.Distance(hand.position,punkt)<.09f*K)
                {
                    kontaktUpomnienia=LigaDnia.PrzyjmijUpomnienie(upominany);
                    if(kontaktUpomnienia)
                    {
                        rozmowy.Personel("TRENER",transform,BraxObozCharaktery.Sytuacja.Upomnienie,upominany);
                        rozmowy.Charakter(upominany,BraxObozCharaktery.Sytuacja.Upomnienie);
                    }
                }
            }
        }
        if(czas>=Mathf.Max(1.4f,klipy["PunchDemo"].length))
        {upominany=-1;ciosTreneraOd=-1f;ostatniRuch=Time.time;Graj("Idle",true);}
        return true;
    }
}
