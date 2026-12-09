// The marina rental's preview context (9.12): the promenade at the quay (its level, the quay wall), the sea, the jet skis'
// ramp and low pontoon with its fingers, the Rivas' ramp - from port_layout.py's numbers (the game builds them from the
// foundation's layout); the boats themselves are the owner's models and not drawn here.
using UnityEngine;

public static class KontekstMariny
{
    public static void Zbuduj()
    {
        var promenada = BraxChampionsFoundation.SourceMaterial("kontekst_promenada", "concrete_pavement_02", 2f, Color.white);
        var mur = BraxChampionsFoundation.SourceMaterial("kontekst_nabrzeze", "concrete_wall_009", 3f, Color.white);
        var morze = BraxChampionsHarbour.Surface("kontekst_morze", new Color(.04f, .16f, .2f), .06f, 0f);
        var poklad = BraxChampionsFoundation.SourceMaterial("kontekst_poklad", "brown_planks_09", 1f, new Color(.94f, 1.08f, 1.18f));
        var b = new BraxChampionsMeshBatch();
        float q = BraxChampionsHarbour.QuayY, s = BraxChampionsHarbour.SkiPontoonY;
        b.BoxMinMax(promenada, 850f, 990f, q - .3f, q, -150f, -118f);
        b.BoxMinMax(mur, 850f, 990f, -2.6f, q - .3f, -150.3f, -150f);
        b.Quad(morze, new Vector3(840f, -2f, -260f), new Vector3(840f, -2f, -150f), new Vector3(1000f, -2f, -150f), new Vector3(1000f, -2f, -260f));
        b.BoxMinMax(poklad, 883f, 918f, s - .12f, s, -153f, -150.25f);                                   // the jet skis' pontoon
        for (int i = 0; i < 11; i++) { float x = 885f + 3f * i; b.BoxMinMax(poklad, x - .4f, x + .4f, s - .12f, s, -157.5f, -153f); }
        b.BoxMinMax(poklad, 953.5f, 957.5f, s - .1f, q, -170f, -150.3f);                                // the Rivas' ramp (as a slab)
        b.BoxMinMax(poklad, 953.5f, 957.5f, -1.2f, -1.08f, -200f, -170f);
        b.Build(null, "kontekst mariny", "", false, BraxClaudeOsiedle.K);
    }
}
