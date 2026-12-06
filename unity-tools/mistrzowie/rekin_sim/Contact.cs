using System;
using UnityEngine;

// Compares the game's swept mouth/torso solver against an independent scalar
// reference, including simultaneous motion, zero relative velocity and grazing.
static class Contact
{
    static void Check(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius)
    {
        Vector3 s = a - c;
        Vector3 delta = (b - a) - (d - c);
        double dx = delta.x, dy = delta.y, dz = delta.z;
        double denominator = dx * dx + dy * dy + dz * dz;
        double t = denominator == 0 ? 0 : Math.Clamp(-(s.x * dx + s.y * dy + s.z * dz) / denominator, 0, 1);
        double x = s.x + t * dx, y = s.y + t * dy, z = s.z + t * dz;
        bool expected = x * x + y * y + z * z <= radius * radius;
        bool result = BraxChampionsRekin.Trafia(a, b, c, d, radius, out var when);
        if (result != expected || (result && (when < 0 || when > 1)))
            throw new Exception($"contact={result}, expected={expected}, fraction={when}; mouth {a.x} to {b.x}");
        if (result && ((a + (b-a) * when) - (c + (d-c) * when)).sqrMagnitude > radius * radius + .0002f)
            throw new Exception("Reported contact fraction lies outside the swept hit.");
    }

    public static void Run()
    {
        var origin = new Vector3(0, 0, 0);
        var left = new Vector3(-5, 0, 0);
        var right = new Vector3(5, 0, 0);
        Check(origin, origin, origin, origin, .41f);
        Check(origin, origin, right, right, .41f);
        Check(left, right, right, left, .41f);
        Check(left, right, new Vector3(0, .5f, 0), new Vector3(0, .5f, 0), .5f);
        Check(left, right, new Vector3(0, .501f, 0), new Vector3(0, .501f, 0), .5f);
        Check(left, origin, origin, right, .41f);
        // Paths intersect in top view; swimmers pass the crossing at different times.
        Check(left, right, new Vector3(0, 0, 0), new Vector3(0, 0, 6), .41f);
        var random = new Random(2137);
        Vector3 Point() => new Vector3((float)(random.NextDouble()*8-4),
                                        (float)(random.NextDouble()*4-2),
                                        (float)(random.NextDouble()*8-4));
        for (int n = 0; n < 10000; ++n) Check(Point(), Point(), Point(), Point(), (float)random.NextDouble());
        Console.WriteLine("PASS swept mouth contact against 10007 independent analytical cases");
    }
}
