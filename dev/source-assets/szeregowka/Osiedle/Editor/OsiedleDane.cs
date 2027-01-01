using System;

namespace Osiedle.Edytor
{
    [Serializable] public class DaneWezel
    {
        public string n, r, typ, k, nazwa, grupa, zespol, swiatlo;
        public int ukryj, start, idx, okr, kula, obrot, sr;
        public float[] os, przod, pkt;
        public float kat, dyst, czas, wys, gora, w, h, masa, moc, promien, skala, szer;
    }
    [Serializable] public class DaneSwiatlo { public int typ, start; public string n, grupa; public float[] p, d, kol; public float moc, kat; }
    [Serializable] public class DaneModel { public string model; public DaneWezel[] wezly; public DaneSwiatlo[] swiatla; public float[] poz; }
    [Serializable] public class DaneMaterial { public string n, a, nm, m; public float[] kol, em; public float gl, met, bump; public int tryb, dwu, mirror, lamp, emtex; }
    [Serializable] public class DaneMaterialy { public DaneMaterial[] materialy; }
    [Serializable] public class DaneRoslina { public string k, kol; public int lod1, t0, t1; public float h, r; }
    [Serializable] public class DaneSztuka { public string k; public float[] p, s; public float z; }
    [Serializable] public class DaneTrawa { public float[] r, h, s; public float g, z; }
    [Serializable] public class DaneSasiad { public float[] p; public float z; }
    [Serializable] public class DaneUklad { public DaneRoslina[] rosliny; public DaneSztuka[] sztuki; public DaneTrawa[] trawa; public DaneSasiad[] sasiedzi; }
}
