using UnityEngine;
using Pokaz = BraxChampionsPokazWawer;

// Wydanie 09 zachowuje identyfikator skryptu, aby nie zerwać referencji w Unity.
// Jedyny efekt przy trybunach to pył wyliczany w czasie pokazu z ośmiu kopyt.
[DisallowMultipleComponent, DefaultExecutionOrder(4600)]
public sealed class BraxWawerWidownia : MonoBehaviour
{
    public Pokaz pokaz;
    public Transform[] kopyta;
    public MeshFilter piach;
    public MeshRenderer chmura;

    // Jedna dynamiczna siatka z ograniczoną liczbą cząstek, bez alokacji w LateUpdate.
    const int Limit = 144;
    const float Promien = 9.88f;
    struct Pylek
    {
        public Vector3 p, v;
        public float start, zycie, rozmiar, alfa;
    }
    readonly Pylek[] pyl = new Pylek[Limit];
    readonly Vector3[] punkty = new Vector3[4*Limit];
    readonly Vector2[] rozmiary = new Vector2[4*Limit];
    readonly Vector3[] poprzednie = new Vector3[8];
    readonly float[] ostatniKrok = new float[8];
    Mesh siatka;
    int wolny;
    float ostatni = -1;
    bool kroki;

    void Awake()
    {
        if (!pokaz || !piach || !chmura || kopyta == null || kopyta.Length != 8 ||
            System.Array.Exists(kopyta, k => !k))
        {
            Debug.LogError("Wawer — niepełne dane pyłu. Odtwórz obszar generatorem.", this);
            enabled = false;
            return;
        }
        siatka = new Mesh { name = "Rodeo Wawer / pył" };
        siatka.MarkDynamic();
        var uv = new Vector2[4 * Limit];
        var trojkaty = new int[6 * Limit];
        for (int i = 0; i < Limit; ++i)
        {
            int j = i*4, h = i*6;
            uv[j] = new Vector2(-1,-1); uv[j+1] = new Vector2(1,-1);
            uv[j+2] = new Vector2(1,1); uv[j+3] = new Vector2(-1,1);
            trojkaty[h] = j; trojkaty[h+1] = j+1; trojkaty[h+2] = j+2;
            trojkaty[h+3] = j; trojkaty[h+4] = j+2; trojkaty[h+5] = j+3;
        }
        siatka.vertices = punkty; siatka.uv = uv; siatka.uv2 = rozmiary;
        siatka.triangles = trojkaty;
        siatka.bounds = new Bounds(new Vector3(0, .5f, 0), new Vector3(22, 3, 22));
        piach.sharedMesh = siatka;
        chmura.enabled = false;
    }
    void OnDestroy() { if (siatka) Destroy(siatka); }
    void Wyczysc()
    {
        System.Array.Clear(pyl, 0, pyl.Length);
        System.Array.Clear(ostatniKrok, 0, ostatniKrok.Length);
        kroki = false; wolny = 0; ostatni = -1;
        if (chmura) chmura.enabled = false;
    }
    void OnDisable() { Wyczysc(); }

    void Wyrzut(float t, Vector3 p, int n, float sila, Vector3 podmuch)
    {
        if (p.x*p.x + p.z*p.z > Promien*Promien) return;
        for (int i = 0; i < n; i++)
        {
            float kat = i * 2.39996f + t * 3.183f + p.x;
            float los = Mathf.Repeat(i*.618034f + p.z*.71f + t * .79f, 1f);
            var kierunek = new Vector3(Mathf.Cos(kat), 0, Mathf.Sin(kat));
            Vector3 start = p + kierunek * (.035f + .13f * los) * sila;
            start.y = .045f;
            pyl[wolny] = new Pylek {
                p = start, v = kierunek * ((.23f + .48f * los) * sila) + podmuch,
                start = t, zycie = (.52f + .49f * los) * sila,
                rozmiar = (.18f + .15f * (1f-los)) * sila, alfa = .11f + .14f*los
            };
            wolny = (wolny + 1) % Limit;
        }
    }

    void Impulsy(float t, bool final)
    {
        bool Teraz(float s) => ostatni < s && t >= s && t - s < 1.6f;
        void Para(float s, int n, float sila, bool tyl = false)
        {
            if (!Teraz(s)) return;
            for (int i = 0; i <= 1; ++i)
            {
                // Mocne uderzenie w bark. Gdy przód jest w powietrzu,
                // źródłem piasku pozostaje obciążone tylne kopyto.
                int od = i*4;
                int j = tyl ? od+2 : od;
                Vector3 p = poprzednie[j], q = poprzednie[j+1];
                if (!tyl && p.y > .184f && q.y > .184f)
                {
                    p = poprzednie[od+2]; q = poprzednie[od+3];
                }
                Vector3 v = new Vector3((i == 0 ? -1 : 1) * .31f, 0, 0);
                if (p.y <= .184f && q.y <= .184f)
                {
                    Wyrzut(s, p, n/2, sila, v);
                    Wyrzut(s, q, n - n/2, sila, v);
                }
                else if (Mathf.Min(p.y, q.y) <= .211f)
                    Wyrzut(s, p.y < q.y ? p : q, n, sila, v);
            }
        }
        void Grzebie(float s, int k)
        {
            if (!Teraz(s)) return;
            Wyrzut(s, poprzednie[k], 8, 1.03f, new Vector3(k == 0 ? -.86f : .86f, 0, 0));
        }
        Grzebie(17.55f, 0); Grzebie(17.96f, 5); Grzebie(18.36f, 0);
        Para(Pokaz.ZderzenieBokami, 15, 1.21f);
        Para(Pokaz.Mijanka, 6, .87f, true);
        Para(Pokaz.Napor, 13, 1.18f);
        Para(Pokaz.Kontra, 9, 1.07f, true);
        Para(Pokaz.Zwarcie, 12, 1.17f);
        // Przy podbiciu wyrzut tylko spod tylnych kopyt dotykających ziemi.
        Para(Pokaz.Podbicie, 6, .94f, true);
        Para(Pokaz.Ladowanie, 13, 1.18f);
        Para(Pokaz.Flanka, 12, 1.16f);
        Para(Pokaz.Odrzut, 8, 1.03f, true);
        Para(25.18f + Pokaz.DlugoscWstawki, 8, 1.03f, true);
        Para(Pokaz.RogiA, 13, 1.19f);
        Para(20.8f, 9, 1.04f);
        Para(Pokaz.CiosWBark, 12, 1.14f);
        if (final)
        {
            if (Teraz(Pokaz.Upadek))
                for (int i = -1; i <= 1; ++i)
                    Wyrzut(Pokaz.Upadek, new Vector3(2.2f + i*.69f, 0, -.15f), 13, 1.53f, new Vector3(.28f+i*.16f, 0, -.09f));
            if (Teraz(Pokaz.Wstawanie))
                Wyrzut(Pokaz.Wstawanie, new Vector3(2.2f,0,-.15f), 11, 1.1f, Vector3.zero);
        }
        else Para(27.5f + Pokaz.DlugoscWstawki, 8, 1f);
        float d = final ? Pokaz.DodatkowyCzas : 0;
        Para(Pokaz.RogiB+d, 14, 1.24f);
        Para(31.1f + Pokaz.DlugoscWstawki + d, 10, 1.1f);
    }

    void Slady(float t)
    {
        float dt = t - ostatni;
        for (int i = 0; i < 8; ++i)
        {
            Vector3 p = transform.InverseTransformPoint(kopyta[i].position), q = poprzednie[i];
            poprzednie[i] = p;
            if (!kroki || dt <= 0 || dt > .24f || t - ostatniKrok[i] < .115f) continue;
            Vector3 v = (p - q) / dt;
            bool ladowanie = q.y > .177f && p.y <= .177f && v.y < -.18f;
            v.y = 0;
            bool tarcie = p.y < .16f && p.y > .065f && v.sqrMagnitude > 4f;
            if (!ladowanie && !tarcie) continue;
            Wyrzut(t, p, ladowanie ? 3 : 2, ladowanie ? .79f : .62f, Vector3.ClampMagnitude(v*.09f, .61f));
            ostatniKrok[i] = t;
        }
        kroki = true;
    }

    void Rysuj(float t)
    {
        bool widac = false;
        for (int i = 0; i < Limit; ++i)
        {
            var a = pyl[i];
            float wiek = t - a.start;
            Vector2 r = Vector2.zero;
            Vector3 p = a.p;
            if (wiek >= 0 && wiek < a.zycie)
            {
                float u = wiek / a.zycie, maleje = 1 - u;
                p += a.v * (wiek * (1 - .45f * u));
                p.y += u * .29f * a.zycie;
                r.x = a.rozmiar * (.48f + 1.62f*u);
                r.y = a.alfa * maleje * Mathf.Min(1, .38f + u * 8);
                if (p.x*p.x + p.z*p.z > Promien*Promien) r = Vector2.zero;
                widac |= r.y > .001f;
            }
            for (int j = 4*i; j < 4*i+4; j++) { punkty[j] = p; rozmiary[j] = r; }
        }
        chmura.enabled = widac;
        if (!widac) return;
        siatka.vertices = punkty; siatka.uv2 = rozmiary;
        siatka.bounds = new Bounds(new Vector3(0,.5f,0), new Vector3(22,3,22));
    }

    void LateUpdate()
    {
        if (!pokaz || !pokaz.isActiveAndEnabled || !pokaz.Trwa)
        {
            if (ostatni >= 0) Wyczysc();
            return;
        }
        float t = pokaz.CzasPokazu;
        if (pokaz.Pauza || t == ostatni) return;
        if (t < ostatni) Wyczysc();
        if (pokaz.Stan == Pokaz.Faza.Pokaz)
        {
            Slady(t);
            Impulsy(t, pokaz.ZUpadkiem);
        }
        else kroki = false;
        if (kroki || chmura.enabled) Rysuj(t);
        ostatni = t;
    }
}
