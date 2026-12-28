using System;
using UnityEngine;

/// <summary>jeziora wyspy: prawdziwy brzeg i poziom wody każdego (z pliku jeziora.json kolegi), w układzie świata</summary>
public sealed class BraxWyspaJeziora : MonoBehaviour
{
    [Serializable] public sealed class Jezioro { public string nazwa; public float tafla; public Vector2[] brzeg; [NonSerialized] public Rect r; }
    public Jezioro[] jeziora; public static BraxWyspaJeziora Jest { get; private set; }
    void OnEnable() { Jest = this; foreach (var j in jeziora) { if (j.brzeg == null || j.brzeg.Length < 3) continue; Vector2 a = j.brzeg[0], b = a; foreach (var p in j.brzeg) { a = Vector2.Min(a, p); b = Vector2.Max(b, p); } j.r = Rect.MinMaxRect(a.x - .4f, a.y - .4f, b.x + .4f, b.y + .4f); } }
    void OnDisable() { if (Jest == this) Jest = null; }
    /// <summary>lustro wody pod tym miejscem, choćby bardzo nisko (skok z wysokiego pomostu); bez jeziora zostaje morze</summary>
    public static float TaflaPod(Vector3 p)
    {
        float y = -2.59f; if (Jest) { var q = new Vector2(p.x, p.z); foreach (var j in Jest.jeziora) { if (j.tafla <= y || j.tafla > p.y + .5f || !j.r.Contains(q)) continue; bool w = false; var b = j.brzeg; for (int i = 0, k = b.Length - 1; i < b.Length; k = i++) if (b[i].y > q.y != b[k].y > q.y && q.x < (b[k].x - b[i].x) * (q.y - b[i].y) / (b[k].y - b[i].y) + b[i].x) w = !w; if (w) y = j.tafla; } } return y;
    }
    /// <summary>najwyższe jezioro, w którego brzegu leży ten punkt</summary>
    public static bool Tafla(Vector3 p, out float y)
    {
        y = float.NegativeInfinity; if (!Jest) return false; var q = new Vector2(p.x, p.z); foreach (var j in Jest.jeziora)
        {
            if (j.tafla <= y || !j.r.Contains(q) || p.y < j.tafla - 14f || p.y > j.tafla + 2f) continue; bool w = false; var b = j.brzeg; for (int i = 0, k = b.Length - 1; i < b.Length; k = i++) if (b[i].y > q.y != b[k].y > q.y && q.x < (b[k].x - b[i].x) * (q.y - b[i].y) / (b[k].y - b[i].y) + b[i].x) w = !w; if (w) y = j.tafla;
        }
        return y > float.NegativeInfinity;
    }
}
