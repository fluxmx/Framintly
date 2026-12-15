sealed partial class MainWindow {
 readonly NativeMenu macMenu=new();
 bool? macEnglish;
 void MacMenus(){
  if(macEnglish==English)return;
  bool first=macEnglish==null;
  macEnglish=English;
  var main=macMenu;
  main.Items.Clear();
  NativeMenu Group(string label){
   var items=new NativeMenu();
   main.Items.Add(new NativeMenuItem(label){Menu=items});
   return items;
  }
  void Item(NativeMenu menu,string title,Action action,Key key=Key.None){
   var item=new NativeMenuItem(title);
   if(key!=Key.None)item.Gesture=new KeyGesture(key,KeyModifiers.Meta);
   item.Click+=(_,_)=>{if(!busy&&overlay==null)action();};
   menu.Items.Add(item);
  }
  var files=Group(English?"File":"文件");
  Item(files,L("打开目录"),()=>Folders(),Key.O);
  Item(files,L("核对并整理"),()=>_=Run(()=>Review(false)));
  Item(files,English?"Settings…":"设置…",Settings,Key.OemComma);
  Item(files,L("键盘与鼠标"),Bindings);
  var show=Group(English?"View":"视图");
  Item(show,L("网格"),GridMode);
  Item(show,L("对比"),Compare);
  Item(show,L("适应窗口"),()=>Zoom(0),Key.D0);
  Item(show,"100%",()=>Zoom(1),Key.D1);
  Item(show,L("全屏"),Full);
  if(first)NativeMenu.SetMenu(this,main);
 }
}
