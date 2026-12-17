using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Z935 • Północ. Parametry w metrach świata, z wyjątkiem wymiaru modelu przed skalą K.
public static partial class BraxClaudeOsiedle
{
    public const float OsobowkaPolnoc = 2.13f; // TAXI BX 10005, BraxChampionsPojazdyMiasta
    public static float PasPolnoc => 1.5f * OsobowkaPolnoc * K;
    public static float PolUlicyPolnoc => PasPolnoc + Kerb + Green + Walk;

    // Wspólne podłoże pod asfaltem leży na wysokości 0. Wjazdy mają własny obniżony
    // odcinek przez całą szerokość chodnika. Przerwy wynikają z gotowych, odbitych działek.
    static void UlicePolnocy(float koniec, List<(float strona, float garaz, float furtka)> wjazdy)
    {
        group = "Osiedle domów / ulice";
        float p = PasPolnoc, h = PolUlicyPolnoc, x0 = X0 + .6f, x1 = X1 - .6f;
        float z0 = StreetZ + p, kr = p + Kerb, tr = kr + Green;
        float zx = AxisX + 9.25f, zz = StreetZ + h + 2.1f;
        Top(Asphalt, x0, x1, StreetZ - p, z0, .03f);
        Top(Asphalt, AxisX - p, AxisX + p, z0, koniec, .03f);
        for (float x = x0 + 1.5f; x + 3f < x1; x += 6f)
            if (x + 3f <= AxisX - p - .4f || x >= zx + 2.1f)
                Top(Paint, x, x + 3f, StreetZ - .06f, StreetZ + .06f, .046f);
        for (float z = zz + 2.1f; z + 3f < koniec; z += 6f)
            Top(Paint, AxisX - .06f, AxisX + .06f, z, z + 3f, .046f);
        Zebra(zx - 1.5f, zx + 1.5f, StreetZ - p, StreetZ + p, false);
        Zebra(AxisX - p, AxisX + p, zz - 1.5f, zz + 1.5f, true);

        int s = 0;
        void Pas(Material mat, float a, float b, float od, float doKrawedzi, float y, bool wzdlozZ = false)
        {
            if (b - a <= .001f) return;
            float o = wzdlozZ ? AxisX : StreetZ;
            float lo = o + (s > 0 ? od : -doKrawedzi), hi = o + (s > 0 ? doKrawedzi : -od);
            if (wzdlozZ) BoxMinMax(mat, lo, hi, 0f, y, a, b);
            else BoxMinMax(mat, a, b, 0f, y, lo, hi);
        }
        void Chodnik(float a, float b)
        {
            Pas(KerbStone, a, b, p, kr, .16f);
            Pas(Pavers, a, b, tr, h, .14f);
        }
        foreach (int kierunek in new[] { -1, 1 })
        {
            s = kierunek;
            var domy = wjazdy.Where(w => w.strona == s).ToList();
            var luki = domy.Select(w => (a: w.garaz - 2.75f, b: w.garaz + 2.75f, typ: 1)).ToList();
            luki.Add((zx - 1.65f, zx + 1.65f, 2));
            if (s > 0) luki.Add((AxisX - h, AxisX + h, 3));
            float odX = x0;
            foreach (var luka in luki.OrderBy(t => t.a))
            {
                if (luka.a < odX - .001f) throw new InvalidOperationException("Północ: kolizja wjazdu lub zebry");
                Chodnik(odX, luka.a);
                if (luka.typ == 1) Pas(Herring, luka.a, luka.b, p, h, .04f);
                if (luka.typ == 2) Pas(Pavers, luka.a, luka.b, p, h, .055f);
                odX = luka.b;
            }
            Chodnik(odX, x1);
            // Oba narożniki T. Krawężniki spotykają się na styk, bez dwóch powierzchni na sobie.
            float a0 = AxisX + (s < 0 ? -h : p), a1 = AxisX + (s < 0 ? -p : h);
            BoxMinMax(KerbStone, a0, a1, 0, .16f, z0, z0 + Kerb);
            Pas(Pavers, z0 + Kerb, StreetZ + h, kr, h, .14f, true);
            Pas(KerbStone, z0 + Kerb, zz - 1.65f, p, kr, .16f, true);
            Pas(KerbStone, zz + 1.65f, koniec, p, kr, .16f, true);
            Pas(Pavers, StreetZ + h, zz - 1.65f, tr, h, .14f, true);
            Pas(Pavers, zz - 1.65f, zz + 1.65f, p, h, .055f, true);
            Pas(Pavers, zz + 1.65f, koniec, tr, h, .14f, true);

            float linia = kr + Green * .5f;
            for (float x = x0 + 9f; x < x1 - 3f; x += 21f)
                for (int i = 0; i <= 14; i++)
                {
                    float u = x + ((i % 2 == 0) ? 1 : -1) * ((i + 1) / 2);
                    if (u < x0 + 2f || u > x1 - 2f || Mathf.Abs(u - AxisX) < h + 1f ||
                        luki.Any(l => u >= l.a - 1f && u <= l.b + 1f) ||
                        domy.Any(w => Mathf.Abs(w.furtka - u) < 1.7f)) continue;
                    Lamp(new Vector3(u, 0, StreetZ + s * linia), s > 0 ? 180 : 0);
                    break;
                }
            for (float z = zz + 6f; z < koniec - 4f; z += 20f)
                Lamp(new Vector3(AxisX + s * linia, 0, z), s > 0 ? 270 : 90);
        }
    }

    public enum FormaP { Kolo, Kwadrat, Prostokat }
    public static readonly (FormaP forma, float x, float z)[] BasenyPolnocy =
    {
        (FormaP.Kolo, 5.6f, 5.6f), (FormaP.Prostokat, 8.4f, 3.6f), (FormaP.Kwadrat, 5.2f, 5.2f),
        (FormaP.Prostokat, 7.6f, 3.4f), (FormaP.Kolo, 5.2f, 5.2f), (FormaP.Kwadrat, 5.5f, 5.5f),
        (FormaP.Prostokat, 8.8f, 3.9f), (FormaP.Kwadrat, 5.8f, 5.8f), (FormaP.Kolo, 6.0f, 6.0f),
        (FormaP.Prostokat, 12f, 4.6f), (FormaP.Kwadrat, 5.6f, 5.6f), (FormaP.Kolo, 6.2f, 6.2f),
        (FormaP.Prostokat, 12f, 4.6f)
    };

    enum SalonP { Klub, Duet, Kino, Rozmowa, Czytelnia }
    enum WnekaP { Gabinet, Galeria, Bufet, Herbata }
    enum StolP { Rosso, Nord, Bistro, Arco, Lente }
    enum TarasP { Sofa, Kawiarnia, Fotele }
    enum LampaP { Krysztal, Latarnia, Para }

    // Nie korzystamy z licznika udanych budynków. Dom 07 pozostaje domem 07
    // również wtedy, kiedy import któregoś z wcześniejszych modeli zgłosi błąd.
    sealed class StylP
    {
        public readonly string nazwa;
        public readonly int fasada, podloga, drewno, kamien, tkanina;
        public readonly SalonP salon;
        public readonly WnekaP wneka;
        public readonly StolP stol;
        public readonly TarasP taras;
        public readonly LampaP lampa;
        public StylP(string n, int f, int p, int d, int k, int t, SalonP s, WnekaP w, StolP j, TarasP a, LampaP l)
        { nazwa=n; fasada=f; podloga=p; drewno=d; kamien=k; tkanina=t; salon=s; wneka=w; stol=j; taras=a; lampa=l; }
    }
    static readonly StylP[] PolnocProjekty =
    {
        new StylP("Orzech i len",     0,0,0,0,0, SalonP.Klub,      WnekaP.Galeria, StolP.Rosso,  TarasP.Sofa,      LampaP.Krysztal),
        new StylP("Jasny dąb",        1,1,1,1,1, SalonP.Czytelnia,WnekaP.Gabinet, StolP.Bistro,   TarasP.Fotele,    LampaP.Para),
        new StylP("Grafit",           2,2,2,2,2, SalonP.Kino,      WnekaP.Bufet,   StolP.Nord, TarasP.Kawiarnia,LampaP.Latarnia),
        new StylP("Trawy i kamień",   3,3,1,0,3, SalonP.Duet,      WnekaP.Herbata, StolP.Arco,  TarasP.Fotele,    LampaP.Latarnia),
        new StylP("Koniak",           4,0,0,2,4, SalonP.Rozmowa,   WnekaP.Gabinet, StolP.Lente, TarasP.Sofa,      LampaP.Para),
        new StylP("Atrament",         5,1,2,0,5, SalonP.Klub,      WnekaP.Bufet,   StolP.Bistro,   TarasP.Kawiarnia,LampaP.Krysztal),
        new StylP("Szałwia",          1,0,1,1,3, SalonP.Czytelnia,WnekaP.Galeria, StolP.Nord, TarasP.Sofa,      LampaP.Latarnia),
        new StylP("Mokka",            4,2,0,1,0, SalonP.Duet,      WnekaP.Bufet,   StolP.Arco,   TarasP.Fotele,    LampaP.Para),
        new StylP("Piaskowiec",       0,3,2,1,4, SalonP.Kino,      WnekaP.Gabinet, StolP.Rosso,  TarasP.Sofa,      LampaP.Krysztal),
        new StylP("Oliwka",           3,1,0,2,3, SalonP.Rozmowa,   WnekaP.Galeria, StolP.Lente,   TarasP.Kawiarnia,LampaP.Latarnia),
        new StylP("Porcelana",        5,2,1,0,1, SalonP.Klub,      WnekaP.Herbata, StolP.Nord, TarasP.Fotele,    LampaP.Para),
        new StylP("Czarny dąb",       2,0,2,2,0, SalonP.Czytelnia,WnekaP.Bufet,   StolP.Rosso,  TarasP.Kawiarnia,LampaP.Latarnia),
        new StylP("Bursztyn",         0,1,0,0,4, SalonP.Rozmowa,   WnekaP.Herbata, StolP.Arco, TarasP.Sofa,      LampaP.Krysztal)
    };

    // Miasto skaluje UV w shaderze, generator domów w wierzchołkach. Jedno skalowanie.
    static Material SkanP(string slug, int numer, float metry, Color tint)
    {
        string id = "polnoc_" + slug + "_" + numer;
        if (mats.TryGetValue(id, out var m)) return m;
        try
        {
            m = BraxChampionsFoundation.SourceMaterial(id, slug, 1f, tint);
            if (!m || !m.GetTexture("_MainTex") || !m.GetTexture("_BumpMap") || !m.GetTexture("_ARM"))
                throw new InvalidOperationException("niekompletny PBR");
            mats[id] = m;
            tile[m] = metry;
            return m;
        }
        catch (Exception ex)
        {
            BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + id + " " + ex.Message);
            return null;
        }
    }

    sealed class WykonczenieP
    {
        public readonly StylP styl;
        public readonly Material dol, gora, podloga, stolarka, blat, dywan, pled, sciana, tlo;
        public readonly Color kolor;
        public WykonczenieP(int nr)
        {
            styl = PolnocProjekty[nr];
            dol = new[] { Stone, Stucco, Anthracite, Sand, Clinker, Graphite }[styl.fasada];
            gora = new[] { WoodDark, Stone, Wood, StuccoWarm, Stucco, Clinker }[styl.fasada];
            podloga = styl.podloga == 0 ? SkanP("herringbone_parquet", 0, 2.8f, Color.white)
                : styl.podloga == 1 ? SkanP("oak_wood_planks", 0, 2.2f, new Color(.98f,.97f,.93f))
                : styl.podloga == 2 ? Pbr("Północ gres", "large_grey_tiles", 2.4f, new Color(.90f,.90f,.89f))
                : SkanP("terrazzo_tiles", 0, 1.8f, new Color(.94f,.91f,.87f));
            if (!podloga) podloga = Pbr("Północ parkiet", "wood_floor", 1.8f, Color.white);
            stolarka = styl.drewno == 0 ? SkanP("smoked_walnut_veneer", 0, 1.6f, Color.white)
                : SkanP("oak_wood_planks", styl.drewno, 1.5f, styl.drewno == 1 ? new Color(.97f,.89f,.79f) : new Color(.32f,.31f,.30f));
            if (!stolarka) stolarka = WoodDark;
            blat = styl.kamien == 0 ? Pbr("Północ Bianco", "marble_01", 1.65f, Color.white,.9f)
                : styl.kamien == 1 ? SkanP("terrazzo_tiles", 1, 1.25f, new Color(.94f,.92f,.88f))
                : SkanP("granite_tile_04", 0, 1.45f, new Color(.46f,.45f,.44f));
            if (!blat) blat = Pbr("Północ Bianco", "marble_01", 1.65f, Color.white,.9f);
            int t = styl.tkanina;
            kolor = new[] { new Color(.77f,.69f,.57f),new Color(.69f,.75f,.78f),new Color(.38f,.42f,.44f),
                new Color(.49f,.61f,.48f),new Color(.75f,.46f,.28f),new Color(.29f,.39f,.52f) }[t];
            dywan = SkanP("poly_wool_herringbone", t, .85f, kolor);
            pled = SkanP(t % 2 == 0 ? "terlenka" : "floral_jacquard", t, .68f, kolor);
            sciana = Pbr("Północ wapno " + t, "painted_plaster_wall", 2.15f, Color.Lerp(Color.white, kolor, .18f));
            tlo = styl.kamien == 0 ? stolarka : styl.kamien == 1 ? Stone : blat;
        }
    }
    // Modele z Blendera w realnych metrach. Osie glTF po imporcie: Y w górę,
    // X wzdłuż blatu. Wariant materiału przypisany według funkcji w modelu.
    const string KatalogPolnoc = "Assets/Source/Mistrzowie/Polnoc/";
    static GameObject ModelWilli(string nazwa, Vector3 p, float yaw, WykonczenieP wyk = null)
    {
        string sciezka = KatalogPolnoc + nazwa + ".glb";
        var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(sciezka) ??
                  UnityEditor.AssetDatabase.LoadAllAssetsAtPath(sciezka).OfType<GameObject>().FirstOrDefault();
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC brak importu " + sciezka); return null; }
        var go = UnityEngine.Object.Instantiate(src, Group(group), false);
        go.name = nazwa;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
        go.transform.localScale *= K;
        go.transform.position = p;
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
        {
            UnityEngine.Object.DestroyImmediate(go);
            BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC pusty model " + sciezka);
            return null;
        }
        if (wyk != null)
        {
            foreach (var r in rs)
            {
                var mm = r.sharedMaterials;
                for (int i = 0; i < mm.Length; i++)
                {
                    if (!mm[i]) continue;
                    if (mm[i].name.StartsWith("Stolarka", StringComparison.Ordinal)) mm[i] = wyk.stolarka;
                    else if (mm[i].name.StartsWith("Mineral", StringComparison.Ordinal)) mm[i] = wyk.blat;
                }
                r.sharedMaterials = mm;
            }
            var b = RB(go);
            go.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
            b = RB(go);
            // Nie zamykaj przestrzeni pod blatem prostopadłościanem sięgającym krzeseł.
            bool kolo = nazwa == "Bistro" || nazwa == "Rosso";
            Collider(new Vector3(b.center.x, b.max.y - .04f, b.center.z),
                     new Vector3(b.size.x * (kolo ? .85f : .98f), .08f, b.size.z * (kolo ? .85f : .98f)));
            Collider(b.center, new Vector3(b.size.x * (kolo ? .43f : .72f), b.size.y, b.size.z * .59f));
        }
        var lod = go.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(wyk == null ? .026f : .018f, rs) });
        lod.RecalculateBounds();
        return go;
    }

    // Materiały aquaparku mają panoramę miasta, poruszającą się taflę i osobny
    // shader objętości. Ten ostatni wymaga głębokości w pierwszej współrzędnej UV.
    static Material WodaP(bool spa, bool objetosc)
    {
        string id = "polnoc_woda_" + (spa ? "spa" : "basen") + (objetosc ? "_glebia" : "_tafla");
        if (mats.TryGetValue(id, out var m)) return m;
        if (objetosc)
            m = spa ? BraxChampionsAquapark.Volume(id,new Color(.02f,.20f,.36f),new Color(.10f,.56f,.74f),.30f,.5f)
                    : BraxChampionsAquapark.Volume(id,new Color(.012f,.15f,.31f),new Color(.07f,.52f,.70f),.24f,.9f);
        else
            m = spa ? BraxChampionsAquapark.Water(id,new Color(.05f,.30f,.50f),new Color(.16f,.70f,.88f),.42f,1.4f,1f)
                    : BraxChampionsAquapark.Water(id,new Color(.03f,.26f,.47f),new Color(.12f,.66f,.86f),.34f,.8f,0f);
        if (m) { mats[id] = m; tile[m] = 1f; }
        else BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + id);
        return m;
    }

    static void WarstwaP(Vector3 srodek, float x, float z, float dol, bool spa, bool okragly = false)
    {
        var m = WodaP(spa,true);
        if (!m) return;
        float h = srodek.y - dol;
        var buf = B(m);
        int pierwszy = buf.v.Count;
        Vector3 Punkt(int i)
        {
            if (!spa && !okragly) return new Vector3(srodek.x + ((i == 1 || i == 2) ? x : -x), dol, srodek.z + (i >= 2 ? z : -z));
            float k = i * Mathf.PI / (okragly ? 24f : 16f);
            return new Vector3(srodek.x + x * Mathf.Cos(k), dol, srodek.z + z * Mathf.Sin(k));
        }
        var y = Vector3.up * h;
        var podloga = srodek - y;
        int n = okragly ? 48 : spa ? 32 : 4;
        for (int i = 0; i < n; i++)
        {
            var a = Punkt(i); var b = Punkt((i + 1) % n);
            Tri(m, podloga, a, b, Vector3.up);
            Quad(m, a, b, b + y, a + y, (podloga - (a + b) * .5f).normalized);
        }
        for (int i = pierwszy; i < buf.v.Count; i++)
            buf.uv[i] = new Vector2(Mathf.Max(0f,srodek.y - buf.v[i].y) / K, 0f);
    }

    // Brak wymuszonej animacji pływania w 50 cm wody. Pobyt w wannie wykrywany
    // jest lokalnie, a zajęcie ławki wyłącza kontroler gracza do czasu wstania.
    static void HydromasazP(Vector3 srodek)
    {
        var o = new GameObject("Hydromasaż | strefa wody");
        o.transform.SetParent(colliders, false);
        o.transform.localPosition = srodek + Vector3.up * .45f;
        o.AddComponent<BraxHydromasazPolnoc>();
    }

    // Meble importujemy w skali świata. Wymiary stref służą wyłącznie do kontroli.
    static GameObject MebelP(GameObject src, Vector3 punkt, float yaw, float x, float z, bool solid = true)
    {
        var o = Put(src, punkt, yaw, .03f, false);
        if (!o)
        {
            BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + group + " brak mebla w " + punkt);
            return null;
        }
        o.transform.localScale *= K;
        var b = RB(o);
        o.transform.position += new Vector3(punkt.x - b.center.x, punkt.y - b.min.y, punkt.z - b.center.z);
        b = RB(o);
        if (b.size.x > x + .05f || b.size.z > z + .05f)
            BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + group + " obrys " + src.name + " " + b.size + " strefa " + x + " x " + z);
        if (solid)
        {
            Collider(b.center, b.size);
            if (punkt.y < 1f) Hard(b.min.x, b.max.x, b.min.z, b.max.z);
        }
        return o;
    }

    static void ZawieszP(GameObject model, Vector3 punkt, float sufit, float posadzka)
    {
        if (!model) { HangLamp(offLamp, punkt, sufit, posadzka, sufit + .25f); return; }
        var l = MebelP(model, punkt, 0f, 1.7f, 1.7f, false);
        if (!l) return;
        var b = RB(l);
        // Tylko nad stołem. Przewód może wejść w strop, klosz ma zostać nad głową.
        l.transform.position += new Vector3(punkt.x-b.center.x,Mathf.Max(sufit-b.max.y, posadzka+2.20f-b.min.y),punkt.z-b.center.z);
        if (RB(l).max.y > sufit + .35f)
        {
            UnityEngine.Object.DestroyImmediate(l);
            HangLamp(offLamp, punkt, sufit, posadzka, sufit + .25f);
        }
    }

    static void SiedzeniePolnocy(Vector3 punkt, Vector3 przod, string napis)
    {
        var obiekt = new GameObject("Siedzisko: " + napis);
        obiekt.transform.SetParent(Group(group),false);
        obiekt.transform.position = punkt;
        obiekt.transform.rotation = Quaternion.LookRotation(przod,Vector3.up);
        var s = obiekt.AddComponent<BraxSeat>();
        s.surfaceY = punkt.y; s.label = napis;
    }

    static void SprawdzWilleWewnetrzne(Transform dom, HashSet<string> ids)
    {
        var stan = dom.GetComponent<BraxWillaPolnoc>();
        if (!stan || !ids.Add(stan.idDomu) || !stan.skrzydla || !stan.tabliczka)
            throw new InvalidOperationException("niekompletne dane oferty");
        var siedzenia = dom.GetComponentsInChildren<BraxSeat>(true);
        foreach (var s in siedzenia)
            if (s.label == "HOKER" || s.label == "LEŻAK" || s.label == "JACUZZI") s.surfaceY = s.transform.position.y;
        stan.wyposazenie = siedzenia.Where(s => s.label != "JACUZZI" && s.label != "LEŻAK").Cast<Behaviour>().Concat(dom.GetComponentsInChildren<BraxClaudeGrajek>(true)).Concat(dom.GetComponentsInChildren<BraxTelewizor>(true)).ToArray();
        stan.UstawStan(true, false);
        var telewizory = dom.GetComponentsInChildren<BraxTelewizor>(true);
        if (telewizory.Length != 1 || !telewizory[0].maMiejsce || !telewizory[0].obraz)
            BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + dom.name + " ekran BRAXHORN");
        var hyd = dom.GetComponentInChildren<BraxHydromasazPolnoc>(true);
        if (!hyd) BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + dom.name + " brak hydromasażu");
        if (hyd)
        {
            hyd.lawka = siedzenia.FirstOrDefault(s => s.label == "JACUZZI");
            hyd.tafla = dom.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r =>
                r.sharedMaterial && r.sharedMaterial.name == "Aquapark polnoc_woda_spa_tafla");
            if (!hyd.lawka || !hyd.tafla) BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + dom.name + " hydromasaż");
        }
        foreach (var r in dom.GetComponentsInChildren<MeshRenderer>(true))
            if (r.sharedMaterial && r.sharedMaterial.name.StartsWith("Aquapark polnoc_woda_", StringComparison.Ordinal))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var drzwi = stan.skrzydla.GetComponentsInChildren<BoxCollider>(true);
        if (stan.wejscia == null || stan.wejscia.Length != 3 ||
            stan.wejscia.Any(d => d == null || !d.ruch || d.ruch.GetComponentsInChildren<BoxCollider>(true).Length != 1) ||
            drzwi.Length != 3 || drzwi.Any(k => k.isTrigger || !k.enabled || k.size.y < 2.5f))
            throw new InvalidOperationException("sprawdź zamknięcie trzech przejść");
        if (siedzenia.Count(s => s.lie) != 2 || siedzenia.Any(s => s.enabled && s.label != "JACUZZI" && s.label != "LEŻAK") || siedzenia.Length < 8)
            throw new InvalidOperationException("sprawdź miejsca i ich blokady");
        Debug.Log("MISTRZOWIE_POLNOC_PREMIUM " + stan.idDomu + " " + stan.projekt +
                  " zamknięcia=" + drzwi.Length + " miejsca=" + siedzenia.Length);
    }

    public static void SprawdzWillePolnocy(List<Transform> domy)
    {
        var ids = new HashSet<string>();
        foreach (var dom in domy)
            try { SprawdzWilleWewnetrzne(dom, ids); }
            catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC " + dom.name + " " + ex.Message); }
        if (ids.Count != PolnocProjekty.Length) BraxBuildQuality.Warn("DO POPRAWKI PÓŁNOC liczba ofert " + ids.Count);
    }
}
