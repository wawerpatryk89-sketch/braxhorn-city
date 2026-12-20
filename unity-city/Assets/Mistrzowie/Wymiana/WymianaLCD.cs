using System;
using UnityEngine;
namespace Braxhorn.Wawer {
// Local raster terminal, independent of scene cameras, online services and dynamic fonts.
internal sealed class WymianaLCD {
    const int W=640,H=512;
    readonly Color32[] buffer=new Color32[W*H];
    readonly Color32 ink=new Color32(4,30,30,255), cream=new Color32(252,249,234,255),
        gold=new Color32(255,211,115,255), cyan=new Color32(99,248,213,255),
        magenta=new Color32(255,104,127,255), slate=new Color32(30,47,69,255);
    public readonly Texture2D tex;
    public WymianaLCD(){
        tex=new Texture2D(W,H,TextureFormat.RGBA32,false,false);
        tex.name="WAWER K01";tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Bilinear;
    }
    void Bar(int x,int y,int width,int height,Color32 c){
        for(int v=y;v<y+height;v++)for(int u=x;u<x+width;u++)buffer[(H-1-v)*W+u]=c;
    }
    static int Advance(char c,int gap){
        if(c==' ')return 10;
        if("1I.·,".IndexOf(c)>=0)return 11;
        if("MW".IndexOf(c)>=0)return 24;
        return Math.Max(gap,18);
    }
    void Line(string s,int x,int y,Color32 col,int scale=1,int gap=19){
        if(String.IsNullOrEmpty(s))return;
        s=s.ToUpperInvariant().Replace('ą','Ą').Replace('ć','Ć').Replace('ę','Ę').Replace('ł','Ł').Replace('ń','Ń').Replace('ó','Ó').Replace('ś','Ś').Replace('ź','Ź').Replace('ż','Ż');
        if(s.Length*gap*scale>W-12)scale=1;
        if(s.Length*gap>W-12)gap=Math.Max(9,(W-14)/s.Length);
        int width=0;
        for(int i=0;i<s.Length;i++)width+=Advance(s[i],gap);
        int cursor=x-width*scale/2;
        byte[] a=WymianaGlyphs.Data;
        for(int n=0;n<s.Length;n++){
            int j=WymianaGlyphs.Chars.IndexOf(s[n]);int advance=Advance(s[n],gap);
            int origin=cursor+(advance-24)*scale/2;
            cursor+=advance*scale;if(j<1)continue;
            for(int v=0;v<32*scale;v++)for(int u=0;u<24*scale;u++){
                int q=a[j*768+(v/scale)*24+u/scale];if(q==0)continue;
                int xx=origin+u,yy=H-1-(y+v);if(xx<0||xx>=W||yy<0||yy>=H)continue;
                int p=yy*W+xx;var b=buffer[p];int inv=255-q;
                buffer[p]=new Color32((byte)((q*col.r+inv*b.r)/255),(byte)((q*col.g+inv*b.g)/255),(byte)((q*col.b+inv*b.b)/255),255);
            }
        }
    }
    public void Show(string status,string qty,long c,int z){
        Bar(0,0,W,H,ink);Bar(22,65,W-44,2,gold);
        Line("WAWER   /   KASA  01",W/2,17,gold);
        Line(status,W/2,94,cyan);Line(qty,W/2,151,cream,2);
        Bar(40,240,W-80,1,cyan);
        Line("PORTFEL",W/2,267,gold);
        Line(WymianaSalda.Format(c)+" ZŁ",W/2,307,cream);
        Line("ŻETONY",W/2,366,gold);
        Line(WymianaSalda.Format(z),W/2,405,cream);
        Line("1 ŻETON  =  1 ZŁ",W/2,464,cyan);
        tex.SetPixels32(buffer);tex.Apply(false,false);
    }
}
}
