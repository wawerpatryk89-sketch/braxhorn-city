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
    Material beltMat,screenMat;
    Texture2D rubber;
    TextMesh speedText,timeText,distanceText,calorieText;
    readonly Transform[] segments=new Transform[13];
    readonly Material[] segmentMats=new Material[13];
    Material zoneMat,markerMat;
    Transform zoneMarker,runnerMarker;
    Vector3 monitorOrigin,monitorRight,zoneBaseScale;
    float beltSpeed,runnerSpeed,seconds,metres,kcal,phase,position,startGrace;
    float targetBeltSpeed,stageRemaining,matchedSeconds;
    int stage;
    const float StageSeconds=12f, BeltAcceleration=.50f, RunnerAcceleration=3f, PaceTolerance=.20f;
    // Alternating walking and running intervals; fractions interpolate within each gait range.
    static readonly float[] PaceStages={.25f,.75f,.30f,.90f,.48f,.65f,.15f,.84f};
    float WalkSpeed=>brax?brax.Chod/K:1.37f;
    float RunSpeed=>brax?brax.Bieg/K:4.2f;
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
    void OnDestroy(){if(beltMat)Destroy(beltMat);if(screenMat)Destroy(screenMat);if(rubber)Destroy(rubber);foreach(var m in segmentMats)if(m)Destroy(m);if(zoneMat)Destroy(zoneMat);if(markerMat)Destroy(markerMat);}
    void Start()
    {
        if(!monitor||beltLength<.7f*K||beltWidth<.25f*K||screenWidth<.12f*K||screenHeight<.1f*K){enabled=false;Debug.LogError("BRAX_CAMP_TREADMILL missing measured geometry or monitor");return;}
        Shader shader=Shader.Find("Unlit/Texture");
        if(!shader){enabled=false;Debug.LogError("BRAX_CAMP_TREADMILL missing monitor shader");return;}
        rubber=new Texture2D(64,128,TextureFormat.RGB24,true);rubber.wrapMode=TextureWrapMode.Repeat;rubber.filterMode=FilterMode.Bilinear;
        for(int y=0;y<128;y++)for(int x=0;x<64;x++)
        {
            float n=.075f+.025f*Mathf.PerlinNoise(x*.35f,y*.35f)+(y%16<2?.035f:0f);
            rubber.SetPixel(x,y,new Color(n,n,n));
        }
        rubber.Apply(true,false);
        beltMat=new Material(shader){mainTexture=rubber};
        beltMat.mainTextureScale=new Vector2(3f,beltLength/(.18f*K));
        Quad("Ruchoma gumowa taśma",Center+Vector3.up*.003f*K,Right,Forward,beltWidth,beltLength,beltMat);
        screenMat=new Material(shader){mainTexture=monitor};
        Vector3 sr=transform.TransformDirection(screenRight).normalized,su=transform.TransformDirection(screenUp).normalized;
        Vector3 sc=transform.TransformPoint(screenCenter),normal=-Vector3.Cross(sr,su).normalized;
        Quad("Zatwierdzona grafika monitora",sc+normal*.002f*K,sr,su,screenWidth,screenHeight,screenMat);
        speedText=Label(sc,sr,su,.70f,.47f,.17f);
        timeText=Label(sc,sr,su,.28f,.695f,.072f);
        distanceText=Label(sc,sr,su,.25f,.485f,.072f);
        calorieText=Label(sc,sr,su,.25f,.276f,.072f);
        var solid=Shader.Find("Unlit/Color");
        if(!solid){enabled=false;Debug.LogError("BRAX_CAMP_TREADMILL missing pace indicator shader");return;}
        // Preserve the supplied texture; draw exclusively over its existing pace row.
        monitorRight=sr;
        monitorOrigin=sc+sr*(.485f-.5f)*screenWidth+su*(.235f-.5f)*screenHeight+normal*.004f*K;
        for(int i=0;i<segments.Length;i++)
        {
            var mat=new Material(solid){color=new Color(.2f,.23f,.25f)};
            segmentMats[i]=mat;
            var seg=Quad("Wskaźnik tempa "+i,monitorOrigin+sr*i*.0364f*screenWidth,sr,su,screenWidth*.029f,screenHeight*.029f,mat);
            segments[i]=seg.transform;
        }
        zoneMat=new Material(solid){color=new Color(.20f,.85f,.36f)};
        markerMat=new Material(solid){color=Color.white};
        zoneMarker=Quad("Zielona strefa wymaganego tempa",monitorOrigin+normal*.0005f*K,sr,su,screenWidth*.031f,screenHeight*.043f,zoneMat).transform;
        runnerMarker=Quad("Biały znacznik tempa Braxa",monitorOrigin+normal*.001f*K,sr,su,screenWidth*.010f,screenHeight*.064f,markerMat).transform;
        zoneBaseScale=zoneMarker.localScale;
        zoneMarker.gameObject.SetActive(false);runnerMarker.gameObject.SetActive(false);
        UpdateMonitor();
    }
    GameObject Quad(string name,Vector3 c,Vector3 right,Vector3 up,float width,float height,Material mat)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,true);o.transform.position=c;o.transform.rotation=Quaternion.LookRotation(Vector3.Cross(right,up),up);
        var mesh=new Mesh{name=name};mesh.vertices=new[]{new Vector3(-width/2,-height/2,0),new Vector3(width/2,-height/2,0),new Vector3(width/2,height/2,0),new Vector3(-width/2,height/2,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();
        o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o;
    }
    TextMesh Label(Vector3 c,Vector3 r,Vector3 u,float x,float y,float size)
    {
        var o=new GameObject("Żywy licznik");o.transform.SetParent(transform,true);
        Vector3 n=-Vector3.Cross(r,u).normalized;
        o.transform.position=c+r*((x-.5f)*screenWidth)+u*((y-.5f)*screenHeight)+n*.005f*K;
        // TextMesh front faces local -Z.
        o.transform.rotation=Quaternion.LookRotation(-n,u);
        var t=o.AddComponent<TextMesh>();t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
        t.fontSize=96;t.characterSize=.1f;t.color=Color.white;t.text="00:00";
        var renderer=o.GetComponent<MeshRenderer>();
        float actual=Vector3.Dot(renderer.bounds.size,new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z)));
        if(actual>.0001f)o.transform.localScale*=size*screenHeight/actual;
        return t;
    }
    public string Kontekst(Vector3 p)
    {
        if(!enabled||!beltMat||Trwa||!gracz||!gracz.ready||gracz.Paused||!brax||!brax.Gotowy||brax.Przejete||brax.Zajete||gracz.seat||gracz.vessel||gracz.autoGracza||BraxMinigra.Trwa||BraxObozCwiczenie.Trwa||BraxObozWahadlo.Trwa||BraxObozWalka.Trwa)return "";
        Vector3 d=p-Center;d.y=0f;
        return d.magnitude<1.6f*K?"TRENUJ · BIEŻNIA":"";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        if(!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        exit=p;brax.WrocDoSwobodnegoRuchu();
        gracz.TravelTo(Center+Vector3.up*.015f*K,Quaternion.LookRotation(-Forward).eulerAngles.y);
        active=this;widokMonitora=false;brax.NaBiezni=true;brax.BezPrzesuniecia=true;gracz.body.enabled=false;
        running=false;beltSpeed=runnerSpeed=seconds=metres=kcal=position=targetBeltSpeed=stageRemaining=matchedSeconds=phase=0f;stage=0;
        beltMat.mainTextureOffset=Vector2.zero;UpdateMonitor();return true;
    }
    public static bool Steruj(BraxGymPlayer player,Vector2 joystick,float dt)
    {
        if(!active||active.gracz!=player)return false;
        active.Tick(joystick,Mathf.Max(0f,dt));return true;
    }
    public static void Przerwij(BraxGymPlayer player){if(active&&active.gracz==player)active.Stop();}
    float StageSpeed(int index)
    {
        float walk=WalkSpeed,run=RunSpeed,threshold=(walk+run)*.5f;
        float f=PaceStages[index%PaceStages.Length];
        // Measured existing walk and run clips define the gait boundary.
        // Leave acceleration reserve for the player's joystick correction.
        return index%2==0
            ?Mathf.Lerp(walk*.65f,Mathf.Min(walk*1.35f,threshold-.15f),f)
            :Mathf.Lerp(threshold+.12f,Mathf.Max(threshold+.12f,run*.88f),f);
    }
    void Begin()
    {
        running=true;stage=0;stageRemaining=StageSeconds;
        targetBeltSpeed=StageSpeed(stage);
        beltSpeed=runnerSpeed=0f;startGrace=2f;
        Debug.Log("BRAX_CAMP_TREADMILL start target="+targetBeltSpeed);
        UpdateMonitor();
    }
    void Tick(Vector2 joy,float dt)
    {
        if(!running)return;
        if(!Application.isMobilePlatform)
        {
            if(Input.GetKey(KeyCode.W))joy.y=Mathf.Max(joy.y,.5f);
            if(Input.GetKey(KeyCode.LeftShift)&&Input.GetKey(KeyCode.W))joy.y=1f;
        }
        float input=Mathf.Clamp01((joy.y-.08f)/.92f);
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
        beltMat.mainTextureOffset=new Vector2(0f,phase);
        if(runnerSpeed>(WalkSpeed+RunSpeed)*.5f)BraxObozPlan.Bieg(runnerSpeed*dt);
        UpdateMonitor();
    }
    void UpdateMonitor()
    {
        if(!speedText)return;
        speedText.text=(beltSpeed*3.6f).ToString("0.0");
        timeText.text=((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");
        distanceText.text=(metres/1000f).ToString("0.00");
        calorieText.text=Mathf.RoundToInt(kcal).ToString();
        int lit=Mathf.RoundToInt(Pace01(runnerSpeed)*segments.Length);
        for(int i=0;i<segments.Length;i++)if(segmentMats[i])
            segmentMats[i].color=i<lit?new Color(.85f,.18f,.12f):new Color(.19f,.22f,.24f);
        if(zoneMarker&&runnerMarker)
        {
            zoneMarker.gameObject.SetActive(running);runnerMarker.gameObject.SetActive(running);
            float row=screenWidth*.0364f*(segments.Length-1);
            // Green region follows actual belt speed; the white marker is actual runner speed.
            float lo=Pace01(beltSpeed-PaceTolerance),hi=Pace01(beltSpeed+PaceTolerance);
            Vector3 normal=-Vector3.Cross(monitorRight,transform.TransformDirection(screenUp).normalized);
            zoneMarker.position=monitorOrigin+monitorRight*((lo+hi)*.5f*row)+normal*.0005f*K;
            zoneMarker.localScale=new Vector3(zoneBaseScale.x*Mathf.Max(.4f,(hi-lo)*row/(screenWidth*.031f)),zoneBaseScale.y,zoneBaseScale.z);
            runnerMarker.position=monitorOrigin+monitorRight*(Pace01(runnerSpeed)*row)+normal*.001f*K;
            markerMat.color=InTempo?Color.white:new Color(1f,.75f,.2f);
        }
    }
    void LateUpdate()
    {
        if(active!=this||!gracz||!gracz.view||gracz.Paused)return;
        Vector3 target=Center+Forward*.2f*K+Vector3.up*.85f*K;
        Vector3 offset=(-Forward*2.7f+Right*1.9f+Vector3.up*1.35f)*K;
        if(widokMonitora)
        {
            target=transform.TransformPoint(screenCenter);
            Vector3 normal=-Vector3.Cross(transform.TransformDirection(screenRight),transform.TransformDirection(screenUp)).normalized;
            float tan=Mathf.Tan(gracz.view.fieldOfView*Mathf.Deg2Rad*.5f);
            float distance=Mathf.Max(screenHeight,screenWidth/Mathf.Max(.1f,gracz.view.aspect))*.7f/Mathf.Max(.1f,tan);
            offset=normal*Mathf.Max(distance,gracz.view.nearClipPlane+.15f);
        }
        else if(Physics.SphereCast(target,.15f,offset.normalized,out var wall,offset.magnitude,~(1<<8),QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(.7f,wall.distance-.1f);
        gracz.view.transform.position=Vector3.Lerp(gracz.view.transform.position,target+offset,1f-Mathf.Exp(-Time.deltaTime*10f));
        gracz.view.transform.LookAt(target);
    }
    public static bool ZajmujeDotyk(Vector2 p)
    {
        if(!active)return false;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(Screen.width,Screen.height);
        return BraxDotyk.W(p,MonitorButton(r,h)) || BraxDotyk.W(p,new Rect(r.xMax-h*.32f,r.yMax-h*.17f,h*.28f,h*.12f))||
            (!active.running&&BraxDotyk.W(p,new Rect(r.xMax-h*.32f,r.yMin+h*.03f,h*.28f,h*.09f)));
    }
    static Rect MonitorButton(Rect r,float h) => new Rect(r.xMax-h*.32f,r.yMin+h*.15f,h*.28f,h*.09f);
    void OnGUI()
    {
        if(active!=this||gracz.Paused)return;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(Screen.width,Screen.height);
        // Compact readable copy of the physical monitor's pace indicator,
        // never a replacement for the supplied monitor texture.
        string gait=beltSpeed>(WalkSpeed+RunSpeed)*.5f?"BIEG":"CHÓD";
        string info=!running?"START · REGULUJ TEMPO JOYSTICKIEM":gait+" · "+(beltSpeed*3.6f).ToString("0.0")+" km/h · TY "+(runnerSpeed*3.6f).ToString("0.0")+" km/h";
        BraxGui.Napis(new Rect(r.xMin+h*.04f,r.yMin+h*.035f,r.width-h*.4f,h*.075f),info,
            BraxGui.Styl(Mathf.RoundToInt(h*.029f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        if(running)
        {
            var bar=new Rect(r.xMin+h*.045f,r.yMin+h*.125f,Mathf.Min(r.width-h*.44f,h*.82f),h*.052f);
            BraxGui.Pigulka(bar,BraxGui.Ciemny);
            float lo=Pace01(beltSpeed-PaceTolerance),hi=Pace01(beltSpeed+PaceTolerance);
            BraxGui.Prostokat(new Rect(bar.x+lo*bar.width,bar.y,Mathf.Max(2f,(hi-lo)*bar.width),bar.height),new Color(.20f,.75f,.32f));
            float x=bar.x+Pace01(runnerSpeed)*bar.width;
            BraxGui.Prostokat(new Rect(x-h*.004f,bar.y-h*.008f,h*.008f,bar.height+h*.016f),InTempo?Color.white:new Color(1f,.75f,.2f));
            string status=InTempo?"UTRZYMUJ":runnerSpeed<beltSpeed?"PRZYSPIESZ":"ZWOLNIJ";
            BraxGui.Napis(new Rect(bar.x,bar.yMax+h*.012f,bar.width*1.2f,h*.055f),status+" · ZMIANA ZA "+Mathf.CeilToInt(stageRemaining)+" s",
                BraxGui.Styl(Mathf.RoundToInt(h*.024f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        }
        var monitorButton=MonitorButton(r,h);
        BraxGui.Pigulka(monitorButton,BraxGui.Ciemny);
        BraxGui.Napis(monitorButton,widokMonitora?"ZAWODNIK":"MONITOR",BraxGui.Styl(Mathf.RoundToInt(h*.028f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        if(BraxDotyk.Klik(monitorButton))widokMonitora=!widokMonitora;
        var button=new Rect(r.xMax-h*.32f,r.yMax-h*.17f,h*.28f,h*.12f);
        BraxGui.Pigulka(button,BraxGui.Ciemny);BraxGui.Napis(button,running?"STOP":"START",BraxGui.Styl(Mathf.RoundToInt(h*.04f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        if(BraxDotyk.Klik(button)){if(running){Stop();return;}else Begin();}
        if(!running)
        {
            var cancel=new Rect(r.xMax-h*.32f,r.yMin+h*.03f,h*.28f,h*.09f);
            BraxGui.Pigulka(cancel,BraxGui.Ciemny);BraxGui.Napis(cancel,"WYJDŹ",BraxGui.Styl(Mathf.RoundToInt(h*.03f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
            if(BraxDotyk.Klik(cancel))Stop();
        }
    }
    void Stop()
    {
        if(active!=this)return;
        active=null;running=false;beltSpeed=runnerSpeed=0f;UpdateMonitor();
        if(brax){brax.NaBiezni=false;brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();}
        if(gracz){gracz.body.enabled=true;gracz.TravelTo(exit);gracz.PrzywrocPoBiezni();}
        if(seconds>=10f){BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,Mathf.Min(6f,metres/30f)*Mathf.Clamp01(matchedSeconds/seconds));}
    }
}
