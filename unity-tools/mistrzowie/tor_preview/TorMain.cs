using System;
using System.Globalization;
using UnityEngine;

// The quad track without Unity (owner 9.11 23:49: "od teraz renderowane zdjęcia przed buildem"): the site's geometry dumped
// for the three.js render, the centre line and the obstacles printed, the ground checked against the far land.
public static class TorMain
{
    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    public static void Main(string[] args)
    {
        var o = BraxChampionsTorKladow.Linia();
        if (args.Length > 0 && args[0] == "teren")
        {
            // the land's own lie and the site's ground on a grid (x0 x1 z0 z1 step): for laying a road or a car park
            float x0 = float.Parse(args[1], CultureInfo.InvariantCulture), x1 = float.Parse(args[2], CultureInfo.InvariantCulture);
            float z0 = float.Parse(args[3], CultureInfo.InvariantCulture), z1 = float.Parse(args[4], CultureInfo.InvariantCulture), d = float.Parse(args[5], CultureInfo.InvariantCulture);
            Console.WriteLine("PADDOCK_Y " + F(BraxChampionsTorKladow.PaddockY));
            for (float z = z1; z >= z0 - .01f; z -= d)
            {
                var sb = new System.Text.StringBuilder("z " + F(z) + ":");
                for (float x = x0; x <= x1 + .01f; x += d) sb.Append(" " + F(BraxChampionsTorKladow.Naturalna(x, z)) + "/" + F(BraxChampionsTorKladow.Grunt(x, z)));
                Console.WriteLine(sb.ToString());
            }
            return;
        }
        if (args.Length > 0 && args[0] == "profil")
        {
            // the centre line every 0.5 m: s, x, z, the base, the obstacles, the bank (for the jump check)
            using var w = new System.IO.StreamWriter("tor_profil.csv");
            w.WriteLine("s,x,z,tor,kr,w");
            for (int i = 0; i < o.N; i++) w.WriteLine(F(o.s[i]) + "," + F(o.x[i]) + "," + F(o.z[i]) + "," + F(BraxChampionsTorKladow.Tor(i, 0f)) + "," + o.kr[i].ToString("0.0000", CultureInfo.InvariantCulture) + "," + F(o.w[i]));
            foreach (var p in BraxChampionsTorKladow.Ulozone) { int ip = BraxChampionsTorKladow.Indeks(p.s0); Console.WriteLine("PRZESZKODA " + p.typ + " prosta=" + p.prosta + " s0=" + F(p.s0) + " h=" + p.h + " dl=" + F(p.dl) + " x=" + F(o.x[ip]) + " z=" + F(o.z[ip]) + " tx=" + F(o.tx[ip]) + " tz=" + F(o.tz[ip]) + " y=" + F(BraxChampionsTorKladow.Tor(ip, 0f))); }
            Console.WriteLine("TOR length=" + F(o.dlugosc) + " samples=" + o.N);
            // the race's line: the riding speed every 2 m from the gate (the AI's), the doubles jumped or rolled
            var pw = BraxChampionsTorKladow.ProfilWyscigu();
            using (var wr = new System.IO.StreamWriter("wyscig_profil.csv"))
            {
                wr.WriteLine("k,x,z,y,v_kmh,skok");
                for (int k = 0; k < pw.p.Length; k++) wr.WriteLine(k + "," + F(pw.p[k].x) + "," + F(pw.p[k].z) + "," + F(pw.p[k].y) + "," + F(pw.v[k] * 3.6f) + "," + (pw.skok[k] ? 1 : 0));
            }
            float vmin = float.MaxValue, vmax = 0f, czas = 0f; foreach (var v in pw.v) { vmin = Math.Min(vmin, v); vmax = Math.Max(vmax, v); czas += BraxChampionsTorKladow.KrokWyscigu / v; }
            Console.WriteLine("WYSCIG punkty=" + pw.p.Length + " meta=" + F(pw.sMety) + "m v=" + F(vmin * 3.6f) + ".." + F(vmax * 3.6f) + "km/h okrazenie_AI=" + F(czas) + "s");
            foreach (var d in pw.doubles) Console.WriteLine("WYSCIG " + d);
            return;
        }
        var root = new GameObject("preview tor").transform;
        BraxChampionsTorKladow.Zbuduj(root);
        MeshDump.Write("tor_geometry.json", root, BraxClaudeOsiedle.K, go => go.name.EndsWith(" LOD1") || go.name.EndsWith(" LOD2"));   // the tyres' near level only
        foreach (var gr in BraxChampionsOponyKladow.Piramidy) Console.WriteLine("OPONY " + gr.nazwa + " at " + F(gr.opony[0].p.x) + "," + F(gr.opony[0].p.y) + "," + F(gr.opony[0].p.z));
        foreach (var gr in BraxChampionsOponyKladow.Sciany) Console.WriteLine("OPONY " + gr.nazwa + " at " + F(gr.opony[0].p.x) + "," + F(gr.opony[0].p.y) + "," + F(gr.opony[0].p.z));
        foreach (var c in BraxChampionsZnakiToru.Pacholki) Console.WriteLine("PACHOLEK " + F(c.p.x) + "," + F(c.p.y) + "," + F(c.p.z) + " kier " + F(c.kier.x) + "," + F(c.kier.z));
        foreach (var z in BraxChampionsZnakiToru.Znaki) Console.WriteLine("ZNAK " + F(z.p.x) + "," + F(z.p.y) + "," + F(z.p.z) + " twarz " + F(z.twarz.x) + "," + F(z.twarz.z) + (z.lewo ? " lewo" : " prawo"));
        foreach (var m in BraxChampionsKlady.Miejsca) Console.WriteLine("KLAD " + m.napis + " at " + F(m.p.x / BraxClaudeOsiedle.K) + "," + F(m.p.y / BraxClaudeOsiedle.K) + "," + F(m.p.z / BraxClaudeOsiedle.K) + " yaw " + m.yaw);
        // PODGLAD_LED=<file.ppm>: the race board in the infield as it stands between races (BraxChampionsWyscig.Tablica's idle
        // rows and Maluj, copied line for line: the runtime file is not compiled here), for the Blender preview's '@led'
        var led = Environment.GetEnvironmentVariable("PODGLAD_LED");
        if (!string.IsNullOrEmpty(led))
        {
            var wy = root.gameObject.GetComponentsInChildren<BraxChampionsWyscig>(true)[0];
            const int TW = 192, TH = 96; var px = new Color32[TW * TH];
            Color32 Czern = new Color32(4, 4, 6, 255), Zloto = new Color32(255, 196, 48, 255), Bialy = new Color32(240, 244, 255, 255), Czerwony = new Color32(255, 52, 40, 255);
            var w = new System.Collections.Generic.List<string> { wy.okrazen + " OKRĄŻENIA · " + wy.rywale.Length + " RYWALI", "PODJEDŹ KŁADEM", "POD MASZYNĘ STARTOWĄ", "", "", "TWÓJ REKORD -" };
            var kol = new[] { Bialy, Bialy, Bialy, Bialy, Bialy, Zloto };
            BraxChampionsPiksele.Wypelnij(px, Czern);
            BraxChampionsPiksele.Srodek(px, TW, TH, "WYŚCIG BRAXHORN", TW / 2, TH - 18, 2, Zloto);
            BraxChampionsPiksele.Prost(px, TW, TH, 4, TH - 23, TW - 4, TH - 22, Czerwony);
            for (int i = 0; i < w.Count && i < 6; i++) BraxChampionsPiksele.Tekst(px, TW, TH, w[i], 6, TH - 34 - i * 11, 1, kol[i]);
            using (var f = new System.IO.FileStream(led, System.IO.FileMode.Create))
            {
                var hd = System.Text.Encoding.ASCII.GetBytes("P6\n" + TW + " " + TH + "\n255\n"); f.Write(hd, 0, hd.Length);
                for (int y = TH - 1; y >= 0; y--) for (int x = 0; x < TW; x++) { var c = px[y * TW + x]; f.WriteByte(c.r); f.WriteByte(c.g); f.WriteByte(c.b); }
            }
        }
        Console.WriteLine("DUMP tor length=" + F(o.dlugosc) + " triangles=" + BraxChampionsTorKladow.Trojkaty + " colliders=" + BraxChampionsTorKladow.Kolizje + " fence=" + BraxChampionsTorKladow.Ogrodzenie + " quads=" + Rec.Quads.Count);
    }
}
