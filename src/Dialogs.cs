using Avalonia.Controls.Templates;
using System.IO;
sealed partial class MainWindow {
 Border overlay;
 Action<Key> capture;
 StackPanel panel,actions;
 void Dismiss(){
  if(overlay!=null)root.Children.Remove(overlay);
  overlay=null;capture=null;shell.IsEnabled=!busy;held.Clear();Focus();
 }
 StackPanel Modal(string title,int width=670){
  Dismiss();
  shell.IsEnabled=false;var card=new DockPanel();
  var header=Docked(card,new DockPanel{Margin=new Thickness(0,0,0,12)},Dock.Top);
  Docked(header,Btn("✕",Dismiss),Dock.Right);
  Add(header,Txt(title,18)).FontWeight=FontWeight.SemiBold;
  actions=Docked(card,Row(8),Dock.Bottom);actions.HorizontalAlignment=HorizontalAlignment.Right;actions.Margin=new Thickness(0,18,0,0);
  panel=Stack(10);
  Add(card,new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  var sheet=Box(card,Surface,23,20,12);sheet.Width=width;sheet.MaxHeight=Math.Max(430,Bounds.Height-56);sheet.VerticalAlignment=VerticalAlignment.Center;sheet.HorizontalAlignment=HorizontalAlignment.Center;
  overlay=Add(root,new Border{Background=new SolidColorBrush(Color.Parse("#AD070A0D")),Child=sheet});
  return panel;
 }
 TextBlock Note(string text,IBrush brush=null){
  var t=Add(panel,Txt(text,13,brush??Dim));t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;return t;
 }
 Button Accept(string title,Action act){
  Add(actions,Btn(L("取消"),Dismiss));return Add(actions,Btn(title,act,true));
 }
 void Message(string title,string message){
  Modal(title,530);Note(message,Ink);Add(actions,Btn(L("知道了"),Dismiss,true));
 }
 void Folders(string dropped=null,bool loose=false){
  Modal(loose?L("选择 RAW 清理目录"):L("打开照片目录"));
  TextBox PathInput(string title,string start){
   Note(title);var line=Add(panel,new DockPanel());
   var entry=new TextBox{Text=start,Watermark=L("选择或粘贴文件夹路径"),Margin=new Thickness(0,0,8,0),VerticalContentAlignment=VerticalAlignment.Center};
   Docked(line,Btn(L("浏览…"),async ()=>{
    try{
     var paths=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{Title=title,AllowMultiple=false});
     if(paths.Count>0)entry.Text=paths[0].TryGetLocalPath();
    }catch(Exception e){Notice(e.Message);}
   }),Dock.Right);Add(line,entry);return entry;
  }
  var jpeg=PathInput(L("JPG / JPEG 所在目录"),dropped??cfg.J);
  var same=Add(panel,new CheckBox{Content=L("RAW 与 JPG 在同一目录"),IsChecked=dropped!=null||cfg.J==cfg.R});
  var raw=PathInput(L("RAW 所在目录"),cfg.R);
  var parts=panel.Children.TakeLast(2).ToArray();
  void Sync(){foreach(var c in parts)c.IsVisible=same.IsChecked!=true;}
  same.IsCheckedChanged+=(_,_)=>Sync();Sync();
  Note(L("只扫描所选文件夹的第一层。按文件名匹配，不区分扩展名大小写。"));
  Note(string.Join("   ",Album.Formats).ToUpperInvariant());
  var error=Note("",Tone(-1));
  Accept(loose?L("扫描 RAW"):L("开始选片"),()=>{
   string j=jpeg.Text?.Trim().Trim('"');string r=same.IsChecked==true?j:raw.Text?.Trim().Trim('"');
   if(!Directory.Exists(j)||!Directory.Exists(r)){error.Text=L("请选择两个有效的目录。");return;}
   Dismiss();_=Run(async()=>{await Open(j,r);if(loose)await Loose();});
  });
 }
 void LicensePanel(StackPanel row){
  var details=Add(panel,Stack(6));
  details.IsVisible=false;
  var tabs=Row();tabs.Name="LicenseTabs";Add(details,tabs);
  // The third-party file is long. Only lay out the visible paragraphs.
  var reader=Add(details,new ListBox{
   Name="LicenseReader",Height=250,Background=Body,
   ItemTemplate=new FuncDataTemplate<string>((text,_)=>new SelectableTextBlock{
    Text=text,TextWrapping=TextWrapping.Wrap,FontSize=13,Foreground=Ink
   })
  });
  ScrollViewer.SetHorizontalScrollBarVisibility(reader,ScrollBarVisibility.Disabled);
  var documents=new[]{("English","LicenseEnglish"),("简体中文","LicenseChinese"),
   (English?"Third-party notices":"第三方声明","ThirdPartyNotices")};
  void Read(int index){
   using var stream=typeof(MainWindow).Assembly.GetManifestResourceStream(documents[index].Item2);
   using var file=new StreamReader(stream);
   reader.ItemsSource=file.ReadToEnd().ReplaceLineEndings("\n").Split("\n\n",StringSplitOptions.RemoveEmptyEntries);
   reader.ScrollIntoView(0);
   for(int i=0;i<tabs.Children.Count;i++)((Button)tabs.Children[i]).Foreground=i==index?Mint:Ink;
  }
  for(int i=0;i<documents.Length;i++){
   int index=i;
   Add(tabs,Btn(documents[i].Item1,()=>Read(index)));
  }
  var toggle=Btn(English?"Noncommercial license":"非商业许可",()=>{
   details.IsVisible=!details.IsVisible;
   if(details.IsVisible&&reader.ItemCount==0)Read(English?0:1);
  });
  toggle.Name="LicenseToggle";Add(row,toggle);
 }
 void Settings(){
  Modal(English?"Settings":"设置",740);
  var languageRow=Add(panel,Row(12));
  Add(languageRow,Txt("语言 / Language",14,Mint));
  var language=Add(languageRow,Select(238));
  language.ItemsSource=new[]{English?"System default":"跟随系统","简体中文","English"};
  language.SelectedIndex=Math.Max(0,Array.IndexOf(global::Language.Choices,cfg.UiLanguage));
  LicensePanel(languageRow);
  var palette=cfg.Palette.ToArray();
  var sensitivity=cfg.Precision;
  var speed=cfg.Performance;
  void Options(string label,string[] choices,int current,Action<int> change){
   var line=Add(panel,Row(6));Add(line,Txt(label,13,Ink)).Width=136;
   var keys=new List<Button>();
   void Highlight(){for(int i=0;i<keys.Count;i++){keys[i].Background=i==current?Mint:ControlBg;keys[i].Foreground=i==current?Dark:Ink;}}
   for(int i=0;i<choices.Length;i++){
    int n=i;
    var b=Add(line,Btn(choices[n],()=>{current=n;change(n);Highlight();}));b.Padding=new Thickness(12,6);keys.Add(b);
   }
   Highlight();
  }
  Options(English?"Similar shots":"相似识别精度",English?new[]{"Strict","Standard","Loose"}:new[]{"严格","标准","宽松"},sensitivity,i=>sensitivity=i);
  var profiles=English?new[]{"Auto","Eco","Balanced","High"}:new[]{"自动","节能","均衡","高性能"};
  profiles[0]+=" · "+profiles[Budget.Automatic];
  Options(English?"Performance":"性能模式",profiles,speed,i=>speed=i);
  Note(English?"Click a number to change its color. Performance controls decode workers, cache and directional preload.":"点击分类数字切换颜色。性能模式控制并发解码、缓存和预加载范围。");
  Note(L("分类与拍摄参数"),Ink);
  Note(L("数字键对应的文件夹名称   ·   更名会应用到尚未整理的标记"));
  var names=Add(panel,new UniformGrid{Columns=2});
  var fields=cfg.Groups.Select((name,i)=>{
   var cell=Add(names,new DockPanel{Margin=new Thickness(4)});
   var swatch=Docked(cell,Btn(H(i+13),()=>{}),Dock.Left);swatch.Width=35;swatch.Foreground=C(colors[palette[i]]);swatch.Padding=new Thickness(2);swatch.Margin=new Thickness(0,0,4,0);
   swatch.Click+=(_,_)=>{palette[i]=(palette[i]+1)%colors.Length;swatch.Foreground=C(colors[palette[i]]);};
   return Add(cell,new TextBox{Text=name,MaxLength=60});
  }).ToArray();
  string[] FolderNames(){
   var english=global::Language.UsesEnglish(global::Language.Choices[language.SelectedIndex],System.Globalization.CultureInfo.CurrentUICulture);
   return Prefs.LocalizeGroups(fields.Select(t=>t.Text?.Trim()??"").ToArray(),english);
  }
  language.SelectionChanged+=(_,_)=>{
   if(language.SelectedIndex<0)return;
   var updated=FolderNames();
   for(int i=0;i<fields.Length;i++)if(fields[i].Text!=updated[i])fields[i].Text=updated[i];
  };
  var move=Add(panel,new CheckBox{Content=L("默认移动入选照片与 RAW，取消勾选改为复制"),IsChecked=cfg.Move});
  Note(L("底部参数栏   ·   取自 JPG，缺失参数固定显示 —"));
  var checks=Add(panel,new UniformGrid{Columns=4});
  var chosen=Shot.Labels.Select((t,i)=>Add(checks,new CheckBox{Content=t,IsChecked=(cfg.Fields&(1<<i))!=0})).ToArray();
  var warning=Note("",Tone(-1));
  Accept(L("保存设置"),()=>{
   var oldPalette=cfg.Palette;int oldSpeed=cfg.Performance,oldPrecision=cfg.Precision;
   var old=cfg.Groups;var oldLanguage=cfg.UiLanguage;var oldMove=cfg.Move;var oldFields=cfg.Fields;
   try{
    cfg.Groups=FolderNames();cfg.Validate();
    cfg.Palette=palette;cfg.Performance=speed;cfg.Precision=sensitivity;
    cfg.Move=move.IsChecked==true;cfg.Fields=chosen.Select((item,i)=>item.IsChecked==true?1<<i:0).Sum();
    cfg.UiLanguage=global::Language.Choices[language.SelectedIndex];s.WriteSettings();global::Language.Apply(cfg.UiLanguage);Dismiss();
    if(oldPrecision!=sensitivity){if(InSeries){s.SetFilter(0,s.Current);pin=null;}matches=null;indexed=null;ClearSelection();}
    Setup();Render();
   }catch(Exception e){cfg.Palette=oldPalette;cfg.Performance=oldSpeed;cfg.Precision=oldPrecision;cfg.Groups=old;cfg.UiLanguage=oldLanguage;cfg.Move=oldMove;cfg.Fields=oldFields;warning.Text=e.Message;}
  });
 }
 void Bindings(){
  Modal(L("键盘与鼠标"),740);
  Note(L("点击操作后按下新的字母、数字、空格或反引号键。"));
  string[] keys=cfg.Keys.ToArray();
  var gridKeys=Add(panel,new UniformGrid{Columns=3});
  var controls=new List<Button>();
  void Refresh(){for(int i=0;i<keys.Length;i++)controls[i].Content=labels[i]+"     "+KeyText(keys[i]);}
  for(int i=0;i<keys.Length;i++){
   int ix=i;
   var b=Add(gridKeys,Btn("",()=>{
    Refresh();controls[ix].Content=L("请按新键…");
    capture=key=>{
     if(!(key>=Key.A&&key<=Key.Z||key>=Key.D0&&key<=Key.D9||key==Key.Space||key==Key.Oem3))return;
     keys[ix]=key==Key.Oem3?"Oem3":key.ToString();capture=null;Refresh();
    };
   }));b.Margin=new Thickness(3);b.HorizontalAlignment=HorizontalAlignment.Stretch;controls.Add(b);
  }
  Refresh();Note(L("固定键     ↑ 上一张     ↓ 下一张     ← 缩小     → 放大     PgUp / PgDn 翻页     Esc 返回"));
  Note(SelectionHint(English?"Ctrl ↓   Next unmarked    ·    Ctrl + A   Select all in grid":"Ctrl ↓   下一张未标记    ·    Ctrl + A   网格全选"));
  Note(English?"Tab   Swap comparison sides       Shift ↑ ↓   Change similar set":"Tab   交换对比照片       Shift ↑ ↓   切换相似组");
  var flip=Add(panel,new CheckBox{Content=L("普通滚轮翻片（Ctrl + 滚轮始终缩放）"),IsChecked=cfg.WheelFlip});
  var mousePanel=Add(panel,Row(9));
  var picks=new[]{L("后侧键"),L("前侧键"),L("中键")}.Select((name,i)=>{
   Add(mousePanel,Txt(name));var c=Add(mousePanel,Select(144));c.ItemsSource=labels;c.SelectedIndex=cfg.MouseKeys[i];return c;
  }).ToArray();
  var warning=Note("",Tone(-1));
  Add(actions,Btn(L("恢复默认"),()=>{var p=new Prefs();keys=p.Keys;capture=null;Refresh();flip.IsChecked=false;for(int i=0;i<3;i++)picks[i].SelectedIndex=p.MouseKeys[i];}));
  Accept(L("保存快捷键"),()=>{
   var dup=keys.GroupBy(k=>k).FirstOrDefault(g=>g.Count()>1);
   if(dup!=null){warning.Text=L("键位 ")+KeyText(dup.Key)+L(" 重复，请调整后保存。");return;}
   cfg.Keys=keys;cfg.MouseKeys=picks.Select(p=>p.SelectedIndex).ToArray();cfg.WheelFlip=flip.IsChecked==true;
   s.WriteSettings();Dismiss();Setup();Render();
  });
 }
 async Task Loose(){
  await Open(cfg.J,cfg.R);
  if(s.Album.Pics.Count==0){Message(L("无法核对 JPG"),L("JPG 目录为空，请检查路径。已停止本次清理。"));return;}
  if(s.Album.Loose.Count==0){Message(L("扫描完成"),L("未找到需要单独处理的 RAW。存在配对冲突的文件已跳过。"));return;}
  Modal(L("独立 RAW 清理"));
  Note("JPG    "+cfg.J+"\nRAW   "+cfg.R);
  Note(L("这些 RAW 没有同名 JPG。请排除仅拍 RAW 的照片，勾选后再核对。"),Ink);
  var all=Add(panel,new CheckBox{Content=English?$"Select all ({s.Album.Loose.Count})":$"全部选中    {s.Album.Loose.Count} 个文件"});
  var selected=new HashSet<Photo>();
  var list=Add(panel,new ListBox{Height=280,ItemsSource=s.Album.Loose,Background=Body});
  void Bind(){
   list.ItemTemplate=new FuncDataTemplate<Photo>((item,_)=>{
    if(item==null)return new Border();var c=new CheckBox{Content=item.Name,IsChecked=selected.Contains(item)};
    c.IsCheckedChanged+=(_,_)=>{if(c.IsChecked==true)selected.Add(item);else selected.Remove(item);};
    return c;
   });
  }
  Bind();
  all.IsCheckedChanged+=(_,_)=>{selected.Clear();if(all.IsChecked==true)selected.UnionWith(s.Album.Loose);Bind();};
  var warning=Note("",Tone(-1));
  Accept(L("核对所选 RAW"),()=>{
   if(selected.Count==0){warning.Text=L("请勾选要移入 dustbin 的 RAW。");return;}
   foreach(var item in s.Album.Loose)item.Mark=selected.Contains(item)?-1:0;
   _=Run(()=>Review(true));
  });
 }
 static Grid TableRow(string[] items,IBrush accent=null){
  var g=new Grid{ColumnDefinitions=new ColumnDefinitions("2.3*,1*,1*,1*,1*,2.4*"),Margin=new Thickness(8,6)};
  for(int i=0;i<items.Length;i++){
   var cell=Add(g,Txt(items[i],13,i==0?accent??Dim:accent==null?Dim:Ink));cell.Margin=new Thickness(4,0);
   Tip(cell,items[i]);Grid.SetColumn(cell,i);
  }
  return g;
 }
 async Task Review(bool loose){
  var chosen=(loose?s.Album.Loose:s.Album.Pics).Where(p=>p.Mark!=0).ToList();
  if(chosen.Count==0)return;
  Modal(L("确认整理范围"),834);
  Note(cfg.J==cfg.R?L("原目录    ")+cfg.J:"JPG    "+cfg.J+"\nRAW   "+cfg.R);
  Note(loose?L("所选 RAW 将移入原目录的 dustbin。"):(English?$"Unmarked photos and their RAW files stay in place ({s.Album.Pics.Count-chosen.Count}). Click a category to see file pairs.":$"未标记的 {s.Album.Pics.Count-chosen.Count} 张照片与 RAW 留在原处。点击分类可查看配对文件名。"));
  var move=Add(panel,new CheckBox{Content=L("移动入选照片和 RAW（取消勾选改为复制）"),IsChecked=cfg.Move,IsVisible=chosen.Any(p=>p.Mark>0)});
  var extras=Add(panel,new CheckBox{Content=English?"Include matching XMP, MOV, MP4, WAV and THM files":"一并处理同名的 XMP、MOV、MP4、WAV 和 THM 文件",IsVisible=!loose,IsChecked=false});
  Add(panel,TableRow(new[]{L("分类"),L("照片组"),"JPG","RAW",L("操作"),L("目标文件夹")}));
  var table=Add(panel,Stack(3));var summary=Note("",Mint);
  Plan plan=null;
  var ok=Accept(L("确认执行"),()=>{
   Dismiss();_=Run(async()=>{
    Lock(L("正在校验源文件…"));
    try{
     await Transfer(plan.Ops.Count,(control,progress)=>s.Execute(plan,chosen,loose,progress,control));
     pin=null;grid=false;Setup();Render();Say(L("已整理 ")+plan.Ops.Count+L(" 个文件。可通过「合并与恢复」撤销。"));
    }finally{Unlock();}
   });
  });
  void Refresh(){
   table.Children.Clear();
   plan=Plan.Make(chosen,new Prefs{Groups=cfg.Groups,Move=move.IsChecked==true},extras.IsChecked==true);
   var ids=plan.Ops.ToDictionary(o=>o.From);
   foreach(var g in chosen.Where(x=>ids.ContainsKey(x.J??x.R)).GroupBy(x=>x.Mark).OrderBy(g=>GroupOrder(g.Key))){
    var first=g.First();var op=ids[first.J??first.R];
    string name=loose?L("未匹配 RAW"):NameOf(g.Key);
    var b=Add(table,Btn("",()=>{}));b.HorizontalAlignment=HorizontalAlignment.Stretch;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(0);
    var cells=TableRow(new[]{"＋   "+name,g.Count().ToString(),g.Count(x=>x.J!=null).ToString(),g.Count(x=>x.R!=null).ToString(),op.Move?L("移动"):L("复制"),Path.GetFileName(Path.GetDirectoryName(op.To))},Tone(g.Key));
    b.Content=cells;
    var files=Add(table,new ListBox{Background=Body,MaxHeight=180,IsVisible=false,ItemsSource=g.ToArray(),ItemTemplate=new FuncDataTemplate<Photo>((p,_)=>{
     if(p==null)return new Border();var line=new UniformGrid{Columns=2,Rows=1};Add(line,Txt(Path.GetFileName(p.J)??"—",12));Add(line,Txt(Path.GetFileName(p.R)??"—",12));return line;
    })});
    b.Click+=(_,_)=>{files.IsVisible=!files.IsVisible;((TextBlock)cells.Children[0]).Text=(files.IsVisible?"−   ":"＋   ")+name;};
   }
   if(plan.Errors.Count>0)Add(table,new ListBox{ItemsSource=plan.Errors,MaxHeight=120,Foreground=Tone(-1)});
   int n=plan.Ops.Count,m=plan.Ops.Count(x=>x.Move);
   summary.Text=(English?$"Files {n}     Copy {n-m}     Move {m}     Extra space {plan.Bytes/1048576.0:0.0} MB     Skipped sets {plan.Errors.Count}":$"共 {n} 个文件     复制 {n-m}     移动 {m}     新增占用 {plan.Bytes/1048576.0:0.0} MB     跳过 {plan.Errors.Count} 组");
   var linked=plan.Ops.Where(o=>o.Extra).ToArray();
   if(linked.Length>0){
    Add(table,Txt((English?"Companion files   ":"关联文件   ")+linked.Length,13,Mint));
    Add(table,new ListBox{ItemsSource=linked.Select(o=>Path.GetFileName(o.From)+"  →  "+Path.GetFileName(Path.GetDirectoryName(o.To))).ToArray(),MaxHeight=100});
   }
   ok.IsEnabled=n>0;
   try{plan.CheckSpace();}catch(Exception e){ok.IsEnabled=false;Add(table,Txt(e.Message,13,Tone(-1)));}
  }
  extras.IsCheckedChanged+=(_,_)=>Refresh();move.IsCheckedChanged+=(_,_)=>Refresh();Refresh();await Task.CompletedTask;
 }
 void Restore(){
  Modal(L("恢复最近一次整理"),550);Note(L("移动项会返回原位置。复制项会先核对原件和副本，再移除本次生成的副本。遇到文件变化会停止。"),Ink);
  Accept(L("确认恢复"),()=>{Dismiss();_=Run(async()=>{
   Lock(L("正在核对并恢复…"));
   try{await s.Restore();grid=false;pin=null;Setup();Render();Say(L("已恢复上次整理"));}finally{Unlock();}
  });});
 }
}
