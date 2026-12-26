using System;
using UnityEngine;

/// <summary>Zapieczona publiczność (menu MIASTO MISTRZÓW → „Publiczność na trybuny” albo pilot „trybuny”): siatki, materiały i pozy.</summary>
public sealed class BraxTrybunyDane : ScriptableObject
{
    [Serializable] public struct RuchT { public string nazwa; public int start, klatek; public float fps; public bool siedzi; public Vector3 biodra; }
    [Serializable] public sealed class Model { public string nazwa; public Mesh blisko, daleko; public Material[] mat; public Texture2D kosci; public RuchT[] ruchy; }
    public Model[] modele = new Model[0];
}
