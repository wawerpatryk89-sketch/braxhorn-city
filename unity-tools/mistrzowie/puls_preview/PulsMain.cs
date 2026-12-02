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
        if (Environment.GetEnvironmentVariable("PULS_POMIAR") == "1") Pomiar();
    }

    // (2.12 the triangle budget) one piece of each of the club's repeated things, its triangles per material
    static void Pomiar()
    {
        var t = typeof(BraxChampionsPuls); var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        void Jeden(string co, string metoda, params object[] a)
        {
            var b = new BraxChampionsMeshBatch(); var m = t.GetMethod(metoda, f);
            var pars = m.GetParameters(); var full = new object[pars.Length]; full[0] = b;
            for (int i = 1; i < pars.Length; i++) full[i] = i - 1 < a.Length ? a[i - 1] : pars[i].DefaultValue;
            m.Invoke(null, full);
            var parts = (System.Collections.IDictionary)typeof(BraxChampionsMeshBatch).GetField("parts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(b);
            var lista = new System.Collections.Generic.List<(string, int)>();
            foreach (System.Collections.DictionaryEntry e in parts)
            {
                var tl = (System.Collections.IList)e.Value.GetType().GetField("t").GetValue(e.Value);
                lista.Add((((Material)e.Key).name.Split('|')[0], tl.Count / 3));
            }
            lista.Sort((x, y) => y.Item2.CompareTo(x.Item2));
            Console.WriteLine("POMIAR " + co + " " + b.Triangles + "  " + string.Join(" ", lista.GetRange(0, Math.Min(5, lista.Count)).ConvertAll(x => x.Item1 + "=" + x.Item2)));
        }
        Jeden("stolik", "Stolik", new Vector3(700, 0, 120), Quaternion.identity, 1.084f, 1.084f, false, 2);
        Jeden("fotel_klubowy", "FotelKlubowy", new Vector3(700, 0, 120), Quaternion.identity);
        Jeden("hoker", "Hoker", new Vector3(700, 0, 120), Vector3.forward);
        Jeden("flaszka", "Flaszka", new Vector3(700, 0, 120), 1);
        Jeden("sofa_welur_3m", "SofaWelur", new Vector3(700, 0, 120), Quaternion.identity, 3f, true, true, true, false);
        Jeden("loza", "Loza", 10f, 0f, 14f, 90f, false, 1.084f, 1.084f, false);
        Jeden("kolumna_glowna", "Kolumna", 0, new Vector3(700, 3, 120), 0f, 0f, 1f, float.NaN);
        Jeden("kolumna_sub", "Kolumna", 1, new Vector3(700, 3, 120), 0f, 0f, 1f, float.NaN);
        Jeden("kolumna_gora", "Kolumna", 2, new Vector3(700, 3, 120), 0f, 0f, 1f, float.NaN);
        foreach (var (co, met, arg) in new (string, string, object[])[] {
            ("galeria1", "Galeria", new object[] { 1 }), ("galeria2", "Galeria", new object[] { 2 }), ("parter", "Parter", new object[0]), ("scena", "Scena", new object[0]),
            ("bar_lewy", "Bar", new object[] { false, 0f, 8.4f, 20.8f }), ("bartyl1", "BarTyl", new object[] { 5.4f, false }), ("schody", "Schody", new object[] { false }),
            ("korytarz", "Korytarz", new object[0]), ("szatnia", "Szatnia", new object[0]), ("toalety", "Toalety", new object[] { false }), ("zaplecze", "Zaplecze", new object[0]),
            ("pokoje", "PokojeObslugi", new object[0]), ("bryla", "Bryla", new object[0]) })
            try { Jeden(co, met, arg); } catch (Exception ex) { Console.WriteLine("POMIAR " + co + " ERR " + (ex.InnerException ?? ex).Message); }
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
