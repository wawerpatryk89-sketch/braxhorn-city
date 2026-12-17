using UnityEngine;

// Cabinet frame is in nominal metres. Local -Z is the serving side.
// The VIP cabinet, including its backing, is a single moving assembly.
// B2 uses the same joinery, with a deeper counter and an inset serving tray.
public static partial class BraxChampionsKasynoSprzet
{
    const float VipCabinetWidth = 3.84f, VipCabinetDepth = .48f, CabinetHeight = 2.54f;
    static readonly float[] DisplayDecks = { 1.30f, 1.72f, 2.14f };

    static void BottleCabinet(BraxChampionsMeshBatch batch, Vector3 wall, Quaternion q, float width, float depth)
    {
        Vector3 At(float x, float y, float z) => wall + q * new Vector3(x, y, -z);
        void Part(Material m, float x, float y, float z, float w, float h, float d, float radius = 0f)
        {
            var size = new Vector3(w, h, d);
            if (radius > 0f) batch.RoundedBox(m, At(x, y, z), size, radius, q, 2);
            else batch.Box(m, At(x, y, z), size, q);
        }
        // A continuous walnut back masks the door even through the spaces between bottles.
        Part(ciemnyOrzech, 0, CabinetHeight / 2, .026f, width - .06f, CabinetHeight, .052f);
        Part(czern, 0, .058f, depth * .45f, width - .14f, .116f, depth * .76f);
        Part(mosiadz, 0, .073f, depth * .84f, width - .14f, .014f, .009f);
        Part(ciemnyOrzech, 0, .497f, depth * .47f, width - .06f, .774f, depth * .94f, .012f);
        Part(marmur, 0, .907f, depth / 2, width, .046f, depth, .009f);
        Part(mosiadz, 0, .877f, depth * .485f, width - .02f, .013f, depth * .97f);
        float span = (width - .20f) * .25f;
        for (int i = 0; i < 4; ++i)
        {
            float x = (i - 1.5f) * span;
            Part(czern, x, .5f, depth * .94f, span - .01f, .70f, .012f);
            for (int rib = -6; rib <= 6; ++rib)
                Part(ciemnyOrzech, x + rib * span / 13.4f, .50f, depth * .94f + .011f,
                    span / 16f, .674f, .016f, .005f);
            float handle = x + (i % 2 == 0 ? 1 : -1) * (span / 2 - .064f);
            Part(mosiadz, handle, .60f, depth - .011f, .019f, .205f, .021f, .006f);
        }
        Part(aksamit, 0, 1.705f, .057f, width - .16f, 1.55f, .009f);
        for (int i = -3; i <= 3; i++)
            Part(mosiadz, i * (width - .34f) / 6, 1.71f, .065f, .012f, 1.54f, .007f);
        foreach (float sign in new[] { -1f, 1f })
        {
            float x = sign * (width / 2 - .072f);
            Part(ciemnyOrzech, x, 1.71f, .198f, .122f, 1.56f, .39f, .014f);
            Part(mosiadz, x, 1.71f, .397f, .032f, 1.56f, .009f);
            Part(kasetonLed, x - sign * .066f, 1.71f, .292f, .009f, 1.54f, .013f);
        }
        foreach (float h in DisplayDecks)
        {
            Part(szklo, 0, h - .009f, .22f, width - .26f, .018f, .302f);
            Part(mosiadz, 0, h - .015f, .375f, width - .26f, .029f, .013f);
            Part(kasetonLed, 0, h - .027f, .35f, width - .28f, .009f, .018f);
            foreach (float x in new[] { -.28f * width, 0f, .28f * width })
                Part(mosiadz, x, h - .032f, .204f, .018f, .036f, .262f);
        }
        Part(ciemnyOrzech, 0, 2.51f, .208f, width, .06f, .416f, .01f);
        Part(mosiadz, 0, 2.503f, .418f, width - .025f, .021f, .009f);
        Part(kasetonLed, 0, 2.475f, .324f, width - .27f, .01f, .023f);
    }

    // Same glass bottles as the back bar of the estate disco. The shelf there is a separate model
    // from the three props used by the bartender. Retain our own moving cabinet and its original footprint.
    const string DiscoShelf = "bar_polki_butelki_windupbird";
    static int ButelkiOsiedla(Transform parent, Vector3 centre, Quaternion turn, float width,
        float height, int row, string place, int limit = 0)
    {
        GameObject src = BraxMiastoAssety.Model("osiedle_wnetrza", DiscoShelf);
        if (!src || !parent) { BraxBuildQuality.Warn("T11_WINDUPBIRD_MISSING " + place); return 0; }
        var stock = (GameObject)UnityEngine.Object.Instantiate(src);
        stock.transform.position = Vector3.zero;
        stock.transform.rotation = src.transform.localRotation;
        Transform group = null;
        try
        {
            // Match BraxOsiedleAssety.Czesci. Collect whole bottles, with necks, caps and labels together.
            var parts = new System.Collections.Generic.List<Transform>();
            void Parts(Transform t)
            {
                bool ownMesh = t.GetComponent<Renderer>() != null;
                bool childGroup = t.parent && t.parent != stock.transform && t.parent.childCount > 1 &&
                    t.childCount > 0 && t.GetComponentInChildren<Renderer>(true);
                if (t != stock.transform && (ownMesh || childGroup))
                {
                    if (t.name.StartsWith("Object") || t.name.StartsWith("Box"))
                    {
                        var b = BraxMiastoAssety.Granice(t.gameObject);
                        float span = Mathf.Max(b.size.x, b.size.z);
                        if (b.size.y > .0001f && span > .00001f && span < b.size.y * .78f) parts.Add(t);
                    }
                    return;
                }
                for (int k = 0; k < t.childCount; ++k) Parts(t.GetChild(k));
            }
            Parts(stock.transform);
            if (parts.Count < 3) { BraxBuildQuality.Warn("T11_WINDUPBIRD_PARTS " + place); return 0; }
            var all = BraxMiastoAssety.Granice(stock);
            // The disco shelf faces +Z. The rear VIP wall faces -Z, and the bar in B2 faces +X.
            Quaternion facing = Quaternion.Euler(0f, all.size.x >= all.size.z ? 180f : 270f, 0f);
            stock.transform.rotation = facing * stock.transform.rotation;
            var bounds = new Bounds[parts.Count];
            float tallest = 0f;
            for (int k = 0; k < parts.Count; ++k)
            {
                bounds[k] = BraxMiastoAssety.Granice(parts[k].gameObject);
                tallest = Mathf.Max(tallest, bounds[k].size.y);
            }
            float scale = height / tallest;
            var choices = new System.Collections.Generic.List<int>();
            float used = 0f;
            // All bounds measured after rotation. Every glass base sits on top of its own shelf.
            float gap = limit > 0 ? .075f : .031f;
            for (int k = 0; k < 64 && (limit == 0 || choices.Count < limit); k++)
            {
                int index = (k + row * 7) % parts.Count;
                var b = bounds[index];
                if (b.size.y < tallest * .54f || b.size.z * scale > .284f) continue;
                float step = (choices.Count == 0 ? 0f : gap) + b.size.x * scale;
                if (used + step > width) break;
                choices.Add(index);
                used += step;
            }
            if (choices.Count == 0) { BraxBuildQuality.Warn("T11_WINDUPBIRD_FIT " + place); return 0; }
            group = BraxChampionsAlkohol.Blisko(parent, place + " | " + DiscoShelf);
            float x = -used * .5f;
            foreach (int index in choices)
            {
                var b = bounds[index];
                float w = b.size.x * scale;
                Vector3 basePoint = new Vector3(b.center.x, b.min.y, b.center.z);
                // Duplicate the complete transform hierarchy along the path. This preserves parent
                // rotations, mirrored axes and nonuniform scales, and references the original shared meshes.
                var holder = new GameObject("T11 | Osiedle " + parts[index].name).transform;
                holder.SetParent(group, false);
                holder.localPosition = centre + turn * (new Vector3(x + w * .5f, 0f, 0f) - basePoint * scale);
                holder.localRotation = turn;
                holder.localScale = Vector3.one * scale;
                var chain = new System.Collections.Generic.Stack<Transform>();
                for (var ancestor = parts[index].parent; ancestor; ancestor = ancestor.parent)
                {
                    chain.Push(ancestor);
                    if (ancestor == stock.transform) break;
                }
                var node = holder;
                while (chain.Count > 0)
                {
                    var a = chain.Pop();
                    var tr = new GameObject(a.name).transform;
                    tr.SetParent(node, false);
                    tr.localPosition = a.localPosition;
                    tr.localRotation = a.localRotation;
                    tr.localScale = a.localScale;
                    node = tr;
                }
                var bottle = (GameObject)UnityEngine.Object.Instantiate(parts[index].gameObject, node, false);
                BraxChampionsAlkohol.NaBlisko(bottle);
                x += w + gap;
            }
            BraxChampionsAlkohol.Zamknij(group);
            Debug.Log("T11_WINDUPBIRD " + place + " row=" + row + " count=" + choices.Count + " width=" + used);
            return choices.Count;
        }
        catch (System.Exception e)
        {
            if (group) UnityEngine.Object.DestroyImmediate(group.gameObject);
            BraxBuildQuality.Warn("T11_WINDUPBIRD_ERROR " + place + " " + e.Message);
            return 0;
        }
        finally { UnityEngine.Object.DestroyImmediate(stock); }
    }

    static void PrivateBar(Transform room, float floor)
    {
        var bar = new BraxChampionsMeshBatch();
        const float width = 3.30f, depth = .62f;
        var wall = new Vector3(-35.756f, floor, 21.25f);
        var q = Quaternion.Euler(0, -90, 0);
        BottleCabinet(bar, wall, q, width, depth);
        int sets = 0, row = 0;
        foreach (float h in DisplayDecks)
        {
            var centre = wall + new Vector3(.22f, h, 0);
            sets += ButelkiOsiedla(room, centre, q, 2.88f, .30f, row++, "T11 B2 | regał dyskoteki");
        }
        var tray = wall + new Vector3(.417f, .93f, 0);
        bar.RoundedBox(mosiadz, tray + Vector3.up * .008f, new Vector3(.34f, .016f, .84f), .007f);
        bar.RoundedBox(czern, tray + Vector3.up * .017f, new Vector3(.312f, .004f, .81f), .0015f);
        ButelkiOsiedla(room, tray + Vector3.up * .019f, q, .72f, .30f, 3, "T11 B2 | taca degustacyjna", 3);
        bar.Build(room, "T11 B2 | barek właściciela", Out + "/Meshes", false, 1f);
        BraxWnetrzaKit.Kolizja(wall + new Vector3(depth / 2, .465f, 0), new Vector3(depth, .93f, width), Quaternion.identity);
        if (sets == 0) BraxBuildQuality.Warn("T11 B2 | brak oryginalnych zestawów na półkach");
        Debug.Log("T11_B2_BAR source=" + DiscoShelf + " bottles=" + sets);
    }
}
