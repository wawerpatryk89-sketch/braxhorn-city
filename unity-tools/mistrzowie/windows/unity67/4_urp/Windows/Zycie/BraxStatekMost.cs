using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Statek wykonawcy (SERAFINA, P&M DIVINA) w naszej grze: drzwi same się otwierają przed graczem i zamykają za nim, przy windzie jest przycisk na następny pokład, a świecą tylko lampy w pobliżu (na statku są ich tysiące).
/// Listy wypełnia Editor/Windows/BraxStatki.cs przy składaniu; miejsca są w metrach statku, liczone od jego początku.</summary>
public sealed class BraxStatekMost : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public class Postoj { public Vector3 miejsce; public float kierunek; public int poklad; public GameObject co; }
    [Serializable] public class Winda { public List<Postoj> postoje = new List<Postoj>(); }
    public string nazwa = ""; public Transform[] drzwi = new Transform[0]; public Vector3[] drzwiPoz = new Vector3[0]; public Light[] swiatla = new Light[0]; public Vector3[] swiatlaPoz = new Vector3[0]; public List<Winda> windy = new List<Winda>();
    public int ileSwiatel = 48; public float zasiegSwiatel = 26f; public Vector3 polowa = new Vector3(120f, 25f, 20f), srodek;
    bool[] otwarte; float nastepny; readonly List<(float d, int i)> bliskie = new List<(float d, int i)>(); readonly HashSet<int> pala = new HashSet<int>(), nowe = new HashSet<int>();

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }
    void Start() { otwarte = new bool[drzwi.Length]; foreach (var l in swiatla) if (l) l.enabled = false; }

    static bool Przy(Vector3 a, Vector3 b, float r) { a -= b; return Mathf.Abs(a.y) < 2.2f && a.x * a.x + a.z * a.z < r * r; }
    void Update()
    {
        if (Time.time < nastepny) return; nastepny = Time.time + .15f; var g = BraxChampionsGry.Gracz; var k = Camera.main; if (!g || !k) return;
        var p = transform.InverseTransformPoint(g.transform.position); for (int i = 0; i < drzwi.Length; i++)
        {
            var d = drzwi[i]; if (!d || !d.gameObject.activeInHierarchy) continue;
            if (!otwarte[i]) { if (Przy(p, drzwiPoz[i], 1.7f)) { otwarte[i] = true; d.SendMessage("Uzyj", g.transform.position, SendMessageOptions.DontRequireReceiver); } }
            else if (!Przy(p, drzwiPoz[i], 2.9f)) { otwarte[i] = false; d.SendMessage("Ustaw", false, SendMessageOptions.DontRequireReceiver); }
        }
        var c = transform.InverseTransformPoint(k.transform.position); var o = c - srodek; bool blisko = Mathf.Abs(o.x) < polowa.x + 40f && Mathf.Abs(o.y) < polowa.y + 25f && Mathf.Abs(o.z) < polowa.z + 40f; bliskie.Clear(); nowe.Clear();
        if (blisko) { for (int i = 0; i < swiatlaPoz.Length; i++) { var v = swiatlaPoz[i] - c; v.y *= 2f; float q = v.sqrMagnitude; if (q < zasiegSwiatel * zasiegSwiatel) bliskie.Add((q, i)); } if (bliskie.Count > ileSwiatel) bliskie.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < bliskie.Count && i < ileSwiatel; i++) nowe.Add(bliskie[i].i); }
        foreach (int i in pala) if (!nowe.Contains(i) && swiatla[i]) swiatla[i].enabled = false; foreach (int i in nowe) if (!pala.Contains(i) && swiatla[i]) swiatla[i].enabled = true; pala.Clear(); pala.UnionWith(nowe);
    }

    Postoj Nastepny(Vector3 gracz)
    {
        var p = transform.InverseTransformPoint(gracz); foreach (var w in windy) for (int i = 0; i < w.postoje.Count; i++) if (w.postoje.Count > 1 && Przy(p, w.postoje[i].miejsce, 1.5f)) return w.postoje[(i + 1) % w.postoje.Count]; return null;
    }
    public string Kontekst(Vector3 gracz) { var n = Nastepny(gracz); return n == null ? "" : (BraxTeksty.Kod == "pl" ? "WINDA: POKŁAD " : BraxTeksty.Swiat("LIFT: DECK") + " ") + n.poklad; }
    public bool Wykonaj(Vector3 gracz)
    {
        var g = BraxChampionsGry.Gracz; var n = Nastepny(gracz); if (!g || n == null || g.Swimming || g.Wstrzymany || g.Martwy) return false;
        // pokład musi już stać, zanim gracz na nim stanie: daleki pokład bywa wyłączony
        if (n.co) n.co.SetActive(true); g.TravelTo(transform.TransformPoint(n.miejsce) + Vector3.up * .08f, n.kierunek + transform.eulerAngles.y - 180f); return true;
    }
}
