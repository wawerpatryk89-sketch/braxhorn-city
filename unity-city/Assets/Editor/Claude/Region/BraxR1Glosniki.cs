using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// MIASTO R1 — KOLUMNY BRAXHORN AUDIO WŁAŚCICIELA (10.12.2026, 04:52: „Tu masz głośniki… te są lepsze… Zrób ładne. Duże, mniejsze,
// różne. Porozwieszaj ładnie… mają membrany funkcjonować w rytm muzyki… ma być głośniej”; 04:53: „na tor żużlowy… głośniki, żeby
// komentator był później”; 05:27: „Ty masz zrobić tylko głośniki na imprezę, naprawić DJ-a… głośniki na torze”).
//
// Modele: paczka szyfrowana braxhorn-sklep-bydgoszcz-glosniki-01 (cel bydgoszcz_glosniki: pulse_1200, thunder_xl, stage_1800 —
// pliki właściciela bez zmian; w CI odchudzanie_modeli.py wyjmuje tekstury i upraszcza siatkę z zachowaniem węzłów MEMBRANE_*).
// Punkty: rynek_punkty.json / osiedle_punkty.json → „glosniki”: [plik, x, y, z, kier_x, kier_z, pochylenie°, y_od_gruntu (1/0), grupa]
// (metry osiedla; rynek_bdg/balkon_dj.py — balkon z DJ-em i stosy na placu; osiedle_bdg/stadion.py — maszty toru).
// Przód modelu = +Z (README właściciela), stawiany przodem w (kier_x, kier_z), pochylony w dół o podany kąt.
// Membrany (węzły MEMBRANE_*) bez flag statycznych (inaczej APK skleja je w blok i stoją — lekcja Mistrzów 23.11) i z BraxMembrany:
// grupa „balkon” — rytm z muzyki balkonu (BraxClaudeMuzyka; kolumny dopisane do jej głośników, przy nich głośniej),
// grupa „tor” — głos spikera zawodów (BraxZuzelBieg.Mow podpina źródło), membrany w rytm komentarza.
// Bez paczki (brak klucza): miejsca bez kolumn (bez zamienników z kodu).
public static class BraxR1Glosniki
{
    public const string Paczka = "bydgoszcz_glosniki";
    static float K => BraxClaudeOsiedle.K;
    public static int Postawione;

    public static int Postaw(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"glosniki\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);
        if (e < 0) return 0;
        if (!BraxMiastoAssety.Jest(Paczka))
        {
            BraxRegion.Note("Bydgoszcz: brak paczki " + Paczka + " (braxhorn-sklep-bydgoszcz-glosniki-01) — miejsca kolumn BRAXHORN AUDIO puste");
            return 0;
        }
        Physics.SyncTransforms();
        var muzyki = root.GetComponentsInChildren<BraxClaudeMuzyka>(true);
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        var doMuzyki = new Dictionary<BraxClaudeMuzyka, List<Vector3>>();
        int licz = 0;
        foreach (var wpis in json.Substring(a, e + 2 - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 9) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            if (!float.TryParse(pola[1], fs, ci, out float x) || !float.TryParse(pola[2], fs, ci, out float y) || !float.TryParse(pola[3], fs, ci, out float z) ||
                !float.TryParse(pola[4], fs, ci, out float kx) || !float.TryParse(pola[5], fs, ci, out float kz) ||
                !float.TryParse(pola[6], fs, ci, out float pochyl) || !int.TryParse(pola[7], out int odGruntu)) continue;
            string plik = pola[0], grupa = pola[8];
            try
            {
                var m = BraxMiastoAssety.Model(Paczka, plik);
                if (!m) continue;
                Vector3 pos = swiat(x, y, z);
                if (odGruntu == 1)
                {
                    var g0 = swiat(x, 0f, z);
                    if (BraxRegion.Ground(g0.x, g0.z, g0.y - 6f, g0.y + 6f, out var hit)) pos.y = hit.point.y + y * K;
                }
                float yaw = Mathf.Atan2(kx, kz) * Mathf.Rad2Deg;
                var o = BraxMiastoAssety.Postaw(root, m, "Bydgoszcz: kolumna BRAXHORN AUDIO · " + plik + " (" + grupa + ")", pos, yaw, 1f, true, true);
                if (!o) continue;
                o.transform.rotation = Quaternion.Euler(pochyl, yaw, 0f);
                // membrany: ruchome (bez static), zbierane po nazwie węzła
                var mem = new List<Transform>();
                foreach (var t in o.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("MEMBRANE", StringComparison.OrdinalIgnoreCase))
                    {
                        mem.Add(t);
                        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    }
                BraxMiastoAssety.Kolizja(root, o, "kolizja: kolumna " + plik, .01f);
                // znika z daleka (ok. 50 tys. trójkątów przed odchudzaniem): poniżej 1,5 % wysokości ekranu
                var rs = o.GetComponentsInChildren<Renderer>(true);
                var lod = o.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.015f, rs) }); lod.RecalculateBounds();
                var mb = o.AddComponent<BraxMembrany>(); mb.membrany = mem.ToArray(); mb.grupa = grupa;   // „tor”: głos spikera (BraxZuzelBieg)
                if (grupa == "balkon")
                {
                    BraxClaudeMuzyka bliska = null; float best = float.MaxValue;
                    foreach (var mz in muzyki)
                    {
                        float d = (mz.transform.position - pos).sqrMagnitude;
                        if (d < best) { best = d; bliska = mz; }
                    }
                    mb.muzyka = bliska;
                    if (bliska)
                    {
                        if (!doMuzyki.TryGetValue(bliska, out var l)) doMuzyki[bliska] = l = new List<Vector3>();
                        l.Add(pos + Vector3.up * (.6f * K));
                    }
                }
                licz++; Postawione++;
                Debug.Log("BRAXHORN_GLOSNIKI " + plik + " " + grupa + " " + pos.ToString("F1") + " membran " + mem.Count);
            }
            catch (Exception ex) { BraxRegion.Note("Bydgoszcz: kolumna " + plik + " DO POPRAWKI — " + ex.Message); }
        }
        // „Jak swoje przygłośniki, to ma być głośniej”: kolumny jako źródła dla liczenia głośności sali (blisko kolumny — pełna)
        foreach (var kv in doMuzyki)
        {
            var l = new List<Vector3>(kv.Key.glosniki ?? new Vector3[0]); l.AddRange(kv.Value);
            kv.Key.glosniki = l.ToArray();
        }
        Debug.Log("BRAXHORN_GLOSNIKI postawione " + licz + " z " + p);
        return licz;
    }
}
