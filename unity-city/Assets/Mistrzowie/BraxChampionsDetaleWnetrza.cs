using UnityEngine;

// Wyłącznie nieruchome wyposażenie tej samej sceny. Obiekt, fizyka,
// obsługa drzwi, TV i źródła dźwięku działają niezależnie od rysowania.
[DisallowMultipleComponent]
public sealed class BraxChampionsDetaleWnetrza : MonoBehaviour
{
    public Renderer[] detale;
    public Bounds[] granice;
    public float[] promienie;
    float nastepna;
    Transform gracz;

    void OnEnable() { nastepna = 0f; }

    void LateUpdate()
    {
        if (Time.unscaledTime < nastepna || detale == null) return;
        nastepna = Time.unscaledTime + .1f;
        var kam = Camera.main;
        if (!gracz)
        {
            var osoba = FindAnyObjectByType<BraxGymPlayer>();
            if (osoba) gracz = osoba.transform;
        }
        bool wszystkie = BraxChampionsObszary.Wszystko || (!kam && !gracz);
        Vector3 oko = kam ? kam.transform.position : Vector3.zero;
        Vector3 postac = gracz ? gracz.position : oko;
        if (!kam) oko = postac;
        for (int i = 0; i < detale.Length; i++)
        {
            var r = detale[i];
            if (!r) continue;
            // Próg wyjścia jest większy. Nie zmieniaj Renderer.enabled ani ustawień LOD.
            float prog = promienie[i] + (r.forceRenderingOff ? 0f : 12f);
            bool ukryj = !wszystkie && granice[i].SqrDistance(oko) > prog * prog &&
                          granice[i].SqrDistance(postac) > prog * prog;
            if (r.forceRenderingOff != ukryj) r.forceRenderingOff = ukryj;
        }
    }

    void OnDisable()
    {
        if (detale != null) foreach (var r in detale) if (r) r.forceRenderingOff = false;
    }
}
