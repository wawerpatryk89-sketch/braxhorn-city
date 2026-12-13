using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BraxSupermarket
{
    const string EkranKasy = "Assets/Source/Claude/Bydgoszcz/kasa_gotowa.png";
    static Material PelnySkanSklepu(string nazwa, float metry, Color kolor, float szorstkosc,
                                    out string wybrany, params string[] skany)
    {
        wybrany = null;
        foreach (var skan in skany)
        {
            if (!BraxRegion.HasTexture(skan)) continue;
            try
            {
                var mat = BraxRegion.Pbr("Market R1 " + nazwa, metry * K, kolor, skan);
                if (!mat || !mat.GetTexture("_MainTex") || !mat.GetTexture("_BumpMap") || !mat.GetTexture("_ARM")) continue;
                mat.SetFloat("_Roughness", szorstkosc);
                EditorUtility.SetDirty(mat);
                wybrany = skan;
                return mat;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("BRAXHORN_MARKET_R1 błąd skanu " + skan + " dla " + nazwa + " — " + e.Message);
            }
        }
        return null;
    }

    static Material MaterialSklepu(string nazwa, float metry, Color kolor, float szorstkosc, params string[] skany)
    {
        var mat = PelnySkanSklepu(nazwa, metry, kolor, szorstkosc, out _, skany);
        if (mat) return mat;
        var zapas = BraxRegionMeble.Tex("Market R1 " + nazwa, metry, kolor, szorstkosc, skany);
        if (!zapas.GetTexture("_MainTex") || !zapas.GetTexture("_BumpMap") || !zapas.GetTexture("_ARM"))
            Debug.LogWarning("BRAXHORN_MARKET_R1 niepełny zestaw map PBR: " + nazwa);
        return zapas;
    }

    // Każde wykończenie ma własny klucz materiału. Biała elewacja, ściany piętra
    // i schody korzystają w BYD2 z tych samych siatek co wnętrza na parterze.
    static Material SkanPasazu(string klucz, Color barwa, Color tint, bool kasetony)
    {
        string nazwa = "pasaż " + klucz + (kasetony ? " lokale" : "");
        string skan;
        Material mat;
        switch (klucz)
        {
            case "mk_sciana":
            case "biuro_sciana":
                mat = PelnySkanSklepu(nazwa, 1.35f, tint, .8f, out skan, "white_stucco", "plastered_wall_05");
                break;
            case "market_bialy":
                mat = PelnySkanSklepu(nazwa, 1.2f, tint, .95f, out skan, "white_stucco", "plastered_wall_05");
                break;
            case "lastryko":
                mat = PelnySkanSklepu(nazwa, 3f, tint, .35f, out skan, "granite_tile_04", "granite_tile");
                break;
            case "rtv_podloga":
                mat = PelnySkanSklepu(nazwa, 1.2f, tint, .35f, out skan, "large_floor_tiles_02", "grey_tiles");
                break;
            case "polka_biala":
            case "polka_biala_front":
            case "rtv_panel":
                // Półki i fronty szuflad mają wspólną emalię. Zachowujemy kolor każdej części z palety.
                float szorstkosc = klucz == "polka_biala" ? .45f : klucz == "polka_biala_front" ? .35f : .4f;
                mat = PelnySkanSklepu(nazwa, .85f, tint, szorstkosc, out skan, "lakier_blacha", "metal_plate_02");
                break;
            default: return null;
        }
        if (!mat)
        {
            Debug.LogWarning("BRAXHORN_MARKET_R1 brak pełnego PBR, zachowano materiał BYD2 dla " + nazwa);
            return null;
        }
        mat.SetFloat("_Metallic", 0f);  // szkliwo, tynk i lakier są dielektrykami
        if (klucz == "mk_sciana" || klucz == "biuro_sciana") mat.SetFloat("_BumpScale", 1.15f);
        BraxR1Barwa.Ustaw(mat, skan, barwa);
        if (kasetony) BraxR1Wykonczenia.Kasetony(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Tylko o1#0. Współrzędne u,d i wysokości z market_przedsionek, market_pasaz
    // i _lokal w ogolny.py. Trójkąt musi w całości należeć do danej powierzchni.
    internal static void WykonczPowierzchnie(string klucz, Mesh mesh, MeshRenderer mr, float[] rgb)
    {
        if (klucz != "mk_sciana" && klucz != "biuro_sciana" && klucz != "market_bialy" &&
            klucz != "lastryko" && klucz != "rtv_podloga" && klucz != "polka_biala" &&
            klucz != "polka_biala_front" && klucz != "rtv_panel") return;
        if (!mesh || mesh.subMeshCount != 1 || !mr || !mr.sharedMaterial || rgb == null || rgb.Length < 3) return;
        var v = mesh.vertices;
        var n = mesh.normals;
        var uv = mesh.uv;
        if (v.Length != n.Length || v.Length != uv.Length) return;
        var front = BraxBydgoszcz.SklepFront;
        front.y = 0f;
        var obrot = Quaternion.Inverse(Quaternion.Euler(0f, BraxBydgoszcz.SklepYaw, 0f));
        Vector3 Lokalnie(int i) => obrot * (v[i] - front) / K + Vector3.forward * 4.8f;
        int Czesc(int i)
        {
            var p = Lokalnie(i);
            if (p.x < -2.05f || p.x > 9.4f || p.z < 1.15f || p.z > 36.1f || p.y < 0f || p.y > 3.9f) return 0;
            if (klucz == "market_bialy")
            {
                if (n[i].y > -.99f) return 0;
                if (Mathf.Abs(p.y - 3.4f) < .01f) return 2;   // lokale
                return Mathf.Abs(p.y - 3.85f) < .01f ? 1 : 0; // istniejące profile kasetonów pasażu
            }
            if (klucz == "lastryko" && (n[i].y < .99f || Mathf.Abs(p.y - .145f) > .01f)) return 0;
            return 1;
        }
        var idx = mesh.GetTriangles(0);
        var reszta = new List<int>();
        var wnetrze = new List<int>();
        var lokale = new List<int>();
        for (int j = 0; j < idx.Length; j += 3)
        {
            int a = idx[j], b = idx[j + 1], c = idx[j + 2];
            int typ = Czesc(a);
            if (typ != Czesc(b) || typ != Czesc(c)) typ = 0;
            var cel = typ == 2 ? lokale : typ == 1 ? wnetrze : reszta;
            cel.Add(a); cel.Add(b); cel.Add(c);
        }
        if (wnetrze.Count + lokale.Count == 0) return;
        var oryginal = mr.sharedMaterial;
        var kolor = new Color(rgb[0] / 255f, rgb[1] / 255f, rgb[2] / 255f);
        var tint = oryginal.HasProperty("_Color") ? oryginal.GetColor("_Color") : Color.white;
        var mat = wnetrze.Count > 0 ? SkanPasazu(klucz, kolor, tint, false) : null;
        var sufit = lokale.Count > 0 ? SkanPasazu(klucz, kolor, tint, true) : null;
        if (!mat && !sufit) return;
        if (!mat) reszta.AddRange(wnetrze);
        if (!sufit) reszta.AddRange(lokale);
        // UV0 obu odcinków zaczynało się od zera przy drzwiach. Jeden rzut
        // w metrach zachowuje ciągłość posadzki i sufitu po obu stronach progu.
        if (mat && (klucz == "lastryko" || klucz == "market_bialy"))
        {
            float znak = klucz == "lastryko" ? -1f : 1f;
            foreach (var i in wnetrze)
            {
                var p = Lokalnie(i);
                uv[i] = new Vector2(p.x, znak * p.z) * K;
            }
            mesh.uv = uv;
        }
        var styczne = mesh.tangents;
        if (mat) BraxR1StyczneOsiedla.Popraw(mesh, mat, v, n, styczne, uv, wnetrze.ToArray());
        if (sufit) BraxR1StyczneOsiedla.Popraw(mesh, sufit, v, n, styczne, uv, lokale.ToArray());
        // Zachowujemy każdą ścianę i każdy indeks dokładnie raz, bez drugiej warstwy na elewacji.
        var materialy = new List<Material>(3);
        mesh.subMeshCount = (reszta.Count > 0 ? 1 : 0) + (mat ? 1 : 0) + (sufit ? 1 : 0);
        void Dodaj(List<int> trojkaty, Material m)
        {
            if (!m || trojkaty.Count == 0) return;
            mesh.SetTriangles(trojkaty, materialy.Count, false);
            materialy.Add(m);
        }
        Dodaj(reszta, oryginal);
        Dodaj(wnetrze, mat);
        Dodaj(lokale, sufit);
        mr.sharedMaterials = materialy.ToArray();
    }

    sealed class Zabudowa
    {
        readonly Transform rodzic;
        readonly Dictionary<Material, UlSiatka> siatki = new Dictionary<Material, UlSiatka>();
        public Zabudowa(Transform rodzic) { this.rodzic = rodzic; }
        UlSiatka Siatka(Material mat)
        {
            if (!siatki.TryGetValue(mat, out var s)) siatki[mat] = s = new UlSiatka();
            return s;
        }
        public void Plyta(Material mat, float x0,float y0,float z0,float x1,float y1,float z1)
        {
            Siatka(mat).Box(new Vector3(x0,y0,z0)*K, new Vector3(x1,y1,z1)*K);
        }
        public void Profil(Material mat, float x, float z, float dol, float gora, float skos)
        {
            var obrys = new[] { new Vector2(-x+skos,-z), new Vector2(x-skos,-z),
                new Vector2(x,-z+skos), new Vector2(x,z-skos), new Vector2(x-skos,z),
                new Vector2(-x+skos,z), new Vector2(-x,z-skos), new Vector2(-x,-z+skos) };
            var s = Siatka(mat);
            for (int i=0; i<obrys.Length; i++)
            {
                var a=obrys[i]; var b=obrys[(i+1)%obrys.Length];
                var ld=new Vector3(a.x,dol,a.y)*K; var pd=new Vector3(b.x,dol,b.y)*K;
                var lg=new Vector3(a.x,gora,a.y)*K; var pg=new Vector3(b.x,gora,b.y)*K;
                s.Quad(ld,pd,pg,lg,Vector3.Cross(Vector3.up,pd-ld).normalized);
                s.Tri(new Vector3(0,gora,0)*K,lg,pg,Vector3.up);
            }
        }
        public void Zapisz()
        {
            foreach (var para in siatki)
                BraxMiastoA.Obiekt(rodzic, rodzic.name + " " + para.Key.name, para.Value, para.Key, true);
        }
    }

    static Transform GrupaWnetrza(Transform rodzic, string nazwa)
    {
        var t = new GameObject(nazwa).transform;
        t.SetParent(rodzic,false);
        return t;
    }

    static void Wyswietlacz(Transform rodzic, Vector3 lewyDol, Vector3 prawo, float szer, float wys, Vector3 przod)
    {
        BraxMiastoA.Obraz(rodzic,"Ekran klienta",EkranKasy,lewyDol*K,prawo,szer*K,wys*K,przod,.18f);
    }
    static Material StalKasy() => MaterialSklepu("stal satynowa", .75f, new Color(.86f,.89f,.91f), .46f, "metal_plate_02", "metal_plate");

    static Transform KasaR1(Transform rodzic, Vector3 podstawa)
    {
        var t = GrupaWnetrza(rodzic,"Kasa 1 R1");
        t.localPosition=podstawa;
        var s = new Zabudowa(t);
        var stal = StalKasy();
        var emalia = MaterialSklepu("emalia jasnoszara",.85f,new Color(.77f,.81f,.82f),.39f,"lakier_blacha","metal_plate");
        var granat = MaterialSklepu("lakier niebieski",.85f,new Color(.09f,.28f,.47f),.32f,"lakier_blacha","metal_plate");
        var grafit = MaterialSklepu("obudowy kas", .85f, new Color(.13f,.15f,.16f), .76f, "lakier_blacha", "metal_plate");
        var tasma = MaterialSklepu("guma taśmy",.44f,new Color(.24f,.25f,.25f),.8f,"rubber_tiles");
        s.Profil(grafit,.49f,1.85f,0,.11f,.10f);
        s.Profil(emalia,.56f,1.92f,.11f,.77f,.16f);
        s.Profil(granat,.568f,1.928f,.77f,.83f,.16f);
        s.Profil(stal,.575f,1.935f,.83f,.88f,.16f);
        foreach (float znak in new[] {-1f,1f})
        {
            s.Plyta(stal,znak*.56f,.19f,.44f,znak*.569f,.70f,1.52f);
            s.Plyta(emalia,znak*.569f,.201f,.451f,znak*.578f,.689f,1.509f);
            s.Plyta(grafit,znak*.578f,.61f,.88f,znak*.59f,.634f,1.08f);
        }
        s.Plyta(tasma,-.445f,.881f,-1.72f,.445f,.894f,-.21f);
        s.Plyta(stal,-.47f,.881f,-.18f,.47f,.904f,.35f);
        s.Plyta(granat,-.18f,.905f,-.12f,.18f,.912f,.19f);
        s.Plyta(emalia,-.465f,.881f,.38f,.465f,.898f,1.66f);
        foreach (float bok in new[] {-.48f,.48f})
            s.Plyta(stal,bok-.015f,.88f,.37f,bok+.015f,.937f,1.68f);
        s.Plyta(grafit,.27f,.88f,.28f,.36f,1.12f,.38f);
        s.Plyta(grafit,.12f,1.10f,.27f,.53f,1.35f,.31f);
        Wyswietlacz(t,new Vector3(.135f,1.115f,.267f),Vector3.right,.38f,.22f,Vector3.back);
        s.Plyta(grafit,-.49f,.88f,-.025f,-.35f,.97f,.18f);
        s.Plyta(granat,-.477f,.971f,-.004f,-.363f,.978f,.08f);
        for (int r=0; r<3; r++)
            for (int c=0; c<3; c++)
            {
                float x=-.471f+c*.039f, z=.097f+r*.023f;
                s.Plyta(emalia,x,.971f,z,x+.026f,.978f,z+.014f);
            }
        s.Plyta(emalia,.31f,.90f,.54f,.52f,1.035f,.77f);
        s.Plyta(grafit,.335f,1.036f,.635f,.495f,1.04f,.65f);
        s.Zapisz();
        var kol=t.gameObject.AddComponent<BoxCollider>();
        kol.center=new Vector3(0,.44f,0)*K;
        kol.size=new Vector3(1.18f,.88f,3.87f)*K;
        return t;
    }

    static void WykonczPasaz(Transform root, Vector3 front, float yaw)
    {
        // Układ u,d,y z ogolny.market_pasaz. Lico drzwi do pasażu leży na d=4,8 m.
        var t=GrupaWnetrza(root,"Wykończenie apteki, RTV i pasażu");
        t.rotation=Quaternion.Euler(0,yaw,0);
        t.position=new Vector3(front.x,0,front.z)-t.forward*(4.8f*K);
        var s=new Zabudowa(t);
        var stal=StalKasy();
        var dab=MaterialSklepu("fornir dębowy",1.2f,new Color(.88f,.82f,.72f),.56f,"oak_veneer_01");
        var kamien=MaterialSklepu("gres cokołowy",1.15f,new Color(.82f,.82f,.78f),.70f,"granite_tile","granite_tile_04");
        var plytki=MaterialSklepu("ceramika apteki",.9f,new Color(.81f,.89f,.85f),.54f,"large_floor_tiles_02","grey_tiles");
        var blacha=MaterialSklepu("emalia jasnoszara",.85f,new Color(.77f,.81f,.82f),.39f,"lakier_blacha","metal_plate");
        // Naprzeciw witryn jest ściana pasażu, a nie kolejna szyba. Ściana z BYD2
        // leży na u ≈ -1,878 i ma offset głębi. Cofnięte fugi pozostają na niej,
        // lico gresu i modułów tynku wysuwamy przed nią z dala od obu ościeży.
        var tynk=MaterialSklepu("tynk pasażu",1.35f,new Color(.89f,.88f,.84f),.84f,"plastered_wall_05","white_stucco");
        foreach (var odc in new[] {new Vector2(4.82f,5.72f),new Vector2(8.68f,35.95f)})
        {
            for (float d=odc.x; d<odc.y-.02f; d+=1.2f)
            {
                float koniec=Mathf.Min(d+1.191f,odc.y);
                s.Plyta(kamien,-1.875f,.235f,d,-1.832f,1.19f,koniec);
                if (d >= 8.68f) s.Plyta(tynk,-1.875f,1.225f,d,-1.842f,3.775f,koniec);
            }
            s.Plyta(stal,-1.875f,1.195f,odc.x,-1.824f,1.22f,odc.y);
        }
        // Czoła czterech półek apteki korzystają z tej samej satynowej stali co
        // półki RTV. Wierzch pozostaje poniżej opakowań i nie ogranicza przejścia.
        float brzeg=PasazLokalTyl-PasazRegalGl+.03f;
        for (int j=1; j<PasazAptekaPolki.Length; j++)
        {
            float y=PasazAptekaPolki[j];
            s.Plyta(stal,brzeg-.012f,y-.024f,PasazAptekaD0+.3f,brzeg-.003f,y-.001f,PasazAptekaD1-.3f);
        }
        foreach (float d in new[] {PasazAptekaD0,PasazAptekaD1})
        {
            float znak=d==PasazAptekaD0?1f:-1f;
            for (float u=2.04f; u<9.3f; u+=1.2f)
                s.Plyta(plytki,u,.24f,d+znak*.012f,Mathf.Min(u+1.192f,9.3f),1.63f,d+znak*.031f);
            s.Plyta(stal,2.04f,1.635f,d+znak*.014f,9.3f,1.655f,d+znak*.038f);
        }
        for (int i=0; i<4; i++)
            s.Plyta(dab,5.057f,.235f,7.42f+i*.89f,5.075f,1.012f,8.295f+i*.89f);
        foreach (float dc in new[] {8.2f,10f})
            Wyswietlacz(t,new Vector3(5.376f,1.15f,dc+.252f),Vector3.back,.504f,.30f,Vector3.left);
        foreach (float d in new[] {13.4f,28f})
        {
            float znak=d<20f?1f:-1f;
            for (float u=3.12f; u<8.6f; u+=.92f)
                s.Plyta(dab,u,.35f,d+znak*.052f,Mathf.Min(u+.90f,8.6f),2.72f,d+znak*.069f);
            foreach (float y in new[]{1f,1.6f})
            {
                s.Plyta(blacha,3.15f,y-.035f,d+znak*.075f,8.55f,y,d+znak*.43f);
                s.Plyta(stal,3.15f,y-.052f,d+znak*.413f,8.55f,y-.026f,d+znak*.44f);
                var kol=t.gameObject.AddComponent<BoxCollider>();
                kol.center=new Vector3(5.85f,y-.026f,d+znak*.2575f)*K;
                kol.size=new Vector3(5.4f,.052f,.365f)*K;
                for(float u=3.35f; u<8.5f; u+=1.25f)
                    s.Plyta(stal,u,y-.16f,d+znak*.07f,u+.035f,y-.036f,d+znak*.34f);
            }
        }
        Wyswietlacz(t,new Vector3(2.876f,1.205f,15.077f),Vector3.back,.455f,.277f,Vector3.left);
        for(int i=0; i<3; i++)
            s.Plyta(dab,2.656f,.255f,14.03f+i*.79f,2.676f,1.095f,14.806f+i*.79f);
        s.Zapisz();
    }

    static int UzupelnijPolkiRtv(Transform grupa, Vector3 front, float yaw)
    {
        string[][] asortyment = {
            new[] {"radio_dab","studio_headphones","speaker","radio_dab","studio_headphones","speaker"},
            new[] {"powerbank_20000","smartwatch","studio_headphones","chronograph","radio_dab","powerbank_10000"} };
        var rot=Quaternion.Euler(0,yaw,0);
        var osX=rot*Vector3.right; var osZ=rot*Vector3.forward;
        int liczba=0;
        for (int strona=0; strona<2; strona++)
        {
            float d=strona==0?13.4f:28f, znak=strona==0?1f:-1f;
            for (int j=0; j<2; j++)
                for(int i=0; i<6; i++)
                {
                    string plik=asortyment[j][(i+strona*2)%6];
                    var model=BraxMiastoAssety.Model(PaczkaElektroniki,plik);
                    if (!model) { Debug.LogWarning("BRAXHORN_MARKET_R1 brak modelu RTV " + plik); continue; }
                    var punkt=new Vector3(front.x,0,front.z)+rot*new Vector3(3.61f+i*.89f,j==0?1f:1.6f,d+znak*.25f-4.8f)*K;
                    float obrot=yaw+(znak>0?0:180);
                    var o=BraxMiastoAssety.Postaw(grupa,model,"RTV półka: "+plik,punkt,obrot,1f,true,false);
                    if (!o) continue;
                    // Zegarki i powerbanki leżą ekranem do góry. Audio stoi w rzeczywistych wymiarach.
                    if (plik=="smartwatch" || plik=="chronograph" || plik.StartsWith("powerbank_"))
                        o.transform.rotation=Quaternion.Euler(-90,obrot,0);
                    var rs=o.GetComponentsInChildren<Renderer>(true);
                    var b=BraxSklepyTowar.GranicePolki(rs,punkt,osX,osZ);
                    if (rs.Length==0 || b.size.x>.78f*K || b.size.y>.53f*K || b.size.z>.345f*K)
                    {
                        Debug.LogWarning("BRAXHORN_MARKET_R1 model nie mieści się na półce: "+plik);
                        Object.DestroyImmediate(o);
                        continue;
                    }
                    o.transform.position-=osX*b.center.x+Vector3.up*b.min.y+osZ*b.center.z;
                    var lod=o.GetComponent<LODGroup>();
                    if (!lod) lod=o.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.008f,rs)});
                    lod.RecalculateBounds();
                    liczba++;
                }
        }
        return liczba;
    }
}
