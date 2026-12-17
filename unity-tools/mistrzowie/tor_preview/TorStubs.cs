using UnityEngine;

// the quad track preview: the quads (an encrypted owner pack) and the runtime lap timer stand in
public class AudioClip : Object { }
public class TextAsset : Object { public string text = ""; }
// (the game's files the track's neighbours reach for, not part of the track: the bunker's car hall, the villa's wine wall and
// fountain - their packs and effects not in this preview; the far land with the photo panorama, as the game ships it)
public static class BraxChampionsStajniaAuta { public const string Paczka = "stajnia_auta"; public static bool Jest = false; public static bool Ma(string plik) => false; public static Vector2 Wymiar(string plik) => Vector2.zero; public static GameObject Postaw(Transform parent, string plik, Vector3 p, float yaw) => null; }
public static class BraxChampionsPanorama { public static bool ZeZdjecia => true; }
public static class BraxChampionsAlkohol { public static int Wzdluz(Transform parent, Vector3 a, Vector3 e, float wys, string miejsce, int co = 1) => 0; }
public static class BraxChampionsFontannaWoda { public static GameObject Misa(Transform parent, string nazwa, Vector3 c, float unit, float rMisy, float yMisy, float rCzaszy, float yCzaszy, float yDyszy, float wys) => null; }
public static class BraxCityMaterials { public const string ShaderName = "Braxhorn/CityStaticPBR"; }
public sealed class BraxChampionsTorCzas : MonoBehaviour { public Vector3[] punkty = new Vector3[0]; public float polSzerokosci; }
public sealed class BraxChampionsKladRywal : MonoBehaviour { public string imie, kolor; public int numer; public float umiejetnosc, pas, rozstawOsi; public Vector3 parking; public Quaternion parkingObrot; }
public sealed class BraxChampionsQuadPark : MonoBehaviour { public Transform obiekt; public Vector3[] bramki; public Material woda; public float skala,poziom; }
public sealed class BraxChampionsKlad : MonoBehaviour { }
public sealed class BraxChampionsQuadTerminal : MonoBehaviour
{
    public Vector3[] stanowiska; public BraxSeat[] krzesla; public float skala; public Transform obiekt;
}
public sealed class BraxChampionsObrotnica : MonoBehaviour { public BraxChampionsKlad klad; public Vector3 srodek; public float promien, stopniNaSekunde; }
public sealed class BraxChampionsBloto : MonoBehaviour { public Vector3[] srodek, wzdluz; public float[] polDl, polSzer; public Material pyl, grudki; public float K; }
public sealed class BraxChampionsWyscig : MonoBehaviour
{
    public Vector3[] punkty, lewo, sloty; public float[] vCel, szer; public bool[] skok; public float krok, dlugosc, sMety, polSzerokosci, K, strefaPromien; public int okrazen;
    public Quaternion kierunekStartu, belkaGora, belkaDol; public Transform[] belki; public BraxChampionsKladRywal[] rywale; public Renderer tablica; public Vector3 strefaStartu;
}
public sealed class BraxChampionsTelebim : MonoBehaviour { public Renderer[] ekrany; public float[] zasiegi; public Camera[] kamery; public Camera pokladowa; public BraxChampionsWyscig wyscig; public int szer, wys; public float klatek, ramka, ciecie; }
public sealed class BraxChampionsTablicaTop : MonoBehaviour { public Renderer ekran; public Material material; public Texture2D atlas; public TextAsset metryki; public Texture2D zdjecie; public Texture2D[] szablony; public float szer, wys; }
public static class BraxChampionsKlady
{
    public static readonly (string model, string kolor, string napis)[] Flota =
    {
        ("rancher", "czerwony", "KŁAD · CZERWONY"), ("rancher", "niebieski", "KŁAD · NIEBIESKI"), ("rancher", "bialy", "KŁAD · BIAŁY"),
        ("raptor", "limonkowy", "KŁAD · LIMONKOWY"), ("raptor", "pomaranczowy", "KŁAD · POMARAŃCZOWY"), ("raptor", "fioletowy", "KŁAD · FIOLETOWY"),
        ("apex","amber","APEX · BURSZTYN"), ("apex","frost","APEX · LÓD"), ("apex","red","APEX · KARMIN"),
        ("atlas","petrol","ATLAS · MORSKI"), ("atlas","sand","ATLAS · PIASKOWY"), ("atlas","slate","ATLAS · INDYGO"),
    };
    public static System.Collections.Generic.List<(string napis, Vector3 p, float yaw)> Miejsca = new System.Collections.Generic.List<(string, Vector3, float)>();
    // with a decrypted copy of the pack beside the run (Assets/Source/Prywatne/Miasto/pojazdy_klady_01): each part's .glb at its
    // pivot, the paint's colour map swapped in (a .png copy of it, PREVIEW_PICTURES = the run's folder)
    // a rival: the quad as above, its rider (the real builder, BraxChampionsKladZawodnik) on it
    public static BraxChampionsKladRywal PostawRywala(Transform parent, string model, string kolor, string imie, int numer, Vector3 p, float yaw,
                                                     Color stroj, Color akcent, float umiejetnosc, float pas, AudioClip wolne = null, AudioClip jazda = null)
    {
        var root = Postaw(parent, model, kolor, "RYWAL · " + imie, p, yaw);
        if (!root) { root = new GameObject("RYWAL · " + imie); root.transform.SetParent(parent, false); root.transform.position = p; root.transform.rotation = Quaternion.Euler(0f, yaw, 0f); }
        var r = root.AddComponent<BraxChampionsKladRywal>(); r.imie = imie; r.numer = numer; r.parking = p;
        return r;
    }
    public static GameObject Postaw(Transform parent, string model, string kolor, string napis, Vector3 p, float yaw, BraxChampionsTorCzas tor = null, AudioClip wolne = null, AudioClip jazda = null)
    {
        Miejsca.Add((napis, p, yaw));
        string baza = BraxMiastoAssety.Baza + "pojazdy_klady_01/", kat = baza + "katalog.json";
        if (!System.IO.File.Exists(kat)) return null;
        var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(kat));
        foreach (var m in doc.RootElement.GetProperty("modele").EnumerateArray())
        {
            if (m.GetProperty("model").GetString() != model) continue;
            string tex = null;
            foreach (var w in m.GetProperty("warianty").EnumerateArray()) if (w.GetProperty("kolor").GetString() == kolor) tex = baza + "_tekstury/" + w.GetProperty("tekstura").GetString() + ".png";
            var root = new GameObject("KŁAD | " + napis); root.transform.SetParent(parent, false); root.transform.position = p; root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float K = BraxClaudeOsiedle.K;
            foreach (var c in m.GetProperty("czesci").EnumerateArray())
            {
                var pv = c.GetProperty("pivot"); var piv = new Vector3(pv[0].GetSingle(), pv[1].GetSingle(), pv[2].GetSingle());
                string glb = baza + c.GetProperty("plik").GetString() + ".glb";
                var g = new GameObject(c.GetProperty("plik").GetString()); g.transform.SetParent(root.transform, false);
                g.transform.localPosition = piv * K; g.transform.localScale = Vector3.one * K;
                var pm = g.AddComponent<PreviewModel>(); pm.path = glb; (pm.min, pm.max) = GltfBounds.Read(glb);
                g.AddComponent<MeshRenderer>().sharedMaterial = new Material { name = "klad " + kolor, textured = true, picture = tex };
            }
            return root;
        }
        return null;
    }
}

// the classics' bunker's vehicles (an encrypted owner pack): with a decrypted copy beside the run
// (Assets/Source/Prywatne/Miasto/pojazdy_klasyki_01) each part's .glb at its pivot, its colour map (a .jpg)
public static class BraxChampionsKlasyki
{
    public const string Paczka = "pojazdy_klasyki_01";
    public static System.Collections.Generic.List<(string model, Vector3 p, float yaw)> Miejsca = new System.Collections.Generic.List<(string, Vector3, float)>();
    static string Baza => BraxMiastoAssety.Baza + Paczka + "/";
    public static bool Jest => System.IO.File.Exists(Baza + "katalog.json");
    static System.Text.Json.JsonElement? M(string model)
    {
        if (!Jest) return null;
        var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(Baza + "katalog.json"));
        foreach (var m in doc.RootElement.GetProperty("modele").EnumerateArray()) if (m.GetProperty("model").GetString() == model) return m.Clone();
        return null;
    }
    public static Vector2 Wymiar(string model) { var m = M(model); return m == null ? Vector2.zero : new Vector2(m.Value.GetProperty("dlugosc").GetSingle(), m.Value.GetProperty("szerokosc").GetSingle()); }
    public static string Typ(string model) => M(model)?.GetProperty("typ").GetString() ?? "";
    public static GameObject Postaw(Transform parent, string model, Vector3 p, float yaw, bool jezdny = true)
    {
        Miejsca.Add((model, p, yaw));
        var m = M(model); if (m == null) return null;
        float K = BraxClaudeOsiedle.K;
        var root = new GameObject("KLASYK | " + model); root.transform.SetParent(parent, false); root.transform.position = p * K; root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        string tex = Baza + "_tekstury/" + m.Value.GetProperty("kolor").GetString() + ".jpg";
        foreach (var c in m.Value.GetProperty("czesci").EnumerateArray())
        {
            var pv = c.GetProperty("pivot"); var piv = new Vector3(pv[0].GetSingle(), pv[1].GetSingle(), pv[2].GetSingle());
            string plik = c.GetProperty("plik").GetString(), glb = Baza + plik + ".glb";
            var g = new GameObject(plik); g.transform.SetParent(root.transform, false);
            g.transform.localPosition = piv * K; g.transform.localScale = Vector3.one * K;
            var pm = g.AddComponent<PreviewModel>(); pm.path = glb; (pm.min, pm.max) = GltfBounds.Read(glb);
            bool szklo = plik.Contains("szyby");
            g.AddComponent<MeshRenderer>().sharedMaterial = szklo ? new Material { name = "klasyk szyba", color = new Color(.05f, .06f, .07f) } : new Material { name = "klasyk " + model, textured = true, picture = tex };
        }
        return root;
    }
}

// Preview only. A single in-memory scene hosts the tor_preview geometry.
namespace UnityEngine.SceneManagement {
    public sealed class Scene {
        internal static readonly Scene Current = new Scene();
        public GameObject[] GetRootGameObjects() => GameObject.Registry.FindAll(o => !o.transform.parent).ToArray();
    }
}
namespace UnityEngine {
    public partial class GameObject {
        public SceneManagement.Scene scene => SceneManagement.Scene.Current;
        public bool activeInHierarchy => activeSelf && (!transform.parent || transform.parent.gameObject.activeInHierarchy);
    }
    public static class TorTransform {
        public static Vector3 InverseTransformDirection(this Transform t, Vector3 p) => Quaternion.Inverse(t.rotation) * p;
    }
}
public sealed class BraxChampionsKonsolaSalon : MonoBehaviour
{
    public string nazwa;
    public Vector3 tvLokal;
    public BraxTelewizor telewizorSalonu;
    public BraxSeat[] miejscaSalonu;
    public Vector3[] miejscaLokalne;
    public Transform pad, obudowa, pilot;
    public Renderer diodaKonsoli;
}
// These dependencies are external to the track profile, not rendered by the headless preview.
public static class BraxIsolaMontaz { public static void Zbuduj(Transform root) => throw new System.NotSupportedException("Poza profilem toru"); }
public static class BraxChampionsFlagi {
    public const string TorQuadow="tor_quadow",Miasto="miasto_mistrzow",Braxhorn="braxhorn";
    public static GameObject Flaga(Transform g,string label,string name,string fallback,Vector3 top,Vector3 fly,float bok,float unit,float wsp,float h) => null;
}
public static class BraxChampionsKomentatorToru {
    public static GameObject Zbuduj(Transform g,BraxChampionsTorCzas t,float y,float x0,float x1,float z,float my,float mz,float h,float mx) => null;
}
