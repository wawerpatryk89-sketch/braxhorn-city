using System;
using UnityEngine;
namespace Braxhorn.Wawer {
// Local raster terminal, independent of scene cameras, online services and dynamic fonts.
// Keep the shared surfaces public. Hole cards are shown only inside the player's panel.
internal sealed class WawerDisplay {
    const int W=576,H=324;
    readonly Color32[] buffer=new Color32[W*H];
    readonly Color32 ink=new Color32(7,19,33,255), cream=new Color32(252,249,234,255),
        gold=new Color32(255,211,115,255), cyan=new Color32(99,248,213,255),
        magenta=new Color32(255,104,127,255), slate=new Color32(30,47,69,255);
    public readonly Texture2D tex;
    public WawerDisplay(){
        tex=new Texture2D(W,H,TextureFormat.RGBA32,false,false);
        tex.name="Wawer • terminal";tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Bilinear;
    }
    void Bar(int x,int y,int width,int height,Color32 c){
        for(int v=y;v<y+height;v++)for(int u=x;u<x+width;u++)buffer[(H-1-v)*W+u]=c;
    }
    void Line(string s,int x,int y,Color32 col,int scale=1,int gap=19){
        if(String.IsNullOrEmpty(s))return;
        s=s.ToUpperInvariant();
        if(s.Length*gap*scale>W-12)scale=1;
        if(s.Length*gap>W-12)gap=Math.Max(9,(W-14)/s.Length);
        int left=x-((s.Length-1)*gap+24)*scale/2;
        byte[] a=WawerGlyphs.Data;
        for(int n=0;n<s.Length;n++){
            int j=WawerGlyphs.Chars.IndexOf(s[n]);if(j<1)continue;
            int origin=left+n*gap*scale;
            for(int v=0;v<32*scale;v++)for(int u=0;u<24*scale;u++){
                int q=a[j*768+(v/scale)*24+u/scale];if(q==0)continue;
                int xx=origin+u,yy=H-1-(y+v);if(xx<0||xx>=W||yy<0||yy>=H)continue;
                int p=yy*W+xx;var b=buffer[p];int inv=255-q;
                buffer[p]=new Color32((byte)((q*col.r+inv*b.r)/255),(byte)((q*col.g+inv*b.g)/255),(byte)((q*col.b+inv*b.b)/255),255);
            }
        }
    }
    public void Paint(WawerRound r,int pick,int stake,bool running,int tick){
        int k=r.kind;bool done=r.phase==4;
        Bar(0,0,W,H,ink);Bar(13,48,550,2,gold);Bar(13,267,550,2,gold);
        Line("WAWER · "+WawerStation.Titles[k],288,8,gold);
        if(k<=2){
            for(int i=0;i<15;i++){
                int xx=27+106*(i%5), yy=57+(i/5)*70;
                int code=r.phase==0?(i*5+1)%8:(running&&tick<5+i%5*2?(i*7+tick)%8:r.reels[i]);
                Bar(xx,yy,98,64,slate);Line(r.symbols[code],xx+49,yy,code==0?gold:code==1?magenta:code==2?cyan:cream,2);
            }
        }else if(k==7){
            Line("PULA "+r.pot,288,67,gold);
            for(int i=0;i<5;i++){
                int x=31+i*105;bool shown=i<r.shown && !running;
                Bar(x,106,93,105,shown?cream:slate);
                int n=r.board[i];if(shown)Line(r.Face(n),x+46,128,(n/13==1||n/13==2)?new Color32(187,30,59,255):ink,2,14);
            }
            Line(r.phase==0?"TEXAS HOLD'EM":r.shown<3?"PRZED FLOPEM":r.shown==3?"FLOP":r.shown==4?"TURN":"RIVER",288,222,cyan);
        }else if(k==4){
            Line("KRUPIER",288,66,gold);
            string s="";if(r.phase!=0&&!running)for(int i=0;i<r.sizes[2];i++)s+=(!done&&i>0?"?":r.Face(r.draw[32+i]))+" ";
            Line(s==""?"21":s.Trim(),288,122,cream,2);
            Line(r.phase==0?"BLACKJACK 3/2":done?"SUMA "+r.Total(2):"RUCH GRACZA",288,213,cyan);
        }else if(k==5){
            for(int i=0;i<6;i++){
                int j=done&&!running?r.order[i]:i;
                int x=done&&!running?520-45*i:running?(int)((.04f+.9f*tick/80f)*530):7;
                int y=58+i*34;Bar(19,y,538,31,slate);Bar(Math.Min(542,17+x),y,7,31,j==pick?gold:cyan);
                Line((i+1)+"  "+r.horses[j]+"   ×"+(r.odds[j]/100f).ToString("0.00"),288,y,j==pick?gold:cream);
            }
        }else{
            Line(WawerStation.Pick(r,pick),288,69,cyan);
            string value=running?"···":r.phase==0?(k==3?"37":k==8?"54":"2 + 5"):k==3?r.number.ToString():k==8?"×"+r.multipliers[r.Sector(r.number)]:r.dieA+" + "+r.dieB+" = "+r.number;
            Line(value,288,115,cream,2);Line(k==6&&r.point!=0&&!running?"PUNKT "+r.point:"STAWKA "+stake,288,209,gold);
        }
        Line(running?"RUNDA W TOKU":done?"WYPŁATA "+r.paid:k<=2?"JACKPOT "+(k==1?r.jackpot:r.phoenix):"BRAXHORN CITY",288,279,done&&r.paid>0?cyan:gold);
        tex.SetPixels32(buffer);tex.Apply(false,false);
    }
}
}
