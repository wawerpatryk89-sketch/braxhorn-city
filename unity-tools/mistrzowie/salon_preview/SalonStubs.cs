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
