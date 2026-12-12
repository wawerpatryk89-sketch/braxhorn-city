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
    public Vector3 KierunekKameryWalki=>Aktywna?FightDepth:Vector3.forward;
    public float DystansSedziego(Vector3 p)=>!Aktywna?float.PositiveInfinity:Mathf.Min(Vector3.ProjectOnPlane(p-aktor[0].position,Vector3.up).magnitude,Vector3.ProjectOnPlane(p-aktor[1].position,Vector3.up).magnitude);

    enum CampTraining { Move, Repeat, Counter, Bag, Block, Spar }
    sealed class RingFighter
    {
        public float Hp=100f, Time, AiDelay;
        public float GuardLeft=BraxObozCyklKroku.GuardSeconds, RecoveryEnd, ContactTime;
        public bool Recovering;
        public readonly BraxObozSeria Chain = new BraxObozSeria();
        public string Clip="", BufferedStrike;
        public float StepRemaining;
        public bool Attack, Guard, Low, Evade, Hit, Reaction, Retreating;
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
    Vector3 fightAxis;
    const float BodyRadius=.30f, BodyGap=.87f, WalkRate=1.55f;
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
    readonly float[] neutralSoleOffset=new float[2];
    readonly Vector3[] neutralCore=new Vector3[2];
    readonly string[] idleClip=new string[2];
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
    int tryb = 5, cios;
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
        fightAxis=ramka.right;
        ResetRound();
    }
    static readonly string[] openingClips = { "LIGHT_PUNCH", "HEAVY_PUNCH", "LIGHT_KICK", "HEAVY_KICK", "HOOK", "UPPERCUT", "TEEP" };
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
    static readonly string[] NazwyCiosow={"PROSTY","MOCNY","NISKI KOP","HAK","WYSOKI KOP"};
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
    static Vector2 Stick()
    {
        Vector2 d=BraxObozPrzyciski.Kierunek;
        if(!Application.isMobilePlatform)
        {
            d.x+=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            d.y+=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        }
        return Vector2.ClampMagnitude(d,1f);
    }
    public void Nacisniety(int b)
    {
        if(!Aktywna || gracz.Paused || countdown>0f || roundBreak>0f || wynik.Length>0)return;
        var f=fighters[0];
        Vector2 d=Stick();
        if(b==BraxObozPrzyciski.Garda)
        {
            if(d.y>.55f)Evade(0);
            else if(d.x<-.55f && d.y>-.45f)Retreat(0);
            return;
        }
        if(b!=BraxObozPrzyciski.P1 && b!=BraxObozPrzyciski.K1)return;
        bool kick=b==BraxObozPrzyciski.K1;
        string id=f.Chain.Select(kick,d.x,d.y);
        if(!HasClip(0,id))id=kick?"LIGHT_KICK":"LIGHT_PUNCH";
        if(!Busy(f))Attack(0,id);
        else if(f.Attack && f.BufferedStrike==null && BraxObozSeria.CanQueue(EndTime(0)-f.Time,f.PoseRate))
            f.BufferedStrike=id;
    }
    bool Busy(RingFighter f)=>f.Attack||f.Evade||f.Reaction;

    bool PrepareFighter(int i)
    {
        poseFacing[i].Clear();poseGround[i].Clear();strikes[i].Clear();
        for(int k=0;k<strikeBones.Length;k++)strikePoints[i][k]=Bone(i,strikeBones[k]);
        for(int k=0;k<targetBones.Length;k++)targetPoints[i][k]=Bone(i,targetBones[k]);
        foreach(var point in strikePoints[i])if(!point)return false;
        foreach(var point in targetPoints[i])if(!point)return false;
        idleClip[i]=BraxObozCyklKroku.Guard;
        if(!HasClip(i,idleClip[i]) || !HasClip(i,BraxObozCyklKroku.Rest) ||
            !HasClip(i,"CAMP_FORWARD") || !HasClip(i,"CAMP_BACK"))return false;
        if(string.IsNullOrEmpty(idleClip[i])||!Bone(i,"LeftArm")||!Bone(i,"RightArm")||!Bone(i,"LeftFoot")||!Bone(i,"RightFoot"))return false;
        // Measure the actual mesh sole offset in the original idle, once per fight.
        // Boxers stand obliquely. Derive the common fight axis from the walk,
        // so a raised shoulder cannot turn a fighter away from the opponent.
        if(!CalibrateClip(i,BraxObozCyklKroku.Walk,true) ||
           !CalibrateClip(i,BraxObozCyklKroku.Rest,true))return false;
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
        poseGround[i][BraxObozCyklKroku.Rest]=-min+.005f;
        foreach(string id in new[]{idleClip[i],"CAMP_FORWARD","CAMP_BACK"})
        {
            poseFacing[i][id]=poseFacing[i][BraxObozCyklKroku.Walk];
            poseGround[i][id]=poseGround[i][BraxObozCyklKroku.Rest];
        }
        neutralCore[i]=aktor[i].InverseTransformPoint(Bone(i,"Hips").position);
        Debug.Log("BRAX_CAMP_FIGHT anatomical calibration "+i+" sole="+neutralSoleOffset[i]);
        return true;
    }
    float AnkleHeight(int i)
        =>Mathf.Min(aktor[i].InverseTransformPoint(Bone(i,"LeftFoot").position).y,aktor[i].InverseTransformPoint(Bone(i,"RightFoot").position).y);
    bool IsGait(string id)=>id=="CAMP_FORWARD" || id=="CAMP_BACK";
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
        float duration=neutral?clip.length:Mathf.Min(.12f,clip.length*.10f);
        Transform right=Bone(i,"RightArm"),left=Bone(i,"LeftArm");
        for(int k=0;k<n;k++)
        {
            RawSample(i,clip,duration*k/n,Quaternion.identity,0f);
            Vector3 side=aktor[i].InverseTransformPoint(right.position)-aktor[i].InverseTransformPoint(left.position);
            side.y=0f;
            if(side.sqrMagnitude>.0001f)sum+=Vector3.Cross(side.normalized,Vector3.up);
        }
        if(sum.magnitude<n*.45f)return false;
        Quaternion facing=Quaternion.AngleAxis(Vector3.SignedAngle(sum,Vector3.forward,Vector3.up),Vector3.up);
        // Baked gait and stance share a common floor. One-shot clips retain
        // their authored vertical motion, including airborne frames.
        poseFacing[i][id]=facing;
        poseGround[i][id]=neutral?0f:poseGround[i][idleClip[i]];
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
        f.BufferedStrike=null;f.StepRemaining=0f;f.Recovering=false;f.Evade=false;
        f.Clip=id;f.Time=0f;f.Attack=attack;f.Hit=false;f.PreviousValid=false;
        f.Reaction=false;f.Retreating=false;f.PoseRate=1f;f.BlendTime=0f;f.Contacts=0;f.LastContact=-10f;
        for(int k=0;k<4;k++){f.Armed[k]=true;f.ContactNow[k]=false;}
        Sample(i);
    }
    void Attack(int i,string id)
    {
        var f=fighters[i];
        if(Busy(f)||f.Hp<=0f||!HasClip(i,id))return;
        f.Guard=false;Face(i);SetPose(i,id,true);
        if (!f.Attack || f.Clip != id) return;
        f.GuardLeft=BraxObozCyklKroku.GuardSeconds;
        f.Chain.Started(id);
        var profile = strikes[i][id];
        bool kick = id.Contains("KICK") || id=="TEEP";
        float startup = kick ? .23f : id == "HEAVY_PUNCH" ? .19f : .14f;
        f.Time = Mathf.Max(0f, profile.firstActive - startup);
        f.PoseRate = kick ? 1.16f : 1.22f;
        float reach = Mathf.Max(profile.reach);
        float distance = Vector3.Distance(aktor[i].position, aktor[1-i].position) / K;
        f.StepRemaining = Mathf.Clamp(distance - reach - .10f, 0f, kick ? .16f : .22f);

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
        SetPose(i,"CAMP_BACK",false);
        f.Evade=f.Retreating=f.Clip=="CAMP_BACK";
        f.PoseRate=2.1f;
        f.Guard=false;
    }
    void Face(int i)
    {
        // The local X axis of the actual ring never rotates during a round.
        aktor[i].localRotation=Quaternion.Euler(0f,i==0?90f:-90f,0f);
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
        next.z=0f;
        float opponent=aktor[1-i].localPosition.x;
        next.x=BraxObozSeria.StopAtOpponent(i,next.x,opponent,BodyGap);
        next.y=0f;delta=ramka.TransformPoint(next)-p;delta.y=0f;
        float length=delta.magnitude;if(length<1e-6f)return;
        Vector3 low=p+Vector3.up*(radius+.08f*K),high=p+Vector3.up*(1.55f*K-radius);
        int n=Physics.CapsuleCastNonAlloc(low,high,radius,delta.normalized,ringHits,length,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(n==ringHits.Length)return;
        float permitted=length;
        for(int k=0;k<n;k++)if(RingObstacle(ringHits[k].collider))
            permitted=Mathf.Min(permitted,Mathf.Max(0f,ringHits[k].distance-.015f*K));
        Vector3 q=p+delta.normalized*permitted;
        // The clamped one-dimensional interval cannot cross the opponent,
        // even on a low-frame-rate step or a knockback against the ropes.
        Vector3 shift=q-p;
        if(shift.sqrMagnitude<1e-10f)return;
        // Sweep cannot detect an initial overlap; reject an overlapping
        // destination unless it reduces the existing penetration.
        int overlaps=Physics.OverlapCapsuleNonAlloc(low+shift,high+shift,radius*.98f,ringOverlap,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore);
        if(overlaps==ringOverlap.Length)return;
        for(int k=0;k<overlaps;k++)if(RingObstacle(ringOverlap[k]))return;
        float x=ramka.InverseTransformPoint(q).x;
        aktor[i].localPosition=new Vector3(x,0f,0f);
    }
    static bool Held(int b,KeyCode key)=>BraxObozPrzyciski.Trzymany(b)||(!Application.isMobilePlatform&&Input.GetKey(key));
    void PlayerInput(float dt)
    {
        var f=fighters[0];
        if(!Application.isMobilePlatform)
        {
            if(Input.GetKeyDown(KeyCode.J))Nacisniety(BraxObozPrzyciski.P1);
            if(Input.GetKeyDown(KeyCode.K))Nacisniety(BraxObozPrzyciski.K1);
            if(Input.GetKeyDown(KeyCode.LeftControl))Nacisniety(BraxObozPrzyciski.Garda);
        }
        if(Busy(f))return;
        Vector2 d=Stick();
        f.Guard=Held(BraxObozPrzyciski.Garda,KeyCode.LeftControl);
        f.Low=f.Guard && d.y<-.45f;
        float x=Mathf.Sign(d.x)*Mathf.InverseLerp(.18f,1f,Mathf.Abs(d.x));
        Vector3 before=aktor[0].position;
        if(!f.Guard)Move(0,fightAxis*(x*WalkRate*K*dt));
        Locomotion(0,aktor[0].position-before,dt);
    }
    string Stance(int i) => fighters[i].GuardLeft>0f ? idleClip[i] : BraxObozCyklKroku.Rest;
    void Locomotion(int i,Vector3 displacement,float dt)
    {
        var f=fighters[i];
        string id=Stance(i);
        if(f.Guard)
        {
            f.GuardLeft=BraxObozCyklKroku.GuardSeconds;
            id=f.Low && HasClip(i,"BLOCK_LOW") ? "BLOCK_LOW" : HasClip(i,"BLOCK") ? "BLOCK" : idleClip[i];
        }
        else if(displacement.sqrMagnitude>1e-8f)
            id=Vector3.Dot(displacement,aktor[i].forward)<0f?"CAMP_BACK":"CAMP_FORWARD";
        if(id!=f.Clip)SetPose(i,id,false);
        float speed=displacement.magnitude/Mathf.Max(.001f,dt)/K;
        f.PoseRate=IsGait(id)?Mathf.Clamp(speed/1.25f,.35f,1.65f):1f;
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
            if(distance>1.06f)d=toward.normalized;
            else if(distance<.93f)d=-toward.normalized;
            if(mode==CampTraining.Move)
                d=distance>1.85f?toward.normalized:distance<1.04f?-toward.normalized:Mathf.Sin(Time.time*1.6f)*toward.normalized;
        }
        Vector3 before=aktor[1].position;
        Move(1,Vector3.ClampMagnitude(d,1f)*WalkRate*K*dt);
        Locomotion(1,aktor[1].position-before,dt);
        distance=Vector3.Distance(aktor[0].position,aktor[1].position)/K;
        if(distance<1.12f && f.AiDelay<=0f && !f.Guard && mode!=CampTraining.Move && mode!=CampTraining.Bag &&
           (mode!=CampTraining.Counter||fighters[0].Attack))
        {
            string id=mode==CampTraining.Repeat||mode==CampTraining.Counter?Drill:Drille[los.Next(Drille.Length)];
            if(!HasClip(1,id))id="LIGHT_PUNCH";
            if(!string.IsNullOrEmpty(id))Attack(1,id);
            f.AiDelay=rodzaj==Rodzaj.Turniej?.24f:.42f;
        }
    }
    // Calibration and actual playback must measure the very same glove or toe.
    void LimitTravel(int i,bool transfer)
    {
        Vector3 hip=aktor[i].InverseTransformPoint(targetPoints[i][2].position);
        Vector3 offset=Vector3.ProjectOnPlane(neutralCore[i]-hip,Vector3.up);
        if(transfer)
        {
            offset.z-=Mathf.Clamp(offset.z,-.16f,.16f);
            offset.x-=Mathf.Clamp(offset.x,-.055f,.055f);
        }
        poza[i].transform.localPosition+=offset;
    }
    void Sample(int i)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);
        if(!clip||clip.length<=0f||!poseFacing[i].TryGetValue(f.Clip,out var facing))return;
        float t=f.Recovering ? f.ContactTime : f.Time;
        RawSample(i,clip,t,facing,poseGround[i][f.Clip]);
        if(IsGait(f.Clip) || f.Attack || f.Reaction || f.Evade || f.Guard)
            LimitTravel(i,f.Attack || f.Reaction || f.Evade);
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
        bool kick=id.Contains("KICK")||id=="TEEP";
        // A side-on boxing stance points the shoulders off-axis. Measure the
        // longest raised limb relative to the hips to find the actual strike
        // direction. Apply one correction per clip, never a per-frame swivel.
        Vector3 extensionAxis=Vector3.zero;
        const int directions=18;
        for(int f=0;f<=directions;f++)
        {
            RawSample(i,clip,clip.length*f/directions,facing,poseGround[i][id]);
            Vector3 hip=aktor[i].InverseTransformPoint(targetPoints[i][2].position);
            for(int k=kick?2:0;k<(kick?4:2);k++)
            {
                Vector3 point=aktor[i].InverseTransformPoint(strikePoints[i][k].position);
                if(kick && point.y<.28f)continue;
                Vector3 horizontal=Vector3.ProjectOnPlane(point-hip,Vector3.up);
                if(horizontal.sqrMagnitude>extensionAxis.sqrMagnitude)extensionAxis=horizontal;
            }
        }
        if(extensionAxis.sqrMagnitude>.12f)
        {
            float yaw=Vector3.SignedAngle(extensionAxis,Vector3.forward,Vector3.up);
            if(Mathf.Abs(yaw)<75f)
                facing=Quaternion.AngleAxis(yaw,Vector3.up)*facing;
        }
        for(int f=0;f<=n;f++)
        {
            RawSample(i,clip,clip.length*f/n,facing,poseGround[i][id]);
            LimitTravel(i,true);
            for(int k=0;k<4;k++)positions[k,f]=aktor[i].InverseTransformPoint(strikePoints[i][k].position);
        }
        bool any=false;
        for(int k=0;k<4;k++)
        {
            if((k>=2)!=kick)continue;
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
        poseFacing[i][id]=facing;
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
        public bool hit,blocked,kick;
        public string region,clip;
    }
    StrikeContact DetectContact(int i)
    {
        var f=fighters[i];var enemy=fighters[1-i];
        if(!f.Attack||enemy.Hp<=0f||!strikes[i].TryGetValue(f.Clip,out var profile))return default;
        if(f.Hit)return default;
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
                result=new StrikeContact{hit=true,kick=k>=2,region=region,clip=f.Clip,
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
        var attacker=fighters[i];
        attacker.GuardLeft=enemy.GuardLeft=BraxObozCyklKroku.GuardSeconds;
        // Stop on the first contact sample, then blend the limb away. During
        // simultaneous hits the other attack may already have been interrupted.
        if(attacker.Attack)
        {
            attacker.ContactTime=attacker.Time;
            attacker.RecoveryEnd=attacker.Time+(contact.kick?.16f:.12f)*attacker.PoseRate;
            attacker.Recovering=true;
            attacker.StepRemaining=0f;
        }
        if(contact.blocked)
        {
            dzwiek.PlayOneShot(blok,.6f);Status("BLOK",.8f);
            if(i==1&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(false,true);
            return;
        }
        string region=contact.region;
        float damage=contact.clip=="HEAVY_KICK"?12f:contact.kick?9f:contact.clip=="HEAVY_PUNCH"?11f:6f;
        enemy.Chain.Reset();enemy.BufferedStrike=null;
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
        if (f.Recovering) return f.RecoveryEnd;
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
        if(f.Retreating&&f.Time<clip.length*.75f)Move(i,-aktor[i].forward*(2.0f*K*dt));
        f.Time+=dt*f.PoseRate;f.BlendTime=Mathf.Min(1f,f.BlendTime+dt/.10f);
        if(!Busy(f))
        {
            f.Chain.Tick(dt);
            if(countdown<=0f && !f.Guard)f.GuardLeft=Mathf.Max(0f,f.GuardLeft-dt);
        }
        if(Busy(f))f.Time=Mathf.Min(f.Recovering?f.RecoveryEnd:clip.length,f.Time);
        else if(f.Guard && (f.Clip=="BLOCK_LOW" || f.Clip=="BLOCK"))
            f.Time=Mathf.Min(f.Time,.5f*clip.length);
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
                f.Attack=false;f.Reaction=false;f.Recovering=false;
                if(next!=null) Attack(i,next);
                if(!Busy(f))SetPose(i,Stance(i),false);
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
        if(countdown>0f){WarmNextStrike();for(int i=0;i<2;i++)AdvancePose(i,dt);countdown-=dt;Status(countdown>0f?Mathf.CeilToInt(countdown).ToString():"WALKA!",.25f);return;}
        PlayerInput(dt);Ai(dt);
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
        foreach(var lina in linyWalki)
        {
            float znak=Vector3.Dot(lina.naZewnatrz,ramka.right);
            Vector3 local=ramka.InverseTransformPoint((lina.a+lina.b)*.5f);
            if(Mathf.Abs(znak)>.8f)graniceLin[znak<0?0:1]=Mathf.Abs(local.x)+(lina.maksUgiecie-lina.promien)/K;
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
        float height=Mathf.Max(2.64f*K,top-ramka.position.y+.36f*K);
        float pole=Mathf.Max(3.8f*K,odstep+2.0f*K);
        // Account for actual outstretched limbs, never inflated renderer bounds.
        float halfWidth=0f,maxDepth=.78f*K;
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
        // Keep a constant camera side and generous frame throughout the exchange.
        Vector3 bok=-FightDepth;
        var poz=cel+bok*d+Vector3.up*(.24f*K);
        if (!kamGotowa) { kamPoz = poz; kamCel = cel; kamGotowa = true; }
        float k = 1f - Mathf.Exp(-dt * 6f);
        kamCel = Vector3.Lerp(kamCel, cel, k);
        float oldDistance=Vector3.Dot(kamPoz-kamCel,bok);
        float distance=Mathf.Lerp(oldDistance,d,k);
        // A fast separation has priority over smoothing at the frame edge.
        float centerLag=Mathf.Abs(Vector3.Dot(srodek-kamCel,fightAxis));
        distance=Mathf.Max(distance,(halfWidth+centerLag)/tanH+maxDepth+.18f*K);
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
        // paski zdrowia
        float pw = sa.width * .34f, ph = s * .03f, top = sa.y + s * .03f;
        var l = new Rect(sa.x + s * .03f, top + s * .045f, pw, ph);
        var p = new Rect(sa.xMax - s * .03f - pw - s * .1f, top + s * .045f, pw, ph);
        if (rys)
        {
            BraxGui.Napis(new Rect(l.x, top, pw, s * .045f), "BRAX", st, BraxGui.Biel);
            BraxGui.Napis(new Rect(p.x, top, pw, s * .045f), "NYXA", stP, BraxGui.Biel);
            Pasek(l, (float)(fighters[0].Hp / 100), new Color(.36f, .82f, .3f), false);
            Pasek(p, (float)(fighters[1].Hp / 100), new Color(.86f, .3f, .3f), true);
            if(countdown>0f || (rodzaj==Rodzaj.Trening && fighters[0].Chain.Active))
            {
                string hint=countdown>1.5f ? "→ + PIĘŚĆ / KOP   ·   MOCNY      ← + PIĘŚĆ   ·   HAK"
                    : countdown>0f ? "← + BLOK   ·   ODSKOK       ↑ + BLOK   ·   UNIK"
                    : "PIĘŚĆ   ›   PIĘŚĆ   ›   KOP";
                float width = Mathf.Min(sa.width*.54f, sa.width-s*.84f);
                var help=new Rect(sa.center.x-width*.5f,sa.yMax-s*.12f,width,s*.065f);
                BraxGui.Pigulka(help,BraxGui.Ciemny);
                BraxGui.Napis(help,hint,BraxGui.Styl(Mathf.RoundToInt(Mathf.Min(s*.024f,help.width/48f)),true,TextAnchor.MiddleCenter),BraxGui.Biel);
            }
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
        if (ciosNyxy && Pigulka(rCios, "NYXA · " + NazwyCiosow[cios%Drille.Length], BraxGui.SzkloMocne, s)) { cios = (cios + 1) % Math.Max(1, Drille.Length); fighters[1].AiDelay=0f; }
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
