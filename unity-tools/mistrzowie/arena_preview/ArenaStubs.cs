// Stand-ins used only by the arena hall generator (BraxChampionsArena + murals).
using System;
using UnityEngine;
public static class BraxChampionsVIPSeats { public static int Generate(Transform root) => 0; }

// This mesh-only preview does not import the FBX or initialise Unity Camera components.
public static class BraxArenaTVMocowanie
{
    public static void Montuj(Transform rodzic, int nr, Vector3 srodek, float r, float slup, float spodEkranu, BraxWidocznoscWnetrza strefa)
    {
        if (!rodzic || nr != 1 || r <= 0 || slup <= 0 || spodEkranu <= slup || !strefa)
            throw new InvalidOperationException("Nieprawidłowe mocowanie kamer A1");
    }
}

public static class BraxSedziaImport
{
    public static void Montuj(Transform rodzic, int nr, Vector3 srodek, float r)
    {
        if (!rodzic || nr != 1 || r <= 0 || srodek.y <= 0)
            throw new InvalidOperationException("Nieprawidłowa pozycja sędziego A1");
    }
}
