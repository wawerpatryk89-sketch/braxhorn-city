using System;
using System.Collections.Generic;
using Braxhorn.Arena;
using UnityEngine;

// Camp owns all player mechanics; original character and AnimationClip assets are read-only.
public sealed class BraxObozZawodnik : MonoBehaviour, BraxGymPlayer.IRuchy
{
    public const float K = 1.294f;
    public FighterDefinition postac;     // BRAX — FighterDefinition z importu Areny
    public BraxGymPlayer gracz;
    public Transform ramka;              // model obozu, lokalne +Z = przód gracza
    public FighterPosePlayer poza;       // szkielet z prefabu Areny (dziecko ramki)

    public bool Gotowy { get; private set; }
    // The camp schedule samples the visible native rig while walking to the
    // briefing, resting in a cabin or sitting with the group.
    public bool ProwadzonyPrzezLige { get; set; }
    public const string UnikLewy="OBOZ_UNIK_LEWY", UnikPrawy="OBOZ_UNIK_PRAWY";
    public AnimationClip unikLewy,unikPrawy;
    public bool MaOsobneUniki => unikLewy && unikPrawy;
    public bool UnikGruszkiWToku => CiosWToku && (Akcja==UnikLewy || Akcja==UnikPrawy || Akcja=="LEAN");

    AnimationClip Klip(string id)
    {
        if(id==UnikLewy)return unikLewy;
        if(id==UnikPrawy)return unikPrawy;
        return !string.IsNullOrEmpty(id) && postac ? postac.FindAction(id)?.clip : null;
    }
    public bool HasClip(string id) => Klip(id)!=null;
    public string Blad { get; private set; } = "";
    // Only the camp fight owns the rig in the ring and cage.
    public bool WRingu { get; set; }
    // Trzymane przyciski (HUD obozu albo klawiatura).
    public bool Garda;
    public string Akcja => akcja ?? "";
    public int Ciosy { get; private set; }      // trafienia z klatek ciosów (do raportu / HUD)

    string akcja, bufor;
    bool zablokowany;
    double czas;
    float campActionTime, campContactTime;
    float campBagSegmentEnd=-1f; // Only the selected, measured half of original LEAN.
    bool campContactSent;
    public enum CampStrike { Punch, Heavy, Kick, HeavyKick, Combo, Energy, Evade, Retreat, Jump }
    // Free camp locomotion is independent of the Arena action clock and screen-space pose offsets.
    const string RawIdle = BraxObozCyklKroku.Rest, RawWalk = BraxObozCyklKroku.Walk, RawRun = BraxObozCyklKroku.Run;
    const string RawGuard = BraxObozCyklKroku.Guard, PadBasis = "PREFIGHT_IDLE";
    float guardLeft, filteredSpeed;
    public bool WPostawie => guardLeft > 0f;
    internal BraxWalka25D.Move SwobodnyCios => zablokowany && campPadStrike==null ? BraxWalka25D.Brax.StrikeClip(akcja) : null;
    internal float CzasCiosu => campActionTime;
    internal void Walcz() => guardLeft = BraxObozCyklKroku.GuardSeconds;
    readonly Dictionary<string,float> contactTimes = new Dictionary<string,float>();
    readonly Dictionary<string, Quaternion> rawFacing = new Dictionary<string, Quaternion>();
    readonly Dictionary<string, float> rawGround = new Dictionary<string, float>();
    readonly Dictionary<string, BraxObozCyklKroku> rawGait = new Dictionary<string, BraxObozCyklKroku>();
    string rawAction;
    double rawTime;
    Vector3 rawScale = Vector3.one;
    float rawWalkSpeed = 1.37f, rawRunSpeed = 4.2f;
    BraxObozTarczeDane.Cios campPadStrike;
    float campPadTime;
    Transform[] campBones;
    Vector3[] campFromPosition, campFromScale;
    Quaternion[] campFromRotation;
    float campBlendElapsed;
    Vector3 rawBlendPosition;
    Quaternion rawBlendRotation;
    const float CampBlendSeconds = .12f;

    // Camp's own clip player. No Arena pose sampler, action rules or timeline.
    void CaptureCampPose()
    {
        if (campBones == null)
        {
            var bones = new List<Transform>(poza.GetComponentsInChildren<Transform>(true));
            bones.Remove(poza.transform);
            campBones = bones.ToArray();
            campFromPosition = new Vector3[campBones.Length];
            campFromRotation = new Quaternion[campBones.Length];
            campFromScale = new Vector3[campBones.Length];
        }
        for (int i = 0; i < campBones.Length; i++)
        {
            campFromPosition[i] = campBones[i].localPosition;
            campFromRotation[i] = campBones[i].localRotation;
            campFromScale[i] = campBones[i].localScale;
        }
        campBlendElapsed = 0f;
    }

    void SampleCampClip(AnimationClip clip, float seconds)
    {
        clip.SampleAnimation(poza.gameObject, Mathf.Clamp(seconds, 0f, clip.length));
    }

    void BlendCampPose(float dt)
    {
        if (campBones == null || campBlendElapsed >= CampBlendSeconds) return;
        campBlendElapsed = Mathf.Min(CampBlendSeconds, campBlendElapsed + Mathf.Max(0f, dt));
        float w = Mathf.SmoothStep(0f, 1f, campBlendElapsed / CampBlendSeconds);
        for (int i = 0; i < campBones.Length; i++)
        {
            var bone = campBones[i];
            bone.localPosition = Vector3.Lerp(campFromPosition[i], bone.localPosition, w);
            bone.localRotation = Quaternion.Slerp(campFromRotation[i], bone.localRotation, w);
            bone.localScale = Vector3.Lerp(campFromScale[i], bone.localScale, w);
        }
    }

    // 1.12 wieczór: WSPINACZKA PO LINIE (BraxObozLina) przejmuje postać jak ring — pozycję i pozę prowadzi lina.
    public bool NaLinie { get; set; }
    // TRENING NA TARCZACH (BraxObozTarcze): ciosy bez przesuwania postaci (stoi naprzeciw Nyxy na macie).
    public bool BezPrzesuniecia { get; set; }
    public bool NaBiezni { get; set; }
    public bool NaStanowisku { get; set; }
    public bool Przejete => ProwadzonyPrzezLige || WRingu || NaLinie || NaBiezni || NaStanowisku;
    public void KrokDoLiny(float predkoscSwiata, float dt)
    {
        if (Gotowy && NaLinie) PlayRawLocomotion(predkoscSwiata / K, dt);
    }
    public void KrokBiegowy(float ms,float dt)
    {
        if(!Gotowy||!NaStanowisku)return;
        Predkosc=ms;
        PlayRawLocomotion(ms,dt);
    }
    public void RuchBiezni(float metresPerSecond,float dt)
    {
        if(!Gotowy||!NaBiezni)return;
        Predkosc=metresPerSecond;
        PlayRawLocomotion(metresPerSecond,dt);
    }
    // 2.12 noc (film właściciela IMG_3339, 5–8 s): telefon czyta dane Areny ~8 s po starcie — do tej pory Brax nie ma pozy
    // ani chodu, więc NIE MOŻE się ruszać (inaczej sunie po ziemi sztywny, bokiem). Niegotowy = zajęty: bez ruchu i obrotu.
    public bool Zajete => !Gotowy || zablokowany || Garda || BezPrzesuniecia;
    public float Chod => rawWalkSpeed * K;
    // Camp run speed is calibrated from the imported clip, independently of Arena metadata.
    public float Bieg => rawRunSpeed * K;

    void Awake()
    {
        if (gracz) gracz.ruchy = this;
    }

    void Start()
    {
        if(!postac || !poza){Blad="Brak modelu lub oryginalnych animacji Braxa";return;}
        // Migrate the visual parent of previously saved camp scenes before sampling clips.
        if (ramka) ramka.localRotation = Quaternion.identity;
        rawScale=poza.transform.localScale;
        var animator=poza.GetComponent<Animator>();
        if(animator){animator.applyRootMotion=false;animator.enabled=false;}
        QualitySettings.skinWeights=SkinWeights.Unlimited;
        foreach(var bone in poza.GetComponentsInChildren<Transform>(true))
        {
            if(bone.name=="mixamorigLeftArm")barkLewy=bone;
            if(bone.name=="mixamorigRightArm")barkPrawy=bone;
        }
        Gotowy=PrepareRawLocomotion();
        if(!Gotowy){Blad="Brak prawidłowych klipów chodu, biegu lub spoczynku";Debug.LogError(Blad);return;}
        PlayRawLocomotion(0f,0f);
        Debug.Log("BRAX_CAMP_CLIPS_READY "+postac.actions.Length);
    }
    Transform barkLewy,barkPrawy;

    // Only original 3D clips, Unity's direct clip sampling and the camp's physical capsule.
    // The animation's root cannot change the controller's position, rotation or scale.
    bool PrepareRawLocomotion()
    {
        if (!gracz || !ramka || !barkLewy || !barkPrawy) return false;
        Transform leftFoot = null, rightFoot = null;
        foreach (var bone in poza.GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "mixamorigLeftFoot") leftFoot = bone;
            if (bone.name == "mixamorigRightFoot") rightFoot = bone;
        }
        if (!leftFoot || !rightFoot) return false;
        var hips = Array.Find(poza.GetComponentsInChildren<Transform>(true), t => t.name == "mixamorigHips");
        float idleFloor = 0f;
        foreach (string id in new[]{RawIdle, RawWalk, RawRun, RawGuard, PadBasis})
        {
            var clip = Klip(id);
            var gait = BraxObozCyklKroku.Measure(clip, poza.transform, rawScale, barkLewy, barkPrawy,
                hips, leftFoot, rightFoot, gracz.transform.forward, id == RawWalk || id == RawRun);
            if (gait == null) return false;
            rawGait[id] = gait;
            rawFacing[id] = id == RawGuard ? rawFacing[RawWalk] : gait.Facing;
            if (id == RawIdle) idleFloor = gait.Floor;
            // Camp clips already share the same bind floor, including the guard.
            rawGround[id] = id == PadBasis ? idleFloor - gait.Floor : 0f;
            if (gait.StrideSpeed > 0f && id == RawWalk) rawWalkSpeed = Mathf.Clamp(gait.StrideSpeed, .65f, 2.2f);
            if (gait.StrideSpeed > 0f && id == RawRun) rawRunSpeed = Mathf.Clamp(gait.StrideSpeed, 2.5f, 5.2f);
        }
        return true;
    }


    void PlayRawLocomotion(float metresPerSecond, float dt)
    {
        // Measured capsule speed can spike at step edges. Smooth only the
        // playback clock, never steer or displace the controller from the rig.
        if (metresPerSecond < .04f || filteredSpeed < .04f) filteredSpeed = metresPerSecond;
        else filteredSpeed += (metresPerSecond-filteredSpeed) * (1f-Mathf.Exp(-dt*14f));
        metresPerSecond = filteredSpeed;
        float threshold = Mathf.Min(rawWalkSpeed * 1.85f, (rawWalkSpeed + rawRunSpeed) * .5f);
        float runThreshold = threshold + (rawAction == RawRun ? -.15f : .15f);
        string id = metresPerSecond < (rawAction == RawIdle || rawAction == RawGuard ? .08f : .04f) ? RawIdle
            : metresPerSecond > runThreshold ? RawRun : RawWalk;
        if (id == RawIdle && !Przejete && (Garda || WPostawie))
            id = RawGuard;
        var data = postac.FindAction(id);
        // Playback uses the measured support speed even when top speed is capped.
        float natural = rawGait[id].StrideSpeed;
        if(natural<=.1f)natural = id == RawRun ? rawRunSpeed : rawWalkSpeed;
        float rate = id == RawIdle || id == RawGuard ? 1f : Mathf.Clamp(metresPerSecond / Mathf.Max(.1f, natural), .25f, 2f);
        if (rawAction != id)
        {
            rawBlendPosition = poza.transform.localPosition;
            rawBlendRotation = poza.transform.localRotation;
            CaptureCampPose();
            // First pose must be visible immediately; no blend from calibration samples.
            if (rawAction == null && czas <= 0) campBlendElapsed = CampBlendSeconds;
            double phase = rawAction == RawWalk || rawAction == RawRun
                ? rawTime / Math.Max(.05, postac.FindAction(rawAction).clip.length) : 0;
            rawTime = id == RawIdle || id == RawGuard ? 0 : (phase % 1) * data.clip.length;
            rawAction = id;
        }
        rawTime = (rawTime + Math.Max(0f,dt) * rate) % data.clip.length;
        float sampleTime = (float)rawTime;
        czas += dt;
        akcja = id;
        SampleCampClip(data.clip, sampleTime);
        BlendCampPose(dt);
        poza.transform.localPosition = Vector3.up * rawGround[id] + rawGait[id].Offset(sampleTime / data.clip.length);
        poza.transform.localRotation = rawFacing[id];
        if (campBlendElapsed < CampBlendSeconds)
        {
            float weight = Mathf.SmoothStep(0f, 1f, campBlendElapsed / CampBlendSeconds);
            poza.transform.localPosition = Vector3.Lerp(rawBlendPosition, poza.transform.localPosition, weight);
            poza.transform.localRotation = Quaternion.Slerp(rawBlendRotation, poza.transform.localRotation, weight);
        }
        poza.transform.localScale = rawScale;
    }

    bool Has(string id) => HasClip(id);

    // Commands for the free-roam and training controllers.
    public bool Polecenie(string key)
    {
        if(gracz&&gracz.BlokadaObozu)return false;
        switch (key)
        {
            case "punch": return Przycisk(CampStrike.Punch);
            case "heavy": return Przycisk(CampStrike.Heavy);
            case "kick": return Przycisk(CampStrike.Kick);
            case "kick2": return Przycisk(CampStrike.HeavyKick);
            case "combo": return Przycisk(CampStrike.Combo);
            case "energy": return Przycisk(CampStrike.Energy);
            case "retreat": return Przycisk(CampStrike.Retreat);
            case "evade": return Przycisk(CampStrike.Evade);
            case "jump": return Przycisk(CampStrike.Jump);
        }
        return false;
    }

    float Predkosc { get; set; }

    public bool Przycisk(CampStrike b)
    {
        if(gracz&&gracz.BlokadaObozu)return false;
        if((b==CampStrike.Punch||b==CampStrike.Heavy||b==CampStrike.Kick||b==CampStrike.HeavyKick||b==CampStrike.Combo)&&
            BraxObozPrzyciski.PrzedWorkiem(()=>Przycisk(b)))return true;
        string id=null;
        switch(b)
        {
            case CampStrike.Punch:id="LIGHT_PUNCH";break;
            case CampStrike.Heavy:id="HEAVY_PUNCH";break;
            case CampStrike.Kick:id="LIGHT_KICK";break;
            case CampStrike.HeavyKick:id="HEAVY_KICK";break;
            case CampStrike.Combo:id="COMBO";break;
            case CampStrike.Energy:id="ENERGY_SPECIAL";break;
            case CampStrike.Retreat:id="BACKFLIP";break;
            case CampStrike.Evade:id="LEAN";break;
            case CampStrike.Jump:id="JUMP";break;
        }
        return Przyjmij(id);
    }

    bool Przyjmij(string id)
    {
        if(!Gotowy||Przejete||BezPrzesuniecia||(gracz&&gracz.Paused)||!Has(id))return false;
        if(zablokowany)
        {
            if(bufor==null&&Klip(akcja).length-campActionTime<=.18f){bufor=id;return true;}
            return false;
        }
        Zacznij(id,true);return true;
    }

    /// <summary>Ruch Areny po nazwie (trening na łapach: LIGHT_PUNCH, HEAVY_PUNCH, LEAN, DOUBLE_PUNCH…).</summary>
    public bool Zagraj(string id)
    {
        if (!Gotowy || WRingu || NaLinie || !Has(id) || zablokowany) return false;
        Zacznij(id, true); return true;
    }

    // TRENING NA TARCZACH (BraxObozTarcze, 1.12 noc): cios z wołania trenera startuje od razu (także w trakcie
    // poprzedniego, gdy ten minął już klatkę powrotu), klatka zegara Areny mówi, kiedy pięść / stopa jest w tarczy.
    public int Klatka => campPadStrike != null ? Mathf.Min(campPadStrike.klatkaKonca, Mathf.FloorToInt(campPadTime / Mathf.Max(.001f,campPadStrike.czasKonca) * campPadStrike.klatkaKonca + .001f)) : zablokowany ? Mathf.FloorToInt(campActionTime*60f+.001f) : -1;
    public bool CiosWToku => zablokowany || campPadStrike != null;
    /// <summary>Sekunda klipu, za którą poza bieżącego ciosu już nie wychodzi (−1 = bez granicy). Zerowana przy każdej nowej akcji.</summary>
    public double GranicaPozy = -1;
    // Independent camp pad playback: original clip and camp-calibrated end time.
    // The sample and actual strike share the same fixed 3D transform.
    public bool ProbkaTarcz(BraxObozTarczeDane.Cios c,int frame)
    {
        if (!Gotowy || c == null || !rawFacing.TryGetValue(PadBasis,out var facing)) return false;
        var clip=postac.FindAction(c.akcja);
        if (clip==null || !clip.clip || c.klatkaKonca<=0) return false;
        SampleCampClip(clip.clip,c.czasKonca*Mathf.Clamp01((float)frame/c.klatkaKonca));
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=facing;
        poza.transform.localScale=rawScale;
        return true;
    }

    public bool ZagrajTarcze(BraxObozTarczeDane.Cios c)
    {
        if (!Gotowy || WRingu || NaLinie || campPadStrike!=null || c==null) return false;
        if (!ProbkaTarcz(c,0)) return false;
        Walcz();rawAction=null; campPadStrike=c; campPadTime=0f;
        akcja=c.akcja; zablokowany=true;
        return true;
    }

    void GrajCiosTarcz(float dt)
    {
        var c=campPadStrike;
        var clip=postac.FindAction(c.akcja);
        campPadTime=Mathf.Min(c.czasKonca,campPadTime+Mathf.Max(0f,dt));
        SampleCampClip(clip.clip,campPadTime);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=rawFacing[PadBasis];
        poza.transform.localScale=rawScale;
    }

    // Playback of an original LEAN sub-range. No mirrored skeleton or synthetic dodge.
    public bool ZagrajUnikGruszki(int side,int first,int last)
    {
        if(!Gotowy||WRingu||NaLinie||NaBiezni||zablokowany||!BezPrzesuniecia)return false;
        string id=MaOsobneUniki ? (side<0 ? UnikLewy : UnikPrawy) : "LEAN";
        if(!Has(id))return false;
        float start=first/60f,end=last/60f;
        var clip=Klip(id);
        if(first<0||last<=first||end>clip.length+.017f)return false;
        Zacznij(id,true);
        campActionTime=start;campBagSegmentEnd=Mathf.Min(end,clip.length);
        return campBagSegmentEnd>campActionTime;
    }
    public bool ZagrajTeraz(string id)
    {
        if (!Gotowy || WRingu || NaLinie || !Has(id)) return false;
        bufor = null; Zacznij(id, true); return true;
    }
    /// <summary>Koniec ciosu z płynnym przejściem do postawy.</summary>
    public void DoGardy()
    {
        if(!Gotowy||WRingu||NaLinie)return;
        bufor=null;zablokowany=false;campPadStrike=null;rawAction=null;campBagSegmentEnd=-1f;
        if(BezPrzesuniecia&&!BraxMinigra.TarczeTrwaja)PozaRecznie("IDLE",0);
        else PlayRawLocomotion(0f,0f);
    }
    public void WrocDoSwobodnegoRuchu()
    {
        if(!Gotowy||WRingu||NaLinie)return;
        bufor=null;zablokowany=false;campPadStrike=null;Garda=false;campBagSegmentEnd=-1f;
        filteredSpeed=0f;Predkosc=0f;akcja=null;rawAction=null;PlayRawLocomotion(0f,0f);
    }
    // Call once on entering a peaceful group activity. New hits after this
    // reset still activate the ordinary reaction and the eight-second guard.
    public void PrzywrocSpoczynek()
    {
        guardLeft=0f;Garda=false;bufor=null;zablokowany=false;
        campPadStrike=null;campBagSegmentEnd=-1f;GranicaPozy=-1;
        filteredSpeed=0f;Predkosc=0f;akcja=null;rawAction=null;
        if(Gotowy && !Przejete)PlayRawLocomotion(0f,0f);
    }
    public bool OtrzymajCios(bool wGlowe=true)=>Reakcja(wGlowe?"HitToHead":"HitToBody");
    public void PozaRecznie(string id,double seconds)
    {
        if(!Gotowy||!Has(id))return;
        SampleCampClip(Klip(id),(float)seconds);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=rawFacing[PadBasis];
        poza.transform.localScale=rawScale;
    }
    public bool ProbkaGruszki(string id,int frame)
    {
        if(!Gotowy||!Has(id))return false;
        PozaRecznie(id,frame/60.0);return true;
    }
    // Derive a strike window from actual hand movement in the original clip,
    // not from screen-space hit rectangles or Arena damage rules.
    public bool ZmierzCios(string id,out string hand,out int start,out int end)
    {
        hand="";start=end=0;
        if(!Gotowy||!Has(id))return false;
        Transform left=null,right=null;
        foreach(var bone in poza.GetComponentsInChildren<Transform>(true))
        {
            if(bone.name=="mixamorigLeftHandMiddle1")left=bone;
            if(bone.name=="mixamorigRightHandMiddle1")right=bone;
        }
        if(!left||!right)return false;
        var clip=postac.FindAction(id).clip;
        int count=Mathf.Max(2,Mathf.CeilToInt(clip.length*60f));
        PozaRecznie(id,0);
        Vector3 l0=ramka.InverseTransformPoint(left.position),r0=ramka.InverseTransformPoint(right.position);
        Vector3 forward=ramka.InverseTransformDirection(gracz.transform.forward).normalized;
        float best=0f;int peak=0;bool lewy=false;
        for(int i=1;i<=count;i++)
        {
            PozaRecznie(id,i/60.0);
            float l=Vector3.Dot(ramka.InverseTransformPoint(left.position)-l0,forward);
            float r=Vector3.Dot(ramka.InverseTransformPoint(right.position)-r0,forward);
            if(l>best){best=l;peak=i;lewy=true;}
            if(r>best){best=r;peak=i;lewy=false;}
        }
        PozaRecznie("IDLE",0);
        if(best<.12f)return false;
        hand=lewy?"LeftHand":"RightHand";
        start=Mathf.Max(1,peak-5);end=Mathf.Min(count,peak+5);return true;
    }

    public bool Reakcja(string name)
    {
        if (!Gotowy || WRingu || ProwadzonyPrzezLige) return false;
        string id = name == "HitToBody" ? "HIT_R1_BODY" : "HIT_R1_HEAD";
        if (!Has(id)) id = Has("HIT_BODY") ? "HIT_BODY" : null;
        if (id == null) return false;
        Walcz(); bufor=null; Zacznij(id, true); return true;
    }

    static bool Strike(string id) => id.Contains("PUNCH") || id.Contains("KICK") ||
        id=="TEEP" || id=="HOOK" || id=="UPPERCUT" || id=="COMBO" || id=="ENERGY_SPECIAL";

    // Camp action timer uses seconds of the original 3D clip.
    void Zacznij(string id,bool locked)
    {
        if(!Has(id))return;
        CaptureCampPose();rawAction=null;campPadStrike=null;
        akcja=id;zablokowany=locked;campActionTime=0f;campContactSent=false;GranicaPozy=-1;campBagSegmentEnd=-1f;
        if(Strike(id) || id.StartsWith("HIT_",StringComparison.Ordinal))Walcz();
        if(contactTimes.TryGetValue(id,out campContactTime))return;
        campContactTime=Klip(id).length*.5f;
        if(id.Contains("PUNCH")||id=="HOOK"||id=="UPPERCUT")
        {
            if(ZmierzCios(id,out _,out int first,out int last))campContactTime=(first+last)/120f;
        }
        contactTimes[id]=campContactTime;
    }
    public void Ruch(float predkosc,bool naZiemi,float dt)
    {
        if(!Gotowy||WRingu||NaLinie||ProwadzonyPrzezLige)return;
        if(!zablokowany && campPadStrike==null)
        {
            guardLeft=Mathf.Max(0f,guardLeft-dt);
        }
        Predkosc=predkosc/K;
        if(campPadStrike!=null){GrajCiosTarcz(dt);return;}
        if(zablokowany)
        {
            var clip=Klip(akcja);
            if(!clip){zablokowany=false;return;}
            float before=campActionTime;
            float end=campBagSegmentEnd>=0f?campBagSegmentEnd:clip.length;
            campActionTime=Mathf.Min(end,campActionTime+Mathf.Max(0f,dt));
            PozaRecznie(akcja,GranicaPozy>=0?Math.Min(campActionTime,GranicaPozy):campActionTime);
            BlendCampPose(dt);
            bool kick=akcja.Contains("KICK")||akcja=="TEEP";
            bool attack=Strike(akcja);
            if(attack&&!campContactSent&&before<=campContactTime&&campActionTime>=campContactTime)
            {
                Walcz();campContactSent=true;Ciosy++;
                if(gracz&&!BezPrzesuniecia)BraxGymPlayer.ZglosCios(gracz.transform.position,gracz.transform.forward,kick);
            }
            if(campActionTime>=end)
            {
                string next=bufor;bufor=null;zablokowany=false;campBagSegmentEnd=-1f;
                if(Has(next)){Zacznij(next,true);return;}
                rawAction=null;
            }
            return;
        }
        if(BezPrzesuniecia&&!BraxMinigra.TarczeTrwaja)
        {
            // Calibrated station pose is independent of combat and free movement.
            if(Has("IDLE"))PozaRecznie("IDLE",0);
            return;
        }
        if(Garda)Walcz();
        if(naZiemi&&Predkosc>(rawWalkSpeed+rawRunSpeed)*.5f)BraxObozPlan.Bieg(Predkosc*dt);
        PlayRawLocomotion(Predkosc, dt);
    }

    // Walka w ringu oddaje postać — zegar obozu startuje od spokojnej postawy.
    public void PoWalce()
    {
        guardLeft=0f;filteredSpeed=0f;WRingu = false; bufor = null; zablokowany = false; Garda = false;
        if (!Gotowy) return;
        if (poza.transform.parent != ramka) { poza.transform.SetParent(ramka, false); }
        WrocDoSwobodnegoRuchu();
    }

    void LateUpdate()
    {
        if(ProwadzonyPrzezLige)return;
        if(gracz&&gracz.BlokadaObozu){Garda=false;return;}
        if (NaStanowisku) return;
        if (!Gotowy || WRingu || NaLinie || NaBiezni || BezPrzesuniecia || !Application.isEditor && Application.isMobilePlatform) return;
        Garda = Input.GetKey(KeyCode.LeftControl) || BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Garda);
        if (Input.GetKeyDown(KeyCode.J)) Przycisk(CampStrike.Punch);
        if (Input.GetKeyDown(KeyCode.K)) Przycisk(CampStrike.Heavy);
        if (Input.GetKeyDown(KeyCode.U)) Przycisk(CampStrike.Kick);
        if (Input.GetKeyDown(KeyCode.I)) Przycisk(CampStrike.HeavyKick);
        if (Input.GetKeyDown(KeyCode.L)) Przycisk(CampStrike.Evade);
        if (Input.GetKeyDown(KeyCode.O)) Przycisk(CampStrike.Combo);
        if (Input.GetKeyDown(KeyCode.P)) Przycisk(CampStrike.Energy);
        if (Input.GetKeyDown(KeyCode.B)) Przycisk(CampStrike.Retreat);
    }
}
