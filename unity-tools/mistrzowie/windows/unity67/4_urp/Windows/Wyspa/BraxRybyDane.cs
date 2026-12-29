#if BRAX_WINDOWS
using System;
using UnityEngine;

/// <summary>Gatunki ryb wyspy: te same modele co przy rafie w mieście. Plik Resources/Wyspa/ryby.asset robi polecenie „zwyspa ryby”.</summary>
public sealed class BraxRybyDane : ScriptableObject
{
    [Serializable] public sealed class Gatunek { public string nazwa; public Mesh siatka; public Material[] mat = Array.Empty<Material>(); public bool slodka; public int ile = 9; public float rozstaw = 1.1f, predkosc = .7f, pol = .15f; }
    public Gatunek[] gatunki = Array.Empty<Gatunek>();
}
#endif
