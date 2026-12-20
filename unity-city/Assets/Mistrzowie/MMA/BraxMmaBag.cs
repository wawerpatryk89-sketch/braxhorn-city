using System;

// Dwie osie wahadła w metrach i radianach. X to obrót wokół poziomej belki.
// Chwile kontaktu odpowiadają klatkom treningu wyeksportowanym z Blendera.
public sealed class BraxMmaBag
{
    public const float Deg = 57.29577951f;
    public float X,Z,U,V,Phase,Delay;
    public int Count;
    public float Impact;
    public bool Training{get;private set;}
    void Interrupt()
    {
        Training=false;Phase=0;next=0;
    }
    // Samo przejście przez pion nie wystarczy, jeśli worek wraca z dużą prędkością.
    bool AtRest()
    {
        return Delay<=0&&X*X+Z*Z+(U*U+V*V)/5.08f<.000064f;
    }
    readonly int track;
    int next;
    readonly float period;
    struct Contact
    {
        public float t,p,s,expectedX,expectedZ;
        public Contact(int frame,float power,float lateral,float x,float z)
        {t=frame/25f;p=power;s=lateral;expectedX=x;expectedZ=z;}
    }
    static readonly Contact[] Dawid={
        new Contact(14,0.4300f,-0.0160f,0.006581f,-0.000074f),
        new Contact(20,0.8920f,0.0580f,0.085303f,-0.003010f),
        new Contact(63,0.8500f,-0.0740f,-0.047938f,-0.000877f),
        new Contact(111,0.4200f,-0.0200f,-0.026756f,0.004111f),
        new Contact(117,0.9300f,0.0550f,0.042622f,0.000804f),
        new Contact(160,0.9800f,-0.0640f,-0.040532f,-0.001439f),
        new Contact(203,0.8420f,-0.0250f,-0.015925f,0.002355f),
    };
    static readonly Contact[] Alan={
        new Contact(17,0.9300f,0.0730f,0.008151f,0.000399f),
        new Contact(60,0.5000f,-0.0130f,-0.028533f,-0.002252f),
        new Contact(66,0.9170f,0.0540f,0.041571f,-0.006130f),
        new Contact(111,0.7700f,-0.0740f,-0.050752f,-0.000613f),
        new Contact(151,0.4970f,-0.0250f,0.004336f,0.000934f),
        new Contact(157,0.9030f,0.0610f,0.070335f,-0.000955f),
        new Contact(201,0.9850f,0.0470f,-0.049794f,-0.001733f),
    };
    public BraxMmaBag(int index)
    {
        track=index==1?1:index==4?4:0;
        period=track==1?275f/25:273f/25;
    }
    public void Reset(){Interrupt();Delay=X=Z=U=V=Impact=0;Count=0;}
    static void Swing(ref float a,ref float speed,float dt)
    {
        speed+=(-5.08f*(float)Math.Sin(a)-1.99f*speed)*dt;
        a+=speed*dt;
        if(Math.Abs(a)>.376f){a=Math.Sign(a)*.376f;speed*=-.14f;}
    }
    public void Step(float dt,bool actor)
    {
        Impact=0;
        if(dt<=0)return;
        var hits=track==1?Dawid:Alan;
        bool allowed=actor&&track!=0;
        if(!allowed)Interrupt();
        // Podział kroku dokładnie w chwili kontaktu, również podczas wolnego odświeżania.
        while(dt>.0000001f)
        {
            if(allowed&&!Training&&AtRest())Training=true;
            float due=next<hits.Length?hits[next].t:period;
            float d=Math.Min(dt,1f/150);
            if(Training)d=Math.Min(d,Math.Max(0,due-Phase));
            Swing(ref X,ref U,d);Swing(ref Z,ref V,d);
            dt-=d;Delay=Math.Max(0,Delay-d);
            if(!Training)continue;
            Phase+=d;
            if(Phase<due-.000001f)continue;
            if(next==hits.Length){Phase=0;next=0;continue;}
            var h=hits[next++];
            if(Math.Abs(X-h.expectedX)>.014f||Math.Abs(Z-h.expectedZ)>.014f||Delay>0)
            {Interrupt();continue;}
            U+=h.p;V+=h.s;Impact=h.p;Count++;
        }
    }
    // Przecięcie osi ruszającego się worka na wysokości rękawicy lub kopnięcia.
    public float Ahead(bool kick){return -(kick?2.42f:1.91f)*(float)Math.Tan(X);}
    public float Across(bool kick){return (kick?2.42f:1.91f)*(float)(Math.Tan(Z)/Math.Cos(X));}
    public static bool ContactAt(float dx,float dz,float fx,float fz,bool kick)
    {
        float len=(float)Math.Sqrt(fx*fx+fz*fz);
        if(len<.001f)return false;
        float along=(dx*fx+dz*fz)/len;
        float side=Math.Abs(dx*fz-dz*fx)/len;
        float reach=kick?1.50f:1.26f;
        return along>.205f&&along<reach&&side<(kick?.37f:.331f)&&dx*dx+dz*dz<reach*reach;
    }
    public float Strike(float fx,float fz,bool kick,float distance,float lateral)
    {
        float len=(float)Math.Sqrt(fx*fx+fz*fz);if(len<.001f||Delay>0)return 0;
        fx/=len;fz/=len;
        float alignment=Math.Max(.44f,1-.55f*Math.Abs(lateral)/.36f);
        float range=Math.Max(.55f,1-.84f*Math.Abs(distance-(kick?1.055f:.927f)));
        float power=(kick?1.168f:.831f)*alignment*range;
        float closing=Math.Max(-.25f,Math.Min(.25f,(U*fz-V*fx)*.22f));
        power*=1+closing;
        U=Math.Max(-1.44f,Math.Min(1.44f,U-fz*power));
        V=Math.Max(-1.44f,Math.Min(1.44f,V+fx*power));
        Interrupt();Delay=kick?.35f:.218f;return power;
    }
}
