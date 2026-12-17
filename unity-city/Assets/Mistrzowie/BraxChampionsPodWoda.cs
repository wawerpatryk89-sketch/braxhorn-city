using System.Collections.Generic;
using UnityEngine;

// NURKOWANIE I WIDOK POD WODĄ w basenach Mistrzów (właściciel 16.11 07:33: "jak wejdę do wody, zanurkuję, to ma być woda
// po całym basenie"). One per aquapark (the generator puts it on the aquapark root).
// - NURKUJ (button over SKOK while swimming in a Mistrzowie pool; C / Ctrl on a keyboard): while held, the region's own water
//   zone (BraxChampionsPoolSwimVolume) hands the player a surface lowered by Glebokosc - the SHARED buoyancy of BraxGymPlayer
//   then carries the body down to the floor (the deep well of the lagoon: 4 m) and back up when let go. The shared
//   swimming code, animations and touch controls are not changed.
// - when the camera itself is under a pool's surface, a blue veil (Braxhorn/ChampionsPodWodaEkran) covers the screen and
//   joins the water body drawn by Braxhorn/ChampionsPoolVolume: under the water everything is water.
// - (owner 2.12 04:47 "woda ma być wodą, kurwa, a nie tylko naniesiona na górę. Jak zanurkujesz, ma być woda") under the
//   SEA's surface (a zone of BraxChampionsDnoMorza, basinId "morze") the water is all round the camera: the scene's fog
//   becomes the water (its colour, thick: the bed, the quay walls, the hulls, everything fades into the water with its
//   distance - 20-30 m of sight, as in a clear sea), the camera's background too (no sky past the far clip), the veil
//   lighter (the fog gives the depth, the veil the light from above); everything put back as it was out of the water.
public sealed class BraxChampionsPodWoda : MonoBehaviour
{
    public Material ekran;
    public Color morzeKolor = new Color(.05f, .27f, .33f);
    public float morzeGestosc = .045f;
    // the dive (world units the surface is lowered by): the floor stops the body long before
    public static float Glebokosc { get; private set; }
    public static bool Pod { get; private set; }
    // 5.12: the camera under the SEA's surface (the reef and its fish are drawn only then: BraxChampionsRafa)
    public static bool PodMorzem { get; private set; }
    internal static readonly List<BraxChampionsPoolSwimVolume> Strefy = new List<BraxChampionsPoolSwimVolume>();
    internal static float PlywaDo;
    const float W_Dol = 40f;

    static BraxChampionsPodWoda jedyny;
    GameObject zaslona; Camera dlaKamery; bool trzyma; GUIStyle st; float stRozmiar;
    MeshRenderer zaslonaR; Material ekranMorza;
    bool wMorzu, fogByl; Color fogKolor, tloByl; float fogGest; FogMode fogTryb; CameraClearFlags clearByl; Camera tloKam;

    void OnEnable() { if (!jedyny) jedyny = this; }
    void OnDisable() { if (jedyny == this) { jedyny = null; Glebokosc = 0f; Pod = false; PodMorzem = false; Morze(false, null); } if (zaslona) zaslona.SetActive(false); }

    bool Plywa => Time.time < PlywaDo;

    // the button: over SKOK in the column of CIOS (the same measures as the shared touch layout), screen pixels y up
    void Przycisk(out Vector2 srodek, out float r)
    {
        var g = BraxGui.BezpiecznyProstokat();
        var sa = new Rect(g.x, Screen.height - g.yMax, g.width, g.height);
        float s = Mathf.Min(Screen.width, Screen.height), k = BraxUstawienia.SkalaPrzyciskow;
        float m = s * .045f, gap = s * .024f * k, rC = s * .074f * k, rS = s * .056f * k;
        var cCios = new Vector2(sa.xMax - m - rC, sa.yMin + m + rC);
        var cSkok = cCios + new Vector2(Mathf.Cos(97f * Mathf.Deg2Rad), Mathf.Sin(97f * Mathf.Deg2Rad)) * (rC + gap + rS);
        r = rS * 1.05f;
        srodek = new Vector2(cCios.x, cSkok.y + rS + gap * 1.8f + r);
    }

    void Update()
    {
        if (jedyny != this) return;
        trzyma = false;
        if (Plywa)
        {
            Przycisk(out var c, out float r);
            float r2 = r * 1.25f * r * 1.25f;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled && (t.position - c).sqrMagnitude <= r2) trzyma = true;
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0) && ((Vector2)Input.mousePosition - c).sqrMagnitude <= r2) trzyma = true;
            if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) trzyma = true;
        }
        Glebokosc = trzyma ? W_Dol : 0f;
    }

    void LateUpdate()
    {
        if (jedyny != this) return;
        var cam = Camera.main;
        bool pod = false, morze = false;
        if (cam)
        {
            var p = cam.transform.position;
            foreach (var z in Strefy)
            {
                if (!z || !z.waterSurface) continue;
                if (!z.WObrysie(p)) continue;
                var b = z.Obszar;
                if (p.y >= z.waterSurface.position.y - .02f || p.y < b.min.y - 1f) continue;
                if (p.x < b.min.x - .5f || p.x > b.max.x + .5f || p.z < b.min.z - .5f || p.z > b.max.z + .5f) continue;
                pod = true; morze = z.basinId == "morze"; break;
            }
        }
        Pod = pod; PodMorzem = pod && morze;
        Morze(pod && morze, cam);
        var veil = pod && morze ? EkranMorza() : ekran;
        if (pod && veil)
        {
            if (!zaslona || dlaKamery != cam) Zaslona(cam);
            if (zaslonaR && zaslonaR.sharedMaterial != veil) zaslonaR.sharedMaterial = veil;
            if (!zaslona.activeSelf) zaslona.SetActive(true);
        }
        else if (zaslona && zaslona.activeSelf) zaslona.SetActive(false);
    }

    // the sea's veil: the pool's, half as dense (the fog does the depth)
    Material EkranMorza()
    {
        if (ekranMorza || !ekran) return ekranMorza ? ekranMorza : ekran;
        ekranMorza = new Material(ekran) { name = ekran.name + " (morze)" };
        foreach (var n in new[] { "_Top", "_Bottom" })
            if (ekranMorza.HasProperty(n)) { var c = ekranMorza.GetColor(n); c.a *= .5f; ekranMorza.SetColor(n, c); }
        return ekranMorza;
    }

    // under the sea: the fog is the water, the background the water's colour; out of it all as it was
    void Morze(bool w, Camera cam)
    {
        if (w == wMorzu) return;
        wMorzu = w;
        if (w)
        {
            fogByl = RenderSettings.fog; fogKolor = RenderSettings.fogColor; fogGest = RenderSettings.fogDensity; fogTryb = RenderSettings.fogMode;
            // ExponentialSquared: the region's own fog mode (its shader variants are in the build)
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = morzeKolor; RenderSettings.fogDensity = morzeGestosc;
            tloKam = cam;
            if (cam) { clearByl = cam.clearFlags; tloByl = cam.backgroundColor; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = morzeKolor; }
        }
        else
        {
            RenderSettings.fog = fogByl; RenderSettings.fogColor = fogKolor; RenderSettings.fogDensity = fogGest; RenderSettings.fogMode = fogTryb;
            if (tloKam) { tloKam.clearFlags = clearByl; tloKam.backgroundColor = tloByl; }
            tloKam = null;
        }
    }

    // a quad drawn straight in clip space by its shader: whole screen whatever the camera's field of view
    void Zaslona(Camera cam)
    {
        if (zaslona) Destroy(zaslona);
        dlaKamery = cam;
        zaslona = new GameObject("pod wodą: zasłona ekranu");
        zaslona.transform.SetParent(cam.transform, false);
        var mesh = new Mesh { name = "pod wodą" };
        mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        zaslona.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = zaslona.AddComponent<MeshRenderer>(); zaslonaR = r;
        r.sharedMaterial = ekran;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        zaslona.SetActive(false);
    }

    void OnGUI()
    {
        if (jedyny != this || !Plywa || Event.current.type != EventType.Repaint) return;
        Przycisk(out var c, out float r);
        var g = new Vector2(c.x, Screen.height - c.y);
        BraxGui.PrzyciskKolowy(g, r, null, trzyma, new Color(.20f, .62f, 1f, 1f));
        if (st == null || stRozmiar != r) { stRozmiar = r; st = BraxGui.Styl(Mathf.RoundToInt(r * .36f), true, TextAnchor.MiddleCenter); }
        BraxGui.Napis(new Rect(g.x - r, g.y - r, r * 2f, r * 2f), "NURKUJ", st, BraxGui.Biel);
    }
}
