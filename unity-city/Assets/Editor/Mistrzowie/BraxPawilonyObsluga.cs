using System;
using System.Linq;
using UnityEngine;

internal static class BraxPawilonyObsluga
{
    const string Path = "Assets/Braxhorn/ObslugaK01K02/";
    static AudioClip Audio(string id) => BraxBiuraMM127.Audio(Path+id+".wav");

    internal static void Podlacz(Transform site,string k)
    {
        if(k!="K01" && k!="K02") return;
        bool ice=k=="K02";
        Transform Punkt(string name) => site.GetComponentsInChildren<Transform>(true).Single(x=>x.name==k+"_SLOT_"+name);
        var pos=site.InverseTransformPoint(Punkt("PRACOWNIK").position);
        var actor=BraxBiuraMM127.Obsada(site,Path+k+".glb",ice?"Lena":"Maks",pos+Vector3.up*1.48f);
        actor.powitanie=Audio(ice?"INTRO":"Maks0");
        var service=site.gameObject.AddComponent<BraxZamowienieMM127>();
        service.klient=Punkt("KLIENT");
        service.odbior=Punkt("ODBIOR");
        service.lody=ice;
        service.osoba=actor;
        service.pierwszy=ice?Audio("ICE"):actor.powitanie;
        service.drugi=Audio(ice?"WAFFLE":"Maks1");
        service.czekanie=ice?Audio("WAIT"):null;
        var nodes=actor.model.GetComponentsInChildren<Transform>(true);
        Renderer[] Produkt(params string[] names) => names.Select(n=>nodes.Single(t=>t.name==n))
             .SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
        service.produktA=ice ? Produkt("Rożek | chwyt i wydanie","Gałka • Malina","Gałka • Pistacja") : Produkt("K01_HAND_PROP_CUP");
        service.produktB=ice ? Produkt("Gofr • opakowanie") : Produkt("K01 | Filiżanka");
    }

    internal static void Sprawdz(Transform grupa)
    {
        var shops=grupa.GetComponentsInChildren<BraxZamowienieMM127>(true);
        if(shops.Length!=2) throw new InvalidOperationException("Oczekiwano tylko Maksa i Leny.");
        foreach(var s in shops)
        {
            int n=s.lody?1:0;
            if(s.transform!=grupa.GetChild(n) || !s.osoba || s.osoba.imie!=(s.lody?"Lena":"Maks") ||
               !s.klient || !s.odbior || !s.osoba.powitanie || !s.pierwszy || !s.drugi || (s.lody&&!s.czekanie) ||
               !s.osoba.ruch || s.osoba.ruch.length<(s.lody?23.9f:55.9f) ||
               s.produktA.Length==0 || s.produktB.Length==0)
                throw new InvalidOperationException("Sprawdź obsługę "+s.name);
        }
    }
}
