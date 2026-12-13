using UnityEngine;

// Arena scoreboard. Rank is shared with the portable results panel.
public sealed class BraxObozDrabinka : MonoBehaviour
{
    public string[] zawodnicy = { "BRAX", "NYXA" };
    public TextMesh status;
    public TextMesh[] pierwszaRunda;          // w kolejności pól (r0m0, r0m1, …)
    public TextMesh[] dalszeRundy;            // pozostałe pola, ostatnie = ZWYCIĘZCA
    public float szerokoscStatusu = 3f, szerokoscPola = 1.2f;   // jednostki świata (wpisuje generator sceny)
    float rozmiarStatusu = -1f;
    float[] rozmiarPol;
    static readonly Color Kreda = new Color(.93f, .89f, .76f), Zloto = new Color(.95f, .78f, .30f), Szary = new Color(.55f, .55f, .50f),
        Opis = new Color(.85f, .80f, .62f);

    void OnEnable() { BraxObozPlan.Zmiana += Odswiez; Odswiez(); }
    void OnDisable() { BraxObozPlan.Zmiana -= Odswiez; }

    /// <summary>Tekst w polu: zmniejsza litery, gdy napis jest szerszy niż pole (pomiar glifów, jak w generatorze).</summary>
    static void Wpisz(TextMesh t, string tekst, float bazowy, float szerokosc)
    {
        t.text = tekst; t.characterSize = bazowy;
        if (!t.font) return;
        t.font.RequestCharactersInTexture(tekst, t.fontSize, t.fontStyle);
        float w = 0;
        foreach (char ch in tekst) if (t.font.GetCharacterInfo(ch, out var g, t.fontSize, t.fontStyle)) w += g.advance;
        float szer = w * bazowy / 10f;
        if (szer > szerokosc && szer > 0) t.characterSize = bazowy * szerokosc / szer;
    }

    public void Odswiez()
    {
        if (pierwszaRunda == null) return;
        if (rozmiarPol == null)
        {
            rozmiarPol = new float[pierwszaRunda.Length + (dalszeRundy?.Length ?? 0)];
            for (int i = 0; i < rozmiarPol.Length; i++)
            {
                var label = i < pierwszaRunda.Length ? pierwszaRunda[i] : dalszeRundy[i - pierwszaRunda.Length];
                rozmiarPol[i] = label ? label.characterSize : .05f;
            }
            if (status) rozmiarStatusu = status.characterSize;
        }
        var t=BraxObozPlan.Liga;
        var order=new int[t.N];
        for(int i=0;i<t.N;i++)order[i]=i;
        System.Array.Sort(order,(a,b)=>{int diff=t.Porownaj(b,a,BraxLigaTabela.Proba.Walki);return diff!=0?diff:a.CompareTo(b);});
        bool koniec=BraxObozPlan.WynikTurnieju!=0;
        for(int j=0;j<pierwszaRunda.Length;j++)
        {
            var pole=pierwszaRunda[j];if(!pole)continue;
            int i=j<t.N?order[j]:-1;
            string kto=i<0?"":BraxLigaTabela.Imiona[i]+"  "+t.Surowy(i,BraxLigaTabela.Proba.Walki);
            Wpisz(pole,kto,rozmiarPol[j],szerokoscPola);
            pole.color=koniec&&i>=0&&t.Miejsce(i,BraxLigaTabela.Proba.Walki)==1?Zloto:Kreda;
        }
        if(dalszeRundy!=null)for(int i=0;i<dalszeRundy.Length;i++)
        {
            var pole=dalszeRundy[i];if(!pole)continue;
            string opis=koniec?BraxLigaTabela.Imiona[order[0]]:t.Nastepny<0?"—":BraxLigaTabela.Imiona[t.Nastepny];
            if(koniec&&t.N>1&&t.Miejsce(order[1],BraxLigaTabela.Proba.Walki)==1)opis="EX AEQUO";
            Wpisz(pole,i==dalszeRundy.Length-1?opis:"",rozmiarPol[pierwszaRunda.Length+i],szerokoscPola);
            pole.color=koniec?Zloto:Szary;
        }
        if(!status)return;
        status.color=Opis;
        Wpisz(status,BraxObozPlan.DzienTurniejowy?BraxObozPlan.NastepnaWalka:"LIGA · TURNIEJ W DNIACH 6 I 7",rozmiarStatusu,szerokoscStatusu);
    }
}
