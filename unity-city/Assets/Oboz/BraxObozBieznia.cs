using UnityEngine;

// Camp-only treadmill. Original machine geometry and locomotion clips are read-only.
[DefaultExecutionOrder(230)]
public sealed class BraxObozBieznia : MonoBehaviour, IBraxInterakcja
{
    public BraxGymPlayer gracz;
    public BraxObozZawodnik brax;
    public Vector3 beltCenter,beltForward,beltRight,screenCenter,screenRight,screenUp;
    public float beltLength,beltWidth,screenWidth,screenHeight;
    public Texture2D monitor;
    static BraxObozBieznia active;
    public static bool Trwa=>active;
    public Shader surfaceShader,displayShader;
    Material beltMat,screenMat,displayMat;
    readonly System.Collections.Generic.List<Mesh> planes=new System.Collections.Generic.List<Mesh>();
    readonly BraxObozKadr kadr=new BraxObozKadr();
    BraxObozMonitor display;
    readonly BraxObozRytmKrokow rytm=new BraxObozRytmKrokow(1.4);
    Texture2D rubber;
    float nextRefresh;
    Quaternion exitRotation;
    float beltSpeed,runnerSpeed,seconds,metres,kcal,phase,position,startGrace;
    float targetBeltSpeed,stageRemaining,matchedSeconds,outsideTempo;
    int stage;
    bool czekaNaKrok,tempoLocked;
    float czasKrokow,pulsRytmu,bladRytmu,blyskLewy,blyskPrawy,metryBiegu;
    BraxObozPlan.ProbaTreningowa proba;
    const float StageSeconds=16f, BeltAcceleration=.50f, RunnerAcceleration=2.4f, PaceTolerance=.36f;
    const float HoldTolerance=.46f, CorrectionSeconds=.65f, DriftScale=.38f;
    const float StartGraceSeconds=4f, ChangeGraceSeconds=2f;
    // Alternating walking and running intervals; fractions interpolate within each gait range.
    static readonly float[] PaceStages={.25f,.75f,.30f,.90f,.48f,.65f,.15f,.84f};
    float WalkSpeed=>brax?brax.Chod/K:1.37f;
    float RunSpeed=>brax?brax.Bieg/K:4.2f;
    float GaitThreshold=>Mathf.Min(WalkSpeed*1.85f,(WalkSpeed+RunSpeed)*.5f);
    float MaxSpeed=>Mathf.Max(.1f,RunSpeed);
    bool InTempo=>running&&tempoLocked;
    float SafeTolerance=>tempoLocked?HoldTolerance:PaceTolerance;
    float Pace01(float speed)=>Mathf.Clamp01(speed/MaxSpeed);
    float TempoDla(float speed)=>(float)BraxObozRytmKrokow.TempoBiezni(speed,GaitThreshold,MaxSpeed);
    Vector3 exit;
    bool running, widokMonitora;
    const float K=BraxObozZawodnik.K;
    Vector3 Center=>transform.TransformPoint(beltCenter);
    Vector3 Forward=>transform.TransformDirection(beltForward).normalized;
    Vector3 Right=>transform.TransformDirection(beltRight).normalized;
    void OnEnable(){BraxInterakcje.Dodaj(this);}
    void OnDisable(){BraxInterakcje.Usun(this);if(active==this)Stop();}
    void OnDestroy()
    {
        foreach(var m in planes)if(m)Destroy(m);
        if(beltMat)Destroy(beltMat);
        if(screenMat)Destroy(screenMat);
        if(displayMat)Destroy(displayMat);
        if(rubber)Destroy(rubber);
        if(display!=null&&display.Numbers)Destroy(display.Numbers);
    }
    void Start()
    {
        if(beltLength<.7f*K||beltWidth<.25f*K||Forward.sqrMagnitude<.9f)
        {enabled=false;Debug.LogError("BRAX_CAMP_TREADMILL missing belt");return;}
        display=new BraxObozMonitor();
        UpdateMonitor(true);
        Shader shader=surfaceShader?surfaceShader:Shader.Find("Unlit/Texture");
        if(!shader){Debug.LogWarning("BRAX_CAMP_TREADMILL display available in HUD only");return;}
        rubber=new Texture2D(64,128,TextureFormat.RGB24,true);rubber.wrapMode=TextureWrapMode.Repeat;rubber.filterMode=FilterMode.Bilinear;
        for(int y=0;y<128;y++)for(int x=0;x<64;x++)
        {
            float n=.075f+.025f*Mathf.PerlinNoise(x*.35f,y*.35f)+(y%16<2?.035f:0f);
            rubber.SetPixel(x,y,new Color(n,n,n));
        }
        rubber.Apply(true,true);
        beltMat=new Material(shader){mainTexture=rubber};
        beltMat.mainTextureScale=new Vector2(3f,beltLength/(.18f*K));
        Quad("Ruchoma gumowa taśma",Center+Vector3.up*.003f*K,Right,Forward,beltWidth,beltLength,beltMat);
        if(!monitor || screenWidth<.1f*K || screenHeight<.075f*K)
        {Debug.LogWarning("BRAX_CAMP_TREADMILL check screen binding");return;}
        Vector3 sr=transform.TransformDirection(screenRight).normalized,su=transform.TransformDirection(screenUp).normalized;
        Vector3 sc=transform.TransformPoint(screenCenter),normal=-Vector3.Cross(sr,su).normalized;
        if(Vector3.Dot(normal,Center-sc)<0f && Vector3.Dot(normal,Vector3.up)<0f){sr=-sr;normal=-normal;}
        screenMat=new Material(shader){mainTexture=monitor};
        Quad("BRAXHORN CAMP · monitor",sc+normal*.003f*K,sr,su,screenWidth,screenHeight,screenMat);
        var alpha=displayShader?displayShader:Shader.Find("Unlit/Transparent");
        if(alpha)
        {
            displayMat=new Material(alpha){mainTexture=display.Numbers};
            Quad("Wskazania",sc+normal*.005f*K,sr,su,screenWidth,screenHeight,displayMat);
        }
        else Debug.LogWarning("BRAX_CAMP_TREADMILL missing transparent overlay shader");
    }
    GameObject Quad(string name,Vector3 c,Vector3 right,Vector3 up,float width,float height,Material mat)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,true);o.transform.position=c;o.transform.rotation=Quaternion.LookRotation(Vector3.Cross(right,up),up);
        var mesh=new Mesh{name=name};planes.Add(mesh);mesh.vertices=new[]{new Vector3(-width/2,-height/2,0),new Vector3(width/2,-height/2,0),new Vector3(width/2,height/2,0),new Vector3(-width/2,height/2,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();
        o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o;
    }
    public string Kontekst(Vector3 p)
    {
        if(!enabled||display==null||Trwa||!gracz||!gracz.ready||gracz.Paused||!brax||!brax.Gotowy||brax.Przejete||brax.Zajete||gracz.seat||gracz.vessel||gracz.autoGracza||BraxMinigra.Trwa||BraxObozCwiczenie.Trwa||BraxObozWahadlo.Trwa||BraxObozWalka.Trwa)return "";
        Vector3 d=p-Center;d.y=0f;
        float x=Mathf.Abs(Vector3.Dot(d,Right)),z=Vector3.Dot(d,Forward);
        return Mathf.Abs(p.y-Center.y)<.95f*K && x<beltWidth*.5f+.90f*K && z> -beltLength*.5f-.95f*K && z<beltLength*.5f+.30f*K?"TRENUJ · BIEŻNIA":"";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        proba=new BraxObozPlan.ProbaTreningowa(BraxLigaTabela.Proba.Bieznia);
        if(BraxObozInstrukcja.Przed(this,gracz,BraxObozInstrukcja.Typ.Bieznia,
            ()=>Wykonaj(gracz.transform.position),proba.Punktowana))return true;
        if(proba.Punktowana&&!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        metryBiegu=0f;
        exit=p;exitRotation=gracz.transform.rotation;kadr.Reset();brax.WrocDoSwobodnegoRuchu();
        gracz.TravelTo(Center+Vector3.up*.015f*K,Quaternion.LookRotation(-Forward).eulerAngles.y);
        active=this;widokMonitora=true;brax.NaBiezni=true;brax.BezPrzesuniecia=true;gracz.body.enabled=false;
        czekaNaKrok=tempoLocked=false;running=false;beltSpeed=runnerSpeed=seconds=metres=kcal=position=targetBeltSpeed=stageRemaining=matchedSeconds=phase=outsideTempo=0f;stage=0;
        rytm.Reset();czasKrokow=pulsRytmu=bladRytmu=blyskLewy=blyskPrawy=0f;
        if(beltMat)beltMat.mainTextureOffset=Vector2.zero;UpdateMonitor(true);return true;
    }
    public static bool Steruj(BraxGymPlayer player,Vector2 pominiete,float dt)
    {
        if(!active||active.gracz!=player)return false;
        active.Tick(Mathf.Max(0f,dt));return true;
    }
    public static void Przerwij(BraxGymPlayer player){if(active&&active.gracz==player)active.Stop();}
#if UNITY_EDITOR
    // Replay the same START, alternating taps and STOP as the on-screen controls.
    // Never set the belt speed, the measured time or the journal from a review.
    public Vector3 PodejscieDoProby => Center-Forward*(beltLength*.5f+.42f*K);
    public static void KrokKontroli(ref float nastepny)
    {
        if(!active || active.gracz.Paused)return;
        if(!active.running){active.Begin();nastepny=Time.time;}
        if(active.matchedSeconds>=10f){active.Stop();return;}
        if(Time.time<nastepny)return;
        active.NacisnijKrok(active.rytm.NastepnaStrona);
        nastepny+=1f/Mathf.Max(.5f,active.TempoDla(active.targetBeltSpeed));
    }
#endif
    public static void Pauza(BraxGymPlayer player)
    {
        if(active&&active.gracz==player&&active.running)
        {active.czekaNaKrok=true;active.rytm.WyczyscRytm();}
    }
    float StageSpeed(int index)
    {
        float walk=WalkSpeed,run=RunSpeed,threshold=GaitThreshold;
        float f=PaceStages[index%PaceStages.Length];
        // Measured existing walk and run clips define the gait boundary.
        // Leave acceleration reserve for the player's cadence correction.
        return index%2==0
            ?Mathf.Lerp(walk*.65f,Mathf.Min(walk*1.35f,threshold-.15f),f)
            :Mathf.Lerp(threshold+.18f,Mathf.Max(threshold+.18f,run*.88f),f);
    }
    void Begin()
    {
        running=true;widokMonitora=false;stage=0;stageRemaining=StageSeconds;
        targetBeltSpeed=StageSpeed(stage);
        beltSpeed=runnerSpeed=outsideTempo=0f;tempoLocked=false;
        // START arms the exercise. The first deliberate LEFT tap starts time;
        // there is no axis-dependent dead-man input or held-button throttle.
        rytm.Reset();czasKrokow=pulsRytmu=0f;
        czekaNaKrok=true;startGrace=StartGraceSeconds;nextRefresh=0f;
        Debug.Log("BRAX_CAMP_TREADMILL start target="+targetBeltSpeed);
        UpdateMonitor();
    }
    void NacisnijKrok(int strona)
    {
        if(!running||!gracz||gracz.Paused)return;
        if(rytm.Nacisnij(strona,czasKrokow))
        {
            if(czekaNaKrok){czekaNaKrok=false;outsideTempo=0f;startGrace=Mathf.Max(startGrace,ChangeGraceSeconds);}
            if(strona==0)blyskLewy=Time.unscaledTime+.13f;else blyskPrawy=Time.unscaledTime+.13f;
        }
        else bladRytmu=Time.unscaledTime+.45f;
    }
    void Tick(float dt)
    {
        if(gracz.Paused)return;
        if(!running){brax.RuchBiezni(0f,dt);return;}
        czasKrokow+=dt;
        if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))NacisnijKrok(0);
        if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))NacisnijKrok(1);
        if(czekaNaKrok){brax.RuchBiezni(0f,dt);return;}
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.02f));
        float step=dt/steps;
        for(int i=0;i<steps;i++)
        {
            stageRemaining-=step;
            if(stageRemaining<=0f)
            {
                stage++;stageRemaining+=StageSeconds;targetBeltSpeed=StageSpeed(stage);
                startGrace=Mathf.Max(startGrace,ChangeGraceSeconds);
                outsideTempo=0f;
                Debug.Log("BRAX_CAMP_TREADMILL interval "+stage+" target="+targetBeltSpeed);
            }
            // Independent, automatically changing treadmill speed.
            beltSpeed=Mathf.MoveTowards(beltSpeed,targetBeltSpeed,BeltAcceleration*step);
            double tempo=rytm.Tempo(czasKrokow-dt+(i+1)*step);
            float runnerTarget=(float)BraxObozRytmKrokow.PredkoscBiezni(tempo,GaitThreshold,MaxSpeed);
            runnerSpeed=Mathf.MoveTowards(runnerSpeed,runnerTarget,RunnerAcceleration*step);
            pulsRytmu=Mathf.Repeat(pulsRytmu+TempoDla(beltSpeed)*step,1f);
            startGrace=Mathf.Max(0f,startGrace-step);
            // The displayed green zone is the actual safe range. Staying green
            // cannot accumulate a hidden failure from a small permitted error.
            float error=runnerSpeed-beltSpeed;
            // A wider exit band prevents rapid green/red flicker from tiny
            // finger timing changes. HUD and the physical safety band share it.
            tempoLocked=Mathf.Abs(error)<=(tempoLocked?HoldTolerance:PaceTolerance);
            if(InTempo)position=Mathf.MoveTowards(position,0f,.35f*K*step);
            if(InTempo)outsideTempo=0f;
            else
            {
                outsideTempo+=step;
                if(startGrace>0f)position=Mathf.MoveTowards(position,0f,.35f*K*step);
                // Brief rhythm corrections are a warning before physical drift.
                else if(outsideTempo>CorrectionSeconds)
                    position+=Mathf.Sign(error)*Mathf.Max(0f,Mathf.Abs(error)-PaceTolerance)*K*step*DriftScale;
            }
            if(position< -beltLength*.36f||position>beltLength*.26f)
            {
                BraxSport.Pokaz(error<0f?"BIEŻNIA · ZA WOLNO":"BIEŻNIA · ZA SZYBKO",2f);Stop();return;
            }
            seconds+=step;metres+=beltSpeed*step;kcal=metres*.065f;
            if(InTempo)matchedSeconds+=step;
            phase=Mathf.Repeat(phase+beltSpeed*step/.18f,1f);
        }
        gracz.transform.position=Center+Forward*position+Vector3.up*.015f*K;
        brax.RuchBiezni(runnerSpeed,dt);
        if(beltMat)beltMat.mainTextureOffset=new Vector2(0f,phase);
        if(runnerSpeed>GaitThreshold)metryBiegu+=runnerSpeed*dt;
        UpdateMonitor();
    }
    void UpdateMonitor(bool force=false)
    {
        if(display==null||(!force&&seconds<nextRefresh))return;
        nextRefresh=seconds+.08f;
        display.Refresh(beltSpeed,seconds,metres,kcal,running,InTempo,
            Pace01(beltSpeed-SafeTolerance),Pace01(beltSpeed+SafeTolerance),Pace01(runnerSpeed));
    }
    void LateUpdate()
    {
        if(active!=this||!gracz||!gracz.view||gracz.Paused)return;
        Vector3 centre=Center+Vector3.up*1.04f*K;
        Bounds frame=new Bounds(centre,new Vector3(1.15f,2.18f,1.15f)*K);
        frame.Encapsulate(Center-Forward*beltLength*.55f);
        frame.Encapsulate(Center+Forward*beltLength*.55f);
        frame.Encapsulate(transform.TransformPoint(screenCenter));
        kadr.Show(gracz,frame,Right-Forward*.44f+Vector3.up*.19f,transform,.75f,usableGui:WolnyObszarKamery);
    }
    // Keep the controls clear of the game's pause button at top right.
    static Rect CancelButton(Rect r,float h)=>new Rect(r.xMax-h*.49f,r.yMin+h*.035f,h*.29f,h*.09f);
    static Rect StartButton(Rect r,float h)=>new Rect(r.center.x-h*.16f,r.yMax-h*.18f,h*.32f,h*.13f);
    static Rect StepButton(Rect r,float h,int strona)=>new Rect(strona==0?r.xMin+h*.065f:r.xMax-h*.415f,r.yMax-h*.285f,h*.35f,h*.19f);
    public static bool ZajmujeDotyk(Vector2 p)
    {
        if(!active)return false;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.width,r.height);
        return BraxDotyk.W(p,MonitorButton(r,h))||BraxDotyk.W(p,CancelButton(r,h))||
            (active.running?BraxDotyk.W(p,StepButton(r,h,0))||BraxDotyk.W(p,StepButton(r,h,1)):BraxDotyk.W(p,StartButton(r,h)));
    }
    static Rect MonitorButton(Rect r,float h)=>new Rect(r.xMax-h*.36f,r.yMin+h*.18f,h*.32f,h*.10f);
    Rect MonitorRect(Rect r,float h)
    {
        float w=widokMonitora?Mathf.Min(h*(r.width<1.5f*h?.56f:.82f),r.width-.42f*h):Mathf.Min(.49f*h,r.width*.34f);
        if(w<.40f*h)w=Mathf.Min(r.width-.42f*h,.62f*h);
        return new Rect(widokMonitora&&r.width>w+.84f*h?r.center.x-w/2:r.x+.025f*h,r.y+.028f*h,w,w*.75f);
    }
    Rect PanelRect(Rect r,float h)
    {
        float width=Mathf.Min(r.width-.79f*h,h*.96f);
        return r.width<1.5f*h?new Rect(r.x+.02f*h,r.yMax-.52f*h,r.width-.04f*h,.21f*h):
            new Rect(r.center.x-width*.5f,r.yMax-(running?.24f:.40f)*h,width,.21f*h);
    }
    Rect safeKadru,wolnePoleKadru;
    int stanHudKadru=-1;
    public Rect WolnyObszarKamery
    {
        get
        {
            var r=BraxGui.BezpiecznyProstokat();int state=(running?1:0)|(widokMonitora?2:0);
            if(stanHudKadru==state&&safeKadru==r)return wolnePoleKadru;
            float h=Mathf.Min(r.width,r.height),pad=.015f*h;
            BraxObozKadrGeometria.Window Block(Rect q)=>new BraxObozKadrGeometria.Window(q.xMin-pad,q.yMin-pad,q.xMax+pad,q.yMax+pad);
            var blocks=new System.Collections.Generic.List<BraxObozKadrGeometria.Window>{
                Block(MonitorRect(r,h)),Block(PanelRect(r,h)),Block(CancelButton(r,h)),Block(MonitorButton(r,h)),
                Block(new Rect(r.x,r.y,r.width,.12f*h))};
            if(running){blocks.Add(Block(StepButton(r,h,0)));blocks.Add(Block(StepButton(r,h,1)));}
            else blocks.Add(Block(StartButton(r,h)));
            var free=BraxObozKadrGeometria.LargestFree(new BraxObozKadrGeometria.Window(r.xMin+pad,r.yMin+pad,r.xMax-pad,r.yMax-pad),blocks.ToArray());
            wolnePoleKadru=Rect.MinMaxRect(free.Left,free.Bottom,free.Right,free.Top);safeKadru=r;stanHudKadru=state;
            return wolnePoleKadru;
        }
    }
    static void Button(Rect r,string label,float h,bool primary=false)
    {
        BraxGui.Pigulka(r,primary?BraxGui.AkcentCiemny:BraxGui.Panel);
        BraxObozPodpowiedzi.Klawisz(r,label,BraxGui.Styl(Mathf.RoundToInt(h*(primary?.037f:.028f)),true,TextAnchor.MiddleCenter),Color.white);
    }
    void OnGUI()
    {
        if(active!=this||!gracz||gracz.Paused)return;
        GUI.depth=-2;
        BraxObozPodpowiedzi.Rysuj(this);
        var r=BraxGui.BezpiecznyProstokat();
        float h=Mathf.Min(r.width,r.height);
        Rect screen=MonitorRect(r,h);
        if(BraxObozPodpowiedzi.Widoczne&&Event.current.type==EventType.Repaint)
        {
            BraxGui.Prostokat(screen,Color.black);
            BraxGui.Tekstura(screen,monitor,Color.white);
            BraxGui.Tekstura(screen,display.Numbers,Color.white);
        }
        string hint=InTempo?"UTRZYMUJ RYTM":runnerSpeed<beltSpeed?"KLIKAJ SZYBCIEJ":"KLIKAJ WOLNIEJ";
        string status=!running?"START · POTEM LEWY / PRAWY":hint+" · ZMIANA ZA "+Mathf.CeilToInt(stageRemaining)+" s";
        bool preview=running&&stageRemaining<=4f;
        float next=StageSpeed(stage+1);
        if(preview)status="ZA "+Mathf.CeilToInt(stageRemaining)+" s · "+(next>GaitThreshold?"BIEG":"CHÓD")+" · "+TempoDla(next).ToString("0.0")+" KROKU/s";
        if(running&&startGrace>0f&&!InTempo)status="DOPASUJ RYTM · "+hint;
        if(running&&Time.unscaledTime<bladRytmu)status="NAPRZEMIENNIE · TERAZ "+(rytm.NastepnaStrona==0?"LEWY":"PRAWY");
        if(czekaNaKrok)status=seconds<=0f?"LEWY · ZACZNIJ RYTM":"LEWY · WZNÓW RYTM";
        var panel=PanelRect(r,h);
        if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(panel,BraxGui.Panel);
        var style=BraxGui.Styl(Mathf.RoundToInt(h*.025f),true,TextAnchor.MiddleCenter);
        BraxObozPodpowiedzi.Tekst(new Rect(panel.x,panel.y+.008f*h,panel.width,.044f*h),status,style,Color.white);
        string speeds=running?(beltSpeed>GaitThreshold?"BIEG ":"CHÓD ")+(beltSpeed*3.6f).ToString("0.0")+" · TY "+(runnerSpeed*3.6f).ToString("0.0")+" km/h":"BIAŁY ZNACZNIK W ZIELONYM POLU";
        BraxObozPodpowiedzi.Tekst(new Rect(panel.x,panel.y+.051f*h,panel.width,.04f*h),speeds,style,BraxGui.Biel);
        float celRytmu=TempoDla(running&&!czekaNaKrok?beltSpeed:StageSpeed(stage));
        string rytmy="RYTM "+rytm.Tempo(czasKrokow).ToString("0.0")+" / CEL "+celRytmu.ToString("0.0")+" KROKU/s";
        BraxObozPodpowiedzi.Tekst(new Rect(panel.x,panel.y+.091f*h,panel.width,.04f*h),rytmy,style,BraxGui.Biel);
        Rect bar=new Rect(panel.x+panel.width*.12f,panel.y+.148f*h,panel.width*.76f,.028f*h);
        BraxGui.Prostokat(bar,BraxGui.Ciemny);
        float speed=running?beltSpeed:StageSpeed(0);
        float lo=Pace01(speed-SafeTolerance),hi=Pace01(speed+SafeTolerance);
        BraxGui.Prostokat(new Rect(bar.x+bar.width*lo,bar.y,(hi-lo)*bar.width,bar.height),new Color(.20f,.8f,.32f));
        if(preview)
            BraxGui.Prostokat(new Rect(bar.x+bar.width*Pace01(next)-.008f*h,bar.yMax+.008f*h,.016f*h,.012f*h),BraxGui.Akcent);
        BraxGui.Prostokat(new Rect(bar.x+bar.width*Pace01(runnerSpeed)-.004f*h,bar.y-.008f*h,.008f*h,.044f*h),Color.white);
        var button=running?CancelButton(r,h):StartButton(r,h);var toggle=MonitorButton(r,h);var cancel=CancelButton(r,h);
        Button(button,running?"STOP":"START",h,true);
        Button(toggle,widokMonitora?"ZAWODNIK":"MONITOR",h);
        if(!running)Button(cancel,"WYJDŹ",h);
        if(running)
            for(int strona=0;strona<2;strona++)
            {
                var key=StepButton(r,h,strona);bool nastepny=rytm.NastepnaStrona==strona;
                bool blysk=Time.unscaledTime<(strona==0?blyskLewy:blyskPrawy);
                bool takt=nastepny&&(czekaNaKrok||pulsRytmu<.18f);
                BraxGui.Pigulka(key,blysk?BraxGui.Akcent:nastepny?BraxGui.AkcentCiemny:BraxGui.Panel);
                BraxObozPodpowiedzi.Klawisz(new Rect(key.x,key.y,key.width,key.height*.63f),strona==0?"LEWY":"PRAWY",
                    BraxGui.Styl(Mathf.RoundToInt(h*.036f),true,TextAnchor.MiddleCenter),Color.white);
                BraxObozPodpowiedzi.Tekst(new Rect(key.x,key.y+key.height*.60f,key.width,key.height*.34f),
                    nastepny?(takt?"TERAZ":"TRZYMAJ RYTM"):"PUŚĆ I ZMIEŃ",style,Color.white);
                if(takt)BraxGui.Prostokat(new Rect(key.x+.025f*h,key.yMax-.012f*h,key.width-.05f*h,.006f*h),BraxGui.Akcent);
                if(BraxDotyk.Klik(key))NacisnijKrok(strona);
            }
        if(BraxDotyk.Klik(toggle))widokMonitora=!widokMonitora;
        if(BraxDotyk.Klik(button)){if(running)Stop();else Begin();return;}
        if(!running&&BraxDotyk.Klik(cancel))Stop();
    }
    void Stop()
    {
        if(active!=this)return;
        active=null;running=false;czekaNaKrok=tempoLocked=false;beltSpeed=runnerSpeed=0f;UpdateMonitor(true);
        if(brax){brax.NaBiezni=false;brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();}
        if(gracz){gracz.transform.rotation=exitRotation;gracz.body.enabled=true;gracz.TravelTo(exit);gracz.PrzywrocPoBiezni();}
        if(!proba.Punktowana)return;
        if(seconds>=10f)
        {
            BraxObozPlan.Bieg(metryBiegu);
            BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Bieznia,Mathf.FloorToInt(100f*matchedSeconds));
            BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
            BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,Mathf.Min(6f,metres/30f)*Mathf.Clamp01(matchedSeconds/seconds));
        }
    }
}
