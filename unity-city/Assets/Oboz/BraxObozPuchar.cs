using UnityEngine;

// Oryginał właściciela pozostaje w świecie. Podgląd pokazuje render tej samej
// dostarczonej bryły, bez tworzenia drugiej kamery ani zmiany kadru gracza.
public sealed class BraxObozPuchar : MonoBehaviour, IBraxInterakcja
{
    public BraxGymPlayer gracz;
    public Transform model, podium;
    public TextMesh podpis;
    public Texture2D podglad;
    public string zwyciezcaId, zwyciezcaNazwa;
    public float promien=2.8f*1.294f;
    static BraxObozPuchar otwarty;
    public static bool Otwarty=>otwarty;

    void OnEnable(){BraxInterakcje.Dodaj(this);Font.textureRebuilt+=FontOdnowiony;}
    void OnDisable(){BraxInterakcje.Usun(this);Font.textureRebuilt-=FontOdnowiony;if(otwarty==this)otwarty=null;}
    void FontOdnowiony(Font font)
    {
        if(!podpis||podpis.font!=font)return;
        var renderer=podpis.GetComponent<Renderer>();
        if(renderer&&renderer.sharedMaterial)renderer.sharedMaterial.mainTexture=font.material.mainTexture;
    }
    public void PokazZwyciezce(string id,string nazwa)
    {
        zwyciezcaId=id??"";zwyciezcaNazwa=nazwa??"";
        if(podpis)
        {
            podpis.text=string.IsNullOrEmpty(zwyciezcaId)?"PUCHAR OBOZU\nCZEKA NA ZWYCIĘZCĘ":
                "ZWYCIĘZCA OBOZU\n"+zwyciezcaNazwa.ToUpperInvariant();
            if(podpis.font)podpis.font.RequestCharactersInTexture(podpis.text,podpis.fontSize,podpis.fontStyle);
        }
    }
    public string Kontekst(Vector3 p)
    {
        if(!gracz||!gracz.ready||gracz.Paused||Otwarty||BraxEkranStartowy.Czeka||
            BraxObozTablica.Otwarta||BraxObozInstrukcja.Trwa||BraxMinigra.Trwa||BraxObozWalka.Trwa)return "";
        var delta=p-transform.position;
        if(Mathf.Abs(delta.y)>2f*1.294f||new Vector2(delta.x,delta.z).sqrMagnitude>promien*promien)return "";
        return "OBEJRZYJ PUCHAR CAMP";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        if(!podglad)
        {
            BraxSport.Pokaz(string.IsNullOrEmpty(zwyciezcaId)?"PUCHAR CAMP · NAGRODA ZA ZWYCIĘSTWO W TURNIEJU":
                "PUCHAR CAMP · ZWYCIĘZCA: "+zwyciezcaNazwa,3.5f);
            return true;
        }
        otwarty=this;return true;
    }
    void OnGUI()
    {
        if(otwarty!=this||!gracz||gracz.Paused)return;
        GUI.depth=-75;
        var safe=BraxGui.BezpiecznyProstokat();float side=Mathf.Min(safe.width,safe.height),pad=side*.035f;
        var panel=new Rect(safe.x+pad,safe.y+pad,safe.width-2*pad,safe.height-2*pad);
        int size=Mathf.Max(14,Mathf.RoundToInt(side*.028f));float header=side*.08f;
        if(Event.current.type==EventType.Repaint)
        {
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.blackTexture);
            BraxGui.Zaokraglony(panel,12,BraxGui.Panel);
            BraxGui.Napis(new Rect(panel.x+pad,panel.y+pad,panel.width-2*pad,header),
                "BRAXHORN CAMP · PUCHAR",BraxGui.Styl(size,true,TextAnchor.MiddleCenter,true),new Color(.95f,.8f,.48f));
            var picture=new Rect(panel.x+pad,panel.y+pad+header,panel.width-2*pad,panel.height-header*3-3*pad);
            if(podglad)GUI.DrawTexture(picture,podglad,ScaleMode.ScaleToFit,false);
            string winner=string.IsNullOrEmpty(zwyciezcaId)?"NAGRODA ZA ZWYCIĘSTWO W TURNIEJU":
                "ZWYCIĘZCA: "+zwyciezcaNazwa;
            BraxGui.Napis(new Rect(panel.x+pad,panel.yMax-2*header-pad,panel.width-2*pad,header),
                winner,BraxGui.Styl(size,true,TextAnchor.MiddleCenter,true),Color.white);
        }
        var close=new Rect(panel.center.x-side*.20f,panel.yMax-header-pad,side*.40f,header);
        if(Event.current.type==EventType.Repaint)
        {
            BraxGui.Zaokraglony(close,8,BraxGui.SzkloMocne);
            BraxGui.Napis(close,"WRÓĆ",BraxGui.Styl(size,true,TextAnchor.MiddleCenter,true),Color.white);
        }
        if(BraxDotyk.Klik(close))otwarty=null;
    }
}
