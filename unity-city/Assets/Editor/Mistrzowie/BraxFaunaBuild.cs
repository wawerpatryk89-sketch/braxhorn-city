using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class BraxFaunaBuild
{
    const string Src = "Assets/Source/Mistrzowie/Fauna/";
    const string Out = "Assets/PlayableGenerated/Mistrzowie/Fauna";
    static float K => BraxClaudeOsiedle.K;

    public static void Postaw(Transform rig, Transform widz)
    {
        if (rig.GetComponentInChildren<BraxFauna>(true)) return;
        BraxChampionsMeshBatch.Folder(Out);
        void Dodaj(string id, Vector3 punkt, float r, int liczba, string prefix, string ruchy)
        {
            var obiekt = new GameObject("Fauna | " + id);
            try
            {
                obiekt.transform.SetParent(rig, false);
                obiekt.transform.position = punkt;
                obiekt.transform.localScale = Vector3.one * K;
                Zbuduj(obiekt, widz, id, r, liczba, prefix, ruchy);
            }
            catch (Exception ex)
            {
                Object.DestroyImmediate(obiekt);
                BraxBuildQuality.Warn("DO POPRAWKI FAUNA " + id + " " + ex.Message);
            }
        }

        // Środek chodnika między tarasami gastronomii a linią palm. Poza ścieżką rowerową.
        Dodaj("Argo", new Vector3(215f,.16f,-134f)*K, 4.6f, 3, "Argo", "Walk_Look Walk_Look Run Walk_Look");
        Dodaj("Bruno", new Vector3(495f,.16f,-134f)*K, 4.2f, 3, "Bruno", "Walk_Look Run Walk_Look Walk_Look");
        Dodaj("Figo", new Vector3(340f,.16f,-134f)*K, 2.8f, 10, "Figo",
            "Idle Sit_Down Sit_Bark Stand_Up Play_Bow Jump Start_Run Run Run Walk Walk Walk");
        Dodaj("Golab", new Vector3(134f,.16f,-134f)*K, 0f, 1, "Columba", "Walk_Peck_Fly");
        // K1 i K6. Podstawa podpory wchodzi na 4 cm w płytę dachu.
        Dodaj("Bocian", new Vector3(102.5f,3.6f+1.1855f+.246f,-116.75f)*K, 0f, 4, "Bocian",
            "Nest Nest Nest Nest TakeOff Flight_Glide Land");
        Dodaj("Bielik", new Vector3(477.5f,3.3f+1.1855f,-117.25f)*K, 0f, 4, "Bielik",
            "Perch Perch Perch TakeOff Flight_Glide Land");
        float morze = BraxChampionsHorizon.SeaLevel;
        Dodaj("Labedz", new Vector3(188f,morze,-248f)*K, 5.2f, 1, "Cygnus", "Swim_Display");
        Dodaj("Mewa", new Vector3(531f,morze,-264f)*K, 12.5f, 8, "Mewa",
            "Swim Swim Swim TakeOff_Sea Flight_Glide Flight_Glide Land_Sea");
        // Wzgórze jest już w jednostkach Unity. Wschodnia łąka za ogrodzeniem, niezależna od pokazu.
        Dodaj("Byk", BraxChampionsDomWawerow.Wzgorze + new Vector3(51f,-.02f,97f), 6.2f, 7, "Byk",
            "LowerHead Graze Graze Graze Graze RaiseHead Walk_Bellow LowerHead Graze Graze RaiseHead Charge_Start Charge Charge Charge_Stop Walk_Bellow");
        var wszystkie = rig.GetComponentsInChildren<BraxFauna>(true);
        Debug.Log("BRAX_FAUNA modele=" + wszystkie.Length + "/9 klipy=" + wszystkie.Sum(x => x.biblioteka.Length) + "/41");
    }

    static GameObject Wstaw(string nazwa, Transform rodzic)
    {
        string plik = Src + nazwa + ".glb";
        AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceSynchronousImport);
        var wzor = AssetDatabase.LoadAssetAtPath<GameObject>(plik);
        if (!wzor) throw new InvalidDataException(plik);
        var go = Object.Instantiate(wzor, rodzic, false);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => !m || !m.shader || !m.shader.isSupported))
                throw new InvalidDataException("Materiał " + nazwa);
        return go;
    }

    static void Zbuduj(GameObject go, Transform widz, string id, float promien, int ile, string prefix, string sekwencja)
    {
        var f = go.AddComponent<BraxFauna>();
        f.widz = widz;
        f.dach = id == "Bocian" || id == "Bielik";
        f.golab = id == "Golab";
        if (id == "Bocian")
        {
            Wstaw("BH_Gniazdo_Lite", go.transform);
            Wstaw("BH_Podstawa_Gniazda", go.transform).transform.localPosition = Vector3.down * .246f;
        }
        if (id == "Bielik") Wstaw("BH_Komin", go.transform);
        f.nosnik = new GameObject("Tor").transform;
        f.nosnik.SetParent(go.transform, false);
        var model = Wstaw(id, f.nosnik);
        foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var a in model.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
        var wezly = model.GetComponentsInChildren<Transform>(true);
        foreach (var t in wezly) t.gameObject.isStatic = false;
        var skora = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
        if (!skora.sharedMesh || !skora.sharedMesh.HasVertexAttribute(VertexAttribute.Color))
            throw new InvalidDataException("Brak kolorów " + id);
        f.kosc = skora.bones.Single(b => b && b.name == "Root");
        skora.rootBone = f.kosc;
        skora.localBounds = new Bounds(Vector3.zero, Vector3.one * 6f);
        skora.updateWhenOffscreen = false;

        var klipy = AssetDatabase.LoadAllAssetsAtPath(Src + id + ".glb").OfType<AnimationClip>()
            .Where(c => c.length > 0 && !c.name.StartsWith("__preview__")).ToArray();
        if (klipy.Length != ile) throw new InvalidDataException("Klipy " + id + " " + klipy.Length + "/" + ile);
        var sciezki = klipy.SelectMany(c => AnimationUtility.GetCurveBindings(c)).Select(x => x.path)
            .Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray();
        if (sciezki.Length == 0) throw new InvalidDataException("Brak ścieżek " + id);
        f.cel = wezly.First(t => sciezki.All(p => t.Find(p))).gameObject;
        f.biblioteka = new BraxFauna.Ruch[ile];
        // Bruno ma skalę rodzica 0,746. Przelicz krok Root do przestrzeni toru,
        // bez skali K. Wysokość zostaje pod oryginalnym rodzicem.
        f.skalaKroku = f.nosnik.InverseTransformVector(f.kosc.parent.TransformVector(Vector3.right)).magnitude;
        float najdalej = 0;
        for (int i = 0; i < ile; i++)
        {
            var klip = Object.Instantiate(klipy[i]);
            string n = klipy[i].name.Split('|').Last().Trim();
            if (!n.StartsWith(prefix + "_")) throw new InvalidDataException(n);
            klip.name = n;
            klip.legacy = true;
            klip.wrapMode = WrapMode.ClampForever;
            string plik = Src + n + ".ogg";
            AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceSynchronousImport);
            var dzwiek = AssetDatabase.LoadAssetAtPath<AudioClip>(plik);
            if (!dzwiek || Mathf.Abs(klip.length - dzwiek.length) > .075f) throw new InvalidDataException(plik);
            string zapis = BraxZapisAssetu.Utworz(klip, Out + "/" + n + ".anim");
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(zapis);
            // Ostatni klucz, a nie czas zapętlonego odtwarzacza (wtedy jest już klatka 0).
            var krzywa = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(f.kosc, f.cel.transform), typeof(Transform), "m_LocalPosition.x"));
            float x = krzywa == null ? 0 : krzywa.Evaluate(0);
            float dx = krzywa == null ? 0 : (krzywa.Evaluate(c.length) - x) * f.skalaKroku;
            if (Mathf.Abs(x) > .002f) throw new InvalidDataException("Początek " + n);
            if (n == "Bruno_Run" && Mathf.Abs(Mathf.Abs(dx) - 6.9378f) > .003f)
                throw new InvalidDataException("Bruno krok = " + dx);
            if (Mathf.Abs(dx) > Mathf.Abs(najdalej)) najdalej = dx;
            f.biblioteka[i] = new BraxFauna.Ruch { klip = c, dzwiek = dzwiek, metry = Mathf.Abs(dx) };
        }
        if (Mathf.Abs(najdalej) < .1f) throw new InvalidDataException("Brak ruchu Root " + id);
        f.znak = Mathf.Sign(najdalej);
        f.program = sekwencja.Split(' ').Select(s => Array.FindIndex(f.biblioteka, k => k.klip.name == prefix + "_" + s)).ToArray();
        if (f.program.Any(i => i < 0)) throw new InvalidDataException("Sekwencja " + id);
        f.promien = promien > 0 ? promien :
            f.program.Sum(i => f.biblioteka[i].metry) * (f.golab ? 2f : 1f) / (2f * Mathf.PI);
        if (f.promien < .5f) throw new InvalidDataException("Promień " + id);
        f.biblioteka[f.program[0]].klip.SampleAnimation(f.cel, 0f);
        f.glos = f.nosnik.gameObject.AddComponent<AudioSource>();
        f.glos.playOnAwake = false;
        f.glos.spatialBlend = 1f;
        f.glos.dopplerLevel = 0;
        f.glos.rolloffMode = AudioRolloffMode.Linear;
        f.glos.volume = .42f;
        f.glos.minDistance = 1.5f * K;
        f.glos.maxDistance = 19f * K;
    }
}
