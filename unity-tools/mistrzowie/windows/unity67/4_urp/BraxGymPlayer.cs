using System;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class BraxGymPlayer : MonoBehaviour
{
    public Transform visual;
    public Animation clips;
    public Camera view;
    public CharacterController body;
    public Transform door;
    public Transform[] bags;
    public Transform contactShadow;
    public string buildId;
    public bool ready;
    // Estate Patryk exploration settings. Defaults preserve the existing city controller.
    public bool walkOnly, playFullActionClips;
    public bool hideWhenCameraClose = true;
    public float initialCameraYaw;
    public BraxCityWorld cityWorld;
    public Vector3 worldSpawn=new Vector3(1.5f,.08f,2.8f);
    public int trainingHits;
    public bool DzwiekMMA => soundEnabled;
    public BraxVessel vessel;   // pojazd wodny, na którym siedzi gracz (BraxVessel.Board)
    public BraxSeat seat;       // sofa / ławka / hoker / łóżko (BraxSeat.Use)
    [NonSerialized] public Braxhorn.Riva.BraxRivaRide rivaRide;
    public BraxChampionsCar championsCar; // only A1, original estate source car
    // Swimming is shared by every region using BraxGymPlayer; water volumes
    // can live in any city/estate/island/pool scene. No animation edits.
    private int swimmingZoneId;
    private float swimmingSurfaceY;
    public BraxChampionsWater waterMotion;
    public bool Martwy { get; private set; }
    public bool Wstrzymany => paused;
    bool trzymanyPrzezRekina, zmierzonyUpadek;
    float dnoPoUgryzieniu, taflaPoUgryzieniu, czasUpadku, zapasDoDna, czasPozySmierci, szerokoscUjecia;
    Vector3 przodAtaku, widokAtaku;
    Transform spine;
    public bool UwolnionyPrzezRekina => Martwy && !trzymanyPrzezRekina;
    public bool KoniecGry { get; private set; }
    public Vector3 TulowPlywaka => hips ? (spine ? Vector3.Lerp(hips.position,spine.position,.30f) : hips.position)
                                         : transform.TransformPoint(body.center);
    public bool Swimming => !Martwy && swimmingZoneId!=0 && !vessel && !seat;
    public float TaflaPlywania => swimmingSurfaceY;
    public void EnterSwimmingZone(int zoneId,float surfaceY)
    {
        if(Martwy || zoneId==0 || float.IsNaN(surfaceY) || float.IsInfinity(surfaceY) || vessel || seat || championsCar)return;
        swimmingZoneId=zoneId;swimmingSurfaceY=surfaceY;
    }
    public void ExitSwimmingZone(int zoneId)
    {
        if(zoneId!=swimmingZoneId)return;
        swimmingZoneId=0;swimmingSurfaceY=0;
    }
    void ClearSwimming()
    {
        swimmingZoneId=0;swimmingSurfaceY=0;
    }
    // Chwila trafienia CIOSU / KOPU (ta sama co trening na workach siłowni): pozycja gracza, kierunek, true = kopnięcie.
    // Słuchają worki, liny ringu i piłki osiedla (BraxWorek, BraxLina, BraxPilka) — bez zależności gracza od nich.
    public static event Action<Vector3,Vector3,bool> OnCios;
    private Vector2 move;
    const float Pochylenie = 9f;   // właściciel 26.12: kamera nie patrzy już w kostkę, widać miasto i sylwetkę (było 19°)
    private float yaw, pitch = Pochylenie, distance = BraxKameraStandard.Pieszo, vertical, speed;   // ZASADY 10.8: camera numbers only from the standard
#if BRAX_WINDOWS
    // dla BraxSkokMM: skok oddaje graczowi pęd i od razu wraca do biegu
    public float PredkoscMM { get => speed; set => speed = value; } public float PionMM { get => vertical; set => vertical = value; }
    public void PoSkokuMM() { actionEnd = 0f; jumpPending = false; if (clips && clips["Run"] != null) { action = "Run"; clips["Run"].wrapMode = WrapMode.Loop; clips["Run"].speed = Mathf.Max(.65f, speed / 5f); clips.Play("Run", PlayMode.StopAll); } }
#endif
    private float actionEnd, hitAt, stateAt;
    private string action = "Idle"; /// <summary>co teraz robi postać (tylko do odczytu: dźwięki, ręka w liściach)</summary>
    public string RuchPC => action; public bool WAkcjiPC => Time.time < actionEnd;
    private float combatUntil;
    private bool hitPending, doorOpen, paused, runEnabled = true, soundEnabled = true;
    // SKOK (właściciel 1.11, 18:23: „skok zjebany, jakiś podwójny”): klip Jump sam podnosił biodra, a fizyka od razu wybijała
    // Braxa w górę — wychodziły dwa skoki naraz (z kucnięciem w powietrzu). Teraz: wybicie dopiero w chwili odbicia w klipie
    // (biodra ruszają w górę po przysiadzie, najpóźniej po 0.3 s), wysokość daje tylko fizyka (klip bez własnego unoszenia bioder),
    // a w skoku Brax leci dalej z prędkością biegu i da się nim lekko sterować.
    private Transform hips; private float hipsRestY = float.NaN, hipsPrevY = float.NaN, jumpDeadline; private bool jumpPending;
    private float doorAngle;
    private Vector2[] bagSwing, bagVelocity;
    private Quaternion[] bagRestRotation;
    private int lastHitBag = -1;
    private float lastHitTime, lastHitDistance, lastHitAlignment;
    private Vector2 lastHitImpulse;
    private float simulationTime;
    private bool reviewEnabled;
    private AudioSource audioSource;
    private AudioClip impact;
    private Transform hand, leftFoot, rightFoot;
    private Vector3 cameraTarget;
    private static readonly Vector3 Spawn = new Vector3(1.5f, .08f, 2.8f);
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void BXState(string data);
#endif
    [Serializable] private class Status
    {
        public bool ready, paused, doorOpen, grounded, runEnabled, handFound, leftFootFound, rightFootFound;
        public float x,y,z,yaw,pitch,speed,handX,handY,handZ;
        public float playerYaw,cameraYaw,rightX,rightZ,forwardX,forwardZ,verticalSpeed;
        public float lastHitTime,lastHitDistance,lastHitAlignment;
        public float gameTime,simulationTime,moveX,moveY;
        public Vector3 leftFootPosition,rightFootPosition;
        public Vector2 lastHitImpulse;
        public Vector2[] bagAngles,bagVelocities;
        public string animation,context,build,area,activePoint;
        public bool loadingArea;
        public bool loadingParts;   // obszar doczytywany w tle (BraxObszary)
        public int cityMeshes,cityTriangles,cityColliders,openDoors;
        public BraxCityPoint[] points;
        public int hits,frames,lastHitBag;
    }
    private void Start()
    {
        if (!visual || !clips || !view || !body) throw new InvalidOperationException("Missing original player or controls");
        yaw = initialCameraYaw;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        clips.playAutomatically = false;
        clips.cullingType = AnimationCullingType.AlwaysAnimate;
        clips.Play("Idle");
        bagSwing = new Vector2[bags.Length]; bagVelocity = new Vector2[bags.Length];
        bagRestRotation = new Quaternion[bags.Length];
        for(int i=0;i<bags.Length;i++)bagRestRotation[i]=bags[i].localRotation;
        cameraTarget = transform.position + Vector3.up * 1.65f;
        Physics.IgnoreLayerCollision(8, 29, true);   // warstwa 29 = przeszkody tylko dla kamery
        if (!view.GetComponent<BraxClaudeKamera>()) view.gameObject.AddComponent<BraxClaudeKamera>();   // bliska płaszczyzna 0.25 / 0.1 m przy ścianie — też w mieście
        foreach (Transform t in visual.GetComponentsInChildren<Transform>())
        {
            if(t.name.EndsWith("Spine",StringComparison.Ordinal))spine=t;
            if(t.name.EndsWith("Hips",StringComparison.Ordinal))hips=t;
            if(!hand&&t.name.Contains("RightHand"))hand=t;
            if(!leftFoot&&t.name.Contains("LeftFoot"))leftFoot=t;
            if(!rightFoot&&t.name.Contains("RightFoot"))rightFoot=t;
        }
        audioSource=gameObject.AddComponent<AudioSource>(); audioSource.spatialBlend=0f; audioSource.volume=.28f;
        const int rate=22050; var samples=new float[rate/6];
        for(int i=0;i<samples.Length;i++){float t=(float)i/rate; samples[i]=Mathf.Sin(2f*Mathf.PI*(100f-180f*t)*t)*Mathf.Exp(-t*34f)*.7f;}
        impact=AudioClip.Create("Training impact",samples.Length,1,rate,false); impact.SetData(samples,0);
        reviewEnabled=ReviewEnabled();ready=true;UpdateCamera(1f);Report();
    }
    public static Vector2 Proba; public static float ProbaDo;   // próba z pilota: sam idzie, żeby było widać kroki
    public void MoveInput(string values)
    {
        if(Time.time<ProbaDo&&!paused&&!Martwy){move=Proba;return;}
        if(paused||Martwy){move=Vector2.zero;if(championsCar)championsCar.Steer(move);return;}
        var p=values.Split(',');
        if(p.Length>=2 && float.TryParse(p[0],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float x) && float.TryParse(p[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float y))
            move=Vector2.ClampMagnitude(new Vector2(x,y),1);
        if(championsCar)championsCar.Steer(move);
    }
    public void LookInput(string values)
    {
        if(paused||Martwy)return;var p=values.Split(',');
        if(p.Length>=2 && float.TryParse(p[0],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float dx) && float.TryParse(p[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float dy))
        {yaw-=dx*.22f;pitch=Mathf.Clamp(pitch+dy*.16f,-32f,70f);lastLook=Time.unscaledTime;}   // 1.11: kamera wyżej w górę (patrzenie na budynki, niebo) i bardziej z góry
    }
    // Obrót kamery palcem bez napisów (sterowanie dotykowe APK, build 14): stopnie w poziomie i w pionie, bez alokacji.
    public void LookDelta(float dYaw,float dPitch)
    {
        if(paused||Martwy)return;
        yaw+=dYaw;pitch=Mathf.Clamp(pitch+dPitch,-32f,70f);lastLook=Time.unscaledTime;
    }
    // Kamera wraca za plecy sama (MENU może kiedyś wyłączyć); do odczytu w dzienniku UI.
    public static bool AutoCamera=true;
    public const float AutoCameraDelay=1.5f;
    public void Command(string key)
    {
        if(!ready)return;
        if(Martwy && (key!="reset" || !KoniecGry))return;
        if(key=="pause"){paused=!paused;move=Vector2.zero;if(championsCar)championsCar.Steer(move);foreach(AnimationState st in clips)st.speed=paused?0:1;Report();return;}
        if(key!="reset" && BraxRejsStatku.Wiezie(this))return;
        if(key=="reset")
        {
            bool odrodzenie=Martwy; Martwy=false; KoniecGry=false; trzymanyPrzezRekina=false;
            if(rivaRide)rivaRide.Abort();
            if(championsCar) championsCar.EmergencyExit();
            if(vessel){transform.SetParent(null,true);vessel=null;}
            if(seat){seat.Leave();}
            if(waterMotion)waterMotion.Cancel();
            ClearSwimming();
            body.enabled=false;transform.position=cityWorld?worldSpawn:Spawn;transform.rotation=Quaternion.Euler(0,initialCameraYaw+180f,0);body.enabled=true;
            if(odrodzenie){bezpieczna=transform.position;bezpJest=true;bezpNast=Time.time+1f;}
            vertical=0;speed=0;move=Vector2.zero;actionEnd=0;hitPending=false;hitAt=0;jumpPending=false;combatUntil=0;
            yaw=initialCameraYaw;pitch=Pochylenie;distance=BraxKameraStandard.Pieszo;cameraTarget=transform.position+Vector3.up*1.65f;
            action="Idle";clips.Play("Idle");UpdateCamera(1f);Report();return;
        }
        if(Martwy)return;
        if(key=="run"){if(!walkOnly)runEnabled=!runEnabled;Report();return;}
        if(key=="sound"){soundEnabled=!soundEnabled;return;}
        if(paused)return;
        if(rivaRide)
        {
            if(key=="action")rivaRide.Dismount();
            else if(key=="jump")rivaRide.Brake();
            return;
        }
        if(key=="action" && BraxWejscieV6.Akcja(this))return;
        if(waterMotion && waterMotion.TryAction(key))return;
        if (waterMotion && Swimming)
        {
            if (key == "punch" || key == "kick") { waterMotion.WybierzTempo(key == "kick"); return; }
            if (key == "jump") return;
        }
        if(key=="action")
        {
            if(cityWorld&&cityWorld.Interact())return;
            if(door && Vector3.Distance(transform.position,new Vector3(6,transform.position.y,11.4f))<2.6f){doorOpen=!doorOpen;Report();}
            return;
        }
        if(Time.time<actionEnd||vessel||seat||championsCar)return;
        if(key=="punch")StartAction("Punch",1.25f,.43f);
        else if(key=="kick")StartAction("Kick",1.2f,.60f);
#if BRAX_WINDOWS
        else if(key=="jump" && body.isGrounded && !jumpPending && !Swimming && BraxSkokMM.Sprobuj(this,speed)){}   // w biegu: nagrany skok albo przeskok przez przeszkodę
#endif
        else if(key=="jump" && body.isGrounded && !jumpPending){StartAction("Jump",1.35f,-1);jumpPending=true;jumpDeadline=Time.time+.30f;hipsPrevY=float.NaN;}
    }
    public bool UgryzienieRekina(float dno,float tafla,Vector3 kierunek)
    {
        if(!ready || paused || Martwy || !Swimming || !body || !body.enabled ||
           !cityWorld || cityWorld.area!="mistrzowie" || cityWorld.loading ||
           championsCar || seat || vessel || (waterMotion && waterMotion.Busy)) return false;
        Martwy=true; KoniecGry=false; trzymanyPrzezRekina=true;
        przodAtaku=Vector3.ProjectOnPlane(kierunek,Vector3.up).normalized;
        var bok=Vector3.Cross(Vector3.up,przodAtaku);
        if(view && Vector3.Dot(bok,view.transform.position-TulowPlywaka)<0f)bok=-bok;
        widokAtaku=(bok+przodAtaku*.26f+Vector3.up*.14f).normalized;
        szerokoscUjecia=0f;
        dnoPoUgryzieniu=dno; taflaPoUgryzieniu=tafla; czasUpadku=0; zmierzonyUpadek=false; zapasDoDna=0;
        if(waterMotion) waterMotion.Cancel();
        ClearSwimming(); move=Vector2.zero; vertical=speed=0; hitPending=jumpPending=false; actionEnd=0;
        body.enabled=false;
        action="SharkDeath";
        var smierc=clips[action];
        if(smierc!=null){smierc.wrapMode=WrapMode.ClampForever;smierc.speed=1f;smierc.time=0f;clips.CrossFade(action,.13f,PlayMode.StopAll);}
        czasPozySmierci=smierc!=null?smierc.length:0f;
        Report(); return true;
    }

    // Pin the actual animated waist, even when the death clip rotates the pelvis.
    public void PrzytrzymajWSzczekach(Vector3 chwyt)
    {
        if(Martwy && trzymanyPrzezRekina)transform.position+=chwyt-TulowPlywaka;
    }
    public void WypuscZeSzczek()
    {
        if(Martwy)trzymanyPrzezRekina=false;
    }
    // A one-time sample of the final pose (the clip holds its last frame).
    // Renderer bounds include other poses; measure the visible vertices instead.
    float DolPozySmierci()
    {
        if(!visual)return 0f;
        float dol=float.PositiveInfinity;
        var mesh=new Mesh();
        try
        {
            foreach(var r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!r.sharedMesh)continue;
                r.BakeMesh(mesh,false);
                var localToWorld=r.transform.localToWorldMatrix;
                foreach(var v in mesh.vertices)dol=Mathf.Min(dol,localToWorld.MultiplyPoint3x4(v).y);
            }
        }
        finally{Destroy(mesh);}
        return float.IsInfinity(dol)?0f:transform.position.y-dol;
    }

    void OpadajPoUgryzieniu(float dt)
    {
        if(trzymanyPrzezRekina || KoniecGry)return;
        czasUpadku+=dt;
        if(!zmierzonyUpadek && czasUpadku>=czasPozySmierci)
        {
            zapasDoDna=DolPozySmierci();
            zmierzonyUpadek=true;
        }
        // Keep space for the turning body until its final silhouette was sampled.
        float cel=dnoPoUgryzieniu+(zmierzonyUpadek?zapasDoDna:body.height*.60f)+.025f;
        var p=transform.position;
        float predkosc=body.height*Mathf.Lerp(.45f,1.12f,Mathf.Clamp01(czasUpadku/.85f));
        p.y=Mathf.MoveTowards(p.y,cel,predkosc*dt);
        transform.position=p;
        if(zmierzonyUpadek && Mathf.Abs(p.y-cel)<.002f)KoniecGry=true;
    }

    public void FinishWaterAction(bool intoWater)
    {
        speed=0; vertical=0; actionEnd=0; jumpPending=false; hitPending=false;
        if(!intoWater)ClearSwimming();
        action=intoWater?"WaterSwim":"Idle";
        clips[action].speed=1f; clips[action].wrapMode=WrapMode.Loop;
        clips.CrossFade(action,.18f,PlayMode.StopAll);
    }
    private void StartAction(string name,float rate,float contact)
    {
        if(clips[name]==null)return;
        if ((name=="Punch" || name=="Kick") && clips["CombatIdle"]!=null && !BraxSport.Aktywne) combatUntil=Time.time+8f;
        action=name;clips[name].wrapMode=WrapMode.Once;clips[name].speed=rate;
        clips.CrossFade(name,.10f,PlayMode.StopAll);
        actionEnd=Time.time+(playFullActionClips?clips[name].length/rate:Mathf.Min(clips[name].length/rate,name=="Punch"?1.25f:name=="Kick"?1.1f:1.2f));
        hitAt=Time.time+contact/rate;hitPending=contact>=0;Report();
    }
    private void Update()
    {
        if(Time.time<ProbaDo&&!paused&&!Martwy)move=Proba;
        if(!ready||paused||(cityWorld&&cityWorld.loading))return;
        float dt=Mathf.Min(Time.deltaTime,.12f);
        simulationTime+=dt;
        if(Martwy){OpadajPoUgryzieniu(dt);return;}
#if BRAX_WINDOWS
        if(BraxZdrowieMM.Trzymany||BraxZdrowieMM.Lezy){speed=0;vertical=0;move=Vector2.zero;return;}
        if(BraxSkokMM.Krok(this,dt))return;
#endif
        if(BraxRejsStatku.Wiezie(this)){move=Vector2.zero;speed=0;vertical=0;return;}
        if(waterMotion && waterMotion.Busy){waterMotion.Step(dt);return;}
        if(rivaRide){rivaRide.Drive(move,dt);speed=vertical=0;return;}
        if(seat)
        {
            if(!seat.pojazd && move.magnitude>.6f){seat.Leave();}
            else{speed=0;vertical=0;if(action!="Idle"){action="Idle";clips["Idle"].wrapMode=WrapMode.Loop;clips["Idle"].speed=1;clips.CrossFade("Idle",.16f,PlayMode.StopAll);}return;}
        }
        if(vessel)
        {
            vessel.Drive(move,dt);speed=0;vertical=0;
            // 5.12: in the motorboat's driver's seat his Driving clip plays (BraxVessel.ZaSterem) - not replaced by Idle
            if(action!="Idle"&&!clips.IsPlaying("Driving")){action="Idle";clips["Idle"].wrapMode=WrapMode.Loop;clips["Idle"].speed=1;clips.CrossFade("Idle",.16f,PlayMode.StopAll);}
            return;
        }
        // The existing joystick and follow camera now control the ORIGINAL estate car.
        // No player CharacterController motion while Brax is in a vehicle.
        if(championsCar){ClearSwimming();if(!championsCar.Transitioning)championsCar.Steer(move);speed=0;vertical=0;return;}
        bool acting=Time.time<actionEnd;
        bool jumping=acting&&action=="Jump";   // w skoku: pęd zostaje, sterowanie lekkie
        float mag=move.magnitude;   // 1.11: chód przy lekkim wychyleniu (0.9–2.1 m/s), płynnie w bieg przy mocnym (do 5.2 m/s), bez przycisku BIEG
        float naJoy=mag<.12f?0f:mag<.7f?Mathf.Lerp(.9f,2.1f,(mag-.12f)/.58f):(!walkOnly&&runEnabled?Mathf.Lerp(2.1f,5.2f,Mathf.SmoothStep(0f,1f,(mag-.7f)/.22f)):2.1f);
        bool swimNow=Swimming;
        bool nurkuje = swimNow && BraxChampionsPodWoda.Glebokosc > 0f;
        float ruch = swimNow && waterMotion ? waterMotion.TempoRuchu(mag, nurkuje) : swimNow ? naJoy * .48f : naJoy;
        float target = jumping ? speed : acting ? 0f : ruch;
        speed=Mathf.MoveTowards(speed,target,dt*15f);
        Vector3 right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
        Vector3 forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
        // Kamera za plecami (z osiedla, E22 / 755cabe; właściciel 2.11 22:35 „kamera ZAWSZE za plecami”): kierunek z joysticka
        // liczony od kamery z CHWILI wciśnięcia (gdy kamera obraca się za postacią, trzymany „w bok” nie kręci postaci w kółko);
        // przeciąganie palcem w trakcie — od bieżącej kamery.
        bool joy=mag>=.12f;
        if(joy&&(!joyHeld||Time.unscaledTime-lastLook<.15f)){joyRefYaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;if(!joyHeld)joyStart=Time.unscaledTime;}
        joyHeld=joy;
        if(AutoCamera&&joy){var q=Quaternion.Euler(0,joyRefYaw,0);right=q*Vector3.right;forward=q*Vector3.forward;}
        Vector3 direction=right*move.x+forward*move.y;
        if(direction.sqrMagnitude>.01f && (!acting||jumping))transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*12f));
        if(jumpPending)
        {
            bool odbicie=Time.time>=jumpDeadline;
            if(hips&&!float.IsNaN(hipsPrevY)&&Time.time>jumpDeadline-.2f&&visual.InverseTransformPoint(hips.position).y>hipsPrevY+.0015f)odbicie=true;   // koniec przysiadu
            if(hips)hipsPrevY=visual.InverseTransformPoint(hips.position).y;
            if(odbicie){jumpPending=false;if(body.isGrounded)vertical=6.2f;}
        }
        if(swimNow)
        {
            // Gentle buoyancy only in authored swimming volumes.
            // The actual tiled floor stays collidable; water is not a ceiling.
            float targetFeet=swimmingSurfaceY-body.height*.60f;
            vertical = waterMotion ? waterMotion.PredkoscPionowa(swimmingSurfaceY)
                : Mathf.Clamp((targetFeet-transform.position.y)*2.8f,-1.6f,1.6f);
        }
        else
        {
            if(body.isGrounded&&vertical<0)vertical=-2f;
            vertical-=18f*dt;
        }
        Vector3 moveDir=jumping&&direction.sqrMagnitude<.01f?transform.forward:direction.normalized;
        Vector3 step=(moveDir*speed+Vector3.up*vertical)*dt;
        int n=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.16f));if(body.enabled)for(int i=0;i<n;i++)body.Move(step/n);
        // SIATKA BEZPIECZEŃSTWA (pkt 15c): ostatnia bezpieczna pozycja co 1 s; spadek w pustkę / poza świat → powrót tam
        if(cityWorld&&Time.time>=bezpNast){bezpNast=Time.time+1f;var bp=transform.position;if(body.isGrounded&&!seat&&bp.y>-19f&&(cityWorld.area=="mistrzowie"||BraxAkwen.Prad(bp)<1f)){bezpieczna=bp;bezpJest=true;}}
        bool pustka=cityWorld&&cityWorld.area!="mistrzowie"&&!body.isGrounded&&vertical<-9f&&transform.position.y<BraxAkwen.WodaY-5f&&!Physics.Raycast(transform.position,Vector3.down,6f,~(1<<8),QueryTriggerInteraction.Ignore);
        // 5.12 Miasto Mistrzów (owner after APK 88: "jak wchodzę do środka spadam w dół"): falling with nothing at all under him
        // for 60 units (a floor with no collider over a hole) he is back on his last firm ground after about 4 m, not at -20
        if(cityWorld&&cityWorld.area=="mistrzowie"&&!body.isGrounded&&!championsCar&&!vessel&&!seat&&!Swimming&&vertical<-14f&&!Physics.Raycast(transform.position,Vector3.down,60f,~(1<<8),QueryTriggerInteraction.Ignore))pustka=true;
        bool poza=cityWorld&&cityWorld.area!="mistrzowie"&&BraxAkwen.Prad(transform.position)>=1.6f;
        if(cityWorld&&bezpJest&&(pustka||poza||(transform.position.y<-20f&&!(waterMotion&&Swimming)))){Debug.Log("BRAXHORN_SIATKA_BEZP powrót z "+transform.position.ToString("F1")+" ("+(pustka?"spadek w pustkę":poza?"poza akwenem":"poniżej świata")+") na "+bezpieczna.ToString("F1"));
#if BRAX_WINDOWS
            // drugi raz w tym samym miejscu w ciągu minuty: to miejsce więzi gracza, więc najbliższa droga, a nie znowu to samo (właściciel 28.12.2026, 18:34)
            if(BraxWyspaGra.NaWyspie&&Time.time-bezpPowrot<60f&&(bezpieczna-bezpMiejsce).sqrMagnitude<9f&&BraxUtknalem.NaDroge(bezpieczna,body.radius,body.height,out var nd))bezpieczna=nd;
            bezpPowrot=Time.time;bezpMiejsce=bezpieczna;
#endif
            TravelTo(bezpieczna+Vector3.up*.1f);}
        else if(!(waterMotion&&Swimming)&&transform.position.y<(cityWorld?-20f:-3f))Command("reset");
        if(!cityWorld&&transform.position.z>20.2f){body.enabled=false;var q=transform.position;q.z=20.2f;transform.position=q;body.enabled=true;}
        if(hitPending&&Time.time>=hitAt){hitPending=false;HitBag();OnCios?.Invoke(transform.position,transform.forward,action=="Kick");}
        if(!acting)
        {
            string next=swimNow && waterMotion
                ? waterMotion.KlipPlywania(mag, nurkuje)
                : speed>3f?"Run":speed>.12f?"Walk":Time.time<combatUntil && clips["CombatIdle"]!=null && !BraxSport.Aktywne?"CombatIdle":"Idle";
            if(action!=next){action=next;clips[next].wrapMode=WrapMode.Loop;clips[next].speed=1;clips.CrossFade(next,.16f,PlayMode.StopAll);}
            if (swimNow && waterMotion) clips[next].speed = waterMotion.PredkoscKlipu(mag, nurkuje);
            if(next=="Walk")clips[next].speed=Mathf.Max(.55f,speed/2f);
            if(next=="Run")clips[next].speed=Mathf.Max(.65f,speed/5f);
        }
        if(door&&!doorOpen&&move.sqrMagnitude>.01f&&Vector3.Distance(transform.position,new Vector3(6,transform.position.y,11.4f))<1.9f){doorOpen=true;Report();}   // drzwi siłowni otwierają się same przy podejściu
        doorAngle=Mathf.Lerp(doorAngle,doorOpen?-98f:0f,1-Mathf.Exp(-dt*5f));
        if(door)door.localRotation=Quaternion.Euler(0,doorAngle,0);
        for(int i=0;i<bags.Length;i++)
        {
            bagVelocity[i]+=(-bagSwing[i]*15f-bagVelocity[i]*2.4f)*dt;
            bagSwing[i]+=bagVelocity[i]*dt;
            bags[i].localRotation=bagRestRotation[i]*Quaternion.Euler(bagSwing[i].x,0,bagSwing[i].y);
        }
    }
    private void HitBag()
    {
        for(int i=0;i<bags.Length;i++)
        {
            Vector3 d=bags[i].position-transform.position;d.y=0;
            float alignment=Vector3.Dot(transform.forward,d.normalized);
            if(d.magnitude<1.85f && alignment>.15f)
            {
                trainingHits++;lastHitBag=i;lastHitTime=Time.time;lastHitDistance=d.magnitude;lastHitAlignment=alignment;
                Vector3 localForward=bags[i].parent?bags[i].parent.InverseTransformDirection(transform.forward):transform.forward;
                localForward=Quaternion.Inverse(bagRestRotation[i])*localForward;
                lastHitImpulse=new Vector2(-localForward.z,localForward.x)*55f;
                bagVelocity[i]+=lastHitImpulse;
                if(soundEnabled)audioSource.PlayOneShot(impact);Report();break;
            }
        }
    }
    // Klip Jump bez własnego unoszenia bioder (wysokość daje fizyka); przysiad przy odbiciu i lądowaniu zostaje.
    private void JumpHips()
    {
        if(!hips&&visual){foreach(var t in visual.GetComponentsInChildren<Transform>(true))if(t.name.EndsWith("Hips")){hips=t;break;}}
        if(!hips)return;
        if(action!="Jump"&&!jumpPending){if(action=="Idle")hipsRestY=float.IsNaN(hipsRestY)?visual.InverseTransformPoint(hips.position).y:Mathf.Lerp(hipsRestY,visual.InverseTransformPoint(hips.position).y,.05f);return;}
        if(float.IsNaN(hipsRestY))return;
        var p=visual.InverseTransformPoint(hips.position);if(p.y>hipsRestY){p.y=hipsRestY;hips.position=visual.TransformPoint(p);}
    }
    private void LateUpdate()
    {
        JumpHips();
        if(!ready)return;
        UpdateCamera(Mathf.Min(Time.deltaTime,.1f));
        if(reviewEnabled||Time.unscaledTime>=stateAt){stateAt=Time.unscaledTime+.16f;Report();}
    }
    GUIStyle tytulKoncaGry, przyciskKoncaGry;
    int wielkoscKoncaGry;
    void OnGUI()
    {
        if(!KoniecGry)return;
        int s=Mathf.Min(Screen.width,Screen.height);
        if(s!=wielkoscKoncaGry || tytulKoncaGry==null)
        {
            wielkoscKoncaGry=s;
            tytulKoncaGry=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=Mathf.RoundToInt(s*.075f)};
            przyciskKoncaGry=new GUIStyle(GUI.skin.button){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(s*.035f)};
        }
        GUI.depth=-100;
        var kolor=GUI.color;
        GUI.color=new Color(.02f,.035f,.045f,.66f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(0,Screen.height*.40f,Screen.width,s*.13f),"GAME OVER",tytulKoncaGry);
        float w=s*.47f;
        if(GUI.Button(new Rect((Screen.width-w)*.5f,Screen.height*.60f,w,s*.105f),"Zagraj ponownie",przyciskKoncaGry))Command("reset");
        GUI.color=kolor;
    }
    private bool hiddenClose;
    // KAMERA ZA PLECAMI (build 14; właściciel 20:45, zmiana zasady „kamerę obraca tylko gracz”): kamera sama, płynnie
    // obraca się za postacią w ruchu (pieszo, łodzią); gracz może ją obracać palcem, a 1.5 s po ostatnim obrocie ręcznym
    // dociąganie za plecy wraca stopniowo (0.8 s narastania). Przy staniu kamera się nie kręci (właściciel). Pieszo siła
    // dociągania zależy od kąta: postać biegnąca w bok / w stronę kamery jej nie zawraca (sterowanie jest względem kamery —
    // inaczej postać kręciłaby się w kółko), biegnąca do przodu ustawia kamerę za plecami. Na łodzi zawsze za rufą.
    private float lastLook=-99f,camSpeed,camNear=-1f;private Vector3 camPrevPos;private bool camPrevOk;
    private Vector3 bezpieczna;private bool bezpJest;private float bezpNast;   // siatka bezpieczeństwa (pkt 15c)
    private float joyRefYaw,joyStart=-99f;private bool joyHeld;
#if BRAX_WINDOWS
    private float obejscie,obejscieCel,obejscieV,bezpPowrot=-99f;private Vector3 bezpMiejsce;
#endif
    private readonly BraxChampionsCameraGuard cameraGuard = new BraxChampionsCameraGuard();
    // Kamera za plecami (E22 z osiedla): wygładzenie powrotu za plecy — stała czasu 0.32 s, martwa strefa 4°, maks. 220°/s.
    public const float ZaPlecamiTau=.32f,ZaPlecamiMartwa=4f,ZaPlecamiMaks=220f;
    public static float KrokZaPlecy(float yaw,float cel,float dt)
    {
        float d=Mathf.DeltaAngle(yaw,cel); if(Mathf.Abs(d)<ZaPlecamiMartwa)return yaw;
        float krok=d*(1f-Mathf.Exp(-dt/ZaPlecamiTau)); float max=ZaPlecamiMaks*dt;
        return yaw+Mathf.Clamp(krok,-max,max);
    }
    private void AutoYaw(float dt,bool snap)
    {
        Vector3 pos=transform.position;
        if(snap||!camPrevOk||dt<1e-4f){camPrevPos=pos;camPrevOk=true;camSpeed=0;return;}
        Vector3 dv=pos-camPrevPos;dv.y=0;camPrevPos=pos;
        float v=dv.magnitude/dt;if(v<25f)camSpeed=Mathf.Lerp(camSpeed,v,1-Mathf.Exp(-dt*6f));   // teleport (> 25 m/s) pomijany
        if(!AutoCamera||reviewEnabled||paused||seat)return;
        float since=Time.unscaledTime-lastLook;
        bool water=vessel||championsCar||rivaRide;
        if(!water)
        {   // pieszo ZAWSZE za plecami — w ruchu yaw podąża za kierunkiem postaci (0.32 s, martwa strefa 4°); po rozejrzeniu
            // palcem powrót po 1.5 s bez ruchu kamery albo od razu, gdy postać rusza (joystick wciśnięty po rozejrzeniu).
            // Łódź: bez zmian (niżej, za rufą).
            if(since<AutoCameraDelay&&!(joyHeld&&joyStart>lastLook))return;
            if(camSpeed<.35f)return;                                              // przy staniu kamera się nie kręci
            Vector3 fw=transform.forward;fw.y=0;if(fw.sqrMagnitude<.01f)return;
            yaw=KrokZaPlecy(yaw,Mathf.Atan2(-fw.x,-fw.z)*Mathf.Rad2Deg,dt);
            pitch=Mathf.Lerp(pitch,Mathf.Clamp(pitch,8f,32f),1-Mathf.Exp(-dt*1.5f));
            return;
        }
        if(since<AutoCameraDelay)return;
        if(camSpeed<(water?.8f:.6f))return;
        if(championsCar&&championsCar.Spada)return;   // auto koziołkuje: kamera patrzy, a nie kręci się z nim
        Vector3 f=championsCar?championsCar.transform.forward:vessel?vessel.transform.forward:transform.forward;f.y=0;if(f.sqrMagnitude<.01f)return;
        float wantYaw=Mathf.Atan2(-f.x,-f.z)*Mathf.Rad2Deg;   // kamera po przeciwnej stronie niż przód postaci
        float delta=Mathf.DeltaAngle(yaw,wantYaw);
        float w=water?1f:Mathf.Clamp01(Mathf.Cos(delta*Mathf.Deg2Rad));
        float ramp=Mathf.Clamp01((since-AutoCameraDelay)/.8f);
        float v01=Mathf.Clamp01(camSpeed/(water?7f:5.2f));
        float rate=(water?1.8f:Mathf.Lerp(.3f,1.2f,v01*v01))*w*ramp;   // 1/s: chód łagodnie, bieg szybciej
        float max=(water?100f:85f)*dt;
        yaw+=Mathf.Clamp(delta*(1-Mathf.Exp(-dt*rate)),-max,max);
        // pochylenie: skrajne (z dołu / z góry) wraca do wygodnego zakresu 8–32°
        pitch=Mathf.Lerp(pitch,Mathf.Clamp(pitch,8f,32f),1-Mathf.Exp(-dt*.9f*ramp*w));
    }
    BraxSeat fotelKamery;
    float poczatkowyYaw,poczatkowyPitch;
    private void UpdateCamera(float dt)
    {
#if BRAX_WINDOWS
        if(BraxKamAtak.Trwa){if(hiddenClose){hiddenClose=false;foreach(var r in visual.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;}return;}   // scena z gorylem ma swoją kamerę
#endif
        bool snap=dt>=.5f;   // Start, reset, teleport: kamera od razu na miejscu
        AutoYaw(dt,snap);
        szerokoscUjecia=Martwy?Mathf.MoveTowards(szerokoscUjecia,trzymanyPrzezRekina?1f:0f,dt*(trzymanyPrzezRekina?3.6f:1.2f)):0f;
        Vector3 want=Martwy?TulowPlywaka-przodAtaku*(1.6f*szerokoscUjecia):championsCar?championsCar.transform.position+Vector3.up*(1.75f+championsCar.kameraWyzej):transform.position+Vector3.up*1.65f;
        Transform carrier=championsCar ? championsCar.transform : (vessel ? vessel.transform : null);
        if(rivaRide)carrier=rivaRide.transform;
        var fotel=seat && seat.oczy!=Vector3.zero ? seat : null;
        if(fotel!=fotelKamery)
        {
            fotelKamery=fotel;
            poczatkowyYaw=yaw;poczatkowyPitch=pitch;
        }
        bool zewnatrz=fotel && fotel.pojazd && fotel.WidokZewnetrzny;
        if(zewnatrz){carrier=fotel.pojazd;want=carrier.position+Vector3.up*1.75f;}
        cameraGuard.Begin(view,transform,carrier);
        Vector3 eased=snap ? want : Vector3.Lerp(cameraTarget,want,1-Mathf.Exp(-dt*10f));
        Vector3 core=carrier || Martwy ? want-Vector3.up*.48f : transform.position+Vector3.up*1.12f;
        cameraTarget=cameraGuard.Pivot(want,eased,core);
        float ya=yaw*Mathf.Deg2Rad,pi=pitch*Mathf.Deg2Rad;
        // właściciel 3.11 10:39: na jachcie „kamera ze środka, za kierownicą” — blisko za głową sternika (najwyżej 2.2 m)
        float dist=championsCar?BraxKameraStandard.Auto(championsCar.Speed)*championsCar.kameraDal:vessel&&vessel.label=="JACHT"?Mathf.Min(distance,2.2f):distance;
        if(zewnatrz)
        {
            ya=(carrier.eulerAngles.y+180f+yaw-poczatkowyYaw)*Mathf.Deg2Rad;
            dist=BraxKameraStandard.AutoMaks;
        }
        Vector3 offset=new Vector3(Mathf.Sin(ya)*Mathf.Cos(pi),Mathf.Sin(pi),Mathf.Cos(ya)*Mathf.Cos(pi))*dist;
        if(szerokoscUjecia>0f)
        {
            dist=Mathf.Lerp(dist,8.4f,szerokoscUjecia);
            offset=Vector3.Slerp(offset.normalized,widokAtaku,szerokoscUjecia)*dist;
        }
        if(Martwy)
        {
            offset.y=Mathf.Min(offset.y,taflaPoUgryzieniu-.22f-cameraTarget.y);
            dist=offset.magnitude;
        }
        // Limit the actual damped arm each frame. Retraction is immediate.
        // No hard minimum that could push the lens through a wall or ceiling.
#if BRAX_WINDOWS
        // gruby pień albo głaz za plecami: kamera obchodzi go bokiem, zamiast wjeżdżać bohaterowi w plecy (właściciel 28.12.2026, 18:22)
        if(BraxRoslinyMM.Jest&&!vessel&&!fotel&&!Martwy&&szerokoscUjecia<=0f&&dist>2f)
        {
            Vector3 d0=offset.normalized;float wolne=cameraGuard.Limit(cameraTarget,d0,dist);
            if(wolne<dist*(obejscieCel!=0f?.92f:.66f))
            {
                float naj=wolne+(obejscieCel==0f?.35f:0f),cel=0f;
                for(int i=1;i<=4;i++)for(int z=-1;z<=1;z+=2){float kat=i*17f*z,o=cameraGuard.Limit(cameraTarget,Quaternion.Euler(0f,kat,0f)*d0,dist)-i*.16f+(Mathf.Abs(kat-obejscieCel)<1f?.45f:0f);if(o>naj){naj=o;cel=kat;}}
                obejscieCel=cel;
            }
            else obejscieCel=0f;
        }
        else obejscieCel=0f;
        obejscie=snap?obejscieCel:Mathf.SmoothDamp(obejscie,obejscieCel,ref obejscieV,.16f,400f,Mathf.Max(dt,1e-4f));
        if(Mathf.Abs(obejscie)>.05f)offset=Quaternion.Euler(0f,obejscie,0f)*offset;
#endif
        Vector3 dir=offset.normalized;
        float requested=snap || camNear<0f ? dist : Mathf.Min(dist,camNear+dt*(szerokoscUjecia>0f?14f:3.5f));
        float near=cameraGuard.Limit(cameraTarget,dir,requested);
#if BRAX_WINDOWS
        // skała przy drodze ma załamania wystające przed swoją bryłę zderzeń: kamera auta trzyma zapas, żeby nie wjechała w kamień (właściciel 28.12.2026, 19:21)
        if(championsCar&&BraxWyspaGra.NaWyspie)near=Mathf.Min(near,Mathf.Max(1.6f,cameraGuard.Limit(cameraTarget,dir,requested+.9f)-.9f));
#endif
        camNear=near;
        if (dir.sqrMagnitude>.5f)
            view.transform.SetPositionAndRotation(cameraTarget+dir*near,Quaternion.LookRotation(-dir,Vector3.up));
        else view.transform.position=cameraTarget;
        // Współrzędne oczu ze sprawdzonej stacji V6, względem poruszającego się kadłuba.
        if (!Martwy && vessel && vessel.kameraV6>0f)
        {
            near=0f;
            view.transform.SetPositionAndRotation(
                vessel.transform.TransformPoint(vessel.seat+Vector3.up*vessel.kameraV6),
                vessel.transform.rotation*Quaternion.Euler(6f,0,0));
        }
        if(fotel && !zewnatrz)
        {
            near=0f;
            var obrot=Quaternion.Euler(Mathf.Clamp(8f+pitch-poczatkowyPitch,-35f,60f),yaw-poczatkowyYaw,0f);
            view.transform.SetPositionAndRotation(fotel.transform.TransformPoint(fotel.oczy),fotel.transform.rotation*obrot);
        }
        bool close=!Martwy&&hideWhenCameraClose&&(near<(hiddenClose?1.5f:1.32f)||OdlegloscOdCiala(view.transform.position)<(hiddenClose?.92f:.78f));
        if(close!=hiddenClose){hiddenClose=close;foreach(var r in visual.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=close?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;}
        if(contactShadow){var p=transform.position;
            if(cityWorld&&Physics.Raycast(p+Vector3.up*.25f,Vector3.down,out RaycastHit floor,30,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore))p.y=floor.point.y+.018f;
            else p.y=body.isGrounded?transform.position.y+.018f:.018f;
            contactShadow.position=p;}
    }
    public float OdlegloscOdCiala(Vector3 p)
    {
        float r=body?body.radius:.3f, h=body?body.height:2.3f; var c=transform.position+(body?body.center-Vector3.up*h*.5f:Vector3.zero);
        Vector3 a=c+Vector3.up*r, b=c+Vector3.up*Mathf.Max(r,h-r), ab=b-a;
        float t=Mathf.Clamp01(Vector3.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude));
        return Vector3.Distance(p,a+ab*t)-r;
    }
    public void ReviewView(string text)
    {
        if(!reviewEnabled)return;
        var a=text.Split(',');if(a.Length!=6)return;var v=new float[6];
        for(int i=0;i<6;i++)if(!float.TryParse(a[i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v[i])||float.IsNaN(v[i])||float.IsInfinity(v[i]))return;
        move=Vector2.zero;speed=0;vertical=0;actionEnd=0;hitPending=false;action="Idle";clips.Play("Idle");
        body.enabled=false;transform.position=new Vector3(v[0],v[1],v[2]);body.enabled=true;
        yaw=v[3];pitch=Mathf.Clamp(v[4],-32f,70f);distance=Mathf.Clamp(v[5],.8f,12f);
        cameraTarget=transform.position+Vector3.up*1.65f;UpdateCamera(1f);Report();
    }
    // pętla akwenu (pkt 15b′): kamera od razu przy graczu po przeniesieniu łodzi (bez przelotu przez 2 km)
    public void StartRiva(Braxhorn.Riva.BraxRivaRide ride)
    {
        rivaRide=ride;
        move=Vector2.zero; speed=vertical=actionEnd=0;
        hitPending=jumpPending=false;
        action="Idle"; clips["Idle"].wrapMode=WrapMode.Loop; clips.Play("Idle");
        yaw=ride.transform.eulerAngles.y+180f; pitch=Pochylenie;
        SnapKamera();
    }

    public void SnapKamera(){camPrevOk=false;cameraTarget=transform.position+Vector3.up*1.65f;UpdateCamera(1f);}
    public void TravelTo(Vector3 position)
    {
        if(Martwy)return;
        if(rivaRide)rivaRide.Abort();
        if(championsCar)championsCar.EmergencyExit();
        move=Vector2.zero;speed=0;vertical=0;actionEnd=0;hitPending=false;action="Idle";
        if(waterMotion)waterMotion.Cancel();
        ClearSwimming(); // travelling between districts cannot retain an old water zone
        body.enabled=false;transform.position=position;body.enabled=true;clips.Play("Idle");
        cameraTarget=position+Vector3.up*1.65f;UpdateCamera(1f);Report();
    }
    // Przyjazd z drugiego rejonu (tunel): pozycja + kierunek kamery (0 = kamera na +z, patrzy na −z).
    public void TravelTo(Vector3 position,float cameraYaw){yaw=cameraYaw;pitch=Pochylenie;transform.rotation=Quaternion.Euler(0,cameraYaw+180f,0);TravelTo(position);}
    public void TravelPoint(string id){if(cityWorld&&!paused&&!Martwy)cityWorld.GoTo(id);}
    // QA (tylko ?qa=1): przejście do drugiego rejonu bez chodzenia tunelem — zdjęcia osiedla z playera miasta.
    public void ReviewScene(string targetArea){if(reviewEnabled&&cityWorld)cityWorld.ReviewScene(targetArea);}
    private static bool ReviewEnabled()
    {
        if(!Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var url))return false;
        foreach(var value in url.Query.TrimStart('?').Split('&'))if(value=="qa=1")return true;
        return false;
    }
    private void OnApplicationFocus(bool focus){if(!focus){move=Vector2.zero;if(championsCar)championsCar.Steer(move);}}
    // Napis przycisku akcji (strona WWW i sterowanie dotykowe w APK): drzwi siłowni, potem kontekst miasta (pojazdy,
    // siedziska, drzwi lokali, windy, przejście na osiedle), na końcu pojazd / siedzisko gracza.
    public string Context
    {
        get
        {
            if(rivaRide)return "ZEJDŹ";
            if(waterMotion && waterMotion.Busy)return "";
            string wejscieV6=BraxWejscieV6.Opis(this);
            if(wejscieV6!=null)return wejscieV6;
            string waterPrompt=waterMotion ? waterMotion.Prompt() : null;
            if(waterPrompt!=null)return waterPrompt;
            string context=door&&Vector3.Distance(transform.position,new Vector3(6,transform.position.y,11.4f))<2.6f?(doorOpen?"ZAMKNIJ DRZWI":"OTWÓRZ DRZWI"):transform.position.z>18?"ULICA — KOLEJNY ETAP":"";
            if(cityWorld){if(!string.IsNullOrEmpty(cityWorld.Context))context=cityWorld.Context;else if(context=="ULICA — KOLEJNY ETAP")context="";}
            if(championsCar)context=championsCar.Kontekst(transform.position);
            if(vessel)context=(vessel.waterBoard?vessel.AkcjaSternika:"ZEJDŹ")+" · "+vessel.label;
            if(seat)context=seat.Akcja;
            return context;
        }
    }
    private void Report()
    {
        var h=hand?hand.position:Vector3.zero;
        string context=Context;
        var right=Vector3.ProjectOnPlane(view.transform.right,Vector3.up).normalized;
        var forward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
        var s=new Status{area=cityWorld?cityWorld.area:"gym",activePoint=cityWorld?cityWorld.activePoint:"",points=cityWorld?cityWorld.points:null,loadingArea=cityWorld&&cityWorld.loading,loadingParts=BraxObszary.Laduje>0,cityMeshes=cityWorld?cityWorld.originalMeshes:0,cityTriangles=cityWorld?cityWorld.originalTriangles:0,cityColliders=cityWorld?cityWorld.sourceColliders:0,openDoors=cityWorld?cityWorld.OpenDoors:0,ready=ready,paused=paused,x=transform.position.x,y=transform.position.y,z=transform.position.z,yaw=yaw,pitch=pitch,speed=speed,animation=action,context=context,hits=trainingHits,frames=Time.frameCount,handX=h.x,handY=h.y,handZ=h.z,doorOpen=doorOpen,build=buildId,
            grounded=body.isGrounded,runEnabled=runEnabled,playerYaw=transform.eulerAngles.y,cameraYaw=view.transform.eulerAngles.y,verticalSpeed=vertical,
            rightX=right.x,rightZ=right.z,forwardX=forward.x,forwardZ=forward.z,
            lastHitBag=lastHitBag,lastHitTime=lastHitTime,lastHitDistance=lastHitDistance,lastHitAlignment=lastHitAlignment,bagAngles=bagSwing,bagVelocities=bagVelocity,
            gameTime=Time.time,simulationTime=simulationTime,moveX=move.x,moveY=move.y,lastHitImpulse=lastHitImpulse,
            handFound=hand!=null,leftFootFound=leftFoot!=null,rightFootFound=rightFoot!=null,
            leftFootPosition=leftFoot?leftFoot.position:Vector3.zero,rightFootPosition=rightFoot?rightFoot.position:Vector3.zero};
#if UNITY_WEBGL && !UNITY_EDITOR
        BXState(JsonUtility.ToJson(s));
#endif
    }
}

