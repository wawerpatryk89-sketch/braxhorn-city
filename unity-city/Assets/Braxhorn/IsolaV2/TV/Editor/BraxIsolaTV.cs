// Wstaw do Assets/Editor/Mistrzowie. Korzysta z BraxTelewizor z Miasta Mistrzów.
// Ta wersja nie wywołuje generatora katalogu i nie zapisuje sceny ani zasobów.
#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BraxIsolaTV
{
    const string Matryca = "ISOLA_BraxTV_Screen";
    const string Operacja = "ISOLA • montaż BRAXHORN VISION 85";
    const float Szerokosc = 1.8817316f, Wysokosc = 1.0584741f;

    [MenuItem("Tools/BRAXHORN/ISOLA/Podłącz TV z zaznaczonego wzorca")]
    static void ZMenu()
    {
        var para = Selection.gameObjects;
        if (para.Length != 2 || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Poza Play Mode zaznacz korzeń jednej ISOLI i obiekt działającego TV z komponentem BraxTelewizor w innej willi.");
            return;
        }
        int i = para[0].GetComponent<BraxTelewizor>() ? 0 : 1;
        var wzor = para[i].GetComponent<BraxTelewizor>();
        var willa = para[1-i].transform;
        try
        {
            var tv = Zamontuj(willa, wzor);
            Selection.activeGameObject = tv.gameObject;
            Debug.Log("ISOLA. Podłączono oryginalny BraxTelewizor. Sprawdź WŁĄCZ TV w Play Mode.", tv);
        }
        catch (Exception e) { Debug.LogException(e, willa); }
    }

    // Można wywołać po imporcie i ustawieniu jednej willi, przed podziałem sceny.
    // Wzorzec dostarcza wyłącznie oryginalne materiały, bez powiązania obiektów w grze.
    public static BraxTelewizor Zamontuj(Transform willa, BraxTelewizor wzor)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !willa ||
            EditorUtility.IsPersistent(willa) || !willa.gameObject.scene.isLoaded ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
            throw new InvalidOperationException("Wymagana instancja willi na otwartej scenie w Edit Mode.");
        if (!wzor || wzor.transform.IsChildOf(willa) || wzor.pion || !wzor.obraz ||
            !wzor.wylaczony || !wzor.obraz.HasProperty("_MainTex"))
            throw new InvalidOperationException("Wskaż inny działający telewizor poziomy z materiałami obraz i wylaczony oraz _MainTex.");

        var obiekty = willa.GetComponentsInChildren<MeshRenderer>(true);
        var ekrany = obiekty.Where(r => r.name == Matryca).ToArray();
        var kanapa = obiekty.FirstOrDefault(r => r.name.StartsWith("Sofa_Seduta", StringComparison.Ordinal));
        if (ekrany.Length != 1 || !kanapa)
            throw new InvalidOperationException("Zachowaj pojedynczy ISOLA_BraxTV_Screen i obiekt Sofa_Seduta w hierarchii willi.");
        var panel = ekrany[0];
        var t = panel.transform;
        var par = t.parent;
        if (!par || par == willa || kanapa.transform.IsChildOf(par))
            throw new InvalidOperationException("Matryca wymaga osobnego rodzica tylko dla TV. BraxTelewizor pomija kolidery całego rodzica.");
        if (!panel.enabled || !panel.gameObject.activeInHierarchy || panel.sharedMaterials.Length != 1 ||
            par.GetComponentInChildren<UnityEngine.Video.VideoPlayer>(true) ||
            par.GetComponentsInChildren<MonoBehaviour>(true).Any(x => x && x.GetType().Name == "BraxhornDevice"))
            throw new InvalidOperationException("Włącz osobny ekran z jednym materiałem i usuń demonstracyjny odtwarzacz z instancji TV.");

        var filtr = panel.GetComponent<MeshFilter>();
        var siatka = filtr ? filtr.sharedMesh : null;
        if (!siatka || siatka.subMeshCount != 1 || siatka.GetIndexCount(0) != 6 ||
            !siatka.HasVertexAttribute(VertexAttribute.TexCoord0))
            throw new InvalidOperationException("Ekran musi być wydzielonym prostokątem z dwóch trójkątów z UV0.");

        // Lokalne osie mogą się zmienić w importerze. Pomiar przed obrotem całej posesji.
        var b = siatka.bounds;
        var osie = new[] { Vector3.right, Vector3.up, Vector3.forward };
        var dl = new float[3];
        for (int a=0; a<3; a++) dl[a] = t.TransformVector(osie[a]).magnitude * b.size[a];
        var kolejnosc = Enumerable.Range(0,3).OrderBy(a => dl[a]).ToArray();
        int n = kolejnosc[0], v = kolejnosc[1], u = kolejnosc[2];
        float k = dl[u] / Szerokosc;
        if (t.TransformVector(osie[n]).sqrMagnitude < 1e-8f || k < .001f || dl[n] > .001f*k || Mathf.Abs(dl[v] - Wysokosc*k) > .003f*k ||
            Mathf.Abs(Vector3.Dot(t.TransformVector(osie[v]).normalized, Vector3.up)) < .999f ||
            (Mathf.Abs(k-1f) > .005f && Mathf.Abs(k-BraxClaudeOsiedle.K) > .005f))
            throw new InvalidOperationException("Sprawdź orientację i skalę matrycy 85 cali. Akceptowana jest skala 1 albo K gry.");
        var srodek = t.TransformPoint(b.center);
        var przod = t.TransformVector(osie[n]).normalized;
        float strona = Vector3.Dot(kanapa.bounds.center - srodek, przod);
        if (Mathf.Abs(strona) < .4f*k || Mathf.Abs(przod.y) > .001f)
            throw new InvalidOperationException("Nie można potwierdzić kierunku ekranu względem sofy.");
        if (strona < 0) przod = -przod;
        var obecne = par.GetComponentsInChildren<BraxTelewizor>(true);
        if (obecne.Length != 0)
            throw new InvalidOperationException("W tej obudowie jest już BraxTelewizor. Nie zmieniono istniejącego odbiornika.");

        Undo.IncrementCurrentGroup();
        int grupa = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Operacja);
        try
        {
            Undo.RecordObject(panel.gameObject, Operacja);
            Undo.RecordObject(panel, Operacja);
            GameObjectUtility.SetStaticEditorFlags(panel.gameObject, 0);
            panel.shadowCastingMode = ShadowCastingMode.Off;
            panel.receiveShadows = false;
            var tv = Undo.AddComponent<BraxTelewizor>(panel.gameObject);
            Undo.RecordObject(tv, Operacja);
            tv.obraz = wzor.obraz;
            tv.wylaczony = wzor.wylaczony;
            tv.pion = false;
            tv.start = 0;
            tv.maMiejsce = true;
            tv.srodekLokalny = b.center;
            tv.przodLokalny = t.InverseTransformDirection(przod).normalized;
            tv.zasieg = 14f*k;
            tv.zasiegPrzycisku = 3.2f*k;
            tv.wlaczony = false;
            panel.sharedMaterial = tv.wylaczony;
            if (!par.GetComponentsInChildren<Collider>(true).Any(c => c.enabled && !c.isTrigger && c.bounds.Intersects(panel.bounds)))
            {
                var kol = Undo.AddComponent<BoxCollider>(panel.gameObject);
                Undo.RecordObject(kol, Operacja);
                var size = b.size;
                size[n] = .02f*k / t.TransformVector(osie[n]).magnitude;
                kol.size = size;
                kol.center = t.InverseTransformPoint(srodek - przod * (.01f*k));
                ZapiszZmiane(kol);
            }
            if ((t.TransformPoint(tv.srodekLokalny) - panel.bounds.center).sqrMagnitude > .000025f ||
                Vector3.Dot(t.TransformDirection(tv.przodLokalny), przod) < .999f)
                throw new InvalidOperationException("Środek lub kierunek TV nie zgadza się z matrycą.");
            ZapiszZmiane(panel.gameObject);
            ZapiszZmiane(panel);
            ZapiszZmiane(tv);
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            Undo.CollapseUndoOperations(grupa);
            return tv;
        }
        catch
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(grupa);
            throw;
        }
    }

    static void ZapiszZmiane(UnityEngine.Object obiekt)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obiekt))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obiekt);
        EditorUtility.SetDirty(obiekt);
    }
}
#endif
