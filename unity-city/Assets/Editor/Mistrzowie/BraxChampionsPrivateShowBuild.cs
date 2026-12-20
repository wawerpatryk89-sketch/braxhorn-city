using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Owner-supplied B2 assets. Coordinates are nominal metres; the hall applies K once later.
// Derived Legacy clips and face materials are separate from the original GLB assets.
public static partial class BraxChampionsKasynoSprzet
{
    const string PrivateShowAudioFile = "BRAXHORN_Private_Audio_Full.glb";
    const string PrivateShowStageFile = "WAWER_Small_Dance_Stage_Animated.glb";

    const string PrivateShowDancer01File = "WAWER_Tancerka_01_Animacje.glb";
    const string PrivateShowDancer02File = "WAWER_Tancerka_02_Animacje.glb";
    const string PrivateShowDancer03File = "WAWER_Tancerka_03_Animacje.glb";
    const string PrivateShowBossFile = "WAWER_Boss.glb";

    static Vector3 PrivateShowPoint(Vector3 blender, float floor)
    {
        return new Vector3(blender.x - 30.5f, floor + blender.z, 21.7f - blender.y);
    }

    static Transform PrivateShowNamed(Transform model, string name)
    {
        var nodes = model.GetComponentsInChildren<Transform>(true);
        var exact = nodes.FirstOrDefault(t => t.name == name);
        if (exact) return exact;
        string key = PrivateShowKey(name);
        // Importers may replace punctuation in Blender names. Never guess between two nodes.
        var candidates = nodes.Where(t => PrivateShowKey(t.name) == key).Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    static GameObject PrivateShowInstance(Transform parent, string file)
    {
        var source = PrivateOwnerSource(Path.GetFileNameWithoutExtension(file));
        if (!source)
        {
            BraxBuildQuality.Warn("T11_PRIVATE_SHOW_ASSET_MISSING " + PrivateModels + "/" + file);
            return null;
        }
        var instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (!instance) throw new InvalidDataException("Cannot instantiate " + file);
        // Keep every imported node name: animation binding paths can include the source root.
        instance.transform.SetParent(parent, false);
        // Unpack this scene instance only, so splitting the authored audio groups is legal.
        // Imported asset data and shared mesh/material references are not edited.
        if (PrefabUtility.IsPartOfPrefabInstance(instance))
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        return instance;
    }

    static GameObject PrivateShowAuthored(Transform parent, string file, string label, Vector3 position, float yaw)
    {
        var slot = new GameObject(label);
        slot.transform.SetParent(parent, false);
        try
        {
            var model = PrivateShowInstance(slot.transform, file);
            if (!model) { UnityEngine.Object.DestroyImmediate(slot); return null; }
            // Do not recenter from animated bounds, normalize height or apply K here.
            slot.transform.localPosition = position;
            slot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.quality = SkinQuality.Bone4;
                skin.updateWhenOffscreen = true;
            }
            return slot;
        }
        catch { UnityEngine.Object.DestroyImmediate(slot); throw; }
    }

    static void PrivateOwnerAudio(Transform room, float floor)
    {
        var audioRoot = new GameObject("T11 B2 | oryginalny zestaw audio 8 grup");
        audioRoot.transform.SetParent(room, false);
        try
        {
            var model = PrivateShowInstance(audioRoot.transform, PrivateShowAudioFile);
            if (!model) { UnityEngine.Object.DestroyImmediate(audioRoot); return; }
            string[][] groups =
            {
                new[] { "01_Tower_L" }, new[] { "02_Tower_R" }, new[] { "03_Subwoofer" },
                new[] { "04_Amplifier", "05_Streamer", "06_Receiver", "07_Turntable", "08_Audio_Rack" }
            };
            var positions = new[]
            {
                new Vector3(-1.85f, -2.68f, 0f), new Vector3(1.85f, -2.68f, 0f),
                new Vector3(-2.40f, -2.70f, 0f), new Vector3(-3.72f, -2.50f, 0f)
            };
            // Resolve every source group before moving anything; no partially scattered audio set.
            var authoredGroups = new Dictionary<string, Transform>();
            foreach (string groupName in groups.SelectMany(g => g))
            {
                var group = PrivateShowNamed(model.transform, groupName);
                if (!group) throw new InvalidDataException(PrivateShowAudioFile + " missing group " + groupName);
                authoredGroups.Add(groupName, group);
            }
            for (int groupIndex = 0; groupIndex < groups.Length; groupIndex++)
            {
                var slot = new GameObject(groupIndex == 3 ? "04–08 BRAXHORN audio rack" : groups[groupIndex][0]);
                slot.transform.SetParent(audioRoot.transform, false);
                var content = new GameObject("Source geometry");
                content.transform.SetParent(slot.transform, false);
                foreach (string groupName in groups[groupIndex])
                    authoredGroups[groupName].SetParent(content.transform, true);
                var bounds = PrivateOwnerBounds(slot.transform, content);
                content.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                slot.transform.localPosition = PrivateShowPoint(positions[groupIndex], floor);
                slot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                // Collide with the supplied enclosure/rack meshes, not a box around the whole set.
                foreach (var mesh in content.GetComponentsInChildren<MeshFilter>(true))
                {
                    string meshName = mesh.gameObject.name.ToLowerInvariant();
                    if (mesh.sharedMesh && (meshName.Contains("black_ash") || meshName.Contains("black_anodized")))
                        PrivateShowMeshCollider(mesh);
                }
            }
            UnityEngine.Object.DestroyImmediate(model); // Empty imported wrapper after all eight groups were moved.
            Debug.Log("T11_PRIVATE_AUDIO groups=8 placements=4 source=" + PrivateShowAudioFile + " scale=nominal K=appliedByHallLater");
        }
        catch (Exception ex)
        {
            UnityEngine.Object.DestroyImmediate(audioRoot);
            BraxBuildQuality.Warn("T11_PRIVATE_AUDIO_FAILED " + ex.Message);
        }
    }

    static void PrivateOwnerShow(Transform room, float floor, GameObject stage, BraxSeat miejsceSzefa)
    {
        var showRoot = new GameObject("T11 B2 | parkiet i występy");
        showRoot.transform.SetParent(room, false);
        try
        {
            var controller = showRoot.AddComponent<BraxChampionsPrivateShow>();
            // showRoot has an identity local transform; these are the room's nominal coordinates.
            controller.salaLokalnie = new Bounds(new Vector3(-30.5f, floor + 1.6f, 21.7f), new Vector3(11f, 3.2f, 10f));
            controller.czasBezGosci = 10f;
            controller.klatka = room.GetComponentInChildren<BraxChampionsPrivateCage>(true);
            // Keep the original face/voice indices. The floor and pole share one actor in slot 0.
            controller.tancerki = new Animation[3];
            if (stage)
                controller.kurtyna = PrivateShowAnimation(stage, PrivateShowStageFile, new[] { "Curtain_Open", "Curtain_Close", "Hold_Open" });
            else BraxBuildQuality.Warn("T11_PRIVATE_CURTAIN_MISSING supplied stage was not imported");

            // Start exactly at the authored Floor_Dance / Gift_To_Pole seam.
            var dancer01 = PrivateShowAuthored(showRoot.transform, PrivateShowDancer01File, "WAWER tancerka01 | parkiet",
                PrivateShowPoint(new Vector3(3.90f, .08f, 0f), floor), 0f);
            if (dancer01)
            {
                controller.tancerkaPrezent = dancer01.transform;
                controller.koniecPrezentLokalnie = dancer01.transform.localPosition;
                controller.tancerki[0] = PrivateShowAnimation(dancer01, PrivateShowDancer01File,
                    new[] { "Idle_Club", "Floor_Dance", BraxChampionsPrivateShow.Dojscie }
                        .Concat(BraxChampionsPrivateShow.Rura).ToArray());
                var rig = PrivateShowNamed(dancer01.transform, "WAWER_Tancerka_01_Rig");
                if (rig && controller.tancerki[0] && controller.tancerki[0].GetClip("Idle_Club"))
                {
                    PrivateShowSample(controller.tancerki[0], "Idle_Club", false);
                    controller.korzenTancerkiPrezent = rig;
                    controller.korzenPozycjaSpoczynkowa = rig.localPosition;
                    controller.korzenRotacjaSpoczynkowa = rig.localRotation;
                    if (stage) controller.biodraPrezent = PrivateShowNamed(rig, "mixamorig:Hips");
                    if (!controller.biodraPrezent)
                        BraxBuildQuality.Warn("T11_PRIVATE_STAGE_UNAVAILABLE missing stage or hips; floor dance only");
                }
            }

            controller.scenaLokalnie = PrivateShowPoint(new Vector3(0f, -2.495f, .215f), floor);
            // The second performer has her own skin, 65-joint animation and dialogue.
            // One pole. Start the show behind the curtain.
            if (stage)
            {
                var lewa = PrivateShowNamed(stage.transform, "WAWER_Curtain_Functional_Left");
                var prawa = PrivateShowNamed(stage.transform, "WAWER_Curtain_Functional_Right");
                if (lewa && prawa)
                {
                    controller.polowyKurtyny = new[] { lewa, prawa };
                    controller.parkowanieKurtyny = new[] { lewa.localPosition, prawa.localPosition };
                    foreach (var panel in controller.polowyKurtyny)
                        GameObjectUtility.SetStaticEditorFlags(panel.gameObject, 0);
                }
                else BraxBuildQuality.Warn("T11 B2 | brak ruchomych połówek kurtyny");
                var dancer02 = PrivateShowAuthored(showRoot.transform, PrivateShowDancer02File,
                    "WAWER tancerka02 | pierwszy występ na rurze", controller.scenaLokalnie, 180f);
                if (dancer02)
                {
                    controller.tancerkaScena = dancer02;
                    controller.tancerki[1] = PrivateShowAnimation(dancer02, PrivateShowDancer02File,
                        BraxChampionsPrivateShow.Rura);
                    PrivateShowSample(controller.tancerki[1], BraxChampionsPrivateShow.Rura[0], false);
                }
            }
            var dancer03 = PrivateShowAuthored(showRoot.transform, PrivateShowDancer03File, "WAWER tancerka03 | złota klatka",
                PrivateShowPoint(new Vector3(3.80f, -1.75f, .152f), floor), -90f);
            if (dancer03)
                controller.tancerki[2] = PrivateShowAnimation(dancer03, PrivateShowDancer03File, BraxChampionsPrivateShow.Klatka.Concat(new[] { "Idle_Club", BraxChampionsPrivateShow.Wejscie }).ToArray());

            // Match runtime's initial closed-room state, with Ana already on the floor.
            PrivateShowSample(controller.kurtyna, "Curtain_Close", true);
            for (int j = 0; j < controller.polowyKurtyny.Length; j++)
                controller.polowyKurtyny[j].localPosition = controller.parkowanieKurtyny[j] + Vector3.forward * 1.285f;
            PrivateShowSample(controller.tancerki[0], "Floor_Dance", false);
            PrivateShowSample(controller.tancerki[2], BraxChampionsPrivateShow.Wejscie, false);
            if (controller.klatka) controller.klatka.Przygotuj(controller.MaWejscie);
            if (controller.tancerki[0]) controller.twarze[0] = PrivateShowFace(controller.tancerkaPrezent, 1,
                (1, "To ty?", "Niespodzianka! Tego się chyba nie spodziewałeś."),
                (2, "Będzie bis?", "Dobrze cię widzieć. Zostaniesz na kolejny numer?"),
                (7, "Słyszysz mnie?", "Chodź bliżej. Przy tej muzyce ledwo cię słyszę."));
            if (controller.tancerki[1]) controller.twarze[1] = PrivateShowFace(controller.tancerkaScena.transform, 2,
                (3, "Dobry wieczór!", "Dobry wieczór. Rozgość się w loży."),
                (4, "Co teraz zatańczysz?", "Masz ochotę na jeszcze jeden obrót?"));
            if (controller.tancerkaScena) controller.tancerkaScena.SetActive(false);
            if (controller.tancerki[2]) controller.twarze[2] = PrivateShowFace(dancer03.transform, 3,
                (5, "Gotowa?", "Zamknę drzwi i zaczynamy."),
                (6, "Co za występ!", "Jak ci się podobało?"),
                (8, "Ile ćwiczyłaś ten obrót?", "Widziałeś ten obrót? Ćwiczyłam go chyba z miesiąc."));
            var seats = room.GetComponent<BraxChampionsPrivateSeats>();
            if (miejsceSzefa && seats)
            {
                controller.szef = PrivateShowBoss(showRoot.transform, miejsceSzefa, floor);
                seats.szef = controller.szef;
                seats.miejsceSzefa = miejsceSzefa;
                EditorUtility.SetDirty(seats);
            }
            else BraxBuildQuality.Warn("T11_PRIVATE_BOSS_SEAT_MISSING left sofa unavailable");
            if (!controller.tancerki[0] || !controller.tancerki[0].GetClip("Floor_Dance") || !controller.korzenTancerkiPrezent)
                BraxBuildQuality.Warn("T11_PRIVATE_FLOOR_UNAVAILABLE missing floor animation or rig");
            EditorUtility.SetDirty(controller);
            Debug.Log("T11_PRIVATE_SHOW configured authoredOrigins=true noBoundsRecentering=true animationCarriers=" +
                controller.tancerki.Count(a => a) + "/3 UnityPlaybackReview=pending");
        }
        catch (Exception ex)
        {
            UnityEngine.Object.DestroyImmediate(showRoot);
            BraxBuildQuality.Warn("T11_PRIVATE_SHOW_FAILED " + ex.Message);
        }
    }

    static BraxChampionsPrivateBoss PrivateShowBoss(Transform parent, BraxSeat seat, float floor)
    {
        // The seat marker is .12 m from the sofa centre. Feet stand at .675 m, then the
        // authored sit moves the pelvis .44 m back onto the top of the velvet cushion.
        var miejsce = parent.InverseTransformPoint(seat.transform.position);
        miejsce.y = floor;
        miejsce.x += .675f - .12f;
        GameObject actor = null;
        try
        {
            actor = PrivateShowAuthored(parent, PrivateShowBossFile, "WAWER | właściciel kasyna",
                BraxChampionsPrivateBoss.Poczatek, 180f);
            if (!actor) return null;
            var clips = BraxChampionsPrivateBoss.Klipy;
            var anim = PrivateShowAnimation(actor, PrivateShowBossFile, clips);
            if (!anim || clips.Any(name => !anim.GetClip(name) || anim.GetClip(name).length <= 0f))
                throw new InvalidDataException("Missing owner animation");
            PrivateShowSample(anim, BraxChampionsPrivateBoss.Stoi, false);
            var face = PrivateShowFace(actor.transform, 4,
                (9, "Dobry wieczór.", "Dobry wieczór. Witam cię w moim kasynie."),
                (10, "Co pijemy?", "Jak lubisz whisky? Z lodem czy bez?"),
                (11, "Tu zawsze tak cicho?", "W strefie VIP zawsze jest ruch. Tutaj możemy spokojnie pogadać."));
            var boss = actor.AddComponent<BraxChampionsPrivateBoss>();
            boss.miejsce = miejsce;
            boss.ruch = anim;
            boss.twarz = face;
            return boss;
        }
        catch (Exception ex)
        {
            if (actor) UnityEngine.Object.DestroyImmediate(actor);
            BraxBuildQuality.Warn("T11_PRIVATE_BOSS_UNAVAILABLE " + ex.Message);
            return null;
        }
    }

    static Texture PrivateShowTexture(Material material, params string[] names)
    {
        foreach (var key in names)
            if (material.HasProperty(key) && material.GetTexture(key)) return material.GetTexture(key);
        return null;
    }

    static BraxMimikaOsiedla PrivateShowExpression(Transform actor, int number)
    {
        // Find the face by its channels, including models whose shoes and skin share a mesh.
        var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .FirstOrDefault(r => r.sharedMesh && r.sharedMesh.blendShapeCount >= 2 &&
                r.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) &&
                Enumerable.Range(0, r.sharedMesh.blendShapeCount).Any(i =>
                    r.sharedMesh.GetBlendShapeName(i).EndsWith("BraxJaw", StringComparison.OrdinalIgnoreCase)));
        if (!skin || !skin.sharedMaterial) return null;
        Mesh mesh = skin.sharedMesh;
        int jaw = -1, round = -1;
        for (int i = 0; i < mesh.blendShapeCount; ++i)
        {
            if (mesh.GetBlendShapeFrameCount(i) == 0) return null;
            string key = mesh.GetBlendShapeName(i);
            if (key.EndsWith("BraxJaw", StringComparison.OrdinalIgnoreCase)) jaw = i;
            if (key.EndsWith("BraxRound", StringComparison.OrdinalIgnoreCase)) round = i;
        }
        if (jaw < 0 || round < 0) return null;
        string id = number.ToString("00");
        string path = PrivateModels.Substring(0, PrivateModels.LastIndexOf('/')) + "/Voice/B2_Face_" + id + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return null;
        if (importer.maxTextureSize != 2048 || !importer.sRGBTexture || !importer.mipmapEnabled ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            importer.alphaSource != TextureImporterAlphaSource.FromInput ||
            importer.wrapMode != TextureWrapMode.Clamp || importer.alphaIsTransparency)
        {
            importer.maxTextureSize = 2048;
            importer.sRGBTexture = importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var shader = Shader.Find("Braxhorn/Obsada Osiedla");
        var source = skin.sharedMaterial;
        var color = PrivateShowTexture(source, "_BaseColorTexture", "_BaseMap", "_MainTex", "_BaseColorMap");
        if (!color) color = source.mainTexture;
        if (!atlas || !shader || !color) return null;
        var normal = PrivateShowTexture(source, "_NormalTexture", "_BumpMap", "_NormalMap");
        string folder = Out + "/PrivateShowFaces";
        PrivateShowAssetFolder(folder);
        string matPath = folder + "/WAWER_B2_" + id + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat)
        {
            mat = new Material(shader) { name = "WAWER_B2_" + id };
            BraxZapisAssetu.Utworz(mat, matPath);
        }
        mat.shader = shader;
        mat.SetTexture("_MainTex", color);
        mat.SetTexture("_FaceTex", atlas);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_MetalMnoznik", 0f);
        mat.SetFloat("_Gladkosc", .19f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        skin.sharedMaterial = mat;
        var driver = actor.gameObject.AddComponent<BraxMimikaOsiedla>();
        driver.enabled = false;
        driver.twarz = skin;
        driver.szczeka = jaw;
        driver.wargi = round;
        return driver;
    }

    static BraxChampionsPrivateFace PrivateShowFace(Transform actor, int number, params (int id, string pytanie, string tekst)[] dialog)
    {
        var head = actor.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
            t.name == "Head" || t.name.EndsWith(":Head", StringComparison.Ordinal) ||
            t.name.EndsWith("_Head", StringComparison.Ordinal));
        if (!head) { BraxBuildQuality.Warn("T11 B2 | brak kości głowy " + number); return null; }
        var driver = PrivateShowExpression(actor, number);
        if (!driver) { BraxBuildQuality.Warn("T11 B2 | brak kanałów mimiki lub materiału " + number); return null; }
        var face = actor.gameObject.AddComponent<BraxChampionsPrivateFace>();
        face.mimika = driver;
        face.gesty = new TextAsset[dialog.Length];
        face.napisy = new string[dialog.Length];
        face.pytania = new string[dialog.Length];
        face.numer = number; face.glowa = head;
        face.kwestie = new AudioClip[dialog.Length]; face.ruch = new TextAsset[dialog.Length];
        face.glos = head.gameObject.AddComponent<AudioSource>();
        face.glos.playOnAwake = false; face.glos.loop = false;
        face.glos.spatialBlend = .7f; face.glos.dopplerLevel = 0f;
        face.glos.rolloffMode = AudioRolloffMode.Linear;
        face.glos.minDistance = 2f * BraxClaudeOsiedle.K; face.glos.maxDistance = 11f * BraxClaudeOsiedle.K;
        for (int i = 0; i < dialog.Length; ++i)
        {
            string path = PrivateModels.Substring(0, PrivateModels.LastIndexOf('/')) +
                "/Voice/B2_" + dialog[i].id.ToString("00");
            face.napisy[i] = dialog[i].tekst;
            face.pytania[i] = "POROZMAWIAJ · " + dialog[i].pytanie;
            face.kwestie[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path + ".ogg");
            face.ruch[i] = AssetDatabase.LoadAssetAtPath<TextAsset>(path + ".bytes");
            face.gesty[i] = AssetDatabase.LoadAssetAtPath<TextAsset>(path + "_Gest.bytes");
            if (!face.kwestie[i] || !face.ruch[i] || !face.gesty[i]) BraxBuildQuality.Warn("T11 B2 | brak kwestii " + path);
        }
        return face;
    }

    static void PrivateShowMeshCollider(MeshFilter mesh)
    {
        if (!mesh.sharedMesh) return;
        // One collider on each real source mesh.
        var collider = mesh.GetComponent<MeshCollider>();
        if (!collider) collider = mesh.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh.sharedMesh;
        collider.convex = false;
        collider.isTrigger = false;
    }

    static string PrivateShowKey(string value)
    {
        return new string((value ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }

    static string PrivateShowClipName(string imported, string[] expected)
    {
        string key = PrivateShowKey(imported);
        string exact = expected.FirstOrDefault(name => PrivateShowKey(name) == key);
        if (exact != null) return exact;
        // An armature suffix can match both Gift_Pole and Gift_Pole_Hook. Prefer the full
        // figure name, but still reject ambiguous unrelated prefix/suffix combinations.
        var matches = expected.Where(name => key.StartsWith(PrivateShowKey(name), StringComparison.Ordinal) ||
            key.EndsWith(PrivateShowKey(name), StringComparison.Ordinal))
            .OrderByDescending(name => PrivateShowKey(name).Length).ToArray();
        if (matches.Length == 0) return imported;
        string longest = PrivateShowKey(matches[0]);
        return matches.All(name => longest.StartsWith(PrivateShowKey(name), StringComparison.Ordinal)) ? matches[0] : imported;
    }

    static bool PrivateShowLoops(string clipName)
    {
        return BraxChampionsPrivateBoss.Petla(clipName) ||
               clipName == "Idle_Club" || clipName == "Floor_Dance" ||
               clipName == "Hold_Open";
    }

    static bool PrivateShowBindingResolves(Transform candidate, EditorCurveBinding binding)
    {
        var target = string.IsNullOrEmpty(binding.path) ? candidate : candidate.Find(binding.path);
        if (!target) return false;
        return binding.type == null || binding.type == typeof(Transform) || binding.type == typeof(GameObject) || target.GetComponent(binding.type);
    }

    static Animation PrivateShowAnimation(GameObject model, string file, string[] expected)
    {
        string sourcePath = PrivateModels + "/" + file;
        var sourceClips = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        foreach (var animator in model.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(animator);
        foreach (var duplicate in model.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(duplicate);
        if (sourceClips.Length == 0)
        {
            BraxBuildQuality.Warn("T11_PRIVATE_MODEL_HAS_NO_ANIMATION " + file + "; geometry preserved, no fabricated clips");
            return null;
        }
        if (sourceClips.Any(clip => clip.humanMotion))
        {
            BraxBuildQuality.Warn("T11_PRIVATE_LEGACY_UNSUPPORTED_HUMANOID " + file + "; expected baked Transform curves");
            return null;
        }
        var bindings = new Dictionary<string, EditorCurveBinding>();
        foreach (var clip in sourceClips)
        {
            var curves = AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip));
            foreach (var binding in curves)
                bindings[binding.path + "\n" + (binding.type == null ? "" : binding.type.FullName)] = binding;
        }
        if (bindings.Count == 0)
        {
            BraxBuildQuality.Warn("T11_PRIVATE_EMPTY_ANIMATION_CURVES " + file);
            return null;
        }
        // Test every distinct path/type from every clip, including object-reference curves.
        // A single valid path is not evidence that the whole skeleton will animate correctly.
        var carrier = model.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(candidate => bindings.Values.All(binding => PrivateShowBindingResolves(candidate, binding)));
        if (!carrier)
        {
            BraxBuildQuality.Warn("T11_PRIVATE_ANIMATION_BINDINGS_UNRESOLVED " + file + " distinctPaths=" + bindings.Count);
            return null;
        }
        var animation = carrier.gameObject.AddComponent<Animation>();
        animation.playAutomatically = false;
        animation.cullingType = AnimationCullingType.AlwaysAnimate;
        var zapisane = new List<AnimationClip>();
        foreach (var sourceClip in sourceClips)
        {
            string clipName = PrivateShowClipName(sourceClip.name, expected);
            if (!expected.Contains(clipName)) continue;
            if (animation.GetClip(clipName))
            {
                BraxBuildQuality.Warn("T11_PRIVATE_DUPLICATE_CLIP_NAME " + file + " / " + clipName);
                continue;
            }
            var legacy = PrivateShowLegacy(sourceClip, file, clipName);
            if (legacy) { animation.AddClip(legacy, clipName); zapisane.Add(legacy); }
        }
        AnimationUtility.SetAnimationClips(animation, zapisane.ToArray());
        foreach (string clipName in expected)
            if (!animation.GetClip(clipName)) BraxBuildQuality.Warn("T11_PRIVATE_REQUIRED_CLIP_MISSING " + file + " / " + clipName);
        animation.clip = expected.Select(name => animation.GetClip(name)).FirstOrDefault(clip => clip);
        EditorUtility.SetDirty(animation);
        Debug.Log("T11_PRIVATE_ANIMATION_BOUND " + file + " carrier=" + AnimationUtility.CalculateTransformPath(carrier, model.transform) +
            " checkedPaths=" + bindings.Count + " clips=" + animation.GetClipCount());
        return animation;
    }

    static void PrivateShowAssetFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        if (string.IsNullOrEmpty(parent)) throw new InvalidDataException("Invalid asset folder " + folder);
        PrivateShowAssetFolder(parent);
        if (Directory.Exists(folder)) AssetDatabase.ImportAsset(folder, ImportAssetOptions.ForceSynchronousImport);
        else AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        if (!AssetDatabase.IsValidFolder(folder)) throw new IOException("Cannot create asset folder " + folder);
    }

    static AnimationClip PrivateShowLegacy(AnimationClip source, string sourceFile, string clipName)
    {
        string folder = Out + "/PrivateShowAnimations";
        PrivateShowAssetFolder(folder);
        string safeName = new string(clipName.Select(letter => char.IsLetterOrDigit(letter) || letter == '_' ? letter : '_').ToArray());
        string assetPath = folder + "/" + Path.GetFileNameWithoutExtension(sourceFile) + "_" + safeName + ".anim";
        var fresh = new AnimationClip { name = clipName, legacy = true, frameRate = source.frameRate };
        foreach (var binding in AnimationUtility.GetCurveBindings(source))
            AnimationUtility.SetEditorCurve(fresh, binding, AnimationUtility.GetEditorCurve(source, binding));
        foreach (var reference in AnimationUtility.GetObjectReferenceCurveBindings(source))
            AnimationUtility.SetObjectReferenceCurve(fresh, reference, AnimationUtility.GetObjectReferenceCurve(source, reference));
        AnimationUtility.SetAnimationEvents(fresh, AnimationUtility.GetAnimationEvents(source));
        var settings = AnimationUtility.GetAnimationClipSettings(source);
        settings.loopTime = PrivateShowLoops(clipName);
        AnimationUtility.SetAnimationClipSettings(fresh, settings);
        fresh.wrapMode = PrivateShowLoops(clipName) ? WrapMode.Loop : WrapMode.ClampForever;
        fresh.EnsureQuaternionContinuity();
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (existing)
        {
            // Update in place: re-running the generator must preserve this derived asset's GUID.
            EditorUtility.CopySerialized(fresh, existing);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }
        if (File.Exists(assetPath) || AssetDatabase.LoadMainAssetAtPath(assetPath))
        {
            UnityEngine.Object.DestroyImmediate(fresh);
            throw new InvalidDataException("Derived clip path occupied by a non-clip asset: " + assetPath);
        }
        BraxZapisAssetu.Utworz(fresh, assetPath);
        AssetDatabase.SaveAssetIfDirty(fresh);
        return fresh;
    }

    static void PrivateShowSample(Animation animation, string clipName, bool end)
    {
        if (!animation) return;
        var clip = animation.GetClip(clipName);
        if (!clip) return;
        clip.SampleAnimation(animation.gameObject, end ? clip.length : 0f);
    }
}
