using System;
using System.Collections.Generic;
using Braxhorn.Arena;
using UnityEngine;

// One motion player per visible athlete. The camp owns the root's movement;
// these clips only pose that athlete's original skeleton. No copied bone
// lengths or shared animation clock. Ordinary rest uses the studio clip;
// a new strike/hit temporarily activates the actor's moving guard.
public sealed class BraxObozRuchLigi
{
    public static readonly string[] Cwiczenia = CampMotionContract.Exercises;
    readonly FighterDefinition dane;
    readonly Transform model;
    readonly Vector3 skala;
    readonly float fazaSpoczynku;
    readonly Dictionary<string,Transform> kosci=new Dictionary<string,Transform>(StringComparer.Ordinal);
    readonly Dictionary<string,BraxObozCyklKroku> cykle=new Dictionary<string,BraxObozCyklKroku>(StringComparer.Ordinal);
    readonly HashSet<string> ostrzezone=new HashSet<string>(StringComparer.Ordinal);
    readonly Transform[] stawy;
    readonly Vector3[] odPozycji,odSkali;
    readonly Quaternion[] odObrotu;
    readonly Vector3[] odpPozycje;
    readonly Quaternion[] odpObroty;
    readonly Transform[,] konczyny=new Transform[4,4];
    readonly Transform biodra,plecy,glowa;
    Vector3 odPrzesuniecia;
    Quaternion odKierunku;
    const float Blend=.14f;
    string akcja;
    float czas,przejscie=Blend;
    string reakcja;
    float czasReakcji,gardaDo,oddech;
    public bool Gotowy {get;private set;}
    public string Blad {get;private set;}="";
    public Transform Model=>model;
    public string Akcja=>akcja??"";
    public bool WReakcji=>reakcja!=null;
    public bool WPostawie=>gardaDo>0f;
    public bool MaNocleg {get;private set;}
    public float ChodMs=>cykle.TryGetValue(BraxObozCyklKroku.Walk,out var c)?c.StrideSpeed:0f;
    public float BiegMs=>cykle.TryGetValue(BraxObozCyklKroku.Run,out var c)?c.StrideSpeed:0f;

    public BraxObozRuchLigi(FighterDefinition postac,Transform rig,int slot=0)
    {
        dane=postac;model=rig;
        skala=rig?rig.localScale:Vector3.one;
        fazaSpoczynku=Mathf.Repeat(slot*.173f,1f);
        stawy=rig?rig.GetComponentsInChildren<Transform>(true):Array.Empty<Transform>();
        odPozycji=new Vector3[stawy.Length];odSkali=new Vector3[stawy.Length];odObrotu=new Quaternion[stawy.Length];
        odpPozycje=new Vector3[stawy.Length];odpObroty=new Quaternion[stawy.Length];
        foreach(var t in stawy)
            if(t.name.StartsWith("mixamorig",StringComparison.Ordinal))kosci[t.name]=t;
        biodra=Kosc("Hips");plecy=Kosc("Spine");glowa=Kosc("Head");
        MaNocleg=biodra && plecy && glowa;
        for(int i=0;i<4;i++)
        {
            string side=i%2==0?"Left":"Right";
            bool noga=i<2;
            konczyny[i,0]=Kosc(side+(noga?"UpLeg":"Arm"));
            konczyny[i,1]=Kosc(side+(noga?"Leg":"ForeArm"));
            konczyny[i,2]=Kosc(side+(noga?"Foot":"Hand"));
            konczyny[i,3]=Kosc(side+(noga?"ToeBase":"HandMiddle1"));
            for(int j=0;j<4;j++)MaNocleg &= konczyny[i,j]!=null;
        }
        if(!postac||postac.actions==null||!rig||!rig.parent)
        {Blad="Brak definicji lub szkieletu zawodnika";return;}
        var animator=rig.GetComponent<Animator>();
        if(animator){animator.applyRootMotion=false;animator.enabled=false;}
        string[] required={BraxObozCyklKroku.Rest,BraxObozCyklKroku.Guard,BraxObozCyklKroku.Walk,BraxObozCyklKroku.Run};
        foreach(var id in required)
        {
            var gait=BraxObozCyklKroku.Measure(dane.FindAction(id)?.clip,model,skala,
                Kosc("LeftArm"),Kosc("RightArm"),Kosc("Hips"),Kosc("LeftFoot"),Kosc("RightFoot"),
                model.parent.forward,id==BraxObozCyklKroku.Walk||id==BraxObozCyklKroku.Run);
            if(gait==null)
            {Blad=postac.id+" · brak prawidłowego ruchu "+id;Debug.LogError(Blad,rig);return;}
            cykle.Add(id,gait);
        }
        Gotowy=true;
        // Calibration samples the end of several clips. Replace that pose now,
        // before the character can become visible, including during assembly.
        Spoczynek(0f);
    }

    public Transform Kosc(string nazwa)
    {
        if(string.IsNullOrEmpty(nazwa))return null;
        kosci.TryGetValue(nazwa.StartsWith("mixamorig",StringComparison.Ordinal)?nazwa:"mixamorig"+nazwa,out var t);
        return t;
    }
    public bool MaKlip(string id)=>dane&&dane.actions!=null&&!string.IsNullOrEmpty(id)&&dane.FindAction(id)?.clip!=null;
    public float Dlugosc(string id)=>MaKlip(id)?dane.FindAction(id).clip.length:0f;
    public bool MaCwiczenia
    {
        get {foreach(string id in Cwiczenia)if(!MaKlip(id))return false;return true;}
    }

    void Zapamietaj()
    {
        odPrzesuniecia=model.localPosition;
        odKierunku=model.localRotation;
        for(int i=0;i<stawy.Length;i++)
        {
            odPozycji[i]=stawy[i].localPosition;
            odObrotu[i]=stawy[i].localRotation;
            odSkali[i]=stawy[i].localScale;
        }
    }
    bool Probkuj(string id,float sekundy,float dt,bool petla)
    {
        if(!Gotowy||!model||!MaKlip(id))
        {
            if(!string.IsNullOrEmpty(id)&&ostrzezone.Add(id))
                Debug.LogWarning("OBÓZ · "+(dane?dane.id:"brak postaci")+" · brak animacji "+id,model);
            return false;
        }
        var clip=dane.FindAction(id).clip;
        if(clip.length<=0f||float.IsNaN(sekundy)||float.IsInfinity(sekundy))return false;
        if(akcja!=id)
        {
            Zapamietaj();przejscie=akcja==null||dt<=0f?Blend:0f;akcja=id;
        }
        float t=petla?Mathf.Repeat(Mathf.Max(0f,sekundy),clip.length):Mathf.Clamp(sekundy,0f,clip.length);
        clip.SampleAnimation(model.gameObject,t);
        if(dt<=0f)przejscie=Blend;
        if(przejscie<Blend)
        {
            przejscie=Mathf.Min(Blend,przejscie+Mathf.Max(0f,dt));
            float w=Mathf.SmoothStep(0f,1f,przejscie/Blend);
            for(int i=0;i<stawy.Length;i++)
            {
                if(stawy[i]==model)continue;
                stawy[i].localPosition=Vector3.Lerp(odPozycji[i],stawy[i].localPosition,w);
                stawy[i].localRotation=Quaternion.Slerp(odObrotu[i],stawy[i].localRotation,w);
                stawy[i].localScale=Vector3.Lerp(odSkali[i],stawy[i].localScale,w);
            }
        }
        bool lokomocja=cykle.TryGetValue(id,out var gait);
        model.localRotation=(lokomocja?gait:cykle[BraxObozCyklKroku.Rest]).Facing;
        model.localPosition=lokomocja?gait.Offset(t/clip.length):Vector3.zero;
        // Root-motion compensation and the hips must crossfade together.
        // Dropping the previous offset in one frame made the torso jump.
        if(przejscie<Blend)
        {
            float w=Mathf.SmoothStep(0f,1f,przejscie/Blend);
            model.localPosition=Vector3.Lerp(odPrzesuniecia,model.localPosition,w);
            model.localRotation=Quaternion.Slerp(odKierunku,model.localRotation,w);
        }
        model.localScale=skala;
        return true;
    }

    // Kto teraz mówi z nagraniem (BraxObozRozmowy.MowiacyId): stojąc gestykuluje własnym klipem TALK, potem wraca do spoczynku.
    // Właściciel 18.12: „te gesty, jak mówi rękoma”. Brak TALK w paczce zawodnika = zwykły spoczynek.
    public bool Spoczynek(float dt)
    {
        if(!Gotowy)return false;
        if(KrokReakcji(dt))return true;
        gardaDo=Mathf.Max(0f,gardaDo-Mathf.Max(0f,dt));
        string id=WPostawie?BraxObozCyklKroku.Guard:BraxObozCyklKroku.Rest;
        string mowi=BraxObozRozmowy.MowiacyId;
        if(!WPostawie&&dane&&mowi!=null&&mowi==dane.id&&MaKlip("TALK"))id="TALK";
        if(akcja!=id)czas=fazaSpoczynku*Dlugosc(id);
        czas+=Mathf.Max(0f,dt);
        return Probkuj(id,czas,dt,true);
    }
    public bool Ruch(float metryNaSekunde,float dt)
    {
        if(!Gotowy)return false;
        float speed=Mathf.Max(0f,metryNaSekunde);
        if(speed<.05f)return Spoczynek(dt);
        if(KrokReakcji(dt))return true;
        gardaDo=Mathf.Max(0f,gardaDo-Mathf.Max(0f,dt));
        // Match the exploration controller. A long running stride must not
        // keep a runner walking beyond the walk sampler's 2x ceiling.
        float limit=Mathf.Min(ChodMs*1.85f,(ChodMs+BiegMs)*.5f);
        string id=speed>limit+(akcja==BraxObozCyklKroku.Run?-.15f:.15f)?BraxObozCyklKroku.Run:BraxObozCyklKroku.Walk;
        if(akcja!=id)
        {
            bool krok=akcja==BraxObozCyklKroku.Walk||akcja==BraxObozCyklKroku.Run;
            float phase=krok&&Dlugosc(akcja)>.01f?Mathf.Repeat(czas/Dlugosc(akcja),1f):0f;
            czas=phase*Dlugosc(id);
        }
        float natural=cykle[id].StrideSpeed;
        if(natural<=.05f)
        {
            Blad=(dane?dane.id:"")+" · niezmierzone tempo "+id;
            if(ostrzezone.Add(Blad))Debug.LogWarning(Blad,model);
            return false;
        }
        czas+=Mathf.Max(0f,dt)*Mathf.Clamp(speed/natural,.2f,2f);
        return Probkuj(id,czas,dt,true);
    }
    // An explicit source-time sampler for a station's own phase/IK controller.
    // Missing actions return false; no unrelated clip is selected in their place.
    public bool Odtworz(string id,float sekundy,float dt=0f,bool petla=true)
        =>Probkuj(id,sekundy,dt,petla);

    // Called for a real strike/contact, never merely by entering a briefing.
    public void ZadanyCios()=>gardaDo=BraxObozCyklKroku.GuardSeconds;
    public bool OtrzymajCios(bool wGlowe=true,bool pokazReakcje=true)
    {
        if(!Gotowy)return false;
        ZadanyCios();
        // A live bout already owns its native hit reaction. Remember guard
        // without sampling a second pose inside the contact callback.
        if(!pokazReakcje)return true;
        string id=null;
        var lista=wGlowe?dane.headReactions:dane.bodyReactions;
        if(lista!=null)foreach(var n in lista)if(MaKlip(n)){id=n;break;}
        if(id==null)foreach(var n in wGlowe?new[]{"HIT_R1_HEAD","HIT_HEAD","HIT_BODY"}:new[]{"HIT_R1_BODY","HIT_BODY","HIT_HEAD"})
            if(MaKlip(n)){id=n;break;}
        if(id==null)return false;
        reakcja=id;czasReakcji=0f;
        return Probkuj(id,0f,.001f,false);
    }
    bool KrokReakcji(float dt)
    {
        if(reakcja==null)return false;
        string id=reakcja;
        czasReakcji=Mathf.Min(Dlugosc(id),czasReakcji+Mathf.Max(0f,dt));
        bool result=Probkuj(id,czasReakcji,dt,false);
        if(!result || czasReakcji>=Dlugosc(id))reakcja=null;
        return result;
    }
    // A one-shot transition into peace. Do not call every frame: a subsequent
    // hit during the coach's briefing must still be allowed to raise guard.
    public void PrzywrocSpoczynek()
    {
        reakcja=null;czasReakcji=0f;gardaDo=0f;
        akcja=null;czas=0f;przejscie=Blend;
        if(Gotowy)Spoczynek(0f);
    }

    // Regional adapter for the existing seat contract. The schedule keeps the
    // actor root at its collision-checked standing point; this layer anchors
    // the pelvis to the measured surface and solves the actor's own limbs.
    // udzial: 0 = standing, 1 = seated/lying. A bed passes through sitting at
    // its side before standing. No KO clip, root tilt, changed bone length or
    // model scaling is used as a substitute for resting on the furniture.
    public bool PozaOdpoczynku(BraxSeat seat,float udzial,float dt,float gest=0f,int reka=1,float faza=0f)
    {
        if(!Gotowy || !MaNocleg || !seat || float.IsNaN(udzial) || float.IsInfinity(udzial))return false;
        if(!Spoczynek(dt))return false;
        float u=Mathf.Clamp01(udzial);
        if(u<=0f)return true;
        oddech+=Mathf.Max(0f,dt);
        for(int i=0;i<stawy.Length;i++)
        {odpPozycje[i]=stawy[i].localPosition;odpObroty[i]=stawy[i].localRotation;}
        Vector3 up=Vector3.up;
        Vector3 forward=Vector3.ProjectOnPlane(seat.transform.forward,up).normalized;
        if(forward.sqrMagnitude<.5f)return false;
        Vector3 right=Vector3.Cross(up,forward).normalized;
        Vector3 surface=seat.transform.position;surface.y=seat.surfaceY;
        Vector3 toStanding=Vector3.ProjectOnPlane(model.parent.position-surface,up);
        Vector3 face=seat.lie && toStanding.sqrMagnitude>.01f?toStanding.normalized:forward;
        Vector3 side=Vector3.Cross(up,face).normalized;
        float K=BraxObozZawodnik.K;
        float recline=seat.lie?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,1f,u)):0f;
        float weight=Mathf.SmoothStep(0f,1f,seat.lie?Mathf.Clamp01(u/.55f):u);
        float hipWidth=(konczyny[1,0].position-konczyny[0,0].position).magnitude;
        float leg=(konczyny[0,1].position-konczyny[0,0].position).magnitude+
                  (konczyny[0,2].position-konczyny[0,1].position).magnitude;
        Vector3 seated=surface+(seat.lie?face*Mathf.Min(.38f*K,toStanding.magnitude*.5f):Vector3.zero);
        Vector3 hipsSit=seated+up*(Mathf.Clamp(leg*.19f,.11f*K,.22f*K));
        Vector3 hipsLie=surface+up*(Mathf.Clamp(leg*.12f,.075f*K,.14f*K));
        Vector3 torsoUp=(glowa.position-biodra.position).normalized;
        Vector3 torsoRight=Vector3.ProjectOnPlane(konczyny[3,0].position-konczyny[2,0].position,torsoUp).normalized;
        if(torsoUp.sqrMagnitude<.5f || torsoRight.sqrMagnitude<.5f)return false;
        Quaternion source=Quaternion.LookRotation(Vector3.Cross(torsoRight,torsoUp),torsoUp);
        Quaternion sit=Quaternion.LookRotation(face,up);
        Quaternion lie=Quaternion.LookRotation(up,-forward);
        Quaternion orientation=Quaternion.Slerp(sit,lie,recline);
        Vector3 footL=konczyny[0,2].position,footR=konczyny[1,2].position;
        biodra.position=Vector3.Lerp(hipsSit,hipsLie,recline)+up*(.002f*K*Mathf.Sin(oddech*1.6f));
        biodra.rotation=orientation*Quaternion.Inverse(source)*biodra.rotation;
        // During bed exit, lead with the head before unloading the pelvis.
        // Weight on the edge transfers to the feet before the final lift.
        float transfer=seat.lie?4f*weight*(1f-weight):0f;
        float torso=seat.lie?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,1f,recline)):0f;
        Vector3 upright=up+face*(.06f+.48f*transfer);
        BraxObozPosilek.Celuj(plecy,glowa,Vector3.Slerp(upright,-forward,torso));
        if(seat.lie)
        {
            float lead=4f*recline*(1f-recline);
            glowa.rotation=Quaternion.AngleAxis(lead*10f+transfer*6f,side)*glowa.rotation;
        }
        if(seat.lie&&gest>0f)
            glowa.rotation=Quaternion.AngleAxis(gest*9f,side)*glowa.rotation;
        for(int i=0;i<2;i++)
        {
            float sign=i==0?-1f:1f;
            var thigh=konczyny[i,0];var knee=konczyny[i,1];var foot=konczyny[i,2];
            float thighLength=(knee.position-thigh.position).magnitude;
            float shinLength=(foot.position-knee.position).magnitude;
            float ankleY=i==0?footL.y:footR.y;
            Vector3 footSit=seated+face*(thighLength*.85f)+side*(sign*Mathf.Max(hipWidth*.65f,.10f*K));
            footSit.y=ankleY;
            Vector3 footLie=surface+forward*((thighLength+shinLength)*.96f)+right*(sign*Mathf.Max(hipWidth*.6f,.09f*K));
            footLie.y=surface.y+.09f*K;
            // Swing the feet clear of the mattress before lowering them.
            float swing=seat.lie?Mathf.SmoothStep(0f,1f,Mathf.Clamp01(recline*1.38f-i*.075f)):0f;
            Vector3 target=Vector3.Lerp(footSit,footLie,swing);
            if(seat.lie)
            {
                target.y=Mathf.Lerp(footSit.y,footLie.y,Mathf.SmoothStep(0f,1f,recline*2.7f));
                if(weight<1f)target=Vector3.Lerp(i==0?footL:footR,footSit,weight);
            }
            BraxObozPosilek.Ustaw(thigh,knee,foot,target,
                Vector3.Lerp(face,up,recline)+side*(sign*.10f));
            BraxObozPosilek.Celuj(foot,konczyny[i,3],Vector3.Lerp(face-up*.12f,forward+up*.35f,recline));
            int arm=i+2;
            Vector3 handSit=seated+up*(leg*.21f)+face*(thighLength*.48f)+side*(sign*(hipWidth*.5f+.09f*K));
            Vector3 handLie=surface-forward*(leg*.13f)+up*(leg*.27f)+right*(sign*(hipWidth*.38f+.035f*K));
            var wrist=konczyny[arm,2];var finger=konczyny[arm,3];
            Vector3 palm=Vector3.Lerp(face-side*(sign*.6f),-forward-right*(sign*.4f),recline);
            Vector3 at=Vector3.Lerp(handSit,handLie,recline);
            if(seat.lie)
            {
                float support=Mathf.SmoothStep(0f,1f,(1f-recline)*3f)*
                    Mathf.SmoothStep(0f,1f,(recline+.08f)*2.4f);
                var brace=Vector3.Lerp(seated,surface,recline)+side*(sign*(hipWidth*.64f+.12f*K))
                    -face*(.085f*K)+up*.065f*K;
                at=Vector3.Lerp(at,brace,support);
                palm=Vector3.Slerp(palm,face,support);
            }
            if(seat.lie && gest>0f && i==reka)
            {
                // Aim the knuckle, not the wrist, at the near brow. Approach
                // from in front of the face and draw two short lateral strokes.
                var upHead=(glowa.position-plecy.position).normalized;
                var front=Vector3.Cross(side,upHead).normalized;
                float scale=Mathf.Clamp(Vector3.Distance(glowa.position,plecy.position)*.25f,.08f*K,.13f*K);
                var knuckle=glowa.position+upHead*scale+front*(1.47f*scale)
                    +sign*side*scale*(.48f+.13f*Mathf.Sin(faza*4f*Mathf.PI));
                var toward=(upHead*.85f-side*(sign*.5f)-front*.16f).normalized;
                var aim=knuckle-toward*Vector3.Distance(finger.position,wrist.position);
                at=Vector3.Lerp(at,aim,gest)+front*(gest*(1f-gest)*.36f*K);
                palm=Vector3.Slerp(palm,toward,gest);
            }
            BraxObozPosilek.Ustaw(konczyny[arm,0],konczyny[arm,1],wrist,
                at,Vector3.Lerp(side*(sign*.8f)-up,right*(sign*.8f)-forward*.3f,recline));
            BraxObozPosilek.Celuj(wrist,finger,palm);
        }
        // Blend joint rotations and the pelvis translation only. Child-bone
        // positions/scales keep their authored values, so limbs never stretch.
        for(int i=0;i<stawy.Length;i++)
        {
            var joint=stawy[i];if(joint==model)continue;
            joint.localRotation=Quaternion.Slerp(odpObroty[i],joint.localRotation,weight);
            joint.localPosition=joint==biodra?Vector3.Lerp(odpPozycje[i],joint.localPosition,weight):odpPozycje[i];
        }
        return true;
    }
    public bool Sen(BraxSeat seat,float dt)=>seat && seat.lie && PozaOdpoczynku(seat,1f,dt);
    public bool Wstawanie(BraxSeat seat,float postep,float dt)=>PozaOdpoczynku(seat,1f-Mathf.Clamp01(postep),dt);
    public void KoniecNoclegu()=>PrzywrocSpoczynek();
    public void Reset()
    {
        PrzywrocSpoczynek();
    }
}
