using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// MIASTO R1 — tramwaj T2 na Starym Rynku (9.12.2026, właściciel 20:11–20:20: „tramwaj ma być funkcjonalny… wsiadam i mogę
/// nim jechać”, „zrób, gdzie możesz tramwaj”). Trasę liczy generator Rynku (rynek_bdg/tramwaj_t2.py → gen/rynek_tramwaj_t2.json,
/// jednostki gry): pętla Bernardyńska przy szwie z osiedlem → Bernardyńska → Most Bernardyński → dookoła Ronda Jagiellonów →
/// z powrotem. Szyny i sieć trakcyjna są w siatce Rynku. Tu: skład z tego samego modelu CAF co T1 (rozcięty w przegubach, drzwi),
/// komponent BraxTramT1 (kolizja z graczem, WSIĄDŹ / WYSIĄDŹ na przystankach), słupy z tablicą i wiaty przystanków.
/// </summary>
public static class BraxRynekTramwajT2
{
    const string Plik = "unity-tools/claude/rynek_bdg/gen/rynek_tramwaj_t2.json";

    [Serializable]
    public sealed class Dane
    {
        public float[] p = new float[0];          // x, y, z co 0,5 j. (zamknięta trasa)
        public float[] v = new float[0];          // limit prędkości w punkcie (łuki)
        public float[] przystanki = new float[0]; // czoło składu: x, y, z
        public string[] nazwy = new string[0];
        public float[] slupy = new float[0];      // x, y, z, lico x, lico z
        public float[] wiaty = new float[0];      // jest (1/0), x, y, z, obrót
    }

    static Vector3 Punkt(BraxTramwajSklad.Trasa t, float x)
    {
        x %= t.dl; if (x < 0f) x += t.dl;
        int k = t.s.FindLastIndex(q => q <= x); if (k < 0) k = 0;
        int k2 = (k + 1) % t.p.Count; float a0 = t.s[k], a1 = k2 == 0 ? t.dl : t.s[k2];
        return Vector3.Lerp(t.p[k], t.p[k2], a1 > a0 ? (x - a0) / (a1 - a0) : 0f);
    }

    public static int Buduj(Transform cityRoot)
    {
        string sciezka = null;
        foreach (var q in new[] { Plik, "../" + Plik }) if (File.Exists(q)) { sciezka = q; break; }
        if (sciezka == null) { BraxRegion.Note("Tramwaj T2: brak " + Plik + " — Stary Rynek bez tramwaju"); return 0; }
        var dane = JsonUtility.FromJson<Dane>(File.ReadAllText(sciezka));
        if (dane == null || dane.p == null || dane.p.Length < 300) { BraxRegion.Note("Tramwaj T2: pusta trasa w " + Plik); return 0; }
        float K = BraxClaudeOsiedle.K;
        var tr = new BraxTramwajSklad.Trasa();
        int n = dane.p.Length / 3;
        for (int i = 0; i < n; i++)
        {
            var q = new Vector3(dane.p[3 * i], dane.p[3 * i + 1], dane.p[3 * i + 2]);
            if (tr.p.Count > 0) tr.dl += Vector3.Distance(tr.p[tr.p.Count - 1], q);
            tr.p.Add(q); tr.s.Add(tr.dl); tr.v.Add(i < dane.v.Length ? dane.v[i] : 8.3f);
        }
        tr.dl += Vector3.Distance(tr.p[n - 1], tr.p[0]);
        var root = new GameObject("BYDGOSZCZ Stary Rynek: tramwaj T2 (Bernardyńska, Most Bernardyński, Rondo Jagiellonów)").transform;
        root.SetParent(cityRoot, false);

        // ---- przystanki: słup z tablicą przy krawędzi chodnika, wiata (model) na chodniku w połowie składu ----
        var tablica = BraxCityMaterials.Surface("Przystanek: tablica granatowa", new Color(.06f, .14f, .32f), .5f);
        var wiataZr = BraxMiastoAssety.Jest("miasto_wyposazenie") ? BraxMiastoAssety.Model("miasto_wyposazenie", "miasto_wyposazenie") : null;
        var sPrz = new List<float>(); var nazwy = new List<string>();
        int np = Mathf.Min(dane.przystanki.Length / 3, dane.nazwy.Length);
        int wiat = 0;
        for (int i = 0; i < np; i++)
        {
            string nazwa = dane.nazwy[i];
            var czolo = new Vector3(dane.przystanki[3 * i], dane.przystanki[3 * i + 1], dane.przystanki[3 * i + 2]);
            sPrz.Add(BraxTramwajSklad.SNajblizej(tr, czolo)); nazwy.Add(nazwa);
            if (dane.slupy.Length >= 5 * (i + 1))
            {
                var ps = new Vector3(dane.slupy[5 * i], dane.slupy[5 * i + 1], dane.slupy[5 * i + 2]);
                var lico = new Vector3(dane.slupy[5 * i + 3], 0f, dane.slupy[5 * i + 4]);
                if (lico.sqrMagnitude < 1e-4f) lico = Vector3.forward; lico.Normalize();
                var sl = new BraxRegionMeble.Bud(); sl.Cyl(ps, ps + Vector3.up * 3.1f * K, .04f * K, 10);
                sl.Box(ps + Vector3.up * 2.65f * K, new Vector3(2.6f * K, .5f * K, .06f), Quaternion.LookRotation(lico));
                sl.Obiekt("Przystanek tramwajowy " + nazwa + " (" + (i + 1) + "): słup z tablicą", root, tablica, false, true);
                BraxRegionMeble.Napis(root, nazwa, ps + Vector3.up * 2.65f * K + lico * .04f, lico, .2f * K, new Color(.95f, .95f, .92f));
                BraxRegionMeble.Napis(root, nazwa, ps + Vector3.up * 2.65f * K - lico * .04f, -lico, .2f * K, new Color(.95f, .95f, .92f));
            }
            if (wiataZr && dane.wiaty.Length >= 5 * (i + 1) && dane.wiaty[5 * i] > .5f)
            {
                var kopia = (GameObject)UnityEngine.Object.Instantiate(wiataZr); var t = BraxMiastoAssety.Znajdz(kopia.transform, "wiata_przystanku");
                if (t)
                {
                    t.SetParent(root, false); t.name = "Wiata przystanku tramwajowego " + nazwa + " (" + (i + 1) + ", model)";
                    t.position = new Vector3(dane.wiaty[5 * i + 1], dane.wiaty[5 * i + 2], dane.wiaty[5 * i + 3]);
                    t.rotation = Quaternion.Euler(0f, dane.wiaty[5 * i + 4], 0f); t.localScale = Vector3.one * K;
                    BraxMiastoAssety.Przygotuj(t.gameObject); BraxMiastoAssety.Kolizja(root, t.gameObject, "Wiata tramwaju T2 kolizja", .3f);
                    wiat++;
                }
                UnityEngine.Object.DestroyImmediate(kopia);
            }
        }

        // ---- skład (model CAF jak T1): czoło na pierwszym przystanku, człony z przegubów, drzwi po prawej ----
        var tram = BraxMiastoAssety.Jest("miasto_pojazdy") ? BraxMiastoAssety.Model("miasto_pojazdy", "tramwaj_caf") : null;
        if (!tram) { BraxRegion.Note("Tramwaj T2: brak modelu (paczka miasto_pojazdy) — przystanki bez tramwaju"); return 0; }
        float s0 = sPrz.Count > 0 ? sPrz[0] : 0f;
        var p0 = Punkt(tr, s0);
        var o = BraxMiastoAssety.Postaw(root, tram, "Tramwaj T2 (model CAF, przed podziałem)", p0, 0f, 1f, false, true);
        if (!o) { BraxRegion.Note("Tramwaj T2: DO POPRAWKI — nie udało się utworzyć modelu CAF"); return 0; }
        BraxTramwajSklad.Spis(o);
        var b0 = BraxRegion.Bounds(o);
        o.transform.position += new Vector3(p0.x - b0.max.x, p0.y + .025f - b0.min.y, p0.z - b0.center.z);   // koła na główkach szyn
        var b = BraxRegion.Bounds(o);
        var vehicle = new GameObject("BRAXHORN TRAMWAJ T2 (Stary Rynek, człony, drzwi)").transform; vehicle.SetParent(root, false);
        vehicle.position = new Vector3(b.center.x, p0.y, p0.z);
        var przeguby = BraxTramwajSklad.Przeguby(o, out var jakPrzeguby);
        var granice = new List<float> { b.min.x }; granice.AddRange(przeguby.OrderBy(x => x)); granice.Add(b.max.x);
        string folder = BraxRegion.Out + "/TramwajT2";
        var czlony = new List<Transform>(); var przod = new List<float>(); var tyl = new List<float>();
        for (int i = granice.Count - 2; i >= 0; i--)
        {
            float xa = granice[i], xb = granice[i + 1];
            var cz = BraxTramwajSklad.Czlon(o, vehicle, czlony.Count, xa, xb, p0.y, p0.z, folder);
            czlony.Add(cz); przod.Add(b.max.x - xb); tyl.Add(b.max.x - xa);
        }
        UnityEngine.Object.DestroyImmediate(o);
        var skrzydla = BraxTramwajSklad.Drzwi(czlony.ToArray(), b.min.y + .3f, folder, out var jakDrzwi);
        var svc = vehicle.gameObject.AddComponent<BraxTramT1>();
        svc.trasa = tr.p.ToArray(); svc.trasaS = tr.s.ToArray(); svc.vLimit = tr.v.ToArray(); svc.dlugosc = tr.dl;
        svc.czlony = czlony.ToArray(); svc.czlonPrzod = przod.ToArray(); svc.czlonTyl = tyl.ToArray();
        svc.vmax = 8.3f; svc.s = s0; svc.przystanki = sPrz.ToArray(); svc.przystankiNazwy = nazwy.ToArray();
        svc.drzwi = skrzydla.Select(q => q.t).ToArray(); svc.drzwiDom = skrzydla.Select(q => q.dom).ToArray();
        svc.drzwiWysun = skrzydla.Select(q => q.wysun).ToArray(); svc.drzwiPrzesun = skrzydla.Select(q => q.przesun).ToArray();
        for (int i = 0; i < czlony.Count; i++)
        {
            var f = Punkt(tr, s0 - przod[i]); var r = Punkt(tr, s0 - tyl[i]); var d = f - r; d.y = 0f;
            czlony[i].position = (f + r) * .5f; if (d.sqrMagnitude > 1e-6f) czlony[i].rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
        Debug.Log("BRAXHORN_TRAM_T2 Stary Rynek: trasa " + tr.dl.ToString("F0") + " j. (" + n + " punktów, y " + tr.p.Min(q => q.y).ToString("F2") + "…" +
                  tr.p.Max(q => q.y).ToString("F2") + "), członów " + czlony.Count + " (" + jakPrzeguby + "), drzwi: " + jakDrzwi + ", przystanki " + np +
                  " (wiat " + wiat + "): " + string.Join(", ", nazwy.Select((q, i) => q + " (s " + sPrz[i].ToString("F0") + ")")));
        BraxRegion.Note("Tramwaj T2 Starego Rynku: trasa " + tr.dl.ToString("F0") + " j., przystanki " + np + ", członów " + czlony.Count);
        return 1;
    }
}
