using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Z935, południowa pierzeja. Oryginalne bryły i wyposażenie ul. Zachodniej w jednostkach
// świata R1, infrastruktura obu działek w lokalnych metrach planu Mistrzów (layout.py).
public static class BraxChampionsSzpitalPolicja
{
    static float K => BraxClaudeOsiedle.K;
    public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";
    public const float FrontZ = 918f, SzpitalX0 = 850f, PolicjaX0 = 1010f;
    public const float FasadaZ = FrontZ - 3f, Szer = 28f, Gleb = 17.5f;
    public const float PoziomR1 = .15f, ChodnikMiasta = .16f;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    const string Folder = Out + "/Meshes/SluzbyZ935";
    public static int Zbudowane;
    static Rect Bryla(float x) => new Rect(x * K, FasadaZ * K - Gleb, Szer, Gleb);
    public static Rect Szpital => Bryla(SzpitalX0);
    public static Rect Policja => Bryla(PolicjaX0);

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        var g = new GameObject(Nazwa + " | R1, Z935").transform;
        g.SetParent(parent, false);
        Directory.CreateDirectory(Folder);
        BraxUliceKit.Start();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        try { BraxRegionTylyB.BudynkiZachodu(null, g, Policja, Szpital); }
        catch (Exception ex) { BraxBuildQuality.Issue(ex); }

        void Dzialka(string id, string nazwa, float x, float tyl, int sluzbowe)
        {
            var b = Bryla(x);
            var t = g.GetComponentsInChildren<Transform>(true).FirstOrDefault(o => o.name == "Wieżowiec " + nazwa);
            if (t && t.GetComponentInChildren<BraxDrzwiAutomatyczne>() && t.GetComponentInChildren<BraxWinda>())
                Zbudowane++;
            else
            {
                // Domknięcie kolizji przy awarii generatora. Kontrola sceny zgłosi brak budynku.
                BraxRegionMeble.Kolizja(g, "Zabezpieczenie " + id,
                    new Vector3(b.center.x, PoziomR1 - .1f, b.center.y), new Vector3(Szer, .2f, Gleb));
                BraxBuildQuality.Issue(new InvalidOperationException("Niepełny budynek R1 " + nazwa));
            }
            BraxChampionsParkCentralny.TrawnikMiasta(g, id + " | ogród", id + "_tyl",
                x, tyl, Szer / K, b.yMin / K - tyl);
            Parking(g, id, x, tyl, sluzbowe);
        }
        Dzialka("Szpital", "SZPITAL MIEJSKI", SzpitalX0, 884f, 2);
        Dzialka("Policja", "KOMISARIAT POLICJI", PolicjaX0, 880f, 4);
        // Nie oznaczaj etapu jako gotowy, gdy któryś budynek zastępuje tylko kolizja.
        if (Zbudowane != 2)
            throw new InvalidDataException("Z935 | niepełny komisariat lub szpital");
        BraxZ935Import.Ogrody(g, K);
        BraxZ935Import.Sprawdz(g);
        Physics.SyncTransforms();
        Debug.Log("MISTRZOWIE_SZPITAL_POLICJA R1 " + Zbudowane + "/2 | Z935 | dwa parkingi");
        return g;
    }

    static void Parking(Transform parent, string id, float x, float tyl, int sluzbowe)
    {
        var g = new GameObject("Parking " + id).transform;
        g.SetParent(parent, false);
        var asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("sluzby_asfalt", "clean_asphalt", 3f, Color.white);
        var plyty = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!plyty) plyty = BraxChampionsFoundation.SourceMaterial("sluzby_plyty", "concrete_pavement_02", 1.8f, Color.white);
        var granit = BraxChampionsPromenadeFurniture.Kerb;
        if (!granit) granit = BraxChampionsFoundation.SourceMaterial("sluzby_granit", "granite_tile_03", 1.6f, new Color(.8f,.82f,.86f));
        var biel = BraxRegionMeble.Gladki("Z935 linie", new Color(.91f,.91f,.87f), .74f);
        var blekit = BraxRegionMeble.Gladki("Z935 dostępne", new Color(.05f,.32f,.67f), .78f);
        var kolor = id == "Szpital" ? new Color(.75f,.12f,.10f) : new Color(.10f,.23f,.49f);
        var pas = BraxRegionMeble.Gladki("Z935 " + id, kolor, .7f);
        var m = new BraxChampionsMeshBatch();
        float y = PoziomR1 / K;
        Vector3 P(float a, float z, float h) => new Vector3(x + a, h, z);
        void Pole(string n, Material mat, float a, float b, float c, float d, float h)
        {
            m.Quad(mat, P(a,c,y), P(a,d,h), P(b,d,h), P(b,c,y));
            float kat = -Mathf.Atan2(h-y,d-c) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(kat,0f,0f);
            var srodek = (P(a,c,y) + P(b,d,h)) * (.5f*K);
            var rozmiar = new Vector3(b-a, .18f, new Vector2(d-c,h-y).magnitude) * K;
            BraxRegionMeble.Kolizja(g,n,srodek - rot * Vector3.up * (.5f*rozmiar.y),rozmiar,rot);
        }
        // Ciąg pieszy wzdłuż elewacji. 5,71 cm różnicy wysokości przejmują trzy metry podejścia.
        Pole("Chodnik boczny",plyty,Szer/K,25f,tyl,FasadaZ,y);
        Pole("Aleja i miejsca",asfalt,25f,48f,tyl,FasadaZ,y);
        Pole("Chodnik zewnętrzny",plyty,48f,50f,tyl,FasadaZ,y);
        Pole("Dojście do drzwi",plyty,0f,34f,FasadaZ,FrontZ,ChodnikMiasta);
        Pole("Połączenie z ulicą",asfalt,34f,42f,FasadaZ,FrontZ,ChodnikMiasta);
        Pole("Dojście od wschodu",plyty,42f,50f,FasadaZ,FrontZ,ChodnikMiasta);
        // Styk z posadzką holu pod istniejącą płytą granitową progu.
        BraxRegionMeble.Kolizja(g,"Próg " + id, new Vector3(x*K+Szer*.5f,PoziomR1-.1f,FasadaZ*K-.15f),
            new Vector3(2.4f*K+.2f,.2f,.30f));
        var w = new GameObject("Zjazd " + id).transform;
        w.SetParent(g,false);
        BraxChampionsDriveMouth.Build(w, new BraxChampionsDriveMouth.Spec {
            id = id + " Z935", alongX = true, edge = 925f, dir = -1f, u0 = x+34f, u1 = x+42f,
            R = 3f, ciagly = true, depth = 7f, topEnd = ChodnikMiasta, unit = K, assetDir = Folder
        }, asfalt, plyty, granit);
        void Farba(Material mat, float a, float b, float c, float d, float dh = .009f)
        {
            float h = y+dh;
            m.Quad(mat,P(a,c,h),P(a,d,h),P(b,d,h),P(b,c,h));
        }
        // Od tyłu wolne 6 m do zawracania. Przy zachodnim rzędzie pas do wysiadania.
        float start = tyl+6f, koniec = 914.9f;
        // Z935. Zachowujemy 6 m do manewru i 4 m na stanowisko dostępne.
        // 10 cm farby odejmujemy od rozstawu. Najwęższe pole ma 3,0125 m w świetle.
        float rozstaw = id=="Szpital" ? 4.2f : 4.5f;
        float rezerwa = koniec-rozstaw*sluzbowe, dostep = rezerwa-4f;
        int zachod = 6-sluzbowe;
        float krok = (dostep-start)/zachod;
        for (int i=0;i<=zachod;i++)
        {
            float z=start+krok*i;
            Farba(biel,28f,34f,z-.05f,z+.05f);
        }
        Farba(biel,27.9f,28f,start-.05f,rezerwa-.05f);
        // Długa zatoka H4 obejmuje trzy południowe pola we wschodnim rzędzie policji.
        int h4 = id=="Policja" ? BraxParkingH4.Pola : 0;
        for (int i=0;i<=8;i++)
        {
            if (i>0 && i<h4) continue;
            float z=start+(koniec-start)*i/8f;
            Farba(biel,42f,48f,z-.05f,z+.05f);
        }
        if (h4>0)
        {
            float z = start + (koniec-start)*h4/8f;
            Farba(biel,47.90f,48f,start+.05f,z-.05f);
            Farba(pas,47.35f,47.90f,start+.05f,z-.05f);
        }
        for (int i=h4;i<8;i++)
            Farba(biel,47.90f,48f,start+(koniec-start)*i/8f+.05f,start+(koniec-start)*(i+1)/8f-.05f);
        for (int i=0;i<=sluzbowe;i++)
        {
            float z=koniec-rozstaw*i;
            Farba(biel,25f,34f,z-.05f,z+.05f);
            if (i==sluzbowe) break;
            Farba(pas,25f,25.65f,z-rozstaw+.05f,z-.05f);
            Farba(biel,25.65f,25.75f,z-rozstaw+.05f,z-.05f);
            if (id=="Szpital")
            {
                Farba(biel,25.09f,25.56f,z-2.18f,z-2.02f);
                Farba(biel,25.245f,25.405f,z-2.335f,z-2.18f);
                Farba(biel,25.245f,25.405f,z-2.02f,z-1.865f);
            }
        }
        Farba(blekit,28f,34f,dostep+.05f,rezerwa-.05f,.005f);
        // Piktogram wózka malowany na miejscu, zwrócony do kierowcy z alei.
        float zc = dostep+2f;
        Vector3 Znak(float u,float v) => P(31f-v,zc+u,y+.011f);
        void Luk(float a,float b,float r,float r2,float u,float v,int ile)
        {
            Vector3 Punkt(float t,float prom) => Znak(u+prom*Mathf.Cos(t),v+prom*Mathf.Sin(t));
            for(int i=0;i<ile;i++)
            {
                float t0=Mathf.Lerp(a,b,(float)i/ile)*Mathf.Deg2Rad, t1=Mathf.Lerp(a,b,(float)(i+1)/ile)*Mathf.Deg2Rad;
                m.Quad(biel,Punkt(t0,r),Punkt(t0,r2),Punkt(t1,r2),Punkt(t1,r));
            }
        }
        Luk(114f,355f,.76f,.61f,-.23f,-.30f,28);
        Luk(0f,360f,.22f,.002f,-.36f,1.03f,18);
        Farba(biel,30.25f,31.23f,zc-.43f,zc-.25f,.011f);
        Farba(biel,30.56f,30.71f,zc-.25f,zc+.38f,.011f);
        Farba(biel,31.05f,31.23f,zc-.25f,zc+.66f,.011f);
        m.Quad(biel,Znak(.48f,-.23f),Znak(.66f,-.23f),Znak(.99f,-.92f),Znak(.81f,-.92f));
        Farba(biel,31.92f,32.07f,zc+.81f,zc+1.19f,.011f);
        m.Build(g,"Nawierzchnie " + id,Folder,false);
        foreach(float z in new[]{start-1f,913.6f})
            BraxRegionMeble.Latarnia(g,P(49.53f,z,y)*K);
        BraxRegionMeble.Kosz(g,P(22.35f,913.5f,y)*K);
    }
}
