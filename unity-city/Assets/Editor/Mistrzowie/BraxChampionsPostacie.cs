using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Animated pedestrians inside the casino use their own baked clips.
public static class BraxChampionsPostacie
{
    const string Paczka = "postacie_01", Out = "Assets/PlayableGenerated/Mistrzowie/Postacie";
    static float K => BraxClaudeOsiedle.K;
    static readonly string[] Chodzace = { "chodzi_czerwona_bluzka", "chodzi_niebieska_bluzka" };
    static readonly float[] Wzrost = { 1.68f, 1.66f };

    [Serializable] sealed class Meta { public Speed speed_units_per_s; }
    [Serializable] sealed class Speed { public float Walking, Running; }

    public static int Generate()
    {
        if (!BraxMiastoAssety.Jest(Paczka)) { BraxBuildQuality.Warn("MISTRZOWIE_POSTACIE brak paczki " + Paczka + " (braxhorn-sklep-postacie-01)"); return 0; }
        Directory.CreateDirectory(Out);
        Physics.SyncTransforms();
        var root = new GameObject("MIASTO MISTRZÓW | postacie (w kasynie)").transform;
        var rnd = new System.Random(1211);
        int kasyno = 0;
        // T11 V15. Clear strips in the measured hall, stopping short of the machines and the VIP walls.
        float[] salaZ = { -16.65f, -9.65f, 8.75f, 11.05f };
        float[] halfWidth = { 19f, 18f, 16f, 17f };
        for (int k = 0; k < salaZ.Length; k++)
        {
            int m = k % 2;                                                 // chodzi_czerwona_bluzka / chodzi_niebieska_bluzka
            var trasa = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float localX = Mathf.Lerp(-halfWidth[k], halfWidth[k], i / 12f);
                trasa.Add(Grunt(new Vector3(495f + localX, 0f, 465f + salaZ[k]), 3f));
            }
            if (Chodzaca(root, Chodzace[m], Wzrost[m] + (k >= 2 ? .02f : 0f), trasa.ToArray(), rnd, "kasyno")) kasyno++;
        }
        Debug.Log("MISTRZOWIE_POSTACIE kasyno=" + kasyno + " plaża=0 stojące=0 paczka=" + Paczka);
        return kasyno;
    }

    // world point (nominal x,z) on the real ground: the first collider under it, else the paving height
    // (from: the height the ray starts at - inside a building under its roof, e.g. 3 m over the casino hall's floor)
    static Vector3 Grunt(Vector3 nominal, float from = 30f)
    {
        var p = new Vector3(nominal.x, 0f, nominal.z) * K;
        if (Physics.Raycast(p + Vector3.up * from * K, Vector3.down, out var hit, (from + 10f) * K, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
        return p + Vector3.up * .16f * K;
    }

    static bool Chodzaca(Transform root, string nazwa, float wzrost, Vector3[] trasa, System.Random rnd, string gdzie)
    {
        var src = BraxMiastoAssety.Model(Paczka, nazwa); if (!src) return false;
        string glb = BraxMiastoAssety.Baza + Paczka + "/" + nazwa + ".glb";
        var o = (GameObject)UnityEngine.Object.Instantiate(src, root, false);
        o.name = "Spacerująca (" + gdzie + ") · " + nazwa;
        o.transform.position = trasa[0]; o.transform.rotation = Quaternion.identity; o.transform.localScale = Vector3.one;
        var skin = o.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
        if (!skin) { BraxBuildQuality.Warn("MISTRZOWIE_POSTACIE " + nazwa + ": brak siatki ze szkieletem"); UnityEngine.Object.DestroyImmediate(o); return false; }
        // height of the bind pose (T-pose) from the skinned vertices
        var v = skin.sharedMesh.vertices; var mtx = skin.transform.localToWorldMatrix; float y0 = float.MaxValue, y1 = float.MinValue;
        foreach (var p in v) { float y = mtx.MultiplyPoint3x4(p).y; y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
        float h0 = y1 - y0; if (!(h0 > .05f)) { UnityEngine.Object.DestroyImmediate(o); return false; }
        float s = wzrost / h0;                                   // model units -> metres
        o.transform.localScale = Vector3.one * (s * K);
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials = r.sharedMaterials.Select(BraxMiastoAssety.MaterialMiasta).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
            if (r is SkinnedMeshRenderer sr) { sr.quality = SkinQuality.Bone4; sr.updateWhenOffscreen = true; }   // bounds follow the pose: never culled mid-step (zero flicker)
        }
        foreach (var a in o.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
        // the baked clips of the GLB as Legacy clips on the object their curve paths start from
        var zrodla = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
        if (zrodla.Count == 0) { BraxBuildQuality.Warn("MISTRZOWIE_POSTACIE " + nazwa + ": GLB bez klipów (postac_animacja.py)"); UnityEngine.Object.DestroyImmediate(o); return false; }
        var nosnik = Nosnik(o.transform, zrodla[0]);
        foreach (var a in o.GetComponentsInChildren<Animation>(true)) if (a.gameObject != nosnik.gameObject) UnityEngine.Object.DestroyImmediate(a);
        var anim = nosnik.GetComponent<Animation>(); if (!anim) anim = nosnik.gameObject.AddComponent<Animation>();
        var nazwy = new Dictionary<string, string>();
        foreach (var c in zrodla)
        {
            var l = Legacy(c, nazwa);
            if (!anim.GetClip(l.name)) anim.AddClip(l, l.name);
            nazwy[Klucz(c.name)] = l.name;
        }
        string Kl(string n) => nazwy.TryGetValue(Klucz(n), out var x) ? x : null;
        string chod = Kl("Walking"), stoi = Kl("Idle") ?? chod, bieg = Kl("Running") ?? "";
        if (chod == null) { BraxBuildQuality.Warn("MISTRZOWIE_POSTACIE " + nazwa + ": brak klipu Walking"); UnityEngine.Object.DestroyImmediate(o); return false; }
        anim.clip = anim.GetClip(chod); anim.playAutomatically = true; anim.cullingType = AnimationCullingType.BasedOnRenderers;
        // speeds of the clips (character units / s, from the sidecar json) in world units
        float vWalk = 1.0f, vRun = 2.6f;
        var metaPath = BraxMiastoAssety.Baza + Paczka + "/" + nazwa + ".json";
        if (File.Exists(metaPath))
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(metaPath));
            if (meta != null && meta.speed_units_per_s != null) { if (meta.speed_units_per_s.Walking > .1f) vWalk = meta.speed_units_per_s.Walking; if (meta.speed_units_per_s.Running > .1f) vRun = meta.speed_units_per_s.Running; }
        }
        float world = s * K;
        var p2 = o.AddComponent<BraxPieszy>();
        p2.skretPrzedKrokiem = true;
        p2.trasa = trasa; p2.przejscie = new bool[trasa.Length]; p2.a = trasa[0]; p2.b = trasa[trasa.Length - 1];
        p2.anim = anim; p2.chod = chod; p2.stoi = stoi; p2.bieg = bieg;
        p2.postoje = new[] { stoi, Kl("Warming Up") }.Where(x => x != null).ToArray();
        p2.mowi = new[] { Kl("Taunt"), stoi }.Where(x => x != null).ToArray(); p2.slucha = new[] { stoi };
        p2.reakcje = new[] { Kl("Head Hit"), Kl("Hit To Body") }.Where(x => x != null).ToArray();
        p2.predkoscKlipu = vWalk * world;
        p2.predkosc = p2.predkoscKlipu * Mathf.Lerp(.74f, .84f, (float)rnd.NextDouble());   // a stroll
        p2.predkoscKlipuBiegu = vRun * world;
        p2.bok = Mathf.Lerp(.25f, .6f, (float)rnd.NextDouble());
        p2.glowa = BraxMiastoAssety.Znajdz(o.transform, "mixamorig:Head"); p2.szyja = BraxMiastoAssety.Znajdz(o.transform, "mixamorig:Neck");
        p2.kregoslup = BraxMiastoAssety.Znajdz(o.transform, "mixamorig:Spine1");
        p2.wzrost = wzrost * K; p2.ton = Mathf.Lerp(1.25f, 1.5f, (float)rnd.NextDouble());
        var cap = o.AddComponent<CapsuleCollider>(); cap.direction = 1; cap.height = h0; cap.radius = .24f / s; cap.center = new Vector3(0f, h0 * .5f, 0f);
        return true;
    }

    static string Klucz(string n) => new string((n ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    // the object every curve path of the clip starts from (glTFast: the scene root of the GLB)
    static Transform Nosnik(Transform o, AnimationClip c)
    {
        var b = AnimationUtility.GetCurveBindings(c).Select(x => x.path).FirstOrDefault(x => !string.IsNullOrEmpty(x));
        if (b == null) return o;
        foreach (var t in o.GetComponentsInChildren<Transform>(true)) if (t.Find(b)) return t;
        return o;
    }

    static AnimationClip Legacy(AnimationClip src, string model)
    {
        string path = Out + "/" + model + "_" + Klucz(src.name) + ".anim";
        var stary = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (stary) return stary;
        var c = new AnimationClip { name = src.name, legacy = true, frameRate = src.frameRate };
        foreach (var b in AnimationUtility.GetCurveBindings(src)) AnimationUtility.SetEditorCurve(c, b, AnimationUtility.GetEditorCurve(src, b));
        c.wrapMode = Klucz(src.name) == "headhit" || Klucz(src.name) == "hittobody" ? WrapMode.Once : WrapMode.Loop;
        c.EnsureQuaternionContinuity();
        BraxZapisAssetu.Utworz(c, path);
        return c;
    }
}
