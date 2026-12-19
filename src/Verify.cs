using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
sealed partial class MainWindow{
 public async Task Verify(string dir){
  int n=0;
  void Test(bool ok,string label){
   File.AppendAllText(Path.Combine(dir,"checks.txt"),(ok?"PASS ":"FAIL ")+label+"\n");
   if(!ok)throw new Exception(label);n++;
  }
  async Task Capture(string title){
   await Task.Delay(450);UpdateLayout();
   using var bmp=new RenderTargetBitmap(new PixelSize((int)Bounds.Width,(int)Bounds.Height),new Vector(96,96));
   bmp.Render(this);bmp.Save(Path.Combine(dir,title+".png"));
  }
  async Task Wait(Func<bool> done){
   for(int i=0;i<120;i++){if(done())return;await Task.Delay(90);}
   throw new TimeoutException(status.Text+" "+toast.Text);
  }
  void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  void Confirm()=>Click((Button)actions.Children.Last());
  void KeyPress(Key k){HandleKey(this,new KeyEventArgs{Key=k,RoutedEvent=KeyDownEvent});held.Clear();}
  string j=Path.Combine(dir,"试选 JPG"),r=Path.Combine(dir,"RAW");Directory.CreateDirectory(j);Directory.CreateDirectory(r);
  var album=Album.Scan(Path.GetFullPath("Samples"),Path.GetFullPath("Samples"));
  Test(album.Pics.Count==3&&album.Pics.All(p=>p.R!=null),"Rust same directory");
  foreach(var p in album.Pics){File.Copy(p.J,Path.Combine(j,p.Name));File.Copy(p.R,Path.Combine(r,Path.GetFileName(p.R)));}
  string loose=Path.Combine(r,"extra.CR3");File.WriteAllText(loose,"fixture");
  bool initial=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
  Test(initial==English && cfg.UiLanguage=="system" && cfg.Groups[1]==(initial?"Client Delivery":"客户交付"),"system language and new folder defaults");
  foreach(var c in new[]{"zh-CN","zh-Hant","zh-HK","en-US","de-DE","ja-JP","fr-FR"})
   Test(global::Language.UsesEnglish("system",new System.Globalization.CultureInfo(c))==!c.StartsWith("zh"),"locale "+c);
  await Capture("start");if(OperatingSystem.IsMacOS()){
   Test(catButtons.Last().TranslatePoint(new Point(0,catButtons.Last().Bounds.Height),this)?.Y<=buttons["remove"].TranslatePoint(default,this)?.Y,"all ten categories above delete");
   Width=1220;Height=810;
  }
  cfg.J=cfg.R=Path.Combine(j,new string('A',135));Render();await Capture("resume-long");
  Test(recentFolders.IsVisible&&resumeJpegPath.Text==cfg.J&&!resumeRawPath.IsVisible&&resumeJpegPath.Bounds.Height>20&&resumeJpegPath.TextTrimming==TextTrimming.None,"long shared directory shown in full and wrapped");
  cfg.J=j;cfg.R=r;Render();await Capture("resume");
  Test(resumeJpegPath.Text==j&&resumeRawPath.IsVisible&&resumeRawPath.Text==r&&resumeJpegPath.Bounds.X==resumeRawPath.Bounds.X,"both full directory paths visible before reopening");
  Click(resume);await Wait(()=>!busy&&picture.Source!=null);
  Test(s.Album.Loose.Count==1&&s.Album.Pics.All(p=>p.R!=null),"split pair and orphan");
  Test(cfg.Auto&&cfg.Move,"auto advance and move defaults");
  await Capture("window");Test(values[5].Text=="ISO 200"&&values[7].Text.StartsWith("2023-09-17"),"ISO & date");
  var firstView=picture.Source;
  KeyPress(Key.Down);await Wait(()=>displayed.GetValueOrDefault(picture)==s.Current.Key);
  KeyPress(Key.Up);
  Test(picture.Source==firstView&&displayed.GetValueOrDefault(picture)==s.Current.Key,"rapid backtrack reuses the bound preview without a blank frame");
  Render();Test(picture.Source==firstView,"refresh keeps the same image");
  Test(values[1].Text.Contains("600")&&values[4].Text=="1/80 s","lens and shutter");
  Test(strip.Children.Count==3,"filmstrip");
  Test(!s.NeedsConfirmation&&RequestExit(),"unmarked album exits without prompt");
  Test(cfg.Keys.Length==23&&cfg.Keys[7]=="R"&&cfg.Keys[22]=="D0"&&cfg.Groups.Length==10,"ten shortcuts and reject default");
  KeyPress(Key.X);Test(s.Position==0&&s.Current.Mark==0,"old reject key is inactive");
  KeyPress(Key.D0);KeyPress(Key.NumPad0);
  Test(s.Album.Pics.Take(2).All(p=>p.Mark==10)&&s.Position==2,"top and keypad zero select category ten");
  var tenth=Plan.Make(s.Album.Pics,cfg);
  Test(tenth.Ops.Count==4&&tenth.Ops.All(o=>Path.GetFileName(Path.GetDirectoryName(o.To))==cfg.Groups[9]),"tenth destination includes paired RAW");
  await Open(j,r);await Wait(()=>picture.Source!=null);
  Test(s.Album.Pics.Count(p=>p.Mark==10)==2&&s.Position==2,"persist tenth category");
  Click(inspectButtons[9]);await Wait(()=>gallery.Content!=null);
  Test(s.Filter==10&&s.Visible.Count==2&&grid&&leaveCategory.IsVisible,"eye opens marked group");
  await Capture("category");
  Click(leaveCategory);Test(s.Filter==0&&s.Position==2&&!grid&&s.Album.Pics[2].Mark==0,"return restores unmodified position");
  Close();Test(exitLayer!=null&&!shell.IsEnabled,"window close intercepted after picks");
  await Capture("exit");
  var originalPrompt=exitLayer;Close();Test(exitLayer==originalPrompt,"repeat close keeps one confirmation");
  KeyPress(Key.Escape);
  Test(exitLayer==null&&shell.IsEnabled&&s.Position==2&&s.Album.Pics.All(p=>File.Exists(p.J)&&File.Exists(p.R)),"cancel closing leaves files and selection alone");
  KeyPress(Key.Up);KeyPress(Key.Oem3);KeyPress(Key.Up);KeyPress(Key.Up);KeyPress(Key.Oem3);KeyPress(Key.Up);
  await Wait(()=>picture.Source!=null);await Task.Delay(150);
  Test(s.Album.Pics.All(p=>p.Mark==0)&&s.NeedsConfirmation,"clear still counts as editing");
  var positions=values.Values.Select(t=>t.TranslatePoint(default,this)).ToArray();
  KeyPress(Key.Down);await Wait(()=>picture.Source!=null);await Task.Delay(180);
  Test(s.Position==1&&values[1].Text=="—"&&values[5].Text=="ISO 100","next & missing lens");
  Test(positions.SequenceEqual(values.Values.Select(t=>t.TranslatePoint(default,this))),"EXIF stable");
  KeyPress(Key.Up);await Wait(()=>picture.Source!=null);Test(s.Position==0,"previous");
  KeyPress(Key.Space);await Wait(()=>originals.ContainsKey(picture));
  Test(zoom==1&&Math.Abs(picture.Width*RenderScaling-1912)<1,"100 percent zoom");
  var detailView=picture.Source;KeyPress(Key.Q);
  Test(zoom==0&&picture.Source!=null,"zoom to fit does not blank the photo");
  KeyPress(Key.Space);
  Test(picture.Source==detailView&&originals.GetValueOrDefault(picture)==s.Current.Key,"second zoom reuses the same full-resolution bitmap immediately");
  KeyPress(Key.Right);Test(zoom>1,"zoom in");KeyPress(Key.Left);Test(Math.Abs(zoom-1)<.001,"zoom out");
  var x=Canvas.GetLeft(picture);Pan(right,picture,35,10);Test(Math.Abs(Canvas.GetLeft(picture)-x-35)<1,"pan");
  KeyPress(Key.Q);KeyPress(Key.C);await Wait(()=>reference.Source!=null);Test(pin!=null&&s.Position==1,"compare");if(!OperatingSystem.IsWindows()){
   await Wait(()=>picture.Source!=null);await Capture("compare");
   ToggleLens();PointLens(picture,new Point(picture.Width*.46,picture.Height*.58));await Wait(()=>originals.Count==2);
   await Capture("loupe");ToggleLens();
  }
  KeyPress(Key.C);
  KeyPress(Key.G);await Wait(()=>gallery.Content!=null);await Capture("grid");
  Test(gallery.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text?.Contains("2023-09-17")==true),"grid capture dates");
  KeyPress(Key.G);KeyPress(Key.Up);KeyPress(Key.D3);Test(s.Position==1&&s.Album.Pics[0].Mark==3,"category");
  KeyPress(Key.Z);Test(s.Position==0&&s.Current.Mark==0,"undo");
  KeyPress(Key.D2);KeyPress(Key.Up);KeyPress(Key.Oem3);Test(s.Album.Pics[0].Mark==0,"clear");
  KeyPress(Key.Up);KeyPress(Key.D2);KeyPress(Key.R);await Open(j,r);
  Test(s.Position==2&&s.Album.Pics[1].Mark==-1&&s.Album.Pics[0].Mark==2,"persist marks");
  if(!OperatingSystem.IsWindows()){Overview();await Capture("overview");Overview();}
  Click(inspectButtons.Last());Test(s.Filter==Prefs.Rejected&&s.Visible.Count==1&&s.Current.Mark==-1,"review rejects without marking");Click(inspectButtons.Last());
  filter.SelectedIndex=Prefs.Picked;Test(s.Visible.Count==1,"filter");filter.SelectedIndex=0;
  cfg.Groups[8]="My Favorites";
  var names=cfg.Groups.ToArray();var position=s.Position;
  var conflict=new[]{"精修","Retouch"};
  Test(Prefs.LocalizeGroups(conflict,true).SequenceEqual(conflict),"custom name wins collision");
  var oldConfig=new Prefs{UiLanguage=initial?"zh":"en",Groups=names.Take(9).ToArray(),Palette=Enumerable.Range(0,9).Reverse().ToArray(),Keys=cfg.Keys.Take(22).ToArray()};
  oldConfig.Keys[7]="X";oldConfig.Keys[0]="T";
  var migration=Path.Combine(dir,"migration");
  Store.Save(Path.Combine(migration,"options.xml"),oldConfig);
  var upgraded=new Session(migration).Config;
  Test(upgraded.Groups[1]==(initial?"客户交付":"Client Delivery")&&upgraded.Groups[8]=="My Favorites","upgrade existing settings");
  Test(upgraded.Groups.Length==10&&upgraded.Keys[0]=="T"&&upgraded.Keys[7]=="R"&&upgraded.Keys[22]=="D0"&&upgraded.Palette[0]==8,"legacy keys and colors upgraded");
  oldConfig.Keys[0]="D0";oldConfig.Keys[1]="R";oldConfig.Groups[8]=L("分类 10");oldConfig.Upgrade();
  Test(oldConfig.Groups.Distinct().Count()==10&&oldConfig.Keys.Distinct().Count()==23&&oldConfig.Keys[7]!="X"&&oldConfig.Keys[22]=="D0","legacy name and shortcut conflicts handled");
  global::Language.Apply(cfg.UiLanguage);
  async Task ChangeLanguage(int index){
   Click(buttons["settings"]);await Task.Delay(150);
   panel.GetVisualDescendants().OfType<ComboBox>().Single().SelectedIndex=index;
   var inputs=panel.GetVisualDescendants().OfType<TextBox>().Where(t=>t.MaxLength==60).ToArray();
   Test(inputs[1].Text==((index==0?initial:index==2)?"Client Delivery":"客户交付")&&inputs[8].Text=="My Favorites","preview folder names "+string.Join("|",inputs.Select(input=>input.Text)));
   Confirm();
   await Wait(()=>picture.Source!=null);
  }
  await ChangeLanguage(initial?1:2);
  Test(English!=initial&&buttons["open"].Content.ToString()==(initial?"打开目录":"Open folder"),"live switch");
  Test(new Session(dir).Config.UiLanguage==(initial?"zh":"en")&&English!=initial,"language persisted");
  Test(cfg.Groups.Take(8).Zip(names).All(pair=>pair.First!=pair.Second)&&cfg.Groups[8]=="My Favorites","translate defaults only");
  var pending=s.Album.Pics[0];
  var destination=initial?"客户交付":"Client Delivery";
  var targets=Plan.Make(new[]{pending},cfg).Ops;
  Test(targets.Count==2&&targets.All(op=>Path.GetFileName(Path.GetDirectoryName(op.To))==destination),"localized JPG and RAW destinations");
  await Review(false);await Task.Delay(200);
  Test(panel.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text==destination),"localized review");
  Dismiss();
  Test(position==s.Position&&s.Album.Pics[0].Mark==2&&s.Album.Pics[1].Mark==-1,"preserve folders and marks");
  await ChangeLanguage(0);
  Test(names.SequenceEqual(cfg.Groups)&&initial==English&&new Session(dir).Config.UiLanguage=="system","return to system");
  Settings();await Capture("settings");
  var licenseToggle=panel.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="LicenseToggle");
  Click(licenseToggle);await Capture("license");
  var licenseText=panel.GetVisualDescendants().OfType<ListBox>().Single(c=>c.Name=="LicenseReader");
  Test(licenseText.IsVisible&&licenseText.Items[0].ToString().Contains(English?"Framintly Noncommercial License":"帧萃非商业许可协议"),"embedded license matches interface language");
  var licenseTabs=panel.GetVisualDescendants().OfType<StackPanel>().Single(c=>c.Name=="LicenseTabs");
  Click((Button)licenseTabs.Children[2]);
  Test(licenseText.Items.Count>100&&licenseText.Items[0].ToString().Contains("Framintly third-party notices"),"offline third-party notices");
  Click(licenseToggle);
  panel.GetVisualDescendants().OfType<CheckBox>().First(t=>t.Content as string=="ISO").IsChecked=false;Confirm();
  Test(!values.ContainsKey(5)&&cfg.Fields==new Session(dir).Config.Fields,"custom fields");
  Bindings();await Capture("keys");
  Click(panel.GetVisualDescendants().OfType<Button>().First(b=>(b.Content as string??"").StartsWith(L("上一张"))));
  KeyPress(Key.T);Confirm();Test(new Session(dir).Config.Keys[0]=="T","persist key bindings");
  KeyPress(Key.Down);KeyPress(Key.T);Test(s.Position==0,"custom previous key");
  Fold(true);Fold(false);Test(!bar.IsVisible&&!side.IsVisible,"collapse controls");Fold(false);Fold(true);
  var orig=s.Album.Pics[0];var del=s.Album.Pics[1];var kept=s.Album.Pics[2];var hash=Plan.Hash(orig.J);
  await Review(false);await Task.Delay(300);
  var groups=panel.GetVisualDescendants().OfType<Button>().Where(b=>b.Content is Grid).ToArray();
  Test(groups.Length==2&&groups.All(b=>b.Bounds.Width>700),"category width");
  foreach(var button in groups)Click(button);
  await Capture("review");
  Test(panel.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text==orig.Name),"expanded filenames");
  Test(panel.GetVisualDescendants().OfType<TextBlock>().Count(t=>t.Text==L("移动"))==2,"review grouped move");
  var move=panel.GetVisualDescendants().OfType<CheckBox>().First();move.IsChecked=false;UpdateLayout();
  Test(panel.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text==L("复制")),"review copy toggle");
  move.IsChecked=true;Confirm();await Wait(()=>!busy&&s.Album.Pics.Count==1);
  Test(!File.Exists(orig.J)&&!File.Exists(orig.R)&&File.Exists(Path.Combine(j,cfg.Groups[1],orig.Name)),"moved pair");
  Test(File.Exists(Path.Combine(j,"dustbin",del.Name))&&File.Exists(Path.Combine(r,"dustbin",Path.GetFileName(del.R))),"dustbin");
  Test(File.Exists(kept.J)&&File.Exists(kept.R),"unmarked left alone");
  Restore();Confirm();await Wait(()=>!busy&&s.Album.Pics.Count==3);
  Test(Plan.Hash(orig.J)==hash&&File.Exists(del.R),"restore");
  await Loose();await Capture("loose");Test(s.Album.Loose.All(p=>p.Mark==0),"loose starts unchecked");
  panel.GetVisualDescendants().OfType<CheckBox>().First().IsChecked=true;Confirm();await Task.Delay(200);Confirm();await Wait(()=>!busy&&!File.Exists(loose));
  Test(File.Exists(Path.Combine(r,"dustbin","extra.CR3")),"orphan");
  await s.Restore();Test(File.Exists(loose),"orphan restore");
  var first=s.Album.Pics[0];first.Mark=1;var plan=Plan.Make(new[]{first},new Prefs{Move=false});
  await s.Execute(plan,new(){first},false,k=>{});Test(plan.Ops.Count==2&&plan.Ops.All(o=>File.Exists(o.From)&&File.Exists(o.To)),"copy");
  Test(Plan.Make(new[]{first},new Prefs()).Ops.Count==0,"collision skipped");await s.Restore();
  Test(plan.Ops.All(o=>File.Exists(o.From)&&!File.Exists(o.To)),"undo copy");
  var other=Path.Combine(dir,"formats");Directory.CreateDirectory(other);
  foreach(var ext in Album.Formats){File.WriteAllText(Path.Combine(other,ext+".jpg"),"fixture");File.WriteAllText(Path.Combine(other,ext.ToUpperInvariant()+"."+ext),"fixture");}
  Test(Album.Scan(other,other).Pics.Count(p=>p.R!=null)==28,"28 extensions");
  File.WriteAllText(Path.Combine(other,"cr3.dng"),"ambiguous");Test(Album.Scan(other,other).Problems==1,"ambiguous");
  var safe=Path.Combine(dir,"safety");Directory.CreateDirectory(safe);
  File.WriteAllText(Path.Combine(safe,"abc.jpg"),"one");File.WriteAllText(Path.Combine(safe,"abc.nef"),"two");
  var item=Album.Scan(safe,safe).Pics.Single();item.Mark=1;
  var race=Plan.Make(new[]{item},new Prefs());
  Directory.CreateDirectory(Path.GetDirectoryName(race.Ops.Last().To));
  File.WriteAllText(race.Ops.Last().To,"existing");
  bool failed=false;
  try{race.Run(Path.Combine(dir,"collision.xml"),_=>{});}catch(IOException){failed=true;}
  Test(failed&&File.Exists(item.J)&&File.Exists(item.R)&&File.ReadAllText(race.Ops.Last().To)=="existing","late collision rollback");
  item.Mark=2;var edited=Plan.Make(new[]{item},new Prefs{Move=false});var editlog=Path.Combine(dir,"edited.xml");
  edited.Run(editlog,_=>{});File.AppendAllText(edited.Ops.Last().To,"user");
  failed=false;try{Plan.Restore(editlog);}catch(IOException){failed=true;}
  Test(failed&&File.Exists(edited.Ops.Last().To),"preserve modified copy");
  if(OperatingSystem.IsMacOS()){
   Test(NativeMenu.GetMenu(this)?.Items.Count==2,"Mac menu");
   KeyPress(Key.D1);
   HandleKey(this,new KeyEventArgs{Key=Key.Z,KeyModifiers=KeyModifiers.Meta,RoutedEvent=KeyDownEvent});
   Test(s.Current.Mark==0,"Command Z");
   Width=1000;Height=680;await Task.Delay(700);await Capture("compact");
   var edge=values[9].TranslatePoint(new Point(values[9].Bounds.Width,0),this);
   var railStart=side.TranslatePoint(default,this);
   Test(edge?.X<=railStart?.X,"metadata ends before sidebar "+edge+" / "+railStart);
  }
  if(OperatingSystem.IsLinux()){
   var linux=Path.Combine(dir,"多语言 & spaces");Directory.CreateDirectory(linux);
   void Seed(string name)=>File.WriteAllText(Path.Combine(linux,name),"fixture");
   Seed("山 顶.jpg");Seed("山 顶.NEF");
   var pair=Album.Scan(linux,linux).Pics.Single();
   Test(pair.R!=null,"Unicode Linux paths");
   Seed("山 顶.JPG");
   Test(Album.Scan(linux,linux).Problems==1,"case-only duplicate skipped");
   Seed("link.jpg");File.CreateSymbolicLink(Path.Combine(linux,"link.CR3"),pair.R);
   Test(Album.Scan(linux,linux).Pics.Single(p=>p.Name=="link.jpg").Issue!="","symlink pair blocked");
   Seed("safe.jpg");var safePick=Album.Scan(linux,linux).Pics.Single(p=>p.Name=="safe.jpg");
   safePick.Mark=1;Directory.CreateSymbolicLink(Path.Combine(linux,cfg.Groups[0]),safe);
   Test(Plan.Make(new[]{safePick},cfg).Ops.Count==0,"symlink destination blocked");
   Width=1000;Height=680;await Capture("compact");
   Test(buttons["apply"].Bounds.Height>0&&buttons["apply"].TranslatePoint(default,this)?.Y<Bounds.Height,"small desktop controls");
  }
  var one=Directory.CreateDirectory(Path.Combine(dir,"mergeA")).FullName;
  var two=Directory.CreateDirectory(Path.Combine(dir,"mergeB")).FullName;
  var output=Directory.CreateDirectory(Path.Combine(dir,"merged")).FullName;
  var jpgPath=Path.Combine(one,"IMG.JPG");var rawPath=Path.Combine(two,"IMG.nef");
  File.WriteAllText(jpgPath,"jpeg");File.WriteAllText(rawPath,"raw");
  File.WriteAllText(Path.Combine(two,"notes.txt"),"keep");
  File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(one,"nested")).FullName,"child.jpg"),"keep");
  string[] sources={one,two};
  string mergeLog=Path.Combine(dir,"merge.xml");
  var batch=FolderMerge.Scan(sources,output,true);
  Test(batch.Plan.Ops.Count==2&&batch.Plan.Errors.Count==0,"merge top level only");
  File.WriteAllText(Path.Combine(two,"img.jpeg"),"duplicate");
  Test(FolderMerge.Scan(sources,output,true).Plan.Errors.Count>0,"merge ambiguous names blocked");
  failed=false;try{batch.Execute(mergeLog,_=>{});}catch(IOException){failed=true;}
  Test(failed&&File.Exists(jpgPath),"merge recheck");
  File.Delete(Path.Combine(two,"img.jpeg"));
  batch.Execute(mergeLog,_=>{});
  Test(!File.Exists(jpgPath)&&!File.Exists(rawPath)&&Directory.GetFiles(output).Length==2,"merge move split pair");
  Plan.Restore(mergeLog,true);
  Test(File.Exists(jpgPath)&&File.Exists(rawPath)&&Directory.GetFiles(output).Length==0,"undo merge move");
  FolderMerge.Scan(sources,output,false).Execute(mergeLog+"2",_=>{});
  Test(File.Exists(rawPath)&&FolderMerge.Scan(sources,output,true).Plan.Errors.Count>0,"merge copy no overwrite");
  Plan.Restore(mergeLog+"2",true);
  Test(File.Exists(jpgPath)&&Directory.GetFiles(output).Length==0,"undo merge copy");
  var nested=Path.Combine(one,"nested");
  var deep=Directory.CreateDirectory(Path.Combine(nested,"deeper")).FullName;
  var deepRaw=Path.Combine(deep,"child.ARW");File.WriteAllText(deepRaw,"raw");
  var trash=Directory.CreateDirectory(Path.Combine(one,"DustBin")).FullName;
  File.WriteAllText(Path.Combine(trash,"trash.jpg"),"keep");
  var subTarget=Directory.CreateDirectory(Path.Combine(one,"out")).FullName;
  File.WriteAllText(Path.Combine(subTarget,"stay.jpg"),"keep");
  if(OperatingSystem.IsLinux()||OperatingSystem.IsMacOS()){
   Directory.CreateSymbolicLink(Path.Combine(nested,"cycle"),one);
   Directory.CreateSymbolicLink(Path.Combine(one,"linked"),two);
   Test(FolderMerge.Scan(new[]{one},subTarget,true,true).Plan.Ops.Count==3,"skip recursive directory links");
  }
  var tree=FolderMerge.Scan(new[]{one,nested},subTarget,true,true);
  Test(tree.Plan.Ops.Count==3&&tree.Plan.Errors.Count==0,"recursive dedup and skip dustbin and destination");
  var late=Path.Combine(deep,"new.jpg");File.WriteAllText(late,"late");
  failed=false;try{tree.Execute(mergeLog+"3",_=>{});}catch(IOException){failed=true;}
  Test(failed&&File.Exists(deepRaw),"recursive recheck");
  File.Delete(late);
  tree.Execute(mergeLog+"3",_=>{});
  Test(File.Exists(Path.Combine(subTarget,"child.ARW"))&&!File.Exists(deepRaw),"recursive flatten");
  Plan.Restore(mergeLog+"3",true);
  Test(File.Exists(deepRaw)&&File.Exists(Path.Combine(nested,"child.jpg")),"restore nested paths");
  var parentBatch=FolderMerge.Scan(new[]{one},one,false,true);
  Test(parentBatch.Plan.Ops.Count==3&&parentBatch.Plan.Ops.All(o=>o.From!=jpgPath),"flatten into source root");
  File.WriteAllText(Path.Combine(deep,"CHILD.jpeg"),"duplicate");
  Test(FolderMerge.Scan(new[]{one},output,true,true).Plan.Errors.Count>0,"recursive conflict");
  ReviewMerge(tree,subTarget,true,Dismiss);
  await Capture("merge-table");
  var summaryLists=panel.GetVisualDescendants().OfType<ListBox>().ToArray();
  Test(actions.Children.Last().IsEnabled&&summaryLists.Length==2&&summaryLists[0].ItemCount==3&&summaryLists[1].ItemCount==1,"folder summary");
  summaryLists[0].SelectedIndex=2;
  Test(summaryLists[1].ItemsSource.Cast<string>().Single()=="child.ARW","folder details");
  Dismiss();
  var collision=FolderMerge.Scan(new[]{one},output,true,true);
  ReviewMerge(collision,output,true,Dismiss);
  await Capture("merge-conflict");
  Test(!actions.Children.Last().IsEnabled&&panel.GetVisualDescendants().OfType<ListBox>().Last().ItemCount==collision.Plan.Errors.Count,"merge conflict list");
  Dismiss();
  ChooseMerge(new List<string>{one});
  var pickerPanel=panel;
  Click(panel.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="MergeToRoot"));
  Test(panel==pickerPanel&&panel.GetVisualDescendants().OfType<CheckBox>().First().IsChecked==true&&actions.Children.Last().IsEnabled&&File.Exists(deepRaw),"source root shortcut waits for preview");
  Dismiss();
  Click(buttons["restore"]);Test(overlay!=null&&!actions.Children.Last().IsEnabled,"merge picker requires folders");await Capture("merge");Dismiss();
  {
   // The generated JPEG has no EXIF preview. Cover both fallback decoding and the filename gate.
   var burst=Directory.CreateDirectory(Path.Combine(dir,"sequence")).FullName;
   void SeedImage(string name,SkiaSharp.SKColor color){
    using var src=new SkiaSharp.SKBitmap(160,120);
    src.Erase(color);
    using var encoded=src.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg,90);
    File.WriteAllBytes(Path.Combine(burst,name+".jpg"),encoded.ToArray());
   }
   SeedImage("CAM_009",SkiaSharp.SKColors.Red);SeedImage("CAM_010",SkiaSharp.SKColors.Blue);
   SeedImage("CAM_011",SkiaSharp.SKColors.Red);SeedImage("CAM_016",SkiaSharp.SKColors.Red);
   SeedImage("OTHER_012",SkiaSharp.SKColors.Red);
   File.WriteAllBytes(Path.Combine(burst,"CAM_012.jpg"),new byte[]{255,216,255,225,0,40,0,1});
   var pics=Album.Scan(burst,burst).Pics;
   {
    var memory=new FramePool();memory.Configure(3);
    var largeArea=new PixelSize(2400,2160);
    memory.Keep(2560,pics[0],null,new[]{orig},largeArea);
    var reading=memory.Get(orig,2560,CancellationToken.None,true);
    memory.Keep(2560,orig,null,Array.Empty<Photo>(),largeArea);
    var promoted=memory.Get(orig,2560,CancellationToken.None);
    var sharp=await promoted;
    Test(sharp!=null&&ReferenceEquals(sharp,await reading)&&memory.Cancelled==0,"promote a prefetch without restarting it");
    Test(sharp.Image.PixelSize.Width==1912&&sharp.Fits(2560,largeArea),"large view gets native detail on first paint");
    memory.Keep(1600,orig,null,Array.Empty<Photo>(),new PixelSize(960,540));
    Test(ReferenceEquals(sharp,await memory.Get(orig,1600,CancellationToken.None)),"smaller view reuses the sharper cached frame");
    var originalFromFit=await memory.Get(orig,0,CancellationToken.None);
    Test(ReferenceEquals(originalFromFit,sharp),"native preview doubles as the original");
    var obsolete=memory.Get(del,1600,CancellationToken.None,true);
    bool finished=obsolete.IsCompleted;
    memory.Keep(1600,orig,null,Array.Empty<Photo>());
    Test(finished||await obsolete==null&&memory.Cancelled==1,"obsolete prefetch cancelled or completed before navigation");
    Test(await memory.Get(del,1600,CancellationToken.None)!=null,"cancelled frame can be requested again");
    var revised=new Photo{J=orig.J,Key=orig.Key+"|changed"};
    Test(!ReferenceEquals(sharp,await memory.Get(revised,1600,CancellationToken.None)),"changed photo identity cannot reuse the old preview");
   }
   var found=await Task.Run(()=>Similarity.Find(pics,CancellationToken.None,(_,_)=>{}));
   Test(found.Groups.Count==1&&found.Groups[0].Select(p=>p.Name).SequenceEqual(new[]{"CAM_009.jpg","CAM_011.jpg"}),"dHash and color reject unrelated adjacent image");
   Test(found.Skipped==1&&found.Decoded==4,"corrupt image skipped and different prefix excluded");
   Test(Similarity.Sequence("image.jpg")==null&&Similarity.Sequence("IMG_1234567891234567891234567.JPG")==null,"filename bounds");
   Test(Embedded.Preview(Path.Combine(burst,"CAM_012.jpg"),true,out _)==null,"truncated EXIF handled");
   using var stop=new CancellationTokenSource();stop.Cancel();
   bool stopped=false;try{Similarity.Find(pics,stop.Token,(_,_)=>{});}catch(OperationCanceledException){stopped=true;}
   Test(stopped,"cancel similarity");
   await Open(burst,burst);await Similar();
   Test(grid&&InSeries&&s.Visible.Count==2&&s.Album.Pics.All(p=>p.Mark==0),"sets are non-destructive");
   await Capture("bursts");
   var compareButton=gallery.GetVisualDescendants().OfType<Button>().First(b=>b.Content as string==(English?"Compare":"对比"));
   Click(compareButton);await Wait(()=>picture.Source!=null&&reference.Source!=null);
   Test(pin.Name=="CAM_009.jpg"&&s.Current.Name=="CAM_011.jpg","compare set directly");
   KeyPress(Key.Tab);Test(pin.Name=="CAM_011.jpg"&&s.Current.Name=="CAM_009.jpg","swap active photo");
   KeyPress(Key.D1);Test(s.Visible[0].Mark==1&&s.Visible[1].Mark==0,"mark only active side");
   KeyPress(Key.Z);Test(s.Current.Mark==0&&InSeries,"undo keeps group");
   ExitSeries();Test(s.Visible.Count==6&&s.Filter==0,"leave similar sets");
   Width=960;Height=590;await Capture("small");
   var edge=catButtons.Last().TranslatePoint(new Point(0,catButtons.Last().Bounds.Height),this);
   Test(edge?.Y<=buttons["remove"].TranslatePoint(default,this)?.Y,"all ten categories at minimum height");
   Overview();await Wait(()=>gallery.Content!=null);
   var multi=OperatingSystem.IsMacOS()?KeyModifiers.Meta:KeyModifiers.Control;
   Selection(0,multi);Selection(2,KeyModifiers.Shift);
   Test(selected.Count==3&&overview,"range select in overview");
   Mark(1);Test(s.Visible.Take(3).All(p=>p.Mark==1)&&s.Undo.Count==1&&selected.Count==0,"batch mark is one undo");
   Test(progress.Text.Contains("3 / 6")&&progress.Text.Contains("50%")&&meter.Value==50,"progress counts only");
   s.Position=0;HandleKey(this,new KeyEventArgs{Key=Key.Down,KeyModifiers=multi,RoutedEvent=KeyDownEvent});Test(s.Position==3,"skip marked photos");
   Undo();Test(s.Visible.All(p=>p.Mark==0),"undo entire batch");
   HandleKey(this,new KeyEventArgs{Key=Key.A,KeyModifiers=multi,RoutedEvent=KeyDownEvent});
   Test(selected.Count==6,"select all in view");
   Back();Test(selected.Count==0&&overview,"escape clears selection first");
   Overview();GridMode();Selection(0,KeyModifiers.Control);filter.SelectedIndex=Prefs.Unmarked;
   Test(selected.Count==0&&s.Filter==Prefs.Unmarked,"filter clears selection");
   filter.SelectedIndex=0;GridMode();Compare();
   await Wait(()=>picture.Source!=null&&reference.Source!=null);
   ToggleLens();PointLens(picture,new Point(picture.Width*.5,picture.Height*.5));
   await Wait(()=>originals.Count==2);
   Test(magnifiers.All(l=>l.IsVisible)&&magnified[0].Source==reference.Source&&magnified[1].Source==picture.Source,"loupe uses both originals");
   Back();Test(!loupe&&magnifiers.All(l=>!l.IsVisible),"escape closes loupe");Compare();
   Full();Test(fullscreen&&!side.IsVisible&&!thumbPane.IsVisible&&!chrome.IsVisible,"focus hides controls");
   if(OperatingSystem.IsMacOS()){
    // AppKit changes Spaces asynchronously. Do not ask it to resize during the transition.
    await Task.Delay(1400);await Wait(()=>WindowState==WindowState.FullScreen);
   }
   Back();Test(!fullscreen&&side.IsVisible&&thumbPane.IsVisible,"focus exit restores layout");
   if(OperatingSystem.IsMacOS()){
    await Task.Delay(1400);await Wait(()=>WindowState==WindowState.Normal);
    Width=960;Height=590;
    // Leave room for the taller CJK toolbar on a 1024 x 768 virtual desktop.
    thumbPane.Width=130;
    await Wait(()=>Bounds.Height<=595);
   }
   Test(Budget.Detect(2,32L<<30)==1&&Budget.Detect(16,4L<<30)==1&&Budget.Detect(4,8L<<30)==2&&Budget.Detect(12,32L<<30)==3,"automatic performance budgets");
   Test(CsvRows().Length==7&&CsvCell("=1+1").Contains("'="),"CSV row count and formula escaping");
   var xmp=Path.Combine(safe,"abc.JPG.xmp");var video=Path.Combine(safe,"abc.mp4");
   File.WriteAllText(xmp,"edits");File.WriteAllText(video,"sample");
   item.Mark=3;Test(Plan.Make(new[]{item},new Prefs()).Ops.Count==2,"companions off by default");
   var attached=Plan.Make(new[]{item},new Prefs(),true);
   Test(attached.Ops.Count==4&&attached.Ops.Count(x=>x.Extra)==2,"matching XMP and video");
   using(var cancel=new TransferControl()){
    cancel.Pause(true);var check=Task.Run(cancel.Check);await Task.Delay(50);
    Test(!check.IsCompleted,"pause holds work");cancel.Pause(false);await check;
    bool cancelled=false;
    try{attached.Run(Path.Combine(dir,"cancel.xml"),k=>cancel.Cancel(),false,cancel);}catch(OperationCanceledException){cancelled=true;}
    Test(cancelled&&attached.Ops.All(x=>File.Exists(x.From)&&!File.Exists(x.To)),"cancel after first move reverses batch");
   }
   var changedExtra=Plan.Make(new[]{item},new Prefs(),true);
   File.AppendAllText(video,"update");failed=false;
   try{changedExtra.Run(Path.Combine(dir,"edited-extra.xml"),_=>{});}catch(IOException){failed=true;}
   Test(failed&&changedExtra.Ops.All(x=>File.Exists(x.From)&&!File.Exists(x.To)),"edited companion stops entire group");
   attached=Plan.Make(new[]{item},new Prefs(),true);
   var partial=Path.Combine(s.Folder,"batch-101.xml");
   attached.Run(partial,_=>{});
   File.WriteAllBytes(partial+".done",new byte[]{1,1,1});File.WriteAllText(partial+".pending","1");
   History();Test(panel.Children.OfType<Button>().Any(),"interrupted batch appears in history");Dismiss();
   Plan.Restore(partial);
   Test(attached.Ops.All(x=>File.Exists(x.From)&&!File.Exists(x.To))&&!Plan.Interrupted(partial),"recover rename before commit record");
   item.Mark=4;var collisionPlan=Plan.Make(new[]{item},new Prefs());
   string conflictLog=Path.Combine(dir,"restore-collision.xml");
   collisionPlan.Run(conflictLog,_=>{});File.WriteAllText(item.J,"new file");
   failed=false;try{Plan.Restore(conflictLog);}catch(IOException){failed=true;}
   Test(failed&&collisionPlan.Ops.All(o=>File.Exists(o.To))&&File.ReadAllText(item.J)=="new file","whole restore preflight before any changes");
   File.Delete(item.J);Plan.Restore(conflictLog);
   Test(File.Exists(item.R)&&File.ReadAllText(item.J)=="one","retry after conflict");
   Test(StripCapacity(404,116)==7&&StripCapacity(563,116)==8,"small desktop gains a preview at the default strip width");
   var scrollDir=Directory.CreateDirectory(Path.Combine(dir,"scroll")).FullName;
   for(int i=0;i<32;i++)File.Copy(orig.J,Path.Combine(scrollDir,$"IMG_{i:D3}.jpg"));
   await Open(scrollDir,scrollDir);await Wait(()=>picture.Source!=null&&stripSlots>0);
   await Capture("strip-small");
   int small=stripSlots;double shortHeight=thumbPane.Bounds.Height;
   stripScroll.Value=10;
   Test(stripStart==10&&s.Position==0&&strip.Children[0].Tag==s.Visible[10],"scroll thumbnails without changing main image");
   Click((Button)strip.Children[1]);Test(s.Position==11,"select after scrolling");
   Width=OperatingSystem.IsMacOS()?1000:1240;Height=OperatingSystem.IsMacOS()?656:940;
   await Wait(()=>thumbPane.Bounds.Height>shortHeight);
   await Capture("strip-large");
   File.AppendAllText(Path.Combine(dir,"checks.txt"),$"Strip height {shortHeight} -> {thumbPane.Bounds.Height}, slots {small} -> {stripSlots}\n");
   Test(stripSlots>small&&strip.Children.Count==stripSlots&&strip.Children.OfType<Button>().Any(b=>b.Tag==s.Current),"resize adds previews and keeps current");
   if(OperatingSystem.IsMacOS()){
    int withTools=stripSlots;Fold(true);await Wait(()=>stripSlots>withTools);
    Test(strip.Children.Count==stripSlots&&strip.Children.OfType<Button>().Any(b=>b.Tag==s.Current),"hiding tools expands the strip");
    Fold(true);await Wait(()=>stripSlots==withTools);
   }
   if(OperatingSystem.IsWindows()){
    Test(resizeEdges.Count==8&&resizeEdges.All(e=>e.IsVisible),"all window edges enabled");
    Maximize();await Task.Delay(450);await Capture("maximized");
    Test(!resizeEdges.Any(e=>e.IsVisible)&&stripSlots==StripCapacity(thumbPane.Bounds.Height,thumbPane.Width),"maximized strip fits window");
    File.AppendAllText(Path.Combine(dir,"layout.txt"),$"compact {small} maximized {stripSlots} height {thumbPane.Bounds.Height}");
    Maximize();
   }
  }
  var lastShot=s.Current;KeyPress(Key.D0);
  Close();Test(exitLayer!=null,"close prompts for pending work");
  Click(exitLayer.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="SaveAndExit"));
  Test(approvedExit&&!IsVisible&&File.Exists(lastShot.J)&&Store.Read<ProgressData>(Path.Combine(s.Folder,"progress.xml")).Picks.Any(x=>x.Key==lastShot.Key&&x.Mark==10),"confirm saves marks without moving files");
  var journalPath=Path.Combine(s.Folder,"batch-keep.xml");
  Store.Save(journalPath,new Journal());
  var protectedFiles=Directory.EnumerateFiles(dir,"progress.xml",SearchOption.AllDirectories)
   .Where(f=>Path.GetDirectoryName(f)!=s.Folder).Append(journalPath).Append(lastShot.J).ToDictionary(f=>f,f=>Plan.Hash(f));
  var reopened=new MainWindow(new Session(dir)){ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,Position=new PixelPoint(-4800,0)};
  reopened.Show();await Task.Delay(160);
  Test(reopened.resumeJpegPath.Text==s.Config.J&&!reopened.resumeRawPath.IsVisible,"saved directory shown in full after restart");
  Click(reopened.resume);await Wait(()=>reopened.s.Opened&&!reopened.busy&&reopened.picture.Source!=null);
  Test(reopened.s.Album.Pics.Single(x=>x.Mark==10).Key==lastShot.Key,"saved mark recovered on restart");
  reopened.s.Position=reopened.s.Album.Pics.FindLastIndex(x=>x.Mark==0);reopened.Mark(-1);
  reopened.Close();await Task.Delay(180);
  var discard=reopened.exitLayer.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="DiscardAndExit");
  Click(discard);
  var after=new Session(dir);
  Test(reopened.approvedExit&&!reopened.IsVisible&&after.Config.J==s.Config.J&&after.Config.R==s.Config.R,"discard closes and retains last folders");
  await after.Load(after.Config.J,after.Config.R);
  Test(after.Album.Pics.Count==32&&after.Album.Pics.All(p=>p.Mark==0)&&after.Position==0,"discard clears saved picks, rejects and last position");
  Test(protectedFiles.Count>2&&protectedFiles.All(kv=>File.Exists(kv.Key)&&Plan.Hash(kv.Key)==kv.Value),"discard leaves originals, journals and other albums intact");
  File.AppendAllText(Path.Combine(dir,"checks.txt"),"TOTAL"+n+"\n");
 }
}


