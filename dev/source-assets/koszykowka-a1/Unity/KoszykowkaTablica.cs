// Skladnik modulu KOS_05_Stolik_i_Tablice. Zmienia cyfry tablicy wynikow i wyswietlacza czasu.
// Cyfry 0-9 i puste pole leza w atlasie jedna za druga, wiec wystarczy przesunac UV o 1/11 paska.
using System.Collections.Generic;
using UnityEngine;

public class KoszykowkaTablica : MonoBehaviour
{
    const float Krok = (1980f - 6f) / 4096f / 11f;
    const int Puste = 10;
    readonly Dictionary<string, Mesh> siatki = new Dictionary<string, Mesh>();
    readonly Dictionary<string, Vector2[]> zero = new Dictionary<string, Vector2[]>();

    void Awake()
    {
        foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true))
        {
            if (!f.name.StartsWith("Cyfra_")) continue;
            Mesh m = f.mesh;
            siatki[f.name] = m;
            zero[f.name] = m.uv;
        }
    }

    public void UstawWynik(int a, int b) { Trzy("Cyfra_A_", a); Trzy("Cyfra_B_", b); }
    public void UstawKwarte(int n) { Cyfra("Cyfra_Kwarta", n); }
    public void UstawFaule(int a, int b) { Cyfra("Cyfra_Faule_A", a); Cyfra("Cyfra_Faule_B", b); }

    public void UstawCzas(int sekundy)
    {
        int m = Mathf.Clamp(sekundy / 60, 0, 99), s = Mathf.Max(0, sekundy % 60);
        int[] c = { m / 10, m % 10, s / 10, s % 10 };
        for (int i = 0; i < 4; i++) { Cyfra("Cyfra_Czas_" + (i + 1), c[i]); Cyfra("Cyfra_Zegar_" + (i + 1), c[i]); }
    }

    void Trzy(string n, int w)
    {
        w = Mathf.Clamp(w, 0, 999);
        Cyfra(n + "1", w > 99 ? w / 100 : Puste);
        Cyfra(n + "2", w > 9 ? w / 10 % 10 : Puste);
        Cyfra(n + "3", w % 10);
    }

    public void Cyfra(string nazwa, int c)
    {
        Mesh m;
        if (!siatki.TryGetValue(nazwa, out m)) return;
        Vector2[] uv = (Vector2[])zero[nazwa].Clone();
        for (int i = 0; i < uv.Length; i++) uv[i].x += Mathf.Clamp(c, 0, 10) * Krok;
        m.uv = uv;
    }
}
