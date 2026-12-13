using System;

// Compile against Assets/Oboz/BraxObozObciazenie.cs. No Unity dependency.
static class LoadRegression
{
    static int checks;
    static void Check(bool ok,string msg)
    {
        if(!ok)throw new Exception(msg);
        checks++;
    }
    static int Count(BraxObozObciazenie w,int n,bool timing)
    {
        for(int i=0;i<n;i++)
            for(int k=0;k<(w.Ruch=="HANTLE"?4:2);k++)
                if(!w.UdanaFaza(k,i,n,timing))return i;
        return n;
    }
    static void Main()
    {
        var discs=new[]{2.5f,5f,10f,15f,20f};
        foreach(string id in new[]{"WYCISKANIE","HANTLE","KETTLEBELL","SANIE","ROWER"})
        {
            int options=BraxObozObciazenie.Opcje(id);
            Check(options>1,id);
            Check(!new BraxObozObciazenie(id,options,10,10,100).Aktywne,id);
            Check(!new BraxObozObciazenie(id,-1,10,10,100).Aktywne,id);
            int prev=0;
            for(int j=0;j<options;j++)
            {
                var w=new BraxObozObciazenie(id,j,10,10,100);
                if(w.Sztanga)
                {
                    float kg=20f;
                    for(int p=1;p<=5;p++)
                    {
                        Check(w.Talerz(p)==w.Talerz(p+5),"asymmetric plate");
                        if(w.Talerz(p))kg+=2f*discs[p-1];
                    }
                    Check(kg==w.Wartosc,"wrong total");
                    Check(Count(w,8,true)==(j<2?8:j==2?5:0),"bench baseline");
                    Check(w.UdanaFaza(0,0,8,false),"can lower");
                }
                if(j>0)Check(w.Wartosc>prev,"weights must increase");
                prev=w.Wartosc;
                if(w.Rower)Check(w.Koszt==11+j*2 && Count(w,18,false)==18,"resistance");
                foreach(int fps in new[]{15,24,30,45,60,90,120})
                {
                    float peak=0f;
                    for(int k=0;k<fps*2;k++)
                    {
                        float u=w.NieudanyRuch((float)k/fps);
                        Check(u>=0f && u<.5f,"partial stroke");
                        peak=Math.Max(peak,u);
                    }
                    Check(peak>0f && w.NieudanyRuch(0f)==0f && w.NieudanyRuch(BraxObozObciazenie.CzasProby)==0f,"recovery");
                }
                foreach(int s in new[]{0,10,35,70,100})
                foreach(int e in new[]{15,45,75,100})
                {
                    var a=new BraxObozObciazenie(id,j,s,s,e);
                    var b=new BraxObozObciazenie(id,j,s+5,s+5,e);
                    var c=new BraxObozObciazenie(id,j,s,s,e+10);
                    int n=Count(a,12,true);
                    Check(Count(a,12,false)<=n && Count(b,12,true)>=n && Count(c,12,true)>=n,"power, energy and timing");
                    if(j>0)Check(n<=Count(new BraxObozObciazenie(id,j-1,s,s,e),12,true),"lower load");
                }
            }
        }
        Check(BraxObozObciazenie.Opcje("PRZECIAGANIE")==0,"no load in a duel");
        Console.WriteLine($"LoadRegression {checks} assertions passed");
    }
}
