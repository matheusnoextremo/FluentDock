using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

namespace FluentDock {
 // This is our own launcher area. It does not host, crop, or automate Explorer's tray.
 public static class BackgroundApps {
  static DateTime refreshed=DateTime.MinValue;
  static List<Shortcut> cached=new List<Shortcut>();
  [DllImport("shell32.dll")]static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr token,out IntPtr path);
  static string ExpandPath(string value){
   if(string.IsNullOrEmpty(value))return "";value=Environment.ExpandEnvironmentVariables(value);
   int end=value.IndexOf('}');Guid id;
   if(value.StartsWith("{")&&end>0&&Guid.TryParse(value.Substring(0,end+1),out id)){
    IntPtr path;int result=SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out path);
    if(result==0&&path!=IntPtr.Zero)try{return Path.Combine(Marshal.PtrToStringUni(path),value.Substring(end+1).TrimStart('\\'));}finally{Marshal.FreeCoTaskMem(path);}
   }
   return value;
  }
  internal static bool DuplicateNetworkIcon(string path,string title){string key=ShellBridge.AppKey(path??"");string text=(title??"").ToLowerInvariant();return (key=="explorer"||key=="networkux"||key=="networkuxbroker")&&(text.Contains("rede")||text.Contains("internet")||text.Contains("network"));}
  public static List<Shortcut> Current(){
   if(TrayBridge.Current().Length>0){var native=TrayBridge.Current().Where(i=>!DuplicateNetworkIcon(i.Path,i.Title)).Select(i=>new Shortcut{Name=i.Title.Replace("\r"," ").Replace("\n"," "),Target=i.Path,IconPath=i.Path,Key=ShellBridge.AppKey(i.Path),NativeIconId=i.Id}).ToList();return native;}if((DateTime.UtcNow-refreshed).TotalSeconds<4)return cached;refreshed=DateTime.UtcNow;
   var live=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var process in Process.GetProcesses())using(process){try{var path=ShellBridge.ProcessPath((uint)process.Id);if(!string.IsNullOrEmpty(path))live.Add(path);}catch{}}
   var result=new List<Shortcut>();
   try{using(var root=Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings")){
    if(root!=null)foreach(string name in root.GetSubKeyNames())using(var entry=root.OpenSubKey(name)){
     string path=ExpandPath(entry.GetValue("ExecutablePath","") as string),key=ShellBridge.AppKey(path);
     if(!live.Contains(path)||!File.Exists(path)||key=="fluentdock"||key=="explorer"||key=="monotificationux"||key=="nvdisplay.container"||result.Any(a=>a.Key==key))continue;
     result.Add(new Shortcut{Name=ShellBridge.ExecutableName(path),Target=path,IconPath=path,Key=key});
    }
   }}catch{}
   cached=result.OrderBy(a=>a.Name,StringComparer.CurrentCultureIgnoreCase).ToList();return cached;
  }
 }
 public partial class Dock {
  ContextMenu windowPicker,dockMenu;
  void NativeContext(Shortcut app){CloseSystemPanel();CloseWindowPreviews();if(dockMenu!=null)dockMenu.IsOpen=false;Dispatcher.BeginInvoke(new Action(()=>{if(!TrayBridge.OpenContext(app.NativeIconId))MessageBox.Show("Este ícone ainda não forneceu um menu de notificação. Aguarde o aplicativo registrar o ícone novamente.","FluentDock");}));}
  void AttachNativeContext(UIElement target,Shortcut app){target.PreviewMouseRightButtonUp+=(s,e)=>{e.Handled=true;NativeContext(app);};}
  void OpenDockMenu(ContextMenu menu){menu.StaysOpen=false;CloseWindowPreviews();var anchor=menu.PlacementTarget as FrameworkElement;if(ConsumePanelDismiss(anchor))return;CloseSystemPanel();if(dockMenu!=null&&dockMenu.IsOpen){bool same=dockMenu.PlacementTarget==menu.PlacementTarget;dockMenu.Tag=true;dockMenu.IsOpen=false;if(same)return;}dockMenu=menu;ObservePanelClose(menu,ContextMenu.IsOpenProperty,anchor,null);dockMenu.IsOpen=true;}
  string backgroundSignature="";
  string MonitorLabel(IntPtr hwnd){var bounds=ShellBridge.MonitorBounds(hwnd);var screens=System.Windows.Forms.Screen.AllScreens.OrderByDescending(s=>s.Primary).ThenBy(s=>s.Bounds.Left).ToArray();int index=Array.FindIndex(screens,s=>s.Bounds.Left==bounds.Left&&s.Bounds.Top==bounds.Top);return index<0?"Monitor":"Monitor "+(index+1);}
  void AddWindowChoices(ContextMenu menu,List<OpenWindow> windows){
   foreach(var window in windows){var selected=window;var item=new MenuItem{Header=selected.Title+"  ·  "+MonitorLabel(selected.Handle),MaxWidth=520,ToolTip=DarkTip(selected.Title)};
    var source=ShellBridge.WindowIcon(selected)??ShellBridge.FileIcon(selected.Path);if(source!=null)item.Icon=new Image{Source=source,Width=20,Height=20,Stretch=Stretch.Uniform};
    item.Click+=(s,e)=>ShellBridge.Activate(selected);menu.Items.Add(item);
   }
  }
  ContextMenu BuildWindowPicker(List<OpenWindow> windows){var menu=new ContextMenu{Placement=PlacementMode.Top,VerticalOffset=8};VisualTheme.Apply(menu);menu.Items.Add(new MenuItem{Header="Escolha uma janela ("+windows.Count+")",IsEnabled=false});AddWindowChoices(menu,windows);return menu;}
  void ShowWindowPicker(Button anchor,List<OpenWindow> windows){CloseWindowPreviews();if(windowPicker!=null&&windowPicker.IsOpen){windowPicker.IsOpen=false;return;}windowPicker=BuildWindowPicker(windows.Where(w=>ShellBridge.IsWindow(w.Handle)).ToList());windowPicker.PlacementTarget=anchor!=null?(UIElement)anchor:shell;windowPicker.IsOpen=true;}
  void OpenBackground(Shortcut app,Button anchor){var windows=ShellBridge.Windows().Where(w=>w.Key==app.Key).ToList();if(windows.Count>1)ShowWindowPicker(anchor,windows);else if(windows.Count==1)ShellBridge.Activate(windows[0]);else if(app.Key=="securityhealthsystray")Launch("windowsdefender:");else if(app.Key=="fluentflyout")Launch(@"shell:AppsFolder\unchihugo.FluentFlyout_69b7b6qge1ahj!App");else Launch(app.Target);}
  ImageSource BackgroundIcon(Shortcut app){var brand=ShellIcons.RuntimePackageIcon(app.Target);if(brand!=null)return brand;var native=TrayBridge.Find(app.NativeIconId);if(native!=null&&native.Image!=null)return native.Image;ImageSource source;if(!icons.TryGetValue(app.Target??"",out source)){source=ShellIcons.PackageIcon(app.Target)??ShellBridge.FileIcon(app.Target);if(source!=null&&!string.IsNullOrEmpty(app.Target))icons[app.Target]=source;}return source;}
  Border BuildTrayGrid(List<Shortcut> apps,Action<Shortcut> open){
   int columns=Math.Min(4,Math.Max(1,apps.Count));
   var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=columns,Width=columns*30,Margin=new Thickness(6)};
   foreach(var app in apps){var selected=app;var source=BackgroundIcon(app);var image=source!=null?(object)new Image{Source=source,Width=18,Height=18,Stretch=Stretch.Uniform,SnapsToDevicePixels=true}:Glyph("\uE8A5",18);
    var button=MakeButton(image,app.Name,()=>open(selected));button.Width=28;button.Height=28;button.Margin=new Thickness(1);button.Padding=new Thickness(0);System.Windows.Automation.AutomationProperties.SetName(button,app.Name);RenderOptions.SetBitmapScalingMode(button,BitmapScalingMode.HighQuality);AttachNativeContext(button,selected);AttachTrayDrag(button,selected,true);grid.Children.Add(button);
   }
   var border=new Border{CornerRadius=new CornerRadius(10),Background=new SolidColorBrush(Color.FromArgb(250,29,37,49)),BorderBrush=new SolidColorBrush(Color.FromArgb(65,165,184,208)),BorderThickness=new Thickness(1),Child=new ScrollViewer{Content=grid,MaxHeight=180,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}};
   AttachTrayDrop(border,true);if(apps.Count==0)grid.Children.Add(new TextBlock{Text="Arraste um ícone para cá",FontSize=10,Foreground=Brushes.LightGray,TextWrapping=TextWrapping.Wrap,Width=100,Margin=new Thickness(4)});if(apps.Count==0)grid.Width=112;VisualTheme.Apply(border);return border;
  }
  void ToggleTrayGrid(Button anchor){
   CloseWindowPreviews();if(ConsumePanelDismiss(anchor))return;
   if(systemPanel!=null&&systemPanel.IsOpen&&systemPanel.PlacementTarget==anchor){CloseSystemPanel();return;}
   CloseSystemPanel();if(dockMenu!=null)dockMenu.IsOpen=false;if(windowPicker!=null)windowPicker.IsOpen=false;
   var apps=TrayItems(prefs,BackgroundApps.Current(),true);
   var panel=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Top,VerticalOffset=6,AllowsTransparency=true,StaysOpen=draggingApp,Child=BuildTrayGrid(apps,app=>{CloseSystemPanel();OpenBackground(app,anchor);})};
   systemPanel=panel;trayGridOpen=true;ObservePanelClose(panel,Popup.IsOpenProperty,anchor,()=>trayGridOpen=false);panel.IsOpen=true;
  }
  static void CheckTrayAppearance(){
   if(!BackgroundApps.DuplicateNetworkIcon(@"C:\Windows\explorer.exe","Rede — Acesso à Internet")||!BackgroundApps.DuplicateNetworkIcon(@"C:\Windows\explorer.exe","Network — Internet access")||BackgroundApps.DuplicateNetworkIcon(@"C:\Apps\vpnui.exe","Rede VPN")||BackgroundApps.DuplicateNetworkIcon(@"C:\Apps\LigaHub.exe","LigaHub"))throw new InvalidOperationException("Filtro da rede duplicada incorreto.");
   var process=System.Diagnostics.Process.GetProcessesByName("LigaHub").FirstOrDefault();
   if(process==null)throw new InvalidOperationException("LigaHub não está aberto para conferir a marca.");
   using(process){var path=ShellBridge.ProcessPath((uint)process.Id);var image=ShellIcons.RuntimePackageIcon(path) as System.Windows.Media.Imaging.BitmapSource;if(image==null)throw new InvalidOperationException("Marca do pacote não encontrada para o runtime.");
    var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));using(var file=System.IO.File.Create(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tray-brand-preview.png")))encoder.Save(file);
    System.IO.File.WriteAllText(System.IO.Path.Combine(Home,"tray-appearance-check.txt"),"Rede duplicada filtrada, VPN preservada e logo oficial do pacote resolvida para o runtime do LigaHub: "+image.PixelWidth+"x"+image.PixelHeight+".");
   }
  }
  static void CheckTrayGrid(){PopupOutsideClick.Check();
   var dock=new Dock(true,new Preferences());try{
    var samples=Enumerable.Range(0,9).Select(i=>new Shortcut{Name="Aplicativo "+i,Target=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")}).ToList();
    int opened=0;var border=dock.BuildTrayGrid(samples,app=>opened++);var scroll=(ScrollViewer)border.Child;var grid=(System.Windows.Controls.Primitives.UniformGrid)scroll.Content;
    border.Measure(new Size(500,500));border.Arrange(new Rect(0,0,border.DesiredSize.Width,border.DesiredSize.Height));border.UpdateLayout();
    if(grid.Columns!=4||grid.Children.Count!=9||border.ActualWidth>140||border.ActualHeight>110)throw new InvalidOperationException("Grade de ícones com tamanho incorreto.");
    foreach(Button button in grid.Children){var image=button.Content as Image;if(image==null||image.Source==null||button.ToolTip==null)throw new InvalidOperationException("Ícone ou nome acessível ausente na grade.");}
    ((Button)grid.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(opened!=1)throw new InvalidOperationException("Clique no ícone não selecionou o aplicativo.");
    if(!PopupOutsideClick.Contains(-1920,100,-1700,300,-1800,200)||PopupOutsideClick.Contains(-1920,100,-1700,300,-1700,200)||PopupOutsideClick.Contains(1920,100,2200,300,1900,200))throw new InvalidOperationException("Limites do painel incorretos entre monitores.");
    System.IO.File.WriteAllText(System.IO.Path.Combine(Home,"tray-grid-check.txt"),"Grade com 9 ícones, 4 colunas compactas, imagens, nomes no hover, ação de clique, limites entre monitores, registro/remoção do observador e fechamento único por coordenada externa verificados.");
   }finally{dock.Close();}
  }
  void AddOwnSystemArea(){
   var apps=BackgroundApps.Current();
   var separator=new Border{Width=1,Height=22,Margin=new Thickness(6,0,6,0),Background=new SolidColorBrush(Color.FromArgb(45,160,160,160))};row.Children.Add(separator);
   trayStrip=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.Transparent};if(prefs.TrayIconsEnabled){AttachTrayDrop(trayStrip,false);PopulateTrayStrip();row.Children.Add(trayStrip);}
   bool connected=System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();Button network=null;network=MakeButton(Glyph(connected?"\uE839":"\uEB55",16),connected?"Rede conectada · Configurações":"Sem conexão · Configurações",()=>ShowNetworkPanel(network));network.Width=28;row.Children.Add(network);
   Button sound=null;sound=MakeButton(Glyph("\uE767",17),"Mixer de volume",()=>ShowVolumePanel(sound));sound.Width=28;row.Children.Add(sound);
   var power=System.Windows.Forms.SystemInformation.PowerStatus;if(power.BatteryChargeStatus!=System.Windows.Forms.BatteryChargeStatus.NoSystemBattery&&power.BatteryLifePercent>=0){var battery=MakeButton(Glyph("\uE83F",17),"Bateria "+(int)(power.BatteryLifePercent*100)+"%",()=>Launch("ms-settings:batterysaver"));battery.Width=28;row.Children.Add(battery);}
  }
  MenuItem MonitorMenu(){var item=new MenuItem{Header="Exibir barra em"};var all=new MenuItem{Header="Todos os monitores",IsCheckable=true,IsChecked=prefs.AllMonitors};all.Click+=(s,e)=>SelectDisplayMode(true,null);item.Items.Add(all);int i=0;foreach(var screen in System.Windows.Forms.Screen.AllScreens.OrderByDescending(s=>s.Primary).ThenBy(s=>s.Bounds.Left)){var selected=screen;var choice=new MenuItem{Header="Monitor "+(++i)+(screen.Primary?" · Principal":" · Secundário"),IsCheckable=true,IsChecked=!prefs.AllMonitors&&prefs.MonitorDevice==screen.DeviceName};choice.Click+=(s,e)=>SelectDisplayMode(false,selected.DeviceName);item.Items.Add(choice);}return item;}
 }
}
