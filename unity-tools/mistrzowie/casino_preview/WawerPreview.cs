// Both casino and tower dumps keep the actual cashier and chip generator.
// GLB assemblies require Unity's named glTF nodes, absent from the bounds-only import.
using UnityEngine;

public sealed class BraxChampionsKasaWawer : MonoBehaviour
{
    public Transform[] okna, tace;
    public GameObject[] stosy;
    public int[] nominaly;
    public Texture2D awersy;
}

public static partial class BraxChampionsKasynoSprzet
{
    static void KasaDrzwi(Kasyno k, Vector3 c, Quaternion rot)
        => BraxBuildQuality.Warn("Podgląd T11 pomija model drzwi do kasy.");
    static void WawerGate(Kasyno k, Vector3 c, Quaternion rot)
        => BraxBuildQuality.Warn("Podgląd T11 pomija model bramki Wawer.");
    public static void SkrzydloWawer(Transform hinge, float side, float scale)
        => BraxBuildQuality.Warn("Podgląd T11 pomija model skrzydła drzwi wejściowych.");
}
