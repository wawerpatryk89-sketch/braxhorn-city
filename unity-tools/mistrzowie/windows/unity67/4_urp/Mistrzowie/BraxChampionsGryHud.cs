using UnityEngine;

// Separate file (Unity keeps a MonoBehaviour in a scene only when the file name = the class name).
// ZAKAZ (właściciel 28.12.2026, 19:16): żadnych wielkich czerwonych napisów na ekranie, nigdy. Krótki komunikat jest mały, biały, w lewym dolnym rogu, i sam znika.
// O misjach gracz dowiaduje się z mapy i z planu zadań (BraxMapaMM, BraxMapaWyspyMM), nie z napisu.
public sealed class BraxChampionsGryHud : MonoBehaviour
{
    GUIStyle lab, maly; float rozmiar, sila; string ostatni = "";
    static readonly Color Ink = new Color(1f, 1f, 1f, .94f), Glass = new Color(.05f, .05f, .07f, .55f);

    void OnGUI()
    {
        if (BraxChampionsStanowisko.Aktywne || Event.current.type != EventType.Repaint) return;      // at a casino game its own screen shows all of it
        bool panel = Time.unscaledTime < BraxChampionsGry.PanelDo && !string.IsNullOrEmpty(BraxChampionsGry.Panel);
        bool blysk = Time.unscaledTime < BraxChampionsGry.BlyskDo && !string.IsNullOrEmpty(BraxChampionsGry.Blysk);
        sila = Mathf.MoveTowards(sila, blysk ? 1f : 0f, Time.unscaledDeltaTime * 4f); if (blysk) ostatni = BraxChampionsGry.Blysk; if (!panel && sila <= 0f) return;
        float s = Mathf.Min(Screen.width, Screen.height);
        if (lab == null || rozmiar != s)
        {
            rozmiar = s; lab = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(s * .024f), wordWrap = false };
            maly = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal, fontSize = Mathf.RoundToInt(s * .021f), wordWrap = true };
        }
        var old = GUI.color;
        if (panel)
        {
            string txt = BraxChampionsGry.Panel; float w = Mathf.Min(Screen.width - s * .1f, lab.CalcSize(new GUIContent(txt)).x + s * .06f), h = s * .052f; var r = new Rect((Screen.width - w) * .5f, s * .1f, w, h);
            GUI.color = Glass; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Ink; lab.normal.textColor = Ink; GUI.Label(r, txt, lab);
        }
        if (sila > 0f)
        {
            var t = new GUIContent(ostatni); float mx = s * .52f, w = Mathf.Min(mx, maly.CalcSize(t).x + 2f), h = maly.CalcHeight(t, w), od = s * .014f; var r = new Rect(s * .035f + od, Screen.height - s * .045f - od - h, w, h);
            GUI.color = new Color(.03f, .04f, .05f, .58f * sila); GUI.DrawTexture(new Rect(r.x - od, r.y - od, r.width + 2f * od, r.height + 2f * od), Texture2D.whiteTexture); GUI.color = new Color(1f, 1f, 1f, sila); maly.normal.textColor = Ink; GUI.Label(r, t, maly);
        }
        GUI.color = old;
    }
}
