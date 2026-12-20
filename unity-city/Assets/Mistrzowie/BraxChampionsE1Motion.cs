using System;
using UnityEngine;

// Motion seats use the normal AKCJA registry and the city's existing camera / touch-control lock.
// Both games, the flyover, sound and city geometry are in the same local HTML file.
public sealed class BraxChampionsE1Motion : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoBezKredytu
{
    public Vector3[] stanowiska = Array.Empty<Vector3>();
    const string Plik = "Mistrzowie/E1Motion.html";
    int fotel = -1;

    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if (fotel >= 0 && BraxChampionsStanowisko.Gra(this, fotel)) BraxChampionsStanowisko.Wstan();
        else Wstal(fotel);
    }

    int PrzyFotelu(Vector3 gracz)
    {
        if (BraxChampionsStanowisko.Aktywne || fotel >= 0) return -1;
        int wynik = -1;
        float odleglosc = 3.3f * 3.3f;
        for (int i = 0; i < stanowiska.Length; i++)
        {
            Vector3 d = gracz - stanowiska[i];
            if (Mathf.Abs(d.y) > 1.65f || d.z > 1.05f) continue;
            float dd = d.x*d.x + d.z*d.z;
            if (dd < odleglosc) { wynik = i; odleglosc = dd; }
        }
        return wynik;
    }
    public string Kontekst(Vector3 gracz)
    {
        int i = PrzyFotelu(gracz);
        return i < 0 ? "" : "VR MOTION · FOTEL 0" + (i+1);
    }

    public bool Wykonaj(Vector3 gracz)
    {
        int i = PrzyFotelu(gracz);
        if (i < 0) return false;
        string adres = Plik + "#seat-" + (i+1);
#if UNITY_ANDROID && !UNITY_EDITOR
        BraxChampionsStanowisko.Wejdz(this,i);
        if (!BraxChampionsStanowisko.Gra(this,i)) return false;
        fotel = i;
        try
        {
            sesja = new Okno("file:///android_asset/" + adres);
            sesja.Start();
        }
        catch (Exception e)
        {
            Debug.LogWarning("E1 VR Motion: " + e.Message);
            BraxChampionsStanowisko.Wstan();
            BraxChampionsGry.Pokaz("NIE UDAŁO SIĘ OTWORZYĆ VR");
        }
#else
        var url = new Uri(System.IO.Path.Combine(Application.streamingAssetsPath, Plik));
        Application.OpenURL(url.AbsoluteUri + "#seat-" + (i+1));
#endif
        return true;
    }

    public string Tytul(int i) => "E1 VR MOTION · 0" + (i+1);
    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        oko = stanowiska[i] + new Vector3(0,1.82f,-2.62f);
        obrot = Quaternion.LookRotation(stanowiska[i] + Vector3.up*1.44f - oko);
    }
    public void Panel(int i, BraxChampionsStanowisko.Ui ui) { }
    public void Wstal(int i)
    {
        fotel = -1;
#if UNITY_ANDROID && !UNITY_EDITOR
        var stare = sesja;
        sesja = null;
        stare?.Zamknij();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    Okno sesja;
    void Update()
    {
        if (sesja == null || !sesja.zakonczone) return;
        string blad = sesja.blad;
        if (BraxChampionsStanowisko.Gra(this, fotel)) BraxChampionsStanowisko.Wstan();
        else Wstal(fotel);
        if (blad == null) return;
        Debug.LogWarning("E1 VR Motion: " + blad);
        BraxChampionsGry.Pokaz("SPRAWDŹ ANDROID SYSTEM WEBVIEW");
    }
    void OnApplicationPause(bool pauza) => sesja?.Pauza(pauza);

    // UI thread owns the Android objects. No Unity calls from Java callbacks.
    sealed class Okno
    {
        readonly string adres;
        AndroidJavaObject okno, widok;
        Klik powrot;
        Koniec koniec;
        volatile bool anulowano;
        internal volatile bool zakonczone;
        internal string blad;
        internal Okno(string url) { adres = url; }

        static void NaEkranie(Action<AndroidJavaObject> fn)
        {
            using(var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) throw new InvalidOperationException("Brak aktywnego okna");
                activity.Call("runOnUiThread",new AndroidJavaRunnable(() =>
                {
                    using (activity) fn(activity);
                }));
            }
        }
        internal void Start() => NaEkranie(Otworz);
        void Otworz(AndroidJavaObject activity)
        {
            if (anulowano) return;
            try
            {
                using(var styles = new AndroidJavaClass("android.R$style"))
                    okno = new AndroidJavaObject("android.app.Dialog",activity,styles.GetStatic<int>("Theme_Black_NoTitleBar_Fullscreen"));
                using(var window = okno.Call<AndroidJavaObject>("getWindow"))
                    window.Call("addFlags",0x01000000); // FLAG_HARDWARE_ACCELERATED
                widok = new AndroidJavaObject("android.webkit.WebView",activity);
                using(var ustawienia = widok.Call<AndroidJavaObject>("getSettings"))
                {
                    ustawienia.Call("setJavaScriptEnabled",true);
                    ustawienia.Call("setDomStorageEnabled",true);
                    ustawienia.Call("setBlockNetworkLoads",true);
                    ustawienia.Call("setAllowContentAccess",false);
                    ustawienia.Call("setAllowFileAccess",false); // android_asset is bundled in the app
                }
                using(var panel = new AndroidJavaObject("android.widget.LinearLayout",activity))
                using(var wroc = new AndroidJavaObject("android.widget.Button",activity))
                using(var wypelnij = new AndroidJavaObject("android.widget.LinearLayout$LayoutParams",-1,0,1f))
                {
                    panel.Call("setOrientation",1);
                    wroc.Call("setText","‹   WRÓĆ DO CENTRUM E1");
                    powrot = new Klik(this);
                    koniec = new Koniec(this);
                    wroc.Call("setOnClickListener",powrot);
                    panel.Call("addView",widok,wypelnij);
                    panel.Call("addView",wroc,-1,-2);
                    okno.Call("setContentView",panel);
                    okno.Call("setOnDismissListener",koniec);
                    okno.Call("show");
                }
                using(var window = okno.Call<AndroidJavaObject>("getWindow"))
                    window.Call("setLayout",-1,-1);
                widok.Call("loadUrl",adres);
            }
            catch(Exception e)
            {
                blad = e.Message;
                Usun();
            }
        }

        internal void Pauza(bool pauza)
        {
            if (anulowano || zakonczone) return;
            try { NaEkranie(a => {
                try { widok?.Call(pauza ? "onPause" : "onResume"); }
                catch(Exception e) { blad = e.Message; Usun(); }
            }); }
            catch(Exception e) { blad = e.Message; zakonczone = true; }
        }
        internal void Zamknij()
        {
            anulowano = true;
            if (!zakonczone) try { NaEkranie(a => Usun()); }
            catch(Exception e) { Debug.LogWarning("E1 zamknięcie VR: " + e.Message); }
        }
        void Usun()
        {
            var d = okno;
            var w = widok;
            okno = widok = null;
            try
            {
                d?.Call("dismiss");
                if (w != null)
                {
                    using(var parent = w.Call<AndroidJavaObject>("getParent"))
                        parent?.Call("removeView",w);
                    w.Call("destroy");
                }
            }
            catch(Exception e) { blad = e.Message; }
            finally { w?.Dispose(); d?.Dispose(); zakonczone = true; }
        }
        sealed class Klik : AndroidJavaProxy
        {
            readonly Okno gra;
            internal Klik(Okno okno) : base("android.view.View$OnClickListener") { gra=okno; }
            [UnityEngine.Scripting.Preserve] public void onClick(AndroidJavaObject v) => gra.Usun();
        }
        sealed class Koniec : AndroidJavaProxy
        {
            readonly Okno gra;
            internal Koniec(Okno okno) : base("android.content.DialogInterface$OnDismissListener") { gra=okno; }
            [UnityEngine.Scripting.Preserve] public void onDismiss(AndroidJavaObject d) => gra.Usun();
        }
    }
#endif
}
