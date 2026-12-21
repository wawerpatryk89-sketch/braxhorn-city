using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
namespace UnityEngine { public static class Debug { public static void LogWarning(string text){Console.WriteLine(text);} } }
class TestMerge {
 static int Main(string[] args){
   string path=Path.Combine(args[0],"osiedle.bin");
   if(!BraxR1BlokiDane.Dostepne(path))return args.Length>1?0:3;
   if(args.Length>1)return 4;
   int liczba=0,stadion=0;
   using(var hash=SHA256.Create())
   using(var cs=new CryptoStream(Stream.Null,hash,CryptoStreamMode.Write))
   using(var w=new BinaryWriter(cs))
   using(var d=new BinaryReader(new BufferedStream(new GZipStream(File.OpenRead(path),CompressionMode.Decompress)))){
    if(Encoding.ASCII.GetString(d.ReadBytes(4))!="BYD2")return 5;
    d.ReadBytes(d.ReadInt32());
    foreach(var r in BraxR1BlokiDane.Polacz(BraxR1StadionDane.Rekordy(d,d.ReadInt32(),path),path)){
     int n=r.ReadInt32();var g=r.ReadBytes(n);w.Write(n);w.Write(g);
     if(Encoding.UTF8.GetString(g).StartsWith("stadion"))stadion++;
     n=r.ReadInt32();w.Write(n);w.Write(r.ReadBytes(n));
     int v=r.ReadInt32(),i=r.ReadInt32();w.Write(v);w.Write(i);w.Write(r.ReadBytes(v*56+i*4));liczba++;
    }
    w.Flush();cs.FlushFinalBlock();
    Console.WriteLine("rekordy="+liczba+" stadion="+stadion+" SHA-256="+BitConverter.ToString(hash.Hash).Replace("-","").ToLowerInvariant());
    if(BitConverter.ToString(hash.Hash).Replace("-","").ToLowerInvariant()!="14a91b8076bbccb85331a9ac58ec1638656511e2ae7a79a3750c213a30580093"||liczba!=2554||stadion!=105) return 1;
   }
   return 0;
 }
}
