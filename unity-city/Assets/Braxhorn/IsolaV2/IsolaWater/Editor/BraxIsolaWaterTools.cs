using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace BRAXHORN.Isola.EditorTools
{
    // Explicit user action only. No startup hooks, asset processing or automatic saves.
    public static class BraxIsolaWaterTools
    {
        [MenuItem("BRAXHORN/Isola d'Oro/Podłącz wodę na zaznaczonej willi")]
        static void Install()
        {
            var root=Selection.activeGameObject;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !root || !root.scene.IsValid() || EditorUtility.IsPersistent(root))
                throw new InvalidOperationException("Zaznacz korzeń pojedynczej instancji willi w scenie, poza Play Mode.");
            var shader=Shader.Find("BRAXHORN/IsolaAcqua");
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Sprawdź kompilację shadera IsolaAcqua dla Built-in.");
            bool adding=!root.TryGetComponent<BraxIsolaWater>(out var w);
            if (adding) w=Undo.AddComponent<BraxIsolaWater>(root);
            Undo.RecordObject(w,"Isola • Woda");
            w.waterShader=shader;
            w.Resolve();
            var problem=w.Problem();
            if (problem!=null)
            {
                if (adding) Undo.DestroyObjectImmediate(w);
                throw new InvalidOperationException(problem);
            }
            if (PrefabUtility.IsPartOfPrefabInstance(w)) PrefabUtility.RecordPrefabInstancePropertyModifications(w);
            EditorUtility.SetDirty(w);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("ISOLA • Konfiguracja poprawna. Zapisz scenę i sprawdź wodę w Play Mode.",w);
        }

        [MenuItem("BRAXHORN/Isola d'Oro/Test wody w Play Mode")]
        static void Test()
        {
            var selected=Selection.activeGameObject;
            var w=selected?selected.GetComponent<BraxIsolaWater>():null;
            if (!Application.isPlaying || !w || !w.Pool || !w.Spa)
                throw new InvalidOperationException("W Play Mode zaznacz willę z obiema powierzchniami wody.");
            Require(w.Problem()==null,"Niewłaściwa geometria lub shader");
            Require(!ShaderUtil.ShaderHasError(w.waterShader),"Błąd shadera");
            foreach (var surface in new [] {w.Pool,w.Spa})
            {
                var trigger=surface.GetComponent<BoxCollider>();
                Require(trigger && trigger.enabled && trigger.isTrigger,"Kontakt nie jest aktywnym triggerem");
                var r=surface.GetComponent<MeshRenderer>();
                Require(r && r.enabled && r.sharedMaterial.shader==w.waterShader,"Zły materiał");
                Require(surface.Splash(surface.transform.position),"Impuls w środku niecki odrzucony");
                Require(!surface.Splash(surface.transform.TransformPoint(100f,0,0)),"Impuls poza wodą przyjęty");
            }
            foreach (var r in new [] {w.pool,w.spa,w.overflow}) if (r)
                foreach (var c in r.GetComponents<Collider>())
                    Require(!c.enabled || c.isTrigger,"Kolizja na lustrze wody");
            Physics.SyncTransforms();
            float sign=Mathf.Sign(w.Pool.transform.localPosition.z);
            foreach (float x in new [] {-12.32f,0f,12.32f})
            {
                var start=w.transform.TransformPoint(x,5.1f,sign*18.03f);
                float scale=w.transform.lossyScale.y;
                Require(Physics.Raycast(start,Vector3.down,out var hit,2.1f*scale,~0,QueryTriggerInteraction.Ignore),
                    "Brak fizycznego dna");
                Require(Mathf.Abs(w.transform.InverseTransformPoint(hit.point).y-3.397f)<.04f,
                    "Coś zasłania fizyczne dno lub ma ono zły poziom");
            }
#if !BRAX_ISOLA_STANDALONE
            var zones=w.Pool.transform.parent.GetComponentsInChildren<BraxChampionsPoolSwimVolume>();
            Require(zones.Length==9,"Brak dziewięciu stref miasta");
            foreach (var z in zones)
                Require(z.waterSurface==w.Pool.transform && z.allowsSwimming && z.GetComponent<BoxCollider>().isTrigger,
                    "Nieprawidłowa strefa pływania");
            var edges=w.Pool.transform.parent.GetComponentsInChildren<BraxBasenStatku>();
            Require(edges.Length==2 && edges[0].strefa && edges[1].strefa,"Nieprawidłowe punkty wejścia");
#endif
            Debug.Log("ISOLA • Test geometrii, powierzchni i impulsów zakończony. Sprawdź odrębnie wejście postaci, animacje i wyjście.",w);
        }

        static void Require(bool condition,string message)
        {
            if (!condition) throw new InvalidOperationException("ISOLA • "+message);
        }
    }
}
