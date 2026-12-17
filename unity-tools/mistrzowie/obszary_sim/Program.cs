using System;
using System.Reflection;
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
        SceneManager.loaded.Clear(); SceneManager.sceneLoaded=null; SceneManager.sceneUnloaded=null;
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
        Frame(95); Frame(95);
        Check(SceneManager.loaded.Contains(Gallery) && MonoBehaviour.player.body.enabled, "actual entry remains possible");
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
        return errors==0 ? 0 : 1;
    }
}
