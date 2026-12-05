using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The owner's THREE original Mixamo 65-bone animations are rebound to Brax's
// ORIGINAL Mixamo-named skeleton. No replacement mesh, T-pose conversion,
// guessed bone orientation or root-motion teleport is allowed.
public static class BraxChampionsCarClips
{
    const string Source = "Assets/Source/Mistrzowie/Brax/CarAnimations/";
    const string Output = "Assets/PlayableGenerated/Mistrzowie/Brax/";
    static readonly (string fbx, string name, bool loop)[] Clips = {
        ("Entering Car.fbx", "EnteringCar", false),
        ("Driving.fbx", "Driving", true),
        ("Exiting Car.fbx", "ExitingCar", false)
    };

    // Unity glTFast often imports Mixamo nodes as "mixamorigHips", while
    // source FBX animation curves use "mixamorig:Hips". Both are the same
    // ORIGINAL bone; normalize only its namespace, never the actual rig.
    static string Bone(string full)
    {
        string s = (full ?? "").Replace('\\', '/');
        int slash = s.LastIndexOf('/');
        if (slash >= 0) s = s.Substring(slash + 1);
        int pipe = s.LastIndexOf('|');
        if (pipe >= 0) s = s.Substring(pipe + 1);
        int colon = s.LastIndexOf(':');
        if (colon >= 0) s = s.Substring(colon + 1);
        s = s.Trim();
        if (s.StartsWith("mixamorig", StringComparison.OrdinalIgnoreCase))
        {
            s = s.Substring("mixamorig".Length).TrimStart(':', '_', '-', '.', ' ');
            while (s.Length > 0 && char.IsDigit(s[0])) s = s.Substring(1);
            s = s.TrimStart(':', '_', '-', '.', ' ');
        }
        return s;
    }

    static readonly string[] RequiredBones = { "Hips", "Spine", "LeftUpLeg",
        "RightUpLeg", "LeftLeg", "RightLeg", "LeftArm", "RightArm" };

    static Dictionary<string, Transform> RigBones(Transform root)
    {
        var targets = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            string key = Bone(t.name);
            if (!targets.ContainsKey(key)) targets.Add(key, t);
        }
        return targets;
    }

    // Run on the imported ORIGINAL Brax prefab in the cheap, early Unity
    // source preflight: fail before building hundreds of city objects.
    public static void VerifyRig(GameObject originalBrax)
    {
        if (!originalBrax) throw new InvalidOperationException("Original Brax GLB not loaded");
        var targets = RigBones(originalBrax.transform);
        var missing = RequiredBones.Where(b => !targets.ContainsKey(b)).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException("Original Brax Mixamo bones absent: " +
                string.Join(", ", missing) + "; original GLB nodes: " +
                string.Join(", ", originalBrax.GetComponentsInChildren<Transform>(true)
                    .Select(t => t.name).Take(65).ToArray()));
    }

    public static void Attach(GameObject originalBrax, Animation animation)
    {
        if (!originalBrax || !animation)
            throw new InvalidOperationException("Original Brax rig/legacy Animation is required");
        // Do not touch Patryk's skeleton or any existing basic Brax clips.
        VerifyRig(originalBrax);
        var targets = RigBones(animation.transform);
        foreach (string required in RequiredBones)
            if (!targets.ContainsKey(required))
                throw new InvalidOperationException("Original Brax Animation subtree bone missing: " +
                    required + "; animationRoot=" + animation.transform.name +
                    "; normalized subtree nodes=" +
                    string.Join(", ", targets.Keys.OrderBy(k => k).Take(65).ToArray()));

        foreach (var spec in Clips)
        {
            string path = Source + spec.fbx;
            if (!File.Exists(path))
                throw new FileNotFoundException("Owner's original Mixamo car FBX not restored", path);
            var source = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => c && c.length > .01f && AnimationUtility.GetCurveBindings(c).Length > 0)
                .OrderByDescending(c => AnimationUtility.GetCurveBindings(c).Length)
                .FirstOrDefault();
            if (!source)
                throw new InvalidOperationException("Unity has no real curves in original Mixamo " + path);
            var clip = new AnimationClip {
                name = spec.name, legacy = true, frameRate = source.frameRate > 0 ? source.frameRate : 30f,
                wrapMode = spec.loop ? WrapMode.Loop : WrapMode.Once
            };
            var mappedBones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int mapped = 0, skipped = 0;
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                // Mixamo FBX supplies native animated bone rotations. Animation
                // translations belong to the standalone FBX's size/origin, NOT
                // to the original Brax GLB; apply ingress/egress motion in car code.
                string property = binding.propertyName;
                if (!property.Contains("Rotation") && !property.Contains("rotation"))
                    continue;
                string[] parts = binding.path.Replace('\\', '/').Split('/');
                string bone = Bone(parts[parts.Length - 1]);
                if (!targets.TryGetValue(bone, out var t)) { skipped++; continue; }
                var mappedBinding = binding;
                mappedBinding.path = AnimationUtility.CalculateTransformPath(t, animation.transform);
                mappedBinding.type = typeof(Transform);
                AnimationUtility.SetEditorCurve(clip, mappedBinding, AnimationUtility.GetEditorCurve(source, binding));
                mappedBones.Add(bone);
                mapped++;
            }
            if (mapped < 100 || mappedBones.Count < 35 ||
                !mappedBones.Contains("Hips") || !mappedBones.Contains("LeftUpLeg") ||
                !mappedBones.Contains("RightUpLeg") || !mappedBones.Contains("Spine"))
                throw new InvalidOperationException("Mixamo skeleton/curve mismatch for " +
                    spec.name + ": mapped=" + mapped + " bones=" + mappedBones.Count +
                    " skipped=" + skipped);
            clip.EnsureQuaternionContinuity();
            BraxZapisAssetu.Utworz(clip, Output + spec.name + ".anim");
            var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + spec.name + ".anim");
            if (!saved || saved.length <= .01f)
                throw new InvalidOperationException("Owner's Mixamo car clip not saved: " + spec.name);
            saved.legacy = true;
            animation.AddClip(saved, spec.name);
            Debug.Log("A1_OWNER_MIXAMO_CAR " + spec.name + " source=" + spec.fbx +
                " originalRig=BRAX mappedBones=" + mappedBones.Count +
                " mappedCurves=" + mapped + " skipped=" + skipped);
        }
        Analiza(animation, targets);
    }

    // 5.12 (owner, APK 88: "animacja wsiadania do samochodu jest tragiczna"): the entering and exiting clips sampled on Brax's
    // own rig - the hips' height over the feet and the hips' turn, 48 times over each clip - for the car (BraxPojazdRuch), which
    // then keeps the feet on the ground, lets the hips down onto the seat with the knees and starts the clip turned so that it
    // ends facing the seat. The rig's pose is put back exactly as it was; no clip changes. A failure warns, never stops the build.
    static void Analiza(Animation animation, Dictionary<string, Transform> targets)
    {
        var wszystkie = animation.GetComponentsInChildren<Transform>(true);
        var pozycje = new Vector3[wszystkie.Length]; var obroty = new Quaternion[wszystkie.Length];
        for (int i = 0; i < wszystkie.Length; i++) { pozycje[i] = wszystkie[i].localPosition; obroty[i] = wszystkie[i].localRotation; }
        try
        {
            Transform korzen = animation.transform;
            Transform hips = targets["Hips"], lewaUda = targets["LeftUpLeg"], prawaUda = targets["RightUpLeg"];
            var stopy = new List<Transform>();
            foreach (var nazwa in new[] { "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase" })
                if (targets.TryGetValue(nazwa, out var kosc) && kosc) stopy.Add(kosc);
            if (stopy.Count == 0) throw new InvalidOperationException("no foot bones on the rig");
            Vector3 gora = korzen.up;
            float Nad()
            {
                float dol = float.PositiveInfinity;
                foreach (var s in stopy) dol = Mathf.Min(dol, Vector3.Dot(s.position, gora));
                return Vector3.Dot(hips.position, gora) - dol;
            }
            float Obrot()
            {
                Vector3 bok = Vector3.ProjectOnPlane(prawaUda.position - lewaUda.position, gora);
                if (bok.sqrMagnitude < 1e-8f) return 0f;
                Vector3 przod = Vector3.Cross(bok.normalized, gora);
                return Vector3.SignedAngle(Vector3.ProjectOnPlane(korzen.forward, gora), przod, gora);
            }
            float obrotSpoczynek = Obrot();                                       // the rig as built faces the root's forward
            var wejscie = animation.GetClip("EnteringCar"); var wyjscie = animation.GetClip("ExitingCar");
            if (!wejscie || !wyjscie) throw new InvalidOperationException("EnteringCar / ExitingCar not on the rig");
            wejscie.SampleAnimation(animation.gameObject, 0f);
            float stoi = Nad();                                                    // standing, at the entering clip's start
            if (stoi < 1e-4f) throw new InvalidOperationException("no standing hips height");
            const int N = 48;
            float[] Probki(AnimationClip c, float[] obr)
            {
                var b = new float[N];
                for (int i = 0; i < N; i++)
                {
                    c.SampleAnimation(animation.gameObject, c.length * i / (N - 1));
                    b[i] = Nad() / stoi; obr[i] = Mathf.DeltaAngle(obrotSpoczynek, Obrot());
                }
                return b;
            }
            var ruch = animation.GetComponent<BraxPojazdRuch>();
            if (!ruch) ruch = animation.gameObject.AddComponent<BraxPojazdRuch>();
            ruch.wejscieObrot = new float[N]; ruch.wejscieBiodra = Probki(wejscie, ruch.wejscieObrot);
            ruch.wyjscieObrot = new float[N]; ruch.wyjscieBiodra = Probki(wyjscie, ruch.wyjscieObrot);
            EditorUtility.SetDirty(ruch);
            BraxPojazdRuch.Fazy(ruch.wejscieBiodra, 0f, true, out float sa, out float sb);
            BraxPojazdRuch.Fazy(ruch.wyjscieBiodra, 0f, false, out float wa, out float wb);
            Debug.Log("A1_CAR_RUCH entering: hips " + ruch.wejscieBiodra.Min().ToString("F2") + ".." + ruch.wejscieBiodra.Max().ToString("F2") +
                " sits " + sa.ToString("F2") + "-" + sb.ToString("F2") + " turn " + ruch.wejscieObrot[0].ToString("F0") + "->" + ruch.wejscieObrot[N - 1].ToString("F0") +
                " deg | exiting: hips " + ruch.wyjscieBiodra.Min().ToString("F2") + ".." + ruch.wyjscieBiodra.Max().ToString("F2") +
                " stands " + wa.ToString("F2") + "-" + wb.ToString("F2") + " turn " + ruch.wyjscieObrot[0].ToString("F0") + "->" + ruch.wyjscieObrot[N - 1].ToString("F0") + " deg");
        }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI A1_CAR_RUCH entering/exiting not measured (the car uses fixed fractions): " + e.Message); }
        finally
        {
            for (int i = 0; i < wszystkie.Length; i++)
                if (wszystkie[i]) { wszystkie[i].localPosition = pozycje[i]; wszystkie[i].localRotation = obroty[i]; }
        }
    }
}

public sealed class BraxChampionsMixamoCarImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Source/Mistrzowie/Brax/CarAnimations/",
                StringComparison.Ordinal) || !assetPath.EndsWith(".fbx",
                StringComparison.OrdinalIgnoreCase)) return;
        var model = assetImporter as ModelImporter;
        if (model == null) throw new InvalidOperationException("Owner original Mixamo FBX importer missing");
        model.importAnimation = true;
        model.animationType = ModelImporterAnimationType.Legacy;
        model.animationCompression = ModelImporterAnimationCompression.Optimal;
    }
}
