using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// BRAXHORN 10.12.2026 (one mechanism for every region, nothing of a region inside) - the game's data beside the APK (owner 17:19 "Jeżeli tak jest ok to tak"; see
// BraxContentDanePaczka). An APK built with its world outside carries the list Resources/BraxContentDane.json; an APK
// without it works exactly as before (everything inside). Before the game's content starts (BraxContent.Initialize):
//   - everything of the list already unpacked in <the game's folder>/BraxContent/dane-<base> -> nothing shown, the game starts;
//   - else this screen: how many data files are in, the button WYBIERZ PLIK DANYCH (the system's file picker - the same
//     one the updates use, no storage permission), a bar while a file is copied in, checked and unpacked; data files put
//     into .../BraxContent/inbox by hand (a computer, a cable) are taken without the picker.
// A data file is deleted from the inbox once it is unpacked (the phone keeps one copy of the data, not two).
public sealed class BraxContentDane : MonoBehaviour
{
    static BraxContentDane ekran;
    static BraxDaneSpis spis;
    static bool wczytane;
    static string katalog, skrzynka;
    static HashSet<string> nazwy;
    static List<int> brak = new List<int>();

    string komunikat = "";
    bool pracuje, wybiera;
    long zrobione, calosc;
    GUIStyle stTyt, stTxt, stPrz;

    static void Wczytaj()
    {
        if (wczytane) return;
        wczytane = true;
        try
        {
            var zasob = Resources.Load<TextAsset>("BraxContentDane");
            if (!zasob) return;
            var s = JsonUtility.FromJson<BraxDaneSpis>(zasob.text);
            BraxContentDanePaczka.Sprawdz(s);
            string korzen = Path.Combine(Application.persistentDataPath, "BraxContent");
            katalog = Path.Combine(korzen, "dane-" + s.baseId); skrzynka = Path.Combine(korzen, "inbox");
            nazwy = new HashSet<string>(s.files.Select(f => f.name));
            spis = s;
        }
        catch (Exception e) { Debug.LogError("BRAXHORN_DANE spis danych nieczytelny: " + e.Message); spis = null; }
    }

    /// <summary>The APK was built with its world outside (the list is in it).</summary>
    public static bool Wlaczone { get { Wczytaj(); return spis != null; } }

    /// <summary>Where a bundle of the list lies once unpacked (a plain path: Addressables then reads it straight from the
    /// file, as it reads the APK's own); null for what is not of the list or not there - the APK's copy is used.</summary>
    public static string Sciezka(string nazwa)
    {
        Wczytaj();
        if (spis == null || !nazwy.Contains(nazwa)) return null;
        string p = Path.Combine(katalog, nazwa);
        return File.Exists(p) ? p : null;
    }

    public static bool Gotowe { get { Wczytaj(); return spis == null || (brak = BraxContentDanePaczka.Brakujace(spis, katalog)).Count == 0; } }

    /// <summary>Waits (showing the screen) until every data file of this APK is unpacked; at once when they are.</summary>
    public static IEnumerator Przygotuj()
    {
        Wczytaj();
        if (spis == null) yield break;
        Directory.CreateDirectory(katalog); Directory.CreateDirectory(skrzynka);
        foreach (string tmp in Directory.GetFiles(katalog, "*.tmp")) { try { File.Delete(tmp); } catch (IOException) { } }
        if (Gotowe) { Debug.Log("BRAXHORN_DANE dane gry na miejscu: " + spis.files.Length + " plików"); yield break; }
        var go = new GameObject("BRAXHORN dane gry"); DontDestroyOnLoad(go);
        ekran = go.AddComponent<BraxContentDane>();
        int usypianie = Screen.sleepTimeout; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Debug.Log("BRAXHORN_DANE brakuje plików danych: " + string.Join(", ", BraxContentDanePaczka.Brakujace(spis, katalog)) + " z " + spis.parts.Length);
        float nast = 0f;
        while (true)
        {
            if (!ekran.pracuje && Time.realtimeSinceStartup >= nast)
            {
                nast = Time.realtimeSinceStartup + 1f;
                if (Gotowe) break;
                // data files put into the inbox by hand, or left there by an import that was cut off: only a whole one
                // (its length is a data file's of this APK - a file still being copied in is left alone)
                if (!ekran.wybiera)
                {
                    string plik = Directory.GetFiles(skrzynka, "*.zip").FirstOrDefault(z => { long d = new FileInfo(z).Length; return spis.parts.Any(c => c.bytes == d); });
                    if (plik != null) ekran.StartCoroutine(ekran.Import(plik));
                }
            }
            yield return null;
        }
        Screen.sleepTimeout = usypianie;
        Destroy(go); ekran = null;
        Debug.Log("BRAXHORN_DANE wszystkie pliki danych wczytane");
    }

    void Wybierz()
    {
        if (pracuje) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        // pressed again while a file is being copied in: the picker itself ignores it (one at a time), nothing is lost
        wybiera = true; komunikat = "Po wybraniu pliku gra go kopiuje. To potrwa kilka minut.";
        try
        {
            using (var picker = new AndroidJavaClass("com.braxhorn.content.BraxContentPicker"))
                picker.CallStatic("open", gameObject.name, skrzynka);
        }
        catch (Exception e) { wybiera = false; komunikat = "Nie można otworzyć wyboru pliku: " + e.Message; }
#else
        komunikat = "Włóż pliki danych do folderu: " + skrzynka;
#endif
    }

    // the picker's answer (BraxContentPicker.java sends it by this name): the copied file's path, "" = nothing chosen, ERROR:...
    public void OnUpdatePicked(string value)
    {
        wybiera = false;
        if (string.IsNullOrEmpty(value)) { komunikat = ""; return; }
        if (value.StartsWith("ERROR:", StringComparison.Ordinal)) { komunikat = value.Substring(6); return; }
        string pelna = Path.GetFullPath(value), tu = Path.GetFullPath(skrzynka) + Path.DirectorySeparatorChar;
        if (!pelna.StartsWith(tu, StringComparison.Ordinal)) { komunikat = "Nieprawidłowy plik."; return; }
        if (!pracuje) StartCoroutine(Import(pelna));
    }

    IEnumerator Import(string zip)
    {
        pracuje = true; zrobione = 0; calosc = 0; komunikat = "Sprawdzanie pliku danych…";
        var praca = Task.Run(() =>
        {
            int czesc = BraxContentDanePaczka.KtoraCzesc(zip, spis);
            if (czesc == 0) throw new InvalidDataException("To nie jest plik danych tej wersji gry.");
            Interlocked.Exchange(ref calosc, spis.files.Where(f => f.part == czesc).Sum(f => f.bytes));
            return BraxContentDanePaczka.Wypakuj(zip, katalog, spis, n => Interlocked.Add(ref zrobione, n));
        });
        while (!praca.IsCompleted)
        {
            if (Interlocked.Read(ref calosc) > 0) komunikat = "Wczytywanie danych gry…";
            yield return null;
        }
        if (praca.IsFaulted)
        {
            var e = praca.Exception.GetBaseException();
            komunikat = e is IOException && !(e is InvalidDataException) ? "Nie udało się zapisać danych. Sprawdź wolne miejsce w telefonie. (" + e.Message + ")" : "Plik odrzucony: " + e.Message;
            Debug.LogWarning("BRAXHORN_DANE " + komunikat);
        }
        else { komunikat = "Plik danych " + praca.Result + " z " + spis.parts.Length + " wczytany."; Debug.Log("BRAXHORN_DANE " + komunikat); }
        // the unpacked file goes (one copy of the data on the phone); a rejected one too - it would be tried again for ever
        try { File.Delete(zip); } catch (IOException) { }
        pracuje = false;
    }

    float kopiaKiedy; long kopiaBajty;
    // what the picker has copied in so far (its file in the inbox while it is being written), looked at twice a second
    long Kopiowane()
    {
        if (Time.realtimeSinceStartup < kopiaKiedy) return kopiaBajty;
        kopiaKiedy = Time.realtimeSinceStartup + .5f;
        try { kopiaBajty = Directory.GetFiles(skrzynka, "*.partial").Sum(f => new FileInfo(f).Length); } catch (IOException) { }
        return kopiaBajty;
    }

    void OnGUI()
    {
        if (spis == null) return;
        GUI.depth = -40;
        float W = Screen.width, H = Screen.height, j = Mathf.Round(H * .045f);
        if (stTyt == null)
        {
            stTyt = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(j * 1.5f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            stTxt = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(j * .95f), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            stPrz = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(j * 1.15f), fontStyle = FontStyle.Bold };
            stTyt.normal.textColor = Color.white; stTxt.normal.textColor = new Color(.86f, .88f, .92f);
        }
        Color c0 = GUI.color; GUI.color = new Color(.03f, .04f, .06f, 1f);
        GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = c0;
        float sz = Mathf.Min(W * .86f, H * 1.5f), x = (W - sz) * .5f, y = H * .12f;
        GUI.Label(new Rect(x, y, sz, j * 2.2f), "BRAXHORN — DANE GRY", stTyt); y += j * 2.8f;
        int sa = spis.parts.Length - brak.Count;
        GUI.Label(new Rect(x, y, sz, j * 2.6f), "Gra potrzebuje plików danych pobranych razem z APK.\nWczytane: " + sa + " z " + spis.parts.Length +
                  (brak.Count > 0 ? "   ·   brakuje: " + string.Join(", ", brak.Select(i => spis.parts[i - 1].name)) : ""), stTxt);
        y += j * 3.4f;
        if (pracuje)
        {
            long c = Interlocked.Read(ref calosc), z = Interlocked.Read(ref zrobione);
            float p = c > 0 ? Mathf.Clamp01((float)((double)z / c)) : 0f;
            GUI.color = new Color(1f, 1f, 1f, .14f); GUI.DrawTexture(new Rect(x, y, sz, j), Texture2D.whiteTexture);
            GUI.color = new Color(.95f, .72f, .16f, 1f); GUI.DrawTexture(new Rect(x, y, sz * p, j), Texture2D.whiteTexture); GUI.color = c0;
            y += j * 1.5f;
            if (c > 0) GUI.Label(new Rect(x, y, sz, j * 1.4f), Mathf.RoundToInt(p * 100f) + " %   ·   " + (z / 1000000) + " z " + (c / 1000000) + " MB", stTxt);
            y += j * 1.8f;
        }
        else
        {
            float bw = Mathf.Min(sz, H * 1.0f), bh = j * 2.6f;
            if (GUI.Button(new Rect((W - bw) * .5f, y, bw, bh), "WYBIERZ PLIK DANYCH", stPrz)) Wybierz();
            y += bh + j * .8f;
            if (wybiera && Kopiowane() > 0) { GUI.Label(new Rect(x, y, sz, j * 1.4f), "skopiowano " + (Kopiowane() / 1000000) + " MB", stTxt); y += j * 1.6f; }
        }
        if (!string.IsNullOrEmpty(komunikat)) GUI.Label(new Rect(x, y, sz, j * 3.4f), komunikat, stTxt);
    }
}
