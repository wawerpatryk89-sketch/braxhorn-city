using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// BIEŻNIA I ROWEREK Z OBOZU w salach bokserskich (właściciel 7.12 22:13: "w obozie jest bieżnia i rowerek tam jeszcze wstaw.
// Tylko ... ta bieżnia ma funkcjonować, normalnie tablica się wyświetlać, wszystko").
//
// To części "treadmill" i "exercise_bike" oryginalnego gym_environment.fbx właściciela z jego atlasem - ten sam plik co w
// Obozie (SHA-256 sprawdzane), pobierany w CI z prywatnego szkicu wydania (unity-tools/mistrzowie/silownia_wlasciciela.py),
// nigdy do Gita. Wycinane i stawiane tak jak w Obozie (BraxObozGymEquipment.Place: sama nazwana część z jej przodkami,
// materiał z atlasem, kolizja z trójkątów części, skala K, spód na podłodze). Plików Obozu ten kod nie zmienia ani nie woła.
// Bieżnia: taśma i monitor mierzone z płaskich trójkątów modelu jak w Obozie (BraxObozBiezniaBudowa), na tym działa
// BraxChampionsBieznia. Bieżnia jest obracana przodem (monitorem) w zadaną stronę; rowerek dostaje ten sam obrót (w pliku
// stoją w jednej siłowni) i stoi obok. Rowerek jest tylko postawiony, z kolizją: w Obozie pedałuje postać Obozu z jej
// pozami, których w tym rejonie nie ma.
// Bez modelu nie ma bieżni ani rowerka (bez zamienników): DO POPRAWKI SPRZET_OBOZU w logu.
public static class BraxChampionsSprzetObozu
{
    static float K => BraxClaudeOsiedle.K;
    public const string Fbx = "Assets/Source/Mistrzowie/SilowniaWlasciciela/gym_environment.fbx";
    public const string Atlas = "Assets/Source/Mistrzowie/SilowniaWlasciciela/gym_environment.png";
    public const string FbxSha256 = "e28306bd6ffbb1f59b72fe9b1a659f912dfd2ec2ba9c34d36057f1a6d5b046ec";   // BraxObozGymEquipment.SourceSha256
    public const string Ekran = "Assets/Mistrzowie/BraxhornTreadmillScreen.jpg";                          // zatwierdzona grafika monitora (z Obozu)
    public const string Bieznia = "treadmill", Rower = "exercise_bike";
    const string Mat = "Assets/PlayableGenerated/Mistrzowie/Materials";
    // sala bokserska, współrzędne Osiedla: wolne pole między ringiem (x do 89) a matą przed lustrem (x od 102.6), przodem do lustra
    public const float BiezniaX = 97f, BiezniaZ = 65.2f, RowerX = 97f, RowerZ = 68.4f, PodlogaSali = .06f;
    public static int Postawione, Dzialajace;
    static Material atlas, wzorTekstury, wzorKoloru;
    static bool? zgodny;

    public static bool Zrodla => File.Exists(Fbx) && File.Exists(Atlas);

    static bool Oryginal()
    {
        if (zgodny == null)
            using (var bytes = File.OpenRead(Fbx))
            using (var sha = SHA256.Create())
                zgodny = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() == FbxSha256;
        return zgodny.Value;
    }

    static Material Zapisz(Material m, string plik)
    {
        Directory.CreateDirectory(Mat);
        string path = Mat + "/" + plik + ".mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old) { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(m, path); return m;
    }

    static Material MaterialAtlasu()
    {
        if (atlas) return atlas;
        var imp = AssetImporter.GetAtPath(Atlas) as TextureImporter;
        if (imp == null) { AssetDatabase.ImportAsset(Atlas, ImportAssetOptions.ForceSynchronousImport); imp = AssetImporter.GetAtPath(Atlas) as TextureImporter; }
        if (imp == null) throw new InvalidOperationException("brak atlasu siłowni " + Atlas);
        imp.textureType = TextureImporterType.Default; imp.textureShape = TextureImporterShape.Texture2D; imp.sRGBTexture = true;
        imp.mipmapEnabled = true; imp.maxTextureSize = 2048; imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas); var shader = Shader.Find("Standard");
        if (!tex || !shader) throw new InvalidOperationException("brak tekstury atlasu albo shadera Standard");
        var m = new Material(shader) { name = "Siłownia właściciela / oryginalny atlas 2K (z Obozu)", mainTexture = tex, enableInstancing = true };
        m.SetFloat("_Glossiness", .28f);                                                      // jak w Obozie
        return atlas = Zapisz(m, "sprzet_obozu_atlas");
    }

    static Bounds Obrys(IEnumerable<MeshFilter> filtry)
    {
        var b = new Bounds(); bool jest = false;
        foreach (var f in filtry)
        {
            var mx = f.transform.localToWorldMatrix;
            foreach (var v in f.sharedMesh.vertices) { var p = mx.MultiplyPoint3x4(v); if (!jest) { b = new Bounds(p, Vector3.zero); jest = true; } else b.Encapsulate(p); }
        }
        return b;
    }

    static void NaPodloge(Transform model, MeshFilter[] filtry, Vector3 spod)
    {
        var b = Obrys(filtry);
        model.position += spod - new Vector3(b.center.x, b.min.y, b.center.z);
    }

    /// <summary>jedna nazwana część oryginalnego modelu, skala K, spód jej obrysu w punkcie spod (świat)</summary>
    public static Transform Postaw(Transform parent, string czesc, Vector3 spod, string nazwa, out MeshFilter[] filtry)
    {
        filtry = null;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        if (!source) throw new InvalidOperationException("brak oryginalnego gym_environment.fbx");
        GameObject model = null;
        try
        {
            model = Object.Instantiate(source);
            if (PrefabUtility.IsPartOfPrefabInstance(model)) PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = nazwa + " | oryginał właściciela: gym_environment / " + czesc;
            var wszystkie = model.GetComponentsInChildren<MeshFilter>(true);
            var trafione = wszystkie.Where(f => f.name == czesc && f.sharedMesh && f.GetComponent<MeshRenderer>()).ToArray();
            if (trafione.Length != 1) throw new InvalidOperationException("w oryginalnym FBX brak jednoznacznej części: " + czesc + " (" + trafione.Length + ")");
            var zostaja = new HashSet<Transform> { model.transform };
            for (var node = trafione[0].transform; node && node != model.transform; node = node.parent) zostaja.Add(node);
            foreach (var node in model.GetComponentsInChildren<Transform>(true).Where(t => t != model.transform && !zostaja.Contains(t) && zostaja.Contains(t.parent)).ToArray())
                Object.DestroyImmediate(node.gameObject);
            var material = MaterialAtlasu();
            var r = trafione[0].GetComponent<MeshRenderer>(); r.enabled = true;
            r.sharedMaterials = Enumerable.Repeat(material, trafione[0].sharedMesh.subMeshCount).ToArray();
            foreach (var old in trafione[0].GetComponents<Collider>()) Object.DestroyImmediate(old);
            var kol = trafione[0].gameObject.AddComponent<MeshCollider>(); kol.convex = false; kol.sharedMesh = trafione[0].sharedMesh;
            model.transform.localScale *= K;                                                  // metry modelu x K (jak w Obozie)
            filtry = trafione;
            NaPodloge(model.transform, filtry, spod);
            if (parent) model.transform.SetParent(parent, true);
            var b = Obrys(filtry);
            Debug.Log("MISTRZOWIE_SPRZET_OBOZU część=" + czesc + " wymiary m=" + (b.size / K).ToString("F2") + " oryginał bez zmian");
            return model.transform;
        }
        catch { if (model) Object.DestroyImmediate(model); throw; }
    }

    // ---------------------------------------------------------------- pomiar taśmy i monitora (jak BraxObozBiezniaBudowa)
    sealed class Plat
    {
        public Vector3 normal, origin, right, up, center; public float area, width, height;
        public readonly List<Vector3> vertices = new List<Vector3>(), edges = new List<Vector3>();
        public void Zmierz()
        {
            float best = float.PositiveInfinity;
            foreach (var edge in edges)
            {
                Vector3 x = Vector3.ProjectOnPlane(edge, normal).normalized; if (x.sqrMagnitude < .5f) continue;
                Vector3 y = Vector3.Cross(normal, x).normalized;
                float loX = float.PositiveInfinity, loY = loX, hiX = float.NegativeInfinity, hiY = hiX;
                foreach (var v in vertices) { Vector3 d = v - origin; float a = Vector3.Dot(d, x), b = Vector3.Dot(d, y); loX = Mathf.Min(loX, a); hiX = Mathf.Max(hiX, a); loY = Mathf.Min(loY, b); hiY = Mathf.Max(hiY, b); }
                float w = hiX - loX, h = hiY - loY; if (w * h >= best) continue;
                best = w * h; width = w; height = h; right = x; up = y; center = origin + x * ((hiX + loX) * .5f) + y * ((hiY + loY) * .5f);
            }
        }
        public float Wypelnienie => area / Mathf.Max(.000001f, width * height);
    }

    static List<Plat> Platy(MeshFilter[] filtry)
    {
        var platy = new List<Plat>();
        foreach (var filter in filtry)
        {
            var mesh = filter.sharedMesh; var v = mesh.vertices; var tr = mesh.triangles; var mx = filter.transform.localToWorldMatrix;
            for (int i = 0; i < tr.Length; i += 3)
            {
                Vector3 a = mx.MultiplyPoint3x4(v[tr[i]]), b = mx.MultiplyPoint3x4(v[tr[i + 1]]), c = mx.MultiplyPoint3x4(v[tr[i + 2]]);
                Vector3 cross = Vector3.Cross(b - a, c - a); float area = cross.magnitude * .5f; if (area < .0000001f) continue;
                Vector3 n = cross.normalized;
                var p = platy.FirstOrDefault(q => Vector3.Dot(q.normal, n) > .9998f && Mathf.Abs(Vector3.Dot(q.normal, a - q.origin)) < .001f * K);
                if (p == null) { p = new Plat { normal = n, origin = a }; platy.Add(p); }
                p.vertices.Add(a); p.vertices.Add(b); p.vertices.Add(c); p.edges.Add(b - a); p.edges.Add(c - b); p.edges.Add(a - c); p.area += area;
            }
        }
        foreach (var p in platy) p.Zmierz();
        return platy;
    }

    // taśma: największy poziomy prostokąt nisko; monitor: pochylony prostokąt nad taśmą przy jej końcu, twarzą do biegacza
    static bool Zmierz(MeshFilter[] filtry, out Plat tasma, out Plat monitor, out Vector3 przod)
    {
        tasma = monitor = null; przod = Vector3.forward;
        var obrys = Obrys(filtry); var platy = Platy(filtry);
        var t = platy.Where(p => p.normal.y > .98f && p.center.y < obrys.min.y + .55f * K && p.Wypelnienie > .70f && Mathf.Max(p.width, p.height) > .85f * K &&
                                 Mathf.Min(p.width, p.height) > .28f * K && Mathf.Min(p.width, p.height) < .95f * K).OrderByDescending(p => p.area).FirstOrDefault();
        if (t == null) return false;
        Vector3 os = t.width > t.height ? t.right : t.up;
        var m = platy.Where(p => p.center.y > t.center.y + .45f * K && p.normal.y > .05f && p.Wypelnienie > .70f && Mathf.Min(p.width, p.height) > .12f * K &&
                                 Mathf.Max(p.width, p.height) < .85f * K && Mathf.Abs(Vector3.Dot(p.center - t.center, os)) > Mathf.Max(t.width, t.height) * .24f &&
                                 Vector3.Dot(p.normal, Vector3.ProjectOnPlane(t.center - p.center, Vector3.up)) > 0f).OrderByDescending(p => p.area).FirstOrDefault();
        tasma = t; if (m == null) return false;
        if (Vector3.Dot(os, m.center - t.center) < 0f) os = -os;
        przod = Vector3.ProjectOnPlane(os, Vector3.up).normalized; monitor = m;
        return true;
    }

    /// <summary>Bieżnia i rowerek w sali: sala = korzeń przeniesionej części (obrót wokół pionu, przesunięcie jak NaSwiat).</summary>
    public static void DoSali(Transform sala, Vector3 przesuniecie, float obrot, string nazwa)
    {
        if (!Zrodla) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": brak oryginalnego modelu siłowni właściciela (unity-tools/mistrzowie/silownia_wlasciciela.py nie pobrał) - bez bieżni i rowerka, bez zamienników"); return; }
        if (!Oryginal()) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": gym_environment.fbx nie jest zmierzonym oryginałem (SHA-256) - nie stawiam"); return; }
        Vector3 Swiat(float x, float z) { var w = BraxClaudeOsiedle.NaSwiat(x, z, obrot, przesuniecie); return new Vector3(w.x, przesuniecie.y + PodlogaSali, w.y); }
        var doLustra = Quaternion.Euler(0f, obrot, 0f) * Vector3.right;                          // +x Osiedla: ściana z lustrem
        float obrotCzesci = 0f;
        try
        {
            var spod = Swiat(BiezniaX, BiezniaZ);
            var b = Postaw(sala, Bieznia, spod, "Bieżnia (z Obozu)", out var filtry); Postawione++;
            if (!Zmierz(filtry, out var tasma, out var monitor, out var przod))
                BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": nie zmierzono " + (tasma == null ? "taśmy" : "monitora") + " bieżni - stoi, ale nie działa");
            else
            {
                // przodem (monitorem) do lustra: obrót wokół pionu, spód z powrotem na miejsce, pomiar od nowa
                obrotCzesci = Vector3.SignedAngle(przod, doLustra, Vector3.up);
                b.RotateAround(Obrys(filtry).center, Vector3.up, obrotCzesci); NaPodloge(b, filtry, spod);
                if (!Zmierz(filtry, out tasma, out monitor, out przod)) BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": pomiar bieżni po obrocie nie wyszedł - stoi, ale nie działa");
                else Dzialajace += Podepnij(b, tasma, monitor, przod, nazwa) ? 1 : 0;
            }
        }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + " bieżnia: " + e.Message); }
        try
        {
            var spod = Swiat(RowerX, RowerZ);
            var r = Postaw(sala, Rower, spod, "Rowerek stacjonarny (z Obozu)", out var filtry); Postawione++;
            r.RotateAround(Obrys(filtry).center, Vector3.up, obrotCzesci); NaPodloge(r, filtry, spod);
        }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + " rowerek: " + e.Message); }
    }

    static bool Podepnij(Transform bieznia, Plat tasma, Plat monitor, Vector3 przod, string nazwa)
    {
        var ekran = AssetDatabase.LoadAssetAtPath<Texture2D>(Ekran);
        if (!ekran) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": brak grafiki monitora " + Ekran + " - bieżnia stoi, ale nie działa"); return false; }
        if (!wzorTekstury || !wzorKoloru)
        {
            // materiały-wzory w buildzie: shadery taśmy i monitora na pewno trafiają do gry
            var st = Shader.Find("Unlit/Texture"); var sk = Shader.Find("Unlit/Color");
            if (!st || !sk) { BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU " + nazwa + ": brak shaderów Unlit/Texture, Unlit/Color"); return false; }
            wzorTekstury = Zapisz(new Material(st) { name = "Bieżnia: wzór taśmy i monitora", mainTexture = ekran }, "bieznia_wzor_tekstury");
            wzorKoloru = Zapisz(new Material(sk) { name = "Bieżnia: wzór pól tempa", color = new Color(.2f, .23f, .25f) }, "bieznia_wzor_koloru");
        }
        Vector3 prawo = Vector3.Cross(Vector3.up, przod).normalized;
        Vector3 su = Vector3.ProjectOnPlane(Vector3.up, monitor.normal).normalized;
        if (su.sqrMagnitude < .5f) su = Vector3.ProjectOnPlane(przod, monitor.normal).normalized;
        Vector3 sr = Vector3.Cross(monitor.normal, su).normalized;
        float w = monitor.vertices.Max(v => Vector3.Dot(v, sr)) - monitor.vertices.Min(v => Vector3.Dot(v, sr));
        float h = monitor.vertices.Max(v => Vector3.Dot(v, su)) - monitor.vertices.Min(v => Vector3.Dot(v, su));
        w = Mathf.Min(w, h * 4f / 3f) * .96f; h = w * .75f;                                      // grafika 4:3 bez rozciągania
        var t = bieznia; var d = bieznia.gameObject.AddComponent<BraxChampionsBieznia>();
        d.monitor = ekran; d.wzorTekstury = wzorTekstury; d.wzorKoloru = wzorKoloru;
        d.beltCenter = t.InverseTransformPoint(tasma.center); d.beltForward = t.InverseTransformDirection(przod); d.beltRight = t.InverseTransformDirection(prawo);
        // długości w metrach świata (jak w Obozie): skrypt porównuje je z K
        d.beltLength = Mathf.Max(tasma.width, tasma.height) * .98f; d.beltWidth = Mathf.Min(tasma.width, tasma.height) * .94f;
        d.screenCenter = t.InverseTransformPoint(monitor.center); d.screenRight = t.InverseTransformDirection(sr); d.screenUp = t.InverseTransformDirection(su);
        d.screenWidth = w; d.screenHeight = h;
        // ruchome części nie mogą trafić do statycznego łączenia siatek
        foreach (var x in bieznia.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(x.gameObject, 0);
        Debug.Log("MISTRZOWIE_BIEZNIA " + nazwa + " taśma=" + (d.beltWidth / K).ToString("F2") + " x " + (d.beltLength / K).ToString("F2") + " m monitor=" + (w / K).ToString("F2") + " x " + (h / K).ToString("F2") + " m przodem do lustra");
        return true;
    }
}
