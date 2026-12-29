#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

/// <summary>Na posadzkach i pod budynkami nowej dzielnicy nie rośnie trawa miasta (właściciel 29.12.2026, 18:26: „ławki gdzieś na trawie”). Mapa kratek liczona razem z układem dzielnicy, w metrach od jej środka.</summary>
public sealed class BraxMaskaTrawy : MonoBehaviour
{
    public int nx, nz; public float krok = .2f; public Vector2 od; [HideInInspector] public byte[] bity = new byte[0]; Vector3 p; float k = 1f;
    static readonly List<BraxMaskaTrawy> maski = new List<BraxMaskaTrawy>();
    void OnEnable() { p = transform.position; k = transform.lossyScale.x; maski.Add(this); BraxChampionsTrawa3DDane.Zajete = Zajete; BraxChampionsTrawa3D.OdNowa(); }
    void OnDisable() { maski.Remove(this); if (maski.Count == 0) BraxChampionsTrawa3DDane.Zajete = null; BraxChampionsTrawa3D.OdNowa(); }
    static bool Zajete(float x, float z) { foreach (var m in maski) if (m.Tu(x, z)) return true; return false; }
    bool Tu(float x, float z)
    {
        int ix = Mathf.FloorToInt(((x - p.x) / k - od.x) / krok), iz = Mathf.FloorToInt(((z - p.z) / k - od.y) / krok); if (ix < 0 || iz < 0 || ix >= nx || iz >= nz) return false; int b = iz * nx + ix; return (bity[b >> 3] & 1 << (b & 7)) != 0;
    }
}
#endif
