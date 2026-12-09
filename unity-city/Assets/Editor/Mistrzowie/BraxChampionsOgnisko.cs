using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>THE BEACH FIRE (owner 9.12.2026 15:4x, of his list for the beach's west end: "Ognisko z kłodami" - the card he picked
/// said "Krąg z kamieni, kłody do siedzenia, ogień wieczorem"; no volleyball, no lamps). On the sand at the beach's west end,
/// 35 m before the first loungers, 28 m from the promenade and 37 m from the water, the way a fire is laid on a Baltic beach:
///  - a ring of fifteen stones (0.2-0.3 m, half sunk in the sand) round a bed of ash, scanned rock's texture (Poly Haven Rock
///    Boulder Dry) on stones shaped here, each its own (no two alike, smooth);
///  - a teepee of split pine in it, charred, and the coals under it;
///  - four pine logs (0.34-0.42 m thick, 2.0-2.4 m long, Poly Haven Pine Bark) on the sand round it, 2.35 m from its middle,
///    each a seat for two facing the fire (BraxSeat) with its collider;
///  - BY NIGHT (BraxChampionsLatarnie, as the city's lamps): the fire burns - flames on three crossed planes (Braxhorn/Ognisko:
///    a rising, flickering flame worked out in the shader, added light, no texture), the coals glowing and a warm light
///    (11 m) that flickers (BraxChampionsOgniskoMigotanie). By day a cold fire place: the charred wood and the ash.
/// Plan units (nominal metres) as the rest of the beach; one mesh per material.</summary>
public static class BraxChampionsOgnisko
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Meshes/Harbour";
    const string MatFolder = "Assets/PlayableGenerated/Mistrzowie/Materials";
    public const float X = 84f, Z = -189f;                                   // the fire's middle (plan units)
    public const float Krag = .78f, KlodyOd = 2.35f, OgienW = 1.05f, OgienH = 1.25f;
    public const int Kamieni = 15, Klod = 4;
    public const float SwiatloZasieg = 11f, SwiatloMoc = 2.2f;              // world metres, as the city's lamps
    public static readonly Color SwiatloBarwa = new Color(1f, .58f, .25f);   // a wood fire, ~1900 K
    public const string ShaderOgnia = "Braxhorn/Ognisko";
    public static int Kamienie, Klody, Siedzen, Plomieni;

    static Material kamien, kora, wegiel, popiol, zarDzien, zarNoc;

    static void Materialy()
    {
        kamien = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_kamien", "rock_boulder_dry", .9f, new Color(.74f, .72f, .7f));
        kora = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_kloda", "pine_bark", 1.2f, Color.white);
        // charred wood: the same bark burnt black; the coals the same by day, glowing at night
        wegiel = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_wegiel", "pine_bark", .5f, new Color(.27f, .24f, .22f));
        zarDzien = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_zar", "pine_bark", .4f, new Color(.13f, .11f, .1f));
        zarNoc = BraxChampionsHarbour.Surface("plaza_ognisko_zar_noc", new Color(.22f, .05f, .02f), .7f, 0f, new Color(2.6f, .8f, .16f));
        popiol = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_popiol", "concrete_floor_02", .6f, new Color(.5f, .49f, .47f));
    }

    static float Y(float x, float z) => BraxChampionsBeachFurnishings.SandY(x, z);

    public static void Zbuduj(Transform rodzic)
    {
        Materialy();
        Kamienie = Klody = Siedzen = Plomieni = 0;
        var root = new GameObject("PLAŻA | ognisko z kłodami (zachodni koniec plaży)").transform; root.SetParent(rodzic, false);
        var kolizje = new GameObject("kolizje i siedzenie").transform; kolizje.SetParent(root, false);
        var m = new BraxChampionsMeshBatch();
        var zar = new BraxChampionsMeshBatch();
        var rnd = new System.Random(20261209);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        float y0 = Y(X, Z);
        var srodek = new Vector3(X, y0, Z);

        // the bed of ash, a little into the sand
        m.Cylinder(popiol, srodek - Vector3.up * .015f, .46f, .025f, 24, Quaternion.identity, true, false, .4f);   // its edge sloping into the sand
        // the ring of stones
        for (int k = 0; k < Kamieni; k++)
        {
            float a = (k + R(-.18f, .18f)) * Mathf.PI * 2f / Kamieni, r = Krag + R(-.04f, .05f), s = R(.09f, .16f);
            float x = X + Mathf.Cos(a) * r, z = Z + Mathf.Sin(a) * r;
            Kamien(m, kamien, new Vector3(x, Y(x, z) + s * .2f, z), new Vector3(s * R(1.05f, 1.4f), s * R(.65f, 1f), s * R(.8f, 1.05f)), a * Mathf.Rad2Deg + R(-25f, 25f), k);
            Kamienie++;
        }
        // the coals under the wood (glow at night)
        for (int k = 0; k < 11; k++)
        {
            float a = R(0f, Mathf.PI * 2f), r = R(0f, .3f), s = R(.035f, .06f);
            float x = X + Mathf.Cos(a) * r, z = Z + Mathf.Sin(a) * r;
            Kamien(zar, zarDzien, new Vector3(x, y0 + .03f, z), new Vector3(s * 1.4f, s * .7f, s), R(0f, 360f), 100 + k);
        }
        // the teepee of split pine, charred
        for (int k = 0; k < 9; k++)
        {
            float a = (k + R(-.25f, .25f)) * Mathf.PI * 2f / 9f, ro = R(.28f, .36f);
            var stopa = srodek + new Vector3(Mathf.Cos(a) * ro, .015f, Mathf.Sin(a) * ro);
            var szczyt = srodek + new Vector3(Mathf.Cos(a + R(-.4f, .4f)) * .06f, .52f + R(-.08f, .06f), Mathf.Sin(a + R(-.4f, .4f)) * .06f);
            m.Tube(wegiel, stopa, szczyt, R(.022f, .034f), 6);
        }
        for (int k = 0; k < 3; k++)                                                      // half-burnt pieces fallen in the ash
        {
            float a = R(0f, Mathf.PI * 2f), d = R(.08f, .3f), b = a + R(-1.2f, 1.2f);
            var p0 = srodek + new Vector3(Mathf.Cos(a) * d, .03f, Mathf.Sin(a) * d);
            m.Tube(wegiel, p0, p0 + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * R(.2f, .32f), R(.02f, .03f), 6);
        }
        // the four logs round it, each a seat for two facing the fire
        for (int k = 0; k < Klod; k++)
        {
            float a = (45f + 90f * k + R(-9f, 9f)) * Mathf.Deg2Rad, r = R(.17f, .21f), L = R(2f, 2.4f);
            var os = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));                      // along the circle (tangent)
            float cx = X + Mathf.Cos(a) * KlodyOd, cz = Z + Mathf.Sin(a) * KlodyOd;
            float cy = Mathf.Min(Y(cx - os.x * L * .4f, cz - os.z * L * .4f), Y(cx + os.x * L * .4f, cz + os.z * L * .4f)) + r * .82f;
            var c = new Vector3(cx, cy, cz);
            m.Cylinder(kora, c - os * L * .5f, r, L, 16, Quaternion.FromToRotation(Vector3.up, os), true, true, r * .95f);
            float yaw = -Mathf.Atan2(os.z, os.x) * Mathf.Rad2Deg;
            BraxChampionsMeshBatch.Collider(kolizje, "kłoda przy ognisku " + k, c, new Vector3(L, 2f * r, 2f * r), yaw);
            foreach (float u in new[] { -.5f, .5f })
            {
                var p = c + os * u + Vector3.up * r;
                var doOgnia = new Vector3(X - p.x, 0f, Z - p.z).normalized;
                var g = new GameObject("Siedzisko kłoda przy ognisku " + k + (u < 0 ? "a" : "b")); g.transform.SetParent(kolizje, false);
                g.transform.localPosition = p * K; g.transform.localRotation = Quaternion.LookRotation(doOgnia, Vector3.up);
                var s = g.AddComponent<BraxSeat>(); s.label = "KŁODA"; s.surfaceY = p.y * K;
                Siedzen++;
            }
            Klody++;
        }
        m.Build(root, "ognisko: kamienie, popiół, drewno, kłody", Folder, true);
        var zarT = zar.Build(root, "ognisko: żar", Folder, false);

        // BY NIGHT: the flames, the light, the glowing coals (BraxChampionsLatarnie switches them as the city's lamps)
        BraxChampionsLatarnieBudowa.Materialy();
        var nocne = new List<GameObject>();
        var shader = Shader.Find(ShaderOgnia);
        if (!shader) BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO: brak shadera " + ShaderOgnia + " - ognisko bez płomieni (żar i światło zostają)");
        else
        {
            var plomien = new Material(shader) { name = "plaża ognisko płomień" };
            plomien.SetFloat("_Moc", 1.6f);
            BraxChampionsMeshBatch.Folder(MatFolder);
            string sciezka = MatFolder + "/plaza_ognisko_plomien.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(sciezka)) AssetDatabase.DeleteAsset(sciezka);
            AssetDatabase.CreateAsset(plomien, sciezka);
            var pb = new BraxChampionsMeshBatch();
            var podstawa = srodek + Vector3.up * .04f;
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (OgienW * .5f); var h = Vector3.up * OgienH;
                pb.QuadUV(plomien, podstawa - d, podstawa - d + h, podstawa + d + h, podstawa + d, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                Plomieni++;
            }
            var pt = pb.Build(root, "ognisko: płomienie (nocą)", Folder, false);
            pt.gameObject.SetActive(false); nocne.Add(pt.gameObject);
        }
        var swiatlo = BraxChampionsLatarnieBudowa.Swiatlo(root, srodek + Vector3.up * .9f, SwiatloZasieg, SwiatloMoc, "ognisko: światło ognia (nocą)");
        var l = swiatlo.GetComponent<Light>(); l.color = SwiatloBarwa;
        var mig = swiatlo.AddComponent<BraxChampionsOgniskoMigotanie>(); mig.moc = SwiatloMoc; mig.zasieg = SwiatloZasieg;
        nocne.Add(swiatlo);
        var grupa = BraxChampionsLatarnieBudowa.Grupa(root.gameObject, nocne, false);
        if (grupa) { grupa.dzien = zarDzien; grupa.noc = zarNoc; grupa.klosze = zarT.GetComponentsInChildren<Renderer>(true); }
        Debug.Log("MISTRZOWIE_PLAZA_OGNISKO x=" + X + " z=" + Z + " stones=" + Kamienie + " logs=" + Klody + " seats=" + Siedzen + " flames=" + Plomieni +
                  " light=" + SwiatloZasieg + "m (night, flickering) (owner 9.12 \"Ognisko z kłodami\")");
    }

    /// <summary>A stone of its own: an icosphere (two divisions) bent by noise, squashed (size: its half-extents), turned;
    /// smooth normals, the rock's texture laid along each corner's main axis (metres).</summary>
    static void Kamien(BraxChampionsMeshBatch b, Material mat, Vector3 c, Vector3 rozmiar, float obrot, int ziarno)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        Ikosfera(v, t, 2);
        var q = Quaternion.Euler(0f, obrot, 0f);
        float o1 = ziarno * 1.73f, o2 = ziarno * 3.11f;
        for (int i = 0; i < v.Count; i++)
        {
            var p = v[i];
            float d = 1f + .42f * (Szum3(p * 1.7f + new Vector3(o1, 0f, o2)) - .5f) + .16f * (Mathf.Abs(Szum3(p * 3.9f + new Vector3(o2, o1, 0f)) - .5f) * 2f - .5f);
            p *= d; if (p.y < -.35f) p.y = -.35f - (p.y + .35f) * .3f;                       // its underside flatter (it lies)
            v[i] = c + q * Vector3.Scale(p, rozmiar);
        }
        var n = new Vector3[v.Count];
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            var f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            n[t[i]] += f; n[t[i + 1]] += f; n[t[i + 2]] += f;
        }
        var uv = new Vector2[v.Count];
        for (int i = 0; i < v.Count; i++)
        {
            n[i] = n[i].normalized; var p = v[i]; var a = n[i];
            uv[i] = Mathf.Abs(a.y) >= Mathf.Abs(a.x) && Mathf.Abs(a.y) >= Mathf.Abs(a.z) ? new Vector2(p.x, p.z) : Mathf.Abs(a.x) >= Mathf.Abs(a.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        }
        b.Siatka(mat, v, n, uv, t);
    }

    static void Ikosfera(List<Vector3> v, List<int> t, int podzial)
    {
        float f = (1f + Mathf.Sqrt(5f)) * .5f;
        foreach (var p in new[] { new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0), new Vector3(0, -1, f), new Vector3(0, 1, f),
                                  new Vector3(0, -1, -f), new Vector3(0, 1, -f), new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1) })
            v.Add(p.normalized);
        t.AddRange(new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                           3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 });
        for (int s = 0; s < podzial; s++)
        {
            var srodki = new Dictionary<long, int>(); var nt = new List<int>();
            int Sr(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (srodki.TryGetValue(k, out int i)) return i;
                v.Add(((v[a] + v[b]) * .5f).normalized); srodki[k] = v.Count - 1; return v.Count - 1;
            }
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2], ab = Sr(a, b), bc = Sr(b, c), ca = Sr(c, a);
                nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            t.Clear(); t.AddRange(nt);
        }
        // Unity's winding: each face clockwise seen from outside
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            var nf = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            if (Vector3.Dot(nf, v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) < 0f) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        }
    }

    static float H(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f; } }
    static float Szum3(Vector3 p)
    {
        int x0 = Mathf.FloorToInt(p.x), y0 = Mathf.FloorToInt(p.y), z0 = Mathf.FloorToInt(p.z);
        float fx = p.x - x0, fy = p.y - y0, fz = p.z - z0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float L(float a, float b, float u) => a + (b - a) * u;
        float a0 = L(H(x0, y0, z0), H(x0 + 1, y0, z0), fx), a1 = L(H(x0, y0 + 1, z0), H(x0 + 1, y0 + 1, z0), fx);
        float b0 = L(H(x0, y0, z0 + 1), H(x0 + 1, y0, z0 + 1), fx), b1 = L(H(x0, y0 + 1, z0 + 1), H(x0 + 1, y0 + 1, z0 + 1), fx);
        return L(L(a0, a1, fy), L(b0, b1, fy), fz);
    }
}
