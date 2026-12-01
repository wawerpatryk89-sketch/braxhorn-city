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

// The light show (R1's BraxNovaEfekty on PULS's truss) is built from Unity meshes, shaders and a runtime component: it is not
// drawn by the preview, which only checks that the generator calls it.
public static class BraxChampionsPulsEfekty
{
    public static int Wywolan;
    public static void Zbuduj(UnityEngine.Transform root, UnityEngine.Vector3 kula, float srednica, UnityEngine.Bounds sala, UnityEngine.Vector3[] lasery, UnityEngine.Vector3[] glowice,
                              UnityEngine.Vector3 cel, UnityEngine.Material czarny, UnityEngine.Light[] swiatla, float K)
    { Wywolan++; System.Console.WriteLine("PULS_EFEKTY (stub) lasery=" + lasery.Length + " glowice=" + glowice.Length + " swiatla=" + swiatla.Length + " kula=" + srednica); }
}
