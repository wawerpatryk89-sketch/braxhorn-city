using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// JĘZYKI GRY (właściciel, 26.12.2026, 15:06: „ta gra ma iść na cały świat”). Dubbing po polsku i angielsku, napisy i menu w tylu językach, ile jest tabel.
// Tabele: Resources/Jezyki/en.txt (polski TAB angielski) i <kod>.txt (angielski TAB język). Kod gry dalej pisze po polsku albo przez T(klucz): Auto() szuka gotowego napisu,
// a gdy tekst jest sklejony z kilku części albo ma liczby, tłumaczy go po kawałku. Czego nie ma w tabeli, zostaje bez zmian i trafia do spisu braków (tylko w edytorze).
// Jezyk PL/EN zostaje dla starego kodu: każdy język poza polskim liczy się tam jako EN, a na jego język zamienia go dopiero Swiat().
public static partial class BraxTeksty
{
    public sealed class Opis { public string kod, nazwa; public SystemLanguage[] system; }
    static readonly Opis[] Wszystkie =
    {
        new Opis { kod = "pl", nazwa = "Polski", system = new[] { SystemLanguage.Polish } }, new Opis { kod = "en", nazwa = "English", system = new[] { SystemLanguage.English } },
        new Opis { kod = "de", nazwa = "Deutsch", system = new[] { SystemLanguage.German } }, new Opis { kod = "fr", nazwa = "Français", system = new[] { SystemLanguage.French } }, new Opis { kod = "es", nazwa = "Español", system = new[] { SystemLanguage.Spanish } },
        new Opis { kod = "pt", nazwa = "Português (Brasil)", system = new[] { SystemLanguage.Portuguese } }, new Opis { kod = "zh", nazwa = "简体中文", system = new[] { SystemLanguage.Chinese, SystemLanguage.ChineseSimplified } }, new Opis { kod = "ja", nazwa = "日本語", system = new[] { SystemLanguage.Japanese } },
    };
    const string KKod = "braxhorn_jezyk_kod", KMowa = "braxhorn_mowa"; static string kod = "pl", mowa = ""; static List<Opis> dostepne;
    /// <summary>języki, które mają tabelę; polski i angielski są zawsze</summary>
    public static List<Opis> Dostepne { get { if (dostepne == null) { dostepne = new List<Opis>(); foreach (var o in Wszystkie) if (o.kod == "pl" || o.kod == "en" || Resources.Load<TextAsset>("Jezyki/" + o.kod)) dostepne.Add(o); } return dostepne; } }
    public static string Kod { get { Wczytaj(); return kod; } }
    public static string Nazwa { get { Wczytaj(); foreach (var o in Dostepne) if (o.kod == kod) return o.nazwa; return "Polski"; } }
    /// <summary>język dubbingu: „pl” albo „en”; kto sam nie wybrał, słyszy polski przy polskim, a angielski przy każdym innym</summary>
    public static string Mowa { get { Wczytaj(); return mowa != "" ? mowa : kod == "pl" ? "pl" : "en"; } set { Wczytaj(); mowa = value; Wersja++; try { PlayerPrefs.SetString(KMowa, value); PlayerPrefs.Save(); } catch { } } }

    static void WczytajKod()
    {
        string k = ""; int stary = -1; try { k = PlayerPrefs.GetString(KKod, ""); mowa = PlayerPrefs.GetString(KMowa, ""); stary = PlayerPrefs.GetInt(Klucz, -1); } catch { }
        if (k == "" && stary >= 0) k = stary == 0 ? "pl" : "en"; if (k == "") { k = "en"; foreach (var o in Dostepne) if (Array.IndexOf(o.system, Application.systemLanguage) >= 0) k = o.kod; } bool jest = false; foreach (var o in Dostepne) jest |= o.kod == k; Przyjmij(jest ? k : "en");
    }
    static void Przyjmij(string k) { kod = k; jezyk = k == "pl" ? Jezyk.PL : Jezyk.EN; pamiec.Clear(); swiat = null; }
    public static void UstawKod(string k) { Wczytaj(); if (k == kod) return; Przyjmij(k); Wersja++; try { PlayerPrefs.SetString(KKod, k); PlayerPrefs.SetInt(Klucz, (int)jezyk); PlayerPrefs.Save(); } catch { } }
    public static void Nastepny(int kierunek) { var l = Dostepne; int i = l.FindIndex(o => o.kod == Kod); UstawKod(l[((i + kierunek) % l.Count + l.Count) % l.Count].kod); }

    // ---------------- tabele ----------------
    static Dictionary<string, string> en, swiat; static readonly Dictionary<string, string> pamiec = new Dictionary<string, string>();
    static Dictionary<string, string> Tab(string k)
    {
        var d = new Dictionary<string, string>(); foreach (var t in Resources.LoadAll<TextAsset>("Jezyki")) { if (t.name != k && !t.name.StartsWith(k + "_")) continue; foreach (var l0 in t.text.Split('\n')) { var l = l0.TrimEnd('\r'); int i = l.IndexOf('\t'); if (i <= 0 || l[0] == '\uFEFF' && i == 1) continue; d[l.Substring(0, i).TrimStart('\uFEFF').Replace("\\n", "\n")] = l.Substring(i + 1).Replace("\\n", "\n"); } } return d;
    }
    /// <summary>angielski napis w wybranym języku świata</summary>
    public static string Swiat(string s) { if (kod == "pl" || kod == "en" || string.IsNullOrEmpty(s)) return s; if (swiat == null) swiat = Tab(kod); return swiat.TryGetValue(s, out var w) ? w : s; }

    /// <summary>gotowy napis z gry (po polsku albo po angielsku) w języku gracza</summary>
    public static string Auto(string s)
    {
        Wczytaj(); if (kod == "pl" || string.IsNullOrEmpty(s) || s.Length < 2) return s; if (pamiec.TryGetValue(s, out var w)) return w; if (en == null) en = Tab("en"); if (pamiec.Count > 4000) pamiec.Clear();
        w = Calosc(s); if (w == null) { bool cos = false; w = Kawalki(s, 0, ref cos); if (!cos) { w = s; Brak(s); } } pamiec[s] = w; return w;
    }
    static string Calosc(string s)
    {
        if (en.TryGetValue(s, out var w)) return Swiat(w); if (kod != "en" && Swiat(s) is string x && x != s) return x;
        // liczby zamieniam na #, żeby „+10 l” i „+20 l” były jednym wpisem
        bool cyfra = false; foreach (char c in s) if (c >= '0' && c <= '9') { cyfra = true; break; } if (!cyfra) return null; var wz = new StringBuilder(); var li = new List<string>(); for (int i = 0; i < s.Length;) { if (s[i] < '0' || s[i] > '9') { wz.Append(s[i++]); continue; } int j = i; while (j < s.Length && (s[j] >= '0' && s[j] <= '9' || (s[j] == ',' || s[j] == '.' || s[j] == ':') && j + 1 < s.Length && s[j + 1] >= '0' && s[j + 1] <= '9')) j++; li.Add(s.Substring(i, j - i)); wz.Append('#'); i = j; }
        string k = wz.ToString(); if (k.Trim(' ', '#', '%', '+', '-', '/', '·', '•', 'x', '°').Length < 2) return s; if (!en.TryGetValue(k, out w)) return null; w = Swiat(w); var o = new StringBuilder(); int nr = 0; foreach (char c in w) if (c == '#' && nr < li.Count) o.Append(li[nr++]); else o.Append(c); return o.ToString();
    }
    static readonly string[] Dzielniki = { "\n", "   /   ", "   •   ", "   ·   ", " • ", " · ", " — ", " / ", ": ", ". ", ", ", "  " };
    static string Kawalki(string s, int od, ref bool cos)
    {
        string t = s.Trim(); if (t.Length < 2) return s; var c = Calosc(t); if (c != null) { if (c != t) cos = true; return s.Replace(t, c); }
        for (int d = od; d < Dzielniki.Length; d++) if (t.IndexOf(Dzielniki[d], StringComparison.Ordinal) > 0) { var cz = t.Split(new[] { Dzielniki[d] }, StringSplitOptions.None); for (int i = 0; i < cz.Length; i++) cz[i] = Kawalki(cz[i], d + 1, ref cos); return s.Replace(t, string.Join(Dzielniki[d], cz)); }
        // początek znany, koniec to nazwa własna („Zadzwoń do Kamil”)
        for (int i = t.LastIndexOf(' '); i > 2; i = t.LastIndexOf(' ', i - 1)) if (en.TryGetValue(t.Substring(0, i) + " *", out var w)) { cos = true; return s.Replace(t, Swiat(w).Replace("*", t.Substring(i + 1))); }
        return s;
    }

    // ---------------- spis braków: gra sama mówi, czego jeszcze nie przetłumaczono ----------------
#if UNITY_EDITOR
    static readonly HashSet<string> braki = new HashSet<string>();
    static void Brak(string s) { bool litery = false; foreach (char c in s) if (char.IsLetter(c)) { litery = true; break; } if (!litery || !braki.Add(s)) return; try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "..", "..", "pilot", "brak_tlumaczen.txt"), s.Replace("\n", "\\n") + "\n"); } catch { } }
#else
    static void Brak(string s) { }
#endif
}
