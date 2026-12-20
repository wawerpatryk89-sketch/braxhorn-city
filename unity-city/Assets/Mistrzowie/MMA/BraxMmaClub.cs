using UnityEngine;
using System;

// Obsada, rozmowy i sparing korzystają z jednej rejestracji IBraxInterakcja.
public sealed partial class BraxMmaAcademy
{
    public BraxMmaActor[] people;
    readonly BraxMmaSparring match=new BraxMmaSparring();
    BraxMmaScript script;
    AudioSource voice;
    BraxMmaPhrase line;
    float phraseAt,life,walkPhase;
    int talk=-1,invited=-1;
    float coachTime,coachStride,lessonStart=-1;
    bool coaching,callout;
    readonly string[] athleteAnswers={"Sparuj ze mną","Co ćwiczysz?"};
    string[] Answers{get{return talk>=3?athleteAnswers:Responses[talk];}}
    bool menu,voicePaused,eligible;
    Vector3 foe,aim,startAim,localUser;
    static readonly string[][] Responses={
        new[]{"MMA","Boks","Kopnięcia","Zasady"},
        new[]{"1 minuta","3 minuty","5 minut"},
        new[]{"Mata","Rękawice","Ochraniacze","Zwróć"}
    };
    bool Roster{get{return people!=null&&people.Length==10;}}
    int Staff(Vector3 p)
    {
        if(!Roster||state.Active||rest!=""||running!=""||p.y<-.43f||p.y>2.93f)return -1;
        if(p.z>1.44f&&p.z<5.6f&&p.x>-9.27f&&p.x< -3.67f)return 1;
        if(talk>=0&&talk!=1&&D(people[talk].node.localPosition,p)<5.76f)return talk;
        if(p.z>6.5f&&p.z<10.76f&&D(people[0].node.localPosition,p)<3.75f)return 0;
        if(p.z>10&&p.z<12.52f&&D(people[2].home,p)<2.41f&&D(people[2].home,p)<D(people[3].node.localPosition,p))return 2;
        float best=1.16f;int candidate=-1;
        for(int i=3;i<10;i++)
        {
            if(Reserved(i))continue;
            float d=D(people[i].node.localPosition,p);
            if(d<best&&(i!=3&&i!=4||p.z>10.02f)){best=d;candidate=i;}
        }
        return candidate;
    }
    string ClubPrompt(Vector3 p)
    {
        if(match.Active)return traveler>=0?"ANULUJ SPARING":"ZAKOŃCZ SPARING";
        if(talk>=0)return "ZAMKNIJ ROZMOWĘ";
        int who=Staff(p);
        if(who>=3)return people[who].title.ToUpperInvariant()+" • ROZMOWA / SPARING";
        switch(who)
        {
            case 0:return "ROZMOWA • IGOR / TRENING";
            case 1:return "LENA • CZAS RUNDY";
            case 2:return "OLEK • SPRZĘT I MATA";
            default:return null;
        }
    }
    void EndTalk()
    {
        if(voice){voice.Stop();voice.clip=null;}
        if(talk>=0&&Roster)people[talk].Face(0,0,0,0,0,.1f);
        talk=-1;line=null;phraseAt=0;voicePaused=false;
    }
    void Say(int answer,int speaker=-1)
    {
        if(script==null)
        {
            var file=Resources.Load<TextAsset>("BraxMMA/dialogue");
            if(file)script=JsonUtility.FromJson<BraxMmaScript>(file.text);
        }
        line=script==null?null:script.Get(speaker>=0?speaker:talk,answer);phraseAt=0;
        if(voice){voice.Stop();voice.clip=null;}
        if(line==null||!player.DzwiekMMA)return;
        if(!voice){voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.volume=.87f;}
        voice.clip=Resources.Load<AudioClip>("BraxMMA/"+line.id);
        if(voice.clip)voice.Play();
    }
    bool ClubInteract(Vector3 p)
    {
        if(match.Active){FinishMatch(true);return true;}
        if(talk>=0){EndTalk();return true;}
        int k=Staff(p);if(k<0)return false;
        menu=false;
        if(callout){EndTalk();lessonStart=coachTime-5.5f;}
        callout=false;talk=k;Say(0);return true;
    }
    void Choose(int option)
    {
        if(talk<0||option<1||option>Answers.Length)return;
        if(talk==0&&option<=3)
        {
            program=option-1;PlayerPrefs.SetInt(SaveKey+"plan",program);
            if((gear==1&&program!=1)||(gear==3&&program!=2))gear=0;
            Tell("TRENING   /   "+Programs[program]);
        }
        if(talk==1)
        {
            timeMode=option-1;PlayerPrefs.SetInt(SaveKey+"time",timeMode);
            Clock(Times[timeMode]);Tell("RUNDA   /   "+ClockText(Times[timeMode]));
        }
        if(talk==2&&option>=2)
        {
            gear=option==2?1:option==3?3:0;
            Tell("KLUB   /   "+Gear[gear]);
        }
        if(talk>=3&&option==1)
        {
            invited=talk-3;
            Tell("SPARING   /   "+people[talk].title+"   /   WEJDŹ DO DUŻEGO OKTAGONU");
        }
        Say(option);
    }
    void PauseVoice(bool stop)
    {
        if(strikeSource){if(stop)strikeSource.Pause();else if(voicePaused)strikeSource.UnPause();}
        if(!voice||voicePaused==stop){voicePaused=stop;return;}
        voicePaused=stop;if(stop)voice.Pause();else if(voice.clip)voice.UnPause();
    }
    void EndClub()
    {
        menu=false;eligible=false;callout=false;coaching=false;coachTime=coachStride=0;lessonStart=-1;invited=-1;EndTalk();FinishMatch(false);traveler=-1;returning=false;
        if(Roster)foreach(var a in people)if(a!=null&&a.node)a.Home();
    }
    void Activity(Vector3 p,float dt)
    {
        if(!Roster)return;
        localUser=p;life+=dt;
        if(talk>=0&&Staff(p)!=talk)EndTalk();
        if(callout&&(line==null||phraseAt>=line.seconds||talk>=0||Reserved(3)||station=="bag1"))
        {callout=false;if(talk<0)EndTalk();}
        if(voice&&!player.DzwiekMMA&&voice.clip){voice.Stop();voice.clip=null;}
        if(line!=null)
        {
            phraseAt+=dt;
            if(voice&&voice.clip&&voice.isPlaying)phraseAt=voice.time;
        }
        eligible=traveler<0&&!state.Active&&!match.Active&&rest==""&&running==""&&talk<0&&p.y>.39f&&p.y<2.8f&&Cage(p,0,15.6f,4.18f);
        if(!eligible)menu=false;
        for(int i=0;i<10;i++)
        {
            var a=people[i];
            FacialMotion(i,a);
            if(Reserved(i))continue;
            if(i==0){CoachStep(a,p,dt);continue;}
            if(i>=3&&(talk==i||((i==5||i==6)&&talk==11-i)))
            {
                a.body.enabled=true;
                Vector3 to=p-a.node.localPosition;to.y=0;
                if(talk==i&&to.sqrMagnitude>.001f)
                    a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,Quaternion.LookRotation(to*(-1)),dt*250f);
                a.Sample(talk==i?26:1,(phraseAt/7.08f+.04f)%1,dt);
                a.last=life;continue;
            }
            float ds=D(a.home,p);
            if(ds>31*31){a.body.enabled=false;continue;}
            a.body.enabled=true;
            int clip=0;
            float tick=life%a.period;
            // Strefy oddawane zawodnikowi gracza w trakcie jego sesji.
            var goal=a.home;
            if(i==3||i==4)
            {
                string id=i==3?"bag1":"bag4";
                if(station==id){goal.x+=.92f;goal.z+=.735f;clip=1;}
            }
            if((i==5||i==6)&&station=="tech")
            {goal.x=i==5?-14.78f:-10.59f;goal.z=19.34f;clip=1;}
            else if((i==5||i==6)&&Reserved(11-i))
            {
                // Gdy partner jest na sparingu, drugi przechodzi do walki z cieniem.
                clip=23;
            }
            if((i==7||i==8)&&station=="mat")
            {goal.x=i==7?8.48f:17.72f;goal.z=i==7?21.26f:13.02f;clip=1;}
            if(ds<1.42f&&i!=1&&i!=3&&i!=4)
            {
                var delta=goal-p;delta.y=0;
                if(delta.sqrMagnitude>.001f)goal+=delta.normalized*(.52f*Mathf.Clamp01(1.35f-delta.magnitude));
            }
            Vector3 was=a.node.localPosition;
            a.node.localPosition=Vector3.MoveTowards(was,goal,dt*1.36f);
            if(i>=3)
            {
                float step=Mathf.Sqrt(D(was,a.node.localPosition));
                if(step>.0001f)
                {
                    MoveAthlete(i,a,goal-was,step,1.36f,dt,ref a.cycle);
                    a.last=-100;continue;
                }
                a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,Quaternion.Euler(0,a.heading,0),dt*343);
                if(clip==1)clip=19;
            }
            if(i<3&&i!=1)
            {
                Vector3 look=p-a.home;look.y=0;
                Quaternion q=ds<5&&look.sqrMagnitude>.01f?Quaternion.LookRotation(look*(-1)):Quaternion.Euler(0,a.heading,0);
                a.node.localRotation=Quaternion.Slerp(a.node.localRotation,q,dt*5f);
            }
            bool atBag=i==3||i==4;
            if(clip==0&&atBag)
            {
                var bag=parts[i==3?"bag1":"bag4"].bag;
                if(!bag.Training)clip=1;
                else tick=bag.Phase;
            }
            float interval=ds>332?.105f:ds>85?.056f:atBag?0:.025f;
            if(life-a.last<interval&&talk!=i&&a.initialized&&clip==a.activeClip)continue;
            float sampleStep=a.last<0?dt:Mathf.Max(dt,life-a.last);
            a.last=life;a.initialized=true;
            a.Sample(clip,clip==0?tick:(life/(clip==23?12f:3.63f))%1,sampleStep);
        }
        if(traveler>=0)Travel(p,dt);else if(match.Active)MatchTick(p,dt);
    }
    void FacialMotion(int index,BraxMmaActor who)
    {
        float tw=(life+index*.72f)%(3.32f+index*.061f);
        float blink=Mathf.Clamp01(1-Mathf.Abs(tw-1.12f)/.091f);
        float fist=0;
        if(index==0&&coaching&&talk!=0)
        {
            float ff=(coachTime-lessonStart)*25;
            fist=Mathf.Clamp01((ff-39)/10)*Mathf.Clamp01((112-ff)/10);
        }
        int frame=(int)(phraseAt*25);
        if((talk==index||callout&&index==0)&&line!=null&&frame>=0&&frame<line.jaw.Length)
        {
            float j=line.jaw[frame]*(index==1||index==2?.84f:.64f);
            who.Face(j,line.oo[frame]*.68f,line.wide[frame]*.82f,blink,.17f+.39f*j,.13f+.075f*Mathf.Sin(life*2),fist);
        }
        else who.Face(0,0,0,blink,.09f,.06f,fist);
    }
    void CoachStep(BraxMmaActor a,Vector3 p,float dt)
    {
        var pos=a.node.localPosition;
        a.body.enabled=D(pos,p)<961;
        if(talk==0)
        {
            coaching=false;
            Vector3 delta=p-pos;delta.y=0;
            if(delta.sqrMagnitude>.001f)
                a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,Quaternion.LookRotation(delta*(-1)),300*dt);
            a.Sample(0,(phraseAt+.64f)%a.period,dt);return;
        }
        bool partner=!Reserved(3)&&talk!=3&&station!="bag1"&&traveler<0&&!match.Active;
        // Keep the approach path clear of the arrivals from the training mat.
        bool busy=!partner||state.Active||D(p,pos)<.80f||talk>=0;
        if(!busy)coachTime=(coachTime+dt)%24;
        bool returningCoach=coachTime>=13.25f;
        if(returningCoach)lessonStart=-1;
        var stationPoint=new Vector3(7.07f,a.home.y,9.33f);
        var target=returningCoach?a.home:stationPoint;
        bool walk=!busy&&D(pos,target)>.00005f;
        coaching=false;
        if(walk)
        {
            var desired=Quaternion.LookRotation(pos-target);
            a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,desired,dt*245);
            if(Quaternion.Angle(a.node.localRotation,desired)>34){a.Sample(0,life%a.period,dt);return;}
            var next=Vector3.MoveTowards(pos,target,1.35f*dt);
            if(D(next,p)>.80f)
            {
                a.node.localPosition=next;
                coachStride=(coachStride+Mathf.Sqrt(D(pos,next))/1.761f)%1;
                a.Sample(1,coachStride,dt);return;
            }
        }
        bool atStation=partner&&!returningCoach&&D(pos,stationPoint)<.0001f&&!busy;
        if(atStation&&lessonStart<0)lessonStart=coachTime;
        bool demo=atStation&&coachTime-lessonStart<5.42f;
        float yaw=returningCoach?a.heading:-115.7f;
        if(demo)
        {
            float phase=Mathf.Max(0,coachTime-lessonStart);
            float ff=phase*25f;
            yaw+=55*Mathf.Clamp01((ff-38)/13)*Mathf.Clamp01((112-ff)/16);
            coaching=true;
            a.Sample(5,Mathf.Clamp01(phase/5.36f),dt);
            if(talk<0&&!callout&&phase>=.19f&&phase<.19f+dt&&D(pos,p)<63f)
            {
                // This cue is audible without opening the player's menu.
                Say(5,0);callout=true;
            }
        }
        else a.Sample(0,life%a.period,dt);
        a.node.localRotation=Quaternion.RotateTowards(a.node.localRotation,Quaternion.Euler(0,yaw,0),dt*227);
    }
    float push,sidePhase;
    int sideSign;
    static Vector3 InRing(Vector3 v)
    {
        float x=v.x,z=v.z-15.6f;
        float scale=Mathf.Max(1,Mathf.Max(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))/3.96f,(Mathf.Abs(x)+Mathf.Abs(z))/5.56f));
        return new Vector3(x/scale,.628f,15.6f+z/scale);
    }
    static float FlatDot(Vector3 a,Vector3 b)
    {
        a.y=0;b.y=0;return Vector3.Dot(a.normalized,b.normalized);
    }
    void BeginMatch(int id)
    {
        if(traveler>=0||!Roster||!eligible||!Free()||!match.Start(id,Times[timeMode]))return;
        invited=-1;menu=eligible=false;push=walkPhase=sidePhase=0;sideSign=0;
        Clock(Times[timeMode]);Enter(id);
    }
    bool MatchHit(Vector3 p,Vector3 f,bool kick)
    {
        if(!match.Active)return false;
        if(traveler>=0)return true;
        if(!Cage(p,0,15.6f,4.48f)||p.y>1.56f||p.y<.31f)return true;
        float d=Mathf.Sqrt(D(foe,p));
        int blocks=match.Covers,evades=match.Dodges;
        if(match.Strike(d,FlatDot(f,foe-p),kick))
        {
            push=kick?1.43f:.93f;
            Effect(kick?"body":"glove",kick?.95f:.83f);
            player.trainingHits++;
        }
        else if(match.Covers>blocks||match.Stage==BraxMmaSparring.Phase.Guard){push=.39f;Effect("guard",.65f);}
        else if(match.Dodges>evades||match.Stage==BraxMmaSparring.Phase.Dodge)Effect("dodge",.44f);
        return true;
    }
    void FinishMatch(bool report)
    {
        if(!match.Active&&match.Score+match.Rival==0&&!report)return;
        int id=match.Id,us=match.Score,them=match.Rival;
        bool cancelled=traveler>=0;
        if(report&&Roster&&id>=0&&id<7)GoBack(id);
        match.Stop();menu=false;
        if(!report)return;
        if(cancelled){Tell("ANULOWANO SPARING");return;}
        Sound(1);Clock(Times[timeMode]);
        Tell("SPARING   "+us+" : "+them+"   •   "+(us==them?"REMIS":us>them?"WYGRANA":"PRZEGRANA"));
        int b=PlayerPrefs.GetInt(SaveKey+"vs"+id,0);
        if(us>b)PlayerPrefs.SetInt(SaveKey+"vs"+id,us);
    }
    void MatchTick(Vector3 p,float dt)
    {
        if(!Cage(p,0,15.6f,4.49f)||p.y<.25f||p.y>3f){FinishMatch(true);return;}
        var rival=people[match.Id+3];var lastFoe=foe;var dv=p-foe;dv.y=0;
        float d=dv.magnitude;var direction=d>.002f?dv.normalized:aim;
        bool mobile=match.Stage==BraxMmaSparring.Phase.Wait;
        float spacing=Mathf.Min(1.003f,match.NextIdeal);
        bool walking=mobile&&Mathf.Abs(d-spacing)>.025f;
        bool circling=false;
        if(mobile)
        {
            if(!walking&&match.Progress<.79f)
            {
                if(sideSign==0)sideSign=(((int)Math.Floor(life)+match.Id)%2==0?1:-1);
                var left=new Vector3(-direction.z,0,direction.x);
                Vector3 next=InRing(foe+left*(sideSign*.38f*dt));
                float travel=Mathf.Sqrt(D(next,foe));
                if(travel>dt*.06f)
                {
                    sidePhase=(sidePhase+travel/Stride[match.Id,4])%1;
                    circling=true;foe=next;
                }
            }
            var facing=Quaternion.RotateTowards(rival.node.localRotation,Quaternion.LookRotation(direction*(-1)),dt*365);
            aim=facing*new Vector3(0,0,-1);
            float shift=Mathf.Clamp(d-spacing,-dt*.983f,dt*1.394f);
            if(Vector3.Dot(direction,aim)<.68f)shift=0;
            foe=InRing(foe+direction*shift);
            startAim=aim;
        }
        else
        {
            sideSign=0;
            if(d<.57f)foe=InRing(foe-direction*dt*1.68f);
        }
        if(push>.005f)
        {
            float decay=Mathf.Exp(-dt*9.25f);
            foe=InRing(foe-direction*(push*(1-decay)/9.25f));push*=decay;
        }
        var look=transform.InverseTransformDirection(player.transform.forward);
        var target=p-foe;target.y=0;
        if(match.Stage==BraxMmaSparring.Phase.Punch&&match.Progress<.42f)
        {
            // Krótszy dystans dla sierpowego i podbródkowego. Dłuższy dla obu kopnięć.
            float shift=Mathf.Clamp(target.magnitude-match.Ideal,-.79f*dt,dt*.64f);
            foe=InRing(foe+startAim*shift);target=p-foe;target.y=0;
        }
        float offset=Mathf.Abs(Vector3.Dot(target,new Vector3(-startAim.z,0,startAim.x))-match.Side);
        if(Vector3.Dot(target,startAim)<=0||p.y>1.51f)offset=4;
        match.Tick(dt,target.magnitude,FlatDot(look,foe-p),offset);
        if(!match.Active){FinishMatch(true);return;}
        rival.node.localPosition=foe;rival.node.localRotation=Quaternion.LookRotation(aim*(-1));
        if(match.Stage==BraxMmaSparring.Phase.Wait)
        {
            bool back=d<spacing;
            walkPhase=(walkPhase+(walking?Mathf.Sqrt(D(foe,lastFoe))/Stride[match.Id,back?3:2]:dt/7.6f))%1;
            if(circling)rival.Sample(sideSign>0?20:21,sidePhase);
            else rival.Sample(walking?(back?14:13):1,walkPhase);
        }
        else rival.Sample(match.Move+1,match.MotionPhase);
        if(match.JustHit)Effect(match.Move>=5?"body":"glove",.84f);
        if(match.JustBlocked)Effect("guard",.63f);
        if(match.JustMissed)Effect("dodge",.5f);
        Clock(Mathf.CeilToInt(match.Left));
    }

    GUIStyle clubButton,clubLabel;
    void OnGUI()
    {
        if(!valid||!wasNear||!Roster||!Free()||(!match.Active&&!eligible&&talk<0))return;
        float w=Screen.width,h=Screen.height;
        float unit=Mathf.Min(w/920f,h/500f);
        if(unit<=0)return;
        if(clubButton==null)
        {
            clubButton=new GUIStyle(GUI.skin.button);
            clubLabel=new GUIStyle(GUI.skin.box){wordWrap=true,alignment=TextAnchor.MiddleCenter};
        }
        clubButton.fontSize=Mathf.Max(11,(int)(unit*16));clubLabel.fontSize=Mathf.Max(11,(int)(unit*16));
        float x=w/2-305*unit,y=38*unit,s=unit;
        var keep=GUI.backgroundColor;
        GUI.backgroundColor=new Color(.17f,.18f,.21f,.98f);
        if(match.Active)
        {
            if(traveler>=0)
            {
                if(GUI.Button(new Rect(x,y,610*s,44*s),people[traveler+3].title+"   •   WEJŚCIE DO OKTAGONU   /   ANULUJ",clubButton))FinishMatch(true);
                GUI.backgroundColor=keep;return;
            }
            string info=match.Stage==BraxMmaSparring.Phase.Punch?BraxMmaSparring.Names[match.Move]:match.Message;
            GUI.Box(new Rect(x,y,610*s,44*s),"TY   "+match.Score+"     /     "+ClockText(Mathf.CeilToInt(match.Left))+
                "     /     "+match.Rival+"   "+people[match.Id+3].title.ToUpperInvariant()+"      "+info,clubLabel);
            if(GUI.Button(new Rect(x+180*s,y+48*s,157*s,44*s),match.Blocked?"BLOK":"GARDA",clubButton))match.Cover();
            if(GUI.Button(new Rect(x+342*s,y+48*s,94*s,44*s),"KONIEC",clubButton))FinishMatch(true);
        }
        else if(talk>=0)
        {
            string body=line==null?"Wybierz, co chcesz zrobić.":line.body;
            GUI.Box(new Rect(x,y,610*s,81*s),people[talk].title.ToUpperInvariant()+"   /   "+people[talk].role+"\n"+body,clubLabel);
            var choices=Answers;float bw=610*s/(choices.Length+1);
            for(int j=0;j<choices.Length;j++)
                if(GUI.Button(new Rect(x+j*bw,y+86*s,bw-3*s,48*s),choices[j],clubButton))Choose(j+1);
            if(GUI.Button(new Rect(x+choices.Length*bw,y+86*s,bw,48*s),"Zamknij",clubButton))EndTalk();
        }
        else if(eligible)
        {
            if(invited>=0&&!menu)
            {
                if(GUI.Button(new Rect(x,y,310*s,44*s),"SPARING   /   "+people[invited+3].title.ToUpperInvariant(),clubButton))BeginMatch(invited);
                if(GUI.Button(new Rect(x+316*s,y,294*s,44*s),"ZMIEŃ ZAWODNIKA",clubButton)){invited=-1;menu=true;}
                GUI.backgroundColor=keep;return;
            }
            if(GUI.Button(new Rect(x+156*s,y,298*s,43*s),menu?"ZAMKNIJ":"SPARING   /   WYBIERZ RYWALA",clubButton))menu=!menu;
            if(menu)for(int j=0;j<7;j++)
            {
                var a=people[j+3];
                if(GUI.Button(new Rect(x+(j%4)*153*s,y+(48+52*(j/4))*s,149*s,48*s),a.title+"  ·  "+PlayerPrefs.GetInt(SaveKey+"vs"+j,0),clubButton))BeginMatch(j);
            }
        }
        GUI.backgroundColor=keep;
    }
}
