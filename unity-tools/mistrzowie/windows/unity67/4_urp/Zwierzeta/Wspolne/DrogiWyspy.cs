// Drogi wyspy: zwierzeta trzymaja sie w poblizu, zeby bylo je widac z jeepa (wlasciciel, 26.12.2026, 23:59). Punkty co kilka metrow zapisuje w scenie BraxWyspaZw.
using System.Collections.Generic; using UnityEngine;

public sealed class DrogiWyspy : MonoBehaviour
{
    public Vector3[] punkty = new Vector3[0]; static DrogiWyspy jest; void OnEnable() { jest = this; } void OnDisable() { if (jest == this) jest = null; }
    public static Vector3[] Lista { get { return Sa ? jest.punkty : new Vector3[0]; } }
    public static bool Sa { get { return jest && jest.punkty.Length > 4; } }
    public static int Nr(Vector3 p) { int b = 0; float bd = 1e12f; var l = jest.punkty; for (int i = 0; i < l.Length; i++) { float x = l[i].x - p.x, z = l[i].z - p.z, d = x * x + z * z; if (d < bd) { bd = d; b = i; } } return b; }
    public static Vector3 Najblizszy(Vector3 p) { return Sa ? jest.punkty[Nr(p)] : p + Vector3.forward * 10f; }
    public static float Od(Vector3 p) { if (!Sa) return 1e9f; var q = Najblizszy(p); return new Vector2(q.x - p.x, q.z - p.z).magnitude; }
    /// <summary>suche miejsce "bok" jednostek od drogi, najwyzej "daleko" od zwierzecia, po tej stronie, po ktorej stoi (rzadziej po drugiej)</summary>
    public static bool Obok(Vector3 p, float bok, float daleko, Zwierze z, out Vector3 w)
    {
        w = p; if (!Sa) return false; var l = jest.punkty; int n0 = Nr(p); for (int i = 0; i < 24; i++) { int n = Mathf.Clamp(n0 + Random.Range(-10, 11), 1, l.Length - 2); if ((l[n] - p).sqrMagnitude > daleko * daleko) continue; var k = l[n + 1] - l[n - 1]; k.y = 0f; if (k.sqrMagnitude < .01f || k.sqrMagnitude > 900f) continue; var b = Vector3.Cross(Vector3.up, k.normalized); float s = Vector3.Dot(p - l[n], b) < 0f ? -1f : 1f; if (Random.value < .12f) s = -s; if (z.Grunt(l[n] + b * s * bok, out w) && (w - p).sqrMagnitude > 9f) return true; } return false;
    }
}
