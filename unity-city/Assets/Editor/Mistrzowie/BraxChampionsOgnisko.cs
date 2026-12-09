using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>THE BEACH FIRE (owner 9.12.2026 15:4x, of his list for the beach's west end: "Ognisko z kłodami" - the card he picked
/// said "Krąg z kamieni, kłody do siedzenia, ogień wieczorem"; no volleyball, no lamps). On the sand at the beach's west end,
/// 35 m before the first loungers, 28 m from the promenade and 37 m from the water, the way a fire is laid on a Baltic beach:
///  - a ring of fifteen real stones: Poly Haven's five scanned Namaqualand Stones (simplified, their own maps),
///    each turned and sized its own way (0.2-0.35 m), a little into the sand;
///  - 16:35 (owner: "ma być drewnem, powiedziałem"): REAL WOOD - the scans themselves, simplified for a phone as the track's
///    tyres (unity-tools/mistrzowie/ognisko/drewno_lod.py: Assets/Source/Mistrzowie/Ognisko/drewno.bytes) with their own 4K maps:
///    a teepee of Poly Haven's scanned Dry Branches in it (the three branches, twice, leaning in), the coals under it;
///  - four of Poly Haven's scanned Dead Tree Trunk (3.05 m, 0.28 m thick) on the sand round it, 2.7 m from its middle,
///    each a seat for two facing the fire (BraxSeat) with its collider;
///  - 17:26 (owner: "Zobacz, mam gifa, ogniska. Ognia się, coś z tego zrobisz?"): THE FLAMES ARE HIS OWN FIRE - his animated
///    GIF's flames (12 frames, 10 a second) keyed off his white ground into a flipbook (ognisko/ogien_wlasciciela.py, the
///    encrypted pack braxhorn-mistrzowie-ognisko-20261209 -> OgniskoWlasciciel/ogien/ogien_klatki.png), played by Braxhorn/
///    Ognisko on one quad turned to the camera, its foot on the teepee's middle, at his own scale (his stone ring = ours);
///    without the pack: no flames, reported (DO POPRAWKI), never a drawn fire in their place;
///  - the coals glowing and a warm light (11 m) that flickers (BraxChampionsOgniskoMigotanie) at night (BraxChampionsLatarnie);
///  - 17:35-17:36 (owner: "później będzie się palił tylko w nocy ... ale dla próby teraz normalnie niech się pali też w dzień"):
///    for the trial the fire burns day and night (TylkoNoca = false: the flames and the glowing coals always; the light at
///    night); TylkoNoca = true puts the flames and the coals' glow back on the night's switch.
/// Plan units (nominal metres) as the rest of the beach; one mesh per material.</summary>
public static class BraxChampionsOgnisko
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Meshes/Harbour";
    const string MatFolder = "Assets/PlayableGenerated/Mistrzowie/Materials";
    public const float X = 84f, Z = -189f;                                   // the fire's middle (plan units)
    public const float Krag = .78f, KlodyOd = 2.7f;
    // his flames' quad (ogien_wlasciciela.py: a 225 x 290 px crop at 148 px a metre - his stone ring is ours), its foot on the
    // teepee's middle; his frames: 4 x 3, 12, 10 a second
    public const float OgienW = 1.52f, OgienH = 1.96f;
    public const string Klatki = BraxChampionsOgniskoTextureImport.Folder + "ogien/ogien_klatki.png";
    public const string PaczkaOgnia = "braxhorn-mistrzowie-ognisko-20261209";
    public const bool TylkoNoca = false;                                    // 9.12 17:36: for the trial it burns by day too
    public const string Drewno = "Assets/Source/Mistrzowie/Ognisko/drewno.bytes";
    public const int Kamieni = 15, Klod = 4;
    public const float SwiatloZasieg = 11f, SwiatloMoc = 2.2f;              // world metres, as the city's lamps
    public static readonly Color SwiatloBarwa = new Color(1f, .58f, .25f);   // a wood fire, ~1900 K
    public const string ShaderOgnia = "Braxhorn/Ognisko";
    public static int Kamienie, Klody, Siedzen, Plomieni;

    static Material kamien, kora, galezie, zarDzien, zarNoc;

    static void Materialy()
    {
        kamien = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_kamien", "namaqualand_stones_01", 1f, Color.white);   // the scans' own maps, their UVs
        kora = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_kloda", "dead_tree_trunk", 1f, Color.white);          // the scan's own maps, its UVs
        galezie = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_galezie", "dry_branches_medium_01", 1f, Color.white);
        // the coals: dark by day, glowing at night
        zarDzien = BraxChampionsFoundation.SourceMaterial("plaza_ognisko_zar", "namaqualand_stones_01", 1f, new Color(.13f, .11f, .1f));   // on the small stones' scans
        zarNoc = BraxChampionsHarbour.Surface("plaza_ognisko_zar_noc", new Color(.22f, .05f, .02f), .7f, 0f, new Color(2.6f, .8f, .16f));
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

        // (no ash plate drawn: a flat disc read as a grey plate - the coals and the wood lie on the sand)
        // REAL WOOD (the scans): without the file no wood is laid - said so, never stood in for
        var drewno = Wczytaj();
        if (drewno == null) BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO: brak " + Drewno + " (unity-tools/mistrzowie/ognisko/drewno_lod.py) - ognisko bez drewna");
        else
        {
            // the ring of stones: the five scans, each turned and sized its own way, a little into the sand
            for (int k = 0; k < Kamieni; k++)
            {
                float a = (k + R(-.18f, .18f)) * Mathf.PI * 2f / Kamieni, r = Krag + R(-.04f, .05f);
                float x = X + Mathf.Cos(a) * r, z = Z + Mathf.Sin(a) * r;
                var kam = drewno["namaqualand_stones_01_" + "abcde"[k % 5]];
                float s = R(.22f, .32f) / Mathf.Max(kam.dl, .01f);
                Poloz(m, kamien, kam, new Vector3(x, Y(x, z) - kam.wys * s * .2f, z), Quaternion.Euler(0f, R(0f, 360f), 0f), s);
                Kamienie++;
            }
            // the coals under the wood (dark by day, glowing at night): the small stones' scans, small
            for (int k = 0; k < 11; k++)
            {
                float a = R(0f, Mathf.PI * 2f), r = R(0f, .3f);
                var kam = drewno["namaqualand_stones_01_" + "abcde"[k % 5]];
                float s = R(.05f, .09f) / Mathf.Max(kam.dl, .01f);
                Poloz(zar, TylkoNoca ? zarDzien : zarNoc, kam, new Vector3(X + Mathf.Cos(a) * r, y0 + .01f, Z + Mathf.Sin(a) * r), Quaternion.Euler(0f, R(0f, 360f), 0f), s);
            }
            // the teepee: the three scanned branches twice, each leaning from the ring of coals to the top, scaled to 0.65-0.72 m
            string[] g = { "dry_branches_medium_01_a", "dry_branches_medium_01_b", "dry_branches_medium_01_c" };
            for (int k = 0; k < 6; k++)
            {
                float a = (k + R(-.2f, .2f)) * Mathf.PI * 2f / 6f, ro = R(.26f, .34f);
                var stopa = srodek + new Vector3(Mathf.Cos(a) * ro, .02f, Mathf.Sin(a) * ro);
                var szczyt = srodek + new Vector3(Mathf.Cos(a + Mathf.PI) * .04f, .55f + R(-.05f, .05f), Mathf.Sin(a + Mathf.PI) * .04f);
                var kaw = drewno[g[k % 3]]; float dl = (szczyt - stopa).magnitude * 1.08f;
                var q = Quaternion.FromToRotation(Vector3.forward, (szczyt - stopa).normalized) * Quaternion.Euler(0f, 0f, R(0f, 360f));
                Poloz(m, galezie, kaw, (stopa + szczyt) * .5f - q * new Vector3(0f, kaw.wys * .5f * dl / kaw.dl, 0f), q, dl / kaw.dl);
            }
            // the four scanned trunks round it, each a seat for two facing the fire
            var kl = drewno["kloda"];
            for (int k = 0; k < Klod; k++)
            {
                float a = (45f + 90f * k + R(-7f, 7f)) * Mathf.Deg2Rad, s = R(.95f, 1.08f);
                var os = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));                      // along the circle (tangent)
                float cx = X + Mathf.Cos(a) * KlodyOd, cz = Z + Mathf.Sin(a) * KlodyOd, L = kl.dl * s, r = kl.wys * s * .5f;
                float cy = Mathf.Min(Y(cx - os.x * L * .4f, cz - os.z * L * .4f), Y(cx + os.x * L * .4f, cz + os.z * L * .4f)) - .03f;
                float yaw = -Mathf.Atan2(os.z, os.x) * Mathf.Rad2Deg;
                var q = Quaternion.Euler(0f, yaw + (R(0f, 1f) < .5f ? 0f : 180f), 0f);
                Poloz(m, kora, kl, new Vector3(cx, cy, cz), q, s);
                var c = new Vector3(cx, cy + r, cz);
                BraxChampionsMeshBatch.Collider(kolizje, "kłoda przy ognisku " + k, c, new Vector3(L, 2f * r, kl.szer * s), yaw);
                foreach (float u in new[] { -.55f, .55f })
                {
                    var p = c + os * u + Vector3.up * r;
                    var doOgnia = new Vector3(X - p.x, 0f, Z - p.z).normalized;
                    var go = new GameObject("Siedzisko kłoda przy ognisku " + k + (u < 0 ? "a" : "b")); go.transform.SetParent(kolizje, false);
                    go.transform.localPosition = p * K; go.transform.localRotation = Quaternion.LookRotation(doOgnia, Vector3.up);
                    var st = go.AddComponent<BraxSeat>(); st.label = "KŁODA"; st.surfaceY = p.y * K;
                    Siedzen++;
                }
                Klody++;
            }
        }
        m.Build(root, "ognisko: kamienie, drewno, kłody (skany Poly Haven)", Folder, true);
        var zarT = zar.Build(root, "ognisko: żar", Folder, false);

        // THE FLAMES (his fire), the light and the coals' glow: the light at night (BraxChampionsLatarnie, as the city's lamps);
        // the flames and the glow for the trial always (TylkoNoca), else at night too
        BraxChampionsLatarnieBudowa.Materialy();
        var nocne = new List<GameObject>();
        var shader = Shader.Find(ShaderOgnia);
        var klatki = AssetDatabase.LoadAssetAtPath<Texture2D>(Klatki);
        if (!shader) BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO: brak shadera " + ShaderOgnia + " - ognisko bez płomieni (żar i światło zostają)");
        else if (!klatki) BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO_OGIEN: brak klatek ognia właściciela " + Klatki + " (paczka " + PaczkaOgnia + ", install_owner_media.py) - ognisko bez płomieni (żar i światło zostają)");
        else
        {
            var plomien = new Material(shader) { name = "plaża ognisko płomień" };
            plomien.SetTexture("_Klatki", klatki);
            plomien.SetFloat("_Kolumny", 4f); plomien.SetFloat("_Wiersze", 3f); plomien.SetFloat("_Klatek", 12f); plomien.SetFloat("_Fps", 10f);
            plomien.SetFloat("_Moc", 1.15f); plomien.SetFloat("_Krycie", .92f);
            plomien.SetFloat("_Szer", OgienW * K); plomien.SetFloat("_Wys", OgienH * K);
            BraxChampionsMeshBatch.Folder(MatFolder);
            string sciezka = MatFolder + "/plaza_ognisko_plomien.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(sciezka)) AssetDatabase.DeleteAsset(sciezka);
            AssetDatabase.CreateAsset(plomien, sciezka);
            // one quad along x (the shader turns it to the camera about its foot), and a flat sliver across it in z so the
            // mesh's bounds hold the quad however it is turned (its corners at the foot's uv: the shader leaves it a line)
            var pb = new BraxChampionsMeshBatch();
            var podstawa = srodek + Vector3.up * .04f;
            var d = Vector3.right * (OgienW * .5f); var h = Vector3.up * OgienH;
            pb.QuadUV(plomien, podstawa - d, podstawa - d + h, podstawa + d + h, podstawa + d, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            var z = Vector3.forward * (OgienW * .5f); var sr = new Vector2(.5f, 0f);
            pb.Siatka(plomien, new[] { podstawa - z, podstawa + z, podstawa + z * .5f }, new[] { Vector3.up, Vector3.up, Vector3.up }, new[] { sr, sr, sr }, new[] { 0, 1, 2 });
            Plomieni++;
            var pt = pb.Build(root, "ognisko: płomienie (ogień właściciela)", Folder, false);
            if (TylkoNoca) { pt.gameObject.SetActive(false); nocne.Add(pt.gameObject); }
        }
        var swiatlo = BraxChampionsLatarnieBudowa.Swiatlo(root, srodek + Vector3.up * .9f, SwiatloZasieg, SwiatloMoc, "ognisko: światło ognia (nocą)");
        var l = swiatlo.GetComponent<Light>(); l.color = SwiatloBarwa;
        var mig = swiatlo.AddComponent<BraxChampionsOgniskoMigotanie>(); mig.moc = SwiatloMoc; mig.zasieg = SwiatloZasieg;
        nocne.Add(swiatlo);
        var grupa = BraxChampionsLatarnieBudowa.Grupa(root.gameObject, nocne, false);
        if (grupa && TylkoNoca) { grupa.dzien = zarDzien; grupa.noc = zarNoc; grupa.klosze = zarT.GetComponentsInChildren<Renderer>(true); }
        Debug.Log("MISTRZOWIE_PLAZA_OGNISKO x=" + X + " z=" + Z + " stones=" + Kamienie + " logs=" + Klody + " seats=" + Siedzen + " flames=" + Plomieni +
                  " light=" + SwiatloZasieg + "m (night, flickering) flames=" + (Plomieni > 0 ? "owner's fire" : "none") + (TylkoNoca ? " at night" : " day and night (trial)") + " (owner 9.12 \"Ognisko z kłodami\", 17:26 his fire)");
    }

    /// <summary>A scanned piece of wood (drewno.bytes): its corners, the scan's own UVs, its length (along x for the trunk, along
    /// z for a branch) and its height and width (metres, as the scan lies, on its lowest point, its box's middle at 0).</summary>
    public sealed class Kawalek { public Vector3[] v, n; public Vector2[] uv; public int[] t; public float dl, wys, szer; }
    static Dictionary<string, Kawalek> drewnoCache;
    public static Dictionary<string, Kawalek> Wczytaj()
    {
        if (drewnoCache != null) return drewnoCache;
        if (!File.Exists(Drewno)) return null;
        var d = new Dictionary<string, Kawalek>();
        using (var r = new BinaryReader(File.OpenRead(Drewno)))
        {
            if (new string(r.ReadChars(4)) != "DRW1") throw new InvalidDataException("not the fire's wood: " + Drewno);
            int ile = r.ReadInt32();
            for (int i = 0; i < ile; i++)
            {
                string nazwa = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                int nv = r.ReadInt32(), ni = r.ReadInt32();
                var k = new Kawalek { v = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], t = new int[ni] };
                Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
                for (int j = 0; j < nv; j++)
                {
                    k.v[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); k.n[j] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    k.uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); mn = Vector3.Min(mn, k.v[j]); mx = Vector3.Max(mx, k.v[j]);
                }
                for (int j = 0; j < ni; j++) k.t[j] = r.ReadUInt16();
                var e = mx - mn; k.wys = e.y;
                if (e.x >= e.z) { k.dl = e.x; k.szer = e.z; } else { k.dl = e.z; k.szer = e.x; }
                d[nazwa] = k;
            }
        }
        return drewnoCache = d;
    }

    /// <summary>A scanned piece into the batch: scaled by s, turned by q, its origin (the bottom middle) at p.</summary>
    static void Poloz(BraxChampionsMeshBatch b, Material mat, Kawalek k, Vector3 p, Quaternion q, float s)
    {
        var v = new Vector3[k.v.Length]; var n = new Vector3[k.v.Length];
        for (int i = 0; i < v.Length; i++) { v[i] = p + q * (k.v[i] * s); n[i] = q * k.n[i]; }
        b.Siatka(mat, v, n, k.uv, k.t);
    }
}
