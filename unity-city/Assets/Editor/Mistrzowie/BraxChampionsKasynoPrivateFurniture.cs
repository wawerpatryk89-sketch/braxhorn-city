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
        BraxSeat miejsceSzefa = null;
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
                if (i == 1 && dx == 0f) miejsceSzefa = seat;
            }
        }
        if (seats.Count > 0) room.gameObject.AddComponent<BraxChampionsPrivateSeats>().siedzenia = seats.ToArray();
        if (PrivateModel(room, "WAWER_Marble_Table", "STOLIK | oryginalny marmur premium", new Vector3(-30.5f, floor + .012f, 20.35f), 0f, 1.25f, out var table)) fitted++;
        PrivateOwnerAudio(room, floor);

        BraxChampionsFoundation.Optional("T11 B2 | barek", () => PrivateBar(room, floor));
        if (table) ButelkiOsiedla(room, new Vector3(-30.5f, table.bounds.max.y, 20.35f), Quaternion.identity, .72f, .28f, 4, "T11 B2 | stolik loży", 3);
        bool danceSet = PrivateOwnerDanceSet(room, floor, out var stage);
        PrivateOwnerPlaque(room, floor);
        if (danceSet) PrivateOwnerShow(room, floor, stage, miejsceSzefa);
        PrivateOwnerMusic(room, floor);
        Debug.Log("T11_PRIVATE_FURNITURE ownerFurniture=" + fitted + "/4 danceSet=" + danceSet);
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
        bool isTable = stem.IndexOf("Table", System.StringComparison.OrdinalIgnoreCase) >= 0;
        float maxHeight = isTable ? .70f : 1.40f;
        float maxDepth = isTable ? 1.50f : stem.StartsWith("sofa") ? 1.35f : .65f;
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
