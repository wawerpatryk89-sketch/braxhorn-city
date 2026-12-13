using UnityEngine;

// BYD2 zapisuje w=-1 także dla części powierzchni z UV o przeciwnej orientacji.
// CityStaticPBR odtwarza kierunek V jako cross(N, T) * w. Zły znak odwraca relief.
internal static class BraxR1StyczneOsiedla
{
    internal static int Popraw(Mesh mesh, Material mat, Vector3[] v, Vector3[] n,
                               Vector4[] tg, Vector2[] uv, int[] idx)
    {
        if (!BraxCityMaterials.IsCityMaterial(mat) || !mat.GetTexture("_BumpMap") ||
            mat.GetFloat("_BumpMap_texCoord") >= .5f) return 0;

        var orientacja = new sbyte[v.Length];
        var kierunekU = new Vector3[v.Length];
        for (int i = 0; i < idx.Length; i += 3)
        {
            int a = idx[i], b = idx[i + 1], c = idx[i + 2];
            Vector2 s = uv[b] - uv[a], t = uv[c] - uv[a];
            float det = s.x * t.y - s.y * t.x;
            if (Mathf.Abs(det) < 1e-8f) continue;
            Vector3 p = v[b] - v[a], q = v[c] - v[a];
            Vector3 pole = Vector3.Cross(p, q);
            Vector3 u = (p * t.y - q * s.y) / det;
            for (int j = i; j < i + 3; j++)
            {
                int k = idx[j];
                float strona = Vector3.Dot(pole, n[k]);
                if (Mathf.Abs(strona) < 1e-8f) continue;
                sbyte znak = (strona > 0f) == (det > 0f) ? (sbyte)1 : (sbyte)-1;
                // Szew z przeciwstawnymi orientacjami wymagałby podziału siatki.
                if (orientacja[k] != 0 && orientacja[k] != znak) orientacja[k] = 2;
                else orientacja[k] = znak;
                kierunekU[k] += u;
            }
        }

        int zmiany = 0;
        for (int k = 0; k < v.Length; k++)
        {
            int w = orientacja[k];
            if (w == 0 || w == 2) continue;
            var u = Vector3.ProjectOnPlane(kierunekU[k], n[k]).normalized;
            if (u.sqrMagnitude < .5f) continue;
            // Zachowaj wygładzone styczne na obłych częściach, gdy zgadzają się z UV.
            Vector3 stara = tg[k];
            if (Vector3.Dot(u, stara) < .9999f) tg[k] = new Vector4(u.x, u.y, u.z, w);
            else if (tg[k].w != w) tg[k].w = w;
            else continue;
            zmiany++;
        }
        if (zmiany > 0) mesh.tangents = tg;
        return zmiany;
    }
}
