using System;

class PostojSimulation
{
    static int checks;
    static void Check(bool value)
    {
        ++checks;
        if(!value)throw new Exception("Postoj check "+checks);
    }
    static void Main()
    {
        foreach(int fps in new[]{4,8,12,15,20,30,60,90,120})
        {
            float dt=1f/fps;
            var group=new BraxObozPostoj[10];
            for(int i=0;i<group.Length;i++)
            {
                // Standing in the doorway with a small positional jitter.
                // The first actor blocks. The roommate is waiting deliberately.
                var p=new BraxObozPostoj();
                for(int j=0;j<=10*fps;j++)
                {
                    p.Sprawdz(1,i*2f,.04f*(j%2),dt,true);
                    if(j<3*fps)Check(!p.MoznaPrzerwac);
                    if(j>3*fps)Check(p.MoznaPrzerwac);
                    if(j<9*fps)Check(!p.Stoi);
                    if(j>9*fps)Check(p.Stoi);
                    group[i].Sprawdz(0,0,0,dt,false);
                    Check(!group[i].MoznaPrzerwac);
                }
                p.Sprawdz(2,i*2f,0,dt,true);
                Check(!p.MoznaPrzerwac && !p.Stoi);
                for(int j=0;j<=20*fps;j++)
                {
                    p.Sprawdz(2,i*2f,j*dt*.25f,dt,true);
                    Check(!p.MoznaPrzerwac);
                }
                for(int j=0;j<=15*fps;j++)p.Sprawdz(2,i*2f,5f,0,true);
                p.Sprawdz(2,i*2f,5f,90f,true);
                Check(!p.MoznaPrzerwac);
                for(int j=0;j<=12*fps;j++)p.Sprawdz(2,i*2f,5f,dt,true);
                Check(p.Stoi);
                p.Sprawdz(2,i*2f+.2f,5f,dt,true);
                Check(!p.Stoi && !p.MoznaPrzerwac);
                p.Sprawdz(4,i*2f+.2f,5f,dt,false);
                Check(p.Sekundy==0f);
            }
        }
        Console.WriteLine("POSTOJ_SIMULATION PASS checks="+checks);
    }
}
