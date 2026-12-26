// Pojedyncze zwierzeta (weze, zolwie, kraby) rozstawione po terenie: daleko od kamery spia i nic nie kosztuja, blisko zyja same.
using UnityEngine;

[DisallowMultipleComponent]
public sealed class Rozproszone : MonoBehaviour
{
    [Tooltip("Dalej od kamery sztuka sie wylacza")] public float zasieg = 95f; Transform[] kto; Vector3[] gdzie; int nr;
    void Start() { kto = new Transform[transform.childCount]; gdzie = new Vector3[kto.Length]; for (int i = 0; i < kto.Length; i++) { kto[i] = transform.GetChild(i); gdzie[i] = kto[i].position; } }
    void Update()
    {
        var k = Camera.main; if (!k || kto.Length == 0) return; var o = k.transform.position; for (int q = 0; q < 4; q++) { nr = (nr + 1) % kto.Length; var t = kto[nr]; if (!t) continue; bool jest = t.gameObject.activeSelf; if (jest) gdzie[nr] = t.position; float d = (gdzie[nr] - o).magnitude; if (jest != d < zasieg + (jest ? 15f : 0f)) t.gameObject.SetActive(!jest); }
    }
}
