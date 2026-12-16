using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace BifrostBar {
 public class Shortcut { public string Name {get;set;} public string Target {get;set;} public string Key {get;set;} public string IconPath {get;set;} public string MatchTitle {get;set;} public string NativeIconId {get;set;} }
 public class Preferences {
  public string Color {get;set;}
  public double Opacity {get;set;}
  public double IconSize {get;set;}
  public bool AlwaysOnTop {get;set;}
  public List<Shortcut> Apps {get;set;}
  public List<string> TrayOrder {get;set;} public List<string> HiddenTrayIcons {get;set;}
  public int SchemaVersion {get;set;}
  public bool FollowWindows {get;set;}
  public bool ShowAppNames {get;set;}
  public string MonitorDevice {get;set;}
  public bool AllMonitors {get;set;}
  public bool QuietStyle {get;set;}
  public bool GlassIcons {get;set;}
  public bool LockKeyAlerts {get;set;} public bool NumLockAlerts {get;set;} public bool ScrollLockAlerts {get;set;} public double LockNoticeSeconds {get;set;} public bool MediaCardEnabled {get;set;} public bool TrayIconsEnabled {get;set;} public bool WindowPreviewsEnabled {get;set;} public bool NativeTrayEnabled {get;set;} public bool AnimateIcons {get;set;}
  public Preferences() {Color="#252535";Opacity=.90;IconSize=28;AlwaysOnTop=false;FollowWindows=true;QuietStyle=true;GlassIcons=true;NativeTrayEnabled=false;AnimateIcons=true;LockKeyAlerts=true;LockNoticeSeconds=1.8;MediaCardEnabled=true;TrayIconsEnabled=true;WindowPreviewsEnabled=true;Apps=new List<Shortcut>();}
 }
 public partial class Dock : Window {
  static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BifrostBar");
  static readonly string Config = Path.Combine(Home, "settings.json");
  static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
  Preferences prefs;
  Border shell;
  StackPanel row;
  Window options;
  TextBlock clock;
  DispatcherTimer timer;
  bool quitting;
  TaskbarReplacement replacement;
  bool previewMode, shellReady, updating;
  bool importPins;
  bool paused;
  System.Windows.Forms.NotifyIcon tray;
  MediaBridge mediaState=new MediaBridge();
  bool refreshingMedia,rebuildPending;
  int refreshCount;
  List<OpenWindow> openWindows=new List<OpenWindow>();
  Dictionary<string,ImageSource> icons=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
  Dictionary<ImageSource,bool> paleIcons=new Dictionary<ImageSource,bool>();
  static System.Threading.Mutex instance;
  static bool diagnostics;
  static bool temporaryMonitor;
  static System.Threading.EventWaitHandle quitSignal;
  int diagnosticTicks;
  IntPtr fullscreenWindow;
  bool positioning;
  System.ComponentModel.PropertyChangedEventHandler systemParametersHandler;
  System.Windows.Forms.Screen SelectedScreen(){return System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==(fixedMonitor??prefs.MonitorDevice))??System.Windows.Forms.Screen.PrimaryScreen;}
  ShellBridge.Rect SelectedBounds(){var r=SelectedScreen().Bounds;return new ShellBridge.Rect(r.Left,r.Top,r.Right,r.Bottom);}
  public Dock(bool preview,Preferences shared=null,string target=null) {
   previewMode=preview;
   Directory.CreateDirectory(Home);
   prefs=shared??Load();prefs.NativeTrayEnabled=false;if(prefs.SchemaVersion<3){prefs.AnimateIcons=true;prefs.SchemaVersion=3;}if(prefs.SchemaVersion<4){prefs.LockKeyAlerts=true;prefs.LockNoticeSeconds=1.8;prefs.MediaCardEnabled=true;prefs.TrayIconsEnabled=true;prefs.WindowPreviewsEnabled=true;prefs.SchemaVersion=4;}prefs.LockNoticeSeconds=Math.Max(1,Math.Min(4,prefs.LockNoticeSeconds));fixedMonitor=target;foreach(var item in prefs.Apps){item.Name=ShellBridge.FriendlyName(item.Name,item.Key??ShellBridge.AppKey(item.Target));if((item.Key??ShellBridge.AppKey(item.Target))=="discord"){var ico=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Discord\app.ico");if(File.Exists(ico))item.IconPath=ico;}}
   Title="BifrostBar";Icon=Branding.Image; WindowStyle=WindowStyle.None; AllowsTransparency=true;
   Background=Brushes.Transparent; ResizeMode=ResizeMode.NoResize; ShowInTaskbar=false;
   SizeToContent=SizeToContent.Manual; Width=SystemParameters.PrimaryScreenWidth; Height=prefs.IconSize+22; Topmost=false; ShowActivated=false; Opacity=0;
   WindowStartupLocation=WindowStartupLocation.Manual;UseLayoutRounding=true;SnapsToDevicePixels=true;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
   var root=new Grid { Margin=new Thickness(6,2,6,2) };
   shell=new OverflowBorder { HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,CornerRadius=new CornerRadius(18), Padding=new Thickness(10,2,10,2), BorderThickness=new Thickness(1), BorderBrush=new SolidColorBrush(Color.FromArgb(30,160,160,160)), Effect=new DropShadowEffect { BlurRadius=12, ShadowDepth=2, Opacity=0.16, Color=Colors.Black } };
   row=new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center,ClipToBounds=false };row.MouseMove+=(s,e)=>{if(ShellBridge.LeftButtonHeld()&&!draggingApp){ResetMagnification();return;}MagnifyAt(e.GetPosition(row).X);};row.MouseLeave+=(s,e)=>ResetMagnification();
   shell.MaxWidth=Math.Max(280,SystemParameters.WorkArea.Width-36);
   shell.Child=new OverflowViewbox { Child=row,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly }; root.Children.Add(shell); Content=root;
   AllowDrop=true;
   DragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(PinDragFormat)?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;};
   Drop+=(s,e)=>{if(e.Data.GetDataPresent(PinDragFormat)){var app=e.Data.GetData(PinDragFormat) as Shortcut;if(app!=null){if(FindPin(prefs.Apps,app)<0)PinProgram(app);if(ReorderPin(prefs.Apps,FindPin(prefs.Apps,app),prefs.Apps.Count))RefreshPinnedLayout();}}e.Handled=true;};
   var menu=new ContextMenu();VisualTheme.Apply(menu);
   Menu(menu,"Personalizar",()=>ShowOptions());
   Menu(menu,"Fixar um programa…",()=>PickApp());
   Menu(menu,"Importar fixados do Windows",()=>ImportWindowsPins());
   Menu(menu,"Barra original e sair",()=>Quit());
   Menu(menu,"Centralizar",()=>CenterDock());
   Menu(menu,"Fechar BifrostBar",()=>Quit());
   shell.ContextMenu=menu;
   SourceInitialized+=(s,e)=> {
    var source=PresentationSource.FromVisual(this) as HwndSource;
    if(source!=null){ShellBridge.ConfigureShellSurface(source.Handle);source.AddHook(WindowMessage);}
   };
   Loaded+=(s,e)=> { if(shellReady)return;shellReady=true;CenterDock();if(!previewMode)Dispatcher.BeginInvoke(new Action(StartShellIntegration),DispatcherPriority.ContextIdle); };
   SizeChanged+=(s,e)=>CenterDock();
   Closed+=(s,e)=> { quitting=true;CloseLockNotice();CloseWindowPreviews();if(dockMenu!=null)dockMenu.IsOpen=false;CloseSystemPanel();if(activeMixer!=null){activeMixer.Dispose();activeMixer=null;}if(systemParametersHandler!=null)SystemParameters.StaticPropertyChanged-=systemParametersHandler; if(timer!=null)timer.Stop();if(replacement!=null)replacement.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();} if(options!=null)options.Close();if(!previewMode&&!changingDisplays&&!closingDisplays)QuitDisplays(); };
   systemParametersHandler=(s,e)=> { if(!quitting)Dispatcher.BeginInvoke(new Action(()=>{CenterDock();if(prefs.FollowWindows)Rebuild();})); };SystemParameters.StaticPropertyChanged+=systemParametersHandler;
   openWindows=WindowTracker.Current();Rebuild();
   timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(250) };
   timer.Tick+=(s,e)=>Tick();
   if(!previewMode)timer.Start();
  }
  void Tick(){
   if(quitSignal!=null&&quitSignal.WaitOne(0)){Quit();return;}
   if(openSignal!=null&&openSignal.WaitOne(0)){OpenAppSettings();return;}
   if(paused){if(diagnostics&&++diagnosticTicks%4==0)WriteStatus();return;}
   if(quitting||previewMode||updating||paused||!shellIntegrationReady)return;updating=true;
   try{
    if(ShellBridge.LeftButtonHeld()&&!dragPreviews&&(previews==null||!previews.IsMouseOver))CloseWindowPreviews();CheckLockKeys();ShellBridge.ObserveStartMenu();var foreground=ShellBridge.GetForegroundWindow();var cover=ShellBridge.FullscreenCover(SelectedBounds());bool fullscreen=cover!=IntPtr.Zero;if(fullscreen)fullscreenWindow=cover;else if(foreground!=fullscreenWindow)fullscreenWindow=IntPtr.Zero;
    if(replacement!=null&&!replacement.Active){var source=PresentationSource.FromVisual(this);double scale=source==null?1:source.CompositionTarget.TransformToDevice.M22;replacement.Acquire((int)Math.Ceiling((prefs.IconSize+22)*scale));CenterDock();Rebuild();}
    if(fullscreen||(fullscreenWindow!=IntPtr.Zero&&foreground==fullscreenWindow)){CloseLockNotice();CloseWindowPreviews();if(windowPicker!=null)windowPicker.IsOpen=false;if(dockMenu!=null)dockMenu.IsOpen=false;CloseSystemPanel();ResetMagnification();Topmost=false;Opacity=0;IsHitTestVisible=false;if(IsVisible)Hide();if(options!=null&&options.IsVisible)options.Hide();if(replacement!=null)replacement.HideNative(true);return;}
    if(!IsVisible)Show();Topmost=true;Opacity=1;IsHitTestVisible=true;if(replacement!=null)replacement.HideNative();
    if(rebuildPending&&!draggingApp&&!row.IsMouseOver&&(windowPicker==null||!windowPicker.IsOpen)&&(systemPanel==null||!systemPanel.IsOpen))Rebuild();if(clock!=null)clock.Text=DateTime.Now.ToString("HH:mm",new CultureInfo("pt-BR"));
    ++refreshCount;WindowTracker.EnsureFresh();if(refreshCount%8==0)RefreshMedia();if(refreshCount%16==0){string signature=TrayBridge.Revision+"|"+string.Join("|",BackgroundApps.Current().Select(a=>a.Target))+"|"+System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();if(signature!=backgroundSignature){backgroundSignature=signature;Rebuild();}}
   }catch(Exception ex){Log(ex.ToString());if(replacement!=null)replacement.Dispose();quitting=true;Close();Application.Current.Shutdown();}
   finally{updating=false;if(diagnostics&&++diagnosticTicks%4==0)WriteStatus();if(quitSignal!=null&&quitSignal.WaitOne(0))Quit();}
  }
  object BarSnapshot(){return new {TimeUtc=DateTime.UtcNow.ToString("o"),ProcessId=Process.GetCurrentProcess().Id,Paused=paused,SettingsVisible=options!=null&&options.IsVisible,SettingsState=options==null?"Fechada":options.WindowState.ToString(),ShellSurface=ShellBridge.ShellSurfaceStatus(new WindowInteropHelper(this).Handle),NativeGeometry=ShellBridge.WindowGeometry(new WindowInteropHelper(this).Handle),LockKeyWatcherActive=lockHook!=IntPtr.Zero,LockNoticeVisible=lockNotice!=null&&lockNotice.IsVisible,WindowSnapshotRevision=WindowTracker.Revision,WindowEventHooks=WindowTracker.HookCount,WindowPreviewsOpen=PreviewsOpen,LiveThumbnails=previews==null?0:previews.LiveCount,TrayNotificationVisible=tray!=null&&tray.Visible,Monitor=SelectedScreen().DeviceName,NativeBars=ShellBridge.TaskbarSnapshot(),Fullscreen=ShellBridge.FullscreenCover(SelectedBounds())!=IntPtr.Zero,GameSuppression=fullscreenWindow!=IntPtr.Zero&&ShellBridge.GetForegroundWindow()==fullscreenWindow,DockVisible=IsVisible&&Opacity>0,AlwaysOnTop=Topmost,ReplacementActive=replacement!=null&&replacement.Active,NativeTaskbarVisible=replacement!=null&&replacement.NativeVisible,NativeTrayActive=replacement!=null&&replacement.NativeTrayActive,NativeTrayBounds=replacement!=null?replacement.NativeTrayBounds:null,VisibleBorderLeft=shell.PointToScreen(new Point(0,0)).X,VisibleBorderRight=shell.PointToScreen(new Point(shell.ActualWidth,0)).X,OwnSystemArea=true,BackgroundAppCount=BackgroundApps.Current().Count,NativeIconCount=TrayBridge.Current().Length,VisibleTrayIcons=TrayItems(prefs,BackgroundApps.Current(),false).Count,HiddenTrayIcons=TrayItems(prefs,BackgroundApps.Current(),true).Count,TrayBridgeError=TrayBridge.Error,NativeState=ShellBridge.Taskbars().Count>0?ShellBridge.State(ShellBridge.Taskbars()[0]):0,Left=Left,Top=Top,Width=Width,Height=Height,ForegroundProcess=ShellBridge.ForegroundProcess(),StartMenu=StartMenuControl.Status()};}
  void WriteStatus(){try{File.WriteAllText(Path.Combine(Home,"live-status.json"),Json.Serialize(new {TimeUtc=DateTime.UtcNow.ToString("o"),ProcessId=Process.GetCurrentProcess().Id,AllMonitors=prefs.AllMonitors,Bars=displays.Where(d=>!d.quitting).Select(d=>d.BarSnapshot()).ToArray()}));}catch{}}
  async void RefreshMedia(){if(refreshingMedia||quitting)return;refreshingMedia=true;try{string before=mediaState.Available+"|"+mediaState.Title+"|"+mediaState.Playing+"|"+mediaState.ArtworkVersion;await mediaState.Refresh();if(!quitting&&before!=mediaState.Available+"|"+mediaState.Title+"|"+mediaState.Playing+"|"+mediaState.ArtworkVersion)Rebuild();}finally{refreshingMedia=false;}}
  void CreateTray(){tray=new System.Windows.Forms.NotifyIcon{Icon=Branding.TrayIcon,Text="BifrostBar • barra compacta",Visible=false};var menu=new System.Windows.Forms.ContextMenuStrip();menu.Items.Add("Ativar barra compacta",null,(s,e)=>Dispatcher.BeginInvoke(new Action(ResumeBar)));menu.Items.Add("Usar barra original",null,(s,e)=>Dispatcher.BeginInvoke(new Action(PauseBar)));menu.Items.Add("Personalizar",null,(s,e)=>Dispatcher.BeginInvoke(new Action(ShowOptions)));menu.Items.Add("Sair e restaurar Windows",null,(s,e)=>Dispatcher.BeginInvoke(new Action(Quit)));tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Dispatcher.BeginInvoke(new Action(ResumeBar));}
  void PauseBar(){if(!previewMode)PauseDisplays();}
  void ResumeBar(){if(!previewMode)ResumeDisplays();}
  IntPtr WindowMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled) {if(msg==0x0021){handled=true;return new IntPtr(3);}if(msg==0x007E || msg==0x02E0 || (msg==0x8001&&wp.ToInt32()==1)) Dispatcher.BeginInvoke(new Action(CenterDock)); return IntPtr.Zero; }
  void CenterDock(){if(quitting||positioning)return;positioning=true;try{var monitor=SelectedBounds();var source=PresentationSource.FromVisual(this);double scale=source==null?1:source.CompositionTarget.TransformToDevice.M22;int height=(int)Math.Ceiling((prefs.IconSize+22)*scale);var bounds=replacement!=null&&replacement.Active?replacement.Reserve(height):new ShellBridge.Rect(monitor.Left,monitor.Bottom-height,monitor.Right,monitor.Bottom);var chrome=Content as FrameworkElement;if(chrome!=null)chrome.Margin=new Thickness(6,0,6,2);shell.CornerRadius=new CornerRadius(18);shell.BorderThickness=new Thickness(1);shell.Height=Math.Max(36,Math.Min(prefs.IconSize+16,(bounds.Bottom-bounds.Top)/scale-4));shell.VerticalAlignment=VerticalAlignment.Bottom;shell.HorizontalAlignment=HorizontalAlignment.Center;shell.MaxWidth=Math.Max(200,(bounds.Right-bounds.Left)/scale-24);bounds.Top-=(int)Math.Ceiling(HoverHeadroom*scale);Width=(bounds.Right-bounds.Left)/scale;Height=(bounds.Bottom-bounds.Top)/scale;Left=bounds.Left/scale;Top=bounds.Top/scale;if(source!=null)ShellBridge.PlaceSurface(new WindowInteropHelper(this).Handle,bounds);}finally{positioning=false;}}
  void ChangeMonitor(string device){SelectDisplayMode(false,device);}
  Preferences Load() {
   try { if(File.Exists(Config)) { var p=Json.Deserialize<Preferences>(File.ReadAllText(Config)); if(p!=null) { if(p.Apps==null)p.Apps=new List<Shortcut>();if(p.SchemaVersion<2){importPins=true;p.SchemaVersion=2;p.AlwaysOnTop=false;p.IconSize=28;p.FollowWindows=true;p.Opacity=.90;} p.AlwaysOnTop=false;p.Opacity=Math.Max(.35,Math.Min(1,p.Opacity)); p.IconSize=Math.Max(24,Math.Min(40,p.IconSize)); try { ColorConverter.ConvertFromString(p.Color); } catch {p.Color="#252535";} return p; } } }
   catch(Exception ex) { Log("Configuração não pôde ser lida: "+ex.Message); try { File.Copy(Config,Config+".backup-"+DateTime.Now.ToString("yyyyMMddHHmmss")); } catch {} }
   var defaults=new Preferences();
   defaults.Apps.Add(new Shortcut {Name="Explorador",Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")});
   string[] targets={@"C:\Program Files\BraveSoftware\Brave-Browser\Application\brave.exe",@"C:\Program Files (x86)\Steam\steam.exe",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Discord\Discord.exe")};
   string[] names={"Brave","Steam","Discord"};
   for(int i=0;i<targets.Length;i++)if(File.Exists(targets[i]))defaults.Apps.Add(new Shortcut{Name=names[i],Target=targets[i]});
   importPins=true;defaults.SchemaVersion=2;return defaults;
  }
  void Save() { if(temporaryMonitor||previewMode)return;try { Directory.CreateDirectory(Home); string temp=Config+".tmp"; File.WriteAllText(temp,Json.Serialize(prefs)); if(File.Exists(Config))File.Replace(temp,Config,Config+".previous"); else File.Move(temp,Config);SyncDisplays(); } catch(Exception ex) { MessageBox.Show("Não foi possível salvar suas opções.\n"+ex.Message,"BifrostBar"); } }
  static void Log(string line) { try {Directory.CreateDirectory(Home); File.AppendAllText(Path.Combine(Home,"dock.log"),DateTime.Now.ToString("s")+" "+line+Environment.NewLine);} catch {} }
  bool WindowsLight {get{try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return Convert.ToInt32(key.GetValue("SystemUsesLightTheme",0))!=0;}catch{return false;}}}
  Brush Ink { get {return new SolidColorBrush(prefs!=null&&prefs.FollowWindows&&WindowsLight?Color.FromRgb(30,30,35):Color.FromRgb(247,239,244));} }
  Color DockColor(){if(!prefs.FollowWindows)return (Color)ColorConverter.ConvertFromString(prefs.Color);bool light=WindowsLight;var baseColor=light?Color.FromRgb(242,242,246):Color.FromRgb(30,30,35);try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM")){uint argb=unchecked((uint)Convert.ToInt32(key.GetValue("ColorizationColor",unchecked((int)0xFF555555))));var accent=Color.FromRgb((byte)(argb>>16),(byte)(argb>>8),(byte)argb);return Color.FromRgb((byte)(baseColor.R*.90+accent.R*.10),(byte)(baseColor.G*.90+accent.G*.10),(byte)(baseColor.B*.90+accent.B*.10));}}catch{return baseColor;}}
  ToolTip DarkTip(string text){var tip=new ToolTip{Content=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,MaxWidth=260,Foreground=Brushes.White,FontSize=11},Background=new SolidColorBrush(Color.FromRgb(36,38,43)),BorderBrush=new SolidColorBrush(Color.FromArgb(40,255,255,255)),BorderThickness=new Thickness(1),Placement=PlacementMode.Top,VerticalOffset=6,HasDropShadow=true};var template=new ControlTemplate(typeof(ToolTip));var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));border.SetValue(Border.PaddingProperty,new Thickness(9,5,9,5));border.SetValue(Border.BackgroundProperty,tip.Background);border.SetValue(Border.BorderBrushProperty,tip.BorderBrush);border.SetValue(Border.BorderThicknessProperty,new Thickness(1));border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));template.VisualTree=border;tip.Template=template;return tip;}
  Button MakeButton(object child,string tip,Action action) {
   var button=new OverflowButton {Content=child,ToolTip=DarkTip(tip),Width=prefs.IconSize+10,Height=prefs.IconSize+10,Margin=new Thickness(1.5,0,1.5,0),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Cursor=Cursors.Hand,Foreground=Ink,Padding=new Thickness(4),FocusVisualStyle=null};
   ToolTipService.SetInitialShowDelay(button,750);ToolTipService.SetBetweenShowDelay(button,150);ToolTipService.SetShowDuration(button,3000);
   var hoverBrush=new SolidColorBrush(Color.FromArgb(0,255,255,255));button.Background=hoverBrush;button.ClipToBounds=true;
   var template=new ControlTemplate(typeof(Button)); var border=new FrameworkElementFactory(typeof(Border)); border.SetValue(Border.CornerRadiusProperty,new CornerRadius(10)); border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
   var content=new FrameworkElementFactory(typeof(ContentPresenter)); content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center); content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center); border.AppendChild(content); template.VisualTree=border; button.Template=template;
   button.MouseEnter+=(s,e)=>hoverBrush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Color.FromArgb(15,255,255,255),TimeSpan.FromMilliseconds(220)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}});
   button.MouseLeave+=(s,e)=>hoverBrush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Color.FromArgb(0,255,255,255),TimeSpan.FromMilliseconds(220)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}});
   button.Click+=(s,e)=>action(); return button;
  }
  TextBlock Glyph(string text,double size) {return new TextBlock {Text=text,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=size,Foreground=Ink,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};}
  UIElement WindowsLogo(){var logo=new Grid{Width=21,Height=21};logo.RowDefinitions.Add(new RowDefinition());logo.RowDefinitions.Add(new RowDefinition());logo.ColumnDefinitions.Add(new ColumnDefinition());logo.ColumnDefinitions.Add(new ColumnDefinition());for(int i=0;i<4;i++){var tile=new Border{Background=Ink,Margin=new Thickness(1)};Grid.SetRow(tile,i/2);Grid.SetColumn(tile,i%2);logo.Children.Add(tile);}return logo;}
  Brush TileBackground(UIElement visual){var image=visual as Image;var source=image==null?null:image.Source as BitmapSource;bool pale=false;if(source!=null&&!paleIcons.TryGetValue(source,out pale)){try{var bitmap=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);int stride=bitmap.PixelWidth*4;var pixels=new byte[stride*bitmap.PixelHeight];bitmap.CopyPixels(pixels,stride,0);int count=0,white=0;for(int i=0;i<pixels.Length;i+=16)if(pixels[i+3]>96){count++;int b=pixels[i],g=pixels[i+1],r=pixels[i+2];if(r>210&&g>210&&b>210)white++;}pale=count>5&&white>count*.78;}catch{}paleIcons[source]=pale;}return new SolidColorBrush(pale?Color.FromRgb(57,63,74):Color.FromRgb(235,238,243));}
  Border IconTile(UIElement icon){return ColoredIconTile(icon);}
  UIElement IconFor(Shortcut item) {
   double size=Math.Max(20,prefs.IconSize);ImageSource cached;if(icons.TryGetValue(item.Target,out cached))return new Image{Source=cached,Width=size,Height=size,Stretch=Stretch.Uniform};
   cached=ShellBridge.FileIcon(item.IconPath??item.Target);if(cached!=null){icons[item.Target]=cached;return new Image{Source=cached,Width=size,Height=size,Stretch=Stretch.Uniform};}
   try { using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(item.Target)) {if(icon!=null) {var source=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(64,64));source.Freeze();icons[item.Target]=source;return new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform};}} }catch{}
   return Glyph("\uE8A5",size*.70);
  }
  void Rebuild() {
   if(PreviewsOpen||draggingApp||draggingTrayIcons||dragAnchor!=null||(dockMenu!=null&&dockMenu.IsOpen)||(windowPicker!=null&&windowPicker.IsOpen)||(systemPanel!=null&&systemPanel.IsOpen)||(!previewMode&&row.IsMouseOver&&!forceWindowRefresh)){rebuildPending=true;return;}rebuildPending=false;forceWindowRefresh=false;magnified.Clear();row.Children.Clear();if(!shellReady)Height=prefs.IconSize+22;
   var color=DockColor();color.A=(byte)(255*(replacement!=null&&replacement.NativeTrayActive?1:prefs.Opacity));shell.Background=new SolidColorBrush(color);
   var startButton=MakeButton(WindowsLogo(),"Iniciar",()=>{CloseWindowPreviews();try{if(!ShellBridge.OpenStartMenu())Log("Iniciar: "+StartMenuControl.LastError);}catch(Exception ex){Log("Iniciar: "+ex);} });startButton.PreviewMouseLeftButtonDown+=(s,e)=>ShellBridge.CaptureStartClick();row.Children.Add(startButton);
   var represented=new HashSet<long>();
   foreach(var item in prefs.Apps.ToArray()) {
    var copy=item;string key=item.Key??ShellBridge.AppKey(item.Target);var running=openWindows.Where(w=>!string.IsNullOrEmpty(item.MatchTitle)?w.Title.IndexOf(item.MatchTitle,StringComparison.OrdinalIgnoreCase)>=0:w.Key==key&&!prefs.Apps.Any(p=>!string.IsNullOrEmpty(p.MatchTitle)&&w.Title.IndexOf(p.MatchTitle,StringComparison.OrdinalIgnoreCase)>=0)).ToList();foreach(var window in running)represented.Add(window.Handle.ToInt64());
    var button=AppButton(item,running);
    var context=new ContextMenu();VisualTheme.Apply(context);AddWindowChoices(context,running);Menu(context,"Abrir nova janela",()=>Launch(copy.Target));Menu(context,"Desafixar",()=>{prefs.Apps.Remove(copy);RefreshPinnedLayout();});AddPinMenu(context,item,true);button.ContextMenu=context;row.Children.Add(button);
   }
   foreach(var group in openWindows.Where(w=>!represented.Contains(w.Handle.ToInt64())).GroupBy(w=>w.Key).Take(14)){var windows=group.ToList();var first=windows[0];if(!icons.ContainsKey(first.Path)){var qualityPath=first.Key=="steam"&&File.Exists(@"C:\Program Files (x86)\Steam\steam.exe")?@"C:\Program Files (x86)\Steam\steam.exe":first.Path;var source=ShellIcons.PackageIcon(first.Path)??ShellBridge.FileIcon(qualityPath)??ShellBridge.WindowIcon(first)??ShellIcons.ForWindow(first.IconHandle!=IntPtr.Zero?first.IconHandle:first.Handle);if(source!=null&&!string.IsNullOrEmpty(first.Path))icons[first.Path]=source;}var item=new Shortcut{Name=ShellBridge.ExecutableName(first.Path),Target=first.Path,Key=first.Key};var button=AppButton(item,windows);var context=new ContextMenu();VisualTheme.Apply(context);AddWindowChoices(context,windows);if(File.Exists(first.Path)){Menu(context,"Fixar na barra",()=>{if(!prefs.Apps.Any(p=>(p.Key??ShellBridge.AppKey(p.Target))==item.Key)){PinProgram(item);}});}AddPinMenu(context,item,false);button.ContextMenu=context;row.Children.Add(button);}
   row.Children.Add(new Border{Width=1,Height=25,Margin=new Thickness(8,0,8,0),Background=new SolidColorBrush(Color.FromArgb(50,160,160,160))});

   if(!prefs.QuietStyle){row.Children.Add(MakeButton(Glyph("\uE8D6",20),"Abrir FluentFlyout",()=>Launch(@"shell:AppsFolder\unchihugo.FluentFlyout_69b7b6qge1ahj!App")));row.Children.Add(MakeButton(Glyph("\uE767",19),"Configurações de som",()=>Launch("ms-settings:sound")));row.Children.Add(MakeButton(Glyph("\uE712",17),"Mostrar barras originais",PauseBar));}
   AddMediaControls();
   clock=new TextBlock{Text=DateTime.Now.ToString("HH:mm",new CultureInfo("pt-BR")),ToolTip=DarkTip(DateTime.Now.ToString("D",new CultureInfo("pt-BR"))),TextAlignment=TextAlignment.Center,Foreground=Ink,Opacity=prefs.QuietStyle?.65:1,FontFamily=new FontFamily("Segoe UI"),FontSize=prefs.QuietStyle?11:12,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,8,0)};
   AddOwnSystemArea();
   row.Children.Add(MakeButton(Glyph("\uE74D",19),"Lixeira",()=>Launch(@"shell:RecycleBinFolder")));
   if(prefs.QuietStyle){var more=MakeButton(Glyph("\uE713",17),"Configurações",ToggleOptions);more.Width=30;var quick=BuildMoreMenu();quick.PlacementTarget=more;quick.HorizontalOffset=0;quick.Opened+=(s,e)=>{CloseWindowPreviews();dockMenu=quick;};more.ContextMenu=quick;row.Children.Add(more);}else row.Children.Add(MakeButton(Glyph("\uE713",19),"Personalizar / restaurar barra original",ToggleOptions));
   clock.ToolTip=null;clock.Margin=new Thickness(0);var dateTip=DarkTip(DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy",new CultureInfo("pt-BR")));var clockArea=new Border{Child=clock,Background=Brushes.Transparent,Padding=new Thickness(9,5,9,5),VerticalAlignment=VerticalAlignment.Center,ToolTip=dateTip};ToolTipService.SetInitialShowDelay(clockArea,250);ToolTipService.SetShowDuration(clockArea,10000);clockArea.MouseEnter+=(s,e)=>{((TextBlock)dateTip.Content).Text=DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy",new CultureInfo("pt-BR"));};row.Children.Add(clockArea);
  }
  void AddMediaControls(){
   if(prefs.MediaCardEnabled&&mediaState.Available){var card=new Border{CornerRadius=new CornerRadius(10),Background=new SolidColorBrush(Color.FromArgb(prefs.QuietStyle?(byte)11:(byte)17,255,255,255)),BorderBrush=new SolidColorBrush(Color.FromArgb(prefs.QuietStyle?(byte)12:(byte)25,255,255,255)),BorderThickness=new Thickness(1),Padding=new Thickness(4,2,4,2),Margin=new Thickness(3,0,5,0),VerticalAlignment=VerticalAlignment.Center};var strip=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};card.Child=strip;card.ToolTip=DarkTip(mediaState.Title+"\n"+mediaState.Artist);card.Tag="media-card";var art=new Border{Width=22,Height=22,CornerRadius=new CornerRadius(5),Background=mediaState.Artwork!=null?(Brush)new ImageBrush(mediaState.Artwork){Stretch=Stretch.UniformToFill}:new SolidColorBrush(Color.FromArgb(30,255,255,255)),Margin=new Thickness(0,0,4,0)};if(mediaState.Artwork==null)art.Child=Glyph("\uE8D6",16);strip.Children.Add(art);var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Width=32,Margin=new Thickness(0,0,4,0),ToolTip=DarkTip(mediaState.Title+"\n"+mediaState.Artist)};details.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(mediaState.Title)?"Reprodução":mediaState.Title,Foreground=Ink,FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis});strip.Children.Add(details);var previous=MakeButton(Glyph("\uE892",15),"Faixa anterior",async()=>{await mediaState.Previous();if(!quitting)Rebuild();});previous.Width=20;previous.Height=28;previous.Margin=new Thickness(0);strip.Children.Add(previous);var play=MakeButton(Glyph(mediaState.Playing?"\uE769":"\uE768",15),"Reproduzir / pausar",async()=>{await mediaState.Toggle();if(!quitting)Rebuild();});play.Width=20;play.Height=28;play.Margin=new Thickness(0);strip.Children.Add(play);var next=MakeButton(Glyph("\uE893",15),"Próxima faixa",async()=>{await mediaState.Next();if(!quitting)Rebuild();});next.Width=20;next.Height=28;next.Margin=new Thickness(0);strip.Children.Add(next);row.Children.Add(card);}
  }
  Button AppButton(Shortcut item,List<OpenWindow> running){var iconVisual=IconFor(item);var grid=new Grid{Width=prefs.IconSize+4,Height=prefs.IconSize+10};var tile=IconTile(iconVisual);grid.Children.Add(tile);bool active=running.Any(w=>w.Handle==ShellBridge.GetForegroundWindow());grid.Children.Add(new Border{Height=2,Width=active?13:4,CornerRadius=new CornerRadius(1),Background=running.Count>0?Ink:Brushes.Transparent,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center});Button button=null;button=MakeButton(grid,ShellBridge.FriendlyName(item.Name,item.Key??ShellBridge.AppKey(item.Target)),()=>{CloseWindowPreviews();if(running.Count>0){var activeWindow=running.FirstOrDefault(w=>ShellBridge.ShouldMinimize(w.Handle,ShellBridge.GetForegroundWindow()));if(activeWindow!=null)ShellBridge.ToggleWindow(activeWindow);else if(running.Count>1)ShowWindowPreviews(button,running);else ShellBridge.ToggleWindow(running[0]);}else Launch(item.Target);});AttachPinDrag(button,item);AttachDragActivation(button,running);RegisterMagnifier(button,grid);if(prefs.GlassIcons){var reflection=tile.Background as LinearGradientBrush;if(reflection!=null){button.MouseMove+=(s,e)=>{reflection.BeginAnimation(LinearGradientBrush.StartPointProperty,null);var pointer=e.GetPosition(button);reflection.StartPoint=new Point(.30+.4*pointer.X/Math.Max(1,button.ActualWidth),0);};button.MouseLeave+=(s,e)=>{var from=reflection.StartPoint;reflection.BeginAnimation(LinearGradientBrush.StartPointProperty,null);reflection.StartPoint=new Point(.5,0);reflection.BeginAnimation(LinearGradientBrush.StartPointProperty,new PointAnimation(from,new Point(.5,0),TimeSpan.FromMilliseconds(180)){FillBehavior=FillBehavior.Stop,EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}});};}}if(running.Count>1){var count=new TextBlock{Text=running.Count.ToString(),FontSize=9,FontWeight=FontWeights.SemiBold,Foreground=Ink,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Background=new SolidColorBrush(Color.FromRgb(37,43,53)),Padding=new Thickness(2,0,2,0),IsHitTestVisible=false};grid.Children.Add(count);}ToolTipService.SetIsEnabled(button,prefs.ShowAppNames);AttachWindowPreviews(button,running);return button;}
  void ImportWindowsPins(){try{var imported=ReadWindowsPins();if(imported.Count>0)prefs.Apps=imported;Save();Rebuild();}catch(Exception ex){Log("Importação dos fixados: "+ex.Message);}}
  static List<Shortcut> ReadWindowsPins(){
   string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");var imported=new List<Shortcut>();if(!Directory.Exists(folder))return imported;
   Type type=Type.GetTypeFromProgID("WScript.Shell");dynamic ws=Activator.CreateInstance(type);
   try{foreach(var link in Directory.GetFiles(folder,"*.lnk")){
    dynamic shortcut=ws.CreateShortcut(link);
    try{
     string target=shortcut.TargetPath,arguments=shortcut.Arguments,icon=shortcut.IconLocation,name=ShellBridge.FriendlyName(Path.GetFileNameWithoutExtension(link),ShellBridge.AppKey(shortcut.TargetPath)),match=null;
     if(!string.IsNullOrWhiteSpace(target)&&!File.Exists(target)&&Path.GetExtension(target).Equals(".exe",StringComparison.OrdinalIgnoreCase))continue;
     string key=ShellBridge.AppKey(target),original=target;
     int comma=icon.LastIndexOf(',');if(comma>=0)icon=icon.Substring(0,comma);icon=Environment.ExpandEnvironmentVariables(icon.Trim().Trim('"'));
     if(!File.Exists(icon))icon=File.Exists(original)?original:null;
     if(key=="chrome_proxy"||key=="msedge_proxy"){match=name;key="web-"+name.ToLowerInvariant();}
     if(string.IsNullOrWhiteSpace(target)||!File.Exists(target)){target=link;key=ShellBridge.AppKey(link);if(name.IndexOf("explorer",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("explorador",StringComparison.OrdinalIgnoreCase)>=0){key="explorer";icon=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");}}
     else if(!string.IsNullOrWhiteSpace(arguments))target=link;
     if(!imported.Any(a=>String.Equals(a.Key,key,StringComparison.OrdinalIgnoreCase)))imported.Add(new Shortcut{Name=name,Target=target,Key=key,IconPath=icon,MatchTitle=match});
    }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shortcut);}
    if(imported.Count>=12)break;
   }}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(ws);}return imported;
  }
  void Launch(string target) {try {if(target.StartsWith("shell:",StringComparison.OrdinalIgnoreCase))Process.Start(new ProcessStartInfo("explorer.exe",target){UseShellExecute=true});else Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch(Exception ex){MessageBox.Show("Não foi possível abrir este atalho.\n"+ex.Message,"BifrostBar");} }
  void PickApp(){var dialog=new OpenFileDialog{Title="Adicionar um aplicativo ou atalho",Filter="Aplicativos e atalhos|*.exe;*.lnk;*.url",Multiselect=true};if(dialog.ShowDialog(this)==true){foreach(var path in dialog.FileNames)AddShortcut(path);Save();Rebuild();}}
  void AddShortcut(string path){var ext=Path.GetExtension(path).ToLowerInvariant();if(!File.Exists(path)||!(ext==".exe"||ext==".lnk"||ext==".url"))return;if(prefs.Apps.Any(a=>String.Equals(a.Target,path,StringComparison.OrdinalIgnoreCase)))return;if(prefs.Apps.Count>=16){MessageBox.Show("Esta versão permite até 16 atalhos.","BifrostBar");return;}prefs.Apps.Add(new Shortcut{Name=Path.GetFileNameWithoutExtension(path),Target=path});}
  static void Menu(ContextMenu menu,string title,Action action){var item=new MenuItem{Header=title};item.Click+=(s,e)=>action();menu.Items.Add(item);}
  static void StyleMoreMenu(ContextMenu menu){VisualTheme.Apply(menu);}
  ContextMenu BuildMoreMenu(){var menu=new ContextMenu{Background=new SolidColorBrush(Color.FromRgb(35,37,42)),Foreground=Brushes.White,BorderBrush=new SolidColorBrush(Color.FromArgb(30,255,255,255)),Padding=new Thickness(5),PlacementTarget=shell,Placement=PlacementMode.Top,HorizontalOffset=Math.Max(0,shell.ActualWidth-180),VerticalOffset=6};StyleMoreMenu(menu);Menu(menu,"Fixar um programa…",PickApp);Menu(menu,"Configurações",ShowOptions);menu.Items.Add(MonitorMenu());Menu(menu,"Abrir FluentFlyout",()=>Launch(@"shell:AppsFolder\unchihugo.FluentFlyout_69b7b6qge1ahj!App"));Menu(menu,"Configurações de som",()=>Launch("ms-settings:sound"));menu.Items.Add(new Separator());Menu(menu,"Usar a barra do Windows",PauseBar);Menu(menu,"Fechar BifrostBar",Quit);return menu;}
  void ShowMoreMenu(Button anchor){var menu=BuildMoreMenu();menu.PlacementTarget=anchor;menu.HorizontalOffset=0;menu.VerticalOffset=8;OpenDockMenu(menu);}
  void ShowOptions(){CloseWindowPreviews();if(options!=null){options.Show();options.Activate();return;}OpenSettingsDashboard();}
  void AddSlider(StackPanel panel,string name,double min,double max,double value,Action<double> change){panel.Children.Add(new TextBlock{Text=name,Margin=new Thickness(0,10,0,5)});var slider=new Slider{Minimum=min,Maximum=max,Value=value};slider.ValueChanged+=(s,e)=>change(slider.Value);slider.PreviewMouseLeftButtonUp+=(s,e)=>Save();panel.Children.Add(slider);}
  void Quit(){if(previewMode){quitting=true;Close();return;}QuitDisplays();}
  [STAThread] public static void Main(string[] args){
   if(args.Contains("--quit")){try{using(var signal=System.Threading.EventWaitHandle.OpenExisting("Local\\BifrostBar.Quit"))signal.Set();}catch{}return;}
   if(args.Contains("--shell-status")){Directory.CreateDirectory(Home);var bars=ShellBridge.Taskbars();File.WriteAllText(Path.Combine(Home,"shell-status.json"),Json.Serialize(new{TimeUtc=DateTime.UtcNow.ToString("o"),NativeVisible=bars.Any(h=>ShellBridge.IsWindowVisible(h)),NativeBars=ShellBridge.TaskbarSnapshot(),NativeState=bars.Count>0?ShellBridge.State(bars[0]):0,Fullscreen=ShellBridge.Fullscreen(),ForegroundProcess=ShellBridge.ForegroundProcess(),WorkArea=SystemParameters.WorkArea.ToString()}));return;}
   if(args.Contains("--shell-tree")){File.WriteAllText(Path.Combine(Home,"shell-tree.json"),Json.Serialize(ShellBridge.TaskbarTree()));return;}
   if(args.Contains("--start-info")){File.WriteAllText(Path.Combine(Home,"start-info.json"),Json.Serialize(ShellBridge.StartInfo()));return;}
   if(args.Contains("--theme-check")){try{VisualTheme.Apply(new Border());File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"theme-check.txt"),"Tema carregado.");}catch(Exception ex){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"theme-check.txt"),ex.ToString());Environment.ExitCode=1;}return;}
   if(args.Contains("--watch")){TaskbarReplacement.Watch(args);return;}
   if(args.Contains("--tray-protocol-check")){try{TrayProtocolCheck.Run(Path.Combine(Home,"tray-protocol-check.txt"));}catch(Exception ex){File.WriteAllText(Path.Combine(Home,"tray-protocol-check.txt"),ex.ToString());Environment.ExitCode=1;}return;}if(args.Contains("--tray-appearance-check")){CheckTrayAppearance();return;}if(args.Contains("--tray-layout-check")){CheckTrayLayout();return;}if(args.Contains("--tray-grid-check")){CheckTrayGrid();return;}if(args.Contains("--drag-hover-check")){DragHoverActivation.Check(Path.Combine(Home,"drag-hover-check.txt"));return;}if(args.Contains("--pin-reorder-check")){CheckPinReordering();return;}if(args.Contains("--window-close-check")){WindowPreviewPanel.CheckClose(Path.Combine(Home,"window-close-check.json"));return;}if(args.Contains("--preview-window-controls")){WindowPreviewPanel.RenderDemo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"window-controls-preview.png"));return;}if(args.Contains("--thumbnail-check")){try{WindowPreviewPanel.Check(Path.Combine(Home,"thumbnail-check.json"));}catch(Exception ex){File.WriteAllText(Path.Combine(Home,"thumbnail-check.json"),ex.ToString());Environment.ExitCode=1;}return;}if(args.Contains("--branding-check")){Branding.Check(Path.Combine(Home,"branding-check.txt"));return;}if(args.Contains("--self-test")){SelfTest();return;}if(args.Contains("--panels-check")){CheckSystemPanels();return;}if(args.Contains("--audio-controls-check")){CheckAudioControls();return;}
   if(args.Contains("--window-report")){var windows=ShellBridge.Windows().GroupBy(w=>w.Key).Select(g=>g.First()).ToArray();string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"icon-diagnostics");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"windows.json"),Json.Serialize(windows.Select(w=>new{Key=w.Key,Path=w.Path,Geometry=ShellBridge.WindowGeometry(w.Handle)})));Action<ImageSource,string> save=(source,path)=>{if(source is BitmapSource){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create((BitmapSource)source));using(var file=File.Create(path))encoder.Save(file);}};foreach(var window in windows){string key=System.Text.RegularExpressions.Regex.Replace(window.Key,@"[^a-zA-Z0-9_-]","_");save(ShellBridge.WindowIcon(window),Path.Combine(folder,key+"-window.png"));save(ShellIcons.PackageIcon(window.Path),Path.Combine(folder,key+"-package.png"));save(ShellIcons.ForWindow(window.Handle),Path.Combine(folder,key+"-shell.png"));}return;}
   if(args.Contains("--media-check")){var media=new MediaBridge();media.Refresh().GetAwaiter().GetResult();File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"media-check.txt"),string.IsNullOrEmpty(media.Error)?"API de mídia do Windows acessível. Sessão ativa: "+media.Available:"Falha: "+media.Error);return;}
   if(args.Contains("--restore")){EmergencyRestore();return;}
   bool isNew;instance=new System.Threading.Mutex(true,"Local\\BifrostBar.Instance",out isNew);if(!isNew){if(!SignalExistingApp())Log("Não foi possível encaminhar a solicitação para a instância aberta.");return;}RegisterAppInstance();
   diagnostics=args.Contains("--diagnostics");temporaryMonitor=args.Contains("--test-secondary");quitSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\BifrostBar.Quit");
   bool isPreview=args.Contains("--preview-locks")||args.Contains("--preview-volume")||args.Contains("--preview-network")||args.Contains("--preview-hover")||args.Contains("--preview-windows")||args.Contains("--preview")||args.Contains("--preview-settings")||args.Contains("--preview-menu");MediaBridge previewMedia=null;if(isPreview){previewMedia=new MediaBridge();previewMedia.Refresh().GetAwaiter().GetResult();}
   var app=new Application();app.ShutdownMode=ShutdownMode.OnMainWindowClose;
   Dock dock=null;
   app.DispatcherUnhandledException+=(s,e)=>{Log(e.Exception.ToString());foreach(var bar in displays.ToArray())if(bar.replacement!=null)bar.replacement.Dispose();e.Handled=true;app.Shutdown(1);};
   dock=new Dock(isPreview);if(temporaryMonitor){var secondary=System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s=>!s.Primary);if(secondary!=null)dock.prefs.MonitorDevice=secondary.DeviceName;}if(isPreview){dock.mediaState=previewMedia;dock.Rebuild();}
   if(args.Contains("--preview-locks") || args.Contains("--preview-volume") || args.Contains("--preview-network") || args.Contains("--preview-hover") || args.Contains("--preview-windows") || args.Contains("--preview") || args.Contains("--preview-settings") || args.Contains("--preview-menu")){
    dock.ShowInTaskbar=false;dock.ShowActivated=false;dock.Opacity=0;dock.Show();dock.UpdateLayout();
    if(args.Contains("--preview-locks")){var notice=dock.BuildLockNotice("Caps Lock",true);var lockVisual=(FrameworkElement)notice.Content;lockVisual.Measure(new Size(notice.Width,notice.Height));lockVisual.Arrange(new Rect(0,0,notice.Width,notice.Height));lockVisual.UpdateLayout();var lockBitmap=new RenderTargetBitmap((int)notice.Width,(int)notice.Height,96,96,PixelFormats.Pbgra32);lockBitmap.Render(lockVisual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(lockBitmap));using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"lock-preview.png")))png.Save(output);notice.Close();dock.Close();return;}
    if(args.Contains("--preview-volume")||args.Contains("--preview-network")){var panel=dock.PanelBorder(args.Contains("--preview-volume")?dock.BuildVolumePanel():dock.BuildNetworkPanel(false));panel.Measure(new Size(358,double.PositiveInfinity));panel.Arrange(new Rect(panel.DesiredSize));panel.UpdateLayout();var rendered=new RenderTargetBitmap((int)Math.Ceiling(panel.ActualWidth),(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);rendered.Render(panel);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(rendered));using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,args.Contains("--preview-volume")?"volume-preview.png":"network-preview.png")))png.Save(output);dock.Close();return;}
    if(args.Contains("--preview-hover")&&dock.magnified.Count>1){var selected=dock.magnified[1];dock.MagnifyAt(selected.Button.TranslatePoint(new Point(selected.Button.ActualWidth/2,0),dock.row).X,true);dock.UpdateLayout();dock.WriteHoverGeometry();}
    if(args.Contains("--preview-menu")||args.Contains("--preview-windows")){var windows=dock.openWindows.GroupBy(w=>w.Key).OrderByDescending(g=>g.Count()).FirstOrDefault();var menu=args.Contains("--preview-windows")?dock.BuildWindowPicker(windows==null?new List<OpenWindow>():windows.ToList()):dock.BuildMoreMenu();menu.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));menu.Arrange(new Rect(menu.DesiredSize));menu.UpdateLayout();var snapshot=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);snapshot.Render(menu);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(snapshot));using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,args.Contains("--preview-windows")?"windows-preview.png":"menu-preview.png")))png.Save(output);dock.Close();return;}
    bool settings=args.Contains("--preview-settings");if(settings){dock.ShowOptions();if(args.Contains("--settings-page=appearance"))dock.RenderSettingsSection("Aparência");if(args.Contains("--settings-page=keys"))dock.RenderSettingsSection("Teclas de bloqueio");if(args.Contains("--settings-page=apps"))dock.RenderSettingsSection("Aplicativos");dock.options.Opacity=0;dock.options.UpdateLayout();}
    Window target=settings?dock.options:dock;var visual=(FrameworkElement)target.Content;RenderTargetBitmap bitmap;
    if(settings){bitmap=new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth),(int)Math.Ceiling(target.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(visual);}else{var root=(FrameworkElement)dock.Content;var full=new RenderTargetBitmap((int)Math.Ceiling(dock.ActualWidth),(int)Math.Ceiling(dock.ActualHeight),96,96,PixelFormats.Pbgra32);full.Render(root);var location=dock.shell.TranslatePoint(new Point(0,0),dock);int x=Math.Max(0,(int)Math.Floor(location.X)-12);int width=Math.Min(full.PixelWidth-x,(int)Math.Ceiling(dock.shell.ActualWidth)+24);var crop=new CroppedBitmap(full,new Int32Rect(x,0,width,full.PixelHeight));bitmap=new RenderTargetBitmap(width,full.PixelHeight,96,96,PixelFormats.Pbgra32);var drawing=new DrawingVisual();using(var context=drawing.RenderOpen())context.DrawImage(crop,new Rect(0,0,width,full.PixelHeight));bitmap.Render(drawing);}
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,settings?"settings-preview.png":args.Contains("--preview-hover")?"hover-preview.png":"preview.png")))encoder.Save(file);dock.Close();return;
   }
   app.ShutdownMode=ShutdownMode.OnExplicitShutdown;if(args.Contains("--all-monitors"))dock.prefs.AllMonitors=true;if(temporaryMonitor)dock.prefs.AllMonitors=false;ApplyDisplayLayout(dock.prefs,dock);if(args.Contains("--settings")||args.Length==0)app.Dispatcher.BeginInvoke(new Action(OpenAppSettings),DispatcherPriority.ApplicationIdle);StartWindowTracking();StartLockKeyWatcher();TrayBridge.Start();app.Exit+=(s,e)=>{WindowTracker.Stop();StopLockKeyWatcher();TrayBridge.Stop();};app.Run();GC.KeepAlive(instance);
  }
  static void EmergencyRestore(){uint state=2;try{uint.TryParse(File.ReadAllText(Path.Combine(Home,"native-state.txt")),out state);}catch{}var self=Process.GetCurrentProcess();foreach(var process in Process.GetProcessesByName("BifrostBar")){try{if(process.Id!=self.Id&&process.MainModule.FileName==self.MainModule.FileName){process.Kill();process.WaitForExit(1500);}}catch{}finally{process.Dispose();}}NativeTrayArea.EmergencyRestore();ShellBridge.Restore(state);}
  static void SelfTest(){StartMenuControl.Verify();VerifyTaskWindowFilters();var cases=new[]{new {W=new ShellBridge.Rect(0,0,1920,1080),M=new ShellBridge.Rect(0,0,1920,1080),Want=true},new {W=new ShellBridge.Rect(0,0,1920,1040),M=new ShellBridge.Rect(0,0,1920,1080),Want=false},new {W=new ShellBridge.Rect(100,100,1200,800),M=new ShellBridge.Rect(0,0,1920,1080),Want=false},new {W=new ShellBridge.Rect(-1920,0,0,1080),M=new ShellBridge.Rect(-1920,0,0,1080),Want=true},new {W=new ShellBridge.Rect(0,0,0,0),M=new ShellBridge.Rect(0,0,1920,1080),Want=false}};int count=0;foreach(var c in cases){if(ShellBridge.CoversMonitor(c.W,c.M)!=c.Want)throw new Exception("Falha no cenário de tela cheia "+count);count++;}if(ShellBridge.AppKey(@"C:\App\Discord\Discord.exe")!=ShellBridge.AppKey(@"C:\App\Discord\app-1\Discord.exe"))throw new Exception("Agrupamento de Discord incorreto");count++;var pins=ReadWindowsPins();if(pins.GroupBy(p=>p.Key,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))throw new Exception("Fixados duplicados");count++;count+=VerifyDisplayTargets();if(!ShellBridge.StartShouldClose(true,false,false,500)||!ShellBridge.StartShouldClose(false,true,true,2000)||!ShellBridge.StartShouldClose(false,false,false,100)||ShellBridge.StartShouldClose(false,false,false,500)||ShellBridge.StartShouldClose(false,true,false,20))throw new Exception("Falha na alternância do menu Iniciar.");count+=5;File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),count+" verificações básicas e filtros de janelas passaram; "+pins.Count+" fixados clássicos lidos. Nenhuma barra foi alterada.");}
 }
}
