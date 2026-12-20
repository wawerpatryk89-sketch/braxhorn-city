using System;
using System.IO;
using System.Linq;
using Braxhorn.H4;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Parking komisariatu Z935. Brak aktywnej trasy, zleceń i stref odholowania.
public static class BraxParkingH4
{
    public const int Pola = 3;
    const string Model = "Assets/Braxhorn/H4/Model/BRAXHORN_H4.bxh4";
    const string Nazwa = "BRAXHORN H4 | postój przy komisariacie";
    const float Tyl = 886f, Koniec = 914.9f;
    static float K => BraxClaudeOsiedle.K;
    static float X => BraxChampionsSzpitalPolicja.PolicjaX0 + 45f;
    static float Przod => Tyl + (Koniec - Tyl) * Pola / 8f;
    static float Z => (Tyl + Przod) * .5f;

    static Transform Parking(Scene scene)
    {
        var dzialka = scene.GetRootGameObjects().SingleOrDefault(g =>
            g.name.StartsWith(BraxChampionsSzpitalPolicja.Nazwa + " |", StringComparison.Ordinal));
        var plac = dzialka ? dzialka.transform.Find("Parking Policja") : null;
        if (!plac) throw new InvalidDataException("H4 | brak parkingu policji Z935");
        return plac;
    }

    static float Asfalt(Transform plac, float x, float z)
    {
        var pole = plac.GetComponentsInChildren<BoxCollider>(true).Single(c => c.name == "Aleja i miejsca");
        if (!pole.Raycast(new Ray(new Vector3(x, 5f, z), Vector3.down), out var hit, 6f) ||
            hit.normal.y < .99f || Mathf.Abs(hit.point.y - BraxChampionsSzpitalPolicja.PoziomR1) > .005f)
            throw new InvalidDataException("H4 | brak nawierzchni pod kołami");
        return hit.point.y;
    }

    static MeshRenderer Opona(Transform kolo, int lod)
    {
        var czesc = kolo.Find(kolo.name + "_LOD" + lod);
        var r = czesc ? czesc.GetComponent<MeshRenderer>() : null;
        if (!r || !r.GetComponent<MeshFilter>().sharedMesh)
            throw new InvalidDataException("H4 | brak siatki koła " + kolo.name);
        return r;
    }

    static void Ustaw(Transform plac)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!prefab || !prefab.GetComponent<H4Rig>()) throw new InvalidDataException("H4 | brak importu modelu");
        var g = Object.Instantiate(prefab, plac, false);
        g.name = Nazwa;
        // Importer H4 już nadał skalę. Przód +Z, w stronę wyjazdu na Z935.
        g.transform.SetPositionAndRotation(new Vector3(X * K, 0, Z * K), Quaternion.identity);
        var serwis = g.GetComponent<H4Service>();
        serwis.enabled = false;
        var body = g.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var kola = g.GetComponentsInChildren<Transform>(true)
            .Where(t => t.parent == g.transform && t.name.StartsWith("Wheel", StringComparison.Ordinal)).ToArray();
        if (kola.Length != 6) throw new InvalidDataException("H4 | niekompletne osie");
        foreach (var kolo in kola)
        {
            // Siatki uproszczone mają inne promienie. Zachowaj szerokość opony i położenie osi.
            var wzor = Opona(kolo, 0).GetComponent<MeshFilter>().sharedMesh.bounds;
            for (int i = 1; i < 3; i++)
            {
                var r = Opona(kolo, i);
                var b = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                if (b.size.y <= 0 || b.size.z <= 0) throw new InvalidDataException("H4 | zerowy promień koła");
                var skala = new Vector3(1f, wzor.size.y / b.size.y, wzor.size.z / b.size.z);
                r.transform.localScale = skala;
                var delta = wzor.center - Vector3.Scale(skala, b.center);
                r.transform.localPosition = new Vector3(0f, delta.y, delta.z);
            }
        }
        Physics.SyncTransforms();
        var dol = kola.Min(k => Opona(k, 0).bounds.min.y);
        float y = Asfalt(plac, X * K, Z * K);
        g.transform.position += Vector3.up * (y - dol);
        Physics.SyncTransforms();
    }

    public static void Postaw()
    {
        var scene = SceneManager.GetActiveScene();
        var plac = Parking(scene);
        if (!plac.GetComponentInChildren<H4Rig>(true))
        {
            for (int i = 0; i < 2; i++)
            {
                BraxChampionsFoundation.Optional("H4 | postój przy komisariacie", () =>
                {
                    Ustaw(plac);
                    Sprawdz(scene);
                });
                if (plac.GetComponentInChildren<H4Rig>(true)) break;
            }
        }
        Sprawdz(scene);
    }

    public static void Sprawdz(Scene scene)
    {
        var plac = Parking(scene);
        var h = plac.GetComponentsInChildren<H4Rig>(true).SingleOrDefault();
        if (!h || h.transform.parent != plac || !h.gameObject.activeInHierarchy || h.name != Nazwa ||
            !h.GetComponent<H4Equipment>() || !h.GetComponent<H4Service>() || h.GetComponent<H4Service>().enabled ||
            !h.GetComponent<Rigidbody>() || !h.GetComponent<Rigidbody>().isKinematic || h.GetComponent<Rigidbody>().useGravity ||
            Mathf.Abs(h.transform.position.x - X * K) > .005f || Mathf.Abs(h.transform.position.z - Z * K) > .005f ||
            Vector3.Dot(h.transform.forward, Vector3.forward) < .9999f ||
            (h.transform.lossyScale - Vector3.one * H4Rig.K).sqrMagnitude > .000001f)
            throw new InvalidDataException("H4 | nieprawidłowy postój na parkingu policji");
        Physics.SyncTransforms();
        foreach (string strona in new[] { "L", "R" })
        for (int i = 0; i < 3; i++)
        {
            var kolo = h.transform.Find("Wheel" + strona + i);
            if (!kolo) throw new InvalidDataException("H4 | brak koła");
            float y = Asfalt(plac, kolo.position.x, kolo.position.z);
            for (int j = 0; j < 3; j++)
                if (Mathf.Abs(Opona(kolo, j).bounds.min.y - y) > .005f)
                    throw new InvalidDataException("H4 | kontakt z nawierzchnią " + kolo.name + " LOD" + j);
        }
        void MiesciSie(Bounds b)
        {
            if (b.min.x < (X - 3f) * K + 1f || b.max.x > (X + 3f) * K - 1f ||
                b.min.z < (Tyl + .05f) * K + 1f || b.max.z > (Przod - .05f) * K - 1f)
                throw new InvalidDataException("H4 | za mały odstęp od krawędzi zatoki");
        }
        foreach (var r in h.GetComponentsInChildren<MeshRenderer>(true)) MiesciSie(r.bounds);
        foreach (var c in h.GetComponentsInChildren<BoxCollider>()) MiesciSie(c.bounds);
        Debug.Log("H4_Z935_OK | 6 kół, 3 LOD, postój | " + scene.path);
    }
}
