using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class BraxChampionsPodzial
{
    static Vector3 PunktAq(BinaryReader b) => new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());

    // Układ świata z 31_Aquapark.blend. Jeden wierzchołek na kolor w danym punkcie.
    static Mesh CzytajAq(BinaryReader b, string nazwa)
    {
        int oryginal = b.ReadInt32(), nv = b.ReadInt32(), nt = b.ReadInt32();
        if (nv < 3 || nv > 200000 || nt < 1 || nt > oryginal || nt > 200000) throw new InvalidDataException(nazwa);
        var pos = new Vector3[nv];
        for (int i = 0; i < nv; i++) pos[i] = PunktAq(b);
        var ix = new int[3 * nt];
        for (int i = 0; i < ix.Length; i++) ix[i] = b.ReadInt32();
        var v = new List<Vector3>(nv); var kolory = new List<Color32>(nv);
        var t = new List<int>(); var szklo = new List<int>();
        var mapa = new Dictionary<(int, uint), int>();
        for (int i = 0; i < nt; i++)
        {
            uint rgba = b.ReadUInt32();
            var c = new Color32((byte)rgba, (byte)(rgba >> 8), (byte)(rgba >> 16), (byte)(rgba >> 24));
            for (int j = 0; j < 3; j++)
            {
                int k = ix[3*i+j];
                if (!mapa.TryGetValue((k, rgba), out int a))
                {
                    mapa[(k, rgba)] = a = v.Count;
                    v.Add(pos[k]); kolory.Add(c);
                }
                (c.a < 255 ? szklo : t).Add(a);
            }
        }
        return ZapiszSkan("Skan_AQ_" + nazwa, v, null, kolory, t, szklo);
    }

    static GameObject WidokAquaparku(Scene main, string scena, List<Transform> wezly, ref long suma)
    {
        var plik = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Braxhorn/AquaWidok/Widok.bytes");
        if (!plik) throw new InvalidDataException("Brak skanu AQV1");
        var root = wezly.Single(w => w.name.Contains("MM127 V10"));
        var renderery = root.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy && !r.GetComponentInParent<LODGroup>())
            .ToLookup(r => r.name, StringComparer.Ordinal);
        var grupy = new List<BraxChampionsWidokStref.Grupa>();
        var siatki = new Dictionary<string, Mesh>();
        var ruchome = new Dictionary<string, Renderer[]>();
        var drzwi = new Vector3[8];
        using (var b = new BinaryReader(new MemoryStream(plik.bytes, false)))
        {
            if (b.ReadUInt32() != 0x31565141) throw new InvalidDataException("AQV1");
            int ile = b.ReadInt32();
            if (ile < 18 || ile > 200) throw new InvalidDataException("Liczba grup AQ");
            for (int i = 0; i < drzwi.Length; i++) drzwi[i] = PunktAq(b);
            for (int i = 0; i < ile; i++)
            {
                string id = b.ReadString();
                int n = b.ReadInt32();
                if (n < 0 || n > 2377) throw new InvalidDataException(id);
                var rs = new HashSet<Renderer>();
                bool zgodne = true;
                for (int j = 0; j < n; j++)
                {
                    string nazwa = b.ReadString();
                    Vector3 p = PunktAq(b);
                    // Tylko jednoznaczne dopasowania do źródła. Przy zmianie importu
                    // zachowaj pełną grupę, zamiast wyłączyć obcy fragment elewacji.
                    var kandydaci = renderery[nazwa].Where(r => r.bounds.SqrDistance(p) < .01f).ToArray();
                    if (kandydaci.Length != 1 || !rs.Add(kandydaci[0])) zgodne = false;
                }
                siatki.Add(id, CzytajAq(b, id));
                if (n > 0 && zgodne) ruchome.Add(id, rs.ToArray());
                if (!zgodne) BraxBuildQuality.Warn("A1_AQ_LOD " + id + " " + rs.Count + "/" + n + " pozostaje pełny model po wczytaniu");
            }
            if (b.BaseStream.Position != b.BaseStream.Length) throw new InvalidDataException("Nadmiarowe dane AQ");
        }
        foreach (string id in new[] { "T1","T2","T3","T4","T9","T10","T11","T12","T13","T14","T15","T16","T17","T18","H5","H6","H7","H8" })
            if (!siatki.ContainsKey(id)) throw new InvalidDataException("Brak strefy " + id);
        var go = KorzenSkanu(main, scena, siatki.Values);
        var lokalne = new GameObject("Aquapark | poziomy szczegółowości");
        try
        {
            lokalne.transform.SetParent(root, true);
            foreach (var para in ruchome)
            {
                var granice = para.Value[0].bounds;
                foreach (var r in para.Value) granice.Encapsulate(r.bounds);
                var skan = PokazSkan(lokalne.transform, siatki[para.Key]);
                grupy.Add(new BraxChampionsWidokStref.Grupa { skan = skan, oryginal = para.Value,
                    granice = granice, hala = para.Key.StartsWith("H", StringComparison.Ordinal) });
            }
            var ster = lokalne.AddComponent<BraxChampionsWidokStref>();
            ster.grupy = grupy.ToArray(); ster.drzwi = drzwi;
            long koszt = siatki.Values.Sum(m => (long)Tris(m));
            suma += koszt;
            Debug.Log("A1_SKAN_AQ siatki=" + siatki.Count + " grupy=" + grupy.Count + " tris=" + koszt);
            return go;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(lokalne);
            UnityEngine.Object.DestroyImmediate(go);
            throw;
        }
    }
}
