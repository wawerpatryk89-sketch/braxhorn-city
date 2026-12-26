using UnityEngine;

// Każdy napis rysowany przez GUI przechodzi przez BraxTeksty.Auto, więc ponad pięćdziesiąt starych ekranów mówi językiem gracza bez zmian w ich kodzie.
// Klasa bez przestrzeni nazw przesłania UnityEngine.GUI w kodzie gry (nie w edytorze, dlatego internal); reszta wywołań idzie prosto do Unity.
internal static class GUI
{
    /// <summary>trwa film (wejście na arenę): zwykły pasek, mapa i podpowiedzi znikają bez zmian w ich kodzie</summary>
    internal static bool Film;
    static string J(string s) => BraxTeksty.Auto(s);
    static readonly GUIContent bufor = new GUIContent();
    static GUIContent J(GUIContent c) { if (c == null || string.IsNullOrEmpty(c.text)) return c; string t = BraxTeksty.Auto(c.text); if (ReferenceEquals(t, c.text)) return c; bufor.text = t; bufor.image = c.image; bufor.tooltip = c.tooltip; return bufor; }

    public static Color color { get => UnityEngine.GUI.color; set => UnityEngine.GUI.color = value; }
    public static Color backgroundColor { get => UnityEngine.GUI.backgroundColor; set => UnityEngine.GUI.backgroundColor = value; }
    public static Color contentColor { get => UnityEngine.GUI.contentColor; set => UnityEngine.GUI.contentColor = value; }
    public static GUISkin skin { get => UnityEngine.GUI.skin; set => UnityEngine.GUI.skin = value; }
    public static int depth { get => UnityEngine.GUI.depth; set => UnityEngine.GUI.depth = value; }
    public static bool enabled { get => UnityEngine.GUI.enabled; set => UnityEngine.GUI.enabled = value; }
    public static bool changed { get => UnityEngine.GUI.changed; set => UnityEngine.GUI.changed = value; }
    public static Matrix4x4 matrix { get => UnityEngine.GUI.matrix; set => UnityEngine.GUI.matrix = value; }

    public static void Label(Rect r, string t) { if (!Film) UnityEngine.GUI.Label(r, J(t)); }
    public static void Label(Rect r, string t, GUIStyle s) { if (!Film) UnityEngine.GUI.Label(r, J(t), s); }
    public static void Label(Rect r, GUIContent c) { if (!Film) UnityEngine.GUI.Label(r, J(c)); }
    public static void Label(Rect r, GUIContent c, GUIStyle s) { if (!Film) UnityEngine.GUI.Label(r, J(c), s); }
    public static void Label(Rect r, Texture t) { if (!Film) UnityEngine.GUI.Label(r, t); }
    public static bool Button(Rect r, string t) => !Film && UnityEngine.GUI.Button(r, J(t));
    public static bool Button(Rect r, string t, GUIStyle s) => !Film && UnityEngine.GUI.Button(r, J(t), s);
    public static bool Button(Rect r, GUIContent c) => !Film && UnityEngine.GUI.Button(r, J(c));
    public static bool Button(Rect r, GUIContent c, GUIStyle s) => !Film && UnityEngine.GUI.Button(r, J(c), s);
    public static bool Button(Rect r, Texture t) => !Film && UnityEngine.GUI.Button(r, t);
    public static bool Button(Rect r, Texture t, GUIStyle s) => !Film && UnityEngine.GUI.Button(r, t, s);
    public static void Box(Rect r, string t) { if (!Film) UnityEngine.GUI.Box(r, J(t)); }
    public static void Box(Rect r, string t, GUIStyle s) { if (!Film) UnityEngine.GUI.Box(r, J(t), s); }
    public static void Box(Rect r, GUIContent c) { if (!Film) UnityEngine.GUI.Box(r, J(c)); }
    public static void Box(Rect r, GUIContent c, GUIStyle s) { if (!Film) UnityEngine.GUI.Box(r, J(c), s); }
    public static void Box(Rect r, Texture t) { if (!Film) UnityEngine.GUI.Box(r, t); }
    public static int Toolbar(Rect r, int nr, string[] t) => UnityEngine.GUI.Toolbar(r, nr, System.Array.ConvertAll(t, J));
    public static int Toolbar(Rect r, int nr, string[] t, GUIStyle s) => UnityEngine.GUI.Toolbar(r, nr, System.Array.ConvertAll(t, J), s);
    public static bool Toggle(Rect r, bool v, string t) => UnityEngine.GUI.Toggle(r, v, J(t));
    public static bool Toggle(Rect r, bool v, string t, GUIStyle s) => UnityEngine.GUI.Toggle(r, v, J(t), s);

    public static void DrawTexture(Rect r, Texture t) { if (!Film) UnityEngine.GUI.DrawTexture(r, t); }
    public static void DrawTexture(Rect r, Texture t, ScaleMode m) { if (!Film) UnityEngine.GUI.DrawTexture(r, t, m); }
    public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alfa) { if (!Film) UnityEngine.GUI.DrawTexture(r, t, m, alfa); }
    public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alfa, float prop) { if (!Film) UnityEngine.GUI.DrawTexture(r, t, m, alfa, prop); }
    public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alfa, float prop, Color k, float ramka, float rog) { if (!Film) UnityEngine.GUI.DrawTexture(r, t, m, alfa, prop, k, ramka, rog); }
    public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { if (!Film) UnityEngine.GUI.DrawTextureWithTexCoords(r, t, uv); }
    public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv, bool alfa) { if (!Film) UnityEngine.GUI.DrawTextureWithTexCoords(r, t, uv, alfa); }
    public static void BeginGroup(Rect r) => UnityEngine.GUI.BeginGroup(r);
    public static void BeginGroup(Rect r, GUIStyle s) => UnityEngine.GUI.BeginGroup(r, s);
    public static void EndGroup() => UnityEngine.GUI.EndGroup();
    public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect w) => UnityEngine.GUI.BeginScrollView(r, p, w);
    public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect w, bool h, bool v) => UnityEngine.GUI.BeginScrollView(r, p, w, h, v);
    public static Vector2 BeginScrollView(Rect r, Vector2 p, Rect w, GUIStyle h, GUIStyle v) => UnityEngine.GUI.BeginScrollView(r, p, w, h, v);
    public static void EndScrollView() => UnityEngine.GUI.EndScrollView();
    public static float HorizontalSlider(Rect r, float v, float a, float b) => UnityEngine.GUI.HorizontalSlider(r, v, a, b);
    public static float HorizontalSlider(Rect r, float v, float a, float b, GUIStyle s, GUIStyle u) => UnityEngine.GUI.HorizontalSlider(r, v, a, b, s, u);
    public static void FocusControl(string n) => UnityEngine.GUI.FocusControl(n);
}
