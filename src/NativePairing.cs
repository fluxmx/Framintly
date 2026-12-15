using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Linq;

public static class NativePairing {
 [DllImport("photo_pairs",CallingConvention=CallingConvention.Cdecl)]
 static extern int photo_pairs(byte[] data,int len,[Out]int[] result,int count);
 public static Album Scan(string[] files){
  var a=new Album();if(files.Length==0)return a;
  var input=new StringBuilder();
  foreach(string p in files){
   char kind=Album.IsJ(p)?'J':'R';
   if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)kind=Char.ToLowerInvariant(kind);
   input.Append(kind).Append(Path.GetFileNameWithoutExtension(p).ToUpperInvariant()).Append('\0');
  }
  var bytes=new UTF8Encoding(false,true).GetBytes(input.ToString());
  int[] result=new int[files.Length];if(photo_pairs(bytes,bytes.Length,result,files.Length)!=1)throw new IOException(L("文件名异常，已停止配对"));
  for(int i=0;i<result.Length;i++){
   int n=result[i];if(n==-3)a.Problems++;
   if(Album.IsJ(files[i])){
    var x=new Photo{J=files[i],R=n>=0?files[n]:null,Issue=n< -1?"配对冲突":""};
    x.Key=x.Stamp();a.Pics.Add(x);
   }else if(n==-1){
    var x=new Photo{R=files[i]};x.Key=x.Stamp();a.Loose.Add(x);
   }
  }
  return a;
 }
}
