// The region's sky (BraxChampionsSky, Unity-only importer code) for the tower preview: the same panorama and the same turn
// and exposure (test_wiezowce_20261116 keeps these equal to the real file).
public static class BraxChampionsSky
{
    public const string Slug = "sunflowers_puresky";
    public const string Source = "Assets/Source/Mistrzowie/Sky/" + Slug + "_4k.hdr";
    public const float Rotation = 100.8f, Exposure = .89f;
}
// the city's working lift (Assets/Claude/Runtime/BraxWinda.cs, a runtime MonoBehaviour): its serialised fields only
public sealed class BraxWinda : UnityEngine.MonoBehaviour
{
    public string nazwa = "WINDA";
    public UnityEngine.Transform kabina, kabinaL, kabinaP;
    public float[] pietraY = new float[0];
    public string[] pietraNazwy = new string[0];
    public bool[] uzytkowe = new bool[0];
    public UnityEngine.Transform[] przystanekL = new UnityEngine.Transform[0], przystanekP = new UnityEngine.Transform[0];
    public UnityEngine.Vector3[] wezwanie = new UnityEngine.Vector3[0];
    public UnityEngine.Vector2 szyb, wnetrze = new UnityEngine.Vector2(.9f, .9f);
    public float przesuw = .75f;
    public int start;
}
// the BRAXHORN helicopter (Assets/Mistrzowie/BraxChampionsHelikopter.cs) and the player's vehicle hook in its proxy mode
// (BraxChampionsCar.cs): runtime MonoBehaviours tied to the player - their serialised fields only
public sealed class BraxChampionsHelikopter : UnityEngine.MonoBehaviour
{
    public UnityEngine.Transform model, wirnikGlowny, wirnikOgonowy, fotel, wejscie;
    public BraxChampionsCar kamera;
    public string nazwa = "HELIKOPTER BRAXHORN";
    public float interactionRadius = 3.2f, worldScale = 1f, rotorRadius = 5.1f, skidHalfLength = 1.6f;
}
public sealed class BraxChampionsCar : UnityEngine.MonoBehaviour
{
    public BraxChampionsHelikopter helikopter;
}

// The tower generator supplies the customer positions and screens. Live bets run in Unity.
public sealed class BraxChampionsBukmacher : UnityEngine.MonoBehaviour
{
    public UnityEngine.Transform[] kasy;
    public UnityEngine.Renderer[] ekrany;
}
