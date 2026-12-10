using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// MIASTO R1 — STAN GENERATORA DO KONTYNUACJI (część BraxPostep, 10.12.2026). Kroki rejonu przekazują sobie dane przez pola
// statyczne (rejestry trawników, mieszkanie Braxa, raport rejonu, losowanie, pamięć materiałów…; ~900 pól). Nowy proces Unity
// ma je puste — kontynuacja bez nich zbudowałaby inny świat. Tu: zapis wszystkich pól statycznych klas Brax* (kod projektu)
// do pliku i odtworzenie po otwarciu zapisanej sceny.
//  • wartości: liczby, napisy, wyliczenia, struktury Unity (Vector3, Bounds, Rect, Color…), tablice, List, Dictionary, HashSet,
//    Queue, Stack, klasy i struktury projektu (wszystkie pola), System.Random (stan losowania), tożsamość odwołań (cykle, wspólne listy);
//  • obiekty Unity: zasoby (pliki) — GlobalObjectId; obiekty sceny — ścieżka w hierarchii (indeksy dzieci + numer komponentu);
//    obiekty tylko w pamięci (materiał / siatka / tekstura bez pliku), na które wskazuje stan — zapisane jako pliki PRZED zapisem
//    sceny (ClaudeRegion/PostepObiekty), więc scena i stan wskazują ten sam plik;
//  • czego nie umiemy wiernie odtworzyć (delegaty, Regex, bufory RaycastHit, GUIStyle…) — pole zostaje z wartością startową
//    procesu (lista w logu BRAXHORN_POSTEP_STATYCZNE); pola readonly z kolekcjami — odtwarzane w miejscu (Clear + dodanie).
public static class BraxPostepStatyczne
{
    const string Naglowek = "BPS1";
    const string KatalogObiektow = "Assets/PlayableGenerated/ClaudeRegion/PostepObiekty";
    static readonly HashSet<string> Wykluczone = new HashSet<string> { "BraxPostep", "BraxPostepStatyczne", "BraxRejonBuildu" };

    const byte TNull = 0, TBool = 1, TByte = 2, TSByte = 3, TShort = 4, TUShort = 5, TInt = 6, TUInt = 7, TLong = 8, TULong = 9,
        TFloat = 10, TDouble = 11, TChar = 12, TDecimal = 13, TString = 14, TEnum = 15, TType = 16, TRef = 17, TUnity = 18,
        TArray = 19, TPrimArray = 20, TList = 21, TDict = 22, TSet = 23, TQueue = 24, TStack = 25, TObject = 26, TNie = 27,
        TStruct = 28, TDateTime = 29, TTimeSpan = 30, TGuid = 31, TStringBuilder = 32;

    static readonly HashSet<Type> StrukturyUnity = new HashSet<Type>
    {
        typeof(Vector2), typeof(Vector3), typeof(Vector4), typeof(Vector2Int), typeof(Vector3Int), typeof(Quaternion), typeof(Color),
        typeof(Color32), typeof(Rect), typeof(RectInt), typeof(Bounds), typeof(BoundsInt), typeof(Matrix4x4), typeof(LayerMask),
        typeof(Plane), typeof(Ray), typeof(Keyframe), typeof(Pose),
    };

    sealed class RefEq : IEqualityComparer<object>
    {
        public static readonly RefEq I = new RefEq();
        public new bool Equals(object a, object b) => ReferenceEquals(a, b);
        public int GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
    }

    // ------------------------------------------------------------------ pola

    static bool NaszaAsembla(Assembly a) { var n = a.GetName().Name; return n == "Assembly-CSharp" || n == "Assembly-CSharp-Editor" || n.StartsWith("Assembly-CSharp-", StringComparison.Ordinal); }

    static IEnumerable<Type> Typy(Assembly a)
    {
        try { return a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
    }

    static List<FieldInfo> Pola()
    {
        var wynik = new List<FieldInfo>();
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Where(NaszaAsembla))
            foreach (var t in Typy(a))
            {
                if (t.ContainsGenericParameters || t.Name.StartsWith("<", StringComparison.Ordinal) || t.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                var zew = t; while (zew.DeclaringType != null) zew = zew.DeclaringType;
                if (!zew.Name.StartsWith("Brax", StringComparison.Ordinal) || Wykluczone.Contains(zew.Name)) continue;
                foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsLiteral || typeof(Delegate).IsAssignableFrom(f.FieldType) || f.FieldType.IsPointer || f.FieldType == typeof(IntPtr)) continue;
                    wynik.Add(f);
                }
            }
        return wynik;
    }

    static readonly Dictionary<Type, FieldInfo[]> uklady = new Dictionary<Type, FieldInfo[]>();
    static FieldInfo[] Uklad(Type t)
    {
        if (uklady.TryGetValue(t, out var u)) return u;
        var lista = new List<FieldInfo>();
        for (var b = t; b != null && b != typeof(object) && b != typeof(ValueType); b = b.BaseType)
            foreach (var f in b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (typeof(Delegate).IsAssignableFrom(f.FieldType) || f.FieldType.IsPointer || f.FieldType == typeof(IntPtr) || f.FieldType == typeof(UIntPtr)) continue;
                lista.Add(f);
            }
        return uklady[t] = lista.ToArray();
    }

    static bool Kolekcja(Type t, Type def) => t.IsGenericType && t.GetGenericTypeDefinition() == def;

    static bool KlasaObslugiwana(Type t)
    {
        if (t.IsArray) return t.GetArrayRank() == 1;
        if (Kolekcja(t, typeof(List<>)) || Kolekcja(t, typeof(Dictionary<,>)) || Kolekcja(t, typeof(HashSet<>)) || Kolekcja(t, typeof(Queue<>)) || Kolekcja(t, typeof(Stack<>))) return true;
        if (t == typeof(object) || t == typeof(System.Random) || t == typeof(System.Text.StringBuilder) || WRandom(t)) return true;
        if (t.IsGenericType && t.FullName != null && t.FullName.StartsWith("System.Tuple`", StringComparison.Ordinal)) return true;
        return NaszaAsembla(t.Assembly) && !typeof(Object).IsAssignableFrom(t);
    }

    // stan losowania System.Random: w Mono pola samej klasy, w nowszych bibliotekach obiekt / struktura zagnieżdżona w Random
    static bool WRandom(Type t) { for (var d = t.DeclaringType; d != null; d = d.DeclaringType) if (d == typeof(System.Random)) return true; return false; }

    static bool StrukturaObslugiwana(Type t)
    {
        if (StrukturyUnity.Contains(t) || WRandom(t)) return true;
        if (t.IsGenericType && (Kolekcja(t, typeof(KeyValuePair<,>)) || (t.FullName ?? "").StartsWith("System.ValueTuple`", StringComparison.Ordinal))) return true;
        return NaszaAsembla(t.Assembly);
    }

    // ------------------------------------------------------------------ zapis

    public sealed class Migawka
    {
        internal byte[] dane;
        internal List<Object> obiekty = new List<Object>();
        internal int pola, nieobslugiwane, utrwalone;
        internal SortedSet<string> typyNieobslugiwane = new SortedSet<string>();
    }

    sealed class Pisarz
    {
        readonly BinaryWriter w;
        readonly Migawka m;
        readonly Dictionary<object, int> ids = new Dictionary<object, int>(RefEq.I);
        readonly Dictionary<Type, int> typy = new Dictionary<Type, int>();
        readonly HashSet<Type> ukladyZapisane = new HashSet<Type>();
        readonly Dictionary<Object, int> obiektyIdx = new Dictionary<Object, int>();
        public Pisarz(BinaryWriter w, Migawka m) { this.w = w; this.m = m; }

        public void Typ(Type t)
        {
            if (typy.TryGetValue(t, out int i)) { w.Write(i); return; }
            i = typy.Count; typy[t] = i; w.Write(i); w.Write(t.AssemblyQualifiedName ?? t.FullName ?? t.Name);
        }

        void Nie(Type t) { w.Write(TNie); m.nieobslugiwane++; if (m.typyNieobslugiwane.Count < 200) m.typyNieobslugiwane.Add(t.FullName ?? t.Name); }

        static byte Porownywacz(object kolekcja)
        {
            var c = kolekcja.GetType().GetProperty("Comparer")?.GetValue(kolekcja);
            if (c == null || ReferenceEquals(c, StringComparer.Ordinal)) return c == null ? (byte)0 : (byte)1;
            if (ReferenceEquals(c, StringComparer.OrdinalIgnoreCase)) return 2;
            if (ReferenceEquals(c, StringComparer.InvariantCultureIgnoreCase)) return 3;
            if (ReferenceEquals(c, StringComparer.CurrentCultureIgnoreCase)) return 4;
            return 0;   // domyślny (EqualityComparer<T>.Default) albo nieznany
        }

        void Pola(object v, Type t)
        {
            Typ(t);
            var u = Uklad(t);
            if (ukladyZapisane.Add(t))
            {
                w.Write(true); w.Write(u.Length);
                foreach (var f in u) { Typ(f.DeclaringType); w.Write(f.Name); }
            }
            else w.Write(false);
            foreach (var f in u)
            {
                object x;
                try { x = f.GetValue(v); } catch { w.Write(TNie); m.nieobslugiwane++; continue; }
                W(x);
            }
        }

        public void W(object v)
        {
            if (v == null) { w.Write(TNull); return; }
            if (v is Object uo)
            {
                if (!uo) { w.Write(TNull); return; }
                if (!obiektyIdx.TryGetValue(uo, out int oi)) { oi = m.obiekty.Count; m.obiekty.Add(uo); obiektyIdx[uo] = oi; }
                w.Write(TUnity); w.Write(oi); return;
            }
            var t = v.GetType();
            switch (v)
            {
                case bool b: w.Write(TBool); w.Write(b); return;
                case byte b: w.Write(TByte); w.Write(b); return;
                case sbyte b: w.Write(TSByte); w.Write(b); return;
                case short b: w.Write(TShort); w.Write(b); return;
                case ushort b: w.Write(TUShort); w.Write(b); return;
                case char b: w.Write(TChar); w.Write((ushort)b); return;
                case decimal b: w.Write(TDecimal); w.Write(b); return;
                case string s: w.Write(TString); w.Write(s); return;
                case DateTime d: w.Write(TDateTime); w.Write(d.ToBinary()); return;
                case TimeSpan d: w.Write(TTimeSpan); w.Write(d.Ticks); return;
                case Guid g: w.Write(TGuid); w.Write(g.ToByteArray()); return;
                case Type ty: w.Write(TType); Typ(ty); return;
            }
            if (t.IsEnum)
            {
                w.Write(TEnum); Typ(t);
                var ut = Enum.GetUnderlyingType(t);
                w.Write(ut == typeof(ulong) || ut == typeof(uint) || ut == typeof(ushort) || ut == typeof(byte) ? unchecked((long)Convert.ToUInt64(v, CultureInfo.InvariantCulture)) : Convert.ToInt64(v, CultureInfo.InvariantCulture));
                return;
            }
            if (t.IsPrimitive)
            {
                switch (v)
                {
                    case int x: w.Write(TInt); w.Write(x); return;
                    case uint x: w.Write(TUInt); w.Write(x); return;
                    case long x: w.Write(TLong); w.Write(x); return;
                    case ulong x: w.Write(TULong); w.Write(x); return;
                    case float x: w.Write(TFloat); w.Write(x); return;
                    case double x: w.Write(TDouble); w.Write(x); return;
                }
                Nie(t); return;
            }
            if (t.IsValueType)
            {
                if (!StrukturaObslugiwana(t)) { Nie(t); return; }
                w.Write(TStruct); Pola(v, t); return;
            }
            if (ids.TryGetValue(v, out int id)) { w.Write(TRef); w.Write(id); return; }
            if (!KlasaObslugiwana(t)) { Nie(t); return; }
            ids[v] = ids.Count;
            if (v is System.Text.StringBuilder sb) { w.Write(TStringBuilder); w.Write(sb.ToString()); return; }
            if (t.IsArray)
            {
                var a = (Array)v; var et = t.GetElementType();
                if (et.IsPrimitive)
                {
                    w.Write(TPrimArray); Typ(et); w.Write(a.Length);
                    int n = Buffer.ByteLength(a); var buf = new byte[n]; Buffer.BlockCopy(a, 0, buf, 0, n); w.Write(n); w.Write(buf);
                    return;
                }
                w.Write(TArray); Typ(et); w.Write(a.Length);
                foreach (var x in a) W(x);
                return;
            }
            if (Kolekcja(t, typeof(List<>))) { var l = (IList)v; w.Write(TList); Typ(t); w.Write(l.Count); foreach (var x in l) W(x); return; }
            if (Kolekcja(t, typeof(Dictionary<,>)))
            {
                var d = (IDictionary)v; w.Write(TDict); Typ(t); w.Write(Porownywacz(v)); w.Write(d.Count);
                foreach (DictionaryEntry e in d) { W(e.Key); W(e.Value); }
                return;
            }
            if (Kolekcja(t, typeof(HashSet<>)) || Kolekcja(t, typeof(Queue<>)) || Kolekcja(t, typeof(Stack<>)))
            {
                w.Write(Kolekcja(t, typeof(HashSet<>)) ? TSet : Kolekcja(t, typeof(Queue<>)) ? TQueue : TStack); Typ(t);
                if (Kolekcja(t, typeof(HashSet<>))) w.Write(Porownywacz(v));
                var el = ((IEnumerable)v).Cast<object>().ToList(); w.Write(el.Count); foreach (var x in el) W(x);
                return;
            }
            w.Write(TObject); Pola(v, t);
        }
    }

    /// <summary>Krok 1 (PRZED zapisem sceny): stan statyczny do pamięci; obiekty Unity tylko w pamięci → pliki.</summary>
    public static Migawka Przygotuj()
    {
        var m = new Migawka();
        uklady.Clear();
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            var p = new Pisarz(w, m);
            var pola = Pola();
            w.Write(pola.Count);
            foreach (var f in pola)
            {
                p.Typ(f.DeclaringType); w.Write(f.Name);
                object v;
                try { v = f.GetValue(null); }
                catch (Exception e) { w.Write(TNie); m.nieobslugiwane++; if (m.typyNieobslugiwane.Count < 200) m.typyNieobslugiwane.Add("pole " + f.DeclaringType.Name + "." + f.Name + " (" + e.GetType().Name + ")"); continue; }
                p.W(v);
                m.pola++;
            }
            w.Flush();
            m.dane = ms.ToArray();
        }
        m.utrwalone = UtrwalObiektyWPamieci(m.obiekty);
        return m;
    }

    static bool ObiektSceny(Object o) => o is GameObject || o is Component;

    // Obiekty bez pliku (materiał / siatka / tekstura / klip zrobione w kodzie), na które wskazuje stan: zapis jako pliki
    // (BraxZapisAssetu — bez nadpisywania), zanim scena zostanie zapisana — wtedy scena i stan wskazują ten sam plik.
    static int UtrwalObiektyWPamieci(List<Object> obiekty)
    {
        int n = 0;
        var doZapisu = new List<Object>();
        var widziane = new HashSet<Object>();
        void Dodaj(Object o)
        {
            if (!o || ObiektSceny(o) || EditorUtility.IsPersistent(o) || (o.hideFlags & HideFlags.DontSave) != 0 || !widziane.Add(o)) return;
            if (o is Material mat)
                foreach (int id in mat.GetTexturePropertyNameIDs()) { var tx = mat.GetTexture(id); if (tx is Texture2D || tx is Cubemap) Dodaj(tx); }
            if (o is Mesh || o is Material || o is Texture2D || o is Cubemap || o is AnimationClip) doZapisu.Add(o);
        }
        foreach (var o in obiekty) Dodaj(o);
        if (doZapisu.Count == 0) return 0;
        Directory.CreateDirectory(KatalogObiektow);
        // tekstury przed materiałami (materiał zapisany z odwołaniem do tekstury bez pliku straciłby ją na dysku)
        doZapisu.Sort((a, b) => (a is Texture ? 0 : 1).CompareTo(b is Texture ? 0 : 1));
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var o in doZapisu)
            {
                string ext = o is Material ? ".mat" : o is AnimationClip ? ".anim" : ".asset";
                string nazwa = new string((o.name ?? "obiekt").Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray());
                if (nazwa.Length > 60) nazwa = nazwa.Substring(0, 60);
                try { BraxZapisAssetu.Utworz(o, KatalogObiektow + "/o" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + "_" + n.ToString("D5", CultureInfo.InvariantCulture) + "_" + nazwa + ext); n++; }
                catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP utrwalenie " + o.GetType().Name + " „" + o.name + "”: " + e.Message); }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        return n;
    }

    /// <summary>Krok 2 (PO zapisie sceny): opis obiektów Unity (zasoby — GlobalObjectId, scena — ścieżka) i zapis pliku.</summary>
    public static int Zapisz(Migawka m, string plik, Scene scena)
    {
        var korzenie = scena.GetRootGameObjects();
        var idxKorzenia = new Dictionary<GameObject, int>();
        for (int i = 0; i < korzenie.Length; i++) idxKorzenia[korzenie[i]] = i;
        var opisy = new string[m.obiekty.Count];
        var zasoby = new List<int>();
        for (int i = 0; i < m.obiekty.Count; i++)
        {
            var o = m.obiekty[i];
            opisy[i] = "";
            if (!o) continue;
            if (EditorUtility.IsPersistent(o)) { zasoby.Add(i); continue; }
            if (!ObiektSceny(o)) continue;
            var go = o is GameObject g ? g : ((Component)o).gameObject;
            if (!go || go.scene != scena || (go.hideFlags & HideFlags.DontSave) != 0) continue;
            var sciezka = new List<int>();
            var t = go.transform;
            while (t.parent) { sciezka.Add(t.GetSiblingIndex()); t = t.parent; }
            if (!idxKorzenia.TryGetValue(t.gameObject, out int ik)) continue;
            sciezka.Add(ik); sciezka.Reverse();
            int ki = -1; string typ = "";
            if (o is Component c) { var komp = go.GetComponents<Component>(); ki = Array.IndexOf(komp, c); typ = c.GetType().FullName; if (ki < 0) continue; }
            opisy[i] = "S:" + string.Join("/", sciezka) + "|" + ki + "|" + typ + "|" + (go.name ?? "");
        }
        if (zasoby.Count > 0)
        {
            var obj = zasoby.Select(i => m.obiekty[i]).ToArray();
            var gid = new GlobalObjectId[obj.Length];
            GlobalObjectId.GetGlobalObjectIdsSlow(obj, gid);
            for (int k = 0; k < zasoby.Count; k++) if (gid[k].identifierType != 0) opisy[zasoby[k]] = "A:" + gid[k];
        }
        string tmp = plik + ".tmp";
        using (var f = File.Create(tmp))
        using (var gz = new GZipStream(f, System.IO.Compression.CompressionLevel.Fastest))
        using (var w = new BinaryWriter(gz))
        {
            w.Write(Encoding.ASCII.GetBytes(Naglowek));
            w.Write(opisy.Length); foreach (var s in opisy) w.Write(s);
            w.Write(m.dane.Length); w.Write(m.dane);
        }
        if (File.Exists(plik)) File.Delete(plik);
        File.Move(tmp, plik);
        int nierozw = opisy.Count(s => s.Length == 0);
        Debug.Log("BRAXHORN_POSTEP_STATYCZNE zapis: pól " + m.pola + ", obiektów Unity " + opisy.Length + " (bez opisu: " + nierozw + "), utrwalonych z pamięci " + m.utrwalone
                  + ", wartości nieobsługiwane " + m.nieobslugiwane + (m.typyNieobslugiwane.Count > 0 ? " — typy: " + string.Join(", ", m.typyNieobslugiwane.Take(40)) : "")
                  + ", dane " + (m.dane.Length / 1024) + " KB");
        return m.pola;
    }

    // ------------------------------------------------------------------ odczyt

    sealed class Brak { public static readonly Brak I = new Brak(); }        // wartość nieobsługiwana przy zapisie
    sealed class Nierozw { public static readonly Nierozw I = new Nierozw(); } // obiekt Unity, którego nie ma po wczytaniu

    sealed class Czytelnik
    {
        readonly BinaryReader r;
        readonly Object[] unity;
        readonly List<object> ids = new List<object>();
        readonly List<Type> typy = new List<Type>();
        readonly Dictionary<int, FieldInfo[]> ukladyTypow = new Dictionary<int, FieldInfo[]>();
        public int braki, nierozwiazane, bledyPol;
        public Czytelnik(BinaryReader r, Object[] unity) { this.r = r; this.unity = unity; }

        static Type Rozwiaz(string aqn)
        {
            var t = Type.GetType(aqn, false);
            if (t != null) return t;
            try
            {
                return Type.GetType(aqn, an => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == an.Name),
                    (a, n, ic) => a != null ? a.GetType(n, false, ic) : AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType(n, false, ic)).FirstOrDefault(x => x != null), false);
            }
            catch { return null; }
        }

        public Type Typ(out int indeks)
        {
            indeks = r.ReadInt32();
            if (indeks == typy.Count) typy.Add(Rozwiaz(r.ReadString()));
            return indeks < typy.Count ? typy[indeks] : null;
        }
        public Type Typ() => Typ(out _);

        static IEqualityComparer<string> Porownywacz(byte b) => b == 1 ? StringComparer.Ordinal : b == 2 ? StringComparer.OrdinalIgnoreCase
            : b == 3 ? StringComparer.InvariantCultureIgnoreCase : b == 4 ? StringComparer.CurrentCultureIgnoreCase : null;

        static object Nowa(Type t, byte porownywacz)
        {
            var c = Porownywacz(porownywacz);
            if (c != null && t.GetGenericArguments()[0] == typeof(string))
                try { return Activator.CreateInstance(t, c); } catch { }
            return Activator.CreateInstance(t);
        }

        int Rejestruj(object o) { ids.Add(o); return ids.Count - 1; }

        object Pola(bool struktura)
        {
            var t = Typ(out int ti);
            if (r.ReadBoolean())
            {
                int n = r.ReadInt32(); var u = new FieldInfo[n];
                for (int i = 0; i < n; i++)
                {
                    var dt = Typ(); string nazwa = r.ReadString();
                    u[i] = dt?.GetField(nazwa, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                }
                ukladyTypow[ti] = u;
            }
            var uk = ukladyTypow[ti];
            object o = null;
            if (t != null)
                try { o = struktura ? Activator.CreateInstance(t) : (t == typeof(object) ? new object() : FormatterServices.GetUninitializedObject(t)); }
                catch { o = null; }
            int idx = struktura ? -1 : Rejestruj(o);
            foreach (var f in uk)
            {
                var v = R();
                if (o == null || f == null || v is Brak) continue;
                if (v is Nierozw) v = null;
                if (v == null && f.FieldType.IsValueType) continue;
                try { f.SetValue(o, v); } catch { bledyPol++; }
            }
            if (!struktura && t == null) ids[idx] = Brak.I;
            return o ?? (object)Brak.I;
        }

        public object R()
        {
            byte tag = r.ReadByte();
            switch (tag)
            {
                case TNull: return null;
                case TBool: return r.ReadBoolean();
                case TByte: return r.ReadByte();
                case TSByte: return r.ReadSByte();
                case TShort: return r.ReadInt16();
                case TUShort: return r.ReadUInt16();
                case TInt: return r.ReadInt32();
                case TUInt: return r.ReadUInt32();
                case TLong: return r.ReadInt64();
                case TULong: return r.ReadUInt64();
                case TFloat: return r.ReadSingle();
                case TDouble: return r.ReadDouble();
                case TChar: return (char)r.ReadUInt16();
                case TDecimal: return r.ReadDecimal();
                case TString: return r.ReadString();
                case TDateTime: return DateTime.FromBinary(r.ReadInt64());
                case TTimeSpan: return new TimeSpan(r.ReadInt64());
                case TGuid: return new Guid(r.ReadBytes(16));
                case TType: { var t = Typ(); return t ?? (object)Brak.I; }
                case TEnum:
                {
                    var t = Typ(); long l = r.ReadInt64();
                    if (t == null) { braki++; return Brak.I; }
                    var ut = Enum.GetUnderlyingType(t);
                    return ut == typeof(ulong) || ut == typeof(uint) || ut == typeof(ushort) || ut == typeof(byte) ? Enum.ToObject(t, unchecked((ulong)l)) : Enum.ToObject(t, l);
                }
                case TRef: { int i = r.ReadInt32(); return i < ids.Count ? ids[i] ?? Brak.I : Brak.I; }
                case TUnity:
                {
                    int i = r.ReadInt32();
                    var o = i < unity.Length ? unity[i] : null;
                    if (!o) { nierozwiazane++; return Nierozw.I; }
                    return o;
                }
                case TStringBuilder: { var sb = new System.Text.StringBuilder(r.ReadString()); Rejestruj(sb); return sb; }
                case TPrimArray:
                {
                    var et = Typ(); int n = r.ReadInt32(); int b = r.ReadInt32(); var buf = r.ReadBytes(b);
                    if (et == null) { Rejestruj(Brak.I); braki++; return Brak.I; }
                    var a = Array.CreateInstance(et, n); Buffer.BlockCopy(buf, 0, a, 0, b); Rejestruj(a); return a;
                }
                case TArray:
                {
                    var et = Typ(); int n = r.ReadInt32();
                    Array a = et != null ? Array.CreateInstance(et, n) : null;
                    int idx = Rejestruj((object)a ?? Brak.I);
                    for (int i = 0; i < n; i++)
                    {
                        var v = R();
                        if (a == null || v is Brak) continue;
                        if (v is Nierozw) v = null;
                        if (v == null && et.IsValueType) continue;
                        try { a.SetValue(v, i); } catch { bledyPol++; }
                    }
                    if (a == null) braki++;
                    return (object)a ?? Brak.I;
                }
                case TList:
                {
                    var t = Typ(); int n = r.ReadInt32();
                    IList l = null; try { if (t != null) l = (IList)Activator.CreateInstance(t); } catch { }
                    Rejestruj((object)l ?? Brak.I);
                    var et = t?.GetGenericArguments()[0];
                    for (int i = 0; i < n; i++)
                    {
                        var v = R();
                        if (l == null || v is Brak) continue;
                        if (v is Nierozw) v = null;
                        if (v == null && et.IsValueType) continue;
                        try { l.Add(v); } catch { bledyPol++; }
                    }
                    if (l == null) braki++;
                    return (object)l ?? Brak.I;
                }
                case TDict:
                {
                    var t = Typ(); byte por = r.ReadByte(); int n = r.ReadInt32();
                    IDictionary d = null; try { if (t != null) d = (IDictionary)Nowa(t, por); } catch { }
                    Rejestruj((object)d ?? Brak.I);
                    var vt = t?.GetGenericArguments()[1];
                    for (int i = 0; i < n; i++)
                    {
                        var k = R(); var v = R();
                        if (d == null || k == null || k is Brak || k is Nierozw || v is Brak) continue;
                        if (v is Nierozw) v = null;
                        if (v == null && vt.IsValueType) continue;
                        try { d[k] = v; } catch { bledyPol++; }
                    }
                    if (d == null) braki++;
                    return (object)d ?? Brak.I;
                }
                case TSet:
                case TQueue:
                case TStack:
                {
                    var t = Typ(); byte por = tag == TSet ? r.ReadByte() : (byte)0; int n = r.ReadInt32();
                    object c = null; try { if (t != null) c = tag == TSet ? Nowa(t, por) : Activator.CreateInstance(t); } catch { }
                    Rejestruj(c ?? Brak.I);
                    var dodaj = t?.GetMethod(tag == TSet ? "Add" : tag == TQueue ? "Enqueue" : "Push");
                    var el = new List<object>();
                    for (int i = 0; i < n; i++)
                    {
                        var v = R();
                        if (v is Brak || v is Nierozw || v == null) continue;
                        el.Add(v);
                    }
                    if (tag == TStack) el.Reverse();   // stos wyliczany od wierzchu — wkładamy od spodu
                    if (c != null && dodaj != null) foreach (var v in el) try { dodaj.Invoke(c, new[] { v }); } catch { bledyPol++; }
                    if (c == null) braki++;
                    return c ?? Brak.I;
                }
                case TObject: return Pola(false);
                case TStruct: return Pola(true);
                case TNie: braki++; return Brak.I;
            }
            throw new InvalidDataException("BRAXHORN_POSTEP_STATYCZNE nieznany znacznik " + tag);
        }
    }

    static Object[] RozwiazObiekty(string[] opisy, Scene scena)
    {
        var wynik = new Object[opisy.Length];
        var korzenie = scena.GetRootGameObjects();
        var aIdx = new List<int>(); var aGid = new List<GlobalObjectId>();
        for (int i = 0; i < opisy.Length; i++)
        {
            string s = opisy[i];
            if (s.StartsWith("A:", StringComparison.Ordinal)) { if (GlobalObjectId.TryParse(s.Substring(2), out var g)) { aIdx.Add(i); aGid.Add(g); } continue; }
            if (!s.StartsWith("S:", StringComparison.Ordinal)) continue;
            var cz = s.Substring(2).Split(new[] { '|' }, 4);
            if (cz.Length < 4) continue;
            var sc = cz[0].Split('/');
            if (!int.TryParse(sc[0], out int ik) || ik < 0 || ik >= korzenie.Length) continue;
            var t = korzenie[ik].transform; bool ok = true;
            for (int k = 1; k < sc.Length && ok; k++)
            {
                if (!int.TryParse(sc[k], out int ci) || ci < 0 || ci >= t.childCount) { ok = false; break; }
                t = t.GetChild(ci);
            }
            if (!ok) continue;
            var go = t.gameObject;
            if (!int.TryParse(cz[1], out int ki)) continue;
            if (ki < 0) { wynik[i] = go; continue; }
            var komp = go.GetComponents<Component>();
            if (ki < komp.Length && komp[ki] && komp[ki].GetType().FullName == cz[2]) { wynik[i] = komp[ki]; continue; }
            wynik[i] = komp.FirstOrDefault(c => c && c.GetType().FullName == cz[2]);
        }
        if (aGid.Count > 0)
        {
            var obj = new Object[aGid.Count];
            GlobalObjectId.GlobalObjectIdentifiersToObjectsSlow(aGid.ToArray(), obj);
            for (int k = 0; k < aIdx.Count; k++) wynik[aIdx[k]] = obj[k];
        }
        return wynik;
    }

    static bool WMiejscu(object cur, object v)
    {
        if (cur == null || v == null || cur.GetType() != v.GetType()) return false;
        var t = cur.GetType();
        if (t.IsArray)
        {
            var a = (Array)cur; var b = (Array)v;
            if (a.Length != b.Length) return false;
            Array.Copy(b, a, a.Length); return true;
        }
        if (cur is IList l && !t.IsArray) { l.Clear(); foreach (var x in (IList)v) l.Add(x); return true; }
        if (cur is IDictionary d) { d.Clear(); foreach (DictionaryEntry e in (IDictionary)v) d[e.Key] = e.Value; return true; }
        if (Kolekcja(t, typeof(HashSet<>)) || Kolekcja(t, typeof(Queue<>)) || Kolekcja(t, typeof(Stack<>)))
        {
            t.GetMethod("Clear").Invoke(cur, null);
            var el = ((IEnumerable)v).Cast<object>().ToList();
            if (Kolekcja(t, typeof(Stack<>))) el.Reverse();
            var dodaj = t.GetMethod(Kolekcja(t, typeof(HashSet<>)) ? "Add" : Kolekcja(t, typeof(Queue<>)) ? "Enqueue" : "Push");
            foreach (var x in el) dodaj.Invoke(cur, new[] { x });
            return true;
        }
        // obiekt klasy projektu w polu readonly (np. raport): pola przepisane do istniejącego obiektu
        if (!t.IsValueType && KlasaObslugiwana(t) && t != typeof(object))
        {
            foreach (var f in Uklad(t)) { if (f.IsInitOnly && !f.FieldType.IsValueType && WMiejscu(f.GetValue(cur), f.GetValue(v))) continue; f.SetValue(cur, f.GetValue(v)); }
            return true;
        }
        return false;
    }

    /// <summary>Kontynuacja: odtworzenie pól statycznych (po otwarciu zapisanej sceny). Zwraca liczbę odtworzonych pól.</summary>
    public static int Przywroc(string plik, Scene scena)
    {
        string[] opisy; byte[] dane;
        using (var f = File.OpenRead(plik))
        using (var gz = new GZipStream(f, CompressionMode.Decompress))
        using (var rd = new BinaryReader(gz))
        {
            if (Encoding.ASCII.GetString(rd.ReadBytes(4)) != Naglowek) throw new InvalidDataException("BRAXHORN_POSTEP_STATYCZNE inny format pliku " + plik);
            opisy = new string[rd.ReadInt32()];
            for (int i = 0; i < opisy.Length; i++) opisy[i] = rd.ReadString();
            dane = rd.ReadBytes(rd.ReadInt32());
        }
        var unity = RozwiazObiekty(opisy, scena);
        int odtw = 0, pominiete = 0, readonlyPominiete = 0, nieZnalezione = 0;
        var pominieteNazwy = new List<string>();
        using (var ms = new MemoryStream(dane))
        using (var r = new BinaryReader(ms))
        {
            var c = new Czytelnik(r, unity);
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                var dt = c.Typ(); string nazwa = r.ReadString();
                int brakiPrzed = c.braki;
                var v = c.R();
                var f = dt?.GetField(nazwa, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f == null) { nieZnalezione++; continue; }
                // niekompletna wartość (coś nieobsługiwanego w środku) albo obiekt, którego nie ma — zostaje wartość startowa procesu
                if (v is Brak || v is Nierozw || c.braki > brakiPrzed)
                {
                    pominiete++; if (pominieteNazwy.Count < 60) pominieteNazwy.Add(dt.Name + "." + nazwa);
                    continue;
                }
                try
                {
                    object cur = null;
                    try { cur = f.GetValue(null); } catch { }
                    if (f.IsInitOnly)
                    {
                        if (WMiejscu(cur, v)) { odtw++; continue; }
                        if (Equals(cur, v)) { odtw++; continue; }
                        try { f.SetValue(null, v); odtw++; }
                        catch { readonlyPominiete++; if (pominieteNazwy.Count < 60) pominieteNazwy.Add(dt.Name + "." + nazwa + " (readonly)"); }
                        continue;
                    }
                    // kolekcje: w miejscu, gdy proces ma już tę samą (zachowany porównywacz z inicjalizatora)
                    if (v is IDictionary || (v != null && (Kolekcja(v.GetType(), typeof(HashSet<>)))))
                        if (WMiejscu(cur, v)) { odtw++; continue; }
                    if (v == null && f.FieldType.IsValueType) { pominiete++; continue; }
                    f.SetValue(null, v); odtw++;
                }
                catch (Exception e) { pominiete++; if (pominieteNazwy.Count < 60) pominieteNazwy.Add(dt.Name + "." + nazwa + " (" + e.GetType().Name + ")"); }
            }
            Debug.Log("BRAXHORN_POSTEP_STATYCZNE odczyt: pól odtworzonych " + odtw + " z " + n + ", zostawione startowe " + pominiete + ", readonly bez zmiany " + readonlyPominiete
                      + ", pól już nie ma w kodzie " + nieZnalezione + ", obiektów Unity " + unity.Length + " (nie znalezione: " + unity.Count(o => !o) + ", odwołań bez obiektu " + c.nierozwiazane
                      + "), błędy przypisań " + c.bledyPol + (pominieteNazwy.Count > 0 ? " — startowe: " + string.Join(", ", pominieteNazwy) : ""));
        }
        return odtw;
    }
}
