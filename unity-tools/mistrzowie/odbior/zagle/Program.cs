using Braxhorn.Marina;
using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
if(args.Length!=1 || Directory.GetFiles(args[0],"*__sail.txt").Length!=4)throw new Exception("Wymagane cztery siatki żagli");
foreach(string f in Directory.GetFiles(args[0],"*__sail.txt")){
 int anchors=0,n=0;
 float err=0,peak=0,gust=0;
 foreach(var line in File.ReadLines(f)){
  var v=Array.ConvertAll(line.Split(' '),float.Parse);
  float w=ProfilZagla.Strzalka(f.Contains("KATAMARAN"),f.Contains("jib"),v[1],v[2]);
  err=Math.Max(err,Math.Abs(w-v[0]));
  float left=-v[0]+ProfilZagla.Ruch(w,ProfilZagla.Cisnienie(-8,0),0,1);
  float right=-v[0]+ProfilZagla.Ruch(w,ProfilZagla.Cisnienie(8,0),0,1);
  float low=ProfilZagla.Ruch(w,ProfilZagla.Cisnienie(1,0),0,1);
  if(Math.Abs(v[0])<.00001f){
   if(Math.Abs(right-left)>.0002) throw new Exception("Mocowanie "+line);
   anchors++;
  }else if(left>=0 || right<=0 || right<=low-v[0]) throw new Exception("Kierunek");
  peak=Math.Max(peak,right);
  gust=Math.Max(gust,ProfilZagla.Ruch(w,.6f,1,1)-ProfilZagla.Ruch(w,.6f,-1,1));
  n++;
 }
 if(n!=435 || anchors<80 || err>.00015f || peak<.4 || gust<.075)throw new Exception($"{f} {n} {anchors} {err} {peak} {gust}");
 Console.WriteLine($"{f} vertices {n} fixed {anchors} max error {err:F7} m, peak {peak:F3} m, gust span {gust:F3} m");
}
