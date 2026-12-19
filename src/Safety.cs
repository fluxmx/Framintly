using System.Security.Cryptography;

public sealed class TransferControl:IDisposable {
 readonly ManualResetEventSlim active=new(true);
 readonly CancellationTokenSource cancel=new();
 public void Pause(bool value){if(value)active.Reset();else active.Set();}
 public void Cancel()=>cancel.Cancel();
 public void Check(){active.Wait(cancel.Token);cancel.Token.ThrowIfCancellationRequested();}
 public void Dispose(){active.Dispose();cancel.Dispose();}
}

public partial class Plan {
 static bool Companion(string path)=>Path.GetExtension(path).ToLowerInvariant() is ".xmp" or ".mov" or ".mp4" or ".wav" or ".thm";
 static string BaseName(string p)=>Path.GetFileNameWithoutExtension(p);
 static IEnumerable<string> Extras(IEnumerable<Photo> photos){
  foreach(var root in photos.SelectMany(x=>x.Sources()).Select(Path.GetDirectoryName).Distinct())
   foreach(var path in Directory.EnumerateFiles(root).Where(Companion))yield return path;
 }
 static string ExtraKey(string path){
  string name=BaseName(path);
  if(Path.GetExtension(path).Equals(".xmp",StringComparison.OrdinalIgnoreCase)&&(Album.IsJ(name)||Album.IsR(name)))name=BaseName(name);
  return Path.Combine(Path.GetDirectoryName(path),name);
 }
 static long Stamp(string p)=>File.GetLastWriteTimeUtc(p).Ticks;
 static void CheckSource(Record op){
  Album.Safe(Path.GetDirectoryName(op.From));Album.Safe(op.From);
  if(op.Ticks!=0&&(op.Ticks!=Stamp(op.From)||op.Length!=new FileInfo(op.From).Length))throw new IOException(L("文件已变化")+" "+op.From);
 }
 public static string Hash(string p,TransferControl control=null){
  using var f=File.OpenRead(p);
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  var buffer=System.Buffers.ArrayPool<byte>.Shared.Rent(131072);
  try{
   int read;
   while((read=f.Read(buffer))>0){control?.Check();hash.AppendData(buffer,0,read);}
   return BitConverter.ToString(hash.GetHashAndReset());
  }finally{System.Buffers.ArrayPool<byte>.Shared.Return(buffer);}
 }
 static DriveInfo Volume(string path,DriveInfo[] drives){
  if(OperatingSystem.IsWindows())return new DriveInfo(Path.GetPathRoot(path));
  return drives.FirstOrDefault(d=>path.StartsWith(d.Name.TrimEnd('/')+"/",StringComparison.Ordinal));
 }
 static bool Cross(string a,string b,DriveInfo[] drives)=>!string.Equals(Volume(a,drives)?.Name,Volume(b,drives)?.Name,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal);
 public void CheckSpace(){
  var drives=DriveInfo.GetDrives().OrderByDescending(d=>d.Name.Length).ToArray();
  var need=new Dictionary<string,long>();
  foreach(var op in Ops){
   var drive=Volume(op.To,drives);
   if(drive==null||!drive.IsReady)throw new IOException(L("文件缺失 ")+op.To);
   if(!op.Move||Cross(op.From,op.To,drives))need[drive.Name]=checked(need.GetValueOrDefault(drive.Name)+new FileInfo(op.From).Length);
  }
  foreach(var pair in need)if(new DriveInfo(pair.Key).AvailableFreeSpace<pair.Value)throw new IOException(L("空间不足 ")+pair.Key);
 }
 static void TransferFile(string src,string dst,bool move,string hash,TransferControl control,DriveInfo[] drives){
  Album.Safe(Path.GetDirectoryName(src));Album.Safe(src);Album.Safe(Path.GetDirectoryName(dst));
  if(File.Exists(dst)||Directory.Exists(dst))throw new IOException(L("目标已存在 ")+dst);
  if(move&&!Cross(src,dst,drives)){File.Move(src,dst);return;}
  // Publish only a completely written, verified file. Never overwrite a late arrival.
  string temp=Path.Combine(Path.GetDirectoryName(dst),".framintly-"+Guid.NewGuid().ToString("N")+".part");
  bool created=false;
  try{
   using(var input=File.OpenRead(src))
   using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    created=true;
    var buffer=System.Buffers.ArrayPool<byte>.Shared.Rent(262144);
    try{
     int read;
     while((read=input.Read(buffer))>0){control?.Check();output.Write(buffer,0,read);}
     output.Flush(true);
    }finally{System.Buffers.ArrayPool<byte>.Shared.Return(buffer);}
   }
   File.SetLastWriteTimeUtc(temp,File.GetLastWriteTimeUtc(src));
   if(Hash(temp,control)!=hash)throw new IOException(L("校验失败 ")+dst);
   if(move&&Hash(src,control)!=hash)throw new IOException(L("文件已变化")+" "+src);
   control?.Check();
   File.Move(temp,dst);created=false;
   if(move)File.Delete(src);
  }finally{if(created&&File.Exists(temp))File.Delete(temp);}
 }
 public static bool Interrupted(string log)=>File.Exists(log+".pending");
 public void Run(string log,Action<int> report,bool merge=false,TransferControl control=null){
  control?.Check();CheckSpace();
  if(File.Exists(log)||File.Exists(log+".done")||Interrupted(log))throw new IOException(L("操作记录已存在"));
  var drives=DriveInfo.GetDrives().OrderByDescending(d=>d.Name.Length).ToArray();
  var journal=new Journal();
  foreach(var op in Ops){
   control?.Check();CheckSource(op);
   string d=Path.GetDirectoryName(op.To);
   if(merge)Album.Safe(d);else{Album.Safe(Path.GetDirectoryName(d));Directory.CreateDirectory(d);Album.Safe(d);}
   if(File.Exists(op.To)||Directory.Exists(op.To))throw new IOException(L("目标已存在 ")+op.To);
   op.Hash=Hash(op.From,control);CheckSource(op);journal.Entries.Add(op);
  }
  using(var marker=new FileStream(log+".pending",FileMode.CreateNew)){marker.WriteByte(1);marker.Flush(true);}
  Store.Save(log,journal);
  int n=0;
  try{
   using(var committed=new FileStream(log+".done",FileMode.CreateNew,FileAccess.Write,FileShare.None))
   foreach(var op in Ops){
    control?.Check();CheckSource(op);
    TransferFile(op.From,op.To,op.Move,op.Hash,control,drives);
    committed.WriteByte(1);committed.Flush(true);
    if(op.Move&&Hash(op.To,control)!=op.Hash)throw new IOException(L("校验失败 ")+op.To);
    report(++n);control?.Check();
   }
   File.Delete(log+".pending");
  }catch{
   Restore(log,merge);throw;
  }
 }
 public static void Restore(string log,bool merge=false){
  var j=Store.Read<Journal>(log);
  long count=File.Exists(log+".done")?new FileInfo(log+".done").Length:0;
  if(count>j.Entries.Count)throw new IOException(L("记录目录异常"));
  // A crash can occur between a rename and the durable commit byte.
  if(Interrupted(log)&&count<j.Entries.Count){
   var next=j.Entries[(int)count];
   Album.Safe(Path.GetDirectoryName(next.From));Album.Safe(Path.GetDirectoryName(next.To));
   if(!File.Exists(next.From)&&next.Move&&File.Exists(next.To))count++;
   else if(!File.Exists(next.From)||File.Exists(next.To))throw new IOException((English?"Check this interrupted transfer manually: ":"中断文件状态不明确，请手动核对 ")+next.To);
  }
  var undo=j.Entries.Take((int)count).Reverse().ToArray();
  bool Validate(Record op){
   string src=Path.GetFullPath(op.From),dst=Path.GetFullPath(op.To);
   if((!merge&&Path.GetDirectoryName(Path.GetDirectoryName(dst))!=Path.GetDirectoryName(src))||src==dst||Path.GetFileName(src)!=Path.GetFileName(dst)||(!Album.IsR(src)&&!Album.IsJ(src)&&!(op.Extra&&Companion(src))))throw new IOException(L("记录目录异常"));
   Album.Safe(Path.GetDirectoryName(src));Album.Safe(Path.GetDirectoryName(dst));
   if(!File.Exists(dst)){
    if(!File.Exists(src)||Directory.Exists(dst))throw new IOException(L("文件缺失 ")+src);
    Album.Safe(src);if(Hash(src)!=op.Hash)throw new IOException(L("文件已变化")+" "+src);
    return false;
   }
   Album.Safe(dst);
   if(Hash(dst)!=op.Hash)throw new IOException(L("目标已变化，停止恢复 ")+dst);
   if(op.Move){
    if(File.Exists(src)||Directory.Exists(src))throw new IOException(L("目标已存在 ")+src);
   }else{
    Album.Safe(src);if(Hash(src)!=op.Hash)throw new IOException(L("原件已变化，保留副本 ")+dst);
   }
   return true;
  }
  var drives=DriveInfo.GetDrives().OrderByDescending(d=>d.Name.Length).ToArray();
  var ready=undo.Where(Validate).ToArray();
  if(!Interrupted(log))using(File.Create(log+".pending")){}
  foreach(var op in ready){
   if(!Validate(op))continue;
   if(op.Move)TransferFile(op.To,op.From,true,op.Hash,null,drives);
   else File.Delete(op.To);
  }
  File.Move(log,log+".restored");File.Delete(log+".pending");
 }
}
