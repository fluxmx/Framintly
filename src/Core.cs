using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using System.Text.RegularExpressions;

public class Prefs {
 public const int GroupCount=10,FirstCategory=13;
 public const int Unmarked=GroupCount+1,Rejected=GroupCount+2,Picked=GroupCount+3;
 public string UiLanguage="system";
 public int Performance,Precision=1,StripWidth=116,WindowX,WindowY;
 public double WindowWidth,WindowHeight;
 public bool WasMaximized,ToolbarHidden,RailHidden;
 public int[] Palette=Enumerable.Range(0,GroupCount).ToArray();
 static readonly string[] Defaults={"精修","客户交付","作品集","分享","备选","分类 6","分类 7","分类 8","分类 9","分类 10"};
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
 public string[] Keys="A D W S Q Space Z R Oem3 G C F E D1 D2 D3 D4 D5 D6 D7 D8 D9 D0".Split(' ');
 public void Upgrade(){
  // Keep the on-disk mark IDs 1..9. The zero key maps to ID 10, never to an unmarked photo.
  if(Groups.Length==GroupCount-1){
   var name=L(Defaults[^1]);string unique=name;
   for(int suffix=2;Groups.Contains(unique,StringComparer.OrdinalIgnoreCase);suffix++)unique=name+" ("+suffix+")";
   Groups=Groups.Append(unique).ToArray();
  }
  if(Palette?.Length==GroupCount-1)Palette=Palette.Append(GroupCount-1).ToArray();
  if(Palette?.Length!=GroupCount||Palette.Any(i=>i<0||i>=GroupCount))Palette=Enumerable.Range(0,GroupCount).ToArray();
  if(Keys.Length==FirstCategory+GroupCount-1){
   string Available(string preferred)=>new[]{preferred,"P","K","J","B"}.Concat(Enumerable.Range('A',26).Select(i=>((char)i).ToString())).First(k=>!Keys.Contains(k)&&k!="X");
   if(Keys[7]=="X")Keys[7]=Available("R");
   int occupied=Array.IndexOf(Keys,"D0");
   if(occupied>=0)Keys[occupied]=Available(occupied==7?"R":new Prefs().Keys[occupied]);
   Keys=Keys.Append("D0").ToArray();
  }
 }
 public int[] MouseKeys={0,1,5};
 public int Fields=1023;
 public string J="",R="";
 public void Validate(){
  if(Groups.Length!=GroupCount || Groups.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=GroupCount) throw new Exception(L("分类名称不能重复"));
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
public class Record {public string From,To,Hash;public bool Move,Extra;public long Ticks,Length;}
public class Journal {public List<Record> Entries=new List<Record>();}
public partial class Plan {
 public List<Record> Ops=new List<Record>();public List<string> Errors=new List<string>();public long Bytes;
 public static Plan Make(IEnumerable<Photo> chosen,Prefs settings,bool companions=false){
  settings.Validate();var plan=new Plan();
  var picks=chosen.Where(x=>x.Mark!=0).ToArray();
  var extras=(companions?Extras(picks):Enumerable.Empty<string>()).ToLookup(ExtraKey,StringComparer.OrdinalIgnoreCase);
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var x in picks){
   try{
    if(x.Issue!="")throw new IOException(L(x.Issue));
    if(x.Stamp()!=x.Key)throw new IOException(L("文件已变化"));
    var list=new List<Record>();
    var linked=x.Sources().SelectMany(p=>extras[Path.Combine(Path.GetDirectoryName(p),BaseName(p))])
     .Where(p=>!p.EndsWith(".xmp",StringComparison.OrdinalIgnoreCase)||!(Album.IsJ(BaseName(p))||Album.IsR(BaseName(p)))||x.Sources().Any(src=>string.Equals(Path.GetFileName(src),BaseName(p),StringComparison.OrdinalIgnoreCase))).Distinct();
    foreach(string p in x.Sources().Concat(linked)){
     Album.Safe(p);string root=Path.GetDirectoryName(p);Album.Safe(root);
     string d=Path.Combine(root,x.Mark<0?"dustbin":settings.Groups[x.Mark-1]);
     if(Directory.Exists(d))Album.Safe(d);
     string dest=Path.Combine(d,Path.GetFileName(p));
     if(File.Exists(d)||File.Exists(dest)||Directory.Exists(dest))throw new IOException(L("目标已存在 ")+Path.GetFileName(d)+"/"+Path.GetFileName(dest));
     if(!seen.Add(p))throw new IOException(L("目标已存在 ")+p);
     list.Add(new Record{From=p,To=dest,Move=x.Mark<0||settings.Move,Extra=Companion(p),Ticks=Stamp(p),Length=new FileInfo(p).Length});
    }
    plan.Bytes+=list.Where(v=>!v.Move).Sum(v=>new FileInfo(v.From).Length);
    plan.Ops.AddRange(list);
   }catch(Exception e){plan.Errors.Add(x.Name+" · "+e.Message);}
  }
  return plan;
 }
}
