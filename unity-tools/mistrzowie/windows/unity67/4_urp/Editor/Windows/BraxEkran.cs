// GRA NA CAŁY EKRAN TELEWIZORA W UNITY (właściciel 26.12, 05:03; punkt 167): bez ramek i pasków, piksel w piksel, więc obraz nie jest ściskany i nie migocze.
// Włącza się sama po GRAJ, znika po STOP. Menu MIASTO MISTRZÓW → „Gra na cały ekran” albo polecenie pilota „ekran 0”.
using System;
using System.Collections.Generic;
using System.Linq;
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
    static BraxEkran() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += () => Ustaw(); else if (s == PlayModeStateChange.ExitingPlayMode) Zamknij(); else if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += WrocScene; }; }
    [MenuItem(M, priority = 21)] static void Przelacz() { Pelny = !Pelny; Ustaw(); }
    [MenuItem(M, true)] static bool Stan() { Menu.SetChecked(M, Pelny); return true; }

    static EditorWindow Okno() { foreach (var o in Resources.FindObjectsOfTypeAll(Typ)) if (o.name == Nazwa) return (EditorWindow)o; return null; }
    static List<EditorWindow> Zwykle() { var l = new List<EditorWindow>(); foreach (var o in Resources.FindObjectsOfTypeAll(Typ)) if (o.name != Nazwa) l.Add((EditorWindow)o); return l; }
    static void WrocScene() { if (SessionState.GetBool("BraxScenaZamknieta", false) && !Application.isPlaying) { SessionState.SetBool("BraxScenaZamknieta", false); if (Resources.FindObjectsOfTypeAll<SceneView>().Length == 0) try { EditorWindow.GetWindow<SceneView>("Scene", false, Typ); } catch (Exception e) { Debug.LogWarning("BRAX_EKRAN widok sceny: " + e.Message); } } }
    static void Zamknij()
    {
        foreach (var z in Resources.FindObjectsOfTypeAll<BraxZaslona>()) try { if (z && z.maximized) z.maximized = false; } catch (Exception e) { Debug.LogWarning("BRAX_EKRAN układ okien: " + e.Message); }
        var o = Okno(); if (o) o.Close(); if (Zwykle().Count == 0) try
        {
            // zwykłe okno gry wraca na swoje miejsce w edytorze, w miejsce pustej karty
            var m = typeof(EditorWindow).GetMethods(BindingFlags.Public | BindingFlags.Static).First(x => x.Name == "GetWindow" && x.IsGenericMethodDefinition && x.GetParameters().Length == 3 && x.GetParameters()[2].ParameterType == typeof(Type[])); var g = (EditorWindow)m.MakeGenericMethod(Typ).Invoke(null, new object[] { "Game", false, new[] { typeof(BraxZaslona) } });
            var ix = Typ.GetProperty("selectedSizeIndex", F); int nr = SessionState.GetInt("BraxRozmiarOkna", -1); if (g && ix != null && ix.CanWrite && nr >= 0) ix.SetValue(g, nr);
        }
        catch (Exception e) { Debug.LogWarning("BRAX_EKRAN okno gry nie wróciło, otwórz Window → General → Game: " + e.Message); }
        foreach (var z in Resources.FindObjectsOfTypeAll<BraxZaslona>()) z.Close();
    }
    // Zwykłe okno gry musi zniknąć na czas grania, a nie tylko być zasłonięte: ta sama kamera liczona na zmianę w dwóch rozmiarach traci historię wygładzania (TAA) i wtedy migocze każda krawędź (26.12, 14:37, sprawdzone na zdjęciach).
    static void Zaslon()
    {
        var zw = Zwykle(); if (zw.Count == 0) return; var ix = Typ.GetProperty("selectedSizeIndex", F); if (ix != null) SessionState.SetInt("BraxRozmiarOkna", (int)ix.GetValue(zw[0])); if (Resources.FindObjectsOfTypeAll<BraxZaslona>().Length == 0) EditorWindow.GetWindow<BraxZaslona>("Gra na całym ekranie", false, Typ); foreach (var g in zw) if (g) g.Close();
        // pod spodem Unity rysowało jeszcze całą scenę, listę obiektów i inspektor, co klatkę (26.12, 21:39: 27 z 50 ms na klatkę). Pusta karta na całe okno edytora wyłącza to na czas gry, STOP przywraca układ
        foreach (var sv in Resources.FindObjectsOfTypeAll<SceneView>()) { SessionState.SetBool("BraxScenaZamknieta", true); sv.Close(); }
        EditorApplication.delayCall += () => { if (!Application.isPlaying) return; var z = Resources.FindObjectsOfTypeAll<BraxZaslona>().FirstOrDefault(); try { if (z && !z.maximized) z.maximized = true; } catch (Exception e) { Debug.LogWarning("BRAX_EKRAN układ okien: " + e.Message); } var w = Okno(); if (w) w.Focus(); };
    }
    /// <summary>dla pilota: jakie okna edytora są otwarte</summary>
    public static string Spis() => string.Join("; ", Resources.FindObjectsOfTypeAll<EditorWindow>().Select(w => w.GetType().Name + (w.name == Nazwa ? " (gra)" : "") + " " + w.position.width.ToString("F0") + "×" + w.position.height.ToString("F0") + (w.maximized ? " na całość" : "") + (w.docked ? " w układzie" : " osobno")));
    public static string Ustaw()
    {
        try
        {
            if (!Application.isPlaying || !Pelny) { Zamknij(); return "okno zwykłe"; }
            var w = Okno(); if (!w)
            {
                w = (EditorWindow)ScriptableObject.CreateInstance(Typ); w.name = Nazwa; var tb = Typ.GetProperty("showToolbar", F); if (tb != null && tb.CanWrite) tb.SetValue(w, false); else { var pb = Typ.GetField("m_ShowToolbar", F); if (pb != null) pb.SetValue(w, false); }
                w.ShowPopup();
            }
            Zaslon();
            float s = EditorGUIUtility.pixelsPerPoint; var r = new Rect(0f, 0f, Screen.currentResolution.width / s, Screen.currentResolution.height / s); w.minSize = r.size; w.maxSize = r.size; w.position = r;
            var ix = Typ.GetProperty("selectedSizeIndex", F); if (ix != null && ix.CanWrite) ix.SetValue(w, 0);      // „Free Aspect”: tyle punktów, ile ma ekran
            var nis = Typ.GetProperty("lowResolutionForAspectRatios", F); if (nis != null && nis.CanWrite) nis.SetValue(w, false); w.Focus(); w.Repaint(); string t = "cały ekran " + Screen.currentResolution.width + "×" + Screen.currentResolution.height + ", skala okien " + s + ", okien gry razem " + (Zwykle().Count + 1); Debug.Log("BRAX_EKRAN " + t); return t;
        }
        catch (Exception e) { Debug.LogWarning("BRAX_EKRAN nie wyszło: " + e.Message); Zamknij(); return "nie wyszło: " + e.Message; }
    }
}
