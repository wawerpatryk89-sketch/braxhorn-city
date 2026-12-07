using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// DRZEWA WŁAŚCICIELA w Mieście Mistrzów (właściciel 7.12.2026 18:49: "R1 dostał drzewa i takie inne rzeczy ... będziesz też
// powstawiasz ... bardziej palmy, ale wiadomo, jakieś drzewka też możesz zrobić"; 22:36: "Wysyłam ci drzewa, tylko
// akceptujemy modele, które są dobrej jakości").
//
// Z dwóch przysłanych paczek Unity przyjęte na teraz są IGLAKI (Forst - Conifers [BOTD]): cztery drzewa 8-28 m, po dwa
// poziomy szczegółów (2-6 tys. trójkątów) i billboard na daleko, tekstury 2K, gotowe prefaby dla wbudowanego potoku
// renderowania (shadery CTI w paczce) - stawiane takie, jakie są, bez przeróbek. Wracają w buildzie z zaszyfrowanej paczki
// (unity-tools/mistrzowie/drzewa_wlasciciela.py) na swoje ścieżki Assets/Forst/..., bez skryptów paczki (drzewa ich nie
// potrzebują; wiatr CTI bez skryptu stoi).
// Brzozy, trzcina i liście mniszka (R3DWorks) są dobrej jakości, ale ich materiały są zrobione dla innego potoku
// renderowania (URP): w tej grze byłyby różowe. Wymagają własnych materiałów - osobny krok, nie są tu stawiane.
//
// Gdzie: las iglasty na trawniku obu przeniesionych osiedli domów za ich płotami - pas za domami i dwa pasy boczne
// (tło dla domów, osłona od pustego horyzontu). Rozstaw 14 m z losowym przesunięciem, co trzecie miejsce puste; ten sam
// układ w każdym buildzie (stałe ziarno). Każde drzewo ma kolizję pnia.
// Bez paczki nie ma tych drzew (bez zamienników): DO POPRAWKI DRZEWA_WLASCICIELA w logu.
public static class BraxChampionsDrzewaWlasciciela
{
    static float K => BraxClaudeOsiedle.K;
    public const string Katalog = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/";
    public static readonly string[] Iglaki = { "PF Conifer Tall BOTD", "PF Conifer Medium BOTD", "PF Conifer Small BOTD", "PF Conifer Bare BOTD" };
    public static readonly float[] Udzial = { .30f, .35f, .22f, .13f };
    // metry: rozstaw, losowe przesunięcie, odstęp od płotu osiedla i od brzegu trawnika; skala drzewa (x K)
    public const float Rozstaw = 14f, Rozrzut = 3.5f, OdPlotu = 5f, OdBrzegu = 7f, SkalaOd = .85f, SkalaDo = 1.1f, Puste = .3f;
    public const float PienPromien = .3f, PienWysokosc = 4f, Trawnik = -.02f;                 // BraxClaudeOsiedle: trawnik osiedla
    public static int Posadzone;
    static bool ostrzezono;

    public static bool Zrodla => Iglaki.All(n => File.Exists(Katalog + n + ".prefab"));

    /// <summary>pasy lasu we współrzędnych Osiedla (x0, x1, z0, z1): za domami i po obu bokach osiedla</summary>
    public static IEnumerable<Vector4> Pasy(float polTerenu, float zapasTerenu)
    {
        float pol = BraxClaudeOsiedle.OsiedlePolX, tyl = BraxClaudeOsiedle.OsiedleSouthZ, brama = BraxClaudeOsiedle.LaczeOsiedla;
        yield return new Vector4(-polTerenu + OdBrzegu, polTerenu - OdBrzegu, tyl - zapasTerenu + OdBrzegu, tyl - OdPlotu);
        yield return new Vector4(-polTerenu + OdBrzegu, -pol - OdPlotu, tyl - OdPlotu, brama - 10f);
        yield return new Vector4(pol + OdPlotu, polTerenu - OdBrzegu, tyl - OdPlotu, brama - 10f);
    }

    /// <summary>Las iglasty na trawniku przeniesionego osiedla; osiedle = korzeń części (obrót i przesunięcie jak NaSwiat).</summary>
    public static int LasOsiedla(Transform osiedle, Vector3 przesuniecie, float obrot, float polTerenu, float zapasTerenu, int ziarno, string nazwa)
    {
        if (!Zrodla)
        {
            if (!ostrzezono) BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA brak iglaków właściciela (paczka braxhorn-mistrzowie-drzewa-iglaki-20261207, unity-tools/mistrzowie/drzewa_wlasciciela.py) - bez lasu przy osiedlach, bez zamienników");
            ostrzezono = true; return 0;
        }
        var wzory = Iglaki.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + n + ".prefab")).ToArray();
        if (wzory.Any(w => !w)) { BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA " + nazwa + ": prefab iglaka się nie zaimportował"); return 0; }
        var las = new GameObject("Las iglasty (drzewa właściciela: Conifers BOTD) | " + nazwa).transform; las.SetParent(osiedle, false);
        las.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var los = new System.Random(ziarno); int n = 0; var ile = new int[Iglaki.Length];
        float R() => (float)los.NextDouble();
        foreach (var pas in Pasy(polTerenu, zapasTerenu))
            for (float x = pas.x + Rozstaw * .5f; x < pas.y; x += Rozstaw)
                for (float z = pas.z + Rozstaw * .5f; z < pas.w; z += Rozstaw)
                {
                    float dx = (R() * 2f - 1f) * Rozrzut, dz = (R() * 2f - 1f) * Rozrzut, ktory = R(), skala = Mathf.Lerp(SkalaOd, SkalaDo, R()), yaw = R() * 360f;
                    if (R() < Puste) continue;
                    float px = Mathf.Clamp(x + dx, pas.x, pas.y), pz = Mathf.Clamp(z + dz, pas.z, pas.w);
                    int k = 0; for (float suma = Udzial[0]; k < Udzial.Length - 1 && ktory > suma; suma += Udzial[++k]) { }
                    var w = BraxClaudeOsiedle.NaSwiat(px, pz, obrot, przesuniecie);
                    var d = Object.Instantiate(wzory[k], las);
                    d.name = Iglaki[k] + " " + (n + 1);
                    d.transform.SetPositionAndRotation(new Vector3(w.x, przesuniecie.y + Trawnik, w.y), Quaternion.Euler(0f, yaw, 0f));
                    d.transform.localScale = Vector3.one * (K * skala);
                    var pien = d.AddComponent<CapsuleCollider>(); pien.direction = 1; pien.radius = PienPromien; pien.height = PienWysokosc; pien.center = new Vector3(0f, PienWysokosc * .5f, 0f);
                    foreach (var t in d.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // poziomy szczegółów przenikają się
                    ile[k]++; n++;
                }
        Posadzone += n;
        Debug.Log("MISTRZOWIE_DRZEWA_WLASCICIELA " + nazwa + ": iglaków " + n + " (" + string.Join(", ", Iglaki.Select((s, i) => s.Replace("PF Conifer ", "").Replace(" BOTD", "") + " " + ile[i])) + "), rozstaw " + Rozstaw + " m");
        return n;
    }
}
