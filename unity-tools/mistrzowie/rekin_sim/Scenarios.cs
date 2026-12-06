using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

class SharkFixture:IDisposable
{
    public readonly BraxChampionsRekin shark;
    public readonly BraxGymPlayer player;
    public readonly BraxChampionsKrewWodzie blood;
    public const float K=2.33f/1.8f;
    static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    public SharkFixture(float fps=30, bool initialize=true)
    {
        Time.deltaTime=1/fps;Time.time=0;Time.timeScale=1;
        Physics.Floor=(x,z)=>-18.6f;Physics.FloorName=BraxChampionsRafa.DnoDalekie;Physics.Block=null;
        player=new GameObject("Brax").AddComponent<BraxGymPlayer>();
        player.body=player.gameObject.AddComponent<CharacterController>();
        player.visual=player.transform;
        player.gameObject.AddComponent<SkinnedMeshRenderer>().sharedMesh=new Mesh{vertices=new[]{new Vector3(0,-.17f,0),Vector3.one}};
        player.clips=player.gameObject.AddComponent<Animation>();player.clips.states["Idle"]=new();player.clips.states["SharkDeath"]=new(){length=3.1f};
        player.cityWorld=new();player.worldSpawn=new(14,1,22);
        player.view=new GameObject("camera").AddComponent<Camera>();player.transform.position=new(321*K,-6,-610*K);player.EnterSwimmingZone(7,-2*K);Camera.main=player.view;
        // Use the capsule centre as a torso fallback (the engine normally supplies an animated hips joint).
        shark=new GameObject("offshore").AddComponent<BraxChampionsRekin>();
        shark.gracz=player;shark.K=K;shark.poczatekBrzegu=0;shark.krokBrzegu=100;shark.brzeg=Enumerable.Repeat(-150*K,18).ToArray();
        shark.wille=new[]{new Rect(572*K,-780*K,280*K,270*K),new Rect(1200*K,-215*K,150*K,116*K)};
        shark.dom=new(300*K,(-2-3.2f)*K,-610*K);shark.promienieRewiru=new(32*K,18*K);shark.domSprawdzony=true;
        shark.powierzchnia=-2*K;shark.model=new GameObject("single rendered model");
        shark.polWymiaru=Prepared.Extent;shark.pysk=Prepared.Jaw;shark.kontakt=Prepared.Contact;
        shark.ruch=shark.model.AddComponent<Animation>();foreach(var n in new[]{"swim","swim_fast","bite"})shark.ruch.states[n]=new();
        blood=new GameObject("cloud").AddComponent<BraxChampionsKrewWodzie>();blood.material=new Material();shark.krew=blood;
        if(initialize)Enable();
    }
    public void Enable()=>Call(shark,"OnEnable");
    public void Dispose()=>Call(shark,"OnDisable");
    public void Tick(){Time.time+=Time.deltaTime;Time.unscaledTime+=Time.deltaTime;Call(player,"Update");player.view.transform.position=player.transform.position+new Vector3(0,1.3f,-3);Call(shark,"LateUpdate");Call(blood,"LateUpdate");}
    public bool ProtectsPlayer => !player.Martwy && blood.transform.writes.Count==0 && !shark.ruch.played.Contains("bite");
    public void For(float seconds){for(int i=0;i<(int)Math.Ceiling(seconds/Time.deltaTime);++i)Tick();}
    public void Wait(BraxChampionsRekin.Stan state,float limit=20)
    {
        for(int i=0;i<(int)Math.Ceiling(limit/Time.deltaTime) && shark.Faza!=state;++i)Tick();
        if(shark.Faza!=state)throw new Exception("Timed out waiting for "+state+" in "+shark.Faza);
    }
}

static class Program
{
    const float K=SharkFixture.K;
    static void Require(bool result,string check){if(!result)throw new Exception(check);Console.WriteLine("PASS "+check);}
    static void Stationary(float fps)
    {
        using var h=new SharkFixture(fps);
        h.Wait(BraxChampionsRekin.Stan.Ostrzezenie);
        Require(!h.player.Martwy && h.blood.transform.writes.Count==0,"warning is nonlethal "+fps+" fps");
        var atWarning=Time.time;h.Wait(BraxChampionsRekin.Stan.Szarza);
        Require(Time.time-atWarning>=2.38f,"warning precedes charge by at least 2.38 s");
        var attack=Time.time;
        while(Time.time-attack<1.5f&&!h.player.Martwy)h.Tick();
        Require(h.player.Martwy && h.blood.transform.writes.Count==1,"stationary swimmer dies once, one blood burst "+fps+" fps");
        Require(Time.time-attack>=h.shark.kontakt-.086f && Time.time-attack<=h.shark.kontakt+.0751f+Time.deltaTime,"hit within authored jaw-close window");
        Require(Vector3.Distance(h.blood.transform.writes[0],h.player.TulowPlywaka)<h.player.body.radius+.18f*SharkFixture.K+.001f,"burst is located at real mouth/torso sweep contact");
        var bloodMesh=h.blood.GetComponent<MeshFilter>().sharedMesh;
        Require(bloodMesh.vertices.Length==36 && bloodMesh.triangles.Length==54 && bloodMesh.colors32.Any(c=>c.a>0) && h.blood.GetComponent<MeshRenderer>().enabled,"actual blood mesh has nine visible wisps immediately after contact");
        Require(h.player.clips.played.Last()=="SharkDeath" && !h.player.Swimming && !h.player.body.enabled && !h.player.UgryzienieRekina(-18.6f,h.shark.powierzchnia,Vector3.forward),"death clears swimming and blocks repeat bite");
        h.player.EnterSwimmingZone(2,-2);Require(!h.player.Swimming,"cannot re-enter water while dead");
        var captured=h.player.TulowPlywaka;
        h.player.Command("reset"); h.For(.35f);
        Require(h.player.Martwy && !h.player.UwolnionyPrzezRekina && !h.player.KoniecGry &&
                Vector3.Distance(captured,h.player.TulowPlywaka)>.09f &&
                Vector3.Distance(h.player.TulowPlywaka,h.shark.model.transform.TransformPoint(h.shark.pysk))<.005f,
                "clamped jaw carries the waist; a premature reset cannot release the victim");
        h.For(.16f); Require(Math.Abs(h.shark.ruch["bite"].time-h.shark.zwarcie)<.001f &&
              !h.player.UwolnionyPrzezRekina,"both dental arches close on the trapped waist before release");
        h.For(1f); Require(h.player.UwolnionyPrzezRekina && !h.player.KoniecGry &&
              h.player.TulowPlywaka.y<captured.y-.02f, "jaw reopens and releases the swimmer into the descent");
        h.For(2.1f);Require(h.player.Martwy && h.blood.transform.writes.Count==1,"death persists while clip plays");
        h.For(2.1f);Require(!h.blood.GetComponent<MeshRenderer>().enabled,"blood cloud disperses and disables its renderer");h.For(20); var bottom=h.player.transform.position;
        Require(h.player.Martwy && h.player.KoniecGry && !h.player.body.enabled &&
            Math.Abs(bottom.y-.17f-(-18.6f))<.026f,"GAME OVER starts with the actual sampled silhouette resting on the sea floor");
        h.For(10); Require(h.player.KoniecGry && h.player.transform.position==bottom,"GAME OVER and corpse persist without an automatic respawn");
        h.player.Command("reset");
        Require(!h.player.Martwy && !h.player.KoniecGry && h.player.body.enabled &&
            h.player.transform.position==h.player.worldSpawn && h.player.clips.played.Last()=="Idle","manual replay restores controls, spawn and animation");
        h.For(30);Require(h.shark.Faza==BraxChampionsRekin.Stan.PatrolDomowy && h.blood.transform.writes.Count==1,"return to the offshore patrol without attacking after a land respawn");
    }

    static void DivingDepths()
    {
        foreach(var below in new[]{.55f, 12f})
        {
            using var h=new SharkFixture();
            var feet=h.player.transform.position;
            feet.y=h.shark.powierzchnia-below-h.player.body.center.y;
            h.player.transform.position=feet;
            h.Wait(BraxChampionsRekin.Stan.Ostrzezenie,35);
            h.For(4);
            Require(h.player.Martwy && h.blood.transform.writes.Count==1,
                    $"stationary swimmer at torso depth {below:F2} game units can be hit");
        }
    }

    static void Sideways(float fps)
    {
        using var h=new SharkFixture(fps);
        h.Wait(BraxChampionsRekin.Stan.Ostrzezenie);var original=h.player.transform.position;
        var line=Vector3.ProjectOnPlane(h.player.TulowPlywaka-h.shark.model.transform.position,Vector3.up).normalized;
        var side=Vector3.Cross(Vector3.up,line);
        int ticks=0;
        while(h.shark.Faza!=BraxChampionsRekin.Stan.Odplywa && ticks++<30*fps)
        {
            h.player.transform.position+=side*(2.5f*Time.deltaTime);
            h.Tick();
        }
        Require(h.shark.Faza==BraxChampionsRekin.Stan.Odplywa && !h.player.Martwy && h.blood.transform.writes.Count==0 && !h.player.clips.played.Contains("SharkDeath"),"swimmer who evades at game stroke speed survives without blood "+fps+" fps");
    }

    static void Exclusions()
    {
        foreach(var which in new[]{"near shore","villa","shallow","city seabed","boat","car","ladder","dry land","loading","different city"})
        {
            using var h=new SharkFixture();
            switch(which) {
            case "near shore":h.player.transform.position=new(300*K,-4,-200*K);break;
            case "villa":h.player.transform.position=new(600*K,-4,-620*K);break;
            case "shallow":Physics.Floor=(x,z)=>Math.Abs(x-h.player.transform.position.x)<3 && Math.Abs(z-h.player.transform.position.z)<3?-10:-18.6f;break;
            case "city seabed":h.player.transform.position=new(330*K,-4,-420*K);break;
            case "boat":h.player.vessel=h.player.gameObject.AddComponent<BraxVessel>();break;
            case "car":h.player.championsCar=h.player.gameObject.AddComponent<BraxChampionsCar>();break;
            case "ladder":h.player.waterMotion=h.player.gameObject.AddComponent<BraxChampionsWater>();h.player.waterMotion.Busy=true;break;
            case "dry land":h.player.ExitSwimmingZone(7);break;
            case "loading":h.player.cityWorld.loading=true;break;
            case "different city":h.player.cityWorld.area="inne";break;
            }
            h.For(2); var a=h.shark.model.transform.position; h.For(15);
            Require(h.shark.Faza==BraxChampionsRekin.Stan.PatrolDomowy && h.ProtectsPlayer
                    && Vector3.Distance(a,h.shark.model.transform.position)>2*SharkFixture.K,
                    "offshore patrol continues without targeting swimmer in condition "+which);
        }
    }

    static void DistantPatrol()
    {
        using var h=new SharkFixture();
        h.player.ExitSwimmingZone(7); h.player.transform.position=h.player.worldSpawn;
        h.For(1);
        var previous=h.shark.model.transform.position;
        float travelled=0, farthest=0;
        for(int i=0;i<3600;i++)
        {
            h.Tick();var p=h.shark.model.transform.position;
            var frame=Vector3.Distance(p,previous); travelled+=frame;previous=p;
            if(frame>7*SharkFixture.K*Time.deltaTime || !h.shark.Daleko(p) || p.y>=h.shark.powierzchnia || p.y<=-18.6f)
                throw new Exception("Home patrol jumps or clips land/surface/seabed at frame "+i+" "+p);
            farthest=Math.Max(farthest,Vector3.Distance(p,h.shark.dom));
        }
        Require(travelled/SharkFixture.K>90 && farthest/SharkFixture.K<52 && h.ProtectsPlayer,
                $"two minutes of autonomous offshore travel with Brax on land: {travelled/SharkFixture.K:F1} m, maximum home radius {farthest/SharkFixture.K:F1} m");
    }

    static void ValidateHomeRoute()
    {
        using var h=new SharkFixture();
        Require(h.shark.SprawdzRewir(), "all 64 swept offshore patrol segments clear");
        var point = h.shark.PunktPatrolu(.31f);
        Physics.Block = point;
        Require(!h.shark.SprawdzRewir(), "hull on just one section rejects that entire home route");
        Physics.Block = null;
        Physics.Floor = (x,z) => Math.Abs(x-point.x)<4 && Math.Abs(z-point.z)<4 ? -5f : -18.6f;
        Require(!h.shark.SprawdzRewir(), "a submerged shelf crossing a section rejects the home route");
        Physics.Floor = (x,z) => -18.6f;
        h.shark.dom = new Vector3(700*K, -6f, -640*K);
        Require(!h.shark.SprawdzRewir(), "home route cannot be installed at the island villa");
    }

    static void TwoEncounters()
    {
        using var h=new SharkFixture();
        h.Wait(BraxChampionsRekin.Stan.Szarza);h.For(18);
        Require(h.player.KoniecGry,"first encounter reaches terminal GAME OVER");
        h.player.Command("reset");
        var originalMesh=h.blood.GetComponent<MeshFilter>().sharedMesh;
        Require(!h.player.Martwy && h.blood.transform.writes.Count==1, "first lethal encounter completes once");
        h.For(28);
        // Re-enter near the animal's current patrol point; no new model is spawned.
        h.player.transform.position=h.shark.model.transform.position+Vector3.right*(10*K);
        h.player.EnterSwimmingZone(7,h.shark.powierzchnia);
        h.Wait(BraxChampionsRekin.Stan.Szarza,45);h.For(1);
        Require(h.player.Martwy && h.blood.transform.writes.Count==2
                && h.blood.GetComponent<MeshFilter>().sharedMesh==originalMesh,
                "second encounter after respawn reuses the same animal and blood mesh");
    }

    static void LifeCycle()
    {
        using var first=new SharkFixture();
        first.Wait(BraxChampionsRekin.Stan.Patrol);
        using var second=new SharkFixture(); // duplicate installation must stay disabled
        for(int i=0;i<20;i++){first.Tick();second.Tick();}
        Require(!second.shark.model.activeSelf && first.shark.model.activeSelf,"one active model when a duplicate scene controller is enabled");
        first.Dispose();second.Wait(BraxChampionsRekin.Stan.Patrol);
        Require(!first.shark.model.activeSelf && second.shark.model.activeSelf,"unload and reload produce exactly one new owner");
    }

    static void Interrupts()
    {
        using(var h=new SharkFixture()){
            h.Wait(BraxChampionsRekin.Stan.Ostrzezenie);
            Time.timeScale=0;var p=h.shark.model.transform.position;
            for(int i=0;i<480;i++)h.Tick();
            Require(h.shark.Faza==BraxChampionsRekin.Stan.Ostrzezenie && h.shark.model.transform.position==p && h.blood.transform.writes.Count==0,"paused warning freezes pose, stage and blood");
            Time.timeScale=1;h.player.ExitSwimmingZone(7);h.For(10);
            Require(!h.player.Martwy && h.blood.transform.writes.Count==0 && h.shark.Faza!=BraxChampionsRekin.Stan.Szarza,"exiting during warning cancels the encounter");
        }
        using(var h=new SharkFixture()){
            h.Wait(BraxChampionsRekin.Stan.Szarza);
            Physics.Block=(h.shark.model.transform.position+h.player.TulowPlywaka)*.5f;
            h.For(2);
            Require(!h.player.Martwy && h.blood.transform.writes.Count==0,"moving obstacle blocks already committed charge");
        }
    }
    static void Main()
    {
        Contact.Run();foreach(var fps in new[]{12f,30f,60f}){Stationary(fps);Sideways(fps);}
        DivingDepths();Exclusions();DistantPatrol();ValidateHomeRoute();LifeCycle();TwoEncounters();Interrupts();
    }
}
