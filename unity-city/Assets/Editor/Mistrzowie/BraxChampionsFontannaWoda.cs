using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// KAŻDA FONTANNA MA PRYSKAĆ PRAWDZIWĄ WODĄ (właściciel 7.12.2026 22:56: "W parku fontannę ma zrobić, że ma prawdziwa woda
// pryskać ... Każda jedna fontanna ma być prawdziwa woda pryskać").
// Prawdziwa woda w tym rejonie to BraxChampionsFontanna (11.11: strugi lecące po łuku, rozprysk, kręgi i plusk w miejscu
// upadku, ruchoma tafla - liczone co klatkę). Miały ją fontanny dworca, galerii, promenady i wieżowca. Nie miały:
//   - fontanna Parku Centralnego (z Osiedla: płaty siatki z przesuwaną teksturą, bez strug),
//   - dwie fontanny przed Hotelem Sobczak (nieruchomy walec "wody" nad kolumną),
//   - fontanny dwóch willi (sama tafla w misie).
// Tu jedna wspólna budowa strug dla misy z kolumną (i czaszą na kolumnie, jeśli jest): środkowy słup z sześciu strug,
// przelew z czaszy do misy, wieniec strug z brzegu misy do środka (w większych misach), ruchoma tafla misy i czaszy.
public static class BraxChampionsFontannaWoda
{
    static float K => BraxClaudeOsiedle.K;
    public const int StrugiSrodka = 6, StrugiPrzelewu = 12, StrugiBrzegu = 10;
    public const float MisaNaWieniec = 1.8f;                    // od tego promienia misy są strugi z brzegu
    public static int Zbudowane;
    static Material woda;

    public static Material Woda => woda ? woda : woda = BraxChampionsHarbour.Surface("fontanna_struga", new Color(.88f, .94f, .97f, .24f), .05f, 0f, new Color(.22f, .24f, .26f), true);

    /// <summary>Strugi fontanny: c = środek dna misy w układzie rodzica (jednostki rodzica x unit), wysokości nad c.
    /// rMisy / yMisy: tafla misy; rCzaszy / yCzaszy: tafla górnej czaszy (rCzaszy 0 = bez czaszy); yDyszy: wylot na szczycie;
    /// wys: wysokość słupa nad wylotem.</summary>
    public static GameObject Misa(Transform parent, string nazwa, Vector3 c, float unit, float rMisy, float yMisy, float rCzaszy, float yCzaszy, float yDyszy, float wys)
    {
        var a = new List<Vector3>(); var b = new List<Vector3>(); var h = new List<float>(); var w = new List<float>(); var n = new List<int>(); var p = new List<bool>();
        void J(Vector3 od, Vector3 doP, float luk, float szer, int strugi) { a.Add(od); b.Add(doP); h.Add(luk); w.Add(szer); n.Add(strugi); p.Add(true); }
        bool czasza = rCzaszy > .05f;
        // środkowy słup: sześć strug w górę, rozchylają się i spadają na czaszę (albo na misę)
        float rl = czasza ? rCzaszy * .5f : Mathf.Min(.6f, rMisy * .3f), yl = czasza ? yCzaszy : yMisy;
        for (int i = 0; i < StrugiSrodka; i++) { float k = 2f * Mathf.PI * i / StrugiSrodka; J(new Vector3(0f, yDyszy, 0f), new Vector3(Mathf.Cos(k) * rl, yl, Mathf.Sin(k) * rl), wys, .06f, 16); }
        // przelew: z brzegu czaszy łukiem do misy
        float rSpadku = Mathf.Min(rCzaszy + .55f, rMisy - .35f);
        if (czasza && rSpadku > rCzaszy + .1f)
            for (int i = 0; i < StrugiPrzelewu; i++)
            {
                float k = 2f * Mathf.PI * (i + .5f) / StrugiPrzelewu; var d = new Vector3(Mathf.Cos(k), 0f, Mathf.Sin(k));
                J(d * rCzaszy * 1.02f + Vector3.up * (yCzaszy - .02f), d * rSpadku + Vector3.up * yMisy, .06f, .08f, 10);
            }
        // wieniec: z dysz przy brzegu misy do środka
        if (rMisy >= MisaNaWieniec)
        {
            float wewn = Mathf.Max(rCzaszy, 0f), cel = wewn + .45f * (rMisy - wewn);
            for (int i = 0; i < StrugiBrzegu; i++)
            {
                float k = 2f * Mathf.PI * i / StrugiBrzegu; var d = new Vector3(Mathf.Cos(k), 0f, Mathf.Sin(k));
                J(d * (rMisy - .2f) + Vector3.up * (yMisy + .12f), d * cel + Vector3.up * yMisy, .35f * rMisy, .04f, 14);
            }
        }
        var lc = new List<Vector3> { Vector3.up * yMisy }; var lr = new List<float> { rMisy };
        if (czasza) { lc.Add(Vector3.up * yCzaszy); lr.Add(rCzaszy * .9f); }
        var go = BraxChampionsMeshBatch.FountainWater(parent, nazwa + " — pryskająca woda (BraxChampionsFontanna)", c, unit, a.ToArray(), b.ToArray(), h.ToArray(), w.ToArray(), n.ToArray(), p.ToArray(),
                                                      lc.ToArray(), lr.ToArray(), Woda);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        Zbudowane++;
        Debug.Log("MISTRZOWIE_FONTANNA " + nazwa + ": strug " + a.Count + " (słup " + StrugiSrodka + (czasza && rSpadku > rCzaszy + .1f ? ", przelew " + StrugiPrzelewu : "") + (rMisy >= MisaNaWieniec ? ", wieniec " + StrugiBrzegu : "") + "), misa r " + rMisy);
        return go;
    }

    // Park Centralny (z Osiedla): płaty z przesuwaną teksturą precz, w ich miejscu prawdziwe strugi. Misa: tafla r 3.05 na
    // 0.42 m, czasza r 1.0 na 1.81 m, wylot 1.95 m (BraxClaudeOsiedle: fontanna parku).
    public const float ParkMisaR = 3.05f, ParkMisaY = .42f, ParkCzaszaR = 1.0f, ParkCzaszaY = 1.81f, ParkDyszaY = 1.95f, ParkSlup = 1.6f;
    public const string PlatOsiedla = "fontanna: ";
    public static bool Park(Transform park)
    {
        var platy = new List<Transform>();
        foreach (var t in park.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(PlatOsiedla) && t.GetComponent<BraxClaudeWoda>()) platy.Add(t);
        if (platy.Count == 0) { BraxBuildQuality.Warn("DO POPRAWKI FONTANNA_PARKU nie znaleziono fontanny parku (płatów wody z Osiedla) - bez pryskającej wody"); return false; }
        var srodek = platy[0].position;                                  // płaty stoją w środku fontanny, na poziomie parku
        foreach (var t in platy) Object.DestroyImmediate(t.gameObject);
        var go = Misa(park, "Park Centralny: fontanna", park.InverseTransformPoint(srodek), 1f, ParkMisaR, ParkMisaY, ParkCzaszaR, ParkCzaszaY, ParkDyszaY, ParkSlup);
        go.GetComponent<BraxChampionsFontanna>().g = 9.81f * K;
        return true;
    }
}
