using UnityEngine;

// One transparent instrument panel for the physical console and its readable
// screen copy. Pixel coordinates use the 4:3 artwork, measured from top left.
// No dynamic fonts, duplicate strings per frame or per-segment renderers.
internal sealed class BraxObozMonitor
{
    const int W=512,H=384;
    readonly Color32[] pixels=new Color32[W*H];
    public readonly Texture2D Numbers=new Texture2D(W,H,TextureFormat.RGBA32,false)
        {name="Bieżnia · wskazania",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    static readonly int[] digit={63,6,91,79,102,109,125,7,127,111};
    static readonly Color32 white=new Color32(250,252,255,255);
    static readonly Color32 green=new Color32(62,225,101,255);

    int speed=-1,clock=-1,distance=-1,energy=-1,zoneA=-1,zoneB=-1,pointer=-1;
    bool matched;

    void Fill(int x,int y,int width,int height,Color32 color)
    {
        for(int r=y;r<y+height;r++)
        {
            int offset=(H-1-r)*W+x;
            for(int col=0;col<width;col++)pixels[offset+col]=color;
        }
    }

    void Number(int value,int x,int y,int count,int size,int separator=0)
    {
        int w=6*size,h=10*size;
        int span=count*(w+size)-size+(separator==0?0:2*size);
        int right=x+(span+1)/2;
        y-=h/2;
        for(int i=0;i<count;i++)
        {
            if(i>0&&i==Mathf.Abs(separator))
            {
                right-=2*size;
                if(separator<0)
                {
                    Fill(right+size,y+2*size,size,size,white);
                    Fill(right+size,y+7*size,size,size,white);
                }
                else Fill(right,y+9*size,size,size,white);
            }
            int code=digit[value%10];value/=10;
            right-=w;
            int t=size;
            if((code&1)!=0)Fill(right+t,y,4*t,t,white);
            if((code&2)!=0)Fill(right+5*t,y+t,t,4*t,white);
            if((code&4)!=0)Fill(right+5*t,y+5*t,t,4*t,white);
            if((code&8)!=0)Fill(right+t,y+9*t,4*t,t,white);
            if((code&16)!=0)Fill(right,y+5*t,t,4*t,white);
            if((code&32)!=0)Fill(right,y+t,t,4*t,white);
            if((code&64)!=0)Fill(right+t,y+4*t,4*t,t,white);
            right-=t;
        }
    }
    // Count complete turns only, including after the player pauses between taps.
    int obroty=-1,cel=-1;
    public void Obroty(int ile,int razem)
    {
        ile=Mathf.Clamp(ile,0,razem);
        if(obroty==ile && cel==razem)return;
        obroty=ile;cel=razem;
        Fill(0,0,W,H,new Color32(10,15,21,255));
        var red=new Color32(231,36,55,255);
        Fill(25,25,462,9,red);
        Number(ile,143,163,2,14);
        Number(razem,373,179,2,10);
        for(int j=0;j<14;j++)Fill(271-4*j,94+10*j,9,11,red);
        for(int j=0;j<razem;j++)Fill(27+j*458/razem,290,Mathf.Max(1,458/razem-5),45,
            j<ile?green:new Color32(65,79,96,255));
        Numbers.SetPixels32(pixels);Numbers.Apply(false,false);
    }

    public void Refresh(float belt,float seconds,float metres,float kcal,bool running,bool inTempo,
        float lo,float hi,float runner)
    {
        int s=Mathf.Clamp(Mathf.RoundToInt(belt*36f),0,999);
        int t=Mathf.Max(0,(int)seconds),m=Mathf.Clamp(Mathf.RoundToInt(metres*.1f),0,9999);
        int e=Mathf.Clamp(Mathf.RoundToInt(kcal),0,9999);
        int a=running?Mathf.RoundToInt(230*lo):-1,b=running?Mathf.RoundToInt(230*hi):-1;
        int p=running?Mathf.RoundToInt(230*runner):-1;
        if(t==clock&&speed==s&&distance==m&&energy==e&&a==zoneA&&b==zoneB&&p==pointer&&matched==inTempo)return;
        speed=s;clock=t;distance=m;energy=e;zoneA=a;zoneB=b;pointer=p;matched=inTempo;
        System.Array.Clear(pixels,0,pixels.Length);
        Number(s,359,181,s>=100?3:2,6,1);
        Number((t/60)*100+t%60,142,118,t>=6000?5:4,3,-2);
        Number(m,131,199,m>=1000?4:3,3,2);
        Number(e,131,279,e>=1000?4:e>=100?3:e>=10?2:1,3);
        if(running)
        {
            for(int i=0;i<13;i++)
                if(i*230<=12*p)Fill(241+19*i,286,15,14,new Color32(213,41,32,255));
            Fill(248+a,284,Mathf.Max(2,b-a),18,green);
            Fill(246+p,280,5,26,white);
        }
        Numbers.SetPixels32(pixels);
        Numbers.Apply(false,false);
    }
}
