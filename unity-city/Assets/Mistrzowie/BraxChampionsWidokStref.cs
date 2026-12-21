using System;
using UnityEngine;

// Wyłącznie zmiana obrazu. Nie wyłączamy drzwi, pływania, kolizji, audio ani animacji.
[DisallowMultipleComponent]
public sealed class BraxChampionsWidokStref : MonoBehaviour
{
    [Serializable]
    public sealed class Grupa
    {
        public Renderer skan;
        public Renderer[] oryginal;
        public Bounds granice;
        public bool hala;
        [NonSerialized] public int stan;

        public void Ustaw(bool pelna)
        {
            int nowy = pelna ? 1 : -1;
            if (stan == nowy) return;
            foreach (var r in oryginal) if (r) r.forceRenderingOff = !pelna;
            if (skan) skan.forceRenderingOff = pelna;
            stan = nowy;
        }
    }

    public Grupa[] grupy = Array.Empty<Grupa>();
    public Vector3[] drzwi = Array.Empty<Vector3>();
    float nastepny, szukaj;
    Transform gracz;
    Camera kamera;

    void OnEnable() { nastepny = szukaj = 0f; }
    void OnDisable() { foreach (var g in grupy) g.Ustaw(true); }

    void LateUpdate()
    {
        float t = Time.unscaledTime;
        if (t < nastepny) return;
        nastepny = t + .1f;
        if (!kamera || !kamera.isActiveAndEnabled) kamera = Camera.main;
        if (!gracz && t >= szukaj)
        {
            szukaj = t + 1f;
            var p = FindAnyObjectByType<BraxGymPlayer>();
            if (p) gracz = p.transform;
        }
        Vector3 oko = kamera ? kamera.transform.position : gracz ? gracz.position : Vector3.zero;
        Vector3 osoba = gracz ? gracz.position : oko;
        bool wszystko = BraxChampionsObszary.Wszystko || (!kamera && !gracz);
        float skala = kamera ? BraxChampionsZasiegWidzenia.SkalaDetalu(kamera.pixelHeight, kamera.fieldOfView) : 1f;
        foreach (var g in grupy)
        {
            // Wejście 30 jak E1, wyjście z zapasem jak wyposażenie. Zieleń wg
            // rozmiaru komórki. Jej zasięg nigdy nie zależy od drzwi budynku.
            float prog = (g.hala ? 30f : g.granice.size.magnitude) * skala + (g.stan > 0 ? 12f : 0f);
            float d2 = Mathf.Min(g.granice.SqrDistance(oko), g.granice.SqrDistance(osoba));
            if (g.hala)
                foreach (var wejscie in drzwi)
                    if (g.granice.SqrDistance(wejscie) <= 30f * 30f)
                        d2 = Mathf.Min(d2, Mathf.Min((oko - wejscie).sqrMagnitude, (osoba - wejscie).sqrMagnitude));
            g.Ustaw(wszystko || !g.skan || d2 <= prog * prog);
        }
    }
}
