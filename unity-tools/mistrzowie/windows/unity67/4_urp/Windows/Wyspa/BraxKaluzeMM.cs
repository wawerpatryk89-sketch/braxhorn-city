#if BRAX_WINDOWS
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>KAŁUŻE NA DROGACH WYSPY (właściciel 28.12.2026, 21:18: „kałużę jak nadepniesz, efekt powinien być jakiś”): miejsca wzięte wprost z tekstury drogi, więc chlapie dokładnie tam, gdzie widać wodę</summary>
public static class BraxKaluzeMM
{
    const float K = 1.2944444f, Kr = .2f; static HashSet<long> kr; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f);
    static long Klucz(int x, int z) => ((long)x << 32) ^ (uint)z;
    static void Wczytaj() { kr = new HashSet<long>(); var t = Resources.Load<TextAsset>("Wyspa/kaluze"); if (!t) return; using (var b = new BinaryReader(new MemoryStream(t.bytes))) { int n = b.ReadInt32(); for (int i = 0; i < n; i++) { int x = b.ReadInt32(), z = b.ReadInt32(); kr.Add(Klucz(x, z)); } } }
    public static bool Jest(Vector3 p, float zapas = .12f)
    {
        if (!BraxWyspaGra.NaWyspie) return false; if (kr == null) Wczytaj(); float x = (p.x - Poz.x) / K, z = (p.z - Poz.z) / K; int a = Mathf.FloorToInt((x - zapas) / Kr), b = Mathf.FloorToInt((x + zapas) / Kr), c = Mathf.FloorToInt((z - zapas) / Kr), d = Mathf.FloorToInt((z + zapas) / Kr); for (int i = a; i <= b; i++) for (int j = c; j <= d; j++) if (kr.Contains(Klucz(i, j))) return true; return false;
    }
}
#endif
