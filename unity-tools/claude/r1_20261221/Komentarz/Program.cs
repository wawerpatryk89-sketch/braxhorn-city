using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using Braxhorn.R1.Zuzel;
class Program {
 public const double L=341.7168643471826;
 public static Dictionary<string,double> dur=new Dictionary<string,double>();
 static StreamWriter log;static double next;
 public static void Put(int frame,string key){
   if(key==null)return;
   double t=frame/30.0;
   Console.WriteLine("{0,5} {1,6:F2} {2,6:F2} {3,-14} {4,4:F2} {5}",frame,t,t-649/30.0,key,dur[key],t+1e-6<next?"OVER":"");
   log.WriteLine(frame+"\t"+key);next=t+dur[key];
 }
 static void Main(){
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  foreach(var r in File.ReadAllLines("dur.tsv")) {var x=r.Split('\t');dur[x[0]]=double.Parse(x[1]);}
  var b=new R1Relacja(L,4,id=>dur[id]);double[] a=new double[4];
  log=new StreamWriter("race.tsv");
  int[] t0={2,154,286,415};
  for(int j=0;j<4;j++)Put(t0[j],b.Pole(t0[j]/30.0,j));
  Put(570,b.Gotowi(19,false));Put(621,b.Gotowi(621/30.0,true));
  foreach(var row in File.ReadAllLines("feed.tsv")){
    var u=row.Split('\t');int f=(int)double.Parse(u[0]);if(f<649)continue;
    for(int i=0;i<4;i++)a[i]=double.Parse(u[i+1]);
    if(f==649)Put(f,b.Start(f/30.0));
    Put(f,b.Krok(f/30.0,a));
  }
  log.Close();Console.WriteLine("Passes "+b.WyprzedzeniaLidera);
  for(int i=0;i<4;i++) Console.WriteLine(i+" "+(b.Meta(i)-649/30.0));
  log=new StreamWriter("event.tsv");b.Reset();b.Start(0);next=0;
  Put(5,"ahead01");
  for(int f=0;f<285;f++){
    double t=f/30.0;
    if(f==104)Put(f,b.Upadek(t,3));if(f==121)b.KontaktZBanda(t,true);if(f==123)Put(f,b.Przerwij(t));
    Put(f,b.Reakcja(t));
  }
  Put(295,"skid");Put(411,"slide"); log.Close();
 }
}
