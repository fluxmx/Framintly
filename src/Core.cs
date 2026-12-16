using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using System.Text.RegularExpressions;

public class Prefs {
 public string UiLanguage="system";
 static readonly string[] Defaults={"精修","客户交付","作品集","分享","备选","分类 6","分类 7","分类 8","分类 9"};
 public string[] Groups=Defaults.Select(L).ToArray();
 public static string[] LocalizeGroups(string[] names,bool english){
  var result=names.ToArray();
  // Older settings only store folder names. Match exact defaults at their own shortcut.
  for(int i=0;i<Math.Min(result.Length,Defaults.Length);i++){
   var key=Defaults[i];
   if(names[i]!=key && names[i]!=Translate(key,true))continue;
   var target=Translate(key,english);
   // A custom folder at another index always takes precedence.
   if(!result.Contains(target,StringComparer.OrdinalIgnoreCase))result[i]=target;
  }
  return result;
 }
 public bool Move=true,MoveV6,Auto=true,WheelFlip,AutoV3;
 public string[] Keys="A D W S Q Space Z X Oem3 G C F E D1 D2 D3 D4 D5 D6 D7 D8 D9".Split(' ');
 public int[] MouseKeys={0,1,5};
 public int Fields=1023;
 public string J="",R="";
 public void Validate(){
  if(Groups.Length!=9 || Groups.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=9) throw new Exception(L("分类名称不能重复"));
  foreach(string s in Groups) if(String.IsNullOrWhiteSpace(s)||s.Length>60||s!=s.Trim()||s.EndsWith(".")||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0||Regex.IsMatch(s,@"^(dustbin|con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)",RegexOptions.IgnoreCase)) throw new Exception(L("不可用的文件夹名称：")+s);
 }
}
public class Pick {public string Key;public int Mark;}
public class ProgressData {public string Current; public List<Pick> Picks=new List<Pick>();}
public class Photo {

 public string J,R,Issue="",Key;
 public int Mark;
 public string Name{get{return Path.GetFileName(J??R);}}
 public IEnumerable<string> Sources(){if(J!=null)yield return J;if(R!=null)yield return R;}
 public string Stamp(){return String.Join("|",Sources().Select(p=>p+"|"+new FileInfo(p).Length+"|"+File.GetLastWriteTimeUtc(p).Ticks));}
}
public class Album {
 public static readonly string[] Formats="arw sr2 srf crw cr2 cr3 nef nrw raf orf ori rw2 raw pef ptx dng rwl 3fr fff iiq mos erf mrw x3f srw kdc dcr mef".Split(' ');
 public List<Photo> Pics=new List<Photo>(),Loose=new List<Photo>();
 public int Problems;
 public static bool IsJ(string p){string ext=Path.GetExtension(p).ToLowerInvariant();return ext==".jpeg"||ext==".jpg";}
 public static bool IsR(string p){return Formats.Contains(Path.GetExtension(p).TrimStart('.').ToLowerInvariant());}
 public static void Safe(string p){if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException(L("跳过链接：")+p);}
 public static Album Scan(string j,string r){
  foreach(string d in new[]{j,r}){Safe(d);if(String.Equals(new DirectoryInfo(d).Name,"dustbin",StringComparison.OrdinalIgnoreCase))throw new Exception(L("请勿选择 dustbin"));}
  var files=Directory.GetFiles(j).Where(IsJ).Concat(Directory.GetFiles(r).Where(IsR)).OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).ToArray();
  return NativePairing.Scan(files);
 }
}
public class Store {
 public static string Id(string text){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");}
 public static T Read<T>(string p) where T:new(){if(!File.Exists(p))return new T();using(var f=File.OpenRead(p))return (T)new XmlSerializer(typeof(T)).Deserialize(f);}
 public static void Save<T>(string p,T value){
  Directory.CreateDirectory(Path.GetDirectoryName(p));var t=p+"."+Guid.NewGuid()+".tmp";
  using(var f=new FileStream(t,FileMode.CreateNew)){new XmlSerializer(typeof(T)).Serialize(f,value);f.Flush(true);}
  if(File.Exists(p))File.Replace(t,p,null);else File.Move(t,p);
 }
}
public class Record {public string From,To,Hash;public bool Move;}
public class Journal {public List<Record> Entries=new List<Record>();}
public class Plan {
 public List<Record> Ops=new List<Record>();public List<string> Errors=new List<string>();public long Bytes;
 public static Plan Make(IEnumerable<Photo> chosen,Prefs settings){
  settings.Validate();var plan=new Plan();
  foreach(var x in chosen.Where(x=>x.Mark!=0)){
   try{
    if(x.Issue!="")throw new IOException(L(x.Issue));
    if(x.Stamp()!=x.Key)throw new IOException(L("文件已变化"));
    var list=new List<Record>();
    foreach(string p in x.Sources()){
     Album.Safe(p);string root=Path.GetDirectoryName(p);Album.Safe(root);
     string d=Path.Combine(root,x.Mark<0?"dustbin":settings.Groups[x.Mark-1]);
     if(Directory.Exists(d))Album.Safe(d);
     string dest=Path.Combine(d,Path.GetFileName(p));
     if(File.Exists(d)||File.Exists(dest)||Directory.Exists(dest))throw new IOException(L("目标已存在 ")+Path.GetFileName(d)+"/"+Path.GetFileName(dest));
     list.Add(new Record{From=p,To=dest,Move=x.Mark<0||settings.Move});
    }
    plan.Bytes+=list.Where(v=>!v.Move).Sum(v=>new FileInfo(v.From).Length);
    plan.Ops.AddRange(list);
   }catch(Exception e){plan.Errors.Add(x.Name+" · "+e.Message);}
  }
  return plan;
 }
 public static string Hash(string p){using(var f=File.OpenRead(p))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f));}
 public void Run(string log,Action<int> report,bool merge=false){
  foreach(var g in Ops.Where(o=>!o.Move).GroupBy(o=>Path.GetPathRoot(o.To))){
   if(g.Key?.Length==3&&new DriveInfo(g.Key).AvailableFreeSpace<g.Sum(o=>new FileInfo(o.From).Length))throw new IOException(L("空间不足 ")+g.Key);
  }
  if(File.Exists(log))throw new IOException(L("操作记录已存在"));
  var journal=new Journal();
  foreach(var op in Ops){
   var d=Path.GetDirectoryName(op.To);Directory.CreateDirectory(d);Album.Safe(d);Album.Safe(op.From);
   op.Hash=Hash(op.From);
   journal.Entries.Add(op);
  }
  Store.Save(log,journal);
  int n=0;
  try{
   using(var committed=new FileStream(log+".done",FileMode.CreateNew,FileAccess.Write,FileShare.None))
   foreach(var op in Ops){
    Album.Safe(Path.GetDirectoryName(op.To));Album.Safe(op.From);
    if(op.Move)File.Move(op.From,op.To);else File.Copy(op.From,op.To,false);
    n++;committed.WriteByte(1);committed.Flush(true);report(n);
    if(Hash(op.To)!=op.Hash)throw new IOException(L("校验失败 ")+op.To);
   }
  }catch{
   journal.Entries=Ops.Take(n).ToList();Store.Save(log,journal);
   Restore(log,merge);throw;
  }
 }
 public static void Restore(string log,bool merge=false){
  var j=Store.Read<Journal>(log);
  long count=File.Exists(log+".done")?new FileInfo(log+".done").Length:0;
  foreach(var op in j.Entries.Take((int)Math.Min(count,j.Entries.Count)).Reverse()){
   string src=Path.GetFullPath(op.From),dst=Path.GetFullPath(op.To);
   if((!merge&&Path.GetDirectoryName(Path.GetDirectoryName(dst))!=Path.GetDirectoryName(src))||src==dst||Path.GetFileName(src)!=Path.GetFileName(dst)||(!Album.IsR(src)&&!Album.IsJ(src)))throw new IOException(L("记录目录异常"));
   if(!File.Exists(op.To)){if(!File.Exists(op.From))throw new IOException(L("文件缺失 ")+op.From);continue;}
   Album.Safe(Path.GetDirectoryName(op.To));Album.Safe(op.To);Album.Safe(Path.GetDirectoryName(op.From));
   if(Hash(op.To)!=op.Hash)throw new IOException(L("目标已变化，停止恢复 ")+op.To);
   if(op.Move)File.Move(op.To,op.From);
   else{
    Album.Safe(op.From);
    if(Hash(op.From)!=op.Hash)throw new IOException(L("原件已变化，保留副本 ")+op.To);
    File.Delete(op.To);
   }
  }
  File.Move(log,log+".restored");
 }
}
