using System;

// Pure perspective/transition arithmetic shared by the runtime camera and
// executable .NET tests. Physics remains the responsibility of Unity.
public static class BraxObozKadrGeometria
{
    static float Clamp(float x,float low,float high)=>Math.Max(low,Math.Min(high,x));
    public readonly struct Window
    {
        public readonly float Left,Bottom,Right,Top;
        public Window(float left,float bottom,float right,float top)
        {Left=left;Bottom=bottom;Right=right;Top=top;}
    }
    public static Window WindowFromGui(float x,float y,float width,float height,
        float pixelX,float pixelY,float pixelWidth,float pixelHeight,float screenHeight,float fill)
    {
        float l=Clamp((x-pixelX)/Math.Max(1f,pixelWidth),0f,1f);
        float r=Clamp((x+width-pixelX)/Math.Max(1f,pixelWidth),0f,1f);
        float b=Clamp((screenHeight-y-height-pixelY)/Math.Max(1f,pixelHeight),0f,1f);
        float t=Clamp((screenHeight-y-pixelY)/Math.Max(1f,pixelHeight),0f,1f);
        if(r<=l||t<=b)return new Window(0f,0f,0f,0f);
        float w=Math.Min(.86f,r-l),h=Math.Min(Clamp(fill,.05f,1f),t-b);
        return new Window((l+r-w)*.5f,(b+t-h)*.5f,(l+r+w)*.5f,(b+t+h)*.5f);
    }
    // Largest rectangular hole between real HUD rectangles. Coordinates may
    // be pixels (GUI Y-down is fine); no camera or Unity dependencies.
    public static Window LargestFree(Window safe,Window[] obstacles)
    {
        obstacles=obstacles??Array.Empty<Window>();
        var xs=new float[2+2*obstacles.Length];int count=2;
        xs[0]=safe.Left;xs[1]=safe.Right;
        foreach(var o in obstacles)
        {xs[count++]=Clamp(o.Left,safe.Left,safe.Right);xs[count++]=Clamp(o.Right,safe.Left,safe.Right);}
        Array.Sort(xs,0,count);
        var low=new float[obstacles.Length];var high=new float[obstacles.Length];
        var best=new Window(0f,0f,0f,0f);float area=0f,centreCost=float.PositiveInfinity;
        void Consider(float l,float b,float r,float t)
        {
            float a=(r-l)*(t-b);if(r<=l||t<=b)return;
            float dx=l+r-safe.Left-safe.Right,dy=b+t-safe.Bottom-safe.Top,cost=dx*dx+dy*dy;
            if(a>area+.0001f||Math.Abs(a-area)<=.0001f&&cost<centreCost)
            {area=a;centreCost=cost;best=new Window(l,b,r,t);}
        }
        for(int left=0;left<count-1;left++)for(int right=left+1;right<count;right++)
        {
            float l=xs[left],r=xs[right];if(r<=l)continue;
            int n=0;
            foreach(var o in obstacles)
            {
                if(o.Right<=l||o.Left>=r||o.Top<=safe.Bottom||o.Bottom>=safe.Top)continue;
                float b=Math.Max(safe.Bottom,o.Bottom),t=Math.Min(safe.Top,o.Top);
                int j=n++;while(j>0&&low[j-1]>b){low[j]=low[j-1];high[j]=high[j-1];j--;}
                low[j]=b;high[j]=t;
            }
            float cursor=safe.Bottom;
            for(int j=0;j<n;j++){Consider(l,cursor,r,low[j]);cursor=Math.Max(cursor,high[j]);}
            Consider(l,cursor,r,safe.Top);
        }
        return best;
    }
    public static float FitCorner(float x,float y,float z,float tanV,float aspect,float near,
        float left,float bottom,float right,float top)
    {
        if(tanV<=0f||aspect<=0f||right<=left||top<=bottom)return float.PositiveInfinity;
        float l=(2f*left-1f)*tanV*aspect,r=(2f*right-1f)*tanV*aspect;
        float b=(2f*bottom-1f)*tanV,t=(2f*top-1f)*tanV;
        float cx=(l+r)*.5f,cy=(b+t)*.5f;
        float need=Math.Max(0f,z+Math.Max(0f,near));
        need=Math.Max(need,(-x-l*z)/(cx-l));
        need=Math.Max(need,(x+r*z)/(r-cx));
        need=Math.Max(need,(-y-b*z)/(cy-b));
        return Math.Max(need,(y+t*z)/(t-cy));
    }
    public static bool FitsCorner(float x,float y,float forwardDepth,float tanV,float aspect,float near,
        float left,float bottom,float right,float top,float tolerance=.00005f)
    {
        if(forwardDepth<near||forwardDepth<=0f||tanV<=0f||aspect<=0f)return false;
        float u=.5f+x/(2f*tanV*aspect*forwardDepth),v=.5f+y/(2f*tanV*forwardDepth);
        return u>=left-tolerance&&u<=right+tolerance&&v>=bottom-tolerance&&v<=top+tolerance;
    }
    public static float SmoothDistance(float current,float target,float free,float dt)
    {
        float alpha=1f-(float)Math.Exp(-5f*Math.Max(0f,dt));
        // A wall is a hard upper limit, including nearer than the near plane.
        return Clamp(current+(target-current)*alpha,0f,Math.Max(0f,free));
    }
    public static float StepAngle(float current,float target,float maximum)
    {
        float delta=(target-current)%360f;
        if(delta>180f)delta-=360f;
        if(delta< -180f)delta+=360f;
        return current+Clamp(delta,-Math.Max(0f,maximum),Math.Max(0f,maximum));
    }
    public static float BeforeCollision(float requested,float hitDistance,float skin)
        =>Clamp(hitDistance-Math.Max(0f,skin),0f,Math.Max(0f,requested));
    public static float NearPlaneRadius(float near,float tanV,float aspect,float minimum)
        =>Math.Max(minimum,Math.Max(0f,near)*(float)Math.Sqrt(1f+tanV*tanV*(1f+aspect*aspect)));

    // CabinFinish: floor at 0.16 m, bottom of the lowest truss at 2.55 m.
    public static bool InsideCabinHeight(float eyeY,float floorY,float lensRadius,float scale)
        =>scale>0f && lensRadius>=0f && eyeY-lensRadius>floorY &&
            eyeY+lensRadius<floorY+(2.55f-.16f)*scale;
}
