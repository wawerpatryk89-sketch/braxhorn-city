using System;
using System.Reflection;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Streamer = BraxChampionsObszary;
using Area = BraxChampionsObszary.Obszar;
using static BraxContent;

static class Program
{
    const string Gallery = "Mistrzowie_G1_Galeria_Wnetrze", Aqua = "Mistrzowie_Aquapark", Salon = "Mistrzowie_Salon_BraxhornAuto";
    static Streamer city;
    static int errors;
    static void Call(object obj, string name) =>
        obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj,null);

    static Area Zone(string name, float x, int mb)
    {
        weights[name]=mb;
        return new Area { scena=name, granice=new Bounds { center=new Vector3(x), half=10 },
            wnetrze=name==Gallery, wczytaj=name==Gallery ? 60 : 150 };
    }
    static void BeginTrip(long resident, params Area[] areas)
    {
        actions.Clear(); BraxStartLog.lines.Clear(); fail=null; Time.unscaledTime=0; Profiler.mb=resident;
        SceneManager.roots.Clear(); SceneManager.loaded.Clear(); SceneManager.sceneLoaded=null; SceneManager.sceneUnloaded=null;
        Streamer.Trzymane.Clear(); Streamer.Wszystko=false; Application.lowMemory=null;
        MonoBehaviour.player = new BraxGymPlayer();
        city = new Streamer { obszary=areas };
        Call(city,"Awake"); Call(city,"OnEnable"); Call(city,"Start");
    }
    static void Frame(float x, float? eye=null, float dt=.3f)
    {
        Time.unscaledTime+=dt; Time.unscaledDeltaTime=dt;
        MonoBehaviour.player.transform.position=new Vector3(x);
        Camera.main.transform.position=new Vector3(eye ?? x);
        Call(city,"Update");
    }
    static void Check(bool ok, string what)
    {
        if (!ok) errors++;
        Console.WriteLine((ok ? "PASS " : "FAIL ")+what+(ok ? "" : " trace="+string.Join(" ",actions)));
    }
    static int Main()
    {
        // Memory figures from the APK 95 incident. Distances and trajectories are controlled inputs.
        BeginTrip(1565, Zone(Gallery, 100, 280));
        Frame(0); Frame(0,100);
        Check(actions.Count==0, "camera cannot bypass forecast");
        BeginTrip(1565, Zone(Gallery, 100, 280));
        Frame(0); Frame(35);
        Check(actions.Count==0, "driving prediction cannot bypass forecast");
        BeginTrip(1565, Zone(Gallery, 100, 280));
        Frame(55);
        Check(actions.Count==0 && Streamer.Gotowe, "spawn outside an expensive interior");
        BeginTrip(1565, Zone(Gallery, 100, 280));
        Frame(0); Frame(82);
        Check(actions.Count==0, "passing within 8m does not force an over-budget interior");
        Frame(95);
        Check(actions.Count==1 && actions[0]=="sweep", "sweep before a mandatory high-cost entry");
        Frame(95); Frame(95);
        Check(actions.Count==2 && SceneManager.loaded.Contains(Gallery) && MonoBehaviour.player.body.enabled,
            "a sweep that cannot free enough memory does not cause a permanent freeze");
        BeginTrip(2400, Zone(Aqua, 200, 127));
        Frame(0); Application.lowMemory(); Frame(0,200); Frame(0,200);
        Check(actions.Count==1 && actions[0]=="sweep", "Android low memory with a remote camera");
        Profiler.mb=900; Frame(0,200,31);
        Check(SceneManager.loaded.Contains(Aqua), "prefetch resumes when pressure subsides");
        Profiler.mb=2600; Frame(0,200); Frame(0,200);
        Check(!SceneManager.loaded.Contains(Aqua), "distant camera cannot pin a heavy area over budget");
        BeginTrip(900, Zone(Aqua, 100, 127), Zone(Salon, 370, 130));
        var proxy = new Renderer();
        var distant = new BraxChampionsObszarZDaleka { scena=Aqua, renderery=new[]{proxy} };
        Call(distant,"OnEnable");
        bool clean=true;
        for (int i=0;i<50;i++)
        {
            foreach (int x in new[]{100,370})
            {
                for (int n=0;n<8;n++) Frame(x);
                clean &= SceneManager.loaded.Count==1 && SceneManager.loaded.Contains(x==100 ? Aqua : Salon)
                    && proxy.enabled==(x!=100) && MonoBehaviour.player.body.enabled && Streamer.Laduje==0;
            }
        }
        Check(clean && actions.FindAll(s=>s[0]=='+').Count==100 && actions.FindAll(s=>s[0]=='-').Count==99,
            "50 round trips, 100 loads, 99 releases, no double drawing");
        BeginTrip(700, Zone(Salon, 100, 140));
        Frame(100); Streamer.Trzymane.Add(Salon); Profiler.mb=2800; Frame(500); Frame(500);
        Check(SceneManager.loaded.Contains(Salon), "purchased car keeps its dependencies");
        BeginTrip(900, Zone(Aqua,100,127)); fail=Aqua;
        Call(distant,"OnEnable"); Frame(100); Frame(100); Frame(100);
        Check(proxy.enabled && Streamer.Bledy==1 && MonoBehaviour.player.body.enabled && actions.Count==1,
            "failed scene keeps the distant mesh and restores controls");
        BeginTrip(1565, Zone(Gallery, 100, 280), Zone(Salon, 75, 16));
        Frame(0); Frame(0,100);
        Check(SceneManager.loaded.Contains(Salon) && !SceneManager.loaded.Contains(Gallery),
            "a blocked gallery does not starve the salon");
        BeginTrip(900, Zone(Aqua, 100, 127));
        Frame(0); Frame(0);
        for (int i=0; i<120; i++) Frame(0, null, i<2 ? .12f : .041f);
        Check(BraxStartLog.lines.Exists(s=>s.Contains("8 przed wczytaniem") && s.Contains(Aqua)) &&
            BraxStartLog.lines.Exists(s=>s.Contains("8 KLATKI") && s.Contains(Aqua) &&
                s.Contains("41/120") && s.Contains("max 120 ms") && s.Contains(">50 ms 2")),
            "frame-time percentiles distinguish rare hitches");
        Application.lowMemory();
        Check(BraxStartLog.lines.Exists(s=>s.Contains("Android lowMemory")), "low memory reaches session log");
        // A distant neighbour cannot release enough for the gallery, even on paper.
        // Waiting by the door should not repeatedly unload it and sweep on every tick.
        BeginTrip(1757, Zone(Gallery, 50, 215), Zone(Salon, 115, 16));
        Frame(0); Frame(0);
        Profiler.mb=1821;
        for (int i=0;i<120;i++) Frame(0);
        Check(actions.Count==1 && SceneManager.loaded.Contains(Salon), "no eviction for an impossible prefetch");
        // If the release really can make room, unload, then sweep, then re-measure.
        BeginTrip(1900, Zone(Gallery,100,125), Zone(Salon,145,40));
        Frame(0); Frame(0); Profiler.mb=2060;
        Frame(0,100); Frame(0,100); Profiler.mb=1900; Frame(0,100);
        Check(string.Join(",",actions)=="+"+Salon+",-"+Salon+",sweep,+"+Gallery,
            "an affordable exchange sweeps before reading");
        // Actual memory may exceed the forecast. Do not read the same area again
        // and again while standing still, even after Android gives memory back.
        BeginTrip(1900, Zone(Aqua,100,121)); Frame(0); Frame(0);
        Profiler.mb=2600; Frame(0); Frame(0); Profiler.mb=1900;
        for (int i=0;i<120;i++) Frame(0);
        Check(actions.Count==3 && !SceneManager.loaded.Contains(Aqua), "no retry loop on an underestimated area");
        Frame(80);
        Check(SceneManager.loaded.Contains(Aqua), "physical approach after eviction");
        Drive();
        Graphics();
        Streamer.TrybNiski(true);
        Drive();
        return errors==0 ? 0 : 1;
    }

    static void Graphics()
    {
        var camera = Camera.main;
        var marker = new BraxChampionsZasiegWidzenia { component=camera };
        camera.component=marker;
        var mirror = new Camera { targetTexture=new object(), farClipPlane=77 };
        Camera.allCameras=new[]{camera,mirror};
        Application.identifier="com.braxhorn.mistrzowie";
        foreach (int previous in new[]{-1,0,1,2})
        {
            PlayerPrefs.saved=previous;
            var graphics=new BraxGrafika();
            typeof(BraxGrafika).GetField("inst", BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,graphics);
            Call(graphics,"Awake");
            Check(BraxGrafika.Aktualny==BraxGrafika.Tryb.Niska && !BraxGrafika.Reczny && Streamer.BudzetMb==1848 &&
                QualitySettings.globalTextureMipmapLimit==0 && QualitySettings.lodBias==1f &&
                Application.targetFrameRate==30 && camera.farClipPlane==18000 && mirror.farClipPlane==77,
                "MM cold start and horizon with preference "+previous);
            BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka);
            SceneManager.sceneLoaded?.Invoke(new Scene(Gallery),LoadSceneMode.Additive);
            Call(graphics,"LateUpdate");
            Check(BraxGrafika.Aktualny==BraxGrafika.Tryb.Wysoka && PlayerPrefs.saved==previous &&
                camera.farClipPlane==18000 && Streamer.BudzetMb==7393/3, "manual session selection "+previous);
            Call(graphics,"OnDestroy");
        }
        Application.identifier="inny";
        var other=new BraxGrafika(); Call(other,"Awake");
        Check(BraxGrafika.Aktualny==BraxGrafika.Tryb.Wysoka && BraxGrafika.Reczny,"other apps keep saved profile");
        Call(other,"OnDestroy");
        Check(BraxChampionsZasiegWidzenia.SkalaDetalu(1080,55)==1 &&
            BraxChampionsZasiegWidzenia.SkalaDetalu(720,70)==1 &&
            BraxChampionsZasiegWidzenia.SkalaDetalu(2160,55)==2 &&
            BraxChampionsZasiegWidzenia.SkalaDetalu(1080,25)>2, "projection and minimum cut distances");
        Streamer.TrybNiski(true);
        const string casino="Mistrzowie_T11_Kasyno_Wnetrze";
        var room=Zone(casino,100,40); room.wnetrze=true; room.wczytaj=30; room.wejscia=new[]{new Vector3(75)};
        BeginTrip(2065,room);
        var proxy=new Renderer();
        var inside=new MeshRenderer();
        SceneManager.roots[casino]=new[]{new GameObject { meshes=new[]{inside} }};
        var view=new BraxChampionsObszarZDaleka {scena=casino,osobneWnetrze=true,renderery=new[]{proxy}};
        Call(view,"OnEnable");
        for(int i=0;i<12;i++) Frame(53);
        Check(proxy.enabled && !room.wczytany, "casino glass has a scan under memory pressure");
        Profiler.mb=900; Frame(53); Frame(53);
        Check(!proxy.enabled && room.wczytany && room.odGracza>30, "door opens load window before the furniture bounds");
        Frame(500); Frame(500);
        Check(proxy.enabled && !room.wczytany, "interior scan returns on unload");
        var delayed = new MeshRenderer { enabled=false };
        var disabled = new MeshRenderer { forceRenderingOff=true };
        SceneManager.roots[casino]=new[]{new GameObject { meshes=new[]{delayed,disabled} }};
        Frame(100); Frame(100); Frame(100);
        Check(room.wczytany && proxy.enabled, "loaded scene without drawable meshes keeps scan after re-entry");
        delayed.enabled=true; delayed.gameObject.activeInHierarchy=false;
        Call(view,"LateUpdate");
        Check(proxy.enabled,"inactive mesh cannot replace the scan");
        delayed.gameObject.activeInHierarchy=true; delayed.sharedMaterial=null;
        Call(view,"LateUpdate");
        Check(proxy.enabled,"a missing material cannot replace the scan");
        delayed.sharedMaterial=new UnityEngine.Object(); delayed.filter.sharedMesh.vertexCount=0;
        Call(view,"LateUpdate");
        Check(proxy.enabled,"an empty mesh cannot replace the scan");
        delayed.filter.sharedMesh.vertexCount=3;
        Call(view,"LateUpdate");
        Check(!proxy.enabled,"mesh ready after Start switches in the same frame");
        delayed.enabled=false; disabled.forceRenderingOff=false;
        Call(view,"LateUpdate");
        Check(!proxy.enabled,"another active mesh keeps the full interior");
        disabled.forceRenderingOff=true;
        Call(view,"LateUpdate");
        Check(proxy.enabled,"the last mesh disabled restores the interior scan");
        Frame(500); Frame(500);
        Call(view,"OnDisable");
        view.osobneWnetrze=false;
        view.strefa="A1_seats";
        Call(view,"OnEnable");
        Frame(100); Frame(100); Frame(100);
        Check(room.wczytany && proxy.enabled,"loaded building with hidden stands retains scan");
        BraxChampionsObszarZDaleka.Strefa(view.strefa,true);
        Check(!proxy.enabled,"visible seats replace the scan");
        BraxChampionsObszarZDaleka.Strefa(view.strefa,false);
        Check(proxy.enabled,"scan comes back in same tick when the stands hide");
        Call(view,"OnDisable");
        var hall = new BraxChampionsWidokStref.Grupa { hala=true, skan=new Renderer(),
            oryginal=new[]{new Renderer()}, granice=new Bounds{center=new Vector3(100),half=10} };
        var aqua = new BraxChampionsWidokStref { grupy=new[]{hall}, drzwi=new[]{new Vector3(78)} };
        void Step(float x)
        {
            Time.unscaledTime+=.2f;
            camera.transform.position=MonoBehaviour.player.transform.position=new Vector3(x);
            Call(aqua,"LateUpdate");
        }
        Step(0);
        Check(hall.oryginal[0].forceRenderingOff && !hall.skan.forceRenderingOff,"distant aquatic hall scan");
        Step(50);
        Check(!hall.oryginal[0].forceRenderingOff && hall.skan.forceRenderingOff,"full hall before door");
        Step(42);
        Check(hall.skan.forceRenderingOff,"hysteresis across threshold");
        Step(30);
        Check(!hall.skan.forceRenderingOff && hall.oryginal[0].forceRenderingOff,"return to scan after exit");
        Call(aqua,"OnDisable");
        Check(!hall.oryginal[0].forceRenderingOff && hall.skan.forceRenderingOff,"controller release restores original");
    }

    // Nominal lots in the generators, horizontal movement only. The old G1 bundle
    // was 263 MiB in APK 90. The exterior/interior split below is a stress input,
    // not a measurement of today's scenes.
    const float K = 2.33f / 1.8f;
    static Area Lot(string name, float x1, float x2, float z1, float z2, int size)
    {
        var a = Zone(name,0,size);
        a.granice = new Bounds { center=new Vector3((x1+x2)/2,(z1+z2)/2)*K,
                                 half=(x2-x1)/2*K, hz=(z2-z1)/2*K };
        return a;
    }
    static void Drive()
    {
        Vector3[] route = {
            new Vector3(380,321), new Vector3(529,321), new Vector3(650,321), new Vector3(650,76),
            new Vector3(801,76), new Vector3(801,320), new Vector3(1071,320), new Vector3(1071,252),
            new Vector3(940,252), new Vector3(940,232), new Vector3(940,219)
        };
        int frames=0, speculative=0, required=0, blocked=0;
        foreach (float fps in new float[]{20,30,45,60})
        foreach (float speed in new float[]{5,18,40})
        foreach (int resident in new int[]{800,1565,2110})
        {
            BeginTrip(resident, Lot(Aqua,426,632,87,313,121), Lot("Mistrzowie_PULS_Dyskoteka",683,783,87,165,39),
                Lot("Mistrzowie_G1_Galeria",817,1113,87,313,48), Lot(Gallery,855,1025,120,230,215),
                Lot(Salon,1015,1113,255,313,16));
            void Step(Vector3 pos, Vector3 eyeOffset)
            {
                Time.unscaledDeltaTime=1f/fps;
                Time.unscaledTime+=Time.unscaledDeltaTime;
                frames++;
                MonoBehaviour.player.transform.position=pos*K;
                Camera.main.transform.position=(pos+eyeOffset)*K;
                Profiler.mb=resident + SceneManager.loaded.Sum(n=>weights[n]*4);
                int n=actions.Count;
                Call(city,"Update");
                if (actions.Count==n || actions.Last()[0]!='+') return;
                var a=city.obszary.First(o=>o.scena==actions.Last().Substring(1));
                if (Profiler.mb+a.KosztMb <= Streamer.BudzetMb || !(a.Ciezki || a.wnetrze)) return;
                if (a.granice.Contains(pos*K)) required++; else speculative++;
            }
            for (int leg=0; leg<6; leg++)
            {
                for (int k=0;k<route.Length-1;k++)
                {
                    var a=route[k]; var d=route[k+1]-a;
                    int ticks=(int)Math.Ceiling(d.magnitude*fps/speed);
                    for (int f=0;f<ticks;f++) Step(a+d*((float)f/ticks),d.normalized*(-6f));
                }
                for (int h=0;h<fps*5;h++) Step(route.Last(),Vector3.zero);
                if (!MonoBehaviour.player.body.enabled || Streamer.Bledy>0 ||
                    (leg%2==0 && !SceneManager.loaded.Contains(Gallery))) blocked++;
                Array.Reverse(route);
            }
        }
        Console.WriteLine($"route simulation frames={frames} over-budget prefetch={speculative} required entries={required}");
        Check(speculative==0 && blocked==0, "36 route scenarios without over-budget heavy prefetch or blocked arrival");
    }
}
