// Do unity-city/Assets/Editor/Mistrzowie. Wywołać po ustawieniu każdej posesji.
// Zależności opisano w 00_START_BRAXHORN_X1130_WYKONAWCA.md.
#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using Braxhorn.Coast;

public static class BraxX1130Montaz
{
    const string Katalog = "Assets/Braxhorn/WilleNabrzeze/";
    static T Dodaj<T>(Transform root) where T : Component
    {
        var t = root.GetComponent<T>();
        return t ? t : root.gameObject.AddComponent<T>();
    }
    static Transform Jeden(Transform root,string klucz)
    {
        Transform wynik = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != klucz) continue;
            if (wynik) throw new InvalidOperationException("Powielony obiekt " + klucz);
            wynik = t;
        }
        if (!wynik) throw new InvalidOperationException("Brak obiektu " + klucz);
        return wynik;
    }

    public static void Podlacz(Transform root, int numer)
    {
        if (Application.isPlaying || !root || !root.gameObject.scene.IsValid() || !root.gameObject.activeInHierarchy ||
            numer < 1 || numer > 6) throw new InvalidOperationException("Oczekiwano pojedynczej aktywnej willi 1–6 w scenie roboczej edytora.");
        var id = "V" + numer.ToString("00");
        if (root.name != id) throw new InvalidOperationException("Wskaż węzeł "+id+" bezpośrednio z GLB.");
        var ruch = AssetDatabase.LoadAssetAtPath<TextAsset>(Katalog + id + ".json");
        var punkty = AssetDatabase.LoadAssetAtPath<TextAsset>(Katalog + id + "_Home.json");
        if (!ruch || !punkty) throw new InvalidOperationException(id + " wymaga obu plików JSON w "+Katalog);
        var definicja = JsonUtility.FromJson<BraxhornVilla.Definition>(ruch.text);
        var dane = JsonUtility.FromJson<BraxhornHome.Definition>(punkty.text);
        if (definicja == null || definicja.moves == null || definicja.moves.Length != 14 || dane == null ||
            dane.points == null || dane.points.Length == 0) throw new InvalidOperationException(id + " niepełne dane.");
        foreach (var m in definicja.moves) Jeden(root,m.node);
        var tv = Jeden(root,"TV_GAME");
        var muzyka = Jeden(root,"MUSIC_GAME");
        if ((root.lossyScale - Vector3.one*BraxClaudeOsiedle.K).sqrMagnitude>.000001f)
            throw new InvalidOperationException(id+" błędna skala.");
        if (Mathf.Abs(Quaternion.Angle(root.rotation,Quaternion.Euler(0f,-90f,0f)))>.01f)
            throw new InvalidOperationException(id+" sprawdź obrót przy ulicy X1130.");
        var sofa = Array.Find(dane.points, q=>q.id=="Couch");
        var ekran = Array.Find(dane.points, q=>q.id=="Television");
        if (sofa == null || ekran == null || Vector3.Distance(tv.position,root.TransformPoint(ekran.Anchor))>.002f ||
            Vector3.Dot(tv.forward,(root.TransformPoint(sofa.Anchor)-tv.position).normalized) < .995f)
            throw new InvalidOperationException(id + " niezgodna oś TV. Sprawdź konwersję glTFast.");
        foreach (var p in dane.points) if (p.kind=="Tap" || p.kind=="Bath" || p.kind=="Shower") Jeden(root,p.node);
        var v = Dodaj<BraxhornVilla>(root);
        var h = Dodaj<BraxhornHome>(root);
        var pos = Dodaj<BraxWilleX1130Siedzenia>(root);
        if (h.actionReceiver && h.actionReceiver!=pos) throw new InvalidOperationException("Willa ma już inny odbiornik akcji. Sprawdź konfigurację.");
        if (h.tracks!=null && h.tracks.Length!=0) throw new InvalidOperationException("Przed montażem usuń podwójną obsługę muzyki.");
        v.configuration = ruch;
        v.buildColliders = true;
        v.initializeOnStart = true;
        h.configuration = punkty;
        h.initializeOnStart = true;
        h.villa = v;
        h.actionReceiver = pos;
        EditorUtility.SetDirty(v);
        EditorUtility.SetDirty(pos);
        EditorUtility.SetDirty(h);
        BraxChampionsWilleX1130AV.Zamontuj(root,numer);
        var odbiorniki = root.GetComponentsInChildren<BraxTelewizor>(true);
        if (odbiorniki.Length!=1 || !odbiorniki[0].transform.IsChildOf(tv) || odbiorniki[0].wlaczony ||
            !odbiorniki[0].enabled || !odbiorniki[0].wylaczony ||
            odbiorniki[0].GetComponent<Renderer>().sharedMaterial!=odbiorniki[0].wylaczony)
            throw new InvalidOperationException(id+" nie udało się zamontować wyłączonego telewizora.");
        if (muzyka.GetComponentsInChildren<BraxClaudeGrajek>(true).Length!=1)
            throw new InvalidOperationException(id+" sprawdź montaż sprzętu muzycznego.");
        Debug.Log(id+" | przydzielono sterowanie, TV, sprzęt muzyczny i miejsca. Konieczny test w grze.");
    }
}
#endif
