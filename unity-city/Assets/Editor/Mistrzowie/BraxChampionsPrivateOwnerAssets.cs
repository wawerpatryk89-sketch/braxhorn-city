using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Owner-supplied original PBR assets. No substitute meshes when originals import successfully.
public static partial class BraxChampionsKasynoSprzet
{
    static GameObject PrivateOwnerSource(string stem)
    {
        string path = PrivateModels + "/" + stem + ".glb";
        if (!File.Exists(path)) return null;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
    }
    static Bounds PrivateOwnerBounds(Transform frame, GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidDataException("T11 supplied GLB contains no visible geometry");
        var result = new Bounds(); bool first = true;
        foreach (var r in renderers)
        {
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = frame.InverseTransformPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                if (first) { result = new Bounds(p, Vector3.zero); first = false; } else result.Encapsulate(p);
            }
        }
        return result;
    }
    static GameObject PrivateOwnerPlace(Transform parent, GameObject source, string label, Vector3 bottom, float yaw, float fitHeight = 0f)
    {
        if (!source) return null;
        var slot = new GameObject(label); slot.transform.SetParent(parent, false);
        try
        {
            var model = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (!model) throw new InvalidDataException(label + " could not instantiate");
            model.transform.SetParent(slot.transform, false);
            if (PrefabUtility.IsPartOfPrefabInstance(model))
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            var b = PrivateOwnerBounds(slot.transform, model);
            if (b.size.y < .001f || b.size.x < .001f) throw new InvalidDataException(label + " invalid bounds");
            if (fitHeight > 0) { var scale = model.transform.localScale; scale.y *= fitHeight / b.size.y; model.transform.localScale = scale; b = PrivateOwnerBounds(slot.transform, model); }
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            slot.transform.localPosition = bottom; slot.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            return slot;
        }
        catch { UnityEngine.Object.DestroyImmediate(slot); throw; }
    }
    static void PrivateOwnerCollider(GameObject model, Func<string,bool> filter)
    {
        foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
        {
            string n = (f.gameObject.name + " " + (f.sharedMesh ? f.sharedMesh.name : "")).Replace('_',' ').ToLowerInvariant();
            if (f.sharedMesh && filter(n)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
        }
    }
    // Only scale the cross-section of the placed cylinders. Their centres and
    // heights, the hinge pivot and the full 1.61 m base stay in the source frame.
    static void PrivateCageBars(Transform cage)
    {
        foreach (var part in cage.GetComponentsInChildren<Transform>(true))
        {
            string key = PrivateShowKey(part.name);
            float ratio;
            if (key.StartsWith("cageverticalbar", StringComparison.Ordinal)) ratio = 12f / 25f;
            else if (key.StartsWith("doorinnerbar", StringComparison.Ordinal)) ratio = 12f / 23f;
            else if (key == "doorleftframe" || key == "doorrightframe") ratio = 30f / 46f;
            else if (key.StartsWith("cagelowerbarcollar", StringComparison.Ordinal) ||
                     key.StartsWith("cageupperbarcollar", StringComparison.Ordinal)) ratio = .65f;
            else continue;
            var scale = part.localScale;
            part.localScale = new Vector3(scale.x * ratio, scale.y, scale.z * ratio);
        }
    }

    // Each original bracket is 75 mm along its local X axis. Fit its ends to the
    // post and pull centre lines in hinge space so both fasteners turn with the door.
    static void PrivateCageBracket(Transform bracket, Vector3 post, Vector3 pull, float y)
    {
        post.y = pull.y = y;
        Vector3 span = pull - post;
        bracket.localPosition = (post + pull) * .5f;
        bracket.localRotation = Quaternion.FromToRotation(Vector3.right, span.normalized);
        var scale = bracket.localScale;
        scale.x = span.magnitude / .075f;
        bracket.localScale = scale;
    }

    // A second pull on the inside of the curved door. The actor can reach it without
    // reaching around the hinge. Reuse the same gold hardware, in door space.
    static void PrivateInsidePull(Transform hinge)
    {
        var pull = PrivateShowNamed(hinge, "Door | Vertical pull handle");
        var post = PrivateShowNamed(hinge, "Door | Inner bar 01");
        var outerPost = PrivateShowNamed(hinge, "Door | Right frame");
        var brackets = hinge.GetComponentsInChildren<Transform>(true)
            .Where(t => PrivateShowKey(t.name).StartsWith("doorhandlebracket", StringComparison.Ordinal)).ToArray();
        if (!pull || !post || !outerPost || brackets.Length != 2)
            throw new InvalidDataException("WAWER_Cage interior hardware missing");
        Vector3 centre = hinge.InverseTransformPoint(post.position);
        // The deck is 152 mm above the origin. The right hand closes at 1.268 m above the deck.
        var handle = UnityEngine.Object.Instantiate(pull.gameObject, hinge, false);
        handle.name = "WAWER inside pull";
        handle.transform.localPosition = new Vector3(centre.x, 1.42f, -.057f);
        var frame = hinge.InverseTransformPoint(outerPost.position);
        var outside = hinge.InverseTransformPoint(pull.position);
        foreach (var source in brackets)
        {
            float y = hinge.InverseTransformPoint(source.position).y;
            var inside = UnityEngine.Object.Instantiate(source.gameObject, hinge, false);
            inside.name = "WAWER inside bracket";
            PrivateCageBracket(inside.transform, centre, handle.transform.localPosition, y + .17f);
            PrivateCageBracket(source, frame, outside, y);
        }
    }

    static bool PrivateOwnerDanceSet(Transform room, float floor, out GameObject stagePlaced)
    {
        stagePlaced = null;
        var stage = PrivateOwnerSource("WAWER_Small_Dance_Stage_Animated");
        var pole = PrivateOwnerSource("WAWER_Pole");
        var cage = PrivateOwnerSource("WAWER_Cage");
        if (!stage || !pole || !cage) { BraxBuildQuality.Warn("T11_OWNER_DANCE_ASSETS_PENDING"); return false; }
        var root = new GameObject("T11 B2 | oryginalna mała scena, kurtyna, rura i klatka");
        root.transform.SetParent(room, false);
        try
        {
            stagePlaced = PrivateOwnerPlace(root.transform, stage, "WAWER scena z kurtyną", new Vector3(-30.5f, floor, 24.32f), 180f);
            var p = PrivateOwnerPlace(root.transform, pole, "WAWER chromowana rura", new Vector3(-30.5f, floor + .215f, 24.195f), 0f, 3.2f - .215f);
            var c = PrivateOwnerPlace(root.transform, cage, "WAWER złota klatka", new Vector3(-26.70f, floor, 23.45f), -90f);
            PrivateOwnerCollider(stagePlaced, n => n.Contains("stage structure") && (n.Contains("marble") || n.Contains("black")));
            PrivateOwnerCollider(p, n => n.Contains("chrome dance pole"));
            PrivateCageBars(c.transform);
            PrivateOwnerCollider(c, n => n.Contains("gold base") || n.Contains("vertical bar") ||
                n.Contains("burgundy inner floor") || n.Contains("inner bar") || n.Contains("left frame") ||
                n.Contains("right frame") || n.Contains("curved lower frame") || n.Contains("curved upper frame") ||
                n.Contains("pull handle"));
            var hinge = PrivateShowNamed(c.transform, "WAWER_Cage_Door_Hinge");
            if (!hinge) throw new InvalidDataException("Missing WAWER_Cage_Door_Hinge");
            PrivateInsidePull(hinge);
            foreach (var t in hinge.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            var body = hinge.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false; body.isKinematic = true;
            var gate = c.AddComponent<BraxChampionsPrivateCage>();
            gate.zawias = hinge;
            gate.zamknieta = hinge.localRotation;
            Debug.Log("T11_OWNER_DANCE_ASSETS_LOADED smallStage=2.8656x1.50x2.32m deck=.215m poleCeiling=3.2m originalArtwork=16:9 runtimeReview=pending");
            return true;
        }
        catch (Exception ex)
        {
            UnityEngine.Object.DestroyImmediate(root); stagePlaced = null;
            BraxBuildQuality.Warn("T11_OWNER_DANCE_ASSETS_IMPORT_FAILED " + ex.Message); return false;
        }
    }
    // The wall display consists of the lit dedication. The original mural is embedded in the stage.
    static void PrivateOwnerPlaque(Transform room,float floor)
    {
        var plate=PrivateOwnerSource("BRAXHORN_Tablica_Patryk_W");
        if (plate) PrivateOwnerPlace(room,plate,"T11 B2 | original Patryk W. plaque",new Vector3(-34.35f,floor+1.125f,16.927f),0);
        if (plate) BraxWnetrzaKit.Lampa("T11 B2 | podświetlenie tablicy Patryk W.",
            new Vector3(-34.35f, floor + 2.55f, 17.55f), .45f, 2.2f * BraxClaudeOsiedle.K, new Color(1f, .90f, .76f));
        BraxWnetrzaKit.Lampa("T11 B2 | ciepłe światło prezentu",
            new Vector3(-27.5f, floor + 2.70f, 21.5f), .65f, 4f * BraxClaudeOsiedle.K, new Color(1f, .88f, .76f));
        Debug.Log("T11_OWNER_PLAQUE plaque="+(plate?"imported":"pending"));
    }
}
