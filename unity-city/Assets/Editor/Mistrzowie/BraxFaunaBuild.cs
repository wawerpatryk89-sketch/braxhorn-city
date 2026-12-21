using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxFaunaBuild
{
    const string Src = "Assets/Source/Mistrzowie/Fauna/";
    const string Out = "Assets/PlayableGenerated/Mistrzowie/Fauna";
    static float K => BraxClaudeOsiedle.K;

    public static void Postaw(Transform rig, Transform widz)
    {
        Physics.SyncTransforms();
        BraxChampionsMeshBatch.Folder(Out);
        void Dodaj(string id, Vector3 punkt, float r, int liczba, string prefix, string ruchy)
        {
            string nazwa = "Fauna | " + id;
            var zapis = rig.Cast<Transform>().FirstOrDefault(x => x.name == nazwa);
            if (zapis && Komplet(zapis.GetComponent<BraxFauna>(), liczba))
            {
                var dawny = zapis.GetComponent<BraxFauna>();
                var lista = SekwencjaProgramu(dawny, prefix, ruchy);
                if (dawny.program.SequenceEqual(lista) && dawny.widz == widz) return;
            }
            if (zapis) Object.DestroyImmediate(zapis.gameObject);
            var obiekt = new GameObject(nazwa);
            try
            {
                obiekt.transform.SetParent(rig, false);
                if (id == "Bocian" || id == "Bielik")
                {
                    float podpora = 1.1855f + (id == "Bocian" ? .246f : 0f);
                    punkt.y = Powierzchnia(punkt, punkt.y - podpora*K, .85f*K) + podpora*K;
                }
                else if (id != "Mewa" && id != "Labedz")
                    punkt.y = Powierzchnia(punkt, punkt.y, .32f*K);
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
            "Nest Nest Nest Nest TakeOff Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Land");
        Dodaj("Bielik", new Vector3(477.5f,3.3f+1.1855f,-117.25f)*K, 0f, 4, "Bielik",
            "Perch Perch Perch TakeOff Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Flight_Glide Land");
        float morze = BraxChampionsHorizon.SeaLevel;
        Dodaj("Labedz", new Vector3(188f,morze,-248f)*K, 5.2f, 1, "Cygnus", "Swim_Display");
        Dodaj("Mewa", new Vector3(531f,morze,-264f)*K, 12.5f, 8, "Mewa",
            "Swim Swim Swim TakeOff_Sea Flight_Glide Flight_Glide Land_Sea");
        // Wzgórze jest już w jednostkach Unity. Wschodnia łąka za ogrodzeniem, niezależna od pokazu.
        Dodaj("Byk", BraxChampionsDomWawerow.Wzgorze + new Vector3(51f,-.02f,97f), 6.2f, 7, "Byk",
            "LowerHead Graze Graze Graze Graze RaiseHead Walk_Bellow LowerHead Graze Graze RaiseHead Charge_Start Charge Charge Charge_Stop Walk_Bellow");
        var ptaki = rig.GetComponentsInChildren<BraxFauna>(true);
        // Kopie mają wspólne klipy, materiały i siatki, ale niezależne kości, czasy i trasy.
        void Stado(string typ, int numer, float x, float z, float h, float r, float faza)
        {
            var wzor = ptaki.FirstOrDefault(a => a.name == "Fauna | " + typ);
            if (!wzor) return;
            string nazwa = wzor.name + " " + numer;
            var poprzedni = ptaki.FirstOrDefault(a => a.name == nazwa);
            if (poprzedni && Komplet(poprzedni, wzor.biblioteka.Length)) return;
            if (poprzedni) Object.DestroyImmediate(poprzedni.gameObject);
            var f = Object.Instantiate(wzor, rig, false);
            f.name = nazwa;
            var punkt = new Vector3(x, h, z)*K;
            if (f.golab) punkt.y = Powierzchnia(punkt, punkt.y, .32f*K);
            f.transform.position = punkt;
            f.faza = faza;
            if (!f.golab) f.promien = r;
            if (typ == "Mewa" && h > morze)
            {
                // Ten klip zawiera już 3.033 m nad wodą.
                f.program = new[] { Array.FindIndex(f.biblioteka, a => a.klip.name == "Mewa_Flight_Glide") };
                f.stalyLot = true;
                f.glos.volume = 0f;
            }
        }
        Stado("Golab", 2, 138f, -133f, .16f, 0, .64f);
        Stado("Golab", 3, 232f, -133f, .16f, 0, .25f);
        Stado("Golab", 4, 237f, -136f, .16f, 0, .81f);
        Stado("Golab", 5, 414f, -136f, .16f, 0, .50f);
        Stado("Golab", 6, 527f, -133f, .16f, 0, .37f);
        Stado("Golab", 7, 533f, -135f, .16f, 0, .13f);
        Stado("Golab", 8, 648f, -134f, .16f, 0, .74f);
        Stado("Mewa", 2, 310f, -259f, morze, 10f, .35f);
        Stado("Mewa", 3, 145f, -195f, 10f, 25f, .1f);
        Stado("Mewa", 4, 265f, -201f, 12f, 31f, .61f);
        Stado("Mewa", 5, 387f, -193f, 9f, 27f, .39f);
        Stado("Mewa", 6, 501f, -201f, 14f, 34f, .83f);
        Stado("Mewa", 7, 613f, -195f, 10f, 25f, .21f);
        Stado("Labedz", 2, 200f, -252f, morze, 4.3f, .54f);
        BraxDebyMM.Postaw(rig, widz);
        var wszystkie = rig.GetComponentsInChildren<BraxFauna>(true);
        Debug.Log("BRAX_FAUNA modele=" + wszystkie.Length + "/23 klipy=" + wszystkie.SelectMany(x => x.biblioteka).Select(a => a.klip).Distinct().Count() + "/41");
    }

    internal static float Powierzchnia(Vector3 p, float y, float margines)
    {
        var z = new Vector3(p.x, y + margines, p.z);
        var hits = Physics.RaycastAll(z, Vector3.down, 2f*margines, ~0, QueryTriggerInteraction.Ignore);
        var grunt = hits.Where(h => h.normal.y > .8f).OrderByDescending(h => h.point.y).FirstOrDefault();
        if (grunt.collider) return grunt.point.y;
        BraxBuildQuality.Warn("DO POPRAWKI FAUNA | sprawdź powierzchnię przy " + p);
        return y;
    }

    static int[] SekwencjaProgramu(BraxFauna f, string prefix, string ruchy) =>
        ruchy.Split(' ').Select(s => Array.FindIndex(f.biblioteka, k => k.klip.name == prefix + "_" + s)).ToArray();

    static bool Komplet(BraxFauna f, int ile) =>
        f && f.enabled && f.widz && f.nosnik && f.kosc && f.cel && f.glos && f.promien > 0 &&
        f.biblioteka?.Length == ile && f.biblioteka.All(a => a != null && a.klip && a.klip.length > 0 && a.dzwiek) &&
        f.program != null && f.program.Length > 0 && f.program.All(n => n >= 0 && n < ile) &&
        f.nosnik.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.enabled && r.sharedMesh);

    public static void Sprawdz(Scene scene)
    {
        var fauna = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxFauna>(true)).ToArray();
        string[] typy = { "Argo", "Bruno", "Figo", "Golab", "Bocian", "Bielik", "Labedz", "Mewa", "Byk" };
        int[] ilosci = { 1, 1, 1, 8, 1, 1, 2, 7, 1 }, klipy = { 3, 3, 10, 1, 4, 4, 1, 8, 7 };
        for (int i = 0; i < typy.Length; i++)
        for (int n = 1; n <= ilosci[i]; n++)
        {
            string nazwa = "Fauna | " + typy[i] + (n > 1 ? " " + n : "");
            var f = fauna.SingleOrDefault(x => x.name == nazwa);
            if (!Komplet(f, klipy[i]) || !f.gameObject.activeInHierarchy || !f.nosnik.gameObject.activeSelf)
                throw new InvalidDataException("FAUNA brak modelu, ruchu lub głosu " + nazwa);
            if (typy[i] == "Bielik" && (!f.transform.Find("Komin") ||
                f.program.Count(j => f.biblioteka[j].klip.name == "Bielik_Flight_Glide") != 8))
                throw new InvalidDataException("Bielik | brak komina lub przelotu");
            if (typy[i] == "Bocian" && (!f.transform.Find("Gniazdo") || !f.transform.Find("Podstawa") ||
                f.program.Count(j => f.biblioteka[j].klip.name == "Bocian_Flight_Glide") != 10))
                throw new InvalidDataException("Bocian | brak gniazda lub lotu nad plażą");
        }
        if (fauna.Length != ilosci.Sum() || fauna.SelectMany(x=>x.biblioteka).Select(k=>k.klip).Distinct().Count() != 41)
            throw new InvalidDataException("FAUNA | powtórzone obiekty lub klipy");
        BraxDebyMM.Sprawdz(scene);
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
            Wstaw("BH_Gniazdo_Lite", go.transform).name = "Gniazdo";
            var podstawa = Wstaw("BH_Podstawa_Gniazda", go.transform);
            podstawa.name = "Podstawa";
            podstawa.transform.localPosition = Vector3.down * .246f;
        }
        if (id == "Bielik") Wstaw("BH_Komin", go.transform).name = "Komin";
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
        f.bocian = id == "Bocian";
        f.znak = Mathf.Sign(najdalej);
        f.program = SekwencjaProgramu(f, prefix, sekwencja);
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
