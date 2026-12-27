#if BRAX_WINDOWS
using UnityEngine;

// OGLĄDANIE RYNKU I BARTODZIEJÓW (właściciel 27.12, 00:16: „musimy to polatać, posprawdzać, co ma jeszcze poprawić”): na dole ekranu stoi nazwa tego, na co patrzy gracz,
// żeby każde zdjęcie od razu mówiło wykonawcy, który obiekt poprawić. Tylko w scenie do oglądania, w grze tego nie ma.
public sealed class BraxR1Podpis : MonoBehaviour
{
    readonly RaycastHit[] tr = new RaycastHit[64]; string napis = ""; float nast; GUIStyle st;
    void Update()
    {
        if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + .12f; napis = ""; var c = Camera.main; if (!c) return; var g = BraxChampionsGry.Gracz;
        int n = Physics.RaycastNonAlloc(c.ScreenPointToRay(new Vector3(Screen.width * .5f, Screen.height * .5f)), tr, 500f, ~0, QueryTriggerInteraction.Ignore); float naj = 1e9f; Transform t = null;
        for (int i = 0; i < n; i++) { var q = tr[i].collider.transform; if (tr[i].distance >= naj || g && q.IsChildOf(g.transform) || !q.IsChildOf(transform)) continue; naj = tr[i].distance; t = q; }
        if (!t) return; string pod = t.name; while (t.parent && t.parent.parent && t.parent.parent != transform) t = t.parent; if (!t.parent) return; napis = t.name + (pod != t.name && pod != "bryla" ? " / " + pod : "") + "   |   " + t.parent.name + ", " + Mathf.RoundToInt(naj / 1.2944f) + " m";
    }
    void OnGUI()
    {
        if (napis == "" || Event.current.type != EventType.Repaint || BraxInterfejs.Widoczny) return; int r = Mathf.Max(14, Screen.height / 40); if (st == null || st.fontSize != r) st = new GUIStyle(GUI.skin.label) { fontSize = r, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
        var p = new Rect(r * 1.4f, Screen.height - r * 2.7f, Screen.width * .8f, r * 1.7f); var w = st.CalcSize(new GUIContent(napis)); GUI.color = new Color(0f, 0f, 0f, .62f); GUI.DrawTexture(new Rect(p.x - r * .5f, p.y, w.x + r, p.height), Texture2D.whiteTexture); GUI.color = Color.white; st.normal.textColor = Color.white; GUI.Label(p, napis, st);
    }
}
#endif
