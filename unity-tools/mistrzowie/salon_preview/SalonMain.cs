using System;
using System.Globalization;
using UnityEngine;

// The showroom BRAXHORN AUTO PREMIUM without Unity: its geometry dumped for the three.js render, the cars' places printed (the
// render puts the collection's GLBs there).
public static class SalonMain
{
    static string F(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);
    public static void Main(string[] args)
    {
        var root = new GameObject("preview salon").transform;
        BraxChampionsSalonAuto.Zbuduj(root);
        MeshDump.Write("salon_geometry.json", root, BraxClaudeOsiedle.K);
        foreach (var e in BraxChampionsSalonAuto.Ekspozycja) Console.WriteLine("AUTO " + e.plik + " " + F(e.p.x) + " " + F(e.p.y) + " " + F(e.p.z) + " " + F(e.yaw) + " " + F(e.dlugosc));
        foreach (var p in BraxChampionsSalonAuto.Palmy) Console.WriteLine("PALMA " + F(p.x) + " " + F(p.y) + " " + F(p.z));
        Console.WriteLine("DUMP salon triangles=" + BraxChampionsSalonAuto.Trojkaty + " colliders=" + BraxChampionsSalonAuto.Kolizje + " bays=" + BraxChampionsSalonAuto.Miejsc + " lights=" + BraxChampionsSalonAuto.Lampy);
    }
}
