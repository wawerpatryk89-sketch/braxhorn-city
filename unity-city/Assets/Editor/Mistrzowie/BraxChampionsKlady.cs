using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>THE OWNER'S QUADS (24.11.2026 11:31-11:45: "tu są kłady", "żeby się kręciły, kierownica, żeby się kręciła tak samo",
/// "minimum 4 kłady ... każdy inny kolor"). The encrypted owner pack braxhorn-sklep-klady-01 (unity-tools/mistrzowie/klady/
/// przygotuj_klady.py; staged by install_sklep_modele.py to Assets/Source/Prywatne/Miasto/pojazdy_klady_01) holds each
/// quad cut into a body, four wheels and the handlebar - each part about its own pivot, in real metres, with two far LODs -
/// and the colour maps of six paints. A quad here: the parts under their pivots (a hub per wheel, the front ones the
/// steering knuckles; the bars on their steering axis), the city's PBR material with the paint's colour map, a LODGroup per
/// part, a rigid body, the body's box collider and BraxChampionsKlad (the ride). Without the pack (no KLUCZ) nothing is placed
/// and the build goes on.</summary>
public static class BraxChampionsKlady
{
    public const string Paczka = "pojazdy_klady_01";
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Klady";
    static float K => BraxClaudeOsiedle.K;

    [Serializable] sealed class Lod { public string plik; public int trojkaty; }
    [Serializable] sealed class Czesc { public string nazwa, plik; public float[] pivot; public int trojkaty; public float promien, szerokosc; public float[] os; public Lod[] lody; }
    [Serializable] sealed class Wariant { public string kolor, tekstura; public float farba_udzial; }
    [Serializable] sealed class Model
    {
        public string model, wzor, normal, mr; public float skala, dlugosc, szerokosc, wysokosc, rozstaw_osi, rozstaw_kol;
        public int trojkaty; public float[] siodlo; public Czesc[] czesci; public Wariant[] warianty;
    }
    [Serializable] sealed class Katalog { public string zrodlo, osie; public Model[] modele; }

    /// <summary>Twelve rentals. Six in the building and six on the forecourt.</summary>
    public static readonly (string model, string kolor, string napis)[] Flota =
    {
        ("rancher", "czerwony", "KŁAD · CZERWONY"), ("rancher", "niebieski", "KŁAD · NIEBIESKI"), ("rancher", "bialy", "KŁAD · BIAŁY"),
        ("raptor", "limonkowy", "KŁAD · LIMONKOWY"), ("raptor", "pomaranczowy", "KŁAD · POMARAŃCZOWY"), ("raptor", "fioletowy", "KŁAD · FIOLETOWY"),
        ("apex","amber","APEX · BURSZTYN"), ("apex","frost","APEX · LÓD"), ("apex","red","APEX · KARMIN"),
        ("atlas","petrol","ATLAS · MORSKI"), ("atlas","sand","ATLAS · PIASKOWY"), ("atlas","slate","ATLAS · INDYGO"),
    };
    // the machines (real): the Rancher 263 kg, ~70 km/h, a calm launch, 4x4; the Raptor 700R 190 kg, ~110 km/h, a hard one.
    // + 90 kg of the rider (hondanews.com 2024 FourTrax Rancher; Yamaha Raptor 700R)
    static (float masa, float vMax, float przysp, bool napedAll, float skok) Osiagi(string model) =>
        model == "apex" ? (275f,108f,5.65f,false,.285f) :
        model == "atlas" ? (360f,83f,4.15f,true,.253f) :
        model == "raptor" ? (280f, 105f, 5.2f, false, .26f) : (355f, 75f, 3.4f, true, .21f);

    public static bool Jest => BraxMiastoAssety.Jest(Paczka);
    public static int Postawione;
    static Katalog kat;
    static Katalog Kat()
    {
        if (kat != null) return kat;
        string p = BraxMiastoAssety.Baza + Paczka + "/katalog.json";
        if (!File.Exists(p)) return null;
        kat = JsonUtility.FromJson<Katalog>(File.ReadAllText(p));
        return kat;
    }

    static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();
    static Texture2D Tekstura(string nazwa, string ext)
    {
        string p = BraxMiastoAssety.Baza + Paczka + "/_tekstury/" + nazwa + ext;
        if (!File.Exists(p)) return null;
        var istniejaca = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        if (istniejaca) return istniejaca;
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    // the city's PBR (CityStaticPBR, the sun of every material): the paint's colour map, Tripo's normal map (RGB, glTF's +Y) and
    // its metallic-roughness map as ARM (R = 1: no AO map; G roughness; B metal); both sides (Tripo's thin parts)
    // The two Quad Park models exported in Blender. Six local pivots, three LODs each.
    static bool Parkowy(string id) => id == "apex" || id == "atlas";
    static readonly Dictionary<string,Model> modeleParku = new Dictionary<string,Model>();
    static Model ParkModel(string id, string lakier)
    {
        string wersja=id+"_"+lakier;
        int wariant=lakier=="amber" || lakier=="petrol" ? 0 : lakier=="frost" || lakier=="sand" ? 1 :
                    lakier=="red" || lakier=="slate" ? 2 : throw new InvalidDataException(lakier);
        if (modeleParku.TryGetValue(wersja, out var old) && siatki.TryGetValue(old.czesci[0].plik,out var first) && first) return old;
        bool atlas4x4 = id == "atlas";
        var m = new Model { model=id, wzor="BRAXHORN " + id.ToUpperInvariant(), skala=1f,
            dlugosc=atlas4x4?2.246f:2.022f, szerokosc=atlas4x4?1.325f:1.200f, rozstaw_osi=atlas4x4?1.414f:1.32f, rozstaw_kol=atlas4x4?1.02f:.926f,
            siodlo=new[] {0f,.835f,-.145f}, czesci=new Czesc[6] };
        var names = new[] { "korpus","kierownica","kolo_przod_lewe","kolo_przod_prawe","kolo_tyl_lewe","kolo_tyl_prawe" };
        Directory.CreateDirectory(Folder);
        using(var stream = File.OpenRead("Assets/Source/Mistrzowie/QuadPark/" + id + ".bytes"))
        using(var zip = new System.IO.Compression.DeflateStream(stream,System.IO.Compression.CompressionMode.Decompress))
        using(var br = new BinaryReader(zip))
        {
            if (new string(br.ReadChars(4)) != "BXQ2") throw new InvalidDataException(id);
            for(int part=0;part<6;part++)
            {
                var c = new Czesc { nazwa=names[part], pivot=new[]{br.ReadSingle(),br.ReadSingle(),br.ReadSingle()},
                    promien=atlas4x4 ? .332f : .299f, os=new[]{0f,.998f,-.06f}, lody=new Lod[2] };
                m.czesci[part]=c;
                for(int lod=0;lod<3;lod++)
                {
                    string key="bx_"+(part<2?wersja:id)+"_"+names[part]+"_"+lod;
                    int nv=br.ReadInt32(), ni=br.ReadInt32();
                    if(nv<3 || nv>65534 || ni<3 || ni>180000 || ni%3!=0) throw new InvalidDataException(key);
                    var pos=new Vector3[nv];var normals=new Vector3[nv];var uv=new Vector2[nv];
                    for(int j=0;j<nv;j++)
                    {
                        pos[j]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
                        normals[j]=new Vector3(br.ReadInt16()/32767f,br.ReadInt16()/32767f,br.ReadInt16()/32767f);
                        uv[j]=new Vector2(br.ReadUInt16()/65535f,br.ReadUInt16()/65535f);
                        if(part<2 && uv[j].x>.5f && uv[j].x<.75f && uv[j].y>.5f && uv[j].y<.75f)
                            uv[j].x+=wariant/12f;
                    }
                    var tr=new int[ni];
                    for(int j=0;j<ni;j++) { tr[j]=br.ReadUInt16(); if (tr[j]>=nv) throw new InvalidDataException(key); }
                    if(!siatki.TryGetValue(key,out var wspolna) || !wspolna)
                    {
                    var mesh=new Mesh { name=key, vertices=pos, normals=normals, uv=uv, triangles=tr };
                    mesh.RecalculateBounds();mesh.RecalculateTangents();
                    BraxZapisAssetu.Utworz(mesh,Folder+"/"+key+".asset");
                    siatki[key]=mesh;
                    }
                    if(lod==0){c.plik=key;c.trojkaty=ni/3;}else c.lody[lod-1]=new Lod{plik=key,trojkaty=ni/3};
                }
            }
            if(zip.ReadByte()!=-1) throw new InvalidDataException(id);
        }
        return modeleParku[wersja]=m;
    }

    static readonly Dictionary<string,Texture2D> mapyParku = new Dictionary<string,Texture2D>();

    // One shared trim set. The six paint colours occupy 3 x 2 cells inside tile ten.
    // Move only the paint UVs, leaving the wheels and their mesh assets shared.
    static Texture2D ParkMapa(string plik)
    {
        string id="bx_qp04_"+plik;
        if (mapyParku.TryGetValue(id,out var old) && old) return old;
        const int n=2048;
        var bytes=new byte[n*n*3];
        using(var f=File.OpenRead("Assets/Source/Mistrzowie/QuadPark/"+plik+".bytes"))
        using(var stream=new System.IO.Compression.DeflateStream(f,System.IO.Compression.CompressionMode.Decompress))
        {
            int filled=0;
            while(filled<bytes.Length)
            {
                int count=stream.Read(bytes,filled,bytes.Length-filled);
                if(count==0) throw new InvalidDataException("QP04 short texture "+id);
                filled+=count;
            }
            if(stream.ReadByte()!=-1)throw new InvalidDataException("QP04 long texture "+id);
        }
        var img=new Texture2D(n,n,TextureFormat.RGB24,true,plik!="trim")
        {name=id,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
        img.SetPixelData(bytes,0);
        img.Apply(true,true);
        Directory.CreateDirectory(Out+"/Materials");
        BraxZapisAssetu.Utworz(img,Out+"/Materials/"+id+".asset");
        return mapyParku[id]=img;
    }

    static Material Material(Model m, Wariant w)
    {
        string id = m.model + "_" + w.kolor;
        if (materialy.TryGetValue(id, out var mat) && mat) return mat;
        bool bx = Parkowy(m.model);
        var kolor = bx ? ParkMapa("trim") : Tekstura(w.tekstura, ".jpg");
        var nrm = bx ? ParkMapa("normal") : Tekstura(m.normal, ".jpg");
        var arm = bx ? ParkMapa("arm") : Tekstura(m.mr, ".png");
        if (!kolor || !nrm || !arm) throw new InvalidOperationException("quad maps missing: " + id);
        mat = new Material(Shader.Find(BraxCityMaterials.ShaderName)) { name = "Mistrzowie kład " + id, enableInstancing = true };
        mat.SetTexture("_MainTex", kolor); mat.SetTexture("_BumpMap", nrm); mat.SetTexture("_ARM", arm);
        mat.SetFloat("_NormalEncoding", 0f); mat.SetFloat("_Roughness", 1f); mat.SetFloat("_Metallic", 1f); mat.SetFloat("_UseARMForAO", bx ? 1f : 0f);
        mat.SetFloat("_VertexTint", 0f); mat.SetFloat("_Cull", 0f); mat.SetColor("_Color", Color.white);
        mat.SetVector("_SunDirection", BraxCityMaterials.SunDirection);
        Directory.CreateDirectory(Out + "/Materials");
        string path = Out + "/Materials/klad_" + id + ".mat";
        BraxZapisAssetu.Utworz(mat, path);
        materialy[id] = mat; return mat;
    }

    // a part's mesh from the pack's .glb (glTFast), with tangents (the normal map needs them; a copy if the import has none)
    static readonly Dictionary<string, Mesh> siatki = new Dictionary<string, Mesh>();
    static Mesh Siatka(string plik)
    {
        if (siatki.TryGetValue(plik, out var s) && s) return s;
        var g = BraxMiastoAssety.Model(Paczka, plik);
        var mf = g ? g.GetComponentInChildren<MeshFilter>(true) : null;
        if (!mf || !mf.sharedMesh) throw new InvalidOperationException("quad part missing: " + plik);
        s = mf.sharedMesh;
        if (s.tangents == null || s.tangents.Length != s.vertexCount)
        {
            Directory.CreateDirectory(Folder);
            var kopia = UnityEngine.Object.Instantiate(s); kopia.name = plik; kopia.RecalculateTangents();
            string path = Folder + "/" + plik + ".asset";
            BraxZapisAssetu.Utworz(kopia, path); s = kopia;
        }
        siatki[plik] = s; return s;
    }

    static Vector3 V(float[] a) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

    // a part (its LOD0 and the two far ones) under the pivot t; the meshes are in real metres, x K here
    static int Czesci(Transform t, Czesc c, Material mat, string nazwa)
    {
        var lody = new List<LOD>(); int tri = 0;
        var pliki = new List<string> { c.plik }; if (c.lody != null) pliki.AddRange(c.lody.Select(l => l.plik));
        float[] progi = { .20f, .07f, .012f };                         // the share of the screen's height each LOD holds to
        for (int i = 0; i < pliki.Count; i++)
        {
            var o = new GameObject(nazwa + (i == 0 ? "" : " LOD" + i)); o.transform.SetParent(t, false); o.transform.localScale = Vector3.one * K;
            var mesh = Siatka(pliki[i]); o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = i == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true;
            lody.Add(new LOD(progi[Mathf.Min(i, progi.Length - 1)], new Renderer[] { r }));
            if (i == 0) tri += mesh.triangles.Length / 3;
        }
        if (lody.Count > 1) { var lg = t.gameObject.AddComponent<LODGroup>(); lg.SetLODs(lody.ToArray()); lg.RecalculateBounds(); lg.size = Mathf.Max(lg.size, 1.9f * K); }
        return tri;
    }

    // The two ATV meshes have different bars and footboards. Measure LOD0, in the
    // author's metres, once per model. Only four small child transforms go into the scene.
    static readonly Dictionary<string, Vector3[]> kontakty = new Dictionary<string, Vector3[]>();

    static Vector3 Chwyt(Mesh kierownica, int bok)
    {
        var v = kierownica.vertices;
        float skraj = v.Max(p => bok * p.x);
        var koniec = v.Where(p => bok * p.x > skraj - .095f && bok * p.x < skraj - .025f).ToArray();
        if (koniec.Length == 0) throw new InvalidOperationException("Brak wierzchołków uchwytu " + kierownica.name);
        // The centre of the rubber sleeve's cross-section, independently on each side.
        var b = new Bounds(koniec[0], Vector3.zero);
        foreach (var p in koniec) b.Encapsulate(p);
        return b.center;
    }

    static Vector3 Podest(Mesh korpus, Model model, int bok)
    {
        var v = korpus.vertices; var t = korpus.triangles;
        var fotel = V(model.siodlo);
        float szer = model.szerokosc, baza = model.rozstaw_osi;
        float xCel = bok * szer * .30f, zCel = fotel.z + baza * .12f;
        // Find the exposed upper face directly under a boot between the wheel arches.
        // The broad search also covers the sport ATV's open tubular footrest.
        const int nx = 19, nz = 23;
        var h = new float[nx, nz]; var nachylenie = new float[nx, nz];
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) h[i,j] = float.NegativeInfinity;
        for (int k = 0; k < t.Length; k += 3)
        {
            var a = v[t[k]]; var b = v[t[k+1]]; var c = v[t[k+2]];
            var n = Vector3.Cross(b - a, c - a);
            if (Mathf.Abs(n.y) < 1e-9f) continue;
            float normalY = Mathf.Abs(n.normalized.y);
            float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
            for (int i = 0; i < nx; i++)
            {
                float x = xCel + (i - nx / 2) * .014f;
                if (x < x0 || x > x1) continue;
                for (int j = 0; j < nz; j++)
                {
                    float z = zCel + (j - nz / 2) * .018f;
                    if (z < z0 || z > z1) continue;
                    float u = ((c.z-a.z)*(x-a.x) - (c.x-a.x)*(z-a.z)) / -n.y;
                    float w = ((b.x-a.x)*(z-a.z) - (b.z-a.z)*(x-a.x)) / -n.y;
                    if (u < 0f || w < 0f || u+w > 1f) continue;
                    float y = a.y + u*(b.y-a.y) + w*(c.y-a.y);
                    if (y <= h[i,j]) continue;
                    h[i,j] = y; nachylenie[i,j] = normalY;
                }
            }
        }
        float ocena = float.PositiveInfinity; Vector3 wynik = default;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            float y = h[i,j], pion = nachylenie[i,j];
            if (y < .15f || y > fotel.y - .18f || pion < .6f) continue;
            float dx = (i - nx / 2) * .014f, dz = (j - nz / 2) * .018f;
            float koszt = dx*dx + dz*dz + .014f*(1f-pion);
            if (koszt < ocena) { ocena = koszt; wynik = new Vector3(xCel + dx, y, zCel + dz); }
        }
        if (float.IsInfinity(ocena)) throw new InvalidOperationException("Nie znaleziono powierzchni podestu " + model.model + " bok " + bok);
        return wynik;
    }

    static Transform Punkt(Transform rodzic, string nazwa, Vector3 metry)
    {
        var t = new GameObject(nazwa).transform; t.SetParent(rodzic, false); t.localPosition = metry * K; return t;
    }

    static void Stanowisko(BraxChampionsKlad klad, Model m)
    {
        if (!kontakty.TryGetValue(m.model, out var p))
        {
            var bar = Siatka(m.czesci.First(c => c.nazwa == "kierownica").plik);
            var body = Siatka(m.czesci.First(c => c.nazwa == "korpus").plik);
            p = new[] { Chwyt(bar, -1), Chwyt(bar, 1), Podest(body, m, -1), Podest(body, m, 1) };
            kontakty[m.model] = p;
        }
        klad.chwytL = Punkt(klad.kierownica, "Chwyt lewy", p[0]);
        klad.chwytP = Punkt(klad.kierownica, "Chwyt prawy", p[1]);
        klad.podestL = Punkt(klad.transform, "Podest lewy", p[2]);
        klad.podestP = Punkt(klad.transform, "Podest prawy", p[3]);
    }

    [Serializable] sealed class Pomiar
    {
        public string model;
        public int pozy;
        public Vector3 chwytL, chwytP, podestL, podestP;
        public float bladButowM, bladDloniM, biodraNadSiodlemM = float.MaxValue;
        // 7.12 the same seated (the wheels on the ground): the boots and the hands, the hips' bone over the saddle (least, most)
        public float bladButowSiadM, bladDloniSiadM, biodraSiadMinM = float.MaxValue, biodraSiadMaxM = float.MinValue;
    }
    [Serializable] sealed class RaportPozy { public List<Pomiar> modele = new List<Pomiar>(); }

    // Exercise the same solver as the ride on the owner's actual decrypted meshes and
    // rig. The temporary rig is discarded before saving the scene.
    public static void SprawdzPozycje(BraxGymPlayer gracz, BraxChampionsKlad[] flota)
    {
        if (!gracz || !gracz.visual) return;
        var raport = new RaportPozy();
        var test = new GameObject("Pomiar pozy na quadzie") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var g = test.AddComponent<BraxGymPlayer>();
            g.visual = UnityEngine.Object.Instantiate(gracz.visual, test.transform, false);
            var animator = g.visual.GetComponentInChildren<Animation>(true);
            var idle = animator.GetClip("Idle");
            var kosci = g.visual.GetComponentsInChildren<Transform>(true);
            var poz = kosci.Select(t => t.localPosition).ToArray();
            var obr = kosci.Select(t => t.localRotation).ToArray();
            void Odtworz(float czas)
            {
                for (int i = 0; i < kosci.Length; i++) { kosci[i].localPosition = poz[i]; kosci[i].localRotation = obr[i]; }
                idle.SampleAnimation(animator.gameObject, czas);
            }
            Transform Kosc(string nazwa) => kosci.First(t => t.name.EndsWith(nazwa, StringComparison.Ordinal));
            var stopy = new[] { Kosc("LeftFoot"), Kosc("RightFoot") };
            var rece = new[] { Kosc("LeftHand"), Kosc("RightHand") };
            var palce = new[] { Kosc("LeftHandMiddle1"), Kosc("RightHandMiddle1") };
            var biodra = Kosc("Hips");
            var poza = BraxPose.Get(g);
            foreach (var klad in flota.Where(k => k && !k.tylkoRywal).GroupBy(k => (k.naprzod4x4,k.vMaxKmh)).Select(w => w.First()))
            {
                var korzen = klad.transform; var podesty = new[] { klad.podestL, klad.podestP };
                var chwyty = new[] { klad.chwytL, klad.chwytP };
                var p = new Pomiar { model = klad.nazwa.StartsWith("APEX") ? "apex" : klad.nazwa.StartsWith("ATLAS") ? "atlas" : klad.naprzod4x4 ? "rancher" : "raptor" };
                Vector3 Lokalnie(Transform t) => korzen.InverseTransformPoint(t.position) / klad.K;
                p.podestL = Lokalnie(podesty[0]); p.podestP = Lokalnie(podesty[1]);
                p.chwytL = Lokalnie(chwyty[0]); p.chwytP = Lokalnie(chwyty[1]);
                test.transform.SetPositionAndRotation((podesty[0].position + podesty[1].position)*.5f, korzen.rotation);
                Odtworz(0f);
                poza.Set(BraxPose.Mode.Klad, korzen); poza.SetGrips(chwyty[0], chwyty[1]);
                poza.StopyNaPodestach(podesty[0], podesty[1]);
                var kostki = stopy.Select(k => Mathf.Max(0f, Vector3.Dot(k.position - test.transform.position, korzen.up))).ToArray();
                var bar = klad.kierownica; var start = bar.localRotation;
                try
                {
                    foreach (float skret in new[] { -klad.maxSkret, 0f, klad.maxSkret })
                    {
                        bar.localRotation = Quaternion.AngleAxis(skret*.9f, klad.osKierownicy) * start;
                        foreach (float faza in new[] { 0f, .25f, .50f, .75f })
                        {
                            // 7.12 seated on the saddle (the ride on the ground) ...
                            Odtworz(idle.length * faza);
                            poza.SiodloKlada(klad.siodlo);
                            poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 0f);
                            for (int bok = 0; bok < 2; bok++)
                            {
                                var podeszwaS = stopy[bok].position - korzen.up*kostki[bok];
                                var dlonS = Vector3.Lerp(rece[bok].position, palce[bok].position, .8f);
                                p.bladButowSiadM = Mathf.Max(p.bladButowSiadM, Vector3.Distance(podeszwaS, podesty[bok].position) / klad.K);
                                p.bladDloniSiadM = Mathf.Max(p.bladDloniSiadM, Vector3.Distance(dlonS, chwyty[bok].position) / klad.K);
                            }
                            float nadSiodlem = Vector3.Dot(biodra.position - klad.siodlo.position, korzen.up) / klad.K;
                            p.biodraSiadMinM = Mathf.Min(p.biodraSiadMinM, nadSiodlem); p.biodraSiadMaxM = Mathf.Max(p.biodraSiadMaxM, nadSiodlem);
                            // ... and up on the footboards (a jump): the saddle known, the wheels off the ground
                            Odtworz(idle.length * faza);
                            poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 1f);
                            for (int bok = 0; bok < 2; bok++)
                            {
                                var podeszwa = stopy[bok].position - korzen.up*kostki[bok];
                                var dlon = Vector3.Lerp(rece[bok].position, palce[bok].position, .8f);
                                p.bladButowM = Mathf.Max(p.bladButowM, Vector3.Distance(podeszwa, podesty[bok].position) / klad.K);
                                p.bladDloniM = Mathf.Max(p.bladDloniM, Vector3.Distance(dlon, chwyty[bok].position) / klad.K);
                            }
                            p.biodraNadSiodlemM = Mathf.Min(p.biodraNadSiodlemM,
                                Vector3.Dot(biodra.position - klad.siodlo.position, korzen.up) / klad.K);
                            p.pozy++;
                        }
                    }
                }
                finally { bar.localRotation = start; }
                raport.modele.Add(p);
                if (p.bladButowM > .025f || p.bladDloniM > .035f || p.biodraNadSiodlemM < .15f)
                    BraxBuildQuality.Warn("POZYCJA_QUADA " + JsonUtility.ToJson(p));
                // seated: the boots on the footboards, the hands on the grips, the hips' bone 5-22 cm over the seat's top
                if (p.bladButowSiadM > .03f || p.bladDloniSiadM > .04f || p.biodraSiadMinM < .05f || p.biodraSiadMaxM > .22f)
                    BraxBuildQuality.Warn("DO POPRAWKI POZYCJA_QUADA_SIAD " + JsonUtility.ToJson(p));
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(test); }
        var folder = Path.GetFullPath("../mistrzowie-evidence"); Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "quad-rider-contacts.json"), JsonUtility.ToJson(raport, true));
    }

    /// <summary>One quad at p (its wheels on the ground), facing yaw; null without the pack.</summary>
    public static GameObject Postaw(Transform parent, string model, string kolor, string napis, Vector3 p, float yaw,
                                    BraxChampionsTorCzas tor = null, AudioClip wolne = null, AudioClip jazda = null, int numerRywala = 0)
    {
        bool bx = Parkowy(model);
        if (!bx && !Jest) { BraxMiastoAssety.Log("kład " + model + " " + kolor + ": brak paczki " + Paczka + " (KLUCZ w CI) - miejsce zostaje puste"); return null; }
        var m = bx ? ParkModel(model,kolor) : Kat()?.modele?.FirstOrDefault(x => x.model == model);
        var w = bx ? new Wariant { kolor=kolor } : m?.warianty?.FirstOrDefault(x => x.kolor == kolor);
        if (m == null || w == null) throw new InvalidOperationException("quad not in the pack's catalogue: " + model + " " + kolor);
        int nr = numerRywala == 0 ? Array.FindIndex(Flota, f => f.model == model && f.kolor == kolor) + 1
            : numerRywala == 11 ? 13 : numerRywala == 27 ? 14 : numerRywala == 5 ? 15 : numerRywala == 63 ? 16 : 0;
        if (nr < 1 || nr > 16) throw new InvalidDataException("QP audio ID: " + napis);
        string sciezka = "Assets/Source/Mistrzowie/Audio/Klad/qp_" + nr.ToString("D2") + "_";
        wolne = AssetDatabase.LoadAssetAtPath<AudioClip>(sciezka + "idle.ogg");
        jazda = AssetDatabase.LoadAssetAtPath<AudioClip>(sciezka + "drive.ogg");
        if (!wolne || !jazda) throw new InvalidDataException("BRAX_KLAD_AUDIO_BRAK " + sciezka);
        var mat = Material(m, w);
        var root = new GameObject("KŁAD | " + napis + " | " + m.wzor);
        root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        var klad = root.AddComponent<BraxChampionsKlad>();
        klad.numerParku = nr;
        klad.modelParku = model.ToUpperInvariant();
        klad.nazwa = napis; klad.K = K; klad.tor = tor; klad.KonfigurujDzwiek(wolne, jazda);
        int tri = 0;
        string[] kola = { "kolo_przod_lewe", "kolo_przod_prawe", "kolo_tyl_lewe", "kolo_tyl_prawe" };
        foreach (var c in m.czesci)
        {
            int ki = Array.IndexOf(kola, c.nazwa);
            if (ki >= 0)
            {
                // the hub (rides the suspension; the front ones steer) and the wheel spinning in it
                var piasta = new GameObject("piasta " + c.nazwa).transform; piasta.SetParent(root.transform, false);
                piasta.localPosition = V(c.pivot) * K;
                var kolo = new GameObject("koło " + c.nazwa).transform; kolo.SetParent(piasta, false);
                tri += Czesci(kolo, c, mat, c.plik);
                klad.piasty[ki] = piasta; klad.kola[ki] = kolo; klad.spoczynek[ki] = piasta.localPosition;
                if (ki == 0) klad.promien = c.promien;
            }
            else if (c.nazwa == "kierownica")
            {
                var os = new GameObject("kierownica (oś skrętu)").transform; os.SetParent(root.transform, false);
                os.localPosition = V(c.pivot) * K;
                tri += Czesci(os, c, mat, c.plik);
                klad.kierownica = os; klad.kierownicaSpoczynek = Quaternion.identity;
                klad.osKierownicy = V(c.os).sqrMagnitude > .5f ? V(c.os).normalized : Vector3.up;
            }
            else
            {
                var korpus = new GameObject("korpus").transform; korpus.SetParent(root.transform, false);
                tri += Czesci(korpus, c, mat, c.plik);
            }
        }
        var siodlo = new GameObject("siodło").transform; siodlo.SetParent(root.transform, false); siodlo.localPosition = V(m.siodlo) * K;
        klad.siodlo = siodlo;
        if (bx)
        {
            klad.chwytL = Punkt(klad.kierownica,"Chwyt lewy",new Vector3(-.342f,.091f,-.062f));
            klad.chwytP = Punkt(klad.kierownica,"Chwyt prawy",new Vector3(.342f,.091f,-.062f));
            klad.podestL = Punkt(klad.transform,"Podest lewy",new Vector3(-.342f,.328f,.013f));
            klad.podestP = Punkt(klad.transform,"Podest prawy",new Vector3(.342f,.328f,.013f));
        }
        else Stanowisko(klad, m);
        // the body's box: between the wheels, from the footrests to the seat (the wheels are the rays)
        var kol = new GameObject("kolizja korpusu"); kol.transform.SetParent(root.transform, false);
        var box = kol.AddComponent<BoxCollider>();
        float yb = klad.promien * .75f, yt = m.siodlo[1] + .05f;
        box.center = new Vector3(0f, (yb + yt) * .5f, 0f) * K;
        box.size = new Vector3(m.szerokosc * .62f, yt - yb, m.dlugosc * .92f) * K;
        klad.korpus = box;
        var o = Osiagi(model);
        klad.masa = o.masa; klad.vMaxKmh = o.vMax; klad.przyspieszenie = o.przysp; klad.naprzod4x4 = o.napedAll; klad.skok = o.skok;
        var rb = root.AddComponent<Rigidbody>(); rb.mass = o.masa; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
        Postawione++;
        Debug.Log("MISTRZOWIE_KLAD " + napis + " " + m.wzor + " tri=" + tri + " wheelbase=" + m.rozstaw_osi.ToString("F2") + "m R=" + klad.promien.ToString("F3") + "m at " + p);
        return root;
    }

    /// <summary>A rival of the race (owner 24.11 12:57: "wyścig z rywalami"): one of the owner's quads in its paint with
    /// the AI's hands (BraxChampionsKladRywal), parked at p; never the player's.</summary>
    static void Zawodnik(BraxChampionsKlad q,int nr)
    {
        string klucz="mx_"+nr, plik="Assets/Source/Mistrzowie/QuadPark/MX/"+nr;
        if (!File.Exists(plik+".bytes")) throw new FileNotFoundException("Quad Park: brakuje prywatnego modelu "+nr,plik);
        using var fs=File.OpenRead(plik+".bytes");
        using var zip=new System.IO.Compression.GZipStream(fs,System.IO.Compression.CompressionMode.Decompress);
        using var br=new BinaryReader(zip);
        if(br.ReadInt32()!=0x514d5833)throw new InvalidDataException(plik);
        int n=br.ReadInt32(),frames=br.ReadInt32(),nv=br.ReadInt32(),ni=br.ReadInt32();
        if(n!=66 || frames!=85 || nv<1 || nv>65534 || ni<3 || ni>210000 || ni%3!=0)throw new InvalidDataException(plik);
        Vector3 Vec()=>new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        var root=new GameObject("Klub MX #"+nr);
        root.transform.SetParent(q.transform,false);root.transform.localScale=Vector3.one*q.K;
        var akt=root.AddComponent<BraxChampionsMX>();akt.maszyna=q;
        var bones=akt.kosci=new Transform[n];var bp=new Matrix4x4[n];akt.grupa=new int[n];
        for(int i=0;i<n;i++)
        {
            string nazwa=br.ReadString();var t=new GameObject(nazwa).transform;
            t.SetParent(root.transform,false);t.localPosition=Vec();bones[i]=t;
            bp[i]=Matrix4x4.Translate(-t.localPosition);
            if(nazwa=="Head")akt.glowa=i;
            if(nazwa=="MX_Helmet")akt.kask=i;
            int znak=nazwa.StartsWith("Left")?-1:1;
            akt.grupa[i]=znak*(nazwa.Contains("Hand")?1:nazwa.Contains("ForeArm")?2:
                nazwa.Contains("Foot")||nazwa.Contains("Toe")?3:nazwa.EndsWith("UpLeg")||nazwa=="Hips"?5:nazwa.EndsWith("Leg")?4:0);
        }
        var vs=new Vector3[nv];var normals=new Vector3[nv];var uv=new Vector2[nv];var weights=new BoneWeight[nv];var idx=new int[ni];
        for(int i=0;i<nv;i++)
        {
            vs[i]=Vec();normals[i]=Vec();uv[i]=new Vector2(br.ReadSingle(),br.ReadSingle());
            weights[i]=new BoneWeight { boneIndex0=br.ReadByte(), boneIndex1=br.ReadByte(), boneIndex2=br.ReadByte(),boneIndex3=br.ReadByte(),
                weight0=br.ReadSingle(), weight1=br.ReadSingle(),weight2=br.ReadSingle(),weight3=br.ReadSingle() };
        }
        for(int j=0;j<ni;j++)idx[j]=br.ReadUInt16();
        akt.pozycje=new Vector3[n*frames];akt.obroty=new Quaternion[n*frames];
        for(int i=0;i<n*frames;i++)
        {
            akt.pozycje[i]=Vec();akt.obroty[i]=new Quaternion(br.ReadSingle(),br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        }
        if(zip.ReadByte()!=-1)throw new InvalidDataException(plik);
        var mesh=new Mesh{name=klucz,vertices=vs,normals=normals,uv=uv,triangles=idx,boneWeights=weights,bindposes=bp};
        mesh.RecalculateBounds();mesh.RecalculateTangents();
        Directory.CreateDirectory(Folder);BraxZapisAssetu.Utworz(mesh,Folder+"/"+klucz+".asset");
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(plik+".jpg");
        if(!tex) throw new InvalidDataException("Brak tekstury "+plik);
        var mat=new Material(Shader.Find(BraxCityMaterials.ShaderName)){name=klucz};
        mat.SetTexture("_MainTex",tex);mat.SetFloat("_VertexTint",0);mat.SetFloat("_Cull",0);
        mat.SetTexture("_BumpMap",ParkMapa("mxnormal"));mat.SetTexture("_ARM",ParkMapa("mxarm"));
        mat.SetFloat("_NormalEncoding",0f);mat.SetFloat("_UseARMForAO",1f);
        mat.SetFloat("_Roughness",1f);mat.SetFloat("_Metallic",1f);mat.SetColor("_Color",Color.white);
        mat.SetVector("_SunDirection",BraxCityMaterials.SunDirection);
        BraxZapisAssetu.Utworz(mat,Out+"/Materials/"+klucz+".mat");
        var skin=akt.siatka=root.AddComponent<SkinnedMeshRenderer>();
        skin.bones=bones;skin.rootBone=root.transform;skin.sharedMesh=mesh;skin.sharedMaterial=mat;
        skin.quality=SkinQuality.Bone4;skin.localBounds=new Bounds(new Vector3(0,1.22f,0),new Vector3(1.65f,2.52f,1.84f));
    }


    public static BraxChampionsKladRywal PostawRywala(Transform parent, string model, string kolor, string imie, int numer, Vector3 p, float yaw,
                                                     Color stroj, Color akcent, float umiejetnosc, float pas, AudioClip wolne = null, AudioClip jazda = null)
    {
        var root = Postaw(parent, model, kolor, "RYWAL · " + imie + " #" + numer, p, yaw, null, wolne, jazda, numer);
        if (!root) return null;
        root.GetComponent<BraxChampionsKlad>().tylkoRywal = true;
        Zawodnik(root.GetComponent<BraxChampionsKlad>(),numer);
        var r = root.AddComponent<BraxChampionsKladRywal>();
        r.imie = imie; r.numer = numer; r.umiejetnosc = umiejetnosc; r.pas = pas;
        var f = Flota.FirstOrDefault(x => x.kolor == kolor);                // the paint's name as the fleet's labels say it
        r.kolor = f.napis != null ? f.napis.Substring(f.napis.LastIndexOf('·') + 1).Trim() : kolor.ToUpperInvariant();
        r.parking = p; r.parkingObrot = Quaternion.Euler(0f, yaw, 0f);
        var m = Kat()?.modele?.FirstOrDefault(x => x.model == model);
        if (m != null && m.rozstaw_osi > .5f) r.rozstawOsi = m.rozstaw_osi;
        return r;
    }
}
