using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BraxChampionsDrzwiSalonuBuild
{
    public static void Przygotuj(Transform root, string plik, bool ekspozycja, float skala)
    {
        var skrzydla = new List<BraxChampionsDrzwiSalonu.Skrzydlo>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            string strona;
            if (t.name == "Door_L" || t.name == "Door_R") strona = t.name == "Door_L" ? "FL" : "FR";
            else if (t.name.StartsWith("BX_DoorPivot_", StringComparison.Ordinal)) strona = t.name.Substring("BX_DoorPivot_".Length);
            else continue;
            if (strona != "FL" && strona != "FR" && strona != "RL" && strona != "RR") continue;
            // 2.01: R9 i VANTA X mają Door_L/Door_R wewnątrz BX_DoorPivot_* - dwa zawiasy na jednych drzwiach dawały 130° i drzwi w błotniku
            if (skrzydla.Exists(s => t != s.zawias && t.IsChildOf(s.zawias))) continue;
            foreach (var part in t.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            skrzydla.Add(new BraxChampionsDrzwiSalonu.Skrzydlo {
                zawias = t, zamkniete = t.localRotation, lewe = strona.EndsWith("L", StringComparison.Ordinal), kierowcy = strona == (plik == "k88_bx10024" ? "FR" : "FL")
            });
        }
        if (skrzydla.Count == 0)
        {
            BraxBuildQuality.Warn("DO POPRAWKI SALON_DRZWI_BRAK_ZAWIASOW " + plik);
            return;
        }
        var rig = root.gameObject.AddComponent<BraxChampionsDrzwiSalonu>();
        rig.skrzydla = skrzydla.ToArray();
        rig.interakcjaNaEkspozycji = ekspozycja;
        rig.skala = skala;
        Klapa(root, rig);
        var zawias = rig.ZawiasKierowcy;
        if (zawias)
        {
            var miejscowy = root.InverseTransformPoint(zawias.position);
            rig.przyKlamce = miejscowy + new Vector3(plik == "k88_bx10024" ? .60f : -.60f, 0f, -1.05f) * skala;
        }
    }

    // 2.01: pickup K6 - klapa paki (BX_Klapa, zawias na dole) opada o 90 stopni razem z drzwiami. Gdy auto ma kanały, skrypt rusza
    // tylko nimi, więc drzwi dostają swoje: ten sam kąt 65 stopni co zwykle.
    static void Klapa(Transform root, BraxChampionsDrzwiSalonu rig)
    {
        var kanaly = new List<BraxChampionsDrzwiSalonu.Kanal>();
        void Dodaj(Transform t, Quaternion zamkniete, float kat, Vector3 os, bool drzwi)
        {
            var klatki = new Vector4[14];
            for (int i = 0; i < klatki.Length; i++)
            {
                var q = zamkniete * Quaternion.AngleAxis(kat * i / (klatki.Length - 1), os);
                klatki[i] = new Vector4(q.x, q.y, q.z, q.w);
            }
            foreach (var part in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            kanaly.Add(new BraxChampionsDrzwiSalonu.Kanal { cel = t, drzwi = drzwi, klatki = klatki });
        }
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == "BX_Klapa") Dodaj(t, t.localRotation, -90f, Vector3.right, false);
        if (kanaly.Count == 0) return;
        foreach (var s in rig.skrzydla) Dodaj(s.zawias, s.zamkniete, s.lewe ? 65f : -65f, Vector3.up, true);
        rig.kanaly = kanaly.ToArray();
    }
}
