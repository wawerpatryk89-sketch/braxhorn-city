using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Pokaz = BraxChampionsPokazWawer;

// Generator wywoływany po oborze pod tym samym korzeniem wzgórza. GLB i OGG
// importuje Unity tylko w edytorze. Wszystkie powiązania pozostają w strefie domu.
public static class BraxChampionsPokazWawerBuild
{
    const string Zrodlo = "Assets/Source/Mistrzowie/RodeoByki/Wawer_Pokaz";
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/RodeoByki";
    const string Zapis = Folder + "/Wawer_Pokaz.anim";
    const float X = -51.45f, Z = 100f;
    static float K => BraxClaudeOsiedle.K;

    static void Sprawdz(bool warunek, string opis)
    {
        if (!warunek) throw new InvalidDataException("Rodeo Wawer — " + opis);
    }

    static Transform Kosc(Transform model, int numer)
    {
        string imie = "Wawer_Byk_" + numer.ToString("00");
        var byk = model.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == imie);
        Sprawdz(byk, "brakuje węzła " + imie);
        var root = byk.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == "Root");
        Sprawdz(root, "brakuje kości Root w " + imie);
        return root;
    }

    static void SprawdzKlatki(AnimationClip klip, GameObject os, Transform baza, Transform kierunek, Transform[] korzenie)
    {
        klip.SampleAnimation(os, 0);
        // Film ma +Z ku widzom, Unity +Z ku oborze. Importer może już zamienić
        // znak Z albo zamienić znak X. W drugim wypadku obracamy komplet o 180°.
        Vector3 Punkt(int i) => baza.InverseTransformPoint(korzenie[i].position);
        if (Punkt(0).x > Punkt(2).x)
            kierunek.localRotation = Quaternion.Euler(0, 180f, 0);
        void WDomu(float t, float tolerancja = .12f)
        {
            klip.SampleAnimation(os, t);
            for (int i = 0; i < 3; ++i)
            {
                Vector3 p = Punkt(i);
                Sprawdz(Mathf.Abs(p.x - (i - 1) * 3.8f) < tolerancja && Mathf.Abs(p.z - 23.6f) < .12f &&
                    Mathf.Abs(p.y) < .3f, "układ współrzędnych boksu " + (i + 1) + " przy t=" + t + ", Root " + p);
            }
        }
        WDomu(0f);
        WDomu(Pokaz.WOborze - Pokaz.DlugoscWstawki);
        WDomu(Pokaz.Dlugosc - Pokaz.DlugoscWstawki);
        WDomu(Pokaz.BoksPoWypasie, .35f); // trwa obrót wewnątrz boksu
        WDomu(Pokaz.KoniecSkrotu);
        var kosci = korzenie.SelectMany(t => t.GetComponentsInChildren<Transform>(true)).ToArray();
        void ZgodnePozy(float a, float b)
        {
            klip.SampleAnimation(os, a);
            var pozycje = kosci.Select(t => t.position).ToArray();
            var obroty = kosci.Select(t => t.rotation).ToArray();
            klip.SampleAnimation(os, b);
            for (int j = 0; j < kosci.Length; ++j)
                Sprawdz(Vector3.Distance(pozycje[j], kosci[j].position) < .025f &&
                        Quaternion.Angle(obroty[j], kosci[j].rotation) < 1.5f,
                    "nieciągłość animacji " + kosci[j].name + " w chwilach " + a + " i " + b);
        }
        ZgodnePozy(0, Pokaz.Dlugosc - Pokaz.DlugoscWstawki);
        ZgodnePozy(0, Pokaz.KoniecSkrotu);
        ZgodnePozy(25.5f, Pokaz.PoczatekFinalu);
        ZgodnePozy(28.5f, Pokaz.KoniecFinalu);
        ZgodnePozy(Pokaz.PoczatekWstawki, Pokaz.NoweAkcje);
        ZgodnePozy(Pokaz.PoczatekWstawki, Pokaz.KlipPodbicia);
        ZgodnePozy(Pokaz.PoczatekWstawki, Pokaz.KlipFlanki);
        ZgodnePozy(Pokaz.PoczatekWstawki, Pokaz.KoniecKlipu);
        ZgodnePozy(Pokaz.WypasA, Pokaz.WypasB);
        ZgodnePozy(Pokaz.WypasA, Pokaz.ZPastwiska);
        foreach (float t in new[] { Pokaz.WypasA, 15f, 23f, Pokaz.PoczatekPowrotu - Pokaz.DlugoscWstawki,
            1394f / 24f, 1409f / 24f, Pokaz.KoniecFinalu, Pokaz.NoweAkcje, 1623f / 24f, 1719f / 24f,
            1809f / 24f, 1839f / 24f, Pokaz.KlipPodbicia, 1911f / 24f, 1947f / 24f,
            1959f / 24f, Pokaz.KlipFlanki, 2079f / 24f, 2089f / 24f, Pokaz.KoniecKlipu })
        {
            klip.SampleAnimation(os, t);
            for (int i = 0; i < 3; ++i)
            {
                Vector3 p = Punkt(i);
                bool wypas = i == 1 || t == Pokaz.WypasA;
                Sprawdz(wypas ? p.z > 12f && p.z < 19f : p.x * p.x + p.z * p.z < 10f * 10f,
                    "niewłaściwe położenie byka z boksu " + (i + 1) + " w chwili " + t + " " + p);
            }
        }
        klip.SampleAnimation(os, 0f);
    }

    public static void Zbuduj(Transform wzgorze)
    {
        Sprawdz(wzgorze, "brak wzgórza");
        if (wzgorze.GetComponentInChildren<Pokaz>(true)) return;
        var obora = wzgorze.GetComponentInChildren<BraxChampionsObora>(true);
        Sprawdz(obora, "najpierw zbuduj oborę i trzy bramy");
        string glb = Zrodlo + ".glb", ogg = Zrodlo + ".ogg";
        string final = "Assets/Source/Mistrzowie/RodeoByki/Wawer_Final.ogg";
        Sprawdz(File.Exists(glb) && File.Exists(ogg) && File.Exists(final), "potrzebne są Wawer_Pokaz.glb, Wawer_Pokaz.ogg i Wawer_Final.ogg");
        AssetDatabase.ImportAsset(final, ImportAssetOptions.ForceSynchronousImport);
        var glosFinalu = AssetDatabase.LoadAssetAtPath<AudioClip>(final);
        Sprawdz(glosFinalu && Mathf.Abs(glosFinalu.length - Pokaz.Dlugosc - Pokaz.DodatkowyCzas) < .12f, "potrzebny dźwięk finału 79 s");
        AssetDatabase.ImportAsset(glb, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(ogg, ImportAssetOptions.ForceSynchronousImport);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
        var audio = AssetDatabase.LoadAssetAtPath<AudioClip>(ogg);
        var klipy = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<AnimationClip>()
            .Where(c => c.length >= Pokaz.KoniecKlipu - .002f).ToArray();
        Sprawdz(model && klipy.Length == 1, "importer glTF musi udostępnić model i jeden klip z 2164 próbkami");
        Sprawdz(audio && Mathf.Abs(audio.length - Pokaz.Dlugosc) < .12f, "potrzebny dźwięk pokazu 73 s");

        var baza = new GameObject("Dom Wawerów / pokaz trzech byków").transform;
        AnimationClip kopia = null;
        try
        {
            baza.SetParent(wzgorze, false);
            baza.localPosition = new Vector3(X, 0, Z);
            baza.localScale = Vector3.one * K;
            var kierunek = new GameObject("Osie filmu").transform;
            kierunek.SetParent(baza, false);
            var instancja = Object.Instantiate(model, kierunek, false);
            var skory = instancja.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Sprawdz(skory.Length == 3, "oczekiwano trzech szkieletów");
            foreach (var s in skory)
            {
                Sprawdz(s.sharedMesh && s.bones.Length == 34 && s.sharedMaterial &&
                    s.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),
                    "brak oryginalnego materiału, kolorów wierzchołków lub 34 kości");
                s.updateWhenOffscreen = false;
                // Własna ruchoma granica wokół Root zamiast zakresu całego przejazdu.
                s.rootBone = s.bones.First(b => b && b.name == "Root");
                // Zapas wokół Root na wszystkie fazy pokazu, po 3,50 m na każdą stronę.
                s.localBounds = new Bounds(Vector3.zero, Vector3.one * 7f);
            }
            // Kolejność fizyczna boksów od zachodu, inna niż numeracja w filmie.
            var korzenie = new[] { Kosc(instancja.transform, 1), Kosc(instancja.transform, 3), Kosc(instancja.transform, 2) };
            var modele = new[] { korzenie[0], korzenie[2], korzenie[1] }
                .Select(root => skory.Single(s => s.rootBone == root)).ToArray();
            // Wszystkie trzy siatki muszą przyjąć ten sam szkielet bez przebudowy materiału.
            var wzor = modele[0].bones.Select(b => b.name).ToArray();
            foreach (var modelByka in modele)
            {
                Sprawdz(modelByka.bones.Select(b => b.name).SequenceEqual(wzor) &&
                    wzor.Count(n => n == "Body") == 1, "niezgodna kolejność kości przy zamianie par");
                Sprawdz(modelByka.transform.parent && modelByka.transform.parent == modelByka.rootBone.parent.parent,
                    "siatka i szkielet wymagają wspólnego rodzica");
            }
            var sciezki = AnimationUtility.GetCurveBindings(klipy[0]).Select(x => x.path)
                .Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray();
            Sprawdz(sciezki.Length >= 3, "nie znaleziono ścieżek animacji");
            var korzen = instancja.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => sciezki.All(p => t.Find(p)));
            Sprawdz(korzen, "importer zmienił ścieżki szkieletów");
            foreach (var a in instancja.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var a in instancja.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            foreach (var t in instancja.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            kopia = Object.Instantiate(klipy[0]);
            kopia.name = Pokaz.NazwaKlipu;
            kopia.legacy = true;
            kopia.wrapMode = WrapMode.ClampForever;
            SprawdzKlatki(kopia, korzen.gameObject, baza, kierunek, korzenie);
            BraxChampionsMeshBatch.Folder(Folder);
            var zapis = AssetDatabase.LoadAssetAtPath<AnimationClip>(Zapis);
            if (zapis) EditorUtility.CopySerialized(kopia, zapis);
            else { AssetDatabase.CreateAsset(kopia, Zapis); zapis = kopia; kopia = null; }
            var anim = korzen.gameObject.AddComponent<Animation>();
            anim.playAutomatically = false;
            anim.AddClip(zapis, Pokaz.NazwaKlipu);
            anim.clip = zapis;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            var zrodlo = baza.gameObject.AddComponent<AudioSource>();
            zrodlo.playOnAwake = false;
            zrodlo.loop = false;
            zrodlo.clip = audio;
            zrodlo.spatialBlend = 1f;
            zrodlo.volume = .8f;
            zrodlo.minDistance = 16f * K;
            zrodlo.maxDistance = 60f * K;
            zrodlo.rolloffMode = AudioRolloffMode.Linear;
            zrodlo.dopplerLevel = 0f;
            var pokaz = baza.gameObject.AddComponent<Pokaz>();
            pokaz.obora = obora;
            pokaz.ruch = anim;
            pokaz.dzwiek = zrodlo;
            pokaz.korzenie = korzenie;
            pokaz.modele = modele;
            pokaz.final = glosFinalu;
            BraxWawerWidowniaBuild.Zbuduj(pokaz, baza);
            Debug.Log("MISTRZOWIE_WAWER_POKAZ byki=3 pary=6 arena=2 final=79 klasyk=73 powrot=64/58 obora=77.5/71.5 roleBoksow=A,C,B wypas=100-184 skrot=1177-1369 finalKlatki=1370-1586 noweAkcje=1587-2163 podbicie=1875-2019 flanka=2019-2163");
        }
        catch { Object.DestroyImmediate(baza.gameObject); throw; }
        finally { if (kopia) Object.DestroyImmediate(kopia); }
    }
}
