using System;
using UnityEngine;

// The discotheque PULS without Unity: its geometry dumped for the three.js render (podglad_premium/puls.sh).
public static class PulsMain
{
    public static void Main(string[] args)
    {
        var root = new GameObject("preview puls").transform;
        BraxChampionsPuls.Zbuduj(root);
        MeshDump.Write("puls_geometry.json", root, BraxClaudeOsiedle.K);
        Console.WriteLine("DUMP puls triangles=" + BraxChampionsPuls.Trojkaty + " colliders=" + BraxChampionsPuls.Kolizje + " boxes=" + BraxChampionsPuls.Loz +
                          " bays=" + BraxChampionsPuls.Miejsc + " balustradeBays=" + BraxChampionsPuls.Przesel + " lights=" + BraxChampionsPuls.Lampy);
    }
}
