using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Wymiary z Villa(), w metrach Osiedla. Przed obrotem i podziałem miasta każdy ogród należy do swojego domu.
public static partial class BraxClaudeOsiedle
{
    public const float DnoOsiedla = -1.65f;
    const float CofniecieStrefy = .35f, LustroOsiedla = .12f;

    // W kwadracie wyciętym w terenie łączymy okrągły rant z narożnikami tarasu.
    // Te same wierzchołki tworzą ścianę niecki i powierzchnię, po której się chodzi.
    static void OkragPolnoc(int index, Vector3 os, float r)
    {
        const int n = 48;
        var u = new Vector3[3*n];
        var t = new int[12*n];
        for (int i = 0; i < n; ++i)
        {
            float fi = i*(Mathf.PI*2f/n);
            var v = new Vector3(Mathf.Cos(fi),0f,Mathf.Sin(fi));
            u[i] = v*r + Vector3.up*DnoOsiedla;
            u[n+i] = v*r + Vector3.up*.20f;
            u[2*n+i] = v*(r/Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.z))) + Vector3.up*.20f;
        }
        Cylinder(PoolTiles, os + Vector3.up*DnoOsiedla, r, .20f-DnoOsiedla, n, false, false, true);
        Disc(PoolTiles, os + Vector3.up*DnoOsiedla, r, n);
        Collider(os + Vector3.up*(DnoOsiedla-.075f), new Vector3(2*r,.15f,2*r));
        for (int i = 0; i < n; ++i)
        {
            int j = (i+1)%n, k = i*12;
            // Normalne do środka niecki oraz w górę na obrzeżu.
            t[k]=i; t[k+1]=j; t[k+2]=n+j; t[k+3]=i; t[k+4]=n+j; t[k+5]=n+i;
            t[k+6]=n+i; t[k+7]=2*n+j; t[k+8]=2*n+i;
            t[k+9]=n+i; t[k+10]=n+j; t[k+11]=2*n+j;
            Quad(Slabs, os+u[n+i], os+u[2*n+i], os+u[2*n+j], os+u[n+j], Vector3.up);
        }
        int[] BezZer()
        {
            var wynik = new List<int>(t.Length);
            for (int k=0; k<t.Length; k+=3)
            {
                Vector3 e = u[t[k+1]]-u[t[k]], f = u[t[k+2]]-u[t[k]];
                if (Vector3.Cross(e, f).sqrMagnitude < 1e-10f) continue;
                wynik.Add(t[k]); wynik.Add(t[k+1]); wynik.Add(t[k+2]);
            }
            return wynik.ToArray();
        }
        var mesh = new Mesh { name = "Niecka okrągła " + (index+1), vertices = u, triangles = BezZer() };
        mesh.RecalculateBounds();
        BraxZapisAssetu.Utworz(mesh, Out + "/basen_okrag_pn_" + index + ".asset");
        var rant = new GameObject("Okrągły brzeg i narożniki tarasu");
        rant.transform.SetParent(colliders, false);
        rant.transform.localPosition = os;
        rant.AddComponent<MeshCollider>().sharedMesh = mesh;
    }


    static void BasenOsiedla(int index, float a, float b, float c, float d, Vector3 wGlab, bool kolo = false)
    {
        float x = (a + b) * .5f, z = (c + d) * .5f, w = b - a, h = d - c;
        // Dno i boki pod istniejącymi płytami rantu. Środek pozostaje otwarty.
        if (kolo) OkragPolnoc(index, new Vector3(x,0f,z), .5f*w);
        else
        {
            var plytki = PoolTiles;
            BoxMinMax(plytki, a, b, DnoOsiedla - .15f, DnoOsiedla, c, d);
            BoxMinMax(plytki, a - .15f, a, DnoOsiedla, 0f, c, d);
            BoxMinMax(plytki, b, b + .15f, DnoOsiedla, 0f, c, d);
            BoxMinMax(plytki, a, b, DnoOsiedla, 0f, c - .15f, c);
            BoxMinMax(plytki, a, b, DnoOsiedla, 0f, d, d + .15f);
        }
        foreach (float strona in new[] { -1f, 1f })
        {
            Collider(new Vector3(x + strona * (w + 1f) * .5f, .1f, z), new Vector3(1f, .2f, h));
            Collider(new Vector3(x, .1f, z + strona * (h + 1f) * .5f), new Vector3(w + 2f, .2f, 1f));
        }

        var tafla = new GameObject("basen ogrodowy | lustro wody").transform;
        tafla.SetParent(colliders, false);
        tafla.localPosition = new Vector3(x, LustroOsiedla, z);
        var strefa = new GameObject("basen ogrodowy | strefa pływania").AddComponent<BoxCollider>();
        strefa.transform.SetParent(colliders, false);
        const float dol = DnoOsiedla + .05f, gora = LustroOsiedla + .35f;
        strefa.transform.localPosition = new Vector3(x, (dol + gora) * .5f, z);
        strefa.size = new Vector3(w - 2f * CofniecieStrefy, gora - dol, h - 2f * CofniecieStrefy);
        strefa.isTrigger = true;
        var sw = strefa.gameObject.AddComponent<BraxChampionsPoolSwimVolume>();
        sw.waterSurface = tafla;
        sw.promienNiecki = kolo ? w*.5f : 0f;
        sw.basinId = "osiedle_basen_" + (index + 1);

        // Wspólna akcja z basenami pokładowymi. Przy brzegu pierwszeństwo ma skok i podciągnięcie.
        var punkt = new GameObject("basen ogrodowy | wejście od tarasu").AddComponent<BraxBasenStatku>();
        punkt.transform.SetParent(colliders, false);
        punkt.transform.localPosition = new Vector3(x, .20f, z) - wGlab * (h * .5f + .55f);
        punkt.strefa = sw;
        punkt.wodaLokalnie = new Vector3(0f, -strefa.size.y * .5f + .06f, 0f) - wGlab * (h * .5f - 1.10f);
    }

    static void JacuzziOsiedla(Vector3 srodek, Vector3 wGlab)
    {
        Collider(srodek + Vector3.up * .075f, new Vector3(3.4f, .15f, 3.4f));
        Collider(srodek + Vector3.up * .175f, new Vector3(2.2f, .05f, 2.2f));
        Collider(srodek - wGlab * 1.475f + Vector3.up * .275f, new Vector3(.9f, .25f, .45f));
        const int n = 16;
        for (int i = 0; i < n; ++i)
        {
            var rant = new GameObject("jacuzzi | rant").AddComponent<BoxCollider>();
            rant.transform.SetParent(colliders, false);
            rant.transform.localRotation = Quaternion.Euler(0f, i * 360f / n, 0f);
            rant.transform.localPosition = srodek + Vector3.up * .475f + rant.transform.localRotation * Vector3.forward * 1.17f;
            rant.size = new Vector3(2f * 1.25f * Mathf.Tan(Mathf.PI / n), .65f, .16f);
        }
        // 50 cm wody. Kamienna ławka pod wodą, skierowana od schodka do środka.
        Vector3 p = srodek - wGlab * .42f;
        Box(Stone, p + Vector3.up * .30f, new Vector3(.86f, .2f, .58f));
        var s = new GameObject("Siedzisko: JACUZZI").AddComponent<BraxSeat>();
        s.transform.SetParent(colliders, false);
        s.transform.localPosition = p + Vector3.up * .40f;
        s.transform.localRotation = Quaternion.LookRotation(wGlab, Vector3.up);
        s.label = "JACUZZI";
    }

    // Obie warstwy terenu powstają z identycznych prostokątów, z otworami tylko dla gotowych niecek.
    static void TerenOsiedla(List<Transform> domy, float pol, float zapas, float przesuniecieY,
                             Action<string, float, float, float, float> podloga)
    {
        var otwory = new List<Rect>();
        foreach (var dom in domy)
        {
            if (!dom) continue;
            var punkt = dom.GetComponentInChildren<BraxBasenStatku>();
            if (!punkt) continue;
            var s = punkt.strefa;
            Vector3 p = s.waterSurface.position;
            Vector3 polowa = s.GetComponent<BoxCollider>().size * .5f;
            float x = polowa.x + CofniecieStrefy, z = polowa.z + CofniecieStrefy;
            otwory.Add(Rect.MinMaxRect(p.x - x, p.z - z, p.x + x, p.z + z));
            foreach (var fotel in dom.GetComponentsInChildren<BraxSeat>())
                if (fotel.label == "JACUZZI") fotel.surfaceY = fotel.transform.position.y + przesuniecieY;
        }
        void Fragment(float a, float b, float c, float d, int od)
        {
            if (a >= b || c >= d) return;
            for (int i = od; i < otwory.Count; i++)
            {
                var r = otwory[i];
                float x0 = Mathf.Max(a, r.xMin), x1 = Mathf.Min(b, r.xMax);
                float z0 = Mathf.Max(c, r.yMin), z1 = Mathf.Min(d, r.yMax);
                if (x0 >= x1 || z0 >= z1) continue;
                Fragment(a, x0, c, d, i + 1);
                Fragment(x1, b, c, d, i + 1);
                Fragment(x0, x1, c, z0, i + 1);
                Fragment(x0, x1, z1, d, i + 1);
                return;
            }
            Top(Grass, a, b, c, d, -.02f);
            podloga("podłoga osiedla", a, b, c, d);
        }
        for (float z = SouthZ - zapas; z < LaczeOsiedla - .01f; z += 34f)
            Fragment(-pol, pol, z, Mathf.Min(z + 34f, LaczeOsiedla), 0);
    }

    public static void SprawdzOgrod(GameObject dom, Action<bool, string> sprawdz)
    {
        var wejscia = dom.GetComponentsInChildren<BraxBasenStatku>();
        var fotele = dom.GetComponentsInChildren<BraxSeat>().Where(s => s.label == "JACUZZI").ToArray();
        sprawdz(fotele.Length == 1 && Mathf.Abs(fotele[0].surfaceY - fotele[0].transform.position.y) < .01f, dom.name + " — jacuzzi");
        var punkt = wejscia.Length == 1 ? wejscia[0] : null;
        var sw = punkt ? punkt.strefa : null;
        var strefa = sw ? sw.GetComponent<BoxCollider>() : null;
        bool gotowy = sw && sw.isActiveAndEnabled && sw.allowsSwimming && sw.waterSurface && strefa && strefa.enabled &&
                      strefa.isTrigger && strefa.bounds.Contains(punkt.woda) && !strefa.bounds.Contains(punkt.transform.position);
        sprawdz(gotowy, dom.name + " — wejście i strefa pływania");
        if (!gotowy) return;
        const int maska = ~((1 << 8) | (1 << 29));
        var p = sw.waterSurface.position;
        bool Poziom(Vector3 start, float y) =>
            Physics.Raycast(start + Vector3.up, Vector3.down, out var hit, 3.5f, maska, QueryTriggerInteraction.Ignore)
            && Mathf.Abs(hit.point.y - y) < .025f;
        var pol = strefa.bounds.extents;
        foreach (var v in new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            sprawdz(Poziom(p + Vector3.Scale(v, pol) * .9f, p.y - LustroOsiedla + DnoOsiedla), dom.name + " — wolna niecka nad dnem " + v);
        if (sw.promienNiecki > 0f)
        {
            for (int i = 0; i < 16; ++i)
            {
                float a = Mathf.PI*i/8f;
                var wektor = new Vector3(Mathf.Cos(a),0f,Mathf.Sin(a));
                var wew = p + wektor*(sw.promienNiecki-.45f);
                var zew = p + wektor*(sw.promienNiecki+.50f);
                sprawdz(sw.WObrysie(wew) && !sw.WObrysie(zew) &&
                    Poziom(wew, p.y - LustroOsiedla + DnoOsiedla) && Poziom(zew, p.y - LustroOsiedla + .2f),
                    dom.name + " — przekrój okrągłego basenu " + i);
            }
        }
        sprawdz(Poziom(punkt.transform.position, punkt.transform.position.y), dom.name + " — brzeg przy tarasie");
    }
}
