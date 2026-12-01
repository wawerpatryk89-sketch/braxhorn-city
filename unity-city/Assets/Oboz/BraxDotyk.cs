using UnityEngine;

/// <summary>
/// OBÓZ — przyciski IMGUI na telefonie. POPRAWKA 01.12: filmy właściciela z APK 5e822b1 pokazują, że minigry
/// stanowisk z samym GUI.Button reagowały na palec (IMGUI na Androidzie dostaje dotyk niezależnie od
/// Input.simulateMouseWithTouches). Dodatkowa ścieżka z własnym odczytem dotyku dawała więc DWA naciśnięcia na jedno
/// stuknięcie (pigułka otwierała się i od razu zamykała, minigra liczyła podwójnie) — usunięta. Zostaje samo
/// GUI.Button, jedno naciśnięcie = jeden klik.
/// </summary>
public static class BraxDotyk
{
    /// <summary>Prostokąt w układzie IMGUI (y w dół). True raz na naciśnięcie (mysz i palec przez IMGUI).</summary>
    public static bool Klik(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

    /// <summary>Punkt dotyku (ekran, y w górę) w prostokącie IMGUI (y w dół).</summary>
    public static bool W(Vector2 ekran, Rect gui) => gui.Contains(new Vector2(ekran.x, Screen.height - ekran.y));
}
