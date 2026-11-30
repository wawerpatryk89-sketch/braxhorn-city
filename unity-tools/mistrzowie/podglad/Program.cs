using System;
using UnityEngine;
public static class Program
{
    // the land round it (the track's hill, its forest floor), 2.5 m cells, the bunker's holes left out - only for the preview
    static void Teren(float x0, float x1, float z0, float z1)
    {
        var m = BraxChampionsFoundation.SourceMaterial("podglad_teren", "forest_floor", 2.14f, new Color(.66f, .63f, .58f)); float K = BraxClaudeOsiedle.K, k = 2.5f;
        for (float x = x0; x < x1; x += k)
            for (float z = z0; z < z1; z += k)
            {
                if (BraxChampionsBunkier.Dziura(x + k * .5f, z + k * .5f)) continue;
                float H(float a, float b) => BraxChampionsTorKladow.Grunt(a, b);
                Zapis.Quad(m, new Vector3(x, H(x, z), z) * K, new Vector3(x, H(x, z + k), z + k) * K, new Vector3(x + k, H(x + k, z + k), z + k) * K, new Vector3(x + k, H(x + k, z), z) * K);
            }
    }
    // dotnet run -- <co> <out.json> <klasyki dir> <bunker interior dir>
    public static int Main(string[] a)
    {
        Podglad.Klasyki = a.Length > 2 ? a[2] : ""; Podglad.Wnetrze = a.Length > 3 ? a[3] : "";
        var root = new GameObject("podglad");
        switch (a[0])
        {
            case "bunkier": BraxChampionsBunkier.Zbuduj(root.transform); Teren(-520f, -350f, 770f, 900f); break;
            default: Console.Error.WriteLine("unknown " + a[0]); return 2;
        }
        Zapis.Zapisz(a[1], BraxClaudeOsiedle.K);
        Console.WriteLine("PODGLAD " + a[0] + ": " + Zapis.Partie.Count + " materials, " + Zapis.Modele.Count + " models, " + Zapis.Swiatla.Count + " lights");
        return 0;
    }
}
