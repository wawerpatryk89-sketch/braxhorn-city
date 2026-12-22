#if BRAX_WINDOWS
using System;
using UnityEngine;

// DRZWI SIŁOWNI V5 (właściciel 22.12: „drzwi się otwierają, żeby też ładnie wyglądały”). 16 skrzydeł z H4_Doors.json: przesuwne i na
// zawiasach. Skrzydło otwiera się, gdy gracz podejdzie, i samo się zamyka. Otwarte albo w ruchu nie blokuje przejścia.
[DisallowMultipleComponent]
public sealed class BraxFitnessDrzwi : MonoBehaviour
{
    [Serializable] public class Poza { public float[] pos, rot; }
    [Serializable] public class Skrzydlo { public string node, kind; public Poza closed, open; public float[] size; public float trigger, time; }
    [Serializable] public class Spis { public Skrzydlo[] doors; }
    public TextAsset json;
    sealed class S { public Transform t; public Vector3 p0, p1, srodek; public Quaternion q0, q1; public float zasieg2, szybkosc, stan; public BoxCollider bryla; }
    S[] lista = Array.Empty<S>(); Transform korzen; BraxGymPlayer gracz; float nast; bool[] blisko;
    public int Liczba => lista.Length;

    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
    static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]).normalized;

    void Start()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.Find("Door_Entrance_L")) { korzen = t; break; }
        if (!korzen || !json) { Debug.LogError("BRAX_FITNESS drzwi: brak modelu albo spisu"); enabled = false; return; }
        var d = JsonUtility.FromJson<Spis>(json.text).doors; var l = new System.Collections.Generic.List<S>();
        foreach (var x in d)
        {
            var t = korzen.Find(x.node); if (!t) { Debug.LogError("BRAX_FITNESS brak skrzydła " + x.node); continue; }
            var s = new S { t = t, p0 = V(x.closed.pos), p1 = V(x.open.pos), q0 = Q(x.closed.rot), q1 = Q(x.open.rot), zasieg2 = (x.trigger + .4f) * (x.trigger + .4f), szybkosc = 1f / Mathf.Max(.2f, x.time) };
            var mf = t.GetComponentInChildren<MeshFilter>(true);
            if (mf && mf.sharedMesh)
            {
                s.bryla = mf.gameObject.AddComponent<BoxCollider>();      // skrzydło = jedna skrzynka z obrysu siatki
                s.bryla.center = mf.sharedMesh.bounds.center; s.bryla.size = Vector3.Max(mf.sharedMesh.bounds.size, Vector3.one * .05f);
                t.localPosition = s.p0; t.localRotation = s.q0;
                s.srodek = korzen.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center)); s.srodek.y = 0f;
            }
            else s.srodek = s.p0;
            l.Add(s);
        }
        // dwa skrzydła jednych drzwi otwierają się razem: wspólny środek
        for (int i = 0; i + 1 < l.Count; i++)
            if (l[i].t.name.EndsWith("_L") && l[i + 1].t.name == l[i].t.name.Substring(0, l[i].t.name.Length - 1) + "R") l[i].srodek = l[i + 1].srodek = (l[i].srodek + l[i + 1].srodek) * .5f;
        lista = l.ToArray(); blisko = new bool[lista.Length];
    }

    void Update()
    {
        if (!korzen) return;
        if (Time.time >= nast)
        {
            nast = Time.time + .1f;
            if (!gracz) gracz = BraxChampionsGry.Gracz;
            if (gracz)
            {
                var p = korzen.InverseTransformPoint(gracz.transform.position);
                bool zamk = BraxGodzinyMM.Zamkniety("SILOWNIA", gracz.transform.position);
                for (int i = 0; i < lista.Length; i++) { var d = p - lista[i].srodek; bool wej = lista[i].t.name.Contains("Entrance"); if (wej && zamk) { if (d.x * d.x + d.z * d.z < 9f && Mathf.Abs(d.y) < 2f) BraxGodzinyMM.Powiedz("SILOWNIA"); blisko[i] = false; continue; } blisko[i] = BraxGodzinyMM.Ktos(korzen.TransformPoint(lista[i].srodek), 2.2f) || Mathf.Abs(d.y) < 2f && d.x * d.x + d.z * d.z < lista[i].zasieg2; }
            }
        }
        for (int i = 0; i < lista.Length; i++)
        {
            var s = lista[i]; float cel = blisko[i] ? 1f : 0f; if (s.stan == cel) continue;
            s.stan = Mathf.MoveTowards(s.stan, cel, Time.deltaTime * s.szybkosc);
            float k = Mathf.SmoothStep(0f, 1f, s.stan);
            s.t.localPosition = Vector3.Lerp(s.p0, s.p1, k); s.t.localRotation = Quaternion.Slerp(s.q0, s.q1, k);
            if (s.bryla) s.bryla.enabled = s.stan < .02f;
        }
    }
}
#endif
