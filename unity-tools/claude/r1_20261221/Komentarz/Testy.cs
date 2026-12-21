using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using Braxhorn.R1.Zuzel;

class Testy {
 static int count;
 static void Check(bool v,string text){count++;if(!v)throw new Exception("BŁĄD "+text);}
 static double[][] Read(string f){
  var table=new List<double[]>();
  foreach(var row in File.ReadLines(f))table.Add(Array.ConvertAll(row.Split('\t'),double.Parse));return table.ToArray();
 }
 static Dictionary<string,double> lengths=new Dictionary<string,double>();
 static double Duration(string k){Check(lengths.ContainsKey(k),"brak "+k);return lengths[k];}
 static List<int[]> perm=new List<int[]>();
 static void Swap(int[] x,int i){if(i==4){perm.Add((int[])x.Clone());return;}for(int k=i;k<4;k++){int n=x[i];x[i]=x[k];x[k]=n;Swap(x,i+1);x[k]=x[i];x[i]=n;}}
 static void Main(){
  CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
  foreach(var row in File.ReadAllLines("dur.tsv")){var v=row.Split('\t');lengths.Add(v[0],double.Parse(v[1]));}
  var tor=new R1Tor(File.ReadAllBytes("R1ProfilTor.bytes"),2.0);
  var tip=Read("tip.tsv");var feed=Read("feed.tsv");double[,] metres=new double[tip.Length,4];double error=0;
  for(int j=0;j<tip.Length;j++)for(int i=0;i<4;i++){
   double x=tip[j][2*i],y=tip[j][2*i+1],s;
   Check(tor.Probka(i,x,y,2.1,out s),"pozycja "+j);
   error=Math.Max(error,Math.Abs(feed[j][i+1]-s));metres[j,i]=s;
  }
  Console.WriteLine("Tor, 9240 pozycji przedniej opony. Maksymalne odchylenie w metrach "+error.ToString("G4"));Check(error<.0001,"rzut na tor");
  double dummy;
  Check(!tor.Probka(0,32,0,2,out dummy),"teleportacja");
  Check(!tor.Probka(0,double.NaN,0,2,out dummy),"NaN");
  tor.Reset();tor.Probka(1,-41,1,3,out dummy);tor.Probka(1,-41,2.8,3,out dummy);Check(dummy<0,"cofanie");
  Swap(new int[]{0,1,2,3},0);Check(perm.Count==24,"permutacje");
  var m=new double[4];var record=new R1Relacja(tor.Dlugosc,4,Duration);
  foreach(int stride in new[]{1,2,3}) foreach(var idx in perm){
   record.Reset();
   var keys=new List<string>();var calls=new List<string>();double end=-10;
   record.Start(0);
   for(int j=79;j<tip.Length;j+=stride){
    for(int i=0;i<4;i++)m[idx[i]]=metres[j,i];double t=(j-79)/30.0;
    string k=record.Krok(t,m);if(k==null)continue;
    Check(t>=end-.000001,"nałożenie "+k);end=t+Duration(k);
    keys.Add(k);
    if(k.StartsWith("pass")||k.StartsWith("revenge")||k.StartsWith("take")||k.StartsWith("overtake")){
     calls.Add(k.Substring(k.Length-2));Check(m[record.OstatniKask]>m[record.OstatniRywal],"nieprawdziwy atak "+k);
    }
    if(k.StartsWith("victory"))Check(t>=record.Meta(idx[1])&&t<record.Meta(idx[1])+.102,"zły czas wygranej");
   }
   Check(record.WyprzedzeniaLidera==5,"fałszywy lider");
   Check(calls.Count==5,"brakuje zmiany prowadzenia");
   for(int i=0;i<5;i++)Check(calls[i]==""+idx[1-i%2]+idx[i%2],"niewłaściwa para");
   Check(keys.Contains("p3"+idx[2]+idx[3]),"brak 3. miejsca");
   Check(keys.Contains("victory"+idx[1]),"wygrana");
   Check(record.ZawodnikNaMiejscu(1)==idx[1]&&record.ZawodnikNaMiejscu(2)==idx[0]&&record.ZawodnikNaMiejscu(3)==idx[2]&&record.ZawodnikNaMiejscu(4)==idx[3],"wynik");
   Check(Math.Abs(record.Meta(idx[1])-62.217182)<.002 && Math.Abs(record.Meta(idx[0])-62.492278)<.002,"pomiar");
   Check(record.Stan==R1Relacja.Etap.Koniec,"koniec");
  }
  Console.WriteLine("24 przypisania czterech trajektorii × 3 kroki czasu. Za każdym razem pięć zmian lidera i prawidłowy wynik.");
  var r=new R1Relacja(100,1,Duration);
  r.Start(0);r.Krok(0,new[]{99.0,98.0,90,90});
  Check(r.Krok(.05,new[]{101.0,105,90,90})=="victory1","interpolacja");
  r.Krok(.10,new[]{190.0,106,100,101});Check(r.ZawodnikNaMiejscu(1)==1,"zamrożenie mety");
  r.Reset();r.Start(0);r.Krok(0,new[]{99.0,98.0,90,90});
  Check(r.Krok(.05,new[]{101.0,102,90,90})=="level","remis");
  r.Reset();Check(r.Pole(0,0)=="i0"&&r.Pole(.1,1)==null&&r.Pole(8,0)==null,"zapowiedzi");
  Check(r.Przerwij(8,true)=="tape"&&r.Start(9)==null,"taśma");
  r.Reset();r.Start(0);Check(r.Upadek(4,3)=="alarm3","Adu");
  r.KontaktZBanda(4.51,true);r.Przerwij(4.59);
  List<string> stop=new List<string>();
  for(int j=121;j<=600;j++){string k=r.Krok(j/30.0,new[]{120.0,130,140,141});if(k!=null)stop.Add(k);}
  Check(string.Join("/",stop)=="up/stopred/wait" && double.IsInfinity(r.Meta(1)),"przerwany bieg bez wyniku");
  r.Reset();r.Start(0);r.Krok(0,new double[4]);Check(r.Przerwij(.2)=="red" && r.Upadek(.4,2)==null,"czerwone światło");
  Console.WriteLine("Remis, zamiana kolejności w jednej próbce, ponowny start, cofanie, teleportacja, taśma, upadek i czerwone światło przeszły testy.");
  Console.WriteLine("OK   "+count+" sprawdzeń");
 }
}
