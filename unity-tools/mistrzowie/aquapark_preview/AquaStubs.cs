// Runtime parts used by the aquapark (Unity only): the preview records their configuration fields.
using UnityEngine;
public class BraxSwimmingZone : MonoBehaviour { public Transform waterSurface; public bool allowsSwimming = true; public string basinId; }
public sealed class BraxChampionsPoolSwimVolume : BraxSwimmingZone { }
public sealed class BraxChampionsPodWoda : MonoBehaviour { public Material ekran; }
public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
public class BraxClaudeTrawaDane : ScriptableObject { public Vector4[] kepy; public float[] y; public float wysokosc, granicaLaki; }
public class BraxClaudeTrawa : MonoBehaviour { public BraxClaudeTrawaDane dane; public Mesh siatka; public Material material; public float kawalek, zasiegMurawy, zasiegLaki; }
public sealed class BraxChampionsZjezdzalnia : MonoBehaviour
{
    public string nazwa; public Vector3[] trasa = new Vector3[0], normalne = new Vector3[0]; public Vector3 start, wyjscie;
    public float zasieg, g, tarcie, vStart, vMin, vMax, lezenie; public BraxSeat siedzisko; public Transform plusk;
    public BraxChampionsPlusk chlup; public float tafla;
}
public sealed class BraxChampionsPlusk : MonoBehaviour { public Material woda; public float unit = 1.2944f, sila = 1f; }
// the rigged walkers are Unity-only (skinned meshes, legacy clips): the preview keeps their routes
public static class BraxChampionsPostacie
{
    public static readonly System.Collections.Generic.List<Vector3[]> Routes = new System.Collections.Generic.List<Vector3[]>();
    public static int Aquapark(Transform root, System.Collections.Generic.IList<Vector3[]> trasy) { Routes.AddRange(trasy); return trasy.Count; }
}
// the region's looping 3D water sound (R1 runtime): the preview records only its settings
public sealed class BraxZrodloPetli : MonoBehaviour { public string rodzaj = "woda"; public float glosnosc = .5f, zasieg = 30f; }
// the lazy river's drifting rings (Unity only): the preview records the loop and the rings
public sealed class BraxChampionsLeniwaRzeka : MonoBehaviour
{
    public Vector3[] petla = new Vector3[0], brzeg = new Vector3[0]; public Transform[] kola = new Transform[0]; public BraxSeat[] siedziska = new BraxSeat[0];
    public float predkosc, zasieg, siedzenie, kolysanie, polSzerokosci, pradGracza;
}

// The reflection settings match the city's 360° HDR sky. The recorder has no imported bottle prefabs.
public static class BraxChampionsSky
{
    public const string Source = "Assets/Source/Mistrzowie/Sky/sunflowers_puresky_4k.hdr";
    public const float Rotation = 100.8f, Exposure = .89f;
}
public static class BraxChampionsAlkohol
{
    public static bool Butelka(Transform parent, Vector3 p, float wys, int ktora, float yaw, string miejsce) => false;
}
