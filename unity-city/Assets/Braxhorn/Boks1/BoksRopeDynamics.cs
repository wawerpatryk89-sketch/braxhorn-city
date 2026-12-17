using System;

// BOKS1. Dwie niezależne sylwetki i impuls ze zdarzenia OnCios.
// Długości, wysokości i prędkości w układzie świata. Bez zależności od silnika.
public sealed class BoksRopeDynamics
{
    const int Count = 4, Fighters = 2;
    readonly float[] heights;
    readonly float limit, radius, deck, k;
    readonly float[] pos = new float[12], vel = new float[12], target = new float[8];
    readonly float[] prev = new float[2], depth = new float[2], touch = new float[2], lastT = new float[2];
    readonly bool[] pending = new bool[2], tracked = new bool[2], pushed = new bool[2];
    readonly float[] peak = { .5f, .5f, .5f };
    bool moving;
    public BoksRopeDynamics(float[] heights, float maxDeflection, float ropeRadius, float deckY)
    {
        if(heights==null || heights.Length!=Count || !(maxDeflection>0) || !(ropeRadius>0))
            throw new ArgumentException("BOKS1 rope parameters");
        this.heights=(float[])heights.Clone();
        limit=maxDeflection; radius=ropeRadius; deck=deckY; k=limit/.20f;
    }
    static float Clip(float x,float lo,float hi) { return x<lo?lo:(x>hi?hi:x); }
    public void Reset()
    {
        Array.Clear(pos,0,pos.Length);Array.Clear(vel,0,vel.Length);
        Array.Clear(pending,0,2);Array.Clear(tracked,0,2);Array.Clear(pushed,0,2);
        moving=false;
    }
    public void Contact(int slot,float t,float q,float bodyRadius,float bottomY,float topY)
    {
        if(slot<0||slot>=Fighters)throw new ArgumentOutOfRangeException("slot");
        pending[slot]=false;
        if(!(t>.012f && t<.988f && q>=-limit && q<2.7f*k &&
             bodyRadius>0 && topY>bottomY && bottomY>deck-.45f*k && bottomY<heights[3]+radius))return;
        // Kontroler może nieznacznie wejść w kolider zapasowy (skinWidth).
        // Nie przyciągaj do liny osoby stojącej poza ringiem.
        if(q<0 && (!tracked[slot] || prev[slot]<0 && !pushed[slot]))return;
        pending[slot]=true;
        depth[slot]=q; touch[slot]=t;
        float r=Math.Min(bodyRadius,.5f*(topY-bottomY));
        for(int i=0;i<Count;i++)
        {
            float h=heights[i];
            float dy=Math.Max(0,Math.Max(bottomY+r-h,h-(topY-r)));
            float rr=r+radius;
            float w=dy>=rr?0:(float)Math.Sqrt(rr*rr-dy*dy);
            target[slot*Count+i]=w>0?Clip(w-q,0,limit):0;
        }
    }
    public void Strike(float t,bool kick)
    {
        peak[2]=Clip(t,.035f,.965f);
        for(int i=0;i<Count;i++)
        {
            float impulse=kick?(i<2?1.5f:.48f):(i==1||i==2?1.36f:.42f);
            vel[8+i]=Math.Min(3.6f*k,vel[8+i]+impulse*k);
        }
        moving=true;
    }
    public bool Step(float deltaTime)
    {
        if(!(deltaTime>0)){pending[0]=pending[1]=false;return false;}
        bool active=moving;
        for(int j=0;j<Fighters;j++)
        {
            bool hit=false;
            if(pending[j])
            {
                // Prędkość prostopadła, bez impulsu w chwili pojawienia lub teleportu.
                float approach=tracked[j] && Math.Abs(touch[j]-lastT[j])<.22f &&
                    Math.Abs(prev[j]-depth[j])<.94f*k && deltaTime<.16f?
                    (prev[j]-depth[j])/deltaTime:0;
                float launch=Clip((approach-.45f*k)*.85f,0,4.8f*k);
                for(int i=0;i<Count;i++)
                {
                    int a=Count*j+i;
                    if(target[a]>0)
                    {
                        hit=true;
                        // Utrzymaj powierzchnię kapsuły, nie zawracaj prędkości co klatkę.
                        if(pos[a]<target[a]){pos[a]=target[a];vel[a]=Math.Max(vel[a],0);}
                        if(!pushed[j])vel[a]=Math.Max(vel[a],launch);
                    }
                }
                if(hit){peak[j]=touch[j];active=true;}
                prev[j]=depth[j];lastT[j]=touch[j];
            }
            tracked[j]=pending[j];pushed[j]=hit;pending[j]=false;
        }
        if(!active)return false;
        float dt=Math.Min(.25f,deltaTime);
        // Dokładne rozwiązanie tłumionego oscylatora przy stałym wymuszeniu.
        // Po zwolnieniu znak zmienia się kilkukrotnie, a obwiednia wygasa.
        moving=false;
        for(int i=0;i<Count;i++)
        {
            double freq=17.6+1.15*i, damp=5.65+.18*i;
            double decay=Math.Exp(-damp*dt),a=decay*Math.Cos(freq*dt),b=decay*Math.Sin(freq*dt)/freq;
            for(int j=0;j<3;j++)
            {
                int p=Count*j+i;
                float rest=j<Fighters && pushed[j]?target[p]:0;
                double dx=pos[p]-rest,v=vel[p];
                float newX=rest+(float)(a*dx+b*(v+damp*dx));
                float newV=(float)(a*v-b*(damp*v+(freq*freq+damp*damp)*dx));
                if(newX>=limit){newX=limit;newV=Math.Min(0,newV);}
                if(rest>0 && newX<=rest){newX=rest;newV=Math.Max(0,newV);}
                if(newX<-.60f*limit){newX=-.60f*limit;newV=Math.Max(0,newV);}
                if(Math.Abs(newX-rest)+.04f*Math.Abs(newV)<.00015f*k){newX=rest;newV=0;}
                if(newX!=0 || newV!=0)moving=true;
                pos[p]=newX;vel[p]=newV;
            }
        }
        // Ostatnia aktualizacja przesyła do siatki dokładne zera.
        return true;
    }
    float Profile(int slot,float t,int level,float mix)
    {
        int i=slot*Count+level;
        float d=pos[i];
        if(mix>0)d+=(pos[i+1]-d)*mix;
        float u=peak[slot];
        float s=t<u?t/u:(1-t)/(1-u);
        return d*s*(1.20f-.20f*s);
    }
    public float Offset(float t,float level)
    {
        if(t<=0 || t>=1)return 0;
        float l=Clip(level,0,3);int i=(int)l;
        float x=Profile(0,t,i,l-i),y=Profile(1,t,i,l-i),z=Profile(2,t,i,l-i);
        float baseX=pushed[0]&&pushed[1]?Math.Max(x,y):x+y;
        float floor=-.6f*limit;
        if(pushed[0])floor=Math.Max(floor,x);
        if(pushed[1])floor=Math.Max(floor,y);
        return Clip(baseX+z,floor,limit);
    }
}
