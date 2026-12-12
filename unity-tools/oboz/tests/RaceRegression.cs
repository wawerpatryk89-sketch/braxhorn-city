using System;
// Compile with Assets/Oboz/BraxObozTorBiegu.cs in a .NET console application, outside Unity.
static class RaceRegression {
 static void Check(bool b){if(!b)throw new Exception("race");}
 static void Main(){
 foreach(bool sprint in new[]{true,false}){
  var tor=sprint? new BraxObozTorBiegu(true,68,100,-24,1.5,128):new BraxObozTorBiegu(false,81.2,94.2,-22,1.2,128);
  Console.WriteLine($"distance {tor.Dystans:F4}");
  for(int j=0;j<4;j++){
   var last=tor.Pozycja(j,0);
   Console.WriteLine($"pas {j+1}: {tor.Wyrownanie(j):F4} {last.X:F2} {last.Z:F2}");
   double length=0;
   for(int k=1;k<=24000;k++){
    var u=tor.Pozycja(j,tor.Dystans*k/24000);
    double dx=u.X-last.X,dz=u.Z-last.Z;
    length+=Math.Sqrt(dx*dx+dz*dz);
    if(!sprint){
     double a=81.2+(j+.5)*1.2,b=a+13;
     Check(Math.Abs(Math.Sqrt(u.X*u.X/(a*a)+(u.Z+22)*(u.Z+22)/(b*b))-1)<.00032);
    }else Check(Math.Abs(u.X-(65+.75+1.5*j))<.0001);
    last=u;
   }
   Check(Math.Abs(length-tor.Dystans)<.002);
  }
  foreach(int fps in new[]{15,24,30,45,60,90,120}){
   foreach(int mode in new[]{0,1,2,3}){
    var race=new BraxObozProbaBiegowa(tor,3);
    int n=0;
    while(!race.Koniec&&!race.Limit){
     double gaz=mode==3?0:mode==1?1:race.Czas<.2-1e-6?0:sprint||mode==2||tor.Dystans-race.Gracz.Metry<88?1:.82;
     if(!sprint&&mode==0&&race.Gracz.Metry<22&&race.Czas>=.2)gaz=1;
     race.Aktualizuj(1.0/fps,gaz);
     n++;
    }
    Check(race.Falstart==(mode==1)&&race.Limit==(mode==3));
    if(mode==0)Check(race.Gracz.Meta>0 && race.Gracz.Meta<race.Rywal.Meta);
    if(sprint&&mode==1)Check(race.Gracz.Meta>race.Rywal.Meta);
    if(!sprint&&mode==2)Check(race.Gracz.Meta>race.Rywal.Meta);
    Console.WriteLine($"ok fps={fps} mode={mode} T={race.Gracz.Meta:F3} opponent={race.Rywal.Meta:F3}");
   }
  }
 }
 }
}
