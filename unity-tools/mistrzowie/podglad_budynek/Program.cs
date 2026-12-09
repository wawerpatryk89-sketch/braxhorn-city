// The bank's ACCEPTANCE PREVIEW (owner 8.12.2026 23:03: "Jak to normalne zdjęcie banku do akceptacji, inaczej się nie puszcza"):
// the same BraxChampionsBank.Zbuduj the game runs, on the shim (Shim.cs records what it places), written as podglad.json
// (the geometry by material, the day lights) and modele.json (the Poly Haven plants, the security camera) for render_blender.py.
// dotnet run -- <podglad.json> <modele.json> [bank|pod_mostem]   (from unity-city/, where the letter kits are)
// pod_mostem (9.12): the place under the railway viaduct, with the railway and the land round it as context (KontekstKolei);
// the night lights go to <podglad.json>.noc.json for the night views.
using System;
using System.IO;
using System.Linq;
using UnityEngine;
public static class Program
{
    public static int Main(string[] a)
    {
        string scena = a.Length > 2 ? a[2] : "bank";
        if (scena == "pod_mostem")
        {
            BraxChampionsPodMostem.Zbuduj(null);
            var kb = new BraxChampionsMeshBatch(); KontekstKolei.Zbuduj(kb); kb.Build(null, "kontekst kolei", "", false, BraxClaudeOsiedle.K);
        }
        else BraxChampionsBank.Zbuduj(null);
        File.WriteAllText(a[0] + ".noc.json", "[" + string.Join(",", Shim.Nocne.Select(l =>
        {
            var p = Swiat.Punkt(l.gameObject.transform, Vector3.zero);
            return "{\"p\":[" + p.x + "," + p.y + "," + p.z + "],\"i\":" + l.intensity + ",\"r\":" + l.range + ",\"c\":[" + l.color.r + "," + l.color.g + "," + l.color.b + "]}";
        })) + "]");
        foreach (var go in GameObject.Wszystkie.ToList())
        {
            var l = go.GetComponent<Light>(); if (l == null || Shim.Nocne.Contains(l)) continue;
            var w = new GameObject("swiatlo"); var lw = w.AddComponent<Light>(); lw.intensity = l.intensity; lw.range = l.range; lw.color = l.color;
            w.transform.position = Swiat.Punkt(go.transform, Vector3.zero); Zapis.Swiatla.Add(lw);
        }
        Zapis.Zapisz(a[0], BraxClaudeOsiedle.K);
        File.WriteAllText(a[1], "[" + string.Join(",", Shim.Modele.Select(m =>
        {
            var p = Swiat.Punkt(m.o.transform, Vector3.zero); var q = Swiat.Obrot(m.o.transform); var s = m.o.transform.localScale;
            return "{\"src\":\"" + m.src + "\",\"name\":\"" + m.o.name.Replace("\"", "'") + "\",\"p\":[" + p.x + "," + p.y + "," + p.z + "],\"q\":[" + q.x + "," + q.y + "," + q.z + "," + q.w + "],\"s\":" + s.x + "}";
        })) + "]");
        Console.WriteLine("PODGLAD_" + scena.ToUpperInvariant() + " partie=" + Zapis.Partie.Count + " swiatla=" + Zapis.Swiatla.Count + " modele=" + Shim.Modele.Count + " letters=" + BraxChampionsLetters3D.Texts + " missing=" + BraxChampionsLetters3D.Missing);
        return 0;
    }
}
