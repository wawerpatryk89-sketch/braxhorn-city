using UnityEditor;
using UnityEngine;

// P&M DIVINA and P&M AURELIA share the same 2.25 m approach. Its seaward end,
// already outside the widest part of the hull, is the start of the swim platform.
public static partial class BraxChampionsHarbour
{
    static void LinaRatunkowa(Transform root, string nazwa, Vector3 progPokladu, Vector3 naMorze)
    {
        float k = K;
        var t = new GameObject(nazwa + " | skok do morza i powrót po linie").transform;
        t.SetParent(root, false);
        t.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(naMorze, Vector3.up).normalized);
        const float dl = 3.20f, pol = 1.125f, hak = .52f, odstep = .17f;
        t.position = progPokladu + t.forward * (dl * k);
        float wys = (t.position.y - WaterLevel * k) / k;
        var m = new BraxChampionsMeshBatch();
        var stal = Steel;
        var drewno = BraxChampionsPromenadeFurniture.Teak;
        var barwa = Surface("rope_rescue_orange", new Color(.99f,.225f,.028f), .49f, .03f);
        m.BoxMinMax(Graphite, -pol, pol, -.19f, -.055f, -dl, 0f);
        for (int i = 0; i < 20; i++)
            m.BoxMinMax(drewno, -pol, pol, -.055f, 0f, -dl + i * dl / 20 + .002f, -dl + (i + 1) * dl / 20 - .002f);
        var podest = t.gameObject.AddComponent<BoxCollider>();
        podest.center = new Vector3(0, -.095f, -dl / 2) * k;
        podest.size = new Vector3(2 * pol, .19f, dl) * k;
        // Keep the centre open at both ends. The deck is flush with the previous walkway.
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (pol - .045f);
            for (int i = 0; i <= 3; i++)
            {
                var b = new Vector3(x, 0, -dl + .09f + i * (dl - .28f) / 3f);
                m.Tube(stal, b, b + Vector3.up * 1.06f, .027f, 10);
                m.Tube(Led, b + Vector3.up * .92f, b + Vector3.up * 1f, .029f, 10);
            }
            foreach (float y in new[] { .44f, .76f, 1.06f })
                m.Tube(stal, new Vector3(x,y,-dl), new Vector3(x,y,-.19f), y > 1f ? .032f : .017f, 10);
            BraxChampionsMeshBatch.Collider(t, "Poręcz platformy", new Vector3(x,.53f,-(dl+.18f)*.5f),
                new Vector3(.075f,1.06f,dl-.18f));
            m.Tube(stal, new Vector3(x,-.16f,-dl), new Vector3(x,-.16f,0f), .044f, 10);
        }

        // Fairlead, line and floating marker sit to the right of the take-off lane.
        var top = new Vector3(hak, .035f, odstep);
        m.BoxMinMax(stal,hak-.1f,hak+.1f,0f,.044f,-.23f,.035f);
        m.Tube(stal, new Vector3(hak,.035f,-.16f),top,.04f,12);
        m.Tube(Rope, top, new Vector3(hak,-wys-1.15f,odstep), .025f, 12);
        for (int i=0; i<3; i++)
        {
            var a = new Vector3(hak,-wys-.035f+i*.11f,odstep);
            m.Tube(i==1 ? PedestalWhite : barwa, a, a+Vector3.up*.11f, .098f, 16);
        }
        for(float h=.16f; h<wys-.48f; h+=.84f)
        {
            var a = new Vector3(hak,-h,odstep);
            m.Tube(barwa, a, a-Vector3.up*.105f,.028f,10);
        }
        m.Tube(Led,new Vector3(hak-.15f,-.115f,.016f),new Vector3(hak+.15f,-.115f,.016f),.021f,10);
        m.BoxMinMax(barwa,-pol+.04f,pol-.04f,-.189f,-.056f,0f,.012f);
        var detale = m.Build(t,nazwa+" | lina ratunkowa i podest",Out+"/Meshes/Harbour");
        // BraxChampionsMeshBatch defaults to static batching. A moving deck needs its own transforms.
        foreach (var r in detale.GetComponentsInChildren<Renderer>(true))
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
        var lina = t.gameObject.AddComponent<BraxLinaStatku>();
        lina.podest = podest;
        lina.chwyt = top * k;
        lina.metrow = k;
        lina.wysokosc = wys * k;
    }
}
