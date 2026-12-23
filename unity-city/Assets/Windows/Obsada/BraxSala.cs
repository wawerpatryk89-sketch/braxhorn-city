#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// ŚWIATŁO WNĘTRZA DLA LUDZI: w galerii świecą sufity i listwy (materiały), a nie lampy Unity, więc postać dostaje to samo miękkie światło z góry,
// z przodu i od posadzki. Na dworze wszystko robi słońce i niebo.
[DisallowMultipleComponent]
public sealed class BraxSala : MonoBehaviour
{
    public Bounds obszar; [ColorUsage(false, true)] public Color gora = new Color(.62f, .64f, .70f), przod = new Color(.34f, .33f, .33f), dol = new Color(.10f, .10f, .13f);
    static readonly List<BraxSala> sale = new List<BraxSala>(); void OnEnable() { sale.Add(this); } void OnDisable() { sale.Remove(this); }
    public static void Swiatlo(BraxTwarz t, Vector3 p) { for (int i = 0; i < sale.Count; i++) if (sale[i].obszar.Contains(p)) { t.Swiatlo(sale[i].gora, sale[i].przod, sale[i].dol, true); return; } t.Swiatlo(Color.black, Color.black, Color.black, false); }
}
#endif
