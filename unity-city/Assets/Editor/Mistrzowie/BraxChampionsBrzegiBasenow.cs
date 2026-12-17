using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Owner 7.12.2026 23:31-23:34 ("wody na główkę i wychodzenie z wody", "O właśnie, w basenie tak samo"): at every pool one
// may swim in, the build puts an edge (BraxChampionsBrzegBasenu) on each straight side that really is a pool side, so
// BraxChampionsWater gives Brax there what it gives him at a boat: the head-first dive from the deck and the way out of
// the water over the edge.
// Measured in the finished scene, like the doorways: no pool's own builder is changed. The swim zones are boxes kept
// inside the pool's walls (35 cm; the aquapark's pools have their water in 3 m strips, each a zone), so from each face
// of a zone's box the pass walks OUTWARD over the water until the first thing under it: a level deck 5 cm under to 75 cm
// over the surface is the pool's edge there, anything else (a wall, a planter, nothing within 1.5 m - the next strip of
// the same pool) is not. The edge is then followed along the side, also past the box's ends, for as long as the deck
// keeps its line and its level; a side shorter than 1.5 m is left out.
public static class BraxChampionsBrzegiBasenow
{
    public const float Do = .5f, NadWoda = 1.2f, PodWoda = .25f, DeckOd = -.05f, DeckDo = .75f, Rowno = .1f, Linia = .12f,
                       Krok = .05f, Szukaj = 1.5f, Stoi = .5f, Wzdluz = .25f, PozaPudlo = 1f, MinBok = 1.5f, OdKonca = .15f;
    const int Maska = ~((1 << 8) | (1 << 29));
    public static int Brzegow, Basenow;

    /// <summary>the pool's edge on the line through p along n (outward): how far from p the deck begins, and its level</summary>
    static bool Krawedz(Vector3 p, Vector3 n, float tafla, out float dalej, out float poziom)
    {
        dalej = poziom = 0f; p.y = tafla + NadWoda;
        // water, not a deck or a wall, just inside
        if (Physics.Raycast(p - n * Do, Vector3.down, NadWoda + PodWoda, Maska, QueryTriggerInteraction.Ignore)) return false;
        for (float t = Krok; t <= Szukaj; t += Krok)
        {
            if (!Physics.Raycast(p + n * t, Vector3.down, out var h, NadWoda + PodWoda, Maska, QueryTriggerInteraction.Ignore)) continue;   // still water
            if (h.normal.y < .68f || h.point.y < tafla + DeckOd || h.point.y > tafla + DeckDo) return false;
            // room to stand behind the edge, on the same level, nothing in the way at the body's height
            if (!Physics.Raycast(p + n * (t + Stoi), Vector3.down, out var s, NadWoda + PodWoda, Maska, QueryTriggerInteraction.Ignore) ||
                s.normal.y < .68f || Mathf.Abs(s.point.y - h.point.y) > Rowno) return false;
            dalej = t; poziom = h.point.y; return true;
        }
        return false;
    }

    public static void Uzbroj(Scene scene)
    {
        Physics.SyncTransforms(); Brzegow = Basenow = 0; int pominiete = 0;
        var strefy = new List<BraxChampionsPoolSwimVolume>();
        foreach (var r in scene.GetRootGameObjects()) strefy.AddRange(r.GetComponentsInChildren<BraxChampionsPoolSwimVolume>(true));
        var baseny = new HashSet<string>();
        foreach (var z in strefy)
        {
            if (!z.allowsSwimming || !z.waterSurface || z.basinId == "morze" || !z.gameObject.activeInHierarchy) continue;
            var pudlo = z.GetComponent<BoxCollider>(); if (!pudlo) continue;
            var o = pudlo.bounds; float tafla = z.waterSurface.position.y;
            if (z.promienNiecki > 0f)
            {
                // 16 krótkich odcinków stycznych. Odchyłka od łuku poniżej 7 cm.
                for (int j = 0; j < 16; ++j)
                {
                    float kat = Mathf.PI * j / 8f;
                    var kier = new Vector3(Mathf.Cos(kat),0,Mathf.Sin(kat));
                    var poczatek = o.center + kier * (z.promienNiecki - .35f);
                    if (!Krawedz(poczatek, kier, tafla, out float ods, out float poziom)) { pominiete++; continue; }
                    var chwyt = poczatek + kier * ods;
                    chwyt.y = poziom;
                    var segment = new GameObject("Łuk basenu | wyjście " + j);
                    segment.transform.SetParent(z.transform, true);
                    segment.transform.SetPositionAndRotation(chwyt, Quaternion.LookRotation(kier));
                    var brzeg = segment.AddComponent<BraxChampionsBrzegBasenu>();
                    brzeg.lip = Vector3.zero;
                    brzeg.polSzer = z.promienNiecki * Mathf.Tan(Mathf.PI / 16f);
                    brzeg.tafla = tafla; brzeg.strefa = z;
                    GameObjectUtility.SetStaticEditorFlags(segment, 0);
                    Brzegow++; baseny.Add(z.basinId);
                }
                continue;
            }
            // the four faces of the zone's box: outward normal, the face's middle, half its length
            foreach (var (n, srodek, pol) in new[] { (Vector3.right, new Vector3(o.max.x, 0f, o.center.z), o.extents.z), (Vector3.left, new Vector3(o.min.x, 0f, o.center.z), o.extents.z),
                                                     (Vector3.forward, new Vector3(o.center.x, 0f, o.max.z), o.extents.x), (Vector3.back, new Vector3(o.center.x, 0f, o.min.z), o.extents.x) })
            {
                var wzdluz = Vector3.Cross(Vector3.up, n);
                // the longest run of the edge from one of three starts on the face
                float najOd = 0f, najDo = 0f, najDalej = 0f, najPoziom = 0f;
                foreach (float start in new[] { 0f, -pol * .5f, pol * .5f })
                {
                    if (!Krawedz(srodek + wzdluz * start, n, tafla, out float d0, out float y0)) continue;
                    float od = start, doo = start;
                    for (float s = start - Wzdluz; s >= -pol - PozaPudlo; s -= Wzdluz)
                    { if (!Krawedz(srodek + wzdluz * s, n, tafla, out float d, out float y) || Mathf.Abs(d - d0) > Linia || Mathf.Abs(y - y0) > Rowno) break; od = s; }
                    for (float s = start + Wzdluz; s <= pol + PozaPudlo; s += Wzdluz)
                    { if (!Krawedz(srodek + wzdluz * s, n, tafla, out float d, out float y) || Mathf.Abs(d - d0) > Linia || Mathf.Abs(y - y0) > Rowno) break; doo = s; }
                    if (doo - od > najDo - najOd) { najOd = od; najDo = doo; najDalej = d0; najPoziom = y0; }
                }
                if (najDo - najOd < MinBok) { pominiete++; continue; }
                var lip = srodek + wzdluz * ((najOd + najDo) * .5f) + n * najDalej; lip.y = najPoziom;
                var g = new GameObject("Brzeg basenu: skok na główkę i wyjście z wody (" + (n.x > 0 ? "E" : n.x < 0 ? "W" : n.z > 0 ? "N" : "S") + ")");
                g.transform.SetParent(z.transform, true);
                g.transform.SetPositionAndRotation(lip, Quaternion.LookRotation(n));
                var s3 = z.transform.lossyScale; g.transform.localScale = new Vector3(1f / Mathf.Max(.001f, s3.x), 1f / Mathf.Max(.001f, s3.y), 1f / Mathf.Max(.001f, s3.z));
                var b = g.AddComponent<BraxChampionsBrzegBasenu>();
                b.lip = Vector3.zero; b.polSzer = (najDo - najOd) * .5f - OdKonca; b.tafla = tafla; b.strefa = z; b.drabinka = false;
                GameObjectUtility.SetStaticEditorFlags(g, 0);
                Brzegow++; baseny.Add(z.basinId + "@" + Mathf.RoundToInt(o.center.x / 40f) + "," + Mathf.RoundToInt(o.center.z / 40f));
            }
        }
        Basenow = baseny.Count;
        Debug.Log("MISTRZOWIE_BRZEGI_BASENOW baseny z brzegiem=" + Basenow + " brzegi=" + Brzegow + " ściany stref bez brzegu (woda dalej, ściana, za krótkie)=" + pominiete + " strefy=" + strefy.Count);
        if (Brzegow == 0) BraxBuildQuality.Warn("DO POPRAWKI BRZEGI_BASENOW przy żadnym basenie nie znaleziono brzegu z posadzką - skok na główkę i wyjście z wody tylko przy łodziach");
    }
}
