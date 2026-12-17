using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// OBÓZ — nowe części (właściciel 30.11.2026, 23:18–23:31): trzy areny (klatka pod wiatą, ring w hali, arena leśna),
/// plac 9 zadań przy bieżni, płot dookoła byka na rondzie, wojskowe wnętrza domków.
///
/// Geometrię liczy unity-tools/oboz/nowe/oboz_nowe.py (python3 oboz_nowe.py gen gra gen/srednie.json) i zapisuje
/// gen/czesci/&lt;część&gt;.bin (format BYD2 z MIASTA R1: nagłówek JSON z paletą + siatki część × materiał, metry obozu
/// przed K). Ten plik tylko wczytuje, mnoży przez K jak P() w BraxObozEnvironment, robi materiały z tekstur Poly Haven
/// (pobiera je pobierz_do_unity.py w CI) z barwą z palety, kolizje, napisy stanowisk i modele z biblioteki właściciela.
/// Podgląd tych samych trójkątów: unity-tools/oboz/nowe/podglad.html.
///
/// Arena 1 stoi w miejscu dzisiejszego oktagonu (0, −5) — zamiana tylko po zgodzie właściciela (AGENTS: nic nie usuwamy
/// bez listy i akceptacji), stąd Arena1ZamiastOktagonu. Wnętrza domków: decyzja właściciela, czy zastępują jego łóżka,
/// szafki i aneks, czy tylko je uzupełniają — do tego czasu DomkiWojskowe = false.
/// </summary>
public static class BraxObozNowe
{
    public static readonly bool Arena1ZamiastOktagonu = false;
    public static readonly bool DomkiWojskowe = false;
    // 1.12 wieczór: „szyldy” — tablice premium dawnej części obozu (wjazd PRZYJAZDY, 100 M, 7 stanowisk) zamiast
    // drewnianych tablic BraxObozCampus.Sign() (właściciel: „ten znak … nie możesz zrobić bardziej premium?”).
    public static readonly string[] CzesciDomyslne = { "byk", "arena2", "arena3", "zadania", "szyldy" };

    const float K = BraxObozBagAssembly.K;
    const float PodwyzszenieLiny = 2.7f; // original attachment 5.4 m -> 8.1 m
    const string Gen = "unity-tools/oboz/nowe/gen/";
    const string Tekstury = "Assets/Source/Public/Oboz/nowe/";
    const string Wyjscie = "Assets/PlayableGenerated/Oboz/Environment/Nowe";
    static readonly HashSet<string> BezKolizji = new HashSet<string> { "flaga_bordo", "szyba", "koc_wojskowy", "lampa_klosz", "dywan_bordo" };

    [Serializable] public class Mat { public string tex; public float m; public float[] kol; public float[] tint; public float szorst; public float metal; public string alfa; public float przezr; public float emisja; }

    static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();

    static string Plik(string rel)
    {
        foreach (var p in new[] { rel, "../" + rel }) if (File.Exists(p)) return p;
        return null;
    }

    /// <summary>Wszystkie części włączone flagami. Każda osobno: błąd jednej nie zatrzymuje reszty (jak Optional).</summary>
    public static void Buduj(Transform root)
    {
        var czesci = new List<string>(CzesciDomyslne);
        if (Arena1ZamiastOktagonu) czesci.Insert(1, "arena1");
        if (DomkiWojskowe) czesci.Add("domki");
        if (!AssetDatabase.IsValidFolder(Wyjscie)) { Directory.CreateDirectory(Wyjscie); AssetDatabase.Refresh(); }
        foreach (var c in czesci)
        {
            try { Czesc(root, c); }
            catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: część " + c + " pominięta — " + e); }
        }
        try { Modele(root, czesci); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: modele biblioteki — " + e); }
        try { Napisy(root, czesci); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: napisy stanowisk — " + e); }
        try { Drabinka(root); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: drabinka turnieju — " + e); }
        try { Sceny(root); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: trening na łapach / wspinaczka — " + e); }
        try { Gracz(root); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: panel zawodnika / sen w domkach — " + e); }
    }

    /// <summary>Panel zawodnika (statystyki, energia, ciosy) i „ŚPIJ” w środku każdego domku.</summary>
    static void Gracz(Transform root)
    {
        var t = new GameObject("OBÓZ NOWE · zawodnik").transform;
        t.SetParent(root, false);
        t.gameObject.AddComponent<BraxStatystykiHud>();
        foreach (var d in BraxObozCampusLayout.Domki)
        {
            var go = new GameObject("Sen · " + d.nazwa);
            go.transform.SetParent(t, false);
            go.transform.position = new Vector3(d.x, 0f, d.z) * K;
            go.AddComponent<BraxObozSen>().promien = 2.7f * K;     // wnętrze 5,8 × 7,8 m: tylko w środku, nie pod ścianą z zewnątrz
        }
    }

    static string Tekst(BinaryReader r) { int n = r.ReadInt32(); return Encoding.UTF8.GetString(r.ReadBytes(n)); }

    public static Transform Czesc(Transform root, string nazwa)
    {
        string plik = Plik(Gen + "czesci/" + nazwa + ".bin");
        if (plik == null) throw new FileNotFoundException("Brak " + Gen + "czesci/" + nazwa + ".bin");
        var t = new GameObject("OBÓZ NOWE · " + nazwa).transform;
        t.SetParent(root, false);
        try { Wczytaj(t, plik, nazwa); if(nazwa=="arena2")DodajSprezysteLinyHali(t); }
        catch { UnityEngine.Object.DestroyImmediate(t.gameObject); throw; }     // pół-zbudowana część znika w całości
        return t;
    }

    static void Wczytaj(Transform t, string plik, string nazwa)
    {
        using (var f = File.OpenRead(plik))
        using (var gz = new GZipStream(f, CompressionMode.Decompress))
        using (var r = new BinaryReader(gz))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BYD2") throw new InvalidDataException("Inny format: " + plik);
            int nh = r.ReadInt32();
            var naglowek = Encoding.UTF8.GetString(r.ReadBytes(nh));
            var pal = Paleta(naglowek);
            int n = r.ReadInt32(); int tri = 0;
            for (int i = 0; i < n; i++)
            {
                string grupa = Tekst(r), mat = Tekst(r);
                int nv = r.ReadInt32(), ni = r.ReadInt32();
                var v = new Vector3[nv]; var no = new Vector3[nv]; var ta = new Vector4[nv]; var uv = new Vector2[nv]; var uv1 = new Vector2[nv];
                for (int k = 0; k < nv; k++)
                {
                    v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) * K;
                    no[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    ta[k] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    uv1[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                var idx = new int[ni];
                for (int k = 0; k < ni; k++) idx[k] = (int)r.ReadUInt32();
                // Starszy zapis BYD2 łączy mały proceduralny puchar z innymi
                // mosiężnymi detalami. Usuń tylko jego zmierzony obrys; nowy
                // puchar jest oryginalnym GLB właściciela na osobnym postumencie.
                if(nazwa=="arena2"&&mat=="mosiadz")
                {
                    bool OldCup(Vector3 vertex)
                    {
                        var p=vertex/K;
                        return p.x>=44.95f&&p.x<=45.25f&&p.y>=.915f&&p.y<=1.30f&&p.z>=-79.35f&&p.z<=-79.05f;
                    }
                    var keep=new List<int>();
                    for(int k=0;k+2<idx.Length;k+=3)
                    {
                        if(OldCup(v[idx[k]])&&OldCup(v[idx[k+1]])&&OldCup(v[idx[k+2]]))continue;
                        keep.Add(idx[k]);keep.Add(idx[k+1]);keep.Add(idx[k+2]);
                    }
                    if(keep.Count!=idx.Length)
                    {
                        int removed=(idx.Length-keep.Count)/3;
                        var used=keep.Distinct().OrderBy(k=>k).ToArray();
                        var remap=new int[v.Length];for(int k=0;k<used.Length;k++)remap[used[k]]=k;
                        v=used.Select(k=>v[k]).ToArray();no=used.Select(k=>no[k]).ToArray();
                        ta=used.Select(k=>ta[k]).ToArray();uv=used.Select(k=>uv[k]).ToArray();uv1=used.Select(k=>uv1[k]).ToArray();
                        idx=keep.Select(k=>remap[k]).ToArray();nv=v.Length;ni=idx.Length;
                        Debug.Log("BRAXHORN_OBOZ_PUCHAR usunięto dawną atrapę trójkąty="+removed);
                        if(ni==0)continue;
                    }
                }
                // The old BYD2 includes a separate horizontal slip-line under all
                // three hanging bags. Remove its triangles AND unused vertices before
                // constructing either the renderer or the MeshCollider.
                if (nazwa == "zadania" && grupa.StartsWith("zadania#", StringComparison.Ordinal) &&
                    (mat == "lina" || mat == "skora_czerwona"))
                {
                    int removed = UsunLinePodGruszkami(ref v, ref no, ref ta, ref uv, ref uv1, ref idx);
                    if (removed > 0) Debug.Log("BRAXHORN_OBOZ usunieto fizycznie line pod gruszkami: " + mat + " trojkaty=" + removed);
                    nv = v.Length; ni = idx.Length;
                    if (ni == 0) continue;
                }
                // The committed BYD2 is a combined yard mesh. Raise only the
                // original two-rope stand at (52,-30), BEFORE mesh and collision
                // creation. The lower ends, cross sections and all other stations stay.
                if (nazwa == "zadania" && grupa.StartsWith("zadania#", StringComparison.Ordinal))
                {
                    int moved = PodniesStojakLiny(v, mat);
                    if (moved > 0) Debug.Log("BRAXHORN_OBOZ_LINA stojak +2.7m " + mat + " vertices=" + moved);
                }
                if(nazwa=="arena2"&&(mat=="skora_biala"||mat=="skora_czerwona"))
                {
                    int before=idx.Length;var keep=new List<int>(before);
                    for(int k=0;k+2<idx.Length;k+=3)
                    {
                        if(TrojkatLinyHali(v[idx[k]],v[idx[k+1]],v[idx[k+2]]))continue;
                        keep.Add(idx[k]);keep.Add(idx[k+1]);keep.Add(idx[k+2]);
                    }
                    idx=keep.ToArray();ni=idx.Length;
                    if(before!=ni)Debug.Log("BRAXHORN_OBOZ_RING usuniete sztywne trojkaty "+(before-ni)/3);
                    if(ni==0)continue;
                }
                tri += ni / 3;
                var mesh = new Mesh { name = "Obóz nowe · " + grupa + " · " + mat };
                if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = v; mesh.normals = no; mesh.tangents = ta; mesh.uv = uv; mesh.uv2 = uv1;
                mesh.triangles = idx; mesh.RecalculateBounds();
                mesh = BraxObozStableMesh.Save(mesh);
                var go = new GameObject(grupa + " · " + mat);
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                pal.TryGetValue(mat, out var d);
                mr.sharedMaterial = Material(mat, d);
                if(nazwa=="arena2"&&mat=="lampa_klosz")
                {
                    // Cztery skrajne klosze ramy turniejowej. Potwierdź położenie
                    // na rzeczywistych narożnikach dyfuzora w archiwum BYD2.
                    foreach(float x in new[]{41.2f,46.8f})foreach(float z in new[]{-78.667f,-69.333f})
                    {
                        var rog=new Vector3(x+.19f,3.555f,z+.14f)*K;
                        if(!Array.Exists(v,p=>(p-rog).sqrMagnitude<.0001f*K*K))
                        {BraxBuildQuality.Warn("OBÓZ brak klosza hali przy "+rog);continue;}
                        var sw=new GameObject("Światło ramy turniejowej").transform;
                        sw.SetParent(go.transform,false);sw.localPosition=new Vector3(x,3.45f,z)*K;
                        var lamp=sw.gameObject.AddComponent<Light>();
                        lamp.type=LightType.Point;lamp.color=Color.white;lamp.enabled=false;
                        lamp.useColorTemperature=true;lamp.colorTemperature=4000f;lamp.intensity=1.7f;lamp.range=10f*K;
                        lamp.shadows=LightShadows.None;lamp.renderMode=LightRenderMode.ForceVertex;
                        var gate=sw.gameObject.AddComponent<BraxObozLocalLight>();
                        gate.source=lamp;gate.mocNominalna=lamp.intensity;
                    }
                }
                if (mat == "siatka_klatki" || mat == "szyba") mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // sprzęt ruchomy (łapy, które Nyxa bierze ze stojaka): bez kolizji i bez statycznego łączenia siatek
                bool ruchomy = grupa.StartsWith("sprzet_", StringComparison.Ordinal);
                bool ladunek = grupa.StartsWith("sprzet_bal_treningowy#", StringComparison.Ordinal) ||
                    grupa.StartsWith("sprzet_worek_treningowy#", StringComparison.Ordinal);
                if (!BezKolizji.Contains(mat) && (!ruchomy || ladunek)) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                bool przezroczysty = mat == "siatka_klatki" || mat == "szyba";      // siatka i szyba niczego nie zasłaniają
                if (!ruchomy)
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                        (przezroczysty ? (StaticEditorFlags)0 : StaticEditorFlags.OccluderStatic));
            }
            Debug.Log("BRAXHORN_OBOZ_NOWE czesc=" + nazwa + " siatki=" + n + " trojkaty=" + tri);
        }
    }

    // Original ring generator: A2=(44,0,-74), half axis=3.10,
    // floor=.15, deck=1.0, original rope radius=.028 metres.
    static bool TrojkatLinyHali(Vector3 va,Vector3 vb,Vector3 vc)
    {
        Vector3 c=new Vector3(44f,0f,-74f);
        Vector3 a=va/K-c,b=vb/K-c,d=vc/K-c;
        foreach(Vector3 axis in new[]{Vector3.right,Vector3.forward})
        foreach(float sign in new[]{-1f,1f})
        {
            Vector3 side=Vector3.Cross(Vector3.up,axis)*sign;
            bool OnSide(Vector3 p)=>Mathf.Abs(Vector3.Dot(p,side)-3.10f)<.041f;
            if(!OnSide(a)||!OnSide(b)||!OnSide(d))continue;
            float min=Mathf.Min(Vector3.Dot(a,axis),Vector3.Dot(b,axis),Vector3.Dot(d,axis));
            float max=Mathf.Max(Vector3.Dot(a,axis),Vector3.Dot(b,axis),Vector3.Dot(d,axis));
            if(max-min>5.9f)
                foreach(float y in new[]{1.60f,1.95f,2.30f,2.65f})
                    if(Mathf.Abs(a.y-y)<.032f&&Mathf.Abs(b.y-y)<.032f&&Mathf.Abs(d.y-y)<.032f)return true;
            if(min>=-.036f&&max<=.036f&&Mathf.Min(a.y,b.y,d.y)>=1.56f&&Mathf.Max(a.y,b.y,d.y)<=2.68f)return true;
        }
        return false;
    }
    static void DodajSprezysteLinyHali(Transform t)
    {
        Vector3 c = new Vector3(44f, 0f, -74f) * K;
        Material white = materialy["skora_biala"], red = materialy["skora_czerwona"];
        const float polWejscia = .65f;
        void Odcinek(Vector3 axis, Vector3 side, float od, float do_, bool lacznik)
        {
            Vector3 center = c + side * (3.10f * K);
            var go = new GameObject("ARENA 2 · sprężyste liny"); go.transform.SetParent(t, false);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { white, red };
            var line = go.AddComponent<BraxLina>();
            line.a = center + axis * (od * K); line.b = center + axis * (do_ * K);
            line.wysokosci = new[] { 1.60f * K, 1.95f * K, 2.30f * K, 2.65f * K };
            line.naZewnatrz = side; line.promien = .028f * K; line.maksUgiecie = .20f * K;
            line.oboz = true; line.czerwonyWierzch = true; line.srodkowyLacznik = lacznik; line.szerokoscLacznika = .07f * K;
            line.Zbuduj();
            var filter = go.GetComponent<MeshFilter>(); filter.sharedMesh = BraxObozStableMesh.Save(filter.sharedMesh);
            var guard = new GameObject("ARENA 2 · ogranicznik za liną"); guard.transform.SetParent(t, false);
            guard.transform.position = center + axis * ((od + do_) * .5f * K) + side * (.20f * K) + Vector3.up * (2.20f * K);
            guard.transform.rotation = Quaternion.LookRotation(axis);
            guard.AddComponent<BoxCollider>().size = new Vector3(.10f, 2.1f, do_ - od) * K;
        }
        foreach (Vector3 axis in new[] { Vector3.right, Vector3.forward })
        foreach (float sign in new[] { -1f, 1f })
        {
            Vector3 side = Vector3.Cross(Vector3.up, axis) * sign;
            if (Vector3.Dot(side, Vector3.forward) > .9f)
            {
                // The north stair is centred at x=44. The middle segment now
                // opens visibly; the two stationary rope sections retain theirs.
                Odcinek(axis, side, -3.10f, -polWejscia, false);
                Odcinek(axis, side, polWejscia, 3.10f, false);
            }
            else Odcinek(axis, side, -3.10f, 3.10f, true);
        }
        var entry = new GameObject("ARENA 2 · rzeczywiste wejście po północnych schodach");
        entry.transform.SetParent(t, false); entry.transform.position = c;
        var wejscie = entry.AddComponent<BraxObozWejscieRingu>();
        Transform Punkt(string nazwa, Vector3 local)
        { var go = new GameObject(nazwa); go.transform.SetParent(entry.transform, false); go.transform.localPosition = local * K; return go.transform; }
        wejscie.przed = Punkt("WEJŚCIE NPC · dół schodów", new Vector3(0f, .15f, 5.25f));
        wejscie.za = Punkt("WEJŚCIE NPC · za otwartymi linami", new Vector3(0f, 1.15f, 2.35f));
        wejscie.skrzydlo = Punkt("Ruchoma furtka lin · zachowany wygląd zamknięty", new Vector3(-polWejscia, 0f, 3.10f));
        for (int i = 0; i < 4; i++)
        {
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder); rope.name = "Otwierany odcinek liny " + (i + 1);
            rope.transform.SetParent(wejscie.skrzydlo, false);
            rope.transform.localPosition = new Vector3(polWejscia, 1.60f + .35f * i, 0f) * K;
            rope.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            rope.transform.localScale = new Vector3(.056f, polWejscia, .056f) * K;
            rope.GetComponent<Renderer>().sharedMaterial = i == 3 ? red : white;
        }
        var strap = GameObject.CreatePrimitive(PrimitiveType.Cube); strap.name = "Oryginalny środkowy łącznik otwieranych lin";
        strap.transform.SetParent(wejscie.skrzydlo, false); strap.transform.localPosition = new Vector3(polWejscia, 2.12f, 0f) * K;
        strap.transform.localScale = new Vector3(.07f, 1.1f, .07f) * K; strap.GetComponent<Renderer>().sharedMaterial = white;
        var collision = new GameObject("Ruchoma kolizja furtki lin"); collision.transform.SetParent(wejscie.skrzydlo, false);
        collision.transform.localPosition = new Vector3(polWejscia, 2.20f, .20f) * K;
        collision.AddComponent<BoxCollider>().size = new Vector3(2f * polWejscia, 2.1f, .10f) * K;
    }

    // Original upper pole/brace/beam endpoints, both rope tops and red markers.
    // Translation (not a global scale) preserves radii, brace angles and mat.
    internal static int PodniesStojakLiny(Vector3[] v, string mat)
    {
        if (mat != "bal_kora" && mat != "bal_ciety" && mat != "materac" && mat != "skora_czerwona") return 0;
        int moved = 0;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i] / K;
            if (p.x < 49.55f || p.x > 54.45f || Mathf.Abs(p.z + 30f) > .18f ||
                p.y < 4.20f || p.y > 5.68f) continue;
            v[i].y += PodwyzszenieLiny * K;
            moved++;
        }
        return moved;
    }

    // Generator #56: x=52, centre z=-3, horizontal rope y=1.45,
    // sag=.06, ends z=-5.86/-.14; red sleeves radius .015.
    // Only static training-yard meshes and the two specific materials reach here.
    static bool PunktDolnejLiny(Vector3 v)
    {
        v /= K;
        return Mathf.Abs(v.x - 52f) <= .026f && v.y >= 1.36f && v.y <= 1.48f &&
               v.z >= -5.89f && v.z <= -.11f;
    }

    static int UsunLinePodGruszkami(ref Vector3[] v, ref Vector3[] no, ref Vector4[] ta,
                                  ref Vector2[] uv, ref Vector2[] uv1, ref int[] idx)
    {
        var kept = new List<int>(idx.Length);
        int removed = 0;
        for (int i = 0; i + 2 < idx.Length; i += 3)
        {
            int a = idx[i], b = idx[i+1], c = idx[i+2];
            if (PunktDolnejLiny(v[a]) && PunktDolnejLiny(v[b]) && PunktDolnejLiny(v[c]))
            { removed++; continue; }
            kept.Add(a); kept.Add(b); kept.Add(c);
        }
        if (removed == 0) return 0;
        var map = new Dictionary<int,int>();
        var vv = new List<Vector3>(); var nn = new List<Vector3>(); var tt = new List<Vector4>();
        var uu = new List<Vector2>(); var u1 = new List<Vector2>();
        for (int i = 0; i < kept.Count; i++)
        {
            int old = kept[i];
            if (!map.TryGetValue(old, out int next))
            {
                next = vv.Count; map.Add(old,next);
                vv.Add(v[old]); nn.Add(no[old]); tt.Add(ta[old]); uu.Add(uv[old]); u1.Add(uv1[old]);
            }
            kept[i] = next;
        }
        v=vv.ToArray(); no=nn.ToArray(); ta=tt.ToArray(); uv=uu.ToArray(); uv1=u1.ToArray(); idx=kept.ToArray();
        return removed;
    }

    /// <summary>Paleta z nagłówka BYD2 ({"materialy": {nazwa: {...}}, ...}). JsonUtility nie czyta słowników, więc
    /// słownik materiałów jest rozbierany po kluczach najwyższego poziomu.</summary>
    static Dictionary<string, Mat> Paleta(string json)
    {
        var wynik = new Dictionary<string, Mat>();
        int s = json.IndexOf("\"materialy\"", StringComparison.Ordinal);
        if (s < 0) return wynik;
        int i = json.IndexOf('{', s) + 1;
        while (i > 0 && i < json.Length)
        {
            while (i < json.Length && (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
            if (i >= json.Length || json[i] == '}') break;
            int k0 = json.IndexOf('"', i), k1 = json.IndexOf('"', k0 + 1);
            string klucz = json.Substring(k0 + 1, k1 - k0 - 1);
            int o0 = json.IndexOf('{', k1), gl = 0, o1 = o0;
            for (; o1 < json.Length; o1++) { if (json[o1] == '{') gl++; else if (json[o1] == '}' && --gl == 0) break; }
            wynik[klucz] = JsonUtility.FromJson<Mat>(json.Substring(o0, o1 - o0 + 1));
            i = o1 + 1;
        }
        return wynik;
    }

    static Texture2D Mapa(string sciezka, string rola)
    {
        var imp = AssetImporter.GetAtPath(sciezka) as TextureImporter;
        if (!imp) return null;
        if (BraxObozMaterials.ConfigurePublicMap(imp, rola)) imp.SaveAndReimport();
        return BraxObozMaterials.LoadImportedTexture(sciezka);
    }

    /// <summary>Standard: kolor Poly Haven × barwa z palety (tint, sRGB), normalna GL, gładkość = 1 − szorstkość.
    /// Siatka klatki: maska drutu (gen/siatka_klatki.png) w trybie Fade — z daleka półprzezroczysta jak prawdziwa siatka.</summary>
    static Material Material(string nazwa, Mat d)
    {
        if (materialy.TryGetValue(nazwa, out var gotowy) && gotowy) return gotowy;
        var m = new Material(Shader.Find("Standard")) { name = "Obóz nowe / " + nazwa, enableInstancing = true };
        if (d == null) { BraxBuildQuality.Warn("OBÓZ NOWE: brak materiału " + nazwa + " w palecie"); d = new Mat { kol = new float[] { 128, 128, 128 }, szorst = 1 }; }
        var tint = d.tint != null && d.tint.Length >= 3 ? new Color(d.tint[0], d.tint[1], d.tint[2], 1f)
                 : d.kol != null && d.kol.Length >= 3 ? new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f) : Color.white;
        m.SetFloat("_Glossiness", Mathf.Clamp01(1f - d.szorst));
        m.SetFloat("_Metallic", Mathf.Clamp01(d.metal));
        if (!string.IsNullOrEmpty(d.alfa))
        {
            string src = Plik(Gen + d.alfa), cel = Wyjscie + "/" + d.alfa;
            if (src != null && !File.Exists(cel)) { File.Copy(src, cel); AssetDatabase.ImportAsset(cel, ImportAssetOptions.ForceSynchronousImport); }
            var imp = AssetImporter.GetAtPath(cel) as TextureImporter;
            if (imp)
            {
                // maska drutu: ASTC 4×4 (cienkie druty i alfa bez rozmycia), mipmapy z zachowaniem pokrycia, bez kopii do odczytu
                imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = .4f;
                imp.wrapMode = TextureWrapMode.Repeat; imp.isReadable = false; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                var android = imp.GetPlatformTextureSettings("Android");
                android.name = "Android"; android.overridden = true; android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.ASTC_4x4; android.compressionQuality = 90;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(cel);
            m.color = new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f);
            m.SetFloat("_Mode", 2); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_Cull", 0);
        }
        else if (!string.IsNullOrEmpty(d.tex))
        {
            var kolor = Mapa(Tekstury + d.tex + "/Color.jpg", "Color");
            var norm = Mapa(Tekstury + d.tex + "/NormalGL.jpg", "NormalGL");
            if (!kolor) BraxBuildQuality.Warn("OBÓZ NOWE: brak tekstury Poly Haven " + d.tex + " (pobierz_do_unity.py) — " + nazwa + " w barwie z palety");
            m.mainTexture = kolor; m.color = kolor ? tint : new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f);
            if (norm) { m.SetTexture("_BumpMap", norm); m.EnableKeyword("_NORMALMAP"); }
            float kafel = d.m > 0 ? d.m : 1f;
            m.mainTextureScale = Vector2.one / kafel;
        }
        else
        {
            m.color = new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, d.przezr > 0 ? d.przezr : 1f);

            if (d.przezr > 0)
            {
                m.SetFloat("_Mode", 3); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            }
        }
        if (d.emisja > 0)
        {
            // 1.12 klosze lamp nad ringiem: świecą same (bez światła czasu rzeczywistego — zero kosztu na telefonie)
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f) * d.emisja);
        }
        string sciezka = Wyjscie + "/" + nazwa + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(sciezka)) AssetDatabase.DeleteAsset(sciezka);
        AssetDatabase.CreateAsset(m, sciezka);
        materialy[nazwa] = m;
        return m;
    }

    [Serializable] class Model { public string plik; public string pakiet; public string cel; public float[] pos; public float yaw; public float skala; public string opis; public string czesc; }
    [Serializable] class Akcja
    {
        public string id; public float[] pos; public string napis; public string opis; public string czesc;
        // 1.12 napisy turnieju (hala ringu): sam napis, bez stanowiska; yaw/pochyl = obrót Unity, szer × wys w metrach
        public bool tylko; public float yaw, pochyl, szer, wys; public float[] kolor;
        // 1.12 wieczór: „stanowisko” = sam znacznik treningu na środku maty (napis jest na tablicy premium),
        // „punkt” = miejsce sceny (Nyxa / Brax przy łapach, lina: dół, „gora” = wysokość górnego końca)
        public bool stanowisko, punkt; public float gora;
    }
    [Serializable] class Ruchomy { public string id; public string grupa; public float dlugosc; public float[] pos; public float[] przod; public float[] gora; }
    [Serializable] class Punkty { public Model[] modele; public Akcja[] akcje; public Ruchomy[] ruchome; }

    static Punkty WczytajPunkty()
    {
        string p = Plik(Gen + "punkty_gra.json");
        return p == null ? new Punkty() : JsonUtility.FromJson<Punkty>(File.ReadAllText(p, Encoding.UTF8));
    }

    /// <summary>Modele z biblioteki właściciela (paczki braxhorn-sklep-* → Assets/Source/Prywatne/Miasto/&lt;cel&gt;/,
    /// install_sklep_modele.py). Gdy paczki w buildzie obozu nie ma — ostrzeżenie, bez zastępstwa z kostek.</summary>
    static void Modele(Transform root, List<string> czesci)
    {
        var pkt = WczytajPunkty(); if (pkt.modele == null) return;
        int ok = 0, brak = 0;
        foreach (var md in pkt.modele)
        {
            if (!czesci.Contains(md.czesc) || string.IsNullOrEmpty(md.cel)) continue;
            string cel = md.cel;
            string sciezka = "Assets/Source/Prywatne/Miasto/" + cel + "/" + md.plik;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
            if (!src) { brak++; continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.name = "Biblioteka · " + md.opis;
            go.transform.SetParent(root.Find("OBÓZ NOWE · " + md.czesc) ?? root, false);
            go.transform.localRotation = Quaternion.Euler(0, -md.yaw, 0);
            go.transform.localScale = Vector3.one * K * (md.skala > 0 ? md.skala : 1f);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            var cel3 = new Vector3(md.pos[0], md.pos[1], md.pos[2]) * K;
            go.transform.position += cel3 - new Vector3(b.center.x, b.min.y, b.center.z);
            ok++;
        }
        if (brak > 0) BraxBuildQuality.Warn("OBÓZ NOWE: " + brak + " modeli biblioteki właściciela nie ma w buildzie obozu (paczki braxhorn-sklep-* trzeba rozpakować w CI obozu) — postawione: " + ok);
    }

    /// <summary>Napisy na tablicach stanowisk i znacznik treningu (BraxObozTrainingStation — gracza podpina BraxObozActors).</summary>
    static void Napisy(Transform root, List<string> czesci)
    {
        var pkt = WczytajPunkty(); if (pkt.akcje == null) return;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (var a in pkt.akcje)
        {
            if (!czesci.Contains(a.czesc)) continue;
            var p = new Vector3(a.pos[0], a.pos[1], a.pos[2]) * K;
            if (string.IsNullOrEmpty(a.napis)) continue;
            var parent = root.Find("OBÓZ NOWE · " + a.czesc) ?? root;
            if (a.punkt) continue;
            if (a.tylko) { SamNapis(parent, a, p, font); continue; }
            if (a.stanowisko)
            {
                var sm = new GameObject("Stanowisko · " + a.napis);
                sm.transform.SetParent(parent, false);
                sm.transform.position = new Vector3(p.x, 0f, p.z);
                var sx = sm.AddComponent<BraxObozTrainingStation>();
                sx.label = a.napis; sx.footprint = new Vector2(10f, 8f) * K; sx.placZadan = true;
                continue;
            }
            var go = new GameObject("Napis · " + a.napis);
            go.transform.SetParent(parent, false);
            // 1.12: pos = środek PRZEDNIEJ ściany deski (deska stoi przed słupami). Napis 8 mm przed deską,
            // shader napisów obozu ma przesunięcie głębi — bez migotania i bez słupów w literach.
            go.transform.position = p + new Vector3(-.008f * K, 0, 0);
            go.transform.rotation = Quaternion.Euler(0, 90, 0);            // tablica od zachodu, patrzy na obóz (−x)
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.text = Wiersze(a.napis, 12); tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = .26f * K * 10 / 64; tm.color = new Color(.92f, .88f, .74f);
            Dopasuj(tm, 1.74f * K, .74f * K);
            go.GetComponent<MeshRenderer>().sharedMaterial = BraxObozMaterials.SignText(font);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<BraxCitySignText>();
            var st = new GameObject("Stanowisko · " + a.napis);
            st.transform.SetParent(parent, false);
            st.transform.position = new Vector3(p.x + 5.74f * K, 0f, p.z);   // środek maty na gruncie (deska 14 cm przed osią słupów)
            var s = st.AddComponent<BraxObozTrainingStation>();
            s.label = a.napis; s.footprint = new Vector2(10f, 8f) * K; s.placZadan = true;
        }
    }

    /// <summary>Sprzęt ruchomy (łapy, tarcze tajskie) dostaje własny punkt chwytu (+z = strona do uderzeń); stanowiska tarcz i liny dostają
    /// komponenty scen (BraxObozTarcze, BraxObozLina). Brax, Nyxę i gracza podpina BraxObozActors.</summary>
    static void Sceny(Transform root)
    {
        var pkt = WczytajPunkty();
        var plac = root.Find("OBÓZ NOWE · zadania"); if (!plac) return;
        var uchwyty = new Dictionary<string, Transform>();
        var dlugosci = new Dictionary<string, float>();
        foreach (var r in pkt.ruchome ?? new Ruchomy[0])
        {
            var piv = new GameObject("Sprzęt · " + r.id).transform; piv.SetParent(plac, false);
            piv.position = new Vector3(r.pos[0], r.pos[1], r.pos[2]) * K;
            piv.rotation = Quaternion.LookRotation(new Vector3(r.przod[0], r.przod[1], r.przod[2]), new Vector3(r.gora[0], r.gora[1], r.gora[2]));
            foreach (var t in plac.Cast<Transform>().Where(t => t.name.StartsWith(r.grupa + "#", StringComparison.Ordinal)).ToList())
                t.SetParent(piv, true);
            if (piv.childCount == 0) BraxBuildQuality.Warn("OBÓZ NOWE: sprzęt " + r.id + " bez siatek");
            uchwyty[r.id] = piv;
            dlugosci[r.id] = r.dlugosc * K;
        }
        foreach (var para in uchwyty)
        {
            string id = para.Key;
            var piv = para.Value;
            if (piv.childCount == 0) continue;
            bool wahadlo = id.StartsWith("wahadlo_", StringComparison.Ordinal);
            bool szybka = id == "szybkosciowa";
            bool refleks = (id == "refleks_0" || id == "refleks_1")
                && uchwyty.TryGetValue(id + "_gora", out _) && uchwyty.TryGetValue(id + "_dol", out _);
            if (!wahadlo && !szybka && !refleks) continue;
            var gruszka = piv.gameObject.AddComponent<BraxObozWahadlo>();
            gruszka.dlugosc = dlugosci[id];
            gruszka.tryb = refleks ? BraxObozWahadlo.Tryb.Refleks
                : szybka ? BraxObozWahadlo.Tryb.Szybka : BraxObozWahadlo.Tryb.Uniki;
            if (refleks)
            {
                gruszka.gumaGora = uchwyty[id + "_gora"];
                gruszka.gumaDol = uchwyty[id + "_dol"];
                gruszka.gumaGoraDlugosc = dlugosci[id + "_gora"];
                gruszka.gumaDolDlugosc = dlugosci[id + "_dol"];
            }
            foreach (var collider in piv.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            if(wahadlo || refleks)
            {
                // Each physical bag gets its own collider. Double-end
                // profile KULA_PODWOJNA is 23 x 26 cm, centred on its pivot.
                var capsule=piv.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction=1;capsule.isTrigger=false;
                capsule.radius=refleks?.115f*K:.106f*.78f*K;
                capsule.height=refleks?.26f*K:.30f*.82f*K;
                capsule.center=refleks?Vector3.zero:Vector3.down*(gruszka.dlugosc-.027f*K);
                capsule.enabled=true;
                var rb=piv.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic=true;rb.useGravity=false;
                gruszka.kolizjaGruszki=capsule;
                gruszka.numerStanowiska=int.Parse(id.Substring((refleks?"refleks_":"wahadlo_").Length));
                Debug.Log("BRAXHORN_OBOZ_GRUSZKA fizyczny collider "+id+" radius="+capsule.radius+" height="+capsule.height);
            }
        }
        // 1.12 noc: trening na TARCZACH TAJSKICH (Nyxa trzyma, Brax bije dwa ciosy z wołania) — tarcze ze stojaka
        // w jej rękach; łapy bokserskie zostają na stojaku.
        if (uchwyty.TryGetValue("tarcza_l", out var tl) && uchwyty.TryGetValue("tarcza_p", out var tp))
        {
            var t = new GameObject("Trening na tarczach — Nyxa trzyma tarcze tajskie").AddComponent<BraxObozTarcze>();
            t.transform.SetParent(plac, false);
            t.tarczaL = tl; t.tarczaP = tp;
            if (uchwyty.TryGetValue("lapa_l", out var l)) t.lapaL = l;
            if (uchwyty.TryGetValue("lapa_p", out var pr)) t.lapaP = pr;
            t.punktNyxy = Pkt(pkt, "zadania/tarcze/nyxa"); t.punktBraxa = Pkt(pkt, "zadania/tarcze/brax");
            t.maty=new Transform[5];
            for (int i = 1; i <= 5; i++)
            {
                var mat = new GameObject("Mata tarcz " + i).transform;
                t.maty[i-1]=mat;
                mat.SetParent(t.transform, false);
                mat.position = Pkt(pkt, "zadania/tarcze/para_" + i);
                foreach (var role in new[] { "Zawodnik", "Partner" })
                {
                    var start = new GameObject(role).transform;
                    start.SetParent(mat, false);
                    bool partner = role == "Partner";
                    start.position = mat.position + Vector3.right * ((partner ? .7f : -.7f) * K);
                    start.rotation = Quaternion.LookRotation(partner ? Vector3.left : Vector3.right);
                }
            }
            t.stanowisko = "TARCZE";
        }
        var lina = (pkt.akcje ?? new Akcja[0]).FirstOrDefault(x => x.id == "zadania/lina/lina");
        if (lina != null)
        {
            var w = new GameObject("Wspinaczka po linie — ruch z kodu").AddComponent<BraxObozLina>();
            w.transform.SetParent(plac, false);
            w.dol = new Vector3(lina.pos[0], lina.pos[1], lina.pos[2]) * K;
            w.gora = new Vector3(lina.pos[0], lina.gora + PodwyzszenieLiny, lina.pos[2]) * K;
        }
        Debug.Log("BRAXHORN_OBOZ_SCENY ruchome=" + uchwyty.Count + " tarcze=" + (uchwyty.ContainsKey("tarcza_l") && uchwyty.ContainsKey("tarcza_p")) + " lina=" + (lina != null));
    }

    static Vector3 Pkt(Punkty pkt, string id)
    {
        var a = (pkt.akcje ?? new Akcja[0]).FirstOrDefault(x => x.id == id);
        if (a == null) BraxBuildQuality.Warn("OBÓZ NOWE: brak punktu sceny " + id);
        return a == null ? Vector3.zero : new Vector3(a.pos[0], a.pos[1], a.pos[2]) * K;
    }

    const string PolePrefix = "Napis · turniej/drabinka/";
    static int Runda(TextMesh t) => int.Parse(t.name.Substring(PolePrefix.Length + 1, t.name.IndexOf('m', PolePrefix.Length) - PolePrefix.Length - 1));
    static int Nr(TextMesh t) => int.Parse(t.name.Substring(t.name.IndexOf('m', PolePrefix.Length) + 1));

    /// <summary>Drabinka turnieju w hali: pola z generatora (napisy „turniej/drabinka/r{runda}m{nr}”) dostają komponent,
    /// który wpisuje zawodników i wyniki ze stanu obozu (BraxObozDrabinka).</summary>
    static void Drabinka(Transform root)
    {
        var hala = root.Find("OBÓZ NOWE · arena2"); if (!hala) return;
        const string P = PolePrefix;
        var pola = hala.GetComponentsInChildren<TextMesh>(true).Where(t => t.name.StartsWith(P + "r", StringComparison.Ordinal)).ToList();
        if (pola.Count == 0) { BraxBuildQuality.Warn("OBÓZ NOWE: brak pól drabinki w hali"); return; }
        var go = new GameObject("Drabinka turnieju — wypełnia gra"); go.transform.SetParent(hala, false);
        var d = go.AddComponent<BraxObozDrabinka>();
        d.pierwszaRunda = pola.Where(t => Runda(t) == 0).OrderBy(Nr).ToArray();
        d.dalszeRundy = pola.Where(t => Runda(t) > 0).OrderBy(Runda).ThenBy(Nr).ToArray();
        d.status = hala.GetComponentsInChildren<TextMesh>(true).FirstOrDefault(t => t.name == P + "status");
        var pkt = WczytajPunkty();
        var akcje = (pkt.akcje ?? new Akcja[0]).Where(a => a.id != null && a.id.StartsWith("turniej/drabinka/r", StringComparison.Ordinal)).ToList();
        d.zawodnicy = akcje.Where(a => a.id.StartsWith("turniej/drabinka/r0m", StringComparison.Ordinal))
            .OrderBy(a => int.Parse(a.id.Substring("turniej/drabinka/r0m".Length))).Select(a => a.napis).Where(n => n != "WOLNY LOS").ToArray();
        float szerPola = akcje.Count > 0 ? akcje.Max(a => a.szer) : 1f;
        d.szerokoscPola = szerPola * K; d.szerokoscStatusu = 2.6f * K;
        Debug.Log("BRAXHORN_OBOZ_DRABINKA pola=" + pola.Count + " zawodnicy=" + string.Join(",", d.zawodnicy));
    }

    /// <summary>Sam napis (tablice turnieju, podium, logo na płótnie): TextMesh na powierzchni, 8 mm w stronę widza.</summary>
    static void SamNapis(Transform parent, Akcja a, Vector3 p, Font font)
    {
        if(a.id=="turniej/drabinka/naglowek")a.napis="LIGA · TURNIEJ";
        if(a.id=="turniej/drabinka/naglowek0")a.napis="LIDERZY";
        if(a.id=="turniej/drabinka/naglowek1")a.napis="RYWAL / 1.";
        var go = new GameObject("Napis · " + a.id);
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(a.pochyl, a.yaw, 0);
        go.transform.position = p + go.transform.rotation * Vector3.back * (.008f * K);
        var tm = go.AddComponent<TextMesh>();
        tm.font = font; tm.text = a.napis.Replace("|", "\n"); tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.fontSize = 64; tm.characterSize = Mathf.Max(.05f, a.wys) * K * 10 / 64;
        tm.color = a.kolor != null && a.kolor.Length >= 3 ? new Color(a.kolor[0], a.kolor[1], a.kolor[2]) : new Color(.93f, .89f, .76f);
        Dopasuj(tm, Mathf.Max(.1f, a.szer) * K, Mathf.Max(.05f, a.wys) * K);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = BraxObozMaterials.SignText(font);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<BraxCitySignText>();
    }

    /// <summary>Podział napisu tablicy na wiersze po słowach: do <paramref name="max"/> znaków jeden wiersz, dłuższe —
    /// dwa wiersze o możliwie równej długości („TARCZE I ŁAPY / Z TRENEREM”), a gdy i tak wychodzi ponad 16 znaków — trzy.
    /// Ten sam podział liczy podgląd (podglad.html), żeby zdjęcia pokazywały to, co gra.</summary>
    static string Linia(string[] s, int a, int b) => string.Join(" ", s, a, b - a);
    static string Wiersze(string napis, int max)
    {
        if (napis.Length <= max) return napis;
        var s = napis.Split(' ');
        string best2 = null; int dl2 = int.MaxValue;
        for (int i = 1; i < s.Length; i++)
        {
            int d = Math.Max(Linia(s, 0, i).Length, Linia(s, i, s.Length).Length);
            if (d < dl2) { dl2 = d; best2 = Linia(s, 0, i) + "\n" + Linia(s, i, s.Length); }
        }
        if (best2 != null && dl2 <= 16) return best2;
        string best3 = best2 ?? napis; int dl3 = int.MaxValue;
        for (int i = 1; i < s.Length; i++)
            for (int j = i + 1; j < s.Length; j++)
            {
                int d = Math.Max(Linia(s, 0, i).Length, Math.Max(Linia(s, i, j).Length, Linia(s, j, s.Length).Length));
                if (d < dl3) { dl3 = d; best3 = Linia(s, 0, i) + "\n" + Linia(s, i, j) + "\n" + Linia(s, j, s.Length); }
            }
        return best3;
    }

    /// <summary>Zmniejsza napis tak, by najszerszy wiersz i wszystkie wiersze zmieściły się na desce (pomiar glifów).</summary>
    static void Dopasuj(TextMesh tm, float szerokosc, float wysokosc)
    {
        tm.font.RequestCharactersInTexture(tm.text, tm.fontSize, tm.fontStyle);
        float najszerszy = 0; var wiersze = tm.text.Split('\n');
        foreach (var wiersz in wiersze)
        {
            float w = 0;
            foreach (char ch in wiersz) if (tm.font.GetCharacterInfo(ch, out var glif, tm.fontSize, tm.fontStyle)) w += glif.advance;
            najszerszy = Mathf.Max(najszerszy, w);
        }
        float linia = tm.fontSize * 1.15f * tm.lineSpacing;
        float naSzer = najszerszy > 0 ? szerokosc * 10f / najszerszy : tm.characterSize;
        float naWys = wysokosc * 10f / Mathf.Max(1f, linia * wiersze.Length);
        tm.characterSize = Mathf.Min(tm.characterSize, naSzer, naWys);
    }
}
