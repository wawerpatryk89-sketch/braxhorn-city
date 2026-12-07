using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// SZPITAL I KOMISARIAT POLICJI in Miasto Mistrzów, copied from Miasto R1 (owner 7.12.2026 18:25-18:26: "Szpital skopiował z
// miasta R1. Tam jest fajny szpital", "tak samo komisariat tam jest ... też możesz go wziąć, skopiować", "Dobra, ustalone.
// Bierz komisariat i szpital z miasta R1. Znaczy ... skopiuj, bo tam zostaw ... Tylko coś tam trochę zmieni, żeby troszeczkę
// inaczej to było ... że nie był taki sam"; 18:56 "Zrób to, co masz. Stację, szpital, policję").
//
// R1's own generator builds them here (BraxRegionTylyB.BudynkiZachodu, Assets/Editor/Claude/Region - not changed; R1 keeps
// its two): the glass curtain wall with fins, automatic doors, the hall with its desk (REJESTRACJA / DYŻURNY), the lift
// with every floor on its panel, the furnished floors (wards with beds, rehabilitation; the criminal department, the
// briefing room), WCs and the escape stair; the hospital's red cross on its crown. Its fronts face +z: both stand on the
// SOUTH side of road Z935 (north of the two hotels' plots), their fronts on the sidewalk's inner edge.
// Not the same as in R1 (what its public door lets a caller choose, and what can be changed after it has built):
//   - their sizes: R1's are both 28 x 17.5 m; here the hospital is 40 x 22 m, the police station 34 x 20 m;
//   - the colour of the facade's fins: R1's hospital light grey, its police navy; here the hospital's fins are white with a
//     green cast, the police station's graphite.
// The number of floors (hospital 4, police 3) and the floors' use are R1's - they are set inside its generator.
// R1's ground is 0.15 high, the city's sidewalk 0.16 x K = 0.207: one steps 5.7 cm down through the doors (a granite
// threshold closes the edge). Their footprints are cut out of the foundation (layout.SLUZBY_SITES).
// Not run in Unity when it was written.
public static class BraxChampionsSzpitalPolicja
{
    static float K => BraxClaudeOsiedle.K;
    // plan units: the fronts on the south sidewalk's inner edge of Z935; each building's west side
    public const float FrontZ = 918f, SzpitalX0 = 850f, PolicjaX0 = 1010f;
    // metres of the world (R1's generator works in them)
    public const float SzpitalSzer = 40f, SzpitalGleb = 22f, PolicjaSzer = 34f, PolicjaGleb = 20f;
    public const float PoziomR1 = .15f, ChodnikMiasta = .16f;                             // BraxRegionTylyB.YC; layout.PAVING_Y
    public static readonly Color LizenySzpitala = new Color(.84f, .92f, .88f), LizenyPolicji = new Color(.13f, .15f, .19f);
    public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";
    public static int Zbudowane;

    public static Rect Szpital => Rect.MinMaxRect(SzpitalX0 * K, FrontZ * K - SzpitalGleb, SzpitalX0 * K + SzpitalSzer, FrontZ * K);
    public static Rect Policja => Rect.MinMaxRect(PolicjaX0 * K, FrontZ * K - PolicjaGleb, PolicjaX0 * K + PolicjaSzer, FrontZ * K);
    static Vector4 Plan(Rect r) => new Vector4(r.xMin / K, r.yMin / K, r.width / K, r.height / K);

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        var g = new GameObject(Nazwa + " (z miasta R1, zmienione; owner 7.12) | Z935, strona południowa").transform; g.SetParent(parent, false);
        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł tekstur (unity-tools/claude/fetch_osiedle.py)";
        else
        {
            try { BraxRegionTylyB.BudynkiZachodu(null, g, Policja, Szpital); }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        }
        // R1's generator catches its own steps' errors: what stands is counted here
        var budynki = g.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Wieżowiec ") && t.GetComponentsInChildren<MeshRenderer>(true).Length > 0).ToList();
        if (brak == null && budynki.Count != 2) brak = "generator R1 postawił " + budynki.Count + " z 2 budynków (błąd w logu: BRAXHORN_MIASTO_B)";
        if (brak != null)
        {
            // the footprints are cut out of the foundation: nobody may fall through them
            BraxBuildQuality.Warn("DO POPRAWKI SZPITAL_POLICJA " + brak + " - na brakujących działkach sam trawnik miasta");
            if (!budynki.Any(t => t.name.Contains("SZPITAL"))) { var p = Plan(Szpital); BraxChampionsParkCentralny.TrawnikMiasta(g, "szpital: sam trawnik", "szpital_trawnik_zastepczy", p.x, p.y, p.z, p.w); }
            if (!budynki.Any(t => t.name.Contains("KOMISARIAT"))) { var p = Plan(Policja); BraxChampionsParkCentralny.TrawnikMiasta(g, "komisariat: sam trawnik", "komisariat_trawnik_zastepczy", p.x, p.y, p.z, p.w); }
        }
        Zbudowane = budynki.Count;
        // not the same as in R1: the fins' colour (their material is this building's own, named after it)
        int przemalowane = 0;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !m.name.Contains("lizeny")) continue;
                var kolor = m.name.Contains("SZPITAL") ? LizenySzpitala : m.name.Contains("KOMISARIAT") ? LizenyPolicji : m.color;
                if (m.color != kolor) { m.color = kolor; EditorUtility.SetDirty(m); przemalowane++; }
            }
        // the granite threshold along each front: the city's sidewalk ends on stone over R1's lower floor
        var granit = BraxChampionsPromenadeFurniture.Kerb;
        if (!granit) granit = BraxChampionsFoundation.SourceMaterial("sluzby_prog_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        foreach (var t in budynki)
        {
            var r = t.name.Contains("SZPITAL") ? Szpital : Policja;
            var prog = GameObject.CreatePrimitive(PrimitiveType.Cube); prog.name = "próg przy chodniku miasta (granit)"; prog.transform.SetParent(t, false);
            float y0 = PoziomR1 - .10f, y1 = ChodnikMiasta * K;
            prog.transform.position = new Vector3(r.center.x, (y0 + y1) * .5f, r.yMax - .03f);
            prog.transform.localScale = new Vector3(r.width, y1 - y0, .06f);
            prog.GetComponent<MeshRenderer>().sharedMaterial = granit;
        }
        Debug.Log("MISTRZOWIE_SZPITAL_POLICJA buildings=" + budynki.Count + "/2 hospital " + SzpitalSzer + "x" + SzpitalGleb + " m at plan x " + SzpitalX0 + " police " + PolicjaSzer + "x" + PolicjaGleb
                  + " m at plan x " + PolicjaX0 + " fronts on z " + FrontZ + " (Z935 south sidewalk) finsRepainted=" + przemalowane + " floor y " + PoziomR1 + " sidewalk y " + (ChodnikMiasta * K).ToString("F3"));
        return g;
    }
}
