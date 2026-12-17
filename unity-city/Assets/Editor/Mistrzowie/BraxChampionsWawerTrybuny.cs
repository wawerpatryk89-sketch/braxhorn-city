using UnityEngine;
using F = BraxChampionsFoundation;

public static partial class BraxClaudeOsiedle
{
    // Lokalny układ wzgórza. Węższy łuk zachowuje 3 × 2 × 8 miejsc.
    // Dwa wspólne biegi zastępują schody, które wychodziłyby za krawędź wzgórza.
    static void WawerTrybuny()
    {
        const float cx = -51.45f, cz = 100f, pitch = .0485f, half = 4 * pitch;
        const float sector = .504f, axis = -.145f, lane = sector * .5f - half;
        const float front = 13.54f, step = 15.42f, back = 17.40f, toe = 19.95f;
        const float low = 1.09f, high = 1.695f, pathY = .045f;
        string saved = group;
        group = "Dom Wawerów / rodeo / trybuny";
        var seats = Group(group);
        var oak = F.SourceMaterial("wawer_trybuny_deski", "oak_wood_planks", 1.5f, new Color(.92f, .78f, .62f));
        var wood = F.SourceMaterial("wawer_trybuny_orzech", "smoked_walnut_veneer", 1.4f, new Color(.90f, .78f, .65f));
        var red = F.SourceMaterial("wawer_trybuny_skora", "leather_white", .55f, new Color(.53f, .062f, .056f));
        var brass = F.LibraryMetal("wawer_trybuny_mosiadz", new Color(.97f, .78f, .36f));
        var steel = F.LibraryMetal("wawer_trybuny_stal", new Color(.115f, .135f, .155f));
        Vector3 D(float a) => new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a));
        Vector3 T(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        Vector3 P(float a, float r, float y) => new Vector3(cx, y, cz) + D(a) * r;
        void Solid(float a, float r, float y, float w, float h, float d)
        {
            var c = new GameObject("kolizja trybun");
            c.transform.SetParent(colliders, false);
            c.transform.position = P(a, r, y);
            c.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            c.AddComponent<BoxCollider>().size = new Vector3(w, h, d);
        }
        void Part(Material m, float a, float r, float y, float w, float h, float d, bool solid = false)
            => OBox(m, P(a, r, y), new Vector3(w, h, d), -a * Mathf.Rad2Deg, solid);
        // Wycinki koła bez szczelin. Spód leży na istniejącej płycie wzgórza.
        void Panel(float a, float da, float ri, float ro, float y)
        {
            float l = a - da, u = a + da;
            Vector3 i0 = P(l, ri, y), i1 = P(u, ri, y), o0 = P(l, ro, y), o1 = P(u, ro, y);
            Quad(oak, i0, i1, o1, o0, Vector3.up);
            Quad(wood, i0, i1, P(u, ri, 0), P(l, ri, 0), -D(a));
            Quad(wood, o0, o1, P(u, ro, 0), P(l, ro, 0), D(a));
            Quad(wood, i0, o0, P(l, ro, 0), P(l, ri, 0), -T(l));
            Quad(wood, i1, o1, P(u, ro, 0), P(u, ri, 0), T(u));
            float c = Mathf.Cos(da);
            Solid(a, (ri + ro) * .5f * c, y * .5f, 2 * ro * Mathf.Sin(da) + .005f, y, (ro - ri) * c + .006f);
            Hard(Mathf.Min(i0.x, o0.x), Mathf.Max(i1.x, o1.x), Mathf.Min(o0.z, o1.z), Mathf.Max(i0.z, i1.z));
        }
        void Chair(float a, int bank, int row, int number)
        {
            float r = row == 0 ? 15.00f : 16.86f, y = row == 0 ? low : high;
            Part(steel, a, r, y + .211f, .48f, .422f, .44f);
            Part(brass, a, r, y + .451f, .676f, .058f, .71f);
            Part(red, a, r, y + .55f, .665f, .14f, .69f);
            Part(red, a, r + .346f, y + .912f, .67f, .86f, .11f);
            Part(brass, a, r + .346f, y + 1.356f, .676f, .028f, .116f);
            Part(red, a, r + .272f, y + .975f, .59f, .574f, .038f);
            Solid(a, r, y + .31f, .676f, .62f, .71f);
            Solid(a, r + .328f, y + .995f, .67f, .75f, .15f);
            string label = "RODEO WAWER " + (char)('A' + bank) + (row + 1) + " / " + number;
            var g = new GameObject("Siedzisko: " + label);
            g.transform.SetParent(seats, false);
            g.transform.position = P(a, r - .10f, y + .62f);
            g.transform.rotation = Quaternion.LookRotation(-D(a));
            var s = g.AddComponent<BraxSeat>();
            s.surfaceY = g.transform.position.y;
            s.label = label;
        }
        for (int b = 0; b < 3; b++)
        {
            float mid = axis + sector * (b - 1);
            for (int i = 0; i < 8; i++)
            {
                float a = mid + (i - 3.5f) * pitch;
                Panel(a, pitch * .5f, front, step, low);
                Panel(a, pitch * .5f, step, back, high);
                Chair(a, b, 0, i + 1);
                Chair(a, b, 1, i + 1);
                Part(wood, a, back - .051f, high + .567f, .85f, 1.134f, .10f, true);
                Part(oak, a, back - .051f, high + 1.18f, .852f, .092f, .13f);
            }
        }
        // Balustrada przed pierwszym rzędem oraz na obu końcach widowni.
        const float edge = sector + half;
        for (int i = 0; i < 26; i++)
        {
            float a = axis - edge + 2 * edge * i / 25;
            Vector3 p = P(a, front + .045f, low);
            Tube(steel, p, p + Vector3.up * 1.14f, .037f, 8);
            if (i == 0) continue;
            Vector3 q = P(a - 2 * edge / 25, front + .045f, low);
            foreach (float h in new[] { .55f, 1.14f }) Tube(steel, p + Vector3.up * h, q + Vector3.up * h, .032f, 8);
            Solid(a - edge / 25, front + .045f, low + .57f, .78f, 1.14f, .085f);
        }
        foreach (float a in new[] { axis - edge - .00245f, axis + edge + .00245f })
        {
            Part(wood, a, (front + step) * .5f, low + .58f, .08f, 1.16f, step - front, true);
            Part(wood, a, (step + back) * .5f, high + .58f, .08f, 1.16f, back - step, true);
        }
        foreach (float a in new[] { axis - sector * .5f, axis + sector * .5f })
        {
            // 8 podniesień od alejki, płaski spocznik i 3 zejścia do niższego rzędu.
            void Tread(float ri, float ro, float y)
            {
                foreach (int side in new[] { -1, 1 })
                    Panel(a + side * lane * .5f, lane * .5f, ri, ro, y);
                Part(oak, a, ro - .026f, y + .002f, 2 * (ro - .06f) * Mathf.Sin(lane), .008f, .05f);
            }
            Tread(front, 14.70f, low);
            Tread(14.70f, 15.06f, low + (high - low) / 3f);
            Tread(15.06f, step, high - (high - low) / 3f);
            Tread(step, back, high);
            for (int i = 0; i < 7; i++)
            {
                float run = (toe - back) / 7;
                Tread(toe - (i + 1) * run, toe - i * run, pathY + (i + 1) * (high - pathY) / 8);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float sideA = a + side * (lane - .003f);
                Vector3 bottom = P(sideA, toe - .06f, pathY + .206f);
                Vector3 top = P(sideA, back - .03f, high);
                for (int k = 0; k <= 4; k++)
                {
                    Vector3 p = bottom + (top - bottom) * (k / 4f);
                    Tube(steel, p - .2f * Vector3.up, p + 1.15f * Vector3.up, .047f, 8);
                }
                foreach (float h in new[] { .56f, 1.15f }) Tube(steel, bottom + h * Vector3.up, top + h * Vector3.up, .046f, 8);
                Solid(sideA, (back + toe) * .5f, (high + 1.15f) * .5f, .09f, high + 1.15f, toe - back);
            }
        }
        // Nawierzchnia na istniejącym podłożu. Styk z alejką od podwórza x=-41, z=84.1..86.3.
        void Path(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
        {
            Quad(Pavers, p, q, r, s, Vector3.up);
            float x0 = Mathf.Min(Mathf.Min(p.x, q.x), Mathf.Min(r.x, s.x));
            float x1 = Mathf.Max(Mathf.Max(p.x, q.x), Mathf.Max(r.x, s.x));
            float z0 = Mathf.Min(Mathf.Min(p.z, q.z), Mathf.Min(r.z, s.z));
            float z1 = Mathf.Max(Mathf.Max(p.z, q.z), Mathf.Max(r.z, s.z));
            Hard(x0, x1, z0, z1);
            Paved(x0, x1, z0, z1);
        }
        const float a0 = -.48f, a1 = .365f, outer = 22.10f;
        for (int i = 0; i < 28; i++)
        {
            float l = a0 + (a1 - a0) * i / 28, u = a0 + (a1 - a0) * (i + 1) / 28;
            Path(P(l, toe, pathY), P(u, toe, pathY), P(u, outer, pathY), P(l, outer, pathY));
        }
        Vector3 c0 = new Vector3(-43.2f, pathY, 84.1f), c1 = new Vector3(-41.5f, pathY, 82.75f);
        Path(P(a1, toe, pathY), c0, c1, P(a1, outer, pathY));
        Path(c0, new Vector3(-41f, pathY, 86.3f), new Vector3(-41f, pathY, 84.1f), c1);
        group = saved;
    }
}
