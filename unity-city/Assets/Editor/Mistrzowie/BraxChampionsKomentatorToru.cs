using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW - the quad track's speakers and its commentator (10.12.2026 owner 04:53: "Tak samo możesz jakieś głośniki dać
// też na kładach, żeby jakiś komentator był, czy coś"; 05:07 the voice: "daj tą 2"). His BRAXHORN AUDIO speakers (the pack
// braxhorn-sklep-glosniki-01, as PULS's) round the start / finish:
//   - two PULSE 1200 hung under the grandstand's roof over its front, tilted 15 degrees to the track;
//   - two PULSE 1200 x 0.9 hung under the START / META gantry's beam (4.4 m clear over the track), one facing each way;
//   - a THUNDER XL x 0.8 on each of the paddock's three light masts at 5.2 m, facing the nearest part of the track;
// each a 3D sound source of the commentator (BraxKomentatorToru: his lines, unity-tools/mistrzowie/komentator/komentator_01.py
// -> Assets/Source/Mistrzowie/Audio/Komentator, a speech synthesiser's Polish voice made a track's PA). Without the speakers'
// pack the commentator still speaks from small black horns on the same places. Not run in Unity when written.
public static class BraxChampionsKomentatorToru
{
    public const string KlipyDir = "Assets/Source/Mistrzowie/Audio/Komentator/";
    const string Paczka = "glosniki_01", Out = "Assets/PlayableGenerated/Mistrzowie";
    static float K => BraxClaudeOsiedle.K;
    public static int Glosnikow, Zrodel, Klipow, Zdarzen;
    [Serializable] class ProfilG { public float szerokosc, wysokosc, glebokosc, przod; public float[] min, max; }

    /// <summary>y: the paddock's level; gx0, gx1, gz: the grandstand (its roof 6.2 m over y, its front edge gz - 1.6); my, mz,
    /// half, metaX: the gantry over the finish line (its beam's bottom 5.6 m over my, the track's half width + shoulder).
    /// All nominal metres.</summary>
    public static GameObject Zbuduj(Transform g, BraxChampionsTorCzas czas, float y, float gx0, float gx1, float gz, float my, float mz, float half, float metaX)
    {
        Glosnikow = Zrodel = Klipow = Zdarzen = 0;
        Directory.CreateDirectory(Out + "/Materials"); Directory.CreateDirectory(Out + "/Meshes/Harbour");
        var root = new GameObject("TOR KŁADÓW | głośniki i komentator").transform; root.SetParent(g, false);
        var czarny = BraxChampionsHarbour.Surface("tor_glosnik_wieszak_czarny", new Color(.03f, .03f, .035f), .45f, .4f);
        var m = new BraxChampionsMeshBatch();
        var zrodla = new List<AudioSource>();
        // ---- the grandstand's roof: between its first and second and its last two rafters, 0.9 m in from the front edge
        float ry = y + 6.2f, rz0 = gz - 1.6f;
        float Kol(int k) => Mathf.Lerp(gx0 + .4f, gx1 - .4f, k / 5f);
        foreach (float x in new[] { (Kol(0) + Kol(1)) * .5f, (Kol(4) + Kol(5)) * .5f })
        {
            var gora = new Vector3(x, ry - .32f, rz0 + .9f);
            var t = Glosnik(root, "pulse_1200", 1f, gora, Quaternion.Euler(15f, 180f, 0f), true, "pod dachem trybuny", out float h);
            m.Tube(czarny, gora, new Vector3(gora.x, ry - .04f, gora.z), .03f, 8);
            m.BoxMinMax(czarny, gora.x - .09f, gora.x + .09f, ry - .06f, ry - .04f, gora.z - .09f, gora.z + .09f);
            zrodla.Add(Zrodlo(t, h));
        }
        // ---- the gantry's beam: two hung, one facing each way along the straight
        float yb = my + 5.6f;
        foreach (float s in new[] { -1f, 1f })
        {
            var gora = new Vector3(metaX, yb - .02f, mz + s * half * .55f);
            var t = Glosnik(root, "pulse_1200", .9f, gora, Quaternion.Euler(12f, s < 0f ? 90f : -90f, 0f), true, "pod bramą START / META", out float h);
            m.BoxMinMax(czarny, gora.x - .12f, gora.x + .12f, yb - .04f, yb, gora.z - .2f, gora.z + .2f);
            zrodla.Add(Zrodlo(t, h));
        }
        // ---- the paddock's light masts (BraxChampionsTorKladow.Paddock): at 5.2 m, facing the nearest part of the track
        var o = BraxChampionsTorKladow.Linia();
        foreach (var (lx, lz) in new[] { (-157f, 952f), (-157f, 1005f), (-33f, 1005f) })
        {
            var kier = new Vector3(0f, 0f, -1f);
            if (BraxChampionsTorKladow.Najblizszy(lx, lz, 200f, out int idx, out _)) { kier = new Vector3(o.x[idx] - lx, 0f, o.z[idx] - lz); if (kier.sqrMagnitude < 1f) kier = Vector3.back; }
            kier.Normalize();
            var q = Quaternion.LookRotation(kier, Vector3.up);
            var maszt = new Vector3(lx, y + 5.2f, lz);
            var p = Profil("thunder_xl"); float tyl = p != null ? (p.przod - p.min[2]) * .8f : .5f;
            // its front's middle .14 + its depth out from the mast (the mast's radius .14), a bracket to the mast
            var przod = maszt + kier * (.16f + tyl);
            var t = Glosnik(root, "thunder_xl", .8f, przod, q, false, "na maszcie oświetlenia", out float h, true);
            m.BoxMinMax(czarny, Mathf.Min(lx, lx + kier.x * .2f) - .05f, Mathf.Max(lx, lx + kier.x * .2f) + .05f, maszt.y - .05f, maszt.y + .05f,
                        Mathf.Min(lz, lz + kier.z * .2f) - .05f, Mathf.Max(lz, lz + kier.z * .2f) + .05f);
            zrodla.Add(Zrodlo(t, h));
        }
        m.Build(root, "TOR KŁADÓW | wieszaki głośników", Out + "/Meshes/Harbour");
        // ---- the commentator
        var kom = new GameObject("TOR KŁADÓW | komentator (" + zrodla.Count + " głośników)").AddComponent<BraxKomentatorToru>();
        kom.transform.SetParent(root, false); kom.transform.position = new Vector3(metaX, my + 3f, mz) * K;
        kom.czas = czas; kom.glosniki = zrodla.ToArray(); kom.srodek = new Vector3(metaX, my, mz) * K; kom.zasieg = 450f * K;
        var zd = new List<string>(); var od = new List<int>(); var ile = new List<int>(); var klipy = new List<AudioClip>();
        if (Directory.Exists(KlipyDir))
            foreach (var grupa in Directory.GetFiles(KlipyDir, "*.ogg").Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal)
                                     .GroupBy(f => { var n = Path.GetFileNameWithoutExtension(f); return n.Substring(0, n.LastIndexOf('_')); }))
            {
                var lista = grupa.Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f)).Where(c => c).ToList();
                if (lista.Count == 0) continue;
                zd.Add(grupa.Key); od.Add(klipy.Count); ile.Add(lista.Count); klipy.AddRange(lista);
            }
        kom.zdarzenia = zd.ToArray(); kom.od = od.ToArray(); kom.ile = ile.ToArray(); kom.klipy = klipy.ToArray();
        Klipow = klipy.Count; Zdarzen = zd.Count; Zrodel = zrodla.Count;
        if (Klipow == 0) BraxBuildQuality.Warn("DO POPRAWKI TOR_KOMENTATOR: brak nagrań w " + KlipyDir + " - komentator milczy");
        Debug.Log("MISTRZOWIE_TOR_KOMENTATOR glosnikow=" + Glosnikow + " zrodel=" + Zrodel + " zdarzen=" + Zdarzen + " klipow=" + Klipow);
        return kom.gameObject;
    }

    static ProfilG Profil(string m)
    {
        string json = BraxMiastoAssety.Baza + Paczka + "/" + m + ".json";
        if (!File.Exists(json)) return null;
        var p = JsonUtility.FromJson<ProfilG>(File.ReadAllText(json));
        return p != null && p.min != null && p.min.Length == 3 && p.max != null && p.max.Length == 3 && p.wysokosc > .3f ? p : null;
    }

    /// <summary>His speaker m x s turned by q: hung by its top's middle at `punkt` (wisi), or its front's middle there; h: its
    /// height (world). Without his pack a small black horn stands in its place.</summary>
    static Transform Glosnik(Transform root, string m, float s, Vector3 punkt, Quaternion q, bool wisi, string opis, out float h, bool przodem = false)
    {
        var src = BraxMiastoAssety.Model(Paczka, m); var p = Profil(m);
        Transform t;
        if (src && p != null)
        {
            var g = UnityEngine.Object.Instantiate(src);
            g.name = "TOR KŁADÓW | głośnik " + opis + " (" + m + ", głośnik właściciela)";
            t = g.transform; t.SetParent(root, false); t.localScale = Vector3.one * s * K; t.rotation = q;
            float zs = (p.min[2] + p.max[2]) * .5f;
            var kotwica = wisi ? new Vector3(0f, p.wysokosc, zs) : new Vector3(0f, p.wysokosc * .5f, przodem ? p.przod : zs);
            t.position = punkt * K - q * (kotwica * s * K);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var l1 = BraxMiastoAssety.Model(Paczka, m + "_lod1");
            if (l1)
            {
                var d = UnityEngine.Object.Instantiate(l1, t, false); d.name = m + " LOD1";
                foreach (var r in d.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; }
                var lod0 = g.GetComponentsInChildren<Renderer>(true).Where(r => !r.transform.IsChildOf(d.transform)).ToArray();
                var grupa = g.AddComponent<LODGroup>(); grupa.SetLODs(new[] { new LOD(.15f, lod0), new LOD(.006f, d.GetComponentsInChildren<Renderer>(true)) }); grupa.RecalculateBounds();
            }
            h = p.wysokosc * s * K;
        }
        else
        {
            // a horn: a black box 0.4 x 0.3 x 0.35 m and a flared mouth, hung or held the same way
            var hb = new BraxChampionsMeshBatch(); var czarny = BraxChampionsHarbour.Surface("tor_glosnik_tuba_czarna", new Color(.04f, .04f, .045f), .5f, .2f);
            hb.Box(czarny, new Vector3(0f, -.15f, -.17f), new Vector3(.4f, .3f, .35f));
            hb.Cylinder(czarny, new Vector3(0f, -.15f, 0f), .12f, .18f, 14, Quaternion.Euler(90f, 0f, 0f), false, false, .2f);
            var go = new GameObject("TOR KŁADÓW | tuba " + opis + " (bez paczki głośników)").transform; go.SetParent(root, false);
            go.position = punkt * K; go.rotation = q;
            hb.Build(go, "tuba", Out + "/Meshes/Harbour");
            t = go; h = .3f * K;
            BraxBuildQuality.Warn("DO POPRAWKI TOR_GLOSNIK: brak głośnika właściciela " + m + " (paczka braxhorn-sklep-glosniki-01) - tuba");
        }
        Glosnikow++;
        return t;
    }

    // the commentator's 3D source at a speaker's middle: heard round it (full to 8 m, gone at 110 m)
    static AudioSource Zrodlo(Transform t, float h)
    {
        var o = new GameObject("komentator (źródło dźwięku)"); o.transform.SetParent(t.parent, false);
        o.transform.position = BraxRegion.Bounds(t.gameObject).center;
        var a = o.AddComponent<AudioSource>();
        a.playOnAwake = false; a.loop = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = 8f * K; a.maxDistance = 110f * K; a.dopplerLevel = 0f; a.spread = 60f; a.volume = 1f; a.priority = 60;
        return a;
    }
}
