#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Braxhorn.Marina;
using UnityEngine;
using UnityEditor;

public static class BraxOdbiorV7
{
    static void Check(bool ok,string opis)
    {
        if(!ok)throw new InvalidOperationException("V7 • "+opis);
    }
    // Odbiór danych serializowanych. Skrypt pokładów powstaje dopiero w Start w grze.
    public static void SprawdzZapis(UnityEngine.SceneManagement.Scene scene)
    {
        var seen = new HashSet<string>();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var kit in root.GetComponentsInChildren<BraxShipKit>(true))
        {
            if (kit.model != "PM_DIVINA" && kit.model != "PM_AURELIA") continue;
            var rejs = kit.vessel ? kit.vessel.GetComponent<BraxRejsStatku>() : null;
            string id = kit.model == "PM_DIVINA" ? "W01" : "W02";
            Check(rejs && rejs.kodYachtClub == id && seen.Add(id), id + " • niezgodna lub powielona jednostka");
            Check(kit.planPokladowV7 && kit.planPokladowV7.name == kit.model, id + " • utracono przypisanie danych V7");
        }
        Check(seen.Count == 2, "Niepełny zestaw przypisań W01 i W02 w " + scene.path);
        Debug.Log("MM127_POKLADY_ZAPIS W01 W02 2/2 " + scene.path);
    }

    [MenuItem("BRAXHORN/MM127/Sprawdź statki V7 w Play Mode")]
    public static void CheckShips()
    {
        Check(Application.isPlaying,"Uruchom miasto w Play Mode.");
        var g=BraxChampionsGry.Gracz;
        Check(g && g.ready && g.body && g.body.enabled && !g.seat,"Postać musi stać na kei, oba statki przy nabrzeżu.");
        Physics.SyncTransforms();
        var ships=UnityEngine.Object.FindObjectsByType<BraxPokladyV7>(FindObjectsSortMode.None);
        Check(ships.Length==2,"Nie ma obu statków w świecie.");
        var seen=new HashSet<string>();
        int beds=0,stops=0;
        foreach(var v in ships)
        {
            var s=v.GetComponent<BraxRejsStatku>();
            Check(s && s.Zacumowany && seen.Add(s.kodYachtClub),v.name+" • cumowanie lub duplikat");
            bool div=s.kodYachtClub=="W01";
            Check(div || s.kodYachtClub=="W02","Kod statku");
            Check(v.SolidCount==9 && v.RoomCount==(div?28:15),s.nazwa+" • liczba elementów");
            var f=s.transform.Find("MM127 | Pokłady V7");
            Check(f && f.gameObject.activeInHierarchy,s.nazwa+" • brak pokładów");
            var solids=f.GetComponentsInChildren<MeshCollider>();
            Check(solids.Length==9,s.nazwa+" • geometria kolizji");
            foreach(var c in solids)
                Check(c.enabled && !c.isTrigger && c.sharedMesh && c.sharedMesh.vertexCount>0, c.name);
            Check(f.GetComponentsInChildren<BoxCollider>().Length==v.RoomCount,s.nazwa+" • skrzydła drzwi");
            Check(s.miejsca!=null && s.miejsca.Length==(div?6:7),s.nazwa+" • plan");
            foreach(var c in s.miejsca)
            {
                Check(s.LadowanieV7(g,s.transform.TransformPoint(c.punkt),out _),s.nazwa+" • "+c.klucz);
                stops++;
            }
            var places=f.GetComponentsInChildren<BraxSeat>();
            Check(places.Length==v.RoomCount,s.nazwa+" • łóżka");
            foreach(var place in places)
            {
                Check(place.lie && place.pokladV7==s.transform && !place.Occupied,place.label);
                var pt=place.transform.parent.TransformPoint(place.progV7);
                Check(s.LadowanieV7(g,pt,out var cel),place.label+" • brak miejsca przy łóżku");
                Check(BraxSeat.Nearest(cel,1.6f)==place,place.label+" • zła akcja");
                beds++;
            }
            if(div)Check(f.GetComponent<BraxPingPongV7>(),"Brak tenisa stołowego");
        }
        Check(stops==13 && beds==43,"Brakuje miejsc");
        Debug.Log("MM127 V7 • Kontrola w porcie zakończona • 43 łóżka, 13 celów, 18 grup kolizji.");
    }
}
#endif
