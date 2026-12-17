using System;
using UnityEngine;

// The mesh dump does not import animated stage assets, streamed sound or the
// owner’s prefab garden. Report the omissions in the dump log, never in Unity.
public sealed class BraxChampionsPrivateAccess : MonoBehaviour
{
    public BraxChampionsSzafa drzwi;
    public Transform panel, wyjscie, oko, celKamery;
    public Bounds obszarRuchu;
}
public sealed class BraxChampionsPrivateSeats : MonoBehaviour
{
    public BraxSeat[] siedzenia;
}
public static partial class BraxChampionsCasinoT11
{
    static void ZielenT11() => BraxBuildQuality.Warn("Podgląd T11 pomija ogród z prefabów Flora32.");
}
public static partial class BraxChampionsKasynoSprzet
{
    public static void SalonNaglosnienie(Transform sala) =>
        BraxBuildQuality.Warn("Podgląd T11 pomija nagłośnienie salonu.");
    public static void SalonLoze(Transform g, float y) =>
        BraxBuildQuality.Warn("Podgląd T11 pomija modele lóż salonu.");
    static void PrivateOwnerAudio(Transform room, float floor) =>
        BraxBuildQuality.Warn("Podgląd T11 pomija sprzęt audio i muzykę w B2.");
    static void PrivateOwnerMusic(Transform room, float floor) { }
    static void PrivateOwnerPlaque(Transform room, float floor) =>
        BraxBuildQuality.Warn("Podgląd T11 pomija model tablicy B2.");
    static bool PrivateOwnerDanceSet(Transform room, float floor, out GameObject stage)
    {
        BraxBuildQuality.Warn("Podgląd T11 pomija scenę i animacje B2.");
        stage = null;
        return false;
    }
    static void PrivateOwnerShow(Transform room, float floor, GameObject stage, BraxSeat seat)
        => throw new NotSupportedException("Scena B2 wymaga Unity.");
}
public sealed class BraxChampionsBlisko : MonoBehaviour
{
    public float zasieg, zapas;
    public Renderer[] rendery;
}
public static class BraxRegion
{
    public static Bounds Bounds(GameObject model) => BraxMiastoAssety.Granice(model);
}
