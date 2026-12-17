// Runtime-only vessel behaviour and imported components are not executed by the .NET mesh recorder.
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    public enum RigidbodyInterpolation { None, Interpolate, Extrapolate }
    public enum CollisionDetectionMode { Discrete, Continuous, ContinuousDynamic, ContinuousSpeculative }
    public sealed class Rigidbody : Component { public float mass = 1f; public bool isKinematic, useGravity = true; public RigidbodyInterpolation interpolation; public CollisionDetectionMode collisionDetectionMode; }
}

public static class BraxChampionsPanorama { public static bool ZeZdjecia => true; }
public static class BraxChampionsWater { public const float RungPitch = .3433f; }

public static class BraxChampionsSilnikiLodzi
{
    public static int Ustawione, Brak;
    public static void Ustaw(BraxVessel vessel, int miejsce) { }
}
public static class BraxChampionsJacht
{
    public static bool Uzbroj(GameObject model, Transform root, BraxVessel vessel) => false;
}
public static class BraxChampionsOgnisko
{
    public static void Zbuduj(Transform root) => Debug.Log("PREVIEW | Ognisko wymaga Unity.");
}
public static class BraxPromenadaMontaz
{
    public static void Ratownictwo(Transform city, Transform wieza) => Debug.Log("PREVIEW | Modele ratownictwa wymagają Unity.");
}
public static partial class BraxChampionsHarbour
{
    public static int Wycieczkowce02, Wycieczkowce02Brak, NazwyWycieczkowcow02, Baseny02, Trapy02, Dyskoteki02,
        Plytki02, Lody02Wycieczkowcow, Stale02Wycieczkowcow;

    // Read only real hulls. The geometry recorder does not import the navigation screens, audio or deck games.
    [Serializable] sealed class Flota { public Statek[] ships; }
    [Serializable] sealed class Statek { public string id, model; public float length, width, offsetX, offsetZ; }

    static int WstawV6(Transform boats, BraxChampionsFoundation.Berth[] miejsca)
    {
        const string folder = "Assets/Braxhorn/FlotaV6/";
        var ships = JsonUtility.FromJson<Flota>(File.ReadAllText(folder + "FlotaV6.json")).ships;
        if (ships.Length != 13 || ships.Select(s => s.id).Distinct().Count() != 13 ||
            ships.Select(s => s.model).Distinct().Count() != 13)
            throw new InvalidDataException("PREVIEW | Niespójny wykaz floty V6.");
        foreach (var ship in ships)
        {
            var bay = miejsca.Single(b => b.id == ship.id);
            if (bay.model != ship.model || Math.Abs(bay.length - ship.length) > .001f ||
                Math.Abs(bay.width - ship.width) > .001f)
                throw new InvalidDataException("PREVIEW | Niezgodne stanowisko " + ship.id);
            var path = folder + ship.model + ".glb";
            if (!File.Exists(path)) throw new FileNotFoundException("PREVIEW | Brak modelu " + path);
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var root = new GameObject(ship.id + " | " + bay.kind + " | " + ship.model + " V6").transform;
            root.SetParent(boats, false);
            root.SetPositionAndRotation(new Vector3(bay.x, WaterLevel, bay.z) * K, Quaternion.Euler(0, bay.yaw, 0));
            var t = UnityEngine.Object.Instantiate(model, root, false).transform;
            t.localPosition = new Vector3(ship.offsetX, 0, ship.offsetZ) * K;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * K;
        }
        return ships.Length;
    }

    static void StanowiskoPolicji(Transform boats, Transform port, BraxChampionsFoundation.Pier[] piers) =>
        throw new NotSupportedException("PREVIEW | Montaż P-01 wymaga pakietu Unity.");
}

public static class BraxChampionsInfrastructure
{
    public sealed class StreetLamp { public float x, z, dx, dz; public string kind; }
}
public sealed class BraxChampionsLatarnie : MonoBehaviour
{
    public GameObject[] swiatla;
    public Material dzien, noc;
    public Renderer[] klosze;
}
