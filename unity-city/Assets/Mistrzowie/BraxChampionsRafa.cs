using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Cells hold stationary coral sites. Schools belong to the sea and travel between
// cells along collision-checked segments. Both are local to the underwater view.
public sealed class BraxChampionsRafa : MonoBehaviour
{
    public const string DnoMiasta = "dno (piasek pod wodą)", DnoDalekie = "dalekie morze: dno i pływanie (2.12)";
    static readonly int FazaRuchu = Shader.PropertyToID("_FazaRuchu");
    const int MaskaWody = ~(1 << 8); // Brax's capsule is not a beach or a vessel.
    const int LimitKoralowcow = 40, LimitLawic = 8, LiczbaPlaszczek = 3;
    const float WidokKorali = 36f, WidokRyb = 42f;

    [Serializable]
    public sealed class Gatunek
    {
        public string nazwa;
        public GameObject animowany;
        public Mesh siatka;
        public Material[] materialy = Array.Empty<Material>();
        public bool plaszczka;
        public int ileWLawicy = 8;
        public float promienLawicy = 2f, predkosc = 1f, promienCiala = .25f, polWysokosci;
    }
    public Gatunek[] gatunki = Array.Empty<Gatunek>();
    public Vector3[] plamy = Array.Empty<Vector3>();
    public float powierzchnia;
    public Renderer[] koralowce = Array.Empty<Renderer>();          // older generated scenes
    public GameObject[] grupyKoralowcow = Array.Empty<GameObject>();
    public GameObject[] wzory = Array.Empty<GameObject>();
    public float[] wagi = Array.Empty<float>(), wysokosci = Array.Empty<float>();
    public float komorka = 20f, glebokoscMin = 1.6f;
    public int promienKomorek = 2, ostatnioRyb, ostatnioKoralowcow;

    sealed class Koral
    {
        public Vector3 miejsce; public Quaternion obrot; public float skala, odleglosc, promien, szczytY;
        public int wzor = -1; public GameObject obiekt; public bool widac;
    }
    sealed class Lawica
    {
        public Gatunek g; public Vector3 pozycja, cel, kierunek;
        public Quaternion obrot; public float szer, wys, warstwa, wznow, faza;
        public int numer, probyWejscia; public bool plynie, juzWplywala; public GameObject model;
        public Vector3[] szyk; public Matrix4x4[] macierze; public MaterialPropertyBlock ruch;
    }

    readonly List<Koral> stale = new List<Koral>(), bliskie = new List<Koral>(), widoczne = new List<Koral>();
    readonly Dictionary<Vector2Int, List<Koral>> komorki = new Dictionary<Vector2Int, List<Koral>>();
    readonly List<Vector2Int> usun = new List<Vector2Int>();
    Stack<GameObject>[] pula;
    readonly List<Lawica> lawice = new List<Lawica>();
    readonly System.Random los = new System.Random(4242);
    bool zanurzenie; int poprzedniBudzet; Vector2Int sektor; Vector3 poprzednia;
    Camera kamera;
    Vector3 poprzedniWidokRyb;
    bool brakKomorek;
    Vector3 ostatniWidok;

    float R() => (float)los.NextDouble();

    void Start()
    {
        pula = new Stack<GameObject>[wzory.Length];
        for (int i = 0; i < pula.Length; i++) pula[i] = new Stack<GameObject>();
        if (wagi.Length != wzory.Length) { wagi = new float[wzory.Length]; for (int i = 0; i < wagi.Length; i++) wagi[i] = 1f; }
        if (podstawy.Length != wzory.Length)
        {
            podstawy = new Podstawa[wzory.Length];
            for (int i = 0; i < podstawy.Length; i++)
            {
                float h = i < wysokosci.Length ? wysokosci[i] : 1f;
                podstawy[i] = new Podstawa { promien = h * .65f, nadDnem = h };
            }
        }
        if (grupyKoralowcow.Length > 0)
        {
            for (int i = 0; i < grupyKoralowcow.Length; i++)
                if (grupyKoralowcow[i]) DodajStaly(grupyKoralowcow[i], i < promienieStale.Length ? promienieStale[i] : 0f);
        }
        else
        {
            var obiekty = new HashSet<GameObject>();
            foreach (var r in koralowce) if (r && obiekty.Add(r.gameObject)) DodajStaly(r.gameObject);
        }
        var doPowtorzenia = new List<Gatunek>();
        Gatunek manta = null;
        foreach (var g in gatunki)
        {
            if (g == null || (!g.animowany && (!g.siatka || g.materialy.Length == 0))) continue;
            if (g.plaszczka) { if (manta == null) manta = g; continue; }
            if (lawice.Count >= LimitLawic) continue;
            lawice.Add(NowaLawica(g, lawice.Count));
            if (!g.animowany) doPowtorzenia.Add(g);
        }
        int dodatkowa = 0;
        while (lawice.Count < LimitLawic && doPowtorzenia.Count != 0)
        {
            var g = doPowtorzenia[dodatkowa++ % doPowtorzenia.Count];
            lawice.Add(NowaLawica(g, lawice.Count));
        }
        if (manta != null)
            for (int i = 0; i < LiczbaPlaszczek; i++) lawice.Add(NowaLawica(manta, i));
        Debug.Log("MISTRZOWIE_RAFA everywhere: templates=" + wzory.Length + " cell=" + komorka +
                  " coralBudget=" + LimitKoralowcow + " freeSchools=" + lawice.Count);
    }
    void DodajStaly(GameObject o, float promien = 0f)
    {
        var wszystkie = o.GetComponentsInChildren<Renderer>(true);
        var b = wszystkie.Length > 0 ? wszystkie[0].bounds : new Bounds(o.transform.position, Vector3.zero);
        for (int i = 1; i < wszystkie.Length; i++) b.Encapsulate(wszystkie[i].bounds);
        var miejsce = promien > 0f ? o.transform.position : b.center;
        if (promien <= 0f) promien = Mathf.Sqrt(b.extents.x*b.extents.x + b.extents.z*b.extents.z);
        stale.Add(new Koral { miejsce = miejsce, obiekt = o, promien = promien, szczytY = b.max.y });
        o.SetActive(false);
    }

    // The sand of these villa sites also forms the actual submerged seabed above
    // their secondary seafloor mesh. Depth and the first solid hit still exclude land and decks.
    public static bool JestDnem(string nazwa) => nazwa == DnoMiasta || nazwa == DnoDalekie ||
        nazwa == "WILLA 2 | grunt: piasek | kolizja" || nazwa == "WILLA 3 | grunt: piasek | kolizja";

    bool Dno(float x, float z, out RaycastHit hit)
    {
        return Physics.Raycast(new Vector3(x, powierzchnia + 18f, z), Vector3.down, out hit, 100f, MaskaWody, QueryTriggerInteraction.Ignore)
            && JestDnem(hit.collider.name) && powierzchnia - hit.point.y >= glebokoscMin;
    }

    [Serializable]
    public sealed class Podstawa
    {
        public float promien, nadDnem, skalaMiasta = 1f;
        public Vector3[] punkty = Array.Empty<Vector3>(), korona = Array.Empty<Vector3>();
        public float Obrys(float skala) => (promien + nadDnem * Mathf.Sin(MaxPochylenie * Mathf.Deg2Rad)) * skala;
    }
    public Podstawa[] podstawy = Array.Empty<Podstawa>();
    public float[] promienieStale = Array.Empty<float>();
    // A point on the rim of a single triangle cannot hold an entire colony. All
    // sampled roots must meet the bed; side profiles and quay walls are excluded.
    const float MinNormalna = .9063f; // 25 degrees
    const float MaxPochylenie = 12f;
    static readonly Collider[] przeszkodyKorala = new Collider[16];

    public static bool Przyczep(float x, float z, float yaw, float skala, Podstawa profil,
                               float morze, float minGleb, out Vector3 miejsce, out Quaternion obrot)
    {
        miejsce = default; obrot = Quaternion.identity;
        bool DnoPod(float px, float pz, out RaycastHit hit)
        {
            return Physics.Raycast(new Vector3(px, morze + 18f, pz), Vector3.down, out hit, 100f, MaskaWody,
                                   QueryTriggerInteraction.Ignore) && JestDnem(hit.collider.name)
                && hit.normal.y >= MinNormalna && morze - hit.point.y >= minGleb;
        }
        if (!DnoPod(x, z, out var dno)) return false;
        Vector3 pion = Vector3.RotateTowards(Vector3.up, dno.normal, MaxPochylenie * Mathf.Deg2Rad, 0f);
        obrot = Quaternion.FromToRotation(Vector3.up, pion) * Quaternion.Euler(0f, yaw, 0f);
        float dol = dno.point.y, gora = dol;
        foreach (var kotwa in profil.punkty)
        {
            var v = obrot * (kotwa * skala);
            if (!DnoPod(x + v.x, z + v.z, out var hit)) return false;
            float podparcie = hit.point.y - v.y;
            dol = Mathf.Min(dol, podparcie); gora = Mathf.Max(gora, podparcie);
        }
        float h = profil.nadDnem * skala, r = profil.Obrys(skala);
        if (gora - dol > Mathf.Clamp(h * .16f, .07f * profil.skalaMiasta, .25f * profil.skalaMiasta)) return false;
        miejsce = new Vector3(x, dol - Mathf.Min(h * .016f, .025f * profil.skalaMiasta), z);
        // The crown can rise at the edge of a tilted broad plate even when the
        // central stalk remains submerged.
        float szczyt = h + r * Mathf.Sin(MaxPochylenie * Mathf.Deg2Rad);
        if (miejsce.y + szczyt > morze - .45f * profil.skalaMiasta) return false;
        // A narrow stalk can stand on the flat beside a shelf whose flank would
        // cut through its branches. Check the actual outer crown vertices as well.
        foreach (var galaz in profil.korona)
        {
            var v = miejsce + obrot * (galaz * skala);
            if (!Physics.Raycast(new Vector3(v.x, morze + 18f, v.z), Vector3.down, out var hit, 100f,
                                  MaskaWody, QueryTriggerInteraction.Ignore) || !JestDnem(hit.collider.name) ||
                hit.point.y > v.y - .015f * profil.skalaMiasta) return false;
        }
        var pol = new Vector3(r, szczyt * .5f, r);
        int n = Physics.OverlapBoxNonAlloc(miejsce + Vector3.up * pol.y, pol, przeszkodyKorala,
                                           Quaternion.identity, MaskaWody, QueryTriggerInteraction.Ignore);
        if (n == przeszkodyKorala.Length) return false;
        for (int i = 0; i < n; i++) if (!JestDnem(przeszkodyKorala[i].name)) return false;
        return true;
    }

    // Avoid immediate repeats in a mixed reef, preserving the manifest weights.
    public static int WybierzWzor(float los, float[] wagi, int ostatni, int przedostatni)
    {
        bool Mozna(int i) => !(wagi.Length > 1 && i == ostatni) && !(wagi.Length > 3 && i == przedostatni);
        float suma = 0f;
        for (int i = 0; i < wagi.Length; i++) if (Mozna(i)) suma += Mathf.Max(.01f, wagi[i]);
        float cel = los * suma; int wybrany = 0;
        for (int i = 0; i < wagi.Length; i++)
        {
            if (!Mozna(i)) continue;
            wybrany = i; cel -= Mathf.Max(.01f, wagi[i]);
            if (cel <= 0f) break;
        }
        return wybrany;
    }

    public static bool Kolizja(Vector3 a, float ar, Vector3 b, float br, float przerwa)
    {
        float dx = a.x - b.x, dz = a.z - b.z, granica = ar + br + przerwa;
        return dx*dx + dz*dz < granica*granica;
    }

    List<Koral> Miejsca(Vector2Int id)
    {
        var lista = new List<Koral>();
        if (wzory.Length == 0) return lista;
        var rng = new System.Random(unchecked(id.x * 73856093 ^ id.y * 19349663 ^ 6122026));
        float U() => (float)rng.NextDouble();
        // Dense groups alternate with lower shoulders and open sand. Keep each
        // crown inside its owning cell: neighbours may stream in either order.
        float x0 = id.x * komorka, z0 = id.y * komorka;
        float cx = (.31f + U() * .38f) * komorka, cz = (.31f + U() * .38f) * komorka;
        bool jestDno = Dno(x0 + cx, z0 + cz, out var sr);
        bool otwarte = jestDno && sr.collider.name == DnoDalekie;
        bool plytko = jestDno && powierzchnia - sr.point.y < 4.5f * podstawy[0].skalaMiasta;
        int ile = U() < .22f ? 2 + rng.Next(2) : (otwarte ? 4 : 6) + rng.Next(4);
        int ostatni = -1, przedostatni = -1;
        for (int proba = 0; proba < ile * 3 && lista.Count < ile; proba++)
        {
            int w = WybierzWzor(U(), wagi, ostatni, przedostatni);
            if (!wzory[w]) continue;
            var profil = podstawy[w];
            // Shorter colonies at the villa and beach shallows leave a ribbon of
            // water over their crowns; deeper outer reefs keep the full size range.
            float skala = plytko ? .67f + U() * .29f : .74f + U() * .50f;
            float yaw = U() * 360f;
            float a = U() * Mathf.PI * 2f, r = Mathf.Sqrt(U()) * komorka * .45f;
            float x = cx + Mathf.Cos(a) * r, z = cz + Mathf.Sin(a) * r;
            float promien = profil.Obrys(skala), przerwa = .28f * profil.skalaMiasta;
            float margines = promien + przerwa * .5f;
            if (Mathf.Min(Mathf.Min(x, z), Mathf.Min(komorka - x, komorka - z)) < margines) continue;
            var punkt = new Vector3(x + x0, 0f, z + z0);
            bool zajete = false;
            foreach (var k in lista) if (Kolizja(k.miejsce, k.promien, punkt, promien, przerwa)) { zajete = true; break; }
            if (!zajete) foreach (var k in stale) if (Kolizja(k.miejsce, k.promien, punkt, promien, przerwa)) { zajete = true; break; }
            if (zajete || !Przyczep(punkt.x, punkt.z, yaw, skala, profil, powierzchnia, glebokoscMin, out var miejsce, out var obrot)) continue;
            float pion = (obrot * Vector3.up).y;
            float wychylenie = Mathf.Sqrt(Mathf.Max(0f, 1f - pion*pion));
            float szczyt = miejsce.y + profil.nadDnem * skala + promien * wychylenie;
            lista.Add(new Koral { wzor = w, skala = skala, promien = promien, miejsce = miejsce, obrot = obrot, szczytY = szczyt });
            przedostatni = ostatni; ostatni = w;
        }
        return lista;
    }
#if UNITY_EDITOR
    public int ZmierzStanowiska(Vector2Int sektorTestu, string rodzajDna, out Vector3 pierwsza)
    {
        pierwsza = Vector3.zero; int n = 0;
        foreach (var k in Miejsca(sektorTestu))
            if (Dno(k.miejsce.x, k.miejsce.z, out var dno) && dno.collider.name == rodzajDna)
            {
                if (n++ == 0) pierwsza = k.miejsce;
            }
        return n;
    }
#endif

    void Ukryj(Koral k)
    {
        if (!k.widac) return;
        k.obiekt.SetActive(false); k.widac = false;
        if (k.wzor >= 0) { pula[k.wzor].Push(k.obiekt); k.obiekt = null; }
    }
    void Pokaz(Koral k)
    {
        if (k.widac) return;
        if (k.wzor >= 0)
        {
            var stos = pula[k.wzor];
            k.obiekt = stos.Count > 0 ? stos.Pop() : Instantiate(wzory[k.wzor], transform);
            k.obiekt.transform.SetPositionAndRotation(k.miejsce, k.obrot);
            k.obiekt.transform.localScale = Vector3.one * k.skala;
        }
        k.obiekt.SetActive(true); k.widac = true;
    }
    void Korale(Vector3 p)
    {
        var id = new Vector2Int(Mathf.FloorToInt(p.x / komorka), Mathf.FloorToInt(p.z / komorka));
        int budzet = BraxGrafika.Aktualny == BraxGrafika.Tryb.Niska ? 24 :
                     BraxGrafika.Aktualny == BraxGrafika.Tryb.Srednia ? 32 : LimitKoralowcow;
        var patrzy = kamera ? kamera.transform.forward : Vector3.forward;
        if (zanurzenie && !brakKomorek && id == sektor && budzet == poprzedniBudzet &&
            (p - poprzednia).sqrMagnitude < 4f && Vector3.Dot(ostatniWidok, patrzy) > .94f) return;
        sektor = id; poprzednia = p; poprzedniBudzet = budzet; ostatniWidok = patrzy;
        usun.Clear();
        foreach (var k in komorki.Keys)
            if (Mathf.Abs(k.x - id.x) > promienKomorek || Mathf.Abs(k.y - id.y) > promienKomorek) usun.Add(k);
        foreach (var key in usun) { foreach (var k in komorki[key]) Ukryj(k); komorki.Remove(key); }
        int dodane = 0; brakKomorek = false;
        // Probe two cells per frame, nearest ring first, instead of issuing every
        // attachment raycast on the first underwater frame.
        for (int ring = 0; ring <= promienKomorek; ring++)
            for (int z = -ring; z <= ring; z++)
                for (int x = -ring; x <= ring; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                    var key = id + new Vector2Int(x, z);
                    if (komorki.ContainsKey(key)) continue;
                    if (dodane >= 2) { brakKomorek = true; break; }
                    komorki[key] = Miejsca(key); dodane++;
                }
        bliskie.Clear();
        void Dodaj(List<Koral> grupa)
        {
            foreach (var k in grupa)
            {
                var d = k.miejsce - p; float d2 = d.sqrMagnitude;
                if (d2 > WidokKorali * WidokKorali) continue;
                // Give the diver's field of view priority before spending the
                // mobile draw budget behind their back. Close colonies stay put.
                float widok = d2 > 9f ? Vector3.Dot(d / Mathf.Sqrt(d2), patrzy) : 0f;
                k.odleglosc = d2 * (1f - .42f * widok) * (k.widac ? .93f : 1f);
                bliskie.Add(k);
            }
        }
        Dodaj(stale); foreach (var lista in komorki.Values) Dodaj(lista);
        bliskie.Sort((a, b) => a.odleglosc.CompareTo(b.odleglosc));
        if (bliskie.Count > budzet) bliskie.RemoveRange(budzet, bliskie.Count - budzet);
        foreach (var k in widoczne) if (!bliskie.Contains(k)) Ukryj(k);
        widoczne.Clear(); foreach (var k in bliskie) { Pokaz(k); widoczne.Add(k); }
        ostatnioKoralowcow = widoczne.Count;
    }

    Lawica NowaLawica(Gatunek g, int numer)
    {
        int n = g.animowany || g.plaszczka ? 1 : Mathf.Clamp(g.ileWLawicy, 1, 10);
        float rozstaw = n > 1 ? Mathf.Min(1.7f, g.promienLawicy) : 0f;
        var l = new Lawica { g = g, numer = numer, faza = R() * 6.28f,
            model = g.animowany && g.plaszczka ? Instantiate(g.animowany, transform) : g.animowany,
            szer = rozstaw * 1.15f + g.promienCiala + .1f, wys = rozstaw * .26f + (g.polWysokosci > 0f ? g.polWysokosci : g.promienCiala) + .12f,
            warstwa = g.plaszczka ? .26f + numer * .14f : .25f + R() * .5f,
            szyk = new Vector3[n], macierze = new Matrix4x4[n] };
        for (int i = 0; i < n; i++)
        {
            var punkt = Vector2.ClampMagnitude(new Vector2(R() * 2f - 1f, R() * 2f - 1f), 1f);
            l.szyk[i] = rozstaw * new Vector3(punkt.x, (R() - .5f) * .42f, punkt.y);
        }
        if (l.model) l.model.SetActive(false);
        else
        {
            var fazy = new float[n];
            for (int i = 0; i < n; i++) fazy[i] = R() * Mathf.PI * 2f;
            l.ruch = new MaterialPropertyBlock();
            l.ruch.SetFloatArray(FazaRuchu, fazy);
        }
        return l;
    }

    // A continuous swept footprint from below the lowest fish to above the sea.
    // A narrow pile between bed probes, a rising shoal or a boat crossing the
    // route intersects this box. Its width includes lateral offsets, body and weave.
    bool WolnyPas(Vector3 a, Vector3 b, Lawica l)
    {
        Vector3 d = Vector3.ProjectOnPlane(b - a, Vector3.up);
        float dol = Mathf.Min(a.y, b.y) - l.wys, gora = powierzchnia + 8f;
        // Reef meshes intentionally have no colliders for the diver. Test the
        // swept width against the crowns the player can actually see.
        foreach (var koral in widoczne)
        {
            if (dol > koral.szczytY + .12f) continue;
            float x = koral.miejsce.x - a.x, z = koral.miejsce.z - a.z;
            float odcinek = d.sqrMagnitude;
            float t = odcinek > .0001f ? Mathf.Clamp((x*d.x + z*d.z) / odcinek, 0f, 1f) : 0f;
            x -= t*d.x; z -= t*d.z;
            float promien = l.szer + koral.promien;
            if (x*x + z*z < promien*promien) return false;
        }
        var s = (a + b) * .5f; s.y = (gora + dol) * .5f;
        var obr = d.sqrMagnitude > .0001f ? Quaternion.LookRotation(d, Vector3.up) : Quaternion.identity;
        return Mathf.Max(a.y, b.y) + l.wys < powierzchnia &&
            !Physics.CheckBox(s, new Vector3(l.szer, (gora - dol) * .5f, d.magnitude * .5f + l.szer),
                              obr, MaskaWody, QueryTriggerInteraction.Ignore);
    }

    bool Odcinek(Lawica l, Vector3 kierunek, out Vector3 cel)
    {
        float dlugosc = Mathf.Clamp(l.g.predkosc * 4f, 2.4f, 5.5f);
        cel = l.pozycja + kierunek * dlugosc;
        if (!Dno(cel.x, cel.z, out var koniec)) return false;
        Vector3 sr = (cel + l.pozycja) * .5f;
        if (!Dno(sr.x, sr.z, out _)) return false;
        float dol = koniec.point.y + l.wys + .20f, gora = powierzchnia - l.wys - .25f;
        if (dol > gora) return false;
        cel.y = Mathf.MoveTowards(l.pozycja.y, Mathf.Lerp(dol, gora, l.warstwa), dlugosc * .38f);
        return WolnyPas(l.pozycja, cel, l);
    }
    static readonly float[] Skrety = { 0f, 42f, -42f, 85f, -85f, 135f, -135f, 180f };
    bool WybierzTrase(Lawica l)
    {
        float zmiana = (R() - .5f) * 38f;
        foreach (float kat in Skrety)
        {
            var kier = Quaternion.Euler(0f, zmiana + kat, 0f) * l.kierunek;
            if (!Odcinek(l, kier, out l.cel)) continue;
            l.kierunek = kier;
            return true;
        }
        l.cel = l.pozycja;
        return false;
    }
    bool Wprowadz(Lawica l, Vector3 p)
    {
        // Populate a new dive at several depths and distances. A replacement swims in
        // through the distant fog. The camera sets its entry point only, never its route.
        bool wejscie = !l.juzWplywala;
        Vector3 przod = kamera.transform.forward;
        float katKamery = Mathf.Atan2(przod.x, przod.z) * Mathf.Rad2Deg;
        float yaw, r;
        int proba = l.probyWejscia++;
        if (wejscie)
        {
            int pas = (l.numer + proba / 2) % 3;
            r = (l.g.plaszczka ? 10f : 4f) + pas * 7f + R() * 3.5f;
            yaw = katKamery + (l.numer < 2 ? 0f : l.numer * 87f) + proba * 137f + (R() - .5f) * 65f;
        }
        else
        {
            r = WidokRyb - 3f - R() * 3f;
            yaw = R() * 360f;
        }
        Vector3 odKamery = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 miejsce = p + odKamery * r;
        float x = miejsce.x, z = miejsce.z;
        foreach (var inna in lawice)
        {
            if (!inna.plynie) continue;
            float dx = x - inna.pozycja.x, dz = z - inna.pozycja.z;
            float odstep = l.szer + inna.szer + 1f;
            if (dx * dx + dz * dz < odstep * odstep) return false;
        }
        if (!Dno(x, z, out var hit)) return false;
        float dol = hit.point.y + l.wys + .25f, gora = powierzchnia - l.wys - .3f;
        if (dol > gora) return false;
        float y = wejscie && l.numer % 3 == 0 ? Mathf.Clamp(p.y - .4f, dol, gora) : Mathf.Lerp(dol, gora, l.warstwa);
        l.pozycja = new Vector3(x, y, z);
        float skret = wejscie ? (R() < .5f ? -85f : 85f) : 180f;
        l.kierunek = Quaternion.Euler(0, skret + (R() - .5f) * 26f, 0) * odKamery;
        if (!WybierzTrase(l)) return false;
        l.probyWejscia = 0; l.juzWplywala = true; l.plynie = true; l.obrot = Quaternion.LookRotation(l.kierunek);
        return true;
    }
    void Wycofaj(Lawica l)
    {
        if (l.model) l.model.SetActive(false);
        l.plynie = false;
    }
    void Rysuj(Lawica l)
    {
        if (l.model)
        {
            l.model.transform.SetPositionAndRotation(l.pozycja, l.obrot);
            if (!l.model.activeSelf) l.model.SetActive(true);
            ostatnioRyb++;
            return;
        }
        int n = l.szyk.Length; var g = l.g;
        float t = Time.time + l.faza;
        for (int i = 0; i < n; i++)
        {
            var falowanie = new Vector3(Mathf.Sin(t + i) * .07f, Mathf.Sin(t * 1.17f + i) * .03f, 0f);
            var pos = l.pozycja + l.obrot * (l.szyk[i] + falowanie);
            l.macierze[i] = Matrix4x4.TRS(pos, l.obrot * Quaternion.Euler(0f, Mathf.Sin(t + i) * 6f, 0f), Vector3.one);
        }
        for (int s = 0; s < g.siatka.subMeshCount && s < g.materialy.Length; s++)
            if (g.materialy[s]) Graphics.DrawMeshInstanced(g.siatka, s, g.materialy[s], l.macierze, n, l.ruch, ShadowCastingMode.Off, false, gameObject.layer, kamera, LightProbeUsage.Off);
        ostatnioRyb += n;
    }
    void Ryby(Vector3 p)
    {
        float t = Time.time, dt = Mathf.Min(Time.deltaTime, .2f);
        bool nowaOkolica = !zanurzenie || (p - poprzedniWidokRyb).sqrMagnitude > WidokRyb * WidokRyb;
        poprzedniWidokRyb = p;
        bool probowano = false;
        foreach (var l in lawice)
        {
            if (l.plynie && (l.pozycja - p).sqrMagnitude > WidokRyb * WidokRyb) Wycofaj(l);
            if (nowaOkolica && !l.plynie) { l.juzWplywala = false; l.probyWejscia = 0; l.wznow = 0f; }
            if (!l.plynie)
            {
                if (probowano || t < l.wznow) continue;
                probowano = true; l.wznow = t + .5f;
                if (!Wprowadz(l, p)) continue;
            }
            if ((l.cel - l.pozycja).sqrMagnitude < .0001f && t >= l.wznow)
            {
                if (!WybierzTrase(l)) l.wznow = t + .6f;
            }
            var next = Vector3.MoveTowards(l.pozycja, l.cel, l.g.predkosc * dt);
            if (!WolnyPas(l.pozycja, next, l))
            {
                if (!WolnyPas(l.pozycja, l.pozycja, l)) { Wycofaj(l); l.wznow = t + .45f; continue; }
                WybierzTrase(l);
                l.wznow = t + .4f;
                next = l.pozycja;
            }
            l.pozycja = next;
            l.obrot = Quaternion.RotateTowards(l.obrot, Quaternion.LookRotation(l.kierunek), dt * 85f);
            Rysuj(l);
        }
    }
    void Schowaj()
    {
        foreach (var l in lawice) Wycofaj(l);
        foreach (var k in widoczne) Ukryj(k);
        widoczne.Clear(); komorki.Clear(); zanurzenie = false; ostatnioRyb = ostatnioKoralowcow = 0;
    }
    void OnDisable() { Schowaj(); }
    void LateUpdate()
    {
        if (!kamera || !kamera.isActiveAndEnabled) kamera = Camera.main;
        if (!kamera || !BraxChampionsPodWoda.PodMorzem) { if (zanurzenie) Schowaj(); return; }
        var p = kamera.transform.position;
        Korale(p); ostatnioRyb = 0; Ryby(p); zanurzenie = true;
    }
}
