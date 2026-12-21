using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Eksport z R1_Bydgoszcz i R1_Korekty. Tylko edytor. Zapisuje współdzielone siatki
// tak jak BYD2. Dane wejściowe są rozpakowywane przez install_sklep_modele.py.
internal static class BraxR1Remont
{
    const string Baza = "Assets/Source/Prywatne/Miasto/r1_remont/";
    const string Studio = "Assets/Source/Prywatne/Miasto/r1_studio/";
    // BraxPostepStatyczne przenosi ten zbiór między maszynami. Wpis powstaje dopiero
    // po ukończeniu podmiany, a nie przy samym znalezieniu pliku w katalogu wejściowym.
    static HashSet<string> wstawione = new HashSet<string>();
    internal static void SprawdzKomplet()
    {
        foreach (string id in new[] { "rynek", "brzegi", "zaulek", "osiedle", "pawilon", "piwnice", "jurasza", "pasaz", "start", "kasy" })
            if (!wstawione.Contains(id))
                throw new InvalidDataException("BRAX_R1_BLENDER brakuje podmiany " + id + ". Nie przekazuję niepełnego miasta.");
        Debug.Log("BRAX_R1_BLENDER podmiany 10/10");
    }

    static string Tekst(BinaryReader r)
    {
        int n = r.ReadInt32();
        if (n < 0 || n > 4096) throw new InvalidDataException("R1 – długość nazwy");
        return Encoding.UTF8.GetString(r.ReadBytes(n));
    }
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    sealed class Czesc
    {
        public Mesh siatka;
        public Material[] materialy;
    }

    static Material OdczytajMaterial(BinaryReader r, Dictionary<string, Material> stare, string klucz)
    {
        string nazwa = Tekst(r), zrodlo = Tekst(r), obraz = Tekst(r);
        Color barwa = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        float szorstkosc = r.ReadSingle(), metal = r.ReadSingle(), emisja = r.ReadSingle();
        if (zrodlo.Length > 0 && stare.TryGetValue(zrodlo, out var istniejacy) && istniejacy)
            return istniejacy;
        string id = "R1 " + klucz + " " + nazwa;
        Material m;
        if (obraz.Length > 0)
        {
            // Takie same mapy z dwóch plików .blend mają wspólny identyfikator z treści.
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>((File.Exists(Baza + obraz) ? Baza : Studio) + obraz);
            if (!t) throw new InvalidDataException("Brak mapy " + obraz);
            m = BraxCityMaterials.Textured(id, t, null, null);
            m.SetColor("_Color", barwa);
            m.SetFloat("_Roughness", szorstkosc);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
        }
        else m = BraxCityMaterials.Surface(id, barwa, szorstkosc, metal);
        if (emisja > 0f)
        {
            m.SetColor("_EmissionColor", barwa * emisja);
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    static Czesc Siatka(BinaryReader r, string nazwa, Material[] paleta, string sciezka)
    {
        int n = r.ReadInt32();
        if (n < 1 || n > 65000) throw new InvalidDataException("Liczba wierzchołków " + nazwa);
        var v = new Vector3[n]; var normalne = new Vector3[n];
        var uv = new Vector2[n]; var detale = new Vector2[n];
        for (int j = 0; j < n; j++)
        {
            v[j] = V(r); normalne[j] = V(r);
            uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle());
            detale[j] = new Vector2(r.ReadSingle(), r.ReadSingle());
        }
        int ile = r.ReadInt32();
        var mesh = new Mesh { name = nazwa, vertices = v, normals = normalne, uv = uv, uv2 = detale, subMeshCount = ile };
        var materialy = new Material[ile];
        for (int j = 0; j < ile; j++)
        {
            materialy[j] = paleta[r.ReadInt32()];
            int liczba = r.ReadInt32();
            if (liczba < 3 || liczba % 3 != 0 || liczba > 6000000)
                throw new InvalidDataException("Indeksy " + nazwa);
            var ix = new int[liczba];
            for (int i = 0; i < liczba; i++) ix[i] = r.ReadInt32();
            mesh.SetTriangles(ix, j, false);
        }
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        BraxZapisAssetu.Utworz(mesh, sciezka);
        return new Czesc { siatka = mesh, materialy = materialy };
    }

    // Kolizje w metrach. Bez osobnego fizycznego korpusu dla etykiet, ramek, klawiszy i biżuterii.
    static bool Kolizja(string id, string grupa, Vector3 rozmiar, Vector3 skala, float k)
    {
        if (grupa == "stadion_tasma") return false;
        if (id == "zaulek" || id == "jurasza") return true;
        var d = Vector3.Scale(rozmiar, skala) / k;
        float x = Mathf.Abs(d.x), y = Mathf.Abs(d.y), z = Mathf.Abs(d.z);
        return y >= .20f && Mathf.Max(x, z) >= .25f && x * y * z > .006f;
    }

    // Oświetlenie punktowe liczone w wierzchołkach, zgodnie ze światłami wnętrz w BraxBydgoszcz.
    // Pozycje i kolory z oryginału, moc i zasięg przeliczone z lamp powierzchniowych Blendera.
    static void Oprawa(BinaryReader r, Transform parent, float k)
    {
        var l = new GameObject(Tekst(r)).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = V(r) * k;
        var c = V(r);
        float moc = r.ReadSingle(), bok = r.ReadSingle();
        l.type = LightType.Point;
        l.color = new Color(c.x, c.y, c.z);
        l.intensity = Mathf.Clamp(moc * .008f, .1f, 2f);
        l.range = Mathf.Clamp(2.5f + bok, 3f, 7f) * k;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForceVertex;
    }

    internal static bool Kasy(Transform root)
    {
        try
        {
            return Dodaj("kasy", root, BraxRegion.Out + "/Bydgoszcz",
                         new Dictionary<string, Transform>(), new Dictionary<string, Material>()) > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning("DO POPRAWKI R1 – nie udało się wstawić kas R1: " + e);
            return false;
        }
    }

    internal static int Dodaj(string id, Transform root, string folder,
        Dictionary<string, Transform> grupy, Dictionary<string, Material> maty)
    {
        bool studio = id == "zaulek" || id == "jurasza" || id == "start" || id == "pasaz" || id == "kasy";
        string plik = (studio ? Studio : Baza) + id + ".bytes";
        if (!File.Exists(plik))
        {
            Debug.LogWarning("DO POPRAWKI R1 – brak danych " + plik);
            return 0;
        }
        var nowe = new Dictionary<string, Transform>();
        var usuwane = new List<Transform>();
        int liczba;
        try
        {
            using (var raw = File.OpenRead(plik))
            using (var zip = new GZipStream(raw, CompressionMode.Decompress))
            using (var r = new BinaryReader(new BufferedStream(zip, 262144)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != (studio ? "R1B2" : "R1B1")) throw new InvalidDataException(id);
                int ile = r.ReadInt32();
                for (int i = 0; i < ile; i++)
                {
                    string z = Tekst(r);
                    if (!grupy.TryGetValue(z, out var stary) || !stary || stary.parent != root)
                        throw new InvalidDataException("Brak grupy do wymiany " + z);
                    usuwane.Add(stary);
                }
                if (id == "start" && (usuwane.Count != 1 || usuwane[0].name != "stadion_tasma"))
                    throw new InvalidDataException("Brak oryginalnego podzespołu startowego");
                var paleta = new Material[r.ReadInt32()];
                for (int i = 0; i < paleta.Length; i++)
                    paleta[i] = OdczytajMaterial(r, maty, id + "_" + i);
                var modele = new Czesc[r.ReadInt32()][];
                string katalog = folder + "/R1_" + id;
                BraxBydgoszcz.Folder(katalog);
                // Jeden import na segment, tak jak w głównym czytniku BYD2.
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < modele.Length; i++)
                    {
                        string nazwa = Tekst(r);
                        var model = new Czesc[r.ReadInt32()];
                        for (int j = 0; j < model.Length; j++)
                            model[j] = Siatka(r, nazwa, paleta, katalog + "/m" + i + "_" + j + ".asset");
                        modele[i] = model;
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                foreach (var model in modele)
                    foreach (var czesc in model)
                        if (!AssetDatabase.Contains(czesc.siatka))
                            throw new IOException("Brak zapisanej siatki " + czesc.siatka.name);
                liczba = r.ReadInt32();
                float k = BraxClaudeOsiedle.K;
                for (int i = 0; i < liczba; i++)
                {
                    string grupa = Tekst(r), nazwa = Tekst(r);
                    var model = modele[r.ReadInt32()];
                    if (!nowe.TryGetValue(grupa, out var parent))
                    {
                        // Jedynie belka z taśmami przechodzi pod ruchomy mechanizm. Słupy zostają na gruncie.
                        string klucz = id == "start" && grupa == "stadion_tasma" ? grupa : "R1 " + grupa.Replace('/', ' ');
                        parent = new GameObject(klucz).transform;
                        parent.SetParent(root, false);
                        nowe[grupa] = parent;
                    }
                    var t = new GameObject(nazwa.Replace('/', ' ')).transform;
                    t.SetParent(parent, false);
                    // Plik już zawiera przesunięcie miasta w metrach. Nie dodajemy początku BYD2 ponownie.
                    t.localPosition = V(r) * k;
                    t.localRotation = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    t.localScale = V(r) * k;
                    float kat = r.ReadSingle();
                    for (int j = 0; j < model.Length; j++)
                    {
                        var o = model.Length == 1 ? t.gameObject : new GameObject("Fragment " + j);
                        if (model.Length > 1) o.transform.SetParent(t, false);
                        var mesh = model[j].siatka;
                        o.AddComponent<MeshFilter>().sharedMesh = mesh;
                        o.AddComponent<MeshRenderer>().sharedMaterials = model[j].materialy;
                        if (kat != 0f)
                        {
                            var c = o.AddComponent<BoxCollider>();
                            c.center = mesh.bounds.center;
                            c.size = mesh.bounds.size;
                        }
                        else if (!studio || Kolizja(id, grupa, mesh.bounds.size, t.localScale, k))
                            o.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }
                    if (kat != 0f)
                    {
                        var drzwi = t.gameObject.AddComponent<BraxR1DrzwiLokalu>();
                        drzwi.kat = kat;
                        drzwi.metr = k;
                        drzwi.srodek = parent.InverseTransformPoint(t.TransformPoint(model[0].siatka.bounds.center));
                    }
                }
                if (studio)
                {
                    if (id == "start" && (!nowe.TryGetValue("stadion_tasma", out var belka) || belka.childCount != 1))
                        throw new InvalidDataException("Niepełna taśma");
                    if (id == "kasy" && (!nowe.ContainsKey("Kasa 01") || !nowe.ContainsKey("Kasa 02") || !nowe.ContainsKey("Kasa 03")))
                        throw new InvalidDataException("Niepełna linia kas");
                    int lampy = r.ReadInt32();
                    if (lampy < 0 || lampy > 64) throw new InvalidDataException("Liczba lamp " + id);
                    if (lampy > 0)
                    {
                        var oswietlenie = new GameObject("R1 oprawy " + id).transform;
                        nowe.Add("oswietlenie", oswietlenie);
                        oswietlenie.SetParent(root, false);
                        for (int i = 0; i < lampy; i++) Oprawa(r, oswietlenie, k);
                    }
                }
                if (liczba == 0 || r.BaseStream.ReadByte() != -1) throw new InvalidDataException("Koniec " + id);
            }
        }
        catch
        {
            foreach (var t in nowe.Values) if (t) UnityEngine.Object.DestroyImmediate(t.gameObject);
            throw;
        }
        // Zastępujemy grupy tylko w aktualnie generowanej scenie, po odczycie całego segmentu.
        foreach (var t in usuwane) UnityEngine.Object.DestroyImmediate(t.gameObject);
        wstawione.Add(id);
        Debug.Log("BRAXHORN_R1_BLENDER " + id + " obiekty=" + liczba + " zastąpione=" + usuwane.Count);
        return liczba;
    }
}
