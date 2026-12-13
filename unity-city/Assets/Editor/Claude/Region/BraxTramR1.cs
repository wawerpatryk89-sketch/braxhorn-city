using System;
using System.IO;
using System.Linq;
using UnityEngine;

// Osobny tor wahadłowy. Wejście od Nowojorskiej i dojście do pętli Bernardyńska.
// Współrzędne świata z osiedla R1. Nie łączyć końców odcinkiem zamykającym pętlę.
public static class BraxTramR1
{
    const string Plik = "unity-tools/claude/osiedle_bdg/gen/tramwaj_r1.json";
    [Serializable] sealed class Dane
    {
        public float[] p = Array.Empty<float>(), v = Array.Empty<float>(), srodki = Array.Empty<float>();
        public string[] nazwy = Array.Empty<string>();
    }

    // Środki w grze, mierzone na BYD2. Translacja słupa razem z kloszami.
    static readonly Vector2[] Lampy = {
        new Vector2(44.26258f,1179.80918f), new Vector2(89.97960f,1309.71384f),
        new Vector2(-61.08196f,970.73760f), new Vector2(54.35578f,1199.99558f) };
    static readonly Vector3[] Przesuniecia = {
        new Vector3(15.42742f,.00185f,-7.71918f), new Vector3(-7.99960f,0f,.13616f),
        new Vector3(15.82196f,0f,-6.86760f), new Vector3(14.97422f,0f,-8.55558f) };

    public static void Przeszkody(string rejon, string g, string mat, Vector3[] v, Vector3[] n, Vector4[] tg)
    {
        float skala = BraxClaudeOsiedle.K / 1.294f;
        var o = BraxBydgoszcz.PunktZerowyRynku;
        if (rejon == "rynek" && g.StartsWith("latarnie#", StringComparison.Ordinal)
            && (mat == "latarnia_czarna" || mat == "klosz"))
        {
            for (int i = 0; i < v.Length; i++)
            {
                var q = new Vector2(v[i].x, v[i].z);
                for (int j = 0; j < Lampy.Length; j++)
                    if ((q - o - (Lampy[j] - o)*skala).sqrMagnitude <= 1.44f*skala*skala) { v[i] += Przesuniecia[j]*skala; break; }
            }
        }
        // Wspólny styk dwóch odcinków przewodu na przyczółku mostu.
        if (rejon == "rynek" && g.StartsWith("tory#", StringComparison.Ordinal) && mat == "szyna")
        {
            for (int i = 0; i < v.Length; i++)
                if (Mathf.Abs(v[i].x + 24.55f) < .05f && Mathf.Abs(v[i].z - 1043.375f) < .05f &&
                    Mathf.Abs(v[i].y - 5.435f) < .05f) v[i].y += 4.11f;
        }
        // Podniesione ramię nad dojazdem serwisowym. Nie ruszaj podstawy, pozostałych
        // wjazdów ani ogrodzenia. Kolizja powstaje później z tych samych wierzchołków.
        if (rejon != "osiedle" || !g.StartsWith("wyposazenie#", StringComparison.Ordinal) ||
            (mat != "szlaban_bialy" && mat != "szlaban_czerwony")) return;
        var os = BraxBydgoszcz.PunktZerowy;
        var zero = new Vector3(os.x,0,os.y);
        var zawias = zero + (new Vector3(-114.872778f,1.36517f,711.701218f) - zero)*skala;
        var obrot = Quaternion.FromToRotation(new Vector3(.96785755f,0,.25149903f), Vector3.up);
        for (int i = 0; i < v.Length; i++)
        {
            var p = zero + (v[i]-zero) / skala;
            if (p.x < -115f || p.x > -107.7f || p.z < 711.5f || p.z > 713.7f) continue;
            v[i] = zawias + obrot * (v[i] - zawias) + new Vector3(-.03018f,0,.11614f)*skala;
            n[i] = obrot * n[i];
            var t = obrot * new Vector3(tg[i].x,tg[i].y,tg[i].z);
            tg[i] = new Vector4(t.x,t.y,t.z,tg[i].w);
        }
    }

    static int Pomin(string powod)
    {
        Debug.LogWarning("BRAXHORN_TRAM_R1 DO POPRAWKI: " + powod);
        BraxRegion.Note("T-R1: " + powod);
        return 0;
    }

    public static int Buduj(Transform miasto)
    {
        var linie = miasto.GetComponentsInChildren<BraxTramT1>(true);
        if (linie.Any(t => t.wahadlo)) return 1;
        var wzor = linie.FirstOrDefault(t => t.przystankiNazwy.Length > 0 &&
            t.przystankiNazwy[0].StartsWith("T2 · ", StringComparison.Ordinal));
        if (!wzor || wzor.drzwi.Length < 2 || wzor.czlony.Length < 2) return Pomin("Brakuje składu CAF z drzwiami T2");
        float dl = wzor.DlugoscSkladu;
        if (dl < 25f || dl > 46f) return Pomin("Długość CAF poza zakresem peronu " + dl);
        for (int i = 0; i < wzor.czlony.Length; i++)
        {
            var c = wzor.czlony[i].GetComponent<BoxCollider>();
            if (!c || c.size.x * .5f + Mathf.Abs(c.center.x) > 2f ||
                wzor.czlonTyl[i] - wzor.czlonPrzod[i] > 11.5f)
                return Pomin("Skrajnia do sprawdzenia dla członu CAF " + (i+1));
        }
        string plik = File.Exists(Plik) ? Plik : "../" + Plik;
        if (!File.Exists(plik)) return Pomin("Brak " + Plik);
        var d = JsonUtility.FromJson<Dane>(File.ReadAllText(plik));
        if (d == null || d.v.Length < 2000 || d.p.Length != 3 * d.v.Length || d.srodki.Length != 4 ||
            d.nazwy.Length != 4) return Pomin("Niepełna trasa T-R1");
        var p = new Vector3[d.v.Length]; var s = new float[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            p[i] = new Vector3(d.p[3*i], d.p[3*i+1], d.p[3*i+2]);
            if (i == 0) continue;
            float ds = Vector3.Distance(p[i],p[i-1]);
            if (!(ds > 0f && ds < .55f && d.v[i] > 0 && d.v[i] <= 8.31f)) return Pomin("Błędny odcinek " + i);
            s[i] = s[i-1] + ds;
        }
        float koniec = s[s.Length-1];
        if (d.srodki[0] < dl*.5f || d.srodki[3]+dl*.5f > koniec) return Pomin("Za krótki odcinek końcowy");
        var root = new GameObject("BYDGOSZCZ T-R1 (Nowojorska – Pętla Bernardyńska)").transform;
        root.SetParent(miasto,false);
        try
        {
            // Klon hierarchii zachowuje ruchome skrzydła, bryły, przeguby i współdzielone zasoby.
            var t = UnityEngine.Object.Instantiate(wzor,root);
            t.name = "BRAXHORN TRAMWAJ T-R1 (osiedle)";
            t.wahadlo = true;
            t.trasa = p; t.trasaS = s; t.vLimit = d.v; t.dlugosc = koniec;
            t.przystanki = d.srodki.Select(x => x + dl*.5f).ToArray();
            t.przystankiNazwy = d.nazwy;
            t.s = t.przystanki[0];
            t.skrzyzowanieOd = Array.Empty<float>(); t.skrzyzowanieDo = Array.Empty<float>();
            t.skrzyzowanieSrodek = Array.Empty<Vector3>();
            t.transform.position = t.Punkt(d.srodki[0]);
            t.UstawCzlony();
            Tor(t,root,d);
            Debug.Log("BRAXHORN_TRAM_R1 przystanki 4, skład " + dl + ", długość toru " + koniec +
                      ", ruch wahadłowy, drzwi " + t.drzwi.Length);
            return 1;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }

    [Serializable] sealed class Profil
    {
        public float[] y = Array.Empty<float>(), rozjazd = Array.Empty<float>(),
            szyny = Array.Empty<float>(), rowki = Array.Empty<float>(), boki = Array.Empty<float>();
    }

    // Zachowaj współrzędne XZ oraz przystanki z generatora Rynku. Skład
    // i nawierzchnia jadą po tym samym profilu także przy wjeździe na most.
    public static int TorT2(Transform miasto)
    {
        const string nazwa = "unity-tools/claude/rynek_bdg/gen/t2_poziom.json";
        var t = miasto.GetComponentsInChildren<BraxTramT1>(true).FirstOrDefault(x => !x.wahadlo &&
            x.przystankiNazwy.Length > 0 && x.przystankiNazwy[0].StartsWith("T2 · ", StringComparison.Ordinal));
        if (!t) return Pomin("Brak T2 do synchronizacji z torem");
        string plik = File.Exists(nazwa) ? nazwa : "../" + nazwa;
        if (!File.Exists(plik)) return Pomin("Brak " + nazwa);
        var profil = JsonUtility.FromJson<Profil>(File.ReadAllText(plik));
        var p = t.trasa;
        if (profil == null || profil.y.Length != p.Length || p.Length != 2220 ||
            profil.rozjazd.Length < 6 || profil.szyny.Length < 6 || profil.rowki.Length < 6 ||
            profil.boki.Length < 9 || profil.boki.Length % 9 != 0 || profil.rozjazd.Length % 6 != 0 ||
            profil.szyny.Length % 6 != 0 || profil.rowki.Length % 6 != 0)
            return Pomin("Niezgodna wersja toru T2");
        var root = new GameObject("BYDGOSZCZ podbudowa i najazdy T2").transform;
        root.SetParent(miasto,false);
        var oryginal = t.trasa;
        try
        {
            t.trasa = (Vector3[])oryginal.Clone();
            // Parametr s pozostaje kilometrażem T2. Nowa rzędna nie przesuwa przystanków.
            for (int i = 0; i < p.Length; i++) t.trasa[i].y = profil.y[i];
            Tor(t,root,null,profil);
            t.UstawCzlony();
            return 1;
        }
        catch
        {
            t.trasa = oryginal; t.UstawCzlony();
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }

    static void Tor(BraxTramT1 t, Transform root, Dane dane, Profil profil = null)
    {
        var beton = BraxRegionMeble.Beton;
        var stal = BraxRegionMeble.Gladki("T-R1: stal szyn",new Color(.61f,.61f,.61f),.25f,.9f);
        var rowek = BraxRegionMeble.StalCzarna;
        var farba = BraxRegionMeble.Gladki("T-R1: linia oczekiwania",new Color(.97f,.77f,.27f),.68f);
        var tablica = BraxRegionMeble.Gladki("T-R1: tablice",new Color(.06f,.14f,.32f),.5f);
        // Rozstaw osi szyn taki jak w geometrii BYD2 Rynku. Odcinki po ok. 60 jednostek,
        // aby nie rysować całego przebiegu przy widocznym jednym skrzyżowaniu.
        bool petla = profil != null;
        string linia = petla ? "T2 " : "T-R1 ";
        var p = petla ? t.trasa.Concat(new[]{ t.trasa[0] }).ToArray() : t.trasa;
        var bok = new Vector3[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            var f = petla && (i == 0 || i == p.Length-1) ? p[1] - p[p.Length-2]
                : p[Mathf.Min(p.Length-1,i+1)] - p[Mathf.Max(0,i-1)];
            bok[i] = new Vector3(f.z,0,-f.x).normalized;
        }
        float pol = .5f * BraxClaudeOsiedle.K;
        for (int pocz = 0; pocz < p.Length-1; pocz += 120)
        {
            var plyta = new BraxRegionMeble.Bud();
            var szyny = new BraxRegionMeble.Bud();
            var wpusty = new BraxRegionMeble.Bud();
            var oznaczenia = new BraxRegionMeble.Bud();
            int koniec = Mathf.Min(pocz+120,p.Length-1);
            for (int i = pocz; i < koniec; i++)
            {
                Vector3 P(int k, float x, float y) => p[k] + bok[k]*x + Vector3.up*y;
                void Pas(BraxRegionMeble.Bud b,float a,float c,float h,float h2) =>
                    b.Quad(P(i,a,h), P(i+1,a,h), P(i+1,c,h2), P(i,c,h2));
                float w = petla ? 1.13f : 1.42f;
                float brzeg = petla ? 1.52f : 1.92f;
                bool wspolny = petla && ((i >= 86 && i < 129) || (i >= 1978 && i < 2023));
                // Rozjazd ma jeden komplet trójkątów z przecięcia obydwu kierunków.
                // Przy przyczółkach obudowa dochodzi do terenu poniżej płyty mostowej.
                if (wspolny) continue;
                float Spod(int k) => !petla ? -p[k].y-.02f :
                    ((k>=249 && k<=269) || (k>=464 && k<=494) || (k>=1607 && k<=1637) ||
                     (k>=1831 && k<=1855)) ? -4.8f : -.35f;
                Pas(plyta,-w,w,0,0);
                plyta.Quad(P(i,-brzeg,Spod(i)), P(i+1,-brzeg,Spod(i+1)), P(i+1,-w,0), P(i,-w,0));
                plyta.Quad(P(i,w,0), P(i+1,w,0), P(i+1,brzeg,Spod(i+1)), P(i,brzeg,Spod(i)));
                foreach (int znak in Strony)
                {
                    float x = znak * pol;
                    Pas(szyny,x-.045f,x+.045f,.025f,.025f);
                    Pas(szyny,x-.045f,x-.045f,0,.025f);
                    Pas(szyny,x+.045f,x+.045f,.025f,0);
                    x -= znak*.073f;
                    Pas(wpusty,x-.028f,x+.028f,.021f,.021f);
                }
                // Zamiast wysokich wysp przez jezdnię pas przy krawędzi torowiska.
                if (!petla) for (int j = 0; j < dane.srodki.Length; j++)
                    if (Mathf.Abs(t.trasaS[i] - dane.srodki[j]) <= 22.8f)
                        Pas(oznaczenia,1.20f,1.33f,.023f,.023f);
            }
            plyta.Obiekt(linia + "torowisko " + pocz,root,beton,true,false);
            szyny.Obiekt(linia + "szyny " + pocz,root,stal,false,false);
            wpusty.Obiekt(linia + "rowki " + pocz,root,rowek,false,false);
            oznaczenia.Obiekt(linia + "pas przystanku " + pocz,root,farba,false,false);
        }
        if (petla)
        {
            void Wspolne(float[] xz, float h, Material m, string opis, bool kolizja)
            {
                var b = new BraxRegionMeble.Bud();
                Vector3 Q(int k) => new Vector3(xz[k],profil.y[106]+h,xz[k+1]);
                for (int i = 0; i < xz.Length; i += 6) b.Tri(Q(i),Q(i+2),Q(i+4));
                b.Obiekt("T2 przecięcie " + opis,root,m,kolizja,false);
            }
            var brzegi = new BraxRegionMeble.Bud();
            var xyz = profil.boki;
            Vector3 Brzeg(int k) => new Vector3(xyz[k],profil.y[106]+xyz[k+1],xyz[k+2]);
            for (int i = 0; i < xyz.Length; i += 9) brzegi.Tri(Brzeg(i),Brzeg(i+3),Brzeg(i+6));
            brzegi.Obiekt("T2 nasyp przy przecięciu",root,beton,true,false);
            Wspolne(profil.rozjazd,0,beton,"płyta",true);
            Wspolne(profil.szyny,.025f,stal,"szyny",false);
            Wspolne(profil.rowki,.021f,rowek,"rowki",false);
            return;
        }
        var slupy = new[] { new Vector3(-293.15f,.1553f,158.55f), new Vector3(-336.465f,.1553f,277.781f),
            new Vector3(-292.108f,.1553f,607.526f), new Vector3(-76.8f,.1035f,870.876f) };
        for (int i = 0; i < slupy.Length; i++)
        {
            var ps = slupy[i];
            var f = t.Punkt(dane.srodki[i]+1) - t.Punkt(dane.srodki[i]-1);
            var lico = new Vector3(-f.z,0,f.x).normalized;
            var sl = new BraxRegionMeble.Bud();
            sl.Cyl(ps,ps + Vector3.up*3.95f,.064f,10);
            sl.Obiekt("T-R1 słup " + i,root,BraxRegionMeble.StalSzara,true,true);
            var szyld = new BraxRegionMeble.Bud();
            var sr = ps + Vector3.up*3.5f;
            szyld.Box(sr,new Vector3(4.5f,.84f,.15f),Quaternion.LookRotation(lico));
            szyld.Obiekt("T-R1 przystanek " + i, root,tablica,false,true);
            string numer = i == 0 ? "T-R1 / T1" : i == 3 ? "T-R1 / T2" : "T-R1";
            foreach (int znak in Strony)
            {
                var strona = lico*znak; var front = sr + strona*.09f;
                BraxRegionMeble.Napis(root,numer,front + Vector3.up*.19f,strona,.27f,Color.white);
                BraxRegionMeble.Napis(root,dane.nazwy[i].ToUpperInvariant(),front - Vector3.up*.18f,strona,.225f,Color.white);
            }
        }
    }
    static readonly int[] Strony = { -1, 1 };
}
