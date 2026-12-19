global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Controls.Primitives;
global using Avalonia.Input;
global using Avalonia.Layout;
global using Avalonia.Media;
global using Avalonia.Threading;
global using Avalonia.Platform.Storage;
global using Avalonia.Interactivity;
global using System.Diagnostics;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

sealed class Program:Application{
 public static string TestPath;
 public static bool EndingTests {get;private set;}
 static string benchmark;
 public static string Home=>TestPath??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PhotoSelectCross");
 [STAThread] public static int Main(string[] args){
  if(args.Length==4&&args[0]=="--bench"&&Path.IsPathFullyQualified(args[1])&&Path.IsPathFullyQualified(args[2])){
   TestPath=Path.Combine(args[1],"run-"+Guid.NewGuid().ToString("N"));
   benchmark=args[2];System.Globalization.CultureInfo.CurrentUICulture=new System.Globalization.CultureInfo(args[3]);
  }
  if(args.Length is 2 or 3&&args[0]=="--verify"&&Path.IsPathFullyQualified(args[1])){
   TestPath=Path.Combine(args[1],"run-"+Guid.NewGuid().ToString("N"));
   if(args.Length==3)System.Globalization.CultureInfo.CurrentUICulture=new System.Globalization.CultureInfo(args[2]);
  }
  Directory.CreateDirectory(Home);
  try{return AppBuilder.Configure<Program>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);}
  catch(Exception ex){File.WriteAllText(Path.Combine(Home,"startup.log"),ex.ToString());return 1;}
 }
 public override void Initialize(){
  Styles.Add(new FluentTheme());RequestedThemeVariant=ThemeVariant.Dark;
  Styles.Add(new Style(x=>x.OfType<Button>()){Setters={
   new Setter(TemplatedControl.CornerRadiusProperty,new CornerRadius(6)),
   new Setter(TemplatedControl.BorderThicknessProperty,new Thickness(0)),
   new Setter(InputElement.FocusableProperty,false)}});
 }
 public override void OnFrameworkInitializationCompleted(){
  if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life){
   var win=new MainWindow(new Session(Home));life.MainWindow=win;
   if(TestPath!=null){
    life.ShutdownMode=ShutdownMode.OnExplicitShutdown;
    win.ShowInTaskbar=false;win.WindowStartupLocation=WindowStartupLocation.Manual;win.Position=new PixelPoint(-4800,0);
    win.Opened+=async delegate{
     int result=0;
     try{await Task.Delay(250);if(benchmark!=null)await win.Benchmark(benchmark,TestPath);else await win.Verify(TestPath);}
     catch(Exception e){result=1;File.AppendAllText(Path.Combine(Home,"checks.txt"),e+Environment.NewLine);}
     EndingTests=true;life.Shutdown(result);
    };
   }
  }
  base.OnFrameworkInitializationCompleted();
 }
}
