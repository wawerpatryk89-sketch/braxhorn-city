// What the showroom's generator needs from Unity / the region, for the preview (the cars: the GLBs are placed by the render).
using System;
using UnityEngine;
public static class BraxChampionsCarBuilder
{
    public const string OwnerCar = "Assets/Source/Mistrzowie/Vehicles/car_rev.glb";
    internal static void ApplyCarPbr(GameObject copy) { }
    internal static void PlaceWheelsDown(GameObject copy, Transform root) { }
    internal static Bounds BoundsLocal(Transform parent) => throw new InvalidOperationException("preview: no car geometry");
}
public static class BraxChampionsKolekcjaAut { public const string Folder = "Assets/Source/Mistrzowie/Vehicles/"; }
public sealed class BraxChampionsObrot : MonoBehaviour { public Vector3 os = Vector3.up; public float stopniNaSekunde = 24f, zasieg = 80f; }
public sealed class Rigidbody : MonoBehaviour { public bool isKinematic, useGravity; }
// the configurator's runtime component: its fields only (the generator fills them)
public sealed class BraxChampionsKonfigurator : MonoBehaviour
{
    public string nazwa = "KONFIGURATOR", auto = ""; public float promien = 2.4f, szer = 6.6f, wys = 2.83f; public Transform ekran, samochod;
    public Rect[] pola = new Rect[0]; public string[] nazwy = new string[0]; public Color[] lakiery = new Color[0];
    public Renderer podglad; public Material[] podglady = new Material[0]; public Renderer[] nadwozie = new Renderer[0]; public int[] gniazda = new int[0];
    public Vector3 okoAuta, celAuta; public int wybrany;
    public BraxSeat[] siedziska = new BraxSeat[0]; public string[] felgiNazwy = new string[0]; public GameObject[] felgiGrupy = new GameObject[0];
    public Renderer[] felgaWlasna = new Renderer[0]; public Rect[] polaFelg = new Rect[0]; public int felga;
    public GameObject[] oponyGrupy = new GameObject[0]; public int[] cale = new int[0];
    public sealed class Model
    {
        public string nazwa, plik; public GameObject korzen; public Renderer[] nadwozie = new Renderer[0]; public int[] gniazda = new int[0];
        public Renderer[] felgaWlasna = new Renderer[0]; public GameObject[] felgiGrupy = new GameObject[0]; public GameObject[] oponyGrupy = new GameObject[0];
        public Renderer[] tablice = new Renderer[0]; public int[] tabliceGniazda = new int[0];
        public Renderer[] zaciski = new Renderer[0]; public int[] zaciskiGniazda = new int[0];
    }
    public TextAsset tablica;
    public Model[] modele = new Model[0]; public int model;
    public void UstawModel(int m, bool zaloz = true) { model = m; }
}
namespace UnityEngine
{
    public class TextAsset : Object { public byte[] bytes; }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0);
    }
}

public static class BraxSalonKolekcja
{
    public static void Wyczysc() { }
    public static GameObject Wczytaj(string id, string folder, Transform rama, bool konfigurator)
        => throw new InvalidOperationException("preview: owner models are placed by renderer");
    public static void Podlacz(Transform root, GameObject copy, string id) { }
}
