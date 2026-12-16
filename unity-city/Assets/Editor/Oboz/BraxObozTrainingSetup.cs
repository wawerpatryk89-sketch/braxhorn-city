using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class BraxObozTrainingSetup
{
    const float K = BraxObozSceneInfo.WorldScale;
    const string NavPath = BraxObozCharacters.Generated + "/CampNavigation.asset";

    [Serializable] class RouteCheck
    {
        public string from, to, status;
        public Vector3 start, end;
        public bool complete;
    }
    [Serializable] class RouteReport
    {
        public string commit;
        public bool complete, phoneTested;
        public List<RouteCheck> routes = new List<RouteCheck>();
    }

    // Called by the League assembly, without creating the obsolete six-NPC
    // routine. Only the subsequent normal world preparation bakes this data.
    public static void ConfigureLeague(BraxObozSceneInfo scene,BraxObozLiga liga)
    {
        if(!scene||!liga||!scene.player)throw new InvalidOperationException("Brak sceny Ligi do przygotowania przejść");
        Physics.SyncTransforms();
        var destinations=new List<KeyValuePair<string,Vector3>>();
        var coach=scene.GetComponentInChildren<BraxObozTrener>(true);
        var start=coach?coach.transform.position+coach.transform.forward*(4f*K):scene.player.transform.position;
        destinations.Add(new KeyValuePair<string,Vector3>("ZBIÓRKA",start));
        var board=scene.GetComponentInChildren<BraxObozTablica>(true);
        if(board)destinations.Add(new KeyValuePair<string,Vector3>("TABLICA WYNIKÓW",board.transform.position-board.transform.forward*(2.3f*K)));
        foreach(var station in scene.GetComponentsInChildren<BraxObozTrainingStation>(true))
        {
            var p=station.maPunktSprzetu?station.punktSprzetu:station.transform.position;
            destinations.Add(new KeyValuePair<string,Vector3>(station.label,p));
        }
        var bagRoutes=new List<RouteCheck>();
        foreach(var bag in scene.GetComponentsInChildren<BraxWorek>(true))
        {
            bool floor=BraxObozLiga.PodejscieDoWorka(bag,out var podejscie);
            bagRoutes.Add(new RouteCheck{from="ZBIÓRKA",to="WOREK "+(bagRoutes.Count+1)+" · "+bag.name,
                start=start,end=podejscie,status=!bag.isActiveAndEnabled?"InactiveBag":floor?null:"NoFloor"});
        }
        foreach (var ring in scene.GetComponentsInChildren<BraxObozMiejsceWalki>(true))
        {
            destinations.Add(new KeyValuePair<string,Vector3>(ring.nazwa + " · ŚRODEK MATY", ring.transform.position));
            if (ring.wejscie && ring.wejscie.przed && ring.wejscie.za)
            {
                destinations.Add(new KeyValuePair<string,Vector3>(ring.nazwa + " · PRZED WEJŚCIEM", ring.wejscie.przed.position));
                destinations.Add(new KeyValuePair<string,Vector3>(ring.nazwa + " · ZA WEJŚCIEM", ring.wejscie.za.position));
            }
        }
        var bounds=new Bounds(start,Vector3.one*4f*K);
        foreach(var point in destinations)bounds.Encapsulate(point.Value);
        foreach(var bagRoute in bagRoutes)bounds.Encapsulate(bagRoute.end);
        // Include the entire evening route in the bake even if a training
        // station moves away from the west side of the grounds.
        var evening=new List<RouteCheck>();
        var meal=scene.GetComponentsInChildren<BraxObozMiejscePosilku>(true).FirstOrDefault(m=>m.podejscie);
        var beds=scene.GetComponentsInChildren<BraxObozLozko>(true);
        var morning=new List<RouteCheck>();
        var night=new List<RouteCheck>();
        var assigned=new HashSet<int>();
        bool rowReady=BraxObozLiga.WyznaczSzereg(coach?coach.transform:null,BraxObozHarmonogram.Zawodnikow,out var row,out _);
        if(!rowReady)BraxBuildQuality.Warn("OBOZ_LIGA_NAV brak kompletu miejsc zbiórki");
        foreach(var bed in beds)
        {
            if(!bed.wyjscie||!bed.przejscie||!bed.prog||!bed.drzwi)continue;
            string who="DOMEK "+(bed.domek+1)+" / "+(bed.numer+1);
            var points=new List<Vector3>{bed.wyjscie.position,bed.przejscie.position,bed.prog.position,bed.drzwi.position};
            int slot=bed.domek*2+bed.numer;
            if(rowReady&&bed.numer>=0&&bed.numer<2&&slot>=0&&slot<row.Length&&assigned.Add(slot))
            {
                points.Add(row[slot]);
                bounds.Encapsulate(row[slot]);
            }
            var labels=new[]{"ŁÓŻKO","KORYTARZ","PRÓG","GANEK","ZBIÓRKA"};
            for(int j=0;j+1<points.Count;j++)
            {
                bounds.Encapsulate(points[j]);
                morning.Add(new RouteCheck{from=who+" "+labels[j],to=labels[j+1],start=points[j],end=points[j+1]});
                if(j<3)night.Add(new RouteCheck{from=who+" "+labels[j+1],to=labels[j],start=points[j+1],end=points[j]});
            }
        }
        foreach(var seat in scene.GetComponentsInChildren<BraxObozMiejsceOgniska>(true))
        {
            if(!seat.wyjscie)continue;
            var outside=seat.wyjscie.position;
            string spot="OGNISKO "+seat.numer;
            if(meal)evening.Add(new RouteCheck{from="PO KOLACJI "+seat.numer,to=spot,
                start=BraxObozTrener.PunktPoPosilku(meal.podejscie,seat.numer),end=outside});
            var bed=beds.FirstOrDefault(b=>b.domek*2+b.numer==seat.numer);
            if(bed&&bed.drzwi)evening.Add(new RouteCheck{from=spot,to="PRZED DOMKIEM "+(bed.domek+1),
                start=outside,end=bed.drzwi.position});
        }
        foreach(var route in evening){bounds.Encapsulate(route.start);bounds.Encapsulate(route.end);}
        foreach(var race in scene.GetComponentsInChildren<BraxObozWyscig>(true))
        {
            for(int n=0;n<=64;n++)
            {
                var p=race.Tor.Pozycja(BraxObozTorBiegu.Pasy-1,race.Tor.Dystans*n/64.0);
                bounds.Encapsulate(new Vector3((float)p.X,race.poziom,(float)p.Z)*K);
            }
        }
        bounds.Expand(new Vector3(12f,8f,12f)*K);
        var sources=new List<NavMeshBuildSource>();
        var ruchomePrzejscia = new List<NavMeshBuildMarkup>();
        foreach (var entry in scene.GetComponentsInChildren<BraxObozWejscieRingu>(true))
            if (entry.skrzydlo) ruchomePrzejscia.Add(new NavMeshBuildMarkup { root = entry.skrzydlo, ignoreFromBuild = true });
        // Omit only moving leaves, never the door frame, walls or floor.
        var leaves=new HashSet<Transform>();
        foreach(var door in scene.GetComponentsInChildren<BraxCityDoor>(true))
            if(door.leaves!=null)foreach(var leaf in door.leaves)
                if(leaf&&leaves.Add(leaf))ruchomePrzejscia.Add(new NavMeshBuildMarkup{root=leaf,ignoreFromBuild=true});
        // Navigation sees the openable passage. Runtime sweeps still see the
        // actual moving gate colliders and wait until the visible ropes open.
        NavMeshBuilder.CollectSources(scene.transform,~((1<<8)|(1<<29)),NavMeshCollectGeometry.PhysicsColliders,0,
            ruchomePrzejscia,sources);
        if(sources.Count==0)throw new InvalidOperationException("Brak kolizji do przejść zawodników");
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentHeight=2.45f;settings.agentRadius=.43f;settings.agentClimb=.30f;settings.agentSlope=40f;
        settings.overrideVoxelSize=true;settings.voxelSize=.09f;
        foreach(var issue in settings.ValidationReport(bounds))BraxBuildQuality.Warn("OBOZ_LIGA_NAV_CONFIG "+issue);
        Directory.CreateDirectory(BraxObozCharacters.Generated);
        var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
        if(data)
        {
            if(!NavMeshBuilder.UpdateNavMeshData(data,settings,sources,bounds))throw new InvalidOperationException("Nie odświeżono przejść Ligi");
            EditorUtility.SetDirty(data);
        }
        else
        {
            data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(!data)throw new InvalidOperationException("Nie zbudowano przejść Ligi");
            data.name="Obóz · przejścia Ligi zgodne z kolizją";AssetDatabase.CreateAsset(data,NavPath);
        }
        liga.nawigacjaZajec=data;
        var report=new RouteReport{commit=Environment.GetEnvironmentVariable("GITHUB_SHA"),complete=true};
        var instance=NavMesh.AddNavMeshData(data);
        try
        {
            bool startOK=NavMesh.SamplePosition(start,out var from,2.2f*K,NavMesh.AllAreas);
            var path=new NavMeshPath();
            foreach(var point in destinations.Skip(1))
            {
                bool endOK=NavMesh.SamplePosition(point.Value,out var to,1.5f*K,NavMesh.AllAreas);
                bool found=startOK&&endOK&&NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path);
                bool complete=found&&path.status==NavMeshPathStatus.PathComplete;
                report.routes.Add(new RouteCheck{from="ZBIÓRKA",to=point.Key,start=start,end=point.Value,
                    complete=complete,status=found?path.status.ToString():"NoPath"});
                report.complete&=complete;
                if(!complete)BraxBuildQuality.Warn("OBOZ_LIGA_BRAK_TRASY ZBIÓRKA → "+point.Key);
            }
            if(evening.Count!=20)
            {
                report.complete=false;
                BraxBuildQuality.Warn("OBOZ_LIGA_NAV: odcinki wieczorne "+evening.Count+"/20");
            }
            if(morning.Count!=40||assigned.Count!=BraxObozHarmonogram.Zawodnikow||beds.Length!=BraxObozHarmonogram.Zawodnikow)
            {
                report.complete=false;
                BraxBuildQuality.Warn("OBOZ_LIGA_NAV: odcinki poranne "+morning.Count+"/40");
            }
            if(night.Count!=30)
            {
                report.complete=false;
                BraxBuildQuality.Warn("OBOZ_LIGA_NAV: odcinki od ganku do łóżka "+night.Count+"/30");
            }
            if(bagRoutes.Count!=14)
            {
                report.complete=false;
                BraxBuildQuality.Warn("OBOZ_LIGA_NAV: podejścia do worków "+bagRoutes.Count+"/14");
            }
            foreach(var route in evening.Concat(morning).Concat(night).Concat(bagRoutes))
            {
                // An absent floor cannot be repaired by snapping to nearby geometry.
                if(route.status!=null)
                {
                    report.complete=false;
                    report.routes.Add(route);
                    BraxBuildQuality.Warn("OBOZ_LIGA_BRAK_TRASY "+route.from+" → "+route.to+" "+route.status);
                    continue;
                }
                // Match the league walker, including its maximum vertical step
                // for snapping a route endpoint to the navigation surface.
                bool begin=NavMesh.SamplePosition(route.start,out var a,.65f*K,NavMesh.AllAreas);
                bool finish=NavMesh.SamplePosition(route.end,out var b,.65f*K,NavMesh.AllAreas);
                bool found=begin&&finish&&Mathf.Abs(a.position.y-route.start.y)<.4f*K&&
                    Mathf.Abs(b.position.y-route.end.y)<.4f*K&&NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);
                route.complete=found&&path.status==NavMeshPathStatus.PathComplete;
                route.status=found?path.status.ToString():"NoPath";
                report.routes.Add(route);
                report.complete&=route.complete;
                if(!route.complete)BraxBuildQuality.Warn("OBOZ_LIGA_BRAK_TRASY "+route.from+" → "+route.to);
            }
        }
        finally{if(instance.valid)instance.Remove();}
        File.WriteAllText(BraxObozCharacters.Generated+"/league-navigation-review.json",JsonUtility.ToJson(report,true));
        EditorUtility.SetDirty(liga);
        Debug.Log("OBOZ_LIGA_NAV źródła="+sources.Count+" trasy="+report.routes.Count+" komplet="+report.complete+" telefon=false");
    }

    public static void Configure(BraxObozSceneInfo scene)
    {
        var routine = scene.gameObject.AddComponent<BraxObozTrainingRoutine>(); routine.player = scene.player;
        string[] order = { "kade", "zyro", "vorn", "gorr", "rakk", "mis" };
        routine.participants = order.Select(id => scene.npcs.Single(n => n.characterId == id)).ToArray();
        var bagCandidates = scene.bags.Where(b => b.transform.position.z < -30 * K && b.transform.position.z > -45 * K).ToArray();
        routine.trainingBags = new[] { -23f, 23f }.Select(x => bagCandidates.OrderBy(b =>
            (new Vector2(b.transform.position.x / K, b.transform.position.z / K) - new Vector2(x,-38)).sqrMagnitude).First()).ToArray();
        if (routine.trainingBags[0] == routine.trainingBags[1]) BraxBuildQuality.Warn("Dwa zajęcia wymagają różnych worków — nieodebrane, raport");
        var points = new[] { new Vector3(-.7f,.38f,-5)*K, new Vector3(.7f,.38f,-5)*K,
            BagPlace(routine.trainingBags[0]), BagPlace(routine.trainingBags[1]),
            new Vector3(-7,.06f,-20)*K, new Vector3(-4,.06f,-20)*K };
        routine.places = new Transform[6];
        for (int i=0;i<6;i++)
        {
            var node = new GameObject(i<2 ? "Miejsce sparingu "+i : i<4 ? "Miejsce worka "+i : "Miejsce odpoczynku "+i).transform;
            node.SetParent(scene.transform,false); node.position=points[i]; routine.places[i]=node;
        }
        routine.sparringArenas = new[] { "OKTAGON", "Ring 1", "Ring 2" }
            .Select(label => scene.arenas.Single(a => a.label == label)).ToArray();
        routine.sparringPlaces = new Transform[6];
        for (int i=0;i<6;i++)
        {
            var arena = routine.sparringArenas[i/2];
            var node = new GameObject(arena.label + " — miejsce pary " + (i%2)).transform;
            node.SetParent(scene.transform,false);
            node.position = arena.transform.position + new Vector3(i%2==0?-.7f:.7f, i<2?.38f:1.04f, 0)*K;
            routine.sparringPlaces[i] = node;
        }
        foreach(var bag in scene.bags)bag.pauseWith=scene.player;
        var sources=new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(scene.transform,~(1<<8),NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentHeight=2.45f;settings.agentRadius=.43f;settings.agentClimb=.30f;settings.agentSlope=40;
        settings.overrideVoxelSize=true;settings.voxelSize=.09f;
        var bounds=new Bounds(new Vector3(0,5,10)*K,new Vector3(130,20,160)*K);
        var problems=settings.ValidationReport(bounds);
        if(problems.Length!=0)
        {
            // NavMesh settings warnings are QUALITY / ROUTE diagnostics, not
            // licence, source or compiler errors. Avoid aborting a test APK.
            foreach(var problem in problems)
                BraxBuildQuality.Warn("NAVMESH_CONFIG do sprawdzenia: "+problem);
            // Default voxel rasterization is a stable, less aggressive
            // fallback than the tuned 0.09m grid; preserve actual colliders.
            settings.overrideVoxelSize=false;
            foreach(var problem in settings.ValidationReport(bounds))
                BraxBuildQuality.Warn("NAVMESH_CONFIG po ustawieniach domyślnych: "+problem);
        }
        var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
        if(data)
        {
            if(!NavMeshBuilder.UpdateNavMeshData(data,settings,sources,bounds))throw new InvalidOperationException("Nie odświeżono siatki przejść obozu");
            EditorUtility.SetDirty(data);
        }
        else
        {
            data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(!data)throw new InvalidOperationException("Nie zbudowano siatki przejść obozu");
            data.name="Obóz — przejścia zgodne z kolizją";AssetDatabase.CreateAsset(data,NavPath);
        }
        routine.navigationData=data;
        var instance=NavMesh.AddNavMeshData(data);
        try
        {
            foreach (var place in routine.sparringPlaces)
            {
                if(!NavMesh.SamplePosition(place.position,out var arenaHit,.8f,NavMesh.AllAreas))
                    BraxBuildQuality.Warn("Arena poza trasą: "+place.name);
                else place.position=arenaHit.position;
            }
            for(int i=0;i<6;i++)
            {
                bool onNav = NavMesh.SamplePosition(points[i],out var hit,.8f,NavMesh.AllAreas);
                if(!onNav)BraxBuildQuality.Warn("Stanowisko poza trasą: "+i);
                var placement = onNav ? hit.position : points[i];
                routine.places[i].position=placement;
                var npc=routine.participants[i];npc.transform.position=placement+Vector3.up*(.015f*K); // 1.5 cm nad NavMesh; grawitacja CharacterController sprowadza na podłogę
                npc.routine=routine;
                var agent=npc.gameObject.AddComponent<NavMeshAgent>();agent.enabled=false;
                agent.agentTypeID=settings.agentTypeID;agent.updatePosition=false;agent.updateRotation=false;
                agent.radius=npc.body.radius;agent.height=npc.body.height;agent.baseOffset=0;
                agent.speed=npc.walkSpeed;agent.acceleration=12;agent.angularSpeed=240;agent.stoppingDistance=.16f;
                agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;agent.avoidancePriority=30+i*5;
                npc.navigation=agent;
                // Preserve the old serialized route API for other consumers; all points are real destinations.
                npc.route=routine.places; npc.activities=Array.Empty<BraxObozActivity>();
            }
            var destinations=routine.places.Skip(2).Concat(routine.sparringPlaces).ToArray();
            var path=new NavMeshPath();
            var report = new RouteReport { commit = Environment.GetEnvironmentVariable("GITHUB_SHA"), complete = true };
            for(int a=0;a<destinations.Length;a++)for(int b=0;b<destinations.Length;b++)if(a!=b)
            {
                bool found=NavMesh.CalculatePath(destinations[a].position,destinations[b].position,NavMesh.AllAreas,path);
                bool complete=found && path.status==NavMeshPathStatus.PathComplete;
                report.routes.Add(new RouteCheck { from=destinations[a].name, to=destinations[b].name,
                    start=destinations[a].position, end=destinations[b].position,
                    status=found?path.status.ToString():"NoPath", complete=complete });
                report.complete &= complete;
            }
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../build/CampLifeReview"));
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"navigation-review.json"),JsonUtility.ToJson(report,true));
            if(!report.complete)
            {
                var failed=report.routes.First(r=>!r.complete);
                BraxBuildQuality.Warn("Brak przejścia: "+failed.from+" → "+failed.to+
                    " ("+failed.start+" → "+failed.end+", "+failed.status+"); raport navigation-review.json");
            }
        }
        finally{if(instance.valid)instance.Remove();}
        BraxObozAudioSetup.Configure(scene,routine);
        AssetDatabase.SaveAssets();
        Debug.Log("BRAXHORN_OBOZ plan=6_postaci_3_areny_2_worki_2_odpoczynek trasy=patrz_navigation-review.json runtime_niepotwierdzony");
    }
    static Vector3 BagPlace(BraxWorek bag)
    {var p=bag.transform.position;p.y=.06f*K;p.z+=K;return p;}
}
