using UnityEngine;

// Preview only: the runtime door the PULS generator puts on the hall's doors (Assets/Claude/Runtime/BraxDrzwiAutomatyczne.cs).
public sealed class BraxDrzwiAutomatyczne : MonoBehaviour
{
    public Transform skrzydloL, skrzydloP;
    public float przesuw = 1.0f, zasieg = 2.6f;
    public string nazwa = "WEJŚCIE";
}

// (2.12 04:04) the real light show (BraxChampionsPulsEfekty) is compiled into the preview, so its ball, cans and fixtures
// are drawn; its runtime component and the audio importer are stand-ins (nothing moves, nothing plays in a picture)
namespace UnityEditor
{
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioCompressionFormat { PCM, Vorbis, ADPCM }
    public struct AudioImporterSampleSettings { public AudioClipLoadType loadType; public AudioCompressionFormat compressionFormat; public float quality; }
    public class AudioImporter : AssetImporter { public AudioImporterSampleSettings defaultSampleSettings; public bool loadInBackground; }
}
namespace UnityEngine
{
    public static class ColorUtility
    {
        static int B(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
        public static string ToHtmlStringRGB(Color c) => B(c.r).ToString("X2") + B(c.g).ToString("X2") + B(c.b).ToString("X2");
    }
}
public sealed class BraxChampionsPulsSwiatla : UnityEngine.MonoBehaviour
{
    public UnityEngine.Transform kula; public float obrotyNaMinute = 7f;
    public UnityEngine.Transform[] lasery = new UnityEngine.Transform[0], glowice = new UnityEngine.Transform[0], migacze = new UnityEngine.Transform[0];
    public UnityEngine.Light[] swiatla = new UnityEngine.Light[0]; public float bpm = 124f, zasieg = 48f;
    public UnityEngine.Vector3 srodekSali; public bool maSrodekSali;
    public UnityEngine.GameObject muzyka; public float[] mapa; public float bpmMapy = 139.7f;
}
