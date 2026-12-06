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
    public Transform ramka;              // ramka Areny pod graczem: lokalne +X = przód, skala K
    public FighterPosePlayer poza;       // szkielet z prefabu Areny (dziecko ramki)

    public bool Gotowy { get; private set; }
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
    // Walka w ringu (BraxObozWalka) przejmuje postać: zegar obozu stoi, pozę prowadzi mecz Areny.
    public bool WRingu { get; set; }
    // Trzymane przyciski (HUD obozu albo klawiatura).
    public bool Garda, Dol;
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
    const string RawIdle = "PREFIGHT_IDLE", RawWalk = "ADVENTURE_WALK", RawRun = "ENTRY_RUN";
    readonly Dictionary<string, Quaternion> rawFacing = new Dictionary<string, Quaternion>();
    readonly Dictionary<string, float> rawGround = new Dictionary<string, float>();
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
    const float CampBlendSeconds = .12f;

    // Camp's own clip player. No Arena pose sampler, action rules or timeline.
    // The existing Animator graph uses manual time and is evaluated only in the
    // legacy combat paths; free locomotion samples the original clip directly.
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
    public bool Przejete => WRingu || NaLinie || NaBiezni || NaStanowisku;
    public void KrokDoLiny(float predkoscSwiata, float dt)
    {
        if (Gotowy && NaLinie) PlayRawLocomotion(predkoscSwiata / K, dt);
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
        var target = ramka.InverseTransformDirection(gracz.transform.forward);
        target.y = 0f;
        if (target.sqrMagnitude < .01f) return false;
        target.Normalize();
        float idleFloor = 0f;
        foreach (string id in new[]{RawIdle, RawWalk, RawRun})
        {
            var data = postac.FindAction(id);
            if (data == null || !data.clip || data.clip.length < .05f) return false;
            const int count = 48;
            float duration = data.clip.length;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                SampleCampClip(data.clip, duration * i / count);
                poza.transform.localPosition = Vector3.zero;
                poza.transform.localRotation = Quaternion.identity;
                poza.transform.localScale = rawScale;
                Vector3 side = ramka.InverseTransformPoint(barkPrawy.position) - ramka.InverseTransformPoint(barkLewy.position);
                side.y = 0f;
                if (side.sqrMagnitude > .0025f) sum += Vector3.Cross(side.normalized, Vector3.up);
            }
            if (sum.magnitude < count * .5f) return false;
            rawFacing[id] = Quaternion.AngleAxis(Vector3.SignedAngle(sum, target, Vector3.up), Vector3.up);
            var left = new Vector3[count + 1];
            var right = new Vector3[count + 1];
            float lowL = float.PositiveInfinity, lowR = float.PositiveInfinity;
            for (int i = 0; i <= count; i++)
            {
                SampleCampClip(data.clip, duration * i / count);
                poza.transform.localPosition = Vector3.zero;
                poza.transform.localRotation = rawFacing[id];
                poza.transform.localScale = rawScale;
                left[i] = ramka.InverseTransformPoint(leftFoot.position);
                right[i] = ramka.InverseTransformPoint(rightFoot.position);
                lowL = Mathf.Min(lowL, left[i].y);
                lowR = Mathf.Min(lowR, right[i].y);
            }
            // Fixed per-clip floor offset relative to the original idle; never a per-frame Arena anchor.
            float floor = Mathf.Min(lowL, lowR);
            if (id == RawIdle) idleFloor = floor;
            rawGround[id] = idleFloor - floor;
            if (id != RawIdle)
            {
                var speeds = new List<float>();
                int Collect(Vector3[] foot, float low)
                {
                    int accepted = 0;
                    for (int i = 0; i < count; i++)
                    {
                        if (Mathf.Max(foot[i].y, foot[i+1].y) > low + .05f) continue;
                        float speed = -Vector3.Dot(foot[i+1]-foot[i], target) * count / duration;
                        if (speed > .1f && speed < 9f) { speeds.Add(speed); accepted++; }
                    }
                    return accepted;
                }
                int l = Collect(left, lowL), r = Collect(right, lowR);
                if (l >= 2 && r >= 2)
                {
                    speeds.Sort();
                    float measured = speeds[speeds.Count / 2];
                    if (id == RawWalk) rawWalkSpeed = Mathf.Clamp(measured, .65f, 2.2f);
                    else rawRunSpeed = Mathf.Clamp(measured, 2.5f, 5.2f);
                    Debug.Log("BRAX_CAMP_RAW_STRIDE " + id + " measured=" + measured);
                }
                else Debug.LogWarning("BRAX_CAMP_RAW_STRIDE " + id + " insufficient stance samples; nominal speed, device review required");
            }
        }
        return true;
    }


    void PlayRawLocomotion(float metresPerSecond, float dt)
    {
        string id = metresPerSecond < .05f ? RawIdle : metresPerSecond > (rawWalkSpeed + rawRunSpeed) * .5f ? RawRun : RawWalk;
        var data = postac.FindAction(id);
        float natural = id == RawRun ? rawRunSpeed : rawWalkSpeed;
        float rate = id == RawIdle ? 1f : Mathf.Clamp(metresPerSecond / Mathf.Max(.1f, natural), .25f, 2f);
        if (rawAction != id)
        {
            CaptureCampPose();
            // First pose must be visible immediately; no blend from calibration samples.
            if (rawAction == null && czas <= 0) campBlendElapsed = CampBlendSeconds;
            double phase = rawAction == RawWalk || rawAction == RawRun
                ? rawTime / Math.Max(.05, postac.FindAction(rawAction).clip.length) : 0;
            rawTime = id == RawIdle ? 0 : (phase % 1) * data.clip.length;
            rawAction = id;
        }
        rawTime = (rawTime + Math.Max(0f,dt) * rate) % data.clip.length;
        czas += dt;
        akcja = id;
        SampleCampClip(data.clip, (float)rawTime);
        BlendCampPose(dt);
        poza.transform.localPosition = Vector3.up * rawGround[id];
        poza.transform.localRotation = rawFacing[id];
        poza.transform.localScale = rawScale;
    }

    bool Has(string id) => HasClip(id);

    // ---------------- przyciski (te same znaczenia co w Arenie) ----------------
    public bool Polecenie(string key)
    {
        switch (key)
        {
            case "punch": return Przycisk(CampStrike.Punch);
            case "heavy": return Przycisk(CampStrike.Heavy);
            case "kick": return Przycisk(CampStrike.Kick);
            case "kick2": return Przycisk(CampStrike.HeavyKick);
            case "combo": return Przycisk(CampStrike.Combo);
            case "energy": return Przycisk(CampStrike.Energy);
            case "evade": return Przycisk(CampStrike.Evade);
            case "retreat": return Przycisk(CampStrike.Retreat);
            case "jump": return Przycisk(CampStrike.Jump);   // Brax w Arenie nie ma skoku — przycisk nic nie robi
        }
        return false;
    }

    // Do przodu = joystick w stronę, w którą patrzy Brax (jak „kierunek do rywala” w Arenie).
    bool NaPrzod => gracz && gracz.view && Predkosc > .05f;
    float Predkosc { get; set; }

    public bool Przycisk(CampStrike b)
    {
        if(!Gotowy||WRingu||NaBiezni||BezPrzesuniecia||(gracz&&gracz.Paused))return false;
        string id=null;
        switch(b)
        {
            case CampStrike.Punch:id="LIGHT_PUNCH";break;
            case CampStrike.Heavy:id="HEAVY_PUNCH";break;
            case CampStrike.Kick:id="LIGHT_KICK";break;
            case CampStrike.HeavyKick:id="HEAVY_KICK";break;
            case CampStrike.Combo:id="COMBO";break;
            case CampStrike.Energy:id="ENERGY_SPECIAL";break;
            case CampStrike.Evade:id="LEAN";break;
            case CampStrike.Jump:id="JUMP";break;
            case CampStrike.Retreat:
                foreach(var candidate in new[]{"BACKFLIP","BACK_ROLL","QUICK_BACK"})if(Has(candidate)){id=candidate;break;}
                break;
        }
        if(!Has(id))return false;
        if(zablokowany)
        {
            if(bufor==null&&postac.FindAction(akcja).clip.length-campActionTime<=.10f){bufor=id;return true;}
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
        if (!Gotowy || c == null || !rawFacing.TryGetValue(RawIdle,out var facing)) return false;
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
        rawAction=null; campPadStrike=c; campPadTime=0f;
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
        poza.transform.localRotation=rawFacing[RawIdle];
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
    /// <summary>Koniec ciosu przed końcem klipu (powrót do gardy z przejściem Areny).</summary>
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
        bufor=null;zablokowany=false;campPadStrike=null;Garda=Dol=false;campBagSegmentEnd=-1f;
        Predkosc=0f;akcja=null;rawAction=null;PlayRawLocomotion(0f,0f);
    }
    public void PozaRecznie(string id,double seconds)
    {
        if(!Gotowy||!Has(id))return;
        SampleCampClip(Klip(id),(float)seconds);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=rawFacing[RawIdle];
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
        if (!Gotowy || WRingu) return false;
        string id = name == "HitToBody" ? "HIT_R1_BODY" : "HIT_R1_HEAD";
        if (!Has(id)) id = Has("HIT_BODY") ? "HIT_BODY" : null;
        if (id == null) return false;
        Zacznij(id, true); return true;
    }

    // Camp action timer uses seconds of the original 3D clip.
    void Zacznij(string id,bool locked)
    {
        if(!Has(id))return;
        CaptureCampPose();rawAction=null;campPadStrike=null;
        akcja=id;zablokowany=locked;campActionTime=0f;campContactSent=false;GranicaPozy=-1;campBagSegmentEnd=-1f;
        campContactTime=Klip(id).length*.5f;
        if(id.Contains("PUNCH")||id=="HOOK"||id=="UPPERCUT")
        {
            if(ZmierzCios(id,out _,out int first,out int last))campContactTime=(first+last)/120f;
        }
    }
    public void Ruch(float predkosc,bool naZiemi,float dt)
    {
        if(!Gotowy||WRingu||NaLinie)return;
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
            bool attack=kick||akcja.Contains("PUNCH")||akcja=="HOOK"||akcja=="UPPERCUT"||akcja=="COMBO"||akcja=="ENERGY_SPECIAL";
            if(attack&&!campContactSent&&before<=campContactTime&&campActionTime>=campContactTime)
            {
                campContactSent=true;Ciosy++;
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
        if(Garda||(BezPrzesuniecia&&!BraxMinigra.TarczeTrwaja))
        {
            string id=Garda&&Has(Dol?"BLOCK_LOW":"BLOCK")?(Dol?"BLOCK_LOW":"BLOCK"):"IDLE";
            if(Has(id))PozaRecznie(id,0);
            return;
        }
        if(naZiemi&&Predkosc>(rawWalkSpeed+rawRunSpeed)*.5f)BraxObozPlan.Bieg(Predkosc*dt);
        PlayRawLocomotion(Predkosc, dt);
    }
    public Vector3 ZabierzPrzesuniecie()=>Vector3.zero;

    // Walka w ringu oddaje postać — zegar obozu startuje od spokojnej postawy.
    public void PoWalce()
    {
        WRingu = false; bufor = null; zablokowany = false; Garda = Dol = false;
        if (!Gotowy) return;
        if (poza.transform.parent != ramka) { poza.transform.SetParent(ramka, false); }
        WrocDoSwobodnegoRuchu();
    }

    // Klawiatura w edytorze / przeglądarce — te same klawisze co Arena (J K U I L O P, Ctrl = garda, S = dół).
    void LateUpdate()
    {
        if (NaStanowisku) return;
        if (!Gotowy || WRingu || NaLinie || NaBiezni || BezPrzesuniecia || !Application.isEditor && Application.isMobilePlatform) return;
        Garda = Input.GetKey(KeyCode.LeftControl) || BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Garda);
        Dol = Input.GetKey(KeyCode.S) && Garda || BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Dol);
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
