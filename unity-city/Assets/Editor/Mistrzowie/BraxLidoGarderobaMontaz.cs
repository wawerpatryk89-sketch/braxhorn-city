using UnityEngine;
using Braxhorn.Lido;

public static class BraxLidoGarderobaMontaz
{
    public static void Podlacz(GameObject pawilon)
    {
        BraxKatalog.ClothesMaterials();
        var kolory = BraxKatalog.SportCols;
        var szafa = pawilon.AddComponent<BraxLidoGarderoba>();
        szafa.czerwony = kolory[0].GetColor("_Color");
        szafa.bialy = kolory[2].GetColor("_Color");
        szafa.niebieski = kolory[3].GetColor("_Color");
    }
}
