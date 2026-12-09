// The beach fire's preview context (9.12): the beach's own sand surface round it (BraxChampionsBeachFurnishings.Shore / SandY,
// copied line for line from the game - the fire stands on them), the sea at the foundation's water level and the promenade's
// edge. Only what the views see; the beach's sand shader is the game's own, here a Poly Haven sand.
using UnityEngine;

public static class BraxChampionsBeachFurnishings
{
    static float S(float t) { t=Mathf.Clamp01(t); return t*t*(3f-2f*t); }

    public static float Shore(float x)
    {
        float blend=S((x-50f)/37f)*S((700f-x)/49f);
        float deeper=-231f+5.0f*Mathf.Sin(x*.013f+.4f)+2.4f*Mathf.Sin(x*.034f+1.1f);   // = port_layout.shoreline
        return -163f+(deeper+163f)*blend;
    }

    public static float SandY(float x,float z)
    {
        float s=Shore(x);
        float t=Mathf.Clamp01((-161f-z)/(-161f-s));
        return .16f-2.26f*Mathf.Pow(t,1.32f)
               +.034f*Mathf.Sin(x*.045f)*Mathf.Sin(z*.082f)*Mathf.Sin(Mathf.PI*t);
    }
}

public static class KontekstPlazy
{
    public static void Zbuduj()
    {
        var piasek = BraxChampionsFoundation.SourceMaterial("kontekst_piasek", "coast_sand_02", 2.5f, new Color(1f, .97f, .92f));
        var morze = BraxChampionsHarbour.Surface("kontekst_morze", new Color(.04f, .16f, .2f), .06f, 0f);
        var promenada = BraxChampionsFoundation.SourceMaterial("kontekst_promenada", "concrete_pavement_02", 2f, Color.white);
        var b = new BraxChampionsMeshBatch();
        const float d = 1.5f;
        for (float x = 30f; x < 170f; x += d)
            for (float z = -161f; z > -245f; z -= d)
            {
                float z1 = Mathf.Max(z - d, -245f);
                Vector3 P(float px, float pz) => new Vector3(px, BraxChampionsBeachFurnishings.SandY(px, pz), pz);
                // front (up) face clockwise from above: (x, z) (x, z1) (x+d, z1) (x+d, z) seen with +z away ...
                b.Quad(piasek, P(x, z1), P(x, z), P(x + d, z), P(x + d, z1));
            }
        b.Quad(morze, new Vector3(20f, -2f, -330f), new Vector3(20f, -2f, -150f), new Vector3(180f, -2f, -150f), new Vector3(180f, -2f, -330f));
        b.BoxMinMax(promenada, 20f, 180f, -.2f, .18f, -161f, -147f);
        b.Build(null, "kontekst plaży", "", false, BraxClaudeOsiedle.K);
    }
}
