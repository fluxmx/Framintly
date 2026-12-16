sealed class FolderMerge {
 string[] sources;
 bool recursive;
 public readonly Plan Plan=new();
 public readonly List<(string path,long size,long ticks)> Snapshot=new();
 public static string Normalize(string path)=>Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
 public static FolderMerge Scan(IEnumerable<string> folders,string target,bool move,bool recursive=false){
  var batch=new FolderMerge{recursive=recursive};
  var plan=batch.Plan;
  var comparer=StringComparer.OrdinalIgnoreCase;
  target=Normalize(target);
  void Check(string path){
   Album.Safe(path);
   if(comparer.Equals(Path.GetFileName(path),"dustbin"))throw new IOException(L("请勿选择 dustbin"));
  }
  Check(target);
  var existing=new HashSet<string>(comparer);
  var stems=new HashSet<string>(comparer);
  foreach(var file in Directory.EnumerateFileSystemEntries(target)){
   existing.Add(Path.GetFileName(file));
   if(Album.IsJ(file)||Album.IsR(file))stems.Add(Path.GetFileNameWithoutExtension(file));
  }
  var slots=new Dictionary<string,string>(comparer);
  batch.sources=folders.Select(Normalize).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
  var pending=new Stack<string>(batch.sources);
  var visited=new HashSet<string>(OperatingSystem.IsWindows()?comparer:StringComparer.Ordinal);
  while(pending.TryPop(out var dir)){
   if(!visited.Add(dir))continue;
   Check(dir);
   if(recursive){
    foreach(var child in Directory.EnumerateDirectories(dir).OrderDescending(StringComparer.Ordinal)){
     if(comparer.Equals(child,target)||comparer.Equals(Path.GetFileName(child),"dustbin"))continue;
     if((File.GetAttributes(child)&FileAttributes.ReparsePoint)==0)pending.Push(child);
    }
    if(comparer.Equals(dir,target))continue;
   }else if(comparer.Equals(dir,target))throw new IOException(English?"Choose a different destination.":"目标不能与来源相同。");
   foreach(var path in Directory.EnumerateFiles(dir).Where(p=>Album.IsJ(p)||Album.IsR(p)).Order(StringComparer.Ordinal)){
    Album.Safe(path);
    var file=new FileInfo(path);
    string stem=Path.GetFileNameWithoutExtension(path);
    string slot=(Album.IsJ(path)?"J":"R")+stem;
    if(existing.Contains(file.Name)||stems.Contains(stem))plan.Errors.Add(L("目标已存在 ")+file.Name);
    if(!slots.TryAdd(slot,path))plan.Errors.Add(slots[slot]+"  ↔  "+path);
    batch.Snapshot.Add((path,file.Length,file.LastWriteTimeUtc.Ticks));
    plan.Ops.Add(new Record{From=path,To=Path.Combine(target,file.Name),Move=move});
   }
  }
  return batch;
 }
 public void Execute(string log,Action<int> report){
  if(Plan.Errors.Count!=0||Plan.Ops.Count==0)throw new IOException(L("没有待处理文件"));
  var first=Plan.Ops[0];
  var fresh=Scan(sources,Path.GetDirectoryName(first.To),first.Move,recursive);
  if(fresh.Plan.Errors.Count!=0||!Snapshot.SequenceEqual(fresh.Snapshot))throw new IOException(L("文件或配对已改变，请重新扫描后再整理。"));
  Plan.Run(log,report,true);
 }
}
sealed partial class MainWindow {
 string LastMerge=>Directory.EnumerateFiles(s.Home,"merge-*.xml").Where(p=>File.Exists(p+".done")&&new FileInfo(p+".done").Length>0).OrderDescending().FirstOrDefault();
 async Task RefreshMerge(){
  if(s.Opened)await Open(cfg.J,cfg.R);
 }
 void MergeFolders(){
  var folders=new List<string>();
  string target=null;
  bool move=true,recursive=false;
  void Choose(){
   Modal(English?"Merge folders":"合并文件夹",730);
   Note(English?"Add category folders, including separate RAW folders. JPG, JPEG and RAW files go into one folder. Other files stay in place.":"可多次添加分类目录，RAW 分开放时请一并添加。JPG、JPEG 和 RAW 会平铺到目标目录，其他文件留在原处。");
   var list=Add(panel,Stack(4));
   var row=Add(panel,Row(8));
   var dest=Note(target??(English?"No destination selected":"尚未选择目标目录"),Mint);
   var deep=Add(panel,new CheckBox{Content=English?"Include subfolders":"包含子目录",IsChecked=recursive});
   Note(English?"Recursive scans skip dustbin, folder links and the destination. Choose the source itself as destination to bring files up to its top level.":"递归扫描会跳过 dustbin、目录链接和目标子目录。目标选来源本身时，只把下层文件合并到顶层。");
   var mode=Add(panel,new CheckBox{Content=English?"Move files (uncheck to copy)":"移动文件（取消勾选改为复制）",IsChecked=move});
   var error=Note("",Tone(-1));
   var next=Accept(English?"Preview":"预览合并",async ()=>{
    move=mode.IsChecked==true;recursive=deep.IsChecked==true;
    var owner=overlay;owner.IsEnabled=false;
    try{
     var batch=await Task.Run(()=>FolderMerge.Scan(folders,target,move,recursive));
     if(owner==overlay)Preview(batch);
    }catch(Exception e){error.Text=e.Message;}finally{owner.IsEnabled=true;}
   });
   void Draw(){
    next.IsEnabled=target!=null&&folders.Count>0;
    list.Children.Clear();
    foreach(var path in folders){
     var line=Add(list,new DockPanel());
     Docked(line,Btn("✕",()=>{folders.Remove(path);Draw();}),Dock.Right);
     Add(line,Txt(path,13)).TextWrapping=TextWrapping.Wrap;
    }
   }
   void Picker(bool source,string label){
    Add(row,Btn(label,async ()=>{
     try{
      var selection=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{Title=label,AllowMultiple=source});
      foreach(var folder in selection){
       string path=FolderMerge.Normalize(folder.TryGetLocalPath());
       if(source){if(!folders.Contains(path))folders.Add(path);}
       else dest.Text=target=path;
      }
      error.Text="";Draw();
     }catch(Exception e){error.Text=e.Message;}
    }));
   }
   Picker(true,English?"+ Add folders":"＋ 添加来源文件夹");
   Picker(false,English?"Choose destination":"选择目标目录");Draw();
   var undo=Add(panel,Row(10));
   var last=LastMerge;
   Add(undo,Btn(English?"Undo last merge":"撤销上次合并",()=>{
    var entries=Store.Read<Journal>(last).Entries;
    Modal(English?"Undo merge":"撤销合并");
    Note(Path.GetDirectoryName(entries.First().To),Mint);
    Note(L("移动项会返回原位置。复制项会先核对原件和副本，再移除本次生成的副本。遇到文件变化会停止。"));
    Add(panel,new ListBox{ItemsSource=entries.Select(x=>x.From).ToArray(),MaxHeight=180});
    Accept(L("确认恢复"),()=>{Dismiss();_=Run(async()=>{
     Lock(L("正在核对并恢复…"));
     try{await Task.Run(()=>Plan.Restore(last,true));await RefreshMerge();Say(English?"Merge undone":"已撤销合并");}finally{Unlock();}
    });});
   })).IsEnabled=last!=null;
   Add(undo,Btn(L("恢复最近一次整理"),Restore)).IsEnabled=s.Last!=null;
  }
  void Preview(FolderMerge batch){
   var plan=batch.Plan;
   Modal(English?"Review merge":"核对合并",760);
   Note((English?"Destination  ":"目标目录  ")+target,Mint);
   if(plan.Ops.Count==0)Note(English?"No files to merge.":"没有可合并的文件。");
   foreach(var group in plan.Ops.GroupBy(o=>Path.GetDirectoryName(o.From))){
    var path=group.Key;
    var files=group.ToArray();
    int jpg=files.Count(o=>Album.IsJ(o.From));
    Note($"JPG  {jpg}      RAW  {files.Length-jpg}      {path}",Ink);
   }
   Note((move?L("移动"):L("复制"))+"  "+plan.Ops.Count+(English?" files into one folder. Check matching names across folders.":" 个文件，直接放入目标目录。请确认不同目录下同名 JPG 和 RAW 是否配对。"));
   bool blocked=plan.Errors.Count>0;
   if(blocked)Note(English?"Name conflict. Change folders or resolve these names before merging.":"存在同名或配对冲突，请更换目录或处理以下冲突后重试。",Tone(-1));
   Add(panel,new ListBox{MaxHeight=200,ItemsSource=blocked?plan.Errors.ToArray():plan.Ops.Select(o=>o.From).ToArray()});
   Add(actions,Btn(English?"Back":"返回",Choose));
   Accept(move?(English?"Move files":"确认移动"):(English?"Copy files":"确认复制"),()=>{
    Dismiss();_=Run(async()=>{
     Lock(L("正在校验源文件…"));
     try{
      var log=Path.Combine(s.Home,"merge-"+DateTime.UtcNow.Ticks+".xml");
      await Task.Run(()=>batch.Execute(log,n=>{if(n%10==1)Dispatcher.UIThread.Post(()=>Say($"{n} / {plan.Ops.Count}"));}));
      await RefreshMerge();
      Message(English?"Merge complete":"合并完成",(English?$"{plan.Ops.Count} files in ":$"已合并 {plan.Ops.Count} 个文件到 ")+target);
     }finally{Unlock();if(overlay!=null)shell.IsEnabled=false;}
    });
   }).IsEnabled=!blocked&&plan.Ops.Count>0;
  }
  Choose();
 }
}
