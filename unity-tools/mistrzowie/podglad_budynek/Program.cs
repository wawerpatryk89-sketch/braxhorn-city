// The bank's ACCEPTANCE PREVIEW (owner 8.12.2026 23:03: "Jak to normalne zdjęcie banku do akceptacji, inaczej się nie puszcza"):
// the same BraxChampionsBank.Zbuduj the game runs, on the shim (Shim.cs records what it places), written as podglad.json
// (the geometry by material, the day lights) and modele.json (the Poly Haven plants, the security camera) for render_blender.py.
// dotnet run -- <podglad.json> <modele.json> [bank|pod_mostem|zwirownia|tablica|ognisko|wypozyczalnia]   (from unity-city/, where the letter kits are)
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
        else if (scena == "zwirownia")
        {
            // 9.12 the old gravel pit in the quad track's forest, the track's ground and forest round it (KontekstToru)
            BraxChampionsZwirownia.Zbuduj(null);
            KontekstToru.Zbuduj();
            Console.WriteLine("ZWIROWNIA drzewa=" + KontekstToru.Drzewa() + " mlode w dole=" + BraxChampionsZwirownia.Mlodych + " komorki=" + BraxChampionsZwirownia.Komorek
                              + " dno=" + BraxChampionsZwirownia.Dno + " rampa=" + BraxChampionsZwirownia.DlugoscRampy + " droga do=" + BraxChampionsZwirownia.Koniec
                              + " zasieg x " + BraxChampionsZwirownia.Zasieg.x + ".." + BraxChampionsZwirownia.Zasieg.z + " z " + BraxChampionsZwirownia.Zasieg.y + ".." + BraxChampionsZwirownia.Zasieg.w);
        }
        else if (scena == "ognisko")
        {
            // 9.12 the beach fire at the beach's west end, on the beach's own sand (KontekstPlazy)
            BraxChampionsOgnisko.Zbuduj(null);
            KontekstPlazy.Zbuduj();
            Console.WriteLine("OGNISKO kamienie=" + BraxChampionsOgnisko.Kamienie + " klody=" + BraxChampionsOgnisko.Klody + " siedzen=" + BraxChampionsOgnisko.Siedzen + " plomieni=" + BraxChampionsOgnisko.Plomieni);
        }
        else if (scena == "wypozyczalnia")
        {
            // 9.12 the marina's rental of jet skis and boats, with the quay and the pontoons round it (KontekstMariny)
            BraxChampionsHarbour.Materials();
            BraxChampionsWypozyczalnia.Zbuduj(null);
            KontekstMariny.Zbuduj();
            Console.WriteLine("WYPOZYCZALNIA kamizelek=" + BraxChampionsWypozyczalnia.Kamizelek + " modele=" + BraxChampionsWypozyczalnia.Modeli + " siedziska=" + BraxChampionsWypozyczalnia.Siedzisk);
        }
        else if (scena == "tablica")
        {
            // 9.12 the TOP 10 board premium: its frames (the game's layout) and the board in the paddock with the track round it
            BraxChampionsZwirownia.Zbuduj(null);
            KontekstToru.Zbuduj();
            int drzew = KontekstToru.Drzewa();
            KontekstTablicy.Tablica();
            string kl = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(a[0])), "klatki.jsonl");
            Console.WriteLine("TABLICA klatki=" + KontekstTablicy.Klatki(kl, 30f, 0f, 24f, Environment.GetEnvironmentVariable("PODGLAD_BEZ_ZDJECIA") == null, Environment.GetEnvironmentVariable("PODGLAD_BEZ_SZABLONOW") == null) + " drzewa=" + drzew + " -> " + kl);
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
