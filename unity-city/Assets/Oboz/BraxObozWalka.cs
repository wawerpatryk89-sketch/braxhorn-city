using System;
using Braxhorn.Arena;
using System.Collections.Generic;
using UnityEngine;

// Camp-owned ring simulation: 3D positions, original animation assets, physical contact.
public sealed class BraxObozWalka : MonoBehaviour
{
    public const float K = 1.294f;
    public enum Rodzaj { Trening, Sparing, Turniej }
    static readonly CampTraining[] Tryby = { CampTraining.Move, CampTraining.Repeat, CampTraining.Counter, CampTraining.Bag, CampTraining.Block, CampTraining.Spar };
    static readonly string[] NazwyTrybow = { "RUCH I DYSTANS", "POWTARZANIE CIOSU", "ĆWICZENIE KONTRY", "NIERUCHOMY CEL", "OBRONA", "SPARING LEKKI" };

    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    public BraxObozNyxa nyxa;

    public static bool Trwa { get; private set; }
    /// <summary>Koniec walki z wynikiem: rodzaj, zwycięzca (0 = Brax, 1 = Nyxa, −1 = remis). Słucha tego trener obozu.</summary>
    public static event System.Action<Rodzaj, int> Koniec;
    /// <summary>Start walki (miejsce, rodzaj) — trener wchodzi do ringu jako sędzia (właściciel 2.12.2026).</summary>
    public static event System.Action<BraxObozMiejsceWalki, Rodzaj> Startuje;
    public BraxObozMiejsceWalki MiejsceTeraz => matchActive ? miejsce : null;
    /// <summary>Środek między zawodnikami (świat) — sędzia patrzy na parę.</summary>
    public Vector3 SrodekPary
    {
        get
        {
            if (aktor[0] && aktor[1]) return (aktor[0].position + aktor[1].position) * .5f;
            return miejsce ? miejsce.transform.position : transform.position;
        }
    }
    public bool Aktywna => matchActive;
    public bool WynikNaEkranie => wynik.Length > 0;
    public bool MaChwyty { get; private set; }
    public bool MaCombo { get; private set; }
    public bool MaEnergie { get; private set; }
    public bool MaKrokiBoczne=>Aktywna&&!string.IsNullOrEmpty(SideStep(0,-1f))&&!string.IsNullOrEmpty(SideStep(0,1f));
    public bool MaOdskok=>Aktywna&&!string.IsNullOrEmpty(FirstClip(0,"QUICK_BACK","BACK_STEP","WALK_BACK","ADVENTURE_WALK"));
    public Vector3 KierunekKameryWalki=>Aktywna?FightDepth:Vector3.forward;
    public float DystansSedziego(Vector3 p)=>!Aktywna?float.PositiveInfinity:Mathf.Min(Vector3.ProjectOnPlane(p-aktor[0].position,Vector3.up).magnitude,Vector3.ProjectOnPlane(p-aktor[1].position,Vector3.up).magnitude);

    enum CampTraining { Move, Repeat, Counter, Bag, Block, Spar }
    sealed class RingFighter
    {
        public float Hp=100f, Energy=100f, Time, AiDelay;
        public string Clip="", BufferedStrike;
        public float StepRemaining;
        public bool Attack, Guard, Low, Evade, Hit, Reaction, Reverse, Retreating;
        public float PoseRate=1f, BlendTime=1f, LastContact=-10f;
        public int Contacts;
        public readonly bool[] Armed={true,true,true,true};
        public Vector3[] BlendPositions;
        public Quaternion[] BlendRotations;
        public Vector3 BlendRootPosition;
        public Quaternion BlendRootRotation;
        public float AiGuardTime;
        public bool AiSawAttack;
        public readonly Vector3[] Previous=new Vector3[4];
        public readonly Vector3[] Current=new Vector3[4];
        public readonly bool[] ContactNow=new bool[4];
        public bool PreviousValid;
    }
    readonly RingFighter[] fighters={new RingFighter(),new RingFighter()};
    bool matchActive;
    int round=1, playerWins, opponentWins;
    float remaining=90f, countdown, roundBreak;
    int winner=-1;
    float ringDepth;
    Vector3 fightAxis;
    const float BodyRadius=.30f, BodyGap=.66f, WalkRate=2.15f, RunRate=4.10f;
    readonly Dictionary<string,Quaternion>[] poseFacing={new Dictionary<string,Quaternion>(),new Dictionary<string,Quaternion>()};
    readonly Dictionary<string,float>[] poseGround={new Dictionary<string,float>(),new Dictionary<string,float>()};
    sealed class StrikeProfile
    {
        public bool[,] active;
        public float[] reach;
        public int frames;
        public float length, firstActive, lastActive;
        public bool Active(int limb,float t)
        {
            int k=Mathf.Clamp(Mathf.RoundToInt(t/Mathf.Max(.001f,length)*frames),0,frames);
            return active[limb,k];
        }
    }
    readonly Dictionary<string,StrikeProfile>[] strikes={new Dictionary<string,StrikeProfile>(),new Dictionary<string,StrikeProfile>()};
    static readonly string[] strikeBones={"LeftHandMiddle1","RightHandMiddle1","LeftToeBase","RightToeBase"};
    static readonly string[] targetBones={"Head","Spine2","Hips","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg"};
    readonly Transform[][] strikePoints={new Transform[4],new Transform[4]};
    readonly Transform[][] targetPoints={new Transform[7],new Transform[7]};
    readonly float[] neutralFootHeight=new float[2];
    readonly float[] neutralSoleOffset=new float[2];
    readonly Vector3[] neutralCore=new Vector3[2];
    readonly string[] idleClip=new string[2];
    readonly float[] depthBounds=new float[2];
    readonly RaycastHit[] ringHits=new RaycastHit[48];
    readonly Collider[] ringOverlap=new Collider[48];
    FighterDefinition Definition(int i)=>i==0?brax.postac:nyxa.postac;
    AnimationClip Clip(int i,string id)
    {
        var def=Definition(i);return def&&!string.IsNullOrEmpty(id)?def.FindAction(id)?.clip:null;
    }
    bool HasClip(int i,string id)=>Clip(i,id)!=null;
    string FirstClip(int i,params string[] ids)
    {
        foreach(var id in ids)if(HasClip(i,id))return id;
        return "";
    }
    Rodzaj rodzaj;
    BraxObozMiejsceWalki miejsce;
    Transform ramka;
    readonly Transform[] aktor = new Transform[2];
    readonly FighterPosePlayer[] poza = new FighterPosePlayer[2];
    readonly System.Random los = new System.Random();
    int tryb = 1, cios;
    string status = "", wynik = "";
    float statusDo;
    Vector3 kamPoz, kamCel; bool kamGotowa;
    Camera kameraWalki;
    BraxClaudeKamera helperKamery;
    float poprzedniaNear;
    bool helperBylWlaczony;
    readonly Transform[] glowy = new Transform[2];
    readonly Transform[][] kosciWalki = new Transform[2][];
    BraxLina[] linyWalki=Array.Empty<BraxLina>();
    float[] graniceLin=new float[2];
    AudioSource dzwiek; AudioClip uderzenie, blok;
    // prostokąty górnego paska (IMGUI)
    Rect rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec;

    void Awake()
    {
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.playOnAwake = false; dzwiek.spatialBlend = 0f; dzwiek.volume = .7f;
        uderzenie = Klip("Walka: trafienie", 70f, 55f, 1.5f); blok = Klip("Walka: blok", 140f, 80f, .7f);
    }

    static AudioClip Klip(string nazwa, float ton, float zanik, float szum)
    {
        const int rate = 22050; var d = new float[rate / 5]; var r = new System.Random(nazwa.Length * 31); float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * .25f;
            d[i] = Mathf.Clamp((lp * Mathf.Exp(-t * zanik) * szum + Mathf.Sin(2f * Mathf.PI * (ton - ton * .6f * t) * t) * Mathf.Exp(-t * 18f)) * .75f, -1f, 1f);
        }
        var c = AudioClip.Create(nazwa, d.Length, 1, rate, false); c.SetData(d, 0); return c;
    }

    // ---------------- co i gdzie ----------------
    public Rodzaj RodzajDla(BraxObozMiejsceWalki m)
    {
        if (BraxObozPlan.DzienTurniejowy && !BraxObozPlan.TurniejRozegrany && m && m.turniejowa) return Rodzaj.Turniej;
        if (BraxObozPlan.DzienSparingu && !BraxObozPlan.Zrobione(BraxObozPlan.Zadanie.Sparing)) return Rodzaj.Sparing;
        return Rodzaj.Trening;
    }

    public string Napis(BraxObozMiejsceWalki m)
    {
        if (!m) return "";
        switch (RodzajDla(m))
        {
            case Rodzaj.Turniej: return "TURNIEJ · FINAŁ Z NYXĄ";
            case Rodzaj.Sparing: return "SPARING Z NYXĄ · " + m.nazwa;
            default: return "TRENING Z NYXĄ · " + m.nazwa;
        }
    }

    public bool Rozpocznij(BraxObozMiejsceWalki m, Rodzaj r)
    {
        if (Aktywna || !m || !gracz || !gracz.view || !brax || !nyxa || brax.Przejete || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa) return false;
        if (!brax.Gotowy || !nyxa.Gotowa) { BraxSport.Pokaz("BRAX I NYXA JESZCZE SIĘ WCZYTUJĄ", 2.5f); return true; }
        if (r != Rodzaj.Turniej && !BraxStatystyki.MaEnergie())
        { BraxSport.Pokaz("ZA MAŁO ENERGII NA " + (r == Rodzaj.Sparing ? "SPARING" : "TRENING") + " · ŚPIJ W DOMKU", 3f); return true; }
        if (r == Rodzaj.Turniej && BraxObozPlan.TurniejRozegrany) r = Rodzaj.Trening;
        miejsce = m; rodzaj = r;
        ramka = new GameObject("Walka 2.5D Obozu — " + m.nazwa).transform;
        ramka.SetParent(m.transform, false); ramka.localPosition = Vector3.zero; ramka.localRotation = Quaternion.identity;
        ramka.localScale = Vector3.one * K / Mathf.Max(.001f, m.transform.lossyScale.x);
        for (int i = 0; i < 2; i++) { aktor[i] = new GameObject(i == 0 ? "BRAX" : "NYXA").transform; aktor[i].SetParent(ramka, false); }
        brax.WRingu = true;
        poza[0] = brax.poza; poza[0].transform.SetParent(aktor[0], false);
        poza[0].transform.localPosition = Vector3.zero; poza[0].transform.localRotation = Quaternion.identity; poza[0].transform.localScale = Vector3.one;
        nyxa.Przejmij(aktor[1]); poza[1] = nyxa.poza;
        // A paired throw requires its own calibrated paired contact; do not fake it.
        MaChwyty = false; MaCombo = HasClip(0,"COMBO"); MaEnergie = HasClip(0,"ENERGY_SPECIAL");
        // Gracz (kapsuła, kamera, dźwięk) stoi na środku ringu — świat wokół doczytuje się jak przy chodzeniu.
        gracz.TravelTo(m.transform.position + Vector3.up * .05f, m.transform.eulerAngles.y);
        Trwa = true; matchActive=true; kamGotowa = false; wynik = "";
        PrzejmijKamereWalki();
        if(!PrepareFighter(0)||!PrepareFighter(1))
        {
            Debug.LogError("BRAX_CAMP_FIGHT no valid anatomical calibration");
            Zakoncz();BraxSport.Pokaz("SPARING · BŁĄD USTAWIENIA ZAWODNIKA",3f);return true;
        }
        if (r != Rodzaj.Turniej) BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
        warmupIndex=0;
        NowyMecz();
        Pokaz(); // first visible frame already has both fighters in their correct places
        Debug.Log("BRAXHORN_OBOZ_WALKA_25D start " + r + " · " + m.nazwa);
        Startuje?.Invoke(m, r);
        return true;
    }

    void NowyMecz()
    {
        matchActive=true; wynik=""; round=1; playerWins=opponentWins=0; winner=-1;
        ringDepth=Mathf.Max(.55f,Mathf.Min(miejsce.polowa,miejsce.obszar.y)/K-.35f);
        fightAxis=ramka.right;
        ResetRound();
    }
    static readonly string[] openingClips = { "LIGHT_PUNCH", "HEAVY_PUNCH", "LIGHT_KICK", "HEAVY_KICK", "HOOK", "COMBO", "ENERGY_SPECIAL" };
    int warmupIndex;
    void WarmNextStrike()
    {
        if(warmupIndex >= openingClips.Length * 2) return;
        int i = warmupIndex % 2;
        string id = openingClips[warmupIndex++ / 2];
        if(HasClip(i,id) && CalibrateClip(i,id)) CalibrateStrike(i,id);
        Sample(i);
    }

    void ResetRound()
    {
        remaining=90f;countdown=3f;roundBreak=0f;
        // Both roots must exist at their final spawn before either is faced.
        for(int i=0;i<2;i++)
        {
            fighters[i]=new RingFighter();
            if(i==0 && rodzaj==Rodzaj.Turniej)fighters[i].Hp=Mathf.Clamp(BraxObozPlan.ZdrowieNaTurniej,1f,100f);
            aktor[i].localPosition=new Vector3(i==0?-.85f:.85f,0f,0f);
        }
        fightAxis=ramka.right;kamGotowa=false;
        for(int i=0;i<2;i++)
        {
            Face(i);SetPose(i,idleClip[i],false);
            fighters[i].BlendTime=1f;Sample(i);
        }
        Status("RUNDA "+round,2f);
    }
    static readonly string[] Drille={"LIGHT_PUNCH","HEAVY_PUNCH","LIGHT_KICK","HOOK","HEAVY_KICK"};
    string Drill=>Drille[cios%Drille.Length];

    public void Zakoncz()
    {
        OddajKamereWalki();
        if (!Aktywna) return;
        matchActive = false; Trwa = false; wynik = "";
        if (brax) { brax.poza.transform.SetParent(brax.ramka, false); brax.PoWalce(); }
        if (nyxa) nyxa.Oddaj();
        if (ramka) Destroy(ramka.gameObject);
        ramka = null; aktor[0] = aktor[1] = null; poza[0] = poza[1] = null;
        if (gracz && miejsce)
        {
            // Wyjście przy krawędzi ringu, przodem do środka; kamera wraca za plecy.
            var p = miejsce.transform.position - miejsce.transform.forward * (miejsce.polowa * .6f) + Vector3.up * .05f;
            float yaw = miejsce.transform.eulerAngles.y + 180f;
            if (miejsce.nazwa == "ARENA 2 · HALA")
            {
                // 1.12: ring w hali ma liny z kolizją — po walce zawodnik schodzi na chodnik za schodami (nie zostaje
                // zamknięty w linach), przodem do ringu.
                p = miejsce.transform.position + miejsce.transform.forward * (miejsce.obszar.y + .6f * K);
                if (Physics.Raycast(p + Vector3.up * (.5f * K), Vector3.down, out var podloga, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
                    p = podloga.point;
                p += Vector3.up * .05f;
                yaw = miejsce.transform.eulerAngles.y;
            }
            gracz.TravelTo(p, yaw);
        }
        miejsce = null;
    }

    void OnDisable() { Zakoncz(); }

    // ---------------- wejście (przyciski obozu + klawiatura) ----------------
    public void Nacisniety(int b)
    {
        if(!Aktywna || gracz.Paused || countdown>0f || roundBreak>0f || wynik.Length>0)return;
        string id=null;
        switch(b)
        {
            case BraxObozPrzyciski.P1:id="LIGHT_PUNCH";break;
            case BraxObozPrzyciski.P2:id="HEAVY_PUNCH";break;
            case BraxObozPrzyciski.K1:id="LIGHT_KICK";break;
            case BraxObozPrzyciski.K2:id="HEAVY_KICK";break;
            case BraxObozPrzyciski.Combo:id="COMBO";break;
            case BraxObozPrzyciski.Energia:id="ENERGY_SPECIAL";break;
            case BraxObozPrzyciski.Unik:Evade(0);return;
            case BraxObozPrzyciski.Odskok:Retreat(0);return;
        }
        if (id == null) return;
        var player = fighters[0];
        if (!Busy(player)) Attack(0,id);
        else if (player.Attack && (EndTime(0) - player.Time) / player.PoseRate <= .18f)
            player.BufferedStrike = id;
    }
    public void Puszczony(int b) { }
    bool Busy(RingFighter f)=>f.Attack||f.Evade||f.Reaction;

    bool PrepareFighter(int i)
    {
        poseFacing[i].Clear();poseGround[i].Clear();strikes[i].Clear();
        for(int k=0;k<strikeBones.Length;k++)strikePoints[i][k]=Bone(i,strikeBones[k]);
        for(int k=0;k<targetBones.Length;k++)targetPoints[i][k]=Bone(i,targetBones[k]);
        foreach(var point in strikePoints[i])if(!point)return false;
        foreach(var point in targetPoints[i])if(!point)return false;
        idleClip[i]=FirstClip(i,"PREFIGHT_IDLE","IDLE");
        if(string.IsNullOrEmpty(idleClip[i])||!Bone(i,"LeftArm")||!Bone(i,"RightArm")||!Bone(i,"LeftFoot")||!Bone(i,"RightFoot"))return false;
        // Measure the actual mesh sole offset in the original idle, once per fight.
        if(!CalibrateClip(i,idleClip[i],true))return false;
        float min=float.PositiveInfinity;var mesh=new Mesh();
        foreach(var skin in poza[i].GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh)continue;
            skin.BakeMesh(mesh);
            foreach(var v in mesh.vertices)min=Mathf.Min(min,aktor[i].InverseTransformPoint(skin.transform.TransformPoint(v)).y);
        }
        Destroy(mesh);
        if(float.IsInfinity(min)||float.IsNaN(min))return false;
        neutralSoleOffset[i]=Mathf.Clamp(AnkleHeight(i)-min,0f,.20f);
        poseGround[i][idleClip[i]]=-min+.005f;
        neutralCore[i]=aktor[i].InverseTransformPoint(Bone(i,"Hips").position);
        Debug.Log("BRAX_CAMP_FIGHT anatomical calibration "+i+" sole="+neutralSoleOffset[i]);
        return true;
    }
    float AnkleHeight(int i)
        =>Mathf.Min(aktor[i].InverseTransformPoint(Bone(i,"LeftFoot").position).y,aktor[i].InverseTransformPoint(Bone(i,"RightFoot").position).y);
    bool IsGait(string id)=>id.Contains("WALK")||id.Contains("RUN")||id.Contains("STEP")||id.Contains("STRAFE");
    void RawSample(int i,AnimationClip clip,float t,Quaternion facing,float ground)
    {
        clip.SampleAnimation(poza[i].gameObject,Mathf.Clamp(t,0f,clip.length));
        poza[i].transform.localPosition=Vector3.up*ground;
        poza[i].transform.localRotation=facing;
        poza[i].transform.localScale=Vector3.one;
    }
    bool CalibrateClip(int i,string id,bool neutral=false)
    {
        if(poseFacing[i].ContainsKey(id))return true;
        var clip=Clip(i,id);if(!clip||clip.length<=0f)return false;
        // Take the initial anatomical facing, rather than a hard-coded asset yaw.
        // For locomotion use several samples across the gait. Do not straighten
        // each strike frame: genuine hip and shoulder rotation stays in the clip.
        Vector3 sum=Vector3.zero;const int n=12;
        float duration=(neutral||IsGait(id))?clip.length:Mathf.Min(.12f,clip.length*.10f);
        for(int k=0;k<n;k++)
        {
            RawSample(i,clip,duration*k/n,Quaternion.identity,0f);
            Vector3 side=aktor[i].InverseTransformPoint(Bone(i,"RightArm").position)-aktor[i].InverseTransformPoint(Bone(i,"LeftArm").position);
            side.y=0f;
            if(side.sqrMagnitude>.0001f)sum+=Vector3.Cross(side.normalized,Vector3.up);
        }
        if(sum.magnitude<n*.45f)return false;
        Quaternion facing=Quaternion.AngleAxis(Vector3.SignedAngle(sum,Vector3.forward,Vector3.up),Vector3.up);
        float floor=float.PositiveInfinity;
        for(int k=0;k<=n;k++)
        {
            RawSample(i,clip,clip.length*k/n,facing,0f);
            floor=Mathf.Min(floor,AnkleHeight(i));
        }
        if(neutral)neutralFootHeight[i]=floor;
        poseFacing[i][id]=facing;
        // Idle calibration gives the real sole height; locomotion gets a fixed
        // correction, while attack/reaction root travel is preserved.
        float baseGround=neutral?0f:poseGround[i][idleClip[i]];
        poseGround[i][id]=neutral?0f:IsGait(id)?baseGround+neutralFootHeight[i]-floor:baseGround;
        RawSample(i,clip,0f,facing,poseGround[i][id]);
        return true;
    }
    void SetPose(int i,string id,bool attack)
    {
        if(string.IsNullOrEmpty(id)||!HasClip(i,id))return;
        var f=fighters[i];var bones=kosciWalki[i];
        if(f.BlendPositions==null||f.BlendPositions.Length!=bones.Length)
        {f.BlendPositions=new Vector3[bones.Length];f.BlendRotations=new Quaternion[bones.Length];}
        for(int k=0;k<bones.Length;k++)
        {f.BlendPositions[k]=bones[k].localPosition;f.BlendRotations[k]=bones[k].localRotation;}
        f.BlendRootPosition=poza[i].transform.localPosition;
        f.BlendRootRotation=poza[i].transform.localRotation;
        if(!CalibrateClip(i,id)||(attack&&!CalibrateStrike(i,id)))
        {
            // Calibration sampled the rig; restore the last valid pose.
            Sample(i);Debug.LogWarning("BRAX_CAMP_FIGHT invalid clip alignment "+i+" "+id);return;
        }
        f.BufferedStrike=null;f.StepRemaining=0f;
        f.Clip=id;f.Time=0f;f.Attack=attack;f.Hit=false;f.PreviousValid=false;
        f.Reaction=false;f.Reverse=false;f.Retreating=false;f.PoseRate=1f;f.BlendTime=0f;f.Contacts=0;f.LastContact=-10f;
        for(int k=0;k<4;k++){f.Armed[k]=true;f.ContactNow[k]=false;}
        Sample(i);
    }
    void Attack(int i,string id)
    {
        var f=fighters[i];
        if(Busy(f)||f.Hp<=0f||!HasClip(i,id))return;
        if(id=="ENERGY_SPECIAL"&&f.Energy<25f)return;
        f.Guard=false;Face(i);SetPose(i,id,true);
        if (!f.Attack || f.Clip != id) return;
        var profile = strikes[i][id];
        bool kick = id.Contains("KICK");
        float startup = kick ? .23f : id == "HEAVY_PUNCH" ? .19f : .14f;
        f.Time = Mathf.Max(0f, profile.firstActive - startup);
        f.PoseRate = kick ? 1.16f : 1.22f;
        float reach = Mathf.Max(profile.reach);
        float distance = Vector3.Distance(aktor[i].position, aktor[1-i].position) / K;
        f.StepRemaining = Mathf.Clamp(distance - reach - .10f, 0f, kick ? .16f : .22f);
        if (id == "ENERGY_SPECIAL") f.Energy -= 25f;
    }
    void Evade(int i)
    {
        var f=fighters[i];if(Busy(f)||!HasClip(i,"LEAN"))return;
        f.Guard=false;SetPose(i,"LEAN",false);f.Evade=f.Clip=="LEAN";
        // LEAN is an actual avoidance pose, not an arbitrary teleport.
    }
    void Retreat(int i)
    {
        var f=fighters[i];if(Busy(f))return;
        string id=FirstClip(i,"QUICK_BACK","BACK_STEP","WALK_BACK","ADVENTURE_WALK");
        if(string.IsNullOrEmpty(id))return;
        SetPose(i,id,false);f.Evade=f.Clip==id;f.Reverse=id=="ADVENTURE_WALK";
        f.Retreating=f.Evade;
    }
    void Face(int i)
    {
        Vector3 d=Vector3.ProjectOnPlane(aktor[1-i].position-aktor[i].position,Vector3.up);
        if(d.sqrMagnitude>.0001f)aktor[i].rotation=Quaternion.LookRotation(d,Vector3.up);
    }
    void UpdateFightAxis(float dt)
    {
        Vector3 d=Vector3.ProjectOnPlane(aktor[1].position-aktor[0].position,Vector3.up).normalized;
        if(d.sqrMagnitude<.5f)return;
        if(fightAxis.sqrMagnitude<.5f){fightAxis=ramka.right;}
        // Keep screen left/right stable when crossing sides.
        if(Vector3.Dot(d,fightAxis)<0f)d=-d;
        fightAxis=Vector3.RotateTowards(fightAxis,d,dt*2.6f,0f).normalized;
    }
    Vector3 FightDepth=>Vector3.Cross(fightAxis,Vector3.up).normalized;
    bool RingObstacle(Collider c)
    {
        if(!c||c==gracz.body)return false;
        return !c.transform.IsChildOf(aktor[0])&&!c.transform.IsChildOf(aktor[1]);
    }
    void Move(int i,Vector3 delta)
    {
        Vector3 p=aktor[i].position;delta.y=0f;
        if(delta.sqrMagnitude<1e-10f)return;
        float radius=BodyRadius*K;
        // Axis limits apply to the real ring, not to the moving camera.
        Vector3 next=ramka.InverseTransformPoint(p+delta);
        next.x=Mathf.Clamp(next.x,-graniceLin[0]+BodyRadius,graniceLin[1]-BodyRadius);
        next.z=Mathf.Clamp(next.z,-Mathf.Min(ringDepth,depthBounds[0])+BodyRadius,Mathf.Min(ringDepth,depthBounds[1])-BodyRadius);
        next.y=0f;delta=ramka.TransformPoint(next)-p;delta.y=0f;
        float length=delta.magnitude;if(length<1e-6f)return;
        Vector3 low=p+Vector3.up*(radius+.08f*K),high=p+Vector3.up*(1.55f*K-radius);
        int n=Physics.CapsuleCastNonAlloc(low,high,radius,delta.normalized,ringHits,length,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(n==ringHits.Length)return;
        float permitted=length;
        for(int k=0;k<n;k++)if(RingObstacle(ringHits[k].collider))
            permitted=Mathf.Min(permitted,Mathf.Max(0f,ringHits[k].distance-.015f*K));
        Vector3 q=p+delta.normalized*permitted;
        // Sweep the body centre against the opponent's body circle; no
        // tunnelling through the opponent even at low frame rate.
        Vector3 rel=Vector3.ProjectOnPlane(p-aktor[1-i].position,Vector3.up);
        Vector3 travel=Vector3.ProjectOnPlane(q-p,Vector3.up);
        float minGap=BodyGap*K;
        float aa=travel.sqrMagnitude,bb=2f*Vector3.Dot(rel,travel),cc=rel.sqrMagnitude-minGap*minGap;
        if(aa>1e-10f)
        {
            if(cc<=0f&&bb<0f)return;
            float disc=bb*bb-4f*aa*cc;
            if(cc>0f&&disc>=0f)
            {
                float t=(-bb-Mathf.Sqrt(disc))/(2f*aa);
                if(t>=0f&&t<=1f)q=p+travel*Mathf.Max(0f,t-.001f);
            }
        }
        Vector3 shift=q-p;
        if(shift.sqrMagnitude<1e-10f)return;
        // Sweep cannot detect an initial overlap; reject an overlapping
        // destination unless it reduces the existing penetration.
        int overlaps=Physics.OverlapCapsuleNonAlloc(low+shift,high+shift,radius*.98f,ringOverlap,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(overlaps==ringOverlap.Length)return;
        for(int k=0;k<overlaps;k++)if(RingObstacle(ringOverlap[k]))return;
        aktor[i].position=q;
    }
    static bool Held(int b,KeyCode key)=>BraxObozPrzyciski.Trzymany(b)||(!Application.isMobilePlatform&&Input.GetKey(key));
    string SideStep(int i,float side)=>side<0
        ?FirstClip(i,"SIDESTEP_LEFT","SIDE_STEP_LEFT","WALK_LEFT","STEP_LEFT","STRAFE_LEFT")
        :FirstClip(i,"SIDESTEP_RIGHT","SIDE_STEP_RIGHT","WALK_RIGHT","STEP_RIGHT","STRAFE_RIGHT");
    void PlayerInput(float dt)
    {
        var f=fighters[0];
        if(!Application.isMobilePlatform)
        {
            if(Input.GetKeyDown(KeyCode.J))Nacisniety(BraxObozPrzyciski.P1);
            if(Input.GetKeyDown(KeyCode.K))Nacisniety(BraxObozPrzyciski.P2);
            if(Input.GetKeyDown(KeyCode.U))Nacisniety(BraxObozPrzyciski.K1);
            if(Input.GetKeyDown(KeyCode.I))Nacisniety(BraxObozPrzyciski.K2);
            if(Input.GetKeyDown(KeyCode.L))Nacisniety(BraxObozPrzyciski.Unik);
            if(Input.GetKeyDown(KeyCode.O))Nacisniety(BraxObozPrzyciski.Combo);
            if(Input.GetKeyDown(KeyCode.P))Nacisniety(BraxObozPrzyciski.Energia);
        }
        if(Busy(f))return;
        f.Guard=Held(BraxObozPrzyciski.Garda,KeyCode.LeftControl);
        f.Low=Held(BraxObozPrzyciski.Dol,KeyCode.S);
        float x=(Held(BraxObozPrzyciski.Prawo,KeyCode.D)?1:0)-(Held(BraxObozPrzyciski.Lewo,KeyCode.A)?1:0);
        float z=(Held(BraxObozPrzyciski.BokGora,KeyCode.W)?1:0)-(Held(BraxObozPrzyciski.BokDol,KeyCode.X)?1:0);
        // Screen directions follow the fight plane; the real collision bounds
        // remain fixed to the ring. Side steps require real side-step clips.
        if(Mathf.Abs(z)>.1f&&(!MaKrokiBoczne||string.IsNullOrEmpty(SideStep(0,Vector3.Dot(FightDepth*z,aktor[0].right)))))z=0f;
        Vector3 d=Vector3.ClampMagnitude(fightAxis*x+FightDepth*z,1f);
        bool run=Held(BraxObozPrzyciski.Bieg,KeyCode.LeftShift);
        if(f.Guard)d=Vector3.zero;
        Vector3 before=aktor[0].position;
        if(!f.Guard)Move(0,d*(run?RunRate:WalkRate)*K*dt);
        Locomotion(0,aktor[0].position-before,run,dt);
    }
    void Locomotion(int i,Vector3 displacement,bool run,float dt)
    {
        var f=fighters[i];
        Vector3 d=displacement.normalized;
        float forward=Vector3.Dot(d,aktor[i].forward),side=Vector3.Dot(d,aktor[i].right);
        string id=idleClip[i];bool reverse=false;
        if(f.Guard)id=FirstClip(i,f.Low?"BLOCK_LOW":"BLOCK",idleClip[i]);
        else if(displacement.sqrMagnitude>1e-8f)
        {
            if(Mathf.Abs(side)>Mathf.Abs(forward))id=SideStep(i,side);
            else if(forward<0f)
            {
                id=FirstClip(i,"WALK_BACK","BACK_WALK","WALK_BACKWARD");
                if(string.IsNullOrEmpty(id)){id=FirstClip(i,"ADVENTURE_WALK","WALK_FORWARD");reverse=true;}
            }
            else id=run?FirstClip(i,"ENTRY_RUN","RUN","ADVENTURE_WALK"):FirstClip(i,"ADVENTURE_WALK","WALK_FORWARD");
            if(string.IsNullOrEmpty(id))id=idleClip[i];
        }
        if(id!=f.Clip||f.Reverse!=reverse)SetPose(i,id,false);
        f.Reverse=reverse;
        float speed=displacement.magnitude/Mathf.Max(.001f,dt)/K;
        f.PoseRate=id==idleClip[i]||f.Guard?1f:Mathf.Clamp(speed/(run?2.65f:1.30f),.2f,1.8f);
    }
    void Ai(float dt)
    {
        var f=fighters[1];if(Busy(f))return;
        var mode=rodzaj==Rodzaj.Trening?Tryby[tryb]:CampTraining.Spar;
        Vector3 toward=Vector3.ProjectOnPlane(aktor[0].position-aktor[1].position,Vector3.up);
        float distance=toward.magnitude/K;
        f.AiDelay-=dt;f.AiGuardTime=Mathf.Max(0f,f.AiGuardTime-dt);
        if(mode==CampTraining.Spar&&fighters[0].Attack&&!f.AiSawAttack&&los.NextDouble()<.32)
        {
            f.AiGuardTime=.45f+(float)los.NextDouble()*.35f;
            f.Low=los.NextDouble()<.28;
        }
        f.AiSawAttack=fighters[0].Attack;
        f.Guard=mode==CampTraining.Block||(mode==CampTraining.Spar&&f.AiGuardTime>0f);
        if(!f.Guard)f.Low=false;
        Vector3 d=Vector3.zero;
        if(mode!=CampTraining.Bag && mode!=CampTraining.Block && !f.Guard)
        {
            if(distance>.88f)d=toward.normalized;
            else if(distance<.78f)d=-toward.normalized;
            if(mode==CampTraining.Move)
            {
                Vector3 side=Vector3.Cross(Vector3.up,toward.normalized);
                if(!string.IsNullOrEmpty(SideStep(1,Vector3.Dot(side,aktor[1].right))))d=side;
                else d=distance>1.6f?toward.normalized:distance<.9f?-toward.normalized:Mathf.Sin(Time.time*1.6f)*toward.normalized;
            }
        }
        Vector3 before=aktor[1].position;
        bool closeDistance = distance > 1.65f && mode == CampTraining.Spar;
        Move(1,Vector3.ClampMagnitude(d,1f)*(closeDistance ? RunRate : WalkRate)*K*dt);
        Locomotion(1,aktor[1].position-before,closeDistance,dt);
        distance=Vector3.Distance(aktor[0].position,aktor[1].position)/K;
        if(distance<1.12f && f.AiDelay<=0f && !f.Guard && mode!=CampTraining.Move && mode!=CampTraining.Bag &&
           (mode!=CampTraining.Counter||fighters[0].Attack))
        {
            var options=Array.FindAll(Drille,id=>HasClip(1,id));
            string id=mode==CampTraining.Repeat?Drill:options.Length>0?options[los.Next(options.Length)]:"";
            if(!string.IsNullOrEmpty(id))Attack(1,id);
            f.AiDelay=rodzaj==Rodzaj.Turniej?.24f:.42f;
        }
    }
    void Sample(int i)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);
        if(!clip||clip.length<=0f||!poseFacing[i].TryGetValue(f.Clip,out var facing))return;
        RawSample(i,clip,f.Reverse?clip.length-f.Time:f.Time,facing,poseGround[i][f.Clip]);
        if(IsGait(f.Clip))
        {
            // Locomotion displacement is owned by Move(), not by a clip's
            // animated hips/root travel. Preserve vertical bounce.
            Vector3 hip=aktor[i].InverseTransformPoint(Bone(i,"Hips").position);
            Vector3 offset=Vector3.ProjectOnPlane(neutralCore[i]-hip,Vector3.up);
            poza[i].transform.localPosition+=offset;
        }
        if(f.BlendTime<1f&&f.BlendPositions!=null)
        {
            float w=Mathf.SmoothStep(0f,1f,f.BlendTime);
            poza[i].transform.localPosition=Vector3.Lerp(f.BlendRootPosition,poza[i].transform.localPosition,w);
            poza[i].transform.localRotation=Quaternion.Slerp(f.BlendRootRotation,poza[i].transform.localRotation,w);
            var bones=kosciWalki[i];
            for(int k=0;k<bones.Length;k++)
            {
                bones[k].localPosition=Vector3.Lerp(f.BlendPositions[k],bones[k].localPosition,w);
                bones[k].localRotation=Quaternion.Slerp(f.BlendRotations[k],bones[k].localRotation,w);
            }
        }
    }
    Transform Bone(int i,string suffix)
    {
        if(kosciWalki[i]==null)return null;
        foreach(var bone in kosciWalki[i])if(bone && bone.name=="mixamorig"+suffix)return bone;
        return null;
    }
    bool CalibrateStrike(int i,string id)
    {
        if(strikes[i].ContainsKey(id))return true;
        var clip=Clip(i,id);
        if(!clip||!poseFacing[i].TryGetValue(id,out var facing))return false;
        int n=Mathf.Clamp(Mathf.CeilToInt(clip.length*60f),12,720);
        var p=new StrikeProfile{active=new bool[4,n+1],reach=new float[4],frames=n,length=clip.length,firstActive=clip.length};
        var positions=new Vector3[4,n+1];
        for(int f=0;f<=n;f++)
        {
            RawSample(i,clip,clip.length*f/n,facing,poseGround[i][id]);
            for(int k=0;k<4;k++)positions[k,f]=aktor[i].InverseTransformPoint(strikePoints[i][k].position);
        }
        bool kick=id.Contains("KICK")||id=="TEEP",combo=id=="COMBO"||id=="ENERGY_SPECIAL";
        bool any=false;
        for(int k=0;k<4;k++)
        {
            if(!combo&&(k>=2)!=kick)continue;
            float baseline=positions[k,0].z,max=baseline;
            for(int f=1;f<=n;f++)max=Mathf.Max(max,positions[k,f].z);
            float extension=max-baseline;
            if(extension<.075f)continue;
            p.reach[k]=max;
            for(int f=1;f<n;f++)
            {
                Vector3 v=positions[k,f+1]-positions[k,f-1];
                float z=positions[k,f].z;
                // Detect the real advancing swing rather than a fixed clip
                // percentage. Retraction and guard motion cannot score.
                bool advancing=v.z>=-.003f&&(v.magnitude>.002f||z>max-.025f);
                p.active[k,f]=advancing&&z>=baseline+Mathf.Max(.045f,extension*.32f)&&z>.12f;
                if (p.active[k,f])
                {
                    float t = clip.length*f/n;
                    p.firstActive = Mathf.Min(p.firstActive,t);
                    p.lastActive = Mathf.Max(p.lastActive,t);
                    any = true;
                }
            }
        }
        if(!any)return false;
        strikes[i][id]=p;return true;
    }

    // Closest distance between the swept glove/foot and an anatomical segment.
    static float SegmentDistance(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        Vector3 u=b-a,v=d-c,w=a-c;
        float uu=Vector3.Dot(u,u),vv=Vector3.Dot(v,v),uv=Vector3.Dot(u,v);
        if(vv<1e-8f)return (w+u*Mathf.Clamp01(-Vector3.Dot(u,w)/Mathf.Max(uu,1e-8f))).magnitude;
        float uw=Vector3.Dot(u,w),vw=Vector3.Dot(v,w),den=uu*vv-uv*uv;
        float along=den>1e-8f?Mathf.Clamp01((uv*vw-vv*uw)/den):0f;
        float across=Mathf.Clamp01((uv*along+vw)/vv);
        along=Mathf.Clamp01((uv*across-uw)/Mathf.Max(uu,1e-8f));
        return (w+u*along-v*across).magnitude;
    }
    bool Contact(Vector3 a,Vector3 b,int other,out string region)
    {
        region="";float best=float.PositiveInfinity;
        var points=targetPoints[other];
        for(int k=0;k<points.Length;k++)
        {
            var target=points[k];if(!target)continue;
            // Connect chest to pelvis and each thigh to its knee. A hit between
            // tracked bones has the same physical meaning as a hit at either end.
            int end=k==1?2:k==3?5:k==4?6:k;
            Vector3 from=target.position,to=points[end].position;
            float radius=(k==0?.15f:k>=3?.13f:.21f)*K;
            float distance=SegmentDistance(a,b,from,to);
            if(distance>radius+.055f*K||distance>=best)continue;
            best=distance;region=k==0?"GŁOWA":k>=3?"NOGI":"KORPUS";
        }
        return region.Length>0;
    }
    struct StrikeContact
    {
        public bool hit,blocked,combo,kick;
        public string region,clip;
    }
    StrikeContact DetectContact(int i)
    {
        var f=fighters[i];var enemy=fighters[1-i];
        if(!f.Attack||enemy.Hp<=0f||!strikes[i].TryGetValue(f.Clip,out var profile))return default;
        bool combo=f.Clip=="COMBO"||f.Clip=="ENERGY_SPECIAL";
        if(f.Hit&&!combo)return default;
        for(int k=0;k<4;k++)f.Current[k]=strikePoints[i][k].position;
        StrikeContact result=default;
        if(f.PreviousValid&&f.BlendTime>=.75f)
        {
            Vector3 toward=Vector3.ProjectOnPlane(aktor[1-i].position-aktor[i].position,Vector3.up).normalized;
            for(int k=0;k<4;k++)
            {
                Vector3 motion=f.Current[k]-f.Previous[k];
                bool advancing=Vector3.Dot(motion,toward)>=-.001f*K;
                bool touch=Contact(f.Previous[k],f.Current[k],1-i,out string region);
                if(!profile.Active(k,f.Time))
                {
                    if(!touch)f.Armed[k]=true;
                    f.ContactNow[k]=false;continue;
                }
                if(!touch){f.ContactNow[k]=false;continue;}
                bool eligible=f.Armed[k]&&!f.ContactNow[k]&&advancing&&motion.magnitude>.002f*K&&
                    Vector3.Dot(aktor[i].forward,toward)>.65f&&f.Time-f.LastContact>=.10f;
                if(!eligible||result.hit)continue;
                f.ContactNow[k]=true;
                f.Armed[k]=false;f.LastContact=f.Time;f.Contacts++;f.Hit=true;
                result=new StrikeContact{hit=true,combo=combo,kick=k>=2,region=region,clip=f.Clip,
                    blocked=enemy.Guard&&(enemy.Low?region!="GŁOWA":region!="NOGI")};
            }
        }
        for(int k=0;k<4;k++)f.Previous[k]=f.Current[k];
        f.PreviousValid=true;return result;
    }
    void ApplyContact(int i,StrikeContact contact)
    {
        if(!contact.hit)return;
        var enemy=fighters[1-i];
        if(contact.blocked)
        {
            dzwiek.PlayOneShot(blok,.6f);Status("BLOK",.8f);
            if(i==1&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(false,true);
            return;
        }
        string region=contact.region;
        float damage=contact.combo?7f:contact.kick?10f:contact.clip=="HEAVY_PUNCH"?11f:6f;
        enemy.Hp=Mathf.Max(rodzaj==Rodzaj.Trening?1f:0f,enemy.Hp-damage);
        enemy.Evade=false;enemy.Guard=false;enemy.Attack=false;enemy.Retreating=false;
        string reaction=enemy.Hp<=0f?FirstClip(1-i,"FALL","KO","HIT_HEAVY","HIT_R1_HEAD"):region=="GŁOWA"?FirstClip(1-i,"HIT_R1_HEAD","HIT_HEAD","HIT_HEAVY","HIT_BODY"):FirstClip(1-i,"HIT_R1_BODY","HIT_BODY","HIT_HEAVY","HIT_R1_HEAD");
        if(!string.IsNullOrEmpty(reaction)){SetPose(1-i,reaction,false);enemy.Reaction=enemy.Clip==reaction;}
        dzwiek.PlayOneShot(uderzenie,.75f);Status((i==0?"TRAFIENIE":"NYXA TRAFIA")+" · "+region,1f);
        if(i==0&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(true,false);
    }
    void SeparateTorso()
    {
        // Root circles prevent tunnelling; also check actual animated pelvis
        // and chest so large authored lunges do not interpenetrate bodies.
        Vector3 line=Vector3.ProjectOnPlane(aktor[1].position-aktor[0].position,Vector3.up).normalized;
        if(line.sqrMagnitude<.5f)return;
        float deficit=0f;
        for(int k=1;k<=2;k++)
        {
            Vector3 d=Vector3.ProjectOnPlane(targetPoints[1][k].position-targetPoints[0][k].position,Vector3.up);
            deficit=Mathf.Max(deficit,.39f*K-Vector3.Dot(d,line));
        }
        if(deficit<=.005f*K)return;
        // Correct through the same physical move sweeps, not a teleport.
        Vector3 p=aktor[0].position;
        Move(0,-line*deficit*.5f);
        float moved=Vector3.Dot(p-aktor[0].position,line);
        Move(1,line*Mathf.Max(0f,deficit-moved));
    }
    float EndTime(int i)
    {
        var f = fighters[i];
        if (f.Attack && strikes[i].TryGetValue(f.Clip,out var p))
            return Mathf.Min(p.length,p.lastActive + (f.Clip.Contains("KICK") ? .28f : .20f));
        return Clip(i,f.Clip).length;
    }

    void AdvancePose(int i,float dt)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);if(!clip)return;
        if (f.Attack && f.StepRemaining > 0f && f.Time <= strikes[i][f.Clip].firstActive)
        {
            float step = Mathf.Min(f.StepRemaining, dt * 1.65f);
            Move(i,aktor[i].forward*(step*K));
            f.StepRemaining -= step;
        }
        if(f.Retreating&&f.Time<clip.length*.75f)Move(i,-aktor[i].forward*(1.15f*K*dt));
        f.Time+=dt*f.PoseRate;f.BlendTime=Mathf.Min(1f,f.BlendTime+dt/.10f);f.Energy=Mathf.Min(100f,f.Energy+dt*2f);
        if(Busy(f))f.Time=Mathf.Min(clip.length,f.Time);
        else f.Time%=Mathf.Max(.001f,clip.length);
        Sample(i);
    }
    void FinishPose(int i)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);
        if(!clip||f.Time<EndTime(i)-.001f)return;
        if(Busy(f))
        {
            f.Evade=false;
            string next = f.BufferedStrike;
            if(f.Hp>0f)
            {
                SetPose(i,idleClip[i],false);
                if(next!=null) Attack(i,next);
            }
        }
    }
    void Update()
    {
        if(!Aktywna)return;
        if(!brax||!nyxa||!gracz){Zakoncz();return;}
        if(gracz.Paused||wynik.Length>0)return;
        if(!Application.isMobilePlatform&&Input.GetKeyDown(KeyCode.Escape)){Zakoncz();return;}
        float dt=Mathf.Min(Time.deltaTime,.15f);
        if(roundBreak>0f)
        {
            for(int i=0;i<2;i++)AdvancePose(i,dt);
            roundBreak-=dt;
            if(roundBreak<=0f){if(playerWins>=2||opponentWins>=2||round>=3){winner=playerWins==opponentWins?-1:playerWins>opponentWins?0:1;Wynik();}else{round++;ResetRound();}}
            return;
        }
        if(countdown>0f){WarmNextStrike();countdown-=dt;Status(countdown>0f?Mathf.CeilToInt(countdown).ToString():"WALKA!",.25f);return;}
        for(int i=0;i<2;i++)if(!Busy(fighters[i]))Face(i);
        PlayerInput(dt);Ai(dt);
        for(int i=0;i<2;i++)if(!Busy(fighters[i]))Face(i);
        UpdateFightAxis(dt);
        // Sweep at 120 Hz while striking, even when Android presents only 20–30 frames/s.
        int steps = fighters[0].Attack || fighters[1].Attack ? Mathf.Max(1,Mathf.CeilToInt(dt*120f)) : 1;
        for(int tick=0;tick<steps;tick++)
        {
            for(int i=0;i<2;i++)AdvancePose(i,dt/steps);
            SeparateTorso();
            // Both sweeps are collected from the same simulation instant. A
            // simultaneous counter is not lost because Brax is processed first.
            StrikeContact a=DetectContact(0),b=DetectContact(1);
            ApplyContact(0,a);ApplyContact(1,b);
            for(int i=0;i<2;i++)FinishPose(i);
            if(fighters[0].Hp<=0f || fighters[1].Hp<=0f)break;
        }
        foreach(var lina in linyWalki)if(lina)lina.NaciskZawodnikow(kosciWalki);
        if(rodzaj!=Rodzaj.Trening)
        {
            remaining=Mathf.Max(0f,remaining-dt);
            if(remaining<=0f||fighters[0].Hp<=0f||fighters[1].Hp<=0f)
            {
                if(fighters[0].Hp>fighters[1].Hp)playerWins++;
                else if(fighters[1].Hp>fighters[0].Hp)opponentWins++;
                roundBreak=2f;Status("KONIEC RUNDY",2f);
            }
        }
    }
    void Pokaz(){for(int i=0;i<2;i++)Sample(i);}
    void Wynik()
    {
        bool wygrana = winner == 0, remis = winner < 0;
        string tekst = remis ? "REMIS" : wygrana ? "WYGRYWASZ" : "WYGRYWA NYXA";
        tekst += "  " + playerWins + " : " + opponentWins;
        if (rodzaj == Rodzaj.Sparing)
        {
            if (!remis) tekst += "\n" + BraxStatystyki.Sparing(wygrana);
            BraxObozPlan.Sparing();
        }
        else if (rodzaj == Rodzaj.Turniej) tekst += "\n" + BraxObozPlan.Turniej(wygrana && !remis);
        wynik = tekst;
        if (Koniec != null) Koniec(rodzaj, remis ? -1 : wygrana ? 0 : 1);
        Debug.Log("BRAXHORN_OBOZ_WALKA koniec " + rodzaj + " · " + tekst.Replace('\n', ' '));
    }

    void Status(string s, float sekundy) { status = s; statusDo = Time.unscaledTime + sekundy; }

    // ---------------- kamera ringu ----------------
    void PrzejmijKamereWalki()
    {
        kameraWalki = gracz.view;
        if (!kameraWalki) return;
        poprzedniaNear = kameraWalki.nearClipPlane;
        kameraWalki.orthographic=false; kameraWalki.ResetProjectionMatrix(); kameraWalki.ResetWorldToCameraMatrix();
        helperKamery = kameraWalki.GetComponent<BraxClaudeKamera>();
        helperBylWlaczony = helperKamery && helperKamery.enabled;
        if (helperKamery) helperKamery.enabled = false;
        // Locate only the physical rope sides of this ring, not those of another arena.
        var strony=new System.Collections.Generic.List<BraxLina>();
        foreach(var lina in FindObjectsByType<BraxLina>(FindObjectsSortMode.None))
        {
            if(!lina.oboz)continue;
            Vector3 mid=(lina.a+lina.b)*.5f;mid.y=miejsce.transform.position.y;
            if(Vector3.Distance(mid,miejsce.transform.position)>5.2f*K)continue;
            strony.Add(lina);lina.PrzejmijNaciskWalki(true);
        }
        linyWalki=strony.ToArray();
        graniceLin[0]=graniceLin[1]=miejsce.polowa/K;
        depthBounds[0]=depthBounds[1]=miejsce.obszar.y/K;
        foreach(var lina in linyWalki)
        {
            float znak=Vector3.Dot(lina.naZewnatrz,ramka.right);
            float zSign=Vector3.Dot(lina.naZewnatrz,ramka.forward);
            Vector3 local=ramka.InverseTransformPoint((lina.a+lina.b)*.5f);
            if(Mathf.Abs(znak)>.8f)graniceLin[znak<0?0:1]=Mathf.Abs(local.x)+(lina.maksUgiecie-lina.promien)/K;
            if(Mathf.Abs(zSign)>.8f)depthBounds[zSign<0?0:1]=Mathf.Abs(local.z)+(lina.maksUgiecie-lina.promien)/K;
        }
        for (int i=0;i<2;i++)
        {
            // Arena renderers deliberately have huge culling bounds. Use the
            // actual articulated skeleton, including hands/feet, instead.
            var bones=new System.Collections.Generic.List<Transform>();
            foreach (var bone in poza[i].GetComponentsInChildren<Transform>(true))
            {
                if(bone.name.StartsWith("mixamorig",StringComparison.Ordinal)) bones.Add(bone);
                if(bone.name=="mixamorigHead") glowy[i]=bone;
            }
            kosciWalki[i]=bones.ToArray();
        }
    }

    void OddajKamereWalki()
    {
        foreach(var lina in linyWalki)if(lina)lina.PrzejmijNaciskWalki(false);
        linyWalki=Array.Empty<BraxLina>();
        if (kameraWalki) kameraWalki.nearClipPlane = poprzedniaNear;
        if (helperKamery) helperKamery.enabled = helperBylWlaczony;
        kameraWalki=null; helperKamery=null;
        for (int i=0;i<2;i++) { kosciWalki[i]=null; glowy[i]=null; }
    }

    // Camera-only clipping: keep a safe distance before the closest fighter
    // (including outstretched limbs). The foreground ropes/mesh never collide
    // with, or change, the actual arena or the character controllers.
    internal static float BezpiecznaNear(float minDepth,float scale,float fallback)
        => Mathf.Max(fallback,minDepth-.45f*scale);

    float NajblizszyZawodnik(Camera cam)
    {
        float depth=float.PositiveInfinity;
        for(int i=0;i<2;i++)
        {
            if(kosciWalki[i]==null || kosciWalki[i].Length==0) return float.PositiveInfinity;
            foreach(var bone in kosciWalki[i])
            {
                if(!bone) continue;
                depth=Mathf.Min(depth,Vector3.Dot(bone.position-cam.transform.position,cam.transform.forward));
            }
        }
        return depth;
    }

    void LateUpdate()
    {
        if (!Aktywna || !gracz || !gracz.view || !aktor[0] || !aktor[1] || gracz.Paused) return;
        var cam = gracz.view; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        Vector3 a = aktor[0].position, b = aktor[1].position, srodek = (a + b) * .5f;
        float odstep = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
        // Frame both full bodies with a primarily side-on fighting camera.
        float top = ramka.position.y + 1.95f*K;
        for (int i=0;i<2;i++) if(glowy[i]) top=Mathf.Max(top,glowy[i].position.y+.30f*K);
        float height=Mathf.Max(2.25f*K,top-ramka.position.y+.30f*K);
        float pole=odstep+1.6f*K;
        // Account for actual outstretched limbs, never inflated renderer bounds.
        float halfWidth=0f,maxDepth=0f;
        for(int i=0;i<2;i++)if(kosciWalki[i]!=null)foreach(var bone in kosciWalki[i])
        {
            if(!bone)continue;Vector3 v=bone.position-srodek;
            halfWidth=Mathf.Max(halfWidth,Mathf.Abs(Vector3.Dot(v,fightAxis)));
            maxDepth=Mathf.Max(maxDepth,Mathf.Abs(Vector3.Dot(v,FightDepth)));
        }
        pole=Mathf.Max(pole,2f*(halfWidth+.35f*K));
        float tanV=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        float tanH=tanV*Mathf.Max(.5f,cam.aspect);
        float d=Mathf.Clamp(Mathf.Max(pole*.5f/tanH,height*.5f/tanV)*1.12f+maxDepth,2.45f*K,9f*K);
        var cel=new Vector3(srodek.x,ramka.position.y+height*.48f,srodek.z);
        // Tekken-style side-on camera: perpendicular to the actual fighting
        // axis, not a diagonal free-roam camera. Slight elevation only.
        Vector3 bok=-FightDepth;
        var poz=cel+bok*d+Vector3.up*(.24f*K);
        if (!kamGotowa) { kamPoz = poz; kamCel = cel; kamGotowa = true; }
        float k = 1f - Mathf.Exp(-dt * 6f);
        kamCel = Vector3.Lerp(kamCel, cel, k);
        // Smooth zoom separately; never interpolate through the fighters when
        // the fighting axis turns. Always stay on the side of the current plane.
        float oldDistance=Vector3.ProjectOnPlane(kamPoz-kamCel,Vector3.up).magnitude;
        float distance=d>oldDistance?d:Mathf.Lerp(oldDistance,d,k);
        kamPoz=kamCel+bok*distance+Vector3.up*(.24f*K);
        cam.transform.position = kamPoz; cam.transform.LookAt(kamCel);
        float depth=NajblizszyZawodnik(cam);
        if (!float.IsInfinity(depth) && !float.IsNaN(depth))
            cam.nearClipPlane=BezpiecznaNear(depth,K,Mathf.Max(.15f,poprzedniaNear));
    }

    // ---------------- HUD walki ----------------
    public bool Zajmuje(Vector2 ekran)
    {
        if (!Aktywna) return false;
        foreach (var r in new[] { rWyjdz, rTryb, rCios, rZmien, rDalej, rKoniec }) if (BraxDotyk.W(ekran, r)) return true;
        return false;
    }

    void OnGUI()
    {
        if (!Aktywna || gracz.Paused) return;
        GUI.depth = 1;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        bool rys = Event.current.type == EventType.Repaint;
        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var stP = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleRight);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter);
        // paski zdrowia i energii
        float pw = sa.width * .34f, ph = s * .03f, top = sa.y + s * .03f;
        var l = new Rect(sa.x + s * .03f, top + s * .045f, pw, ph);
        var p = new Rect(sa.xMax - s * .03f - pw - s * .1f, top + s * .045f, pw, ph);
        if (rys)
        {
            BraxGui.Napis(new Rect(l.x, top, pw, s * .045f), "BRAX", st, BraxGui.Biel);
            BraxGui.Napis(new Rect(p.x, top, pw, s * .045f), "NYXA", stP, BraxGui.Biel);
            Pasek(l, (float)(fighters[0].Hp / 100), new Color(.36f, .82f, .3f), false);
            Pasek(p, (float)(fighters[1].Hp / 100), new Color(.86f, .3f, .3f), true);
            Pasek(new Rect(l.x, l.yMax + s * .008f, pw * .7f, ph * .45f), (float)(fighters[0].Energy / 100), new Color(.95f, .8f, .22f), false);
            string srodek = rodzaj == Rodzaj.Trening ? "TRENING" : (rodzaj == Rodzaj.Turniej ? "FINAŁ · " : "SPARING · ") + "RUNDA " + round + " · " + playerWins + ":" + opponentWins + " · " + Mathf.CeilToInt((float)remaining);
            BraxGui.Napis(new Rect(l.xMax, top, p.x - l.xMax, s * .05f), srodek, maly, BraxGui.Biel);
            if (Time.unscaledTime < statusDo)
            {
                var duzy = BraxGui.Styl(Mathf.RoundToInt(s * (status.Length <= 6 ? .09f : .04f)), true, TextAnchor.MiddleCenter);
                BraxGui.Napis(new Rect(sa.x, sa.y + sa.height * .2f, sa.width, s * .12f), status, duzy, BraxGui.Biel);
            }
        }
        // górne przyciski: WYJDŹ, tryb treningu, ćwiczony cios Nyxy, TRENING ↔ SPARING
        float bh = s * .065f, by = l.yMax + s * .05f, x = sa.x + s * .03f;
        rWyjdz = new Rect(x, by, s * .2f, bh); x += rWyjdz.width + s * .015f;
        bool trening = rodzaj == Rodzaj.Trening;
        rTryb = trening ? new Rect(x, by, s * .42f, bh) : Brak; if (trening) x += rTryb.width + s * .015f;
        bool ciosNyxy = trening && (Tryby[tryb] == CampTraining.Repeat || Tryby[tryb] == CampTraining.Counter);
        rCios = ciosNyxy ? new Rect(x, by, s * .36f, bh) : Brak; if (ciosNyxy) x += rCios.width + s * .015f;
        rZmien = rodzaj != Rodzaj.Turniej ? new Rect(x, by, s * .26f, bh) : Brak;
        if (Pigulka(rWyjdz, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        if (trening && Pigulka(rTryb, "TRYB: " + NazwyTrybow[tryb], BraxGui.SzkloMocne, s)) { tryb = (tryb + 1) % Tryby.Length; fighters[1].AiDelay=0f; Status(NazwyTrybow[tryb], 1.5f); }
        if (ciosNyxy && Pigulka(rCios, "CIOS NYXY: " + Drill.Replace('_', ' '), BraxGui.SzkloMocne, s)) { cios = (cios + 1) % Math.Max(1, Drille.Length); fighters[1].AiDelay=0f; }
        if (rodzaj != Rodzaj.Turniej && Pigulka(rZmien, trening ? "SPARING" : "TRENING", BraxGui.AkcentCiemny, s))
        { rodzaj = trening ? Rodzaj.Sparing : Rodzaj.Trening; NowyMecz(); return; }
        // wynik sparingu / turnieju
        if (wynik.Length > 0)
        {
            var panel = new Rect(Screen.width * .5f - s * .46f, Screen.height * .5f - s * .22f, s * .92f, s * .44f);
            if (rys)
            {
                BraxGui.Zaokraglony(panel, s * .03f, BraxGui.Panel);
                BraxGui.Napis(new Rect(panel.x + s * .03f, panel.y + s * .02f, panel.width - s * .06f, s * .22f), wynik,
                    BraxGui.Styl(Mathf.RoundToInt(s * .036f), true, TextAnchor.MiddleCenter, true), BraxGui.Biel);
            }
            rDalej = rodzaj == Rodzaj.Turniej ? Brak : new Rect(panel.x + s * .04f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            rKoniec = new Rect(panel.x + panel.width * .5f + s * .02f, panel.yMax - s * .14f, panel.width * .5f - s * .06f, s * .1f);
            if (rodzaj != Rodzaj.Turniej && Pigulka(rDalej, "JESZCZE RAZ", BraxGui.AkcentCiemny, s))
            {
                if (BraxStatystyki.MaEnergie()) { BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu); NowyMecz(); }
                else Status("ZA MAŁO ENERGII · ŚPIJ W DOMKU", 2.5f);
                return;
            }
            if (Pigulka(rKoniec, "WYJDŹ", BraxGui.Ciemny, s)) { Zakoncz(); return; }
        }
        else rDalej = rKoniec = Brak;
    }

    static readonly Rect Brak = new Rect(-1000, -1000, 0, 0);

    static bool Pigulka(Rect r, string tekst, Color kolor, float s)
    {
        if (Event.current.type == EventType.Repaint)
        {
            BraxGui.Pigulka(r, kolor);
            BraxGui.Napis(r, tekst, BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        }
        return BraxDotyk.Klik(r);
    }

    static void Pasek(Rect r, float v, Color c, bool odPrawej)
    {
        v = Mathf.Clamp01(v);
        BraxGui.Pigulka(r, BraxGui.Ciemny);
        if (v <= .001f) return;
        float w = Mathf.Max(r.height, r.width * v);
        BraxGui.Pigulka(new Rect(odPrawej ? r.xMax - w : r.x, r.y, w, r.height), c);
    }
}
