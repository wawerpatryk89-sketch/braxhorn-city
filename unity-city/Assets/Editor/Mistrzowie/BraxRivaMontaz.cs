using System;
using Braxhorn.Riva;
using UnityEditor;
using UnityEngine;

public static class BraxRivaMontaz
{
    [Serializable] sealed class Fleet { public Entry[] items=null; }
    [Serializable] sealed class Entry { public string id=null, file=null; }

    public static void Podlacz(BraxRiva shop)
    {
        const string root="Assets/Braxhorn/Riva/";
        var json=AssetDatabase.LoadAssetAtPath<TextAsset>(root+"Flota.json");
        var fleet=JsonUtility.FromJson<Fleet>("{\"items\":"+json.text+"}").items;
        var catalog=RivaCatalog.Create();
        shop.models=new GameObject[catalog.Length];
        for(int i=0;i<catalog.Length;i++)
        {
            var entry=Array.Find(fleet,e=>e.id==catalog[i].Id);
            if(entry==null)throw new InvalidOperationException("Riva: brak pozycji "+catalog[i].Id);
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(root+"Flota/"+entry.file);
            if(!model)throw new InvalidOperationException("Riva: brak pojazdu "+entry.file);
            shop.models[i]=model;
        }
    }
}
