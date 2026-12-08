using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// MIASTO R1 — MOTORY ŻUŻLOWE WŁAŚCICIELA w parku maszyn stadionu przy Sportowej.
// 8.12.2026, 23:49 właściciel (4 motory i kaski z Meshy, bez kół): „Trzeba dorobić koła do nich, profesjonalne, z prawdziwych
// tekstur, z dużym bieżnikiem… każdy ma swój numerek… Z przodu robisz mu numerek”; 9.12, 00:03: „motory mają być… tyle, ile
// powinno być w żużlu, zapełnione w parku maszyn i numerację im porobić z przodu… Żeby się różniły numerami”.
//
// Skąd części:
//  - motor: model właściciela BEZ ZMIAN (30 tys. trójkątów), paczka szyfrowana braxhorn-sklep-bydgoszcz-zuzel-01
//    (cel bydgoszcz_zuzel, pliki motor_<kolor>.glb z teksturami 2K na telefon; oryginały 4K zostają w paczce);
//  - koła i tabliczka: Assets/Source/Claude/Zuzel/zuzel_kola_<kolor>.glb — przednie 23″ i tylne 19″ z klockowym
//    bieżnikiem, szprychy, zębatka, bez hamulców (unity-tools/claude/zuzel/kola.py, motory.py); są zapisane w układzie
//    danego motoru (osie zmierzone z jego siatki), więc oba pliki stają w tym samym miejscu i pasują do siebie;
//  - numer: Assets/Source/Claude/Zuzel/numery/nr_NN.png na tabliczce przedniej.
// Ustawienie liczone tu z samych kół (bez liczb z plików, niezależnie od układu osi importera): motor jest obracany tak,
// żeby oba koła stały na posadzce (koło przednie jest większe od tylnego), potem obracany przodem w zadanym kierunku.
// Punkty: osiedle_punkty.json „zuzel_motory” [x, z, kier_x, kier_z, y, kolor, numer] (osiedle_bdg/stadion.py).
// Bez paczki (brak klucza w CI): boks zostaje bez motoru — bez zamienników z kodu (zasada: aut i postaci Claude nie robi).
public static class BraxR1Zuzel
{
    public const string Paczka = "bydgoszcz_zuzel";
    public const string Katalog = "Assets/Source/Claude/Zuzel/";
    public static int Postawione;
    static float K => BraxClaudeOsiedle.K;

    public static int Postaw(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"zuzel_motory\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);
        if (e < 0) return 0;
        if (!BraxMiastoAssety.Jest(Paczka))
        {
            BraxRegion.Note("Bydgoszcz: brak paczki " + Paczka + " (braxhorn-sklep-bydgoszcz-zuzel-01) — park maszyn bez motorów");
            return 0;
        }
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, e + 2 - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 7) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            if (!float.TryParse(pola[0], fs, ci, out float x) || !float.TryParse(pola[1], fs, ci, out float z) ||
                !float.TryParse(pola[2], fs, ci, out float kx) || !float.TryParse(pola[3], fs, ci, out float kz) ||
                !float.TryParse(pola[4], fs, ci, out float y) || !int.TryParse(pola[6], out int numer)) continue;
            string kolor = pola[5];
            try
            {
                if (Zloz(root, kolor, numer, swiat(x, y, z), new Vector3(kx, 0f, kz))) licz++;
            }
            catch (Exception ex) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL motor " + kolor + " nr " + numer + ": " + ex.Message); }
        }
        Postawione += licz;
        Debug.Log("BRAXHORN_R1_ZUZEL park maszyn: motorów " + licz + " (model właściciela + koła 23″/19″ + tabliczka z numerem)");
        return licz;
    }

    static Transform Znajdz(Transform t, string nazwa)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == nazwa) return c;
        return null;
    }

    static bool Granice(Transform t, out Bounds b)
    {
        b = new Bounds(); bool jest = false;
        if (!t) return false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (!jest) { b = r.bounds; jest = true; } else b.Encapsulate(r.bounds);
        }
        return jest;
    }

    /// <summary>Motor właściciela + koła + tabliczka: stoi na obu kołach w punkcie `grunt`, przodem w kierunku `przod`.</summary>
    public static GameObject Zloz(Transform root, string kolor, int numer, Vector3 grunt, Vector3 przod)
    {
        var motor = BraxMiastoAssety.Model(Paczka, "motor_" + kolor);
        var kola = AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + "zuzel_kola_" + kolor + ".glb");
        if (!motor || !kola)
        {
            BraxRegion.Note("Bydgoszcz: żużel — brak " + (!motor ? "motoru" : "kół") + " dla koloru " + kolor + " (nr " + numer + ")");
            return null;
        }
        var g = new GameObject("Bydgoszcz: motor żużlowy · " + kolor + " nr " + numer);
        g.transform.SetParent(root, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
        // oba pliki w tym samym miejscu, obrocie i skali (K) — koła są zapisane w układzie motoru
        var m = BraxMiastoAssety.Postaw(g.transform, motor, "motor (model właściciela)", Vector3.zero, 0f, 1f, false, true);
        var k = BraxMiastoAssety.Postaw(g.transform, kola, "koła i tabliczka", Vector3.zero, 0f, 1f, false, true);
        if (!m || !k) { Object.DestroyImmediate(g); return null; }
        Transform kp = Znajdz(k.transform, "kolo_przod"), kt = Znajdz(k.transform, "kolo_tyl");
        if (!Granice(kp, out var bp) || !Granice(kt, out var bt))
        {
            Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL " + kolor + ": w pliku kół brak węzłów kolo_przod / kolo_tyl"); Object.DestroyImmediate(g); return null;
        }
        // koła stoją pionowo: środek = środek granic, promień = połowa wysokości
        Vector3 cp = bp.center, ct = bt.center; float rp = bp.extents.y, rt = bt.extents.y;
        Vector3 d = cp - ct; Vector3 dPoziom = new Vector3(d.x, 0f, d.z);
        if (dPoziom.sqrMagnitude < 1e-6f || d.sqrMagnitude < 1e-6f) { Object.DestroyImmediate(g); return null; }
        // 1) pochylenie: po obrocie różnica wysokości środków kół = różnica promieni (oba koła dotykają posadzki)
        float sin = Mathf.Clamp((rp - rt) / d.magnitude, -.5f, .5f);
        Vector3 cel = dPoziom.normalized * Mathf.Sqrt(1f - sin * sin) + Vector3.up * sin;
        Quaternion q1 = Quaternion.FromToRotation(d.normalized, cel);
        // 2) kierunek: przód motoru (od tylnego koła do przedniego, w poziomie) w zadanym kierunku
        Vector3 pz = new Vector3(przod.x, 0f, przod.z); if (pz.sqrMagnitude < 1e-6f) pz = dPoziom;
        Quaternion q2 = Quaternion.FromToRotation(dPoziom.normalized, pz.normalized);
        Quaternion q = q2 * q1;
        g.transform.rotation = q;
        // 3) miejsce: punkt w połowie między kołami na posadzce = `grunt`
        Vector3 cp2 = q * cp, ct2 = q * ct;
        Vector3 srodek = (cp2 + ct2) * .5f; float dol = ct2.y - rt;
        g.transform.position = grunt - new Vector3(srodek.x, dol, srodek.z);
        // numer na tabliczce
        var tab = Znajdz(k.transform, "tablica_numer");
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Katalog + "numery/nr_" + numer.ToString("00") + ".png");
        if (tab && tex)
        {
            var mat = BraxCityMaterials.Textured("Żużel: numer " + numer.ToString("00"), tex, null, null, 1f);
            mat.SetFloat("_Roughness", .6f); mat.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(mat);
            foreach (var r in tab.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
        }
        else Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL nr " + numer + ": brak tabliczki albo obrazu numeru");
        // kolizja: prostopadłościan wzdłuż motoru (gracz nie przechodzi przez motor w boksie)
        var kol = new GameObject("kolizja motoru").AddComponent<BoxCollider>(); kol.transform.SetParent(g.transform.parent, false);
        Vector3 sr = g.transform.position + srodek;
        kol.transform.position = new Vector3(sr.x, grunt.y + .5f * K, sr.z); kol.transform.rotation = Quaternion.LookRotation(pz.normalized, Vector3.up);
        kol.size = new Vector3(.5f * K, 1.0f * K, 2.0f * K);
        return g;
    }
}
