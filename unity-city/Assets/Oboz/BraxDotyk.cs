using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// OBÓZ — przyciski IMGUI, które działają palcem na telefonie. BŁĄD do 1.12: minigry stanowisk i pigułka ZAWODNIK
/// używały samego GUI.Button, a sterowanie gry wyłącza zamianę dotyku na mysz (BraxTouchControls:
/// Input.simulateMouseWithTouches = false) — na telefonie nic się nie dało nacisnąć (właściciel 1.12, 18:54:
/// „nic nie jest funkcjonalne”). Tu: mysz / edytor przez GUI.Button, telefon przez dotyk zaczęty w tej klatce
/// w prostokącie — jeden palec = jedno naciśnięcie, nawet gdy OnGUI wywołuje się kilka razy na klatkę.
/// </summary>
public static class BraxDotyk
{
    static int klatka = -1;
    static readonly List<int> zajete = new List<int>();

    /// <summary>Prostokąt w układzie IMGUI (y w dół). True raz na naciśnięcie.</summary>
    public static bool Klik(Rect r)
    {
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) return true;
        int n = Input.touchCount;
        if (n == 0) return false;
        if (Time.frameCount != klatka) { klatka = Time.frameCount; zajete.Clear(); }
        for (int i = 0; i < n; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase != TouchPhase.Began || zajete.Contains(t.fingerId)) continue;
            if (r.Contains(new Vector2(t.position.x, Screen.height - t.position.y))) { zajete.Add(t.fingerId); return true; }
        }
        return false;
    }

    /// <summary>Punkt dotyku (ekran, y w górę) w prostokącie IMGUI (y w dół).</summary>
    public static bool W(Vector2 ekran, Rect gui) => gui.Contains(new Vector2(ekran.x, Screen.height - ekran.y));
}
