#if BRAX_WINDOWS
using System;
using UnityEngine;

/// <summary>spis roślin wyspy dla karty graficznej: rodzaje z trzema poziomami dokładności i miejsca wszystkich sztuk (powstaje w edytorze: „zwyspa karta”)</summary>
public sealed class BraxRoslinySpis : ScriptableObject
{
    [Serializable] public sealed class Poziom { public Mesh siatka; public Material[] mat; }
    [Serializable] public sealed class Rodzaj { public string nazwa; public Poziom[] poziomy; public Vector4 odl; public float srodek, koniec; public int pierwszy, ile; public bool cien; public int detal = -1; public Poziom sredni; public float pol; /* lżejszy średni poziom i od ilu metrów (0 = nie ma) */ }      // koniec: gdzie kończy się czwarty poziom (0 = roślina ma trzy)
          // detal: numer trawy na terenie, sztuki powstają przy starcie
    public Rodzaj[] rodzaje; public Vector4[] sztuki;      // po dwa na sztukę: miejsce i skala; obrót (rad), rodzaj
}
#endif
