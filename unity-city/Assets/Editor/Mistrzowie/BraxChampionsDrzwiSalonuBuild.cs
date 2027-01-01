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
        var zawias = rig.ZawiasKierowcy;
        if (zawias)
        {
            var miejscowy = root.InverseTransformPoint(zawias.position);
            rig.przyKlamce = miejscowy + new Vector3(plik == "k88_bx10024" ? .60f : -.60f, 0f, -1.05f) * skala;
        }
    }
}
