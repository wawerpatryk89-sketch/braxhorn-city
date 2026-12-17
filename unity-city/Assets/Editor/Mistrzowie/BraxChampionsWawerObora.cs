using UnityEngine;

public static partial class BraxClaudeOsiedle
{
    // Zewnętrzna strona wrót jest na południu. W lokalnych metrach sceny filmu południe to +z.
    static void WawerObora()
    {
        const string prefix = "wawer_obora_", fixedGroup = "Dom Wawerów / rodeo / obora";
        const float front = -20f, back = -29f, rail = -26.65f, gateZ = -19.87f;
        const float eave = 5.74f, ridge = 7.28f;
        Vector3 P(float x, float y, float z) => new Vector3(RodeoX + K * x, K * y, RodeoZ - K * z);
        Material M(Material m) { tile[m] = 1f; return m; }
        Material Oak(string name, float r, float g, float b) => M(BraxChampionsFoundation.SourceMaterial(
            prefix + name, "oak_wood_planks", 2.2f * K, new Color(r, g, b)));
        var red = Oak("czerwien", .93f, .23f, .22f);
        var wine = Oak("bordo", .69f, .15f, .17f);
        var oak = Oak("dab", 1.04f, .83f, .61f);
        var wood = Oak("belki", .73f, .54f, .39f);
        var metal = M(BraxChampionsFoundation.LibraryMetal(prefix + "stal", new Color(.15f, .2f, .26f)));
        var roof = M(BraxChampionsFoundation.LibraryMetal(prefix + "dach", new Color(.095f, .135f, .18f)));
        var gold = M(BraxChampionsFoundation.ZlotoPolerowane(prefix + "zloto"));
        var paving = M(BraxChampionsFoundation.Fotoskan(prefix + "beton", "brushed_concrete", 2.2f * K,
            new Color(.58f, .53f, .47f), BraxChampionsFoundation.MeanBrushedConcrete));
        // Mapa niezależna od zdjęcia miejskiej trawy, aby maska nie obsiała boksów.
        var straw = M(BraxChampionsFoundation.Fotoskan(prefix + "sloma", "hessian_230", 1.6f * K,
            new Color(.70f, .55f, .22f), BraxChampionsFoundation.MeanHessian));
        var hay = M(BraxChampionsFoundation.Fotoskan(prefix + "siano", "hessian_230", .45f * K,
            new Color(.85f, .69f, .35f), BraxChampionsFoundation.MeanHessian));
        var water = M(BraxWawerWodaBuild.Mat());
        var light = M(BraxChampionsHarbour.Surface(prefix + "klosz", new Color(1f, .92f, .73f), .3f, 0f, new Color(.78f, .58f, .32f)));
        var button = M(BraxChampionsHarbour.Surface(prefix + "pole", new Color(.47f, .67f, .40f), .38f, .18f));
        var glass = M(BraxChampionsHarbour.Surface(prefix + "szyba", new Color(.60f, .78f, .82f, .19f), .08f, .03f, null, true));

        Transform Point(Transform parent, string name, Vector3 p)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p;
            return go.transform;
        }
        void Solid(string name, float x, float y, float z, float w, float h, float d, Transform parent = null)
        {
            var t = Point(parent == null ? colliders : parent, "Obora " + name, P(x, y, z));
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(w, h, d) * K;
        }
        void Box(Material m, float x, float y, float z, float w, float h, float d)
        {
            OBoxN(m, P(x, y, z), Vector3.right, Vector3.up, Vector3.forward, w * K, h * K, d * K);
        }
        void Beam(Material m, Vector3 a, Vector3 b, float h, float d)
        {
            var u = (b - a).normalized;
            var n = Vector3.Cross(u, Vector3.up).normalized;
            OBoxN(m, (a + b) * .5f, u, Vector3.Cross(n, u), n, (a - b).magnitude, h * K, d * K);
        }
        void Floor(Material m, float x0, float x1, float z0, float z1)
        {
            QN(m, P(x0, 0f, z0), P(x1, 0f, z0), P(x1, 0f, z1), P(x0, 0f, z1), Vector3.up);
        }
        void Post(float x, float z, float h, float size)
        {
            Box(wood, x, h * .5f, z, size, h, size);
            Box(paving, x, .105f, z, size + .036f, .21f, size + .036f);
            Box(metal, x, .226f, z, size + .026f, .045f, size + .026f);
            Box(metal, x, h - .065f, z, size + .016f, .055f, size + .016f);
        }
        void Lantern(float x, float y, float z)
        {
            Box(metal, x, y + .24f, z, .36f, .065f, .36f);
            Box(light, x, y, z, .25f, .43f, .25f);
            Box(metal, x, y - .24f, z, .30f, .063f, .30f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                Box(metal, x + .127f * sx, y, z + .127f * sz, .024f, .44f, .024f);
        }
        // Ramy w otworach w ścianie, osobne podziały szprosami. Ściana boczna i tylna mają pełną kolizję.
        void Window(float x, float y, float z, float w, float h, bool side)
        {
            void Part(Material m, float u, float v, float width, float height, float depth)
            {
                Box(m, x + (side ? 0f : u), y + v, z + (side ? u : 0f),
                    side ? depth : width, height, side ? width : depth);
            }
            Part(glass, 0f, 0f, w - .10f, h - .10f, .014f);
            foreach (int s in new[] { -1, 1 })
            {
                Part(wood, 0f, s * (h - .08f) * .5f, w, .08f, .138f);
                Part(wood, s * (w - .08f) * .5f, 0f, .08f, h - .16f, .136f);
            }
            for (int i = -1; i <= 1; i++) Part(oak, i * w / 4f, 0f, .045f, h - .16f, .052f);
            Part(oak, 0f, 0f, w - .16f, .048f, .058f);
        }
        void Side(int side)
        {
            float x = 5.93f * side;
            // Cztery otwory. Po wschodniej stronie przejście obsługi o szerokości 1,60 m.
            Box(red, x, (eave + 3.17f) * .5f, -24.5f, .14f, eave - 3.17f, 9f);
            if (side > 0) Box(red, x, (3.17f + 2.48f) * .5f, -27.875f, .14f, 3.17f - 2.48f, 2.25f);
            int windows = side > 0 ? 3 : 4;
            Box(red, x, .835f, -20f - windows * 1.125f, .14f, 1.67f, windows * 2.25f);
            for (int j = 0; j <= windows; j++)
            {
                float zPost = -20f - 2.25f * j + (j == 0 ? -.1625f : j == windows ? .1625f : 0f);
                Box(wine, x, 2.42f, zPost, .14f, 1.50f, j == 0 || j == windows ? .325f : .65f);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -21.125f - 2.25f * i;
                bool door = i == 3 && side > 0;
                float sill = door ? 0f : 1.67f, top = door ? 2.48f : 3.17f;
                if (!door) Window(x, (sill + top) * .5f, z, 1.60f, top - sill, true);
                else foreach (int s in new[] { -1, 1 })
                {
                    Box(wine, x, top * .5f, z + s * .9625f, .14f, top, .325f);
                    Box(oak, x, top * .5f, z + s * .86f, .21f, top, .12f);
                }
                for (int k = -3; k <= 3; k++)
                    Box(wine, side * 6.008f, (top + eave) * .5f, z + k * .31f, .022f, eave - top, .024f);
                if (door)
                {
                    Box(wood, x, top + .09f, z, .245f, .18f, 2.03f);
                    Solid("nadproże obsługi", x, (eave + top) * .5f, z, .21f, eave - top, 1.60f);
                    Box(metal, 6.24f, 2.99f, z, .56f, .08f, .08f);
                    Lantern(6.46f, 2.72f, z);
                }
            }
            if (side < 0) Solid("ściana zachodnia", x, eave * .5f, -24.5f, .2f, eave, 9f);
            else
            {
                Solid("ściana przy wejściu", x, eave * .5f, -23.5375f, .21f, eave, 7.075f);
                Solid("narożnik przy wejściu", x, eave * .5f, -28.8375f, .21f, eave, .325f);
            }
            for (int i = 0; i <= 4; i++)
                Post(side * 5.81f, -20.1f - i * 2.2f, eave, .187f);
            Box(wood, side * 6.015f, 3.29f, -24.5f, .13f, .16f, 9.06f);
            Box(wood, side * 5.82f, eave - .10f, -24.5f, .28f, .19f, 9.3f);
        }
        void Gable(float z)
        {
            // Czerwone deskowanie pomiędzy skośnymi połaciami.
            foreach (int s in new[] { -1, 1 })
                TN(wine, P(-6f, eave, z + .065f * s), P(6f, eave, z + .065f * s),
                    P(0f, ridge, z + .065f * s), Vector3.back * s);
            Box(wood, 0f, eave + .03f, z, 12.06f, .20f, .23f);
            for (int k = -17; k <= 17; k++)
            {
                float x = k * .32f, h = (ridge - eave) * (1f - Mathf.Abs(x) / 6f);
                Box(red, x, eave + h * .5f, z, .302f, h, .148f);
            }
        }
        void Roof()
        {
            Gable(front - .074f);
            Gable(back + .07f);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 6.52f, y = ridge - (ridge - eave) * 6.52f / 6f;
                Beam(roof, P(0f, ridge + .1f, -24.5f), P(x, y + .1f, -24.5f), .165f, 10.42f);
                for (int j = -8; j <= 8; j++)
                    Beam(metal, P(0f, ridge + .198f, -24.5f + j * .60f), P(x, y + .198f, -24.5f + j * .60f), .045f, .046f);
                foreach (float z in new[] { -19.28f, -29.72f })
                    Beam(oak, P(0f, ridge + .09f, z), P(x, y + .09f, z), .174f, .12f);
                Box(metal, x, y - .01f, -24.5f, .125f, .17f, 10.51f);
            }
            Box(gold, 0f, ridge + .205f, -24.5f, .203f, .11f, 10.64f);
            foreach (float z in new[] { -20.22f, -22.3f, -24.5f, -26.7f, -28.78f })
            {
                Box(wood, 0f, 5.53f, z, 11.77f, .20f, .175f);
                Box(oak, 0f, 6.36f, z, .15f, 1.56f, .14f);
                foreach (int side in new[] { -1, 1 })
                {
                    Beam(wood, P(0, 7.18f, z), P(side * 5.86f, 5.67f, z), .19f, .18f);
                    Beam(oak, P(side * 5.78f, 4.51f, z), P(side * 4.75f, 5.54f, z), .145f, .143f);
                    Beam(oak, P(0, 5.55f, z), P(side * 2.89f, 6.41f, z), .13f, .13f);
                }
            }
            Box(wine, 0f, 6.23f, -19.89f, 5.66f, .83f, .18f);
            foreach (int side in new[] { -1, 1 })
            {
                Box(gold, 0, 6.23f + side * .407f, -19.783f, 5.72f, .05f, .048f);
                Box(wood, side * 2.84f, 6.23f, -19.816f, .065f, .84f, .143f);
                Beam(gold, P(side * 2.562f - .077f, 6.153f, -19.772f), P(side * 2.562f + .077f, 6.307f, -19.772f), .216f, .05f);
            }
            const string title = "RANCHO WAWER";
            float cap = Mathf.Min(.53f, 4.72f / SzerokoscNapisu(title, 1f, .142f, .12f));
            Napis3D(title, P(0f, 6.23f - cap * .5f, -19.797f), Vector3.back, cap * K, .043f * K, gold, gold, .142f, .12f);
        }
        void Walls()
        {
            Side(-1);
            Side(1);
            // Cztery filary czołowe rozdzielają trzy niezależne światła po 3,10 m.
            for (int i = 0; i <= 3; i++)
            {
                float x = (i - 1.5f) * 3.8f;
                float xc = i == 0 ? -5.675f : i == 3 ? 5.675f : x;
                float w = i == 0 || i == 3 ? .65f : .7f;
                Box(wine, xc, eave * .5f, front - .075f, w, eave, .15f);
                Solid("filar", xc, eave * .5f, front - .076f, w, eave, .152f);
                Post(x, -19.90f, 5.73f, .20f);
                Solid("słup", x, 2.865f, -19.90f, .23f, 5.73f, .23f);
                Box(metal, x, 2.74f, -19.69f, .074f, .082f, .48f);
                Lantern(x, 2.45f, -19.52f);
            }
            Box(red, 0f, 1.12f, -28.93f, 11.40f, 2.24f, .14f);
            Box(red, 0f, (eave + 3.78f) * .5f, -28.93f, 11.40f, eave - 3.78f, .14f);
            foreach (int side in new[] { -1, 1 })
            {
                Box(wine, side * 1.90f, 3.01f, -28.93f, 1.0f, 1.54f, .14f);
                Box(wine, side * 5.45f, 3.01f, -28.93f, .5f, 1.54f, .14f);
            }
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 3.8f;
                Box(red, x, 3.13f, -20.075f, 3.10f, .76f, .15f);
                Box(red, x, (4.87f + eave) * .5f, -20.075f, 3.10f, eave - 4.87f, .15f);
                Window(x, 4.19f, -20.075f, 3.1f, 1.36f, false);
                Solid("nadproże", x, (2.75f + eave) * .5f, -20.075f, 3.10f, eave - 2.75f, .15f);
                Box(wood, x, 2.87f, -20.11f, 3.46f, .24f, .274f);
                Window(x, 3.01f, -28.93f, 2.8f, 1.54f, false);
                for (int j = -5; j <= 5; j++)
                {
                    Box(wine, x + j * .343f, 1.12f, -29.01f, .027f, 2.24f, .031f);
                    Box(wine, x + j * .343f, 5.275f, -19.998f, .025f, .81f, .021f);
                }
            }
            foreach (int s in new[] { -1, 1 }) Box(wine, s * 5.85f, eave * .5f, -28.93f, .30f, eave, .14f);
            Solid("ściana tylna", 0, eave * .5f, -28.93f, 12f, eave, .14f);
            Box(wood, 0, 2.15f, -28.834f, 11.75f, .144f, .091f);
            Box(wood, 0, 3.88f, -28.834f, 11.75f, .144f, .091f);
        }
        Transform Gate(int i, float x)
        {
            // Każde skrzydło ma własne siatki i jedną kolizję. Prowadnice są nieruchome.
            foreach (int s in new[] { -1, 1 })
            {
                float u = x + s * 1.685f;
                Box(metal, u, 2.8375f, gateZ, .107f, 5.675f, .183f);
                Box(gold, u, 2.8375f, gateZ + .098f, .029f, 5.675f, .015f);
                Solid("prowadnica", u, 2.8375f, gateZ, .107f, 5.675f, .183f);
            }
            Box(metal, x, 5.685f, gateZ, 3.457f, .089f, .174f);
            group = fixedGroup + " / wrota " + i;
            var t = Group(group);
            Solid("brama " + i, x, 1.39f, gateZ, 3.19f, 2.78f, .15f, t);
            Box(wine, x, 1.39f, gateZ - .019f, 3.186f, 2.78f, .054f);
            for (int j = -6; j <= 6; j++)
                Box(red, x + j * .244f, 1.39f, gateZ + .013f, .237f, 2.73f, .025f);
            foreach (int s in new[] { -1, 1 })
            {
                Box(wood, x + s * 1.53f, 1.39f, gateZ + .01f, .13f, 2.78f, .10f);
                Box(wood, x, 1.39f + s * 1.31f, gateZ + .014f, 2.93f, .136f, .104f);
                Beam(oak, P(x - 1.436f, 1.39f - s * 1.18f, gateZ + .04f),
                    P(x + 1.436f, 1.39f + s * 1.18f, gateZ + .04f), .123f, .05f + s * .006f);
                foreach (float y in new[] { .28f, 2.5f })
                    Box(metal, x + s * 1.412f, y, gateZ + .066f, .35f, .09f, .015f);
            }
            group = fixedGroup;
            return t;
        }
        void Partition(float x)
        {
            Solid("przegroda", x, .965f, -23.4f, .19f, 1.93f, 6.55f);
            for (int j = 0; j <= 3; j++) Post(x, -20.25f - j * 2.13f, 1.95f, .15f);
            for (int j = 0; j < 5; j++) Box(j % 2 == 0 ? oak : wood, x, .157f + j * .207f, -23.39f, .098f, .198f, 6.45f);
            foreach (float y in new[] { 1.24f, 1.55f, 1.86f }) Box(metal, x, y, -23.39f, .081f, .077f, 6.45f);
        }
        void Basin(Material m, float x, float w)
        {
            Box(m, x, .269f, -26.407f, w, .104f, .661f);
            foreach (int s in new[] { -1, 1 })
            {
                Box(m, x, .443f, -26.407f + s * .298f, w, .264f, .065f);
                Box(m, x + s * (w - .055f) * .5f, .443f, -26.407f, .055f, .26f, .53f);
                Box(metal, x + s * (w - .24f) * .5f, .115f, -26.407f, .09f, .23f, .51f);
            }
            Solid("żłób", x, .29f, -26.407f, w, .58f, .661f);
        }
        // Tafla ma osobny materiał, bez pionowych ścian cieczy. U rośnie ku +X świata,
        // V ku +Z. Poziom() przesuwa i skaluje tę grupę względem dna na y = .321 * K.
        void Surface(float x)
        {
            const float h = .5315f, z = -26.407f, dx = .4005f, dz = .2655f;
            var b = B(water);
            int k = b.uv.Count;
            QN(water, P(x - dx, h, z + dz), P(x + dx, h, z + dz),
                P(x + dx, h, z - dz), P(x - dx, h, z - dz), Vector3.up);
            b.uv[k] = new Vector2(0, 0);
            b.uv[k + 1] = new Vector2(1, 0);
            b.uv[k + 2] = new Vector2(1, 1);
            b.uv[k + 3] = new Vector2(0, 1);
        }
        void Fittings(float x)
        {
            const float z = -26.407f;
            // Osiem płaszczyzn obłego rantu i sześciokątne łby śrub z przodu oraz z tyłu.
            void Round(Vector3 a, Vector3 b, float radius, int count, bool ends)
            {
                var axis = (b - a).normalized;
                var right = Vector3.Cross(Vector3.up, axis).normalized;
                Vector3 Offset(int i)
                {
                    float angle = 2f * Mathf.PI * i / count;
                    return (right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * (radius * K);
                }
                for (int i = 0; i < count; i++)
                {
                    var p = Offset(i); var q = Offset((i + 1) % count);
                    QN(metal, a + p, b + p, b + q, a + q, (p + q).normalized);
                    if (!ends) continue;
                    TN(metal, a, a + p, a + q, -axis);
                    TN(metal, b, b + p, b + q, axis);
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                float v = z + s * .298f, u = x + s * .428f;
                Round(P(x - .454f, .574f, v), P(x + .454f, .574f, v), .034f, 8, true);
                Round(P(u, .574f, z - .298f), P(u, .574f, z + .298f), .029f, 8, false);
                foreach (int side in new[] { -1, 1 })
                {
                    float t = x + side * .335f;
                    Box(metal, t, .431f, z + s * .337f, .087f, .197f, .017f);
                    foreach (float y in new[] { .376f, .486f })
                        Round(P(t, y, z + s * .344f), P(t, y, z + s * .361f), .023f, 6, true);
                }
            }
        }
        void Feed(float x, int index)
        {
            const float z = -26.407f;
            // Wspólna, pofałdowana powierzchnia i osobne, zwężające się źdźbła.
            Box(straw, x, .388f, z, 1.58f, .134f, .518f);
            float Height(float u, float v)
            {
                float centre = 1f - (u * u * 1.55f + v * v * 14.1f) * .5f;
                return .442f + .204f * centre + .019f * Mathf.Sin(17f * u + 8f * v + index)
                    + .014f * Mathf.Cos(32f * v - 11f * u + index);
            }
            Vector3 Grid(int j, int k)
            {
                float u = (j - 8) * .09875f, v = (k - 3) * .0863f;
                return P(x + u, Height(u, v), z + v);
            }
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                TN(straw, a, b, c, n.y < 0f ? -n : n);
            }
            for (int j = 0; j < 16; j++)
            for (int k = 0; k < 6; k++)
            {
                var a = Grid(j, k); var b = Grid(j + 1, k);
                var c = Grid(j + 1, k + 1); var d = Grid(j, k + 1);
                Face(a, b, c);
                Face(a, c, d);
            }
            var rng = new System.Random(1987 + index);
            float R() => (float)rng.NextDouble();
            for (int j = 0; j < 162; j++)
            {
                float u = (R() - .5f) * 1.346f, v = (R() - .5f) * .38f;
                float a = 2f * Mathf.PI * R(), dx = Mathf.Cos(a), dz = Mathf.Sin(a);
                float l = .044f + R() * .072f;
                float du = l * dx, dv = .60f * l * dz;
                var start = P(x + u - du, Height(u - du, v - dv) - .012f, z + v - dv);
                var crest = P(x + u, Height(u, v) + .011f + R() * .037f, z + v);
                var end = P(x + u + du, Height(u + du, v + dv) - .011f + R() * .041f, z + v + dv);
                var w = new Vector3(-.6f * dz, 0f, -dx).normalized * ((.0024f + .004f * R()) * K);
                var color = j % 4 == 0 ? straw : hay;
                var n0 = Vector3.Cross(crest - start, w).normalized;
                var n1 = Vector3.Cross(end - crest, w).normalized;
                QN(color, start - w, crest - w, crest + w, start + w, n0);
                TN(color, crest - w, end, crest + w, n1);
            }
        }
        void Bale(float x, float y, float z)
        {
            Box(hay, x, y, z, .69f, .445f, .70f);
            foreach (int s in new[] { -1, 1 }) Box(wood, x + s * .177f, y, z, .022f, .456f, .706f);
        }
        var control = Point(root, "Obsługa obory Wawerów", Vector3.zero).gameObject.AddComponent<BraxChampionsObora>();
        control.skala = K;
        void Stall(int i)
        {
            float x = (i - 1) * 3.8f;
            var gate = Gate(i, x);
            // Pod ściółką jest kolizja całego plateau. W przejściu nie ma stopnia.
            Floor(straw, x - 1.9f, x + 1.9f, -26.775f, -20.345f);
            for (int j = 0; j < 64; j++)
            {
                float u = x + (j % 2 == 0 ? 1f : -1f) * (1.4f + .34f * Mathf.Sin(8.29f * j));
                float z = -20.63f - (j * 47 % 65) * .081f;
                float du = .116f * Mathf.Sin(j * 2.33f), dz = .116f * Mathf.Cos(j * 2.33f);
                Beam(j % 3 == 0 ? straw : hay, P(u - du, .007f, z - dz), P(u + du, .013f, z + dz), .009f, .018f);
            }
            Box(metal, x, 4.87f, -23.38f, .062f, 1.37f, .062f);
            Lantern(x, 3.94f, -23.38f);
            // Przegroda między boksem i korytarzem. Fronty koryt dosięgają korytarza obsługi.
            Solid("zamknięcie boksu", x, .93f, rail, 3.8f, 1.86f, .18f);
            foreach (int s in new[] { -1, 1 }) Post(x + s * 1.52f, rail, 1.88f, .137f);
            for (int j = -3; j <= 3; j++)
                if (j != 0) Box(metal, x + j * .414f, 1.295f, rail, .055f, 1.04f, .06f);
            Box(wood, x - 1.43f, 1.45f, -26.738f, .37f, .51f, .084f);
            Box(metal, x - 1.43f, 1.45f, -26.793f, .295f, .414f, .04f);
            Box(button, x - 1.43f, 1.51f, -26.821f, .16f, .128f, .032f);
            Box(red, x - 1.43f, 1.338f, -26.821f, .109f, .079f, .032f);
            var panel = Point(control.transform, "Sterowanie " + i, P(x - 1.43f, 1.45f, -26.84f));
            var trough = Point(control.transform, "Pasza " + i, P(x - .43f, .58f, -26.43f));
            var drink = Point(control.transform, "Poidło " + i, P(x + 1f, .58f, -26.43f));
            Basin(oak, x - .43f, 1.70f);
            Basin(metal, x + 1f, .911f);
            Fittings(x + 1f);

            group = fixedGroup + " / pasza " + i;
            var feed = Group(group);
            Feed(x - .43f, i);
            group = fixedGroup + " / woda " + i;
            var liquid = Group(group);
            Surface(x + 1f);
            group = fixedGroup;
            control.UstawBoks(i, gate, Vector3.up * (2.85f * K), panel, trough, feed, drink, liquid);
        }
        string previous = group;
        try
        {
            group = fixedGroup;
            Hard(RodeoX - 6.08f * K, RodeoX + 6.08f * K, RodeoZ + 19.68f * K, RodeoZ + 29.08f * K);
            Floor(paving, -6f, 6f, back, -26.775f);
            Floor(paving, -6f, 6f, -20.345f, -19.68f);
            foreach (int s in new[] { -1, 1 })
                Floor(paving, 5.7f * s, 6f * s, -26.775f, -20.345f);
            Walls();
            Roof();
            Box(metal, 0, 1.84f, rail, 11.4f, .09f, .095f);
            Box(metal, 0, .748f, rail, 11.4f, .08f, .085f);
            Partition(-1.90f);
            Partition(1.90f);
            for (int i = 0; i < 3; i++) Stall(i);
            // Magazyn siana w zachodnim narożniku. Dojście do pierwszej kasety pozostaje wolne.
            for (int i = 0; i < 3; i++) Bale(-5.22f + .72f * i, .223f, -28.413f);
            for (int i = 0; i < 2; i++) Bale(-5.04f + .72f * i, .678f, -28.413f);
            Solid("bele dolne", -4.50f, .225f, -28.413f, 2.14f, .45f, .706f);
            Solid("bele górne", -4.68f, .68f, -28.413f, 1.42f, .46f, .706f);
        }
        finally { group = previous; }
    }
}
