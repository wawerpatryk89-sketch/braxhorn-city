using System.Collections.Generic;
using UnityEngine;

public static partial class BraxClaudeOsiedle
{
    // Na zachodzie podwórka są dwie osobne rabaty. Nawierzchnia dochodzi do ich
    // przesmyku i przez furtkę łączy się z chodnikiem od strony parkingu.
    static void WawerDojscieRodeo()
    {
        group = "Dom Wawerów / alejka na rodeo";
        const float pol = 1.3f, y = .045f;
        var p = new List<Vector2>
        {
            new Vector2(-PlacPol, 99f), new Vector2(-15.4f, 99f), new Vector2(-20f, 98.4f),
            new Vector2(-24f, 96f), new Vector2(-26f, 93.4f), new Vector2(-29f, 91.2f),
            new Vector2(-32f, 90.5f), new Vector2(-34.8f, 90.5f), new Vector2(-39.4f, 90.5f)
        };
        // Dwa ścięcia Chaikina. Proste odcinki na krańcach zostają prostopadłe do obu styków.
        for (int k = 0; k < 2; ++k)
        {
            var q = new List<Vector2> { p[0] };
            for (int i = 1; i + 1 < p.Count; i++)
            {
                q.Add(p[i] + (p[i - 1] - p[i]) * .25f);
                q.Add(p[i] + (p[i + 1] - p[i]) * .25f);
            }
            q.Add(p[p.Count - 1]);
            p = q;
        }
        Vector3 lewa = default, prawa = default;
        for (int i = 0; i < p.Count; ++i)
        {
            var a = i == 0 ? Vector2.left : (p[i] - p[i - 1]).normalized;
            var b = i + 1 == p.Count ? Vector2.left : (p[i + 1] - p[i]).normalized;
            var d = (a + b).normalized;
            // Korekta dwusiecznej utrzymuje odległość 2,60 także na załamaniach.
            var bok = new Vector3(-d.y, 0f, d.x) * (pol / (a.x * d.x + a.y * d.y));
            var c = new Vector3(p[i].x, y, p[i].y);
            Vector3 l = c + bok, r = c - bok;
            if (i > 0)
            {
                Quad(Pavers, lewa, prawa, r, l, Vector3.up);
                Vector3 min = Vector3.Min(Vector3.Min(lewa, prawa), Vector3.Min(l, r));
                Vector3 max = Vector3.Max(Vector3.Max(lewa, prawa), Vector3.Max(l, r));
                Hard(min.x, max.x, min.z, max.z);
                Paved(min.x, max.x, min.z, max.z);
            }
            lewa = l;
            prawa = r;
        }
    }

    // Wszystkie ławki stoją na kostce. Wysokość górnej powierzchni desek to .47 + .035/2.
    // SeatsOnTheirSurfaces w scenie eksploracji przelicza surfaceY po przesunięciu wzgórza.
    static void WawerLawka(Vector3 at, float yaw)
    {
        Bench(at, yaw);
        var q = Quaternion.Euler(0f, yaw, 0f);
        var g = new GameObject("Siedzisko: ŁAWKA WAWERÓW");
        g.transform.SetParent(Group(group), false);
        g.transform.position = at + Vector3.up * .4875f + q * Vector3.forward * .10f;
        g.transform.rotation = q;
        var seat = g.AddComponent<BraxSeat>();
        seat.surfaceY = g.transform.position.y;
        seat.label = "ŁAWKA WAWERÓW";
    }

    static void WawerParkPrzyDomu()
    {
        group = "Dom Wawerów / park i miejsca odpoczynku";
        foreach (var (tx, tz, th) in new[]
        {
            (-31.6f, 96.5f, 8.2f), (-27.4f, 100.2f, 7.4f), (-24.7f, 87.9f, 8.6f),
            (-20.6f, 92.7f, 6.7f), (-20.4f, 104f, 8.8f), (-17f, 91.4f, 6.2f)
        })
            Guard("drzewo przy alejce", () =>
            {
                var at = new Vector3(tx, -.02f, tz);
                if (Tree(at, th, tx * 11f + tz)) HardRound(at, 0f, .36f);
            });
        foreach (var (x, z, w) in new[]
        {
            (-34.9f, 96.4f, 1.3f), (-34f, 97.5f, 1.6f), (-27.5f, 87.6f, 1.45f),
            (-22.4f, 91.4f, 1.25f), (-22.8f, 103.5f, 1.5f), (-20.5f, 102.3f, 1.2f),
            (-16.8f, 93f, 1.1f), (-15.4f, 92f, 1.35f)
        })
            Guard("krzew w parku", () =>
            {
                var at = new Vector3(x, -.02f, z);
                Bush(at, w, x * 19f + z * 3f);
                HardRound(at, 0f, w * .5f);
            });
        foreach (var (x, z) in new[] { (-16.6f, 101.45f), (-33.7f, 92.85f), (21.6f, 106.2f) })
        {
            // Zatoki są nieco niżej od krawędzi alejek, aby kostka nie migotała na styku.
            Top(Herring, x - 1.4f, x + 1.4f, z - (x > 0f ? 1.95f : 1.4f), z + .65f, .028f);
            Guard("ławka przy alejce", () => WawerLawka(new Vector3(x, .028f, z), 180f));
        }
        foreach (var (x, z) in new[]
        {
            (-14f, 96.7f), (-22.4f, 99.95f), (-28.2f, 94.85f), (-36.2f, 88.2f),
            (-44.4f, 78.35f), (17.8f, 102f), (30.5f, 111f), (21.2f, 120.8f)
        })
            Guard("latarnia przy ścieżce", () => ParkLamp(new Vector3(x, -.02f, z), 0f));
    }
}
