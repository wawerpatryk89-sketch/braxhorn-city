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

    static float BottleHeight(float requested)
    {
        // The original set can be wide. Stay inside the glass deck without compressing the bottle shapes.
        float depth = BraxChampionsAlkohol.Glebokosc(requested);
        return depth > .286f ? requested * .286f / depth : requested;
    }

    static void PrivateBar(Transform room, float floor)
    {
        var bar = new BraxChampionsMeshBatch();
        const float width = 3.30f, depth = .62f;
        var wall = new Vector3(-35.756f, floor, 21.25f);
        var q = Quaternion.Euler(0, -90, 0);
        BottleCabinet(bar, wall, q, width, depth);
        int sets = 0;
        foreach (float h in DisplayDecks)
        {
            var centre = wall + new Vector3(.22f, h, 0);
            sets += BraxChampionsAlkohol.Wzdluz(room, centre - Vector3.forward * 1.44f,
                centre + Vector3.forward * 1.44f, BottleHeight(.30f), "T11 B2 | whisky i wino z dyskoteki");
        }
        var tray = wall + new Vector3(.417f, .93f, 0);
        bar.RoundedBox(mosiadz, tray + Vector3.up * .008f, new Vector3(.34f, .016f, .84f), .007f);
        bar.RoundedBox(czern, tray + Vector3.up * .017f, new Vector3(.312f, .004f, .81f), .0015f);
        for (int i = -1; i <= 1; i++)
            BraxChampionsAlkohol.Butelka(room, tray + new Vector3(0, .019f, .235f * i),
                i == 0 ? .32f : .275f, i + 2, 90f + i * 12f, "T11 B2 | taca degustacyjna");
        bar.Build(room, "T11 B2 | barek właściciela", Out + "/Meshes", false, 1f);
        BraxWnetrzaKit.Kolizja(wall + new Vector3(depth / 2, .465f, 0), new Vector3(depth, .93f, width), Quaternion.identity);
        if (sets == 0) BraxBuildQuality.Warn("T11 B2 | brak oryginalnych zestawów na półkach");
        Debug.Log("T11_B2_BAR source=" + BraxChampionsAlkohol.Model + " sets=" + sets);
    }
}
