using System;
using System.IO;
using System.Linq;
using Braxhorn.Arena.Editor;
using UnityEditor;
using UnityEngine;

public static class BraxObozCwiczeniaBudowa
{
    const string Input = "Assets/Source/Prywatne/Oboz/ExercisePoses/";
    const string Output = "Assets/PlayableGenerated/Oboz/ExerciseClips/";
    const float K = BraxObozZawodnik.K;

    public static void Podepnij(BraxObozSceneInfo info, BraxObozZawodnik brax, BraxGymPlayer gracz)
    {
        Physics.SyncTransforms();
        var lina = info.GetComponentInChildren<BraxObozLina>(true);
        var skakanka = info.GetComponentsInChildren<BraxObozTrainingStation>(true)
            .FirstOrDefault(st => st.label == "SKAKANKA");
        var drazek = info.GetComponentsInChildren<MeshCollider>(true)
            .FirstOrDefault(c => c.name == "horizontal_bar_1");

        if (lina)
        {
            var c = Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Lina, "OBOZ_LINA",
                lina.dol, PoziomMaty(lina.dol + Vector3.back * (.42f * K)), Vector3.forward);
            if (c) { c.limitLiny = lina.gora.y - .3f * K; lina.enabled = false; }
        }
        else BraxBuildQuality.Warn("OBÓZ: brak punktu liny.");

        if (drazek)
        {
            var b = drazek.bounds;
            var przod = b.size.x >= b.size.z ? Vector3.forward : Vector3.right;
            var ray = new Ray(new Vector3(b.center.x, b.max.y + K, b.center.z), Vector3.down);
            if (drazek.Raycast(ray, out var hit, b.size.y + K))
            {
                var chwyt = hit.point - Vector3.up * (.035f * K);
                Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Drazek, "OBOZ_DRAZEK",
                    chwyt, PoziomMaty(b.center - przod * (.6f * K)), przod);
            }
            else BraxBuildQuality.Warn("OBÓZ: środek drążka nie trafia w poprzeczkę.");
        }
        else BraxBuildQuality.Warn("OBÓZ: brak oryginalnego drążka horizontal_bar_1.");

        if (skakanka)
        {
            var miejsce = PoziomMaty(skakanka.transform.position);
            var c = Dodaj(info, brax, gracz, BraxObozCwiczenie.Rodzaj.Skakanka, "OBOZ_SKAKANKA",
                miejsce, miejsce, Vector3.forward);
            if (c)
            {
                var linaRuchoma = c.gameObject.AddComponent<LineRenderer>();
                linaRuchoma.useWorldSpace = true;
                linaRuchoma.positionCount = 25;
                linaRuchoma.startWidth = linaRuchoma.endWidth = .016f * K;
                linaRuchoma.sharedMaterial = BraxObozMaterials.Plain("cwiczenie-skakanka", new Color(.55f, .04f, .06f), .22f);
                linaRuchoma.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                linaRuchoma.enabled = false;
                c.skakanka = linaRuchoma;
            }
        }
        else BraxBuildQuality.Warn("OBÓZ: brak stanowiska skakanki.");
        Debug.Log("BRAXHORN_OBOZ_CWICZENIA aktywne=" + info.GetComponentsInChildren<BraxObozCwiczenie>(true).Length + "/3");
    }

    static Vector3 PoziomMaty(Vector3 p)
    {
        var ray = new Ray(new Vector3(p.x, 1.15f * K, p.z), Vector3.down);
        if (Physics.Raycast(ray, out var hit, 2f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            p.y = hit.point.y + .02f;
        else p.y = .1f * K;
        return p;
    }

    static BraxObozCwiczenie Dodaj(BraxObozSceneInfo info, BraxObozZawodnik brax, BraxGymPlayer gracz,
        BraxObozCwiczenie.Rodzaj rodzaj, string id, Vector3 punkt, Vector3 podejscie, Vector3 kierunek)
    {
        string input = Input + id + ".bytes";
        if (!File.Exists(input))
        {
            BraxBuildQuality.Warn("OBÓZ: brak pliku animacji " + id);
            return null;
        }
        Directory.CreateDirectory(Output);
        string path = Output + id + ".anim";
        var clip = ObozArenaImport.ImportAnimation(input, id);
        var zapisany = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (zapisany)
        {
            EditorUtility.CopySerialized(clip, zapisany);
            UnityEngine.Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(zapisany);
        }
        else { AssetDatabase.CreateAsset(clip, path); zapisany = clip; }

        var go = new GameObject(id);
        go.transform.SetParent(info.transform, false);
        go.transform.SetPositionAndRotation(podejscie, Quaternion.LookRotation(kierunek));
        var c = go.AddComponent<BraxObozCwiczenie>();
        c.rodzaj = rodzaj; c.brax = brax; c.gracz = gracz; c.klip = zapisany;
        c.punkt = punkt; c.podejscie = podejscie;
        return c;
    }
}
