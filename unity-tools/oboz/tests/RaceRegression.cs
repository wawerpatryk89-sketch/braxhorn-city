using System;
// Runs the production track/race model in .NET, without Unity or mocked physics.
static class RaceRegression
{
    static int checks;
    static void Check(bool b,string why){checks++;if(!b)throw new Exception(why);}
    static BraxObozTorBiegu Oval()=>new BraxObozTorBiegu(false,81.2,94.2,-22,1.2,128);
    static void Advance(BraxObozProbaBiegowa race,double until)
    {while(race.Czas<until-1e-8)race.Aktualizuj(BraxObozProbaBiegowa.Krok,0);}
    static void Geometry()
    {
        foreach(bool sprint in new[]{true,false})
        {
            var tor=sprint?new BraxObozTorBiegu(true,68,100,-24,1.5,128):Oval();
            for(int j=0;j<BraxObozTorBiegu.Pasy;j++)
            {
                var last=tor.Pozycja(j,0);double length=0;
                for(int k=1;k<=24000;k++)
                {
                    var u=tor.Pozycja(j,tor.Dystans*k/24000);
                    double dx=u.X-last.X,dz=u.Z-last.Z;length+=Math.Sqrt(dx*dx+dz*dz);
                    if(!sprint)
                    {
                        double a=81.2+(j+.5)*1.2,b=a+13;
                        Check(Math.Abs(Math.Sqrt(u.X*u.X/(a*a)+(u.Z+22)*(u.Z+22)/(b*b))-1)<.00032,"outside own oval lane");
                    }
                    else Check(Math.Abs(u.X-(65+.75+1.5*j))<.0001,"outside sprint lane");
                    last=u;
                }
                Check(Math.Abs(length-tor.Dystans)<.002,"unequal distances at common finish");
            }
        }
    }
    static void Sprint()
    {
        var tor=new BraxObozTorBiegu(true,68,100,-24,1.5,128);
        foreach(int fps in new[]{15,24,30,45,60,90,120})
        foreach(int mode in new[]{0,1,2,3})
        {
            var race=new BraxObozProbaBiegowa(tor,3,new[]{2,7});
            while(!race.Koniec&&!race.Limit)
            {
                double gaz=mode==3?0:mode==1?1:race.Czas<.2-1e-6?0:1;
                race.Aktualizuj(1.0/fps,gaz);
            }
            Check(race.Starterzy.Length==2,"sprint starter count changed");
            Check(race.Falstart==(mode==1)&&race.Limit==(mode==3),"sprint start/timeout changed");
            if(mode==0)Check(race.Gracz.Meta>0&&race.Gracz.Meta<race.Rywal.Meta,"normal sprint no longer beats AI");
            if(mode==1)Check(race.Gracz.Meta>race.Rywal.Meta,"sprint false start penalty lost");
            Check(race.Gracz.Uczestnik==2&&race.Rywal.Uczestnik==7,"starter IDs changed");
        }
    }
    static BraxObozProbaBiegowa Run(double cadence,int fps)
    {
        var race=new BraxObozProbaBiegowa(Oval(),3,new[]{5,2,7,0});
        race.Starterzy[1].Forma=87;race.Starterzy[2].Forma=93;race.Starterzy[3].Forma=97;
        double next=.2;
        while(!race.Koniec&&!race.Limit)
        {
            if(race.Czas>=next-1e-8&&race.Gracz.Meta<0)
            {
                race.Impuls(race.NastepnaStrona);next+=1/cadence;
            }
            // A fully raised joystick is deliberately present: the oval must
            // use accepted alternating taps, not accidentally add throttle.
            race.Aktualizuj(1.0/fps,1);
        }
        return race;
    }
    static void Cadence()
    {
        var minimum=new double[]{double.PositiveInfinity,double.PositiveInfinity,double.PositiveInfinity,double.PositiveInfinity};
        var maximum=new double[4];
        foreach(int fps in new[]{15,24,30,45,60,90,120})
        {
            double previous=double.PositiveInfinity;
            for(int rate=2;rate<=5;rate++)
            {
                var race=Run(rate,fps);double time=race.Gracz.Meta;
                Check(race.Starterzy.Length==4,"oval must fill all four existing lanes");
                Check(!race.Falstart&&!race.Limit&&race.Koniec,"correct alternation failed to finish");
                Check(time>0&&time<previous,"faster correct cadence did not run faster");
                Check(race.Gracz.Rezerwa==1&&!race.Gracz.Wyczerpany,"hidden fatigue reversed cadence benefit");
                foreach(var b in race.Starterzy)
                    Check(b.Meta>0&&Math.Abs(b.Metry-race.Tor.Dystans)<1e-8,"starter not at measured finish");
                minimum[rate-2]=Math.Min(minimum[rate-2],time);maximum[rate-2]=Math.Max(maximum[rate-2],time);
                previous=time;
            }
        }
        for(int i=0;i<4;i++)
        {
            Check(maximum[i]-minimum[i]<.5,"cadence result depends materially on frame rate");
            Console.WriteLine($"oval {i+2} taps/s: {minimum[i]:F3}..{maximum[i]:F3} s (15–120 FPS)");
        }
    }
    static void InputEdges()
    {
        var race=new BraxObozProbaBiegowa(Oval(),3);
        Advance(race,.2);Check(!race.Impuls(1),"right started before instructed left");
        Check(race.Impuls(0),"first left rejected");
        Check(!race.Impuls(1),"simultaneous buttons counted twice");
        for(int n=0;n<600;n++){race.Impuls(0);race.Aktualizuj(1.0/120,1);}
        Check(race.PoprawneKroki==1,"one held/repeated side gained steps");
        Check(race.Gracz.Metry<5&&race.Gracz.Predkosc==0,"one initial tap sustained running");
        Check(race.NastepnaStrona==1,"wrong side consumed expected side");
        Check(race.Impuls(1),"correct side after stopped rhythm rejected");
        race.WyzerujRytm();Check(race.RytmNaSekunde==0&&race.NastepnaStrona==0,"pause kept cadence or wrong resume cue");
        var noInput=new BraxObozProbaBiegowa(Oval(),3);
        Advance(noInput,10);Check(noInput.Gracz.Metry==0&&noInput.Gracz.Reakcja<0,"joystick or countdown moved player");
        var early=new BraxObozProbaBiegowa(Oval(),3);
        Advance(early,-.5);Check(!early.Impuls(0)&&early.Falstart,"early press not gated");
        Advance(early,.3);Check(!early.Impuls(0)&&early.Gracz.Metry==0,"false start penalty bypassed");
        Advance(early,.7);Check(early.Impuls(0),"runner cannot recover after false start");
        Check(early.Impuls(1)==false,"second button ignored minimum edge interval");
        Advance(early,.825);Check(early.Impuls(1),"valid next alternating step rejected");
        bool duplicate=false,tooMany=false;
        try{new BraxObozProbaBiegowa(Oval(),3,new[]{1,1,2,3});}catch(ArgumentException){duplicate=true;}
        try{new BraxObozProbaBiegowa(Oval(),3,new[]{0,1,2,3,4});}catch(ArgumentException){tooMany=true;}
        Check(duplicate&&tooMany,"invalid starter assignment accepted");
    }
    static void TreadmillCadence()
    {
        foreach(double cadence in new[]{.8,1,1.4,2.2,3.5,4.5})
        {
            var steps=new BraxObozRytmKrokow(1.4);double time=0;
            for(int i=0;i<30;i++)
            {
                Check(steps.Nacisnij(steps.NastepnaStrona,time),"valid slow/fast treadmill step rejected");
                time+=1/cadence;
            }
            double justBeforeNext=time-.02/cadence;
            Check(Math.Abs(steps.Tempo(justBeforeNext)-cadence)<1e-9,"slow walking faded before next ordinary step");
            int count=steps.Kroki;
            Check(!steps.Nacisnij(1-steps.NastepnaStrona,justBeforeNext)&&steps.Kroki==count,"repeated same side inflated treadmill cadence");
            Check(steps.Tempo(time+10)==0,"no fresh steps kept the treadmill runner moving");
            steps.WyczyscRytm();
            Check(steps.NastepnaStrona==0&&steps.Tempo(time)==0&&steps.Kroki==count,"pause changed earned steps or kept stale rhythm");
        }
        foreach(double threshold in new[]{1.8,2.2,2.6})
        foreach(double maximum in new[]{3.1,4.2,5.2})
        {
            double previous=0;
            for(int n=1;n<=45;n++)
            {
                double cadence=n/10.0;
                double speed=BraxObozRytmKrokow.PredkoscBiezni(cadence,threshold,maximum);
                double prompt=BraxObozRytmKrokow.TempoBiezni(speed,threshold,maximum);
                Check(speed>previous,"faster accepted treadmill rhythm did not raise speed");
                Check(Math.Abs(prompt-cadence)<1e-10,"on-screen target rhythm disagrees with actual speed mapping");
                previous=speed;
            }
            Check(BraxObozRytmKrokow.PredkoscBiezni(0,threshold,maximum)==0,"zero cadence moved treadmill runner");
            Check(BraxObozRytmKrokow.PredkoscBiezni(20,threshold,maximum)==maximum,"excess taps bypassed physical top speed");
        }
        Console.WriteLine("treadmill cadence PASS: 0.8–4.5 taps/s, stale/held inputs, pause, native-speed inverse mapping");
    }
    static void DailyHeats()
    {
        var tor=Oval();
        for(int count=2;count<=4;count+=2)
        for(int player=-1;player<count;player++)
        {
            var ids=new int[count];var lanes=new int[count];
            for(int i=0;i<count;i++){ids[i]=i+3;lanes[i]=(i+2)%4;}
            var r=new BraxObozProbaBiegowa(tor,3,ids,lanes,player);
            while(!r.Koniec&&!r.Limit)
            {
                if(player>=0&&r.Czas>=.2&&r.Gracz.Meta<0)
                    r.Impuls(r.NastepnaStrona);
                r.Aktualizuj(.2,0);
            }
            Check(r.Koniec&&!r.Limit,"a real 2/4-person heat failed to finish");
            Check(r.MaGracza==(player>=0),"spectator heat stole player control");
            for(int i=0;i<count;i++)
            {
                Check(r.Starterzy[i].Pas==lanes[i]&&r.Starterzy[i].Uczestnik==ids[i],"daily heat changed lane or athlete");
                Check(r.Starterzy[i].Meta>0,"an AI or player has no measured finish");
            }
        }
        var pausedPlayer=new BraxObozProbaBiegowa(tor,3,new[]{0,1,2,3},new[]{3,2,1,0},2);
        while(!pausedPlayer.Limit)pausedPlayer.Aktualizuj(.2,0);
        Check(pausedPlayer.Gracz.Meta<0&&pausedPlayer.Gracz.Metry==0,"idle real player was auto-completed as AI");
        for(int i=0;i<4;i++)if(i!=2)Check(pausedPlayer.Starterzy[i].Meta>0,"AI stopped because player supplied no input");
        bool duplicateLane=false;
        try{new BraxObozProbaBiegowa(tor,3,new[]{0,1},new[]{2,2},1);}catch(ArgumentException){duplicateLane=true;}
        Check(duplicateLane,"two athletes occupied the same assigned lane");
        Console.WriteLine("DAILY_HEATS PASS: 2/4 runners, all player slots, AI-only heats, unique lanes, no completion without taps");
    }
    static void StartSignals()
    {
        foreach(var tor in new[]{Oval(),new BraxObozTorBiegu(true,68,100,-24,1.5,128)})
        foreach(int fps in new[]{15,24,30,45,60,90,120})
        {
            var r=new BraxObozProbaBiegowa(tor,3);
            int n=r.Starterzy.Length;
            for(int f=0;f<500;f++)Check(!r.NaLinii(n-1,1d/fps),"late runner");
            for(int f=0;f<5;f++)Check(!r.NaLinii(n,.10),"settle too short");
            Check(!r.NaLinii(n-1,.01),"lost alignment must reset hold");
            for(int f=0;f<5;f++)Check(!r.NaLinii(n,.10),"new hold must be continuous");
            Check(r.NaLinii(n,.05)&&r.Czas==-3,"hold ran the race clock");
            int last=4;string signals="";
            for(int f=0;f<=3*fps;f++)
            {
                int phase=r.FazaStartu;
                if(phase!=last){signals+=phase;last=phase;}
                Check(Math.Abs(r.Czas-(-3+f/(double)fps))<=BraxObozProbaBiegowa.Krok+1e-7,"start time");
                foreach(var b in r.Starterzy)Check(b.Metry==0&&b.Meta<0&&b.Reakcja<0,"moved before start");
                double time=r.Czas;r.Aktualizuj(0,1);
                Check(time==r.Czas&&phase==r.FazaStartu,"pause counted");
                r.Aktualizuj(1d/fps,0);
            }
            Check(signals=="3210","missing or repeated signal "+signals);
        }
        Console.WriteLine("START_SIGNALS PASS: sprint/oval, missing starter, realignment, pause, 3-2-1-start");
    }
    static void FinishMotion()
    {
        var race=Run(5,60);
        foreach(var b in race.Starterzy)
        {
            var line=race.Tor.Pozycja(b.Pas,race.Tor.Dystans);
            var origin=race.Tor.PoMecie(b.Pas,0);
            Check(Math.Abs(line.X-origin.X)+Math.Abs(line.Z-origin.Z)<1e-7,"deceleration starts at common line");
            double time=b.Meta,last=0,speed=b.PredkoscNaMecie;
            Check(speed>0,"measured crossing speed");
            for(int i=1;i<=240;i++)
            {
                double d=b.Wyhamuj(i/60d,out double v);
                Check(d>=last && d<=6.41 && v<=speed && v>=0,"bounded lane rollout");
                last=d;speed=v;
            }
            var stop=race.Tor.PoMecie(b.Pas,last);
            Check(speed<1e-6 && stop.Z>line.Z && b.Meta==time && b.Metry==race.Tor.Dystans,"stop without score drift");
        }
    }
    static void Main()
    {
        Geometry();FinishMotion();StartSignals();Sprint();Cadence();InputEdges();TreadmillCadence();DailyHeats();
        Console.WriteLine($"RACE_REGRESSION PASS checks={checks}; real geometry/simulation, not Unity scene or phone");
    }
}
