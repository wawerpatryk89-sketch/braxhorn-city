#if BRAX_WINDOWS
using UnityEngine;

// EKRAN STARTOWY NA KOMPUTER, wspólny dla całej gry BRAXHORN CITY. Obraz właściciela z 22.12.2026 bez zmian (Brax i Nyxa nad miastem): „daj to zdjęcie na razie
// jak jest”. Napisy GRAJ, USTAWIENIA, WYJŚCIE są namalowane na obrazie; tu tylko pola nad nimi i dwie zielone kreski przy wybranym. Myszka, strzałki / W S i
// ENTER, pad. BraxEkranStartowy oddaje tu rysowanie i wybór (naloz_windows.py). Wynik: 0 nic, 1 graj, 2 ustawienia; WYJŚCIE zamyka grę.
public static class BraxMenuStart
{
    // pola napisów na obrazie 1280 × 720
    static readonly Rect[] Napisy = { new Rect(600f, 470f, 95f, 30f), new Rect(574f, 513f, 149f, 30f), new Rect(597f, 557f, 107f, 30f) };
    static int wybrany; static Vector3 mysz; static float gal;
    public static Texture2D Tlo() => Resources.Load<Texture2D>("StartMM/Tlo");

    // cały obraz widoczny na każdym ekranie, nic nie jest ucięte
    static Rect Obraz() { float W = Screen.width, H = Screen.height, s = Mathf.Min(W / 1280f, H / 720f); return new Rect((W - 1280f * s) * .5f, (H - 720f * s) * .5f, 1280f * s, 720f * s); }
    static Rect Pole(int i, float zapas) { var o = Obraz(); float s = o.width / 1280f; var n = Napisy[i]; return new Rect(o.x + (n.x - zapas) * s, o.y + n.y * s - 6f * s, (n.width + 2f * zapas) * s, n.height * s + 12f * s); }

    public static int Wybor()
    {
        int d = 0; if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || BraxPad.Wcisnal(BraxPad.P.Dol)) d = 1; if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || BraxPad.Wcisnal(BraxPad.P.Gora)) d = -1;
        float y = BraxPad.L.y; if (Mathf.Abs(y) < .3f) gal = 0f; else if (gal == 0f && Mathf.Abs(y) > .6f) { gal = 1f; d = y > 0f ? -1 : 1; }
        if (d != 0) wybrany = (wybrany + d + Napisy.Length) % Napisy.Length;
        var m = Input.mousePosition; bool klik = Input.GetMouseButtonDown(0), nad = false; var g = new Vector2(m.x, Screen.height - m.y);
        for (int i = 0; i < Napisy.Length; i++) if (Pole(i, 40f).Contains(g)) { nad = true; if (klik || (m - mysz).sqrMagnitude > 4f) wybrany = i; }
        mysz = m; if (!(klik && nad) && !BraxPC.Potwierdz) return 0;
        if (wybrany == 2) { Application.Quit(); return 0; }
        return wybrany + 1;
    }

    public static void Rysuj(Texture2D tlo, bool menu)
    {
        if (!tlo || Event.current.type != EventType.Repaint) return;
        var c0 = GUI.color; GUI.color = Color.black; GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = c0;
        var o = Obraz(); GUI.DrawTexture(o, tlo, ScaleMode.StretchToFill); if (!menu) return;
        float s = o.width / 1280f; var p = Pole(wybrany, 0f); GUI.color = new Color(.25f, 1f, .42f);
        foreach (float x in new[] { p.x - 34f * s, p.xMax + 12f * s }) GUI.DrawTexture(new Rect(x, p.center.y - 1.2f * s, 22f * s, Mathf.Max(2f, 2.4f * s)), Texture2D.whiteTexture);
        GUI.color = c0;
    }
}
#endif
