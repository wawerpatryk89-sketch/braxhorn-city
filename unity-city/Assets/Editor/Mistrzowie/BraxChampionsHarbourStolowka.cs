using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// P&M DIVINA / AURELIA. The tables, chairs and rooms belong to the ships themselves.
// Only the interaction points and one movable place setting per ship are added.
public static partial class BraxChampionsHarbour
{
    static void StolowkaStatku(Transform root, string model, string nazwa)
    {
        var sala = new GameObject(nazwa + " | STOŁÓWKA");
        sala.transform.SetParent(root, false);
        try
        {
            bool divina = model == "divina";
            if (!divina && model != "aurelia") throw new ArgumentException("Nieznany układ stołów " + model);
            var menu = sala.AddComponent<BraxStolowkaStatku>();
            menu.nazwa = nazwa;
            menu.skala = K;
            // Measured on 04_Dining__Restaurant and 02_Grand_Promenade__Dining respectively.
            // Longitudinal coordinates in the author's GLBs, then the beam, then the chair ring.
            float[] rzedy = divina ? new[] { -35f, -29.2f, -23.4f, -17.6f, -.2f, 5.6f, 11.4f, 17.2f }
                                   : new[] { 1.6f, 6.2f, 10.8f, 15.4f, 20f };
            float[] kolumny = divina ? new[] { -8f, -3.7f, 3.7f, 8f } : new[] { -3.75f, 3.75f };
            float przesuniecie = divina ? 2.95f : 2.60f;
            float siedzisko = divina ? 16.71f : 6.41f;
            float promien = divina ? 1.48f : 1.50f;
            int przyStole = divina ? 4 : 6;
            var fotele = new List<BraxSeat>();
            int nr = 0;
            foreach (float rzad in rzedy)
            foreach (float bok in kolumny)
            {
                nr++;
                var srodek = new Vector3(bok, siedzisko, rzad - przesuniecie);
                for (int k = 0; k < przyStole; k++)
                {
                    Vector3 odStolu = Quaternion.Euler(0, 360f * k / przyStole, 0) * Vector3.forward;
                    var punkt = new GameObject("Stolik " + nr + " | fotel " + (k + 1));
                    punkt.transform.SetParent(sala.transform, false);
                    punkt.transform.localPosition = (srodek + odStolu * promien) * K;
                    punkt.transform.localRotation = Quaternion.LookRotation(-odStolu, Vector3.up);
                    punkt.SetActive(false); // the station enables nearby seats only, on the player's deck
                    var fotel = punkt.AddComponent<BraxSeat>();
                    fotel.label = "STOŁÓWKA · STOLIK " + nr;
                    fotele.Add(fotel);
                }
            }
            menu.miejsca = fotele.ToArray();
            PrzygotujNakrycie(menu);
            Debug.Log("MISTRZOWIE_STOLOWKA " + model + " stoły=" + nr + " siedziska=" + fotele.Count +
                      " dania=" + Array.FindAll(menu.dania, o => o != null).Length + " napoje=" + menu.napoje.Length);
        }
        catch (Exception e)
        {
            UnityEngine.Object.DestroyImmediate(sala);
            BraxBuildQuality.Issue(new InvalidOperationException(nazwa + " | stołówka: " + e.Message, e));
        }
    }

    static void PrzygotujNakrycie(BraxStolowkaStatku menu)
    {
        const string folder = Out + "/Meshes/Harbour";
        var nakrycie = new GameObject("Nakrycie stołu").transform;
        nakrycie.SetParent(menu.transform, false);
        menu.nakrycie = nakrycie;
        var talerz = new BraxChampionsMeshBatch();
        talerz.Lathe(PedestalWhite, Vector3.zero, new[] {
            new Vector2(.093f, 0f), new Vector2(.103f, .001f), new Vector2(.107f, .006f),
            new Vector2(.153f, .010f), new Vector2(.184f, .024f), new Vector2(.188f, .026f),
            new Vector2(.188f, .030f), new Vector2(.181f, .030f), new Vector2(.150f, .016f),
            new Vector2(.115f, .015f) }, 48);
        // Polished rim, fork and knife lie clear of the plate on the original round tabletop.
        talerz.Lathe(Steel, Vector3.zero, new[] { new Vector2(.185f, .0305f), new Vector2(.187f, .0305f) },
            48, Quaternion.identity, false, false);
        foreach (float x in new[] { -.218f, .218f })
            talerz.RoundedBox(Steel, new Vector3(x, .004f, -.044f), new Vector3(.016f, .008f, .135f), .003f);
        talerz.RoundedBox(Steel, new Vector3(.213f, .003f, .067f), new Vector3(.023f, .004f, .095f), .002f);
        talerz.RoundedBox(Steel, new Vector3(-.218f, .005f, .038f), new Vector3(.028f, .006f, .039f), .003f);
        for (int i = 0; i < 4; i++)
            talerz.Box(Steel, new Vector3(-.230f + i * .008f, .006f, .077f), new Vector3(.004f, .003f, .045f));
        talerz.Build(nakrycie, "Porcelana i sztućce", folder);

        // The same three original food models as the promenade and G1. Keep their root scale, UV and proportions.
        menu.dania = new Transform[BraxStolowkaStatku.Pliki.Length];
        for (int i = 0; i < menu.dania.Length; i++)
        {
            string plik = BraxStolowkaStatku.Pliki[i];
            var potrawa = new GameObject(plik).transform;
            potrawa.SetParent(nakrycie, false);
            try
            {
                var src = BraxMiastoAssety.Model("miasto_sklepy", plik);
                if (!src) throw new InvalidOperationException("Brak modelu " + plik);
                var danie = BraxChampionsModel.Postaw(potrawa, src, plik, potrawa.position, potrawa.eulerAngles.y, 1f, false, false);
                if (!danie) throw new InvalidOperationException("Nie udało się ustawić " + plik);
                foreach (var c in danie.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                var b = BraxRegion.Bounds(danie);
                float rozmiar = Mathf.Max(b.size.x, b.size.z);
                if (rozmiar < .001f) throw new InvalidOperationException("Pusty model " + plik);
                float limit = i == 0 ? .30f : .16f;
                danie.transform.localScale *= Mathf.Min(limit * K / rozmiar, .20f * K / Mathf.Max(.001f, b.size.y));
                b = BraxRegion.Bounds(danie);
                danie.transform.position += potrawa.position - new Vector3(b.center.x, b.min.y, b.center.z);
                potrawa.localPosition = Vector3.up * (.017f * K);
                menu.dania[i] = potrawa;
                potrawa.gameObject.SetActive(false);
            }
            catch (Exception e)
            {
                UnityEngine.Object.DestroyImmediate(potrawa.gameObject);
                BraxBuildQuality.Issue(new InvalidOperationException(menu.nazwa + " | danie " + plik + ": " + e.Message, e));
            }
        }

        var szklo = new BraxChampionsMeshBatch();
        szklo.Lathe(ShelterGlass, Vector3.zero, new[] {
            new Vector2(.034f, 0), new Vector2(.039f, .004f), new Vector2(.039f, .145f),
            new Vector2(.038f, .146f), new Vector2(.036f, .145f), new Vector2(.036f, .012f) }, 28);
        menu.szklanka = szklo.Build(nakrycie, "Szklanka", folder);
        var plyn = new BraxChampionsMeshBatch();
        menu.napoje = new[] {
            Surface("woda_stolowa", new Color(.65f, .88f, .98f, .58f), .08f, 0f, null, true),
            Surface("sok_pomaranczowy", new Color(1f, .47f, .035f), .24f, 0f),
            Surface("sok_jablkowy", new Color(.86f, .52f, .12f, .88f), .16f, 0f, null, true) };
        plyn.Cylinder(menu.napoje[0], Vector3.zero, .0355f, .114f, 28);
        var szklankaPlyn = plyn.Build(menu.szklanka, "Napój", folder);
        szklankaPlyn.localPosition = Vector3.up * (.0125f * K);
        menu.plyn = szklankaPlyn.GetComponentInChildren<MeshRenderer>();
        // MeshBatch marks its scenery static by default. This setting moves to the selected chair.
        foreach (var t in nakrycie.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        nakrycie.gameObject.SetActive(false);
    }
}
