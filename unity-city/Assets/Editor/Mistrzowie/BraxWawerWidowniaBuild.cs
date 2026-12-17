using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;
using Widownia = BraxWawerWidownia;

// W grze 48 pustych miejsc. Komponent steruje wyłącznie pyłem walki.
public static class BraxWawerWidowniaBuild
{
    const string Katalog = "Assets/PlayableGenerated/Mistrzowie/RodeoByki/";
    static void Wymagaj(bool ok, string opis)
    {
        if (!ok) throw new InvalidDataException("Wawer, trybuny — " + opis);
    }

    static T Zapisz<T>(T asset, string nazwa) where T : Object
    {
        string sciezka = Katalog + nazwa;
        T poprzedni = AssetDatabase.LoadAssetAtPath<T>(sciezka);
        if (!poprzedni) { AssetDatabase.CreateAsset(asset, sciezka); return asset; }
        EditorUtility.CopySerialized(asset, poprzedni);
        Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(poprzedni);
        return poprzedni;
    }
    static Material Powierzchnia(string id)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/" + id + ".shader");
        Wymagaj(shader, "brakuje " + id + ".shader");
        return Zapisz(new Material(shader) { name = id }, id + ".mat");
    }
    static Transform Pod(Transform rodzic, string nazwa)
    {
        var t = new GameObject(nazwa).transform;
        t.SetParent(rodzic, false);
        return t;
    }

    static Transform[] Kopyta(BraxChampionsPokazWawer pokaz)
    {
        var wynik = new Transform[8];
        string[] nazwy = {"FrontHoof.R", "FrontHoof.L", "RearHoof.R", "RearHoof.L"};
        for (int i = 0; i < 2; ++i)
        {
            var kosci = pokaz.korzenie[i*2].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < 4; ++j)
            {
                var k = Array.Find(kosci, t => t.name == nazwy[j]);
                Wymagaj(k, "brak kopyta " + nazwy[j]);
                wynik[4*i+j] = k;
            }
        }
        return wynik;
    }
    static void SprawdzFotele(Transform wzgorze)
    {
        var wolne = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in wzgorze.GetComponentsInChildren<BraxSeat>(true))
        {
            if (s.label == null || !s.label.StartsWith("RODEO WAWER ", StringComparison.Ordinal)) continue;
            Wymagaj(s.enabled && wolne.Add(s.label), "wyłączone lub powtórzone miejsce " + s.label);
        }
        Wymagaj(wolne.Count == 48, "oczekiwano 48 wolnych miejsc, znaleziono " + wolne.Count);
        for (int i = 0; i < 48; i++)
        {
            string label = "RODEO WAWER " + (char)('A'+i/16) + (1+i/8%2) + " / " + (1+i%8);
            Wymagaj(wolne.Contains(label), "brak miejsca " + label);
        }
    }

    public static void Zbuduj(BraxChampionsPokazWawer pokaz, Transform baza)
    {
        SprawdzFotele(baza.parent);
        if (baza.GetComponent<Widownia>()) return;
        var kopyta = Kopyta(pokaz);
        BraxChampionsMeshBatch.Folder(Katalog.TrimEnd('/'));
        var kurz = Powierzchnia("BraxWawerPyl");
        var sterownik = baza.gameObject.AddComponent<Widownia>();
        sterownik.pokaz = pokaz;
        sterownik.kopyta = kopyta;
        var g = Pod(baza, "Rodeo / pył").gameObject;
        sterownik.piach = g.AddComponent<MeshFilter>();
        var ren = g.AddComponent<MeshRenderer>();
        ren.sharedMaterial = kurz;
        ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ren.receiveShadows = false; ren.enabled = false;
        sterownik.chmura = ren;
        Debug.Log("MISTRZOWIE_WAWER_TRYBUNY wolne=48 kopyta=8 pyl=1");
    }
}
