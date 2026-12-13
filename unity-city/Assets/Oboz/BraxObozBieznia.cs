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
    Texture2D rubber;
    float nextRefresh;
    Quaternion exitRotation;
    float beltSpeed,runnerSpeed,seconds,metres,kcal,phase,position,startGrace;
    float targetBeltSpeed,stageRemaining,matchedSeconds;
    int stage;
    bool czekaNaJoystick;
    const float StageSeconds=12f, BeltAcceleration=.50f, RunnerAcceleration=3f, PaceTolerance=.20f;
    // Alternating walking and running intervals; fractions interpolate within each gait range.
    static readonly float[] PaceStages={.25f,.75f,.30f,.90f,.48f,.65f,.15f,.84f};
    float WalkSpeed=>brax?brax.Chod/K:1.37f;
    float RunSpeed=>brax?brax.Bieg/K:4.2f;
    float GaitThreshold=>Mathf.Min(WalkSpeed*1.85f,(WalkSpeed+RunSpeed)*.5f);
    float MaxSpeed=>Mathf.Max(.1f,RunSpeed);
    bool InTempo=>running&&Mathf.Abs(runnerSpeed-beltSpeed)<=PaceTolerance;
    float Pace01(float speed)=>Mathf.Clamp01(speed/MaxSpeed);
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
        if(!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        exit=p;exitRotation=gracz.transform.rotation;kadr.Reset();brax.WrocDoSwobodnegoRuchu();
        gracz.TravelTo(Center+Vector3.up*.015f*K,Quaternion.LookRotation(-Forward).eulerAngles.y);
        active=this;widokMonitora=true;brax.NaBiezni=true;brax.BezPrzesuniecia=true;gracz.body.enabled=false;
        czekaNaJoystick=false;running=false;beltSpeed=runnerSpeed=seconds=metres=kcal=position=targetBeltSpeed=stageRemaining=matchedSeconds=phase=0f;stage=0;
        if(beltMat)beltMat.mainTextureOffset=Vector2.zero;UpdateMonitor(true);return true;
    }
    public static bool Steruj(BraxGymPlayer player,Vector2 joystick,float dt)
    {
        if(!active||active.gracz!=player)return false;
        active.Tick(joystick,Mathf.Max(0f,dt));return true;
    }
    public static void Przerwij(BraxGymPlayer player){if(active&&active.gracz==player)active.Stop();}
    public static void Pauza(BraxGymPlayer player)
    {
        if(active&&active.gracz==player&&active.running)active.czekaNaJoystick=true;
    }
    float StageSpeed(int index)
    {
        float walk=WalkSpeed,run=RunSpeed,threshold=GaitThreshold;
        float f=PaceStages[index%PaceStages.Length];
        // Measured existing walk and run clips define the gait boundary.
        // Leave acceleration reserve for the player's joystick correction.
        return index%2==0
            ?Mathf.Lerp(walk*.65f,Mathf.Min(walk*1.35f,threshold-.15f),f)
            :Mathf.Lerp(threshold+.18f,Mathf.Max(threshold+.18f,run*.88f),f);
    }
    void Begin()
    {
        running=true;widokMonitora=false;stage=0;stageRemaining=StageSeconds;
        targetBeltSpeed=StageSpeed(stage);
        beltSpeed=runnerSpeed=0f;startGrace=2f;nextRefresh=0f;
        Debug.Log("BRAX_CAMP_TREADMILL start target="+targetBeltSpeed);
        UpdateMonitor();
    }
    void Tick(Vector2 joy,float dt)
    {
        if(!running){brax.RuchBiezni(0f,dt);return;}
        if(!Application.isMobilePlatform)
        {
            if(Input.GetKey(KeyCode.W))joy.y=Mathf.Max(joy.y,.5f);
            if(Input.GetKey(KeyCode.LeftShift)&&Input.GetKey(KeyCode.W))joy.y=1f;
        }
        float input=Mathf.Clamp01((joy.y-.08f)/.92f);
        // Pause drops touch ownership. Wait for a fresh deliberate vertical
        // input before letting the belt take the runner off the rear edge.
        if(czekaNaJoystick)
        {
            if(input<=0f)return;
            czekaNaJoystick=false;
            startGrace=Mathf.Max(startGrace,1f);
        }
        float runnerTarget=input*MaxSpeed; // Joystick affects Brax only.
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.02f));
        float step=dt/steps;
        for(int i=0;i<steps;i++)
        {
            stageRemaining-=step;
            if(stageRemaining<=0f)
            {
                stage++;stageRemaining+=StageSeconds;targetBeltSpeed=StageSpeed(stage);
                Debug.Log("BRAX_CAMP_TREADMILL interval "+stage+" target="+targetBeltSpeed);
            }
            // Independent, automatically changing treadmill speed.
            beltSpeed=Mathf.MoveTowards(beltSpeed,targetBeltSpeed,BeltAcceleration*step);
            runnerSpeed=Mathf.MoveTowards(runnerSpeed,runnerTarget,RunnerAcceleration*step);
            startGrace=Mathf.Max(0f,startGrace-step);
            // The displayed green zone is the actual safe range. Staying green
            // cannot accumulate a hidden failure from a small permitted error.
            float error=runnerSpeed-beltSpeed;
            if(InTempo)position=Mathf.MoveTowards(position,0f,.35f*K*step);
            else position+=Mathf.Sign(error)*Mathf.Max(0f,Mathf.Abs(error)-PaceTolerance)*K*step;
            if(startGrace>0f)position=Mathf.Clamp(position,-beltLength*.28f,beltLength*.20f);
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
        if(runnerSpeed>GaitThreshold)BraxObozPlan.Bieg(runnerSpeed*dt);
        UpdateMonitor();
    }
    void UpdateMonitor(bool force=false)
    {
        if(display==null||(!force&&seconds<nextRefresh))return;
        nextRefresh=seconds+.08f;
        display.Refresh(beltSpeed,seconds,metres,kcal,running,InTempo,
            Pace01(beltSpeed-PaceTolerance),Pace01(beltSpeed+PaceTolerance),Pace01(runnerSpeed));
    }
    void LateUpdate()
    {
        if(active!=this||!gracz||!gracz.view||gracz.Paused)return;
        Vector3 centre=Center+Vector3.up*1.04f*K;
        Bounds frame=new Bounds(centre,new Vector3(1.15f,2.18f,1.15f)*K);
        frame.Encapsulate(Center-Forward*beltLength*.55f);
        frame.Encapsulate(Center+Forward*beltLength*.55f);
        frame.Encapsulate(transform.TransformPoint(screenCenter));
        kadr.Show(gracz,frame,Right-Forward*.44f+Vector3.up*.19f,transform,.75f);
    }
    // Keep the controls clear of the game's pause button at top right.
    static Rect CancelButton(Rect r,float h)=>new Rect(r.xMax-h*.49f,r.yMin+h*.035f,h*.29f,h*.09f);
    static Rect StartButton(Rect r,float h)=>new Rect(r.xMax-h*.36f,r.yMax-h*.18f,h*.32f,h*.13f);
    public static bool ZajmujeDotyk(Vector2 p)
    {
        if(!active)return false;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(r.width,r.height);
        return BraxDotyk.W(p,MonitorButton(r,h))||BraxDotyk.W(p,StartButton(r,h))||
            (!active.running&&BraxDotyk.W(p,CancelButton(r,h)));
    }
    static Rect MonitorButton(Rect r,float h)=>new Rect(r.xMax-h*.36f,r.yMin+h*.18f,h*.32f,h*.10f);
    static void Button(Rect r,string label,float h,bool primary=false)
    {
        BraxGui.Pigulka(r,primary?BraxGui.AkcentCiemny:BraxGui.Panel);
        BraxGui.Napis(r,label,BraxGui.Styl(Mathf.RoundToInt(h*(primary?.037f:.028f)),true,TextAnchor.MiddleCenter),Color.white);
    }
    void OnGUI()
    {
        if(active!=this||!gracz||gracz.Paused)return;
        GUI.depth=-2;
        var r=BraxGui.BezpiecznyProstokat();
        float h=Mathf.Min(r.width,r.height);
        float w=widokMonitora?Mathf.Min(h*.94f,r.width-.84f*h):Mathf.Min(.49f*h,r.width*.34f);
        if(w<.40f*h)w=Mathf.Min(r.width-.42f*h,.62f*h);
        Rect screen=new Rect(widokMonitora&&r.width>w+.84f*h?r.center.x-w/2:r.x+.025f*h,r.y+.028f*h,w,w*.75f);
        if(Event.current.type==EventType.Repaint)
        {
            BraxGui.Prostokat(screen,Color.black);
            BraxGui.Tekstura(screen,monitor,Color.white);
            BraxGui.Tekstura(screen,display.Numbers,Color.white);
        }
        string hint=InTempo?"UTRZYMUJ":runnerSpeed<beltSpeed?"PRZYSPIESZ":"ZWOLNIJ";
        string status=!running?"START  ·  TEMPO USTAWIASZ JOYSTICKIEM":hint+
            "  ·  ZMIANA ZA "+Mathf.CeilToInt(stageRemaining)+" s";
        bool preview=running&&stageRemaining<=3f;
        float next=StageSpeed(stage+1);
        if(preview)status=hint+"  · ZA "+Mathf.CeilToInt(stageRemaining)+" s  ·  "+(next>GaitThreshold?"BIEG":"CHÓD")+"  "+(next*3.6f).ToString("0.0")+" km/h";
        if(czekaNaJoystick)status="WYCHYL JOYSTICK, ABY WZNOWIĆ";
        float panelWidth=Mathf.Min(r.width-.79f*h,h*.96f);
        var panel=new Rect(r.center.x-panelWidth*.5f,r.yMax-.20f*h,panelWidth,.17f*h);
        if(r.width<1.5f*h)panel=new Rect(r.x+.02f*h,r.yMax-.46f*h,r.width-.04f*h,.16f*h);
        BraxGui.Pigulka(panel,BraxGui.Panel);
        var style=BraxGui.Styl(Mathf.RoundToInt(h*.026f),true,TextAnchor.MiddleCenter);
        BraxGui.Napis(new Rect(panel.x,panel.y+.01f*h,panel.width,.045f*h),status,style,Color.white);
        string speeds=running?(beltSpeed>GaitThreshold?"BIEG ":"CHÓD ")+(beltSpeed*3.6f).ToString("0.0")+"   ·   BRAX "+(runnerSpeed*3.6f).ToString("0.0")+" km/h":"BIAŁY ZNACZNIK W ZIELONYM POLU";
        BraxGui.Napis(new Rect(panel.x,panel.y+.054f*h,panel.width,.043f*h),speeds,style,BraxGui.Biel);
        Rect bar=new Rect(panel.x+panel.width*.12f,panel.y+.108f*h,panel.width*.76f,.028f*h);
        BraxGui.Prostokat(bar,BraxGui.Ciemny);
        float speed=running?beltSpeed:StageSpeed(0);
        float lo=Pace01(speed-PaceTolerance),hi=Pace01(speed+PaceTolerance);
        BraxGui.Prostokat(new Rect(bar.x+bar.width*lo,bar.y,(hi-lo)*bar.width,bar.height),new Color(.20f,.8f,.32f));
        if(preview)
            BraxGui.Prostokat(new Rect(bar.x+bar.width*Pace01(next)-.008f*h,bar.yMax+.008f*h,.016f*h,.012f*h),BraxGui.Akcent);
        BraxGui.Prostokat(new Rect(bar.x+bar.width*Pace01(runnerSpeed)-.004f*h,bar.y-.008f*h,.008f*h,.044f*h),Color.white);
        var button=StartButton(r,h);var toggle=MonitorButton(r,h);var cancel=CancelButton(r,h);
        Button(button,running?"STOP":"START",h,true);
        Button(toggle,widokMonitora?"ZAWODNIK":"MONITOR",h);
        if(!running)Button(cancel,"WYJDŹ",h);
        if(BraxDotyk.Klik(toggle))widokMonitora=!widokMonitora;
        if(BraxDotyk.Klik(button)){if(running)Stop();else Begin();return;}
        if(!running&&BraxDotyk.Klik(cancel))Stop();
    }
    void Stop()
    {
        if(active!=this)return;
        active=null;running=false;beltSpeed=runnerSpeed=0f;UpdateMonitor(true);
        if(brax){brax.NaBiezni=false;brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();}
        if(gracz){gracz.transform.rotation=exitRotation;gracz.body.enabled=true;gracz.TravelTo(exit);gracz.PrzywrocPoBiezni();}
        if(seconds>=10f){BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Bieznia,Mathf.RoundToInt(100f*matchedSeconds));BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,Mathf.Min(6f,metres/30f)*Mathf.Clamp01(matchedSeconds/seconds));}
    }
}
