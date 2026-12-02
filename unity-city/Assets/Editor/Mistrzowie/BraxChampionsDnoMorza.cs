using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.Rendering;
#endif

// MIASTO MISTRZÓW - THE SEA HAS A BOTTOM AND YOU CAN SWIM IN IT (owner 2.12.2026 04:05: "u Ciebie woda w morzu ... jest
// tafla, taka kurwa pasek ... A pod spodem nie ma nic? Dlaczego tak zrobiłeś, jak tak nie chciałem?").
// The cause: the sea was one thin sheet at the sea level (ChampionsMorze); its shader only PAINTS the bed and the depth on
// that sheet (the shore field's bed, BraxChampionsMorzeBrzeg.dno), so from above it looks like water over sand - but under
// the sheet there was nothing: the beach's wet sand ends 13 cm under the water, the quay walls 3.2 m under it, and a player
// walking into the sea fell through the sheet into the void (the safety net then threw him back to the beach). The same
// lesson as the pools' 16.11 ("woda w całym basenie, nie pasek"), not carried over to the sea - now it is:
//   - THE BED, a real mesh with its collider: the field's own bed (the very heights the shader paints, so what is seen from
//     above and what is under the water agree) on a ~10 m grid, 15 cm under it (under the sand where the sand lies, so the
//     beach's own mesh stays on top), over every cell of the sea; the harbour dredged to 10 m under the sea level (ships
//     berth there); never deeper than world y -18.5 (the player's safety net takes him back below -20, a dive must stop on
//     the bed first); the far sea's floor a plane at -18.6 under the whole sea to the horizon;
//   - the QUAY WALLS go down to the bed (a skirt from their bottom edge, 3.2 m under the sea, to the dredged bottom);
//   - SWIMMING in the sea: the region's water zones (BraxChampionsPoolSwimVolume: the shared buoyancy of BraxGymPlayer, the
//     NURKUJ dive and the blue veil when the camera is under the surface, BraxChampionsPodWoda) over every cell where the
//     water is deeper than 0.8 (shallower the player wades on the bed), and over the far sea;
//   - the sheet seen FROM BELOW (ChampionsMorze, VFACE): the bright window of the sky straight up, the deep water's colour
//     at a slant - no more empty sky through the sea;
//   - (04:47 "woda ma być wodą, kurwa, a nie tylko naniesiona na górę. Jak zanurkujesz, ma być woda") UNDER the sea the
//     water is all round the camera (BraxChampionsPodWoda): the scene's fog becomes the water - everything fades into its
//     colour with distance, 20-30 m of sight - the background the water's colour, the veil lighter; the sand under the
//     water (ChampionsPiasek) loses its red with depth and the caustics dance on it.
// The geometry is plain arithmetic (no Unity objects): unity-tools/mistrzowie/morze_sim builds it from the real Foundation.
public static class BraxChampionsDnoMorza
{
    public const float Pod = .15f;            // the bed's mesh under the field's bed (game units)
    public const float Najnizej = -18.5f;     // the deepest the bed goes (world y; the safety net returns the player below -20)
    public const float DalekoY = -18.6f;      // the far sea's floor (world y)
    public const float Port = 10f;            // the harbour dredged to this depth under the sea level (game units)
    public const float Brodzenie = .8f;       // shallower than this (game units) the player wades on the bed: no swimming zone
    public const float Komorka = 10f;         // a cell's side, about (game units)
    public const float NadWoda = .45f;        // a zone's top over the sea level (the swell, the player's head)
    public static int Trojkaty, Komorek, Stref, Fartuchow, Daleko;

    public struct Pudlo { public float x0, x1, y0, y1, z0, z1; }
    public sealed class Dno
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<int> t = new List<int>();
        public readonly List<Pudlo> strefy = new List<Pudlo>();
        public int komorek; public float min = float.MaxValue, max = float.MinValue;
    }

    static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    /// <summary>The bed over the field (game units): cells of about Komorka, those where woda(ix0, iz0, ix1, iz1) (the
    /// cell's texels, end exclusive) says the sea is there; korekta(x, z, y) may lower a height (the harbour). Two
    /// triangles a cell facing up, the nodes shared; the swimming zones over the runs of deep cells, merged row to row.</summary>
    public static Dno Siatka(BraxChampionsMorzeBrzeg pole, Func<int, int, int, int, bool> woda, Func<float, float, float, float> korekta)
    {
        var dno = new Dno();
        int cx = Math.Max(1, Mathf.RoundToInt(Komorka / pole.cw)), cz = Math.Max(1, Mathf.RoundToInt(Komorka / pole.ch));
        int nx = (pole.w + cx - 1) / cx, nz = (pole.h + cz - 1) / cz;
        float X(int i) => pole.x0 + Math.Min(i * cx, pole.w) * pole.cw;
        float Z(int j) => pole.z0 + Math.Min(j * cz, pole.h) * pole.ch;
        var wys = new float[(nx + 1) * (nz + 1)];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                int tx = Math.Min(i * cx, pole.w - 1), tz = Math.Min(j * cz, pole.h - 1);
                float y = pole.dno[tz * pole.w + tx] - Pod;
                if (korekta != null) y = korekta(X(i), Z(j), y);
                wys[j * (nx + 1) + i] = Mathf.Max(y, Najnizej);
            }
        var idx = new int[(nx + 1) * (nz + 1)]; for (int i = 0; i < idx.Length; i++) idx[i] = -1;
        int Wierz(int i, int j)
        {
            int q = j * (nx + 1) + i;
            if (idx[q] < 0) { idx[q] = dno.v.Count; dno.v.Add(new Vector3(X(i), wys[q], Z(j))); dno.min = Mathf.Min(dno.min, wys[q]); dno.max = Mathf.Max(dno.max, wys[q]); }
            return idx[q];
        }
        // the zones: each row's runs of deep cells; a run with the same ends as one in the row before grows that box
        var otwarte = new Dictionary<long, int>();
        for (int j = 0; j < nz; j++)
        {
            var teraz = new Dictionary<long, int>();
            int start = -1; float dol = float.MaxValue;
            for (int i = 0; i <= nx; i++)
            {
                bool jest = i < nx && woda(i * cx, j * cz, Math.Min((i + 1) * cx, pole.w), Math.Min((j + 1) * cz, pole.h));
                bool gleboko = false;
                if (jest)
                {
                    int a = Wierz(i, j), b = Wierz(i, j + 1), c = Wierz(i + 1, j + 1), d = Wierz(i + 1, j);
                    dno.t.Add(a); dno.t.Add(b); dno.t.Add(c); dno.t.Add(a); dno.t.Add(c); dno.t.Add(d);
                    dno.komorek++;
                    float hi = Mathf.Max(Mathf.Max(dno.v[a].y, dno.v[b].y), Mathf.Max(dno.v[c].y, dno.v[d].y));
                    float lo = Mathf.Min(Mathf.Min(dno.v[a].y, dno.v[b].y), Mathf.Min(dno.v[c].y, dno.v[d].y));
                    gleboko = hi + Pod < pole.sea - Brodzenie;
                    if (gleboko) dol = Mathf.Min(dol, lo);
                }
                if (gleboko && start < 0) start = i;
                if (!gleboko && start >= 0)
                {
                    long klucz = ((long)start << 32) | (uint)i;
                    var p = new Pudlo { x0 = X(start), x1 = X(i), z0 = Z(j), z1 = Z(j + 1), y0 = dol - 1f, y1 = pole.sea + NadWoda };
                    if (otwarte.TryGetValue(klucz, out int k))
                    {
                        var s = dno.strefy[k]; s.z1 = p.z1; s.y0 = Mathf.Min(s.y0, p.y0); dno.strefy[k] = s; teraz[klucz] = k;
                    }
                    else { dno.strefy.Add(p); teraz[klucz] = dno.strefy.Count - 1; }
                    start = -1; dol = float.MaxValue;
                }
            }
            otwarte = teraz;
        }
        return dno;
    }

    /// <summary>A field's cell is sea where its ground is under the water or within 2 units of the waterline (its beach's
    /// sand covers the bed there) - the island's and the seafront's fields, made from their whole ground.</summary>
    public static Func<int, int, int, int, bool> WodaPola(BraxChampionsMorzeBrzeg pole) => (ix0, iz0, ix1, iz1) =>
    {
        for (int iz = iz0; iz < iz1; iz++)
            for (int ix = ix0; ix < ix1; ix++) if (pole.d[iz * pole.w + ix] > -2f) return true;
        return false;
    };

    /// <summary>The city's field is made from the beach's sand only (its quays and streets are not in it): its sea is where
    /// the sea's own meshes (and the wet sand's shallows) lie - their triangles drawn on the field's texels.</summary>
    public static bool[] Maska(BraxChampionsMorzeBrzeg pole, IEnumerable<(float[] p, int[] t)> siatki)
    {
        var m = new bool[pole.w * pole.h];
        foreach (var (p, t) in siatki)
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                float ax = p[t[k] * 3], az = p[t[k] * 3 + 2], bx = p[t[k + 1] * 3], bz = p[t[k + 1] * 3 + 2], cxx = p[t[k + 2] * 3], czz = p[t[k + 2] * 3 + 2];
                int i0 = Math.Max(0, (int)Math.Floor((Math.Min(ax, Math.Min(bx, cxx)) - pole.x0) / pole.cw)), i1 = Math.Min(pole.w - 1, (int)Math.Floor((Math.Max(ax, Math.Max(bx, cxx)) - pole.x0) / pole.cw));
                int j0 = Math.Max(0, (int)Math.Floor((Math.Min(az, Math.Min(bz, czz)) - pole.z0) / pole.ch)), j1 = Math.Min(pole.h - 1, (int)Math.Floor((Math.Max(az, Math.Max(bz, czz)) - pole.z0) / pole.ch));
                float det = (bz - czz) * (ax - cxx) + (cxx - bx) * (az - czz); if (Math.Abs(det) < 1e-9f) continue;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        // the texel's square touched: its centre inside, or within half a texel of the triangle
                        float x = pole.x0 + (i + .5f) * pole.cw, z = pole.z0 + (j + .5f) * pole.ch;
                        float l1 = ((bz - czz) * (x - cxx) + (cxx - bx) * (z - czz)) / det, l2 = ((czz - az) * (x - cxx) + (ax - cxx) * (z - czz)) / det, l3 = 1f - l1 - l2;
                        if (l1 >= -.05f && l2 >= -.05f && l3 >= -.05f) m[j * pole.w + i] = true;
                    }
            }
        return m;
    }

    public static Func<int, int, int, int, bool> WodaMaski(BraxChampionsMorzeBrzeg pole, bool[] m) => (ix0, iz0, ix1, iz1) =>
    {
        for (int iz = iz0; iz < iz1; iz++)
            for (int ix = ix0; ix < ix1; ix++) if (m[iz * pole.w + ix]) return true;
        return false;
    };

    /// <summary>The harbour (east of the beach, from the quay walls' west end hx): its bed brought down to Port under the sea
    /// level over 40 units, so the ships' hulls and the quay walls stand in deep water as in a real port.</summary>
    public static Func<float, float, float, float> Pogleb(float hx, float sea) => (x, z, y) =>
        Mathf.Lerp(y, Mathf.Min(y, sea - Port), Smooth(hx - 10f, hx + 30f, x));

    /// <summary>A quay wall's bottom edges (both ends at its lowest height, on its upright faces - a closed box's bottom face
    /// is left out) taken down to the bed: one quad an edge, facing as the face it belongs to. Adds the skirt's vertices and
    /// triangles (game units).</summary>
    public static void Fartuch(float[] p, int[] t, Func<float, float, float> dnoPod, List<Vector3> v, List<int> tr)
    {
        float ymin = float.MaxValue; for (int i = 1; i < p.Length; i += 3) ymin = Mathf.Min(ymin, p[i]);
        Vector3 P(int i) => new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
        for (int k = 0; k + 2 < t.Length; k += 3)
        {
            Vector3 A0 = P(t[k]), B0 = P(t[k + 1]), C0 = P(t[k + 2]);
            var n = Vector3.Cross(B0 - A0, C0 - A0); float dl = (float)Math.Sqrt(n.x * n.x + n.y * n.y + n.z * n.z);
            if (dl < 1e-8f || Math.Abs(n.y) / dl > .5f) continue;                        // the wall's tops and bottoms: not a face down
            for (int e = 0; e < 3; e++)
            {
                Vector3 A = P(t[k + e]), B = P(t[k + (e + 1) % 3]);
                if (Math.Abs(A.y - ymin) > .01f || Math.Abs(B.y - ymin) > .01f) continue;
                float ya = Mathf.Min(dnoPod(A.x, A.z), ymin) - .3f, yb = Mathf.Min(dnoPod(B.x, B.z), ymin) - .3f;
                if (ya >= ymin - .01f && yb >= ymin - .01f) continue;
                int s = v.Count;
                // the face's own winding: its third corner is above the edge (a, b); mirrored below it the order turns, so
                // the skirt is (b, a, a') (b, a', b') - the same side faces out
                v.Add(A); v.Add(B); v.Add(new Vector3(B.x, yb, B.z)); v.Add(new Vector3(A.x, ya, A.z));
                tr.Add(s + 1); tr.Add(s); tr.Add(s + 3); tr.Add(s + 1); tr.Add(s + 3); tr.Add(s + 2);
            }
        }
    }

    /// <summary>The field's bed under (x, z) (game units, the mesh's own height), for the quay skirts.</summary>
    public static float DnoW(BraxChampionsMorzeBrzeg pole, float x, float z, Func<float, float, float, float> korekta)
    {
        int ix = Math.Max(0, Math.Min(pole.w - 1, (int)((x - pole.x0) / pole.cw))), iz = Math.Max(0, Math.Min(pole.h - 1, (int)((z - pole.z0) / pole.ch)));
        float y = pole.dno[iz * pole.w + ix] - Pod; if (korekta != null) y = korekta(x, z, y);
        return Mathf.Max(y, Najnizej);
    }

#if UNITY_EDITOR
    const string Out = "Assets/PlayableGenerated/Mistrzowie";

    static Mesh Zapisz(Mesh m, string plik)
    {
        string folder = Out + "/Meshes/Dno"; System.IO.Directory.CreateDirectory(folder);
        string path = folder + "/" + plik + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path); return m;
    }

    /// <summary>The bed (mesh, collider) and the swimming zones under rodzic.</summary>
    public static GameObject Postaw(Transform rodzic, string nazwa, Dno dno, float sea, Material piasek, string plik)
    {
        var g = new GameObject(nazwa); g.transform.SetParent(rodzic, false);
        if (dno.t.Count > 0 && piasek)                                                // (no sand material: no pink bed, the zones still)
        {
            var mesh = new Mesh { name = nazwa, indexFormat = dno.v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(dno.v); mesh.SetTriangles(dno.t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Zapisz(mesh, plik);
            var o = new GameObject("dno (piasek pod wodą)"); o.transform.SetParent(g.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = piasek;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            o.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.OccludeeStatic);
            Trojkaty += dno.t.Count / 3; Komorek += dno.komorek;
        }
        Strefy(g.transform, dno.strefy, sea);
        return g;
    }

    /// <summary>The swimming zones (the region's: BraxChampionsPoolSwimVolume) of the boxes, their surface at the sea level.</summary>
    public static void Strefy(Transform rodzic, List<Pudlo> pudla, float sea)
    {
        if (pudla.Count == 0) return;
        var z = new GameObject("pływanie w morzu (strefy wody)").transform; z.SetParent(rodzic, false);
        var tafla = new GameObject("lustro morza").transform; tafla.SetParent(z, false); tafla.position = new Vector3(0f, sea, 0f);
        foreach (var p in pudla)
        {
            var g = new GameObject("morze | woda " + (++Stref)); g.transform.SetParent(z, false);
            g.transform.position = new Vector3((p.x0 + p.x1) * .5f, (p.y0 + p.y1) * .5f, (p.z0 + p.z1) * .5f);
            var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(p.x1 - p.x0, p.y1 - p.y0, p.z1 - p.z0);
            var s = g.AddComponent<BraxChampionsPoolSwimVolume>(); s.waterSurface = tafla; s.basinId = "morze";
        }
    }

    /// <summary>The veil under the water (Braxhorn/ChampionsPodWodaEkran), as the aquapark's.</summary>
    public static Material Zaslona()
    {
        var sh = Shader.Find("Braxhorn/ChampionsPodWodaEkran");
        if (!sh) { BraxBuildQuality.Warn("DO POPRAWKI DNO_MORZA_ZASLONA Braxhorn/ChampionsPodWodaEkran"); return null; }
        var w = new Material(sh) { name = "Morze: zasłona pod wodą" }; w.renderQueue = 4000;
        string path = Out + "/Materials/morze_pod_woda_zaslona.mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old) { EditorUtility.CopySerialized(w, old); UnityEngine.Object.DestroyImmediate(w); return old; }
        AssetDatabase.CreateAsset(w, path); return w;
    }

    public static Material Piasek()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/sand_dry.mat");
        if (!m) BraxBuildQuality.Warn("DO POPRAWKI DNO_MORZA_PIASEK " + Out + "/Materials/sand_dry.mat");
        return m;
    }

    /// <summary>The city's sea (BraxChampionsFoundation, after its meshes): the bed over the beach's field where the sea's
    /// meshes lie, the harbour dredged, the quay walls' skirts.</summary>
    public static void Miasto(Transform root, BraxChampionsMorzeBrzeg pole, IEnumerable<BraxChampionsFoundation.MeshData> meshes, float sea, Material piasek, Material sciana)
    {
        Trojkaty = Komorek = Stref = Fartuchow = 0;
        if (pole == null) { BraxBuildQuality.Warn("DO POPRAWKI DNO_MORZA brak pola brzegu miasta"); return; }
        var wodne = new List<(float[], int[])>(); var mury = new List<BraxChampionsFoundation.MeshData>();
        float hx = float.MaxValue;
        foreach (var m in meshes)
        {
            if (m.role == "sea" || m.role == "sand_wet") wodne.Add((m.positions, m.triangles));
            if (m.role == "quay_wall") { mury.Add(m); for (int i = 0; i < m.positions.Length; i += 3) hx = Mathf.Min(hx, m.positions[i]); }
        }
        var korekta = hx < float.MaxValue ? Pogleb(hx, sea) : null;
        var dno = Siatka(pole, WodaMaski(pole, Maska(pole, wodne)), korekta);
        var g = Postaw(root, "MORZE | dno i pływanie (właściciel 2.12: pod taflą ma być woda i dno)", dno, sea, piasek, "dno_morza_miasto");
        // (04:47 "Jak zanurkujesz, ma być woda") the dive and the water round the camera under the sea: the region's
        // BraxChampionsPodWoda (NURKUJ, the veil, under the sea the fog as the water) - its own here too, so the sea has it
        // whether the aquapark is built or not (one acts: the first enabled)
        var pw = g.AddComponent<BraxChampionsPodWoda>(); pw.ekran = Zaslona();
        // the quay walls to the bed
        var v = new List<Vector3>(); var t = new List<int>();
        foreach (var m in mury) Fartuch(m.positions, m.triangles, (x, z) => DnoW(pole, x, z, korekta), v, t);
        if (t.Count > 0 && sciana)
        {
            var mesh = new Mesh { name = "nabrzeża do dna", indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Zapisz(mesh, "nabrzeza_do_dna");
            var o = new GameObject("nabrzeża: ściana do dna"); o.transform.SetParent(g.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = sciana; r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.OccludeeStatic);
            Fartuchow = t.Count / 6;
        }
        Debug.Log("MISTRZOWIE_DNO_MORZA miasto cells=" + dno.komorek + " triangles=" + dno.t.Count / 3 + " bed=" + dno.min.ToString("F1") + ".." + dno.max.ToString("F1") +
                  " harbourFrom=" + hx.ToString("F0") + " zones=" + dno.strefy.Count + " quaySkirts=" + Fartuchow + " (owner 2.12 04:05: pod taflą nie było nic)");
        if (dno.komorek == 0) BraxBuildQuality.Warn("DO POPRAWKI DNO_MORZA_PUSTE miasto: no sea cell");
    }

    /// <summary>A villa's sea (the island's, the seafront's): the bed over its field's sea, its zones.</summary>
    public static void Willa(Transform g, string nazwa, BraxChampionsMorzeBrzeg pole, float sea, string plik)
    {
        var dno = Siatka(pole, WodaPola(pole), null);
        Postaw(g, nazwa, dno, sea, Piasek(), plik);
        Debug.Log("MISTRZOWIE_DNO_MORZA " + plik + " cells=" + dno.komorek + " triangles=" + dno.t.Count / 3 + " bed=" + dno.min.ToString("F1") + ".." + dno.max.ToString("F1") + " zones=" + dno.strefy.Count);
    }

    /// <summary>The far sea (BraxChampionsHorizon): its floor at DalekoY under each of its rectangles (a quad and a thin box
    /// collider) and a swimming zone over each.</summary>
    public static void Dalekie(Transform root, List<(Vector3 a, Vector3 b, Vector3 c, Vector3 d)> q, float sea)
    {
        var piasek = Piasek(); if (q.Count == 0) return;
        var g = new GameObject("dalekie morze: dno i pływanie (2.12)").transform; g.SetParent(root, false);
        var v = new List<Vector3>(); var t = new List<int>(); var pudla = new List<Pudlo>();
        foreach (var (a, b, c, d) in q)
        {
            float x0 = Mathf.Min(a.x, c.x), x1 = Mathf.Max(a.x, c.x), z0 = Mathf.Min(a.z, c.z), z1 = Mathf.Max(a.z, c.z);
            int s = v.Count;
            v.Add(new Vector3(x0, DalekoY, z0)); v.Add(new Vector3(x0, DalekoY, z1)); v.Add(new Vector3(x1, DalekoY, z1)); v.Add(new Vector3(x1, DalekoY, z0));
            t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            var bc = g.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3((x0 + x1) * .5f, DalekoY - .5f, (z0 + z1) * .5f); bc.size = new Vector3(x1 - x0, 1f, z1 - z0);
            pudla.Add(new Pudlo { x0 = x0, x1 = x1, z0 = z0, z1 = z1, y0 = DalekoY - 1f, y1 = sea + NadWoda });
        }
        if (piasek)
        {
            var mesh = new Mesh { name = "dno dalekiego morza" }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Zapisz(mesh, "dno_dalekiego_morza");
            var o = new GameObject("dno dalekiego morza"); o.transform.SetParent(g, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = piasek; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        Strefy(g, pudla, sea);
        Daleko = q.Count;
        Debug.Log("MISTRZOWIE_DNO_MORZA dalekie pieces=" + q.Count + " floorY=" + DalekoY + " zones=" + pudla.Count);
    }
#endif
}
