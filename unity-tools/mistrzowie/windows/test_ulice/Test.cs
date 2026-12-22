using System; using System.Collections.Generic; using UnityEngine;
static class Test
{
    static bool Nachodzi(BraxUlice.Auto a, BraxUlice.Auto b)
    {
        Vector2 d = b.poz - a.poz; if (d.sqrMagnitude > 200f) return false; const float m = .12f;
        foreach (var o in new[] { a.kier, BraxUlice.Prawo(a.kier), b.kier, BraxUlice.Prawo(b.kier) })
        {
            float r = Mathf.Abs(Vector2.Dot(a.kier, o)) * (a.dl * .5f - m) + Mathf.Abs(Vector2.Dot(BraxUlice.Prawo(a.kier), o)) * (a.szer * .5f - m) + Mathf.Abs(Vector2.Dot(b.kier, o)) * (b.dl * .5f - m) + Mathf.Abs(Vector2.Dot(BraxUlice.Prawo(b.kier), o)) * (b.szer * .5f - m);
            if (Mathf.Abs(Vector2.Dot(d, o)) > r) return false;
        }
        return true;
    }
    static int Main(string[] arg)
    {
        int ile = arg.Length > 0 ? int.Parse(arg[0]) : 26; float godziny = arg.Length > 1 ? float.Parse(arg[1]) : 1.5f; var r = new System.Random(7); var u = new BraxUlice(); float t = 0f;
        // cykl świateł jak w mieście: osie na zmianę, przerwa dla pieszych
        u.zielone = (n, os) => { float c = (t + n * 7f) % 60f; bool rogi = n == 0 || n == 3 || n == 16 || n == 19; return rogi || (os == 0 ? c < 20f : c >= 27f && c < 47f); };
        var miejsca = new List<BraxUlice.Miejsce>(); foreach (var l in System.IO.File.ReadAllLines(arg.Length > 2 ? arg[2] : "miejsca.txt")) { var f = l.Split(' '); miejsca.Add(new BraxUlice.Miejsce { os = int.Parse(f[0]), c = float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), a = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture), strona = int.Parse(f[3]) }); }
        var zaj = new Dictionary<int, BraxUlice.Auto>(); var gdzie = new Dictionary<BraxUlice.Auto, int>(); var czek = new Dictionary<BraxUlice.Auto, float>(); int kursy = 0, zlych = 0; var czasy = new List<float>();
        for (int i = 0; i < ile; i++) { int m; do m = r.Next(miejsca.Count); while (zaj.ContainsKey(m)); var a = new BraxUlice.Auto { id = i, dl = 4.4f + (float)r.NextDouble() * .7f, szer = 1.95f, vmax = 10f + (float)r.NextDouble() * 3f }; a.poz = u.PozMiejsca(miejsca[m], out a.kier); zaj[m] = a; gdzie[a] = m; czek[a] = (float)r.NextDouble() * 40f; u.auta.Add(a); }
        // patrol i autobus na pętlach
        var stopy = new[] { new Vector3(685, 935, 0), new Vector3(1130, 845, 1), new Vector3(1130, 555, 1), new Vector3(1130, 180, 1), new Vector3(650, 70, 0), new Vector3(455, 70, 0), new Vector3(70, 240, 1), new Vector3(70, 500, 1), new Vector3(70, 845, 1), new Vector3(400, 594, 1), new Vector3(855, 650, 0), new Vector3(705, 330, 0) };
        for (int q = 0; q < 2; q++) { var pet = u.Petla(q == 0 ? new[] { 16, 17, 18, 19, 15, 11, 7, 6, 5, 4, 8, 12 } : new[] { 9, 13, 14, 15, 11, 10 }); u.DodajPrzystanki(pet, stopy); var b = new BraxUlice.Auto { id = 100 + q, dl = 12f, szer = 2.55f, vmax = 9.5f }; u.auta.Add(b); u.Ruszaj(b, pet); Console.WriteLine("pętla " + q + " " + pet.Dl + " m, przystanków " + pet.postoje.Count + ", skrzyżowań " + pet.w.Count); }
        u.dojechal = a => { if (a.id < 100) { kursy++; czasy.Add(a.odCzas); czek[a] = t + 5f + (float)r.NextDouble() * 50f; } };
        float dt = .05f; int klatki = (int)(godziny * 3600f / dt); var stoi = new Dictionary<BraxUlice.Auto, float>(); float najStoi = 0f; int przyst = 0; u.przystanek = (a, k) => przyst++; double sumV = 0; long nV = 0; var opis = "";
        for (int k = 0; k < klatki; k++)
        {
            t += dt; foreach (var a in u.auta) if (!a.jedzie && a.id < 100 && t > czek[a]) { int m; int prob = 0; do m = r.Next(miejsca.Count); while ((zaj.ContainsKey(m) || (u.PozMiejsca(miejsca[m], out _) - a.poz).magnitude < 60f) && ++prob < 200); var tr = u.Wyznacz(miejsca[gdzie[a]], miejsca[m]); if (tr == null) { zlych++; czek[a] = t + 5f; continue; } zaj.Remove(gdzie[a]); zaj[m] = a; gdzie[a] = m; a.odCzas = 0f; u.Ruszaj(a, tr); }
            u.Jedz(dt);
            foreach (var a in u.auta) if (a.jedzie) { sumV += a.v; nV++; if (a.v < .1f && !a.naPostoju) { stoi.TryGetValue(a, out float s); stoi[a] = s + dt; if (s > 120f && s - dt <= 120f && Environment.GetEnvironmentVariable("ZATOR") != null) { Console.WriteLine("ZATOR t=" + t.ToString("F0") + " auto " + a.id + a.poz + " kier " + a.kier + " s=" + a.s.ToString("F0") + "/" + a.t.Dl.ToString("F0") + " rez=" + a.rez + " nw=" + a.nw + (a.nw < a.t.w.Count ? " węzeł " + a.t.w[a.nw].nr + " skret " + a.t.w[a.nw].skret + " stop " + a.t.w[a.nw].stop.ToString("F0") : "")); foreach (var b in u.auta) if (b != a && (b.poz - a.poz).magnitude < 40f) Console.WriteLine("    " + b.id + b.poz + " kier " + b.kier + (b.jedzie ? " J v=" + b.v.ToString("F1") : " P") + " rez=" + b.rez + (b.naPostoju ? " przystanek" : "") + (b.jedzie && b.nw < b.t.w.Count ? " węzeł " + b.t.w[b.nw].nr + " skret " + b.t.w[b.nw].skret : "") + (b.t != null ? " s=" + b.s.ToString("F0") : "")); }
                if (s > najStoi) { najStoi = s; opis = a.id + " @" + a.poz + " s=" + a.s + " rez=" + a.rez + " nw=" + a.nw + " t=" + t; } } else stoi[a] = 0f; }
            if (k % 4 == 0) for (int i = 0; i < u.auta.Count; i++) for (int j = i + 1; j < u.auta.Count; j++) if (Nachodzi(u.auta[i], u.auta[j])) { u.zderzenia++; if (u.zderzenia < 8) Console.WriteLine("ZDERZENIE t=" + t.ToString("F1") + " " + u.auta[i].id + u.auta[i].poz + (u.auta[i].jedzie ? "J" : "P") + " " + u.auta[j].id + u.auta[j].poz + (u.auta[j].jedzie ? "J" : "P") + " s=" + u.auta[i].s + "/" + u.auta[j].s + " rez " + u.auta[i].rez + "/" + u.auta[j].rez); }
        }
        Console.WriteLine("aut " + ile + "+2, kursów " + kursy + ", przystanków obsłużonych " + przyst + ", średnio " + (sumV / nV * 3.6).ToString("F1") + " km/h, najdłuższy postój " + najStoi.ToString("F0") + " s (" + opis + "), nachodzeń " + u.zderzenia + ", bez trasy " + zlych);
        return u.zderzenia == 0 && najStoi < 150f && zlych == 0 ? 0 : 1;
    }
}
