// GRA NA CAŁY EKRAN TELEWIZORA W UNITY (właściciel 26.12, 05:03; punkt 167): bez ramek i pasków, piksel w piksel, więc obraz nie jest ściskany i nie migocze.
// Włącza się sama po GRAJ, znika po STOP. Menu MIASTO MISTRZÓW → „Gra na cały ekran” albo polecenie pilota „ekran 0”.
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public sealed class BraxZaslona : EditorWindow { void OnGUI() => GUILayout.Label("Gra działa na całym ekranie. STOP albo menu MIASTO MISTRZÓW → „Gra na cały ekran” przywraca okno.", EditorStyles.wordWrappedLabel); }

[InitializeOnLoad]
public static class BraxEkran
{
    const string M = "MIASTO MISTRZÓW/Gra na cały ekran", Nazwa = "BRAXHORN na cały ekran"; const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Type Typ = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
    public static bool Pelny { get => EditorPrefs.GetBool("BraxPelnyEkran", true); set => EditorPrefs.SetBool("BraxPelnyEkran", value); }
    static BraxEkran() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Ustaw(); else if (s == PlayModeStateChange.ExitingPlayMode) Zamknij(); }; }
    [MenuItem(M, priority = 21)] static void Przelacz() { Pelny = !Pelny; Ustaw(); }
    [MenuItem(M, true)] static bool Stan() { Menu.SetChecked(M, Pelny); return true; }

    static EditorWindow Okno() { foreach (var o in Resources.FindObjectsOfTypeAll(Typ)) if (o.name == Nazwa) return (EditorWindow)o; return null; }
    static void Zamknij() { var o = Okno(); if (o) o.Close(); foreach (var z in Resources.FindObjectsOfTypeAll<BraxZaslona>()) z.Close(); }
    // zwykłe okno gry w edytorze liczyłoby ten sam obraz drugi raz, więc na czas grania zakrywa je pusta karta
    static void Zaslon() { if (Resources.FindObjectsOfTypeAll<BraxZaslona>().Length == 0) EditorWindow.GetWindow<BraxZaslona>("Gra na całym ekranie", false, Typ); }
    public static string Ustaw()
    {
        try
        {
            if (!Application.isPlaying || !Pelny) { Zamknij(); return "okno zwykłe"; }
            var w = Okno(); if (!w)
            {
                Zaslon();
                w = (EditorWindow)ScriptableObject.CreateInstance(Typ); w.name = Nazwa; var tb = Typ.GetProperty("showToolbar", F); if (tb != null && tb.CanWrite) tb.SetValue(w, false); else { var pb = Typ.GetField("m_ShowToolbar", F); if (pb != null) pb.SetValue(w, false); }
                w.ShowPopup();
            }
            float s = EditorGUIUtility.pixelsPerPoint; var r = new Rect(0f, 0f, Screen.currentResolution.width / s, Screen.currentResolution.height / s); w.minSize = r.size; w.maxSize = r.size; w.position = r;
            var ix = Typ.GetProperty("selectedSizeIndex", F); if (ix != null && ix.CanWrite) ix.SetValue(w, 0);      // „Free Aspect”: tyle punktów, ile ma ekran
            var nis = Typ.GetProperty("lowResolutionForAspectRatios", F); if (nis != null && nis.CanWrite) nis.SetValue(w, false); w.Focus(); w.Repaint(); string t = "cały ekran " + Screen.currentResolution.width + "×" + Screen.currentResolution.height + ", skala okien " + s; Debug.Log("BRAX_EKRAN " + t); return t;
        }
        catch (Exception e) { Debug.LogWarning("BRAX_EKRAN nie wyszło: " + e.Message); Zamknij(); return "nie wyszło: " + e.Message; }
    }
}
