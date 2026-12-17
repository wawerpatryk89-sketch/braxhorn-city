using System;
using System.Numerics;
using G=BraxObozKadrGeometria;

internal static class Program
{
    static int checks;
    static void Check(bool yes,string message)
    {checks++;if(!yes)throw new Exception(message);}
    static Vector3[] Corners(Vector3 extent,Vector3 centre)
    {
        var c=new Vector3[8];
        for(int i=0;i<8;i++)c[i]=centre+new Vector3((i&1)==0?-extent.X:extent.X,(i&2)==0?-extent.Y:extent.Y,(i&4)==0?-extent.Z:extent.Z);
        return c;
    }
    static void ProjectionCases()
    {
        float[] aspects={9f/21f,9f/16f,1f,4f/3f,16f/9f,21f/9f};
        float[] fovs={35f,50f,65f,90f,110f};
        var windows=new[]{new G.Window(.07f,.19f,.93f,.81f),new G.Window(.12f,.2f,.85f,.72f),
            new G.Window(.04f,.54f,.80f,.86f),new G.Window(.30f,.08f,.91f,.6f)};
        var boxes=new[]{new Vector3(.65f,1.3f,.6f),new Vector3(.7f,1.7f,3.55f),
            new Vector3(3.0f,1.85f,.6f),new Vector3(5.8f,1.5f,2.2f)};
        foreach(float aspect in aspects)foreach(float fov in fovs)foreach(var window in windows)
        foreach(var extent in boxes)foreach(float yaw in new[]{0f,37f,179f,265f})foreach(float pitch in new[]{10f,32f,58f})
        {
            float rad=(float)Math.PI/180f,tan=(float)Math.Tan(fov*rad*.5f);
            Vector3 back=Vector3.Normalize(new Vector3((float)(Math.Sin(yaw*rad)*Math.Cos(pitch*rad)),(float)Math.Sin(pitch*rad),(float)(Math.Cos(yaw*rad)*Math.Cos(pitch*rad))));
            Vector3 right=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,-back)),up=Vector3.Cross(-back,right);
            var points=Corners(extent,new Vector3(.13f,-.08f,.1f)); // smoothed focus differs from bounds centre
            float need=0f;
            foreach(var p in points)need=Math.Max(need,G.FitCorner(Vector3.Dot(p,right),Vector3.Dot(p,up),Vector3.Dot(p,back),tan,aspect,.2f,
                window.Left,window.Bottom,window.Right,window.Top));
            Check(float.IsFinite(need)&&need>0f,"finite positive distance");
            float cx=(window.Left+window.Right-1f)*tan*aspect,cy=(window.Bottom+window.Top-1f)*tan;
            Vector3 ray=back-right*cx-up*cy,eye=ray*(need+.002f);
            foreach(var p in points)
            {
                var v=p-eye;float x=Vector3.Dot(v,right),y=Vector3.Dot(v,up),z=Vector3.Dot(v,-back);
                // Independent direct perspective projection verifies all eight corners.
                float u=.5f+x/(2f*tan*aspect*z),screenY=.5f+y/(2f*tan*z);
                Check(z>=.19999f&&u>=window.Left-.00001f&&u<=window.Right+.00001f&&
                    screenY>=window.Bottom-.00001f&&screenY<=window.Top+.00001f,"all corners inside HUD window");
                Check(G.FitsCorner(x,y,z,tan,aspect,.19999f,window.Left,window.Bottom,window.Right,window.Top),"runtime final-frame check agrees");
            }
            // A close wall makes a full frame infeasible; do not call the shortened shot a fit.
            float free=need*.35f,shortened=G.SmoothDistance(need,need,free,1f/60f);
            Check(shortened<=free,"wall remains a hard limit");
            bool all=true;
            foreach(var p in points)
            {
                var v=p-ray*shortened;
                all&=G.FitsCorner(Vector3.Dot(v,right),Vector3.Dot(v,up),Vector3.Dot(v,-back),tan,aspect,.2f,
                    window.Left,window.Bottom,window.Right,window.Top);
            }
            Check(!all,"insufficient clearance is reported as incomplete framing");
        }
    }
    static void MotionCases()
    {
        foreach(int hz in new[]{24,30,60,120})
        {
            float distance=3f;
            for(int i=0;i<hz*2;i++)
            {
                float next=G.SmoothDistance(distance,8f,8f,1f/hz);
                Check(next>distance&&next<8f,"outward move is gradual, not Max(target,Lerp)");distance=next;
            }
            Check(distance>7.999f,"outward movement converges");
            float inward=G.SmoothDistance(distance,3f,distance,1f/hz);
            Check(inward<distance&&inward>3f,"inward movement is gradual when clearance permits");
            Check(G.SmoothDistance(distance,8f,.015f,1f/hz)<=.015f,"near minimum cannot cross a close wall");
            float angle=0f;
            for(int i=0;i<hz*3;i++)
            {
                float next=G.StepAngle(angle,180f,80f/hz);
                Check(Math.Abs(next-angle)<=80f/hz+.0001f,"no 180-degree side jump");angle=next;
            }
            Check(Math.Abs(angle-180f)<.001f,"side transition reaches opposite side");
        }
        Check(Math.Abs(G.StepAngle(179f,-179f,1f)-180f)<.001f,"short path across signed yaw wrap");
        Check(G.BeforeCollision(5f,.01f,.04f)==0f,"collision skin never produces negative travel");
        Check(G.BeforeCollision(5f,8f,.04f)==5f,"contact beyond target does not lengthen travel");
        Check(G.BeforeCollision(5f,2f,.04f)<2f,"swept movement stops before contact");
        Check(G.NearPlaneRadius(.3f,.6f,2.33f,.115f)>=.3f*MathF.Sqrt(1f+.36f*(1f+2.33f*2.33f))-.00001f,"near-plane corners inside collision sphere");
    }
    static void SafeAreaCases()
    {
        // GUI uses top-down Y, viewport bottom-up. Include both notch and HUD.
        var w=G.WindowFromGui(80f,220f,1760f,620f,0f,0f,1920f,1080f,1080f,.69f);
        Check(w.Bottom>=240f/1080f-.00001f&&w.Top<=860f/1080f+.00001f,"landscape HUD and safe area conversion");
        Check(w.Left>=80f/1920f&&w.Right<=1840f/1920f,"horizontal safe area");
        var portrait=G.WindowFromGui(30f,390f,1020f,1150f,0f,0f,1080f,1920f,1920f,.69f);
        Check(portrait.Bottom>=380f/1920f-.00001f&&portrait.Top<=1530f/1920f+.00001f,"portrait HUD conversion");
        var clipped=G.WindowFromGui(100f,100f,300f,300f,960f,0f,960f,1080f,1080f,.62f);
        Check(clipped.Right==clipped.Left,"disjoint viewport has no fabricated usable rectangle");
    }
    static bool Overlap(G.Window a,G.Window b)=>a.Left<b.Right&&a.Right>b.Left&&a.Bottom<b.Top&&a.Top>b.Bottom;
    static void HudHoleCases()
    {
        var random=new Random(122613);
        for(int sample=0;sample<160;sample++)
        {
            var safe=new G.Window(0f,0f,12f,10f);var blocked=new G.Window[1+sample%5];
            for(int i=0;i<blocked.Length;i++)
            {
                float x=random.Next(-2,12),y=random.Next(-2,10);
                blocked[i]=new G.Window(x,y,x+random.Next(1,7),y+random.Next(1,6));
            }
            var free=G.LargestFree(safe,blocked);float area=(free.Right-free.Left)*(free.Top-free.Bottom);
            Check(free.Left>=0f&&free.Right<=12f&&free.Bottom>=0f&&free.Top<=10f,"free window stays in safe area");
            foreach(var obstacle in blocked)Check(!Overlap(free,obstacle)||area==0f,"free window avoids every real HUD panel");
            // Independent exhaustive integer-grid oracle. With integer
            // obstacle edges, an optimum can be attained on this grid.
            float oracle=0f;
            for(int l=0;l<12;l++)for(int r=l+1;r<=12;r++)for(int b=0;b<10;b++)for(int t=b+1;t<=10;t++)
            {
                var candidate=new G.Window(l,b,r,t);bool clear=true;
                foreach(var obstacle in blocked)if(Overlap(candidate,obstacle)){clear=false;break;}
                if(clear)oracle=Math.Max(oracle,(r-l)*(t-b));
            }
            Check(Math.Abs(oracle-area)<.001f,"selected HUD hole has maximum area");
        }
        var none=G.LargestFree(new G.Window(0,0,10,10),new[]{new G.Window(-1,-1,11,11)});
        Check(none.Left==none.Right,"fully covered screen has no invented free window");
    }
    static void CabinCases()
    {
        const float k=1.294f, floor=.16f*k;
        foreach(float aspect in new[]{4f/3f,16f/9f,20f/9f,21f/9f})
        {
            float radius=G.NearPlaneRadius(.3f,MathF.Tan(29f*MathF.PI/180f),aspect,.18f*k);
            foreach(float height in new[]{1.28f,1.42f,1.47f,1.52f,1.64f})
                Check(G.InsideCabinHeight(floor+height*k,floor,radius,k),"checked interior shot inside cabin");
            // Actual production camera positions from day review #7.
            foreach(float y in new[]{4.8455563f,5.0678563f,floor+radius*.5f,2.55f*k-radius*.5f})
                Check(!G.InsideCabinHeight(y,floor,radius,k),"reject roof, beam and floor intersections");
        }
    }
    static int Main()
    {
        ProjectionCases();MotionCases();SafeAreaCases();HudHoleCases();CabinCases();
        Console.WriteLine($"CAMERA_MATH_PASS checks={checks}; production arithmetic, no Unity Physics/render assertion");return 0;
    }
}
