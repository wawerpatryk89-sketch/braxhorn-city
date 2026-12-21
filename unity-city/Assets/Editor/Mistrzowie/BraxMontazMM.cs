using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Braxhorn.Arena;
using Braxhorn.Wawer;
using UnityEngine;
using UnityEngine.SceneManagement;

// Granica zapisu to jeden importowany obiekt. Nie cofamy poprawnych sąsiadów.
// Te same warunki obowiązują po montażu i po odczycie pełnej sceny przed podziałem.
internal static class BraxMontazMM
{
    internal const string T11 = "T11 | KASYNO WAWER";
    internal const string Droga = "MIASTO MISTRZÓW | DROGA OSIEDLOWA X800";
    internal const string Dom = "MIASTO MISTRZÓW | APARTAMENTY ";
    internal static readonly string[] Modele = { "Perla", "Onice", "Ravello", "Sora" };

    static GameObject Znajdz(Scene scena, string id)
    {
        GameObject wynik = null;
        foreach (var go in scena.GetRootGameObjects())
        {
            string s = go.name;
            if (s != id && !s.StartsWith(id + " ", StringComparison.Ordinal)) continue;
            if (s.Contains("sam trawnik")) continue;
            if (wynik) throw new InvalidDataException("MM_MONTAZ powielony obiekt " + id);
            wynik = go;
        }
        return wynik;
    }

    static bool Kasyno(GameObject g)
    {
        var sale = g.GetComponentsInChildren<Transform>(true).Where(x => x.name == "T11 | Wawer V15").ToArray();
        if (sale.Length != 1) return false;
        var sala = sale[0];
        var automaty = sala.GetComponentsInChildren<WawerStation>(true);
        var apex = sala.GetComponentsInChildren<ApexStation>(true);
        var obsluga = sala.GetComponentsInChildren<WawerTeam>(true);
        if (automaty.Length != 80 || apex.Length != 1 || obsluga.Length != 1 || obsluga[0].team?.Length != 7 ||
            sala.GetComponentsInChildren<BarWawerB01>(true).Length != 1 ||
            sala.GetComponentsInChildren<WymianaK01>(true).Length != 3) return false;
        var fotele = new HashSet<BraxSeat>();
        foreach (var rzad in automaty.Select(a => a.seats).Concat(apex.Select(a => a.seats)))
        {
            if (rzad == null) return false;
            foreach (var f in rzad)
                if (!f || !f.approach || !fotele.Add(f)) return false;
        }
        return fotele.Count == 180;
    }

    static bool Komplet(GameObject g, string id)
    {
        if (!g || !g.activeSelf) return false;
        if (id == T11) return Kasyno(g);
        if (id == BraxChampionsHale.NazwaAreny)
        {
            var a = g.GetComponentInChildren<BraxArena2Miejsca>(true);
            return a && a.miejsca?.Length == 1196 && a.miejsca.Count(f => f.VIP) == 72 &&
                a.GetComponentInChildren<MeshRenderer>(true) &&
                g.GetComponentsInChildren<MeshCollider>(true).Any(c => c.name == "kolizja podestu oktagonu" && c.enabled && c.sharedMesh) &&
                g.GetComponentsInChildren<BoxCollider>(true).Count(c => c.name == "kolizja siatki oktagonu" && c.enabled && !c.isTrigger) == 7;
        }
        if (id == BraxChampionsHale.NazwaBoks1) return BraxBoks1Montaz.Komplet(g);
        if (id == BraxChampionsHale.NazwaMma)
        {
            var gym = g.GetComponent<BraxMmaAcademy>();
            return gym && gym.rig?.Length == 112 && gym.rig.All(t => t) &&
                gym.people?.Length == 10 && gym.people.All(p => p != null && p.body && p.body.sharedMesh) &&
                g.GetComponentsInChildren<Collider>(true).Length == 166;
        }
        if (id == Droga)
        {
            foreach (string rola in new[] { "asphalt", "paving", "drive", "parking", "kerb" })
            {
                var t = g.transform.Find("Osiedle " + rola);
                var c = t ? t.GetComponent<MeshCollider>() : null;
                if (!c || !c.enabled || !c.sharedMesh) return false;
            }
            return true;
        }
        if (!id.StartsWith(Dom, StringComparison.Ordinal)) return false;
        var h = g.GetComponent<Braxhorn.RS.RSHome>();
        return h && h.cityTV && h.doors?.Length == 5 && h.doors.All(d => d) &&
            g.GetComponentsInChildren<MeshCollider>(true).Any(c => c.enabled && c.sharedMesh && !c.convex);
    }

    internal static GameObject Jeden(string id, Action wstaw)
    {
        var scena = SceneManager.GetActiveScene();
        string klucz = "MM127 | " + id;
        BraxChampionsPostep.Krok(klucz, () =>
        {
            if (Komplet(Znajdz(scena, id), id)) return;
            if (Znajdz(scena, id)) throw new InvalidDataException("MM_MONTAZ niepełny obiekt w zapisie " + id);
            string licznik = klucz + " | powtórka";
            for (int i = BraxChampionsPostep.Wartosc(licznik); ; i++)
            {
                string blad = "brak obiektu po montażu";
                BraxChampionsFoundation.Optional(klucz, () =>
                {
                    try
                    {
                        wstaw();
                        if (!Komplet(Znajdz(scena, id), id))
                            throw new InvalidDataException("niepełny import " + id);
                    }
                    catch (Exception e) { blad = e.GetType().Name + " " + e.Message; throw; }
                });
                if (Komplet(Znajdz(scena, id), id)) return;
                string powod = "MM_MONTAZ " + id + " | " + blad;
                if (i > 0)
                {
                    BraxChampionsPostep.Zapisz(null, powod);
                    throw new InvalidDataException(powod);
                }
                BraxChampionsPostep.Licznik(licznik, 1);
                if (BraxChampionsPostep.Aktywny && BraxChampionsPostep.MaloPamieci(out var pamiec))
                {
                    BraxChampionsPostep.Zapisz(null, powod);
                    throw new BraxChampionsPostep.Przerwij(powod + " " + pamiec);
                }
                Debug.LogWarning(powod + " | ponawiam ten obiekt");
            }
        }, true);
        var wynik = Znajdz(scena, id);
        if (!Komplet(wynik, id)) throw new InvalidDataException("MM_MONTAZ niezgodny znacznik " + id);
        return wynik;
    }

    internal static void Sprawdz(Scene scena)
    {
        var obiekty = new[] { T11, BraxChampionsHale.NazwaAreny, BraxChampionsHale.NazwaBoks1,
                              BraxChampionsHale.NazwaMma, Droga }.Concat(Modele.Select(m => Dom + m));
        var braki = obiekty.Where(id => !Komplet(Znajdz(scena, id), id)).ToArray();
        if (braki.Length > 0)
            throw new InvalidDataException("MM_MONTAZ niepełna scena " + scena.path + " | " + string.Join(", ", braki));
        foreach(string id in new[]{"T15","T16","T19"})
            BraxWiezeV10.Sprawdz(id,Znajdz(scena,id+" |"));
        Debug.Log("MM_MONTAZ 9/9 T11 V15, A2, BOKS1, MMA, droga X800 i cztery apartamentowce | " + scena.path);
    }
}
