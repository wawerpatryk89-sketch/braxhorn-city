using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using W = BraxWnetrzaKit;

// Owner 13.12: three BURGUNDY / GOLD sofas in U, marble table, pole BEFORE the booth,
// separate one-person dance cage, bar with the owner's alcohol. Owner supplies the furniture models.
public static partial class BraxChampionsKasynoSprzet
{
    const string PrivateModels = "Assets/Source/Mistrzowie/CasinoT11/PrivateClub/Models";
    public static void PrivateClubFurniture(Transform room, float floor)
    {
        Przygotuj();
        W.Grupa = room; W.Wnetrze = true;
        int fitted = 0;
        var seats = new List<BraxSeat>();
        // The U opens NORTH (+Z); the table is inside it, the stage in front, with an aisle between them.
        var sofas = new[] { new Vector3(-30.5f, floor, 18.1f), new Vector3(-32.6f, floor, 20.3f), new Vector3(-28.4f, floor, 20.3f) };
        float[] yaw = { 0f, 90f, -90f };
        for (int i = 0; i < sofas.Length; i++)
        {
            if (!PrivateModel(room, "sofa_burgundy_gold", "SOFA " + (i + 1) + " | bordo + złoto", sofas[i], yaw[i], 2.85f, out var sofa)) continue;
            fitted++;
            var rot = Quaternion.Euler(0f, yaw[i], 0f);
            foreach (float dx in new[] { -.78f, 0f, .78f })
            {
                var seat = W.Siedzisko(sofas[i] + rot * new Vector3(dx, .46f, .12f), rot * Vector3.forward, "LOŻA VIP");
                seat.enabled = false; seats.Add(seat);       // never offer the B2 seats from the VIP floor above
            }
        }
        if (seats.Count > 0) room.gameObject.AddComponent<BraxChampionsPrivateSeats>().siedzenia = seats.ToArray();
        if (PrivateModel(room, "table_marble_gold", "STOLIK | marmur premium", new Vector3(-30.5f, floor, 20.35f), 0f, 2.25f, out var table)) fitted++;
        foreach (float x in new[] { -35.10f, -25.85f })
            if (PrivateModel(room, "speaker", "GŁOŚNIK | sala prywatna", new Vector3(x, floor, 25.90f), 180f, .45f, out var speaker)) fitted++;

        var b = new BraxChampionsMeshBatch();
        // Fitted bar against the west wall; original whisky/wine pack, not a row of proxy bottles.
        var bar = new Vector3(-35.47f, floor, 21.25f);
        b.RoundedBox(ciemnyOrzech, bar + Vector3.up * .46f, new Vector3(.56f, .92f, 3.25f), .015f, Quaternion.identity, 2);
        b.RoundedBox(marmur, bar + Vector3.up * .95f, new Vector3(.62f, .06f, 3.35f), .012f, Quaternion.identity, 2);
        b.Box(mosiadz, bar + new Vector3(.282f, .78f, 0f), new Vector3(.009f, .025f, 3.23f), Quaternion.identity);
        W.Kolizja(bar + Vector3.up * .49f, new Vector3(.62f, .98f, 3.35f), Quaternion.identity);
        foreach (float h in new[] { 1.38f, 1.91f, 2.44f })
        {
            b.Box(marmur, bar + new Vector3(-.09f, h, 0f), new Vector3(.35f, .035f, 3.10f), Quaternion.identity);
            b.Box(kasetonLed, bar + new Vector3(.09f, h - .016f, 0f), new Vector3(.012f, .012f, 3.02f), Quaternion.identity);
            BraxChampionsAlkohol.Wzdluz(room, bar + new Vector3(-.07f, h + .018f, -1.42f),
                bar + new Vector3(-.07f, h + .018f, 1.42f), .30f, "T11 B2 | bar właściciela");
        }
        if (table) BraxChampionsAlkohol.Zestaw(room, new Vector3(-30.5f, table.bounds.max.y + .006f, 20.35f), Vector3.right, .28f, "T11 B2 | stolik loży");

        // Two separate real platforms. Their physics follows the circular mesh, not a bounding cube.
        PrivatePlatform(room, "T11 B2 | scena przed lożą", new Vector3(-30.5f, floor, 24.30f), 1.50f, .20f);
        var pole = new Vector3(-30.5f, floor + .20f, 24.30f);
        b.Cylinder(mosiadz, pole, .0225f, 2.98f, 20, Quaternion.identity, true);
        b.Cylinder(mosiadz, pole, .105f, .018f, 24, Quaternion.identity, true);
        b.Cylinder(mosiadz, pole + Vector3.up * 2.96f, .105f, .02f, 24, Quaternion.identity, true);
        var poleBody = new GameObject("T11 B2 | kolizja rury"); poleBody.transform.SetParent(room, false);
        poleBody.transform.localPosition = pole + Vector3.up * 1.49f;
        var poleCollider = poleBody.AddComponent<CapsuleCollider>(); poleCollider.radius = .025f; poleCollider.height = 2.98f;

        var cage = new Vector3(-26.70f, floor, 23.45f);
        PrivatePlatform(room, "T11 B2 | klatka jednej tancerki", cage, .87f, .16f);
        // 90-degree entrance faces west. A real clear opening remains between its end posts.
        const int bars = 24; const float radius = .82f, height = 2.62f;
        for (int i = 0; i < bars; i++)
        {
            float a = i * 360f / bars;
            if (a > 135f && a < 225f) continue;
            float rad = a * Mathf.Deg2Rad;
            var p = cage + new Vector3(radius * Mathf.Cos(rad), .16f, radius * Mathf.Sin(rad));
            b.Tube(mosiadz, p, p + Vector3.up * height, .014f, 8);
            // Thin physical bars, never a solid enclosure over the opening.
            W.Kolizja(p + Vector3.up * height * .5f, new Vector3(.032f, height, .032f), Quaternion.identity);
        }
        for (int i = 0; i < 48; i++)
        {
            float a = i * 2f * Mathf.PI / 48, c = (i + 1) * 2f * Mathf.PI / 48;
            foreach (float h in new[] { .18f, 2.78f })
            {
                if (h < 1f && i >= 18 && i < 30) continue;
                b.Tube(mosiadz, cage + new Vector3(radius * Mathf.Cos(a), h, radius * Mathf.Sin(a)),
                    cage + new Vector3(radius * Mathf.Cos(c), h, radius * Mathf.Sin(c)), .026f, 8);
            }
        }
        // A single reserved performer position. No substitute character or unapproved animation is invented.
        var dancer = new GameObject("T11 B2 | TANCERKA | model i animacja od właściciela").transform;
        dancer.SetParent(room, false); dancer.localPosition = cage + Vector3.up * .16f; dancer.localRotation = Quaternion.Euler(0f, -90f, 0f);
        b.Build(room, "T11 B2 | bar, złota rura i klatka", Out + "/Meshes", false, 1f);
        Debug.Log("T11_PRIVATE_FURNITURE sofas=3_U table=1_marble stage=1 pole=1 cage=1_person ownerModels=" + fitted + "/6 dancer=awaiting_owner_model_animation");
    }

    static void PrivatePlatform(Transform room, string name, Vector3 bottom, float r, float h)
    {
        var p = new BraxChampionsMeshBatch();
        p.Cylinder(ciemnyOrzech, bottom, r, h - .025f, 64, Quaternion.identity, true);
        p.Cylinder(mosiadz, bottom + Vector3.up * (h - .025f), r, .014f, 64, Quaternion.identity, true);
        p.Cylinder(marmur, bottom + Vector3.up * (h - .011f), r - .035f, .011f, 64, Quaternion.identity, true);
        var model = p.Build(room, name, Out + "/Meshes", false, 1f);
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
    }

    // Input contract: source faces +Z, up +Y. Uniform fit only; preserve the supplied design and materials.
    // Empty slots are editor hierarchy anchors, not visible proxy furniture or phantom seats/colliders.
    static bool PrivateModel(Transform parent, string stem, string label, Vector3 at, float yaw, float width, out BoxCollider visible)
    {
        visible = null;
        var slot = new GameObject("T11 B2 | " + label).transform; slot.SetParent(parent, false); slot.localPosition = at;
        slot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        GameObject source = null;
        foreach (string ext in new[] { ".prefab", ".glb", ".gltf", ".fbx" })
        {
            source = AssetDatabase.LoadAssetAtPath<GameObject>(PrivateModels + "/" + stem + ext);
            if (source) break;
        }
        if (!source) { BraxBuildQuality.Warn("DO POPRAWKI T11_PRIVATE_MODEL_PENDING " + stem + " | " + label + " | owner supplies models"); return false; }
        var model = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (!model) return false;
        // Measure with no yaw, then put the whole source into the intended slot. Scaling is strictly uniform.
        model.transform.SetParent(parent, false); model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one;
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { Object.DestroyImmediate(model); BraxBuildQuality.Warn("DO POPRAWKI T11_PRIVATE_MODEL_EMPTY " + stem); return false; }
        Bounds bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.x < .001f) { Object.DestroyImmediate(model); return false; }
        float scale = width / bounds.size.x;
        var size = bounds.size * scale;
        float maxHeight = stem.StartsWith("table") ? .70f : 1.40f;
        float maxDepth = stem.StartsWith("table") ? 1.50f : stem.StartsWith("sofa") ? 1.35f : .65f;
        if (size.y > maxHeight || size.z > maxDepth)
        {
            Object.DestroyImmediate(model);
            BraxBuildQuality.Warn("DO POPRAWKI T11_PRIVATE_MODEL_FIT " + stem + " | source axes/units exceed the reserved space"); return false;
        }
        model.transform.SetParent(slot, false); model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        var obstacle = slot.gameObject.AddComponent<BoxCollider>(); obstacle.center = Vector3.up * size.y * .5f; obstacle.size = size;
        foreach (var renderer in renderers)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.OccludeeStatic);
        }
        visible = obstacle;
        return true;
    }
}
