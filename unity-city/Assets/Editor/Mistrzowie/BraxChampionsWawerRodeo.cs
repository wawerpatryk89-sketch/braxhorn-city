using UnityEngine;

public static partial class BraxClaudeOsiedle
{
    // Lokalny układ wzgórza. Współrzędne sceny filmu są w metrach, oś Z skierowana ku widowni.
    const float RodeoX = -51.45f, RodeoZ = 100f, RodeoR = 10f;
    static void WawerRodeo()
    {
        const float a0 = .312f;
        const int segments = 30;
        float g = RodeoR * Mathf.Sin(a0), gz = -RodeoR * Mathf.Cos(a0);
        Vector3 P(float x, float y, float z) => new Vector3(RodeoX + K * x, K * y, RodeoZ - K * z);
        Vector3 H(Vector3 p, float h) => p + Vector3.up * (h * K);
        Vector3 Ring(int i)
        {
            float a = a0 + (Mathf.PI - a0) * i / (segments / 2);
            return P(RodeoR * Mathf.Sin(a), 0f, -RodeoR * Mathf.Cos(a));
        }

        // Wszystkie UV w metrach świata. Częstotliwość map ustawia sam materiał.
        const string id = "wawer_rodeo_";
        Material M(Material m) { tile[m] = 1f; return m; }
        Material Oak(string name, float r, float green, float b) => M(BraxChampionsFoundation.SourceMaterial(
            id + name, "oak_wood_planks", 2.2f * K, new Color(r, green, b)));
        var sand = M(BraxChampionsFoundation.Fotoskan(id + "piasek", "coast_sand_02", 7.5f * K,
            new Color(.730f, .541f, .384f), new Vector3(129, 114, 91)));
        var wood = Oak("belki", .73f, .54f, .39f);
        var oak = Oak("dab", 1.04f, .83f, .61f);
        var pale = Oak("jasny", 1.22f, 1.05f, .87f);
        var red = Oak("czerwien", .94f, .21f, .17f);
        var walnut = M(BraxChampionsFoundation.SourceMaterial(id + "orzech", "smoked_walnut_veneer",
            1.4f * K, new Color(.82f, .68f, .54f)));
        var steel = M(BraxChampionsFoundation.LibraryMetal(id + "okucia", new Color(.15f, .20f, .26f)));
        var black = M(BraxChampionsFoundation.LibraryMetal(id + "szyld", new Color(.045f, .065f, .09f)));
        var gold = M(BraxChampionsFoundation.ZlotoPolerowane(id + "zloto"));
        var stone = M(BraxChampionsFoundation.Fotoskan(id + "stopa", "brushed_concrete", 1.2f * K,
            new Color(.287f, .275f, .275f), BraxChampionsFoundation.MeanBrushedConcrete));
        var glass = M(BraxChampionsHarbour.Surface(id + "klosz", new Color(1f, .96f, .80f),
            .35f, 0f, new Color(.74f, .56f, .29f)));

        void Block(Material m, Vector3 p, float w, float h, float d)
        {
            OBoxN(m, p, Vector3.right, Vector3.up, Vector3.forward, w * K, h * K, d * K);
        }
        void Beam(Material m, Vector3 p, Vector3 q, float h, float w)
        {
            var u = (q - p).normalized;
            var n = Vector3.Cross(u, Vector3.up).normalized;
            OBoxN(m, (p + q) * .5f, u, Vector3.Cross(n, u), n, (q - p).magnitude, h * K, w * K);
        }
        // Pojedyncza bryła na przęsło. Końce spotykają się pod słupkami, także w narożnikach wybiegu.
        void Barrier(string name, Vector3 p, Vector3 q, float height, float width, float bottom = 0f)
        {
            var go = new GameObject("Rodeo Wawer " + name);
            go.transform.SetParent(colliders, false);
            go.transform.localPosition = H((p + q) * .5f, bottom + height * .5f);
            go.transform.localRotation = Quaternion.LookRotation((q - p).normalized, Vector3.up);
            go.AddComponent<BoxCollider>().size = new Vector3(width * K, height * K, (q - p).magnitude + .02f * K);
        }
        void Cap(Vector3 p, float y, float size)
        {
            Block(gold, H(p, y - .055f), size, .035f, size);
            Block(steel, H(p, y), size + .025f, .08f, size + .025f);
        }
        void Foot(Vector3 p, float size)
        {
            Block(stone, H(p, .144f), size, .288f, size);
            Block(steel, H(p, .31f), .86f * size, .06f, .86f * size);
        }
        void Lamp(Vector3 basePoint, float scale)
        {
            float f = scale * K;
            Vector3 Corner(int i, float h, float r)
            {
                float a = Mathf.PI * (i + .5f) / 3f;
                return basePoint + new Vector3(r * Mathf.Sin(a), h, -r * Mathf.Cos(a)) * f;
            }
            void Panel(Material m, int i, float y0, float r0, float y1, float r1)
            {
                var p = Corner(i, y0, r0); var q = Corner(i + 1, y0, r0);
                var t = Corner(i + 1, y1, r1); var u = Corner(i, y1, r1);
                QN(m, p, q, t, u, Vector3.Cross(u - p, q - p).normalized);
            }
            Block(steel, basePoint, .17f * scale, .09f * scale, .17f * scale);
            for (int i = 0; i < 6; i++)
            {
                Panel(steel, i, .02f, .09f, .13f, .181f);
                Panel(glass, i, .13f, .17f, .48f, .24f);
                Panel(black, i, .48f, .274f, .71f, .022f);
                Beam(steel, Corner(i, .115f, .18f), Corner(i, .49f, .25f), .029f * scale, .028f * scale);
            }
            Block(steel, H(basePoint, .72f * scale), .04f, .1f, .04f);
        }
        void Fence(Vector3 p, Vector3 q, int spans, bool firstPost = true)
        {
            for (int i = firstPost ? 0 : 1; i < spans; i++)
            {
                var u = p + (q - p) * (i / (float)spans);
                Block(wood, H(u, .8f), .15f, 1.6f, .15f);
                Cap(u, 1.61f, .19f);
            }
            for (int j = 0; j < 3; j++)
            {
                float h = .35f + j * .5f;
                Beam(oak, H(p, h), H(q, h), .152f, .075f);
            }
            Barrier("wybieg", p, q, 1.6f, .15f);
        }
        void Gate(int side)
        {
            float x = side * g;
            var p = P(x, 0f, gz);
            Block(walnut, H(p, 1.542f), .31f, 3.084f, .345f);
            Foot(p, .389f);
            Block(steel, H(p, 2.92f), .376f, .069f, .402f);
            Block(steel, H(p, 3.05f), .376f, .069f, .402f);
            Beam(wood, H(p, 2.36f), P(x - side * .61f, 2.982f, gz), .132f, .218f);
            Lamp(H(p, 3.215f), .7f);
            Barrier("filar", P(x - .16f, 0, gz), P(x + .16f, 0, gz), 3.084f, .36f);

            // Pozycja otwarta jak po wybiegu byków. Skrzydła oraz okucia są skierowane do środka areny.
            float ca = -side * Mathf.Cos(1.27f), sa = Mathf.Sin(1.27f);
            Vector3 Leaf(float t, float h, float offset = 0f) =>
                P(x + t * ca - offset * sa, h, gz + t * sa + offset * ca);
            for (int i = 0; i < 7; i++)
            {
                float h = .157f + i * .203f;
                Beam(i % 3 == 2 ? pale : oak, Leaf(.02f, h), Leaf(g - .14f, h), .202f, .089f);
            }
            foreach (float h in new[] { .117f, 1.445f })
                Beam(oak, Leaf(.01f, h), Leaf(g - .12f, h), .145f, .15f);
            foreach (float t in new[] { .075f, g - .195f })
            {
                Beam(wood, Leaf(t - .0675f, .77f), Leaf(t + .0675f, .77f), 1.54f, .16f);
                foreach (float h in new[] { .16f, 1.446f })
                    Beam(pale, Leaf(t - .085f, h), Leaf(t + .085f, h), .113f, .197f);
                Cap(Leaf(t, 0f), 1.54f, .145f);
            }
            foreach (float sign in new[] { -1f, 1f })
            {
                Beam(pale, Leaf(.15f, .15f, .068f * sign), Leaf(g - .265f, 1.4f, .068f * sign), .095f, .052f);
                Beam(pale, Leaf(.15f, 1.4f, .071f * sign), Leaf(g - .265f, .15f, .071f * sign), .095f, .052f);
            }
            foreach (float h in new[] { .25f, 1.27f })
                Beam(steel, Leaf(.045f, h), Leaf(.295f, h), .105f, .19f);
            Barrier("skrzydło", Leaf(.01f, 0f), Leaf(g - .12f, 0f), 1.54f, .195f);

            Beam(oak, P(0f, 4.682f, gz), P(side * 3.63f, 3.766f, gz), .117f, 1.04f);
            Beam(black, P(0f, 4.595f, gz), P(side * 3.63f, 3.679f, gz), .095f, 1.02f);
            Block(wood, P(side * 2.35f, 3.555f, gz - .16f), .156f, .89f, .158f);
            Block(wood, P(side * 3.045f, 3.49f, gz - .24f), .119f, .68f, .126f);
            Fence(P(side * 6f, 0f, -11.8f), p, 2);
            Fence(P(side * 6f, 0f, -20f), P(side * 6f, 0f, -11.8f), 5);
        }

        var previous = group;
        try
        {
            group = "Dom Wawerów / Rodeo Wawer";
            // Podłoga plateau już ma pełną kolizję na y=0, trawnik jest 2 cm niżej.
            // Trójkąty piasku blokują też globalną maskę trawy 3D. Trawa na wybiegu pozostaje.
            var centre = P(0f, 0f, 0f);
            HardRound(centre, 0f, (RodeoR + .1f) * K);
            for (int i = 0; i < segments; i++)
            {
                var p = Ring(i); var q = Ring(i + 1);
                TN(sand, centre, p, q, Vector3.up);
                for (int j = 0; j < 5; j++)
                {
                    float h = .11f + j * .219f;
                    var board = j == 0 || j == 4 ? red : ((i + j) % 3 == 0 ? oak : pale);
                    Beam(board, H(p, h), H(q, h), .216f, .091f);
                }
                Beam(wood, H(p, 1.116f), H(q, 1.116f), .088f, .142f);
                Beam(oak, H(p, 1.48f), H(q, 1.48f), .095f, .14f);
                Barrier("banda", p, q, 1.528f, .18f);
                if (i == 0) continue;
                Block(wood, H(p, .775f), .133f, 1.55f, .147f);
                Block(steel, H(p, 1.428f), .18f, .096f, .18f);
                Foot(p, .22f);
                Cap(p, 1.55f, .19f);
                if (i == 3 || i == 8 || i == 12 || i == 18 || i == 22 || i == 27)
                    Lamp(H(p, 1.617f), .76f);
            }
            var left = Ring(segments); var right = Ring(0);
            TN(sand, centre, left, right, Vector3.up);
            QN(sand, left, right, H(right, -.025f), H(left, -.025f), Vector3.forward);
            Gate(-1);
            Gate(1);
            WawerObora();
            Block(wood, P(0f, 3.027f, gz), 6.92f, .26f, .34f);
            Block(gold, P(0f, 3.181f, gz), 6.96f, .048f, .38f);
            Barrier("nadproże", left, right, .26f, .34f, 2.897f);
            Block(red, P(0f, 3.566f, gz + .02f), 5.63f, .839f, .18f);
            Block(black, P(0f, 3.575f, gz + .12f), 5.49f, .785f, .025f);
            foreach (int s in new[] { -1, 1 })
            {
                Block(gold, P(0f, 3.575f + .3925f * s, gz + .12f), 5.54f, .05f, .052f);
                Block(red, P(2.745f * s, 3.575f, gz + .12f), .041f, .785f, .046f);
            }
            const string sign = "RODEO WAWER";
            float cap = Mathf.Min(.60f, 5.06f / SzerokoscNapisu(sign, 1f));
            Napis3D(sign, P(0f, 3.575f - cap * .5f, gz + .133f), Vector3.back, cap * K, .043f * K, gold, gold);
        }
        finally { group = previous; }
    }
}
