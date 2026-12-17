// Kod montażowy do Assets/Editor/Mistrzowie. Nie działa w grze samodzielnie.
// Wywołanie w generatorze po pozycjonowaniu i przed dzieleniem sceny.
#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class BraxChampionsWilleX1130AV
{
    const string Korpus = "Assets/PlayableGenerated/Mistrzowie/Meshes/WilleX1130/AV";
    const string Muzyka = "Assets/Claude/Audio/industrial_pulse_petla.ogg";
    const string Odbiornik = "X1130 | BRAXHORN TV";
    const string Wieza = "X1130 | BraxClaudeGrajek";
    const float Cale = 85f;
    // Zewnętrzna powierzchnia przedniej ściany to -front + 0.17 w lokalnym Z Unity.
    static readonly float[] Front = { 16f, 14.4f, 17.6f, 15.8f, 17.4f, 18.11f };

    public static void Zamontuj(Transform posesja, int numer, bool muzykaMiasta = true)
    {
        if (!posesja || numer < 1 || numer > Front.Length) throw new ArgumentException("Wymagana jedna posesja V01–V06.");
        string id = "X1130 V" + numer.ToString("00");
        BraxChampionsFoundation.Optional(id + " | TV", () => Telewizor(posesja, id));
        if (muzykaMiasta)
            BraxChampionsFoundation.Optional(id + " | muzyka", () => MuzykaWilli(posesja, numer, id));
    }

    static Transform Wezel(Transform root, string nazwa)
    {
        Transform jeden = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != nazwa) continue;
            if (jeden) throw new InvalidOperationException("Powtórzony węzeł " + nazwa + ". Podaj korzeń jednej posesji.");
            jeden = t;
        }
        if (!jeden || !jeden.gameObject.activeInHierarchy)
            throw new InvalidOperationException("Brak aktywnego węzła " + nazwa + ". Zachowaj puste węzły GLB.");
        var skala = Vector3.one * BraxClaudeOsiedle.K;
        if ((jeden.lossyScale - skala).sqrMagnitude > .000001f || (root.lossyScale - skala).sqrMagnitude > .000001f)
            throw new InvalidOperationException("Wymagana skala świata K na korzeniu i węźle " + nazwa + ".");
        return jeden;
    }

    static void Telewizor(Transform root, string id)
    {
        var punkt = Wezel(root, "TV_GAME");
        if (Vector3.Dot(punkt.up, Vector3.up) < .9999f)
            throw new InvalidOperationException("Pion TV_GAME musi być zgodny z pionem świata.");
        var poprzednie = punkt.GetComponentsInChildren<BraxTelewizor>(true);
        if (poprzednie.Length == 1 && punkt.Find(Odbiornik))
        {
            SprawdzTV(punkt, poprzednie[0]);
            return;
        }
        if (punkt.childCount != 0 || poprzednie.Length != 0 || punkt.GetComponent<Renderer>())
            throw new InvalidOperationException("TV_GAME zawiera już obiekt. Sprawdź go przed montażem.");
        var g = new GameObject(Odbiornik).transform;
        g.SetParent(punkt, false);
        // Katalog rysuje napis BRAXHORN domyślnie w K. Neutralny rodzic i unit=K
        // zapewniają identyczną skalę ekranu, obudowy, napisu i kolidera.
        float k = BraxClaudeOsiedle.K;
        g.localScale = Vector3.one / k;
        var m = new BraxChampionsMeshBatch();
        var c = new BraxKatalog.Ctx { m=m, root=g, cols=g, unit=k, inst=g };
        // Stopka w oryginale ma Z od -0.15 do +0.09. Jej środek trafia na TV_GAME.
        string opis = id + " salon TV";
        BraxKatalog.Tv(c, Vector3.forward * .03f, Vector3.forward, Cale, 0, true, opis);
        m.Build(g, opis + " | obudowa", Korpus, false, k);
        var ekrany = g.GetComponentsInChildren<BraxTelewizor>(true);
        if (ekrany.Length != 1 || !g.GetComponentInChildren<BoxCollider>(true))
            throw new InvalidOperationException("Brak pojedynczego TV z koliderem po wywołaniu BraxKatalog.Tv.");
        SprawdzTV(punkt, ekrany[0]);
        Debug.Log(id + " | TV_GAME | BraxTelewizor 85″ | ekran i kolider gotowe");
    }

    static void SprawdzTV(Transform punkt, BraxTelewizor tv)
    {
        if (!tv || !tv.enabled || tv.pion || !tv.maMiejsce || !tv.obraz || !tv.wylaczony || !tv.GetComponent<Renderer>())
            throw new InvalidOperationException("Niekompletny BraxTelewizor.");
        var cel = punkt.TransformPoint(new Vector3(0f, .13f + Cale * .0254f * .4903f * .5f, .03f));
        var srodek = tv.transform.TransformPoint(tv.srodekLokalny);
        var przod = tv.transform.TransformDirection(tv.przodLokalny).normalized;
        if ((srodek - cel).sqrMagnitude > .000025f || Vector3.Dot(przod, punkt.forward) < .9999f)
            throw new InvalidOperationException("Ekran nie pokrywa się z osią TV_GAME.");
        // Pierwsza akcja od gracza ma brzmieć WŁĄCZ TV.
        tv.wlaczony = false;
        var panel = tv.GetComponent<Renderer>();
        panel.sharedMaterial = tv.wylaczony;
        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(tv);
    }

    // Opcjonalna kontrola w Play Mode. Wywołać z graczem przy Television
    // po aktywacji koliderów, przed pierwszym użyciem w tej sesji.
    public static bool SprawdzWlacz(Transform posesja, Vector3 dojscieLokalne, Transform gracz)
    {
        if (!Application.isPlaying || !posesja || !gracz) return false;
        if ((posesja.InverseTransformPoint(gracz.position) - dojscieLokalne).sqrMagnitude > .25f * .25f) return false;
        var tv = Wezel(posesja, "TV_GAME").GetComponentInChildren<BraxTelewizor>(true);
        if (!tv || !tv.isActiveAndEnabled || tv.wlaczony) return false;
        Physics.SyncTransforms();
        return tv.Kontekst(gracz.position) == "WŁĄCZ TV";
    }

    static Bounds Bryla(Transform posesja, int nr)
    {
        // Współrzędne lokalne po imporcie glTFast. Oba piętra, bez podwórka.
        var min = new Vector3(-10.61f, 0f, -29.85f);
        var max = new Vector3( 10.61f, 7.48f, .17f - Front[nr-1]);
        var wynik = new Bounds(posesja.TransformPoint(min), Vector3.zero);
        for (int mask = 1; mask < 8; mask++)
            wynik.Encapsulate(posesja.TransformPoint(new Vector3((mask & 1) == 0 ? min.x : max.x,
                (mask & 2) == 0 ? min.y : max.y, (mask & 4) == 0 ? min.z : max.z)));
        return wynik;
    }

    static void MuzykaWilli(Transform root, int nr, string id)
    {
        var p = Wezel(root, "MUSIC_GAME");
        foreach (var skrypt in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!skrypt || skrypt.GetType().FullName != "Braxhorn.Coast.BraxhornHome") continue;
            var lista = new SerializedObject(skrypt).FindProperty("tracks");
            if (lista == null || lista.arraySize != 0)
                throw new InvalidOperationException("Opróżnij tracks w BraxhornHome albo wyłącz muzykaMiasta.");
        }
        if (root.GetComponentInChildren<BraxClaudeMuzyka>(true) || p.GetComponentInChildren<AudioSource>(true))
            throw new InvalidOperationException("Wykryto drugie źródło muzyki. Wybierz jeden sposób odtwarzania.");
        var obrys = Bryla(root, nr);
        if (!obrys.Contains(p.position)) throw new InvalidOperationException("MUSIC_GAME poza obrysem budynku.");
        var inne = root.GetComponentsInChildren<BraxClaudeGrajek>(true);
        if (inne.Length != 0)
        {
            if (inne.Length != 1 || inne[0].transform.parent != p || inne[0].name != Wieza || !inne[0].utwor)
                throw new InvalidOperationException("Sprawdź istniejący BraxClaudeGrajek w willi.");
            inne[0].dom = obrys;
            EditorUtility.SetDirty(inne[0]);
            return;
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Muzyka);
        if (!clip) throw new InvalidOperationException("Brak zaimportowanego klipu gry " + Muzyka);
        var g = new GameObject(Wieza);
        g.transform.SetParent(p, false);
        var gr = g.AddComponent<BraxClaudeGrajek>();
        gr.utwor = clip;
        gr.dom = obrys;
        foreach (var tv in root.GetComponentsInChildren<BraxTelewizor>(true))
            if (Vector3.Distance(tv.transform.TransformPoint(tv.srodekLokalny), p.position) <= tv.zasiegPrzycisku + gr.zasieg)
                throw new InvalidOperationException("Strefy akcji TV i muzyki nachodzą na siebie.");
        Debug.Log(id + " | MUSIC_GAME | BraxClaudeGrajek | " + clip.name);
    }
}
#endif
