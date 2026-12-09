// Dump for generators that build plain Unity meshes (casino T11, arena): every MeshFilter under a root, in root-local
// nominal metres, with the material's colour, ambient and metallic / roughness / emission, in the hotel preview format.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public static class MeshDump
{
    static readonly float PalmRange = float.TryParse(Environment.GetEnvironmentVariable("PREVIEW_PALM_RANGE") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pr) ? pr : 220f;
    static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);
    // a generator may repaint a model (roof dollar): the preview then draws it in that material, not the file's own
    static string Override(GameObject g)
    {
        var m = g.GetComponent<MeshRenderer>()?.sharedMaterial; if (m == null || m.name == "gltf") return "";
        // a glTF model with its own atlas swapped (yacht hull liveries): keep the model's materials, replace the map
        if (m.textured && m.picture != null && m.picture.EndsWith(".png")) return ",\"map\":\"" + m.picture + "\"";
        return ",\"material\":{\"colour\":[" + F(m.color.r) + "," + F(m.color.g) + "," + F(m.color.b) + "],\"metallic\":" + F(m.metallic) + ",\"roughness\":" + F(m.roughness) +
            ",\"emission\":[" + F(m.emission.r) + "," + F(m.emission.g) + "," + F(m.emission.b) + "]}";
    }
    // scale: world units per nominal metre (K when the generator multiplies positions by K itself)
    // Owner 12.11 11:39 ("każde wejście, każde drzwi chcę widzieć, jak wyglądają, czy się otwierają"): every door of the
    // generated scene is listed next to the dump (<file>.doors.json: name, kind, centre, facing, how it opens) and, with
    // PREVIEW_DOORS_OPEN=1, drawn OPEN exactly the way its game component moves it - hinged leaves (BraxCityDoor) turned
    // 90 degrees by their sides, sliding leaves (BraxDrzwiAutomatyczne, BraxDrzwiPrzesuwne) moved by their travel. Read by
    // reflection, so every preview's own stand-ins work.
    static object Fld(object o, string n) => o.GetType().GetField(n)?.GetValue(o);
    public static void Doors(string file, Transform root, float scale)
    {
        bool open = Environment.GetEnvironmentVariable("PREVIEW_DOORS_OPEN") == "1";
        var list = new List<string>();
        foreach (var c in root.gameObject.All<Component>())
        {
            string kind = c.GetType().Name; Transform t = c.transform; string label = c.gameObject.name, how;
            if (kind == "BraxCityDoor")
            {
                var leaves = Fld(c, "leaves") as Transform[]; var sides = Fld(c, "sides") as float[];
                label = (Fld(c, "label") as string) ?? label; how = "skrzydła na zawiasach, otwierają się same przy podejściu (" + (leaves?.Length ?? 0) + ")";
                if (open && leaves != null) for (int i = 0; i < leaves.Length; i++) if (leaves[i] != null)
                    leaves[i].localRotation = leaves[i].localRotation * Quaternion.Euler(0, (sides != null && i < sides.Length ? sides[i] : 1f) * 90f, 0);
            }
            else if (kind == "BraxDrzwiAutomatyczne")
            {
                var l = Fld(c, "skrzydloL") as Transform; var r = Fld(c, "skrzydloP") as Transform; float d = Fld(c, "przesuw") is float f ? f : 1f;
                label = (Fld(c, "nazwa") as string) ?? label; how = "automatyczne rozsuwane, otwierają się same przy podejściu";
                if (open) { if (l != null) l.localPosition = l.localPosition + new Vector3(-d, 0, 0); if (r != null) r.localPosition = r.localPosition + new Vector3(d, 0, 0); }
            }
            else if (kind == "BraxDrzwiPrzesuwne")
            {
                var leaves = Fld(c, "skrzydla") as Transform[]; var mv = Fld(c, "przesuniecie") as Vector3[];
                label = (Fld(c, "etykieta") as string) ?? label; how = "przesuwne, otwierają się same przy podejściu";
                if (open && leaves != null && mv != null) for (int i = 0; i < leaves.Length && i < mv.Length; i++) if (leaves[i] != null) leaves[i].localPosition = leaves[i].localPosition + mv[i];
            }
            else continue;
            var pos = root.InverseTransformPoint(t.position) / scale; var fw = Quaternion.Inverse(root.rotation) * (t.rotation * Vector3.forward);
            list.Add("{\"name\":\"" + label.Replace("\"", "'") + "\",\"kind\":\"" + kind + "\",\"how\":\"" + how + "\",\"pos\":[" + V(pos) + "],\"forward\":[" + V(fw) + "]}");
        }
        File.WriteAllText(file + ".doors.json", "[" + string.Join(",\n", list) + "]", new UTF8Encoding(false));
        Console.WriteLine("DOORS " + list.Count + (open ? " (drawn OPEN)" : ""));
    }

    static readonly bool AllUv = Environment.GetEnvironmentVariable("PREVIEW_ALL_UV") == "1";
    public static void Write(string file, Transform root, float scale, Func<GameObject, bool> skip = null)
    {
        Doors(file, root, scale);
        // streamed to the file (a whole region is ~0.5 GB of text: one string of it ran the preview out of memory)
        using var sb = new StreamWriter(file, false, new UTF8Encoding(false), 1 << 20);
        sb.Write("{\"levels\":[0],\"quads\":[");
        // W-kit quads: Unity keeps the build-time world coordinates in a mesh object at the world origin under the group,
        // so they follow the group's later moves: final = group_final * group_at_build^-1 * p. The stub records p in the
        // group's frame at build time (la..ld); take that through the group's final transform into root-local metres.
        // (A hinged door leaf group sits at its hinge at build time: p itself would count the hinge twice.)
        bool Under(Transform t) { for (; t != null; t = t.parent) if (t == root) return true; return false; }
        Vector3 L(Rec.Q q, Vector3 p) => root.InverseTransformPoint(q.t.TransformPoint(p)) / scale;
        var mine = Rec.Quads.Where(q => q.t != null && Under(q.t)).ToList();
        bool first = true;
        foreach (var q in mine)
        {
            if (!first) sb.Write(','); first = false;
            sb.Write("[\"" + q.g.Replace("\"", "'") + "\",\"" + q.m + "\"," + (q.inside ? 1 : 0) + "," + string.Join(",", new[] { L(q, q.la), L(q, q.lb), L(q, q.lc), L(q, q.ld) }.Select(V)) +
                (q.hasUv ? "," + string.Join(",", new[] { q.ua, q.ub, q.uc, q.ud }.Select(u => F(u.x) + "," + F(u.y))) : "") + "]");
        }
        sb.Write("],\"meshes\":[");
        int parts = 0; var mats = new Dictionary<string, Material>(); foreach (var q in mine) mats[q.m] = Rec.Mats[q.m]; int tris = 0, objects = 0;
        foreach (var mf in root.gameObject.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mf.sharedMesh == null || mf.sharedMesh.vertices.Length == 0 || mr == null || mr.sharedMaterial == null || !mr.enabled || (skip != null && skip(mf.gameObject))) continue;
            bool active = true; for (var t = mf.transform; t != null; t = t.parent) active &= t.gameObject.activeSelf; if (!active) continue;
            var m = mr.sharedMaterial; mats[m.name] = m;
            var v = mf.sharedMesh.vertices.Select(p => root.InverseTransformPoint(mf.transform.TransformPoint(p)) / scale).ToArray();
            var tr = mf.sharedMesh.triangles; tris += tr.Length / 3; objects++;
            // (PREVIEW_ALL_UV=1: every mesh's own UVs, for tor_preview/do_blendera.py - the track's surface runs along the track)
            string uv = (m.picture != null || m.skyGlass || AllUv) && mf.sharedMesh.uv != null && mf.sharedMesh.uv.Length == v.Length ? ",[" + string.Join(",", mf.sharedMesh.uv.Select(u => F(u.x) + "," + F(u.y))) + "]" : "";
            if (parts++ > 0) sb.Write(',');
            sb.Write("[\"" + mf.gameObject.name.Replace("\"", "'").Replace("\\", "/") + "\",\"" + m.name + "\",[" + string.Join(",", v.Select(V)) + "],[" + string.Join(",", tr) + "]" + uv + "]");
        }
        sb.Write("],\"models\":[");
        // glTF models placed under the root (planters, lobby furniture): position, yaw and uniform scale
        var models = new List<string>();
        foreach (var g in GameObject.Registry.ToArray())
        {
            var pm = g.GetComponent<PreviewModel>(); if (pm == null || !Under(g.transform) || !(pm.path.EndsWith(".gltf") || (pm.path.EndsWith(".glb") && File.Exists(pm.path)))) continue;
            var pos = root.InverseTransformPoint(g.transform.position) / scale;
            var f = g.transform.rotation * Vector3.forward; float yaw = (float)(Math.Atan2(f.x, f.z) * 180 / Math.PI);
            float size = g.transform.TransformVector(Vector3.up).magnitude / scale;   // nominal metres per model metre
            var q = g.transform.rotation;   // the full rotation (gear lying on its side): geom2bin turns it into three.js space
            models.Add("{\"path\":\"" + pm.path + "\",\"pos\":[" + V(pos) + "],\"yaw\":" + F(yaw) + ",\"rot\":[" + F(q.x) + "," + F(q.y) + "," + F(q.z) + "," + F(q.w) + "],\"scale\":" + F(size) + ",\"template\":false,\"name\":\"" + g.name.Replace("\"", "'") + "\"" + Override(g) + "}");
        }
        sb.Write(string.Join(",", models) + "],\"palms\":[");
        // city palms (a model pack the preview does not have): positions only, drawn as plain stand-ins
        // [x, y, z, size]: size = the palm's own scale (1 for a city palm; the aquapark's potted indoor palms are smaller)
        // (PREVIEW_PALM_RANGE: the G1 gallery dumps world positions ~1000 m out - its mall palms need a wider window than 220)
        sb.Write(string.Join(",", Rec.PalmObjs.Select(t => (p: root.InverseTransformPoint(t.position) / scale, s: t.localScale.x)).Where(q => Math.Abs(q.p.x) < PalmRange && Math.Abs(q.p.z) < PalmRange).Select(q => "[" + V(q.p) + "," + F(q.s) + "]")));
        sb.Write("],\"colours\":{");
        sb.Write(string.Join(",", mats.Select(kv => "\"" + kv.Key + "\":[" + F(kv.Value.color.r) + "," + F(kv.Value.color.g) + "," + F(kv.Value.color.b) + "," + F(kv.Value.color.a) + "]")));
        sb.Write("},\"ambient\":{");
        sb.Write(string.Join(",", mats.Select(kv => "\"" + kv.Key + "\":[" + string.Join(",", new[] { kv.Value.sky.r, kv.Value.sky.g, kv.Value.sky.b, kv.Value.ground.r, kv.Value.ground.g, kv.Value.ground.b, kv.Value.ambient }.Concat(kv.Value.floats.TryGetValue("_SunIntensity", out var sunI) ? new[] { sunI } : kv.Value.floats.ContainsKey("_ReflectionStrength") ? new[] { 2.4f } : new float[0])
            .Concat(kv.Value.floats.TryGetValue("_ReflectionStrength", out var refl) ? new[] { refl } : new float[0]).Select(F)) + "]")));   // (2.12 the gold's own reflection strength)
        sb.Write("},\"pbr\":{");
        sb.Write(string.Join(",", mats.Select(kv => "\"" + kv.Key + "\":{\"metallic\":" + F(kv.Value.metallic) + ",\"roughness\":" + F(kv.Value.roughness) + ",\"emission\":[" +
            F(kv.Value.emission.r) + "," + F(kv.Value.emission.g) + "," + F(kv.Value.emission.b) + "]" + (kv.Value.picture != null ? ",\"picture\":\"" + kv.Value.picture + "\"" : "") +
            (kv.Value.skyGlass ? ",\"glass\":[" + F(kv.Value.glassF0.r) + "," + F(kv.Value.glassF0.g) + "," + F(kv.Value.glassF0.b) + "]" : "") + "}")));
        sb.Write("},\"lights\":[");
        var lights = new List<string>();
        foreach (var l in root.gameObject.GetComponentsInChildren<Light>(true))
        { var p = root.InverseTransformPoint(l.transform.position) / scale; var lc = l.color.r + l.color.g + l.color.b > 0f ? l.color : new Color(1f, .95f, .86f);   // the lamp's own colour (a club's lamps are violet)
          lights.Add("[" + V(p) + "," + F(l.range / scale) + "," + F(l.intensity) + ",0," + F(lc.r) + "," + F(lc.g) + "," + F(lc.b) + "]"); }
        sb.Write(string.Join(",", lights) + "]}");
        sb.Flush();
        Console.WriteLine("DUMP " + file + " quads=" + mine.Count + " objects=" + objects + " meshTris=" + tris + " models=" + models.Count + " materials=" + mats.Count + " lights=" + lights.Count);
    }
}
