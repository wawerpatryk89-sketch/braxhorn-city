using System;
using System.IO;
using System.Linq;
using Braxhorn.Arena;
using Braxhorn.Arena.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Eight League participants share the daily briefing and station controllers.
// Their own native clips are checked before the scene can be saved. The two
// original actors remain the calibrated input/contact rigs for station play.
public static class BraxObozActors
{
    public const string ScenePath = "Assets/PlayableGenerated/Oboz/BraxhornObozReview.unity";
    const float K = 1.294f;
    // Arena 2 (ring w hali z bali) i Arena 3 (leśna) — środki z unity-tools/oboz/nowe/oboz_nowe.py (A2, A3), w metrach.
    static readonly Vector3 Arena2 = new Vector3(44f, 0f, -74f), Arena3 = new Vector3(-54f, 0f, 5f);
    public static string ArenaTurniejowa = "ARENA 2 · HALA";

    [MenuItem("BRAXHORN/Obóz/Połącz zabudowę z Ligą i trenerem (podgląd, bez APK)")]
    public static void Assemble()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Zakończ Play Mode");
        if (!File.Exists(BraxObozEnvironment.ScenePath)) throw new InvalidOperationException("Najpierw przygotuj zabudowę obozu");
        ObozArenaImport.ImportujWszystko();
        var braxDef = ObozArenaImport.Definicja("BRAX"); var nyxaDef = ObozArenaImport.Definicja("NYXA");
        if (!braxDef || !nyxaDef || !braxDef.prefab || !nyxaDef.prefab) throw new InvalidOperationException("Brak zaimportowanych postaci Areny (BRAX / NYXA)");
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(BraxObozEnvironment.ScenePath, OpenSceneMode.Additive); SceneManager.SetActiveScene(scene);
        try
        {
            var info = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxObozSceneInfo>(true)).Single();
            if (!info.GetComponent<BraxStartZnacznik>()) info.gameObject.AddComponent<BraxStartZnacznik>();
            if (info.player || info.npcs.Length != 0) throw new InvalidOperationException("Scena zawiera już obsadę; odtwórz bazową zabudowę, zamiast dublować postacie");
            var world = info.gameObject.AddComponent<BraxCityWorld>(); world.area = "oboz"; world.doors = info.cabinDoors;
            info.gameObject.AddComponent<BraxObozProgress>();

            // ---------------- BRAX — gracz ----------------
            var hero = Postac("BRAX — gracz (Arena v271)", braxDef, new Vector3(0, .06f, -18), info.transform, 1.846f, out var body, out var ramkaBraxa, out var pozaBraxa);
            var player = hero.AddComponent<BraxGymPlayer>();
            var zawodnik = hero.AddComponent<BraxObozZawodnik>();
            zawodnik.postac = braxDef; zawodnik.gracz = player; zawodnik.ramka = ramkaBraxa; zawodnik.poza = pozaBraxa;
            player.visual = ramkaBraxa; player.clips = null; player.body = body;
            player.bags = Array.Empty<Transform>(); player.cityWorld = world; player.worldSpawn = hero.transform.position;
            player.buildId = "OBOZ_BRAX_ARENA_REVIEW_NOT_RELEASE"; world.player = player; info.player = player;
            info.npcs = Array.Empty<BraxObozNpc>();
            BraxObozServices.BindPlayer(info);
            foreach (var gate in info.GetComponentsInChildren<BraxObozSlidingGate>(true)) gate.player = player;
            player.ConfigureCamera(BraxKameraStandard.Pieszo, 1.65f);
            var camera = new GameObject("Main Camera"); camera.tag = "MainCamera";
            player.view = camera.AddComponent<Camera>(); player.view.nearClipPlane = .1f; player.view.farClipPlane = 600; player.view.fieldOfView = 58;
            camera.AddComponent<AudioListener>();
            // 01.12: obraz obozu po BraxGrafika — bliska płaszczyzna 0,3 m na otwartym (mniej migotania), wagi kości
            // bez limitu dla Braxa i Nyxy, miękkie cienie w ŚREDNIEJ (BraxObozGrafika).
            camera.AddComponent<BraxObozGrafika>();

            // ---------------- miejsca walki ----------------
            var walka = info.gameObject.AddComponent<BraxObozWalka>();
            walka.gracz = player; walka.brax = zawodnik;
            var miejsca = new System.Collections.Generic.List<BraxObozMiejsceWalki>();
            foreach (var arena in info.arenas.Where(a => a))
            {
                string nazwa = arena.label == "OKTAGON" ? "OKTAGON" : arena.label.ToUpperInvariant();
                arena.miejsce = Miejsce(info.transform, nazwa, arena.transform.position, arena.transform.eulerAngles.y, arena.halfSize.x * .9f, arena.halfSize, false, walka, player);
                miejsca.Add(arena.miejsce);
            }
            if (info.transform.Find("OBÓZ NOWE · arena2") != null || ExistsNamed(info.transform, "arena2"))
                // 1.12 wieczór: obszar AKCJI obejmuje fartuch, schody i podłogę przy ringu (5 m od środka) — gracz idzie
                // chodnikiem od wrót, wchodzi po schodach i przy ringu dostaje „TURNIEJ · FINAŁ Z NYXĄ”.
                miejsca.Add(Miejsce(info.transform, "ARENA 2 · HALA", Arena2 * K, 0f, 3.05f * K * .95f, new Vector2(5f, 5f) * K, ArenaTurniejowa == "ARENA 2 · HALA", walka, player));
            else BraxBuildQuality.Warn("OBOZ_ARENA2_BRAK — brak części arena2 w scenie, turniej przeniesiony do pierwszego ringu");
            if (info.transform.Find("OBÓZ NOWE · arena3") != null || ExistsNamed(info.transform, "arena3"))
                miejsca.Add(Miejsce(info.transform, "ARENA 3 · LEŚNA", Arena3 * K, 0f, 5.2f * K * .85f, new Vector2(5.2f, 5.2f) * K, ArenaTurniejowa == "ARENA 3 · LEŚNA", walka, player));
            if (miejsca.Count == 0) throw new InvalidOperationException("Brak ringu / areny na walkę z Nyxą");
            var turniej = miejsca.FirstOrDefault(m => m.turniejowa);
            if (!turniej) { turniej = miejsca[0]; turniej.turniejowa = true; }

            // ---------------- NYXA — przy arenie turniejowej, od strony wejścia ----------------
            // Hala: obok schodów z chodnika (1,7 m w bok, 4,75 m od środka ringu), przodem do wrót — nie na schodach.
            bool hala = turniej.nazwa == "ARENA 2 · HALA";
            var przyArenie = hala
                ? turniej.transform.position + turniej.transform.forward * (4.75f * K) + turniej.transform.right * (1.7f * K)
                : turniej.transform.position + turniej.transform.forward * (turniej.obszar.y + 1.3f * K);
            przyArenie.y = 0f;   // promień do podłoża startuje 3,2 m nad gruntem — pod okapem hali, nie nad dachem
            var nyxaGo = Postac("NYXA — partnerka (Arena v271)", nyxaDef, przyArenie / K, info.transform, 1.78f, out var nyxaBody, out var ramkaNyxy, out var pozaNyxy);
            UnityEngine.Object.DestroyImmediate(nyxaBody);
            var kapsula = nyxaGo.AddComponent<CapsuleCollider>(); kapsula.height = 1.78f * K; kapsula.radius = .3f * K; kapsula.center = Vector3.up * kapsula.height * .5f;
            nyxaGo.transform.rotation = Quaternion.LookRotation(hala ? turniej.transform.forward : -turniej.transform.forward);
            var nyxa = nyxaGo.AddComponent<BraxObozNyxa>();
            nyxa.postac = nyxaDef; nyxa.poza = pozaNyxy; nyxa.ramka = ramkaNyxy; nyxa.gracz = player; nyxa.walka = walka; nyxa.dom = turniej;
            walka.nyxa = nyxa;
            var liga=info.gameObject.AddComponent<BraxObozLiga>();
            liga.walka=walka;walka.liga=liga;
            var ids=BraxLigaTabela.Id;
            liga.dane=new FighterDefinition[ids.Length];
            liga.modele=new FighterPosePlayer[ids.Length];
            for(int i=0;i<ids.Length;i++)
            {
                var def=ObozArenaImport.Definicja(ids[i]);
                if(!def||!def.complete||!def.prefab||new[]{"CAMP_REST","CAMP_GUARD","CAMP_RUN","CAMP_WALK"}
                    .Concat(BraxObozRuchLigi.Cwiczenia).Any(clip=>!def.FindAction(clip)?.clip))
                    throw new InvalidOperationException("Liga · niepełna postać "+ids[i]);
                liga.dane[i]=def;
                // No extra player, camera, colliders or input listeners for the reserve.
                var parent=new GameObject("LIGA · "+def.displayName).transform;
                parent.SetParent(info.transform,false);parent.localScale=Vector3.one*K;
                var go=(GameObject)PrefabUtility.InstantiatePrefab(def.prefab,parent);
                go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
                Materialy(go,ids[i]);
                liga.modele[i]=go.GetComponent<FighterPosePlayer>();
                if(!liga.modele[i])throw new InvalidOperationException("Liga · brak szkieletu "+ids[i]);
                parent.gameObject.SetActive(false);
            }
            foreach(var posilek in info.GetComponentsInChildren<BraxObozPosilek>(true))posilek.nyxa=nyxa;
            // 1.12 wieczór: sceny placu zadań — Nyxa trzyma łapy Braxowi, Brax wspina się po linie (BraxObozNowe.Sceny).
            foreach (var t in info.GetComponentsInChildren<BraxObozTarcze>(true)) { t.nyxa = nyxa; t.brax = zawodnik; t.gracz = player; }
            foreach (var g in info.GetComponentsInChildren<BraxObozWahadlo>(true)) { g.brax = zawodnik; g.gracz = player; }
            foreach (var l in info.GetComponentsInChildren<BraxObozLina>(true)) { l.brax = zawodnik; l.gracz = player; }

            BraxObozCwiczeniaBudowa.Podepnij(info, zawodnik, player);
            BraxObozBiezniaBudowa.Podepnij(info.transform,zawodnik,player);

            // ---------------- HUD: sterowanie walką obozową, plan obozu ----------------
            var hud = new GameObject("OBÓZ · HUD walki i planu").transform; hud.SetParent(info.transform, false);
            var planHud = hud.gameObject.AddComponent<BraxObozPlanHud>(); planHud.zawodnik = zawodnik; planHud.walka = walka;
            var przyciski = hud.gameObject.AddComponent<BraxObozPrzyciski>();
            przyciski.zawodnik = zawodnik; przyciski.walka = walka; przyciski.gracz = player; przyciski.plan = planHud; przyciski.worki = info.bags;

            // The daily camp now starts with this coach's complete briefing.
            BraxObozTrenerBudowa.Postaw(info, player, walka, K);
            if(!info.GetComponentInChildren<BraxObozTrener>(true))
                throw new InvalidOperationException("OBÓZ · brak trenera do obowiązkowej odprawy");
            Ochrona(info.transform,"ochrona_56f0f236",-1);
            Ochrona(info.transform,"ochrona_1c96d333",1);
            BraxObozGlosyBudowa.Podepnij(info.gameObject);   // głosy kwestii (2.12.2026) — brak nagrań = napisy i ruch ust

            info.gameObject.AddComponent<BraxObozFootprintTrail>().Configure(player, Array.Empty<BraxObozNpc>());
            foreach (var station in info.GetComponentsInChildren<BraxObozTrainingStation>(true))
            {
                station.player = player;
                if(station.label!=null && station.label.StartsWith("TARCZE",StringComparison.OrdinalIgnoreCase))
                {
                    station.tarcze=info.GetComponentInChildren<BraxObozTarcze>(true);
                    nyxa.stanowiskoTarcz=station;
                }
            }
            world.points = new[] {
                Point("octagon","OKTAGON",0,-5), Point("rings","RINGI",0,15),
                Point("cabins","DOMKI",-51,-27), Point("bags","WORKI",-23,-40),
                Point("gym","BRAXHORN GYM",-40,34), Point("wc","ŁAŹNIA I WC",-66,-52),
                Point("oval","BIEŻNIA PĘTLA",0,-22), Point("sprint","BIEŻNIA 100 M",BraxObozEnvironment.SprintX,BraxObozEnvironment.SprintZ),
                Point("arena2","ARENA 2 · HALA",44,-66), Point("arena3","ARENA 3 · LEŚNA",-54,-3)
            };
            BraxObozTablicaBudowa.Postaw(info,liga);
            BraxObozPremium.Przeszkody(info.transform);
            BraxObozLocomotionCalibration.ConfigureAll(info);
            BraxObozTrainingSetup.ConfigureLeague(info,liga);
            BraxObozPremium.Zastosuj(info.transform); // nowy wygląd z Blendera: tylko rysowane bryły, po kolizjach i przejściach
            BraxObozKompresja.Zastosuj(info.transform); // surowe tekstury z GLB → ASTC z mipmapami
            info.ownerAppearanceApproved = false; info.mobileRuntimeVerified = false;
            BraxObozMaterials.WriteTextureAudit(info.transform);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Nie zapisano podglądu obozu");
            var report = BraxObozValidation.Check(info);
            Directory.CreateDirectory(BraxObozCharacters.Generated);
            File.WriteAllText(BraxObozCharacters.Generated + "/review-assembly.json", JsonUtility.ToJson(report, true));
            Debug.Log("BRAXHORN_OBOZ zapisano scenę: Liga ("+liga.dane.Length+" zawodników), " + miejsca.Count + " miejsc walki, turniej: " + turniej.nazwa + ". Telefon i wygląd NIEZWERYFIKOWANE.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
        AssetDatabase.SaveAssets();
    }

    static void Ochrona(Transform parent,string id,int strona)
    {
        const string src="Assets/Source/Prywatne/Oboz/";
        string folder=src+"characters/"+id+"/",idle=src+"animations/"+id+"/Idle.fbx";
        if(!File.Exists(idle))idle=src+"animations/trener/TrainerCamp_Idle_fb2ab37c561a.fbx";
        if(!File.Exists(folder+"model.fbx")||!File.Exists(idle))
        {
            BraxBuildQuality.Warn("OBOZ_OCHRONA brak źródeł "+id);
            return;
        }
        GameObject guard=null,root=null;
        try
        {
            const float wzrost=1.88f;
            var spec=new BraxObozCharacters.CharacterSpec{
                id=id,name="Ochrona · "+id,role="ochrona",realHeight=wzrost,
                modelPath=folder+"model.fbx",colorPath=folder+"basecolor.png",normalPath=folder+"normal.png",
                metallicPath=folder+"metallic.png",roughnessPath=folder+"roughness.png",
                glovesVerified=true,sourceIssues=Array.Empty<string>(),
                clips=new[]{new BraxObozCharacters.ClipSpec{name="Idle",path=idle,loop=true,inPlace=true}}
            };
            Physics.SyncTransforms();
            foreach(float z in new[]{-122.4f,-121.2f,-120f})
            {
                var p=new Vector3(strona*5.05f,0,z)*K;
                if(!Physics.Raycast(p+Vector3.up*3.2f*K,Vector3.down,out var hit,7f*K,~(1<<8),QueryTriggerInteraction.Ignore)
                    ||hit.normal.y<.9f||Mathf.Abs(hit.point.y)>.45f*K)continue;
                p.y=hit.point.y+.004f*K;
                if(Physics.CheckCapsule(p+Vector3.up*.45f*K,p+Vector3.up*(wzrost-.36f)*K,.36f*K,~(1<<8),QueryTriggerInteraction.Ignore))continue;
                guard=BraxObozCharacters.CreateCached(spec,K,false,new[]{"Idle"});
                var anim=guard.GetComponent<Animation>();
                if(!anim||!anim.clip)throw new InvalidOperationException("brak Idle");
                anim.playAutomatically=true;anim.cullingType=AnimationCullingType.BasedOnRenderers;
                root=new GameObject("OCHRONA · "+id);root.layer=8;root.transform.SetParent(parent,false);
                root.transform.SetPositionAndRotation(p,Quaternion.LookRotation(new Vector3(-.6f*strona,0,-1f)));
                guard.transform.SetParent(root.transform,false);
                var col=root.AddComponent<CapsuleCollider>();
                col.height=wzrost*K;col.radius=.36f*K;col.center=Vector3.up*(col.height*.5f);
                var rozmowa=root.AddComponent<BraxObozOchroniarzRozmowa>();
                rozmowa.id=id;rozmowa.trener=parent.GetComponentInChildren<BraxObozTrener>(true);
                rozmowa.gracz=rozmowa.trener?rozmowa.trener.gracz:null;
                return;
            }
            BraxBuildQuality.Warn("OBOZ_OCHRONA brak miejsca przy bramie "+id);
        }
        catch(Exception e)
        {
            if(guard)UnityEngine.Object.DestroyImmediate(guard);
            if(root)UnityEngine.Object.DestroyImmediate(root);
            BraxBuildQuality.Warn("OBOZ_OCHRONA pominięto "+id+" "+e.Message);
        }
    }

    static bool ExistsNamed(Transform root, string czesc) => root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "OBÓZ NOWE · " + czesc);

    static BraxCityPoint Point(string id, string label, float x, float z) => new BraxCityPoint { id = id, label = label, position = new Vector3(x, .06f, z) * K };

    // The camp actor and its visual parent share the standard +Z forward axis.
    static GameObject Postac(string nazwa, FighterDefinition def, Vector3 metry, Transform parent, float wzrost, out CharacterController body, out Transform ramka, out FighterPosePlayer poza)
    {
        var root = new GameObject(nazwa); root.transform.SetParent(parent, false); root.layer = 8;
        ramka = new GameObject("Model postaci 3D").transform; ramka.SetParent(root.transform, false);
        ramka.localRotation = Quaternion.identity; ramka.localScale = Vector3.one * K;
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(def.prefab, ramka);
        rig.transform.localPosition = Vector3.zero; rig.transform.localRotation = Quaternion.identity; rig.transform.localScale = Vector3.one;
        poza = rig.GetComponent<FighterPosePlayer>();
        if (!poza) throw new InvalidOperationException(nazwa + ": prefab Areny bez FighterPosePlayer");
        Materialy(rig,nazwa);
        return Umiesc(root,rig,def,nazwa,wzrost,metry,out body);
    }

    static void Materialy(GameObject rig,string nazwa)
    {
        foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
        // STANDARD WYGLĄDU POSTACI (ZASADY 6.1: połysk 0, metal 0, faktura ×1,3): shader Areny jest kopią 1:1 i czyta połysk
        // z mapy, więc w scenie obozu materiały Braxa i Nyxy dostają shader obozu z tymi samymi teksturami.
        var standard = Shader.Find("Braxhorn/Oboz Postac Areny"); int bezStandardu = 0;
        foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                if (standard && mats[i].shader && mats[i].shader.name == "Braxhorn/Source PBR")
                    mats[i] = new Material(mats[i]) { shader = standard, name = mats[i].name + " — standard gry (bez połysku)" };
                else if (!mats[i].shader || mats[i].shader.name != "Braxhorn/Oboz Postac Areny") bezStandardu++;
            }
            r.sharedMaterials = mats;
        }
        if (!standard) BraxBuildQuality.Warn("OBOZ_POSTAC_STANDARD brak shadera „Braxhorn/Oboz Postac Areny” — " + nazwa + " z połyskiem z mapy");
        Debug.Log("BRAX_POSTAC obóz: " + nazwa + " — materiałów BEZ standardu: " + bezStandardu);
    }
    static GameObject Umiesc(GameObject root,GameObject rig,FighterDefinition def,string nazwa,float wzrost,Vector3 metry,out CharacterController body)
    {
        // MIMIKA NA GEOMETRII (2.12.2026): usta z zębami i wnętrzem pyska, powieki — dane z unity-tools/oboz/twarz (eksport.py)
        BraxObozMimika.Zaloz(rig, def.id, nazwa);
        float height = wzrost * K;
        body = root.AddComponent<CharacterController>(); body.height = height; body.radius = .3f * K;
        body.center = Vector3.up * height * .5f; body.stepOffset = .25f * K; body.skinWidth = .035f; body.slopeLimit = 48f;
        root.transform.position = metry * K;
        Physics.SyncTransforms();
        var origin = root.transform.position + Vector3.up * (3.2f * K);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit ground, 7f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            root.transform.position = new Vector3(root.transform.position.x, ground.point.y + .004f * K, root.transform.position.z);
        else Debug.LogWarning("BRAXHORN_OBOZ_SPAWN bez podłoża: " + nazwa);
        return root;
    }

    // Miejsce walki na środku maty / podłoża (promień z góry, poniżej dachu hali), lokalne +X = linia walki.
    static BraxObozMiejsceWalki Miejsce(Transform parent, string nazwa, Vector3 srodek, float yaw, float polowa, Vector2 obszar, bool turniejowa, BraxObozWalka walka, BraxGymPlayer gracz)
    {
        var go = new GameObject("Miejsce walki · " + nazwa); go.transform.SetParent(parent, false);
        float y = srodek.y;
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(srodek.x, srodek.y + 3.0f * K, srodek.z), Vector3.down, out RaycastHit hit, 6f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) y = hit.point.y;
        else BraxBuildQuality.Warn("OBOZ_MIEJSCE_WALKI bez podłoża: " + nazwa);
        go.transform.position = new Vector3(srodek.x, y, srodek.z);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var m = go.AddComponent<BraxObozMiejsceWalki>();
        m.nazwa = nazwa; m.polowa = polowa; m.obszar = obszar; m.turniejowa = turniejowa; m.walka = walka; m.gracz = gracz;
        foreach (var wejscie in parent.GetComponentsInChildren<BraxObozWejscieRingu>(true))
            if (Vector3.ProjectOnPlane(wejscie.transform.position - m.transform.position, Vector3.up).magnitude < .20f * K)
            { m.wejscie = wejscie; break; }
        return m;
    }
}
