sealed class Session {
 public readonly string Home;
 public Prefs Config;
 public Album Album=new();
 public List<Photo> Visible=new();
 public Photo Current=>Visible.Count==0?null:Visible[Position];
 public int Position,Filter,Recent=1;
 public string Folder="";
 public bool Edited {get;private set;}
 public bool NeedsConfirmation=>Edited||Album.Pics.Any(p=>p.Mark!=0);
 public bool Opened=>Folder.Length>0;
 public Stack<(Photo Item,int Before)[]> Undo=new();
 public Session(string home){
  Home=home;Directory.CreateDirectory(Home);
  Config=Store.Read<Prefs>(Path.Combine(Home,"options.xml"));Language.Apply(Config.UiLanguage);
  Config.Upgrade();
  Config.Groups=Prefs.LocalizeGroups(Config.Groups,English);
  Config.Validate();
 }
 public void WriteSettings()=>Store.Save(Path.Combine(Home,"options.xml"),Config);
 public void Save(){
  if(!Opened)return;
  var state=new ProgressData{Current=Current?.Key,Picks=Album.Pics.Where(p=>p.Mark!=0).Select(p=>new Pick{Key=p.Key,Mark=p.Mark}).ToList()};
  Store.Save(Path.Combine(Folder,"progress.xml"),state);
 }
 public void DiscardProgress(){
  // Every mark is auto-saved. Replace just this album's snapshot, leaving journals intact.
  if(Opened)Store.Save(Path.Combine(Folder,"progress.xml"),new ProgressData());
 }
 public async Task Load(string j,string r){
  j=Path.TrimEndingDirectorySeparator(Path.GetFullPath(j));r=Path.TrimEndingDirectorySeparator(Path.GetFullPath(r));Save();
  string id=j+"|"+r;
  var dir=Path.Combine(Home,Store.Id(OperatingSystem.IsWindows()?id.ToUpperInvariant():id));
  var album=await Task.Run(()=>Album.Scan(j,r));
  Directory.CreateDirectory(dir);
  var saved=Store.Read<ProgressData>(Path.Combine(dir,"progress.xml"));
  var marks=saved.Picks.ToDictionary(t=>t.Key,t=>t.Mark);
  foreach(var x in album.Pics)if(marks.TryGetValue(x.Key,out int m)&&m>=-1&&m<=Prefs.GroupCount)x.Mark=m;
  Undo.Clear();Album=album;Folder=dir;Config.J=j;Config.R=r;WriteSettings();
  SetFilter(0,album.Pics.FirstOrDefault(p=>p.Key==saved.Current));
 }
 bool Matches(Photo p)=>Filter switch{-1 or 0=>true,Prefs.Unmarked=>p.Mark==0,Prefs.Rejected=>p.Mark==-1,Prefs.Picked=>p.Mark>0,_=>p.Mark==Filter};
 public void SetFilter(int mode,Photo keep=null){
  Filter=mode;Visible=mode==0?Album.Pics:Album.Pics.Where(Matches).ToList();Position=keep==null?0:Math.Max(0,Visible.IndexOf(keep));
 }
 public void Go(int delta)=>Position=Math.Clamp(Position+delta,0,Math.Max(0,Visible.Count-1));
 public void Mark(int mark){
  var p=Current;if(p==null)return;
  if(mark>0)Recent=mark;
  if(mark!=p.Mark){Edited=true;Undo.Push(new[]{(p,p.Mark)});p.Mark=mark;}
  if(!Matches(p)){Visible.RemoveAt(Position);Go(0);}else if(Config.Auto)Go(1);
  Save();
 }
 public void MarkMany(IEnumerable<Photo> photos,int mark){
  var changes=photos.Distinct().Where(p=>p.Mark!=mark).Select(p=>(Item:p,Before:p.Mark)).ToArray();
  if(changes.Length==0)return;
  if(mark>0)Recent=mark;
  Edited=true;Undo.Push(changes);
  foreach(var pair in changes)pair.Item.Mark=mark;
  if(Filter>0){Visible.RemoveAll(p=>!Matches(p));Go(0);}
  Save();
 }
 public void Back(){
  if(!Undo.TryPop(out var changes))return;
  Edited=true;
  foreach(var pair in changes)pair.Item.Mark=pair.Before;
  var first=changes[0].Item;
  if(Filter==-1&&Visible.Contains(first))Position=Visible.IndexOf(first);else SetFilter(Filter>0&&Matches(first)?Filter:0,first);
  Save();
 }
 public string Last=>Opened?Directory.EnumerateFiles(Folder,"batch-*.xml").OrderDescending().FirstOrDefault():null;
 public async Task Execute(Plan plan,List<Photo> selected,bool loose,Action<int> progress,TransferControl control=null){
  if(plan.Ops.Count==0)throw new Exception(L("没有待处理文件"));
  var ids=plan.Ops.Select(o=>o.From).ToHashSet();
  var required=selected.Where(p=>p.Sources().Any(ids.Contains)).Select(p=>p.Key).ToHashSet();
  var j=Config.J;var r=Config.R;
  await Task.Run(()=>{
   var fresh=Album.Scan(j,r);
   required.ExceptWith((loose?fresh.Loose:fresh.Pics).Where(p=>p.Issue=="").Select(p=>p.Key));
   if(required.Count!=0)throw new IOException(L("文件或配对已改变，请重新扫描后再整理。"));
   plan.Run(Path.Combine(Folder,"batch-"+DateTime.UtcNow.Ticks+".xml"),progress,false,control);
  });
  foreach(var p in Album.Pics)if(ids.Contains(p.J))p.Mark=0;
  await Load(j,r);
 }
 public async Task Restore(){
  var file=Last??throw new Exception(L("没有可用的整理记录"));
  await Task.Run(()=>Plan.Restore(file));await Load(Config.J,Config.R);
 }
}
