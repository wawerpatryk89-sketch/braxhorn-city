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
    Transform[] segments=new Transform[13];
    float beltSpeed,runnerSpeed,seconds,metres,kcal,phase,position,startGrace;
    Vector3 exit;
    bool running;
    const float K=BraxObozZawodnik.K;
    Vector3 Center=>transform.TransformPoint(beltCenter);
    Vector3 Forward=>transform.TransformDirection(beltForward).normalized;
    Vector3 Right=>transform.TransformDirection(beltRight).normalized;
    void OnEnable(){BraxInterakcje.Dodaj(this);}
    void OnDisable(){BraxInterakcje.Usun(this);if(active==this)Stop();}
    void OnDestroy(){if(beltMat)Destroy(beltMat);if(screenMat)Destroy(screenMat);if(rubber)Destroy(rubber);}
    void Start()
    {
        if(!monitor||beltLength<.7f*K||beltWidth<.25f*K||screenWidth<.12f*K||screenHeight<.1f*K){enabled=false;Debug.LogError("BRAX_CAMP_TREADMILL missing measured geometry or monitor");return;}
        Shader shader=Shader.Find("Unlit/Texture");
        if(!shader){enabled=false;return;}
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
        if(solid)
        {
            for(int i=0;i<segments.Length;i++)
            {
                var mat=new Material(solid){color=new Color(1f,.12f,.09f)};
                var seg=Quad("Wskaźnik tempa "+i,sc+sr*((.485f+i*.0364f)-.5f)*screenWidth+su*(.235f-.5f)*screenHeight+normal*.004f*K,sr,su,screenWidth*.029f,screenHeight*.029f,mat);
                segments[i]=seg.transform;seg.SetActive(false);
            }
        }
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
        active=this;brax.NaBiezni=true;brax.BezPrzesuniecia=true;gracz.body.enabled=false;
        running=false;beltSpeed=runnerSpeed=seconds=metres=kcal=position=0f;UpdateMonitor();return true;
    }
    public static bool Steruj(BraxGymPlayer player,Vector2 joystick,float dt)
    {
        if(!active||active.gracz!=player)return false;
        active.Tick(joystick,Mathf.Min(.05f,dt));return true;
    }
    public static void Przerwij(BraxGymPlayer player){if(active&&active.gracz==player)active.Stop();}
    void Tick(Vector2 joy,float dt)
    {
        if(!running)return;
        if(!Application.isMobilePlatform)joy.y=Mathf.Max(joy.y,Input.GetKey(KeyCode.W)?1f:0f);
        float input=Mathf.Clamp01(joy.y);
        bool slowing=joy.y<-.12f;
        // The belt has a chosen pace; the joystick controls the runner.
        // Match the belt to remain near the middle, too slow slides backwards.
        float target=slowing?Mathf.Max(.6f,beltSpeed+joy.y*.7f):input<.10f?0f:Mathf.Lerp(.6f,brax.Bieg/K,(input-.10f)/.90f);
        runnerSpeed=Mathf.MoveTowards(runnerSpeed,target,3f*dt);
        float adjustment=slowing?-1.2f*Mathf.Abs(joy.y):input>.12f&&target>beltSpeed+.15f&&position>.08f*K?.7f:0f;
        float desired=Mathf.Clamp(beltSpeed+adjustment*dt,.6f,brax.Bieg/K);
        beltSpeed=Mathf.MoveTowards(beltSpeed,desired,dt);
        startGrace=Mathf.Max(0f,startGrace-dt);
        if(startGrace>0f&&input<.10f&&!slowing)runnerSpeed=beltSpeed;
        position+=(runnerSpeed-beltSpeed)*K*dt;
        position=Mathf.Min(position,beltLength*.26f);
        if(position< -beltLength*.36f){BraxSport.Pokaz("BIEŻNIA · NIE UTRZYMANO TEMPA",2f);Stop();return;}
        gracz.transform.position=Center+Forward*position+Vector3.up*.015f*K;
        brax.RuchBiezni(runnerSpeed,dt);
        seconds+=dt;metres+=Mathf.Min(runnerSpeed,beltSpeed)*dt;kcal=metres*.065f;
        phase=Mathf.Repeat(phase+beltSpeed*K*dt/(.18f*K),1f);beltMat.mainTextureOffset=new Vector2(0f,phase);
        if(runnerSpeed>brax.Chod/K*1.1f)BraxObozPlan.Bieg(runnerSpeed*dt);
        UpdateMonitor();
    }
    void UpdateMonitor()
    {
        if(!speedText)return;
        speedText.text=(beltSpeed*3.6f).ToString("0.0");
        timeText.text=((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");
        distanceText.text=(metres/1000f).ToString("0.00");
        calorieText.text=Mathf.RoundToInt(kcal).ToString();
        int lit=Mathf.RoundToInt(Mathf.Clamp01(beltSpeed/Mathf.Max(.1f,brax?brax.Bieg/K:4.2f))*segments.Length);
        for(int i=0;i<segments.Length;i++)if(segments[i])segments[i].gameObject.SetActive(i<lit);
    }
    void LateUpdate()
    {
        if(active!=this||!gracz||!gracz.view||gracz.Paused)return;
        Vector3 target=Center+Forward*.2f*K+Vector3.up*.85f*K;
        Vector3 offset=(-Forward*2.7f+Right*1.9f+Vector3.up*1.35f)*K;
        if(Physics.SphereCast(target,.15f,offset.normalized,out var wall,offset.magnitude,~(1<<8),QueryTriggerInteraction.Ignore))
            offset=offset.normalized*Mathf.Max(.7f,wall.distance-.1f);
        gracz.view.transform.position=Vector3.Lerp(gracz.view.transform.position,target+offset,1f-Mathf.Exp(-Time.deltaTime*10f));
        gracz.view.transform.LookAt(target);
    }
    public static bool ZajmujeDotyk(Vector2 p)
    {
        if(!active)return false;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(Screen.width,Screen.height);
        return BraxDotyk.W(p,new Rect(r.xMax-h*.32f,r.yMax-h*.17f,h*.28f,h*.12f))||
            (!active.running&&BraxDotyk.W(p,new Rect(r.xMax-h*.32f,r.yMin+h*.03f,h*.28f,h*.09f)));
    }
    void OnGUI()
    {
        if(active!=this||gracz.Paused)return;
        var r=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(Screen.width,Screen.height);
        BraxGui.Napis(new Rect(r.xMin+h*.04f,r.yMin+h*.055f,r.width*.85f,h*.09f),
            "BIEŻNIA · "+(beltSpeed*3.6f).ToString("0.0")+" km/h · UTRZYMUJ TEMPO JOYSTICKIEM",
            BraxGui.Styl(Mathf.RoundToInt(h*.034f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        var button=new Rect(r.xMax-h*.32f,r.yMax-h*.17f,h*.28f,h*.12f);
        BraxGui.Pigulka(button,BraxGui.Ciemny);BraxGui.Napis(button,running?"STOP":"START",BraxGui.Styl(Mathf.RoundToInt(h*.04f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        if(BraxDotyk.Klik(button)){if(running)Stop();else{running=true;beltSpeed=1.15f;runnerSpeed=1.15f;startGrace=1.25f;}}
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
        if(seconds>=10f){BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja,Mathf.Min(6f,metres/30f));}
    }
}
