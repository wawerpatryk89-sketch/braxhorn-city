using System;
using Braxhorn.Lido;
class Check
{
 static int n;
 static void Is(bool v){if(!v)throw new Exception("Test "+n);n++;}
 static void Main(){
  var t=new LidoTrial();
  foreach(var stem in new[]{"Przebieralnia_","Prysznic_","Szafka_"})
  for(int i=1;i<=(stem=="Szafka_"?40:8);i++){
   string id=stem+i.ToString("00");
   bool Run(Operation op,Zone z,string user="u")=>t.Try(user,id,t.Read(user,id,0).Version,z,op,0,out _);
   Is(!Run(Operation.Change,Zone.Inside));
   Is(Run(Operation.Take,Zone.Outside));
   Is(!Run(Operation.Change,Zone.Inside));
   Is(Run(Operation.Lock,stem=="Szafka_"?Zone.Outside:Zone.Inside));
   Is(!Run(Operation.Change,Zone.Outside));Is(!Run(Operation.Change,Zone.Inside,"x"));
   var s=t.Read("u",id,0);
   Is(Run(Operation.Change,Zone.Inside)==(stem=="Przebieralnia_"));
   Is(!t.Try("u",id,s.Version,Zone.Inside,Operation.Change,0,out _));
   Is(Run(Operation.Unlock,stem=="Szafka_"?Zone.Outside:Zone.Inside));
   Is(!Run(Operation.Change,Zone.Inside));Is(Run(Operation.Release,Zone.Outside));
  }
  Console.WriteLine(n+" assertions passed");
 }
}
