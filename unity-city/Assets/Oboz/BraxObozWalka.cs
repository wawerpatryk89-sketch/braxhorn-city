using System;
using Braxhorn.Arena;
using System.Collections.Generic;
using UnityEngine;

// Camp-owned ring simulation: 3D positions, original animation assets, physical contact.
public sealed class BraxObozWalka : MonoBehaviour
{
    public const float K = 1.294f;
    public enum Rodzaj { Trening, Sparing, Turniej }
    static readonly CampTraining[] Tryby = { CampTraining.Move, CampTraining.Repeat, CampTraining.Counter, CampTraining.Grab, CampTraining.Bag, CampTraining.Block, CampTraining.Spar };
    static readonly string[] NazwyTrybow = { "RUCH I DYSTANS", "POWTARZANIE CIOSU", "ĆWICZENIE KONTRY", "ĆWICZENIE CHWYTÓW", "NIERUCHOMY CEL", "OBRONA", "SPARING LEKKI" };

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

    enum CampTraining { Move, Repeat, Counter, Grab, Bag, Block, Spar }
    sealed class RingFighter
    {
        public float Hp=100f, Energy=100f, Time, AiDelay;
        public string Clip="";
        public bool Attack, Guard, Low, Evade, Hit;
        public Vector3 PreviousHand, PreviousOtherHand, PreviousFoot, PreviousOtherFoot;
        public bool PreviousValid;
    }
    readonly RingFighter[] fighters={new RingFighter(),new RingFighter()};
    bool matchActive;
    int round=1, playerWins, opponentWins;
    float remaining=90f, countdown, roundBreak;
    int winner=-1;
    float ringDepth;
    FighterDefinition Definition(int i)=>i==0?brax.postac:nyxa.postac;
    AnimationClip Clip(int i,string id)=>Definition(i).FindAction(id)?.clip;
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
        if (Aktywna || !m || !gracz || !brax || !nyxa || brax.Przejete || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa) return false;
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
        if (r != Rodzaj.Turniej) BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
        Trwa = true; kamGotowa = false; wynik = "";
        PrzejmijKamereWalki();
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
        ResetRound();
    }
    void ResetRound()
    {
        remaining=90f;countdown=3f;roundBreak=0f;
        for(int i=0;i<2;i++)
        {
            fighters[i]=new RingFighter();
            if(i==0 && rodzaj==Rodzaj.Turniej)fighters[i].Hp=Mathf.Clamp(BraxObozPlan.ZdrowieNaTurniej,1f,100f);
            aktor[i].localPosition=new Vector3(i==0?-.75f:.75f,0f,0f);
            Face(i); SetPose(i,FirstClip(i,"IDLE","PREFIGHT_IDLE"),false);
            Sample(i);
        }
        Status("RUNDA "+round,2f);
    }
    string[] Drille=>new[]{"LIGHT_PUNCH","HEAVY_PUNCH","LIGHT_KICK","HOOK","HEAVY_KICK"};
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
            case BraxObozPrzyciski.Odskok:Evade(0);return;
        }
        if(id!=null)Attack(0,id);
    }
    public void Puszczony(int b) { }
    void SetPose(int i,string id,bool attack)
    {
        if(string.IsNullOrEmpty(id)||!HasClip(i,id))return;
        var f=fighters[i];f.Clip=id;f.Time=0f;f.Attack=attack;f.Hit=false;f.PreviousValid=false;
    }
    void Attack(int i,string id)
    {
        var f=fighters[i];
        if(f.Attack||f.Evade||!HasClip(i,id))return;
        if(id=="ENERGY_SPECIAL"){if(f.Energy<25f)return;f.Energy-=25f;}
        f.Guard=false;Face(i);SetPose(i,id,true);
    }
    void Evade(int i)
    {
        var f=fighters[i];if(f.Attack||f.Evade||!HasClip(i,"LEAN"))return;
        f.Guard=false;SetPose(i,"LEAN",false);f.Evade=true;
        Vector3 side=Vector3.Cross(Vector3.up,aktor[i].forward);
        Move(i,side*.38f);
    }
    void Face(int i)
    {
        Vector3 d=Vector3.ProjectOnPlane(aktor[1-i].position-aktor[i].position,Vector3.up);
        if(d.sqrMagnitude>.0001f)aktor[i].rotation=Quaternion.LookRotation(d,Vector3.up);
    }
    void Move(int i,Vector3 delta)
    {
        // Ring local X/Z in metres, not display pixels. Sweep against the
        // physical ropes and scenery, and keep the two body capsules separated.
        Vector3 p=aktor[i].position;delta.y=0f;
        if(delta.sqrMagnitude<1e-10f)return;
        float radius=.28f*K;
        Vector3 low=p+Vector3.up*(radius+.08f*K),high=p+Vector3.up*(1.55f*K-radius);
        if(Physics.CapsuleCast(low,high,radius,delta.normalized,out var wall,delta.magnitude,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore))
            delta=delta.normalized*Mathf.Max(0f,wall.distance-.015f*K);
        Vector3 next=ramka.InverseTransformPoint(p+delta);
        next.x=Mathf.Clamp(next.x,-graniceLin[0]+.30f,graniceLin[1]-.30f);
        next.z=Mathf.Clamp(next.z,-ringDepth,ringDepth);next.y=0f;
        Vector3 q=ramka.TransformPoint(next);
        Vector3 separation=Vector3.ProjectOnPlane(q-aktor[1-i].position,Vector3.up);
        if(separation.magnitude<.62f*K && separation.magnitude<Vector3.ProjectOnPlane(p-aktor[1-i].position,Vector3.up).magnitude)return;
        aktor[i].position=q;
    }
    static bool Held(int b,KeyCode key)=>BraxObozPrzyciski.Trzymany(b)||(!Application.isMobilePlatform&&Input.GetKey(key));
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
        if(f.Attack||f.Evade||f.Clip.StartsWith("HIT_")||f.Clip=="FALL"||f.Clip=="GETUP")return;
        f.Guard=Held(BraxObozPrzyciski.Garda,KeyCode.LeftControl);
        f.Low=Held(BraxObozPrzyciski.Dol,KeyCode.S);
        float x=(Held(BraxObozPrzyciski.Prawo,KeyCode.D)?1:0)-(Held(BraxObozPrzyciski.Lewo,KeyCode.A)?1:0);
        float z=(Held(BraxObozPrzyciski.BokGora,KeyCode.W)?1:0)-(Held(BraxObozPrzyciski.BokDol,KeyCode.X)?1:0);
        Vector3 d=Vector3.ClampMagnitude(ramka.right*x+ramka.forward*z,1f);
        bool run=Held(BraxObozPrzyciski.Bieg,KeyCode.LeftShift);
        if(!f.Guard)Move(0,d*(run?2.9f:1.55f)*K*dt);
        Locomotion(0,f.Guard?Vector3.zero:d,run);
    }
    void Locomotion(int i,Vector3 direction,bool run)
    {
        var f=fighters[i];
        string id=f.Guard?FirstClip(i,f.Low?"BLOCK_LOW":"BLOCK","IDLE"):
            direction.sqrMagnitude<.01f?FirstClip(i,"IDLE","PREFIGHT_IDLE"):
            Vector3.Dot(direction,aktor[i].forward)<-.35f?FirstClip(i,"WALK_BACK","ADVENTURE_WALK","WALK_FORWARD"):
            run?FirstClip(i,"ENTRY_RUN","RUN","ADVENTURE_WALK"):FirstClip(i,"ADVENTURE_WALK","WALK_FORWARD");
        if(id!=f.Clip)SetPose(i,id,false);
    }
    void Ai(float dt)
    {
        var f=fighters[1];if(f.Attack||f.Evade||f.Clip.StartsWith("HIT_")||f.Clip=="FALL"||f.Clip=="GETUP")return;
        var mode=rodzaj==Rodzaj.Trening?Tryby[tryb]:CampTraining.Spar;
        Vector3 toward=Vector3.ProjectOnPlane(aktor[0].position-aktor[1].position,Vector3.up);
        float distance=toward.magnitude/K;
        f.AiDelay-=dt;
        f.Guard=mode==CampTraining.Block || (mode==CampTraining.Spar && fighters[0].Attack && f.AiDelay<0f && los.NextDouble()<.12);
        Vector3 d=Vector3.zero;
        if(mode!=CampTraining.Bag && mode!=CampTraining.Block && !f.Guard)
        {
            if(distance>1.05f)d=toward.normalized;
            else if(distance<.72f)d=-toward.normalized;
            if(mode==CampTraining.Move)d=Vector3.Cross(Vector3.up,toward.normalized);
            if(mode==CampTraining.Spar && distance<1.6f && f.AiDelay<.2f)d+=Vector3.Cross(Vector3.up,toward.normalized)*.45f;
            Move(1,Vector3.ClampMagnitude(d,1f)*1.25f*K*dt);
        }
        Locomotion(1,d,false);
        if(distance<1.55f && f.AiDelay<=0f && !f.Guard && mode!=CampTraining.Move && mode!=CampTraining.Bag && mode!=CampTraining.Grab &&
           (mode!=CampTraining.Counter||fighters[0].Attack))
        {
            Attack(1,mode==CampTraining.Repeat?Drill:Drille[los.Next(Drille.Length)]);
            f.AiDelay=rodzaj==Rodzaj.Turniej?.7f:1.25f;
        }
    }
    void Sample(int i)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);
        if(!clip||clip.length<=0f)return;
        clip.SampleAnimation(poza[i].gameObject,Mathf.Clamp(f.Time,0f,clip.length));
        poza[i].transform.localPosition=Vector3.zero;
        poza[i].transform.localRotation=Quaternion.Euler(0f,-90f,0f);
        poza[i].transform.localScale=Vector3.one;
    }
    Transform Bone(int i,string suffix)
    {
        if(kosciWalki[i]==null)return null;
        foreach(var bone in kosciWalki[i])if(bone && bone.name=="mixamorig"+suffix)return bone;
        return null;
    }
    bool Contact(Vector3 a,Vector3 b,int other,out string region)
    {
        region="";
        foreach(var name in new[]{"Head","Spine2","Hips","LeftLeg","RightLeg"})
        {
            var target=Bone(other,name);if(!target)continue;
            Vector3 ab=b-a;
            float u=Mathf.Clamp01(Vector3.Dot(target.position-a,ab)/Mathf.Max(1e-8f,ab.sqrMagnitude));
            float radius=(name=="Head"?.16f:name.EndsWith("Leg")?.14f:.23f)*K;
            if(Vector3.Distance(a+ab*u,target.position)<=radius+.065f*K)
            {region=name=="Head"?"GŁOWA":name.EndsWith("Leg")?"NOGI":"KORPUS";return true;}
        }
        return false;
    }
    void ResolveContact(int i)
    {
        var f=fighters[i];var enemy=fighters[1-i];
        if(!f.Attack||f.Hit)return;
        var clip=Clip(i,f.Clip);if(!clip)return;
        var names=new[]{"LeftHandMiddle1","RightHandMiddle1","LeftToeBase","RightToeBase"};
        var previous=new[]{f.PreviousHand,f.PreviousOtherHand,f.PreviousFoot,f.PreviousOtherFoot};
        var current=new Vector3[4];bool touched=false;string region="";
        bool kick=f.Clip.Contains("KICK")||f.Clip=="TEEP";
        bool combo=f.Clip=="COMBO"||f.Clip=="ENERGY_SPECIAL";
        for(int k=0;k<4;k++)
        {
            var bone=Bone(i,names[k]);if(!bone)continue;current[k]=bone.position;
            if(!f.PreviousValid || (!combo && (k>=2)!=kick))continue;
            // Only a moving limb during the active part of an original clip.
            if(f.Time<clip.length*.10f||f.Time>clip.length*.92f||Vector3.Distance(previous[k],current[k])<.006f*K)continue;
            if(Contact(previous[k],current[k],1-i,out region)){touched=true;break;}
        }
        f.PreviousHand=current[0];f.PreviousOtherHand=current[1];f.PreviousFoot=current[2];f.PreviousOtherFoot=current[3];f.PreviousValid=true;
        if(!touched)return;
        f.Hit=true;
        bool blocked=enemy.Guard && (enemy.Low?region!="GŁOWA":region!="NOGI");
        if(blocked)
        {
            dzwiek.PlayOneShot(blok,.6f);Status("BLOK",.8f);
            if(i==1&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(false,true);
            return;
        }
        float damage=combo?16f:kick?10f:f.Clip=="HEAVY_PUNCH"?11f:6f;
        enemy.Hp=Mathf.Max(rodzaj==Rodzaj.Trening?1f:0f,enemy.Hp-damage);
        enemy.Evade=false;
        SetPose(1-i,enemy.Hp<=0f?FirstClip(1-i,"FALL","KO","HIT_HEAVY"):FirstClip(1-i,region=="GŁOWA"?"HIT_HEAD":"HIT_BODY","HIT_HEAVY"),false);
        dzwiek.PlayOneShot(uderzenie,.75f);Status((i==0?"TRAFIENIE":"NYXA TRAFIA")+" · "+region,1f);
        if(i==0&&rodzaj==Rodzaj.Trening)BraxObozPlan.Nyxa(true,false);
    }
    void AdvancePose(int i,float dt)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);if(!clip)return;
        f.Time+=dt;f.Energy=Mathf.Min(100f,f.Energy+dt*2f);
        if(f.Attack||f.Evade||f.Clip.StartsWith("HIT_")||f.Clip=="FALL"||f.Clip=="GETUP")f.Time=Mathf.Min(clip.length,f.Time);
        else f.Time%=Mathf.Max(.001f,clip.length);
        Sample(i);
    }
    void FinishPose(int i)
    {
        var f=fighters[i];var clip=Clip(i,f.Clip);
        if(!clip||f.Time<clip.length-.001f)return;
        if(f.Attack||f.Evade||f.Clip.StartsWith("HIT_")||f.Clip=="FALL"||f.Clip=="GETUP")
        {
            f.Evade=false;
            if(f.Hp>0f)SetPose(i,FirstClip(i,f.Clip=="FALL"?"GETUP":"IDLE","PREFIGHT_IDLE"),false);
        }
    }
    void Update()
    {
        if(!Aktywna)return;
        if(!brax||!nyxa||!gracz){Zakoncz();return;}
        if(gracz.Paused||wynik.Length>0)return;
        if(!Application.isMobilePlatform&&Input.GetKeyDown(KeyCode.Escape)){Zakoncz();return;}
        float dt=Mathf.Min(Time.deltaTime,.05f);
        if(roundBreak>0f)
        {
            for(int i=0;i<2;i++)AdvancePose(i,dt);
            roundBreak-=dt;
            if(roundBreak<=0f){if(playerWins>=2||opponentWins>=2||round>=3){winner=playerWins==opponentWins?-1:playerWins>opponentWins?0:1;Wynik();}else{round++;ResetRound();}}
            return;
        }
        if(countdown>0f){countdown-=dt;Status(countdown>0f?Mathf.CeilToInt(countdown).ToString():"WALKA!",.25f);return;}
        for(int i=0;i<2;i++)if(!fighters[i].Attack)Face(i);
        PlayerInput(dt);Ai(dt);
        for(int i=0;i<2;i++)if(!fighters[i].Attack)Face(i);
        for(int i=0;i<2;i++)AdvancePose(i,dt);
        ResolveContact(0);ResolveContact(1);
        for(int i=0;i<2;i++)FinishPose(i);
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
            if(Mathf.Abs(znak)<.8f)continue;
            float x=Mathf.Abs(ramka.InverseTransformPoint((lina.a+lina.b)*.5f).x);
            graniceLin[znak<0?0:1]=x+(lina.maksUgiecie-lina.promien)/K;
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
        if (!Aktywna || !gracz || !gracz.view || !aktor[0] || !aktor[1]) return;
        var cam = gracz.view; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        Vector3 a = aktor[0].position, b = aktor[1].position, srodek = (a + b) * .5f;
        float odstep = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
        // Frame both full bodies with a primarily side-on fighting camera.
        float top = ramka.position.y + 1.95f*K;
        for (int i=0;i<2;i++) if(glowy[i]) top=Mathf.Max(top,glowy[i].position.y+.30f*K);
        float height=Mathf.Max(2.25f*K,top-ramka.position.y+.30f*K);
        float pole=odstep+1.6f*K;
        float tanV=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        float tanH=tanV*Mathf.Max(.5f,cam.aspect);
        float d=Mathf.Clamp(Mathf.Max(pole*.5f/tanH,height*.5f/tanV)*1.12f,2.45f*K,9f*K);
        var cel=new Vector3(srodek.x,ramka.position.y+height*.48f,srodek.z);
        Vector3 bok=Quaternion.AngleAxis(8f,Vector3.up)*-ramka.forward;
        var poz=cel+bok*d+Vector3.up*(.50f*K);
        if (!kamGotowa) { kamPoz = poz; kamCel = cel; kamGotowa = true; }
        float k = 1f - Mathf.Exp(-dt * 6f);
        kamPoz = Vector3.Lerp(kamPoz, poz, k); kamCel = Vector3.Lerp(kamCel, cel, k);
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
