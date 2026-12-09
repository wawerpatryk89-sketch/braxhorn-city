// CONTEXT for the under-the-viaduct preview (owner 9.12 04:24 "Takiej jakości wymagam wszędzie"): the railway around the place
// as the game builds it - BraxChampionsD2Kolej's Pier and BoxGirder copied line for line (test_pod_mostem pins the lines against
// the game's file), the bridge's west end (its deck slab, cross girders, tie girders, bearings), all in D2-local units moved to
// the world by (CentreX, 0, CentreZ) exactly as D2's root is. And the land round the cut site: the city's lawn, road X70's
// sidewalk (x 53..60) and carriageway (x 60..80). Context only - none of this is the place's own code.
using UnityEngine;
public static class KontekstKolei
{
    const float CentreX=235f,CentreZ=135f,RailTop=6.5f,DeckTop=5.85f,DeckSoffit=5.25f,LineZ=51.5f,LineDeckHalf=6.0f,BridgeX0=-186f,BridgeX1=-142f;
    static BraxChampionsMeshBatch m;
    static Material concrete,frame,steelNavy;
    static readonly Vector3 O=new Vector3(CentreX,0f,CentreZ);
    static void B(Material mat,float x0,float x1,float y0,float y1,float z0,float z1,bool col=false)
    {
        if(x1-x0<1e-4f||y1-y0<1e-4f||z1-z0<1e-4f)return;
        m.BoxMinMax(mat,x0+CentreX,x1+CentreX,y0,y1,z0+CentreZ,z1+CentreZ);
    }
    static void Q(Material mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n)
    {
        a+=O;b+=O;c+=O;d+=O;
        if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0)m.Quad(mat,d,c,b,a);else m.Quad(mat,a,b,c,d);
    }

    public static void Zbuduj(BraxChampionsMeshBatch mb)
    {
        m=mb;
        concrete=BraxChampionsFoundation.SourceMaterial("fair_faced_concrete","concrete_wall_009",3.0f,new Color(.97f,1.0f,1.06f));
        frame=new Material{name="d2_frame_black_anodised",color=new Color(.075f,.075f,.085f),metallic=.9f,roughness=.42f};
        steelNavy=new Material{name="steel_navy_paint",color=new Color(.10f,.16f,.30f),metallic=.55f,roughness=.38f};
        // the viaduct west of the bridge over the place, its piers at -211 (world x 24) and -233
        BoxGirder(-260f,BridgeX0);
        foreach(float x in new[]{-211f,-233f})Pier(x,DeckSoffit-.25f);
        // the bridge's west end: its deck slab, cross girders and tie girders for the first 16 m, its west pier and bearings
        float x0=BridgeX0,x1=BridgeX0+16f,span=BridgeX1-BridgeX0,zA=LineZ-LineDeckHalf+.3f,zB=LineZ+LineDeckHalf-.3f,yT=6.6f;
        B(concrete,x0,x1,DeckSoffit+.25f,DeckTop,zA+.4f,zB-.4f);
        for(float x=x0+1.0f;x<x1-.5f;x+=span/12f)B(steelNavy,x-.18f,x+.18f,DeckSoffit,DeckSoffit+.25f,zA,zB);
        foreach(float z in new[]{zA,zB})
        {
            B(steelNavy,x0-.6f,x1,DeckSoffit,yT,z-.40f,z+.40f,true);
            B(frame,x0-.6f,x1,yT,yT+.03f,z-.42f,z+.42f);
        }
        Pier(x0,DeckSoffit-.30f);
        foreach(float z in new[]{zA,zB})B(frame,x0-.5f,x0+.5f,DeckSoffit-.30f,DeckSoffit,z-.5f,z+.5f);
        // the land round the site (world): lawn, road X70's sidewalk and carriageway
        var trawa=BraxChampionsFoundation.SourceMaterial("kontekst_trawa","sparse_grass",2f,new Color(.78f,.98f,.62f));
        var chodnik=BraxChampionsFoundation.SourceMaterial("kontekst_chodnik","concrete_pavement_02",1.8f,Color.white);
        var asfalt=BraxChampionsFoundation.SourceMaterial("kontekst_asfalt","asphalt_02",3f,new Color(.55f,.55f,.55f));
        void P(Material mat,float a0,float a1,float b0,float b1,float y){mb.Quad(mat,new Vector3(a0,y,b0),new Vector3(a0,y,b1),new Vector3(a1,y,b1),new Vector3(a1,y,b0));}
        float s0=BraxChampionsPodMostem.X0,s1=BraxChampionsPodMostem.X1,t0=BraxChampionsPodMostem.Z0,t1=BraxChampionsPodMostem.Z1;
        P(trawa,-40f,s0,130f,240f,.155f);P(trawa,s1,53f,130f,240f,.155f);P(trawa,s0,s1,130f,t0,.155f);P(trawa,s0,s1,t1,240f,.155f);
        P(chodnik,53f,60f,130f,240f,.16f);P(asfalt,60f,80f,130f,240f,.0f);P(chodnik,80f,87f,130f,240f,.16f);
    }

    // ---- BraxChampionsD2Kolej, line for line
    static void Pier(float x,float top)
    {
        B(concrete,x-1.1f,x+1.1f,-1.0f,top-.6f,LineZ-4.5f,LineZ+4.5f,true);
        B(concrete,x-1.4f,x+1.4f,top-.6f,top,LineZ-5.5f,LineZ+5.5f,true);       // pier cap
        B(frame,x-1.112f,x+1.112f,.8f,.9f,LineZ-4.512f,LineZ+4.512f);           // dark band (12 mm proud)
    }
    static void BoxGirder(float x0,float x1)
    {
        float z0=LineZ-LineDeckHalf,z1=LineZ+LineDeckHalf,yb=DeckSoffit-.25f;
        B(concrete,x0,x1,DeckTop-.30f,DeckTop,z0,z1,true);
        foreach(float s in new[]{-1f,1f})
        {
            var a=new Vector3(x0,DeckTop-.30f,LineZ+s*4.6f);var b=new Vector3(x1,DeckTop-.30f,LineZ+s*4.6f);
            var c=new Vector3(x1,yb,LineZ+s*3.0f);var d=new Vector3(x0,yb,LineZ+s*3.0f);
            Q(concrete,a,b,c,d,new Vector3(0,-.5f,s));
        }
        Q(concrete,new Vector3(x0,yb,LineZ-3f),new Vector3(x1,yb,LineZ-3f),new Vector3(x1,yb,LineZ+3f),new Vector3(x0,yb,LineZ+3f),Vector3.down);
        // cantilever undersides from the webs to the deck edges
        foreach(float s in new[]{-1f,1f})
            Q(concrete,new Vector3(x0,DeckTop-.30f,LineZ+s*4.6f),new Vector3(x1,DeckTop-.30f,LineZ+s*4.6f),new Vector3(x1,DeckTop-.30f,LineZ+s*LineDeckHalf),new Vector3(x0,DeckTop-.30f,LineZ+s*LineDeckHalf),Vector3.down);
        // edge parapets with a steel handrail on top (maintenance walkways)
        foreach(float s in new[]{-1f,1f})
        {
            float zz=LineZ+s*LineDeckHalf;
            B(concrete,x0,x1,DeckTop,DeckTop+1.0f,Mathf.Min(zz,zz-s*.25f),Mathf.Max(zz,zz-s*.25f),true);
            B(frame,x0,x1,DeckTop+1.0f,DeckTop+1.05f,Mathf.Min(zz,zz-s*.25f)-.02f,Mathf.Max(zz,zz-s*.25f)+.02f);
        }
    }
}
