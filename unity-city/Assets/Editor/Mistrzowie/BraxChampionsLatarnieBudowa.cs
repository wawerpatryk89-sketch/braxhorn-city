using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// MIASTO MISTRZÓW — LATARNIE (właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki na ulicach";
// 22:07: "Tak działające latarnie bo noc potem też zrobimy tak samo w lesie przy ścieżkach i tam gdzie ustawki").
//
// Two lamps of one family with the promenade's (graphite powder coat, flat LED luminaire, BraxChampionsPromenadeFurniture.Lamp):
//  - ULICZNA: a 9 m pole (7 plan units) on the sidewalk 0.7 from the kerb, a 2.5 m arm rising over the carriageway and a
//    1.36 m flat luminaire with its LED diffuser underneath. Positions: latarnie_ulic.py through Infrastructure.json
//    (streetLamps) - every street, both sides in turn, ~34 m apart on a side, clear of the crossings, stops and drives, plus
//    one at each plain junction corner with its arm towards the junction;
//  - PARKOWA: a 4.7 m pole (3.6 units) with a round flat head (the promenade lamp's, smaller) - the forest's paths and the
//    clearing for the ustawki.
// WORKING: every lamp has a real light (point, ForceVertex: CityStaticPBR lights it per pixel through the four vertex-light
// slots, no extra pass; no shadows) under its group's BraxChampionsLatarnie - off by day, on at night (the night cycle sets
// BraxChampionsLatarnie.Ciemnosc, or the sun light goes down), and the diffusers swap to the glowing LED (LedNoc) at the same
// time. BraxChampionsWydajnosc keeps only the lights near the camera on. Street lamps are built in 200-unit squares of the
// city (a renderer per square and material: culled square by square, never one renderer over the whole city).
public static class BraxChampionsLatarnieBudowa
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Latarnie";
    public const float Wys = 7.0f, Wysiegnik = 1.9f, Glowa = 1.05f;               // street lamp, plan units
    public const float WysParkowa = 3.6f, GlowaParkowaR = .30f;                   // park lamp, plan units
    public const float ZasiegUlica = 22f, MocUlica = 2.6f, ZasiegPark = 14f, MocPark = 1.7f;   // the lights, world metres
    public const float ZasiegPromenada = 16f, MocPromenada = 2.0f;                 // the promenade's 7 m lamps
    public const float Kwadrat = 200f;
    public static readonly Color Barwa = new Color(1f, .93f, .82f);               // warm white LED, ~3500 K
    public static Material LedDzien, LedNoc;
    public static int Uliczne, Narozne, Parkowe, Swiatla;

    public static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        // the diffuser by day: matt opal plastic, no glow (nothing shines in daylight); at night the same face glowing
        if (!LedDzien) LedDzien = BraxChampionsHarbour.Surface("latarnia_led_dzien", new Color(.80f, .81f, .80f), .34f, 0f);
        if (!LedNoc) LedNoc = BraxChampionsHarbour.Surface("latarnia_led_noc", new Color(1f, .97f, .90f), .34f, 0f, new Color(3.4f, 3.0f, 2.4f));
    }

    /// <summary>A light of a lamp: off (its object inactive) until BraxChampionsLatarnie switches it on at night. plan - the
    /// point in plan units in the parent's own space (the city's for the streets, a building's for its grounds).</summary>
    public static GameObject Swiatlo(Transform rodzic, Vector3 plan, float zasieg, float moc, string nazwa)
    {
        var o = Nowe(rodzic, zasieg, moc, nazwa); o.transform.localPosition = plan * K; return o;
    }
    /// <summary>The same with the point in world metres (the estate's lamps, already where they stand).</summary>
    public static GameObject SwiatloSwiat(Transform rodzic, Vector3 swiat, float zasieg, float moc, string nazwa)
    {
        var o = Nowe(rodzic, zasieg, moc, nazwa); o.transform.position = swiat; return o;
    }
    static GameObject Nowe(Transform rodzic, float zasieg, float moc, string nazwa)
    {
        var o = new GameObject(nazwa); o.transform.SetParent(rodzic, false);
        var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = zasieg; l.intensity = moc; l.color = Barwa;
        l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex; l.bounceIntensity = 0f;
        o.SetActive(false); Swiatla++;
        return o;
    }

    // ---------------------------------------------------------------- the estate's lamps
    /// <summary>The Poly Haven park lamps (street_lamp_01) the estate's generator put in a part moved to the city (Park Centralny,
    /// the two estates): a light under each lantern and its milky glass glowing at night (a copy of the estate's glass with
    /// emission, swapped in only on these lamps). Returns how many lamps were made to work.</summary>
    public static int ZOsiedla(Transform czesc, string tag)
    {
        if (!czesc) return 0;
        var lampy = czesc.GetComponentsInChildren<Transform>(true).Where(t => t.name == "street_lamp_01").ToList();
        if (lampy.Count == 0) return 0;
        Material dzien = null;
        foreach (var t in lampy) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials)
            if (m && m.name.Contains("klosz latarni")) dzien = m;
        Material noc = null;
        if (dzien)
        {
            noc = new Material(dzien) { name = dzien.name + " (świeci nocą)" };
            if (noc.HasProperty("_EmissionColor")) noc.SetColor("_EmissionColor", new Color(2.6f, 2.3f, 1.8f));
            noc.EnableKeyword("_EMISSION"); noc.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            BraxChampionsMeshBatch.Folder(Folder);
            string sciezka = Folder + "/klosz_osiedla_noc_" + tag + ".mat";
            AssetDatabase.DeleteAsset(sciezka); AssetDatabase.CreateAsset(noc, sciezka);
        }
        else BraxBuildQuality.Warn("DO POPRAWKI LATARNIE " + tag + ": latarnie z osiedla bez klosza „klosz latarni” - świecą same światła, klosz zostaje dzienny");
        var sw = new GameObject("latarnie z osiedla | światła (nocą)").transform; sw.SetParent(czesc, false);
        var lista = new List<GameObject>(); var klosze = new List<Renderer>();
        foreach (var t in lampy)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            lista.Add(SwiatloSwiat(sw, new Vector3(b.center.x, b.max.y - .45f, b.center.z), ZasiegPark, MocPark, "latarnia parkowa " + b.center.x.ToString("0") + "," + b.center.z.ToString("0")));
            if (dzien) klosze.AddRange(rs.Where(r => r.sharedMaterials.Contains(dzien)));
        }
        var c = Grupa(sw.gameObject, lista, false);
        if (dzien && noc) { c.dzien = dzien; c.noc = noc; c.klosze = klosze.ToArray(); }
        Debug.Log("MISTRZOWIE_LATARNIE_" + tag + " estate park lamps=" + lista.Count + " glass swapped on " + klosze.Count + " renderers (night)");
        return lista.Count;
    }

    /// <summary>The group's switch: its lights and (klosze) every renderer that shows the day diffuser.</summary>
    public static BraxChampionsLatarnie Grupa(GameObject g, List<GameObject> swiatla, bool klosze)
    {
        var c = g.GetComponent<BraxChampionsLatarnie>(); if (!c) c = g.AddComponent<BraxChampionsLatarnie>();
        c.swiatla = swiatla.ToArray();
        if (klosze)
        {
            c.dzien = LedDzien; c.noc = LedNoc;
            c.klosze = g.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterials.Contains(LedDzien)).ToArray();
        }
        return c;
    }

    // ---------------------------------------------------------------- the lamps
    /// <summary>Street lamp: foot on the sidewalk (plan), arm and luminaire towards kier (horizontal).</summary>
    public static Vector3 Uliczna(BraxChampionsMeshBatch m, Transform kolizje, float x, float z, Vector2 kier, float y = .16f)
    {
        var g = BraxChampionsHarbour.Graphite;
        var d = new Vector3(kier.x, 0f, kier.y).normalized; var q = Quaternion.LookRotation(d, Vector3.up);
        var b = new Vector3(x, y, z);
        m.Cylinder(g, b, .17f, .45f, 8, Quaternion.identity, true, false, .12f);                         // cast foot
        m.Cylinder(g, b + Vector3.up * .45f, .095f, Wys - .45f, 8, Quaternion.identity, true, false, .055f); // tapered pole
        var top = b + Vector3.up * (Wys - .12f);
        var koniec = top + d * Wysiegnik + Vector3.up * .16f;
        m.Tube(g, top, koniec, .045f, 6);                                                               // rising arm
        var glowa = koniec + d * (Glowa * .5f - .105f);
        m.Box(g, glowa, new Vector3(.34f, .11f, Glowa), q);                                             // luminaire housing
        m.Box(LedDzien, glowa - Vector3.up * .062f, new Vector3(.28f, .014f, Glowa - .17f), q);         // LED diffuser
        BraxChampionsMeshBatch.Collider(kolizje, "latarnia " + x.ToString("0") + "," + z.ToString("0"), b + Vector3.up * (Wys * .5f), new Vector3(.22f, Wys, .22f));
        Uliczne++;
        return glowa - Vector3.up * .45f;                                                               // where its light hangs
    }

    /// <summary>Park lamp (forest paths, the clearing): foot at (x, y, z), plan units.</summary>
    public static Vector3 Parkowa(BraxChampionsMeshBatch m, Transform kolizje, float x, float z, float y)
    {
        var g = BraxChampionsHarbour.Graphite;
        var b = new Vector3(x, y, z);
        m.Cylinder(g, b, .13f, .30f, 8, Quaternion.identity, true, false, .09f);
        m.Cylinder(g, b + Vector3.up * .30f, .062f, WysParkowa - .30f, 8, Quaternion.identity, true, false, .045f);
        m.Cylinder(g, b + Vector3.up * WysParkowa, GlowaParkowaR, .08f, 16, Quaternion.identity, true, true, GlowaParkowaR - .02f);
        m.Cylinder(LedDzien, b + Vector3.up * (WysParkowa - .012f), GlowaParkowaR - .05f, .012f, 16, Quaternion.identity, false, true);
        BraxChampionsMeshBatch.Collider(kolizje, "latarnia parkowa " + x.ToString("0") + "," + z.ToString("0"), b + Vector3.up * (WysParkowa * .5f), new Vector3(.16f, WysParkowa, .16f));
        Parkowe++;
        return b + Vector3.up * (WysParkowa - .3f);
    }

    // ---------------------------------------------------------------- the streets
    /// <summary>All street lamps of Infrastructure.json, a group per 200-unit square of the city.</summary>
    public static Transform Ulice(Transform parent, BraxChampionsInfrastructure.StreetLamp[] lampy)
    {
        Materialy(); BraxChampionsMeshBatch.Folder(Folder);
        Uliczne = Narozne = 0;
        var root = new GameObject("MIASTO MISTRZÓW | LATARNIE ULICZNE (owner 8.12, świecą nocą)").transform; root.SetParent(parent, false);
        foreach (var kw in lampy.GroupBy(l => (Mathf.FloorToInt(l.x / Kwadrat), Mathf.FloorToInt(l.z / Kwadrat))).OrderBy(k => k.Key))
        {
            var g = new GameObject("latarnie | kwadrat " + kw.Key.Item1 + "_" + kw.Key.Item2).transform; g.SetParent(root, false);
            var kol = new GameObject("kolizje").transform; kol.SetParent(g, false);
            var sw = new GameObject("światła (nocą)").transform; sw.SetParent(g, false);
            var m = new BraxChampionsMeshBatch(); var lista = new List<GameObject>();
            foreach (var l in kw)
            {
                var at = Uliczna(m, kol, l.x, l.z, new Vector2(l.dx, l.dz));
                if (l.kind == "naroznik") Narozne++;
                lista.Add(Swiatlo(sw, at, ZasiegUlica, MocUlica, "latarnia " + l.x.ToString("0") + "," + l.z.ToString("0")));
            }
            m.Build(g, "latarnie uliczne " + kw.Key.Item1 + "_" + kw.Key.Item2, Folder, true);
            Grupa(g.gameObject, lista, true);
        }
        Debug.Log("MISTRZOWIE_LATARNIE_ULICZNE lamps=" + Uliczne + " (corners " + Narozne + ") lights=" + root.GetComponentsInChildren<Light>(true).Length + " squares=" + root.childCount
                  + " pole " + (Wys * K).ToString("F1") + " m, light range " + ZasiegUlica + " m, on at night (BraxChampionsLatarnie)");
        return root;
    }
}
