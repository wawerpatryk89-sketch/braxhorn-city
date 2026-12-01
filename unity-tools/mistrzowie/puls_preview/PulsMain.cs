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
                          " bays=" + BraxChampionsPuls.Miejsc + " balustradeBays=" + BraxChampionsPuls.Przesel + " lights=" + BraxChampionsPuls.Lampy +
                          " cabinets=" + BraxChampionsPuls.Kolumn + " movingCones=" + BraxChampionsPuls.Membran);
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
    // R1's LED floor is a shader (Braxhorn/NovaParkiet) the preview cannot run: it draws one frame of its programme from a
    // picture made by podglad_parkiet_led.py (PREVIEW_PICTURES/parkiet_led_podglad.png), unlit (black colour, the picture
    // as its own light), as the floor glows in the game
    public static int ParkietLedow;
    public static UnityEngine.Material ParkietLed(UnityEngine.Vector3 srodek, float plytka)
    { ParkietLedow++; return new UnityEngine.Material { name = "PULS efekty: parkiet_led", textured = true, picture = "parkiet_led_podglad.png", color = new UnityEngine.Color(0f, 0f, 0f), emission = new UnityEngine.Color(1f, 1f, 1f) }; }
}

// The hall's music and the cones that move with it are runtime components (BraxClaudeMuzyka, BraxChampionsMembrany): the
// preview only records what the generator gives them; the cones themselves are drawn at rest.
public class BraxClaudeMuzyka : UnityEngine.MonoBehaviour
{ public AudioClip utwor; public UnityEngine.Bounds wnetrze; public UnityEngine.Vector3[] glosniki = new UnityEngine.Vector3[0]; public float glosnosc = .5f, wygaszenie = 4f, szybkosc = .6f, zasiegZewn = 22f; }
public sealed class BraxChampionsMembrany : UnityEngine.MonoBehaviour
{ public UnityEngine.Behaviour muzyka; public UnityEngine.Transform[] membrany = new UnityEngine.Transform[0]; public float[] skok = new float[0]; public int[] pasmo = new int[0]; public float zasieg = 70f; }
