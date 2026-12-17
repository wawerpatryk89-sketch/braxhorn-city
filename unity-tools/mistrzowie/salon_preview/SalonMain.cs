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
        BraxChampionsSalonAuto.PodgladGeometrii(root);
        MeshDump.Write("salon_geometry.json", root, BraxClaudeOsiedle.K);
        foreach (var e in BraxChampionsSalonAuto.Ekspozycja) Console.WriteLine("AUTO " + e.plik + " " + F(e.p.x) + " " + F(e.p.y) + " " + F(e.p.z) + " " + F(e.yaw) + " " + F(e.dlugosc));
        foreach (var p in BraxChampionsSalonAuto.Palmy) Console.WriteLine("PALMA " + F(p.x) + " " + F(p.y) + " " + F(p.z));
        Console.WriteLine("DUMP salon triangles=" + BraxChampionsSalonAuto.Trojkaty + " colliders=" + BraxChampionsSalonAuto.Kolizje + " bays=" + BraxChampionsSalonAuto.Miejsc + " lights=" + BraxChampionsSalonAuto.Lampy);
    }
}

// The preview exports geometry and placement anchors only. Unity still imports and validates every configured model.
public static partial class BraxChampionsSalonAuto
{
    public static void PodgladGeometrii(Transform parent)
    {
        var g = GeometriaSalonu(parent, out int k0);
        foreach (var a in Auta)
        {
            float y = a.pietro ? FFL1 + Podest : a.obrotnica ? FFL0 + TurnH : FFL0 + Podest;
            Ekspozycja.Add((a.plik, new Vector3(a.x, y + a.przeswit, a.z), a.yaw, a.dlugosc));
        }
        PalmyNaPlacu(g);
        Swiatla();
        BraxWnetrzaKit.Zapisz("mistrzowie_salon_auto");
        Kolizje = BraxWnetrzaKit.Kolizje - k0;
        Console.WriteLine("PREVIEW_GEOMETRY_ONLY car anchors, no Unity GLB import or gameplay validation");
    }
}
