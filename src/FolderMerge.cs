using Avalonia.Controls.Templates;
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
  var stems=new Dictionary<string,string>(comparer);
  foreach(var file in Directory.EnumerateFileSystemEntries(target)){
   existing.Add(Path.GetFileName(file));
   if(Album.IsJ(file)||Album.IsR(file))stems.TryAdd(Path.GetFileNameWithoutExtension(file),file);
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
    if(stems.TryGetValue(stem,out var occupied)||existing.Contains(file.Name))plan.Errors.Add(path+"\n"+L("目标已存在 ")+(occupied??Path.Combine(target,file.Name)));
    if(!slots.TryAdd(slot,path))plan.Errors.Add(slots[slot]+"\n"+path);
    batch.Snapshot.Add((path,file.Length,file.LastWriteTimeUtc.Ticks));
    plan.Ops.Add(new Record{From=path,To=Path.Combine(target,file.Name),Move=move,Length=file.Length,Ticks=file.LastWriteTimeUtc.Ticks});
   }
  }
  return batch;
 }
 public void Execute(string log,Action<int> report,TransferControl control=null){
  if(Plan.Errors.Count!=0||Plan.Ops.Count==0)throw new IOException(L("没有待处理文件"));
  var first=Plan.Ops[0];
  var fresh=Scan(sources,Path.GetDirectoryName(first.To),first.Move,recursive);
  if(fresh.Plan.Errors.Count!=0||!Snapshot.SequenceEqual(fresh.Snapshot))throw new IOException(L("文件或配对已改变，请重新扫描后再整理。"));
  Plan.Run(log,report,true,control);
 }
}
sealed partial class MainWindow {
 string LastMerge=>Directory.EnumerateFiles(s.Home,"merge-*.xml").Where(p=>File.Exists(p+".done")&&new FileInfo(p+".done").Length>0).OrderDescending().FirstOrDefault();
 async Task RefreshMerge(){
  if(s.Opened)await Open(cfg.J,cfg.R);
 }
 sealed record MergeRow(string PathLabel,string FullPath,int Jpg,int Raw,long Size,string[] Names);
 static string FileSize(long bytes)=>bytes<1024?$"{bytes} B":bytes>=1073741824?$"{bytes/1073741824d:F2} GB":bytes>=1048576?$"{bytes/1048576d:F1} MB":$"{Math.Ceiling(bytes/1024d)} KB";
 void MergeSummary(FolderMerge batch){
  var groups=batch.Snapshot.GroupBy(f=>Path.GetDirectoryName(f.path)).OrderBy(g=>g.Key).ToArray();
  if(groups.Length==0){Note(English?"No files to merge.":"没有可合并的文件。");return;}
  var rows=groups.Select(g=>{
   var names=g.Select(f=>Path.GetFileName(f.path)).ToArray();
   int n=names.Count(Album.IsJ);
   return new MergeRow(Path.GetFileName(g.Key),g.Key,n,names.Length-n,g.Sum(f=>f.size),names);
  }).ToArray();
  var conflicts=batch.Plan.Errors;
  bool blocked=conflicts.Count!=0;
  var count=batch.Snapshot.Count;
  string total=FileSize(rows.Sum(r=>r.Size));
  string verb=batch.Plan.Ops[0].Move?L("移动"):L("复制");
  Note((English?$"{verb} {count} {(count==1?"file":"files")} from {rows.Length} {(rows.Length==1?"folder":"folders")}":$"{verb} {count} 个文件   ·   来自 {rows.Length} 个目录")+$"     JPG  {rows.Sum(r=>r.Jpg)}     RAW  {rows.Sum(r=>r.Raw)}     {total}",Ink);
  Grid Cells(string folder,string jpg,string raw,string size,IBrush color){
   var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("*,76,76,108"),Margin=new Thickness(color==Dim?24:12,5)};
   int col=0;
   foreach(var value in new[]{folder,jpg,raw,size}){
    var cell=Add(grid,Txt(value,13,color));
    if(col>0)cell.HorizontalAlignment=HorizontalAlignment.Right;
    Grid.SetColumn(cell,col++);
   }
   return grid;
  }
  var table=Add(panel,Stack(0));
  Add(table,Cells(English?"Source folder":"来源目录","JPG","RAW",English?"Size":"大小",Dim));
  var list=Add(table,new ListBox{Background=Body,MaxHeight=155,ItemsSource=rows,
   ItemTemplate=new FuncDataTemplate<MergeRow>((r,_)=>{
    if(r==null)return new Border();
    var cell=Cells(string.IsNullOrEmpty(r.PathLabel)?r.FullPath:r.PathLabel,r.Jpg.ToString(),r.Raw.ToString(),FileSize(r.Size),Ink);
    Tip(cell,r.FullPath);return cell;
   })});
  var detail=Note("",Mint);
  var files=Add(panel,new ListBox{MaxHeight=120,Background=Body});
  list.SelectionChanged+=(_,_)=>{
   if(blocked||list.SelectedItem is not MergeRow r)return;
   detail.Text=r.FullPath;files.ItemsSource=r.Names;
  };
  if(blocked){
   detail.Foreground=Tone(-1);
   detail.Text=English?$"{conflicts.Count} {(conflicts.Count==1?"conflict":"conflicts")}. Resolve naming conflicts or change folders before merging.":$"发现 {conflicts.Count} 项冲突，请处理重名文件或更换目录后重试。";
   files.ItemsSource=conflicts;
   files.ItemTemplate=new FuncDataTemplate<string>((line,_)=>{
    var t=Txt(line,12);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;return t;
   });
   list.SelectionChanged+=(_,_)=>{list.SelectedIndex=-1;};
  }else list.SelectedIndex=0;
 }
 void MergeFolders(){
  ChooseMerge(new List<string>());
 }
 void ChooseMerge(List<string> folders){
  string target=null;
  bool move=true,recursive=false;
  void Choose(){
   Modal(English?"Merge folders":"合并文件夹",730);
   Note(English?"Add category folders, including separate RAW folders. JPG, JPEG and RAW files go into one folder. Other files stay in place.":"可多次添加分类目录，RAW 分开放时请一并添加。JPG、JPEG 和 RAW 会平铺到目标目录，其他文件留在原处。");
   var list=Stack(4);
   Add(panel,new ScrollViewer{Content=list,MaxHeight=130,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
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
     if(owner==overlay)ReviewMerge(batch,target,move,Choose);
    }catch(Exception e){error.Text=e.Message;}finally{owner.IsEnabled=true;}
   });
   Button rootTarget=null;
   rootTarget=Btn(English?"Merge into source root":"收回来源顶层",()=>{
    deep.IsChecked=true;
    dest.Text=target=folders.Single();
    error.Text="";Draw();
   });
   rootTarget.Name="MergeToRoot";
   void Draw(){
    rootTarget.IsEnabled=folders.Count==1;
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
   Picker(false,English?"Choose destination":"选择目标目录");Add(row,rootTarget);Draw();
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
   Add(undo,Btn(English?"Recovery history":"恢复记录",History));
  }
  Choose();
 }
 void ReviewMerge(FolderMerge batch,string target,bool move,Action back){
   var plan=batch.Plan;
   Modal(English?"Review merge":"核对合并",760);
   Note((English?"Destination  ":"目标目录  ")+target,Mint);
   MergeSummary(batch);
   if(plan.Errors.Count==0&&plan.Ops.Count>0)Note(English?"Check that matching JPG and RAW names across folders belong together.":"请核对不同目录的同名 JPG 和 RAW 是否属于同一张照片。");
   bool blocked=plan.Errors.Count>0;
   if(!blocked)try{plan.CheckSpace();}catch(Exception e){blocked=true;Note(e.Message,Tone(-1));}
   Add(actions,Btn(English?"Back":"返回",back));
   Accept(move?(English?"Move files":"确认移动"):(English?"Copy files":"确认复制"),()=>{
    Dismiss();_=Run(async()=>{
     Lock(L("正在校验源文件…"));
     try{
      var log=Path.Combine(s.Home,"merge-"+DateTime.UtcNow.Ticks+".xml");
      await Transfer(plan.Ops.Count,(control,progress)=>Task.Run(()=>batch.Execute(log,progress,control)));
      await RefreshMerge();
      Message(English?"Merge complete":"合并完成",(English?$"{plan.Ops.Count} files in ":$"已合并 {plan.Ops.Count} 个文件到 ")+target);
     }finally{Unlock();if(overlay!=null)shell.IsEnabled=false;}
    });
   }).IsEnabled=!blocked&&plan.Ops.Count>0;
 }
}
