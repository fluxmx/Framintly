sealed partial class MainWindow {
 async Task Transfer(int count,Func<TransferControl,Action<int>,Task> work){
  using var control=new TransferControl();
  var card=Stack(14);var title=Add(card,Txt(L("正在校验源文件…"),15));
  var bar=Add(card,new ProgressBar{Maximum=count,Height=5,IsIndeterminate=true,Foreground=Mint});
  var row=Add(card,Row(10));row.HorizontalAlignment=HorizontalAlignment.Right;
  bool paused=false,stopping=false;
  Button pause=null,cancel=null;
  pause=Add(row,Btn(English?"Pause":"暂停",()=>{
   paused=!paused;control.Pause(paused);
   pause.Content=paused?(English?"Resume":"继续"):(English?"Pause":"暂停");
   bar.IsIndeterminate=!paused&&bar.Value==0;
  }));
  cancel=Add(row,Btn(English?"Cancel and undo":"取消并回退",()=>{
   stopping=true;pause.IsEnabled=cancel.IsEnabled=false;control.Cancel();
   title.Text=English?"Checking and undoing completed files…":"正在核对并回退已处理文件…";
  }));
  var box=Box(card,Surface,22,20,10);
  box.Width=420;box.HorizontalAlignment=HorizontalAlignment.Center;box.VerticalAlignment=VerticalAlignment.Center;
  var layer=Add(root,Box(box,new SolidColorBrush(Color.Parse("#AE070A0D"))));
  try{
   await work(control,n=>Dispatcher.UIThread.Post(()=>{
    if(stopping)return;
    bar.IsIndeterminate=false;bar.Value=n;
    title.Text=(English?"Files   ":"已处理文件   ")+n+" / "+count;
    if(n==count)pause.IsEnabled=cancel.IsEnabled=false;
   }));
  }finally{root.Children.Remove(layer);}
 }
 IEnumerable<(string Log,bool Merge)> HistoryFiles(){
  if(s.Opened)foreach(var path in Directory.EnumerateFiles(s.Folder,"batch-*.xml"))yield return(path,false);
  foreach(var path in Directory.EnumerateFiles(s.Home,"merge-*.xml"))yield return(path,true);
 }
 void History(){
  Modal(English?"Recovery history":"恢复记录",740);
  Note(English?"Organizing batches for this album and all folder merges. Undo the most recent changes first if paths overlap.":"显示当前相册的整理记录和全部合并记录。若文件位置重叠，请先恢复较新的批次。");
  var files=HistoryFiles().OrderByDescending(x=>Plan.Interrupted(x.Log)).ThenByDescending(x=>File.GetLastWriteTimeUtc(x.Log)).ToArray();
  if(files.Length==0)Note(English?"No batches available.":"没有可恢复的记录。");
  foreach(var (log,merge) in files){
   string label=merge?(English?"Merge":"合并"):(English?"Organize":"整理");
   bool pending=Plan.Interrupted(log);
   if(pending)label=(English?"Interrupted · ":"中断 · ")+label;
   long n=File.Exists(log+".done")?new FileInfo(log+".done").Length:0;
   var button=Add(panel,Btn($"{File.GetLastWriteTime(log):yyyy-MM-dd HH:mm}      {label}      {n} "+(English?"files":"个文件"),()=>_=Run(async()=>{
    var entries=await Task.Run(()=>Store.Read<Journal>(log).Entries);
    Modal(English?"Check recovery":"核对恢复",740);
    Note(L("移动项会返回原位置。复制项会先核对原件和副本，再移除本次生成的副本。遇到文件变化会停止。"),Ink);
    if(pending)Note(English?"Interrupted batch. Only confirmed operations can be reversed.":"批次发生中断，仅恢复能够确认已执行的操作。",Tone(-1));
    Add(panel,new ListBox{MaxHeight=260,ItemsSource=entries.Take((int)Math.Min(n+(pending?1:0),entries.Count)).Select(op=>op.To+"\n"+(op.Move?"→ ":"= ")+op.From).ToArray()});
    Accept(L("确认恢复"),()=>{Dismiss();_=Run(async()=>{
     Lock(L("正在核对并恢复…"));
     try{await Task.Run(()=>Plan.Restore(log,merge));await RefreshMerge();Say(English?"Batch restored":"已恢复该批次");}finally{Unlock();}
    });});
   })));
   button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Left;
   if(pending)button.Foreground=Tone(-1);
  }
 }
}
