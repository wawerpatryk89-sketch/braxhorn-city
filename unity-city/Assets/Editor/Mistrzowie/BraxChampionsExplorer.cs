using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// A complete exploration scene, alongside the player-free region for later additive integration.
public static class BraxChampionsExplorer
{
    public const string ScenePath = "Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity";
    public const string SourceCommit = "001322662fd87b4aefe3d12e65fef969a601932f";
    static float K => BraxClaudeOsiedle.K;
    const int GroundMask = ~((1 << 8) | (1 << 2) | (1 << 29) | (1 << 31));
    static readonly string[] RequiredClips = { "Idle", "Walk", "Run", "Jump", "Punch", "Kick" };

    public static void Generate(string buildId)
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Keep existing exploration scene edits; reviewed regeneration required.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != BraxChampionsFoundation.ScenePath) throw new InvalidOperationException("Open the completed Champions foundation first.");
        // a player camera is an enabled one: the region's own cameras render on demand into their screens, disabled (the
        // LOTOTO studio's TV camera, the KASYNO WAWER office's monitoring) - they are no second player
        if (All<BraxGymPlayer>(scene).Length != 0 || All<Camera>(scene).Count(c => c.enabled) != 0)
            throw new InvalidOperationException("Region already contains a player/camera; do not duplicate it.");
        var rig = new GameObject("Miasto Mistrzow | Brax exploration rig");
        var player = new GameObject("BraxhornPlayer"); player.transform.SetParent(rig.transform, false); player.layer = 8;
        var body = player.AddComponent<CharacterController>();
        body.height = 2.25f; body.radius = .35f; body.center = new Vector3(0, 1.125f, 0);
        body.stepOffset = .36f; body.slopeLimit = 48; body.skinWidth = .035f;
        var hero = BraxChampionsBrax.Create(player.transform, body);
        var animation = hero.GetComponentInChildren<Animation>(true);
        if (!animation) throw new InvalidOperationException(Bohater + " has no original animations.");
        var camera = new GameObject("Brax exploration camera").AddComponent<Camera>();
        camera.transform.SetParent(rig.transform, false); camera.tag = "MainCamera";
        camera.fieldOfView = 55; camera.nearClipPlane = .15f; camera.farClipPlane = BraxChampionsHorizon.ViewDistance;   // the far coast and ridges (owner 10.11 19:51 "panoramę w tle")
        camera.allowHDR = false; camera.allowMSAA = true;
        // Owner 9.11 video: empty white horizon. Real sky: Unity's procedural
        // atmosphere (no texture memory) with a horizon line and a sun disc.
        camera.clearFlags = CameraClearFlags.Skybox; camera.backgroundColor = new Color(.64f, .73f, .79f);
        camera.gameObject.AddComponent<AudioListener>();
        // 5.12 (owner, APK 88: "dosłownie wszystko migota", "wszystkie pasy na drodze też migotają"): OpenGL ES 3 has no reversed
        // depth, its error grows as z^2 / near - the near plane 0.5 in the open (0.25 before, the camera's default) halves it, the
        // same as Miasto R1 since 18.11 (BraxR1Obraz); by a wall the camera still goes to 0.15 (BraxClaudeKamera)
        var kameraBlisko = camera.gameObject.AddComponent<BraxClaudeKamera>(); kameraBlisko.daleko = .5f;
        // 5.12 the frame's colour as the owner's colour rule of 31.10 ("lekki grading: nasycenie +10…+20 %, kontrast +5…+10 %, bez
        // tintu; jedyny post-process, bez bloomu"), the numbers of the Osiedle and Miasto R1 (BraxClaudeKolor 1.15 / 1.06) done
        // the way big games grade (owner 5.12 "jeżeli może być lepiej, to zrób wszystko jak w dużych grach"): vibrance instead of
        // a flat saturation, an S-curve that clips nothing, dithering against banding (Braxhorn/ChampionsKolor)
        var kolor = camera.gameObject.AddComponent<BraxClaudeKolor>();
        kolor.shader = Shader.Find("Braxhorn/ChampionsKolor"); kolor.nasycenie = 1.15f; kolor.kontrast = 1.06f;
        if (!kolor.shader) { kolor.shader = Shader.Find("Braxhorn/OsiedleKolor"); BraxBuildQuality.Warn("DO POPRAWKI KOLOR_KADRU brak shadera Braxhorn/ChampionsKolor - przejście Osiedla"); }
        if (!kolor.shader) BraxBuildQuality.Warn("DO POPRAWKI KOLOR_KADRU brak shaderów koloru - kadr bez korekty koloru");
        // owner 10.11 09:07 "stały problem": the game graphics modes cut the view at 170-540 m, buildings popped in
        camera.gameObject.AddComponent<BraxChampionsZasiegWidzenia>();
        // Brax receives the same world light as the surroundings. Camera-attached
        // portrait lights stacked three extra directional lights on his skin only.
        var runtime = player.AddComponent<BraxGymPlayer>();
        runtime.waterMotion = player.AddComponent<BraxChampionsWater>();
        runtime.visual = hero.transform; runtime.clips = animation; runtime.body = body; runtime.view = camera;
        runtime.bags = Array.Empty<Transform>(); runtime.buildId = buildId;
        runtime.walkOnly = false; runtime.playFullActionClips = true; runtime.hideWhenCameraClose = false;
        runtime.initialCameraYaw = 180f;
        var world = new GameObject("Miasto Mistrzow exploration").AddComponent<BraxCityWorld>();
        world.transform.SetParent(rig.transform, false); world.area = "mistrzowie"; world.player = runtime; runtime.cityWorld = world;
        Physics.SyncTransforms();
        var start = Ground(new Vector3(600, .16f, 700) * K);
        body.enabled = false; player.transform.position = start + Vector3.up * .04f; body.enabled = true;
        player.transform.rotation = Quaternion.identity; runtime.worldSpawn = player.transform.position;
        var cameraTarget = player.transform.position + Vector3.up * 1.65f;
        camera.transform.position = cameraTarget + Quaternion.Euler(19f, 0f, 0f) * Vector3.back * BraxKameraStandard.Pieszo;
        camera.transform.LookAt(cameraTarget);
        var points = new List<BraxCityPoint> {
            new BraxCityPoint { id="champion_north", label="CHAMPION ARENA — PÓŁNOC", position=start },
            new BraxCityPoint { id="hotel_braxhorn", label="Hotel BRAXHORN — wejście", position=Ground(new Vector3(828,.16f,815)*K) }
        };
        foreach (var station in All<Transform>(scene).Where(t=>t.name.EndsWith("| reused city metro")))
            points.Add(new BraxCityPoint { id="metro_"+station.name.Substring(0,2), label=station.name.Substring(0,station.name.LastIndexOf('|')).Trim(),
                position=Ground(station.TransformPoint(BraxClaudeMetro.ChampionsWalkingRoute()[0])) });
        BraxChampionsStacjaPaliw.DodajPunkty(scene, points);
        world.points = points.ToArray();
        // Functional copy of the same source sport car available to the estate.
        // Single parked car near A1 west parking; no replacement meshes or roads.
        BraxChampionsCarBuilder.Generate(rig.transform);
        // owner 17.11 00:20 "podstaw z 3 auta z naszej kolekcji": Porsche 918, Audi R8, Dodge Challenger beside it, driveable
        BraxChampionsKolekcjaAut.Generate(rig.transform);
        // owner 9.12 22:10-22:11 ("Policję stawiasz koło komisariatu", "Ambulanse koło szpitala", "postój taksówek ... koło
        // plaży", "będę chciał sobie jechać po mieście"): his estate's police, SPKP bus, ambulances and taxi, driveable
        BraxChampionsPojazdyMiasta.Generate(rig.transform);
        BraxM214.Postaw(rig.transform);
        // Existing Android HUD creates one persistent instance at runtime. Editor/PC uses the same player command API.
        player.AddComponent<BraxChampionsDesktopInput>().player = runtime;
        AddDaylight(rig.transform);
        var review=rig.AddComponent<BraxChampionsVisualReview>();review.view=camera;review.player=runtime;
        var foundation=JsonUtility.FromJson<BraxChampionsFoundation.Foundation>(File.ReadAllText("Assets/Source/Mistrzowie/Foundation.json"));var plant=foundation.plants[0];
        review.labels=new[]{"01-map","02-arena","03-hotel","04-grass-near","05-grass-far"};
        review.positions=new[]{new Vector3(1100,480,1050)*K,new Vector3(600,1.8f,705)*K,
            new Vector3(817,1.8f,815)*K,new Vector3(plant.x-2,1.5f,plant.z-2)*K,
            new Vector3(plant.x-16,2.5f,plant.z-16)*K};
        review.targets=new[]{new Vector3(600,0,450)*K,new Vector3(600,25,800)*K,
            new Vector3(885,22,815)*K,new Vector3(plant.x,.16f,plant.z)*K,
            new Vector3(plant.x,.16f,plant.z)*K};
        SeatsOnTheirSurfaces(scene);
        BraxChampionsKlady.SprawdzPozycje(runtime, All<BraxChampionsKlad>(scene));
        BraxChampionsRafaBuild.SprawdzDno(All<BraxChampionsRafa>(scene).FirstOrDefault());
        BraxChampionsFoundation.Optional("MISTRZOWIE_REKIN: model, ruch szczęk i drożny rewir na głębokim morzu",
            () => BraxChampionsRekinBuild.Postaw(rig.transform, runtime));
        BraxChampionsFoundation.Optional("Fauna miejscowa", () => BraxFaunaBuild.Postaw(rig.transform, camera.transform));
        BraxChampionsRuchome.Odblokuj(scene);                // 23.11: moving parts never static-batched (the money wheel stood still)
        DoorwaysClear(scene);
        FloorsSolid(scene);
        // owner 7.12 23:34 ("w basenie tak samo"): the head-first dive and the way out of the water at the pools' edges
        BraxChampionsFoundation.Optional("baseny: skok na główkę i wyjście z wody przy brzegach", () => BraxChampionsBrzegiBasenow.Uzbroj(scene));
        // owner 8.12 20:18 ("Alkochol ... ma być ten mój prawdziwy"): where his bottles stand, in the build's log
        BraxChampionsFoundation.Optional("alkohol właściciela: podsumowanie", BraxChampionsAlkohol.Podsumuj);
        SunShadows(scene);
        SmallThingsLayers(scene);
        // 23.11 (owner "trawa ... nie płaska", "długa", "to jest dobra trawa"): every lawn grows 3D Bermuda grass near the camera
        BraxChampionsTrawa3DBuild.Generate(scene, rig.transform);
        rig.AddComponent<BraxChampionsWydajnosc>().kamera = camera;
        Physics.SyncTransforms(); Validate(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Exploration scene save failed.");
    }

    // Owner 12.11 12:21 / 12:55 (photo: Brax "sits" under the ceiling of a flat, "siedziałem na suficie"): the interior kit
    // writes a seat's height (BraxSeat.surfaceY, a world height) when the piece is built - before the building's root is
    // scaled by K, turned and put on its ground datum, and before a floor is copied to its storey. A seat on an upper floor
    // kept the height of the unscaled plan: the player was put a storey lower, under that flat's ceiling. Every kit seat
    // stands exactly on its surface, so its height is read back from where it finally is.
    static void SeatsOnTheirSurfaces(Scene scene)
    {
        int all = 0, moved = 0; float worst = 0f;
        foreach (var s in All<BraxSeat>(scene))
        {
            if (!s.name.StartsWith("Siedzisko: ", StringComparison.Ordinal)) continue;      // W.Siedzisko: the object is the surface point
            all++; float y = s.transform.position.y, d = Mathf.Abs(s.surfaceY - y);
            if (d > .02f) { moved++; worst = Mathf.Max(worst, d); s.surfaceY = y; EditorUtility.SetDirty(s); }
        }
        Debug.Log("A1_SEATS kit seats=" + all + " heightCorrected=" + moved + " worstError=" + worst.ToString("F2") + " m");
    }

    // Owner 12.11 11:39 / 13:42: "słupy stoją przy wejściach", "posprawdzać, czy gdzieś słupy nie stoją w jakichś przejściach
    // ... to jest globalny problem wasz, zastawianie czegokolwiek". Every door of the region (swing, automatic, sliding) is
    // tested in the finished scene: the space a person needs before and behind it (the leaf's width less 10 cm, from 0.3 to
    // 1.2 m off the door, from 0.3 to 1.9 m over its sill) must hold no solid collider but the door's own. Each find is one
    // A1_DOORWAY_BLOCKED line in the build log with the door, the side and what stands there - a list to repair from.
    static void DoorwaysClear(Scene scene)
    {
        Physics.SyncTransforms();
        var doors = new List<(Transform root, Transform[] leaves, string name)>();
        foreach (var d in All<BraxCityDoor>(scene)) if (d.leaves != null) doors.Add((d.transform, d.leaves, d.label + " (" + d.name + ")"));
        foreach (var d in All<BraxDrzwiAutomatyczne>(scene)) doors.Add((d.transform, new[] { d.skrzydloL, d.skrzydloP }, d.nazwa + " (" + d.name + ")"));
        foreach (var d in All<BraxDrzwiPrzesuwne>(scene)) if (d.skrzydla != null) doors.Add((d.transform, d.skrzydla, d.etykieta + " (" + d.name + ")"));
        int tested = 0, blocked = 0; var hits = new Collider[24];
        foreach (var (root, leaves, name) in doors)
        {
            if (!root.gameObject.activeInHierarchy) continue;             // streamed floors are copies of a tested floor
            Bounds? box = null; Transform first = null; Bounds local = default;
            foreach (var leaf in leaves)
            {
                if (!leaf) continue;
                foreach (var r in leaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (box == null) box = r.bounds; else { var b = box.Value; b.Encapsulate(r.bounds); box = b; }
                    var mf = r.GetComponent<MeshFilter>();
                    if (!first && mf && mf.sharedMesh) { first = r.transform; local = mf.sharedMesh.bounds; }
                }
            }
            if (box == null || !first) continue;
            // the door's plane: the thinnest axis of the leaf's own mesh
            var ls = Vector3.Scale(local.size, first.lossyScale);
            Vector3 normal = ls.x <= ls.z ? first.right : first.forward; normal.y = 0;
            if (normal.sqrMagnitude < .01f) continue;
            normal.Normalize(); var along = Vector3.Cross(Vector3.up, normal);
            var w = box.Value; float width = Mathf.Abs(Vector3.Dot(w.size, new Vector3(Mathf.Abs(along.x), 0, Mathf.Abs(along.z))));
            if (width < .5f * K || w.size.y < 1.5f * K) continue;        // wardrobe and cabinet leaves are not doorways
            tested++;
            var rot = Quaternion.LookRotation(normal, Vector3.up);
            var half = new Vector3(Mathf.Max(.15f, width * .5f - .05f * K), .8f * K, .45f * K);
            foreach (float side in new[] { -1f, 1f })
            {
                var centre = new Vector3(w.center.x, w.min.y + 1.1f * K, w.center.z) + normal * (side * .75f * K);
                int n = Physics.OverlapBoxNonAlloc(centre, half, hits, rot, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = hits[i]; if (!c || c.transform.IsChildOf(root) || root.IsChildOf(c.transform)) continue;
                    bool own = false; foreach (var leaf in leaves) if (leaf && c.transform.IsChildOf(leaf)) own = true;
                    if (own || c is CharacterController || c.attachedRigidbody) continue;
                    blocked++;
                    if (blocked <= 300) Debug.Log("A1_DOORWAY_BLOCKED door='" + name + "' at " + w.center.ToString("F1") + " side=" + (side > 0 ? "front" : "back") + " by='" + c.name + "' under '" + (c.transform.parent ? c.transform.parent.name : "-") + "' size=" + c.bounds.size.ToString("F2"));
                    break;
                }
            }
        }
        Debug.Log("A1_DOORWAYS tested=" + tested + " of " + doors.Count + " blockedSides=" + blocked);
    }

    // 5.12 (owner after APK 88: "budki na plaży jak wchodzę do środka spadam w dół ... wszystko trzeba sprawdzić"): the
    // promenade's shops had a drawn floor over the foundation's hole and no collider under it (BraxChampionsPromenade has it
    // now). The same mistake is looked for in the whole finished scene: a flat, opaque floor the player can step onto from
    // the walkable ground beside it (from at most a step under it to 60 cm over it), with no collider at its surface, gets a
    // mesh collider of its own; floors reached only over such a floor are found in the next round (up to 8). Each one is an
    // A1_FLOOR_MADE_SOLID line in the build log - a list to check. Water, glass and cut-outs, vehicles, moving bodies and LOD
    // copies are never touched; a ceiling, a roof, a table or a bench is no floor (nothing walkable beside it within a step).
    static readonly System.Text.RegularExpressions.Regex Woda = new System.Text.RegularExpressions.Regex(
        @"morze|woda|wody|water|pool|basen|fontann|fountain|jacuzzi|ocean|lustr|mirror|plycizn",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static void FloorsSolid(Scene scene)
    {
        Physics.SyncTransforms();
        var cand = new List<(MeshRenderer r, MeshCollider c, Vector3[] s)>();
        var temp = new HashSet<Collider>();
        int flat = 0;
        foreach (var r in All<MeshRenderer>(scene))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.GetComponent<Collider>()) continue;
            if (r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<LODGroup>() || r.GetComponentInParent<BraxChampionsCar>() || r.GetComponentInParent<BraxVessel>()) continue;
            var b = r.bounds;
            if (b.size.y > .35f * K || Mathf.Min(b.size.x, b.size.z) < .9f * K) continue;
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || mf.sharedMesh.vertexCount < 3) continue;
            if (Woda.IsMatch(r.name) || (r.transform.parent && Woda.IsMatch(r.transform.parent.name))) continue;
            bool skip = false;
            foreach (var m in r.sharedMaterials)
                if (!m || m.renderQueue >= 2450 || Woda.IsMatch(m.name) || (m.shader && Woda.IsMatch(m.shader.name))) { skip = true; break; }
            if (skip) continue;
            flat++;
            var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
            temp.Add(mc); cand.Add((r, mc, null));
        }
        Physics.SyncTransforms();
        // the floor's own surface: up to 9 points of its top face
        for (int i = 0; i < cand.Count; i++)
        {
            var (r, mc, _) = cand[i]; var b = r.bounds; var pts = new List<Vector3>();
            for (int ix = 0; ix < 3; ix++) for (int iz = 0; iz < 3; iz++)
            {
                var o = new Vector3(Mathf.Lerp(b.min.x, b.max.x, .15f + .35f * ix), b.max.y + .5f * K, Mathf.Lerp(b.min.z, b.max.z, .15f + .35f * iz));
                if (mc.Raycast(new Ray(o, Vector3.down), out var h, b.size.y + 1f * K) && h.normal.y > .9f) pts.Add(h.point);
            }
            cand[i] = (r, mc, pts.ToArray());
        }
        // a real collider's top (not one of the floors on trial) from up over the point to down under it
        bool Solid(Vector3 at, float up, float down, float minNormal)
        {
            foreach (var hit in Physics.RaycastAll(at + Vector3.up * up, Vector3.down, up + down, GroundMask, QueryTriggerInteraction.Ignore))
                if (!temp.Contains(hit.collider) && hit.normal.y > minNormal) return true;
            return false;
        }
        int solid = 0, made = 0, rounds = 0; var left = new List<int>();
        for (int i = 0; i < cand.Count; i++)
        {
            var s = cand[i].s;
            if (s.Length == 0) continue;
            bool all = true; foreach (var p in s) if (!Solid(p, .25f * K, .30f * K, .5f)) { all = false; break; }
            if (all) solid++; else left.Add(i);
        }
        var keep = new HashSet<int>();
        for (bool more = true; more && rounds < 8; rounds++)
        {
            more = false;
            foreach (int i in left)
            {
                if (keep.Contains(i)) continue;
                var b = cand[i].r.bounds; float top = cand[i].s[0].y; foreach (var p in cand[i].s) top = Mathf.Max(top, p.y);
                float o = .45f * K; bool reach = false;
                foreach (var (dx, dz) in new[] { (-1f, 0f), (1f, 0f), (0f, -1f), (0f, 1f), (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                {
                    var q = new Vector3(dx < 0 ? b.min.x - o : dx > 0 ? b.max.x + o : b.center.x, top, dz < 0 ? b.min.z - o : dz > 0 ? b.max.z + o : b.center.z);
                    if (Solid(q, .60f, .40f, .7f)) { reach = true; break; }
                }
                if (!reach) continue;
                keep.Add(i); temp.Remove(cand[i].c); more = true; made++;
                if (made <= 200)
                    Debug.Log("A1_FLOOR_MADE_SOLID '" + cand[i].r.name + "' under '" + (cand[i].r.transform.parent ? cand[i].r.transform.parent.name : "-") +
                              "' at " + b.center.ToString("F1") + " size=" + b.size.ToString("F1") + " round=" + (rounds + 1));
            }
        }
        foreach (var c in temp) if (c) UnityEngine.Object.DestroyImmediate(c);
        Physics.SyncTransforms();
        Debug.Log("A1_FLOORS flatOpaqueWithoutCollider=" + flat + " standingOnACollider=" + solid + " madeSolid=" + made + " rounds=" + rounds);
    }

    // Owner 12.11 12:22-13:37: "na średnim nie ma cieni ... w mieście R1 cienie, drzewa, wszystko", "ma być tak jak w R1 ...
    // mają być cienie". The region's materials move from the city's CityStaticPBR (no shadow passes) to the region's own
    // Braxhorn/ChampionsPBR (the same shader + the sun's shadows; the same properties, so nothing else changes). What is in
    // the open casts and takes the sun's shadow; what stands under a roof neither casts nor takes it - interiors keep their
    // light as it is (their own walls and roof would otherwise shadow every room). Under a roof = at least four of five
    // points over the renderer's top have something above them within 150 m: a collider, or the drawn geometry of any
    // large object (roofs and slabs have no colliders of their own, so every renderer over 6 m gets a mesh collider for the
    // length of this test only). Flat ground and paint (under 0.5 m high) take shadows but do not cast; blended glass
    // neither. The graphics modes decide the rest as in R1 (BraxGrafika: ŚREDNIA hard shadows to 35 m, WYSOKA soft further).
    public const string ShadowShader = "Braxhorn/ChampionsPBR";
    static void SunShadows(Scene scene)
    {
        var from = Shader.Find(BraxCityMaterials.ShaderName); var to = Shader.Find(ShadowShader);
        if (!from || !to || ShaderUtil.ShaderHasError(to))
        {
            BraxBuildQuality.Warn("DO POPRAWKI A1_SUN_SHADOWS shader " + ShadowShader + (to ? " has errors" : " missing") + ": the region keeps CityStaticPBR (no shadows)");
            return;
        }
        var all = All<MeshRenderer>(scene);
        var temp = new List<MeshCollider>();
        foreach (var r in all)
        {
            if (!r.gameObject.activeInHierarchy || r.GetComponent<Collider>()) continue;
            var size = r.bounds.size; if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 6f * K) continue;
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || mf.sharedMesh.vertexCount < 3) continue;
            var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc);
        }
        bool backfaces = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; Physics.SyncTransforms();
        int moved = 0, open = 0, casters = 0, covered = 0; var seen = new HashSet<Material>();
        try
        {
            foreach (var r in all)
            {
                bool region = false, opaque = true;
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    if (m.shader == from && seen.Add(m)) { int queue = m.renderQueue; m.shader = to; m.renderQueue = queue; EditorUtility.SetDirty(m); moved++; }
                    region |= m.shader == to; opaque &= m.renderQueue < 3000;
                }
                if (!region) continue;
                var b = r.bounds; int over = 0;
                if (r.gameObject.activeInHierarchy)
                    foreach (var (dx, dz) in new[] { (0f, 0f), (-.25f, -.25f), (.25f, -.25f), (-.25f, .25f), (.25f, .25f) })
                        if (Physics.Raycast(new Vector3(b.center.x + dx * b.size.x, b.max.y + .05f, b.center.z + dz * b.size.z), Vector3.up, 150f * K, ~0, QueryTriggerInteraction.Ignore)) over++;
                bool roofed = !r.gameObject.activeInHierarchy || over >= 4;      // streamed floors and rooms are interiors
                if (roofed || !opaque) { r.receiveShadows = false; r.shadowCastingMode = ShadowCastingMode.Off; covered++; continue; }
                r.receiveShadows = true; open++;
                bool flat = b.size.y < .5f * K;
                r.shadowCastingMode = flat ? ShadowCastingMode.Off : ShadowCastingMode.On; if (!flat) casters++;
            }
        }
        finally
        {
            Physics.queriesHitBackfaces = backfaces;
            foreach (var mc in temp) if (mc) UnityEngine.Object.DestroyImmediate(mc);
            Physics.SyncTransforms();
        }
        Debug.Log("A1_SUN_SHADOWS shader=" + ShadowShader + " materials=" + moved + " open=" + open + " casters=" + casters + " underRoofOrGlass=" + covered + " testColliders=" + temp.Count);
    }

    // Small things are not drawn to the 18 km far plane (BraxChampionsWydajnosc): a renderer under 4 m (K) goes to layer
    // 20 (drawn to 260 world units), under 1.2 m to layer 21 (90 units). Only plain renderers on the default layer with
    // no collider of their own - buildings, ground, big merged meshes, trees, the player, mirrors and vehicles stay.
    static void SmallThingsLayers(Scene scene)
    {
        int small = 0, tiny = 0;
        foreach (var r in All<MeshRenderer>(scene))
        {
            var g = r.gameObject;
            if (g.GetComponent<Collider>() || g.GetComponentInParent<Rigidbody>() || g.GetComponentInParent<LODGroup>()) continue;
            if (g.layer != 0 && g.layer != BraxChampionsWydajnosc.WarstwaDrobne && g.layer != BraxChampionsWydajnosc.WarstwaMale) continue;
            if (BraxChampionsPodzial.Znak(r)) { g.layer = 0; continue; }
            if (g.layer != 0 || g.GetComponentInParent<Animator>() || g.GetComponentInParent<Animation>()) continue;
            var size = r.bounds.size; float m = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (m <= 0f) continue;
            if (m < 1.2f * K) { g.layer = BraxChampionsWydajnosc.WarstwaDrobne; tiny++; }
            else if (m < 4f * K) { g.layer = BraxChampionsWydajnosc.WarstwaMale; small++; }
        }
        Debug.Log("A1_SMALL_LAYERS under4m=" + small + " (to " + BraxChampionsWydajnosc.ZasiegMale + ") under1.2m=" + tiny + " (to " + BraxChampionsWydajnosc.ZasiegDrobne + ")");
        // This is the shared end of the shadow pass in both single-run and split scene generation.
        BraxChampionsFoundation.Optional("Miasto Mistrzów | blokada kamery przy stropach i ścianach",
            () => BraxChampionsCameraShell.Generate(scene));
    }

    static void AddDaylight(Transform rig)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.55f,.63f,.71f);
        RenderSettings.ambientEquatorColor = new Color(.38f,.44f,.43f);
        RenderSettings.ambientGroundColor = new Color(.23f,.27f,.22f); RenderSettings.fog = false;
        // owner 10.11 19:12: a real 360 HDR sky (BraxChampionsSky); the procedural atmosphere stays only as the fallback
        var hdrSky = BraxChampionsSky.Create();
        var skyShader = hdrSky ? null : Shader.Find("Skybox/Procedural");
        // owner 7.12 ("Panoramę tak też do nas zabrać, bo tamtą usunąć ... i tą zabrać"): the Estate's photo mountains over
        // the same sky (BraxChampionsPanorama); without the photo strip the plain HDR sky as before
        var skyGory = hdrSky ? BraxChampionsPanorama.Create(hdrSky) : null;
        if (hdrSky) RenderSettings.skybox = skyGory ? skyGory : hdrSky;
        // owner 7.12 21:50 ("chmury się zmieniają ... bo się przesuwają"): where the drifting clouds start, from the real clock
        if (skyGory) rig.gameObject.AddComponent<BraxChampionsNiebo>();
        else if (skyShader)
        {
            var sky = new Material(skyShader) { name = "Champions procedural daylight sky" };
            sky.SetFloat("_SunDisk", 2f); sky.SetFloat("_SunSize", .035f); sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", .92f); sky.SetFloat("_Exposure", 1.15f);
            sky.SetColor("_SkyTint", new Color(.46f, .55f, .66f)); sky.SetColor("_GroundColor", new Color(.33f, .36f, .30f));
            AssetDatabase.CreateAsset(sky, "Assets/PlayableGenerated/Mistrzowie/Materials/champions_procedural_sky.mat");
            RenderSettings.skybox = sky;
        }
        else if (!hdrSky) Debug.LogWarning("CHAMPIONS_SKY_PROCEDURAL_SHADER_MISSING: solid colour background kept");
        // owner 10.11 19:44-19:51 "I panoramy nie widzę tylko niebo", "daj panoramę w tle": the sea to the horizon, the coast,
        // hills and mountain ridges round the region, hazed into the HDR sky by the scene fog (BraxChampionsHorizon)
        BraxChampionsHorizon.Generate();
        var sun = new GameObject("Champions exploration daylight").AddComponent<Light>(); sun.transform.SetParent(rig, false);
        sun.type = LightType.Directional; sun.intensity = 1.08f; sun.color = new Color(1,.97f,.92f);
        // the sun stands where the region's surfaces are lit from (BraxCityMaterials.SunDirection, the _SunDirection of every
        // material): its real shadows (Braxhorn/ChampionsPBR) then fall away from the lit faces, not across them
        sun.transform.rotation = Quaternion.LookRotation(-BraxCityMaterials.SunDirection); sun.shadows = LightShadows.Soft;
        // 5.12 (owner, APK 88: "3/4 rzeczy migota"): bias 0.04 / normal 0.25 gave shadow acne - bands crawling over every lit wall
        // and street as the camera moves (Miasto R1 measured the same on 18.11 and went to Unity's 0.05 / 0.4)
        sun.shadowStrength = .67f; sun.shadowBias = .05f; sun.shadowNormalBias = .4f; RenderSettings.sun = sun;
        QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 60;
        QualitySettings.shadowResolution = ShadowResolution.Medium; QualitySettings.shadowCascades = 2;
        JednoSwiatlo(sun);
    }

    // 5.12 (owner: "zrób wszystko tak jak powinno być, jak to robią duże gry", "zależy mi na jak najwyższym realizmie"): ONE light
    // for every shader of the region. Until now the region's own surfaces (Braxhorn/ChampionsPBR: buildings, paving, cars,
    // furniture) had a sun of their own, 2.4/pi x _SunColor (a white surface facing it 0.73) and a sky of their own (0.65 x
    // _SkyColor: 0.27 on an up-facing white surface), while the sand, grass, sea, Brax and the people (Unity's sun) had 1.08
    // (1.02) and an ambient of 0.34: the sand by the promenade 35 % brighter than the paving next to it at the same albedo.
    // And the shadow strength 0.67 left a third of the sun in every shadow (lit : shade 1.8 : 1 - washed-out shadows).
    // Now (linear luminance of a white surface): the sun 1.0 facing it, the sky 0.30 on an up-facing surface, for every shader
    // (BraxChampionsSwiatlo scales ChampionsPBR's own constants to the same numbers); shadows 0.9 (lit : shade 2.9 : 1 on the
    // ground, a sunny day; 1.0 = physical, 0.9 keeps the shadow edges' aliasing soft on a phone). 18 % grey in the sun = the
    // photo's middle grey; a white wall facing the sun does not burn out. Hues of the sun and the sky unchanged.
    public const float SloncePion = 1f, NieboGora = .30f, SilaCieni = .9f;
    const float PbrSlonce = 2.4f, PbrNiebo = .65f;                                   // ChampionsPBR's defaults (_SunIntensity, _AmbientIntensity)
    static readonly Color PbrBarwaSlonca = new Color(1f, .98f, .94f), PbrBarwaNieba = new Color(.60f, .68f, .78f);   // its _SunColor, _SkyColor
    static float Lum(Color linear) => .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;

    static void JednoSwiatlo(Light sun)
    {
        sun.intensity = SloncePion / Lum(sun.color.linear);
        sun.shadowStrength = SilaCieni;
        // Unity's ambient (Standard and surface shaders): the trilight's sky brought to NieboGora, the horizon and the ground
        // by the same factor (their hues and ratios kept)
        float k = NieboGora / Lum(RenderSettings.ambientSkyColor.linear);
        RenderSettings.ambientSkyColor = (RenderSettings.ambientSkyColor.linear * k).gamma;
        RenderSettings.ambientEquatorColor = (RenderSettings.ambientEquatorColor.linear * k).gamma;
        RenderSettings.ambientGroundColor = (RenderSettings.ambientGroundColor.linear * k).gamma;
        var sw = sun.gameObject.AddComponent<BraxChampionsSwiatlo>();
        sw.slonce = SloncePion / (PbrSlonce / Mathf.PI * Lum(PbrBarwaSlonca.linear));
        sw.otoczenie = NieboGora / (PbrNiebo * Lum(PbrBarwaNieba.linear));
        Debug.Log("A1_SWIATLO sun=" + sun.intensity.ToString("F3") + " shadows=" + SilaCieni.ToString("F2") + " ambientScale=" + k.ToString("F3") +
                  " ChampionsPBR sun x" + sw.slonce.ToString("F3") + " sky x" + sw.otoczenie.ToString("F3") + " (one light for every shader, 5.12)");
    }

    static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<T>(true)).ToArray();

    static Vector3 Ground(Vector3 approximate)
    {
        if (!Physics.Raycast(approximate+Vector3.up,Vector3.down,out var hit,2f,GroundMask,QueryTriggerInteraction.Ignore))
            { BraxBuildQuality.Issue(new InvalidOperationException("Missing exploration floor: "+approximate)); return approximate; }
        if (Mathf.Abs(hit.point.y-approximate.y)>.45f) BraxBuildQuality.Issue(new InvalidOperationException("Unexpected exploration floor height: "+hit.collider.name));
        return hit.point;
    }

    static void ClearCapsule(Vector3 feet, CharacterController body)
    {
        var a=feet+Vector3.up*(body.radius+body.skinWidth+.02f);
        var b=feet+Vector3.up*(body.height-body.radius);
        if (Physics.CheckCapsule(a,b,body.radius,GroundMask,QueryTriggerInteraction.Ignore))
            BraxBuildQuality.Issue(new InvalidOperationException("Brax spawn/approach is obstructed: "+feet));
    }

    public const string Bohater = "Brax";

    public static int SprawdzKlipyWodne(Scene scene, out string[] potwierdzone)
    {
        var loaded = All<BraxGymPlayer>(scene);
        if (loaded.Length != 1 || !loaded[0].visual || loaded[0].visual.name != Bohater ||
            !loaded[0].waterMotion || !loaded[0].clips)
            throw new InvalidOperationException("Saved scene missing original Brax or water controls");
        var nazwy = new List<string>();
        foreach (string name in BraxChampionsWater.Clips)
        {
            var waterClip = loaded[0].clips.GetClip(name);
            if (!waterClip || !waterClip.legacy || waterClip.length <= 0f || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(waterClip)))
                throw new InvalidOperationException("Saved Brax missing water clip: " + name);
            nazwy.Add(waterClip.name);
        }
        potwierdzone = nazwy.ToArray();
        return loaded[0].clips.GetClipCount();
    }

    public static int Validate(Scene scene) => Validate(scene, out _);

    public static int Validate(Scene scene, out string[] potwierdzone)
    {
        int liczbaKlipow = SprawdzKlipyWodne(scene, out potwierdzone);
        try
        {
        var players=All<BraxGymPlayer>(scene); if(players.Length!=1) throw new InvalidOperationException("Exactly one Brax required.");
        var p=players[0];
        if(!p.visual||p.visual.name!=Bohater||!p.body||!p.clips||!p.view||!p.cityWorld||p.cityWorld.player!=p||p.cityWorld.area!="mistrzowie")
            throw new InvalidOperationException("Incomplete Brax/world/camera references.");
        if((p.transform.lossyScale-Vector3.one).sqrMagnitude>.000001f||Mathf.Abs(p.body.height-2.25f)>.001f)
            throw new InvalidOperationException("Brax has been scaled twice or capsule differs from estate.");
        if(p.walkOnly||!p.playFullActionClips||p.initialCameraYaw!=180f||p.bags==null)
            throw new InvalidOperationException("Missing estate locomotion configuration.");
        if(All<Camera>(scene).Count(c=>c.enabled)!=1||All<AudioListener>(scene).Length!=1||!p.view.CompareTag("MainCamera")||!p.view.GetComponent<BraxClaudeKamera>())
            throw new InvalidOperationException("Single player camera/listener required.");
        if(All<BraxTouchControls>(scene).Length!=0) throw new InvalidOperationException("Android HUD is bootstrapped once; no serialized duplicate.");
        var desktop=p.GetComponent<BraxChampionsDesktopInput>(); if(!desktop||desktop.player!=p) throw new InvalidOperationException("Desktop exploration input missing.");
        var skin=p.visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if(skin.Length==0||skin.Any(r=>!r.sharedMesh||r.bones==null||r.bones.Length==0||r.bones.Any(b=>!b)))
            throw new InvalidOperationException("Original Brax skin/bones missing.");
        foreach(var r in skin)
        {
            if(string.IsNullOrEmpty(AssetDatabase.GetAssetPath(r.sharedMesh)))throw new InvalidOperationException("Unsaved Brax mesh.");
            foreach(var m in r.sharedMaterials)
            {
                if(!m||!m.shader||m.shader.name!="Braxhorn/HeroPremium"||ShaderUtil.ShaderHasError(m.shader))throw new InvalidOperationException("Missing Brax shader.");
                foreach(var property in new[]{"_MainTex","_BumpMap","_Orm"})
                {
                    var texture=m.GetTexture(property);
                    if(!texture)throw new InvalidOperationException("Missing source texture: "+property);
                }
            }
        }
        foreach(var name in RequiredClips)
        {
            var clip=p.clips.GetClip(name);
            if(!clip||!clip.legacy||clip.length<=0||string.IsNullOrEmpty(AssetDatabase.GetAssetPath(clip)))
                throw new InvalidOperationException("Missing saved Brax animation: "+name);
        }
        if(p.clips.GetClip("Walk")==p.clips.GetClip("Run")) throw new InvalidOperationException("Run must use the real estate run clip.");
        var points=p.cityWorld.points;
        var expected = new HashSet<string> { "champion_north", "hotel_braxhorn", "metro_M1", "metro_M2", "metro_M3", "metro_M4", "metro_M5", "metro_M6" };
        var stationPoints = new List<BraxCityPoint>();
        BraxChampionsStacjaPaliw.DodajPunkty(scene, stationPoints);
        foreach (var point in stationPoints) expected.Add(point.id);
        if (points == null || points.Length != expected.Count || points.Any(x => x == null) || !expected.SetEquals(points.Select(x => x.id)))
            throw new InvalidOperationException("Expected unique destinations for arena, hotel, six metro stations and each available petrol station entrance.");
        foreach(var point in points)ClearCapsule(Ground(point.position),p.body);
        if((p.transform.position-p.worldSpawn).sqrMagnitude>.0001f)throw new InvalidOperationException("Reset spawn differs from initial spawn.");
        for(int i=0;i<=20;i++)ClearCapsule(Ground(new Vector3(600,.16f,700+i*.25f)*K),p.body);
        return liczbaKlipow;

        }
        catch (System.InvalidOperationException qualityError)
        {
            BraxBuildQuality.Issue(qualityError); return -1;
        }
    }
}

