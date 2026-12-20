using System;
using UnityEngine;
namespace Braxhorn.Arena {
// Local raster terminal, independent of scene cameras, online services and dynamic fonts.
// Shared image for the chosen desk and the central portion of the panoramic board.
internal sealed class ApexDisplay {
    const int W=576,H=324;
    readonly Color32[] buffer=new Color32[W*H];
    readonly Color32 ink=new Color32(7,19,33,255), cream=new Color32(252,249,234,255),
        gold=new Color32(255,211,115,255), cyan=new Color32(99,248,213,255),
        magenta=new Color32(255,104,127,255), slate=new Color32(30,47,69,255);
    public readonly Texture2D tex;
    public ApexDisplay(){
        tex=new Texture2D(W,H,TextureFormat.RGBA32,false,false);
        tex.name="APEX 16";tex.wrapMode=TextureWrapMode.Clamp;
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
        byte[] a=ApexGlyphs.Data;
        for(int n=0;n<s.Length;n++){
            int j=ApexGlyphs.Chars.IndexOf(s[n]);int advance=Advance(s[n],gap);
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
    readonly Color32 dusk=new Color32(53,22,88,255), rose=new Color32(237,61,120,255),violet=new Color32(137,81,228,255);
    static string TimeText(int t){return (t/100)+","+(t%100).ToString("00")+" S";}
    internal static string Val(ApexRound g,int i){return g.game==0?TimeText(g.score[i]):g.score[i]+(g.game==1?" PKT":" / 5");}
    void Track(ApexRound g){
        Bar(0,45,W,99,dusk);Bar(0,103,W,47,rose);
        for(int j=0;j<30;j++){
            int h=12+(j*43)%66;
            Bar(j*19,148-h,19,h,ink);
            for(int y=0;y<h-5;y+=9)Bar(j*19+3,152-h+y,8,2,(j+y)%3==1?gold:violet);
        }
        for(int i=0;i<175;i++){
            int d=18+i*3/4,left=288-3*d/2;
            Bar(left,148+i,3*d,1,slate);
            Bar(left-5,148+i,5,1,magenta);Bar(left+3*d,148+i,5,1,magenta);
            if((i+180-g.tick*5%27)%27<12){Bar(288-d/2,148+i,3,1,cream);Bar(288+d/2,148+i,3,1,cream);}
        }
        int n=g.gates[g.round],step=12+g.timer*5,diam=18+step*3/4,xc=288+(n-1)*diam;
        int top=148+step-diam;
        Bar(xc-diam/2,top,diam,6,cyan);
        Bar(xc-diam/2,top,6,diam,cyan);Bar(xc+diam/2-6,top,6,diam,cyan);
        int car=288+(g.lane-1)*124;
        Bar(car-43,261,86,47,ink);Bar(car-33,248,66,19,gold);Bar(car-27,251,54,12,slate);
        Bar(car-45,264,90,29,rose);Bar(car-43,270,86,17,ink);
        Bar(car-40,273,24,5,magenta);Bar(car+16,273,24,5,magenta);Bar(car-10,277,20,7,gold);
        Line("CEL  "+(n==0?"LEWO":n==1?"ŚRODEK":"PRAWO"),288,51,cyan,1);
        Line((g.round+1)+"/18",75,7,cream);Line("KARY "+g.misses,271,7,magenta);Line(TimeText(g.tick*5+g.misses*65),475,7,gold);
        Bar(0,317,32*g.round+32*g.timer/24,6,cyan);
    }
    void Quiz(ApexRound g){
        Line("PYTANIE "+(g.round+1)+"/6",149,14,gold);
        Line(g.score[g.seat]+" PKT",445,14,cyan);
        string p=g.Prompt();int c=p.IndexOf(' ',p.Length/2);
        if(c<0)c=p.Length;
        Line(p.Substring(0,c),288,61,cream,1,16);
        Line(p.Substring(c).Trim(),288,96,cream,1,16);
        for(int i=0;i<3;i++){
            bool yes=g.reveal>0&&g.correct==i;
            Bar(14,145+51*i,548,44,yes?cyan:g.picked==i?rose:slate);
            Line("ABC"[i]+"   "+g.Answer(i),288,151+51*i,yes?ink:cream,1,16);
        }
        Bar(0,314,576*(160-g.timer)/160,8,magenta);
    }
    void Bingo(ApexRound g){
        Line("BINGO 75",135,24,gold,1,19);Line("KULA "+g.round,133,78,cream);
        Line(g.roll==0?"-":("BINGO"[(g.roll-1)/15]+" "+g.roll),135,127,cyan,2);
        Line("LINIA "+g.score[g.seat]+"/5",137,235,cream);
        for(int i=0;i<5;i++)Line("BINGO"[i].ToString(),301+57*i,13,magenta);
        for(int j=0;j<25;j++){
            int n=g.card[g.seat*25+j],x=275+57*(j%5),y=54+52*(j/5);
            bool mark=g.called[n]==1;
            Bar(x,y,53,49,mark?cyan:slate);Line(n==0?"+":n.ToString(),x+27,y+8,mark?ink:cream,1,18);
        }
    }
    public void Paint(ApexRound g){
        Bar(0,0,W,H,ink);
        if(g.phase==2){
            Line("APEX 16   /   WYNIKI",288,8,gold);Bar(15,50,546,3,gold);
            Line("TWOJE MIEJSCE  "+g.rank+" / 16",288,66,cyan);
            for(int k=0;k<3;k++){
                int j=g.ranking[k],pos=1;
                for(int i=0;i<16;i++)if(g.game==0?g.score[i]<g.score[j]:g.score[i]>g.score[j])pos++;
                Line(pos+". "+g.Player(j)+"   "+Val(g,j),288,114+k*43,j==g.seat?cyan:cream);
            }
            Line(g.fee==0?"TRENING":"NAGRODA  "+g.prize,288,266,gold);
        }else if(g.game==0)Track(g);else if(g.game==1)Quiz(g);else Bingo(g);
        tex.SetPixels32(buffer);tex.Apply(false,false);
    }
}
}
