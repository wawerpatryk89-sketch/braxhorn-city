using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Właściciel 21–22.12.2026: „cały dzień nagrać film … czy kamera jest z dobrej strony, czy wszystko się dobrze rusza”.
// Podczas autopilota dnia (BraxObozDayReview) zapisuje sam ruch: kości wszystkich postaci, poruszane rzeczy, kamerę gry,
// napisy i dźwięk — bez rysowania obrazu, bo to rysowanie w CI zjadało cały czas próby. Film powstaje potem w Blenderze.
// Tylko odczyt: nie zmienia gry, zapisu ani sceny. Wynik wychodzi z CI wyłącznie zaszyfrowany (pakuj.py).
public static class BraxObozNagranie
{
    const string Klucz = "Braxhorn.Camp.Nagranie";
    const int Znacznik = 0x4B4C4154; // KLAT
    [Serializable] sealed class Skora
    {
        public int id, siatka, korzen, waga, formatWag, wymWag, formatKosci, wymKosci; public string sciezka, postac; public int[] kosci, materialy;
        public float[] poczatek; public long wagi, indeksy, ksztalty; public string[] nazwyKsztaltow;
    }
    [Serializable] sealed class Rzecz { public int id, siatka; public string sciezka; public int[] materialy; public float[] m; }
    [Serializable] sealed class Zdarzenie { public int klatka; public float czas, godzina; public string etap, ujecie, napis; }
    [Serializable] sealed class Opis
    {
        public int schema = 1, klatki, rate, kanaly; public float krok, k; public string status = "incomplete", koniec;
        public List<Skora> skory = new List<Skora>(); public List<Rzecz> rzeczy = new List<Rzecz>(); public List<Zdarzenie> zdarzenia = new List<Zdarzenie>();
        public List<string> wezly = new List<string>(), uwagi = new List<string>();
    }
    sealed class Slad { public Transform t; public int id; public Vector3 p, s; public Quaternion q; public bool byl; }
    sealed class Ksztalty { public SkinnedMeshRenderer skin; public int id; public float[] w; }

    static Opis opis; static BinaryWriter ruch; static FileStream dzwiek, skin; static bool audio;
    static readonly Dictionary<Transform, Slad> slady = new Dictionary<Transform, Slad>();
    static readonly Dictionary<Renderer, int> znane = new Dictionary<Renderer, int>();
    static readonly Dictionary<Renderer, bool> widac = new Dictionary<Renderer, bool>();
    static readonly Dictionary<MeshRenderer, Matrix4x4> kandydaci = new Dictionary<MeshRenderer, Matrix4x4>();
    static readonly List<(Transform korzen, List<Slad> kosci, SkinnedMeshRenderer r)> ciala = new List<(Transform, List<Slad>, SkinnedMeshRenderer)>();
    static readonly List<(Slad slad, MeshRenderer r)> ruchome = new List<(Slad, MeshRenderer)>();
    static readonly List<Ksztalty> miny = new List<Ksztalty>();
    static float[] pcm; static byte[] pcmBajty; static string ostatnie = ""; static BraxObozRozmowy rozmowy;

    static string Folder => BraxObozEksportBlender.Wyjscie;
    public static bool Wlaczone => SessionState.GetBool(Klucz, false);
    public static void Ustaw(bool tak) => SessionState.SetBool(Klucz, tak);

    static void Zacznij()
    {
        opis = new Opis { krok = Time.captureDeltaTime, k = BraxObozSceneInfo.WorldScale, rate = AudioSettings.outputSampleRate };
        BraxObozEksportBlender.OtworzNagranie();
        ruch = new BinaryWriter(new GZipStream(new FileStream(Path.Combine(Folder, "ruch.bin.gz"), FileMode.Create, FileAccess.Write), System.IO.Compression.CompressionLevel.Fastest));
        skin = new FileStream(Path.Combine(Folder, "skory.bin"), FileMode.Create, FileAccess.Write);
        try
        {
            opis.kanaly = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; audio = AudioRenderer.Start();
            if (audio) dzwiek = new FileStream(Path.Combine(Folder, "dzwiek.s16"), FileMode.Create, FileAccess.Write); else opis.uwagi.Add("AudioRenderer nie wystartował");
        }
        catch (Exception ex) { audio = false; opis.uwagi.Add("dźwięk: " + ex.Message); }
        Szukaj();
        Debug.Log("OBOZ_NAGRANIE start skóry=" + opis.skory.Count + " kandydaci=" + kandydaci.Count + " węzły=" + slady.Count + " dźwięk=" + audio);
    }

    static string Sciezka(Transform t) { string p = t.name; for (t = t.parent; t; t = t.parent) p = t.name + "/" + p; return p; }
    static float[] V(Matrix4x4 m) { var w = new float[16]; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) w[r * 4 + c] = m[r, c]; return w; }
    static void Uwaga(string co) { if (opis.uwagi.Count < 300) opis.uwagi.Add(co); }
    static Slad Wezel(Transform t)
    {
        if (slady.TryGetValue(t, out var s)) return s;
        s = new Slad { t = t, id = opis.wezly.Count }; slady[t] = s; opis.wezly.Add(Sciezka(t)); return s;
    }

    static void Szukaj()
    {
        // Animacje mają liczyć się także wtedy, gdy nic nie jest rysowane.
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a.cullingMode != AnimatorCullingMode.AlwaysAnimate) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            if (!znane.ContainsKey(r) && r.sharedMesh && r.gameObject.activeInHierarchy)
                try { DodajSkore(r); } catch (Exception ex) { znane[r] = -1; Uwaga("skóra " + Sciezka(r.transform) + ": " + ex.Message); }
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
        {
            if (znane.ContainsKey(r) || kandydaci.ContainsKey(r)) continue;
            string root = r.transform.root.name; if (root.StartsWith("Las", StringComparison.Ordinal)) continue;
            kandydaci[r] = r.transform.localToWorldMatrix;
        }
    }

    static int Rozmiar(VertexAttributeFormat f) => f == VertexAttributeFormat.Float32 || f == VertexAttributeFormat.UInt32 || f == VertexAttributeFormat.SInt32 ? 4 :
        f == VertexAttributeFormat.UNorm8 || f == VertexAttributeFormat.SNorm8 || f == VertexAttributeFormat.UInt8 || f == VertexAttributeFormat.SInt8 ? 1 : 2;

    static void DodajSkore(SkinnedMeshRenderer r)
    {
        var mesh = r.sharedMesh; var kosci = r.bones; var w = new Skora { id = opis.skory.Count, sciezka = Sciezka(r.transform), siatka = BraxObozEksportBlender.SiatkaNagrania(mesh),
            korzen = Wezel(r.transform).id, kosci = kosci.Select(b => b ? Wezel(b).id : -1).ToArray(), materialy = r.sharedMaterials.Select(BraxObozEksportBlender.MaterialNagrania).ToArray() };
        var postac = r.GetComponentInParent<Animator>(); w.postac = postac ? Sciezka(postac.transform) : w.sciezka;
        var bp = mesh.bindposes; w.poczatek = new float[bp.Length * 16]; for (int i = 0; i < bp.Length; i++) Array.Copy(V(bp[i]), 0, w.poczatek, i * 16, 16);
        using (var tab = MeshUtility.AcquireReadOnlyMeshData(mesh))
        {
            var d = tab[0];
            if (d.HasVertexAttribute(VertexAttribute.BlendWeight)) { w.waga = 1; w.wagi = skin.Position; w.formatWag = (int)d.GetVertexAttributeFormat(VertexAttribute.BlendWeight); w.wymWag = d.GetVertexAttributeDimension(VertexAttribute.BlendWeight); Atrybut(d, VertexAttribute.BlendWeight); }
            if (d.HasVertexAttribute(VertexAttribute.BlendIndices)) { w.indeksy = skin.Position; w.formatKosci = (int)d.GetVertexAttributeFormat(VertexAttribute.BlendIndices); w.wymKosci = d.GetVertexAttributeDimension(VertexAttribute.BlendIndices); Atrybut(d, VertexAttribute.BlendIndices); }
        }
        int n = mesh.blendShapeCount; w.nazwyKsztaltow = Enumerable.Range(0, n).Select(mesh.GetBlendShapeName).ToArray(); w.ksztalty = skin.Position;
        if (n > 0)
        {
            var v = new Vector3[mesh.vertexCount]; var bajty = new byte[mesh.vertexCount * 12]; var plaskie = new float[mesh.vertexCount * 3];
            for (int i = 0; i < n; i++)
            {
                mesh.GetBlendShapeFrameVertices(i, mesh.GetBlendShapeFrameCount(i) - 1, v, null, null);
                for (int j = 0; j < v.Length; j++) { plaskie[j * 3] = v[j].x; plaskie[j * 3 + 1] = v[j].y; plaskie[j * 3 + 2] = v[j].z; }
                Buffer.BlockCopy(plaskie, 0, bajty, 0, bajty.Length); skin.Write(bajty, 0, bajty.Length);
            }
            miny.Add(new Ksztalty { skin = r, id = w.id, w = Enumerable.Repeat(-1f, n).ToArray() });
        }
        opis.skory.Add(w); znane[r] = w.id;
        ciala.Add((postac ? postac.transform : r.transform, kosci.Where(b => b).Select(Wezel).Append(Wezel(r.transform)).Distinct().ToList(), r));
    }

    static void Atrybut(Mesh.MeshData d, VertexAttribute a)
    {
        int strumien = d.GetVertexAttributeStream(a), start = d.GetVertexAttributeOffset(a), krok = d.GetVertexBufferStride(strumien), ile = Rozmiar(d.GetVertexAttributeFormat(a)) * d.GetVertexAttributeDimension(a);
        var surowe = d.GetVertexData<byte>(strumien).ToArray(); var wynik = new byte[ile * d.vertexCount];
        for (int i = 0; i < d.vertexCount; i++) Buffer.BlockCopy(surowe, i * krok + start, wynik, i * ile, ile);
        skin.Write(wynik, 0, wynik.Length);
    }

    static bool Zmiana(Slad s, List<Slad> lista)
    {
        if (!s.t) return false;
        var p = s.t.position; var q = s.t.rotation; var sk = s.t.lossyScale;
        if (s.byl && (p - s.p).sqrMagnitude < 2.5e-7f && Mathf.Abs(Quaternion.Dot(q, s.q)) > .9999995f && (sk - s.s).sqrMagnitude < 1e-8f) return false;
        s.p = p; s.q = q; s.s = sk; s.byl = true; lista.Add(s); return true;
    }

    static readonly List<Slad> zmienione = new List<Slad>();
    internal static void Klatka(string etap, string ujecie, float godzina)
    {
        if (opis == null) Zacznij();
        int nr = opis.klatki;
        // Obraz nie jest potrzebny: kamery zostają włączone (gra ich używa), ale nic nie rysują.
        Camera glowna = null;
        foreach (var c in Camera.allCameras)
        {
            if (!c.targetTexture && (!glowna || c.depth > glowna.depth)) glowna = c;
            c.cullingMask = 0; if (c.clearFlags == CameraClearFlags.Skybox) c.clearFlags = CameraClearFlags.SolidColor;
        }
        if (nr % 20 == 0) Szukaj();
        Vector3 oko = glowna ? glowna.transform.position : Vector3.zero; float blisko = 60f * opis.k; blisko *= blisko;
        zmienione.Clear();
        foreach (var c in ciala)
        {
            if (!c.r || !c.r.gameObject.activeInHierarchy || !c.r.enabled) continue;
            if (nr % 10 != 0 && (c.korzen.position - oko).sqrMagnitude > blisko) continue;
            foreach (var s in c.kosci) Zmiana(s, zmienione);
        }
        if (nr % 2 == 0)
        {
            List<MeshRenderer> ruszone = null;
            foreach (var k in kandydaci)
            {
                if (!k.Key) { (ruszone = ruszone ?? new List<MeshRenderer>()).Add(k.Key); continue; }
                var m = k.Key.transform.localToWorldMatrix; var a = k.Value;
                float d = Mathf.Abs(m.m03 - a.m03) + Mathf.Abs(m.m13 - a.m13) + Mathf.Abs(m.m23 - a.m23) + (Mathf.Abs(m.m00 - a.m00) + Mathf.Abs(m.m11 - a.m11) + Mathf.Abs(m.m22 - a.m22) + Mathf.Abs(m.m02 - a.m02)) * .5f;
                if (d > .002f) (ruszone = ruszone ?? new List<MeshRenderer>()).Add(k.Key);
            }
            if (ruszone != null) foreach (var r in ruszone)
            {
                var stara = kandydaci[r]; kandydaci.Remove(r); if (!r) continue;
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) { znane[r] = -1; continue; }
                try
                {
                    var s = Wezel(r.transform); znane[r] = s.id;
                    opis.rzeczy.Add(new Rzecz { id = s.id, sciezka = Sciezka(r.transform), siatka = BraxObozEksportBlender.SiatkaNagrania(f.sharedMesh), materialy = r.sharedMaterials.Select(BraxObozEksportBlender.MaterialNagrania).ToArray(), m = V(stara) });
                    ruchome.Add((s, r));
                }
                catch (Exception ex) { znane[r] = -1; Uwaga("rzecz " + r.name + ": " + ex.Message); }
            }
        }
        foreach (var x in ruchome) if (x.r && x.r.gameObject.activeInHierarchy) Zmiana(x.slad, zmienione);

        ruch.Write(Znacznik); ruch.Write(nr); ruch.Write(Time.time);
        var kp = oko; var kq = glowna ? glowna.transform.rotation : Quaternion.identity;
        ruch.Write(kp.x); ruch.Write(kp.y); ruch.Write(kp.z); ruch.Write(kq.x); ruch.Write(kq.y); ruch.Write(kq.z); ruch.Write(kq.w); ruch.Write(glowna ? glowna.fieldOfView : 0f);
        ruch.Write(zmienione.Count);
        foreach (var s in zmienione)
        {
            ruch.Write(s.id); ruch.Write(s.p.x); ruch.Write(s.p.y); ruch.Write(s.p.z);
            ruch.Write((short)Mathf.RoundToInt(Mathf.Clamp(s.q.x, -1f, 1f) * 32767f)); ruch.Write((short)Mathf.RoundToInt(Mathf.Clamp(s.q.y, -1f, 1f) * 32767f));
            ruch.Write((short)Mathf.RoundToInt(Mathf.Clamp(s.q.z, -1f, 1f) * 32767f)); ruch.Write((short)Mathf.RoundToInt(Mathf.Clamp(s.q.w, -1f, 1f) * 32767f));
            ruch.Write(s.s.x); ruch.Write(s.s.y); ruch.Write(s.s.z);
        }
        // Widoczność: skóry mają numer ujemny (−1−id), rzeczy — numer węzła.
        var zm = new List<(int, bool)>();
        foreach (var c in ciala) Widok(c.r, -1 - (c.r && znane.TryGetValue(c.r, out int i) ? i : 0), zm);
        foreach (var x in ruchome) Widok(x.r, x.slad.id, zm);
        ruch.Write(zm.Count); foreach (var z in zm) { ruch.Write(z.Item1); ruch.Write(z.Item2); }
        var usta = new List<(int, short, float)>();
        foreach (var m in miny)
        {
            if (!m.skin) continue;
            for (int i = 0; i < m.w.Length; i++) { float v = m.skin.GetBlendShapeWeight(i); if (Mathf.Abs(v - m.w[i]) > .4f) { m.w[i] = v; usta.Add((m.id, (short)i, v)); } }
        }
        ruch.Write(usta.Count); foreach (var u in usta) { ruch.Write(u.Item1); ruch.Write(u.Item2); ruch.Write(u.Item3); }
        Dzwiek();

        if (!rozmowy) rozmowy = Object.FindFirstObjectByType<BraxObozRozmowy>();
        string napis = rozmowy ? rozmowy.Napis : "", klucz = etap + "|" + ujecie + "|" + napis;
        if (klucz != ostatnie || nr % 200 == 0) { ostatnie = klucz; opis.zdarzenia.Add(new Zdarzenie { klatka = nr, czas = Time.time, godzina = godzina, etap = etap, ujecie = ujecie ?? "", napis = napis }); }
        opis.klatki++;
        if (nr % 2000 == 0) { Json(); BraxObozEksportBlender.Json(); Debug.Log("OBOZ_NAGRANIE klatka=" + nr + " czas gry=" + Time.time.ToString("F0", CultureInfo.InvariantCulture) + " s etap=" + etap + " godzina=" + godzina.ToString("F2", CultureInfo.InvariantCulture) + " rzeczy=" + opis.rzeczy.Count); }
    }

    static void Widok(Renderer r, int id, List<(int, bool)> zm)
    {
        if (ReferenceEquals(r, null)) return;
        bool jest = r && r.enabled && r.gameObject.activeInHierarchy;
        if (widac.TryGetValue(r, out bool byl) && byl == jest) return;
        widac[r] = jest; zm.Add((id, jest));
    }

    static void Dzwiek()
    {
        if (!audio) return;
        try
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame() * opis.kanaly; if (n <= 0) return;
            using (var probki = new NativeArray<float>(n, Allocator.Temp))
            {
                if (!AudioRenderer.Render(probki)) throw new InvalidOperationException("Render");
                if (pcm == null || pcm.Length != n) { pcm = new float[n]; pcmBajty = new byte[n * 2]; }
                probki.CopyTo(pcm);
            }
            for (int i = 0; i < n; i++) { short v = (short)Mathf.RoundToInt(Mathf.Clamp(pcm[i], -1f, 1f) * 32767f); pcmBajty[i * 2] = (byte)v; pcmBajty[i * 2 + 1] = (byte)(v >> 8); }
            dzwiek.Write(pcmBajty, 0, pcmBajty.Length);
        }
        catch (Exception ex) { audio = false; Uwaga("dźwięk przerwany w klatce " + opis.klatki + ": " + ex.Message); }
    }

    static void Json() => File.WriteAllText(Path.Combine(Folder, "nagranie.json"), JsonUtility.ToJson(opis));
    internal static void Zakoncz(string status, string szczegoly)
    {
        if (opis == null || opis.status != "incomplete") return;
        opis.status = status; opis.koniec = szczegoly;
        try { ruch.Dispose(); skin.Dispose(); if (dzwiek != null) { dzwiek.Dispose(); AudioRenderer.Stop(); } }
        catch (Exception ex) { Uwaga("zamknięcie: " + ex.Message); }
        Json(); BraxObozEksportBlender.ZamknijNagranie(opis.klatki > 0);
        Debug.Log("OBOZ_NAGRANIE koniec status=" + status + " klatki=" + opis.klatki + " skóry=" + opis.skory.Count + " rzeczy=" + opis.rzeczy.Count + " zdarzenia=" + opis.zdarzenia.Count + " uwagi=" + opis.uwagi.Count + " | " + szczegoly);
    }
}
