using System;
using System.Collections.Generic;
using Braxhorn.Arena;
using UnityEngine;

// One motion player per visible athlete. The camp owns the root's movement;
// these clips only pose that athlete's original skeleton. No copied bone
// lengths, shared animation clock or guard animation substituted for resting.
public sealed class BraxObozRuchLigi
{
    public static readonly string[] Cwiczenia={
        "OBOZ_DRAZEK","OBOZ_LINA","OBOZ_SKAKANKA","OBOZ_SKOK_TOR","OBOZ_OPONA",
        "OBOZ_SANIE","OBOZ_BALE","OBOZ_PRZECIAGANIE","OBOZ_PORECZE","OBOZ_FALE",
        "OBOZ_STOPIEN","OBOZ_ROZGRZEWKA","OBOZ_ROWER","OBOZ_WYCISKANIE","OBOZ_BRZUSZKI",
        "OBOZ_HANTLE","OBOZ_KETTLEBELL","OBOZ_START_BIEGU","OBOZ_UNIK_LEWY","OBOZ_UNIK_PRAWY",
        "OBOZ_TARCZE_L_PROSTY","OBOZ_TARCZE_P_PROSTY","OBOZ_TARCZE_P_WYSOKI","OBOZ_TARCZE_P_NISKI"
    };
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
    const float Blend=.14f;
    string akcja;
    float czas,przejscie=Blend;
    public bool Gotowy {get;private set;}
    public string Blad {get;private set;}="";
    public string Akcja=>akcja??"";
    public float ChodMs=>cykle.TryGetValue(BraxObozCyklKroku.Walk,out var c)?c.StrideSpeed:0f;
    public float BiegMs=>cykle.TryGetValue(BraxObozCyklKroku.Run,out var c)?c.StrideSpeed:0f;

    public BraxObozRuchLigi(FighterDefinition postac,Transform rig,int slot=0)
    {
        dane=postac;model=rig;
        skala=rig?rig.localScale:Vector3.one;
        fazaSpoczynku=Mathf.Repeat(slot*.173f,1f);
        stawy=rig?rig.GetComponentsInChildren<Transform>(true):Array.Empty<Transform>();
        odPozycji=new Vector3[stawy.Length];odSkali=new Vector3[stawy.Length];odObrotu=new Quaternion[stawy.Length];
        foreach(var t in stawy)
            if(t.name.StartsWith("mixamorig",StringComparison.Ordinal))kosci[t.name]=t;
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
        model.localScale=skala;
        return true;
    }

    public bool Spoczynek(float dt)
    {
        if(!Gotowy)return false;
        string id=BraxObozCyklKroku.Rest;
        if(akcja!=id)czas=fazaSpoczynku*Dlugosc(id);
        czas+=Mathf.Max(0f,dt);
        return Probkuj(id,czas,dt,true);
    }
    public bool Ruch(float metryNaSekunde,float dt)
    {
        if(!Gotowy)return false;
        float speed=Mathf.Max(0f,metryNaSekunde);
        if(speed<.05f)return Spoczynek(dt);
        float limit=(Mathf.Max(.5f,ChodMs)+Mathf.Max(2.5f,BiegMs))*.5f;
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
    public void Reset()
    {
        akcja=null;czas=0f;przejscie=Blend;
        if(Gotowy)Spoczynek(0f);
    }
}
