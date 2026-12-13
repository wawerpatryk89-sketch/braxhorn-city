using UnityEngine;

// ogolny.py: lukarna() i ozdoby_sciany() zmieniają kolejność punktów B i C
// dla zwrotu trójkąta, ale zapisują UV w pierwotnej kolejności. Odtwarzamy
// tę samą zamianę wyłącznie przy zgodności wymiarów geometrii i układu UV.
internal static class BraxR1ScianyUV
{
    static bool Blisko(float x, float cel) => Mathf.Abs(x - cel) < .003f;
    static Vector2 Poziom(Vector3 p) => new Vector2(p.x, p.z);

    internal static int Popraw(string g, string mn, Vector3[] v, Vector3[] n,
                               Vector4[] tg, Vector2[] uv, Vector2[] uv2, int[] idx)
    {
        // Grupy k<numer>#<część> z rynek.py. Nie dotyczy placu i ulic.
        if (g.Length < 4 || g[0] != 'k') return 0;
        int podzial = g.IndexOf('#');
        if (podzial < 2 || podzial == g.Length - 1) return 0;
        for (int j = 1; j < g.Length; j++)
            if (j != podzial && (g[j] < '0' || g[j] > '9')) return 0;
        if (!(mn == "opaska" || mn.StartsWith("k_", System.StringComparison.Ordinal) ||
              mn.StartsWith("dl_", System.StringComparison.Ordinal) ||
              mn.StartsWith("c_", System.StringComparison.Ordinal) ||
              mn.StartsWith("s_", System.StringComparison.Ordinal))) return 0;
        float k = BraxClaudeOsiedle.K;
        var uzycia = new int[v.Length];
        foreach (int j in idx) uzycia[j]++;
        bool Osobny(int j) => uzycia[j] == 1 && Mathf.Abs(n[j].y) < .001f &&
                               uv2[j].x == 0f && uv2[j].y == 0f;
        int zmiany = 0;
        for (int i = 0; i < idx.Length; i += 3)
        {
            int a = idx[i], b = idx[i + 1], c = idx[i + 2];
            if (uv[a].x != 0f || uv[a].y != 0f || !Osobny(a) || !Osobny(b) || !Osobny(c)) continue;
            Vector3 p = (v[b] - v[a]) / k, q = (v[c] - v[a]) / k;
            Vector2 s = uv[b] / k, t = uv[c] / k;
            bool policzek = mn != "opaska" && s.x == 0f && t.x > .05f &&
                Blisko(s.y, 1.45f) && Blisko(t.y, 1.45f) && Blisko(p.y, 1.45f) && Blisko(q.y, 1.45f) &&
                Poziom(q).magnitude < .003f && Blisko(Poziom(p).magnitude, t.x);
            bool szczyt = s.y == 0f && s.x > .3f && Blisko(2 * t.x, s.x) &&
                Blisko(q.y, 0f) && Poziom(p - q * .5f).magnitude < .003f &&
                (mn == "opaska"
                    ? Blisko(t.y, .3f) && Blisko(p.y, .27f) && Blisko(Poziom(q).magnitude, s.x - .2f)
                    : Blisko(t.y, .5f) && Blisko(p.y, .48f) && Blisko(s.x, 1.3f) && Blisko(Poziom(q).magnitude, 1.3f));
            if (!policzek && !szczyt) continue;
            var normalna = Vector3.Cross(p, q).normalized;
            if (Vector3.Dot(normalna, n[a]) < .999f || Vector3.Dot(normalna, n[b]) < .999f ||
                Vector3.Dot(normalna, n[c]) < .999f) continue;

            Vector2 staryB = uv[b];
            uv[b] = uv[c];
            uv[c] = staryB;
            Vector3 u = (policzek ? p - q : q).normalized;
            tg[a] = tg[b] = tg[c] = new Vector4(u.x, u.y, u.z, Mathf.Sign(Vector3.Cross(normalna, u).y));
            zmiany++;
        }
        return zmiany;
    }
}
