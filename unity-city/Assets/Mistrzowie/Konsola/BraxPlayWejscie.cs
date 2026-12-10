using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: the pad (owner 05:14 "na joysticku grasz"): its buttons as bits and its left stick, read once a
// logic step; what was pressed this step (Wcisnal) and held (Trzyma). The console in the game fills it from the touch pad on
// the screen, a real gamepad or the keyboard (BraxPlayKonsola); the previews from their script.
public sealed class BraxPlayWejscie
{
    public const int Gora = 1, Dol = 2, Lewo = 4, Prawo = 8, A = 16, B = 32, X = 64, Y = 128, Start = 256, Wstecz = 512;
    public int trzymane, poprzednie;
    public float osX, osY;                                  // the left stick, -1..1 (up = -1)
    float powtorz; int powtarzany;

    public bool Trzyma(int b) => (trzymane & b) != 0;
    public bool Wcisnal(int b) => (trzymane & b) != 0 && (poprzednie & b) == 0;
    public bool Puscil(int b) => (trzymane & b) == 0 && (poprzednie & b) != 0;
    /// <summary>A direction pressed now or held long enough to repeat (the menus: hold to run along the list).</summary>
    public bool Nawigacja(int b) => Wcisnal(b) || (powtarzany == b && powtorz <= 0f && Trzyma(b));

    public void Krok(int nowe, float x, float y, float dt)
    {
        // the stick as the cross too (menus), with a dead zone
        if (x < -.5f) nowe |= Lewo; else if (x > .5f) nowe |= Prawo;
        if (y < -.5f) nowe |= Gora; else if (y > .5f) nowe |= Dol;
        poprzednie = trzymane; trzymane = nowe; osX = Math.Abs(x) < .15f ? 0f : x; osY = Math.Abs(y) < .15f ? 0f : y;
        int kier = trzymane & (Gora | Dol | Lewo | Prawo);
        if (kier != powtarzany) { powtarzany = kier; powtorz = .42f; }
        else if (powtorz <= 0f) powtorz = .11f;
        else powtorz -= dt;
    }

    /// <summary>Steering -1..1: the stick, else the cross.</summary>
    public float Skret => osX != 0f ? osX : (Trzyma(Lewo) ? -1f : 0f) + (Trzyma(Prawo) ? 1f : 0f);
    public float Pion => osY != 0f ? osY : (Trzyma(Gora) ? -1f : 0f) + (Trzyma(Dol) ? 1f : 0f);
}
